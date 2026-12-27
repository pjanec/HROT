using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-5506</c> (📄 docs/designs/IG/DESIGN_IG_Export_Tool.md §6 D-6) — the LOADED world's SURFACES for an external image generator: one GeoJSON
    /// FeatureCollection, a polygon per <see cref="TerrainSurface"/> in the terrain's frame (metres, x east, y north), in the world's own order (a later surface is
    /// drawn over an earlier one). ⭐ The world is the one a node loads, so a runway arrives as HROT's own expansion (<c>FeatureExpander.Runway</c>): its strip and pads
    /// are <c>paved</c> surfaces — nothing is re-derived here or in the client. Culture-invariant; the same world gives the same bytes.
    /// </summary>
    public static class SurfaceExport
    {
        /// <summary>The file. Properties per feature: <c>kind</c> (open · forest · water · scrub · paved · sand), <c>label</c> (the feature's part key, when it has one),
        /// for water <c>water</c> (river · lake · pond · sea) and <c>level</c> (m); for a runway's strip and pads <c>runway</c> (its part key) and <c>runwayWidth</c> (m).</summary>
        public static void Write(Stream s, TerrainWorld world, string commit)
        {
            using var w = new Utf8JsonWriter(s, new JsonWriterOptions { Indented = false });
            w.WriteStartObject();
            w.WriteString("type", "FeatureCollection");
            w.WriteString("format", "hrot-surfaces/1");
            w.WriteString("terrain", world.Name ?? "");
            w.WriteString("commit", commit);
            w.WriteString("units", "metres, x east, y north; the compiled terrain's frame; later features are drawn over earlier ones");
            w.WriteStartArray("features");
            foreach (var surface in world.Surfaces)
            {
                if (surface.Polygon.Length < 3) continue;
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("properties");
                w.WriteString("kind", surface.Type.ToString().ToLowerInvariant());
                if (surface.Label is { } label) w.WriteString("label", label);
                if (surface.Type == TerrainSurfaceType.Water)
                {
                    if (surface.WaterKind is { } kind) w.WriteString("water", kind);
                    float level = TerrainWater.LevelOf(world, surface);
                    if (float.IsFinite(level)) w.WriteNumber("level", Math.Round(level, 3));
                }
                else if (surface.Type == TerrainSurfaceType.Paved && RunwayOf(world, surface) is { } runway)
                {
                    w.WriteString("runway", runway.Label);
                    w.WriteNumber("runwayWidth", Math.Round(runway.Width, 3));
                }
                w.WriteEndObject();
                w.WriteStartObject("geometry");
                w.WriteString("type", "Polygon");
                w.WriteStartArray("coordinates");
                w.WriteStartArray();
                for (int i = 0; i <= surface.Polygon.Length; i++)   // GeoJSON: the ring is closed
                {
                    var p = surface.Polygon[i % surface.Polygon.Length];
                    w.WriteStartArray(); w.WriteNumberValue(Math.Round(p.X, 3)); w.WriteNumberValue(Math.Round(p.Y, 3)); w.WriteEndArray();
                }
                w.WriteEndArray();
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }

        /// <summary>The runway whose feature made this paved part: the two labels share the part before the last <c>/</c>.</summary>
        private static TerrainRunway? RunwayOf(TerrainWorld world, TerrainSurface surface)
        {
            if (surface.Label is not { } label) return null;
            for (int i = 0; i < world.Runways.Count; i++)
                if (Key(world.Runways[i].Label).SequenceEqual(Key(label))) return world.Runways[i];
            return null;
        }

        private static ReadOnlySpan<char> Key(string label) => label.LastIndexOf('/') is var cut and >= 0 ? label.AsSpan(0, cut) : label;
    }
}
