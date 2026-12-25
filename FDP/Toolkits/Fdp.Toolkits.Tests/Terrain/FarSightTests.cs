using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-5100</c> (sparse terrain B9, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.2) — FAR SIGHT: from 825 m the earth bulges under a line
    /// (R_eff 8 500 km) and the sea is the horizon; shorter lines are traced exactly as before.
    /// </summary>
    public sealed class FarSightTests
    {
        private static TerrainWorld Flat() => new() { Name = "flat", BoundsMin = new Vector2(-30000f), BoundsMax = new Vector2(30000f) };

        private static bool Sees(TerrainWorld w, float eye, float target, float distance)
            => !w.SegmentBlocked(new Vector3(0f, 0f, eye), new Vector3(distance, 0f, target));

        /// <summary>Over flat ground two 1.7 m eyes lose each other past √(2R·1.7)·2 = 10.75 km; a 65 m eye sees a 1 m target to 37 km. A shot is stopped
        /// where the sight is. 🔴 Red-proof: the bulge off (K = 0) ⇒ everything seen.</summary>
        [Fact]
        public void CE5100_TheEarthBulgesUnderALongLine()
        {
            var w = Flat();
            Assert.True(Sees(w, 1.7f, 1.7f, 10000f));
            Assert.False(Sees(w, 1.7f, 1.7f, 11500f));
            Assert.True(Sees(w, 65f, 1f, 34000f));
            Assert.False(Sees(w, 65f, 1f, 40000f));
            var crossings = new List<TerrainWorld.FireCrossing>();
            w.QueryFire(new Vector3(0f, 0f, 1.7f), new Vector3(20000f, 0f, 1.7f), crossings);
            var ground = Assert.Single(crossings, c => c.Kind == TerrainWorld.GroundKind);
            // the straight line between the two eyes meets the earth where x(L − x) = 2R·1.7: 1.57 km out
            Assert.InRange(ground.T * 20000f, 1520f, 1650f);
        }

        /// <summary>A sea of 30 m depth with no polygon (the outer sea): the SEA's surface is the horizon, the seabed never would be. An antenna 5 m up loses a
        /// 1 m boat 18 km out and sees it at 8 km; a 65 m bluff sees it at 18 km. 🔴 Red-proof: the sea surface not asked ⇒ the 18 km boat seen.</summary>
        [Fact]
        public void CE5100_TheSeaIsTheHorizon()
        {
            const int posts = 61;
            var z = new float[posts * posts];
            Array.Fill(z, -30f);
            var w = new TerrainWorld { Name = "open-sea", BoundsMin = new Vector2(-1f), BoundsMax = new Vector2(1f) };   // a tiny fine rectangle: the ground is the outer's
            var outer = new OuterGround(new TerrainHeightGrid(new Vector2(-30000f), 1000f, posts, posts, z));
            outer.AttachSea(0f);
            w.AttachOuter(outer);
            Assert.True(Sees(w, 5f, 1f, 8000f));
            Assert.False(Sees(w, 5f, 1f, 18000f));
            Assert.True(Sees(w, 65f, 1f, 18000f));
            Assert.False(Sees(w, 5f, 1f, 45000f), "past the outer the sea plane goes on");
        }

        private static (TerrainWorld World, TerrainHeightGrid Grid) Hills()
        {
            const int posts = 301;
            var z = new float[posts * posts];
            for (int r = 0; r < posts; r++)
                for (int c = 0; c < posts; c++)
                    z[r * posts + c] = 12f * MathF.Sin(c * 0.11f) * MathF.Cos(r * 0.07f) + (c is > 200 and < 206 ? 40f : 0f);
            var grid = new TerrainHeightGrid(Vector2.Zero, 20f, posts, posts, z);
            return (new TerrainWorld { Name = "hills", BoundsMin = Vector2.Zero, BoundsMax = grid.Max, Height = grid }, grid);
        }

        /// <summary>A line under 825 m answers as the flat trace does, to the bit. 🔴 Red-proof: the cutoff off ⇒ a short line's crossing moves.</summary>
        [Fact]
        public void CE5100_AShortLine_IsTracedExactlyAsBefore()
        {
            var (w, grid) = Hills();
            var random = new Random(5100);
            int crossed = 0;
            for (int i = 0; i < 20000; i++)
            {
                var a = new Vector3(random.NextSingle() * 6000f, random.NextSingle() * 6000f, 0f);
                float angle = random.NextSingle() * MathF.Tau, len = 1f + random.NextSingle() * 823f;
                var b = new Vector3(a.X + MathF.Cos(angle) * len, a.Y + MathF.Sin(angle) * len, 0f);
                a.Z = grid.Sample(a.X, a.Y) + random.NextSingle() * 8f;
                b.Z = grid.Sample(b.X, b.Y) + random.NextSingle() * 8f;
                bool before = grid.Crosses(a, b, out float t0, out float c0);
                bool now = w.GroundCrosses(a, b, null, out float t1, out float c1);
                Assert.Equal(before, now);
                Assert.Equal(t0, t1);
                Assert.Equal(c0, c1);
                Assert.Equal(before, w.GroundCrosses(a, b, null));
                if (before) crossed++;
            }
            Assert.InRange(crossed, 1000, 19000);
        }

        /// <summary>
        /// Long lines over hills agree with a 1 m march of the SAME rule (the line sagged by K·T(1−T)) wherever the march is not within 0.3 m of grazing, and
        /// sight is blocked exactly where fire meets the ground. 🔴 Red-proofs: the chord joints not tested; the bulge's sign turned.
        /// </summary>
        [Fact]
        public void CE5100_LongLines_AgreeWithAMarch_AndSightEqualsFire()
        {
            var (w, grid) = Hills();
            var random = new Random(9);
            var crossings = new List<TerrainWorld.FireCrossing>();
            int blocked = 0, clear = 0;
            for (int i = 0; i < 1500; i++)
            {
                var a = new Vector3(random.NextSingle() * 6000f, random.NextSingle() * 6000f, 0f);
                var b = new Vector3(random.NextSingle() * 6000f, random.NextSingle() * 6000f, 0f);
                float len = Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));
                if (len < 900f) continue;
                a.Z = grid.Sample(a.X, a.Y) + 2f + random.NextSingle() * 60f;
                b.Z = grid.Sample(b.X, b.Y) + 2f + random.NextSingle() * 60f;
                float k = len * len / (2f * TerrainWorld.EarthRadiusEffectiveM), clearance = float.MaxValue;
                int n = (int)len;
                for (int s = 1; s < n; s++)
                {
                    float u = s / (float)n;
                    var p = Vector3.Lerp(a, b, u);
                    clearance = MathF.Min(clearance, p.Z - k * u * (1f - u) - grid.Sample(p.X, p.Y));
                }
                bool sight = w.GroundCrosses(a, b, null);
                Assert.Equal(sight, w.SegmentBlocked(a, b));
                crossings.Clear();
                w.QueryFire(a, b, crossings);
                Assert.Equal(sight, crossings.Exists(c => c.Kind == TerrainWorld.GroundKind));
                if (MathF.Abs(clearance) < 0.3f) continue;
                Assert.True(sight == clearance < 0f, $"{a} → {b}: march clearance {clearance:0.00} m, trace {(sight ? "blocked" : "clear")}");
                if (sight) blocked++; else clear++;
            }
            Assert.True(blocked > 100 && clear > 100, $"{blocked} blocked, {clear} clear");
        }

        /// <summary>A long trace allocates nothing once warm. 🔴 Red-proof: an allocation in the far path.</summary>
        [Fact]
        public void CE5100_AFarTrace_AllocatesNothing()
        {
            var (w, grid) = Hills();
            var a = new Vector3(100f, 100f, 80f); var b = new Vector3(5800f, 5500f, 80f);
            w.SegmentBlocked(a, b);
            var sea = new TerrainWorld { Name = "s", BoundsMin = new Vector2(-1f), BoundsMax = new Vector2(1f) };
            var outer = new OuterGround(new TerrainHeightGrid(new Vector2(-10000f), 1000f, 21, 21, new float[441]));
            outer.AttachSea(1f);
            sea.AttachOuter(outer);
            var c = new Vector3(-9000f, 0f, 9f); var d = new Vector3(9000f, 0f, 9f);
            sea.SegmentBlocked(c, d);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { w.SegmentBlocked(a, b); sea.SegmentBlocked(c, d); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
