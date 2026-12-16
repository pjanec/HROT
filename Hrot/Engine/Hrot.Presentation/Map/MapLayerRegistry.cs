using System.Collections.Generic;
using Hrot.Map.Common.Components;
using Hrot.Map.Common;
using Hrot.Map.Common.Config;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Presentation.Map;

/// <summary>
/// The default set of five standardised map layers, shared by every ECS-enabled host
/// that presents a map.
///
/// <para>Each entry is a <see cref="MapLayerDefinition"/> record that captures:
/// a human-readable JSON key, a bit-mask, and a membership predicate evaluated by
/// <see cref="MapLayerAssignmentSystem"/> once per entity per frame (CE-4044 — a full pass, change-only writes).</para>
///
/// <para>Consumers:</para>
/// <list type="bullet">
///   <item><see cref="MapLayerAssignmentSystem"/> — calculates per-entity <c>MapDisplayComponent.LayerMask</c>.</item>
///   <item><c>IgApplication.ParseAndApplyConfig</c> — translates ExCon JSON flags into <c>MapCanvas.ActiveLayerMask</c>.</item>
/// </list>
/// </summary>
public static class MapLayerRegistry
{
    // ── DIS domain constants ─────────────────────────────────────────────────
    // Matches IEEE 1278.1 enumeration table.

    /// <summary>DIS Domain: Land (ground vehicles, infantry).</summary>
    private const byte DomainLand = Fdp.Core.DisCodes.Domain.Land;

    /// <summary>DIS Domain: Air (fixed-wing, rotary, UAV).</summary>
    private const byte DomainAir = Fdp.Core.DisCodes.Domain.Air;

    /// <summary>DIS Kind: Platform (armored vehicles, aircraft).</summary>
    private const byte KindPlatform = Fdp.Core.DisCodes.Kind.Platform;

    /// <summary>DIS Kinds whose domain is not a unit's: a Munition (its domain is its TARGET) and an Expendable (its medium).</summary>
    private const byte KindMunition = Fdp.Core.DisCodes.Kind.Munition, KindExpendable = Fdp.Core.DisCodes.Kind.Expendable, KindCulturalFeature = Fdp.Core.DisCodes.Kind.CulturalFeature;

    /// <summary>⭐ <c>CE-3213</c> (backend, cross-lane) — a domain means "land / air" only for a unit: a platform, a life form, a composite
    /// unit (kind 11). A munition's domain is its target (1 anti-air, 2 anti-armour …) and an expendable's its medium, so neither belongs in
    /// a units layer.</summary>
    private static bool IsUnit(DISEntityType dis) => dis.Kind is not (KindMunition or KindExpendable or KindCulturalFeature);   // ⭐ R-1067 — a SISO cultural feature is LAND (domain 1): an obstacle / target is not a ground unit

    // ── Bit allocations ──────────────────────────────────────────────────────
    //
    // ⭐ UXI-23 S1: these five constants used to be DECLARED here and copied into
    //    Hrot.Map.Common.Config.MapLayerBits, whose doc read "These values must match
    //    Hrot.Player.Systems.MapLayerRegistry exactly so that the offline Editor and the live
    //    IG use the same bitmask encoding".
    // ⛔ A comment is not a mechanism: two copies that must agree, kept in step by hand,
    //    across two assemblies. The lift into Hrot.Presentation put both in scope of each
    //    other for the first time, so the duplicate is now COLLAPSED -- MapLayerBits is the
    //    single declaration and these are forwarders kept only so existing call sites
    //    (IgApplication, IgCapabilitiesPublisher, HrotEntityFilterFactory) still compile.

    /// <summary>Rendering bit for the <c>"units_ground"</c> layer.</summary>
    public const uint GroundUnitsBit      = MapLayerBits.GroundUnitsBit;

    /// <summary>Rendering bit for the <c>"units_air"</c> layer.</summary>
    public const uint AirUnitsBit         = MapLayerBits.AirUnitsBit;

    /// <summary>Rendering bit for the <c>"vehicles"</c> layer (motorised platforms).</summary>
    public const uint VehiclesBit         = MapLayerBits.VehiclesBit;

    /// <summary>Rendering bit for the <c>"tactical_graphics"</c> layer (area overlays).</summary>
    public const uint TacticalGraphicsBit = MapLayerBits.TacticalGraphicsBit;

    /// <summary>Rendering bit for the <c>"road_graphs"</c> layer (route entities).</summary>
    public const uint RoadGraphsBit       = MapLayerBits.RoadGraphsBit;

    /// <summary>
    /// Ordered list of all layer definitions.
    /// Registration order has no semantic significance; only
    /// <see cref="MapLayerDefinition.Name"/> and <see cref="MapLayerDefinition.BitMask"/>
    /// are externally visible.
    /// </summary>
    public static readonly IReadOnlyList<MapLayerDefinition> All =
        new List<MapLayerDefinition>
        {
            // 1. Ground units — any entity assigned to the DIS Land domain.
            //    Includes both wheeled/tracked platforms (Kind=1) and infantry (Kind=3).
            new("units_ground", GroundUnitsBit,
                (entity, dis, view) => dis.Value != 0 && IsUnit(dis) && dis.Domain == DomainLand),

            // 2. Air units — any entity in the DIS Air domain.
            new("units_air", AirUnitsBit,
                (entity, dis, view) => dis.Value != 0 && IsUnit(dis) && dis.Domain == DomainAir),

            // 3. Vehicles — DIS Platforms (Kind=1) on land or in the air.
            //    Excludes lifeforms (Kind=3) and munitions (Kind=2).
            new("vehicles", VehiclesBit,
                (entity, dis, view) =>
                    dis.Value != 0
                    && dis.Kind == KindPlatform
                    && (dis.Domain == DomainLand || dis.Domain == DomainAir)),

            // 4. Tactical graphics — component-based: any entity carrying MapOverlayStyle.
            new("tactical_graphics", TacticalGraphicsBit,
                (entity, dis, view) => view.HasComponent<MapOverlayStyle>(entity)),

            // 5. Road graphs — route entities identified by their TKB type.
            new("road_graphs", RoadGraphsBit,
                (entity, dis, view) =>
                    view.HasComponent<TkbIdentity>(entity)
                    && view.GetComponentRO<TkbIdentity>(entity).TkbType
                        == TkbEntityTypes.TacGraphic_Route),
        };
}
