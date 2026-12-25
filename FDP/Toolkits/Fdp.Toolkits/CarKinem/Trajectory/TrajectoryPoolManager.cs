using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core.Collections;

namespace CarKinem.Trajectory
{
    /// <summary>
    /// Trajectory pool singleton (managed component).
    /// Stores all custom trajectories in the simulation.
    /// Thread-safe for reads (immutable after creation).
    /// </summary>
    [Fdp.Core.WorldDerived("R-3039 S2 (§7b/§7c; was C): a per-process cache re-derived at a world replacement — routes from their RoutePlan (RouteTrajectorySyncSystem), solved paths from each mover's exact PathTrace (TrajectoryRestoreSystem)")]
    public class TrajectoryPoolManager : IDisposable
    {
        private readonly Dictionary<int, CustomTrajectory> _trajectories = new();
        private int _nextId = 1;
        private readonly object _lock = new();
        
        /// <summary>
        /// Register a new custom trajectory with optional interpolation mode.
        /// </summary>
        /// <param name="positions">Waypoint positions</param>
        /// <param name="speeds">Desired speeds at each waypoint (optional)</param>
        /// <param name="looped">True if trajectory loops back to start</param>
        /// <param name="interpolation">Interpolation mode (default: Linear for backward compat)</param>
        /// <param name="tangents">Explicit tangents (only for HermiteExplicit mode)</param>
        /// <returns>Unique trajectory ID</returns>
        public int RegisterTrajectory(
            Vector3[] positions,
            float[]? speeds = null,
            bool looped = false,
            TrajectoryInterpolation interpolation = TrajectoryInterpolation.Linear,
            Vector2[]? tangents = null)
            => Register(null, positions, speeds, looped, interpolation, tangents);

        /// <summary>
        /// ⭐ <c>R-3039</c> S2 (docs/DESIGN_System_State_Inventory.md §7b/§7d) — registers a trajectory under an id THIS pool issued before
        /// (<see cref="RegisterTrajectory(Vector3[], float[], bool, TrajectoryInterpolation, Vector2[])"/>), replacing whatever is there: the
        /// re-derive after a world was put back, when a restored component still names the id. Later ids are issued past it, so a new
        /// trajectory can never take an id a restored vehicle is driving. ⛔ Not for caller-keyed handles (<see cref="RegisterTrajectoryWithKey(Vector3[], int, byte[])"/>):
        /// those live in their own range and must not lift this pool's counter into it.
        /// </summary>
        public void RegisterTrajectoryAt(
            int id,
            Vector3[] positions,
            float[]? speeds = null,
            bool looped = false,
            TrajectoryInterpolation interpolation = TrajectoryInterpolation.Linear,
            Vector2[]? tangents = null)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id), "a pool-issued id is positive");
            Register(id, positions, speeds, looped, interpolation, tangents);
        }

        /// <summary>
        /// ⭐ <c>R-3039</c> S2 (§7d) — the next id this pool issues is above <paramref name="id"/>: after a world was put back, no new
        /// trajectory may take an id a restored component still names (the <c>CrowdSystem._nextId</c> rule: derived, never stored).
        /// </summary>
        public void EnsureIdsAbove(int id)
        {
            lock (_lock) { if (id >= _nextId) _nextId = id + 1; }
        }

        /// <summary>
        /// ⭐ <c>CE-3729</c> — registers a path that arrived from ANOTHER node (the navigation solver's reply) with each waypoint's crossing kind (<c>TraversalKind</c> as a byte; null = all Walk),
        /// exactly as the solver's own <see cref="RegisterTrajectoryWithKey(Vector3[], int, byte[])"/> holds it — so a climb or a ladder on the route is crossed on a split cluster too.
        /// </summary>
        public int RegisterTrajectory(Vector3[] positions, byte[]? traversals)
            => Register(null, positions, null, false, TrajectoryInterpolation.Linear, null, traversals);

        /// <summary>⭐ <c>CE-3824</c> (DESIGN_Swimmers_On_The_Navmesh §9 T5) — as <see cref="RegisterTrajectory(Vector3[], byte[])"/>, with each leg's SURFACE (<c>SurfaceType</c> as a byte; null = all Generic):
        /// a path from another node keeps its Water marks, so the walker's entry rule passes a ford there too.</summary>
        public int RegisterTrajectory(Vector3[] positions, byte[]? traversals, byte[]? surfaces)
            => Register(null, positions, null, false, TrajectoryInterpolation.Linear, null, traversals, surfaces);

        private int Register(
            int? at,
            Vector3[] positions,
            float[]? speeds,
            bool looped,
            TrajectoryInterpolation interpolation,
            Vector2[]? tangents,
            byte[]? traversals = null,
            byte[]? surfaces = null)
        {
            if (positions == null || positions.Length < 2)
                throw new ArgumentException("Trajectory must have at least 2 waypoints", nameof(positions));

            if (speeds != null && speeds.Length != positions.Length)
                throw new ArgumentException("Speeds array must match positions length", nameof(speeds));

            if (interpolation == TrajectoryInterpolation.HermiteExplicit && tangents == null)
                throw new ArgumentException("HermiteExplicit mode requires tangents array", nameof(tangents));

            if (tangents != null && tangents.Length != positions.Length)
                throw new ArgumentException("Tangents array must match positions length", nameof(tangents));

            lock (_lock)
            {
                int id;
                if (at is { } given)
                {
                    id = given;
                    if (_trajectories.TryGetValue(id, out var existing) && existing.Waypoints.IsCreated) existing.Waypoints.Dispose();
                    if (id >= _nextId) _nextId = id + 1;
                    _frameLocal.Remove(id);   // ⭐ CE-3620
                }
                else id = _nextId++;

                // Project to XY for all arc-length / spline-curvature math (§0.2): the carried Z
                // (positions[i].Z) is stored on the waypoint but never feeds curvature or heading.
                Vector2[] posXY = ProjectXY(positions);

                // Precompute waypoints with cumulative distance
                var waypoints = new NativeArray<TrajectoryWaypoint>(positions.Length, Allocator.Persistent);
                float cumulativeDistance = 0f;

                for (int i = 0; i < positions.Length; i++)
                {
                    // Compute arc length (depends on interpolation mode) — XY projection only.
                    if (i > 0)
                    {
                        if (interpolation == TrajectoryInterpolation.Linear)
                        {
                            // Linear: Straight line distance
                            cumulativeDistance += Vector2.Distance(posXY[i - 1], posXY[i]);
                        }
                        else
                        {
                            // Hermite: Sample-based arc length
                            Vector2 p0 = posXY[i - 1];
                            Vector2 p1 = posXY[i];
                            Vector2 t0 = GetTangent(posXY, tangents, i - 1, interpolation);
                            Vector2 t1 = GetTangent(posXY, tangents, i, interpolation);

                            cumulativeDistance += ComputeHermiteArcLength(p0, t0, p1, t1);
                        }
                    }

                    // Compute tangent based on mode (XY projection)
                    Vector2 tangent = GetTangent(posXY, tangents, i, interpolation);

                    waypoints[i] = new TrajectoryWaypoint
                    {
                        Position = positions[i],   // full 3D position (Sim Z-up); Z carried
                        Tangent = tangent,  // Now actually used!
                        DesiredSpeed = speeds?[i] ?? 10.0f,
                        CumulativeDistance = cumulativeDistance,
                        Traversal = traversals != null && i < traversals.Length ? traversals[i] : (byte)0,   // ⭐ CE-3729
                        Surface   = surfaces != null && i < surfaces.Length ? surfaces[i] : (byte)0,         // ⭐ CE-3824
                    };
                }
                
                var trajectory = new CustomTrajectory
                {
                    Id = id,
                    Waypoints = waypoints,
                    TotalLength = cumulativeDistance,
                    IsLooped = (byte)(looped ? 1 : 0),
                    Interpolation = interpolation
                };
                
                _trajectories[id] = trajectory;
                return id;
            }
        }

        /// <summary>
        /// Backward-compatible 2D overload (lifts each waypoint to altitude 0). Used by
        /// 2D-authored callers (editor scenarios, tests); the 3D path uses the <see cref="Vector3"/>
        /// overload so real altitude is carried (P3D-303).
        /// </summary>
        public int RegisterTrajectory(
            Vector2[] positions,
            float[]? speeds = null,
            bool looped = false,
            TrajectoryInterpolation interpolation = TrajectoryInterpolation.Linear,
            Vector2[]? tangents = null)
            => RegisterTrajectory(Lift(positions), speeds, looped, interpolation, tangents);

        /// <summary>Lifts 2D positions to 3D (Z = 0) for the backward-compatible overloads.</summary>
        private static Vector3[] Lift(Vector2[] positions)
        {
            if (positions == null) return null!;
            var v3 = new Vector3[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                v3[i] = new Vector3(positions[i].X, positions[i].Y, 0f);
            return v3;
        }

        /// <summary>
        /// Registers a trajectory under a caller-supplied <paramref name="key"/> (e.g., a
        /// Brain- or Muscle-allocated <c>RouteHandle</c>).  If a trajectory already exists
        /// for that key its <see cref="NativeArray{T}"/> is disposed before being replaced.
        /// </summary>
        /// <summary>Backward-compatible 2D overload of <see cref="RegisterTrajectoryWithKey(Vector3[],int)"/> (Z = 0).</summary>
        public void RegisterTrajectoryWithKey(Vector2[] positions, int key)
            => RegisterTrajectoryWithKey(Lift(positions), key);

        /// <param name="traversals">⭐ 5d-3 — per waypoint, how it is passed (<c>TraversalKind</c> as a byte); null = all Walk.</param>
        /// <param name="surfaces">⭐ CE-3824 — per waypoint, the SURFACE of its leg (<c>SurfaceType</c> as a byte: 3 Water); null = all Generic.</param>
        public void RegisterTrajectoryWithKey(Vector3[] positions, int key, byte[]? traversals = null, byte[]? surfaces = null)
        {
            if (positions == null || positions.Length < 2)
                throw new ArgumentException("Trajectory must have at least 2 waypoints", nameof(positions));

            lock (_lock)
            {
                // Dispose any existing trajectory stored at this key.
                if (_trajectories.TryGetValue(key, out var existing) && existing.Waypoints.IsCreated)
                    existing.Waypoints.Dispose();
                _frameLocal.Remove(key);   // ⭐ CE-3620 — a world path replaces a frame one (RegisterFrameTrajectory adds its record after)

                // XY projection for arc length (carried Z does not affect distance, §0.2).
                Vector2[] posXY = ProjectXY(positions);

                // Build linear waypoints (same path as default RegisterTrajectory).
                var waypoints = new NativeArray<TrajectoryWaypoint>(positions.Length, Allocator.Persistent);
                float cumulativeDistance = 0f;

                for (int i = 0; i < positions.Length; i++)
                {
                    if (i > 0)
                        cumulativeDistance += Vector2.Distance(posXY[i - 1], posXY[i]);

                    waypoints[i] = new TrajectoryWaypoint
                    {
                        Position           = positions[i],   // full 3D position (Sim Z-up)
                        Tangent            = GetTangent(posXY, null, i, TrajectoryInterpolation.Linear),
                        DesiredSpeed       = 10.0f,
                        CumulativeDistance = cumulativeDistance,
                        Traversal          = traversals != null && i < traversals.Length ? traversals[i] : (byte)0,
                        Surface            = surfaces != null && i < surfaces.Length ? surfaces[i] : (byte)0,   // ⭐ CE-3824
                    };
                }

                _trajectories[key] = new CustomTrajectory
                {
                    Id            = key,
                    Waypoints     = waypoints,
                    TotalLength   = cumulativeDistance,
                    IsLooped      = 0,
                    Interpolation = TrajectoryInterpolation.Linear,
                };
            }
        }

        /// <summary>
        /// Get trajectory by ID (read-only).
        /// </summary>
        public bool TryGetTrajectory(int id, out CustomTrajectory trajectory)
        {
            lock (_lock)
            {
                return _trajectories.TryGetValue(id, out trajectory);
            }
        }
        
        /// <summary>
        /// Sample trajectory at given progress distance.
        /// Returns (position, tangent, desired speed).
        /// Thread-safe for concurrent reads from different trajectories.
        /// </summary>
        /// <param name="id">Trajectory ID</param>
        /// <param name="progressS">Progress along trajectory (meters from start)</param>
        /// <returns>Sampled position, tangent direction, and desired speed</returns>
        public (Vector3 pos, Vector2 tangent, float speed) SampleTrajectory(int id, float progressS)
        {
            if (!TryGetTrajectory(id, out var traj))
            {
                return (Vector3.Zero, new Vector2(1, 0), 0f);
            }
            
            // Handle looping
            if (traj.IsLooped == 1)
            {
                progressS = progressS % traj.TotalLength;
                if (progressS < 0f) progressS += traj.TotalLength;
            }
            else
            {
                progressS = Math.Clamp(progressS, 0f, traj.TotalLength);
            }
            
            // Find segment containing progressS
            var waypoints = traj.Waypoints;
            for (int i = 1; i < waypoints.Length; i++)
            {
                if (waypoints[i].CumulativeDistance >= progressS)
                {
                    float segmentDist = waypoints[i].CumulativeDistance - waypoints[i - 1].CumulativeDistance;
                    float localProgress = progressS - waypoints[i - 1].CumulativeDistance;
                    float t = segmentDist > 0.001f ? localProgress / segmentDist : 0f;
                    
                    Vector3 pos;
                    Vector2 tangent;
                    float speed;

                    // Z is always linearly interpolated between bracketing waypoints (§0.2);
                    // X/Y + heading follow the configured 2D interpolation on the projection.
                    float z0 = waypoints[i - 1].Position.Z;
                    float z1 = waypoints[i].Position.Z;
                    float zLerp = z0 + (z1 - z0) * t;

                    Vector2 a = new Vector2(waypoints[i - 1].Position.X, waypoints[i - 1].Position.Y);
                    Vector2 b = new Vector2(waypoints[i].Position.X, waypoints[i].Position.Y);

                    // Interpolation based on mode
                    if (traj.Interpolation == TrajectoryInterpolation.Linear)
                    {
                        // LINEAR MODE (existing behavior, XY projection)
                        Vector2 xy = Vector2.Lerp(a, b, t);
                        Vector2 segmentDir = b - a;
                        tangent = segmentDir.LengthSquared() > 0.001f
                            ? Vector2.Normalize(segmentDir)
                            : new Vector2(1, 0);
                        speed = waypoints[i - 1].DesiredSpeed +
                                (waypoints[i].DesiredSpeed - waypoints[i - 1].DesiredSpeed) * t;
                        pos = new Vector3(xy.X, xy.Y, zLerp);
                    }
                    else
                    {
                        // HERMITE MODE (XY projection for curvature; Z linear)
                        Vector2 t0 = waypoints[i - 1].Tangent;
                        Vector2 t1 = waypoints[i].Tangent;

                        Vector2 xy = EvaluateHermite(t, a, t0, b, t1);
                        // ⭐ CE-4462 (found by the overnight threaded build) — a ZERO curve tangent (a Catmull-Rom path whose first two
                        //   waypoints coincide — a path starting at the vehicle's own position — has t0 = 0, and at t = 0 the curve's
                        //   tangent IS t0) was normalised into NaN: the vehicle's speed and position went NaN on its first step and every
                        //   passenger inherited it. The linear branch above always guarded this; the curve falls back to the chord, then +X.
                        tangent = CarKinem.Core.VectorMath.SafeNormalize(EvaluateHermiteTangent(t, a, t0, b, t1),
                                      CarKinem.Core.VectorMath.SafeNormalize(b - a, new Vector2(1, 0)));
                        speed = waypoints[i - 1].DesiredSpeed +
                                (waypoints[i].DesiredSpeed - waypoints[i - 1].DesiredSpeed) * t;
                        pos = new Vector3(xy.X, xy.Y, zLerp);
                    }

                    return (pos, tangent, speed);
                }
            }

            // End of trajectory (or exactly at end)
            var lastWp = waypoints[waypoints.Length - 1];
            return (lastWp.Position, EndTangent(waypoints), lastWp.DesiredSpeed);
        }

        /// <summary>
        /// The direction a trajectory ends in: its last segment of non-zero length, or +X when it has none (one waypoint, or
        /// every point coincident). ⭐ CE-3128 — a move to where the unit stands is two coincident points, and normalising that
        /// zero segment put NaN into the unit's position.
        /// </summary>
        public static Vector2 EndTangent(NativeArray<TrajectoryWaypoint> waypoints)
        {
            if (waypoints.Length == 0) return new Vector2(1, 0);
            var last = waypoints[waypoints.Length - 1].Position;
            for (int i = waypoints.Length - 2; i >= 0; i--)
            {
                var p = waypoints[i].Position;
                var d = new Vector2(last.X - p.X, last.Y - p.Y);
                if (d.LengthSquared() > 1e-6f) return Vector2.Normalize(d);
            }
            return new Vector2(1, 0);
        }

        /// <summary>Projects an array of Sim (Z-up) positions to their XY (ground-plane) components.</summary>
        private static Vector2[] ProjectXY(Vector3[] positions)
        {
            var xy = new Vector2[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                xy[i] = new Vector2(positions[i].X, positions[i].Y);
            return xy;
        }
        
        /// <summary>
        /// Get tangent for waypoint i based on interpolation mode.
        /// </summary>
        private Vector2 GetTangent(
            Vector2[] positions, 
            Vector2[]? tangents, 
            int i, 
            TrajectoryInterpolation interpolation)
        {
            switch (interpolation)
            {
                case TrajectoryInterpolation.Linear:
                    return Vector2.Zero;  // Not used
                
                case TrajectoryInterpolation.CatmullRom:
                    return ComputeCatmullRomTangent(positions, i);
                
                case TrajectoryInterpolation.HermiteExplicit:
                    return tangents![i];
                
                default:
                    return Vector2.Zero;
            }
        }
        
        /// <summary>
        /// Compute Catmull-Rom tangent at waypoint i.
        /// Uses finite difference: tangent = (p[i+1] - p[i-1]) / 2
        /// </summary>
        private Vector2 ComputeCatmullRomTangent(Vector2[] positions, int i)
        {
            int n = positions.Length;
            
            if (n < 2)
                return Vector2.Zero;
            
            // Special cases for endpoints
            if (i == 0)
            {
                // Start: Use forward difference
                return (positions[1] - positions[0]);
            }
            else if (i == n - 1)
            {
                // End: Use backward difference
                return (positions[n - 1] - positions[n - 2]);
            }
            else
            {
                // Middle: Central difference (Catmull-Rom formula)
                return (positions[i + 1] - positions[i - 1]) * 0.5f;
            }
        }
        
        /// <summary>
        /// Compute Hermite spline arc length via trapezoidal integration.
        /// Uses same algorithm as RoadNetworkBuilder for consistency.
        /// </summary>
        private float ComputeHermiteArcLength(Vector2 p0, Vector2 t0, Vector2 p1, Vector2 t1)
        {
            const int SAMPLES = 32;  // Trade-off between accuracy and speed
            float length = 0f;
            Vector2 prevPoint = EvaluateHermite(0f, p0, t0, p1, t1);
            
            for (int i = 1; i <= SAMPLES; i++)
            {
                float t = i / (float)SAMPLES;
                Vector2 point = EvaluateHermite(t, p0, t0, p1, t1);
                length += Vector2.Distance(prevPoint, point);
                prevPoint = point;
            }
            
            return length;
        }

        /// <summary>
        /// Evaluate Hermite spline at parameter t.
        /// Copy of RoadGraphNavigator.EvaluateHermite for trajectory use.
        /// </summary>
        private Vector2 EvaluateHermite(float t, Vector2 p0, Vector2 t0, Vector2 p1, Vector2 t1)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            
            float h00 = 2 * t3 - 3 * t2 + 1;
            float h10 = t3 - 2 * t2 + t;
            float h01 = -2 * t3 + 3 * t2;
            float h11 = t3 - t2;
            
            return h00 * p0 + h10 * t0 + h01 * p1 + h11 * t1;
        }

        /// <summary>
        /// Evaluate Hermite tangent at parameter t.
        /// Copy of RoadGraphNavigator.EvaluateHermiteTangent.
        /// </summary>
        private Vector2 EvaluateHermiteTangent(float t, Vector2 p0, Vector2 t0, Vector2 p1, Vector2 t1)
        {
            float t2 = t * t;
            
            float dh00 = 6 * t2 - 6 * t;
            float dh10 = 3 * t2 - 4 * t + 1;
            float dh01 = -6 * t2 + 6 * t;
            float dh11 = 3 * t2 - 2 * t;
            
            return dh00 * p0 + dh10 * t0 + dh01 * p1 + dh11 * t1;
        }

        /// <summary>
        /// Remove trajectory from pool.
        /// </summary>
        // ⭐⭐ CE-3620 (E2; design §7.4b) — A PATH ON A MOVING BUILDING: planned in the frame's coordinates, kept here as frame-local points, and its WORLD
        //   waypoints re-posed from them every tick (PoseFrameTrajectories, before the walk) — so every reader of the pool (the walk, the door passage, the trace)
        //   sees world points of the frame's current pose, and none of them changes. A rigid move keeps the XY arc length under a turn (the walker's ProgressS
        //   stays valid); a roll or pitch changes it slightly (accepted: a deck's tilt is small).
        private readonly Dictionary<int, (Fdp.Core.Entity Frame, Vector3[] Local)> _frameLocal = new();

        /// <summary>⭐ CE-3620 — registers a path on <paramref name="frame"/> from its FRAME-LOCAL points, posed now by <paramref name="pose"/>; re-posed each tick by <see cref="PoseFrameTrajectories"/>.</summary>
        public void RegisterFrameTrajectory(Vector3[] local, int key, Fdp.Core.Entity frame, in Fdp.Toolkit.Terrain.FramePose pose, byte[]? traversals = null, byte[]? surfaces = null)
        {
            var world = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++) world[i] = pose.ToWorld(local[i]);
            lock (_lock)
            {
                RegisterTrajectoryWithKey(world, key, traversals, surfaces);
                _frameLocal[key] = (frame, (Vector3[])local.Clone());
            }
        }

        /// <summary>⭐ CE-3620 — true when trajectory <paramref name="id"/> is a path on a moving building (and which).</summary>
        public bool IsFrameTrajectory(int id, out Fdp.Core.Entity frame)
        {
            lock (_lock)
            {
                if (_frameLocal.TryGetValue(id, out var f)) { frame = f.Frame; return true; }
                frame = default; return false;
            }
        }

        /// <summary>⭐ CE-3796 — a path on a moving building: the building and its FRAME-LOCAL points (index-aligned with the trajectory's waypoints; ⛔ read
        /// only). The door passage reads a frame's doors in the frame's own coordinates, where they stand still.</summary>
        public bool TryGetFramePath(int id, out Fdp.Core.Entity frame, out Vector3[] local)
        {
            lock (_lock)
            {
                if (_frameLocal.TryGetValue(id, out var f)) { frame = f.Frame; local = f.Local; return true; }
                frame = default; local = System.Array.Empty<Vector3>(); return false;
            }
        }

        /// <summary>
        /// ⭐ CE-3620 — every frame path's world waypoints from its frame's pose THIS tick (positions, in place: no allocation; a linear path has no tangents). A path whose frame
        /// is not in <paramref name="frames"/> keeps its last pose.
        /// </summary>
        public void PoseFrameTrajectories(Fdp.Toolkit.Terrain.FramePoses? frames)
        {
            if (frames == null || frames.Count == 0) return;
            lock (_lock)
            {
                if (_frameLocal.Count == 0) return;
                foreach (var kv in _frameLocal)
                {
                    int fi = frames.IndexOf(kv.Value.Frame);
                    if (fi < 0 || !_trajectories.TryGetValue(kv.Key, out var t) || !t.Waypoints.IsCreated) continue;
                    ref readonly var pose = ref frames[fi];
                    var local = kv.Value.Local;
                    int n = Math.Min(local.Length, t.Waypoints.Length);
                    for (int i = 0; i < n; i++)
                    {
                        var w = t.Waypoints[i];
                        w.Position = pose.ToWorld(local[i]);
                        t.Waypoints[i] = w;
                    }
                }
            }
        }

        public bool RemoveTrajectory(int id)
        {
            lock (_lock)
            {
                _frameLocal.Remove(id);   // ⭐ CE-3620
                if (_trajectories.TryGetValue(id, out var traj))
                {
                    if (traj.Waypoints.IsCreated)
                        traj.Waypoints.Dispose();
                    
                    return _trajectories.Remove(id);
                }
                return false;
            }
        }
        
        /// <summary>
        /// Get total number of registered trajectories.
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _trajectories.Count;
                }
            }
        }
        
        public void Clear()
        {
            lock (_lock)
            {
                foreach (var traj in _trajectories.Values)
                {
                    if (traj.Waypoints.IsCreated)
                        traj.Waypoints.Dispose();
                }
                _trajectories.Clear();
                _nextId = 1;
                _frameLocal.Clear();   // ⭐ CE-3620
            }
        }

        /// <summary>
        /// Cleanup all trajectories (call on shutdown).
        /// </summary>
        public void Dispose()
        {
            lock (_lock)
            {
                foreach (var traj in _trajectories.Values)
                {
                    if (traj.Waypoints.IsCreated)
                        traj.Waypoints.Dispose();
                }
                _trajectories.Clear();
            }
        }
    }
}
