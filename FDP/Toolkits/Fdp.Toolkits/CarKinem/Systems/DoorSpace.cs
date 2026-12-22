using System.Numerics;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;

namespace CarKinem.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3796</c> (📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.4d) — WHOSE DOORS a walker's path goes through, and in which
    /// coordinates: the terrain's (world), or — a path on a moving building — that building's own, in the building's frame, where they stand still (its path
    /// points are the pool's frame-local ones: no pose error at any speed). One door rule reads both.
    /// </summary>
    public readonly struct DoorSpace
    {
        /// <summary>The world whose <c>Doors</c> these are: the terrain, or the building's local world.</summary>
        public readonly TerrainWorld World;
        private readonly Vector3[]? _local;
        private readonly Vector3 _position;
        private readonly Quaternion _rotation, _inverse;
        /// <summary>The moving building, or <see cref="Entity.Null"/> for the terrain's doors.</summary>
        public readonly Entity Frame;

        private DoorSpace(TerrainWorld world, Vector3[]? local, Vector3 position, Quaternion rotation, Quaternion inverse, Entity frame)
        {
            World = world; _local = local; _position = position; _rotation = rotation; _inverse = inverse; Frame = frame;
        }

        public bool Framed => _local != null;

        public static DoorSpace Terrain(TerrainWorld terrain) => new(terrain, null, default, Quaternion.Identity, Quaternion.Identity, Entity.Null);

        /// <summary>The doors trajectory <paramref name="trajectoryId"/> can go through; false when there are none.</summary>
        public static bool TryOf(TrajectoryPoolManager pool, int trajectoryId, TerrainWorld terrain, FramePoses? frames, out DoorSpace space)
        {
            space = default;
            if (frames is { Count: > 0 } && pool.TryGetFramePath(trajectoryId, out var frame, out var local))
            {
                int i = frames.IndexOf(frame);
                if (i < 0) return false;
                ref readonly var f = ref frames[i];
                if (f.Pieces.Local.Doors.Count == 0) return false;
                space = new DoorSpace(f.Pieces.Local, local, f.Position, f.Rotation, f.Inverse, f.Entity);
                return true;
            }
            if (terrain.Doors.Count == 0) return false;
            space = Terrain(terrain);
            return true;
        }

        /// <summary>A world point in these coordinates.</summary>
        public Vector3 Local(Vector3 world) => Framed ? Vector3.Transform(world - _position, _inverse) : world;

        /// <summary>A point of these coordinates in the world.</summary>
        public Vector3 ToWorld(Vector3 local) => Framed ? _position + Vector3.Transform(local, _rotation) : local;

        /// <summary>Waypoint <paramref name="i"/> of the path, in these coordinates.</summary>
        internal Vector3 Point(NativeArray<TrajectoryWaypoint> waypoints, int i)
            => _local != null && i < _local.Length ? _local[i] : waypoints[i].Position;

        /// <summary>0 for the terrain's doors, else the building's network id.</summary>
        public int NetworkId(EntityRepository repo)
            => Framed && repo.IsComponentTypeRegistered<NetworkIdentity>() && repo.HasComponent<NetworkIdentity>(Frame) ? repo.GetComponentRO<NetworkIdentity>(Frame).Value : 0;
    }
}
