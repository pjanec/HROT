using System;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> (vehicle appearance VA-S3, VA-3; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6b) — the light rule: discipline ×
    /// darkness × engine; road lights only when dark under Normal, the convoy marker under Convoy, nothing blacked out or with the engine off, an aircraft's nav and
    /// anti-collision whenever its engine runs (day too); written by the lights' owner only, on change, 0 B steady.
    /// </summary>
    public sealed class VehicleLightsTests : IDisposable
    {
        private const long Tank = 400, Heli = 401;
        private readonly EntityRepository _w = new();
        private readonly LightRuleSystem _sys = new();
        private double _t;

        public VehicleLightsTests()
        {
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<VehicleLights>();
            _w.RegisterComponent<HeatSource>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterEvent<LightsRequestEvent>();
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("Tank", Tank) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 1 } });
            db.Register(new TkbTemplate("Heli", Heli) { DisType = new DISEntityType { Kind = 1, Domain = 2, Category = 21 } });
            _w.SetSingletonManaged<ITkbDatabase>(db);
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0 });
        }

        public void Dispose() => _w.Dispose();

        private LightDto[] LightsOf(long type)
        {
            Assert.True(_w.GetSingletonManaged<ITkbDatabase>()!.TryGetByType(type, out var t));
            return VehicleLightsCatalog.Of(t);
        }

        private Entity Put(long type, HeatSourceState engine)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
            _w.AddComponent(e, new SimTransform());
            _w.AddComponent(e, HeatSource.Of(engine, (SimInstant)0.0, (SimInstant)0.0));
            return e;
        }

        private void Step(double s = 0.5)
        {
            _t += s;
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t });
            _sys.Execute(_w, (float)s);
            _w.Bus.SwapBuffers();   // a frame ends: this frame's requests are read once
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13411</c> — a searchlight is its crew's: by night lit and within a degree of what they point it at as the machine turns, kept by the light rule beside the nav lights; dark by day, blacked out, or once switched
        /// off; nothing is written while the aim holds, and a tank (no such lamp) is left alone. 🔴 Red-proofs (compiling): the darkness not asked ⇒ lit by day · the hull's turn not taken out ⇒ the beam swings with the nose ·
        /// the rule not keeping it ⇒ it goes out at the next step.
        /// </summary>
        [Fact]
        public void CE13411_TheCrewsSearchlight_ByNight_OnWhatTheyWatch()
        {
            _w.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
            var clock = _w.CreateEntity();
            _w.AddComponent(clock, Fdp.Toolkit.Weather.ScenarioClock.Default);
            void Clock(int hour) => _w.SetComponent(clock, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = new DateTime(2025, 6, 21, hour, 0, 0, DateTimeKind.Utc).Ticks });
            const uint Lamp = 0b1000u;
            var heli = Put(Heli, HeatSourceState.Running);
            var tank = Put(Tank, HeatSourceState.Running);
            var scene = new System.Numerics.Vector3(100f, 0f, 0f);
            uint On(Entity e) => _w.GetComponentRO<VehicleLights>(e).OnMask;
            void Stand(float x, float y, float z, float yawDeg)
                => _w.SetComponent(heli, new SimTransform { Position = new System.Numerics.Vector3(x, y, z), Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yawDeg * MathF.PI / 180f) });

            Clock(12); Stand(0f, 0f, 100f, 0f); Step();
            Assert.False(LightRuleSystem.Dark(_w, heli));
            Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, heli, scene);
            Assert.Equal(0b0011u, On(heli));   // not even for the moment before the rule looks
            Step();
            Assert.Equal(0b0011u, On(heli));   // noon

            Clock(0); Step();
            Assert.True(LightRuleSystem.Dark(_w, heli));
            Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, heli, scene);
            uint tankBefore = On(tank);
            Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, tank, scene);
            Assert.Equal(tankBefore, On(tank));
            Step(); Step();
            Assert.Equal(0b0011u | Lamp, On(heli));
            Assert.Equal(0f, _w.GetComponentRO<VehicleLights>(heli).SearchAz, 3);
            Assert.Equal(-MathF.PI / 4f, _w.GetComponentRO<VehicleLights>(heli).SearchEl, 3);

            Stand(100f, -100f, 100f, 30f);   // round the scene, which lies at 90° in the world, the nose at 30°
            Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, heli, scene);
            Assert.Equal(60f, _w.GetComponentRO<VehicleLights>(heli).SearchAz * 180f / MathF.PI, 1);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, heli, scene);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

            Fdp.Toolkit.Behavior.Searchlights.Off(_w, heli); Step();
            Assert.Equal(0b0011u, On(heli));
            Fdp.Toolkit.Behavior.Searchlights.PointAt(_w, heli, scene);
            _w.GetComponentRW<VehicleLights>(heli).Discipline = LightDiscipline.Blackout; Step();
            Assert.Equal(0u, On(heli));
        }

        /// <summary>
        /// ⭐ The rule, pure: an MBT's class lights (head 0, tail 1, brake 2, convoy 3) — head + tail only dark under Normal, the convoy marker only under Convoy, nothing
        /// blacked out / off / engine off, brake never stored; a helicopter's nav + anti-collision whenever its engine runs, day or night, never blacked out.
        /// 🔴 Red-proof: drop the darkness term ⇒ the day row lights the tank ⇒ red.
        /// </summary>
        [Fact]
        public void CE4670_TheLightRule_DisciplineTimesDarknessTimesEngine()
        {
            var tank = LightsOf(Tank);
            Assert.Equal(new[] { LightKind.Head, LightKind.Tail, LightKind.Brake, LightKind.Convoy }, Array.ConvertAll(tank, l => l.Kind));
            Assert.Equal(0b0011u, LightRuleSystem.MaskOf(tank, LightDiscipline.Normal, dark: true, engine: true));
            Assert.Equal(0u, LightRuleSystem.MaskOf(tank, LightDiscipline.Normal, dark: false, engine: true));
            Assert.Equal(0b1000u, LightRuleSystem.MaskOf(tank, LightDiscipline.Convoy, dark: true, engine: true));
            Assert.Equal(0u, LightRuleSystem.MaskOf(tank, LightDiscipline.Blackout, dark: true, engine: true));
            Assert.Equal(0u, LightRuleSystem.MaskOf(tank, LightDiscipline.Normal, dark: true, engine: false));

            var heli = LightsOf(Heli);
            Assert.Equal(0b0011u, LightRuleSystem.MaskOf(heli, LightDiscipline.Normal, dark: false, engine: true));   // nav + anti-collision, by day
            Assert.Equal(0u, LightRuleSystem.MaskOf(heli, LightDiscipline.Blackout, dark: true, engine: true));
        }

        /// <summary>
        /// ⭐ The system: a helicopter with its engine running gets its beacon on by day (added with its final value), stamped when it changes (engine off ⇒ dark);
        /// an authored Blackout holds; a helicopter whose lights another node owns is left alone; the steady frame allocates nothing.
        /// </summary>
        [Fact]
        public void CE4670_TheOwnerSwitchesThem_OnChangeOnly_AndAnAuthoredBlackoutHolds()
        {
            var heli = Put(Heli, HeatSourceState.Running);
            var dark = Put(Heli, HeatSourceState.Running);
            _w.AddComponent(dark, new VehicleLights { Discipline = LightDiscipline.Blackout });
            var remote = Put(Heli, HeatSourceState.Running);
            _w.AddComponent(remote, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            Step();
            Assert.Equal(0b0011u, _w.GetComponentRO<VehicleLights>(heli).OnMask);
            Assert.Equal(0u, _w.GetComponentRO<VehicleLights>(dark).OnMask);
            Assert.False(_w.HasComponent<VehicleLights>(remote));

            Step(); Step();
            Assert.Equal(0.5, _w.GetComponentRO<VehicleLights>(heli).Since);   // unchanged ⇒ not re-stamped
            _w.SetComponent(heli, HeatSource.Of(HeatSourceState.Off, (SimInstant)_t, (SimInstant)0.0));
            Step();
            Assert.Equal(0u, _w.GetComponentRO<VehicleLights>(heli).OnMask);
            Assert.Equal(_t, _w.GetComponentRO<VehicleLights>(heli).Since);

            for (int i = 0; i < 5; i++) Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private const long Ambulance = 402, Van = 403;

        /// <summary>A van's lights with and without the emergency service (its beacon group, id 9).</summary>
        private void RegisterEmergencyTypes()
        {
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<SimVelocity>();
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>()!;
            foreach (var (name, type, emergency) in new[] { ("Ambulance", Ambulance, true), ("Van", Van, false) })
            {
                var t = new TkbTemplate(name, type) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 1 } };
                t.AddDescriptor(new VehicleLightsDto { Lights = { new LightDto { Id = 9, Kind = LightKind.EmergencyBeacon, Socket = "light_emergency" } } });
                if (emergency) t.AddDescriptor(new EmergencyServiceDto { Service = EmergencyService.Ambulance });
                db.Register(t);
            }
        }

        /// <summary>
        /// ⭐ <c>CE-13444</c> (T-7; 📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.5) — the roof sign says FREE: lit while the taxi has no fare (cruising or going home), by day, engine off too; dark from its
        /// fare order until the fare is out; a taxi with no driver on duty shows nothing. 🔴 Red-proofs: the sign lit whatever the job ⇒ red · dark on the way home ⇒ red.
        /// </summary>
        [Fact]
        public void CE13444_TheTaxiSign_IsLitWhileItIsFree()
        {
            const long Taxi = 402;
            _w.RegisterComponent<Fdp.Toolkit.Civilians.TaxiJob>();
            var t = new TkbTemplate("Taxi", Taxi) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 1 } };
            t.AddDescriptor(new VehicleLightsDto { Lights = { new LightDto { Id = 10, Kind = LightKind.TaxiSign, Socket = "light_taxi" } } });
            ((TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>()!).Register(t);
            uint sign = 1u << Array.FindIndex(LightsOf(Taxi), l => l.Kind == LightKind.TaxiSign);
            var car = Put(Taxi, HeatSourceState.Off);
            bool Lit() { Step(); return (_w.GetComponentRO<VehicleLights>(car).OnMask & sign) != 0; }
            Assert.False(Lit());
            _w.AddComponent(car, new Fdp.Toolkit.Civilians.TaxiJob());
            foreach (var phase in Enum.GetValues<Fdp.Toolkit.Civilians.TaxiPhase>())
            {
                _w.SetComponent(car, new Fdp.Toolkit.Civilians.TaxiJob { Phase = phase });
                Assert.Equal(phase is Fdp.Toolkit.Civilians.TaxiPhase.Free or Fdp.Toolkit.Civilians.TaxiPhase.GoingHome, Lit());
            }
        }

        private Entity Drive(long type, RoadUse use, float speed)
        {
            var e = Put(type, HeatSourceState.Running);
            _w.AddComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1, Flags = NavigationConstants.WithRoadUse(0, use) });
            _w.AddComponent(e, new NavigationStatus { IntentId = 1, Result = NavigationResult.InProgress });
            _w.AddComponent(e, new SimVelocity { Linear = new System.Numerics.Vector3(speed, 0f, 0f) });
            return e;
        }

        /// <summary>
        /// ⭐⭐ CE-3936 — no flicker: a crew that put its beacon on (the SWITCH bit, as <c>EmergencyRunBehavior.SetBeacon</c> writes it) keeps it lit on every
        /// frame while it stands (stuck, on scene), silent; and the siren has hysteresis — it starts above <see cref="LightRuleSystem.SirenMovingMps"/>, keeps
        /// down to <see cref="LightRuleSystem.SirenKeepMps"/>, so a crawl in a jam does not wail on-off. the siren kept through a short stop mid-drive, quiet after
        /// <see cref="LightRuleSystem.SirenQuietAfterSeconds"/> standing (stuck). 🔴 Red-proof (compiles): the keep speed = the start speed ⇒
        /// the 0.4 m/s frame goes silent ⇒ red (and <c>SetBeacon</c> writing the beacon bit alone ⇒ the standing car goes dark next frame).
        /// </summary>
        [Fact]
        public void CE3936_ASwitchedBeacon_StaysLitWhileStanding_AndTheSirenHoldsThroughACrawl()
        {
            RegisterEmergencyTypes();
            var standing = Put(Ambulance, HeatSourceState.Idle);
            Step();
            var l = _w.GetComponentRO<VehicleLights>(standing);
            l.Emergency = (byte)(l.Emergency | VehicleLights.BeaconSwitchBit | VehicleLights.SirenSwitchBit | VehicleLights.BeaconBit);   // what SetBeacon writes (responding)
            _w.SetComponent(standing, l);
            for (int i = 0; i < 10; i++)
            {
                Step();
                var now = _w.GetComponentRO<VehicleLights>(standing);
                Assert.True(now.Beacon && !now.Siren, $"frame {i}: the switched beacon stays lit and silent while he stands");
            }

            var car = Drive(Ambulance, RoadUse.InTrafficPriority, 10f);
            void Speed(float mps) => _w.SetComponent(car, new SimVelocity { Linear = new System.Numerics.Vector3(mps, 0f, 0f) });
            Step(); Assert.True(_w.GetComponentRO<VehicleLights>(car).Siren);          // driving to the incident: the siren
            Speed(0.4f); Step(); Assert.True(_w.GetComponentRO<VehicleLights>(car).Siren);   // a crawl keeps it
            Speed(0.1f); Step(); Assert.True(_w.GetComponentRO<VehicleLights>(car).Siren);  // a short stop mid-drive (pulling out, a red light) keeps it
            Step(4.0); Assert.True(_w.GetComponentRO<VehicleLights>(car).Siren);
            Step(5.0); Assert.False(_w.GetComponentRO<VehicleLights>(car).Siren);             // standing 8 s +: stuck, beacon only
            Assert.True(_w.GetComponentRO<VehicleLights>(car).Beacon);
            Speed(0.4f); Step(); Assert.False(_w.GetComponentRO<VehicleLights>(car).Siren);  // a creep does not start it again
            Speed(5f); Step(); Assert.True(_w.GetComponentRO<VehicleLights>(car).Siren);   // really driving again

            // a crew RESPONDING without a priority move (the police car to its stand: StronglyPrefer) sounds its siren while it moves — its siren switch
            var toStand = Drive(Ambulance, RoadUse.StronglyPrefer, 8f);
            Step(); Assert.False(_w.GetComponentRO<VehicleLights>(toStand).Siren);             // not responding: no siren
            var r = _w.GetComponentRO<VehicleLights>(toStand);
            r.Emergency = (byte)(r.Emergency | VehicleLights.BeaconSwitchBit | VehicleLights.SirenSwitchBit | VehicleLights.BeaconBit);
            _w.SetComponent(toStand, r);
            Step(); Assert.True(_w.GetComponentRO<VehicleLights>(toStand).Siren && _w.GetComponentRO<VehicleLights>(toStand).Beacon);
        }

        /// <summary>
        /// ⭐ CE-13297 (§6g) — beacon = switched on OR driving with priority; siren = that AND moving with priority; only an emergency-service type; a blackout
        /// shows nothing and keeps the switch; the steady frame allocates nothing. 🔴 Red-proofs: the moving test dropped ⇒ the stopped one sounds; the service
        /// test dropped ⇒ the plain van flashes.
        /// </summary>
        [Fact]
        public void CE13297_TheBeaconAndSiren_SwitchOrPriorityDrive_EmergencyTypesOnly()
        {
            RegisterEmergencyTypes();
            var moving = Drive(Ambulance, RoadUse.InTrafficPriority, 10f);
            var stopped = Drive(Ambulance, RoadUse.InTrafficPriority, 0f);
            var normal = Drive(Ambulance, RoadUse.InTraffic, 10f);
            var parked = Put(Ambulance, HeatSourceState.Off);
            var plain = Drive(Van, RoadUse.InTrafficPriority, 10f);
            Step();

            var tank = LightsOf(Ambulance);
            uint beaconBit = 1u << Array.FindIndex(tank, l => l.Kind == LightKind.EmergencyBeacon);
            var m = _w.GetComponentRO<VehicleLights>(moving);
            Assert.True(m.Beacon && m.Siren && (m.OnMask & beaconBit) != 0);
            var s = _w.GetComponentRO<VehicleLights>(stopped);
            Assert.True(s.Beacon && !s.Siren);
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(normal).Emergency);
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(parked).Emergency);
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(plain).Emergency);

            // the crew's switch: at once, engine off too; a plain van ignores it
            Assert.True(VehicleRequests.SwitchBeacon(_w, parked, on: true));
            VehicleRequests.SwitchBeacon(_w, plain, on: true);
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);
            _w.Bus.SwapBuffers();
            var p = _w.GetComponentRO<VehicleLights>(parked);
            Assert.True(p.Beacon && !p.Siren && (p.OnMask & beaconBit) != 0);
            Assert.Equal(LightDiscipline.Normal, p.Discipline);
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(plain).Emergency);

            // the drive ends: the priority beacon and siren go out, the switched one stays
            _w.SetComponent(moving, new NavigationStatus { IntentId = 1, Result = NavigationResult.Arrived });
            Step();
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(moving).Emergency);
            Assert.True(_w.GetComponentRO<VehicleLights>(parked).Beacon);

            VehicleRequests.SwitchLights(_w, parked, LightDiscipline.Blackout);
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);
            _w.Bus.SwapBuffers();
            Assert.False(_w.GetComponentRO<VehicleLights>(parked).Beacon);
            VehicleRequests.SwitchLights(_w, parked, LightDiscipline.Normal);
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);
            _w.Bus.SwapBuffers();
            Assert.True(_w.GetComponentRO<VehicleLights>(parked).Beacon);   // the switch was kept
            VehicleRequests.SwitchBeacon(_w, parked, on: false);
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);
            _w.Bus.SwapBuffers();
            Assert.Equal((byte)0, _w.GetComponentRO<VehicleLights>(parked).Emergency);

            for (int i = 0; i < 5; i++) Step();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Step();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐ VA-3 — a station's light switch (a request to the lights owner): the discipline is set and the mask follows the rule AT ONCE (not at the next
        /// half-second step); a helicopter running by day blacked out goes dark, back to Normal its nav + anti-collision come on; one never seen gets the component
        /// with its final value; a vehicle whose lights another node owns is left to it.
        /// 🔴 Red-proof: apply the switch without re-evaluating the mask ⇒ the blacked-out helicopter keeps its lights until the next step ⇒ red.
        /// </summary>
        [Fact]
        public void CE4670_AStationsSwitch_SetsTheDiscipline_AndTheMaskFollowsAtOnce()
        {
            var heli = Put(Heli, HeatSourceState.Running);
            Step();
            Assert.Equal(0b0011u, _w.GetComponentRO<VehicleLights>(heli).OnMask);   // nav + anti-collision by day

            Assert.True(VehicleRequests.SwitchLights(_w, heli, LightDiscipline.Blackout));
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);                                                    // same instant: no rule step
            _w.Bus.SwapBuffers();
            Assert.Equal(LightDiscipline.Blackout, _w.GetComponentRO<VehicleLights>(heli).Discipline);
            Assert.Equal(0u, _w.GetComponentRO<VehicleLights>(heli).OnMask);
            Assert.Equal(_t, _w.GetComponentRO<VehicleLights>(heli).Since);
            for (int i = 0; i < 4; i++) Step();
            Assert.Equal(0u, _w.GetComponentRO<VehicleLights>(heli).OnMask);         // the rule keeps it

            VehicleRequests.SwitchLights(_w, heli, LightDiscipline.Normal);
            var fresh = Put(Heli, HeatSourceState.Running);
            VehicleRequests.SwitchLights(_w, fresh, LightDiscipline.Off);
            var theirs = Put(Heli, HeatSourceState.Running);
            _w.AddComponent(theirs, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            VehicleRequests.SwitchLights(_w, theirs, LightDiscipline.Blackout);
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0f);
            _w.Bus.SwapBuffers();
            Assert.Equal(0b0011u, _w.GetComponentRO<VehicleLights>(heli).OnMask);
            Assert.Equal(LightDiscipline.Off, _w.GetComponentRO<VehicleLights>(fresh).Discipline);
            Assert.Equal(0u, _w.GetComponentRO<VehicleLights>(fresh).OnMask);
            Assert.False(_w.HasComponent<VehicleLights>(theirs));
            Assert.Equal(3L, _sys.Requests);
        }
    }
}
