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
        /// ⭐⭐ <c>CE-13021</c> (NR-3; §4c-3) — the net's questions: <c>QuerySight</c> straight up through a bay's canopy is 0.6 (a reduced view, not a blocked one: a man under it is seen); <c>FlyerCaught</c> is TRUE for a
        /// flyer's segment through the canopy (and at the first crossing's T) and FALSE over open ground, along under the canopy, and in a world with no net; a man and a vehicle UNDER the canopy stand on the ground
        /// (<c>TryStandAt</c>, <c>HullSurfaceZ</c>), the road is theirs. 🔴 Red-proofs: the catch dropped ⇒ no catch · <c>SurfaceZ</c>'s raised-solid rule reverted ⇒ the man stands on the canopy.
        /// </summary>
        [Fact]
        public void CE13021_TheNet_ReducesSight_CatchesAFlyerThroughTheCanopy_AndLeavesTheRoadToMenAndVehicles()
        {
            var w = NetTestWorld.Merged();
            IWorldQuery q = new TerrainWorldQuery(w, DoorStates.Authored(w));
            float g = NetTestWorld.GroundZ;
            var up = new Vector3(0f, 0f, g + 0.2f); var high = new Vector3(0f, 0f, g + 12f);
            Assert.Equal(0.6f, w.QuerySight(up, high, DoorStates.Authored(w)).Transmittance, 3);   // one canopy
            Assert.False(q.SightBlocked(up, high));                                                  // reduced, not blocked
            // a dive through the canopy: caught at the first crossing
            Assert.True(q.FlyerCaught(new Vector3(0f, 1f, g + 12f), new Vector3(0f, 1f, g + 1f), out float t));
            Assert.InRange(t, 0.5f, 0.8f);
            float zAt = g + 12f + (g + 1f - (g + 12f)) * t;
            Assert.InRange(zAt, g + FeatureExpander.NetHeight - 0.2f, g + FeatureExpander.NetHeight + 0.3f);
            Assert.True(q.FlyerCaught(new Vector3(40f, -8f, g + 3f), new Vector3(40f, 0f, g + 3f), out _));   // through a curtain, from the side
            Assert.False(q.FlyerCaught(new Vector3(0f, 40f, g + 12f), new Vector3(0f, 40f, g + 1f), out _));   // open ground
            Assert.False(q.FlyerCaught(new Vector3(-20f, 1f, g + 2f), new Vector3(20f, 1f, g + 2f), out _));   // along under the canopy
            Assert.False(q.FlyerCaught(new Vector3(0f, 1f, g + 2f), new Vector3(0f, 1f, g + 4f), out _));      // inside, not reaching it
            // under the canopy, the road is theirs
            Assert.True(q.TryStandAt(0f, 1f, g, out float z)); Assert.Equal(g, z, 2);
            Assert.Equal(g, q.HullSurfaceZ(0f, 1f, g), 2);
            Assert.Equal(g, q.SurfaceZ(0f, 1f, g), 2);
            // a world with no net answers false at no cost
            Assert.False(new TerrainWorldQuery(DugoutTestWorld.Flat(), null).FlyerCaught(new Vector3(0, 0, 9), new Vector3(0, 0, 0), out _));
        }

        /// <summary>⭐ <c>CE-13021</c> (NR-3, R-2084) — <c>FlyerCaught</c> allocates nothing in the steady state (the thread's crossing list is reused), caught or not. 🔴 Red-proof: a new list per call ⇒ bytes.</summary>
        [Fact]
        public void CE13021_FlyerCaught_AllocatesNothing_InTheSteadyState()
        {
            var w = NetTestWorld.Merged();
            IWorldQuery q = new TerrainWorldQuery(w, DoorStates.Authored(w));
            float g = NetTestWorld.GroundZ;
            var hit0 = new Vector3(0f, 1f, g + 12f); var hit1 = new Vector3(0f, 1f, g + 1f); var miss0 = new Vector3(0f, 40f, g + 12f); var miss1 = new Vector3(0f, 40f, g + 1f);
            for (int i = 0; i < 20; i++) { q.FlyerCaught(hit0, hit1, out _); q.FlyerCaught(miss0, miss1, out _); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) { q.FlyerCaught(hit0, hit1, out _); q.FlyerCaught(miss0, miss1, out _); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (VT-6, VT-10) — the dugout's THIN roof of branches HIDES and stops nothing: sight straight up through it is 0.1 (blocked: a drone overhead does not see the man below), a man on the boards under it stands there
        /// (the screen is no solid: <c>TryStandAt</c> true, <c>SurfaceZ</c> from the natural level drops to the boards, never onto the roof), a man beside the hole is seen. 🔴 Red-proofs: the roof a log-earth prism ⇒ sight 0.1 still but he cannot
        /// stand · <c>IsScreen</c> dropped ⇒ the roof's top is a surface.
        /// </summary>
        [Fact]
        public void CE13036_TheThinRoof_HidesTheManUnderIt_AndIsNoFloorAndNoSolid()
        {
            var w = DugoutTestWorld.MergedOn(2f);
            IWorldQuery q = new TerrainWorldQuery(w, DoorStates.Authored(w));
            var at = DugoutTestWorld.At;
            var man = new Vector3(at.X - 0.5f, at.Y, 2f - DitchPresets.BoardDepth + 1.1f);   // a crouched eye on the boards, under the roof (u −0.5 of the centre)
            var drone = new Vector3(at.X - 0.5f, at.Y, 62f);
            Assert.True(q.SightBlocked(man, drone));
            Assert.Equal(0.1f, w.QuerySight(man, drone, DoorStates.Authored(w)).Transmittance, 3);
            Assert.False(q.SightBlocked(new Vector3(at.X + 4f, at.Y, 2f + 1.1f), drone));                // beside the hole: seen
            Assert.True(q.TryStandAt(at.X - 0.5f, at.Y, 2f - DitchPresets.BoardDepth, out float z)); Assert.Equal(2f - DitchPresets.BoardDepth, z, 2);
            Assert.Equal(2f - DitchPresets.BoardDepth, q.SurfaceZ(at.X - 0.5f, at.Y, 2f), 2);            // from the natural level: onto the boards, not the roof
            Assert.True(TerrainWorld.IsScreen(w.Prisms.Single(p => p.Label.StartsWith(DitchPresets.DugoutThinRoofLabel, StringComparison.Ordinal))));
        }
        // ── ⭐⭐ CE-3593 (underground stage A1; DESIGN_Buried_Buildings_And_Moving_Rooms §4) — the ground rule: earth is solid everywhere EXCEPT inside a buried volume ──────────────

        private static TerrainAssets BuriedAssets()
            => TerrainAssets.ForFolder(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "solid-yard"));

        /// <summary>A flat 0 m world with a PIT (z −3.5) north of the room: posts x −1…1, y 1…7 — the pit's air touches the room's door wall (y = 1.5). The room (the bunker's 4 × 3 m, door to the NORTH) is buried at its default depth
        /// (floor −3.5, ceiling −1.5, 1.5 m of earth). The room's floor is 0.01 m under the LOWEST ground over its footprint — which includes the pit's edge, the mouth — so the floor sits at the pit's level (<paramref name="pitZ"/>).</summary>
        private static (TerrainWorld World, TerrainWorld NoRoom) BuriedWorld(float pitZ = -3.5f)
        {
            int n = 41; var h = new float[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = -20 + i, y = -20 + j; h[j * n + i] = (x >= -1 && x <= 1 && y >= 1 && y <= 7) ? pitZ : 0f; }
            var flat = new TerrainWorld { Name = "buried", BoundsMin = new Vector2(-20f), BoundsMax = new Vector2(20f), Height = new TerrainHeightGrid(new Vector2(-20f), 1f, n, n, h) };
            var assets = BuriedAssets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "br", DitchPresets.BuriedRoom, 0f, 0.01f, 1, Vector2.Zero, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return (TerrainWorldMerge.Merge(flat, overlay), flat);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3593</c> A1 ①–④ — a room buried under flat ground, a pit against its open door: sight from the ground 10 m away into the room is BLOCKED (earth); from the pit straight through the doorway CLEAR;
        /// 1.5 m beside the doorway blocked (the wall); from directly above blocked. 🔴 Red-proofs: the volume rule off (no volumes in the world) ⇒ ① and ④ read "clear" (an end under the ground is "malformed, never blocked") ·
        /// the volume's footprint shifted ⇒ ② blocked.
        /// </summary>
        [Fact]
        public void CE3593_ABuriedRoom_IsHiddenFromTheGround_VisibleThroughItsDoorway()
        {
            var (w, _) = BuriedWorld();
            Assert.Single(w.Buried);
            var room = w.Buried[0];
            Assert.Equal(-3.51f, room.FloorZ, 2); Assert.Equal(-1.51f, room.CeilingZ, 2);
            float doorX = w.Doors[0].Center.X;
            var man = new Vector3(doorX, 0f, room.FloorZ + 1.0f);
            Assert.True(w.GroundCrosses(new Vector3(doorX, -11f, 1.7f), man, null), "① from the ground 10 m away: the EARTH is in the way (the ground trace itself, not a wall)");
            Assert.True(w.SegmentBlocked(new Vector3(doorX, -11f, 1.7f), man), "① and the sight query agrees");
            Assert.False(w.SegmentBlocked(new Vector3(doorX, 4f, room.FloorZ + 1.0f), man), "② from the pit straight through the doorway: clear");
            Assert.True(w.SegmentBlocked(new Vector3(doorX + 1.5f, 4f, room.FloorZ + 1.0f), new Vector3(doorX + 1.5f, 0f, room.FloorZ + 1.0f)), "③ 1.5 m beside the doorway: the wall");
            Assert.True(w.GroundCrosses(new Vector3(doorX, 0f, 3f), man, null), "④ from directly above: the earth is in the way");
            Assert.False(w.GroundCrosses(new Vector3(doorX, 4f, room.FloorZ + 1.0f), man, null), "② the ground trace through the doorway: no earth");
            Assert.True(w.InEarth(new Vector3(doorX, -8f, -1f)) && !w.InEarth(man) && !w.InEarth(new Vector3(0f, 4f, -3f)), "InEarth: under the ground outside the volume · in the room no · in the pit (it is air) no");
        }

        /// <summary>⭐ <c>CE-3593</c> A1 ⑤ — a world with NO volume near a segment answers exactly as before: 1 000 random segments over the same ground, the world with the buried room and the world without it, the same answers where neither
        /// end is near the room.</summary>
        [Fact]
        public void CE3593_AWorldAnswersAsBefore_AwayFromTheVolume()
        {
            var (w, plain) = BuriedWorld();
            var rng = new Random(3593);
            int same = 0, n = 0;
            for (int i = 0; i < 1000; i++)
            {
                var a = new Vector3(-19f + (float)rng.NextDouble() * 38f, -19f + (float)rng.NextDouble() * 38f, (float)rng.NextDouble() * 4f - 1f);
                var b = new Vector3(-19f + (float)rng.NextDouble() * 38f, -19f + (float)rng.NextDouble() * 38f, (float)rng.NextDouble() * 4f - 1f);
                if (Math.Min(a.X, b.X) < 3f && Math.Max(a.X, b.X) > -3f && Math.Min(a.Y, b.Y) < 2f && Math.Max(a.Y, b.Y) > -2f) continue;   // the room's box: not "away"
                n++; if (w.GroundCrosses(a, b, null) == plain.GroundCrosses(a, b, null)) same++;
            }
            Assert.True(n > 500, "the sample is real"); Assert.Equal(n, same);
        }

        /// <summary>⭐ <c>CE-3593</c> A1 ⑥ — 0 B per steady query, with a volume in the world (hot path, R-2084): the ground trace and <c>InEarth</c> allocate nothing. 🔴 Red-proof: an array / list per query ⇒ bytes.</summary>
        [Fact]
        public void CE3593_TheGroundTraceAndInEarth_AllocateNothing()
        {
            var (w, _) = BuriedWorld();
            var a = new Vector3(0f, -11f, 1.7f); var b = new Vector3(0f, 0f, -2.5f); var c = new Vector3(0f, 4f, -2.5f);
            for (int i = 0; i < 50; i++) { w.GroundCrosses(a, b, null); w.GroundCrosses(c, b, null); w.InEarth(b); }   // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { w.GroundCrosses(a, b, null); w.GroundCrosses(c, b, null); w.GroundCrosses(b, a, null, out _, out _); w.InEarth(b); w.InVolume(c); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐ <c>CE-3593</c> A1 ⑦ — a room with 0.51 m of earth over it (floor −2.51 under flat 0 ground, ceiling −0.51) is REFUSED at the parse, the message naming the shortfall (0.49 m of the 1.0 m needed); a room within the 2 m mouth of
        /// its door may have less (the pit side). 🔴 Red-proof: no cover check ⇒ it places.</summary>
        [Fact]
        public void CE3593_ARoomWithHalfAMetreOfEarth_IsRefused_NamingTheShortfall()
        {
            var ex = Assert.Throws<ArgumentException>(() => BuriedWorld(pitZ: -2.5f));
            Assert.Contains("shortfall of 0.49 m", ex.Message);
            Assert.Contains("1.0 m", ex.Message);
        }

}
}
