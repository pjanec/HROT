using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Navigation.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3724</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-7, §5e) — a CROWD agent's way onto the ONE crossing (<see cref="LinkTraversal"/>): the crowd path
    /// (a host that drives infantry by <see cref="IDtCrowdProvider"/>, the seam R-1070 keeps) crosses a climb or a ladder EXACTLY as the walker does.
    /// <list type="bullet">
    ///   <item>Within <see cref="LinkTraversals.StartReachM"/> of a link the man's profile crosses (<see cref="LinkTraversals.Begin"/>; a Jump link is the animals', not this): the crossing is ADDED, the
    ///   crowd lets go of him (unregistered, <see cref="CrowdAgent"/> removed, <see cref="NavigationPhase.AwaitingTraversal"/> so the crowd's velocity is not applied) and
    ///   <see cref="OffMeshTraversalStartedEvent"/> is published.</item>
    ///   <item>Each tick he is moved by <see cref="LinkTraversals.Advance"/> — the walker's own step; at its end he stands on the far end, the crossing is removed, <see cref="OffMeshTraversalEndedEvent"/>
    ///   published, and he rejoins the crowd there (<see cref="NavigationIntentBridgeSystem.JoinCrowd(IDtCrowdProvider?, EntityRepository, Entity, in NavigationIntent)"/>, the bridge's own join), phase Following.</item>
    /// </list>
    /// ⛔ SUPERSEDED (navig-2 §11's first build): it paused the agent 3 m before ANY non-walk waypoint and waited for an animation montage to end — a resume that was never written (an empty
    /// handler), so a crowd agent reaching a link froze for good. The animation tier reads the Started / Ended events and the crossing's kind and phase, as for the walker.
    /// Must run BEFORE <see cref="CrowdAgentUpdateSystem"/> in the same tick so the suppressed phase is seen before the velocity write.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [UpdateBefore(typeof(CrowdAgentUpdateSystem))]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class OffMeshLinkDetectionSystem : IEcsModuleSystem
    {
        private readonly IPathRegistry _pathRegistry;
        private readonly IDtCrowdProvider _dtCrowd;
        private readonly float _lookaheadDistance;

        // Scratch buffer for waypoint look-ahead (reused each tick, sized for 8 waypoints).
        [Fdp.Core.WorldDerived("fixed scratch buffer")]
        private readonly NavWaypoint[] _waypointScratch = new NavWaypoint[8];

        /// <summary>
        /// Creates the system with the muscle-side path registry and crowd provider.
        /// </summary>
        /// <param name="pathRegistry">Muscle-owned path store (read-only).</param>
        /// <param name="dtCrowd">Crowd provider (for unregistering agents during traversal).</param>
        /// <param name="lookaheadDistance">
        /// Maximum distance ahead (metres) to scan for off-mesh links. Default 3.0 m.
        /// </param>
        public OffMeshLinkDetectionSystem(
            IPathRegistry pathRegistry,
            IDtCrowdProvider dtCrowd,
            float lookaheadDistance = 3.0f)
        {
            _pathRegistry      = pathRegistry ?? throw new ArgumentNullException(nameof(pathRegistry));
            _dtCrowd           = dtCrowd      ?? throw new ArgumentNullException(nameof(dtCrowd));
            _lookaheadDistance = lookaheadDistance;
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(OffMeshLinkDetectionSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            // ── ① step every crowd agent already on a crossing (the walker steps its own) ──
            if (repo.IsComponentTypeRegistered<LinkTraversal>() && repo.IsComponentTypeRegistered<NavigationStatus>() && repo.IsComponentTypeRegistered<SimTransform>())
            {
                var crossing = repo.Query().With<LinkTraversal>().With<NavigationStatus>().With<SimTransform>().Build();
                foreach (var entity in crossing)
                {
                    if (repo.GetComponentRO<NavigationStatus>(entity).Phase != NavigationPhase.AwaitingTraversal) continue;   // ⭐ only a crowd crossing is in this phase
                    Step(repo, entity, deltaTime);
                }
            }

            // ── ② a crowd agent at a link begins the crossing ──
            if (!repo.IsComponentTypeRegistered<CrowdAgent>()
                || !repo.IsComponentTypeRegistered<NavigationCorridorMuscle>()
                || !repo.IsComponentTypeRegistered<NavigationStatus>()
                || !repo.IsComponentTypeRegistered<SimTransform>()
                || !repo.IsComponentTypeRegistered<LinkTraversal>())
                return;

            var query = repo.Query()
                .With<CrowdAgent>()
                .With<SimTransform>()
                .With<NavigationStatus>()
                .With<NavigationCorridorMuscle>()
                .Build();

            foreach (var entity in query)
            {
                var status   = repo.GetComponent<NavigationStatus>(entity);
                var corridor = repo.GetComponent<NavigationCorridorMuscle>(entity);
                var tf       = repo.GetComponent<SimTransform>(entity);
                if (status.Phase == NavigationPhase.AwaitingTraversal || repo.HasComponent<LinkTraversal>(entity)) continue;
                if (corridor.RouteHandle == 0) continue;
                int lookStart  = corridor.CurrentSegmentIndex;
                int maxToCheck = Math.Min(_waypointScratch.Length, corridor.TotalSegmentCount - lookStart);
                if (maxToCheck < 2) continue;
                if (!_pathRegistry.TryGetWaypointsSlice(corridor.RouteHandle, lookStart, maxToCheck, _waypointScratch.AsSpan(0, maxToCheck), out int fetched) || fetched < 2)
                    continue;
                var here = tf.Position.AsVector3;
                for (int i = 0; i + 1 < fetched; i++)
                {
                    var wp = _waypointScratch[i];
                    if (wp.Traversal == TraversalKind.Walk) continue;
                    float dist = Vector2.Distance(new Vector2(here.X, here.Y), new Vector2(wp.Position.X, wp.Position.Y));
                    if (dist > _lookaheadDistance) break;                     // waypoints are ordered; nothing nearer beyond
                    if (dist > LinkTraversals.StartReachM) break;             // not at it yet: the crowd walks him there
                    if (!LinkTraversals.IsMansCrossing(wp.Traversal)) break;   // a Jump link is the animals' (LT-11)
                    if (LinkTraversals.Begin(wp.Traversal, here, _waypointScratch[i + 1].Position, 0, 0f) is { } c) BeginTraversal(repo, entity, wp, c, status);
                    break;
                }
            }
        }

        private void BeginTraversal(EntityRepository repo, Entity entity, NavWaypoint linkWaypoint, LinkTraversal crossing, NavigationStatus status)
        {
            status.Phase = NavigationPhase.AwaitingTraversal;                 // the crowd's velocity is not applied
            status.CurrentTraversalKind = linkWaypoint.Traversal;
            repo.SetComponent(entity, status);
            repo.AddComponent(entity, crossing);
            repo.Bus.Publish(new OffMeshTraversalStartedEvent { Target = entity, LinkWorldPos = linkWaypoint.Position, TraversalKind = linkWaypoint.Traversal });
            _dtCrowd.UnregisterAgent(entity);
            repo.RemoveComponent<CrowdAgent>(entity);
        }

        /// <summary>One tick of a crowd agent's crossing: <see cref="LinkTraversals.Advance"/>; at its end he stands on the far end and rejoins the crowd.</summary>
        private void Step(EntityRepository repo, Entity entity, float dt)
        {
            var c = repo.GetComponent<LinkTraversal>(entity);
            // ⭐ LT-5 — the walker's rule: a man DOWN on it stays where he is, the crossing ends unsuccessful
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(entity)
                && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))
            {
                repo.RemoveComponent<LinkTraversal>(entity);
                repo.Bus.Publish(new OffMeshTraversalEndedEvent { Target = entity, Kind = c.Kind, Success = 0 });
                return;
            }
            bool done = LinkTraversals.Advance(ref c, dt, out var pos, out var facing);
            var tf = repo.GetComponent<SimTransform>(entity);
            tf.Position = pos;
            tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(facing.Y, facing.X));
            repo.SetComponent(entity, tf);
            if (!done) { repo.SetComponent(entity, c); return; }
            repo.RemoveComponent<LinkTraversal>(entity);
            repo.Bus.Publish(new OffMeshTraversalEndedEvent { Target = entity, Kind = c.Kind, Success = 1 });
            var status = repo.GetComponent<NavigationStatus>(entity);
            status.Phase = NavigationPhase.Following;
            status.CurrentTraversalKind = TraversalKind.Walk;
            repo.SetComponent(entity, status);
            if (repo.IsComponentTypeRegistered<NavigationIntent>() && repo.HasComponent<NavigationIntent>(entity))
                NavigationIntentBridgeSystem.JoinCrowd(_dtCrowd, repo, entity, repo.GetComponentRO<NavigationIntent>(entity));
            else if (!repo.HasComponent<CrowdAgent>(entity))
                repo.AddComponent(entity, default(CrowdAgent));
        }
    }
}
