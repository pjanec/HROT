using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ M7 (docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md §2, §3, §5) — <see cref="DroneImpactSystem"/>: a diving drone meets a tank's
    /// hull and publishes ITS WARHEAD's detonation (munition, penetration, damage, and the travel — descending, so the existing chain reads
    /// the Top face) and a lethal hit on itself; it stops there. A drone that passes beside or over a hull meets nothing.
    /// </summary>
    public sealed class DroneImpactSystemTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const long DroneType = 9403, WarheadType = 9416;
        private const float Dt = 1f / 60f;

        public DroneImpactSystemTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<FlightParams>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<PhysicsCollider>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterEvent<DetonationNotification>();
            _w.RegisterEvent<DamageAssessedEvent>();
            var db = new TkbDatabase();
            var warhead = new TkbTemplate("FPV warhead", WarheadType);
            warhead.AddDescriptor(new AmmoWeaponBallisticsDto { WeaponGuid = 0, PenetrationMm = 400, Damage = 450 });
            warhead.AddDescriptor(new WarheadDto { Kind = WarheadKind.ShapedCharge, FragmentRadiusM = 3, FragmentPenetrationMm = 10, FragmentDamage = 30 });
            db.Register(warhead);
            var drone = new TkbTemplate("FPV", DroneType);
            drone.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { AmmoGuid = WarheadType, DamagePerHit = 450, Range = 0.8f, InitialAmmunition = 1 } } });
            db.Register(drone);
            _w.SetSingletonManaged<ITkbDatabase>(db);
        }

        public void Dispose() => _w.Dispose();

        private Entity Tank(Vector3 at)
        {
            var t = _w.CreateEntity();
            _w.AddComponent(t, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(t, new PhysicsCollider { Radius = 2f, Height = 2.4f });
            _w.AddComponent(t, new Health { Current = 2500, Max = 2500 });
            return t;
        }

        private Entity Drone(Vector3 at, Vector3 velocity, bool munition = true)
        {
            var d = _w.CreateEntity();
            _w.AddComponent(d, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(d, new SimVelocity { Linear = velocity });
            _w.AddComponent(d, FlightParams.From(new FlightParamsDto { DetonatesOnImpact = munition }));
            _w.AddComponent(d, new FlightState { Airborne = 1 });
            _w.AddComponent(d, new PhysicsCollider { Radius = 0.3f, Height = 0.3f });
            _w.AddComponent(d, new Health { Current = 10, Max = 10 });
            _w.AddComponent(d, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(DroneType) });
            _w.SetAuthority<SimTransform>(d, true);
            return d;
        }

        private readonly DroneImpactSystem _impact = new();   // ⭐ CE-3580 — ONE instance, as in production: a burst is torn down on its next pass

        private (DetonationNotification[] Detonations, DamageAssessedEvent[] Damage) Step()
        {
            _impact.Execute(_w, Dt);
            ((EntityCommandBuffer)((ISimulationView)_w).GetCommandBuffer()).Playback(_w);
            _w.Bus.SwapBuffers();
            return (_w.Bus.Read<DetonationNotification>().ToArray(), _w.Bus.Read<DamageAssessedEvent>().ToArray());
        }

        /// <summary>
        /// ⭐ <c>CE-19028</c> (DESIGN_Demo_Sea_Drones_Attack_A_Harbour §3a-1) — a drone born INSIDE the hull of the carrier whose hatch it leaves flies out of it; the same drone in another
        /// boat's hull is wrecked, and so is one inside its own HQ when that has no hatch (a post's drone starts beside it: nothing changes there).
        /// 🔴 Red-proof: <c>FromItsHatch</c> always false ⇒ the first bursts; the hatch not asked for ⇒ the third does not.
        /// </summary>
        [Fact]
        public void CE19028_ADroneLeavingItsCarriersHatch_IsNotStoppedByThatHull()
        {
            const long HatchBoat = 9501, PlainBoat = 9502;
            _w.RegisterComponent<DroneHqLink>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var hatch = new TkbTemplate("Hatch boat", HatchBoat);
            hatch.AddDescriptor(new DroneHqDto { ReleaseOpening = 1 });
            var plain = new TkbTemplate("Plain boat", PlainBoat);
            plain.AddDescriptor(new DroneHqDto());
            _w.GetSingletonManaged<ITkbDatabase>().Register(hatch);
            _w.GetSingletonManaged<ITkbDatabase>().Register(plain);
            Entity Boat(long type, float x)
            {
                var b = Tank(new Vector3(x, 0f, 0f));
                _w.AddComponent(b, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                _w.AddComponent(b, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7000 + (int)x });
                return b;
            }
            Entity Out(float x, Entity hq)
            {
                var d = Drone(new Vector3(x + 1f, 0f, 0.5f), new Vector3(0f, 0f, 3f));
                _w.AddComponent(d, new DroneHqLink { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef((int)_w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(hq).Value)) });
                return d;
            }
            var own = Boat(HatchBoat, 0f);
            var fine = Out(0f, own);
            Boat(HatchBoat, 100f);
            var wrong = Out(100f, own);
            var post = Boat(PlainBoat, 200f);
            var beside = Out(200f, post);
            var burst = Step().Detonations.Select(x => x.Shooter).ToArray();
            Assert.DoesNotContain(fine, burst);
            Assert.Contains(wrong, burst);
            Assert.Contains(beside, burst);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13082</c> (Drone_War §14.3 DW-19) — the SYSTEM path: an FPV flown LOW into a tank's SIDE publishes its burst ON A PART — the running gear (the part its
        /// flight line met, <see cref="DroneImpactSystem.PartMet"/>) — so the Health owner adds it to that part. 📐 Before: no part (HasBodyPart 0). 🔴 Red-proof: the burst
        /// published without the part ⇒ red.
        /// </summary>
        [Fact]
        public void CE13082_ALowRunOnATanksSide_BurstsOnItsRunningGear()
        {
            const long tankType = 77;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>()!;
            var t = new TkbTemplate("Tank", tankType) { DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 1 } };   // the class kit of a tank (BodyZones by DIS)
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 2500f, ArmorFront = 500f, ArmorSide = 80f, ArmorRear = 40f, ArmorTop = 30f });
            db.Register(t);
            var tank = Tank(new Vector3(100, 0, 0));
            _w.AddComponent(tank, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)tankType });
            var drone = Drone(new Vector3(100, -2.2f, 0.45f), new Vector3(0, 25f, 0));   // level, low, at the side: this frame it entered the hull band

            var det = Assert.Single(Step().Detonations);
            Assert.Equal(tank, det.Target);
            Assert.Equal((byte)1, det.HasBodyPart);
            Assert.Contains(det.BodyPart, new[] { Fdp.Toolkit.Physics.BodyParts.VehiclePart.RunningGearL, Fdp.Toolkit.Physics.BodyParts.VehiclePart.RunningGearR });
            _ = drone;
        }

        /// <summary>⭐⭐ M7 — a 60° dive onto a tank: the segment of this frame enters the roof band ⇒ the warhead's detonation on the TANK
        /// (6016-like: 400 mm, 450), travelling DOWN (≥ 45° — the Top face in DamageCalculation), a lethal hit on the drone, and it stops.</summary>
        [Fact]
        public void M7_ADive_OnATank_HitsItsRoof_AndKillsTheDrone()
        {
            var tank = Tank(new Vector3(100, 0, 0));
            var v = new Vector3(15, 0, -26);   // 30 m/s at 60° down
            var drone = Drone(new Vector3(100, 0, 2.4f + 0.2f), v);   // this frame it crossed into the roof band

            var (dets, dmg) = Step();
            var det = Assert.Single(dets);
            Assert.Equal((drone, tank, WarheadType, 400f, 450f), (det.Shooter, det.Target, det.Ammo, det.Penetration, det.Damage));
            float down = MathF.Atan2(-det.TravelZ, MathF.Sqrt(det.TravelX * det.TravelX + det.TravelY * det.TravelY)) * 180f / MathF.PI;
            Assert.True(down >= 45f, $"the travel dives at {down}°");
            Assert.Contains(dmg, d => d.HitEntity == drone && d.TotalDamage >= 10f);
            Assert.Equal(0, _w.GetComponentRO<FlightState>(drone).Airborne);
            Assert.Equal(Vector3.Zero, _w.GetComponentRO<SimVelocity>(drone).Linear);

            Assert.Empty(Step().Detonations);   // spent: once
        }

        /// <summary>
        /// ⭐ CE-3580 (user: <i>"shouldn't the drone after explosion (if it carries explosives) disappear?"</i>) — a drone that IS its warhead is destroyed by its burst: it is
        /// still there the frame its blast and damage go out (the blast names it as the shooter, CE-4155), and GONE on the next; a drone that is NOT a munition crashes and
        /// keeps its wreck. 🔴 Red-proof: no <c>_burst.Add</c> ⇒ the spent drone stays.
        /// </summary>
        [Fact]
        public void CE3580_ADroneThatIsItsWarhead_IsGoneTheFrameAfterItsBurst_ACrashedAircraftKeepsItsWreck()
        {
            Tank(new Vector3(100, 0, 0));
            var fpv = Drone(new Vector3(100, 0, 2.4f + 0.2f), new Vector3(15, 0, -26));
            Assert.Single(Step().Detonations);
            Assert.True(_w.IsAlive(fpv), "still there the frame it bursts: its blast names it");
            Step();
            Assert.False(_w.IsAlive(fpv), "the frame after: it was its warhead — gone");
            Assert.Equal(1, _impact.Spent);

            Tank(new Vector3(200, 0, 0));
            var heli = Drone(new Vector3(200, 0, 2.4f + 0.2f), new Vector3(15, 0, -26), munition: false);
            Step(); Step(); Step();
            Assert.True(_w.IsAlive(heli), "a crashed aircraft keeps its wreck");
        }

        /// <summary>⭐ <c>CE-16015</c> — a world replaced between the burst and the next pass: the handle now names another entity, so it is not torn down.
        /// 🔴 Red-proof: the epoch check dropped ⇒ the entity under that handle is destroyed.</summary>
        [Fact]
        public void CE16015_AfterAWorldReplacement_LastPasssBurstIsNotTornDown()
        {
            Tank(new Vector3(100, 0, 0));
            var fpv = Drone(new Vector3(100, 0, 2.4f + 0.2f), new Vector3(15, 0, -26));
            Assert.Single(Step().Detonations);
            Fdp.Toolkit.Replication.Services.WorldEpoch.Advance(_w);
            Step();
            Assert.True(_w.IsAlive(fpv));
            Assert.Equal(0, _impact.Spent);
        }

        /// <summary>⭐ R-3007 — an aircraft that is NOT a munition (an A-10 with its bombs on the first mount, a helicopter) crashes into
        /// the same tank: it is destroyed and comes to rest, but nothing bursts — its weapons do not go off, the tank is not hit.</summary>
        [Fact]
        public void R3007_AnAircraftThatIsNotAMunition_Crashes_WithoutABurst()
        {
            var tank = Tank(new Vector3(100, 0, 0));
            var crash = Drone(new Vector3(100, 0, 2.4f + 0.2f), new Vector3(15, 0, -26), munition: false);

            var (dets, dmg) = Step();
            Assert.Empty(dets);
            Assert.Contains(dmg, d => d.HitEntity == crash && d.TotalDamage >= 10f);   // destroyed
            Assert.DoesNotContain(dmg, d => d.HitEntity == tank);
            Assert.Equal(0, _w.GetComponentRO<FlightState>(crash).Airborne);
            Assert.Equal(Vector3.Zero, _w.GetComponentRO<SimVelocity>(crash).Linear);
        }

        /// <summary>
        /// ⭐ CE-4860 (unreal-ig, `ac-dogfight-2v2`: a shot-down Fulcrum hung at 4 018 m for the rest of the run) — a DEAD jet falling through
        /// another jet in flight (the winner chasing the wreck, R-10028) passes through it and keeps falling; a LIVE jet on the same path still
        /// crashes into it (AC-13a). 🔴 Red-proof: the airborne skip removed ⇒ the wreck comes to rest in mid-air (Airborne 0, velocity 0) ⇒ red.
        /// </summary>
        [Fact]
        public void CE4860_AWreckFallsThroughAJetInFlight_ALiveJetStillCrashesIntoIt()
        {
            var fall = new Vector3(0f, 0f, -120f);
            var winner = Drone(new Vector3(0f, 0f, 3998f), new Vector3(200f, 0f, 0f), munition: false);   // in flight, on the wreck's path
            _w.GetComponentRW<PhysicsCollider>(winner) = new PhysicsCollider { Radius = 6f, Height = 4f };
            var wreck = Drone(new Vector3(0f, 0f, 4000f), fall, munition: false);
            _w.GetComponentRW<Health>(wreck) = new Health { Current = 0f, Max = 450 };

            var (_, damage) = Step();
            Assert.Equal(1, _w.GetComponentRO<FlightState>(wreck).Airborne);       // still falling …
            Assert.Equal(fall, _w.GetComponentRO<SimVelocity>(wreck).Linear);      // … at its speed, not at rest on the winner
            Assert.DoesNotContain(damage, d => d.HitEntity == winner);

            _w.DestroyEntity(wreck);                                               // only the winner left on the path
            var rammer = Drone(new Vector3(0f, 0f, 4000f), fall, munition: false); // the same path, ALIVE: a collision
            _w.GetComponentRW<Health>(rammer) = new Health { Current = 450, Max = 450 };
            var (_, crash) = Step();
            Assert.Equal(0, _w.GetComponentRO<FlightState>(rammer).Airborne);
            Assert.Contains(crash, d => d.HitEntity == rammer);
        }

        /// <summary>⭐ <c>CE-15020</c> (found walking tutorial T68: a shot-down A-10 hung at 145 m on the pilot it had just ejected) — a DEAD jet falls through a man who is himself coming down
        /// (its pilot under his seat); on a man who has LANDED it does come to rest. 🔴 Red-proof (compiles): the <c>Descent</c> skip removed ⇒ the wreck stops in mid-air ⇒ red.</summary>
        [Theory, InlineData(DescentPhase.FreeFalling, 1), InlineData(DescentPhase.Canopy, 1), InlineData(DescentPhase.Landed, 0)]
        public void CE15020_AWreckFallsThroughItsOwnPilotInTheAir(DescentPhase phase, int airborne)
        {
            _w.RegisterComponent<Descent>();
            var fall = new Vector3(0f, 0f, -120f);
            var pilot = Tank(new Vector3(0f, 0f, 148f));
            _w.GetComponentRW<PhysicsCollider>(pilot) = new PhysicsCollider { Radius = 0.4f, Height = 1.8f };
            _w.AddComponent(pilot, new Descent { Phase = phase });
            var wreck = Drone(new Vector3(0f, 0f, 150f), fall, munition: false);
            _w.GetComponentRW<Health>(wreck) = new Health { Current = 0f, Max = 1500 };

            Step();
            Assert.Equal(airborne, _w.GetComponentRO<FlightState>(wreck).Airborne);
            Assert.Equal(airborne == 1 ? fall : Vector3.Zero, _w.GetComponentRO<SimVelocity>(wreck).Linear);
        }

        /// <summary>⭐ M7 — a drone flying past beside a hull, or over it above its roof, meets nothing.</summary>
        /// <summary>⭐ <c>CE-13162</c> — an aircraft never meets what it has just let go of: a vehicle on its rollers down the hold (<c>Descent.Anchor</c> = the aircraft); nor what that carries (the gun on its roof); one let go by ANOTHER aircraft is met. 🔴 Red-proofs: the row
        /// dropped ⇒ the C-130 is destroyed by the HMMWV it drops · only the load itself looked at ⇒ by the HMMWV's gun (both measured: the heavy drop's second and third flights).</summary>
        [Theory, InlineData(true, false, 0), InlineData(true, true, 0), InlineData(false, false, 1)]
        public void CE13162_AnAircraft_DoesNotMeetTheLoadItReleased(bool itsOwn, bool gun, int crashes)
        {
            _w.RegisterComponent<Descent>();
            var plane = Drone(new Vector3(0, 0, 400), new Vector3(67, 0, 0), munition: false);
            var other = Drone(new Vector3(0, 900, 400), new Vector3(67, 0, 0), munition: false);
            var load = Tank(new Vector3(-0.5f, 0, 398.4f));
            _w.AddComponent(load, new Descent { Kind = DescentKind.CargoDrop, Anchor = itsOwn ? plane : other });
            if (gun)
            {
                _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
                _w.AddComponent(Tank(new Vector3(-0.5f, 0, 399.5f)), new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = load });
            }
            Assert.Equal(crashes, Step().Damage.Length);
        }

        /// <summary>
        /// ⭐ <c>CE-2173</c> slice 6d, found live (`ua-air-attack` ⑤, `2026-10-15`) — a carrier never meets its OWN riders: the doors-off UH-60
        /// moving at 70 m/s swept its segment through its door gunners' and M134s' colliders (they sit inside it) and "crashed" into them —
        /// Health 800 → 0 the moment it moved, its riders dead with it. The rule is WS-3's <c>LineOfFire.RidesWith</c> (a carrier and its riders
        /// do not hide or hit each other). A body that does NOT ride with it, at the same spot, is still met.
        /// ✅ Red-proof: the rider test removed ⇒ the helicopter is dealt lethal damage ⇒ red.
        /// </summary>
        [Fact]
        public void S6d_ACarrierInFlight_NeverMeetsItsOwnRiders_AStrangerThereIsStillMet()
        {
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var heli = Drone(new Vector3(0f, 0f, 100f), new Vector3(70f, 0f, 0f), munition: false);
            _w.GetComponentRW<PhysicsCollider>(heli) = new PhysicsCollider { Radius = 1.5f, Height = 3.5f };
            _w.GetComponentRW<Health>(heli) = new Health { Current = 800, Max = 800 };
            Entity Body(bool rider)
            {
                var b = _w.CreateEntity();
                _w.AddComponent(b, new SimTransform { Position = new Vector3(-0.5f, 0.3f, 99.5f), Rotation = Quaternion.Identity });   // on the swept segment, inside the cabin
                _w.AddComponent(b, new PhysicsCollider { Radius = 0.4f, Height = 1.8f });
                if (rider) _w.AddComponent(b, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Seat = 8, Exposed = 1 });
                return b;
            }
            var gunner = Body(rider: true);
            var (_, damage) = Step();
            Assert.DoesNotContain(damage, d => d.HitEntity == heli);

            _w.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(gunner);   // the same body, no longer aboard
            var (_, met) = Step();
            Assert.Contains(met, d => d.HitEntity == heli);
        }

        [Fact]
        public void M7_ADroneFlyingPastOrOver_MeetsNothing()
        {
            Tank(new Vector3(100, 0, 0));
            Drone(new Vector3(100, 6, 1.5f), new Vector3(30, 0, 0));    // 6 m to the side
            Drone(new Vector3(100, 0, 8f), new Vector3(30, 0, 0));      // 8 m up, the roof at 2.4
            var (dets, dmg) = Step();
            Assert.Empty(dets);
            Assert.Empty(dmg);
        }
    
        /// <summary>A walkable SLAB — how the terrain models a deck (Exposure Cycle §3, V3: a prism has nothing under it) — at
        /// <paramref name="z"/> over x, y ∈ [90, 110].</summary>
        private void Deck(float z)
            => _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
            {
                BoundsMin = new Vector2(-200, -200), BoundsMax = new Vector2(200, 200),
                Walkables = new[]
                {
                    new Fdp.Toolkit.Terrain.TerrainWalkable
                    {
                        Kind = Fdp.Toolkit.Terrain.TerrainWalkableKind.Slab,
                        Vertices = new[] { new Vector3(90, -10, z), new Vector3(110, -10, z), new Vector3(110, 10, z), new Vector3(90, 10, z) },
                        Triangles = new[] { 0, 1, 2, 0, 2, 3 },
                        Min = new Vector2(90, -10), Max = new Vector2(110, 10), MinZ = z, MaxZ = z,
                    },
                },
            });

        /// <summary>
        /// ⭐⭐ <c>C2</c> (handoff 2; FPV §4) — a drone diving at a tank parked UNDER A DECK meets the deck, not the hull: its warhead goes
        /// off on the slab (no target), the tank is untouched, and the drone stops on the deck. ⭐ Two shapes: the frame that crosses the
        /// deck stays above the hull's band (a normal 60 Hz dive); and ONE long frame whose segment crosses the deck AND enters the hull's
        /// band behind it — the deck is first along the segment, so it wins.
        /// </summary>
        [Theory]
        [InlineData(1f / 60f)]
        [InlineData(0.1f)]
        public void M7_ADive_UnderADeck_MeetsTheSlab(float dt)
        {
            Deck(4.5f);
            var tank = Tank(new Vector3(100, 0, 0));                          // roof 2.4, under the 4.5 m deck
            var v = new Vector3(15, 0, -26);                                    // 60° dive
            var drone = Drone(new Vector3(100, 0, 6f), v);
            DetonationNotification[] dets = Array.Empty<DetonationNotification>();
            for (int k = 0; k < 120 && dets.Length == 0; k++)
            {
                ref var tf = ref _w.GetComponentRW<SimTransform>(drone);
                if (_w.GetComponentRO<FlightState>(drone).Airborne == 0) break;
                tf.Position += v * dt;                                          // the air module's step (moved first, as in the pack)
                new DroneImpactSystem().Execute(_w, dt);
                _w.Bus.SwapBuffers();
                dets = _w.Bus.Read<DetonationNotification>().ToArray();
            }
            var det = Assert.Single(dets);
            Assert.True(det.Target.IsNull, $"the warhead went off on {det.Target}, not on the deck");
            Assert.InRange(det.HitZ, 4.0f, 5.0f);
            Assert.Equal(0, _w.GetComponentRO<FlightState>(drone).Airborne);
            Assert.True(_w.GetComponentRO<SimTransform>(drone).Position.Z > 4.0f, "the wreck rests on the deck, not under it");
            Assert.Equal(2500f, _w.GetComponentRO<Health>(tank).Current);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2214</c> (live <c>ua-drone-shelter</c>) — a LOW deck: test-town's garage slab at 3.0 m over an M1's 2.44 m roof. The hull's
        /// band, grown by the drone's 0.8 m contact radius, reaches 3.24 m — ABOVE the slab — so a drone coming down onto the slab's top
        /// entered it first and the tank under the deck took the full direct hit. Now the deck is met: no target, the tank untouched.
        /// ✅ Red-proof (mutant): drop the through-terrain test ⇒ the warhead goes off on the tank ⇒ red.
        /// </summary>
        [Fact]
        public void CE2214_ADive_OntoALowDeck_JustAboveTheHull_MeetsTheSlab_NotTheTankUnderIt()
        {
            Deck(3.0f);
            var tank = _w.CreateEntity();
            _w.AddComponent(tank, new SimTransform { Position = new Vector3(100, 0, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(tank, new PhysicsCollider { Radius = 2f, Height = 2.44f });
            _w.AddComponent(tank, new Health { Current = 3000, Max = 3000 });
            var v = new Vector3(15, 0, -26);                                    // 60° dive
            var drone = Drone(new Vector3(97, 0, 8f), v);
            DetonationNotification[] dets = Array.Empty<DetonationNotification>();
            for (int k = 0; k < 120 && dets.Length == 0; k++)
            {
                ref var tf = ref _w.GetComponentRW<SimTransform>(drone);
                if (_w.GetComponentRO<FlightState>(drone).Airborne == 0) break;
                tf.Position += v * Dt;
                new DroneImpactSystem().Execute(_w, Dt);
                _w.Bus.SwapBuffers();
                dets = _w.Bus.Read<DetonationNotification>().ToArray();
            }
            var det = Assert.Single(dets);
            Assert.True(det.Target.IsNull, $"the warhead went off on {det.Target}, not on the deck");
            Assert.InRange(det.HitZ, 2.9f, 3.3f);
            Assert.Equal(3000f, _w.GetComponentRO<Health>(tank).Current);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13021</c> (NR-3; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3) — a drone diving at a vehicle UNDER AN ANTI-DRONE NET bursts AT THE MESH: its warhead has no target, goes off at the canopy
        /// (4.5 m over the road), the vehicle under it is untouched by the direct hit; the same dive over open road meets the hull. The net never blocks sight, so this is the catch question, not the sight one.
        /// 🔴 Red-proof: <c>FlyerCaught</c> dropped from the terrain arm ⇒ the drone flies through and hits the hull.
        /// </summary>
        [Fact]
        public void CE13021_ADive_OntoAVehicleUnderANet_BurstsAtTheMesh_NotOnTheHull()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.Tests.NetTestWorld.Merged());
            float g = Fdp.Toolkit.Terrain.Tests.NetTestWorld.GroundZ;
            var truck = _w.CreateEntity();
            _w.AddComponent(truck, new SimTransform { Position = new Vector3(0f, 0f, g), Rotation = Quaternion.Identity });
            _w.AddComponent(truck, new PhysicsCollider { Radius = 2f, Height = 2.2f });
            _w.AddComponent(truck, new Health { Current = 300, Max = 300 });
            var v = new Vector3(0f, 5f, -26f);                                  // a steep dive onto the truck, through the canopy
            var drone = Drone(new Vector3(0f, -2f, g + 11f), v);
            DetonationNotification[] dets = Array.Empty<DetonationNotification>();
            for (int k = 0; k < 240 && dets.Length == 0; k++)
            {
                if (_w.GetComponentRO<FlightState>(drone).Airborne == 0) break;
                _w.GetComponentRW<SimTransform>(drone).Position += v * Dt;
                _impact.Execute(_w, Dt);
                _w.Bus.SwapBuffers();
                dets = _w.Bus.Read<DetonationNotification>().ToArray();
            }
            var det = Assert.Single(dets);
            Assert.True(det.Target.IsNull, $"the warhead went off on {det.Target}, not on the mesh");
            Assert.InRange(det.HitZ, g + Fdp.Toolkit.Terrain.FeatureExpander.NetHeight - 0.8f, g + Fdp.Toolkit.Terrain.FeatureExpander.NetHeight + 0.6f);
            Assert.Equal(300f, _w.GetComponentRO<Health>(truck).Current);
            Assert.Equal(0, _w.GetComponentRO<FlightState>(drone).Airborne);
        }

        /// <summary>
        /// ⭐ <c>CE-3594</c> (A2 ③) — an FPV flies THROUGH the open doorway of a room buried under the ground (a pit against its door wall) and bursts INSIDE, on the room's far wall: the ground at the mouth, over the doorway, is no crash site
        /// (<c>InVolume</c>); the same drone aimed into the earth beside the doorway crashes at its face, outside. 🔴 Red-proof: the old ground test ⇒ it bursts at the mouth (y ≈ 1.5).
        /// </summary>
        [Fact]
        public void CE3594_AnFpvFliesThroughAnOpenDoorway_AndBurstsInsideTheBuriedRoom()
        {
            var (w, _) = Fdp.Toolkit.Terrain.Tests.BuriedTestWorld.Build();
            _w.SetSingletonManaged(w);
            float eye = w.Buried[0].FloorZ + 1.0f;
            float doorX = w.Doors[0].Center.X;
            var v = new Vector3(0f, -20f, 0f);
            var drone = Drone(new Vector3(doorX, 5f, eye), v);
            DetonationNotification[] dets = Array.Empty<DetonationNotification>();
            for (int k = 0; k < 240 && dets.Length == 0; k++)
            {
                if (_w.GetComponentRO<FlightState>(drone).Airborne == 0) break;
                _w.GetComponentRW<SimTransform>(drone).Position += v * Dt;
                _impact.Execute(_w, Dt);
                _w.Bus.SwapBuffers();
                dets = _w.Bus.Read<DetonationNotification>().ToArray();
            }
            var det = Assert.Single(dets);
            Assert.InRange(det.HitY, -1.3f, -0.5f);   // on the room's FAR wall (its footprint y −1 … 2, the door wall at 2): not at the mouth (y ≈ 1)
        }
}
}
