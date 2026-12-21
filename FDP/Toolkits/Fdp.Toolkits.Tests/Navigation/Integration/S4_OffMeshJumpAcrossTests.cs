using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Fake;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests.Integration
{
    /// <summary>
    /// S4 -- a crowd agent at an off-mesh link, through the whole navigation harness (the bridge, the crowd update, the detector).
    /// ⭐ CE-3724 (DESIGN_Link_Traversal LT-7): a crowd man crosses a LADDER on the ONE crossing (<see cref="LinkTraversal"/>) — the Started event, AwaitingTraversal, the crowd lets go;
    /// ⛔ SUPERSEDED: a JUMP link within 3 m (the animals' link, LT-11) is no man's crossing.
    /// </summary>
    public sealed class S4_OffMeshJumpAcrossTests
    {
        [Fact]
        public void OffMeshJump_OffMeshLinkDetected_EventFiresAndPhaseSetToAwaiting()
        {
            using var h = new NavTestHarness(NavTestMaps.LoadOffMeshJump());

            // Entity inside polygon 0 (X: 0..10, Z: 0..10), 0.3 m from the ladder's foot.
            var entity = h.SpawnInfantry(new Vector2(8.7f, 0f));

            // Allocate a route handle and seed the path registry directly,
            // bypassing the solver so the test is hermetic.
            int handle = NavigationHandleAllocator.Allocate();
            h.PathRegistry.Muscle.StoreOrReplace(handle, new[]
            {
                new NavWaypoint { Position = new Vector3(5f, 0f, 0f), Traversal = TraversalKind.Walk },
                new NavWaypoint { Position = new Vector3(9f, 0f, 0f), Traversal = TraversalKind.Ladder },
                new NavWaypoint { Position = new Vector3(10.2f, 0f, 3f), Traversal = TraversalKind.Walk },
            });

            // Attach the corridor component (not added by SpawnInfantry).
            h.Repo.AddComponent(entity, new NavigationCorridorMuscle
            {
                RouteHandle         = handle,
                CurrentSegmentIndex = 0,
                TotalSegmentCount   = 3,
            });

            // Place the entity into Following phase so OffMeshDetect will process it.
            ref var status = ref h.Repo.GetComponentRW<NavigationStatus>(entity);
            status.Phase = NavigationPhase.Following;

            h.Tick();

            // OffMeshTraversalStartedEvent must have been captured.
            Assert.True(h.EventLog.HasOffMeshTraversalStarted(),
                "Expected OffMeshTraversalStartedEvent to be captured at the ladder's foot.");
            Assert.Equal(TraversalKind.Ladder, h.Repo.GetComponent<LinkTraversal>(entity).Kind);   // ⭐ CE-3724 — the ONE crossing

            // Phase must have been set to AwaitingTraversal.
            var updatedStatus = h.Repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(NavigationPhase.AwaitingTraversal, updatedStatus.Phase);

            // CrowdAgent tag must have been removed.
            Assert.False(h.Repo.HasComponent<CrowdAgent>(entity),
                "CrowdAgent should be removed when off-mesh traversal begins.");
        }
    }
}
