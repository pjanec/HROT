using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (📄 docs/designs/naval/DESIGN_Water_And_Boats.md NV-5 / NV-8, §9b) — the NAVAL domain: <see cref="NavalMotionSystem"/> moves a
    /// Surface body through <see cref="NavalMotionModel"/>: it sails to its point turning no faster than its rudder and arrives on the water line; ordered onto
    /// land it stops AGROUND at the shore (never past it); in a sea it rides the waves (z, pitch and roll from <see cref="HullFloat"/>); a steady frame
    /// allocates nothing. 🔴 Red-proofs: the depth test dropped ⇒ the boat sails onto the beach; the hull's z kept ⇒ it never rides the waves.
    /// </summary>
    public sealed class NavalMotionTests : IDisposable
    {
        private const long BoatType = 9127;
        private const float Dt = 1f / 30f;

        /// <summary>Flat ground at 0; a SEA 2 m deep (level 2) over x 0…400, y 0…400; dry land beyond.</summary>
        private const string Sea = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[0,400],[0,0]]]}}]}
            """;

        private readonly EntityRepository _w = new();
        private readonly NavalMotionSystem _naval = new();
        private double _t;

        public NavalMotionTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<ManualDrive>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(Sea));
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("boat", BoatType);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 8f, Width = 3f, Height = 2f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 12f, TurnRateDeg = 20f, AccelMps2 = 2f, DraughtM = 0.8f });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        }

        public void Dispose() => _w.Dispose();

        private Entity Boat(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });   // bow east
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.Surface });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)BoatType });
            _w.SetAuthority<SimTransform>(e, true);   // this node owns its position (the naval system moves only owned bodies)
            return e;
        }

        private void Order(Entity e, Vector3 to) => _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = to, IntentId = 7 });

        private void Waves(float heightM, float periodS)
        {
            _w.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
            _w.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks });
            var weather = Fdp.Toolkit.Weather.WeatherConditions.Standard;
            weather.WaveHeightM = heightM; weather.WavePeriodS = periodS; weather.WaveFromDeg = 270f;
            _w.AddComponent(env, weather);
        }

        private void Tick()
        {
            _t += Dt;
            if (_w.HasSingleton<GlobalTime>()) { var g = _w.GetSingleton<GlobalTime>(); g.TotalTime = _t; _w.SetSingleton(g); }
            else _w.SetSingleton(new GlobalTime { TotalTime = _t });
            _naval.Execute(_w, Dt);
        }

        [Fact]
        public void CE13094_TheSurfaceRow_IsTheBoat_AmphibiousStillFailsLoudly()
        {
            Assert.IsType<NavalMotionModel>(MotionModelTable.Model(LocomotionClass.Surface));
            Assert.Throws<NotSupportedException>(() => MotionModelTable.Model(LocomotionClass.Amphibious));
        }

        /// <summary>⭐ A boat sails to its point: it arrives within the default radius, on the water line (z 2), its heading never turning faster than its rudder.</summary>
        [Fact]
        public void CE13094_ABoat_SailsToItsPoint_TurningAtItsRudder_AndArrivesOnTheWaterLine()
        {
            var boat = Boat(new Vector3(50f, 100f, 2f));
            var to = new Vector3(300f, 300f, 2f);
            Order(boat, to);
            float yaw = 0f, maxTurn = 0f;
            int frames = 0;
            while (_w.GetComponentRO<NavigationStatus>(boat).Result != NavigationResult.Arrived && frames++ < 30 * 120)
            {
                Tick();
                float now = RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(boat).Rotation);
                maxTurn = MathF.Max(maxTurn, MathF.Abs(MathF.IEEERemainder(now - yaw, 2f * MathF.PI)));
                yaw = now;
                Assert.Equal(2f, _w.GetComponentRO<SimTransform>(boat).Position.Z, 3);
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponentRO<NavigationStatus>(boat).Result);
            var at = (Vector3)_w.GetComponentRO<SimTransform>(boat).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y)) <= NavalMotionModel.DefaultArrivalRadiusM + 0.5f);
            Assert.True(maxTurn <= 20f * MathF.PI / 180f * Dt + 1e-4f, $"turned {maxTurn} rad in one frame");
            Assert.True(frames < 30 * 60, $"took {frames} frames");
        }

        /// <summary>⭐ Ordered onto land (x 450 is dry), it stops AGROUND at the shore — the bow never past x 400 — and the order fails blocked.</summary>
        [Fact]
        public void CE13094_ABoatOrderedOntoLand_StopsAground_AtTheShore()
        {
            var boat = Boat(new Vector3(300f, 200f, 2f));
            Order(boat, new Vector3(450f, 200f, 2f));
            float maxX = 0f;
            for (int i = 0; i < 30 * 40; i++)
            {
                Tick();
                maxX = MathF.Max(maxX, _w.GetComponentRO<SimTransform>(boat).Position.X);
            }
            var s = _w.GetComponentRO<NavigationStatus>(boat);
            Assert.Equal((NavigationResult.FailedBlocked, NavigationPhase.Aground), (s.Result, s.Phase));
            Assert.True(maxX + 4f <= 400f, $"the bow reached x {maxX + 4f}");
            Assert.True(maxX > 380f, $"it stopped short at x {maxX}");
            Assert.Equal(Vector3.Zero, _w.GetComponentRO<SimVelocity>(boat).Linear);
        }

        /// <summary>⭐ In a 2 m sea an idle boat rides the waves: its z is <see cref="HullFloat"/>'s (never the still 2), and it pitches and rolls.</summary>
        [Fact]
        public void CE13094_InASea_AnIdleBoat_RidesTheWaves_PitchingAndRolling()
        {
            Waves(2f, 6f);
            var boat = Boat(new Vector3(200f, 200f, 2f));
            var sea = SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(_w, out _));
            var world = _w.GetSingletonManaged<TerrainWorld>();
            float zMin = float.MaxValue, zMax = float.MinValue, pitchMax = 0f, rollMax = 0f;
            for (int i = 0; i < 30 * 12; i++)
            {
                Tick();
                var tr = _w.GetComponentRO<SimTransform>(boat);
                Assert.True(HullFloat.Place(world, sea, tr.Position.X, tr.Position.Y, RotorcraftModel.YawOf(tr.Rotation), 8f, 3f, _t, out float z, out float pitch, out _));
                Assert.Equal(z, tr.Position.Z, 4);
                var (p, r) = RotorcraftModel.TiltOf(tr.Rotation);
                Assert.Equal(pitch, p, 3);
                zMin = MathF.Min(zMin, z); zMax = MathF.Max(zMax, z);
                pitchMax = MathF.Max(pitchMax, MathF.Abs(p)); rollMax = MathF.Max(rollMax, MathF.Abs(r));
            }
            Assert.True(zMax - zMin > 0.3f && zMax - zMin <= 2f, $"z {zMin}…{zMax}");
            Assert.True(pitchMax > 0.01f, $"pitch {pitchMax}");
            Assert.True(rollMax > 0.005f, $"roll {rollMax}");
        }

        /// <summary>⭐ A steady frame allocates nothing (CLAUDE.md hot path).</summary>
        [Fact]
        public void CE13094_ASteadyFrame_AllocatesNothing()
        {
            Waves(1f, 5f);
            var boat = Boat(new Vector3(50f, 100f, 2f));
            Order(boat, new Vector3(350f, 350f, 2f));
            for (int i = 0; i < 10; i++) Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Tick();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13096</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9f, NV-10) — SINKING: a WRECKED boat (Health 0) floods full in its FloodSeconds, riding lower
        /// as it does, then settles to the BED (its keel on it) at its sink rate — never more than the rate in one tick — listing; an undamaged boat beside it never
        /// floods. 🔴 Red-proofs: no flooding from damage ⇒ the wreck floats on; the settle not eased ⇒ it drops to the bed in one tick.
        /// </summary>
        [Fact]
        public void CE13096_AWreckFloods_ThenSettlesToTheBed_Listing_AnUndamagedBoatFloats()
        {
            _w.RegisterComponent<HullFlooding>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var t = new Fdp.Interfaces.TkbTemplate("sinker", BoatType + 1);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 8f, Width = 3f, Height = 2f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 12f, TurnRateDeg = 20f, AccelMps2 = 2f, DraughtM = 0.8f, FloodSeconds = 10f, FreeboardM = 0.5f, SinkRateMps = 0.5f, ListDegrees = 10f });
            db.Register(t);
            var wreck = Boat(new Vector3(100f, 100f, 2f));
            _w.SetComponent(wreck, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)(BoatType + 1) });
            _w.AddComponent(wreck, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 1000f });
            var sound = Boat(new Vector3(200f, 100f, 2f));
            _w.SetComponent(sound, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)(BoatType + 1) });
            _w.AddComponent(sound, new Fdp.Toolkit.Combat.Components.Health { Current = 1000f, Max = 1000f });
            var world = _w.GetSingletonManaged<TerrainWorld>();
            float keelOnBed = world.GroundHeightAt(100f, 100f) + 0.8f;
            float lastZ = 2f; float at10 = 0f;
            for (int i = 0; i < (int)(40f / Dt); i++)
            {
                Tick();
                float z = _w.GetComponentRO<SimTransform>(wreck).Position.Z;
                Assert.True(lastZ - z <= 0.5f * Dt + 0.02f, $"tick {i}: it fell {lastZ - z:F3} m in one tick");
                lastZ = z;
                if (i == (int)(10.5f / Dt)) at10 = _w.GetComponentRO<HullFlooding>(wreck).Flooding;
            }
            Assert.Equal(1f, at10, 3);                                                        // full in its FloodSeconds
            Assert.InRange(lastZ, keelOnBed - 0.05f, keelOnBed + 0.05f);                     // on the bed
            var q = (Quaternion)_w.GetComponentRO<SimTransform>(wreck).Rotation;
            float roll = MathF.Atan2(2f * (q.W * q.X + q.Y * q.Z), 1f - 2f * (q.X * q.X + q.Y * q.Y)) * 180f / MathF.PI;
            Assert.InRange(MathF.Abs(roll), 8f, 12f);                                        // listing
            Assert.False(_w.HasComponent<HullFlooding>(sound));
            Assert.InRange(_w.GetComponentRO<SimTransform>(sound).Position.Z, 1.95f, 2.05f);
        }
    }
}
