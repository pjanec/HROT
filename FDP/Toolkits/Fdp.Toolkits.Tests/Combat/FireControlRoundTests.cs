using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-85 / D-88 / D-95 / D-96 / D-99, sec 3.13g D-177) - the MUSCLE's half of the fire-control unit:
    /// the one resolver of a weapon's device (<see cref="FireControls.Of"/>), the launch that is the device's BY SEQ ECHO (<see cref="FireControls.ClaimLaunch"/>), the command round that
    /// flies the DEVICE's sight line (<see cref="GuidedRoundSystem"/>: not the gunner's eye onto the target; lost - NO LOCK - when the device is off or the line to the round is blocked),
    /// and the flight's end (<see cref="GuidedFlightSystem"/>). The device's own procedure is <c>FireControlUnitTests</c> (Hrot.SimHost.Tests).
    /// </summary>
    public sealed class FireControlRoundTests : IDisposable
    {
        private const float Dt = 1f / 60f;
        private readonly EntityRepository _w = new();
        private readonly GuidedRoundSystem _sys = new();

        public FireControlRoundTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<BallisticProjectile>();
            _w.RegisterComponent<GuidedRound>();
            _w.RegisterComponent<PhysicsCollider>();
            _w.RegisterComponent<FireControl>();
            _w.RegisterComponent<GuidedFlight>();
            _w.RegisterComponent<PassengerBuffer>();
            _w.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Unit(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            return e;
        }

        private Entity Device(Vector3 origin, Vector3 dir, uint launchSeq = 0)
        {
            var d = _w.CreateEntity();
            _w.AddComponent(d, new FireControl { GuideOrigin = origin, GuideDir = dir, LaunchSeq = launchSeq });
            return d;
        }

        /// <summary>A weapon whose station seat 2 holds <paramref name="device"/> (what <c>DeviceTkbTranslator</c> + the boarding make).</summary>
        private Entity Weapon(Entity device)
        {
            var weapon = Unit(Vector3.Zero);
            _w.AddComponent(weapon, new GuidedFlight());   // SD-S4b - the flight is the WEAPON's (the muscle writes it there)
            var seats = new PassengerBuffer();
            seats.Passengers[2] = device;
            seats.Count = 1;
            _w.AddComponent(weapon, seats);
            return weapon;
        }

        private Entity Round(Vector3 at, Vector3 velocity, GuidedRound g)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity { Linear = velocity });
            _w.AddComponent(e, new BallisticProjectile { PreviousPosition = at });
            g.SpeedMps = velocity.Length();
            _w.AddComponent(e, g);
            return e;
        }

        private void Step(Entity round)
        {
            _sys.Execute(_w, Dt);
            ref var tf = ref _w.GetComponentRW<SimTransform>(round);
            tf.Position += _w.GetComponentRO<SimVelocity>(round).Linear * Dt;
        }

        /// <summary>
        /// D-96 - a COMMAND round launched through a device flies the DEVICE's sight line, never the target's: it starts 20 m off the line, closes onto it and stays, while the
        /// target stands 90 m off it (the AI line would have bent the round onto the target).
        /// Red-proof (compiles): the device branch in <c>GuidedRoundSystem.Steer</c> removed => the round flies eye -> the target's middle => ends ~90 m off the device's line => red.
        /// </summary>
        [Fact]
        public void SDS4_ACommandRoundWithADevice_FliesTheDevicesSightLine_NotTheTargets()
        {
            var gunner = Unit(Vector3.Zero);
            var target = Unit(new Vector3(600, 90, 0));
            var device = Device(new Vector3(0, 0, 1.6f), Vector3.UnitX);
            var round = Round(new Vector3(5, 20, 1.6f), new Vector3(200, 0, 0),
                new GuidedRound { Guidance = GuidanceKind.Command, Target = target, Gunner = gunner, Device = device });
            for (int f = 0; f < 150; f++) Step(round);   // 2.5 s
            var pos = _w.GetComponentRO<SimTransform>(round).Position;
            Assert.InRange(MathF.Abs(pos.Y), 0f, 2f);
            Assert.True(pos.X > 400f, $"flew on down the range, x {pos.X}");
            Assert.Equal(GuidedPhase.Cruise, _w.GetComponentRO<GuidedRound>(round).Phase);

            // the operator swings the sight 5 degrees left: the round follows the new line (SACLOS by hand)
            _w.SetComponent(device, new FireControl { GuideOrigin = new Vector3(0, 0, 1.6f), GuideDir = Vector3.Normalize(new Vector3(MathF.Cos(0.0873f), MathF.Sin(0.0873f), 0f)) });
            for (int f = 0; f < 120; f++) Step(round);
            pos = _w.GetComponentRO<SimTransform>(round).Position;
            float offLine = MathF.Abs(pos.Y - pos.X * MathF.Tan(0.0873f));
            Assert.True(offLine < 3f, $"{offLine:0.0} m off the swung line at {pos}");
        }

        /// <summary>
        /// D-177 - NO LOCK: a device round whose device has no sight line (POWER off writes none) or whose sight line to the ROUND is blocked is lost - the round flies on straight and
        /// the device's flight says <see cref="GuidedFlightState.NoLock"/>.
        /// Red-proof (compiles): <c>MarkFlight</c> dropped from the device branch => the state stays Line => red.
        /// </summary>
        [Fact]
        public void SDS4_ADeviceRound_IsLost_WhenTheDeviceIsOffOrTheSightToTheRoundIsBlocked()
        {
            var gunner = Unit(Vector3.Zero);   // the weapon: its flight
            _w.AddComponent(gunner, new GuidedFlight { LaunchSeq = 1, Live = 1, State = GuidedFlightState.Line });
            var device = Device(new Vector3(0, 0, 1.6f), Vector3.UnitX);
            var round = Round(new Vector3(5, 0, 1.6f), new Vector3(200, 0, 0), new GuidedRound { Guidance = GuidanceKind.Command, Gunner = gunner, Device = device });
            for (int f = 0; f < 30; f++) Step(round);
            Assert.Equal(GuidedPhase.Cruise, _w.GetComponentRO<GuidedRound>(round).Phase);
            Assert.Equal(GuidedFlightState.Line, _w.GetComponentRO<GuidedFlight>(gunner).State);

            _w.SetComponent(device, new FireControl());   // switched off: no line
            Step(round);
            Assert.Equal(GuidedPhase.Lost, _w.GetComponentRO<GuidedRound>(round).Phase);
            Assert.Equal(GuidedFlightState.NoLock, _w.GetComponentRO<GuidedFlight>(gunner).State);
            Assert.Equal(new Vector3(200, 0, 0), _w.GetComponentRO<SimVelocity>(round).Linear);   // flies on straight

            // a wall between the device and the round
            var gunner2 = Unit(Vector3.Zero);
            _w.AddComponent(gunner2, new GuidedFlight { LaunchSeq = 1, Live = 1, State = GuidedFlightState.Line });
            var device2 = Device(new Vector3(0, 0, 1.6f), Vector3.UnitX);
            var blind = Round(new Vector3(5, 0, 1.6f), new Vector3(200, 0, 0), new GuidedRound { Guidance = GuidanceKind.Command, Gunner = gunner2, Device = device2 });
            _w.SetSingletonManaged(TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 6, "thickness": 0.5 }, "geometry": { "type": "LineString", "coordinates": [[100,-200],[100,300]] } } ] }
            """));
            for (int f = 0; f < 60; f++) Step(blind);
            Assert.Equal(GuidedPhase.Lost, _w.GetComponentRO<GuidedRound>(blind).Phase);
            Assert.Equal(GuidedFlightState.NoLock, _w.GetComponentRO<GuidedFlight>(gunner2).State);
        }

        /// <summary>
        /// D-95 - THE LAUNCH IS THE DEVICE'S BY SEQ ECHO: a weapon's device (in its station seat) whose <c>LaunchSeq</c> is past the flight it last echoed claims the round just born
        /// - the flight is written on the device (the echo, the round, live, how it flies) - once; an AI shot (no seq moved) and a weapon with no device claim nothing and fly today's line.
        /// Red-proof (compiles): the seq comparison dropped (always claim) => the second shot claims too => red.
        /// </summary>
        [Fact]
        public void SDS4_TheLaunch_IsTheDevices_BySeqEcho_OnceAndOnlyForItsDevice()
        {
            var device = Device(new Vector3(0, 0, 1.6f), Vector3.UnitX);
            var weapon = Weapon(device);
            Assert.Equal(device, FireControls.Of(_w, weapon));
            Assert.True(FireControls.Of(_w, Unit(Vector3.Zero)).IsNull);   // a weapon with no device
            var r1 = _w.CreateEntity(); var r2 = _w.CreateEntity(); var r3 = _w.CreateEntity();

            Assert.True(FireControls.ClaimLaunch(_w, weapon, r1, GuidanceKind.Command, Entity.Null, 0).IsNull, "an AI shot: the order names no device");
            Assert.True(FireControls.ClaimLaunch(_w, weapon, r1, GuidanceKind.Command, device, 0).IsNull, "a device that moved no seq");
            Assert.Equal(device, FireControls.ClaimLaunch(_w, weapon, r2, GuidanceKind.Command, device, 1));   // the order named the device and the seq it acted on
            var flight = _w.GetComponentRO<GuidedFlight>(weapon);   // SD-S4b: the flight is written on the WEAPON
            Assert.Equal(1u, flight.LaunchSeq);
            Assert.Equal(r2, flight.Round);
            Assert.Equal(1, flight.Live);
            Assert.Equal(GuidedFlightState.Line, flight.State);
            Assert.True(FireControls.ClaimLaunch(_w, weapon, r3, GuidanceKind.Command, device, 1).IsNull, "claimed once: the same seq is not claimed twice");
            Assert.True(FireControls.ClaimLaunch(_w, Unit(Vector3.Zero), r3, GuidanceKind.Command, device, 2).IsNull, "a unit with no flight claims nothing");
            Assert.Equal(device, FireControls.ClaimLaunch(_w, weapon, r3, GuidanceKind.Command, device, 2));   // the next press claims
        }

        /// <summary>
        /// SD-S4b (cluster-correct) - where the device's sight line is against the round's heading is computed WHERE THE ROUND IS (<see cref="FireControls.AimOffset10"/>, tenths of a degree, left / down negative) and
        /// written on the weapon's flight by the round system: the brain never reads a round. A flying round with a device line 5 degrees LEFT of its heading writes about -50.
        /// Red-proof (compiles): <c>NoteAim</c> dropped from the device branch => the flight keeps 0 => red.
        /// </summary>
        [Fact]
        public void SDS4b_TheRoundSystem_WritesTheSightLinesOffsetOnTheWeaponsFlight()
        {
            Assert.True(FireControls.AimOffset10(Vector3.UnitX, Vector3.Normalize(new Vector3(MathF.Cos(0.0873f), MathF.Sin(0.0873f), 0f)), out short b, out short e));
            Assert.InRange(b, (short)-51, (short)-49);   // 5 degrees counter-clockwise (left) of the heading: negative
            Assert.Equal(0, e);
            Assert.True(FireControls.AimOffset10(Vector3.UnitX, Vector3.Normalize(new Vector3(1f, 0f, 0.0349f)), out _, out e));
            Assert.InRange(e, (short)19, (short)21);     // 2 degrees up
            Assert.False(FireControls.AimOffset10(Vector3.Zero, Vector3.UnitX, out _, out _));

            var weapon = Weapon(Device(Vector3.Zero, Vector3.UnitX));
            var device = Device(new Vector3(0, 0, 1.6f), Vector3.Normalize(new Vector3(MathF.Cos(0.0873f), MathF.Sin(0.0873f), 0f)));
            Round(new Vector3(5, 0, 1.6f), new Vector3(200, 0, 0), new GuidedRound { Guidance = GuidanceKind.Command, Gunner = weapon, Device = device });
            _sys.Execute(_w, Dt);
            Assert.InRange(_w.GetComponentRO<GuidedFlight>(weapon).AimBearing10, (short)-60, (short)-30);
        }

        /// <summary>
        /// D-99 - the flight ends when its round is gone (a hit, the lifetime): <see cref="GuidedFlight.Live"/> goes to 0 and the state to Ended; a live round leaves it alone; steady
        /// frames allocate nothing.
        /// Red-proof (compiles): <c>GuidedFlightSystem</c> not registered / its alive test inverted => Live never clears => red.
        /// </summary>
        [Fact]
        public void SDS4_TheFlight_EndsWhenItsRoundIsGone_AndAllocatesNothing()
        {
            var device = Weapon(Device(Vector3.Zero, Vector3.UnitX));   // the weapon carrying the flight
            var round = _w.CreateEntity();
            _w.SetComponent(device, new GuidedFlight { LaunchSeq = 1, Round = round, Live = 1, State = GuidedFlightState.Line });
            var sys = new GuidedFlightSystem();
            for (int i = 0; i < 20; i++) sys.Execute(_w, Dt);
            Assert.Equal(1, _w.GetComponentRO<GuidedFlight>(device).Live);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) sys.Execute(_w, Dt);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            _w.DestroyEntity(round);
            sys.Execute(_w, Dt);
            var flight = _w.GetComponentRO<GuidedFlight>(device);
            Assert.Equal(0, flight.Live);
            Assert.Equal(GuidedFlightState.Ended, flight.State);
        }

        /// <summary>
        /// SD-S4b (D-80 / D-96) - a COMMAND round riding a ROTATING sight line (a trainee tracking a tank crossing at 10 m/s 700 m away) matches the line's angular sweep and arrives within 1 m of the crosshair at 700 m.
        /// Red-proof (compiles): <c>SightRate</c> dropped from <c>GuidedRoundSystem.Steer</c> => pure lookahead lags v_target * 0.5 s = 5.0 m behind the tank => red.
        /// </summary>
        [Fact]
        public void SDS4b_ACommandRoundWithADevice_RidesARotatingSightLine_WithoutLaggingBehindACrossingTarget()
        {
            var gunner = Unit(Vector3.Zero);
            var origin = new Vector3(0f, 0f, 1f);
            Vector3 TankAt(float t) => new(700f, -100f + 10f * t, 1f);
            var s0 = Vector3.Normalize(TankAt(0f) - origin);
            var device = Device(origin, s0);
            var round = Round(origin + s0 * 0.7f, s0 * 280f, new GuidedRound { Guidance = GuidanceKind.Command, Gunner = gunner, Device = device });
            float t = 0f;
            while (_w.GetComponentRO<SimTransform>(round).Position.X < 700f && t < 4f)
            {
                t += Dt;
                var sight = Vector3.Normalize(TankAt(t) - origin);
                _w.SetComponent(device, new FireControl { GuideOrigin = origin, GuideDir = sight });
                Step(round);
            }
            var pos = _w.GetComponentRO<SimTransform>(round).Position;
            var tank = TankAt(t);
            Assert.InRange(MathF.Abs(pos.Y - tank.Y), 0f, 1.2f);
        }

        /// <summary>
        /// SD-S4b (D-81 / D-97) - a MANUAL (MCLOS) round claimed by a device starts in <see cref="GuidedFlightState.Stick"/>, flies straight with the stick neutral (ignoring <c>Target</c>), turns clockwise / up at
        /// <c>Steer * TurnRateDegPerSec</c> when deflected, and goes <see cref="GuidedPhase.Lost"/> (<see cref="GuidedFlightState.NoLock"/>) when the device switches off.
        /// Red-proof (compiles): the <c>GuidanceKind.Manual</c> branch removed => the round homes on <c>Target</c> instead of turning by the stick => red.
        /// </summary>
        [Fact]
        public void SDS4b_AManualRound_TurnsByTheDevicesStickAtItsTurnRate_IgnoresTarget_AndGoesLostWhenOff()
        {
            var device = Device(new Vector3(0f, 0f, 1.6f), Vector3.UnitX, launchSeq: 1);
            var weapon = Weapon(device);
            var target = Unit(new Vector3(400f, 90f, 1.6f));   // 90 m left: a seeker or AI line would pull +Y
            var round = Round(new Vector3(1f, 0f, 1.6f), new Vector3(115f, 0f, 0f),
                new GuidedRound { Guidance = GuidanceKind.Manual, Target = target, Gunner = weapon, TurnRateDegPerSec = 30f });
            Assert.Equal(device, FireControls.ClaimLaunch(_w, weapon, round, GuidanceKind.Manual, device, 1));
            _w.GetComponentRW<GuidedRound>(round).Device = device;
            Assert.Equal(GuidedFlightState.Stick, _w.GetComponentRO<GuidedFlight>(weapon).State);

            // 1 s neutral stick: straight along +X, ignoring Target at +90 Y
            for (int f = 0; f < 60; f++) Step(round);
            Assert.Equal(0f, _w.GetComponentRO<SimTransform>(round).Position.Y, 3);

            // 1 s half right stick (+0.5 * 30 deg/s = 15 deg clockwise -> -Y) and 0.2 up (+6 deg -> +Z)
            _w.SetComponent(device, new FireControl { GuideOrigin = new Vector3(0f, 0f, 1.6f), GuideDir = Vector3.UnitX, Steer0 = 0.5f, Steer1 = 0.2f });
            for (int f = 0; f < 60; f++) Step(round);
            var vel = _w.GetComponentRO<SimVelocity>(round).Linear;
            float azDeg = MathF.Atan2(vel.Y, vel.X) * 180f / MathF.PI;
            float elDeg = MathF.Asin(vel.Z / vel.Length()) * 180f / MathF.PI;
            Assert.InRange(azDeg, -15.3f, -14.7f);
            Assert.InRange(elDeg, 5.8f, 6.2f);

            // device switched off: round goes Lost / NoLock and holds its last velocity
            var heldVel = vel;
            _w.SetComponent(device, new FireControl());
            Step(round);
            Assert.Equal(GuidedPhase.Lost, _w.GetComponentRO<GuidedRound>(round).Phase);
            Assert.Equal(GuidedFlightState.NoLock, _w.GetComponentRO<GuidedFlight>(weapon).State);
            Assert.Equal(heldVel, _w.GetComponentRO<SimVelocity>(round).Linear);
        }

        /// <summary>
        /// SD-S4d (D-176 / D-177) - a seeker round WITH a post-launch link (<see cref="GuidanceLink.Wire"/>) reports <see cref="GuidedFlightState.NoLock"/>
        /// when its target leaves the seeker cone, accepts <c>Guide = Stick</c> takeover (<see cref="GuidedFlightState.Stick"/>), and retargets onto B when
        /// <c>TargetSeq</c> advances and <c>Guide</c> returns to <c>Seeker</c>; an unlinked round (<see cref="GuidanceLink.None"/>) ignores post-launch
        /// <c>Guide</c> and <c>TargetSeq</c> changes and flies to A as launched.
        /// Red-proof (compiles): the <c>g.Link != GuidanceLink.None</c> branch removed => linked round never switches to Stick or B => red.
        /// </summary>
        [Fact]
        public void SDS4d_ALinkedRound_ReportsNoLock_TakesStick_AndRetargetsInFlight_WhileAnUnlinkedRoundFliesAsLaunched()
        {
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            _w.SetSingletonManaged(map);

            var tankA = Unit(new Vector3(500f, 0f, 0f));
            _w.AddComponent(tankA, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 8101 });
            map.Register(8101, tankA);
            var tankB = Unit(new Vector3(500f, -120f, 0f));
            _w.AddComponent(tankB, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 8102 });
            map.Register(8102, tankB);

            var device = Device(new Vector3(0f, 0f, 1.5f), Vector3.UnitX, launchSeq: 1);
            var weapon = Weapon(device);
            float cos20 = MathF.Cos(20f * MathF.PI / 180f);
            var linked = Round(new Vector3(1f, 0f, 1.5f), new Vector3(140f, 0f, 0f), new GuidedRound
            {
                Guidance = GuidanceKind.FireAndForget,
                Link = GuidanceLink.Wire,
                Target = tankA,
                TargetSeq = 1,
                LastSeen = new Vector3(500f, 0f, 0f),
                Gunner = weapon,
                SeekerCos = cos20,
                TurnRateDegPerSec = 30f,
            });
            Assert.Equal(device, FireControls.ClaimLaunch(_w, weapon, linked, GuidanceKind.FireAndForget, device, 1));
            _w.GetComponentRW<GuidedRound>(linked).Device = device;
            _w.SetComponent(device, new FireControl
            {
                GuideOrigin = new Vector3(0f, 0f, 1.5f), GuideDir = Vector3.UnitX, LaunchSeq = 1,
                Guide = FireControlGuides.Seeker, Target = new Fdp.Toolkit.Replication.EntityRef(8101), TargetSeq = 1,
            });

            Step(linked);
            Assert.Equal(GuidedFlightState.Seeker, _w.GetComponentRO<GuidedFlight>(weapon).State);

            // Tank A jumps outside the 20 deg half-cone: seeker reports NoLock while flying toward LastSeen
            _w.SetComponent(tankA, new SimTransform { Position = new Vector3(0f, 400f, 0f), Rotation = Quaternion.Identity });
            Step(linked);
            Assert.Equal(GuidedFlightState.NoLock, _w.GetComponentRO<GuidedFlight>(weapon).State);

            // Operator switches GUIDE -> STICK and turns clockwise toward Tank B (-Y), then locks B (TargetSeq = 2) and hands back to SEEKER
            _w.SetComponent(device, new FireControl
            {
                GuideOrigin = new Vector3(0f, 0f, 1.5f), GuideDir = Vector3.UnitX, LaunchSeq = 1,
                Guide = FireControlGuides.Stick, Steer0 = 0.8f, Target = new Fdp.Toolkit.Replication.EntityRef(8102), TargetSeq = 2,
            });
            for (int f = 0; f < 45; f++) Step(linked);
            Assert.Equal(GuidedFlightState.Stick, _w.GetComponentRO<GuidedFlight>(weapon).State);
            Assert.True(_w.GetComponentRO<SimVelocity>(linked).Linear.Y < -30f);

            _w.SetComponent(device, new FireControl
            {
                GuideOrigin = new Vector3(0f, 0f, 1.5f), GuideDir = Vector3.UnitX, LaunchSeq = 1,
                Guide = FireControlGuides.Seeker, Target = new Fdp.Toolkit.Replication.EntityRef(8102), TargetSeq = 2,
            });
            while (_w.GetComponentRO<SimTransform>(linked).Position.X < 500f) Step(linked);
            Assert.Equal(tankB, _w.GetComponentRO<GuidedRound>(linked).Target);
            Assert.Equal(GuidedFlightState.Seeker, _w.GetComponentRO<GuidedFlight>(weapon).State);
            Assert.InRange(MathF.Abs(_w.GetComponentRO<SimTransform>(linked).Position.Y - (-120f)), 0f, 2.5f);

            // Unlinked twin: same post-launch Stick + TargetSeq=2 commands are ignored; round flies straight to Tank A at (500, 0, 0)
            _w.SetComponent(tankA, new SimTransform { Position = new Vector3(500f, 0f, 0f), Rotation = Quaternion.Identity });
            var unlinked = Round(new Vector3(1f, 0f, 1.5f), new Vector3(140f, 0f, 0f), new GuidedRound
            {
                Guidance = GuidanceKind.FireAndForget,
                Link = GuidanceLink.None,
                Target = tankA,
                TargetSeq = 1,
                LastSeen = new Vector3(500f, 0f, 0f),
                Gunner = weapon,
                SeekerCos = cos20,
                TurnRateDegPerSec = 30f,
            });
            Assert.Equal(device, FireControls.ClaimLaunch(_w, weapon, unlinked, GuidanceKind.FireAndForget, device, 2));
            _w.GetComponentRW<GuidedRound>(unlinked).Device = device;
            _w.SetComponent(device, new FireControl
            {
                GuideOrigin = new Vector3(0f, 0f, 1.5f), GuideDir = Vector3.UnitX, LaunchSeq = 2,
                Guide = FireControlGuides.Stick, Steer0 = 1f, Target = new Fdp.Toolkit.Replication.EntityRef(8102), TargetSeq = 3,
            });
            for (int f = 0; f < 60; f++) Step(unlinked);
            Assert.Equal(tankA, _w.GetComponentRO<GuidedRound>(unlinked).Target);
            Assert.Equal(GuidedFlightState.Seeker, _w.GetComponentRO<GuidedFlight>(weapon).State);
            Assert.Equal(0f, _w.GetComponentRO<SimTransform>(unlinked).Position.Y, 2);
        }
    }
}
