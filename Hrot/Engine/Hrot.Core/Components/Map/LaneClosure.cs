using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.Map.Common.Components
{
    /// <summary>
    /// ⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §7) — ONE LANE CLOSED round an accident, on the police group running
    /// <c>CloseLane</c>: the stretch, and whose turn it is to pass it. The traffic reads it as data (as it reads <see cref="CordonState"/>): the side without its turn
    /// meets a gate, a car of the closed lane that passes is drawn in the oncoming one. ⛔ The behaviour and the traffic never call each other.
    /// <para>⭐ Unmanaged, written only by its own group's brain, and it changes once per turn (≥ 8 s), so recording it costs nothing.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.LaneClosure)]
    [DataPolicy(DataPolicy.NoScenario)]   // made at run time by the police, never authored
    public struct LaneClosure
    {
        /// <summary>Nobody passes: the stretch empties.</summary>
        public const byte Nobody = 0;
        /// <summary>The closed lane's own side passes, in the oncoming lane.</summary>
        public const byte ClosedSide = 1;
        /// <summary>The oncoming side passes, in its own lane.</summary>
        public const byte OncomingSide = 2;

        /// <summary>The closed stretch along the closed lane's centre line, in its driving direction: where a car leaves the lane, where it is back in it.</summary>
        public WorldPoint From, To;
        /// <summary>How far to the LEFT of its lane a passing car drives (m); 0 = no closure.</summary>
        public float Shift;
        /// <summary>Whose turn it is.</summary>
        public byte Go;

        /// <summary>The place of <paramref name="at"/> in the stretch: metres along it from <see cref="From"/>, metres to the LEFT of its line, and its length.</summary>
        public readonly void Place(Vector2 at, out float along, out float left, out float length)
        {
            var from = new Vector2((float)From.X, (float)From.Y);
            var way = new Vector2((float)To.X, (float)To.Y) - from;
            length = way.Length();
            way = length > 1e-3f ? way / length : Vector2.UnitX;
            var d = at - from;
            along = Vector2.Dot(d, way);
            left = way.X * d.Y - way.Y * d.X;
        }
    }
}
