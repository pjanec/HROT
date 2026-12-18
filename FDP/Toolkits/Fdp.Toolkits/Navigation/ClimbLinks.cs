using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-13037</c> (V-2; docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §3, §4, VT-3) — the off-mesh CLIMB LINKS over every V earthwork's edge: a link every <see cref="SpacingM"/> m along each side of a trench / foxhole, from the
    /// BOARDS' edge up to the ground <see cref="ReachM"/> beside the line (both ways: out over the edge, in from the ground). The animals' jump-link mechanism (<see cref="JumpLinks"/>, AB-6) with its own flag
    /// (<see cref="NavPolyFlags.Climb"/>): CLOSED to every filter unless the mover carries <see cref="NavLayerSelection.ClimbModifier"/>, so inside a trench he stays on the boards. One off-mesh machinery, two flags — no second navigation path.
    /// Bake time only. Positions are RECAST space (x east, y up, z north).
    /// </summary>
    public static class ClimbLinks
    {
        /// <summary>The spacing of the links along each side of a V line (m) — the design's "every 2–3 m".</summary>
        public const float SpacingM = 2.5f;
        /// <summary>How far from the line the ground end lies (m): past the V's one-cell cut (1 m) onto the natural ground.</summary>
        public const float ReachM = 1.6f;
        /// <summary>How far from the line the board end lies (m): the boards' edge (half of <see cref="DitchPresets.BoardWidth"/>).</summary>
        public const float BoardEdgeM = DitchPresets.BoardWidth * 0.5f;
        /// <summary>The first off-mesh user id of a climb link (the jump links count up from 0).</summary>
        public const int FirstUserId = 1_000_000;

        /// <summary>Every climb link of <paramref name="world"/>, in shape order (so the ids are stable).</summary>
        public static List<JumpLinks.Link> For(TerrainWorld world)
        {
            var list = new List<JumpLinks.Link>();
            foreach (var s in world.GroundShapes)
            {
                if (s.Mode != GroundShapeMode.V || s.Polygon.Length < 2) continue;
                for (int i = 0; i + 1 < s.Polygon.Length; i++)
                {
                    var a = s.Polygon[i]; var d = s.Polygon[i + 1] - a; float len = d.Length(); if (len < 1e-3f) continue;
                    d /= len; var n = new Vector2(-d.Y, d.X);
                    int count = Math.Max(1, (int)MathF.Ceiling(len / SpacingM - 1e-3f));
                    for (int k = 0; k < count; k++)
                    {
                        var c = a + d * ((k + 0.5f) * len / count);
                        foreach (float side in new[] { 1f, -1f })
                        {
                            var onBoards = c + n * (side * BoardEdgeM); var onGround = c + n * (side * ReachM);
                            float zb = FightingPositions.BoardZ(world, c) ;
                            float zg = world.GroundHeightAt(onGround.X, onGround.Y);
                            list.Add(new JumpLinks.Link(onBoards.X, zb, onBoards.Y, onGround.X, zg, onGround.Y, FirstUserId + list.Count, NavPolyFlags.Climb));
                        }
                    }
                }
            }
            return list;
        }
    }
}
