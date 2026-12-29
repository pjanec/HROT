using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-13309</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.1.1, G1) — the drivable road net a terrain carries, asked by a move
    /// that is to run "in traffic". Attached to the <see cref="TerrainWorld"/> by whoever loads the net (the SUMO net loader, R-4021), so the toolkits
    /// need no reference to the road engine.
    /// </summary>
    public interface IRoadNetSnap
    {
        /// <summary>
        /// True when a vehicle standing at <paramref name="at"/> and heading for <paramref name="toward"/> is OFF the net: <paramref name="road"/> is the
        /// road point it drives to first (on a lane that runs toward the destination where one is near), <paramref name="snapMetres"/> how near a lane
        /// the road engine takes a vehicle from. False when it stands on the net (or no lane is within reach).
        /// </summary>
        bool TryRoadStart(Vector2 at, Vector2 toward, out Vector2 road, out float snapMetres);
    }
}
