using System;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;

namespace Hrot.Presentation.Map;

/// <summary>
/// THE <see cref="IEntityFilterFactory"/> of every map host (⭐ <c>CE-1060</c>: moved from <c>Hrot.Player</c> so the
/// <c>CanvasMapPickAdapter</c> defaults to it — CGF and SimHost had passed none, so their entity picks ignored presets; and the
/// order form's entity LIST narrows by the same rule, 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.12 O4).
///
/// <para>
/// Translates human-readable layer preset strings (e.g. <c>"road_graphs"</c>,
/// <c>"units_ground"</c>) into a single combined <c>uint</c> bitmask by
/// consulting the static <see cref="MapLayerRegistry"/>.  The bitmask
/// computation happens exactly once inside <see cref="CreateFilter"/>; the
/// returned <see cref="LayerMaskFilter.IsMatch"/> executes as an O(1) lookup
/// against <see cref="MapDisplayComponent.LayerMask"/>.
/// </para>
///
/// <para>
/// <b>DIP / clean boundaries:</b> Only <c>Hrot.Presentation</c> knows about
/// <c>MapLayerRegistry</c> and <c>MapDisplayComponent</c>.
/// <c>FDP.Toolkit.Vis2D</c> only sees the <see cref="IEntityFilter"/> abstraction.
/// </para>
/// </summary>
public sealed class HrotEntityFilterFactory : IEntityFilterFactory
{
    /// <summary>⭐ <c>CE-6700</c> — the preset of a field that names something to BOARD.</summary>
    public const string VehiclesPreset = "vehicles";

    private readonly EntityRepository _world;

    /// <param name="world">
    /// Live ECS entity repository used by <see cref="LayerMaskFilter"/> to read
    /// <see cref="MapDisplayComponent"/> from each candidate entity.
    /// </param>
    public HrotEntityFilterFactory(EntityRepository world)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Unknown preset names are silently ignored so that forward-compatible
    /// command payloads do not break older IG instances.
    /// An empty <paramref name="filterPresets"/> array results in a mask of
    /// <c>0xFFFFFFFF</c> (match all layers).
    /// </remarks>
    public IEntityFilter CreateFilter(string[] filterPresets)
    {
        if (Hrot.Presentation.Orders.AttackableTargets.Asked(filterPresets))   // ⭐ CE-6592 — a click for an attack target takes no earthwork or drawn area
            return new TargetFilter(_world);

        if (filterPresets != null && Array.IndexOf(filterPresets, VehiclesPreset) >= 0)   // ⭐ CE-6700 — a "board this" field takes no squad, man or graphic
            return new VehicleFilter(_world);

        if (filterPresets == null || filterPresets.Length == 0)
        {
            // No restriction: any entity with a MapDisplayComponent passes.
            return new LayerMaskFilter(_world, 0xFFFFFFFFu);
        }

        uint combinedMask = 0u;
        foreach (var preset in filterPresets)
        {
            // O(1) scan of the small static registry list.
            foreach (var layerDef in MapLayerRegistry.All)
            {
                if (string.Equals(layerDef.Name, preset, StringComparison.OrdinalIgnoreCase))
                {
                    combinedMask |= layerDef.BitMask;
                    break;
                }
            }
        }

        // If no preset matched, fall back to match-all so the picker is still usable.
        if (combinedMask == 0u)
            combinedMask = 0xFFFFFFFFu;

        return new LayerMaskFilter(_world, combinedMask);
    }
}

/// <summary>
/// High-performance entity filter that checks <see cref="MapDisplayComponent.LayerMask"/>
/// against a precompiled bitmask.
///
/// <para>All per-frame calls to <see cref="IsMatch"/> are O(1) and allocation-free:
/// a single ECS component pointer dereference followed by a bitwise <c>&amp;</c>
/// operation.</para>
/// </summary>
public sealed class LayerMaskFilter : IEntityFilter
{
    private readonly EntityRepository _world;
    private readonly uint             _allowedMask;

    internal LayerMaskFilter(EntityRepository world, uint allowedMask)
    {
        _world       = world;
        _allowedMask = allowedMask;
    }

    /// <inheritdoc/>
    public bool IsMatch(Entity entity)
    {
        if (!_world.HasComponent<MapDisplayComponent>(entity))
            return false;

        ref readonly var display = ref _world.GetComponentRO<MapDisplayComponent>(entity);
        return (display.LayerMask & _allowedMask) != 0;
    }
}

/// <summary>⭐ <c>CE-6592</c> — the map pick of an attack target (<see cref="Hrot.Presentation.Orders.AttackableTargets"/>; the side rule is the list's — a click names exactly what was clicked).</summary>
internal sealed class TargetFilter : IEntityFilter
{
    private readonly EntityRepository _world;
    internal TargetFilter(EntityRepository world) => _world = world;
    public bool IsMatch(Entity entity) => Hrot.Presentation.Orders.AttackableTargets.IsTarget(_world, entity);
}

/// <summary>⭐ <c>CE-6700</c> (found walking tutorial T107) — what can be boarded: it carries passengers and is not a person (the rule
/// <c>EmbarkOrders.CanOffer</c> uses). A squad drawn over the helicopter it rides in was picked as the "vehicle" to board.</summary>
internal sealed class VehicleFilter : IEntityFilter
{
    private readonly EntityRepository _world;
    internal VehicleFilter(EntityRepository world) => _world = world;
    public bool IsMatch(Entity entity)
        => _world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() && _world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(entity)
           && !(_world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>() && _world.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(entity));
}
