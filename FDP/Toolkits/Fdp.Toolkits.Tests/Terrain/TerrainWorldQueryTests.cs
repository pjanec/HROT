using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.World;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ CE-1035 Q1 (<c>docs/DESIGN_World_Query_Seam.md</c> §3.2) — the terrain stand-in behind <see cref="IWorldQuery"/>. Every answer
    /// must equal what the terrain says directly (the consumers moved onto the seam must not change behaviour), and the per-view lookup
    /// must be cheap (R-220) and bound to that view's doors (R-219).
    /// </summary>
    public sealed class TerrainWorldQueryTests
    {
        private static TerrainWorld BtRange()
        {
            var folder = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            return TerrainWorldParser.Parse(File.ReadAllText(Path.Combine(folder, "bt-range.world.geojson")), "bt-range",
                TerrainAssets.ForFolder(folder));
        }

        private static IEnumerable<(Vector3 A, Vector3 B)> Segments(TerrainWorld w, int n)
        {
            var rng = new Random(1035);
            var min = w.BoundsMin; var max = w.BoundsMax;
            Vector3 P() => new(min.X + (float)rng.NextDouble() * (max.X - min.X), min.Y + (float)rng.NextDouble() * (max.Y - min.Y), (float)rng.NextDouble() * 12f);
            for (int i = 0; i < n; i++)
            {
                var a = P();
                float ang = (float)(rng.NextDouble() * Math.PI * 2), len = 2f + (float)rng.NextDouble() * 60f;
                yield return (a, new Vector3(a.X + MathF.Cos(ang) * len, a.Y + MathF.Sin(ang) * len, (float)rng.NextDouble() * 12f));
            }
        }

        [Fact]
        public void Q1_TheQueryAnswersExactlyAsTheTerrain_WithTheBoundDoors()
        {
            var w = BtRange();
            Assert.True(w.Doors.Count > 0, "bt-range must have doors, or the door binding is not exercised");
            var doors = DoorStates.Authored(w);
            IWorldQuery q = new TerrainWorldQuery(w, doors);
            var fire = new List<TerrainWorld.FireCrossing>();
            var traced = new List<TraceCrossing>();
            int crossed = 0, barriers = 0;
            foreach (var (a, b) in Segments(w, 4000))
            {
                Assert.Equal(w.SegmentBlocked(a, b, doors), q.SightBlocked(a, b));

                w.QueryFire(a, b, fire, doors);
                q.Trace(a, b, TracePurpose.Fire, traced);
                Assert.Equal(fire.Count, traced.Count);
                for (int i = 0; i < fire.Count; i++)
                {
                    var f = fire[i]; var t = traced[i];
                    Assert.Equal(f.T, t.T);
                    Assert.Equal(f.PathMetres, t.PathMetres);
                    Assert.Equal(f.ResistanceMmRha, t.Loss);
                    Assert.Equal(f.TopZ, t.TopZ);
                    Assert.Equal(f.Kind is "slab" or "ramp" or "door" || (f.Kind == "panel" && f.Building != null), t.ClosedBarrier);
                    if (t.ClosedBarrier) barriers++;
                }
                if (fire.Count > 0) crossed++;

                var sight = w.QuerySight(a, b, doors);
                q.Trace(a, b, TracePurpose.Sight, traced);
                Assert.Equal(sight.Crossed.Count, traced.Count);
                for (int i = 0; i < traced.Count; i++) Assert.Equal(sight.Crossed[i].Transmittance, traced[i].Loss);
            }
            Assert.True(crossed > 100 && barriers > 0, $"the segments must cross terrain and enclosures ({crossed} crossed, {barriers} barriers)");
            // ⭐ WQ-E Q3 (AQ104 E ②) — Sound is built: the fire trace's pieces less the ground, each its material's dB (see AcousticWallTests)
        }

        [Fact]
        public void Q1_StandingAndHeights_MatchTheTerrain()
        {
            var w = BtRange();
            IWorldQuery q = new TerrainWorldQuery(w);
            var rng = new Random(7);
            int refused = 0;
            for (int i = 0; i < 4000; i++)
            {
                float x = w.BoundsMin.X + (float)rng.NextDouble() * (w.BoundsMax.X - w.BoundsMin.X);
                float y = w.BoundsMin.Y + (float)rng.NextDouble() * (w.BoundsMax.Y - w.BoundsMin.Y);
                float hint = (float)rng.NextDouble() * 8f;
                Assert.Equal(w.ResolveLevel(x, y, 0), q.GroundHeightAt(x, y));
                Assert.Equal(w.SurfaceZ(x, y, hint), q.SurfaceZ(x, y, hint));
                Assert.Equal(w.ResolveLevel(x, y, 1), q.ResolveLevel(x, y, 1));
                bool inside = Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.InsideSolid(w, new Vector2(x, y));
                // ⭐ CE-13020 (DG-3) — outside every footprint he always stands; inside one only where a solid's height band meets his (surface .. surface + 1.8 m)
                bool stands = q.TryStandAt(x, y, hint, out float z);
                float surface = w.SurfaceZ(x, y, hint);
                bool refusedHere = inside && w.InsideFootprint(x, y, surface - TerrainWorldQuery.StandingTolerance, surface + TerrainWorldQuery.StandingHeight);
                Assert.Equal(!refusedHere, stands);
                if (refusedHere) refused++; else Assert.Equal(surface, z);
            }
            Assert.True(refused > 0, "some points must fall inside a building");
        }

        [Fact]
        public void Q1_WorldQueryOf_IsNullWithoutTerrain_AndReusedWhileNothingChanged()
        {
            using var repo = new EntityRepository();
            Assert.Null(WorldQuery.Of(repo));

            var w = BtRange();
            repo.SetSingletonManaged(w);
            var first = WorldQuery.Of(repo);
            Assert.NotNull(first);
            Assert.Same(first, WorldQuery.Of(repo));   // R-220 — the same doors table ⇒ the same query, no allocation
            var tq = Assert.IsType<TerrainWorldQuery>(first);
            Assert.Same(w, tq.World);
            Assert.NotNull(tq.Doors);                 // R-219 — bound to this view's doors

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) WorldQuery.Of(repo);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13020</c> (MF-1c; §4c-2 DG-3) — standing under a RAISED solid: a man stands on a dugout's shelter floor (the roof is 2 m over it) and in its fighting hole, never inside a building (a
        /// solid from the ground up) and not on the building's own footprint at any hint. <c>EqsTerrainSight.TryPlace</c> goes through the same answer.
        /// 🔴 Red-proofs: the XY-only footprint test back ⇒ the shelter floor is refused · the band dropped to nothing (never solid) ⇒ the building accepts.
        /// </summary>
        [Fact]
        public void CE13020_AManStandsOnTheShelterFloorUnderTheRoof_NeverInsideABuilding()
        {
            var house = new TerrainPrism
            {
                Kind = TerrainPrismKind.Building, BaseZ = 0f, TopZ = 6f, Min = new Vector2(40f, 40f), Max = new Vector2(50f, 50f),
                Footprint = new[] { new Vector2(40f, 40f), new Vector2(50f, 40f), new Vector2(50f, 50f), new Vector2(40f, 50f) },
            };
            var merged = DugoutTestWorld.Merged();
            var world = new TerrainWorld
            {
                Name = merged.Name, BoundsMin = merged.BoundsMin, BoundsMax = merged.BoundsMax, Height = merged.Height, Prisms = merged.Prisms.Append(house).ToArray(), GroundShapes = merged.GroundShapes,
            };
            IWorldQuery q = new TerrainWorldQuery(world, DoorStates.Authored(world));
            var shelter = DugoutTestWorld.ShelterCentre;
            Assert.True(q.TryStandAt(shelter.X, shelter.Y, -2f, out float z));             // his own height is the hint: the shelter floor (the roof's top is the other level, +0.7)
            Assert.Equal(-1.97f, z, 1);
            Assert.True(q.TryStandAt(DugoutTestWorld.At.X, DugoutTestWorld.At.Y, 0f, out z)); Assert.Equal(-1f, z, 2);   // the fighting hole
            Assert.True(q.TryStandAt(20f, 20f, 0f, out _));                                // open ground
            Assert.False(q.TryStandAt(45f, 45f, 0f, out _));                               // inside a building
            Assert.False(q.TryStandAt(45f, 45f, 3f, out _));
            Assert.False(q.TryStandAt(45f, 45f, 6f, out _));                               // … nor ON its roof, nor high above it
            Assert.False(q.TryStandAt(45f, 45f, 20f, out _));
            Assert.False(q.TryStandAt(shelter.X, shelter.Y, 2f + DitchPresets.DugoutRoofHeight, out _));   // never ON the roof (a solid's top is no place to stand — as before)
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.TryPlace(q, shelter, -2f, out var placed)); Assert.Equal(-1.97f, placed.Z, 1);
            Assert.False(Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.TryPlace(q, new Vector2(45f, 45f), 0f, out _));
        }
    }
}
