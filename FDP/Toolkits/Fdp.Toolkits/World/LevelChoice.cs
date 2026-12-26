using System;
using System.Numerics;

namespace Fdp.Toolkit.World;

/// <summary>
/// ⭐ CE-4961 (LC-34; docs/UX/DESIGN_Map_Interaction.md "D16 in 3-D") — WHICH LEVEL stands under a map tool's cursor: 0 = the ground, +n a floor above it, −n a
/// basement, chosen with PgUp / PgDn. ⭐ CE-6592 — moved out of the placement session so the location pick uses the SAME model (one implementation). PURE.
/// </summary>
public sealed class LevelChoice
{
    /// <summary>PageUp / PageDown as the map streams them (raylib key codes).</summary>
    public const int KeyPageUp = 266, KeyPageDown = 267;

    /// <summary>The level chosen under the cursor.</summary>
    public int Level { get; private set; }

    /// <summary>How many levels are stacked ABOVE the ground there, plus one (1 = no choice above).</summary>
    public int LevelCount { get; private set; } = 1;

    /// <summary>How many levels lie BELOW the ground under the cursor (basements).</summary>
    public int Below { get; private set; }

    /// <summary>The author chose the level with PgUp / PgDn: it wins over the level a 3-D click would hit. Cleared where there is no choice (open ground).</summary>
    public bool Chosen { get; private set; }

    /// <summary>The height (world Z) of the current level's surface under the cursor; NaN where nothing is stacked.</summary>
    public float LevelZ { get; private set; } = float.NaN;

    /// <summary>True when more than one level stands under the cursor (a choice exists).</summary>
    public bool HasChoice => LevelCount > 1 || Below > 0;

    private IWorldQuery? _world;      // the last Hover's world and cursor: a key re-reads the level's height at once, the mouse need not move
    private Vector3 _cursor;

    /// <summary>The cursor moved (2-D: Z = 0; 3-D: the picked point): re-reads the surfaces stacked under its (x, y). The chosen level is kept while it still
    /// exists; a 3-D cursor the author has not chosen for follows the level its own point lands on.</summary>
    public void Hover(IWorldQuery? world, Vector3 cursor)
    {
        _world = world; _cursor = cursor;
        if (world == null) { LevelCount = 1; Level = 0; Below = 0; Chosen = false; LevelZ = float.NaN; return; }
        var surfaces = world.SurfacesAt(cursor.X, cursor.Y, out int ground);
        int above = Math.Max(0, surfaces.Count - 1 - ground);
        Below = Math.Max(0, ground);
        LevelCount = above + 1;
        if (above == 0 && Below == 0) Chosen = false;                                   // open ground: nothing to choose
        if (!Chosen && cursor.Z != 0f && surfaces.Count > 0) Level = Levels.LevelOf(world, cursor);   // 3-D: the level the pick lands on
        if (Level > above) Level = above;
        if (Level < -Below) Level = -Below;
        LevelZ = surfaces.Count > 0 && ground + Level >= 0 && ground + Level < surfaces.Count ? surfaces[ground + Level] : float.NaN;
    }

    /// <summary>PgUp / PgDn: one level up / down. True when the key was one of them (the author's choice then wins over a 3-D click's level).</summary>
    public bool Key(int key)
    {
        if (key == KeyPageUp) { if (Level < LevelCount - 1) { Level++; Chosen = true; } Hover(_world, _cursor); return true; }
        if (key == KeyPageDown) { if (Level > -Below) { Level--; Chosen = true; } Hover(_world, _cursor); return true; }
        return false;
    }

    /// <summary>The one hint line — <i>"1st floor above ground (1 of 3)   PgUp / PgDn"</i>. Allocates: rebuild it only when the choice moves.</summary>
    public string Hint() => LevelWording.Hint(Level, LevelCount - 1) + "   PgUp / PgDn";
}
