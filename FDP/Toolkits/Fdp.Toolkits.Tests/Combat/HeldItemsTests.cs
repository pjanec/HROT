using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Sensors;
using Fdp.Toolkit.Tests.Utility;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3234</c> (civilians B-12, AW-14; docs/DESIGN_Civilians_And_Crowd_Control.md §7.14) — what is in his hand: a byte beside
    /// <see cref="WeaponPosture.ActiveMount"/>; a phone or binoculars only when his type carries them; binoculars up see further and narrower and
    /// identify further; a held phone is a small thing an observer sees.
    /// </summary>
    [Collection(ArmamentCounterCollection.Name)]   // ⭐ Judge moves the process-wide conduct counter
    public sealed class HeldItemsTests : IDisposable
    {
        private const long PhoneCivType = 9401, SpotterType = 9402, PistolCivType = 9403, SniperType = 9404, BulletAmmo = 9490;
        private static readonly DISEntityType CivilianDis = new() { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Civilian };

        private readonly UtilityTestWorld _world = new();

        public HeldItemsTests()
        {
            var repo = _world.Repo;
            repo.RegisterComponent<WeaponPosture>();
            repo.RegisterComponent<EntityInfo>();
            repo.RegisterComponent<PerceptionReceptor>();
            repo.RegisterComponent<SensorTag>();
            repo.RegisterManagedComponent<SensorCapability>();
            var phone = new Fdp.Interfaces.TkbTemplate("Civilian with a phone", PhoneCivType);
            phone.AddDescriptor(new PocketItemsDto { Phone = true });
            var spotter = new Fdp.Interfaces.TkbTemplate("Spotter", SpotterType);
            spotter.AddDescriptor(new PocketItemsDto { Binoculars = true });
            var pistol = new Fdp.Interfaces.TkbTemplate("Civilian with a pistol", PistolCivType);
            pistol.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo,
                                                                                      Appearance = new ItemAppearanceDto { Look = ItemLook.Pistol } } } });
            // ⭐ CE-3254 (BR-9) — a man with a ×4 scope on his rifle (6°)
            var sniper = new Fdp.Interfaces.TkbTemplate("Sniper", SniperType);
            sniper.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo,
                                                                                      ScopeMagnification = 4f, ScopeFovDegrees = 6f } } });
            _world.UseTkb(phone, spotter, pistol, sniper, new Fdp.Interfaces.TkbTemplate("Bullet", BulletAmmo));
        }

        public void Dispose() => _world.Dispose();

        private Entity Man(long type, Vector3 at, bool civilian = true, bool weapon = false)
        {
            var e = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _world.Repo.AddComponent(e, new WeaponPosture());
            if (weapon) _world.Repo.AddComponent(e, new WeaponState { Ammo = 10, MaxAmmo = 10 });
            _world.SetType(e, type);
            if (civilian) _world.Repo.SetDisType(e, CivilianDis);
            return e;
        }

        /// <summary>
        /// ⭐ HI-2 — he holds only what he has: a civilian's phone yes, binoculars no; None empties his hand; no posture ⇒ nothing changes.
        /// ✅ Red-proof: <c>Set</c> without the <c>Has</c> check ⇒ the civilian holds binoculars ⇒ red.
        /// </summary>
        [Fact]
        public void CE3234_HeHoldsOnlyWhatHisTypeCarries()
        {
            var civ = Man(PhoneCivType, Vector3.Zero);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world.Repo, civ));
            Assert.False(HeldItems.Set(_world.Repo, civ, HeldItemKind.Binoculars));
            Assert.False(HeldItems.Set(_world.Repo, civ, HeldItemKind.Weapon));        // he has no weapon
            Assert.True(HeldItems.Set(_world.Repo, civ, HeldItemKind.Phone));
            Assert.Equal(HeldItemKind.Phone, HeldItems.Of(_world.Repo, civ));
            WeaponPostureOf.Idle(_world.Repo, civ, 10f);                                  // lowering the weapon keeps the phone
            Assert.Equal(HeldItemKind.Phone, HeldItems.Of(_world.Repo, civ));
            Assert.True(HeldItems.Set(_world.Repo, civ, HeldItemKind.None));
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_world.Repo, civ));

            var bare = _world.Repo.CreateEntity();
            Assert.False(HeldItems.Set(_world.Repo, bare, HeldItemKind.None));            // no posture
        }

        /// <summary>
        /// ⭐ <c>CE-1224</c> (ui note §4) — a LEADER holds binoculars whatever his type (the squad leader, a fire-team leader, a commander);
        /// the same type as a plain rifleman does not. ✅ Red-proof: drop <c>Leads</c> from <c>HeldItems.Has</c> ⇒ the leader is refused ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Core.CommandHierarchy.TacticalDesignation.SquadLeader, true)]
        [InlineData(Fdp.Core.CommandHierarchy.TacticalDesignation.TeamLeader, true)]
        [InlineData(Fdp.Core.CommandHierarchy.TacticalDesignation.Commander, true)]
        [InlineData(Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman, false)]
        public void CE1224_ALeaderHoldsBinoculars_WhateverHisType(Fdp.Core.CommandHierarchy.TacticalDesignation role, bool has)
        {
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>()) _world.Repo.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            var man = Man(PhoneCivType, Vector3.Zero, civilian: false);   // a type with no binoculars
            _world.Repo.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Designation = role });
            Assert.Equal(has, HeldItems.Set(_world.Repo, man, HeldItemKind.Binoculars));
        }

        /// <summary>
        /// ⭐⭐ Simulated devices S1d-3 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 R4-3 / R3-5) — a hand-held DEVICE in his kit gives him
        /// binoculars to hold (a non-leader trainee of a type with none in his pockets — R4-3); a device that lies elsewhere does not; an AI leader's
        /// pocket pair is untouched (CE-1224 needs no device, and no device of his is viewed). ✅ Red-proof: the <c>CarriedDevices.Any</c> line dropped from
        /// <c>HeldItems.Has</c> ⇒ the carrier is refused ⇒ red.
        /// </summary>
        [Fact]
        public void S1d3_ACarriedDevice_GivesHimBinocularsToHold_ALyingOneDoesNot_ALeaderKeepsHisPocketPair()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>()) repo.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            if (!repo.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>()) repo.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            var device = repo.CreateEntity();
            repo.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 78 });
            var trainee = Man(PhoneCivType, Vector3.Zero, civilian: false);                // a type with no binoculars
            repo.AddComponent(trainee, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            Assert.False(HeldItems.Has(repo, trainee, HeldItemKind.Binoculars));             // the device lies elsewhere
            repo.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(trainee).Passengers[4] = device;   // in his first kit station
            Assert.True(HeldItems.Set(repo, trainee, HeldItemKind.Binoculars));
            Assert.True(Fdp.Toolkit.Behavior.Devices.CarriedDevices.Any(repo, trainee));
            Assert.False(Fdp.Toolkit.Behavior.Devices.CarriedDevices.AnyViewed(repo, trainee));   // carried, not viewed

            var leader = Man(PhoneCivType, new Vector3(5f, 0f, 0f), civilian: false);
            repo.AddComponent(leader, new Fdp.Core.CommandHierarchy.UnitSubordinate { Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.SquadLeader });
            Assert.True(HeldItems.Set(repo, leader, HeldItemKind.Binoculars));                // his pocket pair: no device needed
            Assert.False(Fdp.Toolkit.Behavior.Devices.CarriedDevices.AnyViewed(repo, leader));
            Assert.True(HeldItems.BinocularsUp(repo, leader));
        }

        /// <summary>
        /// ⭐ HI-4 — binoculars UP: his visual sensor reaches twice as far through a 10° cone; down, his naked eye. And he identifies four times
        /// further: a civilian's pistol at 200 m by day (naked eye 60 m) is identified lethal through them. ✅ Red-proofs: <c>Optics</c>
        /// without the binoculars branch ⇒ 300 m ⇒ red; <c>SeeingConditions.Of</c> with optics 1 ⇒ Unidentified ⇒ red.
        /// </summary>
        [Fact]
        public void CE3234_BinocularsUp_SeeFurtherAndNarrower_AndIdentifyFurther()
        {
            var spotter = Man(SpotterType, Vector3.Zero, civilian: false);
            _world.Repo.AddComponent(spotter, new PerceptionReceptor { VisionRange = 300f, FieldOfViewCos = -1f });
            var sensor = _world.Repo.CreateEntity();
            var armed = Man(PistolCivType, new Vector3(200f, 0f, 0f), weapon: true);

            Assert.True(VisualPerception.Optics(_world.Repo, sensor, spotter, out float range, out float fovCos));
            Assert.Equal((300f, -1f), (range, fovCos));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, spotter, armed));

            Assert.True(HeldItems.Set(_world.Repo, spotter, HeldItemKind.Binoculars));
            Assert.True(VisualPerception.Optics(_world.Repo, sensor, spotter, out range, out fovCos));
            Assert.Equal(600f, range);
            Assert.Equal(MathF.Cos(5f * MathF.PI / 180f), fovCos, precision: 5);
            Assert.Equal(HeldItems.BinocularsOptics, SeeingConditions.Of(_world.Repo, spotter, armed).Optics);
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, spotter, armed));
        }

        /// <summary>
        /// ⭐ <c>CE-3254</c> (BR-9, DA-13) — a SCOPE: the binocular rule on a weapon. Aimed through a ×4 scope his visual sensor reaches four
        /// times as far (500 → 2000 m: a man at 600 m he could not see, he now can) through a 6° cone, and he identifies four times further;
        /// lowered (Ready) he looks with his naked eye. ✅ Red-proof: <c>Optics</c> without the scope branch ⇒ 500 m ⇒ red.
        /// </summary>
        [Fact]
        public void CE3254_AScopeAimed_SeesFourTimesFurtherAndNarrower_AndIdentifiesFurther()
        {
            var sniper = Man(SniperType, Vector3.Zero, civilian: false);
            _world.Repo.AddComponent(sniper, new PerceptionReceptor { VisionRange = 500f, FieldOfViewCos = -1f });
            var sensor = _world.Repo.CreateEntity();

            _world.Repo.GetComponentRW<WeaponPosture>(sniper).Kind = WeaponPostureKind.Ready;
            Assert.True(VisualPerception.Optics(_world.Repo, sensor, sniper, out float range, out _));
            Assert.True(range < 600f, "unscoped he cannot reach the man at 600 m");
            Assert.Equal(1f, HeldItems.IdentificationOptics(_world.Repo, sniper));

            _world.Repo.GetComponentRW<WeaponPosture>(sniper).Kind = WeaponPostureKind.Aimed;
            Assert.True(VisualPerception.Optics(_world.Repo, sensor, sniper, out range, out float fovCos));
            Assert.Equal(2000f, range);
            Assert.True(range > 600f);
            Assert.Equal(MathF.Cos(3f * MathF.PI / 180f), fovCos, precision: 5);
            Assert.Equal(4f, HeldItems.IdentificationOptics(_world.Repo, sniper));

            var rifleman = Man(PistolCivType, new Vector3(5f, 0f, 0f), civilian: false);   // a mount with no scope
            _world.Repo.GetComponentRW<WeaponPosture>(rifleman).Kind = WeaponPostureKind.Aimed;
            Assert.False(HeldItems.ScopeUp(_world.Repo, rifleman, out _, out _));
        }

        /// <summary>
        /// ⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B S8-7) — <see cref="HeldItems.ScopeUp"/> also answers for a CARRIED weapon: an Aimed man whose active mount is a controlled index (32 + k) is "scoped" when THAT weapon's mount 0 carries a scope —
        /// a §22 trainee's scoped replica rifle in his hands, which his own (empty) mount list never showed.
        /// 🔴 Red-proof (compiles): the controlled-index branch dropped (back to <c>ActiveMount &gt;= 32 ⇒ false</c>) ⇒ the first assertion goes red.
        /// </summary>
        [Fact]
        public void B5_AScopedCarriedWeapon_IsScopedWhenItsControllerAimsIt()
        {
            var repo = _world.Repo;
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            repo.RegisterComponent<WeaponSystemParams>();
            var man = Man(PhoneCivType, Vector3.Zero, civilian: false);                    // a man with no mount of his own
            repo.AddComponent(man, Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator.Seats(CarrierDefDto.PersonCarrier()));
            repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 1 << 1, FiringMask = 1 << 1 });   // seat 1: the carry station, a firing seat
            repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
            repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            var rifle = Man(SniperType, Vector3.Zero, civilian: false, weapon: true);      // a scoped x4 mount 0
            repo.AddComponent(rifle, new WeaponSystemParams { FireWhileCarried = 1 });
            Fdp.Toolkit.Behavior.Embarkation.Board(repo, rifle, man, seat: 1);             // carried in his hands
            { ref var buf = ref repo.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man); buf.Passengers[1] = rifle; buf.Count = 2; }

            Assert.Equal(rifle, WeaponSystems.ControlledAt(repo, man, WeaponSystems.ControlledMountBase));
            repo.GetComponentRW<WeaponPosture>(man).Kind = WeaponPostureKind.Aimed;
            repo.GetComponentRW<WeaponPosture>(man).ActiveMount = (byte)WeaponSystems.ControlledMountBase;
            Assert.True(HeldItems.ScopeUp(repo, man, out float magnification, out _));
            Assert.Equal(4f, magnification);

            repo.GetComponentRW<WeaponPosture>(man).Kind = WeaponPostureKind.Ready;       // not aimed: not scoped
            Assert.False(HeldItems.ScopeUp(repo, man, out _, out _));
        }

        /// <summary>
        /// ⭐ HI-5 — a phone in his hand is a small thing an observer SEES: far off (100 m, beyond the 45 m a 15 cm object is identified at) he
        /// reads Unidentified, near (10 m) Nothing — never lethal; in his pocket, Nothing at any range. ✅ Red-proof: <c>Judge</c> without the
        /// held item ⇒ Nothing at 100 m ⇒ red.
        /// </summary>
        [Fact]
        public void CE3234_APhoneInHisHand_IsSeen_NeverLethal()
        {
            var observer = Man(SpotterType, Vector3.Zero, civilian: false);
            var far = Man(PhoneCivType, new Vector3(100f, 0f, 0f));
            var near = Man(PhoneCivType, new Vector3(10f, 0f, 0f));
            Assert.Equal(ArmedJudgement.Nothing, Armament.Judge(_world.Repo, observer, far));

            Assert.True(HeldItems.Set(_world.Repo, far, HeldItemKind.Phone));
            Assert.True(HeldItems.Set(_world.Repo, near, HeldItemKind.Phone));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, observer, far));
            Assert.Equal(ArmedJudgement.Nothing, Armament.Judge(_world.Repo, observer, near));
        }
    }
}
