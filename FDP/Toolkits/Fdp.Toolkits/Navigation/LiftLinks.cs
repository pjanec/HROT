using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3615</c> (underground stage D3, 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a, §7.6) — the ONE builder of the off-mesh LIFT links:
    /// every placed lift car (<see cref="TerrainWorld.PlacedLadders"/> with <see cref="TerrainPlacedLadder.Lift"/>) gets a bidirectional link flagged <see cref="NavPolyFlags.Lift"/>
    /// between the LANDINGS of every pair of its stops (<see cref="TrackStops"/> — the ONE function the car and its rider read, so a link never names a stop the car does not
    /// serve). CLOSED to every filter unless the mover carries <see cref="NavLayerSelection.LadderModifier"/> (every person: a lift is meant to be used). Bake time only.
    /// <para>⏳ A vehicle that fits the cabin (TR-7) — later; no vehicle lift in stage D.</para>
    /// </summary>
    public static class LiftLinks
    {
        /// <summary>The first off-mesh user id of a lift link (jump links from 0, climb links from 1 000 000, ladder links from 2 000 000).</summary>
        public const int FirstUserId = 3_000_000;

        /// <summary>Every lift link of <paramref name="world"/>, in placement order (so the ids are stable). Positions are RECAST space (x east, y up, z north).</summary>
        public static List<JumpLinks.Link> For(TerrainWorld world)
        {
            var list = new List<JumpLinks.Link>();
            var stops = new List<Vector3>();
            foreach (var p in world.PlacedLadders)
            {
                if (!p.Lift) continue;
                TrackStops.Of(world, TrackKind.Vertical, p.At, p.Yaw, null, stops);
                for (int i = 0; i < stops.Count; i++)
                    for (int j = i + 1; j < stops.Count; j++)
                    {
                        var a = TrackStops.Landing(stops[i], p.Yaw);
                        var b = TrackStops.Landing(stops[j], p.Yaw);
                        list.Add(new JumpLinks.Link(a.X, a.Z, a.Y, b.X, b.Z, b.Y, FirstUserId + list.Count, NavPolyFlags.Lift));
                    }
            }
            return list;
        }
    }
}
