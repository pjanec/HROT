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
    /// <summary>⭐ <c>CE-13032</c> — the hunt's state: the area, its stage, the dive it hands a target to (the ONE drone attack), the spot it loiters
    /// over, and the heard spots it has already baited.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneHuntParams
    {
        public const byte StageTransit = 0, StageSearch = 1, StagePursue = 2, StageBait = 3, StageLoiter = 4;
        public const int MaxBaited = 4;

        /// <summary>The hunted area (the order's point) and its radius (m).</summary>
        public Vector3 Area;
        public float RadiusM;
        public byte Stage;
        public byte Started;
        public byte BaitedCount;
        public SimInstant Until;
        public SimInstant NextSteer;
        /// <summary>The bait's or the loiter's spot.</summary>
        public Vector3 Spot;
        /// <summary>The target it lost sight of (Loiter), Null otherwise.</summary>
        public Entity Lost;
        public Vector3 Baited0, Baited1, Baited2, Baited3;
        /// <summary>The dive, handed a target in Pursue (<see cref="AirAttackNodes.Run"/>).</summary>
        public AirAttackParams Attack;
        public AirAttackState State;
        /// <summary>⭐ CE-13086 — since when its radio has been lost outside the dive (0 = it is not).</summary>
        public SimInstant LinkLostSince;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13032</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §5.2, DW-1) — <c>DroneFpvHunt</c>: an FPV hunting an AREA as
    /// on the front — <b>Transit</b> there low and fast · <b>Search</b> it (the ONE search circle, <see cref="AirAttackNodes.SearchCircle"/>) for a
    /// target its camera sees now (<see cref="DroneTargets.Pick"/> with the role priority, CE-13034) · <b>Pursue</b> and <b>Dive</b> through the ONE
    /// drone attack (<see cref="AirAttackNodes.Run"/>: the operator's delay, the commit) · <b>Loiter</b> over the spot of a target it lost sight of
    /// before the commit (a man who dropped into a hole is not forgotten — its memory keeps the spot, which the observer chain reports), back to the
    /// dive if he shows again · <b>Bait</b> over a spot it only HEARD (an anonymous contact): it hovers low in sight to draw fire, and a man who fires
    /// at it is seen. Battery out or jammed ⇒ the attack's own way down.
    /// <para>⭐ Parallel (R-4212): it writes only its own locomotion channel and node state; it reads its own memory.</para>
    /// </summary>
    public static class DroneFpvHuntBehavior
    {
        /// <summary>Transit height (m AGL — low) · search height (m AGL) · bait height (m AGL — low, in sight) · loiter height and radius (m) ·
        /// a target is LOST when its camera has not seen it this long (s) · the loiter budget (s) · the bait time (s) · a heard spot is bait only this
        /// fresh (s) · two heard spots this close are one (m) · a target is picked only this fresh (s).</summary>
        public const float TransitHeightAgl = 20f, SearchHeightAgl = 60f, BaitHeightAgl = 15f, LoiterHeightAgl = 40f, LoiterRadiusM = 30f,
                           LostAfterSeconds = 3f, LoiterSeconds = 60f, BaitSeconds = 20f, BaitFreshSeconds = 30f, BaitSameSpotM = 25f,
                           PickFreshSeconds = 2f;
        public const double SteerPeriod = AirAttackNodes.SteerPeriod;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public DroneHuntParams Hunt;
        }

        [BehaviorResolver(BehaviorNames.DroneFpvHunt)]
        public static void Resolve(in DroneFpvHuntOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Hunt = new DroneHuntParams
            {
                Area = (Vector3)order.Location,
                RadiusM = order.RadiusM > 0f ? order.RadiusM : AirAttackNodes.DefaultSearchRadiusM,
            };
        }

        [Behavior(BehaviorNames.DroneFpvHunt, Classes = new[] { "Uav" }, Params = typeof(DroneFpvHuntOrder), Categories = BehaviorCategory.MilitaryApc,
                  Description = "An FPV hunts an area: transit low, search, dive on what it sees, loiter over a target it lost, bait what it only heard.")]
        [BTreeDefinition(BehaviorNames.DroneFpvHunt, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Hunt, Hunt);

        /// <summary>One tick of the hunt (see the class).</summary>
        [SharedAiAction]
        public static NodeStatus Hunt(ref DroneHuntParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0)
            {
                p.Started = 1;
                p.Stage = new Vector2(at.X - p.Area.X, at.Y - p.Area.Y).Length() > 1.2f * p.RadiusM ? DroneHuntParams.StageTransit : DroneHuntParams.StageSearch;
            }
            // battery out or jammed: the ONE attack's way down (it checks both first)
            if (p.Stage != DroneHuntParams.StagePursue && (DroneBatteries.Empty(world, self) || DroneJamming.Jammed(world, self, at)))
                return BeginAttack(ref p, Entity.Null, at, world, self);
            // ⭐ CE-13086 — the radio lost outside the dive: THE link-loss rule (in the dive the attack applies it itself)
            if (p.Stage != DroneHuntParams.StagePursue)
            {
                var link = DroneLinkPolicy.Decide(world, self, ref p.LinkLostSince, now);
                if (link == DroneLinkAction.Down)
                {
                    BeginAttack(ref p, Entity.Null, at, world, self);
                    p.State.BatteryOut = AirAttackNodes.BatteryOutJammed;   // the attack's own "down where it is"
                    return NodeStatus.Running;
                }
                if (link == DroneLinkAction.Hold) return Fly(ref p, self, world, now, at, HoldHeightAgl(world, at), HoverArrivalM);
                if (link == DroneLinkAction.Home)
                {
                    var home = AirAttackNodes.DroneHome(world, self, at, SearchHeightAgl);
                    return Fly(ref p, self, world, now, home, SearchHeightAgl);
                }
            }

            switch (p.Stage)
            {
                case DroneHuntParams.StagePursue:
                    return Pursue(ref p, self, world, at, now);
                case DroneHuntParams.StageLoiter:
                    if (Seen(world, self, p.Lost, out _)) return BeginAttack(ref p, p.Lost, at, world, self);
                    if (now >= (double)p.Until) { p.Lost = Entity.Null; p.Stage = DroneHuntParams.StageSearch; p.NextSteer = default; return NodeStatus.Running; }
                    return Circle(ref p, self, world, at, now, p.Spot, LoiterRadiusM, LoiterHeightAgl);
                case DroneHuntParams.StageBait:
                    {
                        var shooter = DroneTargets.Pick(world, self, p.Area, p.RadiusM, PickFreshSeconds);
                        if (!shooter.IsNull) return BeginAttack(ref p, shooter, at, world, self);
                        if (now >= (double)p.Until) { p.Stage = DroneHuntParams.StageSearch; p.NextSteer = default; return NodeStatus.Running; }
                        return Hover(ref p, self, world, now, p.Spot, BaitHeightAgl);
                    }
                case DroneHuntParams.StageTransit:
                    if (new Vector2(at.X - p.Area.X, at.Y - p.Area.Y).Length() <= p.RadiusM) { p.Stage = DroneHuntParams.StageSearch; p.NextSteer = default; return NodeStatus.Running; }
                    return Fly(ref p, self, world, now, p.Area, TransitHeightAgl);
                default:
                    {
                        var picked = DroneTargets.Pick(world, self, p.Area, p.RadiusM, PickFreshSeconds);
                        if (!picked.IsNull) return BeginAttack(ref p, picked, at, world, self);
                        if (Heard(ref p, world, self, out var spot))
                        {
                            p.Spot = spot;
                            p.Until = (SimInstant)(now + BaitSeconds);
                            p.Stage = DroneHuntParams.StageBait;
                            p.NextSteer = default;
                            Remember(ref p, spot);
                            return NodeStatus.Running;
                        }
                        return Circle(ref p, self, world, at, now, p.Area, p.RadiusM, SearchHeightAgl);
                    }
            }
        }

        /// <summary>The dive on <paramref name="target"/> (the ONE attack, pursued at once); with no target, the attack's own search — used only to come
        /// down when the battery is out or the link jammed.</summary>
        private static NodeStatus BeginAttack(ref DroneHuntParams p, Entity target, Vector3 at, EntityRepository world, Entity self)
        {
            p.Attack = new AirAttackParams
            {
                Target = target,
                Point = !target.IsNull && world.HasComponent<SimTransform>(target) ? world.GetComponentRO<SimTransform>(target).Position : at,
                SearchRadiusM = p.RadiusM,
            };
            p.State = default;
            p.Stage = DroneHuntParams.StagePursue;
            return AirAttackNodes.Run(ref p.Attack, ref p.State, self, world);
        }

        private static NodeStatus Pursue(ref DroneHuntParams p, Entity self, EntityRepository world, Vector3 at, double now)
        {
            var target = p.Attack.Target;
            // ⭐ the camera lost him before the commit (he dropped into a hole, behind a wall): turn away and LOITER over his last spot
            if (!target.IsNull && AirAttackNodes.PursuingUncommitted(in p.State)
                && DroneTargets.LastSeen(world, self, target, LostAfterSeconds, out var spot, out bool fresh) && !fresh)
            {
                p.Lost = target;
                p.Spot = spot;
                p.Until = (SimInstant)(now + LoiterSeconds);
                p.Stage = DroneHuntParams.StageLoiter;
                p.NextSteer = default;
                return NodeStatus.Running;
            }
            var status = AirAttackNodes.Run(ref p.Attack, ref p.State, self, world);
            if (status == NodeStatus.Success && !target.IsNull)
            {
                // the target is down before the impact: hunt on
                p.Stage = DroneHuntParams.StageSearch;
                p.NextSteer = default;
                return NodeStatus.Running;
            }
            return status;
        }

        /// <summary>Is <paramref name="target"/> seen by its camera now (within <see cref="PickFreshSeconds"/>)?</summary>
        private static bool Seen(EntityRepository world, Entity self, Entity target, out Vector3 where)
        {
            where = default;
            return !target.IsNull && world.IsAlive(target) && Fdp.Toolkit.Combat.Injury.IsInTheFight(world, target)
                   && DroneTargets.LastSeen(world, self, target, PickFreshSeconds, out where, out bool fresh) && fresh;
        }

        /// <summary>A fresh HEARD spot (an anonymous contact) inside the area it has not baited yet.</summary>
        private static unsafe bool Heard(ref DroneHuntParams p, EntityRepository world, Entity self, out Vector3 spot)
        {
            spot = default;
            if (!world.IsComponentTypeRegistered<TargetMemory>() || !world.HasComponent<TargetMemory>(self)) return false;
            ref readonly var memory = ref world.GetComponentRO<TargetMemory>(self);
            for (int i = 0; i < memory.Count; i++)
            {
                if (!TargetMemory.IsAnonymous(in memory, i) || TargetMemory.IsBurst(in memory, i)) continue;
                var s = new Vector3(memory.PositionsX[i], memory.PositionsY[i], memory.PositionsZ[i]);
                if (new Vector2(s.X - p.Area.X, s.Y - p.Area.Y).Length() > p.RadiusM) continue;
                if (!DroneTargets.SeenWithin(world, memory.LastSeenTick[i], BaitFreshSeconds) || Baited(in p, s)) continue;
                spot = s;
                return true;
            }
            return false;
        }

        private static bool Baited(in DroneHuntParams p, Vector3 s)
        {
            for (int i = 0; i < p.BaitedCount; i++)
            {
                var b = i switch { 0 => p.Baited0, 1 => p.Baited1, 2 => p.Baited2, _ => p.Baited3 };
                if (new Vector2(s.X - b.X, s.Y - b.Y).Length() <= BaitSameSpotM) return true;
            }
            return false;
        }

        private static void Remember(ref DroneHuntParams p, Vector3 s)
        {
            int k = p.BaitedCount < DroneHuntParams.MaxBaited ? p.BaitedCount++ : DroneHuntParams.MaxBaited - 1;
            switch (k) { case 0: p.Baited0 = s; break; case 1: p.Baited1 = s; break; case 2: p.Baited2 = s; break; default: p.Baited3 = s; break; }
        }

        private static NodeStatus Circle(ref DroneHuntParams p, Entity self, EntityRepository world, Vector3 at, double now, Vector3 centre, float radius, float height)
            => Fly(ref p, self, world, now, AirAttackNodes.SearchCircle(at, centre, radius), height, AirAttackNodes.CircleArrivalM(radius));

        private static NodeStatus Hover(ref DroneHuntParams p, Entity self, EntityRepository world, double now, Vector3 over, float height)
            => Fly(ref p, self, world, now, over, height, HoverArrivalM);

        /// <summary>The bait's hover stands this close over its spot (m).</summary>
        public const float HoverArrivalM = 2f;

        /// <summary>Where it is, as a height over the ground (the hold keeps its height).</summary>
        private static float HoldHeightAgl(EntityRepository world, Vector3 at)
            => MathF.Max(1f, at.Z - (Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f));

        private static NodeStatus Fly(ref DroneHuntParams p, Entity self, EntityRepository world, double now, Vector3 to, float heightAgl, float arrival = AirOrderNodes.DefaultArrivalRadius)
        {
            if (now < (double)p.NextSteer) return NodeStatus.Running;
            p.NextSteer = (SimInstant)(now + SteerPeriod);
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(to.X, to.Y) ?? 0f;
            float speed = world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self).MaxSpeedMps : 20f;
            return LocomotionMoveTo.Issue(world, self, new Vector3(to.X, to.Y, ground + heightAgl), speed, arrival, source: MoveSource.Attack)
                ? NodeStatus.Running : NodeStatus.Failure;
        }
    }

    /// <summary>⭐ <c>CE-13032</c> — the authored order: the area to hunt (a point) and its radius (m; 0 ⇒ the search default, 150 m).</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneFpvHuntOrder
    {
        public const string BehaviorId = BehaviorNames.DroneFpvHunt;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        [System.Text.Json.Serialization.JsonPropertyName("RadiusM")] public float RadiusM;
    }
}
