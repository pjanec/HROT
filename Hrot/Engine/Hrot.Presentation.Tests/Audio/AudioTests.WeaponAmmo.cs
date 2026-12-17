using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.UI.Common.Audio;
using Xunit;

namespace Hrot.Presentation.Tests.Audio;

/// <summary>
/// ⭐⭐ R-1066 (docs/designs/audio/DESIGN_Procedural_Sound_Models.md §2a) — a shot's sound is its WEAPON and its AMMUNITION: <c>SoundTkbCatalog.ShotFor</c> resolves
/// ① the weapon's per-ammunition entry · ② the weapon's set · ③ the ammunition's set · ④ the shooter type's set · ⑤ the size default, per field; the built-in weapons name their sound type; the
/// spawner queues it with the shot. 🔴 Red-proofs: see each test.
/// </summary>
public sealed partial class AudioTests
{
    private const long TestWeapon = 990001, TestAmmoPaired = 990002, TestAmmoOther = 990003, TestShooter = 990004, TestEmptyWeapon = 990005;

    private static ITkbDatabase TkbWithSets()
    {
        var tkb = HrotEnvironment.CreateTkb();
        void Add(long type, SoundSetDto set)
        {
            var t = new TkbTemplate("R1066 test " + type, type);
            t.AddDescriptor(new TkbMasterDto { CustomName = "R1066 test " + type, HideFromPalette = true });
            t.AddDescriptor(set);
            tkb.Register(t);
        }
        Add(TestWeapon, new SoundSetDto
        {
            Shot = TkbEntityTypes.Sound_ShotPistol, Burst = TkbEntityTypes.Sound_BurstSmg,
            ByAmmo = { new SoundByAmmoDto { Ammo = TestAmmoPaired, Shot = TkbEntityTypes.Sound_ShotRifleAk } },   // the pair: this round from THIS weapon (a subsonic one)
        });
        Add(TestEmptyWeapon, new SoundSetDto());                                                              // a weapon that names nothing
        Add(TestAmmoPaired, new SoundSetDto { Shot = TkbEntityTypes.Sound_ShotLarge, Burst = TkbEntityTypes.Sound_BurstAutocannon });
        Add(TestAmmoOther, new SoundSetDto { Shot = TkbEntityTypes.Sound_ShotHowitzer });
        Add(TestShooter, new SoundSetDto { Shot = TkbEntityTypes.Sound_ShotMedium, ShotFar = TkbEntityTypes.Sound_ShotFarLarge, Burst = TkbEntityTypes.Sound_BurstMgHeavy });
        return tkb;
    }

    /// <summary>⭐ R-1066 §2a — first hit wins, per field: the weapon's ammunition entry beats the weapon's own set, which beats the ammunition's set, which beats the shooter's, which beats the size default.
    /// 🔴 Red-proof: <c>ShotFor</c> not passing <c>pair?.Shot</c> first ⇒ row 1; the weapon after the ammunition ⇒ row 2; the ammunition after the shooter ⇒ row 4.</summary>
    [Fact]
    public void R1066_AShotsSound_IsTheWeaponsAmmoEntry_ThenTheWeapon_ThenTheAmmunition_ThenTheShooter_ThenTheSizeDefault()
    {
        var tkb = TkbWithSets();
        Assert.Equal(TkbEntityTypes.Sound_ShotRifleAk, SoundTkbCatalog.ShotFor(tkb, TestAmmoPaired, 25f, TestShooter, TestWeapon).Near);   // ① the pair beats the weapon, the ammunition and the shooter
        Assert.Equal(TkbEntityTypes.Sound_BurstSmg, SoundTkbCatalog.ShotFor(tkb, TestAmmoPaired, 25f, TestShooter, TestWeapon).Burst);     // the pair names no burst ⇒ the weapon's own
        Assert.Equal(TkbEntityTypes.Sound_ShotPistol, SoundTkbCatalog.ShotFor(tkb, TestAmmoOther, 25f, TestShooter, TestWeapon).Near);     // ② another round: the weapon's own beats the ammunition's and the shooter's
        Assert.Equal(TkbEntityTypes.Sound_ShotPistol, SoundTkbCatalog.ShotFor(tkb, 0, 25f, TestShooter, TestWeapon).Near);                 // no round named: the weapon's own
        Assert.Equal(TkbEntityTypes.Sound_ShotHowitzer, SoundTkbCatalog.ShotFor(tkb, TestAmmoOther, 25f, TestShooter, 0).Near);            // ③ no weapon: the ammunition's beats the shooter's
        Assert.Equal(TkbEntityTypes.Sound_ShotMedium, SoundTkbCatalog.ShotFor(tkb, 0, 25f, TestShooter, 0).Near);                          // ④ no weapon, no ammunition set: the shooter's
        Assert.Equal(TkbEntityTypes.Sound_ShotFarLarge, SoundTkbCatalog.ShotFor(tkb, 0, 25f, TestShooter, TestWeapon).Far);                // per field: the weapon names no far shot ⇒ the shooter's
        Assert.Equal((TkbEntityTypes.Sound_ShotSmall, TkbEntityTypes.Sound_ShotFarSmall, TkbEntityTypes.Sound_Burst), SoundTkbCatalog.ShotFor(tkb, 0, 25f, 0, 0));   // ⑤ nothing named: the size default
    }

    /// <summary>⭐ R-1066 §2a — a weapon that names no sound falls to the ammunition's set, then the shooter's, then the generic (not to silence); an unknown weapon type is no weapon.
    /// 🔴 Red-proof: the shooter checked before the ammunition ⇒ row 1 reads the shooter's medium shot.</summary>
    [Fact]
    public void R1066_AWeaponWithNoSet_FallsToTheAmmunitionsSet_ThenTheShootersThenTheGeneric()
    {
        var tkb = TkbWithSets();
        Assert.Equal(TkbEntityTypes.Sound_ShotHowitzer, SoundTkbCatalog.ShotFor(tkb, TestAmmoOther, 25f, TestShooter, TestEmptyWeapon).Near);
        Assert.Equal(TkbEntityTypes.Sound_ShotMedium, SoundTkbCatalog.ShotFor(tkb, 0, 25f, TestShooter, TestEmptyWeapon).Near);
        Assert.Equal(TkbEntityTypes.Sound_ShotSmall, SoundTkbCatalog.ShotFor(tkb, 0, 25f, 0, TestEmptyWeapon).Near);
        Assert.Equal(TkbEntityTypes.Sound_ShotSmall, SoundTkbCatalog.ShotFor(tkb, 0, 25f, 0, 123456789L).Near);   // a weapon type nobody registered
    }

    /// <summary>⭐ R-1066 — the built-in weapons name their sound type (by <c>WeaponType</c>), every weapon type is a registered hidden TKB type whose sounds are models that exist, and the weapons with
    /// no model of their own (the M4, the minigun) name none. 🔴 Red-proof: a name moved to another type in <c>WeaponByName</c> (the PKM ⇒ the heavy MG) ⇒ its row; a weapon type's burst naming a clip with no model ⇒ the model row.</summary>
    [Fact]
    public void R1066_TheBuiltInWeapons_NameTheirSoundType_AndEveryTypeIsRegisteredWithModelsThatExist()
    {
        var tkb = HrotEnvironment.CreateTkb();
        WeaponMountDto Mount(long entity, int i = 0) { Assert.True(tkb.TryGetByType(entity, out var t), $"{entity}"); return t!.GetDescriptor<WeaponSuiteDto>()!.Mounts[i]; }
        var expected = new (long Entity, long Weapon)[]
        {
            (TkbEntityTypes.Infantry_MachineGunnerPkm, TkbEntityTypes.Sound_WeaponMgM240),
            (TkbEntityTypes.Urban_MiddleEastMachineGunner, TkbEntityTypes.Sound_WeaponMgM240),
            (TkbEntityTypes.Urban_MiddleEastFighter, TkbEntityTypes.Sound_WeaponAk),
            (TkbEntityTypes.Urban_AfghanFighter, TkbEntityTypes.Sound_WeaponAk),
            (TkbEntityTypes.WeaponSystem_M2Hmg, TkbEntityTypes.Sound_WeaponMgHeavy),
            (TkbEntityTypes.WeaponSystem_DshkHmg, TkbEntityTypes.Sound_WeaponMgHeavy),
            (TkbEntityTypes.WeaponSystem_Zu23, TkbEntityTypes.Sound_WeaponAutocannon),
            (TkbEntityTypes.WeaponSystem_Glock17, TkbEntityTypes.Sound_WeaponPistol),
            (TkbEntityTypes.WeaponSystem_PickUpPistol, TkbEntityTypes.Sound_WeaponPistol),
            (TkbEntityTypes.Infantry_Sniper, TkbEntityTypes.Sound_WeaponSniper),
            (TkbEntityTypes.Infantry_Marksman, TkbEntityTypes.Sound_WeaponSniper),
            (TkbEntityTypes.Infantry_MarksmanSvd, TkbEntityTypes.Sound_WeaponSniper),
            (TkbEntityTypes.WeaponSystem_Howitzer105, TkbEntityTypes.Sound_WeaponHowitzer),
            (TkbEntityTypes.Infantry_Rifleman, 0L),            // the M4: the default model (7301 / 7307), no type of its own
            (TkbEntityTypes.WeaponSystem_M4A1, 0L),
            (TkbEntityTypes.WeaponSystem_M134Minigun, 0L),     // no minigun model yet
        };
        foreach (var (entity, weapon) in expected)
            Assert.Equal(weapon, SoundTkbCatalog.WeaponTypeOf(Mount(entity)));
        Assert.Equal(0L, SoundTkbCatalog.WeaponTypeOf(null));
        Assert.Equal(777L, SoundTkbCatalog.WeaponTypeOf(new WeaponMountDto { WeaponGuid = 777, WeaponType = "PKM_LMG" }));   // a weapon a person authored (its own TKB type) beats the name

        foreach (var (type, (name, set)) in SoundTkbCatalog.WeaponSounds)
        {
            Assert.True(tkb.TryGetByType(type, out var t) && t!.GetDescriptor<SoundSetDto>() is not null, $"{name} registered with its set");
            Assert.True(t!.GetDescriptor<TkbMasterDto>()!.HideFromPalette);
            foreach (long clip in new[] { set.Shot, set.Burst }.Where(c => c != 0))
            {
                string model = SoundTkbCatalog.SoundOf(tkb, clip)!.Model;
                Assert.NotEmpty(model);
                Assert.True(File.Exists(Path.Combine(ModelFixtures.Folder(), model + ".json")), $"{name}: model {model}");
            }
        }
        Assert.Equal(TkbEntityTypes.Sound_BurstMgM240, SoundTkbCatalog.WeaponSounds[TkbEntityTypes.Sound_WeaponMgM240].Set.Burst);
        Assert.Equal(TkbEntityTypes.Sound_BurstMgHeavy, SoundTkbCatalog.WeaponSounds[TkbEntityTypes.Sound_WeaponMgHeavy].Set.Burst);
        Assert.Equal(TkbEntityTypes.Sound_BurstRifleAk, SoundTkbCatalog.WeaponSounds[TkbEntityTypes.Sound_WeaponAk].Set.Burst);
        Assert.Equal(TkbEntityTypes.Sound_BurstSmg, SoundTkbCatalog.WeaponSounds[TkbEntityTypes.Sound_WeaponSmg].Set.Burst);
        Assert.Equal(TkbEntityTypes.Sound_BurstAutocannon, SoundTkbCatalog.WeaponSounds[TkbEntityTypes.Sound_WeaponAutocannon].Set.Burst);
    }

    /// <summary>⭐ R-1066 — through the real spawner and layer: a PKM machine gunner's burst plays the M240 model's rounds, an insurgent's single shot the AK model, a sniper's the sniper model, a heavy MG's the heavy
    /// burst; a rifleman (no weapon type) still plays the default M4 sounds. 🔴 Red-proof: the spawner not passing <c>WeaponTypeOf(mount)</c> ⇒ every row plays the default; the M240's burst naming the AK ⇒ row 1.</summary>
    [Fact]
    public void R1066_AnM240BurstPlaysTheM240Model_AnAkShotTheAkModel_ASniperTheSniperModel_ARiflemanTheDefault()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var (layer, output) = Listening(world, tkb, me);
        var at = new Vector3(30f, 0f, 0f);

        long Heard(long entityType, int shots = 1)
        {
            var shooter = Unit(world, entityType, at);
            for (int k = 0; k < 14; k++) layer.Update(0.12f);   // the last gun's tail has played
            output.Played.Clear();
            for (int k = 0; k < shots; k++) { Fire(world, shooter); layer.Update(0.05f); }
            for (int k = 0; k < 4; k++) layer.Update(0.05f);   // the sound travels 30 m (87 ms)
            var types = output.Played.Select(v => SoundClipLibrary.TypeOf(v.Clip)).Where(t => t is not (TkbEntityTypes.Sound_Wind or TkbEntityTypes.Sound_Footsteps)).Distinct().ToArray();
            Assert.True(types.Length == 1, $"{entityType}: heard {string.Join(",", types)}");
            return types[0];
        }

        Assert.Equal(TkbEntityTypes.Sound_BurstMgM240, Heard(TkbEntityTypes.Infantry_MachineGunnerPkm, 3));
        Assert.Equal(TkbEntityTypes.Sound_ShotRifleAk, Heard(TkbEntityTypes.Urban_MiddleEastFighter));
        Assert.Equal(TkbEntityTypes.Sound_ShotMedium, Heard(TkbEntityTypes.Infantry_Sniper));
        Assert.Equal(TkbEntityTypes.Sound_BurstMgHeavy, Heard(TkbEntityTypes.WeaponSystem_M2Hmg, 3));
        Assert.Equal(TkbEntityTypes.Sound_ShotSmall, Heard(TkbEntityTypes.Infantry_Rifleman));                    // the M4: the default, unchanged
    }
}
