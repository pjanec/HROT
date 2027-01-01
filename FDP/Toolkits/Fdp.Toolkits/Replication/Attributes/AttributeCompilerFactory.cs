using System;
﻿using System.Linq;
using System.Text.Json;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Core;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// Builds the application-wide <see cref="JsonAttributeCompiler"/> singleton used by
/// <see cref="Systems.CreateEntityRequestSystem"/> and
/// <see cref="Hrot.Map.Common.Systems.UpdateEntityAttributeRequestSystem"/>.
///
/// <para>
/// Registers the following JSON attribute paths:
/// <list type="bullet">
///   <item><c>"Name"</c> → <see cref="Fdp.Core.EntityInfo.Name"/> (ordinal: <c>dtEntityInfo</c>)</item>
///   <item><c>"Affiliation"</c> → <see cref="Fdp.Core.EntityInfo.ForceId"/> (ordinal: <c>dtEntityInfo</c>)</item>
///   <item><c>"Position.X"</c>, <c>"Position.Y"</c>, <c>"Position.Z"</c> (⭐ <c>CE-4073</c> — local ENU metres)
///         → <see cref="Fdp.Toolkit.Replication.Components.SimTransform.Position"/>, one axis each, a plain copy
///         (<see cref="SimTransformPosition.SetAxis"/>). ⭐ Registered on EVERY host — there is no geodetic frame to wait for.</item>
/// </list>
/// </para>
/// </summary>
public static class AttributeCompilerFactory
{

    // ── Public factory ────────────────────────────────────────────────────────

    /// <summary>
    /// Constructs an immutable <see cref="JsonAttributeCompiler"/> with the standard SimHost
    /// attribute routing table.
    /// </summary>
    /// <remarks>⭐ <c>CE-4073</c> — there is no <c>IGeographicTransform</c> parameter: the position route is local ENU metres, so it
    /// cannot be gated on one (it used to be, and a host with no terrain silently dropped position patches).</remarks>
    public static JsonAttributeCompiler Build()
    {
        var builder = new AttributeCompilerBuilder()

            // ── IgEntityData — unmanaged struct paths ───────────────────────────────────
            .RegisterValuePath<Fdp.Core.EntityInfo>(
                "Name",
                ( ref Fdp.Core.EntityInfo c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r ) =>
                    c.Name = r.GetString() ?? string.Empty,
                kind: KindOf("Name") )

            .RegisterValuePath<Fdp.Core.EntityInfo>(
                "Affiliation",
                ( ref Fdp.Core.EntityInfo c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r ) =>
                    c.ForceId = r.TokenType == JsonTokenType.Number
                        ? MapAffiliationInt( r.GetInt32())
                        : MapAffiliationString( r.GetString()),
                kind: KindOf("Affiliation") );

        // ── SimTransform — Position.X/Y/Z: local ENU metres, a plain copy per axis, on EVERY host (CE-4073) ──────────────────
        builder
            .RegisterValuePath<SimTransform>(
                "Position.X",
                (ref SimTransform st, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => SimTransformPosition.SetAxis(ref st, 0, r.GetDouble()),
                kind: KindOf("Position.X"))
            .RegisterValuePath<SimTransform>(
                "Position.Y",
                (ref SimTransform st, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => SimTransformPosition.SetAxis(ref st, 1, r.GetDouble()),
                kind: KindOf("Position.Y"))
            .RegisterValuePath<SimTransform>(
                "Position.Z",
                (ref SimTransform st, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => SimTransformPosition.SetAxis(ref st, 2, r.GetDouble()),
                kind: KindOf("Position.Z"));

        // ── SimTransform — Heading (compass degrees, always registered) ───────
        builder.RegisterValuePath<SimTransform>(
            "Heading",
            (ref SimTransform st, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
            {
                // ⭐⭐ Q59-F5 — CALL the shared conversion; do not re-derive it. This used to inline
                //    `(90 - h) * π/180` + `CreateFromAxisAngle(UnitZ, …)`, which is numerically identical
                //    to the bridge and was therefore NOT a defect — ⛔ but it was the third copy of one
                //    formula, and F3 is what the third copy of a formula eventually becomes (the
                //    DescriptorMapper copy drifted to the wrong axis entirely).
                // 📌 AttributeIds.Heading's own doc already claimed "no new conversion math was
                //    written; the installer reuses the bridge" — true of the installer, false here until now.
                // ⭐ STEER P3 row 7 — a heading-only patch keeps the body's pitch and roll (never levels a banked aircraft)
                st.Rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem
                    .WithHeadingDeg(st.Rotation, (float)r.GetDouble());
            },
            kind: KindOf("Heading"));

        // ── ScenarioClock — ⭐ CE-3216 S1-0 (W-8): a runtime edit sets a new start time, as sent; never re-anchored ───────────
        builder
            .RegisterValuePath<Fdp.Toolkit.Weather.ScenarioClock>(
                "ScenarioStartUtcTicks",
                (ref Fdp.Toolkit.Weather.ScenarioClock c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StartUtcTicks = r.GetInt64(),
                kind: KindOf("ScenarioStartUtcTicks"))
            .RegisterValuePath<Fdp.Toolkit.Weather.ScenarioClock>(
                "ScenarioUtcOffsetMinutes",
                (ref Fdp.Toolkit.Weather.ScenarioClock c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.DisplayUtcOffsetMinutes = (short)r.GetInt32(),
                kind: KindOf("ScenarioUtcOffsetMinutes"));

        // ── Fear (the shared creature fear, CE-4628; was CivilianState's) — ⭐ CE-4024 (AQ93 §15 K5): a fright, so a converted SUMO pedestrian is born in panic ───────────
        builder
            .RegisterValuePath<Fdp.Toolkit.Creatures.Fear>(
                "Fear",
                (ref Fdp.Toolkit.Creatures.Fear c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => CivilianFright.SetFear(ref c, r.GetDouble()),
                kind: KindOf("Fear"))
            .RegisterValuePath<Fdp.Toolkit.Creatures.Fear>(
                "FrightFrom.X",
                (ref Fdp.Toolkit.Creatures.Fear c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => CivilianFright.SetFrom(ref c, 0, r.GetDouble()),
                kind: KindOf("FrightFrom.X"))
            .RegisterValuePath<Fdp.Toolkit.Creatures.Fear>(
                "FrightFrom.Y",
                (ref Fdp.Toolkit.Creatures.Fear c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => CivilianFright.SetFrom(ref c, 1, r.GetDouble()),
                kind: KindOf("FrightFrom.Y"))
            .RegisterValuePath<Fdp.Toolkit.Creatures.Fear>(
                "FrightFrom.Z",
                (ref Fdp.Toolkit.Creatures.Fear c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => CivilianFright.SetFrom(ref c, 2, r.GetDouble()),
                kind: KindOf("FrightFrom.Z"));

        // ── RuleControl — ⭐ rules V-4 (§00.10): an instructor's / agent's request to a rule entity, honoured once per Seq by the owner ───────
        builder
            .RegisterValuePath<Fdp.Toolkit.ScenarioRules.RuleControl>(
                "Rule.Request",
                (ref Fdp.Toolkit.ScenarioRules.RuleControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Request = (byte)r.GetInt32(),
                kind: KindOf("Rule.Request"))
            .RegisterValuePath<Fdp.Toolkit.ScenarioRules.RuleControl>(
                "Rule.Seq",
                (ref Fdp.Toolkit.ScenarioRules.RuleControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Seq = r.GetInt32(),
                kind: KindOf("Rule.Seq"))
            .RegisterValuePath<Fdp.Toolkit.ScenarioRules.RuleControl>(
                "Rule.Origin",
                (ref Fdp.Toolkit.ScenarioRules.RuleControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Origin = (byte)r.GetInt32(),
                kind: KindOf("Rule.Origin"));

        // ── ⭐ CE-2503 — a MALFUNCTION request (DESIGN_Malfunctions.md §3, §8a): the staged fields, then Malfunction.Seq COMMITS them into the owner's ring ───────
        builder
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Op",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageOp = (Fdp.Toolkit.Malfunctions.MalfunctionOp)r.GetInt32(),
                kind: KindOf("Malfunction.Op"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Kind",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageKind = r.GetInt32(),
                kind: KindOf("Malfunction.Kind"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.RowId",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageRowId = (ushort)r.GetInt32(),
                kind: KindOf("Malfunction.RowId"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Severity",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageSeverity = (float)r.GetDouble(),
                kind: KindOf("Malfunction.Severity"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Duration",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageDuration = (float)r.GetDouble(),
                kind: KindOf("Malfunction.Duration"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Expected",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageExpected = (Fdp.Toolkit.Malfunctions.MalfunctionExit)r.GetInt32(),
                kind: KindOf("Malfunction.Expected"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Within",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageWithin = (float)r.GetDouble(),
                kind: KindOf("Malfunction.Within"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Source",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.StageSource = (Fdp.Toolkit.Malfunctions.MalfunctionSource)r.GetInt32(),
                kind: KindOf("Malfunction.Source"))
            .RegisterValuePath<Fdp.Toolkit.Malfunctions.MalfunctionControl>(
                "Malfunction.Seq",
                (ref Fdp.Toolkit.Malfunctions.MalfunctionControl c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => Fdp.Toolkit.Malfunctions.MalfunctionCommands.Commit(ref c),
                kind: KindOf("Malfunction.Seq"));

        // ── RuleEdit — ⭐ rules ② (§00.11a, R1): a live edit of a rule's params; an immutable managed record, each path REPLACES it whole ───────
        builder
            .RegisterReplacePath<Fdp.Toolkit.ScenarioRules.RuleEdit>(
                "Rule.Params",
                (Fdp.Toolkit.ScenarioRules.RuleEdit old, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => old with { Json = r.TokenType == JsonTokenType.String ? r.GetString() ?? "" : JsonDocument.ParseValue(ref r).RootElement.GetRawText() },
                kind: KindOf("Rule.Params"))
            .RegisterReplacePath<Fdp.Toolkit.ScenarioRules.RuleEdit>(
                "Rule.EditSeq",
                (Fdp.Toolkit.ScenarioRules.RuleEdit old, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => old with { Seq = r.GetInt32() },
                kind: KindOf("Rule.EditSeq"))
            .RegisterReplacePath<Fdp.Toolkit.ScenarioRules.RuleEdit>(
                "Rule.EditOrigin",
                (Fdp.Toolkit.ScenarioRules.RuleEdit old, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => old with { Origin = r.GetInt32() },
                kind: KindOf("Rule.EditOrigin"));

        // ── B-4 / Details forms D2 (docs/UX/DESIGN_Details_Forms.md §4.1) — the fields a form writes; the value logic is FormAttributes' (shared with the binary handlers) ──
        builder
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.Health>(
                "Health.Current",
                (ref Fdp.Toolkit.Combat.Components.Health c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetHealth(ref c, r.GetDouble()),
                kind: KindOf("Health.Current"))
            .RegisterValuePath<Fdp.Toolkit.Motion.DroneBattery>(   // ⭐ CE-18051
                "Energy.Left",
                (ref Fdp.Toolkit.Motion.DroneBattery c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Remaining01 = (float)Math.Clamp(r.GetDouble(), 0.0, 1.0),
                kind: KindOf("Energy.Left"))
            .RegisterValuePath<Fdp.Toolkit.Motion.CargoRig>(   // ⭐ CE-18061 — the JSON arm, missed with the binary one
                "Cargo.DeRigSeconds",
                (ref Fdp.Toolkit.Motion.CargoRig c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.DeRigSeconds = (float)Math.Clamp(r.GetDouble(), 0.0, 3600.0),
                kind: KindOf("Cargo.DeRigSeconds"))
            .RegisterValuePath<Fdp.Toolkit.Motion.AirCombatState>(   // ⭐ CE-18067
                "AirCombat.Skill",
                (ref Fdp.Toolkit.Motion.AirCombatState c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { if (FormAttributes.TryEnum<Fdp.Toolkit.Motion.PilotSkill>(ref r, out var skill)) c.Skill = skill; },
                kind: KindOf("AirCombat.Skill"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(   // ⭐ CE-13419
                "PresetSeat.Vehicle",
                (ref Fdp.Toolkit.Behavior.Components.PresetSeatIntent c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.HostNetworkId = r.GetInt32(),
                kind: KindOf("PresetSeat.Vehicle"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(
                "PresetSeat.Index",
                (ref Fdp.Toolkit.Behavior.Components.PresetSeatIntent c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Seat = (byte)Math.Clamp(r.GetInt32(), 0, 255),
                kind: KindOf("PresetSeat.Index"))
            .RegisterValuePath<Fdp.Core.EntityAppearance>(   // ⭐ CE-13442
                "Appearance.Colour",
                (ref Fdp.Core.EntityAppearance c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.ColorRgba = unchecked((uint)r.GetInt64()),
                kind: KindOf("Appearance.Colour"))
            .RegisterValuePath<Hrot.Common.Playable>(
                "Playable.Side",
                (ref Hrot.Common.Playable c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Side = FormAttributes.Force(ref r),
                kind: KindOf("Playable.Side"))
            .RegisterValuePath<Hrot.Common.Playable>(
                "Playable.SlotName",
                (ref Hrot.Common.Playable c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.SlotName = new FixedString32(r.GetString() ?? string.Empty),
                kind: KindOf("Playable.SlotName"))
            .RegisterValuePath<Hrot.Common.SpawnArea>(
                "SpawnArea.Side",
                (ref Hrot.Common.SpawnArea c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Side = FormAttributes.Force(ref r),
                kind: KindOf("SpawnArea.Side"))
            .RegisterValuePath<Hrot.Common.SpawnArea>(
                "SpawnArea.FacingDeg",
                (ref Hrot.Common.SpawnArea c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.FacingDeg = (float)r.GetDouble(),
                kind: KindOf("SpawnArea.FacingDeg"))
            .RegisterValuePath<Hrot.Common.SpawnArea>(
                "SpawnArea.Mode",
                (ref Hrot.Common.SpawnArea c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Mode = r.GetInt32() == 1 ? Hrot.Common.SpawnAreaMode.Point : Hrot.Common.SpawnAreaMode.Area,
                kind: KindOf("SpawnArea.Mode"))
            .RegisterValuePath<Hrot.Common.SpawnArea>(
                "SpawnArea.Site",
                (ref Hrot.Common.SpawnArea c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Site = FormAttributes.LinkOf(r.GetInt64()),
                kind: KindOf("SpawnArea.Site"))
            // ⭐ the mount index is indices[0]; mount 0 is this component. A mount CHILD (1–3) is another entity — a component setter cannot reach it, and a creation request has none yet;
            //   mounts 1–3 are written by the BINARY handler only (it has the world).
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.WeaponState>(
                "Ammo.*",
                (ref Fdp.Toolkit.Combat.Components.WeaponState c, scoped ReadOnlySpan<int> idx, ref Utf8JsonReader r) =>
                {
                    double v = r.GetDouble();
                    if (idx.Length == 0 || idx[0] <= 0) FormAttributes.SetAmmo(ref c, v);
                },
                kind: KindOf("Ammo.*"))
            // ⭐ a creation request sets the INTENT (the spawn seeds the status from it); a stance the type does not declare cannot be judged here (no world) — the binary path judges
            .RegisterValuePath<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(
                "Stance",
                (ref Hrot.MuscleCharacter.Animation.Components.StanceIntent c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
                {
                    if (FormAttributes.TryStance(ref r, out var stance)) c.TargetStance = stance;
                },
                kind: KindOf("Stance"))
            // ⭐ Initial state S2 — the weapon's start state on a creation request (a live entity goes through the binary handlers, which judge against the world)
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.WeaponPosture>(
                "Weapon.Posture",
                (ref Fdp.Toolkit.Combat.Components.WeaponPosture c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
                {
                    if (FormAttributes.TryEnum<Fdp.Toolkit.Combat.Components.WeaponPostureKind>(ref r, out var kind)) c.Kind = kind;
                },
                kind: KindOf("Weapon.Posture"))
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.WeaponPosture>(
                "Weapon.AimPoint.*",
                (ref Fdp.Toolkit.Combat.Components.WeaponPosture c, scoped ReadOnlySpan<int> idx, ref Utf8JsonReader r) =>
                {
                    if (idx.Length > 0) Fdp.Toolkit.Combat.WeaponPostureOf.AuthorAimPoint(ref c, idx[0], (float)r.GetDouble());
                },
                kind: KindOf("Weapon.AimPoint.*"))
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.WeaponPosture>(
                "Weapon.HeldItem",
                (ref Fdp.Toolkit.Combat.Components.WeaponPosture c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
                {
                    if (FormAttributes.TryEnum<Fdp.Toolkit.Combat.Components.HeldItemKind>(ref r, out var item)) c.HeldItem = item;
                },
                kind: KindOf("Weapon.HeldItem"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.VehicleLights>(
                "Lights.Discipline",
                (ref Fdp.Toolkit.Behavior.Components.VehicleLights c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
                {
                    if (FormAttributes.TryEnum<Fdp.Toolkit.Behavior.Components.LightDiscipline>(ref r, out var discipline)) c.Discipline = discipline;
                },
                kind: KindOf("Lights.Discipline"))
            // ⚠ a creation request cannot aim at a LIVE unit (no world to resolve the id in): the path is registered so the edge carries it, and the
            //   value is applied only by the binary handler on a live entity (FormAttributeInstaller) — on a creation request it is consumed and ignored
            .RegisterValuePath<Fdp.Toolkit.Combat.Components.WeaponPosture>(
                "Weapon.AimTarget",
                (ref Fdp.Toolkit.Combat.Components.WeaponPosture c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { r.Skip(); },
                kind: KindOf("Weapon.AimTarget"))
            // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-175) — a device's pairings name LIVE entities (a network id, resolved where the device lives): as
            //   Weapon.AimTarget, the creation request consumes and ignores them; the binary handler applies them (FormAttributeInstaller)
            .RegisterValuePath<Fdp.Toolkit.Behavior.Devices.DeviceLinks>(
                "Device.Link.*",
                (ref Fdp.Toolkit.Behavior.Devices.DeviceLinks c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { r.Skip(); },
                kind: KindOf("Device.Link.*"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Devices.ControlledEntities>(
                "Device.Controls.*",
                (ref Fdp.Toolkit.Behavior.Devices.ControlledEntities c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { r.Skip(); },
                kind: KindOf("Device.Controls.*"))
            // ⭐ CE-6672 — a device's own params: a managed record, REPLACED whole (the JSON's string, or an inline object's raw text)
            .RegisterReplacePath<Fdp.Toolkit.Behavior.Devices.DeviceParams>(
                "Device.Params",
                (Fdp.Toolkit.Behavior.Devices.DeviceParams old, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => new Fdp.Toolkit.Behavior.Devices.DeviceParams
                {
                    Json = r.TokenType == JsonTokenType.String ? r.GetString() ?? "{}" : JsonDocument.ParseValue(ref r).RootElement.GetRawText(),
                },
                kind: KindOf("Device.Params"))
            // ⭐ CE-6624 — a coupling names a LIVE car: as Weapon.AimTarget, the creation request consumes and ignores it; the binary handler applies it
            .RegisterValuePath<Fdp.Toolkit.Terrain.TrackCoupling>(
                "Track.CoupleTo",
                (ref Fdp.Toolkit.Terrain.TrackCoupling c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { r.Skip(); },
                kind: KindOf("Track.CoupleTo"))
            // ⭐ CE-6641 (Building Interiors §3j 5f) — a door's state, by number or name; an undefined value is ignored (nothing applied)
            .RegisterValuePath<Fdp.Toolkit.Terrain.DoorState>(
                "Door.State",
                (ref Fdp.Toolkit.Terrain.DoorState c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) =>
                {
                    if (FormAttributes.TryEnum<Fdp.Toolkit.Terrain.TerrainDoorState>(ref r, out var state)) c.State = state;
                },
                kind: KindOf("Door.State"))
            // ⭐ Initial state S5 — the damage per part on a creation request (the live write, with its body / capability judgement, is the binary handler's)
            .RegisterValuePath<Fdp.Toolkit.Physics.BodyParts.PartDamage>(
                "Damage.Part.*",
                (ref Fdp.Toolkit.Physics.BodyParts.PartDamage c, scoped ReadOnlySpan<int> idx, ref Utf8JsonReader r) =>
                {
                    double v = r.GetDouble();
                    if (idx.Length > 0) FormAttributes.SetPartLevel(ref c, idx[0], v);
                },
                kind: KindOf("Damage.Part.*"))
            // ⚠ the mobility kill needs the unit's TYPE (its Mobility zones): a creation request has no world to judge in — consumed and ignored; the binary handler applies it on a live unit
            .RegisterValuePath<Fdp.Toolkit.Physics.BodyParts.PartDamage>(
                "Damage.MobilityKill",
                (ref Fdp.Toolkit.Physics.BodyParts.PartDamage c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => { r.Skip(); },
                kind: KindOf("Damage.MobilityKill"))
            // ⭐ Initial state S6 — the AI character settings (a negative value resets); FormAttributes holds the value logic
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.CombatProficiency>(
                "Proficiency",
                (ref Fdp.Toolkit.Behavior.Components.CombatProficiency c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetProficiency(ref c, r.GetDouble()),
                kind: KindOf("Proficiency"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.CombatTemperament>(
                "Temperament.RiskAcceptance",
                (ref Fdp.Toolkit.Behavior.Components.CombatTemperament c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetTemperament(ref c, FormAttributes.TemperamentField.RiskAcceptance, r.GetDouble()),
                kind: KindOf("Temperament.RiskAcceptance"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.CombatTemperament>(
                "Temperament.Obedience",
                (ref Fdp.Toolkit.Behavior.Components.CombatTemperament c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetTemperament(ref c, FormAttributes.TemperamentField.Obedience, r.GetDouble()),
                kind: KindOf("Temperament.Obedience"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.CombatTemperament>(
                "Temperament.Nerve",
                (ref Fdp.Toolkit.Behavior.Components.CombatTemperament c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetTemperament(ref c, FormAttributes.TemperamentField.Nerve, r.GetDouble()),
                kind: KindOf("Temperament.Nerve"))
            .RegisterValuePath<Fdp.Toolkit.Behavior.Components.CombatTemperament>(
                "Temperament.Resolve",
                (ref Fdp.Toolkit.Behavior.Components.CombatTemperament c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetTemperament(ref c, FormAttributes.TemperamentField.Resolve, r.GetDouble()),
                kind: KindOf("Temperament.Resolve"));

        foreach (var id in FormAttributeInstaller.AggregateIds)   // ⭐ CE-8015 — a stochastic unit's AggregateUnit
        {
            ushort attribute = id;
            var def = AttributeVocabulary.All.Single(d => d.AttributeId == attribute);
            builder.RegisterValuePath<Fdp.Toolkit.Aggregate.AggregateUnit>(
                def.JsonPath,
                (ref Fdp.Toolkit.Aggregate.AggregateUnit c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetAggregate(ref c, attribute, r.GetDouble()),
                kind: def.Kind);
        }

        foreach (var id in FormAttributeInstaller.TrafficIds)   // ⭐ CE-18040 — the traffic settings
        {
            ushort attribute = id;
            var def = AttributeVocabulary.All.Single(d => d.AttributeId == attribute);
            builder.RegisterValuePath<Fdp.Toolkit.Traffic.TrafficDemand>(
                def.JsonPath,
                (ref Fdp.Toolkit.Traffic.TrafficDemand c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetTraffic(ref c, attribute, r.GetDouble()),
                kind: def.Kind);
        }

        {   // ⭐ CE-13022 (FS-5) — the world's fibre-optic share (0..1)
            var def = AttributeVocabulary.All.Single(d => d.AttributeId == AttributeIds.WorldFibreOpticShare);
            builder.RegisterValuePath<Fdp.Toolkit.Motion.FibreOpticShare>(
                def.JsonPath,
                (ref Fdp.Toolkit.Motion.FibreOpticShare c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.Share = (float)Math.Clamp(r.GetDouble(), 0.0, 1.0),
                kind: def.Kind);
        }

        {   // ⭐ CE-6677 — the world's respawn delay (s, never negative; 0 = observe for good)
            var def = AttributeVocabulary.All.Single(d => d.AttributeId == AttributeIds.WorldRespawnDelaySeconds);
            builder.RegisterValuePath<Hrot.Common.GameplaySettings>(
                def.JsonPath,
                (ref Hrot.Common.GameplaySettings c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => c.RespawnDelaySeconds = (float)Math.Clamp(r.GetDouble(), 0.0, FormAttributes.MaxRespawnDelaySeconds),
                kind: def.Kind);
        }

        foreach (var id in FormAttributeInstaller.WeatherIds)
        {
            ushort attribute = id;
            var def = AttributeVocabulary.All.Single(d => d.AttributeId == attribute);
            builder.RegisterValuePath<Fdp.Toolkit.Weather.WeatherConditions>(
                def.JsonPath,
                (ref Fdp.Toolkit.Weather.WeatherConditions c, scoped ReadOnlySpan<int> _, ref Utf8JsonReader r) => FormAttributes.SetWeather(ref c, attribute, r.GetDouble()),
                kind: def.Kind);
        }

        return builder.Build();
    }

    /// <summary>
    /// Constructs an immutable <see cref="JsonToRecordCompiler"/> with the standard SimHost
    /// binary attribute routing schema.
    /// </summary>
    /// <remarks>
    /// <para>⭐⭐⭐ Registers the same paths as <see cref="Build"/> so that the JSON→ECS and JSON→Binary
    /// pipelines stay in perfect sync — 📄 the owning design's own words
    /// *(<c>docs/designs/attribs2/ATTR2-DESIGN.md</c> §3.2)*.</para>
    ///
    /// <para>🔴🔴 <b><c>AX-018</c> — that promise had FAILED, and nothing detected it.</b> 📐 Measured
    /// <c>2026-08-26</c>: <c>Heading</c> was added to <see cref="Build"/> and to
    /// <see cref="BuildBinaryInterpreter"/> *(Axis-B item ②)* and to <b>neither edge table</b>. ⇒ the
    /// interpreter stood ready to apply <c>Heading</c> that no edge table could ever emit, so a heading
    /// crossing the JSON→binary route emitted <b>zero records</b> — ⛔ silently: no exception, no log, the
    /// rotation simply never left the edge.</para>
    ///
    /// <para>⭐⭐ <b>This is now the SOLE edge table.</b> ⚠ <c>IgApplication</c> used to hand-copy these
    /// registrations with a comment saying they must stay in sync — ⛔ ruling 9, and the comment WAS the
    /// enforcement. ⭐ Railed by <c>TheFourRoutingTablesAgreeTests</c>: the vocabulary is pinned against
    /// <see cref="Build"/>'s own <c>RegisteredPaths</c>, and a second builder anywhere in the tree is a
    /// source-scan red.</para>
    /// </remarks>
    public static JsonToRecordCompiler BuildEdgeCompiler()
    {
        // ⭐⭐⭐ Q59-A1′ — DERIVED, not spelled out. This table used to re-list every path by hand, which is
        //    how AX-018's `Heading` row came to be missing from it while Build() and BuildBinaryInterpreter()
        //    both had one — silently, for months.
        // ⇒ ⭐⭐ a row can no longer be missing HERE by construction; the only place to add an attribute is
        //    AttributeVocabulary.All.
        // ⚠ Every definition is registered: the edge only TRANSCRIBES JSON into records.
        var builder = new JsonToRecordCompilerBuilder();

        foreach (var d in AttributeVocabulary.All)
            builder.Register(d.JsonPath, d.AttributeId, d.Kind);

        return builder.Build();
    }

    /// <summary>
    /// Constructs a <see cref="BinaryInterpreter"/> configured with the standard SimHost
    /// domain installers.
    /// </summary>
    /// <remarks>⭐ <c>CE-4073</c> — no <c>IGeographicTransform</c> parameter: <see cref="SimTransformAttributeInstaller"/> copies local
    /// ENU metres, so it is added on every host (it used to be added only when a transform was passed).</remarks>
    public static BinaryInterpreter<EntityAttributeChange> BuildBinaryInterpreter()
    {
        var builder = new BinaryInterpreterBuilder<EntityAttributeChange>(r => r.AttributeId)
            .AddInstaller(new EntityDataAttributeInstaller())
            // ⭐⭐⭐ CE-4073 — the position (local ENU metres, a copy per axis), UNCONDITIONALLY. ⛔ It used to be added only
            //    `if (geoTransform != null)` — the gate that made a host with no terrain drop position patches silently.
            .AddInstaller(new SimTransformAttributeInstaller())
            // ⭐⭐ Axis-B item ② — heading, also unconditional: a compass heading is already in the units
            //    SimTransformBridgeSystem.HeadingDegToRotation takes.
            .AddInstaller(new SimTransformHeadingInstaller())
            .AddInstaller(new ScenarioClockAttributeInstaller())    // ⭐ CE-3216 S1-0 — the scenario start time (no geo transform needed)
            .AddInstaller(new CivilianFrightAttributeInstaller())   // ⭐ CE-4024 — a civilian's fright (AQ93 §15 K5)
            .AddInstaller(new RuleControlAttributeInstaller())      // ⭐ rules V-4 — a rule entity's runtime control
            .AddInstaller(new MalfunctionControlAttributeInstaller())   // ⭐ CE-2503 — a malfunction request (the RuleControl twin)
            .AddInstaller(new DeviceParamsAttributeInstaller())      // ⭐ CE-6672 — a device's own params (managed, replaced whole)
            .AddInstaller(new RuleEditAttributeInstaller())         // ⭐ rules ② — a live edit of a rule's params (managed, replaced whole)
            .AddInstaller(new FormAttributeInstaller());            // ⭐ B-4 / Details forms D2 — strength, playable, spawn area, ammunition, stance, weather

        return builder.Build();
    }

    // ── Internal helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐ <c>Q59-A1′</c> — the declared kind for a path, so the JSON routing table and the edge table read
    /// the SAME value. ⛔ Throws rather than defaulting: a path registered here but absent from
    /// <see cref="AttributeVocabulary"/> is a half-registration, which is exactly what this design ends.
    /// </summary>
    private static AttributeValueKind KindOf(string jsonPath)
        => AttributeVocabulary.All.SingleOrDefault(d => d.JsonPath == jsonPath)?.Kind
           ?? throw new InvalidOperationException(
               $"JSON path '{jsonPath}' is registered in Build() but not declared in " +
               "AttributeVocabulary.All. Add the definition there first — it is the single declaration.");


    /// <summary>
    /// Maps a JSON affiliation string (e.g. <c>"FORCE_FRIENDLY"</c>) to a <see cref="ForceId"/>.
    /// Unrecognised values map to <see cref="ForceId.Neutral"/>.
    /// </summary>
    internal static ForceId MapAffiliationString(string? value) =>
        value switch
        {
            "FORCE_FRIENDLY" => ForceId.Friend,
            "FORCE_OPPOSING" => ForceId.Hostile,
            "FORCE_NEUTRAL"  => ForceId.Neutral,
            _                => ForceId.Neutral,
        };

    /// <summary>
    /// Maps a JSON affiliation integer (the raw <see cref="ForceIdentifier"/> ordinal) to a
    /// <see cref="ForceId"/>. Handles the ExCon default JSON serialisation which emits enums
    /// as their underlying integer value (e.g. <c>2</c> for <c>FORCE_OPPOSING</c>).
    /// </summary>
    internal static ForceId MapAffiliationInt(int value) =>
        (ForceIdentifier)value switch
        {
            ForceIdentifier.Friendly => ForceId.Friend,
            ForceIdentifier.Opposing => ForceId.Hostile,
            ForceIdentifier.Neutral  => ForceId.Neutral,
            _                        => ForceId.Neutral,
        };
}
