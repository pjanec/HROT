using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3606</c> (underground stage C2; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.1, §7.2a,
    /// PLAN_Buried_And_Moving_Buildings.md C2) — the readers take frames: a moving building's floors, walls and openings answer through the
    /// one <see cref="DoorStates"/> every caller already passes. The frame is <c>assets/buildings/frame-platform</c>: a 10 × 6 m deck, a
    /// full-height south wall with a 2 m gap at x 4…6, a 1 m railing on the north.
    /// </summary>
    public class FrameReaderTests
    {
        private static TerrainAssets Assets() => TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));

        /// <summary>A flat 0 m world with no building (its template folder is bt-range's, so the shared templates resolve).</summary>
        private static TerrainWorld Flat()
            => TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "c2", Assets());

        private static EntityRepository World(TerrainWorld terrain, bool withFrame, Vector3 at, Quaternion rotation)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<DoorState>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(terrain);
            if (withFrame)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new FramedBuilding { Template = new FixedString32("frame-platform") });
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = rotation });
            }
            return repo;
        }

        private static Quaternion Yaw(float deg) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, deg * MathF.PI / 180f);
        private static Quaternion Roll(float deg) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, deg * MathF.PI / 180f);

        /// <summary>The deck's top in the frame (the slab the expander lays), measured on a level frame.</summary>
        private static float DeckTop(TerrainWorld t)
        {
            using var repo = World(t, true, new Vector3(0f, 0f, 6f), Quaternion.Identity);
            return t.SurfaceZ(5f, 3f, 6.3f, DoorStates.Of(repo, t)) - 6f;
        }

        /// <summary>
        /// ⭐ C2 ① (design §7.2a) — a floor on a frame ROLLED 10° (and turned 30°) gives the TILTED deck's height under any (x, y): the plane through the
        /// posed deck, to 1 cm, at three points across it. 🔴 Red-proof: the local floor height returned as it is (+ the frame's z, no projection along
        /// the tilted vertical) ⇒ red by up to ~0.5 m at the deck's sides.
        /// </summary>
        [Fact]
        public void CE3606_AFloorOnARolledFrame_GivesTheTiltedDecksHeight()
        {
            var t = Flat();
            float h = DeckTop(t);
            Assert.InRange(h, -0.01f, 0.31f);   // the slab's top is at the frame's floor (the template's z 0), within a slab's thickness
            var at = new Vector3(120f, -40f, 8f); var q = Quaternion.Concatenate(Roll(10f), Yaw(30f));   // rolled, then turned
            using var repo = World(t, true, at, q);
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = at, Rotation = q, Inverse = Quaternion.Conjugate(q) };
            var p0 = pose.ToWorld(new Vector3(0f, 0f, h));
            var n = Vector3.Transform(Vector3.UnitZ, q);
            foreach (var (lx, ly) in new[] { (2f, 1.5f), (5f, 3f), (8.5f, 5.2f) })
            {
                var w = pose.ToWorld(new Vector3(lx, ly, h));
                float want = p0.Z - (n.X * (w.X - p0.X) + n.Y * (w.Y - p0.Y)) / n.Z;
                float got = t.SurfaceZ(w.X, w.Y, w.Z + 0.3f, doors);
                Assert.True(MathF.Abs(got - want) < 0.01f, $"local ({lx}, {ly}): the deck at {want:0.000}, the floor answered {got:0.000}");
            }
            Assert.Equal(0f, t.SurfaceZ(at.X - 30f, at.Y, 0.3f, doors), 3);   // off the frame: the ground
        }

        /// <summary>
        /// ⭐ C2 ② — the frame's walls block sight and fire; its opening does not. Moved and turned, the south wall stops a line at local x 2 and the
        /// gap (x 4…6) lets one through at x 5, for sight and for a round (a steel-plate crossing on the wall's line only). The same lines with no
        /// frame in the view: nothing blocks. 🔴 Red-proof: <c>FramesBlock</c> not asked ⇒ the wall line passes.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f, 0.5f, 0f)]
        [InlineData(210f, -75f, 3f, 117f)]
        public void CE3606_TheFramesWallsBlockSightAndFire_ItsOpeningDoesNot(float x, float y, float z, float yaw)
        {
            var t = Flat();
            var at = new Vector3(x, y, z); var q = Yaw(yaw);
            using var repo = World(t, true, at, q);
            using var none = World(t, false, at, q);
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = at, Rotation = q, Inverse = Quaternion.Conjugate(q) };
            Vector3 L(float lx, float ly) => pose.ToWorld(new Vector3(lx, ly, 1.3f));

            var wallFrom = L(2f, -5f); var wallTo = L(2f, 3f);
            var gapFrom = L(5f, -5f); var gapTo = L(5f, 3f);
            Assert.True(t.SegmentBlocked(wallFrom, wallTo, doors), "the wall");
            Assert.False(t.SegmentBlocked(gapFrom, gapTo, doors), "the gap");
            var noFrame = DoorStates.Of(none, t);
            Assert.False(t.SegmentBlocked(wallFrom, wallTo, noFrame), "no frame in the view");

            var hits = new List<TerrainWorld.FireCrossing>();
            t.QueryFire(wallFrom, wallTo, hits, doors);
            Assert.True(hits.Exists(c => c.Material == "steel-plate"), "fire crossings: " + string.Join("; ", hits.ConvertAll(c => $"{c.Kind}/{c.Material}@{c.T:0.00}")));
            var wall = hits.Find(c => c.Material == "steel-plate");
            Assert.InRange(wall.T, 0.55f, 0.70f);                                         // the wall at local y 0: 5/8 of the way
            Assert.True(Vector3.Dot(wall.EntryNormal, wallTo - wallFrom) < 0f, "the entry normal faces the shooter, in WORLD axes");
            t.QueryFire(gapFrom, gapTo, hits, doors);
            Assert.DoesNotContain(hits, c => c.Material == "steel-plate");

            // ⭐ CE-3745 (Vehicles_With_Decks H-10) — the same with a thin SMOKE cloud on both lines: the wall still blocks (QuerySight had no frames), the gap does not
            repo.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
            repo.RegisterComponent<GlobalTime>();
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 });
            var smoke = repo.CreateEntity();
            repo.AddComponent(smoke, new SimTransform { Position = L(3.5f, -4f) - new Vector3(0f, 0f, 1.3f), Rotation = Quaternion.Identity });
            repo.AddComponent(smoke, new Fdp.Toolkit.Combat.AreaEffectCloud { Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 3f, Height = 3f, SightTransmittance = 0.8f, Seconds = 60f });
            var clouds = Fdp.Toolkit.Combat.AreaEffectClouds.Of(repo);
            Assert.NotNull(clouds);
            var smoky = new TerrainWorldQuery(t, doors, clouds);
            Assert.True(smoky.SightBlocked(wallFrom, wallTo), "the wall, in smoke");
            Assert.False(smoky.SightBlocked(gapFrom, gapTo), "the gap, in thin smoke");
            Assert.False(new TerrainWorldQuery(t, noFrame, clouds).SightBlocked(wallFrom, wallTo), "no frame, thin smoke");
        }

        /// <summary>
        /// ⭐ C2 ③ — a vehicle's hull finds a frame's deck (a truck on a ferry): the hull surface over the deck is the deck, 6 m up; under the deck,
        /// at the ground, it is the ground (the deck is far above its step). 🔴 Red-proof: the frames skipped for a hull (<c>hull</c> ⇒ no frames) ⇒ red.
        /// </summary>
        [Fact]
        public void CE3606_AVehiclesHull_FindsAFramesDeck()
        {
            var t = Flat();
            float h = DeckTop(t);
            using var repo = World(t, true, new Vector3(40f, 40f, 6f), Yaw(20f));
            var doors = DoorStates.Of(repo, t);
            var pose = new FramePose { Position = new Vector3(40f, 40f, 6f), Rotation = Yaw(20f), Inverse = Quaternion.Conjugate(Yaw(20f)) };
            var over = pose.ToWorld(new Vector3(6f, 3f, h));
            Assert.Equal(6f + h, t.HullSurfaceZ(over.X, over.Y, 6f + h + 0.2f, doors), 3);
            Assert.Equal(0f, t.HullSurfaceZ(over.X, over.Y, 0.2f, doors), 3);
        }

        /// <summary>
        /// ⭐ C2 ④ — a world with no frame answers as before: its <see cref="DoorStates"/> carries no frames, and the floor, sight and fire answers equal
        /// those with no door table at all, over a static house (bt-range's two-storey template, every reader's loop runs). And with a frame in the view,
        /// the queries allocate nothing once warm (R-2084).
        /// </summary>
        [Fact]
        public void CE3606_AWorldWithNoFrame_AnswersAsBefore_AndAFrameCostsNoAllocation()
        {
            var house = TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"house-2f","label":"H","rotation":0},"geometry":{"type":"Point","coordinates":[30,30]}}]}
                """, "c2h", Assets());
            using var none = World(house, false, default, Quaternion.Identity);
            var plain = DoorStates.Of(none, house);
            Assert.Null(plain.Frames);
            var hitsA = new List<TerrainWorld.FireCrossing>(); var hitsB = new List<TerrainWorld.FireCrossing>();
            for (int i = 0; i < 40; i++)
            {
                float x = 25f + i * 0.4f, y = 28f + (i % 7) * 0.9f;
                foreach (float hint in new[] { 0.2f, 3.2f, 6.3f })
                {
                    Assert.Equal(house.SurfaceZ(x, y, hint), house.SurfaceZ(x, y, hint, plain));
                    Assert.Equal(house.HullSurfaceZ(x, y, hint), house.HullSurfaceZ(x, y, hint, plain));
                }
                var a = new Vector3(x, 20f, 1.5f); var b = new Vector3(x + 3f, 45f, 1.6f);
                Assert.Equal(house.SegmentBlocked(a, b), house.SegmentBlocked(a, b, plain));
                house.QueryFire(a, b, hitsA); house.QueryFire(a, b, hitsB, plain);
                Assert.Equal(hitsA.Count, hitsB.Count);
            }

            using var framed = World(house, true, new Vector3(-60f, 10f, 2f), Quaternion.Concatenate(Roll(5f), Yaw(40f)));
            var hits = new List<TerrainWorld.FireCrossing>(16);
            float sum = 0f;
            void Run()
            {
                var doors = DoorStates.Of(framed, house);
                for (int i = 0; i < 10; i++)
                {
                    sum += house.SurfaceZ(-60f + i * 0.5f, 12f, 2.4f, doors) + house.HullSurfaceZ(-58f, 12f + i * 0.3f, 2.4f, doors);
                    var a = new Vector3(-70f + i, 0f, 3f); var b = new Vector3(-50f, 25f - i, 3.2f);
                    if (house.SegmentBlocked(a, b, doors)) sum += 1f;
                    house.QueryFire(a, b, hits, doors);
                }
            }
            Run(); Run();
            Assert.NotNull(DoorStates.Of(framed, house).Frames);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 20; k++) Run();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sum > 0f);
        }
    }
}
