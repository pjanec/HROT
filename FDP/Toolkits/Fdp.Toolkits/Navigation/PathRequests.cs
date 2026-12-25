using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3128</c> (§5.2a D6) — the ONE place a <see cref="PathfindingRequestEvent"/> is built from a
    /// <see cref="NavigationIntent"/>: the bridge's first plan and the Muscle's replan both come here, so a field the order carries
    /// reaches the solver on BOTH paths. ⛔ Before, the replan built its request by hand and dropped <c>BackendForce</c> and the
    /// intent's layer mask — a road use added the same way would have been dropped on the first replan.
    /// 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §5.2a.
    /// </summary>
    public static class PathRequests
    {
        /// <summary>
        /// The request for <paramref name="entity"/>'s <paramref name="intent"/>, from <paramref name="from"/>. ⭐⭐ <c>CE-2581</c> — its id is
        /// <see cref="RequestIdOf"/>: the entity and the MOVE (intent id), so every request of one move — the first plan, a re-ask while waiting (CE-11076),
        /// a replan, a restore — carries the same id, and an answer is judged by the move it was asked for (<see cref="IsStale"/>).
        /// </summary>
        public static PathfindingRequestEvent FromIntent(EntityRepository repo, Entity entity, in NavigationIntent intent, Vector3 from)
        {
            long requestId = RequestIdOf(entity, in intent);
            Expect(repo, entity, requestId);   // ⭐ CE-2581 — this move waits for an answer to THIS move
            var profile = repo.IsComponentTypeRegistered<NavAgentProfile>() && repo.HasComponent<NavAgentProfile>(entity)
                ? repo.GetComponent<NavAgentProfile>(entity)
                : default;
            // ⭐ CE-16000 — a goal in a vehicle's frame: BOTH ends are sent in that frame, so the plan is right wherever the vehicle has got to when the solver runs
            bool aboard = NavigationDestination.TryFrame(repo, in intent, out var frame);
            return new PathfindingRequestEvent
            {
                RequestId       = requestId,
                FrameId         = aboard ? intent.RouteEntityId : 0,
                Start           = aboard ? NavigationDestination.ToLocal(in frame, from) : from,
                End             = aboard ? intent.FinalDestination : NavigationDestination.Of(repo, entity, intent),   // real destination Z (Sim Z-up, P3D-302); ⭐ CE-1035 Q0b
                MobilityProfile = profile.MobilityProfile,
                BackendForce    = (NavigationBackend)intent.BackendForce,
                RoadUse         = ResolveRoadUse(repo, entity, intent.RoadUse),
                KeepAboard      = !aboard && KeptAboard(repo, entity, in intent) ? (byte)1 : (byte)0,   // ⭐ CE-3812
                MaySwim         = intent.MaySwim != 0 || (!aboard && InTheWaterNow(repo, entity, from)) ? (byte)1 : (byte)0,   // ⭐⭐ CE-3824 (R3 ①–③ the brain's, ④ here)
                RouteHandle     = intent.RouteHandle,
                NavLayerMask    = (int)NavLayerSelection.For(repo, entity, intent.LayerMask),
                TurnRadius      = TurnRadiusOf(repo, entity),   // ⭐ CE-3029 (§5.2b C2)
            };
        }

        /// <summary>⭐⭐ <c>CE-3812</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d) — he stands aboard a craft and his move was not ordered
        /// (<see cref="NavigationIntent.OrderedOffDeck"/>, CE-3814 — ⛔ never re-derived from <c>BehaviorState</c> here: a muscle node holds none): the solver then never
        /// takes him overboard into the water (an ordered swim, BW-3, is unchanged).</summary>
        private static bool KeptAboard(EntityRepository repo, Entity entity, in NavigationIntent intent)
            => intent.OrderedOffDeck == 0
               && repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity);

        /// <summary>⭐ CE-3848 — how far over the ground (m) a vehicle may stand and still be ON the bed (a deck, a bridge over the water is higher).</summary>
        private const float VehicleOnBedM = 0.5f;

        /// <summary>⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3 ④, §9 T2) — a PERSON in the water NOW (under a water polygon, no higher than its level + the
        /// deck clearance — <see cref="Fdp.Toolkit.Terrain.Swim.InTheWater"/>) and not aboard a craft: his path may swim, whatever the order (he is already in it). ⭐ CE-3848 — and a VEHICLE on the bed of a water cell (VW-5 ④).
        /// ⚠ The cell rule's band and caches are built by the navmesh bake at load (BandWater / VehicleWater) — never first here, mid-tick.</summary>
        private static bool InTheWaterNow(EntityRepository repo, Entity entity, Vector3 from)
        {
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)) return false;
            if (Fdp.Toolkit.Motion.Locomotions.IsVehicle(repo, entity))
                // ⭐⭐ CE-3848 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5 ④) — a VEHICLE in the water now (its ground cell is water to the bake: WaterCells, on the bed — not on a deck
                //   or a bridge over it) may plan through it: it is already in, and the way out may be the water (a truck put in a ford, one whose bank closed behind it)
                return Fdp.Toolkit.Terrain.TerrainWater.Of(terrain).Any && from.Z <= terrain.GroundHeightAt(from.X, from.Y) + VehicleOnBedM
                       && Fdp.Toolkit.Terrain.WaterCells.IsWetAt(terrain, new Vector2(from.X, from.Y), from.Z, out _);   // a WATER cell over him — never a rim (the dry bank top)
            if (Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian) return false;   // a person (the ONE locomotion rule)
            var water = Fdp.Toolkit.Terrain.TerrainWater.Of(terrain);
            return water.Any && Fdp.Toolkit.Terrain.Swim.InTheWater(terrain, water, from);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2581</c> — the mover's current move waits for <paramref name="requestId"/>: recorded on its <see cref="NavigationApplied"/>, so an
        /// answer to an EARLIER request (the solver carries requests across runs, CE-11076) is recognised as stale. 📌 Measured (of-platoon-attack, a probe):
        /// 48 of 794 path answers landed on a newer move; the old path ended where the man stood, the follower latched <c>HasArrived</c> on its
        /// first frame, and the new 15 m move reported <c>Arrived</c> without a step.
        /// </summary>
        public static long RequestIdOf(Entity entity, in NavigationIntent intent) => ((long)entity.Index << 32) | intent.IntentId;

        /// <summary>⭐ <c>CE-2581</c> — record that <paramref name="entity"/>'s current move waits for an answer to <paramref name="requestId"/>.
        /// ⚠ The id names the MOVE, not one request: ⛔ SUPERSEDED (same day) a per-request id (the world version) — a move still waiting re-asks
        /// every few seconds (CE-11076) under a NEW id, so a busy solver's every answer arrived for an overtaken request and was dropped: 📐
        /// of-platoon-attack's men stood 60 s (the "ditch war") and the line was not taken.</summary>
        public static void Expect(EntityRepository repo, Entity entity, long requestId)
        {
            if (!repo.IsComponentTypeRegistered<NavigationApplied>() || !repo.IsAlive(entity)) return;
            if (repo.HasComponent<NavigationApplied>(entity)) repo.GetComponentRW<NavigationApplied>(entity).PathRequestId = requestId;
            else repo.AddComponent(entity, new NavigationApplied { PathRequestId = requestId });
        }

        /// <summary>⭐⭐ <c>CE-2581</c> — is <paramref name="requestId"/>'s answer for an OLDER move of <paramref name="entity"/> than the one it runs now?
        /// False when nothing was recorded (a host or a caller that does not build its requests through <see cref="FromIntent"/> — as before).</summary>
        public static bool IsStale(EntityRepository repo, Entity entity, long requestId)
            => repo.IsComponentTypeRegistered<NavigationApplied>() && repo.HasComponent<NavigationApplied>(entity)
               && repo.GetComponentRO<NavigationApplied>(entity).PathRequestId is long expected && expected != 0 && expected != requestId;

        /// <summary>
        /// ⭐ <c>CE-3029</c> (§5.2b C2) — the radius the solver rounds this entity's corners for: its <c>VehicleParams</c>'
        /// WheelBase / tan(MaxSteerAngle); 0 (no rounding) for a pedestrian or an entity without <c>VehicleParams</c>.
        /// </summary>
        public static float TurnRadiusOf(EntityRepository repo, Entity entity)
        {
            if (!repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() || !repo.HasComponent<global::CarKinem.Core.VehicleParams>(entity))
                return 0f;
            var vp = repo.GetComponent<global::CarKinem.Core.VehicleParams>(entity);
            return vp.Class == global::CarKinem.Core.VehicleClass.Pedestrian ? 0f : CornerRounding.TurnRadius(vp.WheelBase, vp.MaxSteerAngle);
        }

        /// <summary>
        /// ⭐ §5.2a D1 — an order that does not say: a vehicle prefers the roads, anything else (infantry) goes
        /// <see cref="RoadUse.NavmeshFirst"/> — the navmesh, the roads only when it has no path (R-11018, superseding "neutral": pricing a road
        /// route for every soldier's move cost the whole road graph each time). An order that wants a man on the roads says so (a march in file: Prefer). ⚠ The locomotion CLASS decides, as in <see cref="NavLayerSelection"/>
        /// — <c>VehicleParams.Class == Pedestrian</c> is infantry even though SimHost infantry carries <c>VehicleState</c> too — and not
        /// <see cref="NavAgentProfile.MobilityProfile"/>, which has no production writer (AQ67).
        /// </summary>
        public static RoadUse ResolveRoadUse(EntityRepository repo, Entity entity, RoadUse requested)
            => requested != RoadUse.Unspecified ? requested : IsVehicle(repo, entity) ? RoadUse.Prefer : RoadUse.NavmeshFirst;   // ⭐ R-11018

        /// <summary>A vehicle by locomotion class — ⭐ CE-1373: the ONE rule, <see cref="Fdp.Toolkit.Motion.Locomotions.IsVehicle"/>.</summary>
        public static bool IsVehicle(EntityRepository repo, Entity entity) => Fdp.Toolkit.Motion.Locomotions.IsVehicle(repo, entity);
    }
}
