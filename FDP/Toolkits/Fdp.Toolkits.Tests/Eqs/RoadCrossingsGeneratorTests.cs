using System;
using System.Numerics;
using CarKinem.Road;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tests.Squad;
using Xunit;

namespace Fdp.Toolkit.Tests.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1, PLAN_Living_City PD-4) — the cordon's ROADS IN: every point at
    /// which the road graph meets the outer ring round the scene, nearest the self first, one per road.
    /// <para>The graph is test-town's (<see cref="TestTownRoads"/>): Main Street along y = 200 and Cross Street along x = 200, meeting at (200, 200). A ring of
    /// 50 m round the junction is crossed by all four arms — at (150, 200), (250, 200), (200, 150) and (200, 250) — and by nothing else.</para>
    /// </summary>
    public sealed class RoadCrossingsGeneratorTests : IDisposable
    {
        private readonly EntityRepository _w = new();

        public RoadCrossingsGeneratorTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.SetSingletonManaged(new RoadNetworkHolder(TestTownRoads.Build(), takeOwnership: true));
        }

        public void Dispose()
        {
            _w.GetSingletonManaged<RoadNetworkHolder>()!.Dispose();
            _w.Dispose();
        }

        private Entity At(float x, float y)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            return e;
        }

        /// <summary>The ask: the scene in slot 1, the outer ring as the search radius.</summary>
        private static EqsSensor Ask(Entity self, Vector3 scene, float ring) => new()
        {
            ContextSlot0 = self,
            ContextPoint1 = scene,
            ContextPointMask = EqsSensor.Point1Bit,
            SearchRadius = ring,
        };

        private static bool Has(Span<EqsResult> found, int n, float x, float y)
        {
            for (int i = 0; i < n; i++)
                if (MathF.Abs(found[i].PositionX - x) < 1.0f && MathF.Abs(found[i].PositionY - y) < 1.0f) return true;
            return false;
        }

        /// <summary>
        /// ⭐ The realism row: a post belongs on EVERY road into the cordon and nowhere else — four arms, four crossings, each on its own road.
        /// 🔴 Red-proof (compiles): drop the sign-change test in <c>Generate</c> and keep every sample ⇒ hundreds of candidates, none on the ring.
        /// </summary>
        [Fact]
        public void CE13319_EveryRoadIntoTheCordon_CrossesTheRingExactlyOnce()
        {
            var self = At(200f, 120f);
            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            int n = new RoadCrossingsGenerator().Generate(self, ref sensor, _w, found);

            Assert.Equal(4, n);
            Assert.True(Has(found, n, 150f, 200f), "the west arm");
            Assert.True(Has(found, n, 250f, 200f), "the east arm");
            Assert.True(Has(found, n, 200f, 150f), "the south arm");
            Assert.True(Has(found, n, 200f, 250f), "the north arm");
            for (int i = 0; i < n; i++)   // every crossing is ON the ring, not merely near the scene
                Assert.InRange(Vector2.Distance(new Vector2(found[i].PositionX, found[i].PositionY), new Vector2(200f, 200f)), 49f, 51f);
        }

        /// <summary>
        /// ⭐⭐ The realism row the separation must NOT be standing in for: TWO POSTS ON ONE ROAD. With the dedupe switched off entirely, test-town's four arms
        /// still answer four crossings — a sample landing exactly ON the ring is one crossing, not two.
        /// 🔴 Red-proof (compiles, and it is how the defect was found): count "exactly on the ring" as outside — <c>(prevGap &lt; 0f) != (gap &lt; 0f)</c> — and each
        /// arm crossed at an exact sample emits twice ⇒ 6.
        /// </summary>
        [Fact]
        public void CE13319_ASampleLandingOnTheRing_IsOneCrossingNotTwo()
        {
            var self = At(200f, 120f);
            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 50f);   // 50 m on a 200 m arm sampled every 5 m lands EXACTLY on the ring
            Span<EqsResult> found = stackalloc EqsResult[32];

            int n = new RoadCrossingsGenerator { MinSeparationMetres = 0f }.Generate(self, ref sensor, _w, found);

            Assert.Equal(4, n);
        }

        /// <summary>⭐ The design's sequence says "nearest first": the arm the police are coming up is answered first.</summary>
        [Fact]
        public void CE13319_TheCrossings_ComeBackNearestTheSelfFirst()
        {
            var self = At(200f, 0f);   // up Cross Street from the south
            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            int n = new RoadCrossingsGenerator().Generate(self, ref sensor, _w, found);

            Assert.Equal(4, n);
            Assert.Equal((200f, 150f), (MathF.Round(found[0].PositionX), MathF.Round(found[0].PositionY)));
            Assert.Equal((200f, 250f), (MathF.Round(found[n - 1].PositionX), MathF.Round(found[n - 1].PositionY)));
        }

        /// <summary>
        /// ⭐ A ring that swallows the whole graph has no road INTO it — every segment lies inside, so nothing crosses.
        /// 🔴 Red-proof: return <c>true</c> from <c>Meets</c> and the sampling still finds nothing — the two guards are independent, which is the point.
        /// </summary>
        [Fact]
        public void CE13319_ARingAroundTheWholeTown_HasNoCrossing()
        {
            var self = At(200f, 200f);
            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 1000f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            Assert.Equal(0, new RoadCrossingsGenerator().Generate(self, ref sensor, _w, found));
        }

        /// <summary>⭐ A ring off the road network entirely: nothing to post on. ⛔ Not an error — a cordon in open ground is a real answer.</summary>
        [Fact]
        public void CE13319_ARingOffTheRoads_AnswersNothing()
        {
            var self = At(2000f, 2000f);
            var sensor = Ask(self, new Vector3(2000f, 2000f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            Assert.Equal(0, new RoadCrossingsGenerator().Generate(self, ref sensor, _w, found));
        }

        /// <summary>⭐ Two crossings within the separation are ONE road in (a dual carriageway): the second is dropped.</summary>
        [Fact]
        public void CE13319_TwoCarriagewaysOfOneRoad_AreOneRoadIn()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            var b = new RoadNetworkBuilder();
            b.AddNode(new Vector2(0f, 0f)); b.AddNode(new Vector2(0f, 200f));
            b.AddNode(new Vector2(6f, 0f)); b.AddNode(new Vector2(6f, 200f));   // the second carriageway, 6 m away
            var up = new Vector2(0f, 200f);
            b.AddSegment(new Vector2(0f, 0f), up, new Vector2(0f, 200f), up, laneWidth: 3.5f, laneCount: 1, startNodeIdx: 0, endNodeIdx: 1);
            b.AddSegment(new Vector2(6f, 0f), up, new Vector2(6f, 200f), up, laneWidth: 3.5f, laneCount: 1, startNodeIdx: 2, endNodeIdx: 3);
            w.SetSingletonManaged(new RoadNetworkHolder(b.Build(cellSize: 10f, gridWidth: 40, gridHeight: 40), takeOwnership: true));

            var self = w.CreateEntity();
            w.AddComponent(self, new SimTransform { Position = new Vector3(3f, 0f, 0f), Rotation = Quaternion.Identity });
            var sensor = Ask(self, new Vector3(3f, 100f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            int n = new RoadCrossingsGenerator().Generate(self, ref sensor, w, found);
            w.GetSingletonManaged<RoadNetworkHolder>()!.Dispose();

            Assert.Equal(2, n);   // one in, one out — not four: the two carriageways are 6 m apart and count once at each end
        }

        /// <summary>⛔ No scene (no slot-1 entity, no point) ⇒ the query cannot be evaluated: −1, and the solver publishes nothing (§IEqsGenerator).</summary>
        [Fact]
        public void CE13319_WithNoScene_TheQueryIsNotEvaluable()
        {
            var self = At(200f, 120f);
            var sensor = new EqsSensor { ContextSlot0 = self, SearchRadius = 50f };
            Span<EqsResult> found = stackalloc EqsResult[32];

            Assert.Equal(-1, new RoadCrossingsGenerator().Generate(self, ref sensor, _w, found));
        }

        /// <summary>
        /// ⭐⭐ THE PATH PRODUCTION TAKES, and the one <c>CE-14040</c> opened: the road graph reaches an EQS solve because the
        /// <c>RoadNetworkHolder</c> is on the SoD snapshot's singleton ALLOWLIST (<c>FDP/Engine/Fdp.Core/EntityRepository.Sync.cs</c>) — the
        /// same list that carries <c>ICoverProvider</c>, which is why COVER answered from a solve and the roads did not.
        /// 📌 Before that line a live editor run answered ZERO crossings on every tick and the cordon posted not one road.
        /// 🔴 Red-proof (compiles): remove the <c>RoadNetworkHolder</c> line from the allowlist ⇒ this answers "no graph".
        /// ⚠ SUPERSEDED: a rail here read the graph from <c>ZoneEnvironmentData</c>. That was aero's own wrong inference — the source was
        /// never the problem (coordinator's STEER, measured).
        /// </summary>
        [Fact]
        public void CE14040_TheRoadGraph_IsOnTheSolverSnapshotsSingletonAllowlist()
        {
            using var live = new EntityRepository();
            live.RegisterComponent<SimTransform>();
            var roads = TestTownRoads.Build();
            using var holder = new RoadNetworkHolder(roads, takeOwnership: true);
            live.SetSingletonManaged(holder);
            var self = live.CreateEntity();
            live.AddComponent(self, new SimTransform { Position = new Vector3(200f, 120f, 0f), Rotation = Quaternion.Identity });

            using var snapshot = new EntityRepository();
            snapshot.SyncFrom(live);   // what the EQS solver reads: only the allowlisted singletons travel (SyncFrom borrows them)

            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];
            int n = new RoadCrossingsGenerator().Generate(self, ref sensor, snapshot, found);

            Assert.Equal(4, n);
            Assert.Equal(0, found[0].Flags & RoadCrossingsGenerator.FlagNoRoadGraph);
        }

        /// <summary>
        /// ⭐⭐ A node with NO road graph says so, rather than answering "no crossings" — the two are different and a cordon must not confuse
        /// them: the first is ignorance, the second is open ground. ONE answer at the anchor carrying <c>FlagNoRoadGraph</c>.
        /// 📌 ir-police-cordon showed the cost of confusing them: the cordon ringed the whole circle and posted not one road.
        /// 🔴 Red-proof (compiles): return 0 there and the flag is gone, so a reader cannot tell the two apart.
        /// </summary>
        [Fact]
        public void CE13319_WithNoRoadGraph_AnswersNothing()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            var self = w.CreateEntity();
            w.AddComponent(self, new SimTransform { Position = new Vector3(200f, 120f, 0f), Rotation = Quaternion.Identity });
            var sensor = Ask(self, new Vector3(200f, 200f, 0f), 50f);
            Span<EqsResult> found = stackalloc EqsResult[32];

            int n = new RoadCrossingsGenerator().Generate(self, ref sensor, w, found);
            Assert.Equal(1, n);
            Assert.Equal(RoadCrossingsGenerator.FlagNoRoadGraph, found[0].Flags & RoadCrossingsGenerator.FlagNoRoadGraph);
            Assert.Equal(RoadCrossingsGenerator.FlagNoRoadGraph, found[0].FlagsMeaningful & RoadCrossingsGenerator.FlagNoRoadGraph);
        }

        /// <summary>⭐⭐ The template is DISCOVERED by the production registry — the path a live node takes. ⛔ An undiscovered template makes
        /// the solver answer with its empty stub, which looks exactly like "no roads cross the ring".</summary>
        [Fact]
        public void CE13319_TheTemplate_IsDiscoveredByTheProductionRegistry()
        {
            var registry = EqsTemplateRegistry.Discover(new[] { typeof(RoadCrossingsGenerator).Assembly });
            Assert.True(registry.TryGetTemplate(FindRoadCrossings.BlueprintId, out var template), "FindRoadCrossings is registered");
            Assert.IsType<RoadCrossingsGenerator>(template.Generator);
        }

        /// <summary>⭐ The template is registered under the canonical id of its asset — the id a blueprint's <c>SpawnEqsSensor</c> bakes in (§17.4).</summary>
        [Fact]
        public void CE13319_TheTemplateId_IsTheCanonicalIdOfItsAsset()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindRoadCrossings.AssetId)), FindRoadCrossings.BlueprintId);
            var template = FindRoadCrossings.Build(new EqsTemplateBuilder());
            var generator = Assert.IsType<RoadCrossingsGenerator>(template.Generator);
            Assert.Equal(1, generator.AnchorSlot);   // the SCENE, not the self
        }
    }
}
