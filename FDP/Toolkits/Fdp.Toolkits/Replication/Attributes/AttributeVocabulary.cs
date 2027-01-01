using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Replication.Patching;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// ⭐⭐⭐ <b><c>Q59-A1′</c> — the ONE declaration of what an entity attribute IS.</b>
///
/// <para>📄 <c>docs/blueprints/Architect_Question_59_Attribute_Vocabulary_Single_Source.md</c> §7.2 · §9.</para>
///
/// <para>🔒 <b>User ruling, <c>2026-08-26</c>:</b> attributes are *"entity-related, network agnostic"*.
/// ⇒ ⛔ <b>no descriptor ordinal here.</b> A descriptor is a NED grouping; the join between the two worlds is
/// the ECS <b>component</b>, and <see cref="ComponentDescriptorMap"/> supplies the rest.</para>
///
/// <para>⭐⭐⭐ <b>WHAT DERIVES FROM THIS, AND WHAT HONESTLY CANNOT.</b> ⚠ Stated plainly, because the first
/// cut of this design claimed more than is true:</para>
///
/// <list type="bullet">
///   <item>⭐⭐⭐ <b>DERIVED — the edge table</b> *(<c>AttributeCompilerFactory.BuildEdgeCompiler</c>)*. It is
///   pure metadata: path → id + kind, nothing else. 📌 <b>And it is the table that actually drifted</b> —
///   <c>AX-018</c>'s missing <c>Heading</c> row. ⇒ it can no longer be missing a row, by construction.</item>
///   <item>⭐⭐ <b>DERIVED — the published schema</b> *(<c>JsonAttributeCompiler.ExportSchema</c>)*, which now
///   knows the real type of every path instead of calling everything a string.</item>
///   <item>⛔ <b>NOT DERIVED — the JSON setters and the binary handlers.</b> 📐 Measured: each carries
///   <b>per-attribute logic</b> *(parse this token, write that field, share a geo accumulator)* with two
///   different delegate signatures. ⇒ ⭐ <b>they are not redundancy, they are distinct code</b>, and folding
///   them into one record would produce a worse thing than the three tables. ⚠ They are instead
///   <b>cross-checked</b> against this list by <c>TheFourRoutingTablesAgreeTests</c>.</item>
/// </list>
///
/// <para>⛔⛔ <b>Adding an attribute means adding a row HERE FIRST.</b> The edge table and the schema then
/// follow automatically, and the rails red until the JSON setter and binary handler exist too. 📌 That is the
/// <c>UXI-30</c>/<c>AX-001</c> shape: the half-registration <c>AX-018</c> found is now unrepresentable for
/// the metadata, and loudly detected for the logic.</para>
/// </summary>
public static class AttributeVocabulary
{
    /// <summary>
    /// ⭐⭐⭐ <b>THE VOCABULARY.</b> ⚠ ⛔ Do not add an entry without the JSON setter in
    /// <see cref="AttributeCompilerFactory.Build"/> and the handler in an installer.
    /// </summary>
    public static readonly IReadOnlyList<AttributeDefinition> All = new AttributeDefinition[]
    {
        new("Name",                  AttributeIds.Name,        AttributeValueKind.CsString,  typeof(EntityInfo)),

        // ⚠ Declared CsString, and a NUMBER is equally valid: ExCon's default enum serialisation emits `2`
        //   rather than "FORCE_OPPOSING". ⭐ AX-018 made the edge compiler honour the token, so both cross.
        new("Affiliation",           AttributeIds.Affiliation, AttributeValueKind.CsString,  typeof(EntityInfo)),

        // ⭐⭐ CE-4073 (AQ107 B's tail, R-4092) — the position is LOCAL ENU METRES, the frame the NED wire speaks, so each axis is a plain
        //   copy into SimTransform.Position: nothing to convert with, therefore NOTHING to gate on — these three exist on EVERY host.
        //   🔴 They used to be three geodetic latitude / longitude / altitude paths (ids 10–12, retired), registered only when a host had an
        //   IGeographicTransform ⇒ a host with no terrain silently dropped a position patch.
        new("Position.X",            AttributeIds.PositionX,   AttributeValueKind.CsFloat64, typeof(SimTransform), Unit: "m"),
        new("Position.Y",            AttributeIds.PositionY,   AttributeValueKind.CsFloat64, typeof(SimTransform), Unit: "m"),
        new("Position.Z",            AttributeIds.PositionZ,   AttributeValueKind.CsFloat64, typeof(SimTransform), Unit: "m"),

        // ⭐⭐ Heading is a compass heading, already in the units the conversion takes. 📌 Q59-N1 renamed the id from
        //    GeoHeading, which had advertised a geodetic-prefixed heading path that does not exist.
        new("Heading",               AttributeIds.Heading,     AttributeValueKind.CsFloat64, typeof(SimTransform), Unit: "°"),
        // ⭐ CE-3216 S1-0 (W-8) — the World Environment's clock: a new scenario start time, and its display offset.
        new("ScenarioStartUtcTicks",    AttributeIds.ScenarioStartUtcTicks,    AttributeValueKind.CsInt64, typeof(Fdp.Toolkit.Weather.ScenarioClock), Unit: "ticks"),
        new("ScenarioUtcOffsetMinutes", AttributeIds.ScenarioUtcOffsetMinutes, AttributeValueKind.CsInt32, typeof(Fdp.Toolkit.Weather.ScenarioClock), Unit: "min"),
        // ⭐ CE-4024 (AQ93 §15 K5) — a civilian's fright: a converted SUMO pedestrian is born in panic on the brain node
        new("Fear",                  AttributeIds.CivilianFear,        AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Creatures.Fear), BrainLocal: true, Unit: "0-1"),
        new("FrightFrom.X",          AttributeIds.CivilianFrightFromX, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Creatures.Fear), BrainLocal: true, Unit: "m"),
        new("FrightFrom.Y",          AttributeIds.CivilianFrightFromY, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Creatures.Fear), BrainLocal: true, Unit: "m"),
        new("FrightFrom.Z",          AttributeIds.CivilianFrightFromZ, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Creatures.Fear), BrainLocal: true, Unit: "m"),
        // ⭐ CE-13419 — created aboard a vehicle: the driver of a car SUMO gave up is born in his seat on the brain node
        new("PresetSeat.Vehicle",    AttributeIds.PresetSeatVehicle,   AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Behavior.Components.PresetSeatIntent), BrainLocal: true),
        new("PresetSeat.Index",      AttributeIds.PresetSeatIndex,     AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Behavior.Components.PresetSeatIntent), BrainLocal: true),
        // ⭐ CE-13442 — a car SUMO gave up keeps its paint on the node that creates it (the request's components do not cross; its attributes do)
        new("Appearance.Colour",     AttributeIds.AppearanceColour,    AttributeValueKind.CsInt64,   typeof(Fdp.Core.EntityAppearance), BrainLocal: true),
        // ⭐ rules V-4 (§00.10) — a rule entity's runtime control: applied on the node that owns the entity, a change-request elsewhere; the component is brain-local (no descriptor)
        new("Rule.Request",          AttributeIds.RuleRequest,         AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.ScenarioRules.RuleControl), BrainLocal: true),
        new("Rule.Seq",              AttributeIds.RuleSeq,             AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.ScenarioRules.RuleControl), BrainLocal: true),
        new("Rule.Origin",           AttributeIds.RuleOrigin,          AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.ScenarioRules.RuleControl), BrainLocal: true),
        // ⭐ CE-2503 (DESIGN_Malfunctions.md §3, §8a) — a malfunction request (the Rule.* twin): applied on the node that owns the entity, a change-request elsewhere; brain-local
        new("Malfunction.Op",        AttributeIds.MalfunctionOp,       AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.Kind",      AttributeIds.MalfunctionKind,     AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.RowId",     AttributeIds.MalfunctionRowId,    AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.Severity",  AttributeIds.MalfunctionSeverity, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.Duration",  AttributeIds.MalfunctionDuration, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true, Unit: "s"),
        new("Malfunction.Expected",  AttributeIds.MalfunctionExpected, AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.Within",    AttributeIds.MalfunctionWithin,   AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true, Unit: "s"),
        new("Malfunction.Source",    AttributeIds.MalfunctionSource,   AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        new("Malfunction.Seq",       AttributeIds.MalfunctionSeq,      AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Malfunctions.MalfunctionControl), BrainLocal: true),
        // ⭐ rules ② (§00.11a) — a LIVE EDIT of a rule's params: the MANAGED record RuleEdit, replaced whole by each handler (R1); applied by the owner's RuleEditSystem
        new("Rule.Params",           AttributeIds.RuleParams,          AttributeValueKind.CsString,  typeof(Fdp.Toolkit.ScenarioRules.RuleEdit), BrainLocal: true),
        new("Rule.EditSeq",          AttributeIds.RuleEditSeq,         AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.ScenarioRules.RuleEdit), BrainLocal: true),
        new("Rule.EditOrigin",       AttributeIds.RuleEditOrigin,      AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.ScenarioRules.RuleEdit), BrainLocal: true),
        // ⭐ B-4 / Details forms D2 (docs/UX/DESIGN_Details_Forms.md §4.1) — the fields a form writes. Applied by the node that owns the component; a write elsewhere becomes the router's change-request.
        new("Health.Current",        AttributeIds.HealthCurrent,       AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Combat.Components.Health)),
        // ⚠ Playable / SpawnArea / WeaponState have NO descriptor (no translator republishes them): applied on the owner, not replicated — hence BrainLocal.
        new("Playable.Side",         AttributeIds.PlayableSide,        AttributeValueKind.CsString,  typeof(Hrot.Common.Playable), BrainLocal: true),
        new("Playable.SlotName",     AttributeIds.PlayableSlotName,    AttributeValueKind.CsString,  typeof(Hrot.Common.Playable), BrainLocal: true),
        new("SpawnArea.Side",        AttributeIds.SpawnAreaSide,       AttributeValueKind.CsString,  typeof(Hrot.Common.SpawnArea), BrainLocal: true),
        new("SpawnArea.FacingDeg",   AttributeIds.SpawnAreaFacingDeg,  AttributeValueKind.CsFloat64, typeof(Hrot.Common.SpawnArea), BrainLocal: true, Unit: "°"),
        new("SpawnArea.Site",        AttributeIds.SpawnAreaSite,       AttributeValueKind.CsInt64,   typeof(Hrot.Common.SpawnArea), BrainLocal: true),
        new("SpawnArea.Mode",        AttributeIds.SpawnAreaMode,       AttributeValueKind.CsInt32,   typeof(Hrot.Common.SpawnArea), BrainLocal: true),
        // ⭐ ONE attribute for the four mounts: the mount index is the sub-index (JSON {"Ammo":{"2":5}}); the numeric segment normalises to '*'.
        new("Ammo.*",                AttributeIds.Ammo,                AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Combat.Components.WeaponState), BrainLocal: true, Unit: "rounds"),
        new("Stance",                AttributeIds.Stance,              AttributeValueKind.CsInt32,   typeof(Hrot.MuscleCharacter.Animation.Components.StanceIntent)),
        // ⭐ Initial state S2 (docs/UX/DESIGN_Initial_State.md §3) — the weapon's start state; WeaponPosture is replicated (dtWeaponPosture), applied by the brain's node
        new("Weapon.Posture",        AttributeIds.WeaponPosture,       AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Combat.Components.WeaponPosture)),
        new("Weapon.AimPoint.*",     AttributeIds.WeaponAimPoint,      AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Combat.Components.WeaponPosture), Unit: "m"),
        new("Weapon.AimTarget",      AttributeIds.WeaponAimTarget,     AttributeValueKind.CsInt64,   typeof(Fdp.Toolkit.Combat.Components.WeaponPosture)),
        new("Weapon.HeldItem",       AttributeIds.WeaponHeldItem,      AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Combat.Components.WeaponPosture)),
        // ⭐ CE-6639 — a vehicle's light discipline; VehicleLights is replicated (dtVehicleLights), applied by its owner
        new("Lights.Discipline",     AttributeIds.LightsDiscipline,    AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Behavior.Components.VehicleLights)),
        // ⭐ Initial state S5 (docs/UX/DESIGN_Initial_State.md §3) — the damage per part, and the mobility kill as one switch (1 / 0)
        new("Damage.Part.*",              AttributeIds.DamagePart,                 AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Physics.BodyParts.PartDamage), Unit: "0-255"),
        new("Damage.MobilityKill",        AttributeIds.DamageMobilityKill,         AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Physics.BodyParts.PartDamage)),
        // ⭐ Initial state S6 (docs/UX/DESIGN_Initial_State.md §3) — the AI character settings; a negative value is the reset (clears the authored bit)
        new("Proficiency",                AttributeIds.Proficiency,                AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Behavior.Components.CombatProficiency), Unit: "0-1"),
        // ⭐ CE-3420 (X-5) — Temperament is BRAIN-LOCAL (📄 DESIGN_Temperament_And_Stress TS-8: "replicate now" rejected — no reader on another node; every reader is a brain behaviour)
        new("Temperament.RiskAcceptance", AttributeIds.TemperamentRiskAcceptance, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Behavior.Components.CombatTemperament), BrainLocal: true, Unit: "0-1"),
        new("Temperament.Obedience",      AttributeIds.TemperamentObedience,      AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Behavior.Components.CombatTemperament), BrainLocal: true, Unit: "0-1"),
        new("Temperament.Nerve",          AttributeIds.TemperamentNerve,          AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Behavior.Components.CombatTemperament), BrainLocal: true, Unit: "0-1"),
        new("Temperament.Resolve",        AttributeIds.TemperamentResolve,        AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Behavior.Components.CombatTemperament), BrainLocal: true, Unit: "0-1"),
        // the authored scalars of the GLOBAL weather and of a weather region (one component, DESIGN_Weather_And_Time §2); the wind levels and cloud layers are lists, not scalars — not attributes (yet)
        new("World.FibreOpticShare",          AttributeIds.WorldFibreOpticShare,          AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Motion.FibreOpticShare), Unit: "0-1"),   // ⭐ CE-13022 (FS-5)
        new("World.RespawnDelaySeconds",      AttributeIds.WorldRespawnDelaySeconds,      AttributeValueKind.CsFloat64, typeof(Hrot.Common.GameplaySettings), Unit: "s"),   // ⭐ CE-6677
        // ⭐ CE-18040 (AQ93 §16) — the traffic settings entity's values
        new("Energy.Left", AttributeIds.EnergyLeft, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Motion.DroneBattery), Unit: "0-1"),   // ⭐ CE-18051
        new("Cargo.DeRigSeconds", AttributeIds.CargoDeRigSeconds, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Motion.CargoRig), Unit: "s"),   // ⭐ CE-18061 — also what makes the rig a form component (ComponentEdits.Editable)
        new("AirCombat.Skill", AttributeIds.AirCombatSkill, AttributeValueKind.CsInt32, typeof(Fdp.Toolkit.Motion.AirCombatState), BrainLocal: true),   // ⭐ CE-18067 — the brain's own state, not replicated
        new("Traffic.Cars", AttributeIds.TrafficCars, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand)),
        new("Traffic.Pedestrians", AttributeIds.TrafficPedestrians, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand)),
        new("Traffic.Seed", AttributeIds.TrafficSeed, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand)),
        new("Traffic.StepSeconds", AttributeIds.TrafficStepSeconds, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand), Unit: "s"),
        new("Traffic.ShotPanicRadius", AttributeIds.TrafficShotPanicRadius, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand), Unit: "m"),
        new("Traffic.BlastPanicRadius", AttributeIds.TrafficBlastPanicRadius, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand), Unit: "m"),
        new("Traffic.MaxConverted", AttributeIds.TrafficMaxConverted, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand)),
        new("Traffic.CarsPerStep", AttributeIds.TrafficCarsPerStep, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Traffic.TrafficDemand)),
        new("Weather.GroundTemperatureC",     AttributeIds.WeatherGroundTemperatureC,     AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "°C"),
        new("Weather.LapseRateKPerKm",        AttributeIds.WeatherLapseRateKPerKm,        AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "K/km"),
        new("Weather.SeaLevelPressureHpa",    AttributeIds.WeatherSeaLevelPressureHpa,    AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "hPa"),
        new("Weather.RelativeHumidity",       AttributeIds.WeatherRelativeHumidity,       AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "0-1"),
        new("Weather.VisibilityM",            AttributeIds.WeatherVisibilityM,            AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "m"),
        new("Weather.FogTopM",                AttributeIds.WeatherFogTopM,                AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "m"),
        new("Weather.FogVisibilityM",         AttributeIds.WeatherFogVisibilityM,         AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "m"),
        new("Weather.Precipitation",          AttributeIds.WeatherPrecipitation,          AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Weather.WeatherConditions)),
        // ⭐ CE-8015 (exp/agg-backend) — a stochastic unit's resolution and shape (AggregateUnit; wire dtAggregateUnit 220) — the unit form's Resolution section
        new("Aggregate.Resolution",           AttributeIds.AggregateResolution,           AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Pin",                  AttributeIds.AggregatePin,                  AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Echelon",              AttributeIds.AggregateEchelon,              AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Formation",            AttributeIds.AggregateFormation,            AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Posture",              AttributeIds.AggregatePosture,              AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Prepared",             AttributeIds.AggregatePrepared,             AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Aggregate.AggregateUnit)),
        new("Aggregate.Width",                AttributeIds.AggregateWidth,                AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Aggregate.AggregateUnit), Unit: "m"),     // ⭐ CE-8022 ①
        new("Aggregate.Depth",                AttributeIds.AggregateDepth,                AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Aggregate.AggregateUnit), Unit: "m"),
        new("Aggregate.Heading",              AttributeIds.AggregateHeading,              AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Aggregate.AggregateUnit), Unit: "deg"),
        new("Weather.PrecipitationMmPerHour", AttributeIds.WeatherPrecipitationMmPerHour, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "mm/h"),
        new("Weather.FeatherM",               AttributeIds.WeatherFeatherM,               AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "m"),
        // ⭐⭐ CE-18107 — the SEA STATE (DESIGN_Weather_Presets_And_Sea WX-4). The fields drove the sim already; these are the paths a form row writes through.
        new("Weather.WaveHeightM",            AttributeIds.WeatherWaveHeightM,            AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "m"),
        new("Weather.WavePeriodS",            AttributeIds.WeatherWavePeriodS,            AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "s"),
        new("Weather.WaveFromDeg",            AttributeIds.WeatherWaveFromDeg,            AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Weather.WeatherConditions), Unit: "deg"),
        // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-175 / D-183) — a device's authored pairings: the other entity's network id (0 clears); no descriptor
        //   carries them (scenario-authored, resolved by the load walker) ⇒ BrainLocal. The handler ADDS the component when the device has none yet.
        new("Device.Link.*",                  AttributeIds.DeviceLink,                    AttributeValueKind.CsInt64,   typeof(Fdp.Toolkit.Behavior.Devices.DeviceLinks), BrainLocal: true),
        new("Device.Controls.*",              AttributeIds.DeviceControls,                AttributeValueKind.CsInt64,   typeof(Fdp.Toolkit.Behavior.Devices.ControlledEntities), BrainLocal: true),
        // ⭐ CE-6672 (§3.10c) — a device's own behaviour params (a managed record replaced whole); no descriptor carries it ⇒ BrainLocal
        new("Device.Params",                  AttributeIds.DeviceParams,                  AttributeValueKind.CsString,  typeof(Fdp.Toolkit.Behavior.Devices.DeviceParams), BrainLocal: true),
        // ⭐ CE-6624 (moving rooms §7.13) — a train car's coupling names a LIVE car (a network id); scenario-authored, no translator ⇒ BrainLocal, as the device links
        new("Track.CoupleTo",                 AttributeIds.TrackCoupleTo,                 AttributeValueKind.CsInt64,   typeof(Fdp.Toolkit.Terrain.TrackCoupling), BrainLocal: true),
        // ⭐ CE-6641 (Building Interiors §3j 5f) — the author sets a door's state; DoorState is replicated (dtDoorState 120, EntityDoorStateEgressTranslator)
        new("Door.State",                     AttributeIds.DoorState,                     AttributeValueKind.CsInt32,   typeof(Fdp.Toolkit.Terrain.DoorState)),
    };

    /// <summary>
    /// ⭐⭐ The distinct ECS components the attribute path writes.
    ///
    /// <para>⭐⭐⭐ This is the set <see cref="ComponentDescriptorMap"/> must cover, and the reason the
    /// coverage rail can exist at all: ⛔ an attribute whose component no translator covers can be applied
    /// and will never be republished — the <c>AX-015</c> failure, generalised.</para>
    /// </summary>
    public static IEnumerable<Type> WrittenComponents => All.Select(d => d.Component).Distinct();

    /// <summary>⭐ CE-4024 — the components the attribute path writes that are REPLICATED, so a translator must cover them: every
    /// <see cref="WrittenComponents"/> entry but a <see cref="AttributeDefinition.BrainLocal"/> one.</summary>
    public static IEnumerable<Type> ReplicatedComponents => All.Where(d => !d.BrainLocal).Select(d => d.Component).Distinct();
}

/// <summary>
/// ⭐⭐ One entity attribute, network-agnostically. ⛔ No descriptor ordinal — see
/// <see cref="AttributeVocabulary"/>.
/// </summary>
/// <param name="JsonPath">
/// ⭐⭐⭐ The authoring name, and an <b>EXTERNAL CONTRACT</b> — ExCon, the debug API and authoring JSON all
/// write it. ⛔ Renaming one is a breaking change; 📌 <c>Q59-N1</c> renamed the C# <i>constant</i> instead,
/// precisely because the constant's name is source-only while this is on the wire.
/// </param>
/// <param name="AttributeId">The binary wire id. ⭐ The VALUE is the contract; the constant's name is not.</param>
/// <param name="Kind">
/// ⚠ The <b>expected</b> kind — it selects the numeric width, ⛔ it does not override the JSON token's
/// category *(<c>AX-018</c>)*.
/// </param>
/// <param name="Component">⭐⭐ The ECS component written. This is the JOIN to the descriptor world.</param>
/// <param name="Unit">⭐ R-1 (AR-7) — the unit the number is written and read in (<c>m</c>, <c>°</c>, <c>°C</c>, <c>hPa</c>, <c>mm/h</c>, <c>K/km</c>, <c>rounds</c>, <c>0-1</c> …),
/// or <see langword="null"/> for a value with none (a name, a code, a count of nothing in particular). ⭐ It belongs to the ATTRIBUTE — the schema, the HTTP read routes and (R-2) the forms
/// show it from here.</param>
/// <param name="BrainLocal">⭐ CE-4024 — true when <see cref="Component"/> lives only on the node that runs the entity's brain and is never
/// replicated (<c>CivilianState</c>): the attribute is applied there, and no translator republishes it — by design, not by omission.</param>
public sealed record AttributeDefinition(
    string JsonPath,
    ushort AttributeId,
    AttributeValueKind Kind,
    Type Component,
    bool BrainLocal = false,
    string? Unit = null);
