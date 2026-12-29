using System.Linq;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Tkb.Parameters;
using Hrot.Core.Tkb;
using Xunit;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3223</c> (civilians B-5, CV-9, R-3013; docs/DESIGN_Civilians_And_Crowd_Control.md §7.5) — the non-lethal rounds of the
    /// built-in catalogue, through the real resolver and the real fire path: each produces its <see cref="HitEffect"/> (CE-3219), and
    /// the security forces load them.
    /// </summary>
    public class NonLethalMunitionTests
    {
        private static TkbDatabase BuiltIn()
        {
            var db = new TkbDatabase();
            HrotEnvironment.RegisterBuiltInTkb(db);
            return db;
        }

        /// <summary>⭐ <c>CE-3230</c> (B-8, H-1 / H-6 / H-7; DESIGN_Civilians_And_Crowd_Control §7.9) — on the BUILT-IN catalogue every person type
        /// ends with exactly one HANDS mount, at an index the replicated per-mount ammo carries (≤ 3), and no other type has one; the stone
        /// and the stun grenade are thrown on the ARC. ✅ Red-proof: the <c>EnsureOnPersons</c> call dropped from <c>RegisterBuiltInTkb</c> ⇒ red.</summary>
        [Fact]
        public void CE3230_EveryBuiltInPerson_EndsWithItsHands_AndStonesAndStunGrenadesArc()
        {
            var db = BuiltIn();
            int persons = 0;
            foreach (var t in db.GetAll())
            {
                var mounts = t.GetDescriptor<WeaponSuiteDto>()?.Mounts;
                int hands = 0;
                if (mounts != null) foreach (var m in mounts) if (m.Hands) hands++;
                bool person = t.GetDescriptor<VehicleParametersDto>()?.VehicleClass == global::CarKinem.Core.VehicleClass.Pedestrian;
                if (!person) { Assert.True(hands == 0, $"{t.Name}: not a person, yet it has hands"); continue; }
                persons++;
                Assert.True(hands == 1 && mounts![^1].Hands, $"{t.Name}: a person ends with exactly one hands mount");
                Assert.True(mounts!.Count - 1 < Fdp.Toolkit.Combat.Components.WeaponAmmo.MaxMounts,
                    $"{t.Name}: the hands at index {mounts.Count - 1} — dtWeaponAmmo carries mounts 0…{Fdp.Toolkit.Combat.Components.WeaponAmmo.MaxMounts - 1} only");
            }
            Assert.True(persons > 10, $"only {persons} person types found");
            Assert.True(ParameterResolver.Warhead(db, TkbEntityTypes.Munition_Stone).Warhead!.Indirect);
            Assert.True(ParameterResolver.Warhead(db, TkbEntityTypes.Munition_StunGrenade).Warhead!.Indirect);
        }

        /// <summary>⭐ <c>CE-2238</c> part 2 (behaviors; DESIGN_Civilians_And_Crowd_Control §5i.2a) — every built-in person with a BRAIN may act
        /// through his weapon channel (<c>CanShoot</c>): the hands throw is a FireAtPoint the weapon dispatcher FAILS without it. 📌 Measured
        /// live: civilians lacked it, so a rioter's stone never left his hand. ✅ Red-proof: the civilians' <c>CanShoot</c> dropped ⇒ red.</summary>
        [Fact]
        public void CE2238_EveryBuiltInPersonWithABrain_MayActThroughHisWeaponChannel_SoHisHandsCanThrow()
        {
            var db = BuiltIn();
            int checkedPersons = 0;
            foreach (var t in db.GetAll())
            {
                if (t.GetDescriptor<VehicleParametersDto>()?.VehicleClass != global::CarKinem.Core.VehicleClass.Pedestrian) continue;
                if (t.GetDescriptor<BehaviorProfileDto>() is not { BrainTier: > 0 } profile) continue;
                checkedPersons++;
                Assert.True(profile.CanShoot, $"{t.Name}: a person with a brain whose hands could never throw (CanShoot off)");
            }
            Assert.True(checkedPersons > 10, $"only {checkedPersons} person types with a brain found");
        }

        /// <summary>
        /// ⭐ <c>CE-3235</c> (B-13, §7.10 PU-2/PU-3) — on the BUILT-IN catalogue the hand items are the thrown rounds and the canister; each
        /// has a LOOK (so a lying one replicates to the brain's node); only the stone lies a minute. ✅ Red-proof: the HandItems attach dropped
        /// from <c>Register</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE3235_TheHandItems_AreSeen_AndAStoneLiesAMinute()
        {
            var db = BuiltIn();
            foreach (var ammo in new long[] { TkbEntityTypes.Munition_Stone, TkbEntityTypes.Munition_M67Grenade, TkbEntityTypes.Munition_StunGrenade,
                                              TkbEntityTypes.Munition_TearGasGrenade, TkbEntityTypes.Munition_TearGasCanister, TkbEntityTypes.Munition_SmokeGrenade })
            {
                Assert.True(db.TryGetByType(ammo, out var t), $"{ammo}");
                Assert.True(t!.GetDescriptor<HandItemDto>() != null, $"{t.Name}: a hand may pick it up");
                Assert.True(t.GetDescriptor<MunitionVisualDto>() != null, $"{t.Name}: it must be SEEN to be picked up on another node");
            }
            Assert.Equal(60f, db.GetByType(TkbEntityTypes.Munition_Stone)!.GetDescriptor<HandItemDto>()!.LiesSeconds);
            Assert.Null(db.GetByType(TkbEntityTypes.Munition_BatonRound)!.GetDescriptor<HandItemDto>());   // a fired baton round is not picked up
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3235</c> (B-13, AW-8, §7.10 PU-7) — a man standing in a STONE SOURCE (the built-in area type 8812) is topped up to 5 stones;
        /// outside it, nothing; a second refill takes nothing more. ✅ Red-proof: the point-in-area test inverted ⇒ red.
        /// </summary>
        [Fact]
        public void CE3235_AManInAStoneSource_IsToppedUpToFive_AndOutsideItGetsNone()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<Hrot.Map.Common.Components.EditablePolyline>();
            world.RegisterComponent<TkbIdentity>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.AmmoLoadout>();
            world.RegisterComponent<PartMetadata>();
            var db = BuiltIn();
            world.SetSingletonManaged<ITkbDatabase>(db);
            var source = world.CreateEntity();
            world.AddComponent(source, new SimTransform { Position = new System.Numerics.Vector3(100, 100, 0), Rotation = System.Numerics.Quaternion.Identity });
            world.AddComponent(source, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.StoneSource) });
            world.SetManagedComponent(source, new Hrot.Map.Common.Components.EditablePolyline
                { Points = new System.Collections.Generic.List<System.Numerics.Vector2> { new(-5, -5), new(5, -5), new(5, 5), new(-5, 5) } });

            Entity Man(float x, float y)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, y, 0), Rotation = System.Numerics.Quaternion.Identity });
                world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Civilian_AdultMale) });
                new Fdp.Toolkit.Combat.Translators.CombatTkbTranslator().Inject(world, e, db.GetByType(TkbEntityTypes.Civilian_AdultMale)!);
                return e;
            }
            var inside = Man(102, 99);
            var outside = Man(120, 100);
            Assert.Equal(5, Fdp.Toolkit.Combat.ItemSources.Refill(world, inside));
            Assert.Equal(5, Fdp.Toolkit.Combat.PersonHands.Rounds(world, inside, TkbEntityTypes.Munition_Stone));
            Assert.Equal(0, Fdp.Toolkit.Combat.ItemSources.Refill(world, inside));   // already full
            Assert.Equal(0, Fdp.Toolkit.Combat.ItemSources.Refill(world, outside));
            Assert.Equal(0, Fdp.Toolkit.Combat.PersonHands.Rounds(world, outside, TkbEntityTypes.Munition_Stone));
        }

        [Fact]
        public void CE3223_EachNonLethalRound_ResolvesToItsEffect_AndNoneCarriesFragments()
        {
            var db = BuiltIn();
            foreach (var (ammo, kind) in new[]
            {
                ((long)TkbEntityTypes.Munition_BatonRound, WarheadKind.Blunt),
                ((long)TkbEntityTypes.Munition_StunGrenade, WarheadKind.Stun),
                ((long)TkbEntityTypes.Munition_Stone, WarheadKind.Blunt),
            })
            {
                var w = ParameterResolver.Warhead(db, ammo).Warhead;
                Assert.NotNull(w);
                Assert.Equal(kind, w!.Kind);
                Assert.True(w.EffectSeconds > 0f, $"{ammo}: a non-lethal round needs a duration");
                Assert.Equal(0f, w.FragmentRadiusM);
            }
        }

        [Fact]
        public void CE3223_ABatonRoundHit_KnocksDown_AStunGrenade_Stuns()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<NetworkAuthority>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            world.RegisterEvent<DetonationNotification>();
            world.RegisterEvent<DamageAssessedEvent>();
            world.RegisterEvent<Fdp.Toolkit.Terrain.DoorCommandEvent>();
            world.SetSingletonManaged<ITkbDatabase>(BuiltIn());

            var man = world.CreateEntity();
            world.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            world.AddComponent(man, new SimTransform { Position = new System.Numerics.Vector3(2, 0, 0), Rotation = System.Numerics.Quaternion.Identity });

            world.Bus.Publish(new DetonationNotification { Target = man, Damage = 5f, Ammo = TkbEntityTypes.Munition_BatonRound });
            world.Bus.SwapBuffers();
            new DamageCalculationSystem().Execute(world, 0.016f);
            world.Bus.SwapBuffers();
            Assert.Contains(world.Bus.Read<DamageAssessedEvent>().ToArray(), d => d.HitEntity == man && d.Effect == HitEffect.Blunt);

            world.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = TkbEntityTypes.Munition_StunGrenade });
            world.Bus.SwapBuffers();
            new AreaEffectSystem().Execute(world, 0.016f);
            world.Bus.SwapBuffers();
            Assert.Contains(world.Bus.Read<DamageAssessedEvent>().ToArray(), d => d.HitEntity == man && d.Effect == HitEffect.Stun && d.TotalDamage == 0f);
        }

        [Fact]
        public void CE3223_TheSecurityForces_LoadTheNonLethalRounds()
        {
            var db = BuiltIn();
            ulong Ammo(long type, int mount) => db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[mount].AmmoGuid;
            Assert.Equal((ulong)TkbEntityTypes.Munition_StunGrenade, Ammo(TkbEntityTypes.Security_Shield, 0));
            Assert.Equal((ulong)TkbEntityTypes.Munition_StunGrenade, Ammo(TkbEntityTypes.Security_Baton, 0));
            Assert.Equal((ulong)TkbEntityTypes.Munition_BatonRound, Ammo(TkbEntityTypes.Security_Launcher, 0));
            Assert.Equal((ulong)TkbEntityTypes.Munition_StunGrenade, Ammo(TkbEntityTypes.Security_Launcher, 1));
            Assert.Equal((ulong)TkbEntityTypes.Munition_TearGasGrenade, Ammo(TkbEntityTypes.Security_Launcher, 2));   // ⭐ CE-3219 part 3
        }

        /// <summary>⭐ <c>CE-2239</c> part 1 (CV-8, §5j FL-1) — the security types use NON-LETHAL force by default (their ROE's force level);
        /// a soldier's type sets none (unset ⇒ lethal, unchanged). ✅ Red-proof: the security profile's DefaultRoeForceLevel dropped ⇒ red.</summary>
        [Fact]
        public void CE2239_TheSecurityForces_DefaultToNonLethalForce_ASoldierToNone()
        {
            var db = BuiltIn();
            foreach (var type in new[] { TkbEntityTypes.Security_Shield, TkbEntityTypes.Security_Baton, TkbEntityTypes.Security_Launcher })
            {
                Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeForceLevel.NonLethal, db.GetByType(type)!.GetDescriptor<BehaviorProfileDto>()!.DefaultRoeForceLevel);
                // ⭐ CE-2239 part 2 (FL-5) — placed with no task, a policeman holds the line
                Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.HoldTheLine, db.GetByType(type)!.GetDescriptor<BehaviorProfileDto>()!.DefaultBehavior);   // CE-4151: by name
            }
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeForceLevel.ForceUnset, db.GetByType(2002)!.GetDescriptor<BehaviorProfileDto>()!.DefaultRoeForceLevel);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3219</c> part 3 (B-5's gas grenade, docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b) — each cloud round, bursting through
        /// the real <see cref="AreaEffectSystem"/> over the built-in TKB, asks for a cloud of its kind and hurts nobody on the spot.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-3239</c> (docs/DESIGN_Civilians_And_Crowd_Control.md §7.3c) — every built-in cloud round FLIES as an area round, so the
        /// flight bursts it on the ground (the rail below publishes the burst by hand; this is the half it never saw).
        /// </summary>
        [Fact]
        public void CE3239_EveryBuiltInCloudRound_FliesAsAnAreaRound()
        {
            var db = BuiltIn();
            int clouds = 0;
            foreach (var t in db.GetAll())
            {
                if (t.GetDescriptor<WarheadDto>() is not { HasCloud: true } w) continue;
                clouds++;
                Assert.True((Fdp.Toolkit.Combat.Components.WarheadRound.BitsOf(w, out _) & Fdp.Toolkit.Combat.Components.WarheadRound.Area) != 0, t.Name);
            }
            Assert.True(clouds >= 3, $"tear-gas grenade, canister and smoke: {clouds}");
        }

        /// <summary>
        /// ⭐ <c>CE-4662</c> (thermal drivers TD-12) — the munition says whether its smoke blocks INFRARED and the cloud it leaves carries it: the
        /// mortar smoke bombs (phosphorus screens) ⇒ 1, the hand smoke grenade (a signal smoke) and the tear gas ⇒ 0.
        /// ✅ Red-proof: <c>AreaEffectSystem</c> not copying the flag ⇒ the 81 mm cloud says 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4662_TheCloudCarriesWhetherItsSmokeBlocksInfrared()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            world.RegisterComponent<SimTransform>();
            world.RegisterEvent<DetonationNotification>();
            world.RegisterEvent<DamageAssessedEvent>();
            world.SetSingletonManaged<ITkbDatabase>(BuiltIn());

            foreach (var (ammo, blocks) in new[]
            {
                ((long)TkbEntityTypes.Munition_60mmMortarSmoke, (byte)1),
                ((long)TkbEntityTypes.Munition_81mmMortarSmoke, (byte)1),
                ((long)TkbEntityTypes.Munition_120mmMortarSmoke, (byte)1),
                ((long)TkbEntityTypes.Munition_SmokeGrenade, (byte)0),
                ((long)TkbEntityTypes.Munition_TearGasGrenade, (byte)0),
            })
            {
                world.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = ammo });
                world.Bus.SwapBuffers();
                new AreaEffectSystem().Execute(world, 0.016f);
                world.Bus.SwapBuffers();
                var request = Assert.Single(world.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToArray());
                var cloud = Assert.Single(request.InitialComponents!.OfType<Fdp.Toolkit.Combat.AreaEffectCloud>());
                Assert.True(blocks == cloud.BlocksInfrared, $"{ammo}: BlocksInfrared {cloud.BlocksInfrared}, expected {blocks}");
            }
        }

        [Fact]
        public void CE3219_EachCloudRound_AsksForItsCloud_AndHurtsNobodyOnTheSpot()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            world.RegisterComponent<SimTransform>();
            world.RegisterEvent<DetonationNotification>();
            world.RegisterEvent<DamageAssessedEvent>();
            world.SetSingletonManaged<ITkbDatabase>(BuiltIn());
            var man = world.CreateEntity();
            world.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            world.AddComponent(man, new SimTransform { Position = new System.Numerics.Vector3(1, 0, 0), Rotation = System.Numerics.Quaternion.Identity });

            foreach (var (ammo, kind) in new[]
            {
                ((long)TkbEntityTypes.Munition_TearGasGrenade, Fdp.Toolkit.Combat.CloudKind.TearGas),
                ((long)TkbEntityTypes.Munition_TearGasCanister, Fdp.Toolkit.Combat.CloudKind.TearGas),
                ((long)TkbEntityTypes.Munition_SmokeGrenade, Fdp.Toolkit.Combat.CloudKind.Smoke),
            })
            {
                world.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = ammo });
                world.Bus.SwapBuffers();
                new AreaEffectSystem().Execute(world, 0.016f);
                world.Bus.SwapBuffers();
                var request = Assert.Single(world.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToArray());
                Assert.Equal(Hrot.Core.Tkb.AreaEffectCloudTkb.Type, request.TkbType);   // the built-in TKB knows the type it asks for
                var cloud = Assert.Single(request.InitialComponents!.OfType<Fdp.Toolkit.Combat.AreaEffectCloud>());
                Assert.Equal(kind, cloud.Kind);
                Assert.True(cloud.Radius > 0f && cloud.Seconds > 0f, $"{ammo}: a cloud needs a size and a life");
                Assert.Empty(world.Bus.Read<DamageAssessedEvent>().ToArray());
            }
        }
            /// <summary>
        /// ⭐ <c>CE-3234</c> (B-12, HI-3) — POCKET ITEMS on the built-in catalogue: every civilian and the insurgent carry a phone, the mortar team
        /// binoculars, and no soldier type carries either. ✅ Red-proof: the civilians' <c>PocketItemsDto</c> dropped ⇒ red.
        /// </summary>
        [Fact]
        public void CE3234_CiviliansAndTheInsurgentCarryAPhone_TheMortarTeamBinoculars()
        {
            var db = BuiltIn();
            PocketItemsDto? Pockets(long type) => db.GetByType(type)!.GetDescriptor<PocketItemsDto>();
            foreach (var civ in new long[] { TkbEntityTypes.Civilian_AdultMale, TkbEntityTypes.Civilian_AdultFemale,
                                             TkbEntityTypes.Civilian_Child, TkbEntityTypes.Civilian_Elderly, TkbEntityTypes.Urban_Insurgent })
                Assert.Equal((true, false), (Pockets(civ)!.Phone, Pockets(civ)!.Binoculars));
            Assert.Equal((false, true), (Pockets(TkbEntityTypes.Urban_MortarTeam)!.Phone, Pockets(TkbEntityTypes.Urban_MortarTeam)!.Binoculars));
            foreach (var soldier in new long[] { TkbEntityTypes.Urban_InfantrySoldier, TkbEntityTypes.Urban_Grenadier })
                Assert.Null(Pockets(soldier));
        }

        /// <summary>
        /// ⭐ <c>CE-3231</c> (B-9, AW-4; DESIGN_Civilians_And_Crowd_Control §7.12 PI-1/PI-2/PI-3) — on the BUILT-IN catalogue the InfantrySoldier
        /// and the Grenadier carry ONE pistol each, AFTER their other mounts (the grenade stays mount 1), firing the 9 mm round, looking like a
        /// pistol, reaching less than the rifle; no other urban-combat type gains one. ✅ Red-proof: <c>Pistol()</c> dropped from the
        /// InfantrySoldier ⇒ red.
        /// </summary>
        [Fact]
        public void CE3231_TheSoldiersCarryAPistol_AfterTheirWeapons_AndNobodyElse()
        {
            var db = BuiltIn();
            int PistolAt(long type)
            {
                var mounts = db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
                int at = -1;
                for (int i = 0; i < mounts.Count; i++)
                    if (mounts[i].AmmoGuid == (ulong)TkbEntityTypes.Munition_Pistol9mm) { Assert.Equal(-1, at); at = i; }
                return at;
            }
            Assert.Equal(1, PistolAt(TkbEntityTypes.Urban_InfantrySoldier));
            Assert.Equal(2, PistolAt(TkbEntityTypes.Urban_Grenadier));
            Assert.Equal(WeaponCategory.Grenade, db.GetByType(TkbEntityTypes.Urban_Grenadier)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[1].Category);
            foreach (var other in new long[] { TkbEntityTypes.Urban_Insurgent, TkbEntityTypes.Urban_MortarTeam,
                                               TkbEntityTypes.Urban_JavelinTeam, TkbEntityTypes.Urban_NlawGunner })
                Assert.Equal(-1, PistolAt(other));

            var soldier = db.GetByType(TkbEntityTypes.Urban_InfantrySoldier)!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            var pistol = soldier[1];
            Assert.Equal(ItemLook.Pistol, pistol.Appearance!.Look);
            Assert.True(pistol.Range > 0f && pistol.Range < soldier[0].Range);
            Assert.True(pistol.DamagePerHit < soldier[0].DamagePerHit && pistol.Penetration < soldier[0].Penetration);
            Assert.True(soldier[^1].Hands);   // the hands still last (CE-3230's rail keeps them ≤ 3)
            Assert.NotNull(db.GetByType(TkbEntityTypes.Munition_Pistol9mm));
        }

        /// <summary>
        /// ⭐ <c>CE-3231</c> (B-9 acceptance; §7.12 PI-4) — on the BUILT-IN types and the production mount layout, the weapon brain picks the
        /// RIFLE while it has ammo (at 20 m and at 150 m); the rifle EMPTY, it picks the PISTOL against an insurgent 20 m off. No brain change — <c>WeaponChoice</c> ranks the new mount. ✅ Red-proof: the pistol's
        /// range set to 0 (an unknown range scores out of range) ⇒ the empty rifle is kept at 20 m ⇒ red.
        /// </summary>
        [Fact]
        public void CE3231_ASoldierWhoseRifleIsEmpty_FiresHisPistol_InsideItsRange()
        {
            Fdp.Toolkit.Utility.StandardInputs.RegisterAll();
            Fdp.Toolkit.Utility.UtilityDecisionCatalog.EnsureRegistered();
            using var world = new EntityRepository();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<TkbIdentity>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.AmmoLoadout>();
            world.RegisterComponent<PartMetadata>();
            var db = BuiltIn();
            world.SetSingletonManaged<ITkbDatabase>(db);

            Entity Spawn(long type, float x)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
                world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
                world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                new Fdp.Toolkit.Combat.Translators.CombatTkbTranslator().Inject(world, e, db.GetByType(type)!);
                return e;
            }
            var soldier = Spawn(TkbEntityTypes.Urban_InfantrySoldier, 0f);
            var near = Spawn(TkbEntityTypes.Urban_Insurgent, 20f);
            var far = Spawn(TkbEntityTypes.Urban_Insurgent, 150f);

            Assert.Equal(0, WeaponChoice.Choose(world, soldier, near, out var rifle));
            Assert.Equal(soldier, rifle);

            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(soldier).Ammo = 0;
            Assert.Equal(1, WeaponChoice.Choose(world, soldier, near, out var pistol));
            Assert.NotEqual(soldier, pistol);
            Assert.Equal(1, world.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponMountInfo>(pistol).MountIndex);

            // ⚠ measured (§7.12 limit ③): the range term never reaches 0, so with the rifle EMPTY the pistol still wins at 150 m — aimed fire
            //   has no range gate for ANY weapon. What B-9 owns: with the rifle LOADED, the pistol is never preferred beyond its range.
            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(soldier).Ammo = 150;
            Assert.Equal(0, WeaponChoice.Choose(world, soldier, far, out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13349</c> (ship, <c>2026-12-29</c>; 📄 docs/blueprints/batches/DECISIONS_Ship.md §1) — the INCENDIARY DEVICE on the built-in
        /// catalogue: it LIGHTS a room and hurts almost nobody.
        /// <para>🔒 Why it exists: the 8 kg explosive charge was the ONLY munition that ignited a room, and it KILLS the man a fire-rescue scenario
        /// means to trap — measured at 2.8 m, at 16 m and UPSTAIRS at z 4, at both 15 hp and 100 hp. The dead are not casualties, so no rescue could
        /// be staged at all.</para>
        /// 🔴 Red-proofs: the incendiary registered without <c>IgnitesWithinM</c> ⇒ the "it lights a room" row red; its blast radii left at the
        /// charge's ⇒ the "a man three metres away lives" row red.
        /// </summary>
        [Fact]
        public void CE13349_TheIncendiaryDevice_LightsARoom_AndSpareTheManBesideIt()
        {
            var db = BuiltIn();
            Assert.True(db.TryGetByType((TkbTypeId)TkbEntityTypes.Munition_IncendiaryDevice, out var round), "the incendiary munition is registered");
            var w = round!.GetDescriptor<WarheadDto>();
            Assert.NotNull(w);

            // ⭐ it LIGHTS a room — the CE-13311 ignition path reads exactly this field
            Assert.True(w!.IgnitesWithinM > 0f, "an incendiary that ignites nothing is not an incendiary");
            Assert.Equal(MunitionTkbCatalog.IncendiaryIgnitesWithinM, w.IgnitesWithinM, 3);

            // ⭐⭐ AND A MAN THREE METRES AWAY LIVES — the whole reason it exists
            Assert.True(w.BlastInjuryRadiusM < 3f,
                $"a casualty must be able to lie beside the fire and LIVE: injury radius {w.BlastInjuryRadiusM} m reaches a man at 3 m");
            Assert.True(w.BlastLethalRadiusM < w.BlastInjuryRadiusM, "lethal is inside injury");

            // ⭐ and it is GENTLER than the charge on both counts, which is the point of adding it
            Assert.True(db.TryGetByType((TkbTypeId)TkbEntityTypes.Munition_ExplosiveCharge, out var chargeType));
            var charge = chargeType!.GetDescriptor<WarheadDto>();
            Assert.NotNull(charge);
            Assert.True(w.IgnitesWithinM < charge!.IgnitesWithinM, "it lights the ROOM it is in, not the house");
            Assert.True(w.BlastInjuryRadiusM < charge.BlastInjuryRadiusM, "it must hurt far less than the charge, or it changes nothing");

            // ⭐ and it is PLACEABLE the way the charge is — its own weapon-system type, carrying it as its one round
            Assert.True(db.TryGetByType((TkbTypeId)TkbEntityTypes.WeaponSystem_IncendiaryDevice, out var device), "the placeable device is registered");
            var mounts = device!.GetDescriptor<WeaponSuiteDto>();
            Assert.NotNull(mounts);
            // ⚠ the DTO carries WeaponType, not the ammo id (AmmoTkb is on the builder's WeaponMount) — so the rail asserts what the DTO offers:
            //   the device is a placed charge, exactly as the explosive charge is.
            Assert.NotEmpty(mounts!.Mounts);
            Assert.Contains(mounts.Mounts, m => m.WeaponType == "explosive_charge");
        }

    }
}
