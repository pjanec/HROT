using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Attributes;

namespace Hrot.SimHost.Tests;

/// <summary>
/// ⭐⭐⭐ <b><c>Q59-E</c> — a minimal <see cref="IDescriptorTranslator"/> so a unit test can supply the
/// component→descriptor knowledge the NETWORK layer supplies in production.</b>
///
/// <para>📄 <c>docs/blueprints/Architect_Question_59_…md</c> §7.3 · §9.3.</para>
///
/// <para>⭐⭐⭐ <b>Why the rails NEED this now, and why that makes them stronger.</b> Before <c>Q59-E</c> the
/// dirty-descriptor ordinal came from the JSON routing table — FDP code naming a NED grouping — so a unit
/// test got marks "for free" and never exercised the real mechanism. ⭐ Now the ordinal comes from the world's
/// <c>DescriptorOwnershipMap</c>, fed from translators. ⇒ ⛔ a test that contributes none would assert
/// <c>{} == {}</c> and prove nothing, while a test that contributes one exercises the WHOLE chain: applier →
/// component id → map → <c>SmartEgressUtil.MarkDirty</c>.</para>
///
/// <para>⚠ <b>The ordinals come from the DDS enum on purpose.</b> FDP no longer has a descriptor vocabulary —
/// that is the point of <c>Q59-E</c> — so a test that needs a concrete ordinal must name the network one,
/// exactly as a real translator does.</para>
/// </summary>
internal sealed class FakeDescriptorTranslator : IDescriptorTranslator
{
    private readonly IReadOnlyList<int> _targets;

    public FakeDescriptorTranslator(long ordinal, params int[] targetComponentIds)
    {
        DescriptorOrdinal = ordinal;
        _targets = targetComponentIds;
    }

    public long DescriptorOrdinal { get; }
    public IReadOnlyList<int> TargetComponentIds => _targets;

    public string TopicName => $"fake-{DescriptorOrdinal}";
    public TranslatorDirection Direction => TranslatorDirection.Egress;
    public long ReceivedSampleCount => 0;
    public long SentSampleCount => 0;

    public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    public void Dispose(int networkEntityId) { }

    // ⭐ Never exercised: this fake exists only to DECLARE a descriptor↔component pairing.
    public void PollIngress(Fdp.Interfaces.IEntityCommandBuffer ecb, Fdp.ModuleHost.Abstractions.ISimulationView view) { }
    public void ScanAndPublish(Fdp.ModuleHost.Abstractions.ISimulationView view) { }

    /// <summary>
    /// ⭐⭐ Contributes the production pairings for the attribute vocabulary's components, mirroring what
    /// <c>EntityInfoEgressTranslator</c> and <c>GeoSpatialEgressTranslator</c> declare.
    /// </summary>
    internal static void ContributeProductionPairings(EntityRepository repo)
        => AttributeInterpreterProvider.ContributeTranslators(repo, new[]
        {
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtEntityInfo,
                GlobalComponentIds.EntityInfo),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtWorldPos,
                GlobalComponentIds.SimTransform,
                GlobalComponentIds.NetworkTransform,
                GlobalComponentIds.NetworkVelocity),
            // ⭐ CE-3216 S1-0 — EntityScenarioClockEgressTranslator's pairing (the clock's two attributes write ScenarioClock)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtScenarioClock,
                GlobalComponentIds.ScenarioClock),
            // ⭐ B-4 / Details forms D2 — the replicated components the form attributes write (NedOwnershipGroupBinding: dtEntityDamage → Health, dtStanceIntent, dtWeather)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtEntityDamage,
                GlobalComponentIds.CombatHealth),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtStanceIntent,
                GlobalComponentIds.StanceIntent),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtWeather,
                GlobalComponentIds.WeatherConditions),
            // ⭐ CE-3420 (X-5) — the three production pairings this mirror lacked: EntityCombatProficiencyEgressTranslator (dt 150, declared since
            //   B-4), EntityWeaponPostureEgressTranslator and EntityPartDamageEgressTranslator (declared by X-5). CombatTemperament is BRAIN-LOCAL (TS-8).
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtCombatProficiency,
                GlobalComponentIds.CombatProficiency),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtWeaponPosture,
                GlobalComponentIds.WeaponPosture),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtPartDamage,
                GlobalComponentIds.PartDamage),
            // ⭐ CE-8015 — EntityAggregateUnitEgressTranslator declares dtAggregateUnit → AggregateUnit (the unit form's attributes)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtAggregateUnit,
                GlobalComponentIds.AggregateUnit),
            // ⭐ CE-6569 — EntityFibreOpticShareEgressTranslator declares dtFibreOpticShare → FibreOpticShare (the scenario form's "Fibre-optic drones" row)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtFibreOpticShare,
                GlobalComponentIds.FibreOpticShare),
            // ⭐ CE-6677 — EntityGameplaySettingsEgressTranslator declares dtGameplaySettings → GameplaySettings (the scenario form's "Respawn delay" row)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtGameplaySettings,
                GlobalComponentIds.GameplaySettings),
            // ⭐ CE-6641 — EntityDoorStateEgressTranslator declares dtDoorState → DoorState (the Details Door tab's State row)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtDoorState,
                GlobalComponentIds.DoorState),
            // ⭐ CE-13414 — the production pairings the mirror had lost (each declared by its egress translator: EntityVehicleLightsEgressTranslator,
            //   EntityDroneBatteryEgressTranslator / EntityCargoRigEgressTranslator (DroneStateEgressTranslator), EntityTrafficDemandEgressTranslator)
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtVehicleLights,
                GlobalComponentIds.VehicleLights),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtDroneBattery,
                GlobalComponentIds.DroneBattery),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtCargoRig,
                GlobalComponentIds.CargoRig),
            new FakeDescriptorTranslator(
                (long)Hrot.NED.Descriptors.EDescriptorType.dtTrafficDemand,
                GlobalComponentIds.TrafficDemand),
        });
}
