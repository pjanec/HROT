using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13304</c> (DESIGN_Terrain_From_OSM §16, R-4453) — a point of interest of a terrain world (the importer's <c>poi</c> feature): <see cref="Kind"/> is a
    /// SumoSharp <c>PedPoiKind</c> name (plus <c>Helipad</c>), <see cref="Tag"/> the deciding OSM <c>key=value</c>, <see cref="Entrance"/> its entrance node when mapped.
    /// Load-time data; terrain-local metres.</summary>
    public sealed record TerrainPoi(string Kind, Vector2 At, string Tag, string? Name, Vector2? Entrance);
}
