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

    // ── ⭐ CE-6706 (found walking tutorial T115) — the ATTITUDE and SPEED a plane starts with: a dive, an inversion (what ground-collision avoidance and upset
    //    recovery are trained on). Only the heading could be authored; the scenarios that show it wrote rotation and velocity by hand. ─────────

    /// <summary>A fixed-wing flyer.</summary>
    public static bool IsPlane(EntityRepository w, Entity e)
        => w.HasComponent<SimTransform>(e) && Locomotions.Of(w, e) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing;

    /// <summary>The speed given to a standing plane that is put into a dive or rolled over (m/s): it must have some to fly.</summary>
    public const float DefaultStartSpeed = 220f;

    public static double StartSpeed(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<SimVelocity>() && w.HasComponent<SimVelocity>(e) ? w.GetComponentRO<SimVelocity>(e).Linear.Length() : 0.0;

    /// <summary>Degrees nose-DOWN (negative climbs).</summary>
    public static double DiveDeg(EntityRepository w, Entity e)
    {
        var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, w.GetComponentRO<SimTransform>(e).Rotation);
        return Math.Round(Math.Asin(Math.Clamp(-f.Z, -1f, 1f)) * 180.0 / Math.PI, 1);
    }

    public static double Inverted(EntityRepository w, Entity e)
        => System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitZ, w.GetComponentRO<SimTransform>(e).Rotation).Z < 0f ? 1 : 0;

    public static string? SetDive(EntityRepository w, Entity e, double deg, string? _) => SetStart(w, e, deg, Inverted(w, e) > 0.5, StartSpeed(w, e), "Set the dive");
    public static string? SetInverted(EntityRepository w, Entity e, double on, string? _) => SetStart(w, e, DiveDeg(w, e), on > 0.5, StartSpeed(w, e), "Set inverted");
    public static string? SetStartSpeed(EntityRepository w, Entity e, double mps, string? _) => SetStart(w, e, DiveDeg(w, e), Inverted(w, e) > 0.5, mps, "Set the speed", keepStill: mps <= 0);

    /// <summary>One undo step: rotation from the heading it has, the dive and the roll; velocity along the nose.</summary>
    private static string? SetStart(EntityRepository w, Entity e, double diveDeg, bool inverted, double speed, string label, bool keepStill = false)
    {
        if (!w.IsComponentTypeRegistered<SimVelocity>()) return "this world has no velocities";
        var nose = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, w.GetComponentRO<SimTransform>(e).Rotation);
        float yaw = MathF.Atan2(nose.Y, nose.X);
        float dive = (float)(Math.Clamp(diveDeg, -89.0, 89.0) * Math.PI / 180.0);
        var rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yaw)
                       * System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY, dive)
                       * System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitX, inverted ? MathF.PI : 0f);
        float v = keepStill ? 0f : speed > 0 ? (float)speed : DefaultStartSpeed;
        if (!keepStill && speed <= 0 && diveDeg == 0 && !inverted) v = 0f;   // level and standing: leave it to the flight model
        var linear = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, rotation) * v;
        EditSteps.Run(w, e, label, (sim, x) =>
        {
            var t = sim.GetComponentRO<SimTransform>(x);
            t.Rotation = rotation;
            sim.SetComponent(x, t);
            if (sim.HasComponent<SimVelocity>(x))
            {
                var vel = sim.GetComponentRO<SimVelocity>(x);
                vel.Linear = linear;
                sim.SetComponent(x, vel);
            }
            else sim.AddComponent(x, new SimVelocity { Linear = linear });
        });
        return null;
    }

    private static double GroundAt(EntityRepository w, double x, double y)
        => w.HasSingletonManaged<TerrainWorld>() && w.GetSingletonManaged<TerrainWorld>() is { } ground ? ground.GroundHeightAt((float)x, (float)y) : 0.0;
}
