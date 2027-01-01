using System;

namespace Fdp.Toolkit.Replication.Patching;

/// <summary>
/// Well-known attribute ID constants for the ATTR2 binary wire schema.
/// Each constant maps a human-readable attribute name to the <c>ushort</c> ID
/// transmitted in <c>AttributeRecord.AttributeId</c> over DDS.
///
/// <para><b>Reserved Numeric Range Strategy:</b></para>
/// <list type="table">
///   <listheader><term>Range</term><description>Domain</description></listheader>
///   <item><term>1 – 99</term><description>Core entity data (identity, affiliation, status).</description></item>
///   <item><term>100 – 199</term><description>Geo-spatial / positional attributes (WGS-84 geodetic, orientation).</description></item>
///   <item><term>200 – 499</term><description>Domain-specific core extensions (weapons, sensors, comms).</description></item>
///   <item><term>500+</term><description>Application/project domain extensions — add in companion files (see below).</description></item>
/// </list>
///
/// <para><b>Extension Pattern:</b><br/>
/// Domain projects that need additional IDs should declare a companion static class in their
/// own assembly rather than modifying this file. Example:
/// <code>
/// // In MyDomain project:
/// namespace MyDomain.DdsSchema;
///
/// // Extends the schema without touching FDP core.
/// public static class MyDomainAttributeIds
/// {
///     public const ushort WeaponAmmo = 500;
///     public const ushort RadioFrequency = 501;
/// }
/// </code>
/// </para>
/// </summary>
public static class AttributeIds
{
    // ── Range 1–99: Core entity data ──────────────────────────────────────────────

    /// <summary>
    /// Display name of the entity (<c>IgEntityData.Name</c>).
    /// Value type: <c>AttributeValueType.String</c>.
    /// </summary>
    public const ushort Name = 1;

    /// <summary>
    /// Force/side affiliation (<c>IgEntityData.ForceId</c>).
    /// Value type: <c>AttributeValueType.Int32</c> (maps to the ForceId enum).
    /// </summary>
    public const ushort Affiliation = 2;

    // ── Geo-spatial / positional ──────────────────────────────────────────────────

    /// <summary>
    /// ⛔ RESERVED — was <c>GeoLat</c> (WGS-84 latitude, degrees), retired by <c>CE-4073</c> (AQ107 B's tail, R-4092): every position the
    /// attribute route carries is now LOCAL ENU metres (<see cref="PositionX"/>/<see cref="PositionY"/>/<see cref="PositionZ"/>), the
    /// frame the NED wire already speaks. ⚠ Do NOT reuse 10 — a stale sender would be read as the wrong quantity.
    /// </summary>
    public const ushort RetiredGeoLat = 10;

    /// <summary>⛔ RESERVED — was <c>GeoLon</c> (WGS-84 longitude, degrees), retired by <c>CE-4073</c>. ⚠ Do NOT reuse 11.</summary>
    public const ushort RetiredGeoLon = 11;

    /// <summary>⛔ RESERVED — was <c>GeoAlt</c> (WGS-84 altitude, metres), retired by <c>CE-4073</c>. ⚠ Do NOT reuse 12.</summary>
    public const ushort RetiredGeoAlt = 12;

    /// <summary>
    /// ⭐⭐ <c>CE-4073</c> — local ENU <b>east</b> metres: <c>SimTransform.Position.X</c>. Value type: <c>Float64</c>.
    /// The three axes are independent plain copies — a patch carrying only <c>Position.X</c> moves the entity east and leaves its
    /// north and altitude alone — and they exist on EVERY host (nothing to convert with, so nothing to gate on).
    /// </summary>
    public const ushort PositionX = 14;

    /// <summary>⭐⭐ <c>CE-4073</c> — local ENU <b>north</b> metres: <c>SimTransform.Position.Y</c>. <c>Float64</c>. See <see cref="PositionX"/>.</summary>
    public const ushort PositionY = 15;

    /// <summary>⭐⭐ <c>CE-4073</c> — local ENU <b>up</b> metres: <c>SimTransform.Position.Z</c>. <c>Float64</c>. See <see cref="PositionX"/>.</summary>
    public const ushort PositionZ = 16;

    /// <summary>
    /// ⭐⭐⭐ <b>Compass heading in degrees — <c>0 = North, 90 = East, clockwise</b></c> — applied to
    /// <c>SimTransform.Rotation</c>. Value type: <c>AttributeValueType.Float64</c>.
    ///
    /// <para>⭐⭐ <b>This constant is the ONLY new thing heading needed.</b> 📐 Measured
    /// <c>2026-08-25</c>: the convention, the conversion and the wire field all already exist —
    /// <c>SimTransformBridgeSystem.HeadingDegToRotation</c> / <c>RotationToHeadingDeg</c>
    /// *(documented with this exact convention)*, <c>EulerOri.Heading</c>, and
    /// <c>GeoSpatialEgressTranslator</c>'s yaw→compass step. ⇒ ⛔ **no new conversion math was written**;
    /// the installer reuses the bridge. 📄 <c>DESIGN_Cgf_AxisB_Rotation_Slice.md</c> §6 ②.</para>
    ///
    /// <para>⚠⚠ <b>That claim was true of the INSTALLER and false of two other callers — corrected by
    /// <c>Q59-C1</c>/<c>F5</c>.</b> 📐 Measured <c>2026-08-26</c>: the JSON <c>"Heading"</c> handler INLINED
    /// the same formula *(harmless — numerically identical)*, and <c>DescriptorMapper</c> had drifted to
    /// <b>a yaw about Y with no compass offset</b>, which disagreed at every heading and pointed straight UP
    /// at <c>h=90</c>. ⭐ All three now CALL <c>HeadingDegToRotation</c>.</para>
    ///
    /// <para>⭐⭐ <b>RENAMED <c>GeoHeading</c> → <c>Heading</c> by <c>Q59-N1</c>.</b> 📐 The old name
    /// advertised a JSON path that does not exist: the route is <c>"Heading"</c>, and
    /// <c>{"Position":{"Heading":…}}</c> applies <b>nothing, silently</b>. ⚠ The rename is
    /// <b>source-only</b> — the wire carries the <c>ushort</c> <c>13</c> and no <c>.idl</c> names the
    /// constant — whereas renaming the PATH would be a breaking external contract change. 📄 <c>Q59</c> §8.2.</para>
    ///
    /// <para>⚠ <b>Degrees, not radians, and compass, not math-yaw</b> — deliberately the same units the
    /// wire and the DebugApi already use *(<c>headingDeg</c>)*, so nothing on the path has to convert
    /// twice. ⛔ A radians-or-math-yaw id would be a second convention for one concept.</para>
    ///
    /// <para>⚠ <b>Numbering:</b> the class doc reserves 100–199 for geo-spatial, but the shipped
    /// position ids sit at 10–16 — a pre-existing doc/value mismatch. ⭐ This follows the VALUES and
    /// takes <c>13</c>, keeping the family contiguous; ⛔ these ids are a WIRE schema, so renumbering
    /// them to match the prose is not a free edit and is not attempted. <c>CE-4073</c> retired 10–12
    /// and added <see cref="PositionX"/>–<see cref="PositionZ"/> at 14–16.</para>
    /// </summary>
    public const ushort Heading = 13;

    // ── CE-3216 S1-0 — the scenario clock (R-3012, W-8; docs/designs/weather/DESIGN_Weather_And_Time.md) ─────────────────
    // ⚠ In the 1–99 "core" range, beside the entity data: a scenario-level attribute of the World Environment, not a domain extension.

    /// <summary>
    /// ⭐ The scenario START TIME — <c>ScenarioClock.StartUtcTicks</c> (UTC ticks at sim time 0). Value type: <c>Int64</c>. A runtime
    /// edit simply sets a new start time, applied as sent by the clock's owner (W-8).
    /// </summary>
    public const ushort ScenarioStartUtcTicks = 20;

    /// <summary>⭐ The clock's display offset from UTC in minutes — <c>ScenarioClock.DisplayUtcOffsetMinutes</c>. Value type: <c>Int32</c>.</summary>
    public const ushort ScenarioUtcOffsetMinutes = 21;

    // ── CE-4024 — a civilian's fright (AQ93 §15 K5, CV-12; docs/DESIGN_Civilians_And_Crowd_Control.md) ──────────────────────
    // ⭐ How a SUMO pedestrian converted on the traffic node reaches the brain node already in panic: his Fear (CE-4628: the shared creature Fear, was CivilianState's) is brain-local
    //   and never replicated, so the creation request carries it as attributes. Also an operator's way to frighten a civilian.

    /// <summary>⭐ <c>Fear.Value</c>, 0 (calm) … 1 (terrified). Value type: <c>Float64</c>.</summary>
    public const ushort CivilianFear = 30;

    /// <summary>⭐ <c>Fear.FrightFrom.X</c> — where the fright came from (world metres); sets <c>HasFrightFrom</c>. <c>Float64</c>.</summary>
    public const ushort CivilianFrightFromX = 31;

    /// <summary>⭐ <c>Fear.FrightFrom.Y</c>. See <see cref="CivilianFrightFromX"/>.</summary>
    public const ushort CivilianFrightFromY = 32;

    /// <summary>⭐ <c>Fear.FrightFrom.Z</c>. See <see cref="CivilianFrightFromX"/>.</summary>
    public const ushort CivilianFrightFromZ = 33;

    // ── rules V-4 (docs/DESIGN_Scenario_Rules.md §00.10) — runtime control of a rule entity (an instructor / an agent: fire · disarm · rearm · reset · activate · deactivate) ──
    // ⭐ Brain-local, never replicated: the request is APPLIED on the node that owns the rule entity (a write elsewhere becomes the router's change-request).

    /// <summary>⭐ <c>RuleControl.Request</c> — a <c>RuleRequest</c> value. Value type: <c>Int32</c>.</summary>
    public const ushort RuleRequest = 40;

    /// <summary>⭐ <c>RuleControl.Seq</c> — the request's sequence number; the owner acts ONCE per new value. <c>Int32</c>.</summary>
    public const ushort RuleSeq = 41;

    /// <summary>⭐ <c>RuleControl.Origin</c> — who asked (<c>RuleOrigin</c>: 1 debug API, 2 instructor), for the journal. <c>Int32</c>.</summary>
    public const ushort RuleOrigin = 42;

    // ── ⭐ CE-2503 (docs/designs/malfunctions/DESIGN_Malfunctions.md §3, §8a) — a MALFUNCTION request to a device / brain-hosted entity (the RuleControl twin) ──
    // ⭐ Brain-local, never replicated: applied on the node that owns the entity; one Write carries all nine, Malfunction.Seq LAST (it commits the others into the owner's ring).
    //   340–348 measured free on coordinator, backend and ui 2026-12-04 (their highest in 200–499 is 327).
    /// <summary>⭐ <c>MalfunctionControl.StageOp</c> — a <c>MalfunctionOp</c> (1 Start, 2 End). <c>Int32</c>.</summary>
    public const ushort MalfunctionOp = 340;
    /// <summary>⭐ <c>MalfunctionControl.StageKind</c> — the kind's hash (<c>MalfunctionKinds</c>). <c>Int32</c>.</summary>
    public const ushort MalfunctionKind = 341;
    /// <summary>⭐ <c>MalfunctionControl.StageRowId</c> — the row an End names (0 = the newest live row of the kind). <c>Int32</c>.</summary>
    public const ushort MalfunctionRowId = 342;
    /// <summary>⭐ <c>MalfunctionControl.StageSeverity</c> (≤ 0 = the type's). <c>Float64</c>.</summary>
    public const ushort MalfunctionSeverity = 343;
    /// <summary>⭐ <c>MalfunctionControl.StageDuration</c> (s; &lt; 0 = the type's, 0 = until ended). <c>Float64</c>.</summary>
    public const ushort MalfunctionDuration = 344;
    /// <summary>⭐ <c>MalfunctionControl.StageExpected</c> — a <c>MalfunctionExit</c> (0 = the type's). <c>Int32</c>.</summary>
    public const ushort MalfunctionExpected = 345;
    /// <summary>⭐ <c>MalfunctionControl.StageWithin</c> (s; ≤ 0 = the type's). <c>Float64</c>.</summary>
    public const ushort MalfunctionWithin = 346;
    /// <summary>⭐ <c>MalfunctionControl.StageSource</c> — a <c>MalfunctionSource</c>. <c>Int32</c>.</summary>
    public const ushort MalfunctionSource = 347;
    /// <summary>⭐ <c>Malfunction.Seq</c> — written LAST: COMMITS the staged request into the owner's ring (the owner numbers it). <c>Int32</c>.</summary>
    public const ushort MalfunctionSeq = 348;

    // ── rules ② (docs/DESIGN_Scenario_Rules.md §00.11a) — a LIVE EDIT of a rule's params that keeps its state: RuleEdit (433), a managed record the handlers REPLACE whole ──

    /// <summary>⭐ <c>RuleEdit.Json</c> — the rule's new params (a JSON object, the same shape a load takes). <c>String</c>.</summary>
    public const ushort RuleParams = 43;

    /// <summary>⭐ <c>RuleEdit.Seq</c> — the edit's sequence number; the owner applies ONCE per new value. <c>Int32</c>.</summary>
    public const ushort RuleEditSeq = 44;

    /// <summary>⭐ <c>RuleEdit.Origin</c> — who asked (<c>BehaviorOrigin</c> value), for the journal. <c>Int32</c>.</summary>
    public const ushort RuleEditOrigin = 45;

    // ── B-4 / Details forms D2 (docs/UX/DESIGN_Details_Forms.md §4.1) — the fields a form writes. Next free ids after the rules block; 46–49 stay unallocated. ──

    /// <summary>⭐ <c>Health.Current</c> (clamped to [0, <c>Max</c>]). <c>Float64</c>.</summary>
    public const ushort HealthCurrent = 50;

    /// <summary>⭐ <c>Playable.Side</c> — a force token, the shapes <see cref="Affiliation"/> takes. <c>String</c> (a number is accepted).</summary>
    public const ushort PlayableSide = 51;

    /// <summary>⭐ <c>Playable.SlotName</c>. <c>String</c>.</summary>
    public const ushort PlayableSlotName = 52;

    /// <summary>⭐ <c>SpawnArea.Side</c> — a force token, as <see cref="Affiliation"/>. <c>String</c> (a number is accepted).</summary>
    public const ushort SpawnAreaSide = 53;

    /// <summary>⭐ <c>SpawnArea.FacingDeg</c>. <c>Float64</c>.</summary>
    public const ushort SpawnAreaFacingDeg = 54;

    /// <summary>⭐ <c>Ammo.&lt;mount&gt;</c> — that mount's <c>WeaponState.Ammo</c> (clamped to its <c>MaxAmmo</c>); the MOUNT index travels as <c>SubIndex1</c>
    /// (<c>{"Ammo":{"2":5}}</c>): mount 0 is the unit itself, mounts 1–3 its mount children. <c>Int32</c>.</summary>
    public const ushort Ammo = 55;

    /// <summary>⭐ <c>StanceIntent.TargetStance</c> — a <c>StanceId</c> (0 Standing · 1 Crouched · 2 Prone) as a number or its name. <c>Int32</c>.</summary>
    public const ushort Stance = 56;

    /// <summary>⭐ <c>WeatherConditions.GroundTemperatureC</c>. <c>Float64</c>.</summary>
    public const ushort WeatherGroundTemperatureC = 57;

    /// <summary>⭐ <c>WeatherConditions.LapseRateKPerKm</c>. <c>Float64</c>.</summary>
    public const ushort WeatherLapseRateKPerKm = 58;

    /// <summary>⭐ <c>WeatherConditions.SeaLevelPressureHpa</c>. <c>Float64</c>.</summary>
    public const ushort WeatherSeaLevelPressureHpa = 59;

    /// <summary>⭐ <c>WeatherConditions.RelativeHumidity</c> (0..1). <c>Float64</c>.</summary>
    public const ushort WeatherRelativeHumidity = 60;

    /// <summary>⭐ <c>CE-13022</c> (FS-5) — <c>FibreOpticShare.Share</c> (0..1) on the World Environment: the share of drones guided by fibre. <c>Float64</c>.</summary>
    public const ushort WorldFibreOpticShare = 502;

    /// <summary>⭐ <c>CE-6624</c> (moving rooms §7.13 TE-4) — couple this TRAIN CAR behind the car in front: its NETWORK id (resolved on the applying node). The handler
    /// adds <c>TrackCoupling</c> with <c>Behind</c> = the two cars' distance there (WYSIWYG); 0 is refused (uncoupling removes the component). <c>Int64</c>.</summary>
    public const ushort TrackCoupleTo = 503;

    /// <summary>⭐ <c>CE-6641</c> (docs/DESIGN_Building_Interiors.md §3j "5f") — a DOOR's state, <c>DoorState.State</c>: a <c>TerrainDoorState</c> (0 Closed · 1 Open · 2 Locked ·
    /// 3 Destroyed) as a number or its name. The AUTHOR's write (the Details Door tab, the door's map menu): applied at once on the door's owner, paused or not — never the
    /// actor's verb (<c>DoorCommandEvent</c>, which keeps its rules, its time and its reach). 504 measured free on behaviors, backend, coordinator and ui <c>2026-12-26</c>. <c>Int32</c>.</summary>
    public const ushort DoorState = 504;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.TargetCars</c> on the traffic settings entity: how many cars SUMO keeps on the net. <c>Float64</c>.</summary>
    public const ushort TrafficCars = 513;   // ⚠ was 504 until the merge: ui's DoorState has it

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.TargetPedestrians</c> on the traffic settings entity: how many pedestrians SUMO keeps walking. <c>Float64</c>.</summary>
    public const ushort TrafficPedestrians = 505;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.Seed</c> on the traffic settings entity: the trip generator's seed. <c>Float64</c>.</summary>
    public const ushort TrafficSeed = 506;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.StepSeconds</c> on the traffic settings entity: SUMO's step (s). <c>Float64</c>.</summary>
    public const ushort TrafficStepSeconds = 507;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.ShotPanicRadius</c> on the traffic settings entity: a shot panics pedestrians within this many metres (0 = the default). <c>Float64</c>.</summary>
    public const ushort TrafficShotPanicRadius = 508;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.BlastPanicRadius</c> on the traffic settings entity: a blast panics pedestrians within this many metres (0 = the default). <c>Float64</c>.</summary>
    public const ushort TrafficBlastPanicRadius = 509;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.MaxConverted</c> on the traffic settings entity: at most this many pedestrians become our civilians (0 = the default). <c>Float64</c>.</summary>
    public const ushort TrafficMaxConverted = 510;

    /// <summary>⭐ CE-18040 (AQ93 §16) — <c>TrafficDemand.CarSpawnPerStep</c> on the traffic settings entity: cars added per step while below the target (0 = the default). <c>Float64</c>.</summary>
    public const ushort TrafficCarsPerStep = 511;

    /// <summary>⭐ CE-18051 — <c>DroneBattery.Remaining01</c>: a drone's battery, a plane's fuel — the fraction it has left (0 … 1). <c>Float64</c>.</summary>
    public const ushort EnergyLeft = 512;

    /// <summary>⭐ CE-18061 — <c>Cargo.DeRigSeconds</c>: how long two men take to free an air-dropped vehicle (s; 0 = the default, <c>CargoRig.DefaultDeRigSeconds</c>). Carried by a vehicle rigged for a drop (<c>CargoRig</c>).</summary>
    public const ushort CargoDeRigSeconds = 514;

    /// <summary>⭐ CE-18067 — <c>AirCombatState.Skill</c> (a <c>PilotSkill</c>: 0 Rookie · 1 Veteran · 2 Ace): a fighter pilot's reactions, g and decisions. <c>Int32</c>.</summary>
    public const ushort AirCombatSkill = 515;

    /// <summary>⭐ CE-6657 — <c>SpawnArea.Site</c>: the training site (lane) a spawn point belongs to, as the site entity's NETWORK id (0 = none); a trainee spawned there is associated with it
    /// (stations E-20 / E-23). <c>Int64</c>.</summary>
    public const ushort SpawnAreaSite = 516;

    /// <summary>⭐ CE-6662 (ui) — <c>SpawnArea.Mode</c>: an area (0, a random free point inside the outline) or a spawn point (1, exactly here, one man at a time). 517 (was 506 until the merge: backend's TrafficSeed holds it; 505 → 516 likewise) measured free on
    /// behaviors, backend, coordinator and ui <c>2026-12-26</c>. <c>Int32</c>.</summary>
    public const ushort SpawnAreaMode = 517;

    /// <summary>⭐ CE-6639 (ui) — <c>VehicleLights.Discipline</c>, the crew's light discipline: a <c>LightDiscipline</c> (0 Normal · 1 Convoy · 2 Blackout · 3 Off) as a number or
    /// its name; the owner adds the component when the vehicle has none yet. 518 (was 515: tutorial's AirCombatSkill holds it) measured free on every lane <c>2026-12-26</c>. <c>Int32</c>.</summary>
    public const ushort LightsDiscipline = 518;

    /// <summary>⭐ CE-6677 (ui) — <c>GameplaySettings.RespawnDelaySeconds</c> on the World Environment: how long a dead Player waits before he may deploy again (s; absent = 10, 0 = he observes for good).
    /// 519 measured free on every origin branch <c>2026-12-28</c>. <c>Float64</c>.</summary>
    public const ushort WorldRespawnDelaySeconds = 519;

    // ⭐⭐ CE-18107 (tutorial; user: "how can i in the UI set the sea state? i do not see it in the global weather")
    //   — the SEA STATE a scenario is authored with. The three fields have always existed on WeatherConditions and
    //   DRIVE the simulation (Fdp.Toolkit.Terrain.SeaState.Of -> naval motion, ballistics, and the drawn water), but
    //   no attribute path reached them, so no form row could write one.
    //   ⚠⚠ 520-522, NOT 519: `ui` / `coordinator` took 519 for CE-6677 (WorldRespawnDelaySeconds) the SAME DAY, and my own
    //   tree could not see it. ⛔ An attribute id is a ushort on the WIRE (EntityAttributeChange.AttributeId), so a collision
    //   is a replication bug, not a merge conflict. ⇒ CHECK EVERY origin BRANCH before taking one (CE-18108).
    /// <summary>⭐ <c>WeatherConditions.WaveHeightM</c> — the significant wave height, metres. <c>Float64</c>.</summary>
    public const ushort WeatherWaveHeightM = 520;

    /// <summary>⭐ <c>WeatherConditions.WavePeriodS</c> — seconds between crests. <c>Float64</c>.</summary>
    public const ushort WeatherWavePeriodS = 521;

    /// <summary>⭐ <c>WeatherConditions.WaveFromDeg</c> — the direction the swell comes FROM, degrees. <c>Float64</c>.</summary>
    public const ushort WeatherWaveFromDeg = 522;

    /// <summary>⭐ CE-13419 (aero) — <c>PresetSeat.Vehicle</c>: the NETWORK id of the vehicle a man is created aboard of (<c>PresetSeatIntent</c>, applied by the creating node's <c>SeatPresetSystem</c>):
    /// how a creation request that crosses to another node says "seated in that car". 523–524 measured free on every fetched branch <c>2026-12-31</c>. <c>Int32</c>.</summary>
    public const ushort PresetSeatVehicle = 523;
    /// <summary>⭐ CE-13419 — <c>PresetSeat.Index</c>: which of its seats (0 = at the wheel). <c>Int32</c>.</summary>
    public const ushort PresetSeatIndex = 524;

    /// <summary>⭐ CE-13442 — <c>Appearance.Colour</c>: the body paint (<c>EntityAppearance.ColorRgba</c>, 0xRRGGBBAA) a created entity is given — how a car SUMO gave
    /// up keeps the paint it was drawn with when its creation request crosses to another node. 525 measured free on every fetched branch <c>2027-01-01</c>. <c>Int64</c>.</summary>
    public const ushort AppearanceColour = 525;

    /// <summary>⭐ <c>WeatherConditions.VisibilityM</c>. <c>Float64</c>.</summary>
    public const ushort WeatherVisibilityM = 61;

    /// <summary>⭐ <c>WeatherConditions.FogTopM</c>. <c>Float64</c>.</summary>
    public const ushort WeatherFogTopM = 62;

    /// <summary>⭐ <c>WeatherConditions.FogVisibilityM</c>. <c>Float64</c>.</summary>
    public const ushort WeatherFogVisibilityM = 63;

    /// <summary>⭐ <c>WeatherConditions.Precipitation</c> (a <c>PrecipitationKind</c>, 0..5). <c>Int32</c>.</summary>
    public const ushort WeatherPrecipitation = 64;

    /// <summary>⭐ <c>WeatherConditions.PrecipitationMmPerHour</c>. <c>Float64</c>.</summary>
    public const ushort WeatherPrecipitationMmPerHour = 65;

    /// <summary>⭐ <c>WeatherConditions.FeatherM</c> (the blend distance at a region's edge). <c>Float64</c>.</summary>
    public const ushort WeatherFeatherM = 66;

    // ── ⭐ Initial state S2 (docs/UX/DESIGN_Initial_State.md §3, R-4137) — the weapon's start state, on WeaponPosture (applied by the brain's node) ──

    /// <summary>⭐ <c>WeaponPosture.Kind</c> — a <c>WeaponPostureKind</c> (0 AtEase · 1 Ready · 2 Aimed) as a number or its name. <c>Int32</c>.</summary>
    public const ushort WeaponPosture = 70;

    /// <summary>⭐ <c>WeaponPosture.Point</c>, one axis per record — the axis (0 x · 1 y · 2 z) travels as <c>SubIndex1</c> (<c>{"Weapon.AimPoint":{"0":12.5}}</c>);
    /// aims at a point, not a unit. World metres. <c>Float64</c>.</summary>
    public const ushort WeaponAimPoint = 71;

    /// <summary>⭐ <c>WeaponPosture.Target</c> — the target unit's NETWORK id (0 clears); aims at it, not at a point. Resolved on the applying node (binary only). <c>Int64</c>.</summary>
    public const ushort WeaponAimTarget = 72;

    /// <summary>⭐ <c>WeaponPosture.HeldItem</c> — a <c>HeldItemKind</c> (0 None · 1 Weapon · 2 Throwable · 3 Phone · 4 Binoculars · 5 Bag) as a number or its name; a thing he does not
    /// have is refused (<c>HeldItems.Has</c>). <c>Int32</c>.</summary>
    public const ushort WeaponHeldItem = 73;

    // ── ⭐ Initial state S6 (docs/UX/DESIGN_Initial_State.md §3, R-4137) — the AI character settings, on CombatProficiency / CombatTemperament (applied by the brain's node) ──
    // ⭐ A NEGATIVE value is the RESET: it clears the field's authored bit, so the unit reads its type's value again (with the spread stamped at creation). The range is 0..1,
    //   so no real value collides — one id per authored fact, no second "reset" id to keep in step in four routing tables.

    /// <summary>⭐ <c>CombatProficiency.Authored</c> — what he CAN do, 0..1 (sets the authored bit); a negative value clears it. <c>Float64</c>.</summary>
    public const ushort Proficiency = 80;

    /// <summary>⭐ <c>CombatTemperament.RiskAcceptance</c> (bravery), 0..1; negative = reset. <c>Float64</c>.</summary>
    public const ushort TemperamentRiskAcceptance = 81;

    /// <summary>⭐ <c>CombatTemperament.Obedience</c>, 0..1; negative = reset. <c>Float64</c>.</summary>
    public const ushort TemperamentObedience = 82;

    /// <summary>⭐ <c>CombatTemperament.Nerve</c>, 0..1; negative = reset. <c>Float64</c>.</summary>
    public const ushort TemperamentNerve = 83;

    /// <summary>⭐ <c>CombatTemperament.Resolve</c>, 0..1; negative = reset. <c>Float64</c>.</summary>
    public const ushort TemperamentResolve = 84;

    // ── ⭐ Initial state S5 (docs/UX/DESIGN_Initial_State.md §3, "Damage") — the damage per body part, on PartDamage (owned with Health, Brain group) ──

    /// <summary>⭐ <c>PartDamage.Levels[part]</c> — the damage LEVEL 0..255 (clamped, rounded) of one part; the part id travels as <c>SubIndex1</c>
    /// (<c>{"Damage":{"Part":{"3":128}}}</c>), 0..15, anything else is refused. The component is added (with the body's plan) when the unit has none; a unit
    /// with no body is refused. The unit's capabilities follow at once (<c>CombatLife</c>). <c>Float64</c>.</summary>
    public const ushort DamagePart = 85;

    /// <summary>⭐ The mobility kill as one switch: non-zero raises every part of every Mobility zone to at least its wounded threshold, zero lowers them to 0
    /// (shares <see cref="DamagePart"/>'s value logic). A type with no Mobility zone is refused. <c>Int32</c> 1 / 0.</summary>
    public const ushort DamageMobilityKill = 86;

    // ── ⭐ CE-8015 (exp/agg-backend; agg-ui's UI-1, the unit form's Resolution section) — a stochastic unit's AggregateUnit ───────────────
    //   281–286 mirror the component's id (281), clear of the shared low range every lane grows (highest elsewhere: 86, measured 2026-11-16).
    //   ⭐ Values are the enums' bytes (AggregateResolution, ResolutionPin, UnitFormation, UnitPosture, PreparedLevel; Echelon 0 squad …).
    //   ⚠ A LIVE resolution change is the instructor's PIN (SV-14) — the manager runs the process; writing Resolution is for authoring.

    /// <summary><c>Aggregate.Resolution</c> — 1 Physical · 2 Fusion · 3 Stochastic (0 unset = physical).</summary>
    public const ushort AggregateResolution = 281;
    /// <summary><c>Aggregate.Pin</c> — the instructor's pin: 0 none · 1 keep · 2 physical · 3 stochastic.</summary>
    public const ushort AggregatePin = 282;
    /// <summary><c>Aggregate.Echelon</c> — 0 squad · 1 platoon · 2 company.</summary>
    public const ushort AggregateEchelon = 283;
    /// <summary><c>Aggregate.Formation</c> — 0 none · 1 column · 2 line · 3 assault.</summary>
    public const ushort AggregateFormation = 284;
    /// <summary><c>Aggregate.Posture</c> — 0 dismounted · 1 mounted.</summary>
    public const ushort AggregatePosture = 285;
    /// <summary><c>Aggregate.Prepared</c> — 0 none · 1 hasty · 2 prepared · 3 fortified.</summary>
    public const ushort AggregatePrepared = 286;
    // ⭐ CE-8022 ① (agg-ui's ask) — the unit's SHAPE, authored on the unit form (metres, degrees)
    /// <summary><c>Aggregate.Width</c> — the frontage (m, ≥ 0).</summary>
    public const ushort AggregateWidth = 287;
    /// <summary><c>Aggregate.Depth</c> — the depth (m, ≥ 0): a column's length (M-3).</summary>
    public const ushort AggregateDepth = 288;
    /// <summary><c>Aggregate.Heading</c> — the direction it faces / moves (degrees, 0..360).</summary>
    public const ushort AggregateHeading = 289;

    // ── ⭐ Simulated devices SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-175 / D-183) — a DEVICE's authored pairings ─────────────
    //   The ids mirror the components' (235 DeviceLinks, 327 ControlledEntities), as 281–289 mirror AggregateUnit's. The VALUE is the other entity's NETWORK id
    //   (0 = none); the applying node writes an EntityLink with the entity's GUID (RefSpec.ByExact), so the save names it as the hand-authored scenarios do.

    /// <summary><c>DeviceLinks.Peer0 / Peer1</c> — the device this one SENDS to; the slot (0 / 1) is <c>SubIndex1</c> (<c>{"Device":{"Link":{"0":42}}}</c>).
    /// A network id that names no DEVICE is refused (nothing applied). <c>Int64</c>.</summary>
    public const ushort DeviceLink = 235;

    /// <summary><c>ControlledEntities.Entity0…3</c> — what the device commands (a drone, a weapon); the slot (0–3) is <c>SubIndex1</c>. A network id that
    /// names nothing alive is refused. <c>Int64</c>.</summary>
    public const ushort DeviceControls = 327;

    /// <summary>⭐ CE-6672 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10c P-3) — <c>DeviceParams.Json</c> (the whole params object of the device's
    /// behaviour, as text); the applying node REPLACES the record (a device without one gets one). Mirrors <c>GlobalComponentIds.DeviceParams</c>. <c>String</c>.</summary>
    public const ushort DeviceParams = 296;
}
