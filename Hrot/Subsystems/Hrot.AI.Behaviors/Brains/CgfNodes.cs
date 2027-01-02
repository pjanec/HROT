using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Determinism;   // ⭐ CE-2188 — SimRng moved to Fdp.Toolkits
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using CarKinem.Core;
using Fdp.Core;
using Fbt;
using Fbt.Compiler;
using Fbt.Runtime;
using Fbt.Serialization;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Logging;
using Fbt.Kernel;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// FastBTree action node delegates for CGF Brain-tier mission behaviors.
    /// Compiled into Hrot.AI.Behaviors so the FbtAssemblyHotReloader can load a fresh version without
    /// restarting the editor. ⚠ CE-447: an older header said a second copy lived in Hrot.CGF.Brains and had to
    /// be kept in sync — measured 2026-09-30, it does not exist; this is the only CgfNodes.
    /// </summary>
    public static class CgfNodes
    {

        // -- Channel write helpers --

        private static unsafe void WriteToLocomotionParams<T>(ref LocomotionChannel channel, T value)
            where T : unmanaged
        {
            Unsafe.As<byte, T>(ref channel.Params[0]) = value;
        }

        private static unsafe void WriteToWeaponParams<T>(ref WeaponChannel channel, T value)
            where T : unmanaged
        {
            Unsafe.As<byte, T>(ref channel.Params[0]) = value;
        }

        // -- Typed blackboard wrappers --
        // These single-field structs are used as the TBlackboard type in the
        // BTreeBuilder expression-binding overloads.  Fbt.SourceGen calculates
        // the byte offset of the Params field at compile time and emits a
        // zero-pointer bridge closure into FbtActionRegistrar.g.cs that projects
        // the runtime BrainBlackboard to the exact DTO using Unsafe.As.

        /// <summary>Typed blackboard wrapper for the MoveToLocation behavior.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct MoveToBlackboard { public MoveToLocationParams Params; }

        /// <summary>⭐ <c>CE-3710</c> — typed blackboard wrapper for an ORDER's move (<c>PersonMove</c> / <c>PlatformMove</c>).</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct OrderMoveBlackboard { public OrderMoveParams Params; }

        /// <summary>Typed blackboard wrapper for the FollowRoute behavior.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct FollowRouteBlackboard { public FollowRouteParams Params; }

        /// <summary>Typed blackboard wrapper for the JoinFormation behavior.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct JoinFormationBlackboard { public JoinFormationParams Params; }

        /// <summary>Typed blackboard wrapper for the FireAtTarget behavior.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct FireAtTargetBlackboard { public FireAtTargetParams Params; }

        // -- Param DTO structs --

        [StructLayout(LayoutKind.Sequential)]
        public struct MoveToLocationParams
        {
            public float X;
            public float Y;
            public float Speed;
            public float ArrivalRadius;
            /// <summary>⭐ CE-3130 — the actor's road use for this move (R-230); Unspecified ⇒ by the unit's class.</summary>
            public RoadUse RoadUse;
            /// <summary>⭐ CE-3824 — 1: an explicit swim / ford order (the move may cross the shore band's water). In the padding after <see cref="RoadUse"/>: the size is unchanged.</summary>
            public byte Ford;
            /// <summary>⭐ CE-16032 — a vehicle driving aboard: the sim second (+ 1) it first had to wait or try again; 0 = not yet. The node's own, never authored. In the padding: the size is unchanged.</summary>
            public ushort HeldSince;
            /// <summary>⭐ CE-16000 — the network id of the vehicle X / Y / <see cref="Z"/> are a place on (0 = the world).</summary>
            public int OnVehicle;
            /// <summary>⭐ CE-16000 — the place's height in the vehicle's frame (read only with <see cref="OnVehicle"/>).</summary>
            public float Z;
        }

        /// <summary>
        /// ⭐ <c>CE-3710</c> — an ORDER's move: the order's point WITH its height (<see cref="Z"/>; 0 = not given — the order layer's convention,
        /// <c>OrderPoints.Of(Vector2)</c>, CE-3713). ⛔ Not <see cref="MoveToLocationParams"/>: that is the blueprint MoveTo node's 2-D contract, its size pinned.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct OrderMoveParams
        {
            public float X;
            public float Y;
            /// <summary>The order's height (m); ⭐ CE-3713 (R-3150): <see cref="Fdp.Core.WorldPoint.HeightNotGiven"/> = not given ⇒ the surface nearest the mover's own level (0 is a real height).</summary>
            public float Z;
            public float Speed;
            public float ArrivalRadius;
            public RoadUse RoadUse;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FollowRouteParams
        {
            /// <summary>
            /// ID of the registered trajectory in the <see cref="TrajectoryPoolManager"/> to follow; 0 = not resolved yet.
            /// ⭐ CE-2145 — resolved from <see cref="RouteNetworkId"/> by <see cref="ResolveFollowRoute"/> at start, and again by
            /// <see cref="Action_WriteFollowRouteChannel"/> while the route is not compiled (the action caches it here).
            /// </summary>
            public int   TrajectoryId;
            public float Speed;
            public bool  Loop;
            /// <summary>⭐ CE-2145 — the route entity's network id, as the authored contract named it.</summary>
            public int  RouteNetworkId;
        }

        /// <summary>
        /// Blackboard DTO for the JoinFormation behavior.
        /// ⭐ CE-2134 — also JoinFormation's declared params DTO: the curated registrar parses the
        /// JSON straight into it (identity, no resolver), so it IS what the behaviour reads
        /// (the empty JoinFormationParamsJsonDto that anchored the old contract is deleted).
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        [Fdp.Core.ParamsDto]   // CE-3185 (R-2000): JoinFormation publishes it as its params DTO
        public struct JoinFormationParams
        {
            // Reserved for future extension: nothing reads them yet, and a caller sending {} leaves both zero.
            public Fdp.Toolkit.Replication.EntityLink LeaderNetworkId;
            public byte FormationTypeId;
        }

        /// <summary>
        /// Blackboard layout for the FireAtTarget behavior (20 bytes total):
        ///   [0..7]   TargetPacked (long)  - Entity.PackedValue of the target
        ///   [8..11]  MaxRounds    (int)   - 0 = unlimited
        ///   [12..15] CooldownSeconds (float) - seconds between shots
        ///   [16..19] RoundsFired  (int)   - runtime state, initialized to 0
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct FireAtTargetParams
        {
            /// <summary>Packed ECS entity value of the target. 0 = no target resolved yet.</summary>
            public long  TargetPacked;
            /// <summary>Maximum number of fire activations. 0 = unlimited.</summary>
            public int   MaxRounds;
            /// <summary>Seconds to wait between successive shots.</summary>
            public SimDuration CooldownSeconds;
            /// <summary>Runtime counter of fire activations (written back to blackboard).</summary>
            public int   RoundsFired;
        }

        // ⭐ CE-447 (2026-09-30): no private parse DTOs — the resolvers deserialise into the ONE authored contract,
        //   Hrot.Core's [Behavior(Params = …)] classes (the paramSchema a scenario is authored against). ⛔ The private
        //   copies here had drifted (float vs double, R-132: one producer per slot).

        /// <summary>
        /// Fallback travel speed (m/s) applied when a <c>MoveToLocation</c> params JSON
        /// does not carry an explicit <c>speed</c> field (e.g. legacy plans committed
        /// before the field was added).  Prevents a zero-speed command that would cause
        /// the entity to stand still indefinitely.
        /// </summary>
        private const float DefaultMoveToSpeed = 15f;

        // -- Parse methods (cold path, unsafe byte* accepted from engine delegate) --

        /// <summary>
        /// ⭐⭐ <c>CE-2023</c> ③ ("S8n") — the TYPED resolver: the authored contract (<see cref="Hrot.Map.Definitions.Behavior.MoveToLocationParamsJsonDto"/>,
        /// a struct now) in, the blackboard block out. ⭐ The generator registers BOTH arms from it — the JSON arm (a root
        /// assign, a scenario) and the from-bytes arm (a host's Behaviour Task binds the contract) — so a blueprint can start
        /// <c>MoveToLocation</c> with parameters. Geo coordinates win over Cartesian X/Y; no geo transform on the world ⇒
        /// the Cartesian pair. ⚠ An empty payload now means "not given" ⇒ the defaults (speed, 5 m), as <c>{}</c> always did.
        /// </summary>
        [Fdp.Toolkit.Behavior.BehaviorResolver("MoveToLocation")]
        public static void ResolveMoveTo(in Hrot.Map.Definitions.Behavior.MoveToLocationParamsJsonDto authored,
            ref MoveToLocationParams block, EntityRepository world, Entity self)
        {
            block = ConvertMoveTo(authored);   // ⭐ S0 item 5 (SR-135): the authored place is local metres — no geodetic transform here
        }

        /// <summary>The MoveTo conversion: the authored <c>Location</c> (JSON <c>target</c>, a <c>PointLink</c>, local metres) to the blackboard's X / Y.</summary>
        public static MoveToLocationParams ConvertMoveTo(
            in Hrot.Map.Definitions.Behavior.MoveToLocationParamsJsonDto authored)
        {
            var p = new MoveToLocationParams
            {
                Speed = authored.Speed > 0 ? (float)authored.Speed : DefaultMoveToSpeed,
                ArrivalRadius = authored.ArrivalRadius > 0 ? (float)authored.ArrivalRadius : 5f,
                X = authored.Location.Local.X,
                Y = authored.Location.Local.Y,
                RoadUse = authored.RoadUse,   // CE-3130
                Ford = authored.Ford ? (byte)1 : (byte)0,   // ⭐ CE-3824
                OnVehicle = authored.On.IsNone ? 0 : authored.On.Ref.NetworkId,   // ⭐ CE-16000
                Z = authored.Location.Local.Z,
            };
            return p;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2023</c> ③ ("S8n") — the TYPED resolver for <c>FireAtTarget</c>: the authored contract's network id is
        /// mapped to the local entity through the world's <c>NetworkEntityMap</c>; both arms (JSON, host bytes) come from it.
        /// </summary>
        [Fdp.Toolkit.Behavior.BehaviorResolver("FireAtTarget")]
        public static void ResolveFireAtTarget(in Hrot.Map.Definitions.Behavior.FireAtTargetParamsJsonDto authored,
            ref FireAtTargetParams block, EntityRepository world, Entity self)
        {
            var map = (world.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()
                ? world.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()
                : null) ?? new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            block = ConvertFireAtTarget(authored, map);
        }

        /// <summary>The FireAtTarget conversion, given the node's entity map.</summary>
        public static FireAtTargetParams ConvertFireAtTarget(
            in Hrot.Map.Definitions.Behavior.FireAtTargetParamsJsonDto authored,
            Fdp.Toolkit.Replication.Services.NetworkEntityMap entityMap)
        {
            long targetPacked = 0;
            if (!authored.TargetNetworkId.IsNone
                && entityMap.TryGetEntity(authored.TargetNetworkId.Ref.NetworkId, out var entity))
            {
                targetPacked = (long)entity.PackedValue;
            }
            else if (!authored.TargetNetworkId.IsNone)
            {
                BehaviorLog.ParseWarn("FireAtTarget TargetNetworkId=" + authored.TargetNetworkId.Ref.NetworkId + " not found in entity map; target will not fire.");
            }

            return new FireAtTargetParams
            {
                TargetPacked    = targetPacked,
                MaxRounds       = authored.MaxRounds,
                CooldownSeconds = authored.CooldownSeconds,
                RoundsFired     = 0,
            };
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2145</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §10, R-273) — the TYPED resolver for <c>FollowRoute</c>:
        /// the RECEIVER converts the authored route entity to its compiled trajectory, so any sender (mission, HTTP, order, SOP,
        /// scenario) may send the published <c>{routeEntityId, Speed, Loop}</c>. A route not compiled yet leaves
        /// <c>TrajectoryId = 0</c>; the action looks again each tick (it replaces the mission system's assignment retry).
        /// </summary>
        [Fdp.Toolkit.Behavior.BehaviorResolver("FollowRoute")]
        public static void ResolveFollowRoute(in Hrot.Map.Definitions.Behavior.FollowRouteParamsJsonDto authored,
            ref FollowRouteParams block, EntityRepository world, Entity self)
        {
            // ⚠ an empty params string reaches a typed resolver as default — null for this class DTO (BehaviorParams.FromBlockResolver).
            int route = authored is null || authored.RouteEntityId.IsNone ? 0 : authored.RouteEntityId.Ref.NetworkId;
            block = new FollowRouteParams
            {
                RouteNetworkId = route,
                Speed          = authored?.Speed ?? 0f,
                Loop           = authored?.Loop ?? false,
                TrajectoryId   = TryFindRouteTrajectory(world, route, out int trajectory) ? trajectory : 0,
            };
        }

        /// <summary>
        /// ⭐ <c>CE-2145</c> — THE lookup from a route entity's network id to its compiled trajectory (moved from the deleted
        /// sender-side <c>MissionControlBehaviorParamsHelper</c>): the entity through the one network-id resolver
        /// (<see cref="Fdp.Toolkit.Replication.Services.NetworkIdResolver"/>, BP-508), then its <c>RouteTrajectoryCache</c>.
        /// False while the route is unknown or not compiled (<c>TrajectoryId == 0</c>).
        /// </summary>
        public static bool TryFindRouteTrajectory(EntityRepository? world, int routeNetworkId, out int trajectoryId)
        {
            trajectoryId = 0;
            if (world is null || routeNetworkId <= 0 || !world.IsComponentTypeRegistered<Hrot.Map.Common.Components.RouteTrajectoryCache>())
                return false;
            var route = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, routeNetworkId);
            if (route == Entity.Null || !world.HasComponent<Hrot.Map.Common.Components.RouteTrajectoryCache>(route)) return false;
            trajectoryId = world.GetComponentRO<Hrot.Map.Common.Components.RouteTrajectoryCache>(route).TrajectoryId;
            return trajectoryId != 0;
        }

        // -- Action / Condition delegates --
        // ⭐ CE-504 C-2 — the shared C# node signature (ref P, Entity self, EntityRepository world), the same one the HSM
        //   binds. A JSON asset calls each per binding at its baked host offset (BTreeBridgeEmitCore); a curated tree binds
        //   it through SharedNodeBuilderExtensions. 📄 docs/blueprints/DESIGN_BTree_Node_Call_Shapes.md.

        /// <summary>
        /// ⭐⭐ <c>CE-3458</c> (P1, the bug queue) — did THIS behaviour's OWN activation of <paramref name="action"/> fail (the executor's
        /// <c>FailedUnreachable</c> / <c>FailedBlocked</c> / the no-progress watchdog)? 📄 Navigation v2 §3.1 / §3.3: a failed move is a BTree
        /// <b>Failure</b>, and a retry is the CALLER's policy ("retry with an alternate destination? alert the squad? fall back?"). 📌 The move
        /// nodes re-activated on ANY failure on the channel, their own included, so an unreachable destination re-issued itself every tick for
        /// good — the unit stood still, nothing above it ever heard. ⭐ A failure left by an EARLIER behaviour (another instance id), or an
        /// activation not yet dispatched, is not ours: that one still re-activates.
        /// </summary>
        public static bool OwnActivationFailed(EntityRepository world, Entity self, ushort action)
        {
            ref readonly var c = ref world.GetComponentRO<LocomotionChannel>(self);
            if (c.Status != NodeStatus.Failure || c.ActiveAction != action || c.DispatchedInstanceId != c.ActionInstanceId) return false;
            return !world.HasComponent<BehaviorState>(self) || c.BehaviorInstanceId == world.GetComponentRO<BehaviorState>(self).InstanceId;
        }

        /// <summary>⭐ CE-3458 — <see cref="OwnActivationFailed"/> for THIS move: the failed MoveTo went to <paramref name="x"/>, <paramref name="y"/> (a tree's
        /// fallback move elsewhere, in the same behaviour, still issues).</summary>
        private static unsafe bool OwnMoveFailed(EntityRepository world, Entity self, float x, float y)
        {
            if (!OwnActivationFailed(world, self, NavigationConstants.ActionIdMoveTo)) return false;
            var c = world.GetComponentRO<LocomotionChannel>(self);
            var issued = *(MoveToParams*)c.Params;
            return issued.Destination.X == x && issued.Destination.Y == y;
        }

        /// <summary>⭐ CE-3458 — <see cref="OwnActivationFailed"/> for THIS route (another route, in the same behaviour, still issues).</summary>
        private static unsafe bool OwnRouteFailed(EntityRepository world, Entity self, int trajectoryId, int routeNetworkId)
        {
            if (!OwnActivationFailed(world, self, NavigationConstants.ActionIdFollowRoute)) return false;
            var c = world.GetComponentRO<LocomotionChannel>(self);
            var issued = *(Fdp.Toolkit.Navigation.FollowRouteParams*)c.Params;
            return issued.RouteEntityId == routeNetworkId && (trajectoryId == 0 || issued.TrajectoryId == trajectoryId);
        }

        /// <summary>⭐ CE-16000 — to a place on a vehicle, in its frame; ⭐⭐ CE-5123 — a VEHICLE outside a craft with a ramp drives aboard over it first (<see cref="DeckNodes.DriveOn"/>), and the ramp is asked
        /// up behind it once it is there.</summary>
        private static NodeStatus ToAPlaceAboard(ref MoveToLocationParams p, Entity self, EntityRepository world)
        {
            var place = new Vector3(p.X, p.Y, p.Z);
            var craft = new Fdp.Toolkit.Replication.EntityRef(p.OnVehicle).Resolve(world);
            if (DeckNodes.DrivesOn(world, self, craft, out int slot, out var ramp)) return DeckNodes.DriveOn(self, world, craft, slot, ramp, place, p.Speed, p.ArrivalRadius, ref p.HeldSince);
            // ⭐⭐ CE-19039 (DESIGN_Gangway G-6) — a MAN ashore goes aboard a ship over her gangway first; ⛔ not one in the water (he climbs over the side)
            if (DeckNodes.ByTheGangway(world, self, craft, out slot, out ramp) && !(world.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceStatus>()
                    && world.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(self) && world.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(self).Swimming != 0)
                && DeckNodes.GoAboard(self, world, craft, slot, ramp, p.Speed) is var going && going != NodeStatus.Success) return going;
            if (DeckNodes.WaitsForTheRampOn(world, self, craft, p.Speed, out var waiting)) return waiting;   // ⭐ CE-3794 — onto a deck: once its ramp is down
            var status = LocomotionMoveTo.WalkAboard(world, self, p.OnVehicle, place, p.Speed, p.ArrivalRadius);
            if (status == NodeStatus.Success && Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, self)) DeckNodes.RampUp(world, self, craft);
            return status;
        }

        /// <summary>
        /// BTree action node for the MoveToLocation behavior.
        /// Writes the parsed destination into the <see cref="LocomotionChannel"/> every tick.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Action_WriteMoveToChannel(ref MoveToLocationParams p, Entity self, EntityRepository world)
            // blueprint-authored 2-D destination: its height is not given — ⭐ CE-1035 Q0b (R-252): the motion side puts it on the surface
            => p.OnVehicle != 0 ? ToAPlaceAboard(ref p, self, world)   // ⭐ CE-16000 — a place on a vehicle
            : Fdp.Toolkit.Motion.Locomotions.Of(world, self) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing
                ? WriteMoveTo(world, self, p.X, p.Y, FixedWingPoint(in p, world), onSurface: false, p.Speed, p.ArrivalRadius, p.RoadUse)   // ⭐ CE-18071
            : WriteMoveTo(world, self, p.X, p.Y, new Vector3(p.X, p.Y, 0f), onSurface: true, p.Speed, p.ArrivalRadius, p.RoadUse,
                          layerMask: p.Ford != 0 ? Fdp.Toolkit.Navigation.NavLayerSelection.WaterModifier : 0u);   // ⭐ CE-3824 (R3 ①) — a ford order may swim

        /// <summary>⭐ <c>CE-18071</c> (user-approved `2026-12-27`) — where a FIXED-WING flies on <i>Move to location</i>: (x, y) at the order's height when it is
        /// given at least <see cref="FixedWingMinAglMetres"/> above the ground there, else at the cruise height (<see cref="AirOrderNodes.DefaultCruiseHeightAgl"/>) —
        /// as <c>AirPlatformMove</c>. ⛔ Was the SURFACE at the point: 📐 tut-52b, an F-16 sent home that way broke "never below 30 m"; two MiGs ordered to
        /// (60000, 0, 2100) sank from 2 092 m to 643 m in 30 s. A helicopter still lands by it (nv-carrier-heli-land).</summary>
        public static Vector3 FixedWingPoint(in MoveToLocationParams p, EntityRepository world)
        {
            var fly = new FlyToParams { X = p.X, Y = p.Y, HeightAgl = AirOrderNodes.OrderedAgl(world, p.X, p.Y, p.Z) };   // ⭐ CE-15016 — the one reading of an order's height
            return AirOrderNodes.PointOf(in fly, world);
        }

        /// <summary>⭐ CE-18071 — an order height closer to the ground than this is read as "not given" (cruise instead): a plane is never sent to the ground.</summary>
        public const float FixedWingMinAglMetres = AirOrderNodes.MinOrderedAgl;

        /// <summary>
        /// ⭐ <c>CE-3710</c> — BTree action node for an ORDER's move (<c>PersonMove</c> / <c>PlatformMove</c>): as <see cref="Action_WriteMoveToChannel"/>, but the order's
        /// HEIGHT is kept — a man in a hut ordered into the room under it goes down to that room, not to the ground over it (📐 ug-underground-post: he walked
        /// out of the door). Where the order gives a height, the destination is the surface at (x, y) nearest it (<see cref="OrderDestination"/>).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Action_WriteOrderMoveToChannel(ref OrderMoveParams p, Entity self, EntityRepository world)
        {
            var (destination, onSurface) = OrderDestination(world, p.X, p.Y, p.Z);
            return WriteMoveTo(world, self, p.X, p.Y, destination, onSurface, p.Speed, p.ArrivalRadius, p.RoadUse);
        }

        /// <summary>
        /// ⭐ <c>CE-3710</c> (📄 docs/DESIGN_World_Query_Seam.md WQ-H: "a destination is a 3-D point from its source") — where an order's (x, y, z) goes: ⭐ CE-3713 (R-3150)
        /// <see cref="Fdp.Core.WorldPoint.HeightNotGiven"/> is the order layer's "height not given" (z = 0 is a real height) ⇒ a 2-D destination on the surface nearest the mover's level (the motion side's <c>NavigationDestination</c>, as before); a given z ⇒
        /// the surface at (x, y) NEAREST THAT HEIGHT, asked through the world query (R-252: heights, never a terrain shape) and sent as a real 3-D point. A squad slot that
        /// carries the member's own z therefore lands where it always did; only where surfaces stack (a room under a hut, a deck over the ground) does the order decide.
        /// No world ⇒ the point as given.
        /// </summary>
        public static (Vector3 Destination, bool OnSurface) OrderDestination(Fdp.ModuleHost.Abstractions.ISimulationView view, float x, float y, float z)
        {
            if (!Fdp.Core.WorldPoint.IsHeightGiven(z)) return (new Vector3(x, y, 0f), true);   // ⭐ CE-3713 (R-3150) — "not given" is the sentinel, never 0
            var query = Fdp.Toolkit.World.WorldQuery.Of(view);
            return query == null ? (new Vector3(x, y, z), false) : (new Vector3(x, y, query.SurfaceZ(x, y, z)), false);
        }

        /// <summary>⭐ CE-3947 — is <paramref name="destination"/> (a given height) on another level than the ground at its (x, y)? Cold: once per move.</summary>
        private static bool OffTheGround(EntityRepository world, Vector3 destination, bool onSurface)
        {
            if (onSurface) return false;
            var query = Fdp.Toolkit.World.WorldQuery.Of(world);
            return query != null && Fdp.Toolkit.World.Levels.LevelOf(query, destination) != 0;
        }

        /// <summary>The ONE MoveTo channel write (the blueprint MoveTo node and the order move): activation, the executor's terminal status, the params.</summary>
        private static NodeStatus WriteMoveTo(EntityRepository world, Entity self, float x, float y, Vector3 destination, bool onSurface, float speed, float arrivalRadius, RoadUse roadUse, uint layerMask = 0u)
        {
            if (!world.HasComponent<LocomotionChannel>(self))
            {
                BehaviorLog.Error(self, world, "Entity is missing LocomotionChannel; blueprint may be misconfigured.");
                return NodeStatus.Failure;
            }

            if (OwnMoveFailed(world, self, x, y)) return NodeStatus.Failure;   // ⭐ CE-3458 — fails up, never re-issues itself
            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);
            if (world.HasComponent<BehaviorState>(self))
            {
                var behavior = world.GetComponent<BehaviorState>(self);
                channel.BehaviorInstanceId = behavior.InstanceId;
            }

            bool needsActivation = channel.ActiveAction != NavigationConstants.ActionIdMoveTo
                || channel.Status == NodeStatus.Failure;
            if (needsActivation && DeckNodes.WaitsForTheRampOff(world, self, destination)) return NodeStatus.Running;   // ⭐ CE-15028 — off a deck: once its ramp is down

            // If this action is already active, forward the executor's terminal status so
            // the BTree can finish and publish BehaviorFinishedEvent.
            if (!needsActivation)
            {
                if (channel.Status == NodeStatus.Success)
                    return NodeStatus.Success;
                if (channel.Status == NodeStatus.Failure)
                    return NodeStatus.Failure;
            }

            if (needsActivation)
                unchecked { channel.ActionInstanceId++; }

            channel.ActiveAction = NavigationConstants.ActionIdMoveTo;

            WriteToLocomotionParams(ref channel, new MoveToParams
            {
                Destination  = destination,
                Flags        = (byte)((onSurface ? NavigationConstants.FlagDestinationOnSurface : (byte)0)   // ⭐ CE-1035 Q0b (R-252): a 2-D destination says so
                               // ⭐ CE-3947 — a move to a point OFF the ground's level (a deck, a ramp, below ground) may replan, as CE-13394's deck / ramp path does: 📐
                               //   nav-turn-into-ramp — a car that missed the ramp's mouth stood over the deck and failed for good; a replan from where it stands enters it
                               | (OffTheGround(world, destination, onSurface) ? (byte)(1 << NavigationConstants.FlagBitAllowReplan) : (byte)0)),
                ArrivalRadius = arrivalRadius,
                Speed        = speed,
                RoadUse      = roadUse,   // ⭐ CE-3130 — packed into Flags bits 5–7
                LayerMask    = layerMask, // ⭐ CE-3824 — a ford order's WaterModifier (0 = the mover's own)
            });

            return NodeStatus.Running;
        }

        /// <summary>BTree action node for the FollowRoute behavior.</summary>
        [SharedAiAction]
        public static NodeStatus Action_WriteFollowRouteChannel(ref FollowRouteParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<LocomotionChannel>(self))
            {
                BehaviorLog.Error(self, world, "Entity is missing LocomotionChannel; blueprint may be misconfigured.");
                return NodeStatus.Failure;
            }

            // ⭐⭐ CE-10006 (AC-9, R-10030) — an AIRCRAFT's route transit defends against a launch through the one MissileDefence (its beam
            //   break holds the locomotion channel); when the defence ends the route re-activates below and the motion node resumes it
            if (AirOrderNodes.DefendRoute(self, world)) return NodeStatus.Running;

            // ⭐ CE-2145 — the route is not compiled yet: look again, and WAIT (Running) without touching the channel.
            // ⭐⭐ CE-2171 — …but only when there is no route ENTITY to send: the compiled trajectory is a LOCAL pool id that only the
            //   motion node makes and that never crosses the wire, so on a split cluster the brain waited for good. With a route entity
            //   the intent carries it and the motion side resolves its own trajectory (the local id still rides along when this node has one).
            if (p.TrajectoryId == 0)
            {
                if (TryFindRouteTrajectory(world, p.RouteNetworkId, out int trajectory)) p.TrajectoryId = trajectory;
                else if (p.RouteNetworkId <= 0) return NodeStatus.Running;
            }

            if (OwnRouteFailed(world, self, p.TrajectoryId, p.RouteNetworkId)) return NodeStatus.Failure;   // ⭐ CE-3458 / CE-9023 — a route that cannot be driven fails up
            // ⭐⭐ CE-18027 — the route DONE: the executor reports Success at the end of a non-looping route (FollowRouteExecutor); forward it, as the move
            //   does (WriteMoveTo), so the task finishes and the plan hands over. 📐 tutorial T8a: a Bradley parked at its route's last waypoint for 240 s,
            //   its plan at task 0 of 2 — the action returned Running for ever. Only THIS task's order (its behaviour instance on the channel).
            bool newOrder;
            {
                ref readonly var cur = ref world.GetComponentRO<LocomotionChannel>(self);
                uint mine = world.HasComponent<BehaviorState>(self) ? world.GetComponentRO<BehaviorState>(self).InstanceId : 0u;
                if (cur.ActiveAction == NavigationConstants.ActionIdFollowRoute && cur.BehaviorInstanceId == mine && cur.Status == NodeStatus.Success)
                    return NodeStatus.Success;
                // ⭐ CE-18027 — a NEW task's route is a new order (a finished one's Success never carries over). ⛔ Only HERE, never in the shared writer: a convoy
                //   lead's channel is written by its commander's play (PlatoonConvoy), so its own instance differs every tick and the route restarted for good
                //   (📐 ab-c130-heavy-drop-raid: the HMMWVs never stopped at the dismount point)
                newOrder = cur.ActiveAction == NavigationConstants.ActionIdFollowRoute && cur.BehaviorInstanceId != mine;
            }
            AirHolds.AdmitAtHospitalPad(world, self);   // ⭐ CE-13456 — an air ambulance held on a hospital's pad hands its patients over
            WriteFollowRoute(world, self, p.TrajectoryId, p.RouteNetworkId, p.Loop, newOrder);
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ <c>CE-9012</c> — THE write of a route-following move to <paramref name="self"/>'s <see cref="LocomotionChannel"/> (the <c>FollowRoute</c> action
        /// and a convoy lead on an authored route, <see cref="PlatformConvoyBehavior"/> — one writer for both): the route entity, its compiled trajectory when
        /// this node has one (0 ⇒ the motion side resolves its own, CE-2171), a new action instance when the channel held another action or failed.
        /// </summary>
        public static void WriteFollowRoute(EntityRepository world, Entity self, int trajectoryId, int routeNetworkId, bool loop, bool newOrder = false)
        {
            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);
            if (world.HasComponent<BehaviorState>(self))
            {
                var behavior = world.GetComponent<BehaviorState>(self);
                channel.BehaviorInstanceId = behavior.InstanceId;
            }

            bool needsActivation = channel.ActiveAction != NavigationConstants.ActionIdFollowRoute
                || channel.Status == NodeStatus.Failure || newOrder;
            if (needsActivation)
            {
                unchecked { channel.ActionInstanceId++; }
                channel.Status = NodeStatus.Running;   // ⭐ CE-18027 — the last order's terminal status is not this one's (the executor may run a frame later, or on another node)
            }

            channel.ActiveAction = NavigationConstants.ActionIdFollowRoute;

            WriteToLocomotionParams(ref channel, new Fdp.Toolkit.Navigation.FollowRouteParams
            {
                TrajectoryId = trajectoryId, // FIX: was hardcoded to 0; now reads from blackboard params
                IsLooped     = (byte)(loop ? 1 : 0),
                RouteEntityId = routeNetworkId,   // ⭐ CE-2171
                // ⭐ CE-2173 slice 3 (Air Ops §9b) — an aircraft held at an Unload / Pickup stop: its brain says when the hold is over.
                ReleaseHold  = AirHolds.ShouldRelease(world, self, routeNetworkId) ? (byte)1 : (byte)0,
            });
        }

        /// <summary>BTree action node for the JoinFormation behavior.</summary>
        [SharedAiAction]
        public static NodeStatus Action_WriteJoinFormationChannel(ref JoinFormationParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<LocomotionChannel>(self))
            {
                BehaviorLog.Error(self, world, "Entity is missing LocomotionChannel; blueprint may be misconfigured.");
                return NodeStatus.Failure;
            }

            if (OwnActivationFailed(world, self, NavigationConstants.ActionIdJoinFormation)) return NodeStatus.Failure;   // ⭐ CE-3458
            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);
            if (world.HasComponent<BehaviorState>(self))
            {
                var behavior = world.GetComponent<BehaviorState>(self);
                channel.BehaviorInstanceId = behavior.InstanceId;
            }

            bool needsActivation = channel.ActiveAction != NavigationConstants.ActionIdJoinFormation
                || channel.Status == NodeStatus.Failure;
            if (needsActivation)
                unchecked { channel.ActionInstanceId++; }

            channel.ActiveAction = NavigationConstants.ActionIdJoinFormation;
            return NodeStatus.Running;
        }

        // -- WanderMilitary --

        /// <summary>
        /// Maximum distance (metres) from the origin (0, 0) when picking a random
        /// wander destination.  Matches the user spec of "max distance around 1000 units".
        /// </summary>
        private const float WanderRadius = 1000f;

        /// <summary>Default travel speed for the wander behavior (m/s).</summary>
        private const float WanderSpeed = 10f;

        /// <summary>Arrival radius for each wander waypoint (metres).</summary>
        private const float WanderArrivalRadius = 20f;

        /// <summary>
        /// BTree action node for the WanderMilitary behavior.
        ///
        /// <para>
        /// Each frame this action checks whether the entity has reached its current
        /// MoveTo destination (or has no active movement).  When that is the case, a new
        /// random destination within <see cref="WanderRadius"/> metres of (0, 0) is chosen
        /// and written to the <see cref="LocomotionChannel"/> as a fresh MoveTo command.
        /// </para>
        ///
        /// <para><b>Return value:</b> always <see cref="NodeStatus.Running"/> so the
        /// BTree root keeps ticking every frame indefinitely.</para>
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Action_Wander(Entity self, EntityRepository world)
        {
            if (!world.HasComponent<LocomotionChannel>(self))
                return NodeStatus.Failure;

            ref var channel = ref world.GetComponentRW<LocomotionChannel>(self);

            // Determine if we need a new destination:
            //   * No active MoveTo action yet
            //   * Executor reported Success (arrived)
            //   * Executor reported Failure (e.g. stuck / frustration guard)
            bool needsNewTarget =
                channel.ActiveAction != NavigationConstants.ActionIdMoveTo
                || channel.Status == NodeStatus.Success
                || channel.Status == NodeStatus.Failure;

            if (needsNewTarget)
            {
                // Pick a random destination in the square [-WanderRadius, +WanderRadius]^2
                // centred on the world origin.
                // ⭐ CE-202 — one generator, TWO draws. A stateless seed-per-call would have handed
                //   x == y and sent every wanderer down the diagonal; SimRng advances per draw.
                //   The salt (1) distinguishes this call site from the firing-slot pick, which is
                //   seeded from the same entity and tick.
                var wanderRng = SimRng.FromSim((int)self.Index, 1, world.SimulationTime);
                float x = (wanderRng.NextSingle() * 2f - 1f) * WanderRadius;
                float y = (wanderRng.NextSingle() * 2f - 1f) * WanderRadius;

                // Propagate behavior instance id so ChannelArbitrationSystem does not
                // clear the channel on the same frame we pick a new target.
                if (world.HasComponent<BehaviorState>(self))
                {
                    var behavior = world.GetComponent<BehaviorState>(self);
                    channel.BehaviorInstanceId = behavior.InstanceId;
                }

                // Incrementing ActionInstanceId signals LocomotionDispatcherSystem to
                // call OnEnter again (re-activates MoveTo with the fresh destination).
                unchecked { channel.ActionInstanceId++; }

                channel.ActiveAction = NavigationConstants.ActionIdMoveTo;
                channel.Status       = NodeStatus.Running;

                WriteToLocomotionParams(ref channel, new MoveToParams
                {
                    Destination   = new Vector3(x, y, 0f), // wander target, 2-D: its height is not given —
                    Flags         = NavigationConstants.FlagDestinationOnSurface,   //   ⭐ CE-1035 Q0b (R-252): the motion side puts it on the surface
                    ArrivalRadius = WanderArrivalRadius,
                    Speed         = WanderSpeed,
                });
            }

            return NodeStatus.Running;
        }

        // -- FireAtTarget --

        // Isolated unsafe helper so that Condition_TargetAliveAndVisible and
        // Action_FireAtTarget themselves need no unsafe keyword.
        private static unsafe bool IsTargetVisible(
            in Fdp.Toolkit.Perception.Components.TargetMemory mem,
            long targetPacked)
        {
            for (int i = 0; i < mem.Count; i++)
            {
                if (mem.EntityIds[i] == targetPacked && mem.Freshness[i] > 0f)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// BTree condition node: returns Success when the target entity is alive and
        /// currently tracked in the entity's TargetMemory (visible + threat score &gt; 0).
        /// Return Failure when the target is dead.
        /// Return Running while the target is alive but out of sight.
        /// </summary>
        [SharedAiCondition]
        public static NodeStatus Condition_TargetAliveAndVisible(ref FireAtTargetParams p, Entity self, EntityRepository world)
        {
            var target = new Fdp.Core.Entity((ulong)p.TargetPacked);

            // 1. If the target is definitively dead, fail the node so the behavior finishes cleanly.
            if (!world.IsAlive(target))
                return NodeStatus.Failure;

            // 2. Wait for the perception pipeline to initialize/catch up.
            if (!world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self))
                return NodeStatus.Running; // FIX: Was Failure

            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);

            // 3. Target is visible! Proceed to the next node in the Sequence.
            if (IsTargetVisible(in mem, p.TargetPacked))
                return NodeStatus.Success;

            // 4. Target is alive, but not currently visible.
            // Return Running to block the Sequence and force a re-evaluation next tick!
            return NodeStatus.Running; // FIX: Was Failure
        }

        /// <summary>
        /// BTree action node: manages continuous firing at the configured target via
        /// <see cref="Fdp.Toolkit.Behavior.Components.WeaponChannel"/> and the AimAndFire executor.
        ///
        /// <list type="bullet">
        ///   <item>Returns Success when the target is destroyed or max rounds are exhausted.</item>
        ///   <item>Returns Failure when the target leaves sensor range.</item>
        ///   <item>Returns Running while actively firing.</item>
        /// </list>
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Action_FireAtTarget(ref FireAtTargetParams p, Entity self, EntityRepository world)
        {
            var target = new Fdp.Core.Entity((ulong)p.TargetPacked);

            // Target destroyed = mission accomplished.
            if (!world.IsAlive(target))
                return NodeStatus.Success;

            // Target out of sensor range = mission aborted.
            if (world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self))
            {
                ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
                if (!IsTargetVisible(in mem, p.TargetPacked)) return NodeStatus.Failure;
            }

            // Max rounds reached = cease fire.
            if (p.MaxRounds > 0 && p.RoundsFired >= p.MaxRounds)
                return NodeStatus.Success;

            if (!world.HasComponent<Fdp.Toolkit.Behavior.Components.WeaponChannel>(self))
                return NodeStatus.Failure;

            ref var channel = ref world.GetComponentRW<Fdp.Toolkit.Behavior.Components.WeaponChannel>(self);

            // Sync BehaviorInstanceId so ChannelArbitrationSystem does not clear the channel every frame
            if (world.HasComponent<BehaviorState>(self))
            {
                var behavior = world.GetComponent<BehaviorState>(self);
                channel.BehaviorInstanceId = behavior.InstanceId;
            }

            // Propagate executor success (target died mid-fire session).
            if (channel.Status == Fbt.NodeStatus.Success
                && channel.ActiveAction == Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire)
            {
                return NodeStatus.Success;
            }

            bool needsActivation =
                channel.ActiveAction != Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire
                || channel.Status    == Fbt.NodeStatus.Failure;

            // ⭐ CE-3136 B7 (backend, cross-lane — said in the commit) — the EXECUTOR counts the rounds and ends the action after
            //   MaxRounds (AimAndFireParams.Rounds); the node no longer predicts a round from "cooldown is 0". ⛔ That prediction
            //   counted every tick of the aim time (P-3, the weapon is cooled but not yet aimed) and reached MaxRounds before a
            //   single round left — measured on HeardShotScenarioTests: the hidden shooter "fired" 30 rounds and spent none.
            int alreadyFired = p.RoundsFired;
            if (!needsActivation && channel.DispatchedInstanceId == channel.ActionInstanceId)
                p.RoundsFired = Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.RoundsFiredOf(ref channel);   // the real count
            if (needsActivation)
            {
                // ⭐ CE-3158 L5 (R-256) — through the ONE aimed step (PostureNodes.Fire at a named target): the executor picks the
                //   weapon per shot (MountAuto) as every other aimed fire does. ⛔ SUPERSEDED: its own AimAndFireParams write (mount 0).
                var issue = new EngageState();
                PostureNodes.Fire(world, self, ref issue, p.CooldownSeconds,
                    p.MaxRounds > 0 ? System.Math.Max(p.MaxRounds - alreadyFired, 1) : 0, target);
            }

            return NodeStatus.Running;
        }

        /// <summary>
        /// BTree action node: holds the entity in place while waiting for a target to become
        /// visible. Always returns <see cref="NodeStatus.Running"/> so the Selector stays alive.
        /// </summary>
        public static NodeStatus Action_HoldPosition(
            ref byte blackboard,   // P4-②: the root params SLOT BASE, not a component
            ref BehaviorTreeState state,
            ref BTreeContext ctx,
            int paramIndex)
        {
            return NodeStatus.Running;
        }

        // -- [BTreeDefinition] builder methods --
        // Fbt.SourceGen scans these at compile time and emits FbtTreeCatalog.g.cs
        // with Get<Name>() methods that call .Compile("<Name>") on first access.
        // CgfBehaviorSetup retrieves the pre-compiled blobs from that catalog at startup.

        /// <summary>
        /// Exposes the MoveToLocation BTree structure for Fbt.SourceGen static analysis.
        /// </summary>
        [Behavior(BehaviorNames.MoveToLocation, Classes = new[] { "Infantry", "SecurityForce", "Civilian", "LandPlatform", "AirPlatform", "SurfacePlatform", "SubsurfacePlatform" } /* CE-6558, CE-19029 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.MoveToLocationParamsJsonDto), Categories = BehaviorCategory.AllMilitary | BehaviorCategory.Civilian, Description = "Moves to a location.")]   // ⭐ CE-2134
        [BTreeDefinition("MoveToLocation", Curated = true, Group = "Library/Movement", ParamsType = typeof(MoveToLocationParams))]
        public static BTreeBuilder<MoveToBlackboard, BTreeContext> BuildMoveToLocationTree()
        {
            return new BTreeBuilder<MoveToBlackboard, BTreeContext>()
                .Action(bb => bb.Params, Action_WriteMoveToChannel);
        }

        /// <summary>
        /// Exposes the FollowRoute BTree structure for Fbt.SourceGen static analysis.
        /// </summary>
        [Behavior(BehaviorNames.FollowRoute, Classes = new[] { "Infantry", "SecurityForce", "LandPlatform", "AirPlatform", "SurfacePlatform", "SubsurfacePlatform" } /* CE-6558, CE-15014: aircraft fly routes, boats sail them; CE-18065 — a ship: CE-5087 sails its waypoints and berths */, Params = typeof(global::Hrot.Map.Definitions.Behavior.FollowRouteParamsJsonDto), Categories = BehaviorCategory.AllMilitary, Description = "Follows a route of points in order.")]   // ⭐ CE-2134
        [BTreeDefinition("FollowRoute", Curated = true, Group = "Library/Movement", ParamsType = typeof(FollowRouteParams))]
        public static BTreeBuilder<FollowRouteBlackboard, BTreeContext> BuildFollowRouteTree()
        {
            return new BTreeBuilder<FollowRouteBlackboard, BTreeContext>()
                .Action(bb => bb.Params, Action_WriteFollowRouteChannel);
        }

        /// <summary>
        /// Exposes the JoinFormation BTree structure for Fbt.SourceGen static analysis.
        /// </summary>
        [Behavior(BehaviorNames.JoinFormation, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(global::Hrot.AI.Behaviors.Brains.CgfNodes.JoinFormationParams), Categories = BehaviorCategory.Infantry, Description = "Takes its place in a formation and keeps it.")]   // ⭐ CE-2134 — what the identity parse fills (BEH003)
        [BTreeDefinition("JoinFormation", Curated = true, Group = "Library/Movement", ParamsType = typeof(JoinFormationParams))]
        public static BTreeBuilder<JoinFormationBlackboard, BTreeContext> BuildJoinFormationTree()
        {
            return new BTreeBuilder<JoinFormationBlackboard, BTreeContext>()
                .Action(bb => bb.Params, Action_WriteJoinFormationChannel);
        }

        /// <summary>
        /// Exposes the WanderMilitary BTree structure for Fbt.SourceGen static analysis.
        /// </summary>
        [Behavior(BehaviorNames.WanderMilitary, Classes = new[] { "Armor", "WheeledUtility", "SelfPropelledArtillery", "AirDefenceVehicle" } /* CE-6558 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.NoParams), Categories = BehaviorCategory.MilitaryApc)]   // ⭐ CE-2134
        [BTreeDefinition("WanderMilitary", Curated = true, Group = "Library/Movement")]
        // ⭐ P4-②: `byte` here, and it is the RAW-DELEGATE case so nothing is lost. A selector-form
        //   builder still needs a struct with fields (which is why the wrapper structs stay — §30.18);
        //   this tree binds a delegate directly, and that delegate now takes `ref byte`.
        // ⚠ WanderMilitary declares NO params, so its entity has no root slot and the tick hands the
        //   interpreter a scratch byte. That is safe precisely because nothing here projects.
        public static BTreeBuilder<byte, BTreeContext> BuildWanderMilitaryTree()
        {
            return new BTreeBuilder<byte, BTreeContext>()
                .Action(Action_Wander);
        }

        /// <summary>
        /// Exposes the FireAtTarget BTree structure for Fbt.SourceGen static analysis.
        /// </summary>
        [Behavior(BehaviorNames.FireAtTarget, Classes = new[] { "Infantry", "SecurityForce", "Armor", "WheeledUtility", "SelfPropelledArtillery", "AirDefenceVehicle", "Helicopter", "Usv" } /* CE-6558, CE-19029 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.FireAtTargetParamsJsonDto), Categories = BehaviorCategory.AllMilitary, Description = "Fires at a chosen target.")]   // ⭐ CE-2134
        [BTreeDefinition("FireAtTarget", Curated = true, Group = "Library/Combat", ParamsType = typeof(FireAtTargetParams))]
        public static BTreeBuilder<FireAtTargetBlackboard, BTreeContext> BuildFireAtTargetTree()
        {
            return new BTreeBuilder<FireAtTargetBlackboard, BTreeContext>()
                .Sequence(s => s
                    .Condition(bb => bb.Params, Condition_TargetAliveAndVisible)
                    .Action(bb => bb.Params, Action_FireAtTarget));
        }
    }
}
