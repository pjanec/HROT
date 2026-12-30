using System;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Weather;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Stance;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// ⭐ B-4 / Details forms D2 (<c>docs/UX/DESIGN_Details_Forms.md</c> §4.1) — the VALUE logic of the form attributes, in ONE place: the JSON setters
/// (<see cref="AttributeCompilerFactory.Build"/>) and the binary handlers (<see cref="FormAttributeInstaller"/>) both call it, so the two routes cannot
/// disagree on a clamp, a token or a rejection.
/// </summary>
public static class FormAttributes
{
    // ── reading a value, whatever its kind ───────────────────────────────────────────────────────────────

    /// <summary>The numeric value of a record, whatever numeric kind it was sent as.</summary>
    public static double AsDouble(in AttributeValue v) => v.Kind switch
    {
        AttributeValueKind.CsInt32 => v.IntValue,
        AttributeValueKind.CsInt64 => v.LongValue,
        AttributeValueKind.CsFloat32 => v.FloatValue,
        AttributeValueKind.Bool => v.BoolValue ? 1 : 0,
        AttributeValueKind.CsString => double.TryParse(v.StringValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0d,
        _ => v.DoubleValue,
    };

    /// <summary>⭐ CE-6625 / CE-6657 — the AUTHORED link to a live entity: its network id plus its GUID, so a scenario save names it by GUID (R-184, S8) and a reload resolves it.</summary>
    public static Fdp.Toolkit.Replication.EntityLink AuthoredLink(EntityRepository repo, Entity target, int networkId)
    {
        var r = new Fdp.Toolkit.Replication.EntityRef(networkId);
        return repo.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && repo.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(target)
            ? new Fdp.Toolkit.Replication.EntityLink(r, RefSpec.ByExact(repo.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(target).Value))
            : new Fdp.Toolkit.Replication.EntityLink(r);
    }

    /// <summary>⭐ CE-6657 — a training site is named by its <c>RefKey</c> at run time (an episode starts "at <c>@Lane1</c>", training §47), so choosing a lane gives it one
    /// from its name when it has none (unique, ASCII letters and digits, as the Training course section does). A repo that does not register RefKey is left alone.</summary>
    public static void EnsureRefKey(EntityRepository repo, Entity entity)
    {
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.RefKey>() || repo.HasComponent<Fdp.Toolkit.Scenario.RefKey>(entity)) return;
        var b = new System.Text.StringBuilder();
        if (repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(entity))
            foreach (char c in repo.GetComponentRO<EntityInfo>(entity).Name.ToString())
                if (char.IsAsciiLetterOrDigit(c) && b.Length < 27) b.Append(c);
        if (b.Length == 0) b.Append("Site");
        var taken = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        foreach (var e in repo.Query().With<Fdp.Toolkit.Scenario.RefKey>().Build()) taken.Add(repo.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(e).Value.ToString());
        string name = b.ToString(), key = name;
        for (int n = 2; taken.Contains(key); n++) key = name + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        repo.AddComponent(entity, new Fdp.Toolkit.Scenario.RefKey(key));
    }

    /// <summary>⭐ CE-6657 — the link a network id authors (0 or out of range = none); the scenario save turns it into the entity's reference.</summary>
    public static Fdp.Toolkit.Replication.EntityLink LinkOf(long networkId)
        => networkId is > 0 and <= int.MaxValue ? new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef((int)networkId)) : Fdp.Toolkit.Replication.EntityLink.None;

    /// <summary>A force token — the shapes <c>Affiliation</c> takes: a number (the ordinal) or <c>FORCE_*</c> text.</summary>
    public static ForceId Force(in AttributeValue v)
        => v.Kind == AttributeValueKind.CsString
            ? AttributeCompilerFactory.MapAffiliationString(v.StringValue)
            : AttributeCompilerFactory.MapAffiliationInt((int)AsDouble(v));

    /// <summary>The same token read from JSON.</summary>
    public static ForceId Force(ref Utf8JsonReader r)
        => r.TokenType == JsonTokenType.Number ? AttributeCompilerFactory.MapAffiliationInt(r.GetInt32()) : AttributeCompilerFactory.MapAffiliationString(r.GetString());

    // ── Health ───────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Strength: clamped to [0, <see cref="Health.Max"/>].</summary>
    public static void SetHealth(ref Health h, double value)
        => h.Current = (float)Math.Clamp(value, 0d, Math.Max(0f, h.Max));

    // ── Ammunition ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One mount's rounds: clamped to [0, <see cref="WeaponState.MaxAmmo"/>].</summary>
    public static void SetAmmo(ref WeaponState w, double value)
        => w.Ammo = (int)Math.Clamp(Math.Round(value), 0d, Math.Max(0, w.MaxAmmo));

    /// <summary>The mount child of <paramref name="unit"/> with <c>WeaponMountInfo.MountIndex == mount</c> (mounts 1–3), the way
    /// <c>WeaponAmmoMirrorSystem</c> finds them: a <c>WeaponMountInfo</c> + <c>PartMetadata</c> child whose parent is the unit. <c>false</c> when there is none.</summary>
    public static bool TryFindMount(EntityRepository repo, Entity unit, int mount, out Entity child)
    {
        child = default;
        if (mount <= 0 || !repo.IsComponentTypeRegistered<WeaponMountInfo>() || !repo.IsComponentTypeRegistered<PartMetadata>()
            || !repo.IsComponentTypeRegistered<WeaponState>()) return false;
        foreach (var e in repo.Query().With<WeaponMountInfo>().With<PartMetadata>().With<WeaponState>().Build())
        {
            if (repo.GetComponentRO<PartMetadata>(e).ParentEntity != unit) continue;
            if (repo.GetComponentRO<WeaponMountInfo>(e).MountIndex != mount) continue;
            child = e;
            return true;
        }
        return false;
    }

    // ── Weather ──────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One authored scalar of the weather (global or a region's). Humidity is a 0..1 ratio, the precipitation kind a 0..5 code, the distances and rates are not negative.</summary>
    public static void SetWeather(ref WeatherConditions c, ushort attributeId, double v)
    {
        float f = (float)v;
        switch (attributeId)
        {
            case AttributeIds.WeatherGroundTemperatureC:     c.GroundTemperatureC = f; break;
            case AttributeIds.WeatherLapseRateKPerKm:        c.LapseRateKPerKm = f; break;
            case AttributeIds.WeatherSeaLevelPressureHpa:    c.SeaLevelPressureHpa = Math.Max(0f, f); break;
            case AttributeIds.WeatherRelativeHumidity:       c.RelativeHumidity = Math.Clamp(f, 0f, 1f); break;
            case AttributeIds.WeatherVisibilityM:            c.VisibilityM = Math.Max(0f, f); break;
            case AttributeIds.WeatherFogTopM:                c.FogTopM = Math.Max(0f, f); break;
            case AttributeIds.WeatherFogVisibilityM:         c.FogVisibilityM = Math.Max(0f, f); break;
            case AttributeIds.WeatherPrecipitation:          c.Precipitation = (byte)Math.Clamp((int)Math.Round(v), 0, (int)PrecipitationKind.Hail); break;
            case AttributeIds.WeatherPrecipitationMmPerHour: c.PrecipitationMmPerHour = Math.Max(0f, f); break;
            case AttributeIds.WeatherFeatherM:               c.FeatherM = Math.Max(0f, f); break;
            // ⭐ CE-18107 — the sea state. Height and period are >= 0; the direction wraps into 0..360 so a typed 400 or -20 is still a bearing.
            case AttributeIds.WeatherWaveHeightM:            c.WaveHeightM = Math.Max(0f, f); break;
            case AttributeIds.WeatherWavePeriodS:            c.WavePeriodS = Math.Max(0f, f); break;
            case AttributeIds.WeatherWaveFromDeg:            c.WaveFromDeg = ((f % 360f) + 360f) % 360f; break;
            default: throw new ArgumentOutOfRangeException(nameof(attributeId), attributeId, "not a weather attribute");
        }
    }

    // ── ⭐ CE-8015 — a stochastic unit's AggregateUnit ────────────────────────────────────────────────────────

    /// <summary>One authored field of a stochastic unit, clamped to its enum's range. ⚠ A LIVE resolution change is the Pin (SV-14).</summary>
    public static void SetAggregate(ref Fdp.Toolkit.Aggregate.AggregateUnit c, ushort attributeId, double v)
    {
        int i = (int)Math.Round(v);
        switch (attributeId)
        {
            case AttributeIds.AggregateResolution: c.Resolution = (Fdp.Toolkit.Aggregate.AggregateResolution)Math.Clamp(i, 0, (int)Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic); break;
            case AttributeIds.AggregatePin:        c.Pin = (Fdp.Toolkit.Aggregate.ResolutionPin)Math.Clamp(i, 0, (int)Fdp.Toolkit.Aggregate.ResolutionPin.PinStochastic); break;
            case AttributeIds.AggregateEchelon:    c.Echelon = (byte)Math.Clamp(i, 0, 2); break;
            case AttributeIds.AggregateFormation:  c.Formation = (Fdp.Toolkit.Aggregate.UnitFormation)Math.Clamp(i, 0, (int)Fdp.Toolkit.Aggregate.UnitFormation.Assault); break;
            case AttributeIds.AggregatePosture:    c.Posture = (Fdp.Toolkit.Aggregate.UnitPosture)Math.Clamp(i, 0, (int)Fdp.Toolkit.Aggregate.UnitPosture.Mounted); break;
            case AttributeIds.AggregatePrepared:   c.Prepared = (Fdp.Toolkit.Aggregate.PreparedLevel)Math.Clamp(i, 0, (int)Fdp.Toolkit.Aggregate.PreparedLevel.Fortified); break;
            // ⭐ CE-8022 ① — the shape: metres ≥ 0, a heading normalised to 0..360
            case AttributeIds.AggregateWidth:      c.Width = MathF.Max(0f, (float)v); break;
            case AttributeIds.AggregateDepth:      c.Depth = MathF.Max(0f, (float)v); break;
            case AttributeIds.AggregateHeading:    c.Heading = new Bearing((float)v).Normalized; break;
            default: throw new ArgumentOutOfRangeException(nameof(attributeId), attributeId, "not an aggregate attribute");
        }
    }

    // ── Character (Initial state S6) ─────────────────────────────────────────────────────────────────────

    /// <summary>Which <see cref="Fdp.Toolkit.Behavior.Components.CombatTemperament"/> field.</summary>
    public enum TemperamentField : byte { RiskAcceptance, Obedience, Nerve, Resolve }

    /// <summary>
    /// ⭐ S6 — the proficiency a person authored: 0..1 into <c>Authored</c> with its set bit (a slider that only moved the raw value would leave the unit unchanged —
    /// the reader honours the bit); a NEGATIVE value is the reset (the bit cleared ⇒ the unit's, else the type's value). The one logic, shared by the JSON setter,
    /// the binary handler and the Brain tab's local path.
    /// </summary>
    public static void SetProficiency(ref Fdp.Toolkit.Behavior.Components.CombatProficiency p, double value)
    {
        if (value < 0d) { p.Set &= unchecked((byte)~Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet); return; }
        p.Authored = (float)Math.Clamp(value, 0d, 1d);
        p.Set |= Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet;
    }

    /// <summary>⭐ S6 — one temperament field a person authored (0..1, sets its bit); a NEGATIVE value clears the bit ⇒ the type's value (with its spread) again.</summary>
    public static void SetTemperament(ref Fdp.Toolkit.Behavior.Components.CombatTemperament t, TemperamentField field, double value)
    {
        byte bit = field switch
        {
            TemperamentField.RiskAcceptance => Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet,
            TemperamentField.Obedience => Fdp.Toolkit.Behavior.Components.CombatTemperament.ObedienceSet,
            TemperamentField.Nerve => Fdp.Toolkit.Behavior.Components.CombatTemperament.NerveSet,
            _ => Fdp.Toolkit.Behavior.Components.CombatTemperament.ResolveSet,
        };
        if (value < 0d) { t.Set &= unchecked((byte)~bit); return; }
        float v = (float)Math.Clamp(value, 0d, 1d);
        switch (field)
        {
            case TemperamentField.RiskAcceptance: t.RiskAcceptance = v; break;
            case TemperamentField.Obedience: t.Obedience = v; break;
            case TemperamentField.Nerve: t.Nerve = v; break;
            default: t.Resolve = v; break;
        }
        t.Set |= bit;
    }

    // ── Damage (Initial state S5) ────────────────────────────────────────────────────────────────────────

    /// <summary>Is <paramref name="part"/> a part id a <see cref="Fdp.Toolkit.Physics.BodyParts.PartDamage"/> holds (0..<c>MaxParts</c>-1)?</summary>
    public static bool IsPartId(int part) => part >= 0 && part < Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts;

    // ── a device's pairings (SD-S5e, DESIGN_Simulated_Devices §3.10b D-175 / D-183) ───────────────────────────────────────────────────────

    /// <summary>How many slots <paramref name="attribute"/> has: <see cref="AttributeIds.DeviceLink"/> 2 (Peer0 / Peer1), <see cref="AttributeIds.DeviceControls"/> 4.</summary>
    public static int DeviceSlots(ushort attribute) => attribute == AttributeIds.DeviceLink ? 2 : attribute == AttributeIds.DeviceControls ? 4 : 0;

    /// <summary>
    /// ⭐⭐ SD-S5e — the binary handlers' ONE body for <see cref="AttributeIds.DeviceLink"/> / <see cref="AttributeIds.DeviceControls"/>: slot <paramref name="slot"/>
    /// of the device's <c>DeviceLinks</c> / <c>ControlledEntities</c> becomes an AUTHORED link to the entity whose network id is <paramref name="networkId"/>
    /// (0 clears) — <c>EntityLink(its ref, RefSpec.ByExact(its EntityGuid))</c>, the form the entity picker writes and the scenario file holds, so a save
    /// names the GUID and a load resolves it (R-184). Refused (nothing applied): not a device, a slot out of range, an id that names nothing alive, a link to a
    /// non-device or to itself. The component is ADDED when the device has none yet (a device carries no pairing by type); the owner is proven by
    /// <c>DeviceInfo</c>. No world (the creation path) ⇒ nothing.
    /// </summary>
    public static void WriteDeviceRef(BinaryPatchContext ctx, ushort attribute, int slot, long networkId)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        // ⭐ CE-2518 — every refusal on a live world SAYS why (the router reports it Refused with this reason; it used to return silently and read as applied)
        if (slot < 0 || slot >= DeviceSlots(attribute)) { ctx.Refusal = $"slot {slot} out of range (0–{DeviceSlots(attribute) - 1})"; return; }
        var device = ctx.Entity;
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>() || !repo.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(device)) { ctx.Refusal = "not a device"; return; }
        var link = Fdp.Toolkit.Replication.EntityLink.None;
        if (networkId != 0)
        {
            var target = networkId is > 0 and <= int.MaxValue ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(repo, (int)networkId) : Entity.Null;
            if (target.IsNull || !repo.IsAlive(target)) { ctx.Refusal = $"network id {networkId} names nothing alive on this node"; return; }
            if (target == device) { ctx.Refusal = "a device cannot name itself"; return; }
            if (attribute == AttributeIds.DeviceLink && !repo.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(target)) { ctx.Refusal = "a device links only to another device"; return; }   // a link joins two devices
            var r = new Fdp.Toolkit.Replication.EntityRef((int)networkId);
            link = repo.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && repo.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(target)
                ? new Fdp.Toolkit.Replication.EntityLink(r, RefSpec.ByExact(repo.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(target).Value))
                : new Fdp.Toolkit.Replication.EntityLink(r);
        }
        if (attribute == AttributeIds.DeviceLink)
        {
            if (!Ensure<Fdp.Toolkit.Behavior.Devices.DeviceLinks>(ctx, repo, device)) { ctx.Refusal = "this node may not write the device's links"; return; }
            ref var c = ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Devices.DeviceLinks>();
            if (slot == 0) c.Peer0 = link; else c.Peer1 = link;
        }
        else
        {
            if (!Ensure<Fdp.Toolkit.Behavior.Devices.ControlledEntities>(ctx, repo, device)) { ctx.Refusal = "this node may not write the device's pairing"; return; }
            ref var c = ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Devices.ControlledEntities>();
            switch (slot) { case 0: c.Entity0 = link; break; case 1: c.Entity1 = link; break; case 2: c.Entity2 = link; break; default: c.Entity3 = link; break; }
        }
    }

    /// <summary>The device has <typeparamref name="T"/> and this node may write it: its own authority bit, else — the component absent (a device carries no
    /// pairing by type) or never stamped — this node OWNS the device (<c>AuthorityExtensions.HasAuthority</c>: its primary owner; no <c>NetworkAuthority</c> = a
    /// networkless world, ours), and then it is added / stamped owned here.</summary>
    private static bool Ensure<T>(BinaryPatchContext ctx, EntityRepository repo, Entity device) where T : unmanaged
    {
        if (!repo.IsComponentTypeRegistered<T>()) return false;
        bool has = repo.HasComponent<T>(device);
        if (has && ctx.PatchContext.CanWrite<T>()) return true;
        if (!Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, device)) return false;
        if (!has) repo.AddComponent(device, default(T));
        repo.SetAuthority<T>(device, true);
        return true;
    }

    /// <summary>
    /// ⭐ <c>CE-6624</c> (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.13 TE-4, TE-5) — couples this train car behind the car <paramref name="networkId"/>
    /// names: adds <see cref="Fdp.Toolkit.Terrain.TrackCoupling"/> (this node must hold the car's authority) with <c>Behind</c> = the two cars' distance NOW (where the author put
    /// them). Refused, with the reason: not a path car · the car in front not a path car · itself · a loop (the chain from the car in front reaches this car) · 0 (uncouple = remove).
    /// </summary>
    public static void WriteTrackCouple(BinaryPatchContext ctx, long networkId)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        var car = ctx.Entity;
        if (!IsPathCar(repo, car)) { ctx.Refusal = "only a train car couples"; return; }
        if (networkId == 0) { ctx.Refusal = "0 names no car (uncouple removes the coupling)"; return; }
        var front = networkId is > 0 and <= int.MaxValue ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(repo, (int)networkId) : Entity.Null;
        if (front.IsNull || !repo.IsAlive(front)) { ctx.Refusal = $"network id {networkId} names nothing alive on this node"; return; }
        if (front == car) { ctx.Refusal = "a car cannot couple behind itself"; return; }
        if (!IsPathCar(repo, front)) { ctx.Refusal = "it couples only behind another train car"; return; }
        if (CouplingReaches(repo, front, car)) { ctx.Refusal = "that would close a loop of cars"; return; }
        if (!repo.HasComponent<Fdp.Core.SimTransform>(car) || !repo.HasComponent<Fdp.Core.SimTransform>(front)) { ctx.Refusal = "a car without a position"; return; }
        var a = repo.GetComponentRO<Fdp.Core.SimTransform>(car).Position.AsVector3;
        var b = repo.GetComponentRO<Fdp.Core.SimTransform>(front).Position.AsVector3;
        if (!Ensure<Fdp.Toolkit.Terrain.TrackCoupling>(ctx, repo, car)) { ctx.Refusal = "this node may not write the car's coupling"; return; }
        ref var c = ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Terrain.TrackCoupling>();
        c.Leader = AuthoredLink(repo, front, (int)networkId);   // ⭐ CE-6625 (R-184) — an authored EntityLink, saved by the car in front's GUID (the device links' shape)
        c.Behind = System.Numerics.Vector2.Distance(new System.Numerics.Vector2(a.X, a.Y), new System.Numerics.Vector2(b.X, b.Y));
    }

    /// <summary>A car on a PATH track (a train car).</summary>
    public static bool IsPathCar(EntityRepository repo, Entity e)
        => repo.IsAlive(e) && repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Track>() && repo.HasComponent<Fdp.Toolkit.Terrain.Track>(e)
           && repo.GetComponentRO<Fdp.Toolkit.Terrain.Track>(e).Kind == Fdp.Toolkit.Terrain.TrackKind.Path;

    /// <summary>Does the coupling chain from <paramref name="from"/> (its car in front, that car's, … at most 8) reach <paramref name="target"/>?</summary>
    public static bool CouplingReaches(EntityRepository repo, Entity from, Entity target)
    {
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.TrackCoupling>()) return false;
        var e = from;
        for (int d = 0; d < 8 && repo.IsAlive(e) && repo.HasComponent<Fdp.Toolkit.Terrain.TrackCoupling>(e); d++)
        {
            e = Fdp.Toolkit.Terrain.TrackCoupling.LeaderOf(repo, repo.GetComponentRO<Fdp.Toolkit.Terrain.TrackCoupling>(e));
            if (e == target) return true;
        }
        return false;
    }

    /// <summary>⭐ CE-18040 (AQ93 §16) — one value of the traffic settings, clamped to what SUMO takes (the JSON and the binary route share it).</summary>
    public static void SetTraffic(ref Fdp.Toolkit.Traffic.TrafficDemand c, ushort attributeId, double v)
    {
        switch (attributeId)
        {
            case AttributeIds.TrafficCars: c.TargetCars = (int)Math.Round(Math.Clamp(v, 0.0, 20000.0)); break;
            case AttributeIds.TrafficPedestrians: c.TargetPedestrians = (int)Math.Round(Math.Clamp(v, 0.0, 20000.0)); break;
            case AttributeIds.TrafficSeed: c.Seed = (uint)Math.Round(Math.Clamp(v, 0.0, 4294967295.0)); break;
            case AttributeIds.TrafficStepSeconds: c.StepSeconds = (float)Math.Clamp(v, 0.1, 1); break;
            case AttributeIds.TrafficShotPanicRadius: c.ShotPanicRadius = (float)Math.Clamp(v, 0, 5000); break;
            case AttributeIds.TrafficBlastPanicRadius: c.BlastPanicRadius = (float)Math.Clamp(v, 0, 5000); break;
            case AttributeIds.TrafficMaxConverted: c.MaxConverted = (int)Math.Round(Math.Clamp(v, 0.0, 1000.0)); break;
            case AttributeIds.TrafficCarsPerStep: c.CarSpawnPerStep = (int)Math.Round(Math.Clamp(v, 0.0, 1000.0)); break;
        }
    }

    /// <summary>⭐ CE-6687 — writes a unit's proficiency, adding the component when it has none (this node must hold the unit's authority).</summary>
    public static void WriteProficiency(BinaryPatchContext ctx, double value)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        if (!Ensure<Fdp.Toolkit.Behavior.Components.CombatProficiency>(ctx, repo, ctx.Entity)) { ctx.Refusal = "this node may not write his skill"; return; }
        SetProficiency(ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>(), value);
    }

    /// <summary>⭐ CE-6687 — writes one temperament trait, adding the component when the unit has none.</summary>
    public static void WriteTemperament(BinaryPatchContext ctx, TemperamentField field, double value)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        if (!Ensure<Fdp.Toolkit.Behavior.Components.CombatTemperament>(ctx, repo, ctx.Entity)) { ctx.Refusal = "this node may not write his temperament"; return; }
        SetTemperament(ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>(), field, value);
    }

    /// <summary>⭐ CE-13022 (FS-5) — writes the World Environment's <see cref="Fdp.Toolkit.Motion.FibreOpticShare"/>: adds it when absent (this node must hold the entity's authority), clamps 0..1.</summary>
    public static void WriteFibreShare(BinaryPatchContext ctx, double share)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        if (!Ensure<Fdp.Toolkit.Motion.FibreOpticShare>(ctx, repo, ctx.Entity)) { ctx.Refusal = "this node may not write the world's fibre-optic share"; return; }
        ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Motion.FibreOpticShare>().Share = (float)Math.Clamp(share, 0.0, 1.0);
    }

    /// <summary>The longest respawn delay the form takes (an hour).</summary>
    public const double MaxRespawnDelaySeconds = 3600.0;

    /// <summary>⭐ CE-6677 — writes the World Environment's <see cref="Hrot.Common.GameplaySettings"/>: adds it when absent (this node must hold the entity's authority), clamps 0..an hour.</summary>
    public static void WriteRespawnDelay(BinaryPatchContext ctx, double seconds)
    {
        var repo = ctx.Repo;
        if (repo == null) return;
        if (!Ensure<Hrot.Common.GameplaySettings>(ctx, repo, ctx.Entity)) { ctx.Refusal = "this node may not write the world's gameplay settings"; return; }
        ctx.PatchContext.GetUnmanagedComponent<Hrot.Common.GameplaySettings>().RespawnDelaySeconds = (float)Math.Clamp(seconds, 0.0, MaxRespawnDelaySeconds);
    }

    /// <summary>The network id slot <paramref name="slot"/> of a device's pairing names (0 = none) — the reader's answer.</summary>
    public static long DeviceRefOf(in Fdp.Toolkit.Replication.EntityLink link) => link.Ref.IsNone ? 0 : link.Ref.NetworkId;

    /// <summary>
    /// ⭐ S5 — one part's damage level: <paramref name="value"/> clamped to 0..255 and rounded. The one logic of the JSON setter, the binary handler and the
    /// mobility switch. A part id out of range changes nothing. <c>true</c> when the level went DOWN (the caller then gives capabilities back).
    /// </summary>
    public static bool SetPartLevel(ref Fdp.Toolkit.Physics.BodyParts.PartDamage d, int part, double value)
    {
        if (!IsPartId(part)) return false;
        byte level = (byte)Math.Clamp(Math.Round(value), 0d, 255d);
        bool lowered = level < d.LevelOf((byte)part);
        d.Set((byte)part, level);
        return lowered;
    }

    /// <summary>Does <paramref name="body"/> have a zone whose wound effect is Mobility (running gear, engine)?</summary>
    public static bool HasMobilityZone(Fdp.Toolkit.Physics.BodyParts.ResolvedBody? body)
    {
        if (body == null) return false;
        foreach (var z in body.Zones) if (z.Effect == WoundEffect.Mobility) return true;
        return false;
    }

    /// <summary>⭐ S5 — the mobility kill as a switch over <see cref="SetPartLevel"/>: set raises every part of every Mobility zone to at least its wounded
    /// threshold, clear lowers them to 0. <c>true</c> when any level went down.</summary>
    public static bool SetMobilityKill(ref Fdp.Toolkit.Physics.BodyParts.PartDamage d, Fdp.Toolkit.Physics.BodyParts.ResolvedBody body, bool kill)
    {
        bool lowered = false;
        foreach (var z in body.Zones)
        {
            if (z.Effect != WoundEffect.Mobility) continue;
            for (int p = 0; p < Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts; p++)
            {
                if (!z.Has((byte)p)) continue;
                double target = kill ? Math.Max(d.LevelOf((byte)p), Math.Clamp(z.WoundedAt, 0, 255)) : 0d;
                lowered |= SetPartLevel(ref d, p, target);
            }
        }
        return lowered;
    }

    /// <summary>
    /// ⭐ S5 — the binary handlers' ONE body for <see cref="AttributeIds.DamagePart"/> / <see cref="AttributeIds.DamageMobilityKill"/>. Refuses (touches nothing, so
    /// the router reports it unapplied) a part out of range, a unit with no body, a mobility switch on a type with no Mobility zone, and a node that does not own
    /// the component. A unit with no <c>PartDamage</c> gets one (the body's plan, as <c>HealthApplicationSystem</c> adds it) on the node that applies its Health.
    /// After the write the unit's capabilities follow at once: a LOWERED damage first gives back what only the damage took
    /// (<see cref="Fdp.Toolkit.Combat.CombatLife.RestoreHitCapabilities"/>), then the hit rule strips what the damage now takes — also in a paused world.
    /// </summary>
    public static void WriteDamage(BinaryPatchContext ctx, ushort attribute, int part, double value)
    {
        var repo = ctx.Repo;
        bool mobility = attribute == AttributeIds.DamageMobilityKill;
        if (!mobility && !IsPartId(part)) return;
        if (repo == null)   // creation path: the request carries the level; the body is judged where the unit lives
        {
            if (mobility || !ctx.PatchContext.CanWrite<Fdp.Toolkit.Physics.BodyParts.PartDamage>()) return;
            SetPartLevel(ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>(), part, value);
            return;
        }
        var entity = ctx.Entity;
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.BodyParts.PartDamage>()) return;
        var body = Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(repo, entity);
        if (body == null || (mobility && !HasMobilityZone(body))) return;
        if (repo.HasComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>(entity))
        {
            if (!ctx.PatchContext.CanWrite<Fdp.Toolkit.Physics.BodyParts.PartDamage>()) return;
        }
        else
        {
            if (!Fdp.Toolkit.Combat.HealthOwnership.AppliesHere(repo, entity)) return;   // PartDamage is owned with Health (Brain group)
            repo.AddComponent(entity, new Fdp.Toolkit.Physics.BodyParts.PartDamage { Plan = body.Plan });
            repo.SetAuthority<Fdp.Toolkit.Physics.BodyParts.PartDamage>(entity, true);
        }
        bool lowered;
        {
            ref var d = ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>();
            if (d.Plan == Fdp.Toolkit.Physics.BodyParts.BodyPlan.None) d.Plan = body.Plan;   // added empty by the edit framework
            lowered = mobility ? SetMobilityKill(ref d, body, value >= 0.5d) : SetPartLevel(ref d, part, value);
        }
        if (repo.IsComponentTypeRegistered<Health>() && repo.HasComponent<Health>(entity))
        {
            var health = repo.GetComponentRO<Health>(entity);
            if (lowered) Fdp.Toolkit.Combat.CombatLife.RestoreHitCapabilities(repo, entity, in health);
            Fdp.Toolkit.Combat.CombatLife.ApplyHitCapabilities(repo, entity, in health);
        }
    }

    // ── Weapon posture (Initial state S2) ────────────────────────────────────────────────────────────────

    /// <summary>A token of enum <typeparamref name="T"/>: a whole number or its name; <c>false</c> for anything the enum does not define.</summary>
    public static bool TryEnum<T>(in AttributeValue v, out T value) where T : struct, Enum
    {
        if (v.Kind == AttributeValueKind.CsString && !double.TryParse(v.StringValue, out _))
            return Enum.TryParse(v.StringValue, ignoreCase: true, out value) && Enum.IsDefined(value);
        double d = AsDouble(v);
        value = (T)Enum.ToObject(typeof(T), (byte)Math.Clamp((int)d, 0, 255));
        return d == Math.Floor(d) && d >= 0 && Enum.IsDefined(value);
    }

    /// <summary>The same token read from JSON.</summary>
    public static bool TryEnum<T>(ref Utf8JsonReader r, out T value) where T : struct, Enum
        => TryEnum(r.TokenType == JsonTokenType.Number ? AttributeValue.FromDouble(r.GetDouble()) : AttributeValue.FromString(r.GetString()), out value);


    // ── Stance ───────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>A stance token: a number (0 Standing · 1 Crouched · 2 Prone) or its name. <c>false</c> for anything that is not a <see cref="StanceId"/>.</summary>
    public static bool TryStance(in AttributeValue v, out StanceId stance)
    {
        if (v.Kind == AttributeValueKind.CsString && !double.TryParse(v.StringValue, out _))
            return Enum.TryParse(v.StringValue, ignoreCase: true, out stance) && Enum.IsDefined(stance);
        double d = AsDouble(v);
        stance = (StanceId)(byte)Math.Clamp((int)d, 0, 255);
        return d == Math.Floor(d) && Enum.IsDefined(stance);
    }

    /// <summary>The same token read from JSON.</summary>
    public static bool TryStance(ref Utf8JsonReader r, out StanceId stance)
        => TryStance(r.TokenType == JsonTokenType.Number ? AttributeValue.FromDouble(r.GetDouble()) : AttributeValue.FromString(r.GetString()), out stance);

    /// <summary>Does <paramref name="entity"/>'s TYPE declare <paramref name="stance"/>? From the TKB's animation definition (<c>SupportedStances</c>). A world
    /// with no TKB (or a type with no animation definition) cannot say ⇒ <c>true</c> for any defined stance.</summary>
    public static bool Declares(EntityRepository repo, Entity entity, StanceId stance)
    {
        if (!Combat.CombatTkb.TryGetTemplate(repo, entity, out var template)) return true;
        var anim = template.GetDescriptor<CharacterAnimationDefDto>();
        return anim == null || anim.SupportedStances.Contains(stance);
    }

    /// <summary>Is time advancing in <paramref name="repo"/>? Exactly the scheduler's test for a <c>[TickMode(WhenTimeAdvances)]</c> system (a frame delta &gt; 0, <c>SystemScheduler.ExecuteSystem</c>).
    /// A world with no <see cref="GlobalTime"/> is not advancing.</summary>
    public static bool TimeAdvances(EntityRepository repo)
        => repo.HasSingleton<GlobalTime>() && repo.GetSingleton<GlobalTime>().DeltaTime > 0f;

    /// <summary>
    /// Sets the stance of <paramref name="entity"/>. ⭐ Q7 of the Details forms design: in a world whose time is NOT advancing (paused / Edit mode, where
    /// <c>StanceTransitionSystem</c> does not run) the intent AND the status change at once, so the body shows it and nothing plays; while time advances it is an
    /// ordinary <see cref="StanceRequest"/> with the intent's blend. The status is only written where this node owns it (the body's node).
    /// </summary>
    public static void ApplyStance(EntityRepository repo, Entity entity, StanceId stance)
    {
        if (!TimeAdvances(repo))
        {
            ref var intent = ref repo.GetComponentRW<StanceIntent>(entity);
            if (intent.TargetStance != stance) { intent.TargetStance = stance; intent.Version++; }
            intent.BlendTime = 0f;
            if (repo.IsComponentTypeRegistered<StanceStatus>() && repo.HasComponent<StanceStatus>(entity) && repo.HasAuthority<StanceStatus>(entity))
                SeedStatus(repo, entity);
            return;
        }
        float blend = repo.GetComponentRO<StanceIntent>(entity).BlendTime;
        StanceRequest.Set(repo, entity, stance, blend > 0f ? blend : 0f);   // ⭐ CE-11014 — unset: the body applies the pair's default (StanceTiming)
    }

    /// <summary>The body starts IN the intent's stance: status = intent, acknowledged, no transition (used at load and by the paused set).</summary>
    public static void SeedStatus(EntityRepository repo, Entity entity)
    {
        if (!repo.IsComponentTypeRegistered<StanceIntent>() || !repo.IsComponentTypeRegistered<StanceStatus>()
            || !repo.HasComponent<StanceIntent>(entity) || !repo.HasComponent<StanceStatus>(entity)) return;
        var intent = repo.GetComponentRO<StanceIntent>(entity);
        ref var status = ref repo.GetComponentRW<StanceStatus>(entity);
        status.CurrentStance = intent.TargetStance;
        status.AckVersion = intent.Version;
        status.Phase = StanceTransitionPhase.Idle;
        status.TransitionProgress = 0f;
        status.ProneBlocked = 0;   // ⭐ CE-3568 — a seeded stance is the man's own; no refusal stands
    }
}
