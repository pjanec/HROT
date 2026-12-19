using System;
using System.Numerics;
using Fdp.Toolkit.World;

namespace CarKinem.Controllers
{
    /// <summary>
    /// ⭐⭐ <c>CE-13003</c> (MF-1a; 📄 docs/DESIGN_Terrain_Height.md §10 SL-2) — the GROUND's grade where a mover is: read from the height grid only
    /// (<see cref="IWorldQuery.GroundHeightAt"/>), so a stair, a ramp, a roof or a floor is never a grade. The ONE reading the person's speed and step limit
    /// use (and B-2's vehicle grade). Read-only and allocation-free: safe in the per-entity kinematics phase.
    /// </summary>
    public static class GroundGrade
    {
        /// <summary>Half the central difference's base (m): ±0.5 m spans one cell of a 1 m grid.</summary>
        public const float SampleMetres = 0.5f;

        /// <summary>The ground's rise per metre at <paramref name="at"/> along the unit direction <paramref name="dir"/> (negative = falling).</summary>
        public static float Along(IWorldQuery world, Vector2 at, Vector2 dir)
        {
            var a = at + dir * SampleMetres;
            var b = at - dir * SampleMetres;
            return (world.GroundHeightAt(a.X, a.Y) - world.GroundHeightAt(b.X, b.Y)) / (2f * SampleMetres);
        }

        /// <summary>
        /// ⭐ <c>CE-3589</c> — the grade of the ground AHEAD of <paramref name="at"/> along <paramref name="dir"/> (rise ÷ run over <see cref="SampleMetres"/>, a FORWARD difference): what a step
        /// onto it climbs. <see cref="Along"/> (centred) is the grade a walker's pace feels; this is the one the 45° refusal reads — 📐 the centred one read the V's cut BEHIND a man stepping
        /// off a bunker's approach boards and held him on its threshold.
        /// </summary>
        public static float Ahead(IWorldQuery world, Vector2 at, Vector2 dir)
        {
            var a = at + dir * SampleMetres;
            float ahead = world.GroundHeightAt(a.X, a.Y);
            if (world.InVolume(new Vector3(a.X, a.Y, ahead))) return 0f;   // ⭐ CE-3593 (A3) — ground INSIDE a buried volume (the mouth's ramp over a room) is no ground he climbs: it is the room he walks into
            return (ahead - world.GroundHeightAt(at.X, at.Y)) / SampleMetres;
        }

        /// <summary>Is a body at height <paramref name="z"/> standing on the GROUND at <paramref name="at"/> (not a floor, a roof, a deck)?</summary>
        public static bool OnGround(IWorldQuery world, Vector2 at, float z)
        {
            float ground = world.GroundHeightAt(at.X, at.Y);
            // ⭐ CE-3593 (A3) — where the ground lies INSIDE a buried volume (it passes through a room, a tunnel mouth) it is no ground to stand on: the slope rule must not hold a man on a tunnel's threshold
            return MathF.Abs(z - ground) <= HumanGait.OnFloorTolerance && !world.InVolume(new Vector3(at.X, at.Y, ground));
        }
    }
}
