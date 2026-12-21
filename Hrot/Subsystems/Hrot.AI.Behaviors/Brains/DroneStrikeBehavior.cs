using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13085</c> — one strike: where, on whom, how (converge or sequence), the stage, and which drones have been sent.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneStrikeParams
    {
        public const byte StageAssemble = 0, StageStop = 1, StageConverge = 2, StageAssess = 3, StageFinish = 4;

        /// <summary>The strike's point (the FireSupport request's).</summary>
        public Vector3 Location;
        /// <summary>The target — the order's, else the first the drones' cameras pick near <see cref="Location"/>.</summary>
        public Entity Target;
        /// <summary>1 = all at once from their bearings (it splits the defenders' fire, R-4420); 0 = stop, assess, finish.</summary>
        public byte Converge;
        public byte Stage;
        /// <summary>Per roster index: sent to strike (bit set).</summary>
        public ushort Sent;
        /// <summary>Per roster index: sent as a finisher (bit set).</summary>
        public ushort Finishers;
        public SimInstant StageSince;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13085</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.6, DW-19 / DW-20) — <c>DroneStrike</c>, the play a STRIKE
    /// GROUP runs (the group <see cref="DroneStrikeGroups.Request"/> creates): <b>Assemble</b> — each drone to a standoff point on its OWN bearing
    /// (the first the stop's approach from <see cref="DroneAttackPlan"/>, the others ±60° steps from it) · <b>Stop</b> (sequence) — one drone strikes;
    /// the rest wait · <b>Converge</b> — all strike at once from their bearings · <b>Assess</b> — once the sent drones are spent: destroyed ⇒ Success;
    /// immobilised ⇒ <b>Finish</b> with the next drone; still moving ⇒ Stop again · no drone left ⇒ Failure. Each strike is the ONE drone attack
    /// (<c>AirPlatformAttack</c>, the runner's <see cref="MemberOrderKind.AirStrike"/>); ⚠ its aim part and bearing wait for CE-13082 part 2.
    /// <para>⭐ Parallel (R-4212): the group's brain writes only its own play state; the drones get their orders by command (the runner).</para>
    /// </summary>
    public static class DroneStrikeBehavior
    {
        /// <summary>The standoff ring (m) · its height over the target (m) · assembled when within this of the point (m) · the assembly's limit (s) ·
        /// a strike's limit (s) · a target is picked within this of the point (m) · the play's limit (s).</summary>
        public const float StandoffM = 250f, StandoffHeightM = 60f, AssembledM = 40f, AssembleSeconds = 45f, StrikeSeconds = 40f,
                           PickRadiusM = 150f, PlaySeconds = 600f;
        /// <summary>The bearing step between drones (degrees) — at least 60° apart for a converge (§14.8's row).</summary>
        public const float BearingStepDeg = 60f;

        [StructLayout(LayoutKind.Sequential)]
        public struct DroneStrikeBlackboard
        {
            public DroneStrikeParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.DroneStrike)]
        public static void Resolve(in DroneStrikeOrder authored, ref DroneStrikeBlackboard block, EntityRepository world, Entity self)
        {
            var target = authored.Target.Ref.Resolve(world);
            block.Order = new DroneStrikeParams
            {
                Location = (Vector3)authored.Location,
                Target = !target.IsNull && world.IsAlive(target) ? target : Entity.Null,
                Converge = authored.Converge ? (byte)1 : (byte)0,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.DroneStrike, Classes = new[] { "InfantrySquad" }, Params = typeof(DroneStrikeOrder), Categories = BehaviorCategory.Commander,
                  Description = "A strike group of drones strikes one target: assemble on their bearings, stop it, finish it (or all at once).")]
        [BTreeDefinition(BehaviorNames.DroneStrike, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(DroneStrikeBlackboard))]
        public static BTreeBuilder<DroneStrikeBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<DroneStrikeBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref DroneStrikeParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.Tick<DroneStrikePlay, DroneStrikeParams>(ref p, ref ws, self, world);

        /// <summary>The target is out of the fight (destroyed, or a man down).</summary>
        public static bool Done(EntityRepository world, Entity target) => target.IsNull || !world.IsAlive(target) || !Injury.IsInTheFight(world, target);

        /// <summary>Member <paramref name="i"/>'s standoff point: on the stop's approach for the first, then ±60° steps.</summary>
        public static Vector3 Standoff(EntityRepository world, in DroneStrikeParams p, Vector3 groupAt, int i)
        {
            var centre = p.Location;
            var from = Vector2.Zero;
            if (!p.Target.IsNull && world.IsAlive(p.Target) && world.HasComponent<SimTransform>(p.Target))
            {
                centre = world.GetComponentRO<SimTransform>(p.Target).Position;
                from = DroneAttackPlan.For(world, groupAt, p.Target, DroneStrikeRole.Stopper).From;
            }
            if (from.LengthSquared() < 1e-6f)
            {
                var d = new Vector2(groupAt.X - centre.X, groupAt.Y - centre.Y);
                from = d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
            }
            int k = (i + 1) / 2;
            float turn = (i % 2 == 1 ? 1f : -1f) * k * BearingStepDeg * MathF.PI / 180f;
            float c = MathF.Cos(turn), s = MathF.Sin(turn);
            var dir = new Vector2(from.X * c - from.Y * s, from.X * s + from.Y * c);
            return new Vector3(centre.X + dir.X * StandoffM, centre.Y + dir.Y * StandoffM, centre.Z + StandoffHeightM);
        }

        internal static bool Bit(ushort mask, int i) => i < 16 && (mask & (1 << i)) != 0;
    }

    /// <summary>⭐ <c>CE-13085</c> — the strike as a play (one shell phase; the stages are the play's).</summary>
    public struct DroneStrikePlay : ISquadPlay<DroneStrikeParams>
    {
        private static readonly SquadHsmShell s_shell = new(DroneStrikeManeuver.BuildTransitionTable(), DroneStrikeManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => DroneStrikeManeuver.ManeuverKind;
        public ushort StartPhase => DroneStrikeManeuver.PhaseIn;
        public ushort AbortPhase => DroneStrikeManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f, 0f);
            if (!SquadManeuverRunner.AnyLive(in ctx)) return PlayStart.Fail;
            p.Stage = DroneStrikeParams.StageAssemble;
            p.StageSince = (SimInstant)ctx.Now;
            return PlayStart.Go;
        }

        public void Update(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx) => Step(ref p, ref ws, in ctx);

        /// <summary>⭐ <c>CE-13085</c> / <c>CE-13089</c> — THE strike's step (pick · assemble · stop / converge · assess · finish), ONE function the strike
        /// play and the swarm's (<see cref="SwarmDefendAreaPlay"/>) both run.</summary>
        public static void Step(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (p.Target.IsNull) p.Target = Pick(in p, in ctx);
            double since = ctx.Now - (double)p.StageSince;
            switch (p.Stage)
            {
                case DroneStrikeParams.StageAssemble:
                    if (p.Target.IsNull) return;   // nothing to strike yet: the drones hold their ring and look
                    if (Assembled(in p, in ctx) || since >= DroneStrikeBehavior.AssembleSeconds)
                        To(ref p, ref ws, in ctx, p.Converge != 0 ? DroneStrikeParams.StageConverge : DroneStrikeParams.StageStop);
                    break;
                case DroneStrikeParams.StageStop:
                case DroneStrikeParams.StageConverge:
                case DroneStrikeParams.StageFinish:
                    if (p.Stage != DroneStrikeParams.StageConverge && !SendNext(ref p, in ctx, finisher: p.Stage == DroneStrikeParams.StageFinish))
                    { To(ref p, ref ws, in ctx, DroneStrikeParams.StageAssess); break; }
                    if (p.Stage == DroneStrikeParams.StageConverge) SendAll(ref p, in ctx);
                    ws.Reissue = 1;
                    p.Stage = DroneStrikeParams.StageAssess;
                    p.StageSince = (SimInstant)ctx.Now;
                    break;
                case DroneStrikeParams.StageAssess:
                    if (DroneStrikeBehavior.Done(ctx.World, p.Target)) return;   // Outcome ends it
                    if (SentAlive(in p, in ctx) && since < DroneStrikeBehavior.StrikeSeconds) return;   // the strike is still in the air
                    bool stopped = VehicleFightFromCoverNodes.Immobile(ctx.World, p.Target)
                                   || !Fdp.Toolkit.Replication.ReplicatedMotion.Of(ctx.World, p.Target, out _, out var v) || new Vector2(v.X, v.Y).Length() <= DroneAttackPlan.MovingMps;
                    To(ref p, ref ws, in ctx, stopped ? DroneStrikeParams.StageFinish : DroneStrikeParams.StageStop);
                    break;
            }
        }

        public NodeStatus Outcome(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (!p.Target.IsNull && DroneStrikeBehavior.Done(ctx.World, p.Target)) return NodeStatus.Success;
            if (!SquadManeuverRunner.AnyLive(in ctx)) return NodeStatus.Failure;
            if (p.Stage == DroneStrikeParams.StageAssess && !SentAlive(in p, in ctx) && !AnyUnsent(in p, in ctx)
                && ctx.Now - (double)p.StageSince > 1.0) return NodeStatus.Failure;   // every drone spent, the target still fights
            if (ctx.Now - ws.StartedAt >= DroneStrikeBehavior.PlaySeconds) return NodeStatus.Failure;
            return NodeStatus.Running;
        }

        public bool PhaseComplete(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            evt = default;
            return false;
        }

        public void BeginIssue(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            if (DroneStrikeBehavior.Bit(p.Sent, member) && !p.Target.IsNull)
                return new MemberOrder
                {
                    Kind = MemberOrderKind.AirStrike, Target = p.Target, Point = ctx.At(p.Target),
                    RoleId = DroneStrikeBehavior.Bit(p.Finishers, member) ? DroneStrikeManeuver.RoleFinisher : DroneStrikeManeuver.RoleStopper,
                };
            var centre = GroupCentre(in ctx);
            return new MemberOrder
            {
                Kind = MemberOrderKind.AdvanceTo, Point = DroneStrikeBehavior.Standoff(ctx.World, in p, centre, member), ArrivalRadius = 10f,
                RoleId = DroneStrikeManeuver.RoleWaiting,
            };
        }

        public void Release(ref SquadPlayState ws, EntityRepository world) { }

        internal static void To(ref DroneStrikeParams p, ref SquadPlayState ws, in SquadPlayContext ctx, byte stage)
        {
            p.Stage = stage;
            p.StageSince = (SimInstant)ctx.Now;
            ws.Reissue = 1;
        }

        /// <summary>The first target a member's camera has (the dive's pick: CE-13034's priority) near the strike's point.</summary>
        internal static Entity Pick(in DroneStrikeParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) continue;
                var t = DroneTargets.Pick(ctx.World, m, p.Location, DroneStrikeBehavior.PickRadiusM);
                if (!t.IsNull) return t;
            }
            return Entity.Null;
        }

        private static bool Assembled(in DroneStrikeParams p, in SquadPlayContext ctx)
        {
            var centre = GroupCentre(in ctx);
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m) || DroneStrikeBehavior.Bit(p.Sent, i)) continue;
                var at = ctx.At(m);
                var to = DroneStrikeBehavior.Standoff(ctx.World, in p, centre, i);
                if (new Vector2(at.X - to.X, at.Y - to.Y).Length() > DroneStrikeBehavior.AssembledM) return false;
            }
            return true;
        }

        private static bool SendNext(ref DroneStrikeParams p, in SquadPlayContext ctx, bool finisher)
        {
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
            {
                if (!ctx.Live(i, out _) || DroneStrikeBehavior.Bit(p.Sent, i)) continue;
                p.Sent |= (ushort)(1 << i);
                if (finisher) p.Finishers |= (ushort)(1 << i);
                return true;
            }
            return false;
        }

        private static void SendAll(ref DroneStrikeParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (ctx.Live(i, out _)) p.Sent |= (ushort)(1 << i);
        }

        internal static bool SentAlive(in DroneStrikeParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (DroneStrikeBehavior.Bit(p.Sent, i) && ctx.Live(i, out _)) return true;
            return false;
        }

        internal static bool AnyUnsent(in DroneStrikeParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count && i < 16; i++)
                if (!DroneStrikeBehavior.Bit(p.Sent, i) && ctx.Live(i, out _)) return true;
            return false;
        }

        internal static Vector3 GroupCentre(in SquadPlayContext ctx)
        {
            var sum = Vector3.Zero;
            int n = 0;
            for (int i = 0; i < ctx.Roster.Count; i++)
                if (ctx.Live(i, out var m)) { sum += ctx.At(m); n++; }
            return n > 0 ? sum / n : Vector3.Zero;
        }
    }

    /// <summary>⭐ <c>CE-13085</c> — the strike group's order: the point, the target if known, all at once or in sequence.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneStrikeOrder
    {
        public const string BehaviorId = BehaviorNames.DroneStrike;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        [System.Text.Json.Serialization.JsonPropertyName("Target")] public Fdp.Toolkit.Replication.EntityLink Target;
        [System.Text.Json.Serialization.JsonPropertyName("Converge")] public bool Converge;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13085</c> (DW-22, DW-28) — a drone POST's <c>Strike</c> (the order's name rule: <c>CulturalFeature</c> + <c>Strike</c>; the HQ's
    /// FireSupport sends it, CE-13023): it asks its stock for ONE strike group of FPVs — as many as its pilot SEATS allow (the control model,
    /// CE-13083; 3 when it states none), no more than its stock holds — to run <c>DroneStrike</c> on the point (<see cref="DroneStrikeGroups.Request"/>).
    /// Success once asked; Failure when it cannot (no stock, damaged, not this node). ⭐ Parallel (R-4212): the request publishes creation events and
    /// takes the HQ's own stock — inside the brains' phase it runs as a FOLLOW-UP (played in batch order after the phase).
    /// </summary>
    public static class DroneHqStrikeBehavior
    {
        public const int DefaultSeats = 3;

        /// <summary>The strike's point and whether the group has been asked for.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct HqStrikeState
        {
            public Vector3 Location;
            public byte Asked;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public HqStrikeState Strike;
        }

        [BehaviorResolver(BehaviorNames.CulturalFeatureStrike)]
        public static void Resolve(in Hrot.AI.Behaviors.Orders.StrikeOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Strike = new HqStrikeState { Location = (Vector3)order.Location };
        }

        [Behavior(BehaviorNames.CulturalFeatureStrike, Classes = new[] { "CulturalFeature" }, Params = typeof(Hrot.AI.Behaviors.Orders.StrikeOrder),
                  Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.Strike), Categories = BehaviorCategory.MilitaryApc,
                  Description = "A drone post answers a strike: it launches a strike group of its FPVs at the point.")]
        [BTreeDefinition(BehaviorNames.CulturalFeatureStrike, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Strike, Strike);

        /// <summary>One tick: ask once, then Success.</summary>
        [Fbt.Kernel.SharedAiAction]
        public static NodeStatus Strike(ref HqStrikeState b, Entity self, EntityRepository world)
        {
            if (b.Asked != 0) return NodeStatus.Success;
            int n = Drones(world, self);
            if (n <= 0) return NodeStatus.Failure;
            b.Asked = 1;
            long packed = Pack(b.Location);
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(RequestAfterPhase.Instance, self, n, packed); return NodeStatus.Success; }
            return Request(world, self, n, packed) ? NodeStatus.Success : NodeStatus.Failure;
        }

        /// <summary>How many FPVs it asks for: its pilot seats (<see cref="Seats"/>), capped by its stock. The drones already in the air are taken off
        /// when the request is made (<see cref="Airborne"/> — serially).</summary>
        public static int Drones(EntityRepository world, Entity hq)
        {
            if (!world.IsComponentTypeRegistered<DroneStock>() || !world.HasComponent<DroneStock>(hq)) return 0;
            int stock = DroneStocks.CountOf(world.GetComponentRO<DroneStock>(hq), Hrot.Map.Common.TkbEntityTypes.Drone_Fpv);
            return Math.Min(stock, Seats(world, hq));
        }

        /// <summary>The HQ's pilot seats: its control model's (<see cref="DefaultSeats"/> when it states none; 0 = no limit ⇒ the stock decides).</summary>
        public static int Seats(EntityRepository world, Entity hq)
        {
            var c = DroneControls.OfType(world, hq);
            return c == null ? DefaultSeats : c.Seats > 0 ? c.Seats : int.MaxValue / 2;
        }

        /// <summary>⭐ <c>CE-13086</c> — the HQ's drones in the air now (alive, naming it, <c>FlightState.Airborne</c>), across all its groups. ⚠ Reads other
        /// entities: call it serially only (the follow-up).</summary>
        public static int Airborne(EntityRepository world, Entity hq)
        {
            if (!world.IsComponentTypeRegistered<DroneHqLink>() || !world.IsComponentTypeRegistered<FlightState>()) return 0;
            int n = 0;
            foreach (var d in world.Query().With<DroneHqLink>().With<FlightState>().Build())
                if (world.IsAlive(d) && world.GetComponentRO<FlightState>(d).Airborne != 0 && DroneHqs.HqOf(world, d) == hq && Fdp.Toolkit.Combat.CombatLife.IsAlive(world, d)) n++;
            return n;
        }

        private static bool Request(EntityRepository world, Entity hq, int n, long packed)
        {
            // ⭐ CE-13086 (DW-22) — the seats count drones IN THE AIR across all the HQ's groups: a strike takes only the free ones. Serial here (a
            //   follow-up, or outside the parallel phase), so reading the other drones is safe.
            n = Math.Min(n, Seats(world, hq) - Airborne(world, hq));
            if (n <= 0) return false;
            var at = Unpack(packed);
            var json = System.Text.Json.JsonSerializer.Serialize(new DroneStrikeOrder { Location = at }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Span<(long, int)> drones = stackalloc (long, int)[1];
            drones[0] = (Hrot.Map.Common.TkbEntityTypes.Drone_Fpv, n);
            return DroneStrikeGroups.Request(world, hq, drones, BehaviorNames.DroneStrike, json);
        }

        private static long Pack(Vector3 at) => ((long)BitConverter.SingleToInt32Bits(at.X) << 32) | (uint)BitConverter.SingleToInt32Bits(at.Y);
        private static Vector3 Unpack(long v) => new(BitConverter.Int32BitsToSingle((int)(v >> 32)), BitConverter.Int32BitsToSingle((int)(v & 0xFFFFFFFF)), 0f);

        private sealed class RequestAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly RequestAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Request(repo, e, code, arg);
        }
    }
}
