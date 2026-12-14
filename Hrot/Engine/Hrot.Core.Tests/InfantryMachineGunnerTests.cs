using System.Linq;
using Fdp.Core;
using Fdp.Interfaces;
using Hrot.Core;
using Hrot.Core.Tkb;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ <c>CE-2562</c> (behaviors, 2026-12-14) — the regular infantry MACHINE GUNNER (2028) is the InfantrySoldier (2002) in everything but his
    /// weapon: the same template parts (so the same stance, stress, look, under-fire move, injury, senses and animation reach him), with the squad's
    /// machine gun as mount 0 and his pistol as mount 1. 📐 pc-defend-house: NED's gunner types (207 / 208) carried the gun but none of the
    /// infantry soldier's parts — they walked to their posts and never fired. 🔴 Red-proof: drop a part from the gunner (e.g. the animation) ⇒ red.
    /// </summary>
    public class InfantryMachineGunnerTests
    {
        [Fact]
        public void CE2562_TheMachineGunner_IsTheInfantrySoldier_WithTheMachineGunAsMountZero()
        {
            ITkbDatabase tkb = HrotEnvironment.CreateTkb();
            Assert.True(tkb.TryGetByType(UrbanCombatTkbCatalog.TkbInfantrySoldier, out var rifleman));
            Assert.True(tkb.TryGetByType(UrbanCombatTkbCatalog.TkbInfantryMachineGunner, out var gunner));
            var parts = rifleman!.GetAllDescriptors().Select(d => (d.Type, d.PartId)).Where(d => d.Type.Name != "MasterDescriptor").OrderBy(d => d.Type.FullName).ThenBy(d => d.PartId).ToArray();
            var theirs = gunner!.GetAllDescriptors().Select(d => (d.Type, d.PartId)).Where(d => d.Type.Name != "MasterDescriptor").OrderBy(d => d.Type.FullName).ThenBy(d => d.PartId).ToArray();
            Assert.Equal(parts, theirs);
            var suite = gunner.GetDescriptor<WeaponSuiteDto>()!;
            Assert.Equal(rifleman.GetDescriptor<WeaponSuiteDto>()!.Mounts.Count, suite.Mounts.Count);   // the same mounts after his weapons (the hands)
            Assert.Equal(WeaponCategory.MachineGun, suite.Mounts[0].Category);
            Assert.True(suite.Mounts[0].RateOfFire > 0f, "a cyclic rate: the burst rule (R-2167) needs it");
            var pistol = rifleman.GetDescriptor<WeaponSuiteDto>()!.Mounts[1];
            Assert.Equal(pistol.AmmoGuid, suite.Mounts[1].AmmoGuid);
        }
    }
}
