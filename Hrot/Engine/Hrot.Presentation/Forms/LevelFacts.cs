using System;
using System.Collections.Generic;
using System.Globalization;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.World;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ CE-4961 (LC-34; Add Entity D6c, mockup docs/UX/floor-3d-visual.svg) — what the Unit form's <i>Level</i> row reads: shown ONLY for a man standing where <c>SurfacesAt</c> stacks more than one level (inside a building), its text the
/// current floor and its height (<i>"1st floor above ground  3.2 m"</i> — <see cref="LevelWording"/>, the one wording), its open list every floor TOP FIRST. A pick is <see cref="Hrot.UI.Common.AddEntity.FloorOps.MoveTo"/> — the same
/// command as PgUp / PgDn. 0 B on a steady frame: the text is rebuilt only when the man or his position (more than 5 cm) changed.
/// </summary>
public static class LevelFacts
{
    // the last unit read: UI thread only (a form is drawn there), like EntityFacts.PositionFixed's cache
    private static Entity _entity;
    private static float _x, _y, _z;
    private static EntityRepository? _world;
    private static bool _has;
    private static FixedString64 _text;

    private static void Refresh(EntityRepository world, Entity e)
    {
        if (!world.IsAlive(e)) { _has = false; _entity = Entity.Null; return; }
        var p = world.IsComponentTypeRegistered<SimTransform>() && world.HasComponent<SimTransform>(e) ? world.GetComponentRO<SimTransform>(e).Position : default;
        if (ReferenceEquals(_world, world) && _entity == e
            && MathF.Abs(p.X - _x) < 0.05f && MathF.Abs(p.Y - _y) < 0.05f && MathF.Abs(p.Z - _z) < 0.05f) return;
        _world = world; _entity = e; _x = p.X; _y = p.Y; _z = p.Z;
        _has = Hrot.UI.Common.AddEntity.FloorOps.TryLevelOf(world, e, out int level, out int above, out _);
        if (!_has) { _text = default; return; }
        var terrain = WorldQuery.Of(world)!;
        var surfaces = terrain.SurfacesAt(p.X, p.Y, out int ground);
        _text = new FixedString64(Label(level, above, surfaces[Math.Clamp(ground + level, 0, surfaces.Count - 1)] - surfaces[ground]));
    }

    private static string Label(int level, int above, float heightM)
        => LevelWording.Name(level, above) + "  " + heightM.ToString("0.0", CultureInfo.InvariantCulture) + " m";

    /// <summary>The row exists for this man only while he stands in a building.</summary>
    public static bool Has(EntityRepository world, Entity e) { Refresh(world, e); return _has; }

    /// <summary>The row's text: his floor and its height.</summary>
    public static FixedString64 Text(EntityRepository world, Entity e) { Refresh(world, e); return _text; }

    /// <summary>The open list: every level at his feet, top floor first, each worded like the preview. Read only while the combo is open.</summary>
    public static IReadOnlyList<ListChoiceItem> Items(EntityRepository world, Entity e)
    {
        var items = new List<ListChoiceItem>();
        if (!world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(e)) return items;
        var p = world.GetComponentRO<SimTransform>(e).Position;
        foreach (var row in LevelWording.Rows(WorldQuery.Of(world), p.X, p.Y)) items.Add(new ListChoiceItem(LevelWording.Name(row.Level, TopOf(world, p)) + "  " + row.HeightM.ToString("0.0", CultureInfo.InvariantCulture) + " m", row.Level));
        return items;
    }

    private static int TopOf(EntityRepository world, System.Numerics.Vector3 p)
    {
        var surfaces = WorldQuery.Of(world)!.SurfacesAt(p.X, p.Y, out int ground);
        return Math.Max(0, surfaces.Count - 1 - ground);
    }

    /// <summary>A pick: the same command as PgUp / PgDn.</summary>
    public static string? Apply(EntityRepository world, Entity e, int level) => Hrot.UI.Common.AddEntity.FloorOps.MoveTo(world, e, level);
}
