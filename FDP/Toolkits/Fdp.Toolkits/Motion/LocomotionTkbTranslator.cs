using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-2168 (MD-A) — projects <c>Gen.Locomotion</c> onto the <see cref="Locomotion"/> component, on every node.</summary>
    public sealed class LocomotionTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(LocomotionDto); }

        public IEnumerable<Type> GetProducedComponents() { yield return typeof(Locomotion); }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            var dto = template.GetDescriptor<LocomotionDto>();
            if (dto == null || dto.Class == LocomotionClass.Unknown || !repo.IsComponentTypeRegistered<Locomotion>()) return;
            var loco = Of(dto);
            if (repo.HasComponent<Locomotion>(entity)) repo.SetComponent(entity, loco);
            else repo.AddComponent(entity, loco);
        }

        /// <summary>⭐ <c>CE-3841</c> (DESIGN_Vehicles_In_Water VW-4) — the component a <c>Gen.Locomotion</c> stamps: the class, and the water figures with the class defaults applied
        /// (<see cref="Locomotions.FordingDepthOf"/>, <see cref="Locomotions.WaterSpeedOf"/>, <see cref="Locomotions.TracksOf"/>) — so every reader on every node reads one number.</summary>
        public static Locomotion Of(LocomotionDto dto) => new()
        {
            Class = dto.Class,
            FordingDepthM = Locomotions.FordingDepthOf(dto.Class, dto.FordingDepthM),
            WaterSpeedMps = Locomotions.WaterSpeedOf(dto.Class, dto.WaterSpeedMps),
            Tracks = Locomotions.TracksOf(dto.Class, dto.Tracks) ? (byte)1 : (byte)0,
        };
    }
}
