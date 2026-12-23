using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Physics;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Systems;
namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// Per-frame housekeeping for all live bullet entities.
    /// <para>
    /// <b>Execution phase:</b> <see cref="PostSimulationSystemGroup"/>, <b>after</b>
    /// <c>LinearKinematicsSystem</c> (which advances positions) and before
    /// <c>SpatialHashSystem</c> (which rebuilds the grid).
    /// </para>
    /// <para>
    /// <b>Execution order rationale (Phase 0 Adaptation):</b><br/>
    /// Bullet movement is delegated to <c>LinearKinematicsSystem</c> which runs
    /// <c>pos += vel * dt</c>.  BallisticsSystem must run <em>before</em> that, so:
    /// <list type="number">
    ///   <item>
    ///     The raycast segment <c>Start = PreviousPosition, End = SimTransform.Position</c>
    ///     covers exactly the distance traversed in the <em>previous</em> frame.
    ///   </item>
    ///   <item>
    ///     <c>PreviousPosition</c> is then updated to <c>SimTransform.Position</c> so the
    ///     next frame's segment picks up from the correct starting point.
    ///   </item>
    /// </list>
    /// Required ordering: BallisticsSystem → LinearKinematicsSystem → RaycastSolverSystem.
    /// </para>
    /// <para>
    /// <b>Capacity guard (DEBT-021 pattern):</b> The batch is never written beyond
    /// <see cref="PhysicsConstants.RaycastBatchCapacity"/>; excess bullets are silently
    /// skipped this frame (no crash, no exception).
    /// </para>
    /// <!-- [UpdateBefore(typeof(LinearKinematicsSystem))] — LinearKinematicsSystem is not yet
    ///      defined in a referenceable assembly (Phase 0). Attribute will be added once the class
    ///      is introduced. Ordering is maintained by the host application's registration order. -->
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    // [UpdateAfter(typeof(HitResolutionSystem))] — ordering maintained by array position in CombatModule.
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class BallisticsSystem : IEcsModuleSystem
    {
        /// <summary>⭐ <c>CE-4649</c> (bows BW-4) — at most this many rounds LIE (<see cref="WarheadRound.Landed"/>) on this node, oldest removed first. ⭐ For EVERY lying
        /// round (a stone, a grenade, a thrown blade, an arrow), not only arrows: before, nothing capped them.</summary>
        public const int LyingCap = 256;

        // ⭐ CE-4649 — the lying rounds, oldest first (an array and a count: no allocation, no LINQ — R-2084). Per node: the system runs once on the shooter's node.
        [Fdp.Core.WorldDerived("the landed rounds held for the lying cap, oldest first; reset at the world epoch; emptied, only the cleanup order changes")]
        private readonly Entity[] _lying = new Entity[LyingCap];
        [Fdp.Core.WorldDerived("the count of _lying (reset with it at the world epoch)")]
        private int _lyingCount;
        private int _worldEpoch;

        /// <summary>How many rounds this node holds as lying (the rail reads it).</summary>
        public int LyingCount => _lyingCount;

        /// <summary>
        /// ⭐ <c>CE-4649</c> (BW-4) — a round has just LANDED: remember it, and when that makes more than <see cref="LyingCap"/>, remove the OLDEST that still lies
        /// (entries whose round is gone — picked up, burst, expired — are dropped first, so the cap counts rounds that exist). ⛔ No allocation.
        /// </summary>
        public void NoteLying(EntityRepository repo, Entity round)
        {
            Fdp.Toolkit.Terrain.RestAboard.Mark(repo, round);   // ⭐ CE-3610 ③ — landed on a moving deck: it rides with it (the carry), never left in the air behind
            if (_lyingCount == LyingCap)
            {
                int w = 0;
                for (int i = 0; i < _lyingCount; i++)
                    if (StillLies(repo, _lying[i])) _lying[w++] = _lying[i];
                _lyingCount = w;
                if (_lyingCount == LyingCap)
                {
                    var oldest = _lying[0];
                    System.Array.Copy(_lying, 1, _lying, 0, LyingCap - 1);
                    _lyingCount = LyingCap - 1;
                    repo.DestroyEntity(oldest);   // StillLies ⇒ alive
                }
            }
            _lying[_lyingCount++] = round;
        }

        private static bool StillLies(EntityRepository repo, Entity e)
            => repo.IsAlive(e) && repo.HasComponent<BallisticProjectile>(e)
               && (repo.GetComponentRO<BallisticProjectile>(e).Warhead & WarheadRound.Landed) != 0;

        /// <summary>
        /// ⭐ <c>CE-4649</c> (BW-4) — a round whose look STICKS has stopped on a surface: it keeps its POSE — rotation = its flight direction (the shaft's +X along
        /// it), its point pushed a THIRD of its length into the surface along the flight — so every node's lying draw can show it stuck, not flat.
        /// </summary>
        internal static void Stick(EntityRepository repo, Entity round, in BallisticProjectile proj, System.Numerics.Vector3 flight)
        {
            if (flight.LengthSquared() < 1e-8f) return;
            var dir = System.Numerics.Vector3.Normalize(flight);
            float length = CombatTkb.VisualOf(repo, proj.Ammo)?.Length ?? 0.5f;
            ref var at = ref repo.GetComponentRW<SimTransform>(round);
            at.Position += dir * (length / 3f);
            at.Rotation = AlongX(dir);
        }

        /// <summary>The rotation that takes +X onto <paramref name="dir"/> (a unit vector), by the shortest turn.</summary>
        public static System.Numerics.Quaternion AlongX(System.Numerics.Vector3 dir)
        {
            float dot = System.Numerics.Vector3.Dot(System.Numerics.Vector3.UnitX, dir);
            if (dot > 0.99999f) return System.Numerics.Quaternion.Identity;
            if (dot < -0.99999f) return System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, MathF.PI);
            var axis = System.Numerics.Vector3.Normalize(System.Numerics.Vector3.Cross(System.Numerics.Vector3.UnitX, dir));
            return System.Numerics.Quaternion.CreateFromAxisAngle(axis, MathF.Acos(dot));
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _worldEpoch)) _lyingCount = 0;   // ⭐ R-4297 ② (CE-1980) — a world replacement (a reload reuses the handles, a restore) forgets the rounds it held as lying
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            // ⭐ CE-3293 S5 (R-3036 rule 8) — no hand pause gate: [TickMode(WhenTimeAdvances)] keeps this system off a frame that does not advance

            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(BallisticsSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            uint currentTick = repo.HasSingleton<GlobalTime>()
                ? (uint)repo.GetSingleton<GlobalTime>().FrameNumber
                : 0u;

            var cmd = view.GetCommandBuffer();

            // ⭐ CE-3064 — the unit grid the raycast solver uses; no grid or no NearMissEvent registered ⇒ no near-miss sensing.
            global::CarKinem.Spatial.SpatialHashGrid? nearMissGrid =
                repo.HasSingleton<global::CarKinem.Spatial.SpatialGridData>() && repo.Bus.IsRegistered<Events.NearMissEvent>()
                    ? repo.GetSingleton<global::CarKinem.Spatial.SpatialGridData>().Grid : null;

            // ⭐ R-217 — the world the rounds fly through; none ⇒ no terrain, as before. ⭐ CE-1035 Q1 — through the world query,
            //   bound to the doors as THIS view sees them (R-219), so nothing here knows the terrain stand-in.
            var terrain = global::Fdp.Toolkit.World.WorldQuery.Of(view);
            // ⭐ CE-3769 (unreal-ig's NOTE Rounds_Into_Water) — the water's surface rounds meet (the one surface, W1): the world, its sea state, the time — once a frame
            var waterWorld = terrain is Fdp.Toolkit.Terrain.TerrainWorldQuery wq0 && Fdp.Toolkit.Terrain.TerrainWater.Of(wq0.World).Any ? wq0.World : null;
            var sea = waterWorld != null ? Fdp.Toolkit.Terrain.SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(repo, out _)) : default;
            double seaTime = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;

            var shots = ShotLog.Peek(repo);   // ⭐ T-4 — rounds fired through FireProcessingSystem have a record
            // ⭐ CE-1128 (docs/DESIGN_Visual_Effects.md §10) — the surfaces rounds mark, for the map hosts' puffs and marks
            var impacts = repo.Bus.IsRegistered<Contracts.RoundImpactNotification>() ? (t_impacts ??= new List<RoundImpact>()) : null;
            bool guided = repo.IsComponentTypeRegistered<GuidedRound>();   // ⭐ M4
            // ⭐ CE-5033 (glass windows GW-2, D-4) — the panes rounds pass, for the window's hits; only with a world that has glass
            // ⭐ CE-3754 — a moving building's glass counts too (a bus on a flat map)
            var paneWorld = terrain is Fdp.Toolkit.Terrain.TerrainWorldQuery twq && (twq.World.PaneLeaves.Count > 0 || twq.Doors?.Frames is not null) && repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.WindowHitEvent>() ? twq.World : null;
            var panes = paneWorld != null ? (t_panes ??= new List<PaneHit>()) : null;

            var query = repo.Query()
                .With<BallisticProjectile>()
                .With<SimTransform>()
                .WithLifecycle(EntityLifecycle.All)
                .Build();

            foreach (var entity in query)
            {
                if (repo.GetLifecycleState(entity) == EntityLifecycle.TearDown)
                {
                    repo.DestroyEntity(entity);
                    continue;
                }

                ref var proj = ref repo.GetComponentRW<BallisticProjectile>(entity);
                var shot = shots?.Of(entity);
                var arcV0 = proj.ArcV0; float arcDt = proj.ArcDt; var arcWind = proj.ArcWind;   // ⭐ CE-3543 — the flight of the tick whose segment is cast below (the step overwrites them)

                // ── ⭐ Stage 6 (CE-1032, W-4) — a warhead round lying where it landed waits for its time fuze, then bursts.
                if ((proj.Warhead & WarheadRound.Landed) != 0)
                {
                    proj.FuzeRemaining -= deltaTime;
                    if (proj.FuzeRemaining <= 0f)
                    {
                        // ⭐ CE-3235 (B-13, §7.10 PU-1) — a LINGERING inert round (a stone) has lain its time and goes without a burst
                        if ((proj.Warhead & WarheadRound.Lingers) == 0)
                        {
                            Detonate(repo, in proj, repo.GetComponent<SimTransform>(entity).Position, shot, currentTick, entity);
                            if (BeginVenting(ref proj)) { NoteLying(repo, entity); continue; }   // ⭐ CE-3236 (B-14, VC-1) — a gas / smoke grenade vents where it lies (⭐ CE-4649: and counts as lying)
                        }
                        repo.DestroyEntity(entity);
                    }
                    continue;
                }

                // ── 0. ⭐ R-217 — a round stopped by the terrain stays frozen at the wall for a grace period, so the raycasts of its
                //   last segments (three ticks in flight) still resolve — a unit IN FRONT of the wall is still struck — then goes.
                if (proj.StoppedTick != 0)
                {
                    // ⭐⭐ CE-2203 — an IMPACT round that stopped bursts only once the raycasts of its last segments have resolved
                    //   (ContactHitWaitTicks): one of them meeting a unit (a contact hit) ends the round first and it never bursts here.
                    if ((proj.Warhead & WarheadRound.Area) != 0 && (proj.Warhead & (WarheadRound.Spent | WarheadRound.TimeFuze)) == 0
                        && currentTick - proj.StoppedTick >= CombatConstants.ContactHitWaitTicks)
                    {
                        var burstAt = repo.GetComponent<SimTransform>(entity).Position;
                        if (!proj.JetTarget.IsNull && repo.IsAlive(proj.JetTarget) && terrain != null)
                            BurstOnHullWithJet(repo, cmd, terrain, in proj, burstAt, shot, currentTick, entity);
                        else BurstWhereStopped(repo, in proj, burstAt, shot, currentTick, entity);
                        if (!BeginVenting(ref proj)) repo.DestroyEntity(entity); else NoteLying(repo, entity);   // ⭐ CE-3236 (B-14, VC-1) — a canister vents where it lies (⭐ CE-4649: and counts as lying)
                        continue;
                    }
                    if (currentTick - proj.StoppedTick >= CombatConstants.StoppedRoundGraceTicks)
                    {
                        if (shot != null && (proj.Warhead & WarheadRound.Spent) == 0)
                            ShotLog.EndCarried(shot, ShotOutcome.StoppedByTerrain, currentTick, proj.PreviousPosition, terrain, in proj);
                        // ⭐ CE-3235 (B-13, §7.10 PU-1) — an inert HAND ITEM (a stone) LIES where it stopped for its lying time (carried in
                        //   FuzeRemaining): a hand may pick it up (RoundPickUp) — the Landed branch above ends it without a burst.
                        if ((proj.Warhead & (WarheadRound.Lingers | WarheadRound.Spent)) == WarheadRound.Lingers && proj.FuzeRemaining > 0f)
                        {
                            proj.Warhead |= WarheadRound.Landed;
                            NoteLying(repo, entity);   // ⭐ CE-4649 (BW-4) — the cap: at most LyingCap lying rounds
                        }
                        else
                            repo.DestroyEntity(entity);
                    }
                    continue;
                }

                // ── 1. Lifetime check ────────────────────────────────────────────
                // Unsigned subtraction handles tick-counter wrap correctly.
                // ⭐ CE-1032 (W-4) — a time fuze running out in flight bursts the round where it is.
                if ((proj.Warhead & WarheadRound.TimeFuze) != 0)
                {
                    proj.FuzeRemaining -= deltaTime;
                    if (proj.FuzeRemaining <= 0f)
                    {
                        Detonate(repo, in proj, repo.GetComponent<SimTransform>(entity).Position, shot, currentTick, entity);
                        repo.DestroyEntity(entity);
                        continue;
                    }
                }

                // ⭐ CE-1032 (W-8) — an arc round falls: gravity on its velocity (LinearKinematicsSystem integrates it).
                if ((proj.Warhead & WarheadRound.Arc) != 0 && repo.HasComponent<SimVelocity>(entity))
                    repo.GetComponentRW<SimVelocity>(entity).Linear.Z -= CombatConstants.Gravity * deltaTime;
                // ⭐⭐ SD-S7 R-2 (CE-4784; §3.13g-B2 B2-2 / B2-3) — a human-aimed round's POINT-MASS flight: RK4 substeps over this tick from its true velocity;
                //   the position stays LinearKinematicsSystem's (it runs after this one): it is handed the tick's MEAN velocity, so it moves the round exactly Δpos
                else if (proj.Flight == 1 && repo.HasComponent<SimVelocity>(entity))
                {
                    proj.ArcV0 = proj.TrueVelocity; proj.ArcDt = deltaTime > 0f ? deltaTime : 0f;   // ⭐ CE-3543 — kept for the arc of this tick's segment (cast next tick)
                    if (deltaTime > 0f)
                    {
                        var v = proj.TrueVelocity;
                        // ⭐ CE-4810 G4-1 — the wind at the segment's start, once per round per tick (drag acts on the air-relative velocity; the zero stays calm)
                        var wind = Fdp.Toolkit.Weather.WeatherField.WindAt(repo, repo.GetComponentRO<SimTransform>(entity).Position);
                        proj.ArcWind = wind;
                        var d = Fdp.Toolkit.Combat.PointMass.Step(ref v, deltaTime, proj.DragK, wind);
                        repo.GetComponentRW<SimVelocity>(entity).Linear = d / deltaTime;
                        proj.TrueVelocity = v;
                    }
                }

                uint lifetime = (proj.Warhead & (WarheadRound.Arc | WarheadRound.TimeFuze)) != 0 || proj.Flight == 1   // R-2 — a 1 000 m shot outlives a bullet's 2 s
                    ? CombatConstants.ArcRoundLifetimeTicks : CombatConstants.BulletLifetimeTicks;
                // ⭐ Indirect fire IF-1 (I5) — an arc round lives its own flight + 10 s (a 90 s howitzer round still lands)
                if ((proj.Warhead & WarheadRound.Arc) != 0 && proj.ArcLifetimeTicks > lifetime) lifetime = proj.ArcLifetimeTicks;
                // ⭐ M4 — a missile lives its flight (MaxFlightSeconds), not a bullet's 2 s: a 2 km TOW vanished mid-flight
                if (guided && repo.HasComponent<GuidedRound>(entity) && repo.GetComponentRO<GuidedRound>(entity).LifetimeTicks > 0)
                    lifetime = repo.GetComponentRO<GuidedRound>(entity).LifetimeTicks;
                // ⭐ CE-2436 AU-7 (A-10a) — a pellet past its range is spent (no reach beyond it)
                bool spentByRange = proj.RangeLimitM > 0f
                    && System.Numerics.Vector3.DistanceSquared(repo.GetComponentRO<SimTransform>(entity).Position, proj.Muzzle) > proj.RangeLimitM * proj.RangeLimitM;
                if (spentByRange || Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo) - (double)proj.SpawnAt >= lifetime / (double)GuidedRound.TicksPerSecond)   // ⭐ CE-3539 — SIM seconds, never frames
                {
                    if (shot != null) ShotLog.EndCarried(shot, ShotOutcome.Expired, currentTick, repo.GetComponent<SimTransform>(entity).Position, terrain, in proj);
                    repo.DestroyEntity(entity);
                    continue;   // do NOT submit a raycast for a just-destroyed bullet
                }

                // ── 2. Submit swept-segment raycast via event bus ─────────────────
                var tf = repo.GetComponent<SimTransform>(entity);

                // ── 2a. ⭐⭐ Buildings §3d P2 (R-217) — the segment through the TERRAIN: walls, fences and floors resist by the armour
                //   rule (the round's FRONT values, carried segment by segment); a crossing the round cannot pass ENDS the segment
                //   there — no unit beyond it is struck — and freezes the round at the wall. The damage a unit takes is NOT decided
                //   here: HitResolutionSystem carries the round from its muzzle to the unit, whenever the raycast resolves.
                var end = tf.Position;
                var segment = tf.Position - proj.PreviousPosition;   // ⭐ CE-4649 — the way it was flying this segment (a sticking round keeps it)
                if (terrain != null)
                {
                    if ((proj.TerrainFlags & 1) == 0)
                    {
                        proj.Muzzle = proj.PreviousPosition; proj.FrontDamage = proj.Damage; proj.FrontPenetration = proj.Penetration;
                        proj.TerrainFlags |= 1;
                    }
                    // ⭐ CE-5033 — firing OUT: once per round, on its first segment (bit 2 — a round FireProcessingSystem spawns already has its muzzle, bit 1)
                    if ((proj.TerrainFlags & 2) == 0)
                    {
                        proj.TerrainFlags |= 2;
                        if (paneWorld != null) ShatterPanesAtTheMuzzle(repo, cmd, paneWorld, (Fdp.Toolkit.Terrain.TerrainWorldQuery)terrain, in proj);
                    }
                    impacts?.Clear();
                    panes?.Clear();
                    var hulls = t_hulls ??= new List<BodyHit>(2);
                    hulls.Clear();
                    float segDamage = proj.FrontDamage, segPenetration = proj.FrontPenetration;   // ⭐ CE-3789 — what the round has as the segment starts
                    bool stopped = TerrainPenetration.Carry(terrain, proj.PreviousPosition, tf.Position, ref proj.FrontDamage, ref proj.FrontPenetration, out float stopT, null, impacts, panes, hulls);
                    if (panes is { Count: > 0 }) PublishPaneHits(repo, cmd, (Fdp.Toolkit.Terrain.TerrainWorldQuery)terrain, in proj, panes);
                    // ⭐⭐ CE-3750 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3a, H-3) — a round through a vehicle's HULL (its layout's shell walls, its ramp) is a hit on
                    //   that vehicle, ONCE per round (bit 2): its own armour model takes the round as it arrived; the round goes on inside with what the plate left it
                    //   (its collider is skipped for rounds — C-2). A warhead round bursts where it stops (the terrain stop), never here.
                    // ⭐⭐ CE-3755 (§3c) — an IMPACT warhead round STOPS on a vehicle's hull, however much it could pierce: it bursts just outside the plate, the breach rule
                    //   opens it and the blast takes the vehicle. ⛔ It was carried through like a kinetic round (an RPG flew out the far side of a landing craft).
                    //   Its own vehicle's walls are not an impact (a gun or a man firing out of it).
                    if (hulls.Count > 0 && (proj.Warhead & WarheadRound.Area) != 0 && (proj.Warhead & WarheadRound.TimeFuze) == 0
                        && hulls[0].Body != proj.Shooter && !Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, proj.Shooter, hulls[0].Body))
                    {
                        float length = System.Numerics.Vector3.Distance(proj.PreviousPosition, tf.Position);
                        float atHull = length > 1e-4f ? System.Numerics.Vector3.Distance(proj.PreviousPosition, hulls[0].At) / length : 0f;
                        if (!stopped || atHull <= stopT + 1e-4f)
                        {
                            stopped = true; stopT = atHull;
                            // ⭐⭐ CE-3798 — a SHAPED charge sends its jet on: remember the hull, and the round as it ARRIVED at the plate (its own penetration is the jet's)
                            if (CombatTkb.PenetratorOf(repo, proj.Ammo) != Penetrator.Kinetic)
                            {
                                proj.JetTarget = hulls[0].Body; proj.FrontDamage = hulls[0].Damage; proj.FrontPenetration = hulls[0].Penetration;
                            }
                        }
                    }
                    if (hulls.Count > 0 && (proj.TerrainFlags & 4) == 0 && (proj.Warhead & WarheadRound.Area) == 0)
                    {
                        var h = hulls[0];
                        proj.TerrainFlags |= 4;
                        System.Numerics.Vector3 dir = tf.Position.AsVector3 - (System.Numerics.Vector3)proj.PreviousPosition;
                        cmd.PublishEvent(new DetonationNotification
                        {
                            TravelX = dir.X, TravelY = dir.Y, TravelZ = dir.Z,
                            Shooter = proj.Shooter, Round = entity, Target = h.Body,
                            HitX = h.At.X, HitY = h.At.Y, HitZ = h.At.Z,
                            Penetration = h.Penetration, Damage = h.Damage, Ammo = proj.Ammo,
                            OriginalShooter = proj.OriginalShooter, RequestId = proj.RequestId, BurstIndex = proj.BurstIndex,
                        });
                        StrikeInnerParts(repo, cmd, terrain, in h, dir, entity, in proj);   // ⭐ CE-3751 slice 2 — and every part box on its way inside
                    }
                    // ⭐⭐ CE-3789 (round half) — a round that ENTERS a vehicle's layout from outside WITHOUT crossing its shell (over an open top: the LCM's well) is followed to the
                    //   parts inside the same way, from where it entered, through the inner walls (a bulkhead) — no hull hit (nothing outside was struck). Once per round (bit 4).
                    else if (hulls.Count == 0 && (proj.TerrainFlags & 4) == 0 && (proj.Warhead & WarheadRound.Area) == 0
                             && OpenTopEntry(terrain, proj.PreviousPosition, tf.Position.AsVector3, segDamage, segPenetration, out var open))
                    {
                        proj.TerrainFlags |= 4;
                        StrikeInnerParts(repo, cmd, terrain, in open, tf.Position.AsVector3 - (System.Numerics.Vector3)proj.PreviousPosition, entity, in proj);
                    }
                    if (stopped)
                    {
                        end = System.Numerics.Vector3.Lerp(proj.PreviousPosition, tf.Position, stopT);
                        proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                        ref var at = ref repo.GetComponentRW<SimTransform>(entity);
                        at.Position = end;
                        if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                    }
                }

                // ── 2a′. ⭐ CE-1128 (§10 IM-2) — ANY round meets the ground: the fire query does not count flat ground, so a bullet aimed
                //   at it flew on below it until it expired (no mark could exist). With a world, it stops where its segment enters the
                //   ground, like at a wall. (A warhead round's own ground check below then finds it already stopped and bursts there.)
                bool groundStop = false;
                if (terrain != null && (proj.Warhead & WarheadRound.Area) == 0 && proj.StoppedTick != (currentTick == 0 ? 1u : currentTick))
                {
                    // ⭐ CE-3594 (underground A2) — the stop is the EARTH rule (InEarth): a round flies on where the ground lies inside a volume (a tunnel mouth, a room) and stops where it enters
                    //   earth from air or from inside a volume (a tunnel's ceiling). ⭐⭐ CE-3744 — ONE rule for every world, along the WHOLE segment (IWorldQuery.GroundEntry, the terrain's ground
                    //   trace): ⛔ the flat-world test compared the START with the ground at the END's xy, so a round grazing into a rise flew on inside the earth (📐 behaviors: a Hydra 128 m under)
                    if (EarthEntry(terrain, proj.PreviousPosition, ref end))
                    {
                        proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                        repo.GetComponentRW<SimTransform>(entity).Position = end;
                        if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                        groundStop = true;
                    }
                }
                // ── 2a″. ⭐⭐ CE-3769 — a round that goes DOWN through the WATER's surface (before it met a wall or the bed): its splash is AT the surface (an entry, the
                //   material Water — the IG draws a splash only from that), and it stops within WaterStopM below it — far enough to still meet a swimmer at the surface.
                //   ⛔ Before, it flew on to the carved bed and its puff (Soil) was drawn metres under the water, unseen.
                if (waterWorld != null && (proj.Warhead & WarheadRound.Area) == 0 && (System.Numerics.Vector3)end != (System.Numerics.Vector3)proj.PreviousPosition
                    && Fdp.Toolkit.Terrain.WaterSurface.Entry(waterWorld, sea, seaTime, proj.PreviousPosition, end, out float tw))
                {
                    System.Numerics.Vector3 pv = proj.PreviousPosition, ev = end;
                    var surfaceAt = System.Numerics.Vector3.Lerp(pv, ev, tw);
                    var stopAt = surfaceAt + System.Numerics.Vector3.Normalize(ev - pv) * WaterStopM;
                    if (System.Numerics.Vector3.DistanceSquared(pv, stopAt) < System.Numerics.Vector3.DistanceSquared(pv, ev)) { end = stopAt; groundStop = false; }
                    proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                    repo.GetComponentRW<SimTransform>(entity).Position = end;
                    if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                    impacts?.Add(new RoundImpact(surfaceAt, System.Numerics.Vector3.UnitZ, ImpactKind.Entry, ImpactMaterial.Water));
                }
                // ⭐ CE-11117 — a round that ENTERED a static obstacle's prism (a parked car: terrain to the ballistics, R-243) marks the obstacle's kit when it has one. Entry or stop, never the exit
                //   (one mark per round per obstacle); not a warhead (its blast marks); the round itself is untouched.
                if (impacts != null && impacts.Count > 0 && (proj.Warhead & WarheadRound.Area) == 0)
                {
                    var travelNow = end - proj.PreviousPosition;
                    float reachNow = System.Numerics.Vector3.Dot(travelNow, travelNow);
                    for (int ii = 0; ii < impacts.Count; ii++)
                    {
                        var im = impacts[ii];
                        if (im.Obstacle < 0 || im.Kind == ImpactKind.Exit) continue;
                        if (System.Numerics.Vector3.Dot(im.At - proj.PreviousPosition, travelNow) > reachNow + 1e-4f) continue;   // an entry past where the round ended (the ground came first) never happened
                        // a round the obstacle's material STOPPED ends ON the face of a kit box (CE-11119: the prism IS the box): the kit test runs on the same line carried a hair past, so a face hit is a hit
                        var markTo = im.Kind == ImpactKind.Stop && travelNow.LengthSquared() > 1e-8f ? end + System.Numerics.Vector3.Normalize(travelNow) * 0.3f : end;
                        Fdp.Toolkit.Physics.BodyParts.ObstacleMarks.Strike(repo, im.Obstacle, proj.PreviousPosition, markTo, im.At,
                            Fdp.Toolkit.Physics.Systems.HitResolutionSystem.MarkKindOf(repo, proj.Ammo));
                    }
                }
                if (impacts != null) PublishImpacts(repo, cmd, in proj, impacts, end, groundStop);
                // ⭐ CE-4649 (bows BW-4) — a round that STICKS and has just stopped freezes with its pose (the pushed-in point is read by nothing in the physics:
                //   the raycast below ends at `end`, the stop point)
                if ((proj.Warhead & WarheadRound.Sticks) != 0 && proj.StoppedTick == (currentTick == 0 ? 1u : currentTick))
                    Stick(repo, entity, in proj, segment.LengthSquared() > 1e-8f ? segment : end - (System.Numerics.Vector3)proj.Muzzle);

                // ── 2b′. ⭐⭐ Stage 6 (CE-1032, W-3/W-4) — a WARHEAD round that stops (on the terrain, or on the flat ground — which the
                //   terrain query does not count) does not just end: on an impact fuze it BURSTS there, a little back along its flight
                //   so the surface it struck stands between the burst and what is behind it (a roof over a room); on a time fuze it
                //   LANDS and waits. Its last raycast still goes out (a unit in the way is struck first — a contact burst).
                if ((proj.Warhead & WarheadRound.Area) != 0)
                {
                    // ⭐ CE-3744 — the ground along the WHOLE segment (the terrain's ground trace; ⛔ was the ground under the end only — "TH-D will make this a real ground trace"); with no world, flat ground at 0
                    bool stoppedHere = proj.StoppedTick == (currentTick == 0 ? 1u : currentTick);
                    // ⭐ CE-3769 — a warhead round meets the WATER before the bed under it: it stops AT the surface (an impact fuze bursts there — a water column)
                    if (!stoppedHere && waterWorld != null && Fdp.Toolkit.Terrain.WaterSurface.Entry(waterWorld, sea, seaTime, proj.PreviousPosition, end, out float twh))
                    {
                        end = System.Numerics.Vector3.Lerp((System.Numerics.Vector3)proj.PreviousPosition, (System.Numerics.Vector3)end, twh);
                        proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                        repo.GetComponentRW<SimTransform>(entity).Position = end;
                        if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                        stoppedHere = true;
                    }
                    if (!stoppedHere && terrain != null)
                    {
                        if (EarthEntry(terrain, proj.PreviousPosition, ref end))   // ⭐ CE-3594 — a warhead round meets earth, not the ground's height
                        {
                            proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                            repo.GetComponentRW<SimTransform>(entity).Position = end;
                            if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                            stoppedHere = true;
                        }
                    }
                    else if (!stoppedHere && end.Z < 0f && proj.PreviousPosition.Z >= 0f)
                    {
                        float t = proj.PreviousPosition.Z / (proj.PreviousPosition.Z - end.Z);
                        end = System.Numerics.Vector3.Lerp(proj.PreviousPosition, end, t);
                        proj.StoppedTick = currentTick == 0 ? 1u : currentTick;
                        ref var at = ref repo.GetComponentRW<SimTransform>(entity);
                        at.Position = end;
                        if (repo.HasComponent<SimVelocity>(entity)) repo.GetComponentRW<SimVelocity>(entity).Linear = System.Numerics.Vector3.Zero;
                        stoppedHere = true;
                    }
                    if (stoppedHere)
                    {
                        var back = proj.PreviousPosition - end;
                        var burst = back.LengthSquared() > 1e-8f
                            ? end + System.Numerics.Vector3.Normalize(back) * AreaEffect.BurstStandOffMetres : end;
                        if ((proj.Warhead & WarheadRound.TimeFuze) != 0)
                        {
                            proj.Warhead |= WarheadRound.Landed;
                            NoteLying(repo, entity);   // ⭐ CE-4649 (BW-4) — a fuzed grenade that lands lies too
                        }
                        // ⭐⭐ CE-2203 — an impact round waits at its burst point for the grace (the StoppedTick branch above bursts it):
                        //   ⛔ it burst HERE at once and was marked Spent, so the raycast of an EARLIER segment that crossed a unit —
                        //   resolving up to three ticks later — was dropped (HitResolutionSystem skips a Spent round). 📐 Live
                        //   ua-tank-ammo: a tank's HE / HEAT rounds at a pickup 230 m away burst on the ground 230 m beyond it, 13 / 13.
                        repo.GetComponentRW<SimTransform>(entity).Position = burst;
                    }
                }

                // ⭐ CE-3543 — a point-mass round's long tick is cast along its ARC (pieces of at most ArcSegmentSeconds, in order: HitResolutionSystem keeps the first hit of a
                //   round in a frame, CE-2204); a short tick, or one the terrain / ground stopped, stays one segment
                if (proj.Flight == 1 && arcDt > ArcSegmentSeconds && proj.StoppedTick != (currentTick == 0 ? 1u : currentTick))
                    CastArc(cmd, entity, proj.PreviousPosition, end, arcV0, arcDt, proj.DragK, arcWind, proj.Shooter);
                else
                    cmd.PublishEvent(new RaycastRequestEvent
                    {
                        Start        = proj.PreviousPosition,
                        End          = end,
                        RayId        = PhysicsConstants.PackBulletRayId(entity),   // ⭐ CE-2204 — with its generation
                        LayerMask    = ~CombatConstants.BulletCollisionLayer,  // hit everything except other bullets
                        IgnoreEntity = proj.Shooter,
                    });

                // ── 2b. ⭐ CE-3064 (R-206) — near misses along the same swept segment ──
                if (nearMissGrid.HasValue) ReportNearMisses(repo, cmd, nearMissGrid.Value, ref proj, proj.PreviousPosition, end, terrain);

                // ── 3. Update PreviousPosition ───────────────────────────────────
                // Record the bullet's current position so the next frame's raycast
                // sweeps the correct segment (after LinearKinematicsSystem advances it).
                proj.PreviousPosition = end;
            }
        }

        /// <summary>⭐ CE-3543 (DESIGN_Marksmanship_Training §26) — the longest piece of a point-mass round's tick that is cast as one straight segment: its chord lies at most
        /// g·dt²/8 under the arc (0.34 mm at 1/60 s; 📐 4.3 mm at a 59 ms stall tick). A tick at or under it is cast as before, so a 60 Hz run's rays are unchanged.</summary>
        public const float ArcSegmentSeconds = 1f / 60f;

        /// <summary>⭐ CE-3543 — the tick's flight from <paramref name="start"/> at <paramref name="v0"/> over <paramref name="dt"/>, re-flown by <see cref="Fdp.Toolkit.Combat.PointMass.Step"/>
        /// in equal pieces of at most <see cref="ArcSegmentSeconds"/>, each cast in order; the last ends exactly at <paramref name="end"/> (where the position owner put the round). 0 B.</summary>
        private static void CastArc(Fdp.Interfaces.IEntityCommandBuffer cmd, Entity entity, System.Numerics.Vector3 start, System.Numerics.Vector3 end, System.Numerics.Vector3 v0, float dt, float dragK, System.Numerics.Vector2 wind, Entity shooter)
        {
            int n = (int)MathF.Ceiling(dt / ArcSegmentSeconds);
            float h = dt / n;
            var p = start; var v = v0;
            for (int i = 0; i < n; i++)
            {
                var q = i == n - 1 ? end : p + Fdp.Toolkit.Combat.PointMass.Step(ref v, h, dragK, wind);
                cmd.PublishEvent(new RaycastRequestEvent
                {
                    Start = p, End = q,
                    RayId = PhysicsConstants.PackBulletRayId(entity),
                    LayerMask = ~CombatConstants.BulletCollisionLayer,
                    IgnoreEntity = shooter,
                });
                p = q;
            }
        }

        [Fdp.Core.WorldDerived("thread-static scratch list")]
        [ThreadStatic] private static List<RoundImpact>? t_impacts;

        [Fdp.Core.WorldDerived("thread-static scratch list")]
        [ThreadStatic] private static List<BodyHit>? t_hulls;   // ⭐ CE-3750

        /// <summary>
        /// ⭐⭐ CE-3751 slice 2 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3d ①) — a round PAST a vehicle's hull strikes EVERY part box on its way inside, decided ONCE, when it crosses
        /// the hull: <see cref="InnerParts.Walk"/> (the one walk, CE-3791) carried through the inner walls from just before the plate; each part takes a part detonation with what the round has
        /// left there, on the face it entered. A vehicle with no part kit is not followed. Allocation-free.
        /// </summary>
        /// <summary>
        /// ⭐ CE-3789 (round half) — where the segment <paramref name="from"/> → <paramref name="to"/> ENTERS a vehicle's layout box from OUTSIDE it (the frame's template box at
        /// its tick-start pose): that vehicle and the point, with the round's <paramref name="damage"/> / <paramref name="penetration"/> as the segment began. False when it
        /// enters none (or starts inside one — a man firing from within). The caller asks it only when no shell was crossed. 0 B.
        /// </summary>
        internal static bool OpenTopEntry(Fdp.Toolkit.World.IWorldQuery terrain, System.Numerics.Vector3 from, System.Numerics.Vector3 to, float damage, float penetration, out BodyHit hit)
        {
            hit = default;
            if ((terrain as Fdp.Toolkit.Terrain.TerrainWorldQuery)?.Doors?.Frames is not { } frames) return false;
            float best = float.MaxValue;
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                if (f.Pieces == null || !f.BoxHolds(to) && !f.BoxHolds(from) && !SegmentMeetsBox(in f, from, to)) continue;
                var l0 = f.ToLocal(from); var l1 = f.ToLocal(to);
                var mn = f.Pieces.Min; var mx = f.Pieces.Max;
                if (l0.X >= mn.X && l0.X <= mx.X && l0.Y >= mn.Y && l0.Y <= mx.Y && l0.Z >= mn.Z && l0.Z <= mx.Z) continue;   // starts inside
                float t0 = 0f, t1 = 1f;
                if (!Slab(l0.X, l1.X, mn.X, mx.X, ref t0, ref t1) || !Slab(l0.Y, l1.Y, mn.Y, mx.Y, ref t0, ref t1) || !Slab(l0.Z, l1.Z, mn.Z, mx.Z, ref t0, ref t1)) continue;
                if (t0 >= best) continue;
                best = t0;
                hit = new BodyHit(f.Entity, System.Numerics.Vector3.Lerp(from, to, t0), damage, penetration);
            }
            return best < float.MaxValue;

            static bool Slab(float a, float b, float lo, float hi, ref float t0, ref float t1)
            {
                float d = b - a;
                if (MathF.Abs(d) < 1e-9f) return a >= lo && a <= hi;
                float ta = (lo - a) / d, tb = (hi - a) / d;
                t0 = MathF.Max(t0, MathF.Min(ta, tb)); t1 = MathF.Min(t1, MathF.Max(ta, tb));
                return t0 <= t1;
            }
            static bool SegmentMeetsBox(in Fdp.Toolkit.Terrain.FramePose f, System.Numerics.Vector3 a, System.Numerics.Vector3 b)
            {
                var lo = System.Numerics.Vector3.Min(a, b); var hi = System.Numerics.Vector3.Max(a, b);
                return !(hi.X < f.WorldMin.X || lo.X > f.WorldMax.X || hi.Y < f.WorldMin.Y || lo.Y > f.WorldMax.Y || hi.Z < f.WorldMin.Z || lo.Z > f.WorldMax.Z);
            }
        }

        internal static void StrikeInnerParts(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, Fdp.Toolkit.World.IWorldQuery terrain, in BodyHit h, System.Numerics.Vector3 travel, Entity round, in BallisticProjectile proj)
        {
            if (travel.LengthSquared() < 1e-10f) return;
            var dir = System.Numerics.Vector3.Normalize(travel);
            Span<InnerHit> hits = stackalloc InnerHit[Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts];
            int n = InnerParts.Walk(repo, h.Body, h.At - dir * 0.01f, h.At, dir, h.Damage, h.Penetration, terrain, hits);   // from just before the plate: the carry counts it
            for (int i = 0; i < n; i++)
                cmd.PublishEvent(new DetonationNotification
                {
                    TravelX = dir.X, TravelY = dir.Y, TravelZ = dir.Z,
                    Shooter = proj.Shooter, Round = round, Target = h.Body,
                    HitX = hits[i].At.X, HitY = hits[i].At.Y, HitZ = hits[i].At.Z,
                    Penetration = hits[i].Penetration, Damage = hits[i].Damage, Ammo = proj.Ammo,
                    HasBodyPart = DetonationNotification.OnInnerPart, BodyPart = hits[i].Part, Face = (byte)hits[i].Face,
                    OriginalShooter = proj.OriginalShooter, RequestId = proj.RequestId, BurstIndex = proj.BurstIndex,
                });
        }

        /// <summary>
        /// ⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10 IM-2, IM-5) — this segment's marks as events: each crossing passed (entry,
        /// exit) and the one that stopped the round — beyond <paramref name="end"/> only an exit can lie (the far face of a piece the round
        /// passed); a ground stop adds a Stop facing up. ⛔ A WARHEAD round's stop is not marked here: its burst draws the explosion and the
        /// scorch (VE-I step 1).
        /// </summary>
        /// <summary>The distance (m) from the muzzle within which a pane breaks on the first round — a man firing OUT through it (D-4).</summary>
        public const float FireOutShatterMetres = 1.5f;

        [Fdp.Core.FrameScratch("thread-static pane-hit list reused per call")]
        [ThreadStatic] private static List<PaneHit>? t_panes;
        [Fdp.Core.FrameScratch("thread-static muzzle-pane list reused per call")]
        [ThreadStatic] private static List<Fdp.Toolkit.Terrain.TerrainWorld.FireCrossing>? t_muzzlePanes;

        /// <summary>The height (m) above a shooter's feet his chest — where the gun is held — is taken at.</summary>
        public const float ShooterChestM = 1.4f;

        /// <summary>
        /// ⭐ CE-5033 (glass windows D-4, "a man firing out") — a man at a window pushes his BARREL through the opening: 📐 measured on <c>gw-fire-out</c>, the
        /// muzzle stood 0.28 m OUTSIDE the wall, so his rounds never crossed the pane. ⇒ on a round's first segment, every pane between the shooter's chest and
        /// the muzzle (and within <see cref="FireOutShatterMetres"/> of the muzzle) shatters. ⛔ No allocation in the steady state (a thread's list).
        /// </summary>
        private static void ShatterPanesAtTheMuzzle(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, Fdp.Toolkit.Terrain.TerrainWorld world,
                                                    Fdp.Toolkit.Terrain.TerrainWorldQuery query, in BallisticProjectile proj)
        {
            if (!repo.IsAlive(proj.Shooter) || !repo.HasComponent<SimTransform>(proj.Shooter)) return;
            var feet = repo.GetComponentRO<SimTransform>(proj.Shooter).Position;
            var chest = new System.Numerics.Vector3(feet.X, feet.Y, feet.Z + ShooterChestM);
            var muzzle = (System.Numerics.Vector3)proj.Muzzle;
            if (System.Numerics.Vector3.DistanceSquared(chest, muzzle) > FireOutShatterMetres * FireOutShatterMetres * 4f) return;   // not a man holding this gun
            var list = t_muzzlePanes ??= new List<Fdp.Toolkit.Terrain.TerrainWorld.FireCrossing>();
            world.QueryFire(chest, muzzle, list, query.Doors);
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c.Kind != Fdp.Toolkit.Terrain.TerrainWorld.PaneKind || c.Piece < 0) continue;
                var at = System.Numerics.Vector3.Lerp(chest, muzzle, c.T);
                if (System.Numerics.Vector3.Distance(at, muzzle) > FireOutShatterMetres) continue;
                if (!PaneAt(repo, query, c.Frame, c.Piece, out var pane, out int frameId, out int panel, out int opening)) continue;
                cmd.PublishEvent(new Fdp.Toolkit.Terrain.WindowHitEvent
                {
                    Building = frameId != 0 ? 0 : pane.Panels[panel].Building, FrameId = frameId, Panel = panel, Opening = opening, Shatter = 1, Source = proj.Shooter,
                });
            }
        }

        /// <summary>⭐ CE-5033 (D-4) — one <see cref="Fdp.Toolkit.Terrain.WindowHitEvent"/> per pane the segment passed: a hit with its crack, or a shatter when the muzzle is at the pane.</summary>
        private static void PublishPaneHits(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, Fdp.Toolkit.Terrain.TerrainWorldQuery query, in BallisticProjectile proj, List<PaneHit> panes)
        {
            for (int i = 0; i < panes.Count; i++)
            {
                if (!PaneAt(repo, query, panes[i].Frame, panes[i].Piece, out var pane, out int frameId, out int panel, out int opening)) continue;
                var at = panes[i].At;
                var (u, v) = Fdp.Toolkit.Terrain.WindowDamages.PaneUv(pane, panel, opening, frameId != 0 ? InFrame(query, panes[i].Frame, at) : at);
                bool fireOut = System.Numerics.Vector3.Distance((System.Numerics.Vector3)proj.Muzzle, at) <= FireOutShatterMetres;
                cmd.PublishEvent(new Fdp.Toolkit.Terrain.WindowHitEvent
                {
                    Building = frameId != 0 ? 0 : pane.Panels[panel].Building, FrameId = frameId, Panel = panel, Opening = opening, U = u, V = v,
                    Shatter = fireOut ? (byte)1 : (byte)0, Source = proj.Shooter,
                });
            }
            panes.Clear();
        }

        /// <summary>⭐ CE-3754 — the window of a pane crossing: the terrain world it is in (the world's, or its moving building's template) and, for a frame, its network id.</summary>
        private static bool PaneAt(EntityRepository repo, Fdp.Toolkit.Terrain.TerrainWorldQuery query, Entity frame, int piece,
                                   out Fdp.Toolkit.Terrain.TerrainWorld world, out int frameId, out int panel, out int opening)
        {
            world = query.World; frameId = 0; panel = opening = -1;
            if (frame != default)
            {
                if (query.Doors?.Frames is not { } frames || frames.IndexOf(frame) is var at && at < 0
                    || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() || !repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(frame)) return false;
                world = frames[at].Pieces.Local;
                frameId = repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(frame).Value;
                if (frameId == 0) return false;
            }
            (panel, opening) = world.PaneOf(piece - world.Prisms.Count);
            return panel >= 0 && world.Panels[panel].Building >= 0;
        }

        private static System.Numerics.Vector3 InFrame(Fdp.Toolkit.Terrain.TerrainWorldQuery query, Entity frame, System.Numerics.Vector3 world)
        {
            var frames = query.Doors!.Frames!;
            return frames[frames.IndexOf(frame)].ToLocal(world);
        }

        private static void PublishImpacts(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, in BallisticProjectile proj, List<RoundImpact> impacts,
                                           System.Numerics.Vector3 end, bool groundStop)
        {
            if (groundStop) impacts.Add(new RoundImpact(end, System.Numerics.Vector3.UnitZ, ImpactKind.Stop, ImpactMaterial.Soil));   // ⭐ CE-11009 (RR-9) — the ground
            var travel = end - proj.PreviousPosition;
            bool warhead = (proj.Warhead & WarheadRound.Area) != 0;
            float reach = System.Numerics.Vector3.Dot(end - proj.PreviousPosition, travel);
            foreach (var i in impacts)
            {
                if (warhead && i.Kind == ImpactKind.Stop) continue;
                // an entry or a stop past where the round ended (it stopped at the ground first) never happened
                if (i.Kind != ImpactKind.Exit && System.Numerics.Vector3.Dot(i.At - proj.PreviousPosition, travel) > reach + 1e-4f) continue;
                cmd.PublishEvent(new Contracts.RoundImpactNotification
                {
                    Shooter = proj.Shooter, X = i.At.X, Y = i.At.Y, Z = i.At.Z,
                    NormalX = i.Normal.X, NormalY = i.Normal.Y, NormalZ = i.Normal.Z,
                    TravelX = travel.X, TravelY = travel.Y, TravelZ = travel.Z,
                    Ammo = proj.Ammo, Kind = (byte)i.Kind, Material = (byte)i.Material,   // ⭐ CE-11009 (RR-9)
                    Obstacle = i.Obstacle >= 0 ? repo.GetEntityByIndex(i.Obstacle) : Entity.Null,   // ⭐ CE-11119 — the parked car it marks
                });
            }
            impacts.Clear();
        }

        /// <summary>
        /// ⭐ Stage 6 (<c>CE-1032</c>, W-3) — an off-target burst: a <see cref="DetonationNotification"/> with no target, carrying the
        /// munition (the area effect reads its warhead from it, next frame's Simulation) — and the end of the shot's record.
        /// </summary>
        internal static void Detonate(EntityRepository repo, in BallisticProjectile proj, System.Numerics.Vector3 at, ShotRecord? shot, uint tick,
                                      Entity round = default)
        {
            repo.Bus.Publish(new DetonationNotification
            {
                Shooter = proj.Shooter, Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = proj.Ammo,
                Round = round,   // ⭐ CE-3236 (B-14, VC-3) — the cloud's source and burn
                OriginalShooter = proj.OriginalShooter,   // ⭐ CE-4155 (SR-82)
                // ⭐ M1 — the way it was travelling (0 = unknown: a round lying where it landed has no last segment)
                TravelX = at.X - proj.PreviousPosition.X, TravelY = at.Y - proj.PreviousPosition.Y, TravelZ = at.Z - proj.PreviousPosition.Z,
            });
            if (shot != null) ShotLog.End(shot, ShotOutcome.Detonated, tick, at);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3798</c> (Vehicles_With_Decks §3c) — a SHAPED charge that burst on a vehicle's hull: ONE notification, ON the vehicle, at the burst (so it is both the
        /// direct hit — judged against the face's <c>…Ce</c> armour by the damage step, as on a tank — and the burst), then the JET: through that face's CE armour and on
        /// along the round's travel to the parts inside (the one walk, weakened by the inner walls). The part hits are not bursts (CE-3802).
        /// </summary>
        private static void BurstOnHullWithJet(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, Fdp.Toolkit.World.IWorldQuery terrain,
                                               in BallisticProjectile proj, System.Numerics.Vector3 burst, ShotRecord? shot, uint tick, Entity round)
        {
            System.Numerics.Vector3 plate = proj.PreviousPosition;
            var travel = plate - burst;
            if (travel.LengthSquared() < 1e-10f) { BurstWhereStopped(repo, in proj, burst, shot, tick, round); return; }
            var dir = System.Numerics.Vector3.Normalize(travel);
            repo.Bus.Publish(new DetonationNotification
            {
                Shooter = proj.Shooter, Target = proj.JetTarget, HitX = burst.X, HitY = burst.Y, HitZ = burst.Z, Ammo = proj.Ammo, Round = round,
                Penetration = proj.FrontPenetration, Damage = proj.FrontDamage, OriginalShooter = proj.OriginalShooter,
                RequestId = proj.RequestId, BurstIndex = proj.BurstIndex, TravelX = dir.X, TravelY = dir.Y, TravelZ = dir.Z,
            });
            if (shot != null) ShotLog.End(shot, ShotOutcome.Detonated, tick, burst);
            if (!repo.HasComponent<SimTransform>(proj.JetTarget)) return;
            var facing = ArmorModel.FacingOfArrival(repo.GetComponentRO<SimTransform>(proj.JetTarget), dir);
            float armour = ArmorModel.ArmourFor(CombatTkb.PlatformOf(repo, proj.JetTarget), facing, CombatTkb.PenetratorOf(repo, proj.Ammo))
                           * LethalityScales.Armour(repo);
            float damage = proj.FrontDamage, penetration = proj.FrontPenetration;
            if (!TerrainPenetration.Cross(armour, ref damage, ref penetration)) return;   // the plate stopped the jet
            var past = new BodyHit(proj.JetTarget, plate + dir * JetPastPlateM, damage, penetration);
            StrikeInnerParts(repo, cmd, terrain, in past, dir, round, in proj);
        }

        /// <summary>The jet is followed from this far past the face it struck (m): past the plate, whose armour is already paid.</summary>
        private const float JetPastPlateM = 0.3f;

        /// <summary>⭐ <c>CE-2203</c> — the delayed impact burst of a round waiting at <paramref name="burst"/> (its stop point is its
        /// <c>PreviousPosition</c>, the burst stands off it back along the flight): the travel is the flight's, toward the stop point.</summary>
        private static void BurstWhereStopped(EntityRepository repo, in BallisticProjectile proj, System.Numerics.Vector3 burst, ShotRecord? shot, uint tick,
                                              Entity round)
        {
            var forward = proj.PreviousPosition - burst;
            var asFlown = proj;
            asFlown.PreviousPosition = burst - forward;   // Detonate's travel = burst − PreviousPosition = the flight's direction
            Detonate(repo, in asFlown, burst, shot, tick, round);
        }

        /// <summary>
        /// ⭐ <c>CE-3236</c> (B-14, §7.15 VC-1) — a <see cref="WarheadRound.Vents"/> round that just burst on the ground LIES and vents for its
        /// burn: <see cref="WarheadRound.Landed"/> + <see cref="WarheadRound.Lingers"/> (its fuze is spent), counted down in
        /// <c>FuzeRemaining</c>; the <c>Landed</c> branch ends it without a burst. False for every other round (it goes).
        /// </summary>
        private static bool BeginVenting(ref BallisticProjectile proj)
        {
            if ((proj.Warhead & WarheadRound.Vents) == 0 || proj.BurnSeconds <= 0f) return false;
            proj.Warhead = (byte)((proj.Warhead | WarheadRound.Landed | WarheadRound.Lingers) & ~WarheadRound.TimeFuze);
            proj.FuzeRemaining = proj.BurnSeconds;
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-3064</c> — every unit within <see cref="CombatConstants.NearMissRadius"/> of the round's segment this tick, other
        /// than the shooter and the shooter's own force, gets ONE <see cref="Events.NearMissEvent"/> per pass (a round lingering
        /// near the same unit over two ticks reports it once). A round that HITS the unit also reports a near miss — harmless:
        /// both mean "fired upon".
        /// </summary>
        /// <remarks>⭐⭐ <c>CE-2564</c> (R-2169, user 2026-12-14: <i>"near miss is everything that actually flies around you … the guys are pinned
        /// by the bullets hitting the other side of the wall"</i>) — the near miss is judged where the man HEARS it: within
        /// <see cref="CombatConstants.NearMissRadius"/> on the ground plane, at a height within that of his body (see <c>HeardPassing</c>), AND the
        /// round could reach him from there — the line from that point to his eye is
        /// carried by the ONE penetration rule (<see cref="TerrainPenetration.Carry"/>) with the round's own penetration. ⛔ A round that
        /// struck the far side of his wall, or passed a floor above / below him, is no near miss; one through his window, or one that can
        /// pierce the wall, still is. The flat 2-D test stays first, as the cheap reject.</remarks>
        private static void ReportNearMisses(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, global::CarKinem.Spatial.SpatialHashGrid grid,
                                             ref BallisticProjectile proj, System.Numerics.Vector3 start, System.Numerics.Vector3 end,
                                             Fdp.Toolkit.World.IWorldQuery? terrain)
        {
            var a = new System.Numerics.Vector2(start.X, start.Y);
            var b = new System.Numerics.Vector2(end.X, end.Y);
            float half = System.Numerics.Vector2.Distance(a, b) * 0.5f;
            int shooterForce = repo.IsAlive(proj.Shooter) && repo.HasComponent<EntityInfo>(proj.Shooter)
                ? (int)repo.GetComponentRO<EntityInfo>(proj.Shooter).ForceId : -1;

            Span<(Entity entity, System.Numerics.Vector2 pos)> near = stackalloc (Entity, System.Numerics.Vector2)[64];
            int n = grid.QueryNeighbors((a + b) * 0.5f, half + CombatConstants.NearMissRadius, near);
            for (int i = 0; i < n; i++)
            {
                var unit = near[i].entity;
                if (unit == proj.Shooter || proj.NearMissedAlready(unit) || !repo.IsAlive(unit) || !repo.HasComponent<EntityInfo>(unit)) continue;
                if ((int)repo.GetComponentRO<EntityInfo>(unit).ForceId == shooterForce) continue;   // own side's rounds are not "shot at"
                var p = near[i].pos;
                var ab = b - a;
                if (ab.LengthSquared() <= 0f) continue;
                // ⭐⭐ CE-4652 / CE-3548 — ONE near miss per man per pass: the projection is CLAMPED to the segment (a man whose closest approach lies past a
                //   round's LAST segment — it landed, or struck the man beside him — is still reported: 📐 CE-4652's unclamped test dropped him and
                //   archer-ambush's patrol never halted), and each man is reported once per round by the round's own ring (NearMissed), not by one slot
                //   that flipped between men standing close together (CE-4652's double count, ts-fire-discipline).
                float t = Math.Clamp(System.Numerics.Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f);
                var closest = a + ab * t;
                if (System.Numerics.Vector2.DistanceSquared(p, closest) > CombatConstants.NearMissRadius * CombatConstants.NearMissRadius) continue;
                float z = start.Z + (end.Z - start.Z) * t;
                var passing = repo.HasComponent<SimTransform>(unit) ? Passing(repo, terrain, unit, in proj, new System.Numerics.Vector3(closest.X, closest.Y, z)) : PassKind.Heard;   // ⭐ CE-2564
                if (passing == PassKind.Away) continue;
                if (passing == PassKind.OnHisCover)
                {
                    // ⭐⭐ CE-5068 B (user 2026-12-20) — the round struck the cover he is behind: he KNOWS he is shot at (FiredOn: his squad under fire,
                    //   ReturnFire, self-defence) — ⛔ no near miss, it does not pin him (R-2169). Once per round, as a near miss is.
                    if (repo.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SensorChangedEvent>())
                        cmd.PublishEvent(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = unit, What = Fdp.Toolkit.Perception.Events.SensorChange.FiredOn });
                    proj.RememberNearMiss(unit);
                    continue;
                }
                // ⭐ CE-4584 — the ONE near miss (event + under-fire stamp), shared with a shell's burst; the origin is the muzzle R-217
                //   keeps on the round (CE-3262, DA-14)
                HitModel.NearMiss(repo, cmd, unit, new System.Numerics.Vector3(closest.X, closest.Y, z),
                    proj.Muzzle != System.Numerics.Vector3.Zero ? (System.Numerics.Vector3)proj.Muzzle : (System.Numerics.Vector3?)null);
                proj.RememberNearMiss(unit);
            }
        }

        /// <summary>⭐ <c>CE-2564</c> — the height and wall half of the near miss (see <see cref="ReportNearMisses"/>), at <paramref name="passing"/>,
        /// the round's point beside <paramref name="unit"/> (the flat test's closest point, at the round's height there).</summary>
        /// <remarks>⭐⭐ The flat 3 m stays the near miss's REACH (R-206, and every scenario built on it: rounds 2 m beside a man and ~1.5–2 m
        /// over his head, <c>ts-fire-discipline</c>, <c>dv-heartrate-fake</c>). The height only drops a round passing a FLOOR away: it must pass
        /// between <see cref="CombatConstants.NearMissRadius"/> below his feet and that much over a STANDING man's eye — whatever his stance (a
        /// crack 3 m over a man lying down is the same crack). 📐 A first cut judged a 3-D sphere at his eye and lost the end men and every
        /// prone man of <c>ts-fire-discipline</c> (rounds 3.7 m up: 3.0–6.7 m from a prone eye). Then the wall: the line from that point to his
        /// eye (by his stance) is carried by the ONE penetration rule (<see cref="TerrainPenetration.Carry"/>) with the round's own penetration.</remarks>
        /// <summary>⭐ CE-5068 B — how a round passing a man within the flat reach reached him: a near miss (<see cref="Heard"/>), a round on the cover
        /// he is behind (<see cref="OnHisCover"/>: at his body's height, its way to him stopped), or neither (<see cref="Away"/>: a floor away).</summary>
        private enum PassKind : byte { Away, Heard, OnHisCover }

        private static PassKind Passing(EntityRepository repo, Fdp.Toolkit.World.IWorldQuery? terrain, Entity unit, in BallisticProjectile proj,
                                        System.Numerics.Vector3 passing)
        {
            float feet = repo.GetComponentRO<SimTransform>(unit).Position.Z;
            var standingEye = Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeOf(repo, unit, Fdp.Toolkit.Tkb.Domain.StanceId.Standing);
            if (passing.Z < feet - CombatConstants.NearMissRadius || passing.Z > standingEye.Z + CombatConstants.NearMissRadius) return PassKind.Away;
            if (terrain == null) return PassKind.Heard;
            var eye = Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeOf(repo, unit, HitModel.LogicalStance(repo, unit));
            float damage = 1f, penetration = proj.FrontPenetration;
            return TerrainPenetration.Carry(terrain, passing, eye, ref damage, ref penetration, out _) ? PassKind.OnHisCover : PassKind.Heard;
        }

        /// <summary>
        /// ⭐ <c>CE-3594</c> — where the segment <paramref name="prev"/>→<paramref name="end"/> ENTERS earth (<see cref="Fdp.Toolkit.World.IWorldQuery.InEarth"/>): when the end is in earth and the start is not, <paramref name="end"/> becomes the last point
        /// before the earth (a bisection, 12 steps — a few centimetres on a frame's travel) and true is returned. A start already in earth stops nothing here. No allocation.
        /// </summary>
        /// <summary>⭐ <c>CE-3769</c> — how far a round that went into the water carries under its surface before it stops (m): a rifle round is spent within about a
        /// metre of water — far enough to strike a swimmer at the surface, never the bed metres down. ⚠ A design value.</summary>
        public const float WaterStopM = 1f;

        private static bool EarthEntry(Fdp.Toolkit.World.IWorldQuery w, Fdp.Core.WorldPoint prev, ref Fdp.Core.WorldPoint end)
        {
            System.Numerics.Vector3 pv = prev, ev = end;
            if (!w.GroundEntry(pv, ev, out float t)) return false;   // ⭐ CE-3744 — anywhere on the segment (the one ground trace)
            end = System.Numerics.Vector3.Lerp(pv, ev, t);            // where it enters the earth (WorldPoint takes the vector)
            return true;
        }
    }
}
