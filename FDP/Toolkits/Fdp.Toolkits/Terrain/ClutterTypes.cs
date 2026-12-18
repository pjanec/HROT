using System;
using System.Collections.Generic;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ T-2 (CE-4429, docs/DESIGN_Terrain_Authoring.md §18g G-3) — the CLUTTER table (§7): the small solid things a block or a scatter places as terrain (a <c>prism</c> of a material), with their box size. ⭐ The first four ARE the
    /// obstacle TKB types (<c>NedTkbCatalog.RegisterObstacles</c> reads its sizes from here — one table, never two): a clutter item and the live obstacle of the same name are the same box of the same material; the live
    /// one stays the entity path (it can be moved, shot, destroyed — baked clutter cannot, G-15). Sizes are starter values, to tune.
    /// </summary>
    public static class ClutterTypes
    {
        /// <summary>A clutter type: its display name, the box (length along the heading, width, height, metres) and the terrain material.</summary>
        public readonly record struct Type(string Name, float Length, float Width, float Height, string Material)
        {
            /// <summary>The id a recipe or a feature names it by: the name, lower-case, spaces as dashes (<c>"sandbag-wall"</c>).</summary>
            public string Id => Name.ToLowerInvariant().Replace(' ', '-');
        }

        public static readonly Type Car = new("Car", 4.5f, 1.8f, 1.5f, "car-body");
        public static readonly Type SandbagWall = new("Sandbag wall", 3.0f, 0.6f, 1.0f, "sandbags");
        public static readonly Type ConcreteBlock = new("Concrete block", 2.0f, 1.0f, 1.0f, "concrete");
        public static readonly Type Crate = new("Crate", 1.2f, 1.0f, 1.0f, "fence-wood");
        /// <summary>⭐ CE-3473 (user, 2026-11-18) — an EMPTY steel drum (was "steel-plate": a solid 0.6 m steel box to fire and ramming alike). Its fill decides
        /// both its protection and how hard it is to ram — one material, read by both: <see cref="BarrelWater"/>, <see cref="BarrelSand"/>.</summary>
        public static readonly Type Barrel = new("Barrel", 0.6f, 0.6f, 0.9f, "drum-empty");
        /// <summary>⭐ CE-3473 — a water-filled drum: stops rifle and MG rounds, holds a ramming car. An obstacle TYPE only (not in <see cref="All"/>, the generated clutter).</summary>
        public static readonly Type BarrelWater = new("Barrel, water-filled", 0.6f, 0.6f, 0.9f, "drum-water");
        /// <summary>⭐ CE-3473 — a sand-filled drum: stronger still. An obstacle TYPE only.</summary>
        public static readonly Type BarrelSand = new("Barrel, sand-filled", 0.6f, 0.6f, 0.9f, "drum-sand");
        public static readonly Type JerseyBarrier = new("Jersey barrier", 3.0f, 0.6f, 0.8f, "concrete");
        /// <summary>⭐ T-3 (CE-4430) — a checkpoint's guard booth (a small wooden box).</summary>
        public static readonly Type GuardBooth = new("Guard booth", 2.4f, 2.4f, 2.6f, "fence-wood");

        /// <summary>⭐⭐ <c>CE-13046</c> (TF-12, VS-3; 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14.3) — a FALLEN TRUNK a tree line already has (debris, a windbreak's
        /// casualty): a 10 m log 0.6 m thick, the lone tree's own trunk material — the size a felled 10 m lone tree lies as (<see cref="FallenTrunks"/>). Cover for a man lying or
        /// crouching behind it, an obstacle a walker goes round. A clutter item ⇒ a prism part ⇒ the gateway and the 3-D map with no new path.</summary>
        public static readonly Type Log = new("Log", TerrainWorldParser.TreeTrunkHeight, 2f * TerrainWorldParser.TreeTrunkRadius, 2f * TerrainWorldParser.TreeTrunkRadius, TerrainWorldParser.TreeTrunkMaterial);
        public static IReadOnlyList<Type> All { get; } = new[] { Car, SandbagWall, ConcreteBlock, Crate, Barrel, JerseyBarrier, GuardBooth, Log };

        /// <summary>The type called <paramref name="idOrName"/> (a display name or its dashed id, any case).</summary>
        public static bool TryGet(string? idOrName, out Type type)
        {
            if (!string.IsNullOrWhiteSpace(idOrName))
            {
                string id = idOrName.Trim().ToLowerInvariant().Replace(' ', '-');
                foreach (var t in All) if (t.Id == id) { type = t; return true; }
            }
            type = default;
            return false;
        }

        public static Type Get(string? idOrName, string where)
            => TryGet(idOrName, out var t) ? t : throw new ArgumentException($"[Terrain] {where}: unknown clutter type '{idOrName}' (known: {string.Join(", ", System.Linq.Enumerable.Select(All, x => x.Id))}).");
    }
}
