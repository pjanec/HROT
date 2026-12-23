using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Hrot.Map.Common.Components;

/// <summary>
/// ⭐ <c>CE-6591</c> (docs/DESIGN_Terrain_Editor_UX.md §5a TE-20) — THE one answer to "is this a placed POINT earthwork?": a <see cref="TerrainFeature"/> of kind
/// <see cref="TerrainFeature.Ground"/> whose shape is ONE vertex (a foxhole, a dugout, a side dugout, a bunker, a buried room, an underground post — every point pick
/// of Earthworks is born so, CE-6586; a ditch, a berm or a tunnel has two or more, a ground area three or more). Read by the 3-D pick, the map menu, the rotate
/// gizmo and the Details form — so nothing else keeps a list of point templates. Allocation-free.
/// </summary>
public static class PointEarthwork
{
    public static bool Is(ISimulationView view, Entity e)
    {
        if (view is EntityRepository r && (!r.IsAlive(e) || !r.IsComponentTypeRegistered<TerrainFeature>())) return false;
        if (!view.HasComponent<TerrainFeature>(e) || view.GetComponentRO<TerrainFeature>(e).Kind != TerrainFeature.Ground) return false;
        return view.HasManagedComponent<EditablePolyline>(e) && view.GetManagedComponentRO<EditablePolyline>(e) is { Points.Count: 1 };
    }
}
