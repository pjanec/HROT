using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-3723</c> ui half (docs/designs/motion-models/DESIGN_Link_Traversal.md §5d; NOTE_Backend_To_Ui_Placed_Ladders ②) — a PLACED ladder (TKB 8827) in the 3-D map: two rails and <see cref="Rungs"/> rungs standing against the wall,
/// as tall as the ladder's FOUND top plus the <see cref="Overshoot"/> a ladder reaches over an edge. The top is <c>LadderLinks.TryPlaced</c>'s — THE one rule the navmesh link is built by, never a second one here; a ladder that finds NO top
/// (a wall too tall, nothing over it — no link) is drawn its full reach tall in a warning colour, so the author sees why nobody climbs it.
/// <para>The kit's frame: x = the way the climber faces (toward the wall; the entity stands ON the wall line), y left, z up from the foot. The ladder stands <see cref="FromWall"/> m out from the wall line (a wall's face).</para>
/// <para>⭐ Hot path: <see cref="FitOf"/> recomputes only when the entity's pose, its reach or the terrain moved (a cached value per entity) — 0 B steady.</para>
/// </summary>
public static class LadderKits
{
    /// <summary>The ladder's footprint (m) and the rungs drawn (the TKB 8827 box: 0.5 × 0.6; the height is the fit's).</summary>
    public const float Length = 0.5f, Width = 0.6f;
    public const int Rungs = 24;
    /// <summary>How far the rails stand out from the wall line (m) and how far they reach over the found top (m).</summary>
    public const float FromWall = 0.2f, Overshoot = 0.9f;
    /// <summary>The rail's box: 6 × 5 cm; the rung's: 4 cm thick across 50 cm.</summary>
    private const float RailX = 0.06f, RailY = 0.05f, RungY = 0.50f, RungX = 0.05f;

    private static KitPart[] Build()
    {
        var p = new KitPart[2 + Rungs];
        float cx = -FromWall / Length;
        foreach (var (i, s) in new[] { (0, 1f), (1, -1f) })
            p[i] = ShapeKits.Box(cx, s * 0.25f / Width, 0.5f, RailX / Length, RailY / Width, 1f, ColourRole.Body);
        for (int k = 0; k < Rungs; k++)
            p[2 + k] = ShapeKits.Box(cx, 0f, (k + 0.5f) / Rungs, RungX / Length, RungY / Width, 0.012f, ColourRole.Wood);
        return p;
    }

    /// <summary>⭐ the kit: see the type's remarks.</summary>
    public static readonly ShapeKit PlacedLadder = new(Build(), default);

    /// <summary>What a placed ladder reaches: whether a top was found, and the height to draw (found rise + overshoot, else the reach).</summary>
    public readonly record struct Fit(bool Found, float Height);

    private sealed class Cached
    {
        public Vector3 Position; public float Yaw, Reach; public TerrainWorld? Terrain; public Fit Fit; public TerrainPlacedLadder Placed = null!;
    }

    private static readonly ConditionalWeakTable<EntityRepository, Dictionary<Entity, Cached>> s_cache = new();

    /// <summary>The ladder entity <paramref name="e"/>'s fit against the world's terrain (its reach = <see cref="ObstacleShape.Height"/>, else the TKB's <paramref name="defaultReach"/>); no terrain ⇒ not found, its reach.</summary>
    public static Fit FitOf(EntityRepository world, Entity e, Vector3 position, Quaternion rotation, float defaultReach)
    {
        float reach = defaultReach;
        if (world.IsComponentTypeRegistered<ObstacleShape>() && world.HasComponent<ObstacleShape>(e) && world.GetComponentRO<ObstacleShape>(e).Height > 0f)
            reach = world.GetComponentRO<ObstacleShape>(e).Height;
        var terrain = world.HasSingletonManaged<TerrainWorld>() ? world.GetSingletonManaged<TerrainWorld>() : null;
        float yaw = TerrainObstacles.Yaw(rotation);
        var map = s_cache.GetOrCreateValue(world);
        if (map.TryGetValue(e, out var c) && c.Position == position && c.Yaw == yaw && c.Reach == reach && ReferenceEquals(c.Terrain, terrain)) return c.Fit;
        c ??= new Cached();   // cold: a new entity, or its pose / the terrain changed
        var placed = new TerrainPlacedLadder(position, yaw, reach, e);
        Fit fit = terrain != null && LadderLinks.TryPlaced(terrain, placed, out var foot, out var top)
            ? new Fit(true, top.Z - foot.Z + Overshoot)
            : new Fit(false, reach);
        c.Position = position; c.Yaw = yaw; c.Reach = reach; c.Terrain = terrain; c.Fit = fit; c.Placed = placed;
        map[e] = c;
        return fit;
    }

    /// <summary>The warning colour a ladder that finds no top is drawn in.</summary>
    public static readonly Raylib_cs.Color NoTopColour = new(206, 74, 58, 255);
}
