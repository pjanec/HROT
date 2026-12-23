using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3616</c> (underground stage D4, 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a TR-6; DESIGN_Link_Traversal LT-10) — RIDING A LIFT is a
    /// link crossing (<see cref="TraversalKind.Lift"/>) whose phases WAIT on the car instead of a clock: the walker's step (<c>CarKinematicsSystem</c>) runs it on the man's own body.
    /// <list type="number">
    /// <item><see cref="Wait"/> — at the landing, facing the shaft: he CALLS the car to his stop (a <see cref="TrackCallEvent"/>, again every <see cref="RecallSeconds"/>) until it
    /// stands there with its doors open;</item>
    /// <item><see cref="Enter"/> — he walks to the cabin's middle; there <see cref="Aboard"/> is added WITH its value and he calls his destination;</item>
    /// <item><see cref="Ride"/> — he stands; the car moves and <see cref="CarrySystem"/> carries him (the step writes nothing);</item>
    /// <item><see cref="Exit"/> — at his stop with the doors open, <see cref="Aboard"/> goes and he walks out to the far landing, where his move resumes.</item>
    /// </list>
    /// ⛔ He never writes the car (another entity): the car hears calls. The cars are read from <see cref="Table"/>, built in the walker's SERIAL pre-pass (never lazily in the parallel step).
    /// </summary>
    public static class LiftRide
    {
        /// <summary>Phases (stored in <see cref="LinkTraversal.Phase"/>; 0 / 1 are the timed crossings').</summary>
        public const byte Wait = 10, Enter = 11, Ride = 12, Exit = 13;
        /// <summary>How fast he walks in and out (m/s).</summary>
        public const float WalkMps = 1.2f;
        /// <summary>How often a waiting man calls again (s) — a call the car dropped (its queue full) is made again.</summary>
        public const float RecallSeconds = 2f;
        /// <summary>A link end is a car's landing when within this of it (m, horizontally; and <see cref="MatchDzM"/> in height).</summary>
        public const float MatchM = 0.7f, MatchDzM = 0.6f;
        /// <summary>He is at a point when within this of it (m).</summary>
        public const float ArriveM = 0.12f;

        /// <summary>One lift car, as the riders see it: where its stops and landings are.</summary>
        public sealed class Car
        {
            public Entity Entity;
            public float Yaw;
            public Vector3[] Stops = Array.Empty<Vector3>();
        }

        /// <summary>The world's lift cars — rebuilt in the walker's serial pre-pass when the world or the set of cars changes; read-only in the parallel step.</summary>
        public sealed class Table
        {
            private readonly List<Car> _cars = new();
            private readonly List<Vector3> _scratch = new();
            private TerrainWorld? _world;
            private int _count = -1;
            private int _epoch;   // ⭐ CE-16015
            private EntityQuery? _query;
            private EntityRepository? _repo;

            /// <summary>The cars (read-only between refreshes).</summary>
            public IReadOnlyList<Car> Cars => _cars;

            /// <summary>Serial: rebuilt when <paramref name="world"/> or the number of lift cars changed (allocation then only).</summary>
            public void Refresh(EntityRepository repo, TerrainWorld? world)
            {
                if (world == null || !repo.IsComponentTypeRegistered<Track>() || !repo.IsComponentTypeRegistered<SimTransform>()) { _cars.Clear(); _count = 0; return; }
                if (!ReferenceEquals(repo, _repo) || _query == null) { _query = repo.Query().With<Track>().With<SimTransform>().Build(); _repo = repo; _count = -1; }
                int n = 0;
                foreach (var e in _query) if (repo.GetComponentRO<Track>(e).Kind == TrackKind.Vertical) n++;
                // ⭐ CE-16015 — a same-terrain reload keeps the world instance and the car count: the cars are still new entities
                if (!Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(repo, ref _epoch) && n == _count && ReferenceEquals(world, _world)) return;
                _cars.Clear(); _count = n; _world = world;
                bool states = repo.IsComponentTypeRegistered<TrackState>();
                foreach (var e in _query)
                {
                    if (repo.GetComponentRO<Track>(e).Kind != TrackKind.Vertical) continue;
                    Vector3 origin; float yaw;
                    if (states && repo.HasComponent<TrackState>(e)) { var st = repo.GetComponentRO<TrackState>(e); origin = st.Origin; yaw = st.Yaw; }
                    else
                    {
                        var q = repo.GetComponentRO<SimTransform>(e).Rotation;
                        origin = repo.GetComponentRO<SimTransform>(e).Position;
                        yaw = MathF.Atan2(2f * (q.W * q.Z + q.X * q.Y), 1f - 2f * (q.Y * q.Y + q.Z * q.Z));
                    }
                    TrackStops.Of(world, TrackKind.Vertical, origin, yaw, null, _scratch);
                    _cars.Add(new Car { Entity = e, Yaw = yaw, Stops = _scratch.ToArray() });
                }
            }

            /// <summary>The car whose landings are <paramref name="from"/> and <paramref name="to"/> (the link's ends), and the two stops; false when none serves both.</summary>
            public bool TryFind(Vector3 from, Vector3 to, out Car car, out int fromStop, out int toStop)
            {
                for (int i = 0; i < _cars.Count; i++)
                {
                    var c = _cars[i];
                    fromStop = StopAt(c, from); toStop = StopAt(c, to);
                    if (fromStop >= 0 && toStop >= 0 && fromStop != toStop) { car = c; return true; }
                }
                car = null!; fromStop = toStop = -1;
                return false;
            }

            private static int StopAt(Car c, Vector3 p)
            {
                for (int s = 0; s < c.Stops.Length; s++)
                {
                    var l = TrackStops.Landing(c.Stops[s], c.Yaw);
                    if (Vector2.Distance(new Vector2(l.X, l.Y), new Vector2(p.X, p.Y)) < MatchM && MathF.Abs(l.Z - p.Z) < MatchDzM) return s;
                }
                return -1;
            }
        }

        /// <summary>A new ride from the landing he stands at (<paramref name="from"/>) to the far landing (<paramref name="to"/>), waiting for the car.</summary>
        public static LinkTraversal Begin(Vector3 from, Vector3 to, int trajectoryId, float progressAtEnd)
            => new() { Kind = TraversalKind.Lift, Phase = Wait, From = from, To = to, TrajectoryId = trajectoryId, ProgressAtEnd = progressAtEnd };

        /// <summary>True when the car stands at <paramref name="stop"/> with its doors open (fully).</summary>
        public static bool OpenAt(in TrackState st, int stop) => st.At == stop && st.Phase == TrackPhase.Open;

        /// <summary>One step of <paramref name="speed"/> × <paramref name="dt"/> from <paramref name="at"/> toward <paramref name="goal"/> (its height taken at once); true when there.</summary>
        public static bool WalkToward(ref Vector3 at, Vector3 goal, float dt, out Vector2 facing)
        {
            var d = new Vector2(goal.X - at.X, goal.Y - at.Y);
            float len = d.Length();
            facing = len > 1e-4f ? d / len : Vector2.UnitX;
            float step = WalkMps * dt;
            if (len <= MathF.Max(ArriveM, step)) { at = goal; return true; }
            at = new Vector3(at.X + facing.X * step, at.Y + facing.Y * step, goal.Z);
            return false;
        }
    }
}
