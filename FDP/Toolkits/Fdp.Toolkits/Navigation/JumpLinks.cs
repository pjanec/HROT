using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-4623</c> AB-6 — the polygon flags the navmesh bake gives (docs/designs/animals/DESIGN_Animals.md §9a). Every ground polygon is
    /// <see cref="Walk"/>; an off-mesh jump link is <see cref="Jump"/> ONLY, and every query filter EXCLUDES it unless the mover jumps
    /// (<see cref="NavLayerSelection.JumpModifier"/>) — so a soldier's path never changes.
    /// </summary>
    public static class NavPolyFlags
    {
        public const int Walk = 1;
        public const int Jump = 2;
        /// <summary>⭐ CE-13037 (V-2, VT-3) — an off-mesh CLIMB link over an earthwork's edge: closed to every filter unless the mover carries <see cref="NavLayerSelection.ClimbModifier"/>.</summary>
        public const int Climb = 4;
        /// <summary>⭐ CE-13062 (DESIGN_Link_Traversal LT-4) — an off-mesh LADDER link (a template's ladder): OPEN to every man (a ladder is meant to be used), priced slow.</summary>
        public const int Ladder = 8;
        /// <summary>⭐ <c>CE-3615</c> (underground D3, §7.6a) — an off-mesh LIFT link between two stops of a lift car (<see cref="LiftLinks"/>): OPEN to every man (as a ladder), crossed by the ride (<see cref="TraversalKind.Lift"/>).</summary>
        public const int Lift = 16;
        /// <summary>⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R2 / R3) — a SHORE link (climb out of the water onto a steep bank, drop in off it; baked by S-2):
        /// closed to every filter but one that MAY SWIM (<see cref="NavLayerSelection.WaterModifier"/> — <c>DoorAwareQueryFilter.WithWater</c> opens it with the water). Reserved now so the
        /// filter's water include already covers it.</summary>
        public const int Shore = 32;
        /// <summary>⭐ <c>CE-5096</c> (sparse terrain B5 ③) — an off-mesh CROSSING link of the outer mesh (a road over a cut that a deck carries, or over a dry cut: <see cref="CrossingLinks"/>): OPEN to every
        /// filter (no mask may lose a bridge) and walked as ground (<see cref="TraversalKind.Walk"/>). ⛔ Not 32 as first designed: that bit is the shore link's.</summary>
        public const int Cross = 64;
        /// <summary>⭐ <c>CE-5096</c> (§16 "Fords") — a crossing link over WATER with no deck: a road through it. GATED: closed to every filter of every layer until
        /// D3 (backend's swim / ford capability, R-3132: "fordable for vehicles capable of that") opens it per mover (<c>DoorAwareQueryFilter.WithFords</c>).
        /// Walked as ground, as <see cref="Cross"/>.</summary>
        public const int Ford = 128;
    }

    /// <summary>
    /// ⭐ <c>CE-4623</c> AB-6 — the off-mesh JUMP LINKS the infantry navmesh carries at every LOW free wall / fence (docs/designs/animals/DESIGN_Animals.md §9a).
    /// A free wall (<see cref="TerrainWallPanel.Building"/> == −1) no higher than <see cref="MaxHeightM"/> gets a bidirectional link every
    /// <see cref="SpacingM"/> along it (at least one, at its middle), from <see cref="ReachM"/> beyond one face to <see cref="ReachM"/> beyond the other.
    /// Bake time only — allocation is fine here. Positions are RECAST space (x east, y up, z north).
    /// </summary>
    public static class JumpLinks
    {
        /// <summary>The highest barrier a jumper clears (m) — AN-13's "a low obstacle up to about 1.2 m". The kinematics' gate reads the same number.</summary>
        public const float MaxHeightM = 1.2f;
        /// <summary>The spacing of the links along a wall (m).</summary>
        public const float SpacingM = 4f;
        /// <summary>How far past the wall's face each end lies (m).</summary>
        public const float ReachM = 1.0f;
        /// <summary>The off-mesh connection's snap radius (m).</summary>
        public const float RadiusM = 0.4f;

        /// <summary>One link: start and end in Recast space, and its stable index (the off-mesh connection's user id).</summary>
        /// <remarks>⭐ CE-3742 — <paramref name="OneWay"/>: crossed only from (X0…) to (X1…); otherwise both ways (Recast's bidirectional flag).</remarks>
        /// <param name="Area">⭐ CE-3853 — the link's area: Recast's walkable (63), or a FORD link's water depth band (<c>WaterCrossing.AreaOf</c>, R-3134).</param>
        public readonly record struct Link(float X0, float Y0, float Z0, float X1, float Y1, float Z1, int UserId, int Flag = NavPolyFlags.Jump, bool OneWay = false, int Area = 63);

        /// <summary>True when a free-wall barrier of this height can be jumped (the one test the links and the kinematics share).</summary>
        public static bool IsJumpable(float heightM) => heightM <= MaxHeightM;

        /// <summary>Every jump link of <paramref name="world"/>, in panel order (so the ids are stable).</summary>
        public static List<Link> For(TerrainWorld world)
        {
            var list = new List<Link>();
            var panels = world.Panels;
            for (int i = 0; i < panels.Count; i++)
            {
                var p = panels[i];
                if (p.Building != -1 || !IsJumpable(p.TopZ - p.BaseZ)) continue;
                float len = p.Length;
                if (len < 1e-3f) continue;
                var dir = (p.B - p.A) / len;
                var n = new Vector2(-dir.Y, dir.X) * (p.Thickness * 0.5f + ReachM);
                int count = Math.Max(1, (int)MathF.Ceiling(len / SpacingM));
                for (int k = 0; k < count; k++)
                {
                    float t = (k + 0.5f) * len / count;   // the middle of each equal share ⇒ ≤ SpacingM apart, and a short wall's one link is its middle
                    var c = p.A + dir * t;
                    var s = c - n; var e = c + n;
                    list.Add(new Link(s.X, world.GroundHeightAt(s.X, s.Y), s.Y, e.X, world.GroundHeightAt(e.X, e.Y), e.Y, list.Count));
                }
            }
            return list;
        }
    }
}
