using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Perception.LineOfSight
{
    /// <summary>
    /// ⭐⭐ <b>The line-of-sight seam.</b> The visual sensor's <c>StrategySightTest</c> asks a strategy, so each
    /// host chooses how sight is tested without the system changing. 📄 docs/DESIGN_Terrain_World.md §3, §4.3.
    /// <para>⭐ Called once per batch (<see cref="BeginBatch"/>) then once per request — a strategy gathers what
    /// it needs (colliders, the terrain world) once, not per pair.</para>
    /// </summary>
    public interface ILosStrategy
    {
        /// <summary>Called once before a tick's requests are tested.</summary>
        void BeginBatch(ISimulationView view);

        /// <summary>True when <paramref name="observer"/> can see <paramref name="target"/>. Both are alive and
        /// carry a <see cref="SimTransform"/> — the caller checks.</summary>
        bool IsVisible(ISimulationView view, Entity observer, Entity target);

        /// <summary>
        /// ⭐ <c>CE-3260</c> (BR-7, DESIGN_Sensors_And_Doctrine §5.7 AQ-4) — HOW MUCH of <paramref name="target"/> the observer sees: the body
        /// points with a clear line, of <paramref name="total"/> (his stance's). The acquisition delay grows as fewer show. Default: a strategy
        /// with no body points answers 1 of 1 when visible.
        /// </summary>
        int VisiblePoints(ISimulationView view, Entity observer, Entity target, out int total)
        {
            total = 1;
            return IsVisible(view, observer, target) ? 1 : 0;
        }
    }

    /// <summary>
    /// The test the batching system always did, unchanged: a 2-D segment against every collider circle, any
    /// height blocks. ⭐ The default where no host injects a strategy — behaviour is what the inline sweep did.
    /// </summary>
    public sealed class PlanarCircleLosStrategy : ILosStrategy
    {
        private readonly Func<ISimulationView, Entity, float>? _radius;
        // ⭐ CE-1160 — the batch is per calling thread, as TerrainWorldLosStrategy's (the solver and the map's EQS verdict share a template).
        private sealed class Batch
        {
            public readonly List<(Entity E, Vector2 P, float R)> Colliders = new();
            public readonly RideGroups Rides = new();   // ⭐ WS-4
            public readonly ColliderIndex Index = new();   // ⭐ CE-3032 — the colliders near the segment, not all of them
            public readonly List<int> Near = new();
        }
        private readonly System.Threading.ThreadLocal<Batch> _batch = new(() => new Batch());

        public PlanarCircleLosStrategy(Func<ISimulationView, Entity, float>? colliderRadiusReader = null)
            => _radius = colliderRadiusReader;

        public void BeginBatch(ISimulationView view)
        {
            var b = _batch.Value!;
            var colliders = b.Colliders;
            colliders.Clear();
            foreach (var c in view.Query().With<SimTransform>().WithComponentId(GlobalComponentIds.PhysicsCollider).Build())
            {
                if (!view.IsAlive(c)) continue;
                if (PhysicalPresence.IsHidden(view, c)) continue;   // ⭐ CE-3110 I-2c (R-271) — an enclosed passenger is no cover
                if (Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(view, c)) continue;   // ⭐ CE-3748 (C-2)
                var p = view.GetComponentRO<SimTransform>(c).Position;
                colliders.Add((c, new Vector2(p.X, p.Y), _radius?.Invoke(view, c) ?? 0f));
            }
            b.Index.Build(colliders.Count, i => colliders[i].P, i => colliders[i].R);
            b.Rides.Build(view);
        }

        public bool IsVisible(ISimulationView view, Entity observer, Entity target)
        {
            var batch = _batch.Value!;
            var a3 = view.GetComponentRO<SimTransform>(observer).Position;
            var b3 = view.GetComponentRO<SimTransform>(target).Position;
            var a = new Vector2(a3.X, a3.Y);
            var b = new Vector2(b3.X, b3.Y);
            batch.Index.Query(a, b, batch.Near);
            foreach (int k in batch.Near)
            {
                var (e, p, r) = batch.Colliders[k];
                if (e.Index == observer.Index || e.Index == target.Index || batch.Rides.Together(e, observer) || batch.Rides.Together(e, target)) continue;
                if (LosGeometry.LegacyCrossing(a, b, p, r)) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// ⭐⭐⭐ <b>Sight through the terrain world</b> — the 3-D strategy (docs/DESIGN_Terrain_World.md §4.3, R-181/R-182).
    /// The sight line runs from the observer's EYE to the middle of the target's silhouette, both raised from the
    /// entity's Z by a height that follows POSTURE (🔒 <i>"infantry can lay on ground or squat, sensor height must
    /// follow posture"</i>). It is blocked by the terrain world (buildings and walls within their height, slabs
    /// and ramps it passes through) and by entity colliders within THEIR height
    /// (<see cref="PhysicsCollider.Height"/>; 0 = unknown, which blocks at every height exactly as before).
    /// <para>⚠ The world arrives through <c>worldSource</c>, not the view: the strategy runs inside a background
    /// module's scoped view, which exposes no singletons. The parsed <see cref="TerrainWorld"/> is immutable and is
    /// replaced by reference on a terrain load, so reading it from the background thread sees one whole world.</para>
    /// </summary>
    public sealed class TerrainWorldLosStrategy : ILosStrategy
    {
        /// <summary>Eye heights when the entity carries no <see cref="SensorMount"/> — a standing, crouched and
        /// prone soldier.</summary>
        public static readonly SensorMount DefaultMount = new()
        {
            Standing = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding,   // ⭐ Stage 0 — one home for the defaults
            Crouched = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched,
            Prone    = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightProne,
        };

        private readonly Func<ISimulationView, Fdp.Toolkit.World.IWorldQuery?> _worldSource;   // ⭐ CE-1035 Q2 — the world query, per batch view
        private readonly Func<ISimulationView, Entity, float>? _radius;
        private readonly Func<ISimulationView, Entity, float>? _height;
        private readonly Func<ISimulationView, Entity, float>? _hull;
        private readonly Func<ISimulationView, Entity, StanceId>? _stance;
        // ⭐⭐ CE-1160 — the BATCH is per calling thread (the CE-1055 rule, BroadphaseCache): the EQS solver runs this on its background
        //   thread and the map's EQS verdict (EqsSensorGizmo, CE-3143) on the draw thread, through the SAME template. 📐 Shared, one
        //   caller rebuilt the colliders while the other read them: ArgumentOutOfRangeException in ColliderOcclusion.Blocking (user,
        //   2026-10-16), after frames of "1 frame in few seconds". Per thread, neither touches the other's batch.
        private sealed class Batch
        {
            public readonly ColliderOcclusion Occlusion = new();   // ⭐ CE-1032 — the 3-D collider test, shared with fragments (W-6′)
            // ⭐ R-219 — bound to the BATCH's view (its doors; a background perception batch runs on its snapshot)
            public Fdp.Toolkit.World.IWorldQuery? World;
            public readonly List<Fdp.Toolkit.World.TraceCrossing> ExplainScratch = new();
            /// <summary>⭐ CE-2244 — a terrain is still loading on this node: nothing is judged visible (its walls are not in yet).</summary>
            public bool Blind;
        }
        private readonly System.Threading.ThreadLocal<Batch> _batch = new(() => new Batch());
        private readonly Func<bool>? _terrainPending;

        /// <param name="worldSource">The terrain world now resident; null result = no terrain (colliders only).</param>
        /// <param name="colliderRadiusReader">Collider radius (as the planar strategy).</param>
        /// <param name="colliderHeightReader">Collider height above its Z; 0 = unknown (blocks at any height).</param>
        /// <param name="stanceReader">The entity's current posture. ⚠ Null = Standing — no host composes the stance
        /// runtime yet, so nothing writes <c>StanceStatus</c> on a perception node (<c>CE-3010</c>).</param>
        /// <param name="hullHeightReader">⭐ <c>CE-3116</c> — the height a TARGET's body profile scales by (0 = by posture); null = the
        /// collider height. <see cref="PhysicsColliderReaders.HullHeight"/> on every live host: a person's collider is not a hull.</param>
        public TerrainWorldLosStrategy(
            Func<ISimulationView, Fdp.Toolkit.World.IWorldQuery?> worldSource,
            Func<ISimulationView, Entity, float>? colliderRadiusReader = null,
            Func<ISimulationView, Entity, float>? colliderHeightReader = null,
            Func<ISimulationView, Entity, StanceId>? stanceReader = null,
            Func<ISimulationView, Entity, float>? hullHeightReader = null,
            Func<bool>? terrainPending = null)
        {
            _worldSource = worldSource ?? throw new ArgumentNullException(nameof(worldSource));
            _terrainPending = terrainPending;
            _radius = colliderRadiusReader;
            _height = colliderHeightReader;
            _hull = hullHeightReader ?? colliderHeightReader;
            _stance = stanceReader;
        }

        /// <summary>
        /// ⭐ The composition every ECS host uses: the terrain world read from <paramref name="world"/>'s
        /// singleton, colliders read from <see cref="PhysicsCollider"/>.
        /// </summary>
        /// <summary>The policy over a bare terrain (tests, tools): the batch view's doors bound through <see cref="TerrainWorldQuery"/>.</summary>
        public TerrainWorldLosStrategy(
            Func<TerrainWorld?> terrainSource,
            Func<ISimulationView, Entity, float>? colliderRadiusReader = null,
            Func<ISimulationView, Entity, float>? colliderHeightReader = null,
            Func<ISimulationView, Entity, StanceId>? stanceReader = null,
            Func<ISimulationView, Entity, float>? hullHeightReader = null)
            : this(OverTerrain(terrainSource ?? throw new ArgumentNullException(nameof(terrainSource))),
                colliderRadiusReader, colliderHeightReader, stanceReader, hullHeightReader) { }

        private static Func<ISimulationView, Fdp.Toolkit.World.IWorldQuery?> OverTerrain(Func<TerrainWorld?> source)
            => view => source() is { } w ? TerrainWorldQuery.ForView(view, w) : null;   // ⭐ CE-3219 part 3 — doors AND clouds

        /// <summary>⭐ <c>CE-4617</c> — the world query <see cref="ForLiveWorld"/>'s sight reads, for another test that must ask the SAME world
        /// (the radar's clutter floor reads its ground height).</summary>
        public static Func<ISimulationView, Fdp.Toolkit.World.IWorldQuery?> LiveWorldQuery(EntityRepository world)
            => OverTerrain(TerrainWorldSource.Live(world));

        public static TerrainWorldLosStrategy ForLiveWorld(
            EntityRepository world, Func<ISimulationView, Entity, StanceId>? stanceReader = null)
            => new(
                OverTerrain(TerrainWorldSource.Live(world)),   // CE-3018 — the one live source, shared with the perception grid; ⭐ Q2 — asked through IWorldQuery
                PhysicsColliderReaders.Radius,
                PhysicsColliderReaders.BlockerHeight,   // ⭐ CE-2340 — a man lying down blocks only up to a lying body
                stanceReader ?? Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of,    // ⭐ Stage 4 — the logical stance (§3f)
                PhysicsColliderReaders.HullHeight,                                              // ⭐ CE-3116 — a person by posture
                TerrainWorldSource.Pending(world));                                             // ⭐ CE-2244 — no sight while the terrain loads

        public void BeginBatch(ISimulationView view)
        {
            var batch = _batch.Value!;
            batch.World = _worldSource(view);
            batch.Blind = _terrainPending?.Invoke() == true;   // ⭐ CE-2244 — read once per batch, like the world
            batch.Occlusion.Build(view, _radius, _height);
        }

        /// <summary>The height of the entity's eye above its Z for its current posture.</summary>
        public float EyeHeight(ISimulationView view, Entity e)
            => EyeHeightFor(view, e, _stance?.Invoke(view, e) ?? StanceId.Standing);

        /// <summary>
        /// The point on the target the line aims at: half its collider height when it has one (a vehicle), else
        /// half its eye height for its posture (a prone soldier presents a prone silhouette).
        /// </summary>
        public float AimHeight(ISimulationView view, Entity e)
            => AimHeightFor(view, e, _stance?.Invoke(view, e) ?? StanceId.Standing, _hull?.Invoke(view, e) ?? 0f);

        /// <summary>
        /// ⭐ THE eye-height rule for <paramref name="stance"/> — the <see cref="SensorMount"/>, else <see cref="DefaultMount"/>.
        /// ⭐ Buildings §3d P2 (R-217): the fire chain raises the shot's muzzle by the SAME rule (§3f — one profile for being seen
        /// and being shot), so a target the shooter sees over a low wall is a target its round clears the wall to.
        /// </summary>
        public static float EyeHeightFor(ISimulationView view, Entity e, StanceId stance)
        {
            bool registered = view is not EntityRepository repo || repo.IsComponentTypeRegistered<SensorMount>();   // a combat-only world may not register it
            var mount = registered && view.HasComponent<SensorMount>(e) ? view.GetComponentRO<SensorMount>(e) : DefaultMount;
            return mount.For(stance);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3257</c> (BR-5, hit location §13 LN-3) — THE eye POSITION of <paramref name="e"/> for <paramref name="stance"/>: his feet,
        /// raised by <see cref="EyeHeightFor"/>, moved sideways by his lean (<see cref="Fdp.Toolkit.Combat.Leans"/>). ⛔ The eye was rebuilt at
        /// every site (<c>pos.Z += EyeHeightFor(...)</c>); sight, the round (<c>ShotOrigin.Eye</c>), the ammunition choice and command guidance
        /// now take it from here, so a man who sees round a corner also shoots round it.
        /// </summary>
        public static Vector3 EyeOf(ISimulationView view, Entity e, StanceId stance)
        {
            var eye = view.GetComponentRO<SimTransform>(e).Position;
            float h = EyeHeightFor(view, e, stance);
            if (view is EntityRepository sea && Fdp.Toolkit.Motion.Dives.ParamsOf(sea, e) is { } dive && Fdp.Toolkit.Motion.Dives.DepthOf(sea, e) > 1f) h = dive.MastM;   // ⭐ CE-19010 (US-10) — dived, it looks through its mast
            eye.Z += h;
            return eye + Fdp.Toolkit.Combat.Leans.Offset(view, e, stance, h, h);
        }

        /// <summary>⭐ THE aim-point rule: half <paramref name="colliderHeight"/> when known (&gt; 0), else half the eye height for
        /// <paramref name="stance"/>. Shared by sight (<see cref="AimHeight"/>) and fire (R-217).</summary>
        public static float AimHeightFor(ISimulationView view, Entity e, StanceId stance, float colliderHeight)
            => colliderHeight > 0f ? colliderHeight * 0.5f : EyeHeightFor(view, e, stance) * 0.5f;

        /// <summary>One body point the sight line was tested against, and its verdict.</summary>
        /// <param name="TerrainTransmittance">⭐ CE-1035 Q2 — the product of the crossings' sight transmittance, null when no world is resident.</param>
        /// <param name="Crossed">What the line passes through (the world query's crossings, descriptive), null when no world is resident.</param>
        public readonly record struct LosPoint(float Height, Vector3 Aim, bool Clear, float? TerrainTransmittance,
            IReadOnlyList<Fdp.Toolkit.World.TraceCrossing>? Crossed, Entity? BlockingEntity, string Verdict);

        /// <summary>⭐ Tuning T-4 / Stage 4 — why a line of sight is (not) clear: the eye, the stances, and every body point's own verdict.</summary>
        public sealed record LosExplanation(bool Visible, Vector3 Eye, StanceId ObserverStance, StanceId TargetStance, float EyeHeight,
            IReadOnlyList<LosPoint> Points, string Verdict)
        {
            /// <summary>The first clear point, else the first point (what a single-line reader expects).</summary>
            public Vector3 Aim => (Points.FirstOrDefault(p => p.Clear) is { Height: > 0f } c ? c : Points[0]).Aim;
            public float? TerrainTransmittance => (Points.FirstOrDefault(p => p.Clear) is { Height: > 0f } c ? c : Points[0]).TerrainTransmittance;
            public Entity? BlockingEntity => Visible ? null : Points[0].BlockingEntity;
        }

        /// <summary>
        /// ⭐ Tuning T-4 (<c>GET /perception/los</c>) — the SAME decision as <see cref="IsVisible"/>, with its evidence. Call
        /// <see cref="BeginBatch"/> first. The terrain part is <see cref="TerrainWorld.QuerySight"/>, which agrees with
        /// <see cref="TerrainWorld.SegmentBlocked"/> by construction (rail <c>TerrainWorldTests.Stage3_*</c>).
        /// </summary>
        public LosExplanation Explain(ISimulationView view, Entity observer, Entity target)
        {
            var so = _stance?.Invoke(view, observer) ?? StanceId.Standing;
            var st = _stance?.Invoke(view, target) ?? StanceId.Standing;
            float eh = EyeHeight(view, observer);
            var eye = EyeOf(view, observer, so);   // ⭐ CE-3257 — the leaning eye
            var points = new List<LosPoint>();
            var batch = _batch.Value!;
            var world = batch.World;
            var scratch = batch.ExplainScratch;
            var occlusion = batch.Occlusion;
            foreach (var aim in BodyPoints(view, target, st))
            {
                // ⭐ CE-1035 Q2 — the world query (bound to the batch view's doors, R-219): the verdict is SightBlocked, the SAME question
                //   IsVisible asks; the crossings and their product are the explanation.
                float? transmittance = null;
                IReadOnlyList<Fdp.Toolkit.World.TraceCrossing>? crossed = null;
                bool terrainBlocks = false;
                if (batch.Blind)   // ⭐ CE-2244
                {
                    points.Add(new(aim.Z - view.GetComponentRO<SimTransform>(target).Position.Z, aim, false, null, null, null, "not judged: the terrain is still loading on this node"));
                    continue;
                }
                if (world != null)
                {
                    world.Trace(eye, aim, Fdp.Toolkit.World.TracePurpose.Sight, scratch);
                    float product = 1f;
                    foreach (var c in scratch) product *= c.Loss;
                    transmittance = product;
                    crossed = scratch.ToArray();
                    terrainBlocks = world.SightBlocked(eye, aim);
                }
                float height = aim.Z - view.GetComponentRO<SimTransform>(target).Position.Z;
                if (terrainBlocks)
                {
                    points.Add(new(height, aim, false, transmittance, crossed, null, $"blocked by terrain: transmittance {transmittance:0.###} < {TerrainWorld.SightThreshold}"));
                    continue;
                }
                var blocker = occlusion.Blocking(eye, aim, observer, target, out bool unknownHeight);
                points.Add(blocker is { } b
                    ? new(height, aim, false, transmittance, crossed, b, unknownHeight ? "blocked by an entity of unknown height" : "blocked by an entity within its height")
                    : new(height, aim, true, transmittance, crossed, null, transmittance == null ? "clear (no terrain resident)" : $"clear: transmittance {transmittance:0.###} ≥ {TerrainWorld.SightThreshold}"));
            }
            bool visible = points.Any(p => p.Clear);
            return new(visible, eye, so, st, eh, points,
                visible ? $"seen: {points.Count(p => p.Clear)} of {points.Count} body points clear" : $"not seen: all {points.Count} body points blocked");
        }

        /// <summary>
        /// ⭐ Buildings Stage 4 (§3f, W5) — the target's BODY POINTS for its stance, as world positions: fractions of that stance's eye
        /// height (standing ≈ 0.2/0.9/1.7 m, crouched ≈ 0.2/0.6/1.1, prone ≈ 0.15/0.35 — the top is the eye, R-246), or of its collider height for a vehicle. The
        /// SAME profile for being seen as for being shot at (fire aims at the mid-silhouette, <see cref="AimHeightFor"/>).
        /// </summary>
        public IEnumerable<Vector3> BodyPoints(ISimulationView view, Entity target, StanceId stance)
        {
            var points = new List<Vector3>(3);
            BodyProfile.Points(view, target, stance, _hull?.Invoke(view, target) ?? 0f, points);
            return points;
        }

        public bool IsVisible(ISimulationView view, Entity observer, Entity target) => Count(view, observer, target, firstOnly: true, out _) > 0;

        /// <summary>⭐ <c>CE-3260</c> (§5.7 AQ-4) — every body point walked, not only to the first clear one.</summary>
        public int VisiblePoints(ISimulationView view, Entity observer, Entity target, out int total) => Count(view, observer, target, firstOnly: false, out total);

        private int Count(ISimulationView view, Entity observer, Entity target, bool firstOnly, out int total)
        {
            total = 0;
            int clear = 0;
            var eye = EyeOf(view, observer, _stance?.Invoke(view, observer) ?? StanceId.Standing);   // ⭐ CE-3257 — the leaning eye
            var basePos = view.GetComponentRO<SimTransform>(target).Position;
            var stance = _stance?.Invoke(view, target) ?? StanceId.Standing;
            float collider = _hull?.Invoke(view, target) ?? 0f;
            float scale = collider > 0f ? collider : EyeHeightFor(view, target, stance);
            bool leans = collider <= 0f && Fdp.Toolkit.Combat.Leans.SignOf(view, target, stance) != 0;   // ⭐ CE-3257 LN-4
            var batch = _batch.Value!;
            var world = batch.World;
            var occlusion = batch.Occlusion;
            if (batch.Blind)   // ⭐⭐ CE-2244 — the terrain is still loading here: its walls are not in, so nothing is judged seen
            {
                foreach (float _ in BodyProfile.Fractions(stance, collider > 0f)) total++;
                return 0;
            }
            // ⭐ CE-3786 — the observer's and the target's OWN frames are skipped (a carrier sees out of, and is seen past, its own hull); restored after
            var askerBefore = Fdp.Toolkit.Terrain.TerrainWorld.Asker; var targetBefore = Fdp.Toolkit.Terrain.TerrainWorld.Target;
            Fdp.Toolkit.Terrain.TerrainWorld.Asker = observer; Fdp.Toolkit.Terrain.TerrainWorld.Target = target;
            try
            {
                // ⭐ Stage 4 — SEEN when ANY body point's line is clear (a standing man's head over a 1.2 m wall is seen); ⭐ CE-3260 — and HOW MANY
                foreach (float f in BodyProfile.Fractions(stance, collider > 0f))
                {
                    total++;
                    var aim = basePos with { Z = basePos.Z + f * scale };
                    if (leans) aim += Fdp.Toolkit.Combat.Leans.Offset(view, target, stance, f * scale, scale);
                    if (world != null && world.SightBlocked(eye, aim)) continue;
                    if (occlusion.Blocking(eye, aim, observer, target, out _) != null) continue;
                    clear++;
                    if (firstOnly) return clear;
                }
                return clear;
            }
            finally { Fdp.Toolkit.Terrain.TerrainWorld.Asker = askerBefore; Fdp.Toolkit.Terrain.TerrainWorld.Target = targetBefore; }
        }
    }

    /// <summary>
    /// ⭐⭐ WS-4 (R-271, DESIGN_Weapon_Systems §9 "riders") — who RIDES TOGETHER for sight and blast shadow: a carrier and everyone
    /// embarked on it (its gunner, its station weapon, a carried casualty) are one body. 📌 Found by the split-cluster rail: an
    /// OPEN cabin's passengers are colliders (I-2c: exposed — seen and hit), and the gunner standing at the pickup's own position
    /// blocked the pickup's sight, and the pickup the gunner's — a technical with its crew aboard saw nothing. The line of FIRE
    /// already had the rule (<c>LineOfFire.RidesWith</c>); this is the same rule for the line of SIGHT.
    /// </summary>
    public sealed class RideGroups
    {
        private readonly Dictionary<int, int> _carrierOf = new();
        private readonly Dictionary<int, int> _frameOf = new();   // ⭐ CE-3748 — who stands in which frame (Aboard)
        private readonly HashSet<int> _fittings = new();          // ⭐ CE-13148 — the guns on their mounts (Riding.IsFitting)

        /// <summary>Records every embarked entity's carrier and every standing body's frame (by index — the skip convention of the colliders).</summary>
        public void Build(ISimulationView view)
        {
            _carrierOf.Clear();
            _frameOf.Clear();
            _fittings.Clear();
            var repo = view as EntityRepository;
            if (repo == null || repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>())
                foreach (var e in view.Query().With<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>().Build())
                {
                    _carrierOf[e.Index] = view.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e).VehicleEntity.Index;
                    if (repo != null && Fdp.Toolkit.Behavior.Riding.IsFitting(repo, e)) _fittings.Add(e.Index);
                }
            // ⭐⭐ CE-3748 (Vehicles_With_Decks H-2 / C-1) — a man STANDING in a frame (a landing craft's well) rides with it: its hull does not blind him
            if (repo == null || repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>())
                foreach (var e in view.Query().With<Fdp.Toolkit.Terrain.Aboard>().Build())
                {
                    var f = view.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(e).Frame.Resolve(view);
                    if (!f.IsNull) _frameOf[e.Index] = f.Index;
                }
        }

        /// <summary>The index of the body <paramref name="index"/> rides as: its SEAT carrier's, or its own.</summary>
        public int GroupOf(int index) => _carrierOf.TryGetValue(index, out var carrier) ? carrier : index;

        /// <summary>
        /// Does collider <paramref name="collider"/> ride with <paramref name="skip"/> — its carrier at any depth (seat or frame), its rider, a seat-mate?
        /// ⭐ C-1: two men standing in one frame do not (the <see cref="Fdp.Toolkit.Behavior.Riding"/> rule, on the batch's index maps).
        /// </summary>
        public bool Together(Entity collider, Entity skip)
            => skip.Index >= 0 && (GroupOf(collider.Index) == GroupOf(skip.Index) || Carries(collider.Index, skip.Index) || Carries(skip.Index, collider.Index)
                || (_fittings.Contains(collider.Index) && Carries(GroupOf(collider.Index), skip.Index)));

        private int Up(int index) => _carrierOf.TryGetValue(index, out var c) ? c : _frameOf.TryGetValue(index, out var f) ? f : -1;

        private bool Carries(int carrier, int index)
        {
            if (_frameOf.Count == 0) return false;   // no one stands in a frame: the seat groups already answer
            for (int i = 0; i < Fdp.Toolkit.Behavior.Riding.MaxDepth; i++)
            {
                index = Up(index);
                if (index < 0) return false;
                if (index == carrier) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1032</c> (R-225 W-6′) — THE 3-D collider test, ONE implementation for sight and for fragments, so the two never
    /// disagree about what hides a body: every <see cref="PhysicsCollider"/> is an upright cylinder (radius, and
    /// <see cref="PhysicsCollider.Height"/> above its Z — 0 = unknown, which blocks at every height). Moved verbatim out of
    /// <see cref="TerrainWorldLosStrategy"/>. ⚠ Not the raycast batch (<c>RaycastSolverSystem</c> is 2-D and resolves a tick later).
    /// <para>Build once per batch (<see cref="Build"/>), then ask per line; not thread-safe — one instance per caller.</para>
    /// </summary>
    [Fdp.Core.WorldDerived("collider list/index rebuilt from world at each Build() call")]
    public sealed class ColliderOcclusion
    {
        private readonly List<(Entity E, Vector3 P, float R, float H)> _colliders = new();
        private readonly RideGroups _rides = new();   // ⭐ WS-4 — riders and their carrier do not hide each other
        private readonly ColliderIndex _index = new();   // ⭐ CE-3032 — the colliders near the segment, not all of them
        private readonly List<int> _near = new();

        /// <summary>
        /// A skip argument that matches no collider — a terrain burst has no struck entity. ⛔ Not <see cref="Entity.Null"/>: index 0 is a
        /// real entity, and a handle a background solver rebuilds from an id can carry generation 0 (<see cref="Entity.IsNull"/>), so
        /// neither "index 0" nor "IsNull" may mean "nobody" (📌 the second silently blinded every visual sensor, CE-1032).
        /// </summary>
        public static readonly Entity Nobody = new(-1, 0);

        /// <summary>The skip is by INDEX — as the sight test always compared (a rebuilt handle's generation is not reliable).</summary>
        private static bool Skips(Entity e, Entity skip) => e.Index == skip.Index;

        /// <summary>Colliders gathered by the last <see cref="Build"/>.</summary>
        public int Count => _colliders.Count;

        /// <summary>Gathers every live collider of <paramref name="view"/>; <paramref name="include"/> = null takes them all.</summary>
        public void Build(ISimulationView view, Func<ISimulationView, Entity, float>? radius, Func<ISimulationView, Entity, float>? height,
            Func<ISimulationView, Entity, bool>? include = null)
        {
            _colliders.Clear();
            foreach (var c in view.Query().With<SimTransform>().WithComponentId(GlobalComponentIds.PhysicsCollider).Build())
            {
                if (!view.IsAlive(c)) continue;
                if (PhysicalPresence.IsHidden(view, c)) continue;   // ⭐ CE-3110 I-2c (R-271) — an enclosed passenger is no cover
                if (Fdp.Toolkit.Terrain.TerrainObstacles.IsObstacle(view, c)) continue;   // ⭐ CE-3136 P-7a — terrain now (R-243), by its material
                if (Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(view, c)) continue;     // ⭐ CE-3748 (C-2) — its layout's pieces hide and shield, not its collider
                if (include != null && !include(view, c)) continue;
                _colliders.Add((c, view.GetComponentRO<SimTransform>(c).Position,
                    radius?.Invoke(view, c) ?? 0f, height?.Invoke(view, c) ?? 0f));
            }
            _index.Build(_colliders.Count, i => new Vector2(_colliders[i].P.X, _colliders[i].P.Y), i => _colliders[i].R);
            _rides.Build(view);
        }

        /// <summary>
        /// The first collider (other than <paramref name="skipA"/> and <paramref name="skipB"/>) the line
        /// <paramref name="from"/>→<paramref name="to"/> passes through within its height, or null.
        /// </summary>
        public Entity? Blocking(Vector3 from, Vector3 to, Entity skipA, Entity skipB, out bool unknownHeight)
        {
            unknownHeight = false;
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            _index.Query(a, b, _near);
            foreach (int k in _near)
            {
                var (e, p, r, h) = _colliders[k];
                if (Skips(e, skipA) || Skips(e, skipB) || _rides.Together(e, skipA) || _rides.Together(e, skipB)) continue;
                if (!LosGeometry.SegmentCircle(a, b, new Vector2(p.X, p.Y), r, out float t0, out float t1)) continue;
                if (h <= 0f) { unknownHeight = true; return e; }   // unknown height — blocks, as before
                float z0 = from.Z + ((to.Z - from.Z) * t0);
                float z1 = from.Z + ((to.Z - from.Z) * t1);
                if (MathF.Min(z0, z1) < p.Z + h && MathF.Max(z0, z1) > p.Z) return e;
            }
            return null;
        }

        /// <summary>
        /// ⭐ W-7′ — the collider on the horizontal line <paramref name="from"/>→<paramref name="to"/> (other than the two skipped)
        /// that casts the deepest blast SHADOW onto <paramref name="to"/>: one whose top stands above <paramref name="topZ"/> (the
        /// target's highest body point). Returns false when none does; else <paramref name="best"/> = the smallest
        /// <paramref name="factor"/>(its height above <paramref name="baseZ"/>, the horizontal distance from it to <paramref name="to"/>)
        /// — <c>AreaEffect.ShadowFactor</c>. An unknown-height collider is not a shadow (it says nothing about how tall it is).
        /// </summary>
        public bool Shadow(Vector3 from, Vector3 to, Entity skipA, Entity skipB, float topZ, float baseZ, Func<float, float, float> factor,
            out float best)
        {
            best = 1f;
            bool any = false;
            var a = new Vector2(from.X, from.Y);
            var b = new Vector2(to.X, to.Y);
            float length = Vector2.Distance(a, b);
            _index.Query(a, b, _near);
            foreach (int k in _near)
            {
                var (e, p, r, h) = _colliders[k];
                if (Skips(e, skipA) || Skips(e, skipB) || _rides.Together(e, skipA) || _rides.Together(e, skipB) || h <= 0f) continue;
                if (p.Z + h <= topZ) continue;
                if (!LosGeometry.SegmentCircle(a, b, new Vector2(p.X, p.Y), r, out float t0, out _)) continue;
                float f = factor(p.Z + h - baseZ, (1f - t0) * length);
                if (f < best) { best = f; any = true; }
            }
            return any;
        }
    }

    /// <summary>
    /// ⭐ Buildings Stage 4 (§3f) — the body profile: the heights, as fractions, a target is sampled at for its stance. Soldiers scale
    /// by their eye height for the stance; a target with a collider height (a vehicle) by that height.
    /// </summary>
    public static class BodyProfile
    {
        // ⭐ CE-3144 D16 (R-246) — the TOP point is the EYE: "if your eye sees out, your head shows" — a line of sight is the same
        //   segment both ways. ⛔ SUPERSEDED: tops at 0.94 / 0.91 / 0.86 of the eye (1.6 / 1.0 / 0.3 m) — BELOW the eye, so a man
        //   crouched at an upstairs window saw the street and could never be seen from it.
        private static readonly float[] s_standing = { 0.12f, 0.53f, 1.0f };    // ≈ 0.2 / 0.9 / 1.7 m at a 1.7 m eye
        private static readonly float[] s_crouched = { 0.18f, 0.55f, 1.0f };    // ≈ 0.2 / 0.6 / 1.1 m at 1.1 m
        private static readonly float[] s_prone    = { 0.43f, 1.0f };           // ≈ 0.15 / 0.35 m at 0.35 m
        private static readonly float[] s_hull     = { 0.25f, 0.5f, 0.85f };    // a vehicle's collider height

        /// <summary>The fractions for <paramref name="stance"/> (or the hull, for a target with a collider height).</summary>
        public static IReadOnlyList<float> Fractions(StanceId stance, bool hull)
            => hull ? s_hull : stance switch { StanceId.Prone => s_prone, StanceId.Crouched => s_crouched, _ => s_standing };

        /// <summary>
        /// ⭐ THE body points of <paramref name="target"/> as world positions (cleared, then filled): the stance's fractions of its eye
        /// height, or of <paramref name="hullHeight"/> when that is &gt; 0 (a vehicle — <c>PhysicsColliderReaders.HullHeight</c>).
        /// Sight (<see cref="TerrainWorldLosStrategy.BodyPoints"/>) and the area effect (<c>CE-1032</c> W-6′) both read this.
        /// </summary>
        public static void Points(ISimulationView view, Entity target, StanceId stance, float hullHeight, List<Vector3> into)
        {
            into.Clear();
            var basePos = view.GetComponentRO<SimTransform>(target).Position;
            float scale = hullHeight > 0f ? hullHeight : TerrainWorldLosStrategy.EyeHeightFor(view, target, stance);
            foreach (float f in Fractions(stance, hullHeight > 0f))
            {
                var point = basePos with { Z = basePos.Z + f * scale };
                // ⭐ CE-3257 (LN-4) — a LEANING man's points lean with him: his top point is where his eye is (R-246)
                if (hullHeight <= 0f) point += Fdp.Toolkit.Combat.Leans.Offset(view, target, stance, f * scale, scale);
                into.Add(point);
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3136</c> P-2 (D2) — the height of a PERSON's body band above its feet for <paramref name="stance"/>: its highest
        /// body point (its eye: standing ≈ 1.7 m, crouched ≈ 1.1 m, prone ≈ 0.35 m — R-246). A round passing above it misses.
        /// </summary>
        public static float PersonTop(ISimulationView view, Entity person, StanceId stance)
        {
            var f = Fractions(stance, hull: false);
            return f[f.Count - 1] * TerrainWorldLosStrategy.EyeHeightFor(view, person, stance);
        }
    }

    internal static class LosGeometry
    {
        /// <summary>The batching system's original inline test, verbatim: true only when the segment CROSSES
        /// the circle's edge.</summary>
        public static bool LegacyCrossing(Vector2 start, Vector2 end, Vector2 center, float radius)
        {
            Vector2 d = end - start;
            Vector2 f = start - center;
            float a = Vector2.Dot(d, d);
            float b = 2f * Vector2.Dot(f, d);
            float c = Vector2.Dot(f, f) - radius * radius;
            float disc = b * b - 4f * a * c;
            if (disc < 0f) return false;
            float sqrtDisc = MathF.Sqrt(disc);
            float t1 = (-b - sqrtDisc) / (2f * a);
            float t2 = (-b + sqrtDisc) / (2f * a);
            return (t1 >= 0f && t1 <= 1f) || (t2 >= 0f && t2 <= 1f);
        }

        /// <summary>
        /// 2-D segment a→b against a circle; on a hit, the parameter interval [t0, t1] ⊆ [0, 1] of the segment
        /// inside the circle. ⭐ Unlike <see cref="LegacyCrossing"/> this also counts a segment that starts or
        /// ends inside the circle — the 3-D test needs the interval, not just the crossing.
        /// </summary>
        public static bool SegmentCircle(Vector2 a, Vector2 b, Vector2 c, float r, out float t0, out float t1)
        {
            t0 = t1 = 0f;
            Vector2 d = b - a;
            Vector2 f = a - c;
            float qa = Vector2.Dot(d, d);
            if (qa < 1e-12f) return false;
            float qb = 2f * Vector2.Dot(f, d);
            float qc = Vector2.Dot(f, f) - (r * r);
            float disc = (qb * qb) - (4f * qa * qc);
            if (disc < 0f) return false;
            float s = MathF.Sqrt(disc);
            float e0 = (-qb - s) / (2f * qa);
            float e1 = (-qb + s) / (2f * qa);
            t0 = MathF.Max(e0, 0f);
            t1 = MathF.Min(e1, 1f);
            return t0 <= t1;
        }
    }
}
