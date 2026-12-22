using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ SD-S2b (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-108) — <see cref="DroneBattery"/>, the drone's ONE battery: a drone type gets it FULL at
    /// creation (a helicopter does not; an authored charge is kept), <see cref="DroneBatterySystem"/> drains it ONLY while airborne by dt ÷ endurance, never below 0,
    /// nothing on a frame that does not advance (pause), only the batteries this node owns when gated, and a steady frame allocates nothing.
    /// </summary>
    public sealed class DroneBatterySystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const float Dt = 1f / 60f;

        public DroneBatterySystemTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<FlightParams>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<PhysicsCollider>();
            _w.RegisterComponent<DroneBattery>();
        }

        public void Dispose() => _w.Dispose();

        private static DISEntityType Dis(byte kind, byte domain, byte category) => new() { Kind = kind, Domain = domain, Category = category };

        private Entity Drone(float endurance, float z = 50f, byte airborne = 1, float charge = 1f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(0f, 0f, z), Rotation = Quaternion.Identity });
            _w.AddComponent(e, FlightParams.From(new FlightParamsDto { EnduranceSeconds = endurance }));
            _w.AddComponent(e, new FlightState { Airborne = airborne });
            _w.AddComponent(e, new DroneBattery { Remaining01 = charge });
            return e;
        }

        private float Charge(Entity e) => _w.GetComponentRO<DroneBattery>(e).Remaining01;

        /// <summary>
        /// The flight translator gives a DRONE type (SISO's unmanned air category, 1.2.*.50, with an endurance) its battery, full; a helicopter (1.2.*.20, a 7 200 s
        /// endurance) gets none; a battery already authored on the entity (a scenario's 3 %) is kept. 🔴 Red-proof (compiles): the translator's line dropped ⇒ no battery ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2b_ADroneTypeStartsFull_AHelicopterHasNone_AnAuthoredChargeIsKept()
        {
            var t = new FlightTkbTranslator();
            Assert.Contains(typeof(DroneBattery), t.GetProducedComponents());
            var drone = new TkbTemplate("drone", 9501) { DisType = Dis(1, 2, 50) };
            drone.AddDescriptor(new FlightParamsDto { EnduranceSeconds = 1800f });
            var heli = new TkbTemplate("helicopter", 9502) { DisType = Dis(1, 2, 20) };
            heli.AddDescriptor(new FlightParamsDto { EnduranceSeconds = 7200f });

            var d = _w.CreateEntity();
            t.Inject(_w, d, drone);
            Assert.Equal(1f, Charge(d));
            var h = _w.CreateEntity();
            t.Inject(_w, h, heli);
            Assert.False(_w.HasComponent<DroneBattery>(h));
            var authored = _w.CreateEntity();
            _w.AddComponent(authored, new DroneBattery { Remaining01 = 0.03f });
            t.Inject(_w, authored, drone);
            Assert.Equal(0.03f, Charge(authored));

            Assert.True(DroneBatteries.IsUnmannedAir(Dis(1, 2, 50)));
            Assert.False(DroneBatteries.IsUnmannedAir(Dis(1, 1, 50)));                // a land vehicle of category 50 is no drone
            Assert.False(DroneBatteries.IsBatteryDrone(Dis(1, 2, 50), new FlightParamsDto { EnduranceSeconds = 0f }));
        }

        /// <summary>
        /// ⭐⭐ It drains only while AIRBORNE — dt ÷ endurance a frame (60 s of a 600 s battery = 10 %) — a drone on the ground keeps its charge, and an empty one stays at 0 (never
        /// below). 🔴 Red-proof (compiles): the airborne check dropped ⇒ the grounded drone drains ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2b_ItDrainsOnlyWhileAirborne_ByDtOverEndurance_NeverBelowZero()
        {
            var flying = Drone(600f);
            var landed = Drone(600f, z: 0f, airborne: 0);
            var nearlyEmpty = Drone(600f, charge: 0.001f);
            var sys = new DroneBatterySystem();
            for (int i = 0; i < 60 * 60; i++) sys.Execute(_w, Dt);
            Assert.Equal(0.9f, Charge(flying), 3);
            Assert.Equal(1f, Charge(landed));
            Assert.Equal(0f, Charge(nearlyEmpty));
            Assert.True(DroneBatteries.Empty(_w, nearlyEmpty));
            Assert.False(DroneBatteries.Empty(_w, flying));
            Assert.Equal(1f, DroneBatteries.Remaining(_w, _w.CreateEntity()));         // no battery: never empty
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6016</c> (devices §3.13h LS-3) — the scenario's ENDURANCE SCALE on the World Environment, acting in the ONE writer: 60 s of a 600 s battery drains 10 % unscaled; at scale 0.5 the
        /// endurance is 300 s ⇒ 20 %; at 0.1 ⇒ 100 % in 60 s (empty exactly at 600 × 0.1 = 60 s); a field ≤ 0 is the TKB's. 🔴 Red-proof (compiles): the scale dropped from <c>Drain</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE6016_TheEnduranceScale_ShortensTheFlight_TheTkbIsTheDefault()
        {
            _w.RegisterComponent<Fdp.Toolkit.Combat.LethalitySettings>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Combat.LethalitySettings { DroneEnduranceScale = 0f });
            var sys = new DroneBatterySystem();
            float After(float scale)
            {
                _w.SetComponent(env, new Fdp.Toolkit.Combat.LethalitySettings { DroneEnduranceScale = scale });
                var d = Drone(600f);
                for (int i = 0; i < 60 * 60; i++) sys.Execute(_w, Dt);
                return Charge(d);
            }
            Assert.Equal(0.9f, After(0f), 3);      // ≤ 0 ⇒ the TKB's 600 s
            Assert.Equal(0.8f, After(0.5f), 3);
            Assert.Equal(0f, After(0.1f), 3);      // empty at 600 × 0.1 = 60 s
            Assert.Equal(0.9f, After(1f), 3);
        }

        /// <summary>⭐ <c>CE-6016</c> — the reader: ≤ 0 or no component is 1, the first component's value otherwise; and a steady read allocates NOTHING (R-2084).</summary>
        [Fact]
        public void CE6016_TheScalesReader_DefaultsToOne_AndAllocatesNothing()
        {
            Assert.Equal(1f, Fdp.Toolkit.Combat.LethalityScales.Endurance(_w));           // the type is not even registered
            _w.RegisterComponent<Fdp.Toolkit.Combat.LethalitySettings>();
            Assert.Equal(1f, Fdp.Toolkit.Combat.LethalityScales.Armour(_w));              // registered, no entity
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Combat.LethalitySettings { DroneEnduranceScale = 0.25f, ArmourScale = -3f });
            Assert.Equal((0.25f, 1f), (Fdp.Toolkit.Combat.LethalityScales.Endurance(_w), Fdp.Toolkit.Combat.LethalityScales.Armour(_w)));
            float sink = 0;
            for (int i = 0; i < 10; i++) sink += Fdp.Toolkit.Combat.LethalityScales.Endurance(_w);   // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) sink += Fdp.Toolkit.Combat.LethalityScales.Endurance(_w) + Fdp.Toolkit.Combat.LethalityScales.Armour(_w);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sink > 0);
        }

        /// <summary>
        /// ⭐⭐ Frozen in pause (🔒 user `2026-11-27`: "drone battery must freeze"): the system is <see cref="TickPolicy.WhenTimeAdvances"/> — off a frame that does not advance —
        /// and a dt of 0 moves nothing even if it is called. Gated on authority, a battery this node does not own is left alone.
        /// 🔴 Red-proof (compiles): the attribute removed ⇒ red.
        /// </summary>
        [Fact]
        public void SDS2b_ItIsFrozenInPause_AndDrainsOnlyTheBatteriesThisNodeOwns()
        {
            var attr = (TickModeAttribute?)Attribute.GetCustomAttribute(typeof(DroneBatterySystem), typeof(TickModeAttribute));
            Assert.NotNull(attr);
            Assert.Equal(TickPolicy.WhenTimeAdvances, attr!.Policy);
            var flying = Drone(600f);
            var sys = new DroneBatterySystem();
            for (int i = 0; i < 600; i++) sys.Execute(_w, 0f);
            Assert.Equal(1f, Charge(flying));

            var gated = new DroneBatterySystem(gateOnAuthority: true);
            _w.SetAuthority<DroneBattery>(flying, false);
            gated.Execute(_w, 10f);
            Assert.Equal(1f, Charge(flying));
            _w.SetAuthority<DroneBattery>(flying, true);
            gated.Execute(_w, 60f);
            Assert.Equal(0.9f, Charge(flying), 4);
        }

        /// <summary>⛔ R-2084 — a steady frame (drones flying, one landed, one empty) allocates nothing. 🔴 Red-proof: the query built per frame ⇒ bytes &gt; 0.</summary>
        [Fact]
        public void SDS2b_ASteadyFrame_AllocatesNothing()
        {
            for (int i = 0; i < 8; i++) Drone(600f);
            Drone(600f, z: 0f, airborne: 0);
            Drone(600f, charge: 0f);
            var sys = new DroneBatterySystem();
            for (int i = 0; i < 5; i++) sys.Execute(_w, Dt);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 500; i++) sys.Execute(_w, Dt);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13068</c> (Combat_Ugv UG-4) — a GROUND robot type (no flight, <c>Gen.Battery</c> 4 h, flown from a station) gets the drone's battery (full), its radio
        /// (lost until the motion node models it) and its station telemetry at creation; its battery drains on TIME, on the ground, by dt ÷ endurance, through the
        /// SAME system; a destroyed one does not; a flyer with a <c>Gen.Battery</c> is left to its flight's rule. 🔴 Red-proof: the ground drain dropped ⇒ it stays full ⇒ red.
        /// </summary>
        [Fact]
        public void CE13068_AGroundRobot_GetsTheDronesBatteryAndRadio_AndDrainsOnTime()
        {
            _w.RegisterComponent<RadioLink>();
            _w.RegisterComponent<DroneLink>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var robot = new TkbTemplate("robot", 9601);
            robot.AddDescriptor(new BatteryDto { EnduranceSeconds = 1000f });
            robot.AddDescriptor(new RemoteLinkDto { RangeM = 3000f });
            db.Register(robot);
            _w.SetSingletonManaged<ITkbDatabase>(db);
            var t = new GroundBatteryTkbTranslator();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9601 });
            t.Inject(_w, e, robot);
            Assert.Equal(1f, Charge(e));
            Assert.Equal((byte)1, _w.GetComponentRO<RadioLink>(e).Lost);
            Assert.True(_w.HasComponent<DroneLink>(e));
            var sys = new DroneBatterySystem();
            sys.Execute(_w, 100f);
            Assert.Equal(0.9f, Charge(e), 4);   // on the ground, on time
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 200f });
            sys.Execute(_w, 100f);
            Assert.Equal(0.9f, Charge(e), 4);   // destroyed: left as it is
            // a flyer's Gen.Battery is not this translator's
            var flyer = new TkbTemplate("flyer", 9602);
            flyer.AddDescriptor(new BatteryDto()); flyer.AddDescriptor(new FlightParamsDto());
            var f = _w.CreateEntity();
            t.Inject(_w, f, flyer);
            Assert.False(_w.HasComponent<DroneBattery>(f));
        }
    }
}
