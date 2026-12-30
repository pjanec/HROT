using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13043</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §9.1 TF-1′, §11.2 R-2 / R-3 / R-8) — trench corners as EQS answers, over
    /// <c>front-trench-assault</c>'s zig-zag trench (590,100) → (605,110) → (620,100) → (635,110) → (650,100) on 2 m ground, plus a BRANCH teed off its second leg at
    /// (612.5, 105) running south to (612.5, 85), and a BUNKER beside its east end, its door toward the trench.
    /// </summary>
    public class TrenchSectionsTests
    {
        private static readonly Vector2[] Line = { new(590, 100), new(605, 110), new(620, 100), new(635, 110), new(650, 100) };
        private static readonly Vector2 Tee = new(612.5f, 105f), BranchEnd = new(612.5f, 85f);

        internal static TerrainWorld World(bool bunker = false)   // ⭐ CE-13358 — shared with TrenchAlertTests (one trench fixture)
        {
            int n = 161; var h = new float[n * n]; Array.Fill(h, 2.0f);
            var flat = new TerrainWorld { Name = "b", BoundsMin = new Vector2(540f, 40f), BoundsMax = new Vector2(700f, 200f), Height = new TerrainHeightGrid(new Vector2(540f, 40f), 1f, n, n, h) };
            var assets = TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "solid-yard"));
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "t", "ditch", 0f, 0f, 1, Line[0], Line, flat, assets, Array.Empty<string?>()).ToList();
            parts.AddRange(FeatureExpander.OfKind(TerrainFeature.Ground, "br", "ditch", 0f, 0f, 2, Tee, new[] { Tee, BranchEnd }, flat, assets, Array.Empty<string?>()));
            if (bunker) parts.AddRange(FeatureExpander.OfKind(TerrainFeature.Ground, "bk", DitchPresets.Bunker, 180f, 0f, 3, new Vector2(650f, 105f), new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>()));
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
        }

        private static (EntityRepository Repo, Entity Self) Asker(TerrainWorld world, Vector2 at, Vector2 facing)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(world);
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = new Vector3(at, 0.5f), Rotation = SimMath.FromYaw(MathF.Atan2(facing.Y, facing.X)) });
            return (repo, self);
        }

        private static EqsResult[] Ask(TerrainWorld world, TrenchQuestion q, Vector2 at, Vector2 facing, float reach, Vector2? point1 = null)
        {
            var (repo, self) = Asker(world, at, facing);
            var sensor = new EqsSensor { SearchRadius = reach, ContextSlot0 = self };
            if (point1 is { } p) { sensor.ContextPoint1 = new Vector3(p, 0f); sensor.ContextPointMask |= EqsSensor.Point1Bit; }
            var c = new EqsResult[64];
            int n = new TrenchPointsGenerator { Question = q }.Generate(Entity.Null, ref sensor, repo, c);
            repo.Dispose();
            return c.Take(n).OrderByDescending(r => r.Score).ToArray();
        }

        private static CoverKind KindOf(EqsResult r) => r.Kind == 0 ? CoverKind.Cover : (CoverKind)(r.Kind - 1);
        private static bool At(EqsResult r, Vector2 p) => Vector2.Distance(new Vector2(r.PositionX, r.PositionY), p) < 0.3f;

        /// <summary>The network: 3 ends (both ends of the zig-zag and the branch's), 3 corners (its bends), 1 junction (the tee) — each on the boards (2 m ground − 1.5 m).</summary>
        [Fact]
        public void CE13043_TheNetwork_HasItsEnds_Corners_AndTheTee_OnTheBoards()
        {
            var net = TrenchSections.Of(World());
            Vector2 P(int v) => new(net.Nodes[v].X, net.Nodes[v].Y);
            int Count(CoverKind k) => Enumerable.Range(0, net.Nodes.Length).Count(v => net.Kinds[v] == k);
            Assert.Equal(3, Count(CoverKind.TrenchEnd));
            Assert.Equal(3, Count(CoverKind.TrenchCorner));
            Assert.Equal(1, Count(CoverKind.TrenchJunction));
            int tee = Enumerable.Range(0, net.Nodes.Length).Single(v => net.Kinds[v] == CoverKind.TrenchJunction);
            Assert.True(Vector2.Distance(P(tee), Tee) < 0.5f, $"the tee at {P(tee)}");
            Assert.Equal(3, net.Degree(tee));
            for (int v = 0; v < net.Nodes.Length; v++) Assert.InRange(net.Nodes[v].Z, 0.3f, 0.7f);

        }

        /// <summary>
        /// ⭐ TrenchAhead — a man on the first leg facing up it: the corner ahead first (nearest, R-3), then the tee's two other legs; NOTHING behind him (the west end); each leg's
        /// heading in the token (R-2), never back the way he came.
        /// </summary>
        [Fact]
        public void CE13043_TrenchAhead_GivesTheNextVertices_AlongTheTrench_NearestFirst_WithTheLegsHeading()
        {
            var world = World();
            var at = Vector2.Lerp(Line[0], Line[1], 0.33f);
            var r = Ask(world, TrenchQuestion.Ahead, at, Line[1] - Line[0], 30f);
            // ⭐ and with a reach long enough to walk on past the tee and come back round: never back through where he stands, to the end behind him
            Assert.DoesNotContain(Ask(world, TrenchQuestion.Ahead, at, Line[1] - Line[0], 200f), x => At(x, Line[0]));
            Assert.True(r.Length >= 3, $"{r.Length} answers");
            Assert.True(At(r[0], Line[1]) && KindOf(r[0]) == CoverKind.TrenchCorner, $"first: {r[0].PositionX},{r[0].PositionY} {KindOf(r[0])}");
            Assert.True(Vector2.Dot(TrenchSections.DecodeHeading(r[0].SignatureToken), Vector2.Normalize(Tee - Line[1])) > 0.99f, "the corner's leg heads on to the tee");
            var tee = r.Where(x => At(x, Tee)).ToArray();
            Assert.Equal(2, tee.Length);                                                                  // the tee's two legs ahead (not the one he came by)
            Assert.All(tee, x => Assert.Equal(CoverKind.TrenchJunction, KindOf(x)));
            Assert.True(tee.Any(x => Vector2.Dot(TrenchSections.DecodeHeading(x.SignatureToken), -Vector2.UnitY) > 0.99f),
                "the branch south: " + string.Join(" ", tee.Select(x => TrenchSections.DecodeHeading(x.SignatureToken))));   // the branch south
            Assert.DoesNotContain(r, x => At(x, Line[0]));                                                // nothing behind him
            float along = Vector2.Distance(at, Line[1]);
            Assert.Equal(30f - along, r[0].Score, 2);                                                     // Score = reach − the distance along
        }

        /// <summary>⭐ TrenchAhead from AT a corner (the golden's case): up the leg he faces only — never his own corner, never the leg behind it.</summary>
        [Fact]
        public void CE13043_TrenchAhead_FromACorner_GoesUpTheLegHeFaces_NeverBack()
        {
            var r = Ask(World(), TrenchQuestion.Ahead, Line[1], Tee - Line[1], 200f);
            Assert.NotEmpty(r);
            Assert.DoesNotContain(r, x => At(x, Line[1]));
            Assert.DoesNotContain(r, x => At(x, Line[0]));
            Assert.True(At(r[0], Tee), $"first: {r[0].PositionX},{r[0].PositionY}");
        }

        /// <summary>⭐ TrenchCornersNear — both ways: the west end behind him and the corner ahead.</summary>
        [Fact]
        public void CE13043_TrenchCornersNear_GivesTheVertices_BothWays()
        {
            var at = Vector2.Lerp(Line[0], Line[1], 0.33f);
            var r = Ask(World(), TrenchQuestion.Near, at, Line[1] - Line[0], 14f);
            Assert.Contains(r, x => At(x, Line[0]) && KindOf(x) == CoverKind.TrenchEnd);
            Assert.Contains(r, x => At(x, Line[1]) && KindOf(x) == CoverKind.TrenchCorner);
            Assert.DoesNotContain(r, x => At(x, Tee));                                                    // past the reach along the trench
        }

        /// <summary>⭐ TrenchDistance (R-8) — the distance ALONG the trench (over the corner and the tee), never the straight line; and no answer for a man out of the trench.</summary>
        [Fact]
        public void CE13043_TrenchDistance_IsAlongTheTrench_AndNoneOutOfIt()
        {
            var world = World();
            var at = Vector2.Lerp(Line[0], Line[1], 0.33f);
            var r = Ask(world, TrenchQuestion.Distance, at, Vector2.UnitX, 100f, BranchEnd);
            Assert.Single(r);
            float along = Vector2.Distance(at, Line[1]) + Vector2.Distance(Line[1], Tee) + Vector2.Distance(Tee, BranchEnd);
            Assert.Equal(along, 100f - r[0].Score, 1);
            Assert.True(along > Vector2.Distance(at, BranchEnd) + 5f, "else this proves nothing");
            Assert.Empty(Ask(world, TrenchQuestion.Near, new Vector2(620f, 140f), Vector2.UnitX, 50f));   // 40 m off the trench: not in it
        }

        /// <summary>⭐ TF-2′ — a bunker's door on the trench is an answer, its heading INTO the bunker (the file hands it to the room drill).</summary>
        [Fact]
        public void CE13043_ABunkersDoorOnTheTrench_IsAnAnswer_HeadingIntoIt()
        {
            var world = World(bunker: true);
            Assert.Contains(world.Buildings, b => b.Template == DitchPresets.BunkerTemplate);
            var r = Ask(world, TrenchQuestion.Near, Vector2.Lerp(Line[3], Line[4], 0.7f), Vector2.UnitX, 20f);
            var door = r.Where(x => KindOf(x) == CoverKind.BunkerDoor).ToArray();
            Assert.True(door.Length == 1, $"{door.Length} door answers; kinds: {string.Join(",", r.Select(KindOf))}");
            var bunker = world.Buildings.First(b => b.Template == DitchPresets.BunkerTemplate);
            var into = Vector2.Normalize(bunker.Position - new Vector2(door[0].PositionX, door[0].PositionY));
            Assert.True(Vector2.Dot(TrenchSections.DecodeHeading(door[0].SignatureToken), into) > 0.9f, "the door's heading points into the bunker");
        }

        /// <summary>⭐ R-2 — the trench templates run NO test (the token is the trench's alone, and no test re-scores the walk); and the heading round-trips through the token.</summary>
        [Fact]
        public void CE13043_TheTrenchTemplates_RunNoTest_AndTheHeadingRoundTrips()
        {
            foreach (var t in new[] { TrenchAhead.Build(null!), TrenchCornersNear.Build(null!), TrenchDistance.Build(null!) })
            {
                Assert.IsType<TrenchPointsGenerator>(t.Generator);
                Assert.True(t.ScoreCheap == null || t.ScoreCheap.Length == 0);
                Assert.True(t.ScoreExpensive == null || t.ScoreExpensive.Length == 0);
            }
            foreach (float deg in new[] { 0f, 37f, 90f, 181f, 359f })
            {
                var v = new Vector2(MathF.Cos(deg * MathF.PI / 180f), MathF.Sin(deg * MathF.PI / 180f));
                Assert.True(Vector2.Dot(TrenchSections.DecodeHeading(TrenchSections.EncodeHeading(v)), v) > 0.99999f, $"{deg}°");
            }
        }

        /// <summary>⭐ CLAUDE.md hot path — a warm ask allocates NOTHING (per-thread buffers; the network is built once per world).</summary>
        [Fact]
        public void CE13043_AWarmAsk_AllocatesNothing()
        {
            var (repo, self) = Asker(World(), Vector2.Lerp(Line[0], Line[1], 0.33f), Line[1] - Line[0]);
            var sensor = new EqsSensor { SearchRadius = 60f, ContextSlot0 = self };
            var gen = new TrenchPointsGenerator { Question = TrenchQuestion.Ahead };
            var c = new EqsResult[32];
            gen.Generate(Entity.Null, ref sensor, repo, c);   // warm: builds the network and the buffers
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) gen.Generate(Entity.Null, ref sensor, repo, c);
            long after = GC.GetAllocatedBytesForCurrentThread();
            repo.Dispose();
            Assert.Equal(0, after - before);
        }
    }
}
