using System;
using System.Globalization;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3847</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-9, VW-14; §9 V-4) — A VEHICLE'S STEP IN WATER, by the one cell rule: it steps in only on a leg marked Water (or a brook),
    /// never into a cell deeper than its fording depth, and once in never steps deeper than max(its depth, where it is); its speed in water is capped (≤ 4 m/s to half its depth, ≤ 2 m/s deeper).
    /// A river across y 10…40 (level −0.15): y 10…13 the bank down to 0.9 m deep, y 13…20 0.9 m, y 20…30 1.55 m, y 30…40 0.9 m, the far bank at y 40.
    /// </summary>
    public sealed class VehicleFordingStepTests
    {
        private const float Level = -0.15f;

        private static float BedAt(float y) => y < 10f || y > 43f ? 0f
            : y < 13f ? -1.05f * (y - 10f) / 3f
            : y < 20f ? -1.05f
            : y < 30f ? -1.7f
            : y < 40f ? -1.05f
            : -1.05f * (43f - y) / 3f;

        internal static TerrainWorld River(bool water = true)
        {
            const int N = 201; var o = new Vector2(-100f); var z = new float[N * N];
            for (int i = 0; i < z.Length; i++) { float x = o.X + i % N, y = o.Y + i / N; z[i] = MathF.Abs(x) < 30f ? BedAt(y) : 0f; }
            string json = "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":" + Level.ToString(CultureInfo.InvariantCulture) + "},"
                        + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-30,10],[30,10],[30,43],[-30,43],[-30,10]]]}}]}";
            return new TerrainWorld { Name = "fordstep", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z),
                                      Surfaces = water ? TerrainWorldParser.Parse(json, "fordstep").Surfaces : System.Array.Empty<TerrainSurface>() };
        }

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository Repo = new();
            public readonly Entity E;
            public readonly TrajectoryPoolManager Pool = new();
            public readonly CarKinematicsSystem Kin;
            public readonly SpatialHashSystem Spatial = new();
            public readonly TerrainWorld World;
            public float MaxDepthStepped, FastestInDeep;
            public Rig(float startY, float endY, bool waterLeg, float fordingDepthM, LocomotionClass cls = LocomotionClass.Wheeled, bool water = true, TerrainWorld? world = null, float waterSpeed = 0f, byte tracks = 0)
            {
                World = world ?? River(water);
                var r = Repo;
                r.RegisterComponent<VehicleState>(); r.RegisterComponent<SimTransform>(); r.RegisterComponent<SimVelocity>(); r.RegisterComponent<VehicleParams>();
                r.RegisterComponent<NavState>(); r.RegisterComponent<SpatialGridData>(); r.RegisterComponent<Locomotion>();
                r.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
                r.RegisterManagedComponent<TerrainWorld>();
                r.SetSingletonManaged(World);
                var from = new Vector3(0f, startY, World.GroundHeightAt(0f, startY)); var to = new Vector3(0f, endY, World.GroundHeightAt(0f, endY));
                Pool.RegisterTrajectoryWithKey(new[] { from, to }, 9, null, waterLeg ? new byte[] { (byte)Fdp.Toolkit.Navigation.SurfaceType.Water, 0 } : null);
                E = r.CreateEntity();
                r.AddComponent(E, new VehicleState());
                r.AddComponent(E, new SimTransform { Position = from, Rotation = SimMath.FromYaw(MathF.PI / 2f) });
                r.SetAuthority<SimTransform>(E, true);
                r.AddComponent(E, new SimVelocity());
                r.AddComponent(E, VehiclePresets.GetPreset(VehicleClass.Truck));
                r.AddComponent(E, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 9, TargetSpeed = 8f, ArrivalRadius = 1f, FinalDestination = to });
                r.AddComponent(E, new Locomotion { Class = cls, FordingDepthM = fordingDepthM, Tracks = tracks, WaterSpeedMps = waterSpeed });
                Kin = new CarKinematicsSystem(Pool);
            }
            public Vector3 At => Repo.GetComponent<SimTransform>(E).Position;
            public void Run(float seconds)
            {
                for (int i = 0; i < seconds * 60; i++)
                {
                    var before = At;
                    Spatial.Execute(Repo, 1f / 60f); Kin.Execute(Repo, 1f / 60f);
                    var now = At;
                    float d = WaterCells.CellAt(World, new Vector2(now.X, now.Y), out _, out float depth) == WaterCells.Cell.Water ? depth : 0f;
                    MaxDepthStepped = MathF.Max(MaxDepthStepped, d);
                    if (d > 0.61f) FastestInDeep = MathF.Max(FastestInDeep, Vector2.Distance(new Vector2(before.X, before.Y), new Vector2(now.X, now.Y)) * 60f);
                }
            }
            public void Dispose() { Pool.Dispose(); Repo.Dispose(); }
        }

        /// <summary>
        /// ① ② — a truck (1.2 m) on a leg marked Water steps in, wades the 0.9 m reach at no more than 2 m/s (deeper than half its depth), and stops short of the 1.55 m reach — never in a cell deeper
        /// than 1.2 m. The same truck on an unmarked leg never enters (VW-6: a ford wants the order). 🔴 Red-proofs: the inside test dropped ⇒ it drives into 1.55 m; the speed cap dropped ⇒ 8 m/s in the ford.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3847_ATruck_FordsOnAWaterLeg_NeverDeeperThanItsDepth_Slowly(bool waterLeg)
        {
            using var rig = new Rig(0f, 50f, waterLeg, fordingDepthM: 1.2f);
            rig.Run(40f);
            if (!waterLeg) { Assert.True(rig.At.Y < 10.5f, $"it entered the river unordered (y {rig.At.Y:0.0})"); return; }
            Assert.True(rig.At.Y > 14f, $"it never waded in (y {rig.At.Y:0.0})");
            Assert.True(rig.MaxDepthStepped <= 1.2f + 0.01f, $"it stood in {rig.MaxDepthStepped:0.00} m (its depth 1.2)");
            Assert.True(rig.At.Y < 21f, $"it drove into the 1.55 m reach (y {rig.At.Y:0.0})");
            Assert.True(rig.FastestInDeep <= 2.05f, $"{rig.FastestInDeep:0.00} m/s in 0.9 m of water (≤ 2)");
        }

        /// <summary>② — a truck PUT in the 1.55 m reach (deeper than its 1.2 m) drives out to the shallower side and on to the far bank — never deeper than where it was put. 🔴 Red-proof: the inside
        /// test compares with its own depth alone ⇒ it cannot move at all.</summary>
        [Fact]
        public void CE3847_ATruckPutTooDeep_DrivesShallower_NeverDeeper()
        {
            using var rig = new Rig(25f, 50f, waterLeg: true, fordingDepthM: 1.2f);
            rig.Run(40f);
            Assert.True(rig.At.Y > 45f, $"it never drove out (y {rig.At.Y:0.0})");
            Assert.True(rig.MaxDepthStepped <= 1.55f + 0.01f, $"it stood in {rig.MaxDepthStepped:0.00} m");
        }

        /// <summary>⭐ HOT PATH — the water step adds NOTHING to a steady frame (R-2084): the same drive over the same bed allocates no more with the water than without it (📐 0 B / 30 frames both, after
        /// moving the caches' capturing lambdas out of their hit paths — a capture allocates its display class on EVERY call, hit or miss). 🔴 Red-proof: the cell query gathering a solid list per call
        /// (<c>SolidsIn</c>) ⇒ the fording frames allocate.</summary>
        [Fact]
        public void CE3847_TheWaterStep_AddsNoAllocation()
        {
            long Frames(float startY, float endY, bool water)
            {
                using var rig = new Rig(startY, endY, waterLeg: true, fordingDepthM: 1.2f, water: water);
                rig.Run(6f);   // warm; the wet one is in the water by now
                Assert.True(rig.At.Y > 11f, "past the bank");
                long before = GC.GetTotalAllocatedBytes(true);   // ⚠ every thread: the per-entity step may run on a worker
                for (int i = 0; i < 30; i++) { rig.Spatial.Execute(rig.Repo, 1f / 60f); rig.Kin.Execute(rig.Repo, 1f / 60f); }
                return GC.GetTotalAllocatedBytes(true) - before;
            }
            long dry = Frames(0f, 50f, water: false), wet = Frames(0f, 50f, water: true);   // the same drive over the same bed, with and without the water
            Assert.True(wet <= dry + 256, $"fording frames allocate {wet} B, dry ones {dry} B");   // the margin: another test's thread may allocate meanwhile
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3867</c> — A SHALLOW FORDER KEEPS TO HIS NARROW CORRIDOR: a river 0.9 m deep with a 2 m shallow strip (0.25 m) and a path that turns into the strip just before the
        /// bank. The motorcycle's pure pursuit cuts that corner off the strip, where every further step was deeper than 0.3 m, and with no reverse he stood in the water for good (coast's
        /// brook, vf-tank-brook-car-round). He takes the path's own steps in the water and gets out. 🔴 Red-proof: the path step dropped ⇒ he stands in the river.
        /// </summary>
        [Fact]
        public void CE3867_AMotorcycle_KeepsToItsShallowCorridor_NeverStuckInTheWater()
        {
            const int N = 201; var o = new Vector2(-100f); var z = new float[N * N];
            for (int i = 0; i < z.Length; i++)
            {
                float x = o.X + i % N, y = o.Y + i / N;
                z[i] = y <= 10f || y >= 40f ? 0f : MathF.Abs(x) <= 1f ? -0.4f : -1.05f;
            }
            const string json = """{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":-0.15},"geometry":{"type":"Polygon","coordinates":[[[-30,10],[30,10],[30,40],[-30,40],[-30,10]]]}}]}""";
            var world = new TerrainWorld { Name = "corridor", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z), Surfaces = TerrainWorldParser.Parse(json, "corridor").Surfaces };
            var r = new EntityRepository();
            r.RegisterComponent<VehicleState>(); r.RegisterComponent<SimTransform>(); r.RegisterComponent<SimVelocity>(); r.RegisterComponent<VehicleParams>();
            r.RegisterComponent<NavState>(); r.RegisterComponent<SpatialGridData>(); r.RegisterComponent<Locomotion>();
            r.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            r.RegisterManagedComponent<TerrainWorld>(); r.SetSingletonManaged(world);
            using var pool = new TrajectoryPoolManager();
            var pts = new[] { new Vector3(-20, 8, 0), new Vector3(0, 8.5f, 0), new Vector3(0, 12, -0.4f), new Vector3(0, 38, -0.4f), new Vector3(0, 50, 0) };
            pool.RegisterTrajectoryWithKey(pts, 9, null, new byte[] { 0, (byte)Fdp.Toolkit.Navigation.SurfaceType.Water, (byte)Fdp.Toolkit.Navigation.SurfaceType.Water, (byte)Fdp.Toolkit.Navigation.SurfaceType.Water, 0 });
            var e = r.CreateEntity();
            var bike = VehiclePresets.GetPreset(VehicleClass.PersonalCar); bike.Length = 2.1f; bike.Width = 0.8f;
            r.AddComponent(e, new VehicleState { Speed = 8f });
            r.AddComponent(e, new SimTransform { Position = pts[0], Rotation = SimMath.FromYaw(0f) });
            r.SetAuthority<SimTransform>(e, true);
            r.AddComponent(e, new SimVelocity()); r.AddComponent(e, bike);
            r.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 9, TargetSpeed = 8f, ArrivalRadius = 2f, FinalDestination = pts[^1] });
            r.AddComponent(e, new Locomotion { Class = LocomotionClass.Wheeled, FordingDepthM = 0.3f });
            var kin = new CarKinematicsSystem(pool); var sp = new SpatialHashSystem();
            float deepest = 0f;
            for (int i = 0; i < 90 * 60; i++)
            {
                sp.Execute(r, 1f / 60f); kin.Execute(r, 1f / 60f);
                var at = r.GetComponent<SimTransform>(e).Position;
                if (WaterCells.IsWetAt(world, new Vector2(at.X, at.Y), at.Z, out float d)) deepest = MathF.Max(deepest, d);
            }
            var end = r.GetComponent<SimTransform>(e).Position;
            Assert.True(end.Y > 45f, $"he never got out (at {end.X:0.0}, {end.Y:0.0})");
            Assert.True(deepest <= 0.3f + 0.01f, $"he stood in {deepest:0.00} m");
            r.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3850</c> (R-3130: a truck slows for a sharp turn) — on dry ground, a truck sent at 8 m/s down a path that turns 90° slows BEFORE the corner to the speed its turn allows
        /// (√(a_lat · r), read ahead — <c>TurnAheadSpeed</c>) and is back up to speed on the straight after it. 🔴 Red-proof: the look-ahead limit dropped ⇒ it reaches the corner at 8 m/s.
        /// </summary>
        [Fact]
        public void CE3850_ATruck_SlowsForASharpTurnAhead()
        {
            var r = new EntityRepository();
            r.RegisterComponent<VehicleState>(); r.RegisterComponent<SimTransform>(); r.RegisterComponent<SimVelocity>(); r.RegisterComponent<VehicleParams>();
            r.RegisterComponent<NavState>(); r.RegisterComponent<SpatialGridData>();
            r.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            using var pool = new TrajectoryPoolManager();
            var pts = new[] { new Vector3(0, 120, 0), new Vector3(0, 0, 0), new Vector3(150, 0, 0) };
            pool.RegisterTrajectoryWithKey(pts, 9);
            var e = r.CreateEntity();
            r.AddComponent(e, new VehicleState { Speed = 8f });
            r.AddComponent(e, new SimTransform { Position = pts[0], Rotation = SimMath.FromYaw(-MathF.PI / 2f) });
            r.SetAuthority<SimTransform>(e, true);
            r.AddComponent(e, new SimVelocity());
            r.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Truck));
            r.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 9, TargetSpeed = 8f, ArrivalRadius = 3f, FinalDestination = pts[2] });
            var kin = new CarKinematicsSystem(pool); var sp = new SpatialHashSystem();
            float atCorner = 0f, nearest = float.MaxValue, before = 0f, after = 0f;
            for (int i = 0; i < 40 * 60; i++)
            {
                sp.Execute(r, 1f / 60f); kin.Execute(r, 1f / 60f);
                var p = r.GetComponent<SimTransform>(e).Position; float v = MathF.Abs(r.GetComponent<VehicleState>(e).Speed);
                if (p.Y > 60f) before = MathF.Max(before, v);
                float d = new Vector2(p.X, p.Y).Length();
                if (d < nearest) { nearest = d; atCorner = v; }   // its speed where it passes the corner
                if (p.X > 80f && p.X < 120f) after = MathF.Max(after, v);
            }
            Assert.True(before > 7.5f, $"cruising at {before:0.0} m/s before the turn");
            Assert.True(atCorner <= 5f, $"{atCorner:0.0} m/s at the corner (its turn allows ~3.5; the speed controller lags ~1 m/s)");
            Assert.True(after > 7.5f, $"back to {after:0.0} m/s after it");
            r.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3857</c> (📄 DESIGN_Vehicles_In_Water.md VW-10, A-2) — AN AMPHIBIAN AFLOAT: the AAV7 (float depth 1.1 m, 3.6 m/s) driven across a 2.5 m reach (level 0, flat sea) rides it at
        /// z = −1.1 ± 0.05, no faster than 3.6 m/s, its z never jumping more than 0.1 m between steps (bank → afloat → bank: continuous at the float depth), and climbs out on the far bank;
        /// a steady afloat frame adds no allocation. 🔴 Red-proofs: the afloat rule dropped ⇒ it drives the bed at −2.5; the speed cap dropped ⇒ 8 m/s afloat.
        /// </summary>
        [Fact]
        public void CE3857_AnAmphibian_RidesDeepWaterAtItsFloatDepth_Continuously_AndClimbsOut()
        {
            var world = Fdp.Toolkits.Tests.Navigation.Recast.AmphibianTests.DeepRiver();
            using var rig = new Rig(-15f, 75f, waterLeg: true, fordingDepthM: 0f, cls: LocomotionClass.Amphibious, world: world, waterSpeed: 3.6f, tracks: 1);
            float maxJump = 0f, fastestAfloat = 0f, zAfloatMin = float.MaxValue, zAfloatMax = float.MinValue;
            var before = rig.At;
            for (int i = 0; i < 70 * 60; i++)
            {
                rig.Spatial.Execute(rig.Repo, 1f / 60f); rig.Kin.Execute(rig.Repo, 1f / 60f);
                var now = rig.At;
                maxJump = MathF.Max(maxJump, MathF.Abs(now.Z - before.Z));
                if (now.Y > 20f && now.Y < 40f)
                {
                    zAfloatMin = MathF.Min(zAfloatMin, now.Z); zAfloatMax = MathF.Max(zAfloatMax, now.Z);
                    fastestAfloat = MathF.Max(fastestAfloat, Vector2.Distance(new Vector2(before.X, before.Y), new Vector2(now.X, now.Y)) * 60f);
                }
                before = now;
            }
            Assert.True(zAfloatMin >= -1.15f && zAfloatMax <= -1.05f, $"afloat at z {zAfloatMin:0.00}…{zAfloatMax:0.00} (level 0 − 1.1)");
            Assert.True(fastestAfloat <= 3.65f, $"{fastestAfloat:0.00} m/s afloat (≤ 3.6)");
            Assert.True(maxJump <= 0.1f, $"a z jump of {maxJump:0.00} m");
            Assert.True(rig.At.Y > 65f, $"it climbed out on the far bank (y {rig.At.Y:0.0})");
        }

        /// <summary>⭐ CE-3857 — HOT PATH: a steady AFLOAT frame adds nothing to the same hull's frame on dry ground (R-2084).</summary>
        [Fact]
        public void CE3857_AnAfloatFrame_AddsNoAllocation()
        {
            var world = Fdp.Toolkits.Tests.Navigation.Recast.AmphibianTests.DeepRiver();
            long Frames(float startY, float endY)
            {
                using var rig = new Rig(startY, endY, waterLeg: true, fordingDepthM: 0f, cls: LocomotionClass.Amphibious, world: world, waterSpeed: 3.6f, tracks: 1);
                rig.Run(4f);
                long b = GC.GetTotalAllocatedBytes(true);
                for (int i = 0; i < 30; i++) { rig.Spatial.Execute(rig.Repo, 1f / 60f); rig.Kin.Execute(rig.Repo, 1f / 60f); }
                return GC.GetTotalAllocatedBytes(true) - b;
            }
            long afloat = Frames(25f, 55f), dry = Frames(-60f, -100f);
            Assert.True(afloat <= dry + 256, $"afloat frames allocate {afloat} B, dry ones {dry} B");
        }

        /// <summary>⭐ <c>CE-3858</c> — AN AMPHIBIAN PUT IN ON THE BED rises to its float line and swims away: placed on the 2.5 m reach's bed (z −2.5), it is afloat (−1.1) and moving within
        /// seconds, out on the far bank. 📌 am-river-swim: its first rise off the bed read as a wall, every step refused, the move ended FailedBlocked at progress 0.
        /// 🔴 Red-proof: the afloat exception to the rise test dropped ⇒ it never moves.</summary>
        [Fact]
        public void CE3858_AnAmphibianPutInOnTheBed_FloatsUp_AndSwimsAway()
        {
            var world = Fdp.Toolkits.Tests.Navigation.Recast.AmphibianTests.DeepRiver();
            using var rig = new Rig(30f, 75f, waterLeg: true, fordingDepthM: 0f, cls: LocomotionClass.Amphibious, world: world, waterSpeed: 3.6f, tracks: 1);
            Assert.True(rig.At.Z < -2.4f, "put in on the bed");
            rig.Run(3f);
            Assert.True(MathF.Abs(rig.At.Z + 1.1f) < 0.06f, $"afloat at {rig.At.Z:0.00}");
            Assert.True(rig.At.Y > 33f, $"swimming (y {rig.At.Y:0.0})");
            rig.Run(40f);
            Assert.True(rig.At.Y > 65f, $"out on the far bank (y {rig.At.Y:0.0})");
        }
    }
}
