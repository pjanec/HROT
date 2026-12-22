using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ <c>CE-13068</c> (📄 docs/designs/modern-front/DESIGN_Combat_Ugv.md §8 UG-4; R-4419) — the BATTERY of a type that does not fly (a ground robot): how long it runs
    /// powered. A flyer's battery is its <c>FlightParamsDto.EnduranceSeconds</c> (drained in the air); this one drains on time while the platform stands — the
    /// SAME <see cref="DroneBattery"/>, the same writer (<see cref="DroneBatterySystem"/>). ⚠ Design value, to tune.
    /// </summary>
    [Fdp.Toolkit.Tkb.Attributes.TkbDescriptor("Gen.Battery")]
    public record BatteryDto
    {
        /// <summary>Seconds of running on a full charge.</summary>
        public float EnduranceSeconds { get; init; } = 4f * 3600f;
    }

    /// <summary>
    /// ⭐ <c>CE-13068</c> (UG-4: "remote control, link and failsafe, battery and jamming are the drone's, widened from unmanned air to unmanned") — a NON-flying type
    /// with <see cref="BatteryDto"/> gets, at creation, what <see cref="FlightTkbTranslator"/> gives a drone: its <see cref="DroneBattery"/> (full), its
    /// <see cref="RadioLink"/> (lost until the motion node models it — <see cref="RadioLinkSystem"/> keys on the battery) and, flown from a ground station
    /// (<see cref="RemoteLinkDto"/>), its <see cref="DroneLink"/> telemetry. ⇒ the jammer, the station rule and the failsafe reach a robot through the drone's ONE path.
    /// </summary>
    public sealed class GroundBatteryTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(BatteryDto); }

        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(DroneBattery);
            yield return typeof(RadioLink);
            yield return typeof(DroneLink);
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<BatteryDto>() == null || template.GetDescriptor<FlightParamsDto>() != null) return;   // a flyer's battery is its flight's
            Ensure(repo, entity, new DroneBattery { Remaining01 = 1f });
            Ensure(repo, entity, new RadioLink { Lost = 1 });
            if (template.GetDescriptor<RemoteLinkDto>() != null) Ensure(repo, entity, new DroneLink());
        }

        private static void Ensure<T>(EntityRepository repo, Entity e, T value) where T : unmanaged
        {
            if (repo.IsComponentTypeRegistered<T>() && !repo.HasComponent<T>(e)) repo.AddComponent(e, value);   // a scenario's authored charge is kept
        }
    }
}
