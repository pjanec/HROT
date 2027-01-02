using System.Runtime.CompilerServices;
using Fdp.Core;
using Fbt;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;

namespace Fdp.Toolkit.Navigation.Executors
{
    /// <summary>
    /// Executor for the <see cref="NavigationConstants.ActionIdMoveTo"/> action.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a pure CQRS <em>command writer</em>: it has no physics awareness.
    /// The full lifecycle is:
    /// </para>
    /// <list type="number">
    ///   <item><see cref="OnEnter"/> — copies <see cref="MoveToParams"/> into
    ///     <see cref="NavigationIntent"/> (raw Cartesian copy, no geo conversion) and
    ///     increments <see cref="NavigationIntent.IntentId"/>.</item>
    ///   <item><see cref="Execute"/> — observes <see cref="NavigationStatus"/> written
    ///     by the Muscle layer (<c>NavigationExecutionSystem</c>).  Returns Success,
    ///     Failure, or keeps Running based on <see cref="NavigationStatus.Result"/>.</item>
    ///   <item><see cref="OnExit"/> — clears the <see cref="NavigationIntent.Mode"/> so
    ///     the Muscle layer stops executing the command.</item>
    /// </list>
    /// <para>
    /// <b>No geo conversion:</b> <see cref="MoveToParams.Destination"/> is a Cartesian
    /// <c>Vector2</c> and is written directly into
    /// <see cref="NavigationIntent.FinalDestination"/> without any coordinate transform.
    /// Conversion to WGS-84 is the responsibility of the egress translator, not the executor.
    /// </para>
    /// </remarks>
    public sealed class MoveToExecutor : IActionExecutor<LocomotionChannel>
    {
        // ── OnEnter ──────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Writes a new <see cref="NavigationIntent"/> from <see cref="MoveToParams"/> and sets
        /// the channel to Running.
        /// </summary>
        public unsafe void OnEnter(Entity entity, ref LocomotionChannel channel, EntityRepository world)
        {
            MoveToParams p;
            fixed (byte* src = channel.Params)
                p = *(MoveToParams*)src;
            WriteIntent(world, entity, in p);
            channel.Status = NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ The ONE write of a MoveTo's <see cref="NavigationIntent"/> from its params (a new <c>IntentId</c>, so the muscle re-plans).
        /// <see cref="OnEnter"/> uses it, and so does behaviors' under-fire reflex (AQ96) when it re-paces the move, sends him a side step or
        /// a crawl, or resumes the move — so the intent is never built twice. Returns the new intent id.
        /// </summary>
        public static uint WriteIntent(EntityRepository world, Entity entity, in MoveToParams p) => WriteIntent(world, entity, in p, driveOn: true);

        /// <param name="driveOn">⭐ <c>CE-13309</c> (G1) — false when the move is already past its access leg (or is being driven on after its traffic leg).</param>
        private static uint WriteIntent(EntityRepository world, Entity entity, in MoveToParams p, bool driveOn)
        {
            // ── Read current IntentId (default 0 if new) then increment ──────────────────────
            var intent = world.GetComponent<NavigationIntent>(entity);
            intent.IntentId++;
            intent.Mode             = NavigationMode.PathToPoint;   // CE-3026 — a MoveTo FINDS A PATH (the vehicle side plans)
            // ⭐ AQ93 R-4023 — "in traffic": SUMO drives it on its own roads; the result (Arrived) comes back the same way.
            if (NavigationConstants.RoadUseOf(p.Flags) is RoadUse.InTraffic or RoadUse.InTrafficPriority) intent.Mode = NavigationMode.Traffic;   // ⭐ CE-9000 — the escort too
            bool indoors = p.BackendForce == (byte)NavigationBackend.FlyerIndoors;   // ⭐ CE-13078 — a flyer's move inside buildings (CE-13076)
            if (indoors) intent.Mode = NavigationMode.FlyIndoors;
            bool landing = p.BackendForce == (byte)NavigationBackend.AirfieldLanding;   // ⭐ CE-13142 (Airfields §19) — a plane goes home: AirfieldUseSystem names the end and releases the hold
            if (landing) intent.Mode = NavigationMode.Land;
            bool dropping = p.BackendForce == (byte)NavigationBackend.AirdropRun;   // ⭐ CE-13163
            if (dropping) intent.Mode = NavigationMode.DropRun;
            intent.OrderedOffDeck   = OrderedOffDeckOf(world, entity);   // ⭐ CE-3814
            intent.FinalDestination = p.Destination;   // raw Cartesian copy — no geo conversion
            if (MathF.Abs(p.Destination.Z) > 1f)   // ⭐ CE-13446 — a move to a deck or below ground says where it aims (cold: once per move)
                Fdp.Core.Logging.FdpLog<MoveToExecutor>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"[Nav] {entity.Index}: a move to ({p.Destination.X:0.0}, {p.Destination.Y:0.0}, {p.Destination.Z:0.0}) off the ground"));
            intent.RouteEntityId    = 0;   // ⭐ Q94 C — a plain point: never a door (or route) left from an earlier move
            intent.TargetSpeed      = p.Speed;
            intent.ArrivalRadius    = p.ArrivalRadius;
            intent.ReverseAllowed   = p.ReverseAllowed;
            intent.Flags            = p.Flags;
            intent.MaxReplans       = p.MaxReplans;
            intent.RouteHandle      = p.RouteHandle;
            intent.LayerMask        = (p.LayerMask & ~NavLayerSelection.WaterModifier) != 0 ? p.LayerMask & ~NavLayerSelection.WaterModifier : OwnProfileMask(world, entity);   // CE-3026 — the vehicle side plans on what the Brain asked for
            intent.MaySwim          = MaySwimOf(world, entity, in p);   // ⭐⭐ CE-3824 (R3) — the ONE permission, on the replicated intent (the modifier bit is not kept on the mask: one source)
            //   ⭐ CE-3733 — none asked ⇒ the man's OWN authored profile (NavAgentProfile, e.g. a scenario opening the climb): it lives where the scenario lives (the brain) and is not
            //   replicated, so on a split cluster the planner (SimHost) never saw it — 📐 lt-trench-climb-out: FailedUnreachable at 2.5 s. On the intent it travels to whoever plans.
            intent.BackendForce     = indoors || landing || dropping ? (byte)0 : p.BackendForce;
            intent.ReplanTimeBudget = 0f;  // no time limit by default; set post-enter if needed
            // ⭐⭐ CE-13309 (G1) — in traffic, but standing OFF the road net (a bay, a garage): our own path to the road point first, then SUMO (§8.1.1)
            if (driveOn && intent.Mode == NavigationMode.Traffic && TryRoadStart(world, entity, p.Destination, out var road, out float snap))
            {
                intent.Mode             = NavigationMode.PathToPoint;
                intent.FinalDestination = new System.Numerics.Vector3(road, 0f);
                intent.ArrivalRadius    = p.ArrivalRadius > 0f ? MathF.Min(p.ArrivalRadius, snap * 0.5f) : snap * 0.5f;   // near enough a lane to be taken
                Fdp.Core.Logging.FdpLog<MoveToExecutor>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,   // ⭐ CE-13445 — cold: once per move
                    $"[Nav] {entity.Index}: off the road net — our own path to the road point ({road.X:0.0}, {road.Y:0.0}) first, then the traffic"));
            }
            world.SetComponent(entity, intent);
            return intent.IntentId;
        }

        /// <summary>⭐ <c>CE-13309</c> — the terrain's answer: is the body off the road net, and where does it get onto it.</summary>
        private static bool TryRoadStart(EntityRepository world, Entity entity, System.Numerics.Vector3 destination, out System.Numerics.Vector2 road, out float snap)
        {
            road = default; snap = 0f;
            if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()?.RoadNet is not { } net) return false;
            if (!world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(entity)) return false;
            var at = world.GetComponentRO<SimTransform>(entity).Position;
            // ⭐ CE-13445 G2 at the START — a car on a DECK or BELOW the ground gets onto the road from its ramp's ground foot (the far end's rule, VehicleEntrances):
            //   📐 pl-underground: from the underground deck the road nearest the car (246.8, 80 — straight through the ground) was chosen, the path to it blocked mid-ramp, the car handed over there.
            //   ⛔ NOT a garage at ground level: its apron lies inside the snap radius, so the car would read as on the net and skip its drive out (📐 pl-house-garage, ir-station-run red).
            var terrain = world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            var from = new System.Numerics.Vector2(at.X, at.Y);
            if (terrain != null && MathF.Abs(at.Z - terrain.GroundHeightAt(at.X, at.Y)) >= Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.OffGroundM
                && Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.TryRampFoot(terrain, at, out var foot))
                from = new System.Numerics.Vector2(foot.X, foot.Y);
            return net.TryRoadStart(from, new System.Numerics.Vector2(destination.X, destination.Y), out road, out snap);
        }

        /// <summary>⭐ <c>CE-13309</c> — the access leg (an in-traffic move whose intent does not aim at its destination) is over: hand the body to the traffic where it now stands.</summary>
        private static unsafe bool TryHandOver(Entity entity, ref LocomotionChannel channel, EntityRepository world, in NavigationIntent intent)
        {
            if (intent.Mode != NavigationMode.PathToPoint) return false;
            MoveToParams p;
            fixed (byte* src = channel.Params)
                p = *(MoveToParams*)src;
            if (NavigationConstants.RoadUseOf(p.Flags) is not (RoadUse.InTraffic or RoadUse.InTrafficPriority) || p.Destination == intent.FinalDestination) return false;
            if (world.HasComponent<SimTransform>(entity))   // ⭐ CE-13445 — cold: once per move
            {
                var at = world.GetComponentRO<SimTransform>(entity).Position;
                var st = world.HasComponent<NavigationStatus>(entity) ? world.GetComponentRO<NavigationStatus>(entity).Result : default;
                Fdp.Core.Logging.FdpLog<MoveToExecutor>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"[Nav] {entity.Index}: the road leg starts at ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0}) — the access leg ended {st}"));
            }
            WriteIntent(world, entity, in p, driveOn: false);
            return true;
        }

        /// <summary>⭐ <c>CE-3814</c> — the one rule for <see cref="NavigationIntent.OrderedOffDeck"/>: 1 when the running behaviour is a superior's or an operator's order.</summary>
        internal static byte OrderedOffDeckOf(EntityRepository world, Entity entity)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(entity)
               && world.GetComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(entity).Origin is Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior
                   or Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Operator ? (byte)1 : (byte)0;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — the one rule for <see cref="NavigationIntent.MaySwim"/>, from WHAT was ordered (⛔ never WHO ordered it —
        /// a mission-plan platoon takes the bridge): ① an explicit swim / ford order and ② an embark onto a vessel in the water put <see cref="NavLayerSelection.WaterModifier"/> on the
        /// move's mask; ③ a goal IN the water (the terrain's water polygons, <see cref="Fdp.Toolkit.Terrain.TerrainWater"/>). ④ (he is in the water now) is <c>PathRequests</c>' — his
        /// position is the planner's to read.
        /// </summary>
        /// <summary>⭐ CE-3824 — how far (m, vertically) a goal may lie from a craft's floor and still be ON it (a 2-D order's goal is at 0: the frame's box decides then).</summary>
        private const float DeckGoalToleranceM = 1.5f;

        public static byte MaySwimOf(EntityRepository world, Entity entity, in MoveToParams p)
        {
            if (NavLayerSelection.MaySwim(p.LayerMask)) return 1;
            if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return 0;
            if (!Fdp.Toolkit.Terrain.TerrainWater.Of(terrain).Contains(new System.Numerics.Vector2(p.Destination.X, p.Destination.Y))) return 0;
            // ⭐⭐ CE-3848 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5 ③) — a goal IN the water opens it for PEOPLE and FLOATERS only: a truck's mis-placed goal never opens a ford
            if (Fdp.Toolkit.Motion.Locomotions.IsVehicle(world, entity) && Fdp.Toolkit.Motion.Locomotions.Of(world, entity) != Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious) return 0;
            // ⛔ a goal on a DECK over the water is not in the water (a stand spot aboard, a place behind a craft's seats)
            return Fdp.Toolkit.Terrain.DoorStates.Of(world)?.Frames is { Count: > 0 } decks
                   && Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, p.Destination, DeckGoalToleranceM) >= 0 ? (byte)0 : (byte)1;
        }

        /// <summary>⭐ CE-3733 — the man's own authored default mask (<see cref="NavAgentProfile.PreferredLayerMask"/>), or 0 (the planner decides, NavLayerSelection.ForMover).</summary>
        private static uint OwnProfileMask(EntityRepository world, Entity entity)
            => world.IsComponentTypeRegistered<NavAgentProfile>() && world.HasComponent<NavAgentProfile>(entity) ? world.GetComponent<NavAgentProfile>(entity).PreferredLayerMask : 0u;

        /// <summary>⭐ AQ96 C2 — stops the body where it stands without ending the move: the intent goes to <c>Mode None</c> (a new id).
        /// The caller marks the id as a hold (<see cref="UnderFireMove.HoldIntentId"/>), so <see cref="Execute"/> keeps the move Running.</summary>
        public static uint Halt(EntityRepository world, Entity entity)
        {
            var intent = world.GetComponent<NavigationIntent>(entity);
            intent.Mode        = NavigationMode.None;
            intent.TargetSpeed = 0f;
            intent.IntentId++;
            world.SetComponent(entity, intent);
            return intent.IntentId;
        }

        // ── Execute ───────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Observes <see cref="NavigationStatus"/> written by the Muscle layer.
        /// Ignores stale status (when <c>status.IntentId != intent.IntentId</c>).
        /// </summary>
        public void Execute(Entity entity, ref LocomotionChannel channel, EntityRepository world, float dt)
        {
            if (!world.IsAlive(entity))
                return;

            var intent = world.GetComponent<NavigationIntent>(entity);

            // ⭐ AQ96 C2 — an intent the under-fire reflex wrote (a halt, a side step, a crawl to cover) is not this move: its result never
            //   ends it. The play keeps Running while he is down; the reflex resumes the move with a fresh intent of its own.
            if (world.IsComponentTypeRegistered<UnderFireMove>() && world.HasComponent<UnderFireMove>(entity))
            {
                uint hold = world.GetComponentRO<UnderFireMove>(entity).HoldIntentId;
                if (hold != 0 && hold == intent.IntentId) return;
            }

            // ── CE-229: NO NavigationStatus YET (or ever) is the SAME situation as a stale one ──
            //
            // NavigationStatus is written by the MUSCLE layer. This executor runs on the BRAIN, so on
            // an entity with no muscle tier the component is simply never there — measured on a platoon
            // commander, which carries NavigationIntent but not NavigationStatus. GetComponent threw,
            // the exception escaped ModuleHostKernel.UpdateInternal, and the whole HOST died on the
            // frame after a mission task named MoveToLocation for that entity.
            //
            // ⭐ Tolerating it is not a new policy — it is the policy two lines below. The stale-check
            //   already returns "keep Running; Muscle layer hasn't caught up yet" for a status that
            //   exists but reports a different intent; a status that does not exist yet is that same
            //   condition one step earlier. HillAttackCommanderNodes.cs:155 already treats a missing
            //   NavigationStatus exactly this way (trace + NodeStatus.Running), and the generator proof
            //   test notes the same shape. This executor was the outlier that threw.
            //
            // ⛔ It does NOT silently succeed: the channel stays Running, so a behaviour waiting on
            //   arrival keeps waiting rather than being told it arrived.
            if (!world.HasComponent<NavigationStatus>(entity))
                return;   // keep Running; no muscle layer has reported on this entity

            var status = world.GetComponent<NavigationStatus>(entity);

            // ── Stale-check: ignore status reports for a different intent ──────────────────────
            if (status.IntentId != intent.IntentId)
                return;   // keep Running; Muscle layer hasn't caught up yet

            // ── Map NavigationResult to channel status ─────────────────────────────────────────
            switch (status.Result)
            {
                case NavigationResult.Arrived:
                    // ⭐ CE-9020 (mode 1 → 2) — a move handed to the civilian traffic whose traffic leg ENDED short of the destination (SUMO was
                    //   sent the nearest road point to a destination off its net, or would not take the move at all): the same move goes on,
                    //   planned by our own planner with the road use stepped down — one route planner for every mover. Arrived only there.
                    if (intent.Mode == NavigationMode.Traffic && TryDriveOn(entity, ref channel, world, in intent)) break;
                    if (TryHandOver(entity, ref channel, world, in intent)) break;
                    channel.Status = NodeStatus.Success;
                    world.Bus.Publish(new MoveCompletedEvent
                    {
                        Target      = entity,
                        Reason      = NavigationResult.Arrived,
                        RouteHandle = status.RouteHandle,
                    });
                    break;

                case NavigationResult.FailedBlocked:
                case NavigationResult.FailedUnreachable:
                case NavigationResult.NoPath:
                case NavigationResult.FailedNoLayer:
                case NavigationResult.FailedInvalidHandle:
                    if (TryHandOver(entity, ref channel, world, in intent)) break;   // ⭐ CE-13309 — no path to the road: hand over where it stands (the old behaviour)
                    channel.Status = NodeStatus.Failure;
                    world.Bus.Publish(new MoveCompletedEvent
                    {
                        Target      = entity,
                        Reason      = status.Result,
                        RouteHandle = status.RouteHandle,
                    });
                    break;

                case NavigationResult.PathFound:
                case NavigationResult.InProgress:
                default:
                    // Keep Running — nothing to do.
                    break;
            }
        }

        /// <summary>⭐ CE-9020 — the traffic leg of <paramref name="intent"/> has ended; when the body is still farther from the destination than
        /// a traffic arrival may end (<see cref="NavigationConstants.TrafficArrivalSlackMetres"/>), the move is written again as our own path
        /// (in-traffic → <see cref="RoadUse.Prefer"/>; priority keeps <see cref="RoadUse.InTrafficPriority"/> on a PathToPoint leg, so the beacon and
        /// siren stay on (⭐ CE-3918), and the planner drives it like <see cref="RoadUse.StronglyPrefer"/>, the escort keeping to the roads) and
        /// the channel keeps Running. False ⇒ it has arrived.</summary>
        private static unsafe bool TryDriveOn(Entity entity, ref LocomotionChannel channel, EntityRepository world, in NavigationIntent intent)
        {
            if (!world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(entity)) return false;
            var at = world.GetComponentRO<SimTransform>(entity).Position;
            float dx = at.X - intent.FinalDestination.X, dy = at.Y - intent.FinalDestination.Y;
            float reach = MathF.Max(intent.ArrivalRadius, NavigationConstants.TrafficArrivalSlackMetres);
            if (dx * dx + dy * dy <= reach * reach) return false;
            MoveToParams p;
            fixed (byte* src = channel.Params)
                p = *(MoveToParams*)src;
            bool priority = NavigationConstants.RoadUseOf(p.Flags) == RoadUse.InTrafficPriority;
            if (!priority) p.Flags = NavigationConstants.WithRoadUse(p.Flags, RoadUse.Prefer);
            WriteIntent(world, entity, in p, driveOn: false);
            if (priority)   // ⭐ CE-3918 — our own path (not Traffic again), still a priority drive
            {
                var own = world.GetComponent<NavigationIntent>(entity);
                own.Mode = NavigationMode.PathToPoint;
                world.SetComponent(entity, own);
            }
            return true;
        }

        // ── OnExit ────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Clears the <see cref="NavigationIntent.Mode"/> so the Muscle layer stops
        /// processing this command.
        /// </summary>
        public void OnExit(Entity entity, ref LocomotionChannel channel, EntityRepository world)
        {
            var intent = world.GetComponent<NavigationIntent>(entity);
            intent.Mode        = NavigationMode.None;
            intent.TargetSpeed = 0f;
            intent.IntentId++;
            world.SetComponent(entity, intent);
        }
    }
}

