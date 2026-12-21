using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Fake;
using Fdp.Toolkit.Navigation.Systems;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3724</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-7, §5e) — <see cref="OffMeshLinkDetectionSystem"/>: a CROWD agent crosses a link on the ONE crossing
    /// (<see cref="LinkTraversal"/>, stepped by <see cref="LinkTraversals.Advance"/> — the walker's own step), and rejoins the crowd at its far end.
    /// ⛔ SUPERSEDED (DD-Tests-Nav §4.1): these rows asserted a pause 3 m before ANY non-walk waypoint (a Jump) that waited for an animation montage to end — a resume never written.
    /// </summary>
    public class OffMeshLinkDetectionSystemTests
    {
        private const int RouteHandle = 10;
        private const float Lookahead = 3.0f;
        private static readonly Vector3 LinkStart = new(5f, 0f, 0f), LinkEnd = new(6.2f, 0f, 3f);   // a 3 m ladder: its foot, its top

        private static EntityRepository CreateWorld()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<NavigationStatus>();
            repo.RegisterComponent<NavigationIntent>();
            repo.RegisterComponent<NavigationCorridorMuscle>();
            repo.RegisterComponent<CrowdAgent>();
            repo.RegisterComponent<LinkTraversal>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<OffMeshTraversalStartedEvent>();
            repo.RegisterEvent<OffMeshTraversalEndedEvent>();
            return repo;
        }

        /// <summary>A path: walk to the ladder's foot (marked with <paramref name="kind"/>, the planner's mark of a link's START), its top, then on.</summary>
        private static MusclePathRegistry Path(TraversalKind kind = TraversalKind.Ladder)
        {
            var registry = new MusclePathRegistry();
            registry.StoreOrReplace(RouteHandle, new[]
            {
                new NavWaypoint { Position = Vector3.Zero, Traversal = TraversalKind.Walk },
                new NavWaypoint { Position = LinkStart, Traversal = kind },
                new NavWaypoint { Position = LinkEnd, Traversal = TraversalKind.Walk },
                new NavWaypoint { Position = new Vector3(9f, 0f, 3f), Traversal = TraversalKind.Walk },
            });
            return registry;
        }

        private static Entity Agent(EntityRepository repo, FakeDtCrowdProvider crowd, Vector3 position)
        {
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = position });
            repo.AddComponent(entity, new SimVelocity());
            repo.AddComponent(entity, new NavigationStatus { Phase = NavigationPhase.Following });
            repo.AddComponent(entity, new NavigationIntent { FinalDestination = new Vector3(9f, 0f, 3f), TargetSpeed = 1.5f });
            repo.AddComponent(entity, default(CrowdAgent));
            repo.AddComponent(entity, new NavigationCorridorMuscle { RouteHandle = RouteHandle, CurrentSegmentIndex = 0, TotalSegmentCount = 4 });
            crowd.RegisterAgent(entity, new CrowdAgentParams { Radius = 0.4f, Height = 1.8f, MaxSpeed = 5f, MaxAcceleration = 20f }, position);
            return entity;
        }

        private static OffMeshTraversalStartedEvent[] Started(EntityRepository repo) { repo.Bus.SwapBuffers(); return repo.Bus.Read<OffMeshTraversalStartedEvent>().ToArray(); }

        /// <summary>⭐ A walk-only path: nothing begins.</summary>
        [Fact]
        public void NoLink_NothingBegins()
        {
            using var repo = CreateWorld();
            var registry = new MusclePathRegistry();
            registry.StoreOrReplace(RouteHandle, new[] { new NavWaypoint { Position = Vector3.Zero }, new NavWaypoint { Position = new Vector3(5f, 0f, 0f) } });
            var crowd = new FakeDtCrowdProvider();
            var e = Agent(repo, crowd, new Vector3(4.8f, 0f, 0f));
            repo.GetComponentRW<NavigationCorridorMuscle>(e).TotalSegmentCount = 2;
            new OffMeshLinkDetectionSystem(registry, crowd, Lookahead).Execute(repo, 0.1f);
            Assert.Equal(NavigationPhase.Following, repo.GetComponent<NavigationStatus>(e).Phase);
            Assert.False(repo.HasComponent<LinkTraversal>(e));
        }

        /// <summary>⭐ 2 m short of the link (beyond <see cref="LinkTraversals.StartReachM"/>): the crowd walks him there — not begun yet. 🔴 Red-proof: begun at the look-ahead (the old rule) ⇒ red.</summary>
        [Fact]
        public void ShortOfTheLink_NotBegunYet()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var e = Agent(repo, crowd, new Vector3(3f, 0f, 0f));
            new OffMeshLinkDetectionSystem(Path(), crowd, Lookahead).Execute(repo, 0.1f);
            Assert.Equal(NavigationPhase.Following, repo.GetComponent<NavigationStatus>(e).Phase);
            Assert.False(repo.HasComponent<LinkTraversal>(e));
            Assert.True(repo.HasComponent<CrowdAgent>(e));
        }

        /// <summary>⭐ At the ladder's foot: the ONE crossing is ADDED (kind Ladder, from where he stands to the link's far end, the profile's duration), the crowd lets go of him
        /// (unregistered, <see cref="CrowdAgent"/> gone, phase AwaitingTraversal) and <see cref="OffMeshTraversalStartedEvent"/> names the link. 🔴 Red-proof: no crossing added ⇒ red.</summary>
        [Fact]
        public void AtTheLink_TheCrossingBegins_AndTheCrowdLetsGo()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var at = new Vector3(4.7f, 0f, 0f);
            var e = Agent(repo, crowd, at);
            new OffMeshLinkDetectionSystem(Path(), crowd, Lookahead).Execute(repo, 0.1f);
            var c = repo.GetComponent<LinkTraversal>(e);
            Assert.Equal(TraversalKind.Ladder, c.Kind);
            Assert.Equal(at, c.From); Assert.Equal(LinkEnd, c.To);
            Assert.Equal(LinkTraversals.Begin(TraversalKind.Ladder, at, LinkEnd, 0, 0f)!.Value.Duration, c.Duration, 3);
            Assert.Equal(NavigationPhase.AwaitingTraversal, repo.GetComponent<NavigationStatus>(e).Phase);
            Assert.False(repo.HasComponent<CrowdAgent>(e));
            Assert.False(crowd.TryGetAgentSnapshot(e, out _), "unregistered from the crowd");
            var s = Assert.Single(Started(repo));
            Assert.Equal(e, s.Target); Assert.Equal(LinkStart, s.LinkWorldPos); Assert.Equal(TraversalKind.Ladder, s.TraversalKind);
        }

        /// <summary>
        /// ⭐⭐ The crossing is STEPPED by the walker's own rule (<see cref="LinkTraversals.Advance"/>: midway he is where <see cref="LinkTraversals.At"/> says) to the far end; there it is removed,
        /// <see cref="OffMeshTraversalEndedEvent"/> (success) is published and he REJOINS the crowd (registered again, <see cref="CrowdAgent"/> back, phase Following). 🔴 Red-proof: the end not
        /// rejoining the crowd ⇒ he stays dormant on the roof (the montage-wait's frozen agent).
        /// </summary>
        [Fact]
        public void TheCrossing_IsSteppedToTheFarEnd_AndHeRejoinsTheCrowd()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var e = Agent(repo, crowd, new Vector3(4.7f, 0f, 0f));
            var sys = new OffMeshLinkDetectionSystem(Path(), crowd, Lookahead);
            const float dt = 1f / 60f;
            sys.Execute(repo, dt);
            var begun = repo.GetComponent<LinkTraversal>(e);
            int half = (int)(begun.Duration / dt / 2f);
            for (int i = 0; i < half; i++) sys.Execute(repo, dt);
            var mid = repo.GetComponent<LinkTraversal>(e);
            Assert.Equal(LinkTraversals.At(in mid, mid.Elapsed / mid.Duration), repo.GetComponent<SimTransform>(e).Position.AsVector3);
            for (int i = 0; i < half * 2 + 10 && repo.HasComponent<LinkTraversal>(e); i++) sys.Execute(repo, dt);
            Assert.False(repo.HasComponent<LinkTraversal>(e), "the crossing ends");
            Assert.Equal(LinkEnd, repo.GetComponent<SimTransform>(e).Position.AsVector3);
            repo.Bus.SwapBuffers();
            var ended = Assert.Single(repo.Bus.Read<OffMeshTraversalEndedEvent>().ToArray());
            Assert.Equal(1, ended.Success); Assert.Equal(TraversalKind.Ladder, ended.Kind);
            Assert.Equal(NavigationPhase.Following, repo.GetComponent<NavigationStatus>(e).Phase);
            Assert.True(repo.HasComponent<CrowdAgent>(e), "back in the crowd");
            Assert.True(crowd.TryGetAgentSnapshot(e, out _), "registered again, at the far end");
        }

        /// <summary>⭐ A JUMP link is the animals' (LT-11): a crowd man does not take it as a crossing. 🔴 Red-proof: any non-walk waypoint begun (the old rule) ⇒ red.</summary>
        [Fact]
        public void AJumpLink_IsNotACrowdMansCrossing()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var e = Agent(repo, crowd, new Vector3(4.7f, 0f, 0f));
            new OffMeshLinkDetectionSystem(Path(TraversalKind.Jump), crowd, Lookahead).Execute(repo, 0.1f);
            Assert.False(repo.HasComponent<LinkTraversal>(e));
            Assert.Equal(NavigationPhase.Following, repo.GetComponent<NavigationStatus>(e).Phase);
        }

        /// <summary>⭐ LT-5 — a man DOWN on it stays where he is; the crossing ends unsuccessful. 🔴 Red-proof: no down check ⇒ he climbs on.</summary>
        [Fact]
        public void AManDownOnIt_StaysWhereHeIs()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var e = Agent(repo, crowd, new Vector3(4.7f, 0f, 0f));
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            var sys = new OffMeshLinkDetectionSystem(Path(), crowd, Lookahead);
            for (int i = 0; i < 30; i++) sys.Execute(repo, 1f / 60f);
            var was = repo.GetComponent<SimTransform>(e).Position.AsVector3;
            repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(e).Current = 0f;
            sys.Execute(repo, 1f / 60f);
            Assert.False(repo.HasComponent<LinkTraversal>(e));
            Assert.Equal(was, repo.GetComponent<SimTransform>(e).Position.AsVector3);
            repo.Bus.SwapBuffers();
            Assert.Equal(0, Assert.Single(repo.Bus.Read<OffMeshTraversalEndedEvent>().ToArray()).Success);
        }

        /// <summary>⭐ Two agents at the same link: both begin in the same tick.</summary>
        [Fact]
        public void TwoAgentsAtTheSameLink_BothBegin()
        {
            using var repo = CreateWorld();
            var crowd = new FakeDtCrowdProvider();
            var a = Agent(repo, crowd, new Vector3(4.7f, 0f, 0f));
            var b = Agent(repo, crowd, new Vector3(5f, 0.3f, 0f));
            new OffMeshLinkDetectionSystem(Path(), crowd, Lookahead).Execute(repo, 0.1f);
            Assert.True(repo.HasComponent<LinkTraversal>(a));
            Assert.True(repo.HasComponent<LinkTraversal>(b));
        }
    }
}
