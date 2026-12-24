using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Fdp.Core;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13133</c> (AF-1, AF-16; 📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16a) — the RUNWAY as a terrain feature: compiled into the scenario's overlay and merged on load, it is a strip and two
    /// pads on one plane (≤ 1.5 % along, level across), paved, and one row of the world's runway table. The ground is a bumpy 3 % slope over 800 × 400 m.
    /// </summary>
    public sealed class TerrainRunwayTests : IDisposable
    {
        private readonly OverlayFixture _f = new();
        public void Dispose() => _f.Dispose();

        /// <summary>
        /// ⭐⭐ <c>CE-14008</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R5, §18.2) — A RUNWAY THAT BELONGS TO A MOVING BUILDING:
        /// its thresholds are its FRAME's local ones and <see cref="TerrainRunway.Repose"/> puts them in the world. ⭐ Only the pose-dependent
        /// members move — <c>A</c>, <c>B</c>, <c>Along</c>, <c>PadSide</c>; <c>Length</c>, <c>PadRun</c>, <c>SpotsPerPad</c> and <c>Width</c> are
        /// invariant under a rigid frame — so every DERIVED member is correct again with no further work, which is what lets every consumer keep
        /// taking a plain <c>TerrainRunway</c> (SA-R5).
        /// 🔴 Red-proof: drop the <c>Along</c>/<c>PadSide</c> recompute from <c>Repose</c> ⇒ the turned ship's spots and headings stay on the old
        /// bearing ⇒ red.
        /// </summary>
        [Fact]
        public void CE14008_AFramedRunway_FollowsItsShip_AndItsInvariantsDoNot()
        {
            var ship = new Entity(7, 1);
            // a 300 m deck runway down the ship's own +X, 20 m above her origin
            var r = new TerrainRunway("deck", ship, new Vector3(-150f, 0f, 19.54f), new Vector3(150f, 0f, 19.54f), 30f);
            float length = r.Length; int spots = r.SpotsPerPad; float padRun = r.PadRun, width = r.Width;
            Assert.Equal(300f, length, 2);

            // ── she lies at the origin, heading +X ───────────────────────────────────────────────────────────
            r.Repose(Pose(new Vector3(1000f, 500f, 0f), 0f));
            Near(new Vector3(850f, 500f, 19.54f), r.A);
            Near(new Vector3(1150f, 500f, 19.54f), r.B);
            Near(new Vector2(1f, 0f), r.Along);
            Near(new Vector2(0f, -1f), r.PadSide);          // the pads lie RIGHT of A→B
            var spotHeadingX = r.Heading(0);

            // ── she sails 400 m east and turns 90° to port ───────────────────────────────────────────────────
            r.Repose(Pose(new Vector3(1400f, 500f, 0f), MathF.PI / 2f));
            Near(new Vector3(1400f, 350f, 19.54f), r.A);     // her +X now points +Y
            Near(new Vector3(1400f, 650f, 19.54f), r.B);
            Near(new Vector2(0f, 1f), r.Along);
            Near(new Vector2(1f, 0f), r.PadSide);
            Assert.NotEqual(spotHeadingX, r.Heading(0));                 // and a plane rolls on her new bearing

            // ⭐ the invariants did NOT move — that is why nothing downstream has to change
            Assert.Equal(length, r.Length, 3);
            Assert.Equal(spots, r.SpotsPerPad);
            Assert.Equal(padRun, r.PadRun, 3);
            Assert.Equal(width, r.Width, 3);

            // ⭐ and every DERIVED member followed her: a point 10 m along and 20 m toward the pads is where she now is
            var at = r.At(10f, 20f);
            Near(new Vector3(1420f, 360f, 19.54f), at);
            Assert.True(r.OnStrip(new Vector2(1400f, 500f)));            // her centreline
            Assert.False(r.OnStrip(new Vector2(1000f, 500f)));           // where she USED to be

            // ⛔ a runway of the TERRAIN is never reposed
            var fixedOne = new TerrainRunway("field", new Vector3(0, 0, 0), new Vector3(300f, 0f, 0f), 30f);
            Assert.True(fixedOne.Frame.IsNull);
            fixedOne.Repose(Pose(new Vector3(9999f, 9999f, 0f), 1f));
            Near(new Vector3(0, 0, 0), fixedOne.A);
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14021</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §18.6) — A FRAMED RUNWAY OFFERS NO PAD AND NO SPOT, so
        /// <c>FindParkingSpots</c> answers nothing for it BY CONSTRUCTION. 📐 Why: the pads are land-airfield sized (<c>PadDepth</c> 65 m from the
        /// strip's edge, a spot <c>SpotOffset</c> 45 m out) and lie RIGHT of A→B, while the carrier's deck is 330 × 85 m — half-width 42.3 m —
        /// with her ISLAND on that same side. An inherited pad would hang 23 m over the water and every spot would sit IN THE SEA.
        /// ⭐ Deck parking is CE-14013's (deck spotting): a different problem with different numbers, not these pads with a smaller offset.
        /// ⛔ A runway of the TERRAIN keeps its pads exactly as before — the point of the rail is that this changes nothing ashore.
        /// 🔴 Red-proof: the two zeroing lines removed ⇒ the framed runway reports pads and spots ⇒ red.
        /// </summary>
        [Fact]
        public void CE14021_AFramedRunway_OffersNoPadOrSpot_AndTheFieldKeepsIts()
        {
            var ship = new Entity(9, 1);
            var deck = new TerrainRunway("deck", ship, new Vector3(-160f, 0f, 19.54f), new Vector3(150f, 0f, 19.54f), 30f);
            Assert.Equal(0f, deck.PadRun, 3);
            Assert.Equal(0, deck.SpotsPerPad);
            Assert.Equal(310f, deck.Length, 2);                      // the STRIP is untouched — only the pads go
            deck.Repose(Pose(new Vector3(1000f, 500f, 0f), 0f));
            Assert.False(deck.OnPad(new Vector2(1000f, 480f)));      // nothing is "on a pad" of hers
            Assert.Equal(-1, deck.PadOf(new Vector2(1000f, 480f)));
            Assert.True(deck.OnStrip(new Vector2(1000f, 500f)));     // ⭐ and the strip still works

            // ⛔ ashore, nothing changed
            var field = new TerrainRunway("field", new Vector3(0, 0, 0), new Vector3(1800f, 0f, 0f), 45f);
            Assert.Equal(TerrainRunway.PadLength, field.PadRun, 3);
            Assert.True(field.SpotsPerPad > 0);
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-14012</c> / R-14001 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §9) — THE LENGTH RULE. A carrier's deck is 310 m,
        /// and a jet needs far more; her CATAPULT and ARRESTOR WIRE are declared as the run she MAKES AVAILABLE (1 800 m), so the ONE acceptance
        /// rule accepts the types she can really operate and refuses the rest — with no wire and no catapult simulated, and no second set of
        /// numbers for decks. ⭐ The aircraft type is untouched: the same jet needs 1 800 m ashore and launches from 310 m afloat, because the
        /// RUNWAY said so. 🔒 User, <c>2026-12-23</c>: <i>"could be a simplification, does not need to be high fidelity"</i>.
        /// 🔴 Red-proof: the rules put back to <c>r.Length</c> ⇒ the deck refuses the jet ⇒ red.
        /// </summary>
        [Fact]
        public void CE14012_ACarriersDeck_AcceptsAJetItsLengthWouldRefuse_AndStillRefusesATransport()
        {
            var deck = new TerrainRunway("deck", new Entity(5, 1), new Vector3(-160f, 0f, 19.54f), new Vector3(150f, 0f, 19.54f), 30f,
                                         takeOffRun: 1800f, landingRun: 1800f);
            Assert.Equal(310f, deck.Length, 1);                       // her STEEL is 310 m …
            Assert.Equal(1800f, deck.TakeOffRunAvailable, 1);         // … and her catapult is worth 1800

            var jet = Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto { TakeOffRunM = 1500f, LandingRunM = 1200f });
            Assert.True(Fdp.Toolkit.Motion.Airfields.LongEnoughToTakeOff(deck, in jet), "her catapult must accept a jet her steel could not");
            Assert.True(Fdp.Toolkit.Motion.Airfields.LongEnoughToLand(deck, in jet));

            // ⛔ and she still refuses what she genuinely cannot operate — that refusal is where the realism lives
            var transport = Fdp.Toolkit.Motion.FlightParams.From(new Fdp.Toolkit.Tkb.Domain.FlightParamsDto { TakeOffRunM = 2400f, LandingRunM = 2000f });
            Assert.False(Fdp.Toolkit.Motion.Airfields.LongEnoughToTakeOff(deck, in transport));

            // ⛔ ashore nothing changed: the run available IS the strip
            var field = new TerrainRunway("field", new Vector3(0, 0, 0), new Vector3(1800f, 0f, 0f), 45f);
            Assert.Equal(field.Length, field.TakeOffRunAvailable, 1);
            Assert.True(Fdp.Toolkit.Motion.Airfields.LongEnoughToTakeOff(field, in jet));
            Assert.False(Fdp.Toolkit.Motion.Airfields.LongEnoughToTakeOff(field, in transport));
        }

        private static void Near(Vector3 want, Vector3 got, float tol = 0.01f)
            => Assert.True(Vector3.Distance(want, got) <= tol, $"want {want}, got {got}");
        private static void Near(Vector2 want, Vector2 got, float tol = 0.001f)
            => Assert.True(Vector2.Distance(want, got) <= tol, $"want {want}, got {got}");

        /// <summary>A frame pose at <paramref name="at"/>, turned <paramref name="yaw"/> rad about Z.</summary>
        private static FramePose Pose(Vector3 at, float yaw)
        {
            var rot = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
            return new FramePose { Position = at, Rotation = rot, Inverse = Quaternion.Conjugate(rot) };
        }

        private const string G = "c1000000-0000-4000-8000-0000000000a1";

        public TerrainRunwayTests()
        {
            const int cols = 801, rows = 401;
            var sb = new StringBuilder($"ncols {cols}\nnrows {rows}\nxllcenter 0\nyllcenter 0\ncellsize 1\nNODATA_value -9999\n");
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++) sb.Append((50f + 0.03f * c + 0.8f * MathF.Sin(c / 17f) * MathF.Cos(r / 23f)).ToString("0.###", CultureInfo.InvariantCulture)).Append(c < cols - 1 ? ' ' : '\n');
            File.WriteAllText(Path.Combine(_f.TerrainFolder, "w.height.asc"), sb.ToString());
            File.WriteAllText(Path.Combine(_f.TerrainFolder, "w.geojson"), """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,800,400],"groundZ":0,"heightGrid":"w.height.asc"},"features":[]}""");
        }

        /// <summary>600 m from (100, 240) to (690, 300), drawn from its EAST end so the canonical order has something to do.</summary>
        private static JsonObject Drawn(float width = 45f) => OverlayFixture.Feature(TerrainFeature.Runway, 690, 300, "", 0, width, 0, (0, 0), (-590, -60));

        private TerrainWorld Merged(JsonObject feature)
        {
            _f.Compile(_f.Scenario((G, feature)));
            return TerrainWorldMerge.Merge(_f.BaseWorld(), TerrainFolderWorld.ReadOverlay(_f.Overlay, "base-t", null).World);
        }

        /// <summary>
        /// The strip and both pads are one plane: the ground at every post well inside them is the table's <see cref="TerrainRunway.HeightAt"/>, within 1.5 % along and level across, though the natural ground climbs 3 % and rolls
        /// ± 0.8 m. 🔴 Red-proof: drop the <c>Grade</c> arm of <c>GroundShapes.Target</c> (the shape then lowers by 0) ⇒ the rolls stay ⇒ red.
        /// </summary>
        [Fact]
        public void TheStripAndItsPads_AreOneGradedPlane()
        {
            var w = Merged(Drawn());
            var r = Assert.Single(w.Runways);
            Assert.InRange(MathF.Abs(r.B.Z - r.A.Z) / r.Length, 0.0149f, TerrainRunway.MaxGradient + 1e-4f);   // the ground is steeper: held at the limit
            int n = 0; float worst = 0f;
            for (float along = 2f; along <= r.Length - 2f; along += 7f)
                for (float across = -r.HalfWidth + 2f; across <= r.HalfWidth + TerrainRunway.PadDepth - 2f; across += 5f)
                {
                    var p = r.At(along, across); var q = new Vector2(p.X, p.Y);
                    if (!r.OnPaved(q, -2f)) continue;
                    worst = MathF.Max(worst, MathF.Abs(w.GroundHeightAt(q.X, q.Y) - r.HeightAt(q))); n++;
                }
            Assert.True(n > 800, $"{n} posts");
            Assert.True(worst < 0.02f, $"the ground is {worst:0.000} m off the runway's plane");
            Assert.InRange(MathF.Abs(w.GroundHeightAt(20f, 60f) - _f.BaseWorld().GroundHeightAt(20f, 60f)), 0f, 1e-4f);   // far from it: untouched
        }

        /// <summary>The table names the runway by its thresholds in canonical order (smaller X first) whichever end was drawn first, to the millimetre, and matches them in either order within 5 m.
        /// 🔴 Red-proof: drop the swap in <c>Fit</c> ⇒ A is (690, 300) ⇒ red.</summary>
        [Fact]
        public void TheTable_HoldsTheThresholdsInCanonicalOrder()
        {
            var r = Assert.Single(Merged(Drawn()).Runways);
            Assert.Equal((100f, 240f, 690f, 300f, 45f, G), (r.A.X, r.A.Y, r.B.X, r.B.Y, r.Width, r.Label));
            Assert.True(r.Matches(new(690, 303), new(97, 240)));
            Assert.False(r.Matches(new(690, 306), new(100, 240)));
        }

        /// <summary>It is paved: the strip and the pads are <c>Paved</c> surfaces, drive as a road, draw as pavement and radiate as asphalt; the grass beside them is not. 🔴 Red-proof: no <c>paved</c> stamp in <c>SurfaceClassGrid</c> ⇒ red.</summary>
        [Fact]
        public void TheStrip_IsPaved()
        {
            var w = Merged(Drawn()); var r = w.Runways[0];
            Assert.Equal(3, w.Surfaces.Count(s => s.Type == TerrainSurfaceType.Paved));
            var grid = SurfaceClassGrid.Build(w, default)!;
            var mid = r.At(300f, 0f); var spot = r.Spot(1, 2); var grass = r.At(300f, 80f);
            Assert.Equal(GroundClass.Road, grid.ClassAt(mid.X, mid.Y));
            Assert.Equal(GroundClass.Road, grid.ClassAt(spot.X, spot.Y));
            Assert.NotEqual(GroundClass.Road, grid.ClassAt(grass.X, grass.Y));
            Assert.Equal(TerrainSurfaceType.Paved, w.SurfaceTypeAt(mid.X, mid.Y));
            Assert.Equal("asphalt", w.Materials.SurfaceThermalClass("paved"));
        }

        /// <summary>Spots stand on their own end's pad, clear of the strip, 25 m apart, both ends the same number; the strip's middle has no pad. 🔴 Red-proof: mirror the pad side of one end ⇒ red.</summary>
        [Fact]
        public void TheSpots_StandOnTheirPads()
        {
            var r = Merged(Drawn()).Runways[0];
            Assert.Equal(6, r.SpotsPerPad);
            for (int end = 0; end < 2; end++)
                for (int k = 0; k < r.SpotsPerPad; k++)
                {
                    var s = r.Spot(end, k); var p = new Vector2(s.X, s.Y);
                    Assert.Equal(end, r.PadOf(p, -12f));
                    Assert.False(r.OnStrip(p, 40f));
                    if (k > 0) Assert.Equal(25f, Vector3.Distance(s, r.Spot(end, k - 1)), 1);
                }
            var m = r.At(r.Length / 2f, r.HalfWidth + 40f);
            Assert.False(r.OnPaved(new(m.X, m.Y)));
        }

        /// <summary>The table survives every derived world (a removed building, a collapse / obstacle derivation) and a second runway joins it. 🔴 Red-proof: drop <c>Runways</c> from <c>TerrainWorldMerge.Without</c> ⇒ red.</summary>
        [Fact]
        public void TheTable_SurvivesDerivedWorlds()
        {
            var w = Merged(Drawn());
            Assert.Single(TerrainWorldMerge.Without(w, new[] { "nobody" }).Runways);
            var fence = new TerrainPrism { Kind = TerrainPrismKind.Wall, Footprint = new Vector2[] { new(10, 10), new(20, 10), new(20, 20), new(10, 20) }, BaseZ = 50, TopZ = 53, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new(10, 10), Max = new(20, 20), Label = "o" };
            Assert.Single(TerrainObstacles.With(w, new[] { fence }).Runways);
        }

        /// <summary>A strip too short, too narrow or with one point is refused at the compile, naming the feature — never a runway nothing can use. 🔴 Red-proof: drop the length check ⇒ red.</summary>
        [Fact]
        public void ABadRunway_IsRefused_NamingTheFeature()
        {
            foreach (var bad in new[] { Drawn(4f), OverlayFixture.Feature(TerrainFeature.Runway, 100, 100, "", 0, 45, 0, (0, 0), (200, 0)), OverlayFixture.Feature(TerrainFeature.Runway, 100, 100, "", 0, 45, 0, (0, 0)) })
                Assert.Contains(G, Assert.Throws<ArgumentException>(() => _f.Compile(_f.Scenario((G, bad)))).Message);
        }

        /// <summary>The queries a taxiing plane asks every frame allocate nothing (R-2084).</summary>
        [Fact]
        public void TheQueries_AllocateNothing()
        {
            var r = new TerrainRunway("r", new Vector3(0, 0, 10), new Vector3(1000, 100, 12), 45f);
            float sum = 0f; bool any = false;
            for (int i = 0; i < 3; i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int k = 0; k < 100; k++) { var p = new Vector2(k * 10f, k); any |= r.OnPaved(p, 2f) | r.Matches(p, p); sum += r.HeightAt(p) + r.Spot(k & 1, k % 6).Z; }
                long used = GC.GetAllocatedBytesForCurrentThread() - before;
                if (i > 0) Assert.Equal(0, used);
            }
            Assert.True(any && sum > 0f);
        }
    }
}
