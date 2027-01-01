using System;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Weather;
using Hrot.Common;
using Hrot.MuscleCharacter.Animation.Components;

namespace Fdp.Toolkit.Replication.Attributes;

/// <summary>
/// ⭐ B-4 / Details forms D2 (<c>docs/UX/DESIGN_Details_Forms.md</c> §4.1) — the binary arm of the form attributes: <c>Health.Current</c>, <c>Playable.Side</c> /
/// <c>SlotName</c>, <c>SpawnArea.Side</c> / <c>FacingDeg</c>, <c>Ammo.&lt;mount&gt;</c>, <c>Stance</c> and the weather scalars. The twin of the JSON setters in
/// <see cref="AttributeCompilerFactory.Build"/>; the value logic is <see cref="FormAttributes"/>'s, shared. Every handler is gated on the component (UXI-30): only its owner applies.
/// </summary>
public sealed class FormAttributeInstaller : IBinaryAttributeInstaller<EntityAttributeChange>
{
    public void Install(BinaryInterpreterBuilder<EntityAttributeChange> builder)
    {
        builder.RegisterHandler<Health>(AttributeIds.HealthCurrent, (ctx, r) =>
            FormAttributes.SetHealth(ref ctx.PatchContext.GetUnmanagedComponent<Health>(), FormAttributes.AsDouble(r.Value)));

        builder.RegisterHandler<Fdp.Toolkit.Motion.DroneBattery>(AttributeIds.EnergyLeft, (ctx, r) =>   // ⭐ CE-18051
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Motion.DroneBattery>().Remaining01 = (float)Math.Clamp(FormAttributes.AsDouble(r.Value), 0.0, 1.0));
        builder.RegisterHandler<Fdp.Toolkit.Motion.CargoRig>(AttributeIds.CargoDeRigSeconds, (ctx, r) =>   // ⭐ CE-18061
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Motion.CargoRig>().DeRigSeconds = (float)Math.Clamp(FormAttributes.AsDouble(r.Value), 0.0, 3600.0));
        builder.RegisterHandler<Fdp.Toolkit.Motion.AirCombatState>(AttributeIds.AirCombatSkill, (ctx, r) =>   // ⭐ CE-18067
        {
            if (FormAttributes.TryEnum<Fdp.Toolkit.Motion.PilotSkill>(r.Value, out var skill)) ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Motion.AirCombatState>().Skill = skill;
        });
        builder.RegisterHandler<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(AttributeIds.PresetSeatVehicle, (ctx, r) =>   // ⭐ CE-13419
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>().HostNetworkId = (int)FormAttributes.AsDouble(r.Value));
        builder.RegisterHandler<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(AttributeIds.PresetSeatIndex, (ctx, r) =>
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>().Seat = (byte)Math.Clamp(FormAttributes.AsDouble(r.Value), 0, 255));
        builder.RegisterHandler<Fdp.Core.EntityAppearance>(AttributeIds.AppearanceColour, (ctx, r) =>   // ⭐ CE-13442 — a converted car keeps its paint
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Core.EntityAppearance>().ColorRgba = unchecked((uint)(long)FormAttributes.AsDouble(r.Value)));
        builder.RegisterHandler<Playable>(AttributeIds.PlayableSide, (ctx, r) =>
            ctx.PatchContext.GetUnmanagedComponent<Playable>().Side = FormAttributes.Force(r.Value));
        builder.RegisterHandler<Playable>(AttributeIds.PlayableSlotName, (ctx, r) =>
            ctx.PatchContext.GetUnmanagedComponent<Playable>().SlotName = new FixedString32(r.Value.StringValue ?? string.Empty));

        builder.RegisterHandler<SpawnArea>(AttributeIds.SpawnAreaSide, (ctx, r) =>
            ctx.PatchContext.GetUnmanagedComponent<SpawnArea>().Side = FormAttributes.Force(r.Value));
        builder.RegisterHandler<SpawnArea>(AttributeIds.SpawnAreaFacingDeg, (ctx, r) =>
            ctx.PatchContext.GetUnmanagedComponent<SpawnArea>().FacingDeg = (float)FormAttributes.AsDouble(r.Value));
        builder.RegisterHandler<SpawnArea>(AttributeIds.SpawnAreaMode, (ctx, r) =>   // ⭐ CE-6662 — an area or a one-man spawn point
            ctx.PatchContext.GetUnmanagedComponent<SpawnArea>().Mode = (int)FormAttributes.AsDouble(r.Value) == 1 ? SpawnAreaMode.Point : SpawnAreaMode.Area);
        // ⭐ CE-6657 — the lane a spawn point belongs to; the site is a network id (0 clears)
        builder.RegisterHandler<SpawnArea>(AttributeIds.SpawnAreaSite, (ctx, r) =>
        {
            long id = (long)FormAttributes.AsDouble(r.Value);
            var link = FormAttributes.LinkOf(id);
            var repo = ctx.Repo;
            if (repo != null && !link.IsNone)
            {
                var site = Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(repo, (int)id);
                if (site.IsNull) { ctx.Refusal = $"network id {id} names nothing alive on this node"; return; }
                link = FormAttributes.AuthoredLink(repo, site, (int)id);   // saved by GUID, resolved on load
                FormAttributes.EnsureRefKey(repo, site);                    // an episode names its place by RefKey
            }
            ctx.PatchContext.GetUnmanagedComponent<SpawnArea>().Site = link;
        });

        builder.RegisterHandler<WeaponState>(AttributeIds.Ammo, HandleAmmo);
        builder.RegisterHandler<StanceIntent>(AttributeIds.Stance, HandleStance);

        // ⭐ Initial state S2 — the weapon's start state, through WeaponPostureOf / HeldItems (the one writers). The component is the state, so a paused world shows it at once.
        builder.RegisterHandler<WeaponPosture>(AttributeIds.WeaponPosture, (ctx, r) =>
        {
            if (!FormAttributes.TryEnum<WeaponPostureKind>(r.Value, out var kind)) return;
            ref var p = ref ctx.PatchContext.GetUnmanagedComponent<WeaponPosture>();
            if (ctx.Repo == null) { p.Kind = kind; return; }   // creation path: the request carries it
            Fdp.Toolkit.Combat.WeaponPostureOf.Author(ctx.Repo, ctx.Entity, kind);
        });
        builder.RegisterHandler<WeaponPosture>(AttributeIds.WeaponAimPoint, (ctx, r) =>
            Fdp.Toolkit.Combat.WeaponPostureOf.AuthorAimPoint(ref ctx.PatchContext.GetUnmanagedComponent<WeaponPosture>(), r.SubIndex1, (float)FormAttributes.AsDouble(r.Value)));
        builder.RegisterHandler<WeaponPosture>(AttributeIds.WeaponAimTarget, (ctx, r) =>
        {
            var repo = ctx.Repo;
            if (repo == null) return;   // a target is a live unit: no world, nothing to aim at
            long id = (long)FormAttributes.AsDouble(r.Value);
            var target = id is > 0 and <= int.MaxValue ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(repo, (int)id) : Entity.Null;   // ⭐ the ONE resolver (BP-508)
            if (id != 0 && target.IsNull) return;   // ⛔ an unknown unit is refused (nothing applied)
            ctx.PatchContext.GetUnmanagedComponent<WeaponPosture>();
            Fdp.Toolkit.Combat.WeaponPostureOf.AuthorAimTarget(repo, ctx.Entity, target);
        });
        builder.RegisterHandler<WeaponPosture>(AttributeIds.WeaponHeldItem, (ctx, r) =>
        {
            if (!FormAttributes.TryEnum<HeldItemKind>(r.Value, out var item)) return;
            var repo = ctx.Repo;
            if (repo == null) { ctx.PatchContext.GetUnmanagedComponent<WeaponPosture>().HeldItem = item; return; }
            if (!Fdp.Toolkit.Combat.HeldItems.Has(repo, ctx.Entity, item)) return;   // ⛔ a thing he does not have
            ctx.PatchContext.GetUnmanagedComponent<WeaponPosture>();
            Fdp.Toolkit.Combat.HeldItems.Set(repo, ctx.Entity, item);
        });

        // ⭐ CE-6639 — the light discipline (as the station's U, but authored: applied at once, paused or not). A vehicle the light rule has not judged yet gets
        //   the component here, on its lights' owner (the rule computes the mask on its next step)
        builder.RegisterHandler(AttributeIds.LightsDiscipline, (ctx, r) =>
        {
            if (!FormAttributes.TryEnum<Fdp.Toolkit.Behavior.Components.LightDiscipline>(r.Value, out var discipline)) return;
            var repo = ctx.Repo;
            if (repo != null)
            {
                if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.VehicleLights>()) return;
                if (!repo.HasComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>(ctx.Entity) && Fdp.Toolkit.Behavior.Systems.LightRuleSystem.OwnsLights(repo, ctx.Entity))
                {
                    repo.AddComponent(ctx.Entity, new Fdp.Toolkit.Behavior.Components.VehicleLights { Discipline = discipline });
                    repo.SetAuthority<Fdp.Toolkit.Behavior.Components.VehicleLights>(ctx.Entity, true);
                }
            }
            if (!ctx.PatchContext.CanWrite<Fdp.Toolkit.Behavior.Components.VehicleLights>()) return;
            ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>().Discipline = discipline;
        });

        // ⭐ Initial state S5 — the damage per part; ONE body, FormAttributes.WriteDamage (no RegisterHandler<T>: it also ADDS the component, owner proven by Health)
        builder.RegisterHandler(AttributeIds.DamagePart, (ctx, r) => FormAttributes.WriteDamage(ctx, r.AttributeId, r.SubIndex1, FormAttributes.AsDouble(r.Value)));
        builder.RegisterHandler(AttributeIds.DamageMobilityKill, (ctx, r) => FormAttributes.WriteDamage(ctx, r.AttributeId, 0, FormAttributes.AsDouble(r.Value)));

        // ⭐ Initial state S6 — the AI character settings; a negative value resets (FormAttributes.SetProficiency / SetTemperament)
        // ⭐ CE-6687 — a unit with none yet gets one on its owner (Ensure), so the Unit form's Character rows work from placement
        builder.RegisterHandler(AttributeIds.Proficiency, (ctx, r) => FormAttributes.WriteProficiency(ctx, FormAttributes.AsDouble(r.Value)));
        void Temperament(ushort id, FormAttributes.TemperamentField field)
            => builder.RegisterHandler(id, (ctx, r) => FormAttributes.WriteTemperament(ctx, field, FormAttributes.AsDouble(r.Value)));
        Temperament(AttributeIds.TemperamentRiskAcceptance, FormAttributes.TemperamentField.RiskAcceptance);
        Temperament(AttributeIds.TemperamentObedience, FormAttributes.TemperamentField.Obedience);
        Temperament(AttributeIds.TemperamentNerve, FormAttributes.TemperamentField.Nerve);
        Temperament(AttributeIds.TemperamentResolve, FormAttributes.TemperamentField.Resolve);

        // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-175 / D-183) — a device's pairings; ONE body, FormAttributes.WriteDeviceRef (it also ADDS the component, owner proven by DeviceInfo)
        builder.RegisterHandler(AttributeIds.DeviceLink, (ctx, r) => FormAttributes.WriteDeviceRef(ctx, r.AttributeId, r.SubIndex1, (long)FormAttributes.AsDouble(r.Value)));
        builder.RegisterHandler(AttributeIds.DeviceControls, (ctx, r) => FormAttributes.WriteDeviceRef(ctx, r.AttributeId, r.SubIndex1, (long)FormAttributes.AsDouble(r.Value)));

        foreach (ushort id in AggregateIds)   // ⭐ CE-8015 — a stochastic unit's AggregateUnit
        {
            ushort attribute = id;
            builder.RegisterHandler<Fdp.Toolkit.Aggregate.AggregateUnit>(attribute, (ctx, r) =>
                FormAttributes.SetAggregate(ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Aggregate.AggregateUnit>(), attribute, FormAttributes.AsDouble(r.Value)));
        }

        foreach (ushort id in TrafficIds)   // ⭐ CE-18040 — the traffic settings: only an entity that HAS them (they are created whole, never by one value)
        {
            ushort attribute = id;
            builder.RegisterHandler<Fdp.Toolkit.Traffic.TrafficDemand>(attribute, (ctx, r) =>
                FormAttributes.SetTraffic(ref ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Traffic.TrafficDemand>(), attribute, FormAttributes.AsDouble(r.Value)));
        }

        // ⭐ CE-13022 (FS-5) — the fibre share: the handler ADDS the component on the World Environment when absent (Ensure), then writes Share clamped 0..1
        builder.RegisterHandler(AttributeIds.WorldFibreOpticShare, (ctx, r) => FormAttributes.WriteFibreShare(ctx, FormAttributes.AsDouble(r.Value)));
        // ⭐ CE-6677 — the respawn delay: the handler ADDS GameplaySettings on the World Environment when absent (Ensure)
        builder.RegisterHandler(AttributeIds.WorldRespawnDelaySeconds, (ctx, r) => FormAttributes.WriteRespawnDelay(ctx, FormAttributes.AsDouble(r.Value)));
        // ⭐ CE-6624 (moving rooms §7.13 TE-4) — couple a train car behind the car in front: the handler ADDS TrackCoupling (Ensure), Behind measured here
        builder.RegisterHandler(AttributeIds.TrackCoupleTo, (ctx, r) => FormAttributes.WriteTrackCouple(ctx, (long)FormAttributes.AsDouble(r.Value)));
        // ⭐ CE-6641 (Building Interiors §3j 5f) — the author sets a door's state: the door's OWNER writes it (the gate is DoorState's), paused or not; an undefined value is refused
        builder.RegisterHandler<Fdp.Toolkit.Terrain.DoorState>(AttributeIds.DoorState, (ctx, r) =>
        {
            if (FormAttributes.TryEnum<Fdp.Toolkit.Terrain.TerrainDoorState>(r.Value, out var state))
                ctx.PatchContext.GetUnmanagedComponent<Fdp.Toolkit.Terrain.DoorState>().State = state;
        });

        foreach (ushort id in WeatherIds)
        {
            ushort attribute = id;
            builder.RegisterHandler<WeatherConditions>(attribute, (ctx, r) =>
                FormAttributes.SetWeather(ref ctx.PatchContext.GetUnmanagedComponent<WeatherConditions>(), attribute, FormAttributes.AsDouble(r.Value)));
        }
    }

    /// <summary>⭐ CE-18040 — the traffic settings' attribute ids (TrafficDemand).</summary>
    public static readonly ushort[] TrafficIds =
    {
        AttributeIds.TrafficCars, AttributeIds.TrafficPedestrians, AttributeIds.TrafficSeed, AttributeIds.TrafficStepSeconds, AttributeIds.TrafficShotPanicRadius, AttributeIds.TrafficBlastPanicRadius, AttributeIds.TrafficMaxConverted, AttributeIds.TrafficCarsPerStep,
    };

    /// <summary>⭐ CE-8015 — the stochastic unit's attribute ids (AggregateUnit).</summary>
    public static readonly ushort[] AggregateIds =
    {
        AttributeIds.AggregateResolution, AttributeIds.AggregatePin, AttributeIds.AggregateEchelon,
        AttributeIds.AggregateFormation, AttributeIds.AggregatePosture, AttributeIds.AggregatePrepared,
        AttributeIds.AggregateWidth, AttributeIds.AggregateDepth, AttributeIds.AggregateHeading,   // ⭐ CE-8022 ①
    };

    /// <summary>The weather scalars' attribute ids.</summary>
    public static readonly ushort[] WeatherIds =
    {
        AttributeIds.WeatherGroundTemperatureC, AttributeIds.WeatherLapseRateKPerKm, AttributeIds.WeatherSeaLevelPressureHpa, AttributeIds.WeatherRelativeHumidity,
        AttributeIds.WeatherVisibilityM, AttributeIds.WeatherFogTopM, AttributeIds.WeatherFogVisibilityM, AttributeIds.WeatherPrecipitation,
        AttributeIds.WeatherPrecipitationMmPerHour, AttributeIds.WeatherFeatherM,
        AttributeIds.WeatherWaveHeightM, AttributeIds.WeatherWavePeriodS, AttributeIds.WeatherWaveFromDeg,   // ⭐ CE-18107 — the sea state
    };

    /// <summary>
    /// <c>Ammo.&lt;mount&gt;</c>. ⭐ Mount 0 is the unit's own <see cref="WeaponState"/>; mounts 1–3 are CHILD entities (<c>WeaponMountInfo.MountIndex</c>) — the handler reaches them through
    /// <see cref="BinaryPatchContext.Repo"/> (live apply). The gate (<c>RegisterHandler&lt;WeaponState&gt;</c>) is the unit's authority over its weapons; a mount child must be this node's too.
    /// The unit's own <see cref="WeaponState"/> is touched so the owner reports the edit as applied. No such mount (or no <c>Repo</c>, the creation path) ⇒ nothing applied.
    /// </summary>
    private static void HandleAmmo(BinaryPatchContext ctx, EntityAttributeChange r)
    {
        int mount = r.SubIndex1;
        double value = FormAttributes.AsDouble(r.Value);
        if (mount <= 0)
        {
            FormAttributes.SetAmmo(ref ctx.PatchContext.GetUnmanagedComponent<WeaponState>(), value);
            return;
        }
        var repo = ctx.Repo;
        if (repo == null || !FormAttributes.TryFindMount(repo, ctx.Entity, mount, out var child) || !repo.HasAuthority<WeaponState>(child)) return;
        ctx.PatchContext.GetUnmanagedComponent<WeaponState>();   // marks the edit applied (the unit's descriptor, if any, is dirtied — harmless)
        FormAttributes.SetAmmo(ref repo.GetComponentRW<WeaponState>(child), value);
    }

    /// <summary><c>Stance</c> — see <see cref="FormAttributes.ApplyStance"/>. A stance the entity's TYPE does not declare is REFUSED (nothing applied).</summary>
    private static void HandleStance(BinaryPatchContext ctx, EntityAttributeChange r)
    {
        if (!FormAttributes.TryStance(r.Value, out var stance)) return;
        var repo = ctx.Repo;
        if (repo == null)
        {
            // creation path: no world yet — the request carries the intent; the spawn seeds the status from it (NetworkSpawningSystem)
            ref var born = ref ctx.PatchContext.GetUnmanagedComponent<StanceIntent>();
            born.TargetStance = stance;
            return;
        }
        if (!FormAttributes.Declares(repo, ctx.Entity, stance)) return;
        ctx.PatchContext.GetUnmanagedComponent<StanceIntent>();   // applied + the intent's descriptor dirty
        FormAttributes.ApplyStance(repo, ctx.Entity, stance);
    }
}
