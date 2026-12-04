using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ CE-2512 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9 DR-8) — <c>LinkLosses</c>: the NATURAL link losses of the subject's drone in flight. The subject is the MAN
    /// (MD-7) — the drone through <see cref="OperatedDrones"/>. Its own running state: the previous tick's link and whether the drone was flying; a loss counts when the link goes
    /// lost while the pilot's phase is not Grounded and NO <c>drone.link-loss</c> is active (the exercise's own fault never counts — DR-8). Lower is better (target 0). 0 B per steady tick.
    /// </summary>
    public static class LinkLossesBehavior
    {
        public const string Kind = BehaviorNames.LinkLosses;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityLink Drone; public float Target; public byte Seen; public byte PrevLost; public byte PrevFlying; public int Count; public byte NoDrone; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LinkLossesBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.LinkLosses)]
        public static void Resolve(in LinkLossesParamsJsonDto authored, ref LinkLossesBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Drone = authored.Drone, Target = authored.Target ?? 0f, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Seen = 0; b.Count = 0; b.ShownValue = float.NaN; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var drone = OperatedDrones.Of(world, b.Common.Subject.Resolve(world), in b.Drone);
                b.NoDrone = (byte)(drone.IsNull ? 1 : 0);
                if (!drone.IsNull)
                {
                    var link = world.GetComponentRO<DroneLink>(drone);
                    bool lost = link.Lost != 0, flying = link.Phase != PilotPhase.Grounded;
                    if (b.Seen != 0 && lost && b.PrevLost == 0 && b.PrevFlying != 0 && !Injected(world, drone)) b.Count++;
                    b.Seen = 1; b.PrevLost = (byte)(lost ? 1 : 0); b.PrevFlying = (byte)(flying ? 1 : 0);
                }
                s.Target = b.Target; s.Value = b.Count;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, b.Count * 2 + b.NoDrone, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        b.NoDrone != 0 ? "no drone found for the subject (the station device he operates names none)" : $"{b.Count} link loss(es) in flight", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            return NodeStatus.Running;
        }

        /// <summary>A <c>drone.link-loss</c> malfunction is active on the drone (the exercise's fault).</summary>
        private static bool Injected(EntityRepository w, Entity drone)
            => w.IsComponentTypeRegistered<Malfunctions>() && w.HasComponent<Malfunctions>(drone) && MalfunctionOps.IsActive(in w.GetComponentRO<Malfunctions>(drone), DroneMalfunctions.LinkLoss);

        [Behavior(BehaviorNames.LinkLosses, Params = typeof(LinkLossesParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.LinkLosses, Curated = true, Group = "Library/Objectives", ParamsType = typeof(LinkLossesBlackboard))]
        public static BTreeBuilder<LinkLossesBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LinkLossesBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    /// <summary>
    /// ⭐⭐ CE-2512 (DR-8) — <c>LandingAccuracy</c>: the horizontal distance from the <c>pad</c>'s centre to where the subject's drone LAST touched down AFTER FLYING (its pilot's phase left
    /// Grounded — the drone standing on its feet at the start is no landing). Touchdown = the replicated <c>FlightState.Airborne</c> 1 → 0 (CE-2502). Lower is better (target 3 m);
    /// not landed yet ⇒ Value 0, Score 0. 0 B per steady tick.
    /// </summary>
    public static class LandingAccuracyBehavior
    {
        public const string Kind = BehaviorNames.LandingAccuracy;
        public const float DefaultTarget = 3f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public AreaLink Pad; public EntityLink Drone; public float Target; public byte Flew; public byte PrevAirborne; public byte Landed; public byte NoDrone; public float Distance; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LandingAccuracyBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.LandingAccuracy)]
        public static void Resolve(in LandingAccuracyParamsJsonDto authored, ref LandingAccuracyBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Pad = authored.Pad, Drone = authored.Drone, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Flew = 0; b.PrevAirborne = 0; b.Landed = 0; b.Distance = 0f; b.ShownValue = float.NaN; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var drone = OperatedDrones.Of(world, b.Common.Subject.Resolve(world), in b.Drone);
                b.NoDrone = (byte)(drone.IsNull ? 1 : 0);
                if (!drone.IsNull && world.HasComponent<FlightState>(drone) && world.HasComponent<SimTransform>(drone))
                {
                    if (world.GetComponentRO<DroneLink>(drone).Phase != PilotPhase.Grounded) b.Flew = 1;
                    byte airborne = world.GetComponentRO<FlightState>(drone).Airborne;
                    if (b.Flew != 0 && b.PrevAirborne != 0 && airborne == 0)
                    {
                        var at = world.GetComponentRO<SimTransform>(drone).Position;
                        var c = PadCentre(world, in b.Pad);
                        b.Distance = new Vector2(at.X - c.X, at.Y - c.Y).Length();
                        b.Landed = 1;
                    }
                    b.PrevAirborne = airborne;
                }
                s.Target = b.Target; s.Value = b.Landed != 0 ? b.Distance : 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, b.Landed * 2 + b.NoDrone, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        b.NoDrone != 0 ? "no drone found for the subject (the station device he operates names none)"
                        : b.Landed != 0 ? $"landed {MarksmanshipHost.Num(b.Distance, "0.0")} m from the pad" : "not landed yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.Landed == 0) s.Score = 0f;   // not landed is not a pass
            return NodeStatus.Running;
        }

        /// <summary>The pad's centre: the area entity's position when the link names one, else the link's own centre.</summary>
        public static Vector3 PadCentre(EntityRepository w, in AreaLink pad)
        {
            var e = pad.Area.Resolve(w);
            if (!e.IsNull && w.IsAlive(e) && w.HasComponent<SimTransform>(e)) return w.GetComponentRO<SimTransform>(e).Position;
            return new Vector3(pad.Center.X, pad.Center.Y, pad.Center.Z);
        }

        [Behavior(BehaviorNames.LandingAccuracy, Params = typeof(LandingAccuracyParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.LandingAccuracy, Curated = true, Group = "Library/Objectives", ParamsType = typeof(LandingAccuracyBlackboard))]
        public static BTreeBuilder<LandingAccuracyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LandingAccuracyBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    /// <summary>
    /// ⭐⭐ CE-2519 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2c DC-7) — <c>RouteAdherence</c>: did he fly the ROUTE. The route is a <c>RoutePlan</c> ENTITY (its
    /// waypoints in order, as the map draws it — moved with a kit, CE-2517); while the drone FLIES (its pilot's phase not Grounded, <c>FlightState.Airborne</c>) and NO malfunction is
    /// live on it (a fault's own deviation is the reaction measure's, DR-8), each tick adds its horizontal distance to the route's polyline, weighted by sim time. Value = the mean
    /// (m), lower is better (target 5 m); the time outside the <c>corridor</c> is in the reason. Not flown yet ⇒ Value 0, Score 0 (as <c>LandingAccuracy</c>: not flown is no pass).
    /// Reads the route (<c>RoutePlan</c>, a declared managed read — <c>AiBrainReads</c>) and the drone (declared). 0 B per steady tick (an index loop over the waypoints).
    /// </summary>
    public static class RouteAdherenceBehavior
    {
        public const string Kind = BehaviorNames.RouteAdherence;
        public const float DefaultTarget = 5f, DefaultCorridor = 10f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityLink Route; public EntityLink Drone; public float Target; public float Corridor;
            public double PrevAt; public byte Seen; public double Flown; public double SumDist; public double Outside; public byte NoDrone; public byte NoRoute;
            public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RouteAdherenceBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.RouteAdherence)]
        public static void Resolve(in RouteAdherenceParamsJsonDto authored, ref RouteAdherenceBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block
            {
                Common = ObjectiveCommonBlock.From(in authored.Common), Route = authored.Route, Drone = authored.Drone,
                Target = authored.Target ?? DefaultTarget, Corridor = authored.Corridor is > 0f ? authored.Corridor.Value : DefaultCorridor, ShownValue = float.NaN,
            };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Seen = 0; b.Flown = 0; b.SumDist = 0; b.Outside = 0; b.ShownValue = float.NaN; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                double dt = b.Seen != 0 ? Math.Max(0, f.Now - b.PrevAt) : 0;
                b.Seen = 1; b.PrevAt = f.Now;
                var drone = OperatedDrones.Of(world, b.Common.Subject.Resolve(world), in b.Drone);
                var route = b.Route.Ref.Resolve(world);
                b.NoDrone = (byte)(drone.IsNull ? 1 : 0);
                var plan = !route.IsNull && world.IsAlive(route) && world.HasManagedComponent<Hrot.Map.Common.Components.RoutePlan>(route)
                    ? ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<Hrot.Map.Common.Components.RoutePlan>(route) : null;
                b.NoRoute = (byte)(plan == null || plan.Waypoints.Count == 0 ? 1 : 0);
                if (b.NoDrone == 0 && b.NoRoute == 0 && dt > 0 && Flying(world, drone) && !AnyLive(world, drone))
                {
                    var at = world.GetComponentRO<SimTransform>(drone).Position;
                    float d = DistanceToRoute(new Vector2(at.X, at.Y), plan!);
                    b.Flown += dt; b.SumDist += d * dt;
                    if (d > b.Corridor) b.Outside += dt;
                }
                float mean = b.Flown > 0 ? (float)(b.SumDist / b.Flown) : 0f;
                s.Target = b.Target; s.Value = mean;
                int shape = (b.Flown > 0 ? 4 : 0) + b.NoDrone * 2 + b.NoRoute;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, shape + (int)Math.Round(b.Outside) * 8, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        b.NoDrone != 0 ? "no drone found for the subject"
                        : b.NoRoute != 0 ? "no route (the route entity has no waypoints)"
                        : b.Flown > 0 ? $"{MarksmanshipHost.Num(mean, "0.0")} m off the route on average, {MarksmanshipHost.Num((float)b.Outside, "0")} s outside the corridor" : "not flown yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.Flown <= 0) s.Score = 0f;   // not flown is not a pass
            return NodeStatus.Running;
        }

        private static bool Flying(EntityRepository w, Entity drone)
            => w.HasComponent<SimTransform>(drone) && w.HasComponent<FlightState>(drone) && w.GetComponentRO<FlightState>(drone).Airborne != 0
               && w.HasComponent<DroneLink>(drone) && w.GetComponentRO<DroneLink>(drone).Phase != PilotPhase.Grounded;

        /// <summary>Any malfunction live (active or isolated) on the drone — its deviation is the fault's, not the pilot's.</summary>
        private static bool AnyLive(EntityRepository w, Entity drone)
        {
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(drone)) return false;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(drone);
            for (int i = 0; i < Malfunctions.Capacity; i++) if (m.Rows[i].IsLive) return true;
            return false;
        }

        /// <summary>The horizontal distance from <paramref name="p"/> to the route's polyline (its waypoints in order; closed when it loops). 0 B.</summary>
        public static float DistanceToRoute(Vector2 p, Hrot.Map.Common.Components.RoutePlan plan)
        {
            var w = plan.Waypoints;
            int n = w.Count;
            if (n == 1) return Vector2.Distance(p, new Vector2(w[0].Position.X, w[0].Position.Y));
            float best = float.MaxValue;
            int segs = plan.IsLoop ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                var a = new Vector2(w[i].Position.X, w[i].Position.Y);
                var c = new Vector2(w[(i + 1) % n].Position.X, w[(i + 1) % n].Position.Y);
                var ab = c - a;
                float len2 = ab.LengthSquared();
                float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }

        [Behavior(BehaviorNames.RouteAdherence, Params = typeof(RouteAdherenceParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.RouteAdherence, Curated = true, Group = "Library/Objectives", ParamsType = typeof(RouteAdherenceBlackboard))]
        public static BTreeBuilder<RouteAdherenceBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<RouteAdherenceBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
