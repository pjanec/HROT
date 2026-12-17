using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-2158</c> F-b — fire and movement's params; the pick fields are the play's own memory (each mover's cover point for
    /// the coming rush).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FireAndMovementParams
    {
        /// <summary>Where the squad closes to.</summary>
        public Vector3 Objective;
        /// <summary>The longest one rush (m).</summary>
        public float RushMetres;
        /// <summary>The movers' asked speed (m/s).</summary>
        public float Speed;
        /// <summary>Both halves' centres this close to <see cref="Objective"/> ⇒ Success (m).</summary>
        public float ArrivalRadius;
        /// <summary>The movers go after this long even when not every coverer has fired (s).</summary>
        public SimDuration CoveringSeconds;
        /// <summary>A rush counts as set after this long (s).</summary>
        public SimDuration RushTimeoutSeconds;
        /// <summary>⭐ <c>CE-2158</c> F-d (§7.6.4) — 1 = the moving half rushes by BUDDY PAIRS: its even-ranked men (A) first while their
        /// buddies (B) fire, then B; 0 = the whole half at once.</summary>
        public byte Pairs;
        /// <summary>Runtime (F-d): which buddies of the moving half are up — 0 = A, 1 = B.</summary>
        public byte Buddy;
        /// <summary>Runtime: each mover's cover point for the coming rush (<see cref="SquadCover"/>).</summary>
        public SquadCoverPicks Cover;
        /// <summary>⭐ <c>CE-2436</c> AU-2 (A-7, DA-12's open half) — runtime: 0 = no crossing smoke yet, 1 = thrown at <see cref="SmokedAt"/>, 2 = done.</summary>
        public byte Smoked;
        public SimInstant SmokedAt;
        /// <summary>⭐ <c>CE-2535</c> (R-2155) — the reported position the covering half suppresses while the squad pools no contact
        /// (<see cref="HasSuppressAt"/> = 1).</summary>
        public Vector3 SuppressAt;
        public byte HasSuppressAt;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2158</c> F-b (R-2013; 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §7.6.1) — fire and movement as a play, for a
    /// squad in contact: two halves; in <c>Cover_e</c> half <c>1−e</c> suppresses the squad's top contact while half <c>e</c> holds and the
    /// commander picks each mover a cover point AHEAD (its <c>FindCoverFromTarget</c> query, the whole answer buffer); "covering" (every
    /// base-of-fire man fired in the last 2 s, <see cref="SquadGates.Covering"/>) ⇒ <c>Rush_e</c>: the movers go to their points; "set"
    /// (every mover at his point, <see cref="SquadGates.Set"/>) ⇒ the halves swap. Both halves within <c>ArrivalRadius</c> of the
    /// objective ⇒ Success; a half with nobody left in the fight ⇒ Failure.
    /// </summary>
    public struct FireAndMovementPlay : ISquadPlay<FireAndMovementParams>
    {
        /// <summary>The commander's cover query, one per bound.</summary>
        public const int CoverSite = 0x21580001;
        private static readonly SquadHsmShell s_shell = new(FireAndMovementManeuver.BuildTransitionTable(), FireAndMovementManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => FireAndMovementManeuver.ManeuverKind;
        public ushort StartPhase => FireAndMovementManeuver.PhaseCover0;
        public ushort AbortPhase => FireAndMovementManeuver.PhaseAborted;
        public byte ElementCount => 2;

        public PlayStart Start(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            int live = 0;
            for (int i = 0; i < ctx.Roster.Count; i++) if (ctx.Live(i, out _)) live++;
            if (live < 2) return PlayStart.Fail;
            SquadManeuverRunner.SplitLiveByRank(in ctx, partition);   // ⭐ CE-4605 — the live men by rank   // first half, second half
            p.Cover = default;
            p.Buddy = 0;
            return PlayStart.Go;
        }

        public void Update(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (SquadManeuverRunner.TopContact(in ctx, ws.ThreatId, out var contact))
            {
                if (contact.EntityId != ws.ThreatId) ws.Reissue = 1;   // a new contact to suppress
                ws.ThreatId = contact.EntityId;
                ws.ThreatPoint = new Vector3(contact.PositionX, contact.PositionY, contact.PositionZ);
            }
            SquadGates.Track(ref ws.Gate, in ctx);
            if (p.Smoked == 1 && ctx.Now - p.SmokedAt >= BreakContactPlay.SmokeSeconds) { p.Smoked = 2; ws.Reissue = 1; }   // AU-2 — the thrower back to covering
            ushort phase = ctx.Squad.PhaseId;
            byte e = FireAndMovementManeuver.MovingElement(phase);
            if (!FireAndMovementManeuver.IsRush(phase) && !SquadCover.IsReady(in p.Cover, e))
                SquadCover.Make(ref p.Cover, ref ws, in ctx, CoverSite, e, p.Objective, p.RushMetres + 2f,
                                ws.ThreatId != 0 ? new Entity((ulong)ws.ThreatId) : Entity.Null, p.Objective, ws.IssuedAt);
            // ⭐ AQ96 C3 — while the base of fire covers the rush, its movers know it: a man down rises under fire then (UnderFire)
            if (FireAndMovementManeuver.IsRush(phase) && SquadGates.Covering(in ws.Gate, in ctx, SquadGates.Element(in ctx, (byte)(1 - e))))
            {
                ushort movers = SquadGates.Element(in ctx, e);
                for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                    if ((movers & (1 << i)) != 0 && ctx.Live(i, out var m)) UnderFire.MarkCovered(ctx.World, m, ctx.Now);
            }
            SquadDrillTrace.Gates(ctx.World, ctx.Commander,
                SquadGates.Covering(in ws.Gate, in ctx, SquadGates.Element(in ctx, (byte)(1 - e))),
                SquadGates.SetMost(in ws, in ctx, SquadGates.Element(in ctx, e), SquadGates.SetMetres));   // the trace shows the gate the drill uses (CE-2535)
        }

        public NodeStatus Outcome(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            bool near = true;
            for (byte e = 0; e < 2; e++)
            {
                var c = ctx.Centre(e, out bool any);
                if (!any) return NodeStatus.Failure;   // a half is gone: the squad decides again
                var d = p.Objective - c; d.Z = 0f;
                if (d.LengthSquared() > p.ArrivalRadius * p.ArrivalRadius) near = false;
            }
            return near ? NodeStatus.Success : NodeStatus.Running;
        }

        public bool PhaseComplete(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            ushort phase = ctx.Squad.PhaseId;
            byte e = FireAndMovementManeuver.MovingElement(phase);
            if (FireAndMovementManeuver.IsRush(phase))
            {
                evt = PhaseEventKind.DefiladeReached;   // "Set!"
                ushort up = p.Pairs != 0 ? Buddies(in ctx, e, p.Buddy) : SquadGates.Element(in ctx, e);
                bool set = SquadGates.SetMost(in ws, in ctx, up, SquadGates.SetMetres);   // ⭐ CE-2535 (R-2155) — not the slowest
                if (!set && ctx.Now - ws.IssuedAt < p.RushTimeoutSeconds) return false;
                // ⭐ F-d — the A buddies are down: the B buddies go (a re-issue inside the phase, not a phase change)
                if (p.Pairs != 0 && p.Buddy == 0 && Buddies(in ctx, e, 1) != 0) { p.Buddy = 1; ws.Reissue = 1; return false; }
                if (!set) ws.CompletedByTimeout = 1;
                p.Buddy = 0;
                SquadCover.Spend(ref p.Cover, in ctx, e);   // the rush is over: the next one picks afresh
                return true;
            }
            evt = PhaseEventKind.ShotFired;   // "Covering!"
            if (!SquadCover.IsReady(in p.Cover, e)) return false;
            if (SquadGates.Covering(in ws.Gate, in ctx, SquadGates.Element(in ctx, (byte)(1 - e)))) return true;
            if (ctx.Now - ws.IssuedAt < p.CoveringSeconds) return false;
            ws.CompletedByTimeout = 1;   // the movers go anyway: the covering never came
            return true;
        }

        public void BeginIssue(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref FireAndMovementParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            ushort phase = ctx.Squad.PhaseId;
            if (element == FireAndMovementManeuver.MovingElement(phase))
            {
                if (!FireAndMovementManeuver.IsRush(phase))
                    return new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = FireAndMovementManeuver.RoleMoving };
                // ⭐ F-d — the buddy who is not up fires for the one who is
                if (p.Pairs != 0 && (Buddies(in ctx, element, p.Buddy) & (1 << member)) == 0) return Covering(in p, in ws);
                bool cover = SquadCover.Has(in p.Cover, member, out var pick);
                return new MemberOrder   // RushTo
                {
                    Kind = MemberOrderKind.AdvanceTo, Point = cover ? pick : OneRush(ref p, at), Speed = p.Speed,
                    ArrivalRadius = 1f, Cover = cover ? (byte)1 : (byte)0, RoleId = FireAndMovementManeuver.RoleMoving,
                };
            }
            // ⭐⭐ CE-2436 AU-2 (A-7; DA-12's open half — "the attack uses it at open crossings") — the CROSSING SMOKE: before the first rush,
            //   ONE covering man who carries smoke and is at least Regular throws it between the squad and the threat (the objective when no
            //   contact is pooled) — once a run (BreakContact's rule and helpers, ⛔ no second smoke model)
            if (p.Smoked == 0 && phase == FireAndMovementManeuver.PhaseCover0 && BreakContactPlay.Smoker(in ctx, member, out _))
            {
                p.Smoked = 1;
                p.SmokedAt = (SimInstant)ctx.Now;
                return new MemberOrder
                {
                    Kind = MemberOrderKind.FireAtPoint, Point = BreakContactPlay.SmokePoint(at, ws.ThreatId != 0 ? ws.ThreatPoint : p.Objective),
                    Rounds = 1, Round = Fdp.Toolkit.Combat.Executors.FireAtPointParams.RoundSmoke, Speed = p.Speed,
                    RoleId = FireAndMovementManeuver.RoleCovering,
                };
            }
            return Covering(in p, in ws);
        }

        private static MemberOrder Covering(in FireAndMovementParams p, in SquadPlayState ws)
        {
            // ⭐⭐ CE-2535 (R-2155) — no contact of the squad's own: the REPORTED position, if the order gave one, else hold. 📐 of-platoon-attack:
            //   the assault knew the line only by the platoon's reports, its covering half held and fired not one round in 25 s, so "covering"
            //   never came and every swap waited out CoveringSeconds
            if (ws.ThreatId == 0)
                return p.HasSuppressAt != 0
                    ? new MemberOrder { Kind = MemberOrderKind.Suppress, Target = Entity.Null, Point = p.SuppressAt, Speed = p.Speed, RoleId = FireAndMovementManeuver.RoleCovering }
                    : new MemberOrder { Kind = MemberOrderKind.Hold, Speed = p.Speed, RoleId = FireAndMovementManeuver.RoleCovering };
            return new MemberOrder
            {
                Kind = MemberOrderKind.Suppress, Target = new Entity((ulong)ws.ThreatId), Point = ws.ThreatPoint, Speed = p.Speed,
                RoleId = FireAndMovementManeuver.RoleCovering,
            };
        }

        /// <summary>⭐ F-d — the live men of <paramref name="element"/> whose rank in it has parity <paramref name="buddy"/> (0 = A, 1 = B).</summary>
        public static ushort Buddies(in SquadPlayContext ctx, byte element, byte buddy)
        {
            ref readonly var squad = ref ctx.World.GetComponentRO<SquadCognitiveState>(ctx.Commander);
            ushort mask = 0; int rank = 0;
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
            {
                if (squad.Elements.MemberElements[i] != element || !ctx.Live(i, out _)) continue;
                if ((rank++ & 1) == buddy) mask |= (ushort)(1 << i);
            }
            return mask;
        }

        public void Release(ref SquadPlayState ws, EntityRepository world) => SquadManeuverRunner.DropSensor(ref ws, world);

        /// <summary>No cover ahead: one rush straight toward the objective (<see cref="SquadCover.OneRush"/>).</summary>
        private static Vector3 OneRush(ref FireAndMovementParams p, Vector3 at) => SquadCover.OneRush(at, p.Objective, p.RushMetres);
    }

    /// <summary>
    /// ⭐ <c>CE-2158</c> F-b — the library <c>FireAndMovement</c>: a commander closes on an objective in contact, by halves.
    /// </summary>
    public static class FireAndMovementBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct FireAndMovementBlackboard
        {
            public FireAndMovementParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.FireAndMovement)]
        public static void Resolve(in FireAndMovementParamsJsonDto authored, ref FireAndMovementBlackboard block, EntityRepository world, Entity self)
        {
            block.Order = new FireAndMovementParams
            {
                Objective          = authored.Objective,
                RushMetres         = authored.RushMetres > 0f ? authored.RushMetres : 15f,
                Speed              = authored.Speed > 0f ? authored.Speed : 4f,
                ArrivalRadius      = authored.ArrivalRadius > 0f ? authored.ArrivalRadius : 20f,
                CoveringSeconds    = 3f,
                RushTimeoutSeconds = authored.RushTimeoutSeconds > 0f ? authored.RushTimeoutSeconds : 12f,
                Pairs              = authored.Pairs ? (byte)1 : (byte)0,
                SuppressAt         = authored.SuppressAt,
                HasSuppressAt      = (Vector3)authored.SuppressAt != Vector3.Zero ? (byte)1 : (byte)0,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.FireAndMovement, Classes = new[] { "InfantrySquad" } /* CE-6558 */, Params = typeof(FireAndMovementParamsJsonDto), Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.FireAndMovement), Categories = BehaviorCategory.Commander)]
        [BTreeDefinition(BehaviorNames.FireAndMovement, Curated = true, Group = "Library/Combat", ParamsType = typeof(FireAndMovementBlackboard))]
        public static BTreeBuilder<FireAndMovementBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<FireAndMovementBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref FireAndMovementParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.Tick<FireAndMovementPlay, FireAndMovementParams>(ref p, ref ws, self, world);

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.FireAndMovementBehavior.Run")]
        public static void Deactivate_Run(ref FireAndMovementParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.DropSensor(ref ws, world);
    }
}
