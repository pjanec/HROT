using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3768</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5l) — a ROOFED ROOM of a moving building that holds a cloud: smoke born in a cabin stays in it, moves with it and
    /// obscures only inside it. Value-equal while nothing moved, so a sight table is reused. <see cref="Layout"/> null = not in a room.
    /// </summary>
    public readonly record struct CloudRoom(BuildingLayout? Layout, int Level, int Room, float FloorZ, Vector3 Origin, Quaternion Inverse)
    {
        /// <summary>How high above the floor a room's smoke reaches when nothing lower is above (m).</summary>
        public const float CeilingM = 2.6f;
        /// <summary>The sample step along a sight line through a confined cloud (m).</summary>
        private const float StepM = 0.2f;

        public bool Confines => Layout != null;

        /// <summary>A world point in the frame's coordinates.</summary>
        public Vector3 ToLocal(Vector3 world) => Vector3.Transform(world - Origin, Inverse);

        /// <summary>True when the world point is in this room.</summary>
        public bool Holds(Vector3 world)
        {
            var l = ToLocal(world);
            return l.Z >= FloorZ - 0.1f && l.Z <= FloorZ + CeilingM && Layout!.RoomAt(new Vector2(l.X, l.Y), Level) == Room;
        }

        /// <summary>True when the segment passes through this room (sampled every <see cref="StepM"/>).</summary>
        public bool Crosses(Vector3 from, Vector3 to)
        {
            int n = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(from, to) / StepM));
            for (int i = 0; i <= n; i++) if (Holds(Vector3.Lerp(from, to, i / (float)n))) return true;
            return false;
        }

        /// <summary>The roofed room of a posed moving building that holds <paramref name="world"/>; false in the open (an open deck, a landing craft's well).</summary>
        public static bool TryAt(FramePoses frames, Vector3 world, out CloudRoom room, out int frame)
        {
            room = default;
            for (frame = 0; frame < frames.Count; frame++)
            {
                ref readonly var f = ref frames[frame];
                if (f.Pieces == null) continue;
                var l = f.ToLocal(world);
                if (l.X < f.Pieces.Min.X || l.X > f.Pieces.Max.X || l.Y < f.Pieces.Min.Y || l.Y > f.Pieces.Max.Y || l.Z < f.Pieces.Min.Z - 0.3f || l.Z > f.Pieces.Max.Z) continue;
                var local = f.Pieces.Local;
                var xy = new Vector2(l.X, l.Y);
                int b = BuildingLayoutCache.BuildingAt(local, xy, l.Z);
                if (b < 0) continue;
                var layout = BuildingLayoutCache.Of(local, b);
                int level = layout.LevelAt(l.Z);
                int r = layout.RoomAt(xy, level);
                if (r < 0 || !local.SegmentBlocked(l + new Vector3(0f, 0f, 0.3f), l + new Vector3(0f, 0f, CeilingM + 1f))) continue;   // no ceiling: the open air
                room = new CloudRoom(layout, level, r, layout.Levels[level], f.Position, f.Inverse);
                return true;
            }
            return false;
        }
    }
}
