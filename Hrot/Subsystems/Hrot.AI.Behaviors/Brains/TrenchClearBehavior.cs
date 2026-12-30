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
        /// <summary>How far round the threat (m) a bay is its trench.</summary>
        public const float BaySearchMetres = 20f;
        /// <summary>⭐ How far back (m) from the bay #2 throws from: an M67 is ~5 m lethal (<see cref="GrenadeRules.LethalRadius"/>), so the friend check passes
        /// without counting the trench wall — ⛔ not a stand-in for CE-13042 (the earth counted): when it lands he may throw from the lip.</summary>
        public const float ThrowBackMetres = 8f;
        /// <summary>#2 is at his throwing point within this (m).</summary>
        public const float ThrowArrivalMetres = 1.5f;
        /// <summary>A man is IN the trench when his feet are this close (m) above a bay's floor and he is within a bay's radius of it.</summary>
        public const float InBayHeight = 0.6f, InBayMetres = 1.5f;
        public const double ToThrowTimeoutSeconds = 30.0, ThrowTimeoutSeconds = 8.0, AfterBangSeconds = 0.5, FindTimeoutSeconds = 10.0;
        /// <summary>The grenade's thrown speed (m/s), for its flight time (the room drill's).</summary>
        public const float ThrowSpeed = 12f;

        public const byte GrenadeUndecided = 0, GrenadeToThrow = 1, GrenadeThrowing = 2, GrenadeThrown = 3, GrenadeDone = 4;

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
            p.BayCount = 0; p.NoTrench = 0; p.GrenadeStep = GrenadeUndecided; p.Thrower = -1;
            return SquadManeuverRunner.AnyLive(in ctx) ? PlayStart.Go : PlayStart.Fail;
        }

        public unsafe void Update(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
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

        /// <summary>⭐ The bays the file takes: the one nearest the squad is the ENTRY bay, then the next nearest it, each a bay's spacing from those
        /// already taken (a man per bay). No allocation.</summary>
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
            return NodeStatus.Running;                         // ⏳ stage B (CE-13043) clears it; until then the file holds the bays it took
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
            return phase == TrenchClearManeuver.PhaseEntering && AnyInTrench(ref p, in ctx);
        }

        public void BeginIssue(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref TrenchClearParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            float speed = p.Speed > 0f ? p.Speed : 3f;
            ushort phase = ctx.Squad.PhaseId;
            int rank = RankOf(in ctx, member);
            byte role = rank == 0 ? TrenchClearManeuver.RoleLead : member == p.Thrower ? TrenchClearManeuver.RoleThrower : TrenchClearManeuver.RoleFile;
            if (phase == TrenchClearManeuver.PhaseGrenade && member == p.Thrower)
            {
                if (p.GrenadeStep == GrenadeToThrow)
                    return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = p.ThrowFrom, Speed = speed, RoleId = role, ArrivalRadius = ThrowArrivalMetres };
                if (p.GrenadeStep == GrenadeThrowing)
                    return new MemberOrder { Kind = MemberOrderKind.FireAtPoint, Point = p.Aim, Mount = p.Mount, Rounds = 1, RoleId = role, Speed = speed };
            }
            if ((phase == TrenchClearManeuver.PhaseEntering || phase == TrenchClearManeuver.PhaseInTrench) && p.BayCount > 0)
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

        private static bool ThrowerLive(ref TrenchClearParams p, in SquadPlayContext ctx, out Entity man)
        {
            man = Entity.Null;
            return p.Thrower >= 0 && ctx.Live(p.Thrower, out man);
        }

        /// <summary>A live man of the file stands in a bay: his feet on a bay's floor, within a bay's radius of it.</summary>
        private static bool AnyInTrench(ref TrenchClearParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) continue;
                var at = ctx.At(m);
                for (int k = 0; k < p.BayCount; k++)
                {
                    var bay = p.Bay(k);
                    if (MathF.Abs(at.Z - bay.Z) <= InBayHeight && Flat(at - bay) <= InBayMetres) return true;
                }
            }
            return false;
        }

        /// <summary>The member's place among the live men by roster order (0 = #1).</summary>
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
