using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Perception.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13033</c> — the raid's state: the area, its stage, home, and the ONE drone attack it hands each drop to.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneRaidParams
    {
        public const byte StageTransit = 0, StageSearch = 1, StageDrop = 2, StageRearm = 3, StageDown = 4;

        public Vector3 Area;
        public float RadiusM;
        public byte Stage;
        public byte Started;
        public SimInstant NextSteer;
        /// <summary>Where it began (home when no drone post names it).</summary>
        public Vector3 Home;
        /// <summary>The hover-drop on one target (<see cref="AirAttackNodes.Run"/>, profile HoverDrop).</summary>
        public AirAttackParams Attack;
        public AirAttackState State;
        /// <summary>⭐ CE-13086 — since when its radio has been lost (0 = it is not).</summary>
        public SimInstant LinkLostSince;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13033</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §5.3, DW-1) — <c>DroneBomberRaid</c>: a bomber quadcopter raids
    /// an AREA — <b>Transit</b> to it · <b>Search</b> it (the ONE search circle, 60 m; its camera — thermal at night is the sensor's) for a STATIC
    /// target (a man in a hole, a parked vehicle, a dugout's crew: still, its camera sees it now; scored by <see cref="DroneTargets.Score"/>) ·
    /// <b>HoverOver</b> and <b>Drop</b> through the ONE hover-drop (<see cref="AirAttackNodes.Run"/>: the hover, the weapon brain's drop on the cue) ·
    /// rounds left ⇒ Search again (it does not fly home between drops) · the rack empty, or its battery at the reserve ⇒ <b>ReturnToRearm</b>: to its
    /// post's launch point (else where it began), lands ⇒ Success (the operator re-arms and re-launches). Battery out or jammed ⇒ down where it is.
    /// <para>⭐ Parallel (R-4212): it writes only its own locomotion channel and node state; it reads its own memory.</para>
    /// </summary>
    public static class DroneBomberRaidBehavior
    {
        /// <summary>Transit and search height (m AGL) · a target is STILL under this speed (m/s) · seen this recently (s) · the battery reserve ·
        /// home: the descent begins this close (m).</summary>
        public const float SearchHeightAgl = 60f, StillMps = 0.5f, SeenSeconds = 3f, ReserveShare = 0.25f, LandNearM = 15f, HomeArrivalM = 5f;
        public const double SteerPeriod = AirAttackNodes.SteerPeriod;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public DroneRaidParams Raid;
        }

        [BehaviorResolver(BehaviorNames.DroneBomberRaid)]
        public static void Resolve(in DroneBomberRaidOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Raid = new DroneRaidParams
            {
                Area = (Vector3)order.Location,
                RadiusM = order.RadiusM > 0f ? order.RadiusM : AirAttackNodes.DefaultSearchRadiusM,
            };
        }

        [Behavior(BehaviorNames.DroneBomberRaid, Classes = new[] { "Uav" }, Params = typeof(DroneBomberRaidOrder), Categories = BehaviorCategory.MilitaryApc,
                  Description = "A bomber drone raids an area: drops on still targets (holes, parked vehicles) until its rack is empty, then flies home to re-arm.")]
        [BTreeDefinition(BehaviorNames.DroneBomberRaid, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Raid, Raid);

        /// <summary>One tick of the raid (see the class).</summary>
        [SharedAiAction]
        public static NodeStatus Raid(ref DroneRaidParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0)
            {
                p.Started = 1;
                p.Home = at;
                p.Stage = new Vector2(at.X - p.Area.X, at.Y - p.Area.Y).Length() > 1.2f * p.RadiusM ? DroneRaidParams.StageTransit : DroneRaidParams.StageSearch;
            }
            // ⭐ CE-13086 — the radio lost: THE link-loss rule (piloted: hold, then down · supervised: on, then home to re-arm · autonomous: on)
            var link = p.Stage == DroneRaidParams.StageDown ? DroneLinkAction.Fly : DroneLinkPolicy.Decide(world, self, ref p.LinkLostSince, now);
            if (p.Stage != DroneRaidParams.StageDown && (DroneBatteries.Empty(world, self) || DroneJamming.Jammed(world, self, at) || link == DroneLinkAction.Down))
            {
                p.Stage = DroneRaidParams.StageDown;
                p.NextSteer = default;
            }
            if (link == DroneLinkAction.Home && p.Stage != DroneRaidParams.StageDown) p.Stage = DroneRaidParams.StageRearm;
            if (p.Stage != DroneRaidParams.StageDown && link == DroneLinkAction.Hold)
                return Steer(ref p, world, self, now, at, 0f);
            if (p.Stage is DroneRaidParams.StageTransit or DroneRaidParams.StageSearch && DroneBatteries.Remaining(world, self) <= ReserveShare)
            {
                p.Stage = DroneRaidParams.StageRearm;
                p.NextSteer = default;
            }
            switch (p.Stage)
            {
                case DroneRaidParams.StageDown:
                    {
                        if (world.HasComponent<FlightState>(self) && world.GetComponentRO<FlightState>(self).Airborne == 0) return NodeStatus.Success;
                        float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f;
                        return Steer(ref p, world, self, now, new Vector3(at.X, at.Y, ground), 0f);
                    }
                case DroneRaidParams.StageRearm:
                    return Rearm(ref p, world, self, at, now);
                case DroneRaidParams.StageDrop:
                    {
                        var status = AirAttackNodes.Run(ref p.Attack, ref p.State, self, world);
                        if (p.State.Fired != 0 || status != NodeStatus.Running)
                        {
                            // dropped (or the target is gone): rounds left ⇒ search on, never home between drops; the rack empty ⇒ re-arm
                            p.Stage = AirCombatNodes.Rounds(world, self, p.State.Mount) > 0 ? DroneRaidParams.StageSearch : DroneRaidParams.StageRearm;
                            p.NextSteer = default;
                            if (status == NodeStatus.Failure && p.Stage == DroneRaidParams.StageSearch) return NodeStatus.Failure;
                        }
                        return NodeStatus.Running;
                    }
                case DroneRaidParams.StageTransit:
                    if (new Vector2(at.X - p.Area.X, at.Y - p.Area.Y).Length() <= p.RadiusM) { p.Stage = DroneRaidParams.StageSearch; p.NextSteer = default; return NodeStatus.Running; }
                    return Steer(ref p, world, self, now, Above(world, p.Area, SearchHeightAgl), AirOrderNodes.DefaultArrivalRadius);
                default:
                    {
                        var target = StillTarget(world, self, p.Area, p.RadiusM);
                        if (!target.IsNull)
                        {
                            p.Attack = new AirAttackParams { Target = target, Point = world.GetComponentRO<SimTransform>(target).Position };
                            p.State = default;
                            p.Stage = DroneRaidParams.StageDrop;
                            return AirAttackNodes.Run(ref p.Attack, ref p.State, self, world);
                        }
                        return Steer(ref p, world, self, now, Above(world, AirAttackNodes.SearchCircle(at, p.Area, p.RadiusM), SearchHeightAgl), AirAttackNodes.CircleArrivalM(p.RadiusM));
                    }
            }
        }

        /// <summary>The best STILL hostile its camera sees now inside the area (the dive's score: freshness × the drop's share of a kill × the kind's
        /// weight); Null none.</summary>
        public static unsafe Entity StillTarget(EntityRepository world, Entity self, Vector3 centre, float radius)
        {
            if (!world.IsComponentTypeRegistered<TargetMemory>() || !world.HasComponent<TargetMemory>(self)) return Entity.Null;
            ref readonly var memory = ref world.GetComponentRO<TargetMemory>(self);
            var best = Entity.Null;
            float bestScore = 0f;
            for (int i = 0; i < memory.Count; i++)
            {
                if (TargetMemory.IsAnonymous(in memory, i)) continue;
                if (new Vector2(memory.PositionsX[i] - centre.X, memory.PositionsY[i] - centre.Y).Length() > radius) continue;
                if (!DroneTargets.SeenWithin(world, memory.LastSeenTick[i], SeenSeconds)) continue;
                var e = new Entity((ulong)memory.EntityIds[i]);
                if (!world.IsAlive(e) || !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, e) || !DroneTargets.IsHostile(world, self, e)) continue;
                if (Locomotions.IsAircraft(world, e)) continue;
                if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, e, out _, out var v) || new Vector2(v.X, v.Y).Length() >= StillMps) continue;
                float score = DroneTargets.Score(world, self, e, memory.Freshness[i]);
                if (score <= 0f) score = 1e-3f * MathF.Max(memory.Freshness[i], 1e-3f);   // a drop rack with no stated damage still drops
                if (score > bestScore) { bestScore = score; best = e; }
            }
            return best;
        }

        private static NodeStatus Rearm(ref DroneRaidParams p, EntityRepository world, Entity self, Vector3 at, double now)
        {
            var home = p.Home;
            var hq = DroneHqs.HqOf(world, self);
            if (!hq.IsNull && DroneHqs.Stands(world, hq) && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, hq, out var t)
                && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() is { } d)
                home = DroneHqs.LaunchPointOf(world, hq, d.LaunchForwardM);
            bool near = new Vector2(at.X - home.X, at.Y - home.Y).Length() <= LandNearM;
            if (near && world.HasComponent<FlightState>(self) && world.GetComponentRO<FlightState>(self).Airborne == 0) return NodeStatus.Success;
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(home.X, home.Y) ?? home.Z;
            return Steer(ref p, world, self, now, new Vector3(home.X, home.Y, near ? ground : ground + SearchHeightAgl), near ? 0f : HomeArrivalM);
        }

        private static Vector3 Above(EntityRepository world, Vector3 at, float heightAgl)
            => new(at.X, at.Y, (Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f) + heightAgl);

        private static NodeStatus Steer(ref DroneRaidParams p, EntityRepository world, Entity self, double now, Vector3 to, float arrival)
        {
            if (now < (double)p.NextSteer) return NodeStatus.Running;
            p.NextSteer = (SimInstant)(now + SteerPeriod);
            float speed = world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self).MaxSpeedMps : 15f;
            return LocomotionMoveTo.Issue(world, self, to, speed > 0f ? speed : 15f, arrival, source: MoveSource.Attack) ? NodeStatus.Running : NodeStatus.Failure;
        }
    }

    /// <summary>⭐ <c>CE-13033</c> — the authored order: the area to raid (a point) and its radius (m; 0 ⇒ 150).</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneBomberRaidOrder
    {
        public const string BehaviorId = BehaviorNames.DroneBomberRaid;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        [System.Text.Json.Serialization.JsonPropertyName("RadiusM")] public float RadiusM;
    }
}
