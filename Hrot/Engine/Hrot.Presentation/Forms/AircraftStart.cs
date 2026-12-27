using System;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Terrain;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ CE-18066 / CE-18067 (tutorial T52; docs/UX/DESIGN_Initial_State.md §3) — how an AIRCRAFT starts: its height above the ground (its type's flight height at placement,
/// 300 m for a jet) and, for a fighter, its pilot's skill. Pure ops for the Unit form's rows.
/// </summary>
public static class AircraftStart
{
    /// <summary>Anything that flies: a plane, a helicopter, a drone — ⭐ CE-18082 and a bird (it is no aircraft; placed, it always sat on the ground).</summary>
    public static bool Flies(EntityRepository w, Entity e) => w.HasComponent<SimTransform>(e) && (Locomotions.IsAircraft(w, e) || Fdp.Toolkit.Animals.AnimalSpeciesOf.IsBird(w, e));

    /// <summary>Its height above the ground under it (m).</summary>
    public static double HeightAboveGround(EntityRepository w, Entity e)
    {
        var p = w.GetComponentRO<SimTransform>(e).Position;
        return Math.Max(0.0, p.Z - GroundAt(w, p.X, p.Y));
    }

    /// <summary>Puts it at <paramref name="metres"/> above the ground under it; where it stands and its heading are untouched.</summary>
    public static string? SetHeight(EntityRepository w, Entity e, double metres, string? _)
    {
        var p = w.GetComponentRO<SimTransform>(e).Position;
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(e, new[] { EntityAttributeChange.Double(AttributeIds.PositionZ, GroundAt(w, p.X, p.Y) + Math.Max(0.0, metres)) }, "Set the height"));
        return null;
    }

    /// <summary>The pilot's skill (no air-combat state yet = a rookie, the state's own default).</summary>
    public static double Skill(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<AirCombatState>() && w.HasComponent<AirCombatState>(e) ? (double)w.GetComponentRO<AirCombatState>(e).Skill : 0.0;

    /// <summary>Writes the skill; a fighter that has never fought gets its air-combat state first, in the same undo step.</summary>
    public static string? SetSkill(EntityRepository w, Entity e, double skill, string? _)
    {
        const string label = "Set the pilot's skill";
        if (!w.IsComponentTypeRegistered<AirCombatState>()) return "this world has no air combat";
        if (!w.HasComponent<AirCombatState>(e)) Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.AddComponent(e, typeof(AirCombatState), label));
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(e, new[] { EntityAttributeChange.Double(AttributeIds.AirCombatSkill, skill) }, label));
        return null;
    }

    private static double GroundAt(EntityRepository w, double x, double y)
        => w.HasSingletonManaged<TerrainWorld>() && w.GetSingletonManaged<TerrainWorld>() is { } ground ? ground.GroundHeightAt((float)x, (float)y) : 0.0;
}
