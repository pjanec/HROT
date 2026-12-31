using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Hrot.Map.Definitions.Behavior;
using FDP.Eqs;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13049</c> / <c>CE-13018</c> — the trench assault's order and its drill state (stage A: the way IN). 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §4a.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct TrenchClearParams
    {
        /// <summary>The enemy whose trench is assaulted (a local entity's packed id); 0 = the squad's top identified contact.</summary>
        public long TargetId;
        public float Speed;

        /// <summary>The bays found round the threat (the EQS answer, the entry bay first), and how many.</summary>
        public fixed float BayX[TrenchClearPlay.MaxBays];
        public fixed float BayY[TrenchClearPlay.MaxBays];
        public fixed float BayZ[TrenchClearPlay.MaxBays];
        public byte BayCount;
        /// <summary>1 when the threat holds no trench (no bay answered near it): the attack is done, nothing to clear.</summary>
        public byte NoTrench;

        /// <summary>The grenade before entry (the room drill's CB-67…CB-70 checks): its step, #2's roster slot, his mount, his rounds when the throw
        /// was asked, the point he throws from, where it bursts, its fuze, and when it bangs.</summary>
        public byte GrenadeStep;
        public sbyte Thrower;
        public byte Mount;
        public int RoundsBefore;
        public Vector3 ThrowFrom, Aim;
        public float Fuze;
        public SimInstant StepSince, BangAt;

        /// <summary>⭐ Stage B (CE-13043's corners) — the file's step in the trench, the corner ahead and the leg it turns onto, where #1 holds short of
        /// it, where he stood when he asked (the file follows there), the way he asks toward, and how many corners are behind.</summary>
        public byte Step;
        /// <summary>⭐ APPROACH (Trench Fighting §4 "Approach → Enter: at the trench") — 1 while the file closes up to a line short of the entry bay;
        /// the line's centre and its side direction; when it started.</summary>
        public byte Approaching;
        public Vector3 ApproachAt, ApproachSide;
        public SimInstant ApproachSince;
        public Vector3 Corner, Leg, HoldAt, Behind, Toward;
        /// <summary>⭐ The heading (unit, flat) of the leg he came by, from the corner back toward him — the hold and the file's stack lie ON it.</summary>
        public Vector3 Back;
        /// <summary>⭐ The JUNCTION drill (Trench Fighting §4 "Junction → Grenade: the branch first"; the realism steer row 4): at a junction the heading of the branch
        /// the file does NOT take (grenaded first), and once past it the rear guard — the file's last man — left at the junction facing it (−1 = none).</summary>
        public Vector3 Branch, JunctionAt;
        /// <summary>⭐ The corner the file last rounded and the heading BACK along the leg before it (default = none yet): a stack that runs past that corner
        /// goes on round it, along the trench, never straight on over the top (<see cref="TrenchClearPlay.AlongBack"/>).</summary>
        public Vector3 PrevCorner, PrevBack;
        /// <summary>⭐ The BOMBING PARTY (the trench drill: the bombers right behind the lead, the rest after): one bit per roster slot, set at the play's start
        /// for every man then carrying a fragmentation grenade. Fixed for the clear ⇒ the file never reshuffles as grenades run out.</summary>
        public ushort Bombers;
        /// <summary>⭐ <c>CE-13049</c> — who has GOT IN: one bit per roster slot, set the first time the man is seen holding a fighting position
        /// (<see cref="TrenchClearPlay.InFightingPosition"/>) and never cleared — 📐 front-trench-junction (traced): the occupant drops while a man walks the
        /// boards between bays, so "in a fighting position" alone read the whole file as out of the trench at 195 s. An attacker who got in stays in (R2).</summary>
        public ushort GotIn;
        public sbyte RearGuard;
        public byte AtEnd, Corners;
        public SimInstant StepAt;

        public readonly Vector3 Bay(int k) => new(BayX[k], BayY[k], BayZ[k]);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13049</c> / <c>CE-13018</c> — TRENCH CLEAR, stage A (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §4a): the squad that
    /// assaulted a position held in a TRENCH gets into it — the bays near the threat asked of the terrain (the defence's own ask, R-4405), #2 throws a
    /// grenade at the entry bay from far enough that no friend is in its lethal radius (the room drill's checks), and after the bang the file
    /// jumps in, each man on a HOLE post at a bay (the climb the defenders take in, CE-13040). ⛔ Stage B — the file along the boards, corner by
    /// corner — waits for CE-13043 (trench corners as EQS answers).
    /// </summary>
    public static class TrenchClearBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct TrenchClearBlackboard
        {
            public TrenchClearParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.TrenchClear)]
        public static void Resolve(in Hrot.Map.Definitions.Behavior.TrenchClearParamsJsonDto authored, ref TrenchClearBlackboard block, EntityRepository world, Entity self)
        {
            block.Order = new TrenchClearParams
            {
                TargetId = authored.Target.Ref.TryResolve(world, out var target) ? (long)target.PackedValue : 0,
                Speed = authored.Speed > 0f ? authored.Speed : 3f,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.TrenchClear, Classes = new[] { "InfantrySquad" }, Params = typeof(Hrot.Map.Definitions.Behavior.TrenchClearParamsJsonDto),
                  Categories = BehaviorCategory.Commander,
                  Description = "Get into the trench the target holds and clear it: the bays round it asked of the terrain, a grenade before entry, the jump in (Trench Fighting §4).")]
        [BTreeDefinition(BehaviorNames.TrenchClear, Curated = true, Group = "Library/Combat", ParamsType = typeof(TrenchClearBlackboard))]
        public static BTreeBuilder<TrenchClearBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<TrenchClearBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref TrenchClearParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.Tick<TrenchClearPlay, TrenchClearParams>(ref p, ref ws, self, world);

        /// <summary>Leaving the node: the bay query goes.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.TrenchClearBehavior.Run")]
        public static void Deactivate_Run(ref TrenchClearParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.DropSensor(ref ws, world);
    }

    /// <summary>⭐ <c>CE-13049</c> — the trench assault as a play over <see cref="TrenchClearManeuver"/>'s table.</summary>
    public struct TrenchClearPlay : ISquadPlay<TrenchClearParams>
    {
        public const int MaxBays = 8;
        /// <summary>The bay query's site (with the run's owner stamp it finds the sensor again).</summary>
        public const int BaySite = 0x13049001;
        /// <summary>⭐ The file gets in at ONE place: the bays it takes lie within this (m) of the entry bay; more men than bays stack in them. ⛔ WAS every bay
        /// round the threat — 📐 front-trench-clear: men were posted beyond the next corner while jumping in, rounding it ungrenaded (the R1 rows red).</summary>
        public const float EntrySpreadMetres = 6f;
        /// <summary>How far round the threat (m) a bay is its trench.</summary>
        public const float BaySearchMetres = 20f;
        /// <summary>⭐ How far back (m) from the bay #2 throws from: an M67 is ~5 m lethal (<see cref="GrenadeRules.LethalRadius"/>), so the friend check passes
        /// without counting the trench wall — ⛔ not a stand-in for CE-13042 (the earth counted): when it lands he may throw from the lip.</summary>
        public const float ThrowBackMetres = 8f;
        /// <summary>#2 is at his throwing point within this (m).</summary>
        public const float ThrowArrivalMetres = 1.5f;
        /// <summary>A man is IN the trench when he holds a fighting position at least this deep (m) — see <see cref="InFightingPosition"/>.</summary>
        public const float InTrenchDepthMetres = 0.5f;
        public const double ToThrowTimeoutSeconds = 30.0, ThrowTimeoutSeconds = 8.0, AfterBangSeconds = 0.5, FindTimeoutSeconds = 10.0;
        /// <summary>The grenade's thrown speed (m/s), for its flight time (the room drill's).</summary>
        public const float ThrowSpeed = 12f;

        /// <summary>⭐ The file is at the trench when its centre is this close to the approach line (m); the approach is given up after this long (s).</summary>
        public const float ApproachArrivedMetres = 5f, ApproachSpacingMetres = 2.5f;
        public const double ApproachTimeoutSeconds = 150.0;

        public const byte GrenadeUndecided = 0, GrenadeToThrow = 1, GrenadeThrowing = 2, GrenadeThrown = 3, GrenadeDone = 4;

        /// <summary>⭐ Stage B — the file's steps in the trench (Trench Fighting §4: File → HoldAtCorner → Grenade → Advance → File … → Cleared).</summary>
        public const byte StepAsk = 0, StepToCorner = 1, StepHold = 2, StepCornerGrenade = 3, StepRound = 4, StepCleared = 5, StepAskBack = 6;
        /// <summary>How far along the trench (m) #1 looks for the next corner; how far short of it he holds; how far round it he goes.</summary>
        public const float AheadMetres = 40f, RoundMetres = 3f;
        /// <summary>⭐ How far short of the corner (m), back along the leg he came by, the file holds while #2's grenade goes round it: past an M67's lethal
        /// radius. 📐 MEASURED (front-trench-clear, a logged run): <c>GrenadeRules.LethalRadius</c> of the M67 is 7.6 m by the fragment law, not the 5 m
        /// assumed — ⛔ WAS 1.5 m, then 6 m: the friend check (rightly) refused every corner throw, and the file rounded the corners ungrenaded.</summary>
        public const float HoldShortMetres = 9f;
        /// <summary>A step not reached in this long is given up (s); a corner count past this ends the clear.</summary>
        public const double StepTimeoutSeconds = 40.0;
        public const int MaxCorners = 12;
        /// <summary>The corner ask's site.</summary>
        public const int CornerSite = 0x13049002;
        /// <summary>⭐ The back-leg ask's site: <see cref="TrenchCornersNear"/> from #1, for the heading of the leg he came by — <see cref="TrenchAhead"/> never answers
        /// it ("never back by the leg he came", CE-13043). 📐 logged: without it the hold and the throwing point lay 2.5 m off the trench, on the surface.</summary>
        public const int BackSite = 0x13049003;

        private static readonly SquadHsmShell s_shell = new(TrenchClearManeuver.BuildTransitionTable(), TrenchClearManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => TrenchClearManeuver.ManeuverKind;
        public ushort StartPhase => TrenchClearManeuver.PhaseFinding;
        public ushort AbortPhase => TrenchClearManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            if (!Threat(ref p, in ctx, out var at, out long id)) return PlayStart.Wait;
            ws.ThreatId = id;
            ws.ThreatPoint = at;
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f);
            p.BayCount = 0; p.NoTrench = 0; p.GrenadeStep = GrenadeUndecided; p.Thrower = -1; p.RearGuard = -1; p.PrevCorner = default; p.PrevBack = default;
            p.Bombers = 0;
            p.GotIn = 0;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (ctx.Live(i, out var m) && GrenadeCheck.Carried(ctx.World, m, RoomGrenadeKind.Fragmentation, out _, out _, out _)) p.Bombers |= (ushort)(1 << i);
            return SquadManeuverRunner.AnyLive(in ctx) ? PlayStart.Go : PlayStart.Fail;
        }

        public unsafe void Update(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (ctx.Squad.PhaseId == TrenchClearManeuver.PhaseInTrench) { InTrench(ref p, ref ws, in ctx); return; }
            if (ctx.Squad.PhaseId != TrenchClearManeuver.PhaseFinding || p.BayCount > 0 || p.NoTrench != 0) return;
            var from = SquadManeuverRunner.FirstLive(in ctx);
            if (from.IsNull) return;
            if (!SquadManeuverRunner.AskTerrainAll(ref ws, in ctx, FindFightingPositionNearPoint.BlueprintId, BaySite, BaySearchMetres, from, ws.ThreatPoint, out var answer))
            {
                if (ctx.Now - ws.StartedAt >= FindTimeoutSeconds) p.NoTrench = 1;   // the terrain never answered: no trench to assault
                return;
            }
            var centre = ctx.Centre(TrenchClearManeuver.ElementFile, out bool any);
            if (!any) centre = ctx.At(from);
            Pick(ref p, answer.GetSpanRO()[..Math.Clamp(answer.Count, 0, answer.GetSpanRO().Length)], centre);
            SquadManeuverRunner.DropSensor(ref ws, ctx.World);
            if (p.BayCount == 0) p.NoTrench = 1;
            ws.Reissue = 1;
        }

        /// <summary>⭐ The bays the file takes: the one nearest the squad is the ENTRY bay, then the next nearest it within <see cref="EntrySpreadMetres"/>, each
        /// a bay's spacing from those already taken. No allocation.</summary>
        public static unsafe void Pick(ref TrenchClearParams p, ReadOnlySpan<EqsResult> bays, Vector3 squad)
        {
            p.BayCount = 0;
            Span<bool> used = stackalloc bool[bays.Length];
            Vector3 anchor = squad;
            while (p.BayCount < MaxBays)
            {
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < bays.Length; i++)
                {
                    if (used[i] || bays[i].EntityId == -1L) continue;
                    var at = new Vector3(bays[i].PositionX, bays[i].PositionY, bays[i].PositionZ);
                    bool spaced = true;
                    for (int k = 0; k < p.BayCount && spaced; k++)
                        if (Vector3.Distance(at, p.Bay(k)) < DefencePostPicker.SpacingMetres - 1e-3f) spaced = false;
                    if (!spaced) { used[i] = true; continue; }
                    float d = Flat(at - anchor);
                    if (p.BayCount > 0 && Vector3.Distance(at, p.Bay(0)) > EntrySpreadMetres) { used[i] = true; continue; }   // one entry point
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (best < 0) break;
                used[best] = true;
                p.BayX[p.BayCount] = bays[best].PositionX; p.BayY[p.BayCount] = bays[best].PositionY; p.BayZ[p.BayCount] = bays[best].PositionZ;
                if (p.BayCount == 0) anchor = p.Bay(0);   // the rest file along from the entry bay
                p.BayCount++;
            }
        }

        public NodeStatus Outcome(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (!SquadManeuverRunner.AnyLive(in ctx)) return NodeStatus.Failure;
            if (p.NoTrench != 0) return NodeStatus.Success;   // no trench held there: the attack is done
            if (ctx.Squad.PhaseId == TrenchClearManeuver.PhaseInTrench && p.Step == StepCleared) return NodeStatus.Success;   // the trench is cleared
            return NodeStatus.Running;
        }

        public bool PhaseComplete(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            ushort phase = ctx.Squad.PhaseId;
            if (phase == TrenchClearManeuver.PhaseFinding)
            {
                evt = PhaseEventKind.BoundComplete;
                return p.BayCount > 0;
            }
            if (phase == TrenchClearManeuver.PhaseGrenade)
            {
                evt = PhaseEventKind.ShotFired;
                return Grenade(ref p, ref ws, in ctx);
            }
            evt = PhaseEventKind.DefiladeReached;
            return phase == TrenchClearManeuver.PhaseEntering && InFightingPosition(ctx.World, SquadManeuverRunner.FirstLive(in ctx));   // #1 is IN
        }

        public void BeginIssue(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            float speed = p.Speed > 0f ? p.Speed : 3f;
            ushort phase = ctx.Squad.PhaseId;
            int rank = FileRank(ref p, in ctx, member);
            byte role = rank == 0 ? TrenchClearManeuver.RoleLead : member == p.Thrower ? TrenchClearManeuver.RoleThrower : TrenchClearManeuver.RoleFile;
            if (phase == TrenchClearManeuver.PhaseGrenade && p.Approaching != 0)
            {
                // ⭐ APPROACH — the whole file to a line square to the enemy, short of the entry bay (#1 at its middle), on the surface; under fire the
                //   bound (UnderFireMoveSystem) rushes and drops them, never a man walking up alone
                float off = (rank - (LiveCount(in ctx) - 1) * 0.5f) * ApproachSpacingMetres;
                return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = p.ApproachAt + p.ApproachSide * off, Speed = speed, RoleId = role, ArrivalRadius = 1.5f };
            }
            if (phase == TrenchClearManeuver.PhaseGrenade && member == p.Thrower)
            {
                if (p.GrenadeStep == GrenadeToThrow)
                    return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = p.ThrowFrom, Speed = speed, RoleId = role, ArrivalRadius = ThrowArrivalMetres };
                if (p.GrenadeStep == GrenadeThrowing)
                    return new MemberOrder { Kind = MemberOrderKind.FireAtPoint, Point = p.Aim, Mount = p.Mount, Rounds = 1, RoleId = role, Speed = speed };
            }
            if (phase == TrenchClearManeuver.PhaseInTrench && member == p.RearGuard)   // ⭐ the junction's rear guard: on the junction, facing the branch, until the clear ends
                return new MemberOrder
                {
                    // ⭐ a FIGHTING-POSITION post (as the defence posts a bay), never a cover search: 📐 front-trench-junction (J2, R2), a cover search from the
                    //   junction answered a point on the surface and he climbed out to it. On the boards he holds the junction, his arc down the branch
                    Kind = MemberOrderKind.Watch, Point = p.JunctionAt, Speed = speed, RoleId = TrenchClearManeuver.RoleFile, Cover = 0, KeepToWorks = 1,
                    Sector = MemberArc.Around(LookAt.BearingTo(p.JunctionAt, p.JunctionAt + p.Branch * 10f), RearGuardArcHalfWidth),
                    Post = new MemberPost { Set = 1, Radius = 1.5f, Hole = 1 },
                };
            // ⭐⭐ CE-13049 — a man still on the SURFACE climbs in first, at a bay (the hole post climbs in over the edge), before he takes his place in the
            //   file: 📐 front-trench-junction (traced) — the B team (m5, m6 and the Grenadier m7, the last man with a grenade) stood on the surface 8 m off the
            //   trench for the whole clear, because a walk along the boards (KeepToWorks) never climbs in, and the junction went ungrenaded (J1)
            if (phase == TrenchClearManeuver.PhaseInTrench && rank != 0 && p.BayCount > 0 && p.Step != StepCleared
                && ctx.Live(member, out var self) && !GotIn(ref p, in ctx, member, self))
                return new MemberOrder
                {
                    Kind = MemberOrderKind.Watch, Point = p.Bay(rank % p.BayCount), Speed = speed, RoleId = role, Cover = 1,
                    Post = new MemberPost { Set = 1, Radius = SquadDefendPlay.HolePostMetres, Hole = 1 },
                };
            if (phase == TrenchClearManeuver.PhaseInTrench && p.Step != StepAsk && p.Step != StepAskBack && p.Step != StepCleared)
            {
                if (p.Step == StepCornerGrenade && member == p.Thrower)
                {
                    if (p.GrenadeStep == GrenadeToThrow)
                        return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = p.ThrowFrom, Speed = speed, RoleId = role, ArrivalRadius = ThrowArrivalMetres, KeepToWorks = 1 };
                    if (p.GrenadeStep == GrenadeThrowing)
                        return new MemberOrder { Kind = MemberOrderKind.FireAtPoint, Point = p.Aim, Mount = p.Mount, Rounds = 1, RoleId = role, Speed = speed };
                }
                // ⭐ the file along the boards, never over the edge (KeepToWorks, CE-6605): #1 leads (to his hold point short of the corner, then round it),
                //   #2 close behind him, the rest where #1 stood when he asked
                // ⭐ the file stacks behind #1 ON the leg it came by: #2 a metre behind him (he throws from there), the rest StackMetres apart — past
                //   the grenade's lethal radius while it goes round, then up to the corner behind #1 as he rounds it
                Vector3 to = rank == 0 ? (p.Step == StepRound ? p.Corner + p.Leg * RoundMetres : p.HoldAt)
                           : p.Step == StepRound ? StackPoint(ref p, rank - 1)
                           : StackPoint(ref p, rank);
                return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = to, Speed = speed, RoleId = role, ArrivalRadius = rank == 0 ? 1f : 2f, KeepToWorks = 1 };
            }
            if (phase == TrenchClearManeuver.PhaseEntering && p.BayCount > 0
                || phase == TrenchClearManeuver.PhaseInTrench && p.Step == StepAsk && p.Corners == 0 && p.BayCount > 0)
            {
                // ⭐ CE-13040 — each man on a HOLE post at a bay: his posture's advance may climb in over the edge (the climb the defenders take in)
                var bay = p.Bay(rank % p.BayCount);
                return new MemberOrder
                {
                    Kind = MemberOrderKind.Watch, Point = bay, Speed = speed, RoleId = role, Cover = 1,
                    Post = new MemberPost { Set = 1, Radius = SquadDefendPlay.HolePostMetres, Hole = 1 },
                };
            }
            return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = speed, RoleId = role };   // the rest hold and fight where they are
        }

        public void Release(ref SquadPlayState ws, EntityRepository world) => SquadManeuverRunner.DropSensor(ref ws, world);

        /// <summary>CB-67…CB-70 (the room drill's checks) — one step of the grenade before entry; true once it is done (burst, or none to throw).</summary>
        private static unsafe bool Grenade(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            switch (p.GrenadeStep)
            {
                case GrenadeUndecided:
                    if (!Approached(ref p, ref ws, in ctx)) return false;   // ⭐ the file first closes up to the trench
                    if (!Decide(ref p, in ctx)) { p.GrenadeStep = GrenadeDone; return true; }
                    p.GrenadeStep = GrenadeToThrow;
                    p.StepSince = (SimInstant)ctx.Now;
                    ws.Reissue = 1;
                    return false;
                case GrenadeToThrow:
                {
                    if (!ThrowerLive(ref p, in ctx, out var man) || ctx.Now - (double)p.StepSince > ToThrowTimeoutSeconds) { p.GrenadeStep = GrenadeDone; return true; }
                    if (Flat(ctx.At(man) - p.ThrowFrom) > ThrowArrivalMetres + 0.5f) return false;
                    p.RoundsBefore = GrenadeCheck.Rounds(ctx.World, man, p.Mount);
                    p.GrenadeStep = GrenadeThrowing;
                    p.StepSince = (SimInstant)ctx.Now;
                    ws.Reissue = 1;
                    return false;
                }
                case GrenadeThrowing:
                {
                    if (!ThrowerLive(ref p, in ctx, out var man) || ctx.Now - (double)p.StepSince > ThrowTimeoutSeconds) { p.GrenadeStep = GrenadeDone; return true; }
                    if (GrenadeCheck.Rounds(ctx.World, man, p.Mount) >= p.RoundsBefore) return false;
                    p.BangAt = (SimInstant)(ctx.Now + p.Fuze + Vector3.Distance(p.ThrowFrom, p.Aim) / ThrowSpeed);
                    p.GrenadeStep = GrenadeThrown;
                    ws.Reissue = 1;   // #2 holds again
                    return false;
                }
                case GrenadeThrown:
                    if (ctx.Now < (double)p.BangAt + AfterBangSeconds) return false;
                    p.GrenadeStep = GrenadeDone;
                    return true;
                default:
                    return true;
            }
        }

        /// <summary>CB-68 / CB-70 — #2 (the second live man by rank) throws when he carries a fragmentation grenade, else the first who does; the aim is the
        /// entry bay's floor, thrown from <see cref="ThrowBackMetres"/> back on the squad's side; false when nobody carries one or a friend would be hurt.</summary>
        private static bool Decide(ref TrenchClearParams p, in SquadPlayContext ctx)
        {
            if (p.BayCount == 0) return false;
            int slot = -1, mount = -1;
            Fdp.Toolkit.Tkb.Domain.WarheadDto warhead = null!;
            for (int pass = 0; pass < 2 && slot < 0; pass++)
                for (int i = 0; i < ctx.Roster.Count && slot < 0; i++)
                {
                    if (!ctx.Live(i, out var m) || (pass == 0 && RankOf(in ctx, i) != 1)) continue;
                    if (GrenadeCheck.Carried(ctx.World, m, RoomGrenadeKind.Fragmentation, out mount, out _, out warhead)) slot = i;
                }
            if (slot < 0) return false;
            var aim = p.Bay(0) + new Vector3(0f, 0f, 0.3f);
            var centre = ctx.Centre(TrenchClearManeuver.ElementFile, out bool any);
            if (!any) return false;
            var back = new Vector2(centre.X - aim.X, centre.Y - aim.Y);
            back = back.LengthSquared() > 1e-4f ? Vector2.Normalize(back) : Vector2.UnitX;
            ctx.Live(slot, out var thrower);
            var from = new Vector3(aim.X + back.X * ThrowBackMetres, aim.Y + back.Y * ThrowBackMetres, ctx.At(thrower).Z);
            Span<Vector3> men = stackalloc Vector3[Fdp.Core.CommandHierarchy.UnitRoster.Capacity];
            int n = 0;
            for (int i = 0; i < ctx.Roster.Count && n < men.Length; i++)
                if (ctx.Live(i, out var m)) men[n++] = i == slot ? from : ctx.At(m);   // where each will stand at the bang (the file holds)
            var query = Fdp.Toolkit.World.WorldQuery.Of(ctx.World);
            var scratch = new System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>();
            if (!GrenadeCheck.SafeFor(query, warhead, aim, men[..n], scratch)) return false;
            p.Thrower = (sbyte)slot;
            p.Mount = (byte)mount;
            p.Aim = aim;
            p.ThrowFrom = from;
            p.Fuze = warhead.FuzeDelayS > 0f ? warhead.FuzeDelayS : 1.5f;
            return true;
        }

        /// <summary>⭐ APPROACH — true once the file is at the trench (its centre within <see cref="ApproachArrivedMetres"/> of the line
        /// <see cref="ThrowBackMetres"/> short of the entry bay, on the squad's side) or the approach has run past its timeout; until then the file goes there.</summary>
        private static bool Approached(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (p.BayCount == 0) return true;
            var centre = ctx.Centre(TrenchClearManeuver.ElementFile, out bool any);
            if (!any) return true;
            if (p.Approaching == 0 && p.ApproachSince == default)
            {
                var bay = p.Bay(0);
                var back = Flat2(centre - bay);
                p.ApproachAt = new Vector3(bay.X + back.X * ThrowBackMetres, bay.Y + back.Y * ThrowBackMetres, centre.Z);
                p.ApproachSide = new Vector3(-back.Y, back.X, 0f);
                p.ApproachSince = (SimInstant)ctx.Now;
                if (Flat(centre - p.ApproachAt) <= ApproachArrivedMetres) return true;   // already there
                p.Approaching = 1;
                ws.Reissue = 1;
                return false;
            }
            if (p.Approaching == 0) return true;
            if (Flat(centre - p.ApproachAt) > ApproachArrivedMetres && ctx.Now - (double)p.ApproachSince < ApproachTimeoutSeconds) return false;
            p.Approaching = 0;
            ws.Reissue = 1;
            return true;
        }

        private static int LiveCount(in SquadPlayContext ctx)
        {
            int n = 0;
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Live(i, out _)) n++;
            return n;
        }

        private static bool ThrowerLive(ref TrenchClearParams p, in SquadPlayContext ctx, out Entity man)
        {
            man = Entity.Null;
            return p.Thrower >= 0 && ctx.Live(p.Thrower, out man);
        }

        /// <summary>⭐ A man is IN the trench when he holds a fighting position in it (<see cref="Fdp.Toolkit.Terrain.FightingPositionOccupant"/>, its depth past
        /// <see cref="InTrenchDepthMetres"/>) — the replicated marker, the scenario's own "in" (redIn). ⛔ WAS a feet-height test against the bays (0.6 m) — 📐 live on
        /// front-trench-clear a man on the ground beside a 1 m trench passed it, and the play asked the trench graph from outside the trench.</summary>
        /// <summary>⭐ Sets <see cref="TrenchClearParams.GotIn"/> for every live man now holding a fighting position; true when a bit was newly set. No allocation.</summary>
        private static bool NoteGotIn(ref TrenchClearParams p, in SquadPlayContext ctx)
        {
            bool any = false;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
            {
                if ((p.GotIn & (1 << i)) != 0 || !ctx.Live(i, out var m) || !InFightingPosition(ctx.World, m)) continue;
                p.GotIn |= (ushort)(1 << i);
                any = true;
            }
            return any;
        }

        /// <summary>⭐ Whether the man has got into the trench (<see cref="TrenchClearParams.GotIn"/>, or a fighting position now).</summary>
        private static bool GotIn(ref TrenchClearParams p, in SquadPlayContext ctx, int member, Entity man)
            => member < 16 && (p.GotIn & (1 << member)) != 0 || InFightingPosition(ctx.World, man);

        public static bool InFightingPosition(EntityRepository world, Entity man)
            => !man.IsNull && world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()
               && world.HasComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(man)
               && world.GetComponentRO<Fdp.Toolkit.Terrain.FightingPositionOccupant>(man).Depth > InTrenchDepthMetres;

        /// <summary>⭐ Stage B (Trench Fighting §4, CE-13043) — one step of the file's clear, corner by corner. Every corner comes from an EQS ask
        /// (<see cref="TrenchAhead"/>, the trench graph on the SimHost node) — the brain never reads the terrain (R-4405).</summary>
        private static void InTrench(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (NoteGotIn(ref p, in ctx)) ws.Reissue = 1;   // ⭐ a man who just climbed in leaves his bay for his place in the file
            if (p.Step == StepCleared) return;
            var lead = SquadManeuverRunner.FirstLive(in ctx);
            if (lead.IsNull) return;
            var at = ctx.At(lead);
            if (p.Step != StepAsk && ctx.Now - (double)p.StepAt > StepTimeoutSeconds) { Next(ref p, ref ws, in ctx, StepAsk); return; }   // stuck: ask again from here
            switch (p.Step)
            {
                case StepAsk:
                {
                    if (p.Corners == 0 && !InFightingPosition(ctx.World, lead)) return;   // ⭐ the first ask only from INSIDE: outside the trench it has no answer
                    if (p.Corners == 0 && p.Toward == default) p.Toward = ws.ThreatPoint;
                    if (!SquadManeuverRunner.AskTerrainAll(ref ws, in ctx, TrenchAhead.BlueprintId, CornerSite, AheadMetres, lead, p.Toward, out var answer)) return;
                    var span = answer.GetSpanRO();
                    if (!PickCorner(ref p, span[..Math.Clamp(answer.Count, 0, span.Length)], at)) { Next(ref p, ref ws, in ctx, StepCleared); return; }
                    p.Behind = at;
                    Next(ref p, ref ws, in ctx, StepAskBack);   // the heading of the leg he came by, from the trench graph
                    return;
                }
                case StepAskBack:
                {
                    // ⭐ the hold point ON the leg he came by (the trench's own line), even when he stands nearer the corner (he steps back). ⛔ WAS back along
                    //   the line from HIM to the corner — 📐 logged on front-trench-clear: #1 1.2 m off the centre line, 9 m along that skew ended 2.3 m off
                    //   the trench and he climbed out and walked the top to it
                    float reach = Flat(p.Corner - at) + 3f;
                    if (!SquadManeuverRunner.AskTerrainAll(ref ws, in ctx, TrenchCornersNear.BlueprintId, BackSite, reach, lead, p.Corner, out var near)) return;
                    var span = near.GetSpanRO();
                    BackLeg(ref p, span[..Math.Clamp(near.Count, 0, span.Length)], at);
                    p.HoldAt = AlongBack(ref p, HoldShort(ref p));
                    Next(ref p, ref ws, in ctx, StepToCorner);
                    return;
                }
                case StepToCorner:
                    if (Flat(at - p.HoldAt) > 1.2f) return;
                    Next(ref p, ref ws, in ctx, StepHold);   // ⭐ an END too: its last bay is grenaded and entered like any corner
                    return;
                case StepHold:
                {
                    byte corner = DecideCorner(ref p, in ctx);
                    if (corner == CornerThrow) { p.GrenadeStep = GrenadeToThrow; p.StepSince = (SimInstant)ctx.Now; Next(ref p, ref ws, in ctx, StepCornerGrenade); }
                    else if (corner == CornerSkip) Next(ref p, ref ws, in ctx, StepRound);   // no grenade, or the throw would hurt a friend where he stands in the file
                    // ⭐ CornerWait: a squad mate is NOW within the burst (a late man walking the boards past the corner to the file) — hold until he is clear
                    return;
                }
                case StepCornerGrenade:
                    if (Grenade(ref p, ref ws, in ctx)) Next(ref p, ref ws, in ctx, StepRound);
                    return;
                case StepRound:
                    if (Flat(at - (p.Corner + p.Leg * RoundMetres)) > 1.5f) return;
                    if (p.AtEnd != 0) { Next(ref p, ref ws, in ctx, StepCleared); return; }   // ⭐ at the trench's END itself: the line is held
                    if (p.Branch != default && p.RearGuard < 0) RearGuardFor(ref p, in ctx);   // ⭐ past a junction: its rear guard stays, facing the branch
                    p.PrevCorner = p.Corner; p.PrevBack = p.Back;   // the stack behind the NEXT hold may run back round this corner
                    p.Corners++;
                    p.Toward = at + p.Leg * AheadMetres;   // on along the leg he turned onto
                    Next(ref p, ref ws, in ctx, p.Corners >= MaxCorners ? StepCleared : StepAsk);
                    return;
            }
        }

        /// <summary>⭐ The rear guard's arc down the branch (degrees either side).</summary>
        public const float RearGuardArcHalfWidth = 30f;

        /// <summary>⭐ The junction's rear guard: the file's LAST live man (never #1, never the thrower), left on the junction facing the branch.</summary>
        private static void RearGuardFor(ref TrenchClearParams p, in SquadPlayContext ctx)
        {
            int last = -1, rank = -1;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var gm) || i == p.Thrower || !GotIn(ref p, in ctx, i, gm)) continue;   // ⭐ a man IN the trench (📐 J2: the last by file stood on the surface)
                int r = FileRank(ref p, in ctx, i);
                if (r > 0 && r > rank) { rank = r; last = i; }
            }
            if (last < 0) return;
            p.RearGuard = (sbyte)last;
            p.JunctionAt = p.Corner;
        }

        /// <summary>The file's stack spacing behind #1 on the leg (m), and the most a stack runs back past the hold (m).</summary>
        public const float StackMetres = 1.5f, StackMaxMetres = 7f;

        /// <summary>⭐ Where the man of rank <paramref name="rank"/> stands behind the hold point, on the leg the file came by (rank 0 = the hold itself).</summary>
        public static Vector3 StackPoint(ref TrenchClearParams p, int rank)
            => rank <= 0 ? p.HoldAt : AlongBack(ref p, HoldShort(ref p) + MathF.Min(1f + StackMetres * (rank - 1), StackMaxMetres));

        /// <summary>
        /// ⭐ <c>CE-13049</c> — how far short of the corner #1 holds: <see cref="HoldShortMetres"/>, but on a leg too short for it AND the foremost bomber behind him
        /// (the leg from the corner the file last rounded), 2.5 m short of that corner instead — both of them stand ON the leg, with a throw down it. 📐 front-trench-junction (J1):
        /// the 9 m leg into the junction put #1 on the previous bend and the bomber's stack point round it — no throw down the leg, the junction passed ungrenaded.
        /// The earth round the corner shields them from their own burst (CE-13042); the throw's own check (<c>GrenadeCheck.SafeFor</c>) still decides.
        /// </summary>
        public static float HoldShort(ref TrenchClearParams p)
        {
            if (p.PrevBack == default) return HoldShortMetres;
            var toPrev = p.PrevCorner - p.Corner; toPrev.Z = 0f;
            float leg = Vector3.Dot(toPrev, p.Back);
            return leg > 4f && leg < HoldShortMetres + 2.5f ? leg - 2.5f : HoldShortMetres;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — the point <paramref name="metres"/> back from the corner ALONG THE TRENCH: on the leg the file came by, and past the corner it last
        /// rounded, on round it along the leg before (<see cref="TrenchClearParams.PrevCorner"/>). 📐 front-trench-junction (R2): the leg into the junction is 9 m, so
        /// the hold sat on the previous bend and the rear men's stack points ran straight on past it, onto the surface — the Automatic Rifleman climbed out to his.
        /// The first corner (none rounded yet) keeps the straight leg: the file entered on it.
        /// </summary>
        public static Vector3 AlongBack(ref TrenchClearParams p, float metres)
        {
            if (p.PrevBack != default)
            {
                var toPrev = p.PrevCorner - p.Corner; toPrev.Z = 0f;
                float leg = Vector3.Dot(toPrev, p.Back);
                if (leg > 0.5f && metres > leg) return p.PrevCorner + p.PrevBack * (metres - leg);
            }
            return p.Corner + p.Back * metres;
        }

        private static void Next(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx, byte step)
        {
            p.Step = step;
            p.StepAt = (SimInstant)ctx.Now;
            ws.Reissue = 1;
        }

        /// <summary>⭐ The nearest vertex ahead (the highest score, R-3) at least a metre off #1, and the leg he turns onto there: not the one back toward
        /// him, the one most toward where he is going. An END ⇒ he goes to it and the clear is done. No allocation.</summary>
        public static bool PickCorner(ref TrenchClearParams p, ReadOnlySpan<EqsResult> answers, Vector3 lead)
        {
            int best = -1;
            for (int i = 0; i < answers.Length; i++)
            {
                var v = new Vector3(answers[i].PositionX, answers[i].PositionY, answers[i].PositionZ);
                if (Flat(v - lead) < 1f) continue;
                if (best < 0 || answers[i].Score > answers[best].Score) best = i;
            }
            if (best < 0) return false;
            var corner = new Vector3(answers[best].PositionX, answers[best].PositionY, answers[best].PositionZ);
            var back = Flat2(lead - corner);
            var on = Flat2(p.Toward - corner);
            int leg = -1; float bestDot = float.MinValue;
            p.Back = back;   // until the back-leg ask answers (StepAskBack): toward him
            for (int i = 0; i < answers.Length; i++)
            {
                if (Flat(new Vector3(answers[i].PositionX, answers[i].PositionY, answers[i].PositionZ) - corner) > 0.75f) continue;
                var h = Fdp.Toolkit.Terrain.TrenchSections.DecodeHeading(answers[i].SignatureToken);
                var hv = new Vector3(h.X, h.Y, 0f);
                if (Vector3.Dot(hv, back) > 0.7f) continue;   // the leg he came by (TrenchAhead does not answer it — StepAskBack does)
                float d = Vector3.Dot(hv, on);
                if (d > bestDot) { bestDot = d; leg = i; }
            }
            answers[best].TryGetKind(out var kind);
            // ⭐ a JUNCTION: the branch is the other leg on (neither the one he came by nor the one taken) — grenaded first, then a rear guard faces it
            p.Branch = default;
            if (kind == CoverKind.TrenchJunction && leg >= 0)
            {
                float least = float.MaxValue;
                for (int i = 0; i < answers.Length; i++)
                {
                    if (i == leg || Flat(new Vector3(answers[i].PositionX, answers[i].PositionY, answers[i].PositionZ) - corner) > 0.75f) continue;
                    var h = Fdp.Toolkit.Terrain.TrenchSections.DecodeHeading(answers[i].SignatureToken);
                    var hv = new Vector3(h.X, h.Y, 0f);
                    if (Vector3.Dot(hv, back) > 0.7f) continue;
                    float d = Vector3.Dot(hv, on);
                    if (d < least) { least = d; p.Branch = hv; }
                }
            }
            p.Corner = corner;
            p.AtEnd = kind == CoverKind.TrenchEnd || leg < 0 ? (byte)1 : (byte)0;
            if (leg >= 0) { var h = Fdp.Toolkit.Terrain.TrenchSections.DecodeHeading(answers[leg].SignatureToken); p.Leg = new Vector3(h.X, h.Y, 0f); }
            else p.Leg = default;
            return true;
        }

        /// <summary>⭐ The leg he came by, from a <see cref="TrenchCornersNear"/> answer: at the corner's vertex, the leg whose heading points most toward him. No answer
        /// there (he stands at the vertex itself) keeps the heading toward him. No allocation.</summary>
        public static void BackLeg(ref TrenchClearParams p, ReadOnlySpan<EqsResult> answers, Vector3 lead)
        {
            var toward = Flat2(lead - p.Corner);
            float best = 0.3f;
            for (int i = 0; i < answers.Length; i++)
            {
                if (Flat(new Vector3(answers[i].PositionX, answers[i].PositionY, answers[i].PositionZ) - p.Corner) > 0.75f) continue;
                var h = Fdp.Toolkit.Terrain.TrenchSections.DecodeHeading(answers[i].SignatureToken);
                var hv = new Vector3(h.X, h.Y, 0f);
                float d = Vector3.Dot(hv, toward);
                if (d > best) { best = d; p.Back = hv; }
            }
        }

        /// <summary>⭐ HoldAtCorner → Grenade (Trench Fighting §4, CB-67…70): EVERY corner — #2 throws a FRAGMENTATION grenade (the backend note: a stun round a shallow bend stuns the file) from where he stands
        /// behind #1, aimed <see cref="RoundMetres"/> down the leg — if it spares every friend (the earth counted since CE-13042).</summary>
        /// <summary>What <see cref="DecideCorner"/> answers: throw · go round without a grenade · hold, a friend is in the burst now.</summary>
        public const byte CornerSkip = 0, CornerThrow = 1, CornerWait = 2;

        private static byte DecideCorner(ref TrenchClearParams p, in SquadPlayContext ctx)
        {
            // ⭐ every corner is grenaded before it is rounded (the drill: "bomb every bay and corner"; the realism steer row 1) — a corner seen to be empty
            //   is still blind round its bend, so the known contacts do not decide it; only no grenade, or a throw that would hurt a friend, skips it
            // ⭐⭐ CE-13049 — a trench is ONE MAN WIDE (as the defence's CE-13358 untangle): the thrower is the grenade carrier FOREMOST in the file and he
            //   throws FROM HIS OWN STACK POINT — nobody walks past anybody. 📐 front-trench-clear (traced, after CE-2636 let men walk the boards): the
            //   first Grenadier ran dry after the entry and two corners; the second, at the file's tail, was sent to #2's stack point past four men, never got
            //   there, and the step gave up after 30 s ⇒ #1 rounded the third corner ungrenaded. ⭐ The farthest stack point is 16 m back from the corner, the
            //   aim 3 m round it: inside an M67's 25 m. #1 leads and never throws. (⛔ was: the carrier NEAREST #2's stack point, sent there.)
            int slot = -1, mount = -1, foremost = int.MaxValue;
            Fdp.Toolkit.Tkb.Domain.WarheadDto warhead = null!;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) continue;
                int rank = FileRank(ref p, in ctx, i);
                if (rank == 0 || rank >= foremost) continue;
                // ⭐ only a man IN the trench throws round its corner: 📐 front-trench-junction (traced) — the B Grenadier stood on the surface 8 m off the
                //   trench (his team never got in), was chosen, and the step waited its 30 s for him at every corner until the file timed out
                if (!GotIn(ref p, in ctx, i, m)) continue;
                if (!GrenadeCheck.Carried(ctx.World, m, RoomGrenadeKind.Fragmentation, out int mi, out _, out var wh)) continue;
                foremost = rank; slot = i; mount = mi; warhead = wh;
            }
            if (slot < 0) return CornerSkip;
            var from = StackPoint(ref p, foremost);
            // an END (no leg on): the end bay itself; a JUNCTION: down the branch first (the leg taken is covered by #1, the branch is blind to the file)
            var aim = p.Corner + (p.Branch != default ? p.Branch : p.Leg) * RoundMetres + new Vector3(0f, 0f, 0.3f);
            // ⭐ where every man WILL stand at the bang — his stack point on the leg (as the room drill judges by its stack points), never where he happens
            //   to be: 📐 some of the file were still crowding the entry near the corner
            Span<Vector3> men = stackalloc Vector3[Fdp.Core.CommandHierarchy.UnitRoster.Capacity];
            int n = 0;
            for (int i = 0; i < ctx.Roster.Count && n < men.Length; i++)
                if (ctx.Live(i, out _)) men[n++] = i == slot ? from : StackPoint(ref p, FileRank(ref p, in ctx, i));
            var query = Fdp.Toolkit.World.WorldQuery.Of(ctx.World);
            var scratch = new System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>();
            if (!GrenadeCheck.SafeFor(query, warhead, aim, men[..n], scratch)) return CornerSkip;
            // ⭐⭐ CE-13049 — and where every man IS now: 📐 front-trench-clear (traced) — a man who climbed in late at the entry bay walked the boards past the
            //   corner toward the file and stood 2.9 m from the aim at the throw, judged only at his stack point (R3). A friend in the burst now ⇒ hold
            n = 0;
            for (int i = 0; i < ctx.Roster.Count && n < men.Length; i++)
                if (ctx.Live(i, out var now)) men[n++] = ctx.At(now);
            if (!GrenadeCheck.SafeFor(query, warhead, aim, men[..n], scratch)) return CornerWait;
            p.Thrower = (sbyte)slot; p.Mount = (byte)mount; p.Aim = aim; p.ThrowFrom = from;
            p.Fuze = warhead.FuzeDelayS > 0f ? warhead.FuzeDelayS : 1.5f;
            return CornerThrow;
        }

        private static Vector3 Flat2(Vector3 d) { d.Z = 0f; return d.LengthSquared() > 1e-6f ? Vector3.Normalize(d) : Vector3.UnitX; }

        /// <summary>The member's place among the live men by roster order (0 = #1).</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — the man's place in the FILE (0 = #1, the lead): the lead as by roster, then the BOMBING PARTY (<see cref="TrenchClearParams.Bombers"/>,
        /// by roster), then the rest. 📐 front-trench-junction: by roster alone the Grenadiers stood mid-file — once the stack ran round a short leg's bend
        /// (<see cref="AlongBack"/>) the foremost carrier's stack point lay round it, no throw down the leg, and the file passed the junction ungrenaded (J1).
        /// The bombers right behind the lead is the drill (they throw, the lead covers). No allocation.
        /// </summary>
        private static int FileRank(ref TrenchClearParams p, in SquadPlayContext ctx, int member)
        {
            int rank = RankOf(in ctx, member);
            if (rank == 0) return 0;
            bool bomber = member < 16 && (p.Bombers & (1 << member)) != 0;
            int ahead = 0;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (i == member || !ctx.Live(i, out _) || RankOf(in ctx, i) == 0) continue;
                bool b = i < 16 && (p.Bombers & (1 << i)) != 0;
                if ((b && !bomber) || (b == bomber && i < member)) ahead++;
            }
            return 1 + ahead;
        }

        private static int RankOf(in SquadPlayContext ctx, int member)
        {
            int rank = 0;
            for (int i = 0; i < member && i < ctx.Roster.Count; i++) if (ctx.Live(i, out _)) rank++;
            return rank;
        }

        /// <summary>⭐ The threat as the attack names it (the target, pooled or where it stands), else the squad's top identified contact.</summary>
        private static bool Threat(ref TrenchClearParams p, in SquadPlayContext ctx, out Vector3 at, out long id)
        {
            at = default; id = 0;
            if (p.TargetId != 0 && SquadManeuverRunner.TopContact(in ctx, p.TargetId, out var c) && c.EntityId == p.TargetId)
            { at = new Vector3(c.PositionX, c.PositionY, c.PositionZ); id = c.EntityId; return true; }
            if (p.TargetId != 0)
            {
                var target = new Entity((ulong)p.TargetId);
                if (ctx.World.IsAlive(target) && ctx.World.HasComponent<SimTransform>(target))
                { at = ctx.World.GetComponentRO<SimTransform>(target).Position; id = p.TargetId; return true; }
            }
            if (!SquadManeuverRunner.TopContact(in ctx, 0, out var top)) return false;
            at = new Vector3(top.PositionX, top.PositionY, top.PositionZ); id = top.EntityId;
            return true;
        }

        private static float Flat(Vector3 d) { d.Z = 0f; return d.Length(); }
    }
}
