using System.Collections.Generic;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Core.FlightRecorder;
using Fdp.Core.FlightRecorder.Metadata;
using Fdp.Interfaces;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐ <c>CE-3841</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-4, §9 V-1) — the water capability is TKB data on <c>Gen.Locomotion</c>, stamped onto
    /// <see cref="Locomotion"/> on every node with the class defaults applied; read through ONE helper that needs no <see cref="VehicleParams"/>.
    /// </summary>
    public sealed class LocomotionWaterTests
    {
        private static Locomotion Stamp(LocomotionDto dto)
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Locomotion>();
            var e = repo.CreateEntity();
            var t = new TkbTemplate("type", 9701);
            t.AddDescriptor(dto);
            new LocomotionTkbTranslator().Inject(repo, e, t);
            return repo.GetComponentRO<Locomotion>(e);
        }

        /// <summary>
        /// The class defaults when the type authors nothing (wheeled 0.3, tracked 1.0 and tracks, an amphibian floats at 1.1 and swims at 2.0); an authored figure wins; an
        /// amphibian on tracks says so. 🔴 Red-proof: the translator stamps <c>dto.FordingDepthM</c> raw (no default) ⇒ the unauthored rows read 0.
        /// </summary>
        [Theory]
        [InlineData(LocomotionClass.Wheeled, 0f, 0f, 0, 0.3f, 0f, 0)]
        [InlineData(LocomotionClass.Tracked, 0f, 0f, 0, 1.0f, 0f, 1)]
        [InlineData(LocomotionClass.Amphibious, 0f, 0f, 0, 1.1f, 2.0f, 0)]
        [InlineData(LocomotionClass.Amphibious, 1.1f, 3.6f, 1, 1.1f, 3.6f, 1)]   // the AAV7 (A-1)
        [InlineData(LocomotionClass.Wheeled, 0.76f, 0f, 0, 0.76f, 0f, 0)]         // a HMMWV
        [InlineData(LocomotionClass.Pedestrian, 0f, 0f, 0, 0f, 0f, 0)]            // a man never "fords" on the vehicle mesh
        public void CE3841_TheTranslatorStampsTheWaterFigures_WithTheClassDefaults(LocomotionClass cls, float depth, float water, byte tracks,
                                                                                 float expectDepth, float expectWater, byte expectTracks)
        {
            var l = Stamp(new LocomotionDto { Class = cls, FordingDepthM = depth, WaterSpeedMps = water, Tracks = tracks });
            Assert.Equal(cls, l.Class);
            Assert.Equal(expectDepth, l.FordingDepthM, 3);
            Assert.Equal(expectWater, l.WaterSpeedMps, 3);
            Assert.Equal(expectTracks, l.Tracks);
        }

        /// <summary>
        /// ⭐ "a HMMWV reads 0.76 on a node with no <see cref="VehicleParams"/>" (CE-3730: a split cluster builds the path request there) — the depth comes from the stamped
        /// <see cref="Locomotion"/>; a body with only a <see cref="VehicleParams"/> preset (a harness hull) reads its class default; a body with nothing reads 0.
        /// 🔴 Red-proof: <c>Locomotions.FordingDepthM</c> ignores the component ⇒ the HMMWV reads the wheeled default 0.3.
        /// </summary>
        [Fact]
        public void CE3841_TheDepthIsReadFromLocomotion_OnANodeWithNoVehicleParams()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Locomotion>();
            repo.RegisterComponent<VehicleParams>();
            var hmmwv = repo.CreateEntity();
            var t = new TkbTemplate("HMMWV", 9702);
            t.AddDescriptor(new LocomotionDto { Class = LocomotionClass.Wheeled, FordingDepthM = 0.76f });
            new LocomotionTkbTranslator().Inject(repo, hmmwv, t);
            Assert.False(repo.HasComponent<VehicleParams>(hmmwv));
            Assert.Equal(0.76f, Locomotions.FordingDepthM(repo, hmmwv), 3);

            var harnessTank = repo.CreateEntity();
            repo.AddComponent(harnessTank, new VehicleParams { Class = VehicleClass.Tank });
            Assert.Equal(Locomotions.TrackedFordingDepthM, Locomotions.FordingDepthM(repo, harnessTank), 3);

            var nothing = repo.CreateEntity();
            Assert.Equal(0f, Locomotions.FordingDepthM(repo, nothing));
        }

        /// <summary>
        /// ⭐ The replay check (§8a): CE-3841 GREW the recorded <see cref="Locomotion"/> (1 → 12 bytes). A recording made before it still LOADS — its Locomotion chunks are reported as
        /// changed and skipped (CE-4628), never a refusal — while one made with the current layout is not skipped. 🔴 Red-proof: <c>SchemaValidator</c>'s size and hash tests
        /// disabled ⇒ the old recording's 1-byte chunks are not reported (they would be copied into 12-byte slots).
        /// </summary>
        [Fact]
        public void CE3841_ARecordingMadeBeforeTheWaterFields_StillLoads_ItsLocomotionSkipped()
        {
            Assert.Equal(12, TypeLayout.SizeOf(typeof(Locomotion)));
            ComponentSchemaInfo Info(int size, ulong hash) => new() { Name = typeof(Locomotion).FullName!, Size = size, LayoutHash = hash, IsManaged = false };
            var before = new RecordingMetadata { SchemaManifest = new Dictionary<int, ComponentSchemaInfo> { [GlobalComponentIds.Locomotion] = Info(1, 0x1234UL) } };
            var changed = SchemaValidator.Validate(before);
            Assert.Contains(GlobalComponentIds.Locomotion, changed);

            var now = new RecordingMetadata { SchemaManifest = new Dictionary<int, ComponentSchemaInfo> { [GlobalComponentIds.Locomotion] = Info(12, ComponentLayoutHasher.ComputeHash(typeof(Locomotion))) } };
            Assert.DoesNotContain(GlobalComponentIds.Locomotion, SchemaValidator.Validate(now));
        }
    }
}
