using System;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;

using NavMode   = Fdp.Toolkit.Navigation.NavigationMode;
using NavResult = Fdp.Toolkit.Navigation.NavigationResult;

namespace CarKinem.Systems
{
    /// <summary>
    /// Muscle-layer authority for navigation completion.
    /// Writes <see cref="NavigationStatus"/> each kinematics tick based on the current
    /// entity position relative to the active <see cref="NavigationIntent"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This system is the CQRS <em>status writer</em> for the navigation contract
    /// (MOD1-P1T4).  It has no knowledge of what the entity <em>is</em> — it only
    /// knows position, velocity, and the current navigation intent.
    /// </para>
    /// <para>
    /// <b>Algorithm per entity per tick:</b>
    /// <list type="number">
    ///   <item>If <c>intent.Mode == NavigationMode.None</c> → skip (no active command).</item>
    ///   <item>If <c>status.IntentId != intent.IntentId</c> → new command: reset status to
    ///     InProgress and clear <see cref="FrustrationTicks"/> to zero.</item>
    ///   <item>Check Cartesian distance from current XY position to
    ///     <c>intent.FinalDestination</c>. If within <c>ArrivalRadius</c> → write Arrived.</item>
    ///   <item>Else if <c>SimVelocity.Linear.Length() &lt; FrustrationSpeedThreshold</c> for
    ///     more than <see cref="FrustrationTickLimit"/> consecutive ticks → write FailedBlocked.</item>
    ///   <item>Else keep InProgress.</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Memory note:</b> the frustration counter is stored in the <see cref="FrustrationTicks"/>
    /// ECS component on each entity.  This avoids the dictionary-based memory leak from the
    /// previous implementation — the counter is automatically reclaimed when the entity is
    /// destroyed (MOD1-BATCH-02 CT-MOD1-A).
    /// </para>
    /// <para>
    /// <b>No geo conversion:</b> all distance checks are Cartesian — the same coordinate
    /// space as <see cref="NavigationIntent.FinalDestination"/>.
    /// </para>
    /// </remarks>
    [UpdateInPhase(SystemPhase.Simulation)]
    // [UpdateAfter(typeof(CarKinematicsSystem))] -- ordering maintained by array position in GroundKinematicsModule.
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class NavigationExecutionSystem : IEcsModuleSystem
    {
        // ── Constants ──────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Speed threshold (m/s) below which a vehicle is considered stuck.
        /// Compared against <c>SimVelocity.Linear.Length()</c>.
        /// </summary>
        public const float FrustrationSpeedThreshold = 0.2f;

        /// <summary>
        /// Number of consecutive ticks below <see cref="FrustrationSpeedThreshold"/> before
        /// the result is set to <see cref="NavigationResult.FailedBlocked"/>.
        /// At 60 Hz: 120 ticks ≈ 2 seconds.
        /// </summary>
        public const int FrustrationTickLimit = 120;

        /// <summary>
        /// ⭐⭐ <c>CE-11057</c> — the SECONDS below the speed rule before a frustration episode (replan, else <see cref="NavigationResult.FailedBlocked"/>):
        /// the design's "0.2 m/s / 2 s speed rule" (Navigation v2, N2), placed half a 60 Hz frame past <see cref="FrustrationTickLimit"/> ÷ 60 so a fixed
        /// 1/60 s step still trips on the same frame it always did (121). ⛔ Before, the guard counted FRAMES: at a live step of ~7.5 ms, 120 frames were
        /// 0.9 s — 📌 <c>fl-napalm-strike</c> live: the Late Man, squeezing past a parked car at ~0.2–0.4 m/s, was failed Blocked at 57 s and stood there
        /// for good; the fixed-step run gave him his 2 s and he slid past.
        /// </summary>
        public const float FrustrationLimitSeconds = (FrustrationTickLimit + 0.5f) / 60f;

        /// <summary>
        /// ⭐ <c>CE-5040</c> (terrain, mf-clear-lane-and-cross) — the speed under which a move counts as frustrated: <see cref="FrustrationSpeedThreshold"/>, or half the
        /// move's own <see cref="NavigationIntent.TargetSpeed"/> when that is lower. 📌 An engineer ordered to walk at detector pace (0.2 m/s, ReconMinefield) moved at
        /// ~0.19 m/s, under the fixed 0.2 m/s threshold every tick ⇒ FailedBlocked after 0.29 m, and his sweep waited on the failed move for good. A body that is
        /// truly stopped still fails at any commanded speed; every mover commanded at 0.4 m/s or more keeps the old threshold.
        /// </summary>
        public static float FrustrationSpeedFor(in NavigationIntent intent)
            => intent.TargetSpeed > 0f ? MathF.Min(FrustrationSpeedThreshold, intent.TargetSpeed * 0.5f) : FrustrationSpeedThreshold;

        /// <summary>
        /// ⭐ <c>CE-2304</c> — the path progress (metres) a walking move must gain within <see cref="NoProgressLimitSeconds"/>.
        /// A man crawling prone still gains it in about a second.
        /// </summary>
        public const float NoProgressMinGainM = 0.25f;

        /// <summary>
        /// ⭐ <c>CE-2304</c> — seconds without <see cref="NoProgressMinGainM"/> of progress before a move that is MOVING but getting
        /// nowhere counts as a frustration episode (replan, or <see cref="NavigationResult.FailedBlocked"/>).
        /// </summary>
        public const float NoProgressLimitSeconds = 4f;

        /// <summary>
        /// ⭐ <c>CE-5049</c> — sim seconds without progress up to which a HULL still turning onto its path is not stalled. A STARTER value: three
        /// times <see cref="NoProgressLimitSeconds"/>, because a hull that has not come onto its path in three windows is not turning onto it; it
        /// exists so a hull circling a point it cannot reach still fails. ⚠ Not measured against a real U-turn (the row's M1 was still turning at 4.2 s).
        /// </summary>
        public const float TurningExemptionLimitSeconds = 12f;

        /// <summary>⭐ <c>CE-5049</c> — a hull is TURNING onto its path while the cosine between its heading and the path's tangent is below this (more than about 45° off).</summary>
        public const float TurningOntoPathCos = 0.7f;

        /// <summary>
        /// ⭐⭐ <c>CE-11076</c> — a point move WAITING for its path (no trajectory yet, standing) is not frustrated: it re-asks the solver every this many
        /// sim seconds — the request/reply contract's own timeout. 📌 <c>stechovice-battle</c> live: the solver's runs timed out (the host DISCARDS an
        /// abandoned run's answers, CE-3066) and its circuit opened for 10 s at a time, so a move asked once never heard back and the 2 s speed rule
        /// failed it <see cref="NavigationResult.FailedBlocked"/> with nothing in its way.
        /// </summary>
        public const float PathRetrySeconds = 3f;

        /// <summary>⭐ <c>CE-11076</c> — sim seconds a point move may wait for a path answer before it fails (<see cref="NavigationResult.FailedUnreachable"/>,
        /// logged as no answer): longer than the host's 10 s circuit break, so one outage never fails a move.</summary>
        public const float PathWaitLimitSeconds = 30f;

        /// <summary>⭐ <c>CE-11076</c> — a move that FAILED unreachable re-plans on a navmesh change (CE-4674) at most once per this many sim seconds.
        /// 📐 Live on stechovice-battle the overlay bake changed the mesh all the time: 42 of 97 unreachable requests were these re-plans, each an A*
        /// to its cap (80–270 ms), several a second for one move.</summary>
        public const float UnreachableReplanIntervalSeconds = 5f;

        /// <summary>⭐ <c>CE-11076</c> — a point move with no path yet: the bridge holds it (mode None, speed 0, no trajectory) until the solver answers.
        /// ⛔ Not a crowd agent (the crowd moves it, not a path).</summary>
        public static bool AwaitingPath(EntityRepository repo, Entity entity, in NavigationIntent intent)
        {
            if (intent.Mode != NavMode.PathToPoint || !repo.HasComponent<NavState>(entity)) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.CrowdAgent>() && repo.HasComponent<Fdp.Toolkit.Navigation.CrowdAgent>(entity)) return false;
            ref readonly var nav = ref repo.GetComponentRO<NavState>(entity);
            return nav.Mode == KinematicsMode.None && nav.TrajectoryId == 0;
        }

        // ── ⭐ CE-4391 S-3 (UTM §8.1 P3-b) — the stale-path check ─────────────────────────────────────────────

        private readonly CarKinem.Trajectory.TrajectoryPoolManager? _pool;

        /// <param name="trajectoryPool">The pool the solver registers paths in. With it the system replans a path whose tiles a rebake changed (P3-b); without, it behaves as before.</param>
        public NavigationExecutionSystem(CarKinem.Trajectory.TrajectoryPoolManager? trajectoryPool = null) => _pool = trajectoryPool;

        /// <summary>⭐ CE-11076 — path requests this system re-sent because a point move heard no answer (rails / diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of path re-asks, only incremented and exposed as a property")]
        public long PathRetries { get; private set; }

        /// <summary>Paths this system asked to replan because a tile they cross changed (rails / diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of tile replans, only incremented and exposed as a property")]
        public long TileReplans { get; private set; }

        /// <summary>How far apart (as a share of the tile edge) a path is sampled for the tiles it crosses: a quarter tile, so no tile it passes through is skipped.</summary>
        public const float TileSampleShare = 0.25f;

        /// <summary>⭐ CE-4674 — failed (unreachable) moves this system re-planned because the navmesh changed after they failed (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter (rails)")]
        public long MeshReplans { get; private set; }

        /// <summary>
        /// ⭐ True when a tile of <paramref name="traj"/>'s REMAINING path (from <paramref name="progress"/>) has a version newer than <paramref name="sinceSequence"/>, i.e. a rebake changed
        /// it after the path was planned. Samples the polyline every <see cref="TileSampleShare"/> of a tile. Zero allocation.
        /// </summary>
        public static bool CrossesChangedTile(in CarKinem.Trajectory.CustomTrajectory traj, float progress, INavmeshTileVersions tiles, uint sinceSequence)
        {
            if (sinceSequence >= tiles.ChangeSequence) return false;
            // ⭐ CE-5096 — a sparse terrain has two grids (the fine one and the coarse outer's): a changed tile of either under the path makes it stale
            return CrossesChangedTile(in traj, progress, tiles, sinceSequence, coarse: false) || CrossesChangedTile(in traj, progress, tiles, sinceSequence, coarse: true);
        }

        private static bool CrossesChangedTile(in CarKinem.Trajectory.CustomTrajectory traj, float progress, INavmeshTileVersions tiles, uint sinceSequence, bool coarse)
        {
            float metres = coarse ? tiles.CoarseTileMetres : tiles.TileMetres;
            if (metres <= 0f) return false;
            int n = traj.Waypoints.Length;
            if (n < 2) return false;
            float step = metres * TileSampleShare;
            int i0 = 0;
            while (i0 + 1 < n && traj.Waypoints[i0 + 1].CumulativeDistance < progress) i0++;   // the segment holding the progress
            for (int i = i0; i + 1 < n; i++)
            {
                var a = traj.Waypoints[i].Position; var b = traj.Waypoints[i + 1].Position;
                float len = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
                int k = Math.Max(1, (int)MathF.Ceiling(len / step));
                for (int s = (i == i0 ? 0 : 1); s <= k; s++)
                {
                    float t = (float)s / k;
                    int tx = (int)MathF.Floor((a.X + (b.X - a.X) * t) / metres), tz = (int)MathF.Floor((a.Y + (b.Y - a.Y) * t) / metres);
                    if ((coarse ? tiles.CoarseTileVersion(tx, tz) : tiles.TileVersion(tx, tz)) > sinceSequence) return true;
                }
            }
            return false;
        }

        // ── OnUpdate ───────────────────────────────────────────────────────────────────────────

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            // No frustration accumulates on a paused/frozen frame: the system is not called on one.
            // ⭐ CE-3293 S5 (R-3036 rule 8) — no hand pause gate: [TickMode(WhenTimeAdvances)] keeps this system off a frame that does not advance

            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(NavigationExecutionSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            // ⭐ CE-4391 S-3 — the navmesh's tile change sequence, read ONCE a frame (0 = no tile versions / none changed ever: the check below never runs)
            var tileVersions = _pool != null && repo.HasSingletonManaged<INavmeshProvider>() ? repo.GetSingletonManaged<INavmeshProvider>() as INavmeshTileVersions : null;
            uint tileSequence = tileVersions?.ChangeSequence ?? 0u;
            bool corridorRegistered = tileSequence != 0 && repo.IsComponentTypeRegistered<NavigationCorridorMuscle>();

            var query = repo.Query()
                .With<NavigationIntent>()
                .With<NavigationStatus>()
                .With<FrustrationTicks>()
                .With<SimTransform>()
                .With<SimVelocity>()
                .Build();

            foreach (var entity in query)
            {
                var intent = repo.GetComponent<NavigationIntent>(entity);

                // ── Skip inactive intents ──────────────────────────────────────────────────────
                if (intent.Mode == NavMode.None)
                    continue;

                var status      = repo.GetComponent<NavigationStatus>(entity);
                var frustration = repo.GetComponent<FrustrationTicks>(entity);
                var tf          = repo.GetComponent<SimTransform>(entity);
                var vel         = repo.GetComponent<SimVelocity>(entity);

                // ── Mirror ProgressS from NavState (PACK-N002) ───────────────────────────────
                // Cache NavState.ProgressS once per entity tick so Brain-only nodes can read
                // route progress via the NavigationStatus CQRS feedback channel without querying
                // NavState directly (CQRS boundary — DESIGN.md §1.B).
                float progressAtThisTick = 0f;
                if (repo.HasComponent<NavState>(entity))
                    progressAtThisTick = repo.GetComponent<NavState>(entity).ProgressS;
                status.ProgressS = progressAtThisTick;

                // ── New command detection: reset status and frustration counter ────────────────
                // Round-trip latency note (TD-12): FollowRouteExecutor increments IntentId on
                // the Brain side to signal a loop reset.  This system (Muscle side) detects the
                // mismatch here on the NEXT tick and resets NavigationStatus to InProgress.
                // FollowRouteExecutor therefore always observes at least one tick of InProgress
                // before the new lap can produce an Arrived result. This is intentional and
                // ensures the executor never mistakes the previous lap's Arrived for a new one.
                // ⭐ CE-2304 — a RE-SENT move (a new IntentId, the same point, the path still being walked) is the SAME move: it takes
                //   the new id and keeps its stuck counts. 📌 Live in sq-defend-house the brain re-sent each post move ~2×/s; every
                //   re-send restarted the count, so no watchdog ever reached its limit and the move stayed InProgress for good.
                if (status.IntentId != intent.IntentId && status.Result == NavResult.InProgress
                    && repo.HasComponent<NavState>(entity) && IsResentMove(repo, entity, in intent, in repo.GetComponentRO<NavState>(entity)))
                {
                    status.IntentId = intent.IntentId;
                    repo.SetComponent(entity, status);
                }

                if (status.IntentId != intent.IntentId)
                {
                    status = new NavigationStatus
                    {
                        IntentId  = intent.IntentId,
                        Result    = NavResult.InProgress,
                        ProgressS = progressAtThisTick,
                    };
                    repo.SetComponent(entity, status);

                    frustration = new FrustrationTicks();
                    repo.SetComponent(entity, frustration);

                    repo.Bus.Publish(new MoveStartedEvent
                    {
                        RouteHandle = intent.RouteHandle,
                    });
                    frustration.MoveStartedFired = 1;
                    repo.SetComponent(entity, frustration);
                }

                // ── Skip entities already at a terminal result ────────────────────────────────
                // Once Arrived or a hard failure is written, do not mutate status further
                // until the Brain issues a new intent (increments IntentId).
                if (status.Result != NavResult.InProgress)
                {
                    // ⭐ CE-11076 — the re-plan below waits out its interval (sim time, so a stepped run agrees)
                    if (frustration.UnreachableReplanCooldown > 0f && status.Result == NavResult.FailedUnreachable)
                    {
                        frustration.UnreachableReplanCooldown = MathF.Max(0f, frustration.UnreachableReplanCooldown - deltaTime);
                        repo.SetComponent(entity, frustration);
                    }
                    // ⭐ CE-4674 (HANDOFF_Coordinator_To_Backend_Path_Retry; CE-5039's second half) — a move that FAILED because its target was unreachable
                    //   re-plans ONCE when the navmesh changes after it failed (a breach, a building made enterable, an overlay bake): the tile change
                    //   sequence it failed at (NavmeshVersionObserved, set by the failure) is older than the mesh's. Not on a timer; a still-unreachable
                    //   target fails again at the new sequence and says so (P1) — one re-plan per mesh version, never a storm.
                    if (status.Result == NavResult.FailedUnreachable && intent.Mode == NavMode.PathToPoint && tileSequence != 0
                        && status.NavmeshVersionObserved < tileSequence && frustration.UnreachableReplanCooldown <= 0f)
                    {
                        frustration.UnreachableReplanCooldown = UnreachableReplanIntervalSeconds;
                        frustration.PathWaitSeconds = 0f;
                        repo.SetComponent(entity, frustration);
                        status.NavmeshVersionObserved = tileSequence;
                        RequestReplan(repo, entity, in intent, ref status, tf.Position);
                        MeshReplans++;
                    }
                    continue;
                }

                // ── Arrival check ─────────────────────────────────────────────────────────────────
                // Trust NavState.HasArrived whenever NavState is present (set by CarKinematicsSystem).
                // Fallback to Cartesian check only for entities without NavState.
                bool arrived;
                if (repo.HasComponent<NavState>(entity))
                {
                    var nav = repo.GetComponent<NavState>(entity);
                    arrived = nav.HasArrived != 0;
                    // ⭐ CE-167 (re-check, `2026-11-19`) — a POINT move issued to where the body already STANDS has arrived. 📌 hill-attack: a tank
                    //   3.9 m from its baseline slot (radius 5) got a move there; the drive never started, so the kinematics never latched
                    //   HasArrived, and the speed watchdog failed it as blocked 10 ticks later ⇒ the platoon waited on it for good. Only a body
                    //   standing still (the watchdog's own speed test) and only to the resolved point (the door's near side, the surface Z).
                    if (!arrived && (intent.Mode == NavMode.PathToPoint || intent.Mode == NavMode.DirectPoint)
                        && vel.Linear.Length() < FrustrationSpeedThreshold)
                    {
                        var to = NavigationDestination.Of(repo, entity, intent);
                        arrived = Vector2.Distance(new Vector2(tf.Position.X, tf.Position.Y), new Vector2(to.X, to.Y)) <= intent.ArrivalRadius
                            // ⭐ CE-3947 — and on the point's LEVEL: 📐 nav-turn-into-ramp — a car held against a wall on the ground OVER an underground deck,
                            //   1.2 m from its end on the map, was "arrived"; off its level, standing still is the stall guard's (a replan from here)
                            && Fdp.Toolkit.World.Levels.Same(Fdp.Toolkit.World.WorldQuery.Of(repo), tf.Position, to);
                    }
                }
                else
                {
                    var pos2D = new Vector2(tf.Position.X, tf.Position.Y);
                    // Arrival check is 2D-projected (§0.2): project the 3D destination to XY.
                    var goal = NavigationDestination.Of(repo, entity, intent);   // ⭐ CE-16000 — a goal in a vehicle's frame, a door's side
                    var destXY = new Vector2(goal.X, goal.Y);
                    float dist = Vector2.Distance(pos2D, destXY);
                    arrived = dist <= intent.ArrivalRadius;
                }

                if (arrived)
                {
                    status.Result = NavResult.Arrived;
                    repo.SetComponent(entity, status);

                    repo.Bus.Publish(new MoveCompletedEvent
                    {
                        Target      = entity,
                        Reason      = NavResult.Arrived,
                        RouteHandle = intent.RouteHandle,
                    });

                    frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                    repo.SetComponent(entity, frustration);
                    continue;
                }

                // ── ⭐ CE-4391 S-3 (P3-b) — a path whose tiles a rebake changed is replanned (the ONE replan, RequestReplan) ──────
                //   One integer compare per moving entity a frame; the path is walked only when the sequence moved past the one it was planned (or last checked) at.
                if (corridorRegistered && intent.Mode == NavMode.PathToPoint && repo.HasComponent<NavigationCorridorMuscle>(entity))
                {
                    ref readonly var corridor = ref repo.GetComponentRO<NavigationCorridorMuscle>(entity);
                    if (corridor.TileSequence != 0 && corridor.TileSequence < tileSequence)
                    {
                        uint planned = corridor.TileSequence;
                        repo.GetComponentRW<NavigationCorridorMuscle>(entity).TileSequence = tileSequence;   // judged for this sequence: not again until it moves
                        if (repo.HasComponent<NavState>(entity) && _pool!.TryGetTrajectory(repo.GetComponentRO<NavState>(entity).TrajectoryId, out var path)
                            && CrossesChangedTile(in path, progressAtThisTick, tileVersions!, planned))
                        {
                            RequestReplan(repo, entity, in intent, ref status, tf.Position);
                            TileReplans++;
                            continue;
                        }
                    }
                }

                // ── ⭐⭐ CE-11076 — waiting for the FIRST path is not frustration: re-ask on the request/reply timeout, give up late ─────────
                if (AwaitingPath(repo, entity, in intent))
                {
                    float waited = frustration.PathWaitSeconds;
                    frustration.PathWaitSeconds = waited + deltaTime;
                    frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                    frustration.NoProgressSeconds = 0f;
                    if (frustration.PathWaitSeconds >= PathWaitLimitSeconds)
                    {
                        frustration.PathWaitSeconds = 0f;
                        repo.SetComponent(entity, frustration);
                        FailNoPathAnswer(repo, entity, in intent, ref status, tileSequence, waited + deltaTime);
                        continue;
                    }
                    if ((int)(frustration.PathWaitSeconds / PathRetrySeconds) > (int)(waited / PathRetrySeconds))
                    {
                        PathRetries++;
                        repo.Bus.Publish(PathRequests.FromIntent(repo, entity, in intent, tf.Position));   // ⭐ CE-2581 — the same move ⇒ the same id
                    }
                    repo.SetComponent(entity, frustration);
                    repo.SetComponent(entity, status);   // ProgressS persisted, as on the steady-state path
                    continue;
                }
                if (frustration.PathWaitSeconds != 0f) { frustration.PathWaitSeconds = 0f; repo.SetComponent(entity, frustration); }

                // ── Frustration guard ─────────────────────────────────────────────────────────
                // ⭐ Buildings 5d-3 — a DELIBERATE hold (NavState.IsBlocked: waiting at a door it is opening) is not being
                //   stuck: it neither counts toward a replan nor raises MoveBlockedEvent. The count restarts when it ends.
                // ⭐ CE-3286 (R-3025) — nor is a hull BACKING OUT of a wall (HullRecovery): the recovery is this watchdog's remedy, not stuck.
                // ⭐ CE-9019 — nor is a body SUMO drives (KinematicsMode.Traffic): standing in SUMO's queue (a red light, a breakdown ahead) is SUMO's
                //   to resolve; a shadow that is really gone ends the mode itself (TrafficShadowFollowSystem). 📌 cv-blocked-road (traced): FailedBlocked
                //   6 s behind a broken truck with the shadow still driving — and every re-issue then lost the new shadow.
                if (repo.HasComponent<NavState>(entity) && (repo.GetComponent<NavState>(entity).IsBlocked != 0 || repo.GetComponent<NavState>(entity).Mode == KinematicsMode.Traffic)
                    || frustration.RecoverDir != 0 || frustration.YieldingToAnimal != 0 && !HasTriedItAll(in frustration)   // ⭐ CE-3457 — standing for an animal in the way
                    || OnACrossing(repo, entity)   // ⭐ CE-3721 (DESIGN_Link_Traversal §5) — climbing a ladder / a trench wall is the move going on, not stuck
                    || Fdp.Toolkit.Combat.Effects.IsDown(repo, entity))   // ⭐ CE-3810 — knocked down or stunned he lies still (the walker's own gate): waiting for him to get up is not stuck
                {
                    if (frustration.Ticks != 0 || frustration.NoProgressSeconds != 0f)
                    {
                        frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                        frustration.NoProgressSeconds = 0f;
                        frustration.BestProgressS = progressAtThisTick;
                        repo.SetComponent(entity, frustration);
                    }
                    repo.SetComponent(entity, status);   // ProgressS persisted, as on the steady-state path
                    continue;
                }

                float speed = vel.Linear.Length();
                bool stalled = Stalled(repo, entity, ref frustration, progressAtThisTick, deltaTime);   // ⭐ CE-2304

                if (speed < FrustrationSpeedFor(in intent) || stalled)
                {
                    frustration.Ticks++;
                    frustration.SlowSeconds += deltaTime;   // ⭐ CE-11057 — the decision is in sim seconds, not frames
                    frustration.ElapsedSinceFirstReplan += deltaTime;
                    repo.SetComponent(entity, frustration);

                    if (frustration.SlowSeconds > FrustrationLimitSeconds || stalled)
                    {
                        // ⭐ CE-2304 — the episode is spent either way: the no-progress window starts again from here
                        frustration.NoProgressSeconds = 0f;
                        frustration.BestProgressS = progressAtThisTick;

                        // §3.4 — allowed by the intent, within the replan and time budgets (one test, shared with the door passage system)
                        if (CanReplan(in intent, in status, frustration.ElapsedSinceFirstReplan))
                        {
                            // ── Internal Muscle replan ─────────────────────────────────────────
                            RequestReplan(repo, entity, in intent, ref status, tf.Position);

                            // Throttle MoveBlockedEvent to once per frustration episode.
                            if (frustration.BlockedEventFired == 0)
                            {
                                repo.Bus.Publish(new MoveBlockedEvent
                                {
                                    Target = entity,
                                });
                                frustration.BlockedEventFired = 1;
                            }

                            frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                            repo.SetComponent(entity, frustration);
                            continue;
                        }
                        else
                        {
                            // ── Hard failure: replan budget exhausted or not allowed ────────────
                            FailBlocked(repo, entity, in intent, ref status);

                            frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                            repo.SetComponent(entity, frustration);
                            continue;
                        }
                    }
                }
                else
                {
                    // Vehicle is moving — reset frustration counter. ⭐ CE-2304 — written every tick: the no-progress window moved
                    frustration.Ticks = 0; frustration.SlowSeconds = 0f;
                    repo.SetComponent(entity, frustration);
                }

                // ── Keep InProgress and persist ProgressS ────────────────────────────────────
                // Unconditional write ensures ProgressS is always persisted on the steady-state
                // InProgress path (no continue above was taken).
                if (status.Result != NavResult.InProgress)
                    status.Result = NavResult.InProgress;
                repo.SetComponent(entity, status);
            }
        }
        /// <summary>⭐ <c>CE-2304</c> — how close (metres, horizontally) a re-sent move's point must be to the walked path's end to be the same move.</summary>
        public const float ResentMoveToleranceM = 0.25f;

        /// <summary>
        /// ⭐ <c>CE-2304</c> — is <paramref name="intent"/> a RE-SEND of the move <paramref name="nav"/> is already walking: a path-to-point
        /// to the same point (<see cref="ResentMoveToleranceM"/> across, within a storey) while the path is followed and not yet arrived?
        /// The one test the intent bridge (keep the path, ask no new one) and this watchdog (keep the counts) share.
        /// ⭐ <c>Q94 C</c> — compared at the RESOLVED point (<see cref="NavigationDestination.Of"/>), the one the path was planned to:
        /// a door move names the door's centre but walks to its near side, and an on-surface move's Z is resolved too.
        /// </summary>
        public static bool IsResentMove(ISimulationView view, Entity mover, in NavigationIntent intent, in NavState nav)
        {
            if (intent.Mode != NavMode.PathToPoint || nav.Mode != KinematicsMode.CustomTrajectory || nav.HasArrived != 0 || nav.TargetSpeed <= 0f)
                return false;
            var to = NavigationDestination.Of(view, mover, intent);
            return Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y)) <= ResentMoveToleranceM
                   && MathF.Abs(to.Z - nav.FinalDestination.Z) <= 1f;
        }

        /// <summary>
        /// ⭐ <c>CE-2304</c> — is this move MOVING BUT GETTING NOWHERE? A body on a path (<see cref="KinematicsMode.CustomTrajectory"/>,
        /// asked to move) that has not gained <see cref="NoProgressMinGainM"/> of path progress in <see cref="NoProgressLimitSeconds"/>.
        /// The speed watchdog cannot see it: 📌 seven men pressed in two small rooms kept walking at ~0.4 m/s with their progress flat,
        /// <c>InProgress</c> for good. A new path (progress back below the best) restarts the window.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-3721</c> — a man carrying a <see cref="Fdp.Toolkit.Navigation.LinkTraversal"/> (a climb, a ladder, a vault) gains no path progress while he
        /// climbs: the crossing is the move going on. 📌 <c>lt-ladder-roof</c>: a 6 m ladder at 0.5 m/s is 12 s with no progress ⇒ the 4 s rule failed the move
        /// Blocked mid-ladder, the walker carried him to the roof anyway and his brain, idle where it failed, walked him back down 20 s later.
        /// </summary>
        private static bool OnACrossing(EntityRepository repo, Entity entity)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity);

        /// <summary>
        /// ⭐ <c>CE-5049</c> — is this a HULL turning onto its path (a turn-around gains no path progress: the turn is the move going on)? Persons and
        /// animals never (their rule is CE-2304's). ⚠ No trajectory pool ⇒ no exemption. Reads the body's own components only.
        /// </summary>
        private bool TurningOntoPath(EntityRepository repo, Entity entity, in NavState nav, float progress)
        {
            if (_pool is null || !repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(entity)) return false;
            var cls = repo.GetComponentRO<VehicleParams>(entity).Class;
            if (cls == VehicleClass.Pedestrian || cls == VehicleClass.Quadruped || !_pool.TryGetTrajectory(nav.TrajectoryId, out _)) return false;

            var forward = Vector3.Transform(Vector3.UnitX, repo.GetComponentRO<SimTransform>(entity).Rotation);
            var heading = new Vector2(forward.X, forward.Y);
            var (_, tangent, _) = _pool.SampleTrajectory(nav.TrajectoryId, progress);
            float length = heading.Length() * tangent.Length();
            return length > 0f && Vector2.Dot(heading, tangent) < TurningOntoPathCos * length;
        }

        private bool Stalled(EntityRepository repo, Entity entity, ref FrustrationTicks frustration, float progress, float deltaTime)
        {
            if (!repo.HasComponent<NavState>(entity)) return false;
            ref readonly var nav = ref repo.GetComponentRO<NavState>(entity);
            if (nav.Mode != KinematicsMode.CustomTrajectory || nav.TargetSpeed <= 0f || nav.HasArrived != 0) return false;

            if (progress >= frustration.BestProgressS + NoProgressMinGainM || progress < frustration.BestProgressS)
            {
                frustration.BestProgressS = progress;
                frustration.NoProgressSeconds = 0f;
                return false;
            }
            frustration.NoProgressSeconds += deltaTime;
            if (frustration.NoProgressSeconds < NoProgressLimitSeconds) return false;
            // ⭐ CE-5049 — looked at only once the window has run out, so a moving body pays nothing for it
            return frustration.NoProgressSeconds >= TurningExemptionLimitSeconds || !TurningOntoPath(repo, entity, in nav, progress);
        }

        /// <summary>
        /// ⭐ May <paramref name="entity"/>'s move be replanned now? Its intent allows replans, the replan budget is not spent and
        /// the time budget not exceeded (§3.4). The frustration watchdog and the door passage system (5d-4) ask the same question.
        /// </summary>
        public static bool CanReplan(in NavigationIntent intent, in NavigationStatus status, float elapsedSinceFirstReplan)
        {
            byte effectiveMax = intent.MaxReplans != 0 ? intent.MaxReplans : NavigationConstants.DefaultMaxReplans;
            bool allowReplan = (intent.Flags & (1 << NavigationConstants.FlagBitAllowReplan)) != 0;
            bool timeBudgetExceeded = intent.ReplanTimeBudget > 0f && elapsedSinceFirstReplan >= intent.ReplanTimeBudget;
            return allowReplan && status.ReplanCount < effectiveMax && !timeBudgetExceeded;
        }

        /// <summary>
        /// ⭐ THE Muscle-side replan: a new path request from <paramref name="from"/> to the intent's destination, the
        /// <see cref="PathReplannedEvent"/> (and the auto path-details refresh when the intent asks for it). One implementation for the
        /// frustration watchdog and the door passage system (5d-4: a door ahead was locked).
        /// </summary>
        public static void RequestReplan(EntityRepository repo, Entity entity, in NavigationIntent intent, ref NavigationStatus status, Vector3 from)
        {
            status.ReplanCount++;
            status.Result = NavResult.InProgress;
            repo.SetComponent(entity, status);

            // ⭐ CE-3128 — the same request the first plan made (PathRequests.FromIntent): the order's backend, layer and road
            //   use. ⛔ Before, this was built by hand and dropped BackendForce and the intent's layer mask (it passed 0 — the
            //   entity's own layer, CE-3025 — which FromIntent still yields when the intent asks for none).
            repo.Bus.Publish(Fdp.Toolkit.Navigation.PathRequests.FromIntent(repo, entity, in intent, from));   // ⭐ CE-2581 — the id names the move (was the replan count)

            repo.Bus.Publish(new PathReplannedEvent
            {
                Target      = entity,
                RouteHandle = intent.RouteHandle,
                ReplanCount = (byte)status.ReplanCount,
            });

            if ((intent.Flags & (1 << NavigationConstants.FlagBitAutoSendPathOnReplan)) != 0)
            {
                repo.Bus.Publish(new NavigationPathDetailsResponseEvent
                {
                    Target        = entity,
                    RouteHandle   = intent.RouteHandle,
                    ReplanCount   = (byte)status.ReplanCount,
                    IsAutoRefresh = 1,
                });
            }
        }

        /// <summary>⭐ <c>CE-11076</c> — the solver never answered within <see cref="PathWaitLimitSeconds"/>: the move fails for want of a path
        /// (<see cref="NavResult.FailedUnreachable"/> — a new result value would change the wire enum), logged so the cause is in the log, and a
        /// later navmesh change re-plans it once (CE-4674) as any unreachable move.</summary>
        public static void FailNoPathAnswer(EntityRepository repo, Entity entity, in NavigationIntent intent, ref NavigationStatus status, uint tileSequence, float waited)
        {
            status.Result = NavResult.FailedUnreachable;
            status.NavmeshVersionObserved = tileSequence;
            repo.SetComponent(entity, status);
            Fdp.Core.Logging.FdpLog<NavigationExecutionSystem>.Warn(
                $"[Nav] entity #{entity.Index}: no path answer in {waited:F0} s (the solver timed out or is not running) — the move fails unreachable.");
            repo.Bus.Publish(new MoveCompletedEvent
            {
                Target      = entity,
                Reason      = NavResult.FailedUnreachable,
                RouteHandle = intent.RouteHandle,
            });
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — it gives way, has used up its tries to get round what holds it, and has stood this long (s) since: the move is blocked, and whoever ordered it learns so. 📌 drone's T119 note: the loaded
        /// ambulance stood 100 s, its move "in progress". ⛔ One that only waits (a queue, a barrier, a herd) has tried nothing and waits on.</summary>
        public const float GivesUpAfterSeconds = 5f;

        private static bool HasTriedItAll(in FrustrationTicks f)
            => f.Recoveries >= CarKinem.Controllers.HullRecovery.MaxRecoveries && (float)f.YieldingSeconds >= GivesUpAfterSeconds;

        /// <summary>⭐ The move cannot go on: <see cref="NavResult.FailedBlocked"/> and its <see cref="MoveCompletedEvent"/>.</summary>
        public static void FailBlocked(EntityRepository repo, Entity entity, in NavigationIntent intent, ref NavigationStatus status)
        {
            status.Result = NavResult.FailedBlocked;
            repo.SetComponent(entity, status);
            repo.Bus.Publish(new MoveCompletedEvent
            {
                Target      = entity,
                Reason      = NavResult.FailedBlocked,
                RouteHandle = intent.RouteHandle,
            });
        }
    }
}
