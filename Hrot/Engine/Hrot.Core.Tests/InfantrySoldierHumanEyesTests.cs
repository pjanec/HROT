using System.Linq;
using Fdp.Interfaces;
using Hrot.Core;
using Hrot.Core.Tkb;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Hrot.Map.Common.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3890</c> (coordinator K-5) — the soldier with HUMAN EYES (2029) is the InfantrySoldier (2002) in everything but his field of view:
    /// the same parts, the same weapons, the same vision and hearing ranges, and 200° instead of 360°. 📐 <c>ld-sentry-surprise</c> authored the 200°
    /// as a <c>PerceptionReceptor</c> block, ignored on load since CE-168 (its sentry saw all round, like its 360° control). 🔴 Red-proof: the template
    /// built at 360° ⇒ red.
    /// </summary>
    public class InfantrySoldierHumanEyesTests
    {
        [Fact]
        public void CE3890_TheHumanEyedSoldier_IsTheInfantrySoldier_With200DegreeEyes()
        {
            ITkbDatabase tkb = HrotEnvironment.CreateTkb();
            Assert.True(tkb.TryGetByType(TkbEntityTypes.Urban_InfantrySoldier, out var rifleman));
            Assert.True(tkb.TryGetByType(TkbEntityTypes.Urban_InfantrySoldierHumanEyes, out var sentry));
            var parts = rifleman!.GetAllDescriptors().Select(d => (d.Type, d.PartId)).Where(d => d.Type.Name != "MasterDescriptor").OrderBy(d => d.Type.FullName).ThenBy(d => d.PartId).ToArray();
            var theirs = sentry!.GetAllDescriptors().Select(d => (d.Type, d.PartId)).Where(d => d.Type.Name != "MasterDescriptor").OrderBy(d => d.Type.FullName).ThenBy(d => d.PartId).ToArray();
            Assert.Equal(parts, theirs);
            var eyes = sentry.GetDescriptor<SensorCapabilitiesDto>()!;
            var his = rifleman.GetDescriptor<SensorCapabilitiesDto>()!;
            Assert.Equal(200f, eyes.FieldOfViewDegrees);
            Assert.Equal(360f, his.FieldOfViewDegrees);
            Assert.Equal(his.VisionRange, eyes.VisionRange);
            Assert.Equal(his.HearingRange, eyes.HearingRange);
            Assert.Equal(rifleman.GetDescriptor<WeaponSuiteDto>()!.Mounts.Select(m => m.Category), sentry.GetDescriptor<WeaponSuiteDto>()!.Mounts.Select(m => m.Category));
        }
    }
}
