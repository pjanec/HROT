using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Fdp.Toolkit.Squad.Primitives;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13089</c> — the swarm's state: the area it defends, its loiter height, whether it is striking, and the strike in hand (the ONE
    /// strike's own state, <see cref="DroneStrikeParams"/>).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SwarmDefendParams
    {
        public const byte StageLoiter = 0, StageStrike = 1;

        public Vector3 Area;
        public float RadiusM;
        public float HeightAgl;
        public byte Stage;
        /// <summary>The strike in hand — run by <see cref="DroneStrikePlay.Step"/>, the strike play's own step.</summary>
        public DroneStrikeParams Strike;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13089</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.11 DW-30) — <c>SwarmDefendArea</c>, the first AUTONOMOUS
    /// behaviour: a play the swarm's group runs on <see cref="SquadManeuverRunner"/>. <b>Loiter</b> — each drone on its own point of a ring over the area
    /// (half its radius, spread by roster index) at the loiter height · a hostile a drone's camera sees INSIDE the area (<see cref="DroneTargets.Pick"/>:
    /// CE-13034's priority) ⇒ <b>Strike</b> — the strike play's OWN step (<see cref="DroneStrikePlay.Step"/>: stop, assess, finish, re-strike until it
    /// is destroyed) — then back to Loiter. It needs no order after launch (its link is the control model's: an autonomous drone flies on,
    /// CE-13086); every drone spent ⇒ Success (the stock is used up). ⚠ a drone low on battery does not fly home yet.
    /// <para>⭐ Parallel (R-4212): the group's brain writes only its own play state; the drones are ordered by command (the runner).</para>
    /// </summary>
    public static class SwarmDefendAreaBehavior
    {
        /// <summary>The default area radius (m) · loiter height (m AGL) · the loiter ring as a share of the radius.</summary>
        public const float DefaultRadiusM = 300f, DefaultHeightAgl = 80f, RingShare = 0.5f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public SwarmDefendParams Order;
            public SquadPlayState State;
        }

        [BehaviorResolver(BehaviorNames.SwarmDefendArea)]
        public static void Resolve(in SwarmDefendOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Order = new SwarmDefendParams
            {
                Area = (Vector3)order.Location,
                RadiusM = order.RadiusM > 0f ? order.RadiusM : DefaultRadiusM,
                HeightAgl = order.HeightAgl > 0f ? order.HeightAgl : DefaultHeightAgl,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.SwarmDefendArea, Classes = new[] { "InfantrySquad" }, Params = typeof(SwarmDefendOrder), Categories = BehaviorCategory.Commander,
                  Description = "An autonomous drone swarm defends an area: it loiters over it and strikes any hostile it recognises inside until it is destroyed.")]
        [BTreeDefinition(BehaviorNames.SwarmDefendArea, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Order, bb => bb.State, Run);

        public static NodeStatus Run(ref SwarmDefendParams p, ref SquadPlayState ws, Entity self, EntityRepository world)
            => SquadManeuverRunner.Tick<SwarmDefendAreaPlay, SwarmDefendParams>(ref p, ref ws, self, world);

        /// <summary>Member <paramref name="i"/>'s loiter point: on a ring of <see cref="RingShare"/> × the radius, spread by roster index over
        /// <paramref name="n"/> slots, at the loiter height over the area.</summary>
        public static Vector3 LoiterPoint(in SwarmDefendParams p, int i, int n)
        {
            float a = 2f * MathF.PI * i / Math.Max(n, 1);
            float r = p.RadiusM * RingShare;
            return new Vector3(p.Area.X + MathF.Cos(a) * r, p.Area.Y + MathF.Sin(a) * r, p.Area.Z + p.HeightAgl);
        }
    }

    /// <summary>⭐ <c>CE-13089</c> — the swarm as a play (one shell phase; Loiter and Strike are its own stages).</summary>
    public struct SwarmDefendAreaPlay : ISquadPlay<SwarmDefendParams>
    {
        private static readonly SquadHsmShell s_shell = new(DroneStrikeManeuver.BuildTransitionTable(), DroneStrikeManeuver.PhaseAborted);

        public SquadHsmShell Shell => s_shell;
        public ushort ManeuverKind => DroneStrikeManeuver.SwarmManeuverKind;
        public ushort StartPhase => DroneStrikeManeuver.PhaseIn;
        public ushort AbortPhase => DroneStrikeManeuver.PhaseAborted;
        public byte ElementCount => 1;

        public PlayStart Start(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx, Span<MemberPartitionInput> partition)
        {
            for (int i = 0; i < ctx.Roster.Count; i++) partition[i] = new MemberPartitionInput(1f, 0f);
            if (!SquadManeuverRunner.AnyLive(in ctx)) return PlayStart.Fail;
            p.Stage = SwarmDefendParams.StageLoiter;
            return PlayStart.Go;
        }

        public void Update(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
        {
            if (p.Stage == SwarmDefendParams.StageLoiter)
            {
                var target = Pick(in p, in ctx);
                if (target.IsNull) return;
                // ⭐ the swarm is already spread over the area: no assembly — straight to the stop
                p.Strike = new DroneStrikeParams
                {
                    Location = ctx.At(target), Target = target,
                    Stage = DroneStrikeParams.StageStop, StageSince = (SimInstant)ctx.Now,
                    // nothing sent yet: a drone whose last target died before it struck is free again; a spent one is not live (never picked)
                };
                p.Stage = SwarmDefendParams.StageStrike;
                ws.Reissue = 1;
                return;
            }
            if (DroneStrikeBehavior.Done(ctx.World, p.Strike.Target))
            {
                p.Stage = SwarmDefendParams.StageLoiter;   // destroyed: back over the area
                p.Strike.Target = Entity.Null;
                ws.Reissue = 1;
                return;
            }
            DroneStrikePlay.Step(ref p.Strike, ref ws, in ctx);   // ⭐ the strike's OWN step: stop · assess · finish · re-strike
        }

        public NodeStatus Outcome(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx)
            => SquadManeuverRunner.AnyLive(in ctx) ? NodeStatus.Running : NodeStatus.Success;   // every drone spent: the stock is used up

        public bool PhaseComplete(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx, out PhaseEventKind evt)
        {
            evt = default;
            return false;
        }

        public void BeginIssue(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx) { }

        public MemberOrder OrderFor(ref SwarmDefendParams p, ref SquadPlayState ws, in SquadPlayContext ctx, int member, byte element, Vector3 at)
        {
            if (p.Stage == SwarmDefendParams.StageStrike && DroneStrikeBehavior.Bit(p.Strike.Sent, member) && !p.Strike.Target.IsNull
                && ctx.World.IsAlive(p.Strike.Target))
                return new MemberOrder
                {
                    Kind = MemberOrderKind.AirStrike, Target = p.Strike.Target, Point = ctx.At(p.Strike.Target),
                    RoleId = DroneStrikeBehavior.Bit(p.Strike.Finishers, member) ? DroneStrikeManeuver.RoleFinisher : DroneStrikeManeuver.RoleStopper,
                };
            return new MemberOrder
            {
                Kind = MemberOrderKind.AdvanceTo, Point = SwarmDefendAreaBehavior.LoiterPoint(in p, member, ctx.Roster.Count), ArrivalRadius = 15f,
                RoleId = DroneStrikeManeuver.RoleWaiting,
            };
        }

        public void Release(ref SquadPlayState ws, EntityRepository world) { }

        /// <summary>The best hostile a member's camera sees inside the area (CE-13034's priority).</summary>
        private static Entity Pick(in SwarmDefendParams p, in SquadPlayContext ctx)
        {
            for (int i = 0; i < ctx.Roster.Count; i++)
            {
                if (!ctx.Live(i, out var m)) continue;
                var t = DroneTargets.Pick(ctx.World, m, p.Area, p.RadiusM);
                if (!t.IsNull) return t;
            }
            return Entity.Null;
        }
    }

    /// <summary>⭐ <c>CE-13089</c> — the swarm's order: the area (a point), its radius (m; 0 ⇒ 300) and the loiter height (m; 0 ⇒ 80).</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct SwarmDefendOrder
    {
        public const string BehaviorId = BehaviorNames.SwarmDefendArea;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        [System.Text.Json.Serialization.JsonPropertyName("RadiusM")] public float RadiusM;
        [System.Text.Json.Serialization.JsonPropertyName("HeightAgl")] public float HeightAgl;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13089</c> (DW-30, DW-31) — a LAUNCHER (the drone truck, the carrier helicopter, a post) launches its whole FPV stock as ONE swarm group
    /// running <c>SwarmDefendArea</c> on the area (<see cref="DroneStrikeGroups.Request"/>: on the ground beside it, or released under it in flight).
    /// Success once asked; Failure with no stock. ⭐ Parallel (R-4212): the request is a FOLLOW-UP inside the brains' phase (the area packed into its
    /// arguments). ⚠ Assigned by name today; a plain <c>Defend</c> order routed to a launcher is a decision recorded for the user.
    /// </summary>
    public static class DroneLaunchSwarmBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct LaunchState
        {
            public Vector3 Location;
            public float RadiusM;
            public byte Asked;
            /// <summary>⭐ <c>CE-19028</c> — out of a hatch: the stock when asked (a release that brought nothing out leaves it unchanged) and when it was asked.</summary>
            public ushort StockBefore;
            public SimInstant AskedAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public LaunchState Launch;
        }

        [BehaviorResolver(BehaviorNames.DroneLaunchSwarm)]
        public static void Resolve(in Hrot.AI.Behaviors.Orders.DefendOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            // ⭐ CE-13089 (D-16) — the launch IS the launcher's Defend: the ONE neutral Defend order (R-8300), its position and search radius the area
            block.Launch = new LaunchState { Location = (Vector3)order.Position, RadiusM = order.SearchRadius };
        }

        [Behavior(BehaviorNames.DroneLaunchSwarm, Classes = new[] { "LandPlatform", "AirPlatform", "CulturalFeature", "SurfacePlatform" }, Params = typeof(Hrot.AI.Behaviors.Orders.DefendOrder),
                  Fulfils = nameof(Hrot.AI.Behaviors.Orders.OrderKind.Defend),   // ⭐ CE-13089 — a launcher's Defend (ResolutionRoutingTable row)
                  Categories = BehaviorCategory.MilitaryApc,
                  Description = "A drone launcher launches its whole FPV stock as an autonomous swarm defending an area.")]
        [BTreeDefinition(BehaviorNames.DroneLaunchSwarm, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Launch, Launch);

        /// <summary>⭐ <c>CE-19028</c> — <c>LaunchState.Asked</c> of a launch out of a hatch: asked for · seen under way. It is Running until the group has its play.</summary>
        private const byte HatchAsked = 2, HatchUnderWay = 3;

        /// <summary>A hatch launch asked for that is not under way after this long (s) was refused.</summary>
        private const double RefusedSeconds = 1.0;

        /// <summary>One tick: ask once (the whole FPV stock), then Success. ⭐ <c>CE-19028</c>: a carrier with a hatch stops, asks for its type's <c>PerLaunch</c>, and is done
        /// only when they are out and have their play (Failure: none came out).</summary>
        [Fbt.Kernel.SharedAiAction]
        public static NodeStatus Launch(ref LaunchState b, Entity self, EntityRepository world)
        {
            if (b.Asked == 1) return NodeStatus.Success;
            if (!world.IsComponentTypeRegistered<DroneStock>() || !world.HasComponent<DroneStock>(self)) return NodeStatus.Failure;
            int n = DroneStocks.CountOf(world.GetComponentRO<DroneStock>(self), Hrot.Map.Common.TkbEntityTypes.Drone_Fpv);
            var hatch = HatchReleases.TypeOf(world, self);
            if (hatch != null)
            {
                bool underWay = HatchReleases.UnderWay(world, self);
                double now = OneManCommand.Now(world);
                if (b.Asked != 0)
                {
                    if (underWay) { b.Asked = HatchUnderWay; return NodeStatus.Running; }
                    if (b.Asked == HatchUnderWay) return n < b.StockBefore ? NodeStatus.Success : NodeStatus.Failure;
                    return now - (double)b.AskedAt < RefusedSeconds ? NodeStatus.Running : NodeStatus.Failure;
                }
                if (underWay) return NodeStatus.Running;   // an earlier launch is still coming out: this one is next
                if (n <= 0) return NodeStatus.Failure;
                if (world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.LocomotionChannel>()) LocomotionMoveTo.Stop(world, self);
                b.StockBefore = (ushort)n;
                b.AskedAt = (SimInstant)now;
                if (hatch.PerLaunch > 0) n = Math.Min(n, hatch.PerLaunch);
            }
            if (n <= 0) return NodeStatus.Failure;
            b.Asked = hatch != null ? HatchAsked : (byte)1;
            long packed = ((long)BitConverter.SingleToInt32Bits(b.Location.X) << 32) | (uint)BitConverter.SingleToInt32Bits(b.Location.Y);
            int code = Math.Min(n, 255) | ((int)Math.Clamp(b.RadiusM, 0f, 8_000_000f) << 8);
            if (ParallelReadCheck.Defers(world)) { ParallelReadCheck.CurrentBatch!.Later(LaunchAfterPhase.Instance, self, code, packed); return hatch != null ? NodeStatus.Running : NodeStatus.Success; }
            return !Request(world, self, code, packed) ? NodeStatus.Failure : hatch != null ? NodeStatus.Running : NodeStatus.Success;
        }

        private static bool Request(EntityRepository world, Entity launcher, int code, long packed)
        {
            int n = code & 0xFF;
            float radius = code >> 8;
            var at = new Vector3(BitConverter.Int32BitsToSingle((int)(packed >> 32)), BitConverter.Int32BitsToSingle((int)(packed & 0xFFFFFFFF)), 0f);
            var json = System.Text.Json.JsonSerializer.Serialize(new SwarmDefendOrder { Location = at, RadiusM = radius }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Span<(long, int)> drones = stackalloc (long, int)[1];
            drones[0] = (Hrot.Map.Common.TkbEntityTypes.Drone_Fpv, n);
            return DroneStrikeGroups.Request(world, launcher, drones, BehaviorNames.SwarmDefendArea, json);
        }

        private sealed class LaunchAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly LaunchAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => Request(repo, e, code, arg);
        }
    }
}
