using System;
using Fdp.Toolkit.Terrain;
using System.Numerics;
using System.Runtime.InteropServices;
using CarKinem.Formation;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2123</c> S3 — a squad march (resolved from <see cref="SquadMarchParamsJsonDto"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SquadMarchParams
    {
        public Vector3 Objective;
        /// <summary><see cref="SquadMarchManeuver.ShapeFile"/> / <c>ShapeWedge</c> / <c>ShapeLine</c>.</summary>
        public byte Shape;
        public float Spacing;
        public float Speed;
        public float ArrivalRadius;
        public float MaxLagMetres;
        /// <summary>⭐ <c>CE-2159</c> X-a — 1 = the march owns the commander's danger-area sensor to <see cref="Objective"/>.</summary>
        public byte DangerAreas;
        /// <summary>⭐ <c>CE-2161</c> — 1 = the danger-area sensor also asks for OPEN GROUND (CE-3081 A5), so D3 can choose Bound.</summary>
        public byte OpenGround;
        /// <summary>⭐ <c>CE-13017</c> — &gt; 0: a lead that stops making progress within this distance of the objective has ARRIVED (the point
        /// itself is not walkable from here — 📐 front-trench-exit: the defended point lies on a trench's floor, inside the V, which no plain move
        /// enters), so the march ends instead of handing the lead on. ⛔ 0: the old rule — only <see cref="ArrivalRadius"/> arrives.</summary>
        public float NearEnoughMetres;
    }

    /// <summary>
    /// ⭐ <c>CE-2123</c> S3 — the squad MARCHES to a point on the commander: the lead walks there, the others keep their File / Wedge /
    /// Line slot on it, and a member whose slot does not work walks in file on the lead's own trail.
    /// 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §6.1.
    /// </summary>
    public static class SquadMarchBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SquadMarchBlackboard
        {
            public SquadMarchParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.SquadMarch)]
        public static void Resolve(in SquadMarchParamsJsonDto authored, ref SquadMarchBlackboard block, EntityRepository world, Entity self)
        {
            block.Order = new SquadMarchParams
            {
                Objective     = authored.Objective,
                Shape         = authored.Shape is >= SquadMarchManeuver.ShapeFile and <= SquadMarchManeuver.ShapeLine ? (byte)authored.Shape : SquadMarchManeuver.ShapeFile,
                Spacing       = authored.Spacing > 0f ? authored.Spacing : 5f,
                Speed         = authored.Speed > 0f ? authored.Speed : 1.5f,
                ArrivalRadius = authored.ArrivalRadius > 0f ? authored.ArrivalRadius : 5f,
                MaxLagMetres  = authored.MaxLagMetres > 0f ? authored.MaxLagMetres : 10f,
                DangerAreas   = authored.DangerAreas ? (byte)1 : (byte)0,
                OpenGround    = authored.OpenGround ? (byte)1 : (byte)0,
            };
            block.State = default;
        }
[Behavior(BehaviorNames.SquadMarch, Classes = new[] { "InfantrySquad" } /* CE-6558 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.SquadMarchParamsJsonDto), Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.March), Categories = BehaviorCategory.Commander)]   // ⭐ CE-2134

        [BTreeDefinition(BehaviorNames.SquadMarch, Curated = true, Group = "Library/Movement", ParamsType = typeof(SquadMarchBlackboard))]
        public static BTreeBuilder<SquadMarchBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SquadMarchBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref SquadMarchParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.Tick<SquadMarchPlay, SquadMarchParams>(ref p, ref ws, self, world);
    }

    /// <summary>
    /// ⭐ <c>CE-2123</c> S3 — the march as a play over <see cref="SquadMarchManeuver"/>. The runner sends every order at the start,
    /// after a pause and when the lead changes; between those, <see cref="Update"/> re-orders ONE member when its slot has moved
    /// <see cref="ReorderMetres"/> — so the path-request cost follows how far each slot moves, not squad size × ticks.
    /// </summary>
    public unsafe struct SquadMarchPlay : ISquadPlay<SquadMarchParams>
    {
        /// <summary>A follower is re-ordered when its slot is this far from its last order (m).</summary>
        public const float ReorderMetres = 3f;
        /// <summary>No 0.5 m of progress toward its point for this long ⇒ the member walks on file (s).</summary>
        public const float StuckSeconds = 3f;
        public const float ProgressMetres = 0.5f;
        /// <summary>How long a member stays on file before it tries its shape slot again (s).</summary>
        public const float FileSeconds = 10f;
        /// <summary>The heading is the lead's last this-many metres of travel.</summary>
        public const float HeadingLookback = 5f;
        /// <summary>The lead waits for stragglers at most this long, then this long without waiting (s).</summary>
        public const float HaltMaxSeconds = 15f;
        /// <summary>After the lead arrives the march ends when everyone is at its slot, or after this long (s).</summary>
        public const float SettleSeconds = 20f;
        /// <summary>⭐ CE-6605 — the same, for a march that arrived through the works: the file is strung back along a trench / tunnel (5 m apart) and its
        /// men walk on into the far trench's bays (📐 T9: 9 men, ~40 m of tunnel behind the lead at 1.5 m/s). It still ends at once when all are at their bays.</summary>
        public const float WorksSettleSeconds = 60f;
        /// <summary>A lead that gets no 0.5 m closer to the objective for this long hands the lead on (s) — 📐 live: the first lead
        /// picked stood on a spot no move works from (z 9 on <c>test-town</c>) and the whole squad waited behind it.</summary>
        public const float LeadStuckSeconds = 5f;
        /// <summary>⭐ <c>CE-5051</c> — this many leads in a row handed on without having walked at all ⇒ the objective has no way to it: the
        /// march fails (a squad stands together, so three men who cannot start are the ground, not the man).</summary>
        public const int NoWayLeadsToFail = 3;
        /// <summary>⭐ <c>CE-2159</c> (§6.1b) — a follower more than <see cref="CatchUpLagMetres"/> behind its slot is sent this much faster
        /// than the march: a slot on the lead's trail moves at the march speed, so a man sent at that speed never closes the gap and
        /// the lead held for him again and again (📐 live: ~0.3 m/s from a diagonal start).</summary>
        public const float CatchUpFactor = 1.6f;
        public const float CatchUpLagMetres = 4f;

        private static readonly SquadHsmShell s_shell = new(SquadMarchManeuver.BuildTransitionTable(), SquadMarchManeuver.PhaseAborted);
        private static readonly FormationTemplateManager s_templates = new();

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => SquadMarchManeuver.ManeuverKind;
        public ushort StartPhase => SquadMarchManeuver.PhaseMarching;
        public ushort AbortPhase => SquadMarchManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            ws.March = default;
            ws.March.LeadArrivedAt = -1f;
            int lead = PickLead(in p, ref ws.March, in ctx);
            if (lead < 0) return PlayStart.Fail;
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f, 0f);
            // ⭐⭐ CE-6605 (R-4437, narrows R-4406 / CE-13017) — men in fighting positions: FIRST ask whether the objective lies in the works (Works 1 → 2 → 3 / 4 in
            //   Update); only when it does not, or no way there keeps to the works, does the squad go out over the lip together (SendOut, as ruled).
            if (AnyInHole(in ctx)) { ws.March.LeadPlusOne = 0; ws.March.Works = 1; ws.March.WorksSince = 0f; return PlayStart.Go; }
            TakeLead(ref ws, in ctx, lead, 0f, in p);
            return PlayStart.Go;
        }

        /// <summary>⭐ <c>CE-13017</c> — how far past his fighting position (m, flat) a man is sent when the march begins: over the lip, onto the ground beside it.</summary>
        public const float OutMetres = 2.5f;
        /// <summary>⭐ <c>CE-13017</c> — the march waits this long at most (s) for its men to be out of their fighting positions before it takes its lead.</summary>
        public const float OutSeconds = 18f;
        /// <summary>⭐ <c>CE-13017</c> — a man still in his fighting position this long after the out orders went is sent again (s): his first climb was blocked
        /// by a mate still in the trench, or failed, and the runner held him (CE-2537). 📐 front-trench-exit: four of nine were held in their bays that way.</summary>
        public const float OutResendSeconds = 3f;

        /// <summary>
        /// ⭐⭐ <c>CE-13017</c> (R-4406; 📄 Trench Fighting — leaving is a SQUAD act) — when a march begins, every man of it standing in a fighting position is sent OUT
        /// over its lip toward the objective (the lip that faces it: <see cref="FightingPositionOccupant.LipFacing"/> or its opposite), <see cref="OutMetres"/> onto the
        /// ground beside it — all on the same frame, so the squad leaves together; the lead is taken (and the slots given) once none is still in one, or after
        /// <see cref="OutSeconds"/>. The orders go out through <see cref="OrderFor"/> (the runner issues every member's order after <c>Start</c>). 📐 front-trench-exit: the wedge, oriented by the lead's first steps EAST along the trench, gave the men in their bays slots on
        /// the trench floor and behind it — their paths ran along the one-man-wide floor, blocked by their mates; four were still in their bays at 125 s.
        /// ⛔ Not a climb on a BLOCKED move (tried and dropped: it sent a man out over the lip under fire) — only at the order, toward where the order goes.
        /// The man's own move may climb: <c>AdvanceTo</c> lets a man in a hole climb (CE-13040). True when anyone was sent.
        /// </summary>
        private static bool SendOut(in SquadMarchParams p, ref MarchMemory march, in SquadPlayContext ctx)
        {
            var w = ctx.World;
            if (!w.IsComponentTypeRegistered<FightingPositionOccupant>()) return false;
            ushort mask = 0;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (ctx.Live(i, out var m) && w.HasComponent<FightingPositionOccupant>(m) && w.GetComponentRO<FightingPositionOccupant>(m).LipFacing.LengthSquared() > 1e-6f)
                    mask |= (ushort)(1 << i);
            march.OutMask = mask;   // the orders themselves go out through OrderFor, the runner's one issue path
            return mask != 0;
        }

        /// <summary>⭐ <c>CE-13017</c> — where a man in a fighting position climbs out to: <see cref="OutMetres"/> past it over the lip that faces the objective.</summary>
        public static Vector3 OutPoint(Vector3 objective, in FightingPositionOccupant hole, int slot = 0)
        {
            var dir = Vector2.Normalize(hole.LipFacing);
            if (dir.X * (objective.X - hole.At.X) + dir.Y * (objective.Y - hole.At.Y) < 0f) dir = -dir;   // the lip toward the objective
            // ⭐ each man his own spot along the lip (slot 0 straight over, then left, right, … OutSpacingMetres apart): 📐 front-trench-exit — two men stood
            //   in ONE bay, were sent to ONE point, and blocked each other's climb for 45 s
            int k = (slot + 1) / 2;
            float side = (slot % 2 == 1 ? -1f : 1f) * k * OutSpacingMetres;
            return new Vector3(hole.At.X + dir.X * OutMetres - dir.Y * side, hole.At.Y + dir.Y * OutMetres + dir.X * side, hole.At.Z + hole.Depth);
        }

        /// <summary>⭐ <c>CE-13017</c> — men climbing out land this far apart along the lip (m).</summary>
        public const float OutSpacingMetres = 1.5f;

        /// <summary>⭐ <c>CE-13017</c> — a man the march sent out (<see cref="MarchMemory.OutMask"/>) still stands in a fighting position.</summary>
        private static bool AnyStillIn(ref MarchMemory march, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if ((march.OutMask & (1 << i)) != 0 && ctx.Live(i, out var m) && ctx.World.HasComponent<FightingPositionOccupant>(m)) return true;
            return false;
        }

        public void Update(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (p.DangerAreas != 0) WatchRoute(in p, in ws, in ctx);
            ref var march = ref ws.March;
            float t = (float)(ctx.Now - ws.StartedAt);
            if (march.Works is 1 or 2) { StepWorks(ref p, ref ws, in ctx, t); return; }   // ⭐ CE-6605 — is the way on through the works?
            if (march.OutMask != 0)
            {
                if (t < OutSeconds && AnyStillIn(ref march, in ctx))   // ⭐ CE-13017 — the squad climbs out together, then marches
                {
                    if (t - march.OutSentAt >= OutResendSeconds) { march.OutSentAt = t; ws.Reissue = 1; }   // the ones still in try again
                    return;
                }
                march.OutMask = 0;
            }
            int lead = march.LeadPlusOne - 1;
            if (lead < 0 || !ctx.Live(lead, out _))
            {
                // the lead fell, or handed the lead on: the next one leads from where IT stands, and every order goes out again
                lead = PickLead(in p, ref march, in ctx);
                if (lead < 0) return;
                TakeLead(ref ws, in ctx, lead, t, in p);
                ws.Reissue = 1;
                return;
            }
            var leadEntity = ctx.Roster.SubordinateEntities[lead];
            var leadAt = ctx.At(leadEntity);
            if (march.Trail.Record(leadAt)) march.LeadWalked += SquadTrail.CrumbMetres;
            float toGo = Flat(p.Objective - leadAt);
            if (march.LeadArrivedAt < 0f && toGo <= p.ArrivalRadius) march.LeadArrivedAt = t;
            if (ws.IssuedPhase != ctx.Squad.PhaseId || ws.Reissue != 0) return;                       // the runner sends everything this tick

            // A lead that makes no progress (not waiting, not there) hands the lead on.
            if (march.LeadHalted != 0 || march.LeadArrivedAt >= 0f || toGo < march.LeadBest - ProgressMetres) { march.LeadBest = MathF.Min(march.LeadBest, toGo); march.LeadProgressAt = t; }
            else if (t - march.LeadProgressAt > LeadStuckSeconds && p.NearEnoughMetres > 0f && toGo <= p.NearEnoughMetres)
            {
                // ⭐ CE-13017 — stuck NEAR ENOUGH: he is there as far as the ground lets him. ⛔ Handing the lead on here is the CE-5051 ratchet in a
                //   form its guard misses (this lead DID walk, to the lip): each new lead stood in a slot behind, the followers were re-slotted
                //   behind him, and 📐 front-trench-exit's squad crept 100 m SOUTH of the trench it was to defend in 85 s.
                march.LeadArrivedAt = t;
            }
            else if (t - march.LeadProgressAt > LeadStuckSeconds)
            {
                // ⭐ CE-5051 — a lead that never walked at all: its move found no way there. NoWayLeads such leads in a row ⇒ the objective is
                //   unreachable and the march FAILS (Outcome). 📐 live (stechovice-battle): the attack position lay on ground no path reaches —
                //   every lead's move failed (FailedUnreachable) within a frame, each hand-over re-sent the followers to slots BEHIND the next
                //   lead, and the squad ratcheted 130 m AWAY from its objective in 150 s
                march.NoWayLeads = march.LeadWalked <= 0f ? (byte)Math.Min(march.NoWayLeads + 1, 255) : (byte)0;
                march.FailedLeads |= (ushort)(1 << lead);
                march.LeadPlusOne = 0;
                return;
            }
            bool silent = SquadLeadership.Silent(ctx.World, ctx.Commander, ctx.Now);                    // ⭐ CE-2125 — no new orders

            var forward = Forward(in p, ref march, leadAt);
            float worstLag = 0f;
            bool allAtSlots = true;
            int rank = 0;
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (i == lead || !ctx.Live(i, out var m)) continue;
                var at = ctx.At(m);
                var ordered = new Vector3(ws.TargetX[i], ws.TargetY[i], ws.TargetZ[i]);

                float d = Flat(ordered - at);
                if (d < march.Best[i] - ProgressMetres) { march.Best[i] = d; march.ProgressAt[i] = t; }
                else if (d > SquadManeuverRunner.MoverArrivalMetres && t - march.ProgressAt[i] > StuckSeconds && march.FileUntil[i] <= t)
                    march.FileUntil[i] = t + FileSeconds;                                               // stuck ⇒ walk on the lead's trail

                bool has = Slot(in p, ref march, leadAt, at, forward, rank, i, t, out var slot);
                // ⭐ CE-6617 (tutorial T13's realism row R1) — a Wedge / Line slot that lies in the WATER while the objective does not (a column
                //   crossing a 4 m bridge: the right-hand slot is beside the deck) files the man on the lead's trail at once; ⛔ before, his move to
                //   the wet slot was a "goal in the water" (MoveToExecutor.MaySwimOf ③) and he waded 2 m into the river until he stuck.
                if (has && ConsiderWater(ref march, i, t, Wet(ctx.World, slot), Wet(ctx.World, p.Objective)))
                    has = Slot(in p, ref march, leadAt, at, forward, rank, i, t, out slot);
                rank++;
                if (!has) continue;                                                                     // file, trail not long enough yet: keep holding
                float lag = Flat(slot - at);
                if (lag > worstLag) worstLag = lag;
                if (lag > SquadManeuverRunner.MoverArrivalMetres) allAtSlots = false;
                if (!silent && Flat(slot - ordered) >= ReorderMetres)
                {
                    if (FilesRoundHull(ctx.World, ref march, i, t, slot) && !Slot(in p, ref march, leadAt, at, forward, rank - 1, i, t, out slot)) continue;
                    SquadManeuverRunner.Move(ctx.World, ctx.Commander, m, slot, FollowerSpeed(in p, lag), SquadManeuverRunner.MoverArrivalMetres,
                        march.Works == 3 ? (byte)1 : (byte)0);   // ⭐ CE-6605 — a re-order in the works keeps to them too
                    Aim(ref ws, i, slot, at, t);
                    march.Reorders++;
                }
            }
            march.AllAtSlots = allAtSlots ? (byte)1 : (byte)0;
            if (silent || march.LeadArrivedAt >= 0f) return;

            // The lead waits for stragglers — at most HaltMaxSeconds, then as long again without waiting.
            if (march.LeadHalted == 0 && worstLag > p.MaxLagMetres && t >= march.HaltsAllowedAt && march.LeadWalked >= p.MaxLagMetres)
            {
                march.LeadHalted = 1; march.HaltSince = t;
                SquadManeuverRunner.Hold(ctx.World, ctx.Commander, leadEntity, leadAt, p.Speed);
                Aim(ref ws, lead, leadAt, leadAt, t);
                march.Reorders++;
            }
            else if (march.LeadHalted != 0 && (worstLag < p.MaxLagMetres * 0.5f || t - march.HaltSince > HaltMaxSeconds))
            {
                if (t - march.HaltSince > HaltMaxSeconds) march.HaltsAllowedAt = t + HaltMaxSeconds;
                march.LeadHalted = 0;
                march.LeadProgressAt = t;
                SquadManeuverRunner.Move(ctx.World, ctx.Commander, leadEntity, p.Objective, p.Speed, p.ArrivalRadius);
                Aim(ref ws, lead, p.Objective, leadAt, t);
                march.Reorders++;
            }
        }

        /// <summary>The commander's danger-area sensor's site (the march's run owns it).</summary>
        public const int DangerSensorSite = 0x21590001;

        /// <summary>
        /// ⭐ <c>CE-2159</c> X-a (Squad Tactics §7.7.6) — the march owns the commander's route sensor (<see cref="DangerRouteWatch"/>, the one
        /// implementation bounding overwatch shares, CE-2462).
        /// </summary>
        private static void WatchRoute(in SquadMarchParams p, in SquadPlayState ws, in SquadPlayContext ctx)
            => DangerRouteWatch.Watch(in ctx, p.Objective, p.OpenGround != 0, ws.Reissue != 0);

        public NodeStatus Outcome(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (!SquadManeuverRunner.AnyLive(in ctx)) return NodeStatus.Failure;
            if (ws.March.NoWayLeads >= NoWayLeadsToFail) return NodeStatus.Failure;   // ⭐ CE-5051 — no way there
            if (ws.March.LeadArrivedAt < 0f) return NodeStatus.Running;
            float t = (float)(ctx.Now - ws.StartedAt);
            float settle = ws.March.Works == 3 ? WorksSettleSeconds : SettleSeconds;   // ⭐ CE-6605 — the file closes up into the far trench's bays from the tunnel behind
            return ws.March.AllAtSlots != 0 || t - ws.March.LeadArrivedAt >= settle ? NodeStatus.Success : NodeStatus.Running;
        }

        public bool PhaseComplete(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            evt = default;
            return false;
        }

        public void BeginIssue(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            float t = (float)(ctx.Now - ws.StartedAt);
            ws.March.Best[member] = float.MaxValue;
            ws.March.ProgressAt[member] = t;
            if (ws.March.OutMask != 0)
            {
                // ⭐ CE-13017 — out of the trench first: a man in a fighting position climbs out over the lip; the others wait for him
                if (member < 16 && (ws.March.OutMask & (1 << member)) != 0 && ctx.Live(member, out var inHole) && ctx.World.HasComponent<FightingPositionOccupant>(inHole))
                    return new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = OutPoint(p.Objective, ctx.World.GetComponentRO<FightingPositionOccupant>(inHole), member % 3),
                                             Speed = p.Speed, ArrivalRadius = 1f, RoleId = SquadMarchManeuver.RoleFollower };
                return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleFollower };
            }
            int lead = ws.March.LeadPlusOne - 1;
            if (member == lead)
                return ws.March.LeadHalted != 0
                    ? new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleLead }
                    : new MemberOrder { Kind = MemberOrderKind.AdvanceTo, Point = p.Objective, Speed = p.Speed, ArrivalRadius = p.ArrivalRadius,
                                        RoleId = SquadMarchManeuver.RoleLead, KeepToWorks = ws.March.Works is 2 or 3 ? (byte)1 : (byte)0 };   // ⭐ CE-6605

            if (ws.March.Works is 1 or 2) return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleFollower };   // ⭐ CE-6605 — wait in the bay while the lead finds the way
            int rank = 0;
            for (int i = 0; i < member; i++) if (i != lead && ctx.Live(i, out _)) rank++;
            if (lead < 0) return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleFollower };
            var leadAt = ctx.At(ctx.Roster.SubordinateEntities[lead]);
            if (!Slot(in p, ref ws.March, leadAt, at, Forward(in p, ref ws.March, leadAt), rank, member, t, out var slot))
                return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleFollower };
            if (FilesRoundHull(ctx.World, ref ws.March, member, t, slot) && !Slot(in p, ref ws.March, leadAt, at, Forward(in p, ref ws.March, leadAt), rank, member, t, out slot))
                return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = SquadMarchManeuver.RoleFollower };
            return new MemberOrder
            {
                Kind = MemberOrderKind.AdvanceTo, Point = slot, Speed = FollowerSpeed(in p, Flat(slot - at)),
                ArrivalRadius = SquadManeuverRunner.MoverArrivalMetres, RoleId = SquadMarchManeuver.RoleFollower,
                KeepToWorks = ws.March.Works == 3 ? (byte)1 : (byte)0,   // ⭐ CE-6605 — in the works: no one climbs out
            };
        }

        /// <summary>⭐ <c>CE-2159</c> (§6.1b) — the follower's asked speed: the march's, or faster while he is behind his slot.</summary>
        public static float FollowerSpeed(in SquadMarchParams p, float lag) => lag > CatchUpLagMetres ? p.Speed * CatchUpFactor : p.Speed;

        /// <summary>⭐ CE-2141 — nothing of its own to drop; the members' orders are released when the commander's RUN ends
        /// (<c>SubordinateOrders</c>), not here: a play inside <c>ReactToContact</c> ends and the next starts in one tick.</summary>
        public void Release(ref SquadPlayState ws, EntityRepository world) { }

        /// <summary>⭐ <c>CE-6605</c> — the EQS site of the works ask (the march's own, a free id beside the defend play's <c>HoleSite</c>).</summary>
        public const int WorksSite = 0x21230021;
        /// <summary>⭐ CE-6605 — the objective is "in the works" when a fighting position lies this close to it (m).</summary>
        public const float WorksReachMetres = 4f;
        /// <summary>⭐ CE-6605 — how far round the objective the works ask gathers bays (m): a squad's frontage, so every follower has one to take (📐 T9 live: with
        /// the 4 m reach only 4 of 9 found a bay, the rest ended strung back in the tunnel). "In the works" still asks a bay within <see cref="WorksReachMetres"/>.</summary>
        public const float WorksBaysMetres = 12f;
        /// <summary>⭐ CE-6605 — the works ask is given up after this long (s): no answer ⇒ over the top, as ruled.</summary>
        public const float WorksAskSeconds = 5f;
        /// <summary>⭐ CE-6605 — the no-climb probe: the lead's move standing this long (s) without failing unreachable is a way through the works.</summary>
        public const float WorksProbeSeconds = 2f;

        /// <summary>⭐ <c>CE-6605</c> — any live member standing in a fighting position (his one view of a hole, R-4405).</summary>
        private static bool AnyInHole(in SquadPlayContext ctx)
        {
            var w = ctx.World;
            if (!w.IsComponentTypeRegistered<FightingPositionOccupant>()) return false;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (ctx.Live(i, out var m) && w.HasComponent<FightingPositionOccupant>(m)) return true;
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6605</c> (R-4437) — the march out of a trench decides HOW it leaves. ① <b>Works 1</b>: the EQS fighting-position ask (the SimHost answers, R-4405 — the
        /// brain never reads the terrain) aimed at the objective: a bay within <see cref="WorksReachMetres"/> ⇒ the objective is IN THE WORKS ⇒ ②; none, or no answer in
        /// <see cref="WorksAskSeconds"/> ⇒ over the top. ② <b>Works 2</b>: the lead walks to it KEPT TO THE WORKS (no climb links in his path); the mover failing it
        /// unreachable ⇒ over the top; standing <see cref="WorksProbeSeconds"/> ⇒ ③ <b>Works 3</b>: everyone in file on his trail, kept to the works. Over the top = CE-13017's
        /// send-out, unchanged. 📐 tutorial T9: a squad sent through a tunnel to the far trench climbed out, the river between, 2 of 9 through.
        /// </summary>
        private static void StepWorks(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx, float t)
        {
            ref var march = ref ws.March;
            if (march.Works == 1)
            {
                var from = Entity.Null;
                for (int i = 0; i < ctx.Roster.Count && from.IsNull; i++)
                    if (ctx.Live(i, out var m) && ctx.World.HasComponent<FightingPositionOccupant>(m)) from = m;
                bool answered = SquadManeuverRunner.AskTerrainAll(ctx.World, ctx.Commander, ref march.WorksSensor, ref march.WorksAnswerTick,
                    Fdp.Toolkit.Spatial.Eqs.FindFightingPositionAtPoint.BlueprintId, WorksSite, WorksBaysMetres, from, p.Objective, out var holes);   // ⭐ the bays AT the objective he reaches without a climb
                if (answered && BayAt(in holes, p.Objective))
                {
                    int lead = PickLead(in p, ref march, in ctx);
                    if (lead < 0) { GoOverTheTop(ref p, ref ws, in ctx, t); return; }
                    march.Works = 2; march.WorksSince = t;
                    var bays = holes.GetSpanRO();   // ⭐ the far trench's bays: the followers' places once the lead is there
                    march.BayCount = 0;
                    for (int i = 0; i < holes.Count && i < bays.Length && march.BayCount < 16; i++)
                        unsafe { march.BayX[march.BayCount] = bays[i].PositionX; march.BayY[march.BayCount] = bays[i].PositionY; march.BayZ[march.BayCount] = bays[i].PositionZ; march.BayCount++; }
                    TakeLead(ref ws, in ctx, lead, t, in p);
                    ws.Reissue = 1;
                }
                else if (answered || t - march.WorksSince >= WorksAskSeconds) GoOverTheTop(ref p, ref ws, in ctx, t);
                return;
            }
            // Works 2 — the probe
            int l = march.LeadPlusOne - 1;
            if (l < 0 || !ctx.Live(l, out var leadEntity)) { GoOverTheTop(ref p, ref ws, in ctx, t); return; }
            if (t - march.WorksSince >= WorksStatusSettleSeconds && LeadFoundNoWay(ctx.World, leadEntity)) { GoOverTheTop(ref p, ref ws, in ctx, t); return; }
            if (t - march.WorksSince >= WorksProbeSeconds) { march.Works = 3; march.WorksSince = t; ws.Reissue = 1; }
        }

        /// <summary>⭐ CE-6605 — the lead's mover found no way (unreachable, or re-planning after one) — read from his <c>NavigationStatus</c> only, the
        /// declared brain-phase read (CE-2439; 📐 the read check refused <c>PostureNodes.FailedUnreachable</c>'s <c>NavigationIntent</c> read on front-trench-exit).</summary>
        private static bool LeadFoundNoWay(EntityRepository world, Entity lead)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationStatus>() || !world.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(lead)) return false;
            ref readonly var s = ref world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(lead);
            return s.Result == Fdp.Toolkit.Navigation.NavigationResult.FailedUnreachable
                || (s.Result == Fdp.Toolkit.Navigation.NavigationResult.InProgress && s.ReplanCount > 0);
        }

        /// <summary>⭐ CE-6605 — the probe's status is read only after this long (s): the lead's NEW move has replaced whatever status his last one left.</summary>
        public const float WorksStatusSettleSeconds = 0.5f;

        /// <summary>⭐ CE-6605 — a bay of the answer lies within <see cref="WorksReachMetres"/> of the objective (flat). 📐 front-trench-exit: the ask answers the bays
        /// round the ASKER too (the man in the trench), so "any answer" read every march out of a trench as in the works and nobody climbed out.</summary>
        private static bool BayAt(in Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer holes, Vector3 objective)
        {
            var span = holes.GetSpanRO();
            for (int i = 0; i < holes.Count && i < span.Length; i++)
            {
                var r = span[i];
                float dx = r.PositionX - objective.X, dy = r.PositionY - objective.Y;
                if (dx * dx + dy * dy <= WorksReachMetres * WorksReachMetres) return true;
            }
            return false;
        }

        /// <summary>⭐ CE-6605 — the way on leaves the works: CE-13017's send-out, as ruled (R-4406).</summary>
        private static void GoOverTheTop(ref SquadMarchParams p, ref SquadPlayState ws, in SquadPlayContext ctx, float t)
        {
            ws.March.Works = 4; ws.March.WorksSince = t; ws.March.LeadPlusOne = 0;
            if (SendOut(in p, ref ws.March, in ctx)) ws.March.OutSentAt = t;
            ws.Reissue = 1;
        }

        /// <summary>
        /// The next lead: the live member NEAREST the objective (the one in front — a point man, not the leader), skipping those that
        /// already failed as lead; when every live member has failed, the slate is wiped and they get another turn. −1 = nobody alive.
        /// </summary>
        public static int PickLead(in SquadMarchParams p, ref MarchMemory march, in SquadPlayContext ctx)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < ctx.Roster.Count; i++)
                {
                    if ((march.FailedLeads & (1 << i)) != 0 || !ctx.Live(i, out var m)) continue;
                    float d = Flat(p.Objective - ctx.At(m));
                    if (d < bestD) { bestD = d; best = i; }
                }
                if (best >= 0) return best;
                march.FailedLeads = 0;
            }
            return -1;
        }

        /// <summary><paramref name="lead"/> leads from where it stands: a fresh trail (the old one may not join its position by a
        /// walkable line), no waiting yet.</summary>
        private static void TakeLead(ref SquadPlayState ws, in SquadPlayContext ctx, int lead, float t, in SquadMarchParams p)
        {
            ref var march = ref ws.March;
            var at = ctx.At(ctx.Roster.SubordinateEntities[lead]);
            march.LeadPlusOne = (byte)(lead + 1);
            march.LeadHalted = 0;
            march.LeadWalked = 0f;
            march.LeadBest = Flat(p.Objective - at);
            march.LeadProgressAt = t;
            march.Trail.Reset(at);
        }

        /// <summary>
        /// Follower <paramref name="rank"/>'s slot: on FILE (the shape, or a member falling back) the point <c>(rank+1) × Spacing</c>
        /// behind the lead on its trail — false while the trail is shorter; otherwise the Wedge / Line template offset turned to the
        /// lead's heading and scaled by <c>Spacing / 5</c> (the templates are built at 4–5 m).
        /// </summary>
        public static bool Slot(in SquadMarchParams p, ref MarchMemory march, Vector3 leadAt, Vector3 memberAt, Vector2 forward, int rank, int member, float t, out Vector3 slot)
        {
            if (march.Works == 3 && march.LeadArrivedAt >= 0f && rank < march.BayCount)   // ⭐ CE-6605 — the lead is in the far trench: each follower takes a bay of it
            {
                unsafe { slot = new Vector3(march.BayX[rank], march.BayY[rank], march.BayZ[rank]); }
                return true;
            }
            if (p.Shape == SquadMarchManeuver.ShapeFile || march.Works == 3 || march.FileUntil[member] > t)   // ⭐ CE-6605 — in the works: in file on the lead's trail
                return march.Trail.PointBehind(leadAt, (rank + 1) * p.Spacing, out slot);
            var template = s_templates.GetTemplate(p.Shape == SquadMarchManeuver.ShapeWedge ? FormationType.Wedge : FormationType.Line);
            var offset = template.GetSlotPosition(rank, Vector2.Zero, forward) * (p.Spacing / 5f);
            // the height is the MEMBER's own (its ground), not the lead's: 📐 live, a lead standing at z 9 sent every slot 9 m above
            // the ground the others stood on — off the walkable area, so no move worked. A file slot keeps the trail's own height.
            slot = new Vector3(leadAt.X + offset.X, leadAt.Y + offset.Y, memberAt.Z);
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-6617</c> — a follower whose slot is in the water while the march's objective is not walks in FILE (on the lead's trail) for
        /// <see cref="FileSeconds"/>: the slot was a shape's offset, never a place anyone ordered into the river. True when it starts filing now.
        /// ⭐ An objective IN the water (a ford, a swim) keeps the shape: wading there is what was ordered.
        /// </summary>
        public static bool ConsiderWater(ref MarchMemory march, int member, float t, bool slotWet, bool objectiveWet)
        {
            if (!slotWet || objectiveWet || march.FileUntil[member] > t) return false;
            march.FileUntil[member] = t + FileSeconds;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-16047</c> (Motion Domains §5n) — the same for a slot inside a VEHICLE THAT STANDS: he walks on the lead's trail. 📐 hv-squad-rear-ramp: a section formed up behind the Puma it had got out of, two of the
        /// wedge's places lay in its hull, and two men walked into it. Asked when a slot is ordered, never per frame.
        /// </summary>
        public static bool FilesRoundHull(EntityRepository world, ref MarchMemory march, int member, float t, Vector3 slot)
        {
            if (march.FileUntil[member] > t || !Fdp.Toolkit.Navigation.VesselBoxes.InStanding(world, slot, CarKinem.Systems.CarKinematicsSystem.VehicleStandingMps, CarKinem.Controllers.HullRound.HalfManM)) return false;
            march.FileUntil[member] = t + FileSeconds;
            return true;
        }

        /// <summary>⭐ CE-6617 — the point lies inside the terrain's water (the same test as <c>MoveToExecutor.MaySwimOf</c> ③).</summary>
        private static bool Wet(Fdp.Core.EntityRepository world, Vector3 p)
            => world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()
               && world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } terrain
               && Fdp.Toolkit.Terrain.TerrainWater.Of(terrain).Contains(new Vector2(p.X, p.Y));

        /// <summary>The lead's heading: its last <see cref="HeadingLookback"/> m of travel, or toward the objective before that.</summary>
        private static Vector2 Forward(in SquadMarchParams p, ref MarchMemory march, Vector3 leadAt)
        {
            if (march.Trail.Heading(leadAt, HeadingLookback, out var f)) return f;
            var d = new Vector2(p.Objective.X - leadAt.X, p.Objective.Y - leadAt.Y);
            return d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
        }

        private static void Aim(ref SquadPlayState ws, int member, Vector3 point, Vector3 at, float t)
        {
            ws.TargetX[member] = point.X; ws.TargetY[member] = point.Y; ws.TargetZ[member] = point.Z;
            ws.March.Best[member] = Flat(point - at);
            ws.March.ProgressAt[member] = t;
        }

        private static float Flat(Vector3 d) { d.Z = 0f; return d.Length(); }
    }

    /// <summary>
    /// ⭐ <c>CE-2159</c> X-a (Squad Tactics §7.7.6) — the commander's ROUTE sensor: the danger areas (street crossings, intersections, shelled
    /// areas, a known minefield — open ground when asked) on the route from where the squad stands to <paramref name="objective"/>, answered
    /// every 2 s. A crossing reaction (the squad SOP's "danger area ahead" row) pauses the task and keeps the sensor (the row and the crossing
    /// read it); back from a pause the task RE-POINTS it, so the answer it reads next is from where the squad now stands — past the area it
    /// crossed. ⭐ <c>CE-2462</c> — one implementation for every task that watches its route: the march, and bounding overwatch (Urban Fight
    /// Suite U2: a bounding squad walked into a junction's field of fire with no halt).
    /// </summary>
    public static class DangerRouteWatch
    {
        /// <summary>The commander's danger-area sensor's site (the task that watches owns it).</summary>
        public const int Site = SquadMarchPlay.DangerSensorSite;

        public static void Watch(in SquadPlayContext ctx, Vector3 objective, bool openGround, bool repoint)
        {
            var settings = Fdp.Toolkit.Squad.DangerArea.DangerAreaSettings.ToPoint(objective);
            // ⭐ CE-2161 — open ground too, when the order asks (the crossings alone otherwise: CE-3081 A5);
            // ⭐ CE-4583 (AQ101 §R D) — and always a shelled area: a squad holds or crosses where the shells keep landing
            settings.Kinds = Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.StreetCrossing
                           | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Intersection
                           | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Shelled
                           | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Minefield   // ⭐ CE-4624 MS-B4 — and a minefield its side knows (KG-7)
                           | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.CoveredByFire   // ⭐ CE-2466 R3/R6 — ground a known enemy covers (its side's UnderFire, Minefields §9b)
                           | (openGround ? Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.OpenGround : 0);
            var sensor = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(ctx.World, ctx.Commander, Site);
            if (sensor.IsNull) Fdp.Toolkit.Squad.DangerArea.DangerAreaChildSensor.Ensure(ctx.World, ctx.Commander, Site, in settings);
            else if (repoint) Fdp.Toolkit.Squad.DangerArea.DangerAreaChildSensor.Configure(ctx.World, sensor, in settings);
        }

        /// <summary>⭐ <c>CE-2462</c> — the task that watched ENDED (not paused): the sensor goes, so an idle squad never runs a crossing drill
        /// for a route it no longer walks.</summary>
        public static void Drop(EntityRepository world, Entity commander)
        {
            var sensor = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(world, commander, Site);
            if (!sensor.IsNull) Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Destroy(world, sensor);
        }
    }
}
