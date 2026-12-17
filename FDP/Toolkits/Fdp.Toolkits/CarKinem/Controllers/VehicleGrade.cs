using System;
using CarKinem.Core;

namespace CarKinem.Controllers
{
    /// <summary>
    /// ⭐⭐ <c>CE-13004</c> / <c>CE-13005</c> (MF-1 B-2, D-2; 📄 docs/DESIGN_Terrain_Height.md §10.1 VG-1…VG-4) — THE vehicle grade table: what a TYPE climbs, how its
    /// speed falls on a grade, and the vehicle navmesh layer's slope. The bake, the speed fall and the limit off the navmesh all read it (one implementation).
    /// </summary>
    public static class VehicleGrade
    {
        /// <summary>VG-1 (user, <c>2026-12-17</c>: one layer for every vehicle, load time) — the VEHICLE layer's slope (degrees): the wheeled grade, so no vehicle is
        /// planned up a slope it cannot climb; a tracked type climbs more only when driven (its own <see cref="ClimbOf"/>).</summary>
        public const float WheeledLayerDegrees = 20f;

        /// <summary>VG-3 — the share of its speed a vehicle keeps at its rated grade: a crawl, never a stop.</summary>
        public const float Crawl = 0.15f;

        /// <summary>VG-3 — downhill steeper than this (degrees) a driver slows for control.</summary>
        public const float DescentFromDegrees = 10f;

        /// <summary>VG-3 — the least share of its speed a vehicle keeps going down its rated grade.</summary>
        public const float DescentFloor = 0.5f;

        private static readonly float DescentSin = MathF.Sin(DescentFromDegrees * MathF.PI / 180f);

        /// <summary>
        /// VG-2 — the grade <paramref name="p"/> climbs (degrees): the TKB's authored <see cref="VehicleParams.MaxClimbDegrees"/>, else by class — a tank (tracked)
        /// 30, a truck (wheeled military) 25, a car / pickup 20, a bus 15 (D-2). A person or an animal has no vehicle grade (0).
        /// </summary>
        public static float ClimbOf(in VehicleParams p)
        {
            if (p.MaxClimbDegrees > 0f) return p.MaxClimbDegrees;
            return p.Class switch
            {
                VehicleClass.Tank => 30f,
                VehicleClass.Truck => 25f,
                VehicleClass.Bus => 15f,
                VehicleClass.Pedestrian or VehicleClass.Quadruped => 0f,
                _ => 20f,
            };
        }

        /// <summary>
        /// VG-3 — the share of its speed a vehicle rated <paramref name="climbDegrees"/> keeps on <paramref name="grade"/> (rise per metre along its travel; negative =
        /// downhill): uphill 1 − sin θ / sin θmax (the drive force a grade eats), never below <see cref="Crawl"/>; downhill past <see cref="DescentFromDegrees"/>
        /// 1 − ½ sin θ / sin θmax, never below <see cref="DescentFloor"/>. 📐 PROBES_Trench_Slope Q3: an M1 kept 8 m/s on 19°.
        /// </summary>
        public static float SpeedFactor(float grade, float climbDegrees)
        {
            if (climbDegrees <= 0f) return 1f;
            float sin = grade / MathF.Sqrt(1f + grade * grade);
            float max = MathF.Sin(climbDegrees * MathF.PI / 180f);
            if (sin > 0f) return MathF.Max(Crawl, 1f - sin / max);
            if (-sin > DescentSin) return MathF.Max(DescentFloor, 1f + 0.5f * sin / max);
            return 1f;
        }

        /// <summary>VG-4 — is <paramref name="grade"/> (rise per metre, uphill positive) steeper than <paramref name="climbDegrees"/>?</summary>
        public static bool Beyond(float grade, float climbDegrees)
            => climbDegrees > 0f && grade > MathF.Tan(climbDegrees * MathF.PI / 180f);
    }
}
