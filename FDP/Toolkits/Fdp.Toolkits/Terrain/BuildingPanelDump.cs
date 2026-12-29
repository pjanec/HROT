using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-11052</c> — a terrain's wall panels and their openings as JSON, IN THE ORDER HROT's own damage code indexes them: per WALL GROUP
    /// (<see cref="WallGroups"/>: a building, then each free-wall line) keyed by <see cref="BuildingDamages.KeyOf"/> — <c>"&lt;terrain&gt;/&lt;label&gt;"</c>, the key
    /// <see cref="BuildingDamage"/> uses on the wire — its panels in <see cref="BuildingPanelIndex"/> rank order (the wire's <c>BuildingDamage.Panel</c> /
    /// <c>WindowDamage.Panel</c>, within the group), and on each panel its <see cref="TerrainOpening"/>s in list order (the wire's <c>Opening</c>).
    /// <para>⛔ Nothing here re-derives the split: the panels are those the <see cref="TerrainWorld"/> the loader built holds, the rank is <see cref="BuildingPanelIndex.ToGlobal"/>
    /// (the one the save, the load and the wire use). The tool <c>hrot-ig-export panels</c> only reads a terrain folder through <see cref="TerrainFolderWorld"/> and calls this.
    /// 📄 docs/designs/IG/DRAFT_Unreal_Image_Generator.md "Building panels for Unreal".</para>
    /// <para>Culture-invariant, deterministic (no timestamps, no hash ordering): the same world writes the same bytes.</para>
    /// </summary>
    public static class BuildingPanelDump
    {
        /// <summary>The file's schema version (bump when a field's meaning changes).</summary>
        public const int Format = 1;

        /// <summary>The dump of <paramref name="world"/> as UTF-8 JSON (indented), keyed with the world's own name.</summary>
        public static byte[] ToJson(TerrainWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            using var ms = new MemoryStream();
            Write(world, ms);
            return ms.ToArray();
        }

        /// <summary>Writes the dump of <paramref name="world"/> to <paramref name="stream"/>: <see cref="BuildingRecords.All"/> — ⭐ CE-3708, the one walker.</summary>
        public static void Write(TerrainWorld world, Stream stream)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            Write(world.Name ?? "", BuildingRecords.All(world), stream);
        }

        /// <summary>
        /// ⭐ <c>CE-3708</c> — writes <paramref name="records"/> in this file's format (a terrain's every group, or a scenario's own buildings, <see cref="ScenarioTerrain.BuildingsOf"/>): per record its key, kind, group;
        /// for a building its template, base, storeys and (CE-3708) <c>walkables</c>; per panel its rank, ends, base, top, thickness, storey, (CE-3708) <c>material</c> and openings.
        /// </summary>
        public static void Write(string terrain, IReadOnlyList<BuildingRecord> records, Stream stream)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            using var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true });
            w.WriteStartObject();
            w.WriteNumber("format", Format);
            w.WriteString("terrain", terrain);
            w.WriteStartArray("buildings");
            foreach (var r in records)
            {
                w.WriteStartObject();
                w.WriteString("key", r.Key);
                w.WriteString("kind", r.Kind);
                w.WriteNumber("group", r.Group);   // the index BuildingDamage.Building carries (TerrainWorld.Buildings, then the lines)
                if (r.Kind == "building")
                {
                    w.WriteString("template", r.Template);
                    w.WriteNumber("baseZ", r.BaseZ);
                    w.WriteNumber("storeys", r.Storeys);
                }
                w.WriteStartArray("panels");
                foreach (var p in r.Panels)
                {
                    w.WriteStartObject();
                    w.WriteNumber("panel", p.Rank);   // BuildingDamage.Panel / WindowDamage.Panel on the wire
                    w.WriteStartArray("a"); w.WriteNumberValue(p.A.X); w.WriteNumberValue(p.A.Y); w.WriteEndArray();
                    w.WriteStartArray("b"); w.WriteNumberValue(p.B.X); w.WriteNumberValue(p.B.Y); w.WriteEndArray();
                    w.WriteNumber("base", p.Base);
                    w.WriteNumber("top", p.Top);
                    w.WriteNumber("thickness", p.Thickness);
                    w.WriteNumber("storey", p.Storey);
                    w.WriteString("material", p.Material);   // ⭐ CE-3708 — log-earth / timber / brick per wall
                    w.WriteStartArray("openings");
                    foreach (var op in p.Openings)
                    {
                        w.WriteStartObject();
                        w.WriteNumber("opening", op.Index);   // WindowDamage.Opening on the wire
                        w.WriteString("kind", op.Kind);
                        w.WriteNumber("at", op.At);
                        w.WriteNumber("width", op.Width);
                        w.WriteNumber("sill", op.Sill);
                        w.WriteNumber("head", op.Head);
                        w.WriteBoolean("glazed", op.Glazed);
                        if (op.DoorKind != null) w.WriteString("doorKind", op.DoorKind);   // ⭐ CE-13291 (D-11) — Single / Double / Garage, every door
                        if (op.DoorKey != null)
                        {
                            w.WriteString("doorKey", op.DoorKey);
                            w.WriteString("doorId", op.DoorId);
                        }
                        w.WriteEndObject();
                    }
                    w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                if (r.Kind == "building")
                {
                    w.WriteStartArray("walkables");   // ⭐ CE-3708 — every floor slab, stair / ramp, landing and ring roof the building owns (world space)
                    foreach (var wk in r.Walkables)
                    {
                        w.WriteStartObject();
                        w.WriteString("kind", wk.Kind);
                        w.WriteStartArray("vertices");
                        foreach (var v in wk.Vertices) { w.WriteStartArray(); w.WriteNumberValue(v.X); w.WriteNumberValue(v.Y); w.WriteNumberValue(v.Z); w.WriteEndArray(); }
                        w.WriteEndArray();
                        w.WriteStartArray("triangles");
                        foreach (int t in wk.Triangles) w.WriteNumberValue(t);
                        w.WriteEndArray();
                        w.WriteEndObject();
                    }
                    w.WriteEndArray();
                    if (r.Ladders is { Count: > 0 } ladders)
                    {
                        w.WriteStartArray("ladders");   // ⭐ CE-3725 — every ladder the building owns: on the wall line at `at` (z its foot's floor) up to `topZ`, the climber facing `facing`
                        foreach (var l in ladders)
                        {
                            w.WriteStartObject();
                            w.WriteStartArray("at"); w.WriteNumberValue(l.At.X); w.WriteNumberValue(l.At.Y); w.WriteNumberValue(l.At.Z); w.WriteEndArray();
                            w.WriteNumber("topZ", l.TopZ);
                            w.WriteStartArray("facing"); w.WriteNumberValue(l.Facing.X); w.WriteNumberValue(l.Facing.Y); w.WriteEndArray();
                            w.WriteEndObject();
                        }
                        w.WriteEndArray();
                    }
                }
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
            w.Flush();
        }

        /// <summary>A number as the file writes it (invariant, shortest round-trip) — for a rail comparing a dump's value with a world's.</summary>
        public static string Num(float v) => v.ToString("R", CultureInfo.InvariantCulture);
    }
}
