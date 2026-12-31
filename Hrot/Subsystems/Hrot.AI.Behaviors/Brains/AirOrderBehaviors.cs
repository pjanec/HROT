using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>The params of <see cref="AirOrderNodes.FlyTo"/>: a point and the height above the ground to hold over it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FlyToParams
    {
        public float X;
        public float Y;
        /// <summary>Height above the ground (m); 0 ⇒ <see cref="AirOrderNodes.DefaultCruiseHeightAgl"/>.</summary>
        public float HeightAgl;
        /// <summary>Speed (m/s); 0 ⇒ the aircraft's own.</summary>
        public float Speed;
        /// <summary>Arrival radius (m); 0 ⇒ <see cref="AirOrderNodes.DefaultArrivalRadius"/>.</summary>
        public float ArrivalRadius;
        /// <summary>Runtime: 1 once this node's move is on the locomotion channel — never authored.</summary>
        [JsonIgnore] public byte Issued;
    }

    /// <summary>
    /// ⭐ <c>CE-2173</c> (B4, R-2015; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §7) — what an aircraft does with an order. One node
    /// so far: <see cref="FlyTo"/> — a MOVE through the air to the point at a height above the ground there. 📐 Before it an aircraft's
    /// Move fell to <c>PlatformMove</c>, which moves ON THE SURFACE: a helicopter flew down to the ground point.
    /// </summary>
    public static class AirOrderNodes
    {
        /// <summary>The height an order flies at when it names none (m above the ground).</summary>
        public const float DefaultCruiseHeightAgl = 120f;
        /// <summary>The arrival radius when the order names none (m).</summary>
        public const float DefaultArrivalRadius = 20f;

        /// <summary>The 3-D point <paramref name="p"/> means: (X, Y) at <c>HeightAgl</c> above the ground the world query reports there.</summary>
        public static Vector3 PointOf(in FlyToParams p, EntityRepository world)
        {
            return new Vector3(p.X, p.Y, SurfaceAt(world, p.X, p.Y) + (p.HeightAgl > 0f ? p.HeightAgl : DefaultCruiseHeightAgl));
        }

        /// <summary>An order's height closer than this to the surface is read as "not given" (m): an order's point is on the ground unless somebody means a height.</summary>
        public const float MinOrderedAgl = 30f;

        /// <summary>⭐ <c>CE-15016</c> — what an aircraft's height is counted from: the ground, or the water's surface over it (still level) — ⛔ never the sea bed. No terrain on this node ⇒ 0.</summary>
        public static float SurfaceAt(EntityRepository world, float x, float y)
        {
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(x, y) ?? 0f;
            if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return ground;
            var water = Fdp.Toolkit.Terrain.TerrainWater.Of(terrain);
            return water.Any && water.At(new Vector2(x, y)) is { } body ? MathF.Max(ground, Fdp.Toolkit.Terrain.TerrainWater.LevelOf(terrain, body)) : ground;
        }

        /// <summary>⭐⭐ <c>CE-15016</c> — the ONE reading of an order's height for an aircraft (<c>AirPlatformMove</c>, and <c>MoveToLocation</c> of a plane, CE-18071): the height above the surface it means, or 0 = "not given" (cruise
        /// height). Given = a height at least <see cref="MinOrderedAgl"/> above the surface there; <see cref="WorldPoint.HeightNotGiven"/> lies far below.</summary>
        public static float OrderedAgl(EntityRepository world, float x, float y, float z)
        {
            float agl = z - SurfaceAt(world, x, y);
            return agl >= MinOrderedAgl ? agl : 0f;
        }

        [SharedAiAction]
        public static NodeStatus FlyTo(ref FlyToParams p, Entity self, EntityRepository world)
        {
            // ⭐⭐ CE-10005 (AC-9, RV-14) — a TRANSIT's missile defence, through THE ONE MissileDefence (a MoveTo flight: the beam break, a helicopter
            //   drops to its evade height); while it runs the move waits, and when it ends the move is issued again from where the aircraft is
            if (Defend(self, world, PointOf(in p, world), p.HeightAgl > 0f ? p.HeightAgl : DefaultCruiseHeightAgl, p.Speed)) { p.Issued = 0; return NodeStatus.Running; }
            if (p.Issued == 0)
            {
                if (!LocomotionMoveTo.Issue(world, self, PointOf(in p, world), p.Speed, p.ArrivalRadius > 0f ? p.ArrivalRadius : DefaultArrivalRadius, source: LocomotionMoveTo.OrderSource(world, self)))
                    return NodeStatus.Failure;
                p.Issued = 1;
                return NodeStatus.Running;
            }
            return LocomotionMoveTo.Status(world, self);
        }

        /// <summary>
        /// ⭐⭐ CE-10006 (AC-9, R-10030) — a ROUTE transit's defence (<c>FollowRoute</c>, every aircraft's route order): true while the one
        /// <see cref="MissileDefence"/> runs (its beam break is on the locomotion channel, so the route action waits); when it ends the route
        /// action re-activates and the motion node RESUMES the route at the first waypoint not yet passed (<c>AirRoute.ResumeIndex</c>). An
        /// AIRCRAFT only — a ground unit's route is untouched. The break flies on along the present heading at the transit's height rules
        /// (a plane ≥ <see cref="AirAttackNodes.EvadeHeightAglPlane"/> above the ground, a helicopter down to its evade height).
        /// </summary>
        public static bool DefendRoute(Entity self, EntityRepository world)
        {
            if (!Fdp.Toolkit.Motion.Locomotions.InAir(world, self) || !world.HasComponent<SimTransform>(self)) return false;
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            var v = world.HasComponent<SimVelocity>(self) ? world.GetComponentRO<SimVelocity>(self).Linear : Vector3.Zero;
            var dir = new Vector2(v.X, v.Y);
            dir = dir.LengthSquared() > 1f ? Vector2.Normalize(dir) : Vector2.UnitY;
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f;
            float agl = MathF.Max(1f, at.Z - ground);
            return Defend(self, world, new Vector3(at.X + dir.X * 1000f, at.Y + dir.Y * 1000f, ground + agl), agl, 0f);
        }

        /// <summary>⭐ CE-10005 (AC-9) — a transit's defence — ⭐ CE-4619 also the radar escape (a Move toward <paramref name="to"/>, flown <paramref name="heightAgl"/> above the
        /// ground): true while it runs (its beam break is on the locomotion channel). Only an aircraft with a defence state type and a missile
        /// warning ever enters it.</summary>
        public static bool Defend(Entity self, EntityRepository world, Vector3 to, float heightAgl, float speed)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.MissileWarning>()
                || !world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.MissileDefenceState>()
                || (!world.HasComponent<Fdp.Toolkit.Combat.Components.MissileWarning>(self) && !world.HasComponent<Fdp.Toolkit.Motion.MissileDefenceState>(self)
                    && !MissileDefence.RadarTracked(world, self)))   // ⭐ CE-4619 — a radar-only-tracked aircraft gets the state too (Store adds it WITH its value)
                return false;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            Vector3 at = world.HasComponent<SimTransform>(self) ? (Vector3)world.GetComponentRO<SimTransform>(self).Position : Vector3.Zero;
            bool rotor = Fdp.Toolkit.Motion.Locomotions.Of(world, self) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft;
            var dir = new Vector2(to.X - at.X, to.Y - at.Y);
            var flight = new MissileDefence.Flight
            {
                Fighter = false, MoveZ = rotor ? to.Z - heightAgl + AirAttackNodes.EvadeHeightAglRotor
                    : MathF.Max(at.Z, (Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f) + AirAttackNodes.EvadeHeightAglPlane),
                Speed = speed, FallbackDir = dir.LengthSquared() > 1f ? Vector2.Normalize(dir) : Vector2.UnitY, Goal = new Vector2(to.X, to.Y), HasGoal = true,
            };
            return MissileDefence.Transit(world, self, now, in flight);
        }
    }

    /// <summary>⭐ <c>CE-2173</c> — MOVE for an aircraft (<c>AirPlatform</c>, every DIS air platform): fly to the order's point at the height the order
    /// gives (⭐ CE-15016, <see cref="AirOrderNodes.OrderedAgl"/>), else at the cruise height above the surface there. More specific than <c>PlatformMove</c> (R-278), so no aircraft moves on the surface.</summary>
    public static class AirPlatformMoveBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct AirPlatformMoveBlackboard
        {
            public FlyToParams Fly;
        }

        [BehaviorResolver(BehaviorNames.AirPlatformMove)]
        public static void Resolve(in MoveOrder order, ref AirPlatformMoveBlackboard block, EntityRepository world, Entity self)
        {
            var at = (System.Numerics.Vector3)order.Location;
            block.Fly = new FlyToParams { X = at.X, Y = at.Y, HeightAgl = AirOrderNodes.OrderedAgl(world, at.X, at.Y, at.Z), Speed = order.Speed, ArrivalRadius = order.ArrivalRadius };
        }

        [Behavior(BehaviorNames.AirPlatformMove, Params = typeof(MoveOrder), Categories = BehaviorCategory.MilitaryApc)]
        [BTreeDefinition(BehaviorNames.AirPlatformMove, Curated = true, Group = "Library/Orders", ParamsType = typeof(AirPlatformMoveBlackboard))]
        public static BTreeBuilder<AirPlatformMoveBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<AirPlatformMoveBlackboard, BTreeContext>().Action(bb => bb.Fly, AirOrderNodes.FlyTo);
    }
}
