using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Perception.Sensors
{
    /// <summary>
    /// ⭐⭐ <c>CE-2583</c> — the "6th sense" (docs/blueprints/RESUME_Sixth_Sense_Room_Alert.md; docs/DESIGN_Thermal_And_Acoustic_Sensing.md §8.8b):
    /// a listener inside a building hears CLEARLY an enemy who is COMING INTO his room, or into a room one WALKABLE portal away (a door — open
    /// or shut —, a gap, a stair): his TRUE position is in that set now and was not <see cref="LookBackSeconds"/> ago, read back along his own
    /// velocity (no state, no new component). 🔒 User <c>2026-12-15</c>: "simply any man inside a building gets hearing info that someone
    /// (whoever) enters the floor/room" · "it was never meant for attackers" — the man already there is alerted; the one walking in is not
    /// (📐 symmetric, the clearer heard the defender above the stair and changed his whole approach). Muscle-side, from the derived
    /// <see cref="BuildingLayout"/> (the brain never reads geometry, R-2037); the answer is an ordinary hearing answer, so nothing new crosses
    /// the split. ⭐ No allocation (R-2084): a struct, index loops over the layout's lists.
    /// </summary>
    public readonly struct RoomAlert
    {
        /// <summary>How far off a room's cells a point may lie and still be in it (m): room quads lie 0.4 m inside the walls, and a man at a
        /// window's frame stands in that band (📐 RESUME §2) — the sound router's own reach (<see cref="SoundPaths"/> Locate).</summary>
        public const float Margin = 1f;

        /// <summary>How far back "coming in" looks along his velocity (s): long enough to hold while he walks in, short enough that a man
        /// standing in the room is no longer news.</summary>
        public const float LookBackSeconds = 2f;

        /// <summary>Below this speed he is not walking in (m/s).</summary>
        public const float MinSpeed = 0.3f;

        private readonly BuildingLayout? _layout;
        private readonly int _room;

        private RoomAlert(BuildingLayout layout, int room) { _layout = layout; _room = room; }

        /// <summary>Is the listener in a room at all (else nothing is ever <see cref="Alerts"/>)?</summary>
        public bool Active => _layout != null;

        /// <summary>The listener at <paramref name="ear"/> (his feet's level from its height): his building's layout and room, or inactive
        /// (no terrain, outdoors, in a wall's band past <see cref="Margin"/>).</summary>
        public static RoomAlert At(TerrainWorld? world, Vector3 ear)
        {
            if (world == null || world.Buildings.Count == 0) return default;
            int b = BuildingLayoutCache.BuildingAt(world, new Vector2(ear.X, ear.Y), ear.Z);   // ⭐ CE-3597 (A5)
            if (b < 0) return default;
            var layout = BuildingLayoutCache.Of(world, b);
            int room = RoomOf(layout, ear);
            return room < 0 ? default : new RoomAlert(layout, room);
        }

        /// <summary>Is an enemy at <paramref name="at"/>, moving at <paramref name="velocity"/>, COMING INTO this listener's room or a room one
        /// walkable portal from it — in that set now, outside it <see cref="LookBackSeconds"/> ago along his velocity?</summary>
        public bool Alerts(Vector3 at, Vector3 velocity)
        {
            if (velocity.LengthSquared() < MinSpeed * MinSpeed || !Near(at)) return false;
            return !Near(at - velocity * LookBackSeconds);
        }

        /// <summary>Does a point lie in this listener's room, or in a room one walkable portal from it?</summary>
        public bool Near(Vector3 at)
        {
            var layout = _layout;
            if (layout == null || !layout.Contains(new Vector2(at.X, at.Y))) return false;   // another building, or outdoors
            int room = RoomOf(layout, at);
            if (room < 0) return false;
            if (room == _room) return true;
            var portals = layout.Portals;
            for (int i = 0; i < portals.Count; i++)
            {
                var p = portals[i];
                if (!p.Walkable) continue;   // a window joins rooms for the eye and the gun, not for a man walking in
                if (p.RoomA == _room && p.RoomB == room || p.RoomB == _room && p.RoomA == room) return true;
            }
            return false;
        }

        private static int RoomOf(BuildingLayout layout, Vector3 p)
        {
            int level = layout.LevelAt(p.Z);
            if (level < 0) level = 0;
            var xy = new Vector2(p.X, p.Y);
            int room = layout.RoomAt(xy, level);
            return room >= 0 ? room : layout.RoomNear(xy, level, Margin);
        }
    }
}
