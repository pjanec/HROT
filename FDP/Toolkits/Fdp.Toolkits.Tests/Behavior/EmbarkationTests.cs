using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3110</c> I-2a (R-224) — THE embarkation rules (<see cref="Embarkation"/>) and their one applier
    /// (<see cref="EmbarkationSystem"/>, the vehicle's owner). Also carries the three claims of the retired <c>EditorCargoSystemTests</c>
    /// (embark fills the list, a full vehicle refuses, disembark removes the tag). 📄 docs/DESIGN_Entity_Interactions.md §7.1a.
    /// </summary>
    public sealed class EmbarkationTests : IDisposable
    {
        private readonly EntityRepository _world = new();
        private readonly EmbarkationSystem _system = new();

        public EmbarkationTests()
        {
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<ActorCapabilityState>();
            _world.RegisterComponent<PassengerBuffer>();
            _world.RegisterComponent<IsEmbarkedTag>();
            _world.RegisterComponent<NetworkAuthority>();
            _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
            _world.RegisterComponent<CarrierSeats>();
            _world.RegisterComponent<CarrierStations>();
            _world.RegisterComponent<OpenPassengerCabin>();
            _world.RegisterComponent<PersonCarrier>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); _world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            _world.RegisterEvent<EmbarkEntityCommand>();
            _world.RegisterEvent<DisembarkEntityCommand>();
            _world.RegisterEvent<EjectPassengersCommand>();
        }

        public void Dispose() => _world.Dispose();

        private Entity Vehicle(Vector3 at)
        {
            var v = _world.CreateEntity();
            _world.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });   // facing east (+X)
            _world.AddComponent(v, new PassengerBuffer());
            return v;
        }

        private Entity Soldier(Vector3 at)
        {
            var s = _world.CreateEntity();
            _world.AddComponent(s, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _world.AddComponent(s, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
            return s;
        }

        private void Frame()
        {
            _world.Bus.SwapBuffers();
            _system.Execute(_world, 0f);
        }

        /// <summary>
        /// ⭐ <c>CE-3623</c> ② (design §7.9) — THE BOARDING CAP IN A SEAT: a vehicle itself carried 4 deep refuses boarding (<c>TooDeep</c>, both by role and by
        /// seat) and writes nothing; carried 3 deep it takes the man. 🔴 Red-proof: <c>Riding.MayBoard</c> always true ⇒ Applied.
        /// </summary>
        [Theory]
        [InlineData(4, EmbarkResult.TooDeep)]
        [InlineData(3, EmbarkResult.Applied)]
        public void CE3623_BoardingAVehicleCarriedTooDeep_IsRefused(int carriers, EmbarkResult expected)
        {
            var vehicle = Vehicle(Vector3.Zero);
            var carried = vehicle;
            for (int k = 0; k < carriers; k++)
            {
                var next = Vehicle(Vector3.Zero);
                _world.AddComponent(carried, new IsEmbarkedTag { VehicleEntity = next });
                carried = next;
            }
            var man = Soldier(Vector3.Zero);
            Assert.Equal(expected, Embarkation.CanEmbark(_world, man, vehicle));
            Assert.Equal(expected, Embarkation.TryEmbarkAt(_world, Soldier(Vector3.Zero), vehicle, 1));
            Assert.Equal(expected, Embarkation.TryEmbark(_world, man, vehicle));
            Assert.Equal(expected == EmbarkResult.Applied, _world.HasComponent<IsEmbarkedTag>(man));
        }

        private ActorCapabilities Caps(Entity e) => _world.GetComponent<ActorCapabilityState>(e).Capabilities;

        /// <summary>An entity of a TKB type carrying <paramref name="descriptors"/>, through the real carrier / weapon-system / injury
        /// translators.</summary>
        private Entity OfType(Fdp.Toolkit.Tkb.Domain.CarrierDefDto? carrier = null, Fdp.Toolkit.Tkb.Domain.WeaponSystemDto? weapon = null,
            Fdp.Toolkit.Tkb.Domain.InjuryDefDto? injury = null)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Rotation = Quaternion.Identity });
            var t = new TkbTemplate("T", 990L);
            if (carrier != null) t.AddDescriptor(carrier);
            if (weapon != null) t.AddDescriptor(weapon);
            if (injury != null) t.AddDescriptor(injury);
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(_world, e, t);
            new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(_world, e, t);
            new Fdp.Toolkit.Combat.Translators.InjuryTkbTranslator().Inject(_world, e, t);
            return e;
        }

        private Entity Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds kinds,
            Fdp.Toolkit.Tkb.Domain.WeaponPortability portable = Fdp.Toolkit.Tkb.Domain.WeaponPortability.Static)
            => OfType(weapon: new Fdp.Toolkit.Tkb.Domain.WeaponSystemDto { MountKinds = kinds, Portable = portable });

        /// <summary>
        /// ⭐⭐ Weapon systems WS-2 (W-B, R-2016; docs/designs/weapons/DESIGN_Weapon_Systems.md §6) — a weapon system boards a STATION seat whose
        /// <c>Accepts</c> shares one of its mount kinds, and only a station: an M2 (ground | pintle) takes the pickup's bed station, a man never
        /// does (nor asks for it by role), a second HMG finds it taken, a pintle-only weapon is refused from a door-only host, a door minigun
        /// takes the door. ✅ Red-proof: TryEmbark without the weapon branch ⇒ the M2 takes no seat (Full) ⇒ red.
        /// </summary>
        [Fact]
        public void WS2_AWeaponBoards_AStationThatAcceptsIt_NeverASeatForAMan()
        {
            var pickup = OfType(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto
            {
                Exposure = PassengerExposure.Open,
                Seats =
                {
                    new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Driver },
                    new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Gunner },
                    new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 1 },
                },
            });
            var m2 = Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Ground | Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle);

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, m2, pickup));
            Assert.Equal(m2, _world.GetComponentRO<PassengerBuffer>(pickup).Passengers[2]);
            Assert.Equal(2, _world.GetComponentRO<IsEmbarkedTag>(m2).Seat);
            Assert.Equal(EmbarkResult.Full, Embarkation.TryEmbark(_world, Soldier(Vector3.Zero), pickup));   // no passenger seat
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, Soldier(Vector3.Zero), pickup, SeatRole.Station));
            Assert.Equal(EmbarkResult.Full, Embarkation.TryEmbark(_world, Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle), pickup));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, Soldier(Vector3.Zero), pickup, SeatRole.Gunner));

            var heli = OfType(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto
            {
                Seats = { new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Door } },
            });
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle), heli));
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Door), Vehicle(Vector3.Zero)));   // no stations at all
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Door), heli));
        }

        /// <summary>
        /// ⭐⭐ WS-2 (W-G, R-2016) — a soldier (a person carrier: one casualty seat + one carry station accepting <c>Carried</c>) carries a
        /// PORTABLE weapon system and keeps his fire; a static one (a sentry gun) is refused, and a man who is down carries nothing. With a
        /// casualty on his shoulder too he cannot fire; setting the casualty down gives it back although he still carries the weapon.
        /// ✅ Red-proof: Board stripping CanShoot for a weapon too ⇒ red.
        /// </summary>
        [Fact]
        public void WS2_ASoldierCarriesAPortableWeapon_NotAStaticOne_AndStillFights()
        {
            Entity Man(float health)
            {
                var e = OfType(carrier: Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier(), injury: new Fdp.Toolkit.Tkb.Domain.InjuryDefDto());
                _world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
                _world.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
                return e;
            }
            var soldier = Man(100f);
            var javelin = Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Ground | Fdp.Toolkit.Tkb.Domain.MountKinds.Carried,
                Fdp.Toolkit.Tkb.Domain.WeaponPortability.OneMan);
            var sentry = Weapon(Fdp.Toolkit.Tkb.Domain.MountKinds.Ground | Fdp.Toolkit.Tkb.Domain.MountKinds.Carried);

            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, sentry, soldier));
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, javelin, Man(10f)));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, javelin, soldier));
            Assert.Equal(CarryMode.Carried, _world.GetComponentRO<IsEmbarkedTag>(javelin).Mode);
            Assert.Equal(1, _world.GetComponentRO<IsEmbarkedTag>(javelin).Seat);   // the carry station, beside the casualty seat
            Assert.True((Caps(soldier) & ActorCapabilities.CanShoot) != 0);

            var casualty = Man(20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, casualty, soldier));
            Assert.True((Caps(soldier) & ActorCapabilities.CanShoot) == 0);
            Assert.True(Embarkation.Disembark(_world, casualty, soldier));
            Embarkation.ReleaseCarrier(_world, soldier);
            Assert.True((Caps(soldier) & ActorCapabilities.CanShoot) != 0);
        }

        /// <summary>The motorcycle's seats (DESIGN_Motorcycle §2a): 0 the rider — a firing seat, front and sides, stopped only (PF-4); 1 the
        /// pillion — a firing seat, 30°…330° (both sides and the rear, PF-1).</summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto MotorcycleSeats() => new()
        {
            Exposure = PassengerExposure.Open,
            Seats =
            {
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Driver, Exposed = true, X = 0.1f, Z = 0.75f,
                                                     TraverseMinDeg = -120f, TraverseMaxDeg = 120f, FiresStoppedOnly = true },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Passenger, Exposed = true, X = -0.45f, Z = 0.85f,
                                                     TraverseMinDeg = 30f, TraverseMaxDeg = 330f },
            },
        };

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> PF-1 (M-2 acceptance; DESIGN_Motorcycle §2) — the PILLION boards a FIRING seat and KEEPS CanShoot (only CanMove goes);
        /// he fires inside his arc and not ahead across the rider: the arc 30°…330° WRAPS through the rear (±180°) — left, right and behind are in,
        /// straight ahead and 20° off the nose are out. A plain passenger seat still strips both (unchanged).
        /// 🔴 Mutation: <c>StrippedOn</c> without the firing-seat branch ⇒ the pillion loses CanShoot ⇒ red; <c>InTraverse</c> as the old
        /// <c>min ≤ az ≤ max</c> ⇒ the rear (180°) is out ⇒ red.
        /// </summary>
        [Fact]
        public void CE4621_APillion_KeepsCanShoot_AndFiresOnlyInsideHisArc_WhichWrapsThroughTheRear()
        {
            var bike = OfType(MotorcycleSeats());
            var pillion = Soldier(Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, pillion, bike, 1));
            Assert.True(Embarkation.IsFiringSeat(_world, bike, 1));
            Assert.Equal(ActorCapabilities.CanShoot, Caps(pillion) & (ActorCapabilities.CanMove | ActorCapabilities.CanShoot));

            Vector3 Toward(float deg) => new(100f * MathF.Cos(deg * MathF.PI / 180f), 100f * MathF.Sin(deg * MathF.PI / 180f), 1f);
            Assert.False(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, pillion, Toward(0f)), "straight ahead, across the rider");
            Assert.False(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, pillion, Toward(20f)), "20° off the nose");
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, pillion, Toward(90f)), "left");
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, pillion, Toward(180f)), "behind — through ±180°");
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, pillion, Toward(-90f)), "right");

            var bus = OfType(Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(2));   // a plain passenger seat: both stripped, as before
            var rider = Soldier(Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, rider, bus));
            Assert.Equal(ActorCapabilities.None, Caps(rider) & Embarkation.StrippedAboard);
        }

        /// <summary>
        /// ⭐ <c>CE-4621</c> PF-4 / PF-1 — the RIDER keeps CanShoot but his seat fires only STOPPED (the weapon brain's HoldMoving gate asks it);
        /// the pillion fires on the move; a PICKUP-BED rifleman (any passenger seat stating an arc — here all round) fires too; and a hit's
        /// recovery aboard gives back what the SEAT allows (CombatLife asks StrippedOn — was "nothing aboard").
        /// 🔴 Mutation: <c>FiresStoppedOnly</c> answering false ⇒ the rider row reds.
        /// </summary>
        [Fact]
        public void CE4621_TheRiderFiresOnlyStopped_ThePillionAndABedRiflemanFireMoving_AndAHitsRecoveryAboardFollowsTheSeat()
        {
            var bike = OfType(MotorcycleSeats());
            var rider = Soldier(Vector3.Zero);
            var pillion = Soldier(Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, rider, bike, 0));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, pillion, bike, 1));
            Assert.True((Caps(rider) & ActorCapabilities.CanShoot) != 0);
            Assert.True(Embarkation.FiresStoppedOnly(_world, rider));
            Assert.False(Embarkation.FiresStoppedOnly(_world, pillion));

            var pickup = OfType(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto
            {
                Exposure = PassengerExposure.Open,
                Seats = { new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Driver },
                          new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Passenger, X = -2f, Z = 1f, TraverseMinDeg = -180f, TraverseMaxDeg = 180f } },
            });
            var bed = Soldier(Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, bed, pickup, 1));
            Assert.True((Caps(bed) & ActorCapabilities.CanShoot) != 0, "a pickup-bed rifleman keeps his fire");
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.InStationArc(_world, bed, new Vector3(100f, 0f, 1f)), "all round");

            // a hit took his fire; when he recovers aboard the seat gives it back (CanMove stays off: he is still aboard)
            _world.GetComponentRW<ActorCapabilityState>(pillion).Capabilities &= ~ActorCapabilities.CanShoot;
            _world.AddComponent(pillion, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            Fdp.Toolkit.Combat.CombatLife.RestoreHitCapabilities(_world, pillion, _world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(pillion));
            Assert.Equal(ActorCapabilities.CanShoot, Caps(pillion) & (ActorCapabilities.CanMove | ActorCapabilities.CanShoot));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> M-2p (PL-2) — <c>AimAndFireExecutor.SeatHold</c>, the ONE seat rule both fire paths ask (the AI's <c>HoldOf</c> and the
        /// possessed man's <c>OperatorFire</c>): a pillion's own shot ahead is held <see cref="Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfArc"/> (the reason
        /// the HUD reads through <c>WeaponPostureOf</c>), to the side it goes; the rider fires stopped and is held
        /// <see cref="Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldMoving"/> once the bike moves; a man on foot is never held by a seat.
        /// 🔴 Mutation: <c>SeatHold</c> answering null ⇒ red.
        /// </summary>
        [Fact]
        public void CE4621_SeatHold_HoldsAPillionsShotOutsideHisArc_AndTheRidersWhileMoving_TheRuleBothFirePathsAsk()
        {
            var bike = OfType(MotorcycleSeats());
            var rider = Soldier(Vector3.Zero);
            var pillion = Soldier(Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, rider, bike, 0));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_world, pillion, bike, 1));
            var ahead = new Vector3(100f, 0f, 1f);
            var left = new Vector3(0f, 100f, 1f);
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfArc, Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, pillion, ahead));
            Assert.Null(Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, pillion, left));
            Assert.Null(Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, rider, ahead));

            if (!_world.IsComponentTypeRegistered<SimVelocity>()) _world.RegisterComponent<SimVelocity>();
            foreach (var man in new[] { rider, pillion })
            {
                if (_world.HasComponent<SimVelocity>(man)) _world.GetComponentRW<SimVelocity>(man).Linear = new Vector3(15f, 0f, 0f);
                else _world.AddComponent(man, new SimVelocity { Linear = new Vector3(15f, 0f, 0f) });
            }
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldMoving, Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, rider, ahead));
            Assert.Null(Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, pillion, left));   // the pillion fires on the move

            var walker = Soldier(Vector3.Zero);
            Assert.Null(Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.SeatHold(_world, walker, ahead));
        }

        /// <summary>⭐ <c>CE-4621</c> MV-6 — the arc rule's wrap: an arc inside ±180° tests exactly as before; one through the rear wraps; 360° is all round.</summary>
        [Theory]
        [InlineData(-150f, 150f, 0f, true)]
        [InlineData(-150f, 150f, 179f, false)]
        [InlineData(-150f, 150f, -160f, false)]
        [InlineData(30f, 330f, 180f, true)]
        [InlineData(30f, 330f, -179f, true)]
        [InlineData(30f, 330f, 10f, false)]
        [InlineData(30f, 330f, -10f, false)]
        [InlineData(-180f, 180f, 90f, true)]
        public void CE4621_TheTraverseArc_WrapsThroughTheRear(float minDeg, float maxDeg, float azDeg, bool inside)
        {
            const float d = MathF.PI / 180f;
            Assert.Equal(inside, Fdp.Toolkit.Combat.WeaponSystems.InTraverse(azDeg * d, minDeg * d, maxDeg * d));
        }

        /// <summary>Boarding writes all three facts — the vehicle's list, the passenger's tag naming its vehicle, CanMove/CanShoot
        /// gone — and boarding twice is not two seats.</summary>
        [Fact]
        public void CE3110_TryEmbark_FillsTheList_TagsThePassenger_StripsItsCapabilities_AndIsIdempotent()
        {
            var v = Vehicle(Vector3.Zero);
            var s = Soldier(new Vector3(1f, 0f, 0f));

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, s, v));
            Assert.Equal(EmbarkResult.AlreadyAboard, Embarkation.TryEmbark(_world, s, v));

            var buf = _world.GetComponent<PassengerBuffer>(v);
            Assert.Equal(1, buf.Count);
            Assert.Equal(s, buf.Passengers[0]);
            Assert.Equal(v, _world.GetComponent<IsEmbarkedTag>(s).VehicleEntity);
            Assert.Equal(ActorCapabilities.None, Caps(s) & Embarkation.StrippedAboard);
        }

        /// <summary>
        /// ⭐ A body-less UNIT (a squad's commander, R-272) is not a physical actor: it never takes a seat, and — although every brained
        /// entity carries an empty <see cref="PassengerBuffer"/> — it carries nobody. Both directions refuse, and nothing is written.
        /// </summary>
        [Fact]
        public void CE3110_AUnitNeitherBoardsNorCarries()
        {
            var v = Vehicle(Vector3.Zero);
            var unit = Vehicle(Vector3.Zero);   // a unit: brained, so it has a PassengerBuffer too
            _world.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitEntity());
            var s = Soldier(Vector3.Zero);

            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, unit, v));
            Assert.Equal(EmbarkResult.Invalid, Embarkation.TryEmbark(_world, s, unit));

            Assert.Equal(0, _world.GetComponent<PassengerBuffer>(v).Count);
            Assert.Equal(0, _world.GetComponent<PassengerBuffer>(unit).Count);
            Assert.False(_world.HasComponent<IsEmbarkedTag>(unit));
            Assert.False(_world.HasComponent<IsEmbarkedTag>(s));
        }

        /// <summary>⭐ <c>CE-13375</c> (D3) — a man in custody takes the LAST free passenger seat (the back), a free man the first. 🔴 Red-proof: the custody
        /// branch of <c>SeatFor</c> not taken ⇒ he sits in the front.</summary>
        [Fact]
        public void CE13375_AManInCustody_TakesTheLastFreePassengerSeat_AFreeManTheFirst()
        {
            _world.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();
            var car = OfType(Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(4));
            _world.AddComponent(car, new PassengerBuffer());
            var free = Soldier(Vector3.Zero);
            var prisoner = Soldier(Vector3.Zero);
            _world.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Restrained = 1 });

            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = prisoner, Vehicle = car });
            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = free, Vehicle = car });
            Frame();

            Assert.Equal((byte)3, _world.GetComponent<IsEmbarkedTag>(prisoner).Seat);
            Assert.Equal((byte)0, _world.GetComponent<IsEmbarkedTag>(free).Seat);
        }

        /// <summary>A full vehicle refuses (was <c>EditorCargoSystemTests.Embark_AtCapacity_DoesNotExceedCapacityLimit</c>).</summary>
        [Fact]
        public void CE3110_AFullVehicleRefuses()
        {
            var v = Vehicle(Vector3.Zero);
            // ⭐ F4 — a buffer with no declared seats keeps the old 8 (UndeclaredSeats), not the list's 12
            for (int i = 0; i < PassengerBuffer.UndeclaredSeats; i++) Embarkation.TryEmbark(_world, Soldier(Vector3.Zero), v);
            var extra = Soldier(Vector3.Zero);

            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = extra, Vehicle = v });
            Frame();

            Assert.Equal(PassengerBuffer.UndeclaredSeats, _world.GetComponent<PassengerBuffer>(v).Count);
            Assert.False(_world.HasComponent<IsEmbarkedTag>(extra));
            Assert.Equal(1, _system.Refused);
        }

        /// <summary>
        /// ⭐ One passenger leaves through the applier (the command names no vehicle: its tag does): out of the list, the tag gone,
        /// the capabilities back — and standing BESIDE the hull on the vehicle's right (CE-321), not inside it where it boarded.
        /// (Was <c>EditorCargoSystemTests.Disembark_AfterEmbark_RemovesIsEmbarkedTag</c>, which left the soldier inside the hull.)
        /// </summary>
        [Fact]
        public void CE3110_DisembarkOne_LeavesTheList_RestoresCapabilities_AndStandsBesideTheHull()
        {
            var v = Vehicle(new Vector3(10f, 10f, 0f));
            var a = Soldier(new Vector3(10f, 10f, 0f));
            var b = Soldier(new Vector3(10f, 10f, 0f));
            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = a, Vehicle = v });
            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = b, Vehicle = v });
            Frame();
            Assert.Equal(2, _world.GetComponent<PassengerBuffer>(v).Count);

            _world.Bus.Publish(new DisembarkEntityCommand { Passenger = a });
            Frame();

            var buf = _world.GetComponent<PassengerBuffer>(v);
            Assert.Equal(1, buf.Count);
            // ⭐ CE-2151 B-b (R-2009 B4) — a slot IS a seat: a's seat empties IN PLACE and b keeps seat 1 (was: swap-removed into seat 0).
            Assert.True(buf.Passengers[0].IsNull);
            Assert.Equal(b, buf.Passengers[1]);
            Assert.False(_world.HasComponent<IsEmbarkedTag>(a));
            Assert.Equal(Embarkation.StrippedAboard, Caps(a) & Embarkation.StrippedAboard);
            var at = _world.GetComponent<SimTransform>(a).Position;
            // facing east ⇒ its right is south (−Y), hull radius 2 + clearance 1.5
            Assert.Equal(10f - (Embarkation.DefaultHullRadius + Embarkation.DismountClearance), at.Y, 3);
            Assert.True(_world.HasComponent<IsEmbarkedTag>(b), "the other passenger stays aboard");
        }

        /// <summary>⭐ R-224 — only the VEHICLE's owner applies a boarding: on a node that does not own it the command is left for
        /// the transport to carry, and nothing is written here.</summary>
        [Fact]
        public void CE3110_ANodeThatDoesNotOwnTheVehicle_AppliesNothing()
        {
            var v = Vehicle(Vector3.Zero);
            _world.AddComponent(v, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            var s = Soldier(Vector3.Zero);

            _world.Bus.Publish(new EmbarkEntityCommand { Passenger = s, Vehicle = v });
            Frame();

            Assert.Equal(0, _world.GetComponent<PassengerBuffer>(v).Count);
            Assert.False(_world.HasComponent<IsEmbarkedTag>(s));
            Assert.False(Embarkation.OwnsVehicle(_world, v));
        }

        /// <summary>Eject through the applier: every live passenger out in a column beside the hull, the dead skipped, the list
        /// empty.</summary>
        [Fact]
        public void CE3110_EjectAll_ThroughTheApplier_EmptiesTheVehicle()
        {
            var v = Vehicle(Vector3.Zero);
            var a = Soldier(Vector3.Zero);
            var dead = Soldier(Vector3.Zero);
            Embarkation.TryEmbark(_world, a, v);
            Embarkation.TryEmbark(_world, dead, v);
            _world.DestroyEntity(dead);

            _world.Bus.Publish(new EjectPassengersCommand { Vehicle = v });
            Frame();

            Assert.Equal(0, _world.GetComponent<PassengerBuffer>(v).Count);
            Assert.False(_world.HasComponent<IsEmbarkedTag>(a));
            Assert.Equal(Embarkation.StrippedAboard, Caps(a) & Embarkation.StrippedAboard);
        }

        // ── ⭐ Airborne insertion B-4 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §1, D-8) — out of a rope or door into a descent ──

        private void Airborne()
        {
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            _world.RegisterManagedComponent<DescriptorOwnership>();
            _world.RegisterEvent<StartDescentCommand>();
        }

        /// <summary>⭐ B-4 — a man leaving a hovering helicopter by its rope starts AT THE DOOR (the rope's anchor, at its height), with a
        /// fast-rope <c>Descent</c> anchored to it — never beside the hull on the ground. ✅ Red-proof: Disembark without the exit branch ⇒ he
        /// stands at the hull column, no Descent ⇒ red.</summary>
        [Fact]
        public void B4_ARopedMan_StartsAtTheDoor_NotBesideTheHull()
        {
            Airborne();
            var heli = Vehicle(new Vector3(100, 50, 20));
            var man = Soldier(new Vector3(100, 50, 20));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, man, heli));

            _world.Bus.Publish(new DisembarkEntityCommand { Passenger = man, Vehicle = heli, Exit = Fdp.Toolkit.Motion.ExitKind.RopeDown, AnchorIndex = 1 });
            Frame();

            Assert.True(Fdp.Toolkit.Motion.DescentRules.DoorPoint(_world, heli, 1, out var door));
            Assert.Equal(new Vector3(100, 50 - 1.2f, 20.5f), door);                      // the right door, 0.5 m up (no RopeAnchors stated)
            Assert.Equal<System.Numerics.Vector3>(door, _world.GetComponent<SimTransform>(man).Position);
            Assert.NotEqual<System.Numerics.Vector3>(Embarkation.DismountPoint(_world, heli, 0, 1), _world.GetComponent<SimTransform>(man).Position);
            var d = _world.GetComponent<Fdp.Toolkit.Motion.Descent>(man);
            Assert.Equal((Fdp.Toolkit.Motion.DescentKind.FastRope, Fdp.Toolkit.Motion.DescentPhase.Exit, heli, (byte)1),
                         (d.Kind, d.Phase, d.Anchor, d.AnchorIndex));
            Assert.False(Embarkation.IsAboard(_world, man, heli));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rope, Fdp.Toolkit.Motion.Locomotions.Of(_world, man));
        }

        /// <summary>⭐ B-4 — a jumper: a static line under a round canopy unless his type flies a ram-air one (then a free fall).</summary>
        [Fact]
        public void B4_AJumper_GoesByHisParachute_StaticLineRound_OrFreeFallRamAir()
        {
            Airborne();
            var heli = Vehicle(new Vector3(0, 0, 400));
            var para = Soldier(new Vector3(0, 0, 400));
            var sf = _world.CreateEntity();
            _world.AddComponent(sf, new SimTransform { Rotation = Quaternion.Identity });
            _world.AddComponent(sf, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new TkbTemplate("SF", 991L);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ParachuteDto { Canopy = Fdp.Toolkit.Motion.CanopyKind.RamAir });
            db.Register(t);
            _world.SetSingletonManaged<ITkbDatabase>(db);
            _world.AddComponent(sf, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(991L) });
            foreach (var m in new[] { para, sf }) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, m, heli));

            foreach (var m in new[] { para, sf })   // ⭐ CE-1118 H-1 (D-18) — each with his landing point
                _world.Bus.Publish(new DisembarkEntityCommand { Passenger = m, Vehicle = heli, Exit = Fdp.Toolkit.Motion.ExitKind.JumpOut,
                                                                Target = m == para ? new Vector3(300, 20, 0) : new Vector3(-50, 5, 0) });
            Frame();

            var a = _world.GetComponent<Fdp.Toolkit.Motion.Descent>(para);
            var b = _world.GetComponent<Fdp.Toolkit.Motion.Descent>(sf);
            Assert.Equal((new Vector3(300, 20, 0), new Vector3(-50, 5, 0)), (a.Target, b.Target));   // ⭐ D-18 — the jumpmaster's point
            Assert.Equal((Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.CanopyKind.Round), (a.Kind, a.Canopy));
            Assert.Equal((Fdp.Toolkit.Motion.DescentKind.FreeFall, Fdp.Toolkit.Motion.CanopyKind.RamAir), (b.Kind, b.Canopy));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Parachute, Fdp.Toolkit.Motion.Locomotions.Of(_world, para));
        }

        /// <summary>
        /// ⭐⭐ B-4 — the CE-3059 split, closed for a descent: the CARRIER's owner (this node, the passenger list's) does not own the man's
        /// POSITION ⇒ it adds no Descent (its write would not stick) and sends a <see cref="StartDescentCommand"/>; on the node that owns his
        /// position the command (remote, off the interaction transport) starts the descent there. A local, not-remote command is never
        /// applied by a non-owner. ✅ Red-proof: ExitIntoDescent without the ownership branch ⇒ the Descent is written here ⇒ red.
        /// </summary>
        [Fact]
        public void B4_WhenAnotherNodeOwnsHisPosition_TheCarrierOwnerSendsTheDescent_AndThatNodeStartsIt()
        {
            Airborne();
            var heli = Vehicle(new Vector3(0, 0, 15));
            var man = Soldier(new Vector3(0, 0, 15));
            _world.AddComponent(man, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            var ownership = new DescriptorOwnership();
            ownership = ownership.WithOwner(Embarkation.PositionKey, 2);                                      // the Muscle elsewhere owns his position
            _world.SetManagedComponent(man, ownership);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_world, man, heli));

            _world.Bus.Publish(new DisembarkEntityCommand { Passenger = man, Vehicle = heli, Exit = Fdp.Toolkit.Motion.ExitKind.RopeDown });
            Frame();
            Assert.False(_world.HasComponent<Fdp.Toolkit.Motion.Descent>(man));
            Frame();                                                                         // last frame's publish is readable now
            var sent = _world.Bus.Read<StartDescentCommand>();
            Assert.Equal(1, sent.Length);
            Assert.Equal((man, heli, Fdp.Toolkit.Motion.ExitKind.RopeDown, false), (sent[0].Passenger, sent[0].Anchor, sent[0].Exit, sent[0].IsRemote));
            Assert.False(_world.HasComponent<Fdp.Toolkit.Motion.Descent>(man));            // the local command is not applied here

            _world.SetManagedComponent(man, ownership.WithOwner(Embarkation.PositionKey, 1));                                      // now: the position owner, receiving it
            _world.Bus.Publish(new StartDescentCommand { Passenger = man, Anchor = heli, Exit = Fdp.Toolkit.Motion.ExitKind.RopeDown, IsRemote = true });
            Frame();
            var d = _world.GetComponent<Fdp.Toolkit.Motion.Descent>(man);
            Assert.Equal((Fdp.Toolkit.Motion.DescentKind.FastRope, heli), (d.Kind, d.Anchor));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ⑦) — THE INTERCEPT: a still boarding point is itself; a vessel slower than the swimmer is met
        /// ahead of it, where it will be when he gets there; one at least as fast is not chased. 🔴 Red-proof: the velocity ignored ⇒ aimed where it is now.
        /// </summary>
        [Fact]
        public void CE3866_TheIntercept_MeetsASlowerVessel_AndGivesUpOnAFasterOne()
        {
            var point = new System.Numerics.Vector3(20f, 0f, 0f);
            Assert.True(Fdp.Toolkit.Behavior.Embarkation.TryIntercept(System.Numerics.Vector2.Zero, 0.7f, point, System.Numerics.Vector2.Zero, out var aim));
            Assert.Equal(point, aim);
            var v = new System.Numerics.Vector2(0f, 0.4f);
            Assert.True(Fdp.Toolkit.Behavior.Embarkation.TryIntercept(System.Numerics.Vector2.Zero, 0.7f, point, v, out aim));
            float t = aim.Y / v.Y;
            Assert.InRange(new System.Numerics.Vector2(aim.X, aim.Y).Length(), 0.7f * t - 0.01f, 0.7f * t + 0.01f);
            Assert.True(aim.Y > 10f, $"ahead of it: {aim}");
            Assert.False(Fdp.Toolkit.Behavior.Embarkation.TryIntercept(System.Numerics.Vector2.Zero, 0.7f, point, new System.Numerics.Vector2(0.7f, 0f), out _));
        }
    }
}
