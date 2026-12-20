using System.Collections.Generic;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3721</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-4, LT-12) — the ONE builder of the off-mesh LADDER links: every ladder of a building
    /// (<see cref="TerrainBuilding.Ladders"/>, a template's <c>ladders</c> rows) becomes one bidirectional link flagged <see cref="NavPolyFlags.Ladder"/> from its foot to its top,
    /// the heights the walkable surface there. CLOSED to every filter unless the mover carries <see cref="NavLayerSelection.LadderModifier"/> — which every PERSON carries
    /// (<see cref="NavLayerSelection.For"/>): an animal and a vehicle never take one. ⏳ Placed ladders (LT-12 B, CE-3723) join here. Bake time only.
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
            return list;
        }
    }
}
