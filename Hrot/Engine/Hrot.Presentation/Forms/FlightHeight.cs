using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.World;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ <c>CE-15017</c> (docs/UX/DESIGN_Details_Forms.md; found walking tutorial T69) — the Unit form's <i>Height</i>: how high above the ground an AIRCRAFT starts. 📌 Before, a plane or a helicopter
/// began at its type's own height and nothing in the editor changed it, so no high jump could be set up. The write is the entity's <c>Position.Z</c> attribute — the map drag's own path, which leaves Z out.
/// ⛔ Hot path: read every frame, nothing allocated.
/// </summary>
public static class FlightHeight
{
    /// <summary>An aircraft that is itself in the world (one aboard another is where its carrier is).</summary>
    public static bool Has(EntityRepository w, Entity e)
        => w.IsAlive(e) && w.IsComponentTypeRegistered<SimTransform>() && w.HasComponent<SimTransform>(e) && Fdp.Toolkit.Motion.Locomotions.IsAircraft(w, e)
           && !(w.IsComponentTypeRegistered<IsEmbarkedTag>() && w.HasComponent<IsEmbarkedTag>(e));

    /// <summary>Metres its wheels (or skids) are above the ground under it: 0 = standing on them, parked.</summary>
    public static double Read(EntityRepository w, Entity e)
    {
        var p = w.GetComponentRO<SimTransform>(e).Position;
        return Math.Round(p.Z - GroundAt(w, p.X, p.Y) - Fdp.Toolkit.Motion.FlightGround.RestHeightOf(w, e), 1);
    }

    /// <summary>Puts it <paramref name="metres"/> above the ground, where it is. The refusal, or null when sent.</summary>
    public static string? Set(EntityRepository w, Entity e, double metres)
    {
        if (!Has(w, e)) return "only an aircraft has a height";
        if (metres < 0) return "a height above the ground, 0 or more";
        var p = w.GetComponentRO<SimTransform>(e).Position;
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(e, new EntityAttributeChange { AttributeId = AttributeIds.PositionZ, Value = AttributeValue.FromDouble(GroundAt(w, p.X, p.Y) + Fdp.Toolkit.Motion.FlightGround.RestHeightOf(w, e) + metres) }, "Set the height"));
        return null;
    }

    private static float GroundAt(EntityRepository w, float x, float y) => WorldQuery.Of(w)?.GroundHeightAt(x, y) ?? 0f;
}
