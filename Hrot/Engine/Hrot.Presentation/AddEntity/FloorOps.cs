using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.World;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ CE-4961 (LC-34; 📄 docs/DESIGN_Add_Entity_Picker.md D6c, docs/UX/DESIGN_Map_Interaction.md "D16 in 3-D") — a placed man's FLOOR: the ONE way a user moves a unit to a level of the building he stands in. PgUp / PgDn on the map's selection
/// (<see cref="Step"/>) and the Details <i>Level</i> row (<see cref="MoveTo"/>) are the SAME edit — <see cref="EditOp.MoveToSurfaceLevel"/>, owner-routed through <see cref="Edits.Submit"/>, so a non-owner asks the owner and the
/// owner answers; a multi-selection is ONE undo step (<see cref="EditSteps"/> nest: only the outermost bracket is the step). ⛔ The building's renderer is untouched (R-4392): the floor is the unit's Z, read from <see cref="IWorldQuery.SurfacesAt"/>.
/// </summary>
public static class FloorOps
{
    /// <summary>What <see cref="Step"/> did for one unit (the 2 s line at his marker says it).</summary>
    public readonly record struct StepResult(Entity Unit, int From, int To, string? Notice, bool Moved);

    /// <summary>The level (0 = ground, +n above, −n below) <paramref name="unit"/> stands on, and how many levels lie above and below the ground at his feet; false when he is outside any building (one level) or has no position.</summary>
    public static bool TryLevelOf(EntityRepository world, Entity unit, out int level, out int above, out int below)
    {
        level = above = below = 0;
        if (!world.IsAlive(unit) || !world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(unit)) return false;
        // only a BODY (a man, a vehicle: it has Health) has a floor — a terrain block, an area or a marker inside a building is not carried up a storey. ⚠ Health, not Locomotion: that one is NoScenario (an undo restore drops it).
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !world.HasComponent<Fdp.Toolkit.Combat.Components.Health>(unit)) return false;
        if (WorldQuery.Of(world) is not { } terrain) return false;
        var p = world.GetComponentRO<SimTransform>(unit).Position;
        var surfaces = terrain.SurfacesAt(p.X, p.Y, out int ground);
        if (surfaces.Count < 2) return false;
        level = Levels.LevelOf(terrain, p);
        above = Math.Max(0, surfaces.Count - 1 - ground);
        below = Math.Max(0, ground);
        return true;
    }

    /// <summary>⭐ The Level row's pick: move ONE unit to <paramref name="level"/> (one undo step). The refusal, or null when sent.</summary>
    public static string? MoveTo(EntityRepository world, Entity unit, int level)
    {
        string? refusal = null;
        EditSteps.Begin(world, "Move to level");
        try { refusal = Refusal(world, unit, Edits.Submit(world, EditOp.MoveToSurfaceLevel(unit, level, "Move to level"))); }
        finally { EditSteps.End(world); }
        return refusal;
    }

    /// <summary>
    /// ⭐ PgUp (<paramref name="delta"/> +1) / PgDn (−1) on the selection: each unit that stands in a building goes one floor up / down — a unit already on the top / bottom floor stays ("already on the top floor"), a unit outside any
    /// building is skipped (no result at all). ONE undo step for the whole selection. Returns one result per unit the key meant something for.
    /// </summary>
    public static List<StepResult> Step(EntityRepository world, IEnumerable<Entity> selection, int delta)
    {
        var results = new List<StepResult>();
        EditSteps.Begin(world, delta > 0 ? "Move up a floor" : "Move down a floor");
        try
        {
            foreach (var unit in selection)
            {
                if (!TryLevelOf(world, unit, out int level, out int above, out int below)) continue;
                int to = level + delta;
                if (to > above || to < -below)
                {
                    results.Add(new StepResult(unit, level, level, delta > 0 ? "already on the top floor" : "already on the bottom floor", false));
                    continue;
                }
                var ticket = Edits.Submit(world, EditOp.MoveToSurfaceLevel(unit, to, "Move to level"));
                string? refusal = Refusal(world, unit, ticket);
                results.Add(new StepResult(unit, level, to, refusal is null ? LevelWording.Hint(to, above) + " · Ctrl+Z undoes" : refusal, refusal is null));
            }
        }
        finally { EditSteps.End(world); }
        return results;
    }

    private static string? Refusal(EntityRepository world, Entity unit, EditTicket ticket)
        => ticket.Route == Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Refused && EditOutcomeLog.Of(world).TryGet(ticket.RequestId, out var o) ? o.Reason : null;
}
