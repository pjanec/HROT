using System.Collections.Generic;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3721</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-4, LT-12) — the ONE builder of the off-mesh LADDER links: every ladder of a building
    /// (<see cref="TerrainBuilding.Ladders"/>, a template's <c>ladders</c> rows) becomes one bidirectional link flagged <see cref="NavPolyFlags.Ladder"/> from its foot to its top,
    /// the heights the walkable surface there. CLOSED to every filter unless the mover carries <see cref="NavLayerSelection.LadderModifier"/> — which every PERSON carries
    /// (<see cref="NavLayerSelection.For"/>): an animal and a vehicle never take one. ⭐ CE-3723 — and every PLACED ladder (<see cref="TerrainWorld.PlacedLadders"/>, a ladder entity), its top FOUND here. Bake time only.
    /// </summary>
    public static class LadderLinks
    {
        /// <summary>How far in front of the wall the foot stands, and how far in over the edge the top lies (m).</summary>
        public const float StandOffM = 0.6f;

        /// <summary>The first off-mesh user id of a ladder link (the jump links count from 0, the climb links from 1 000 000).</summary>
        public const int FirstUserId = 2_000_000;

        /// <summary>Every ladder link of <paramref name="world"/>, in building order (so the ids are stable). Positions are RECAST space (x east, y up, z north).</summary>
        public static List<JumpLinks.Link> For(TerrainWorld world)
        {
            var list = new List<JumpLinks.Link>();
            foreach (var b in world.Buildings)
                foreach (var l in b.Ladders)
                {
                    float zb = world.SurfaceZ(l.Bottom.X, l.Bottom.Y, l.Bottom.Z + 0.3f);
                    float zt = world.SurfaceZ(l.Top.X, l.Top.Y, l.Top.Z + 0.3f);
                    list.Add(new JumpLinks.Link(l.Bottom.X, zb, l.Bottom.Y, l.Top.X, zt, l.Top.Y, FirstUserId + list.Count, NavPolyFlags.Ladder));
                }
            foreach (var p in world.PlacedLadders)
                if (!p.Lift && TryPlaced(world, p, out var foot, out var top))
                    list.Add(new JumpLinks.Link(foot.X, foot.Z, foot.Y, top.X, top.Z, top.Y, FirstUserId + list.Count, NavPolyFlags.Ladder));
            return list;
        }

        /// <summary>⭐ CE-3723 — a top must stand at least this much over the foot (m): a ladder whose reach finds nothing higher (a wall too tall for it — the ground beyond is all it reaches) gives no link.</summary>
        public const float MinRiseM = 1.0f;

        /// <summary>⭐ CE-3723 — the height over the top a man's body passes when he steps off the ladder (m): over a roof's edge or through a window, never through a wall.</summary>
        public const float StepOverM = 1.2f;

        /// <summary>
        /// ⭐ <c>CE-3723</c> (LT-12 B) — the ends of a PLACED ladder: the foot 0.6 m out from the wall on the surface there; the top 0.6 m beyond the wall on the HIGHEST surface within the ladder's reach over its foot
        /// (<see cref="TerrainWorld.SurfaceZ(float, float, float)"/> with the reach as the hint), reached OVER the wall or through an opening (<see cref="StepOverM"/>). False when that is under <see cref="MinRiseM"/> over the foot, beyond the reach, or behind a wall: no link. World space (z up).
        /// </summary>
        public static bool TryPlaced(TerrainWorld world, TerrainPlacedLadder p, out System.Numerics.Vector3 foot, out System.Numerics.Vector3 top)
        {
            var f = new System.Numerics.Vector2(System.MathF.Cos(p.Yaw), System.MathF.Sin(p.Yaw)) * StandOffM;
            float fx = p.At.X - f.X, fy = p.At.Y - f.Y, tx = p.At.X + f.X, ty = p.At.Y + f.Y;
            float zb = world.SurfaceZ(fx, fy, p.At.Z + 0.3f);
            float zt = world.SurfaceZ(tx, ty, zb + p.Reach);
            foot = new System.Numerics.Vector3(fx, fy, zb);
            top = new System.Numerics.Vector3(tx, ty, zt);
            if (zt - zb < MinRiseM || zt > zb + p.Reach + 0.05f) return false;
            // ⭐ the step OFF onto it must pass over the wall's top or through an opening: from the ladder (just out of the wall line) to the top, StepOverM above the top, nothing in the way.
            //   📐 Measured by the rail: a 3 m ladder on house-2f's blank east wall "found" the first floor at 3 m — 0.6 m beyond a solid wall
            var over = new System.Numerics.Vector3(0f, 0f, StepOverM);
            return !world.SegmentBlocked(new System.Numerics.Vector3(p.At.X - f.X * 0.25f, p.At.Y - f.Y * 0.25f, zt) + over, top + over);
        }
    }
}
