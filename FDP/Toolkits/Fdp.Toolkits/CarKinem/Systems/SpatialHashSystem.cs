using System;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace CarKinem.Systems
{
    /// <summary>
    /// Builds spatial hash grid from positions of physics-collidable entities each frame.
    /// Only entities that carry a <c>PhysicsCollider</c> component (component ID
    /// <see cref="GlobalComponentIds.PhysicsCollider"/>) are inserted, ensuring that
    /// non-collidable entities such as observation cameras, raw waypoints, and decoupled
    /// projectiles do not incur broadphase insertion cost.
    /// Publishes grid as singleton component.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class SpatialHashSystem : IEcsModuleSystem, IDisposable
    {
        /// <summary>The grid's current placement — a rail reads it; consumers read <c>SpatialGridData</c>.</summary>
        public GridGeometry Geometry => new(_grid.OriginX, _grid.OriginY, _grid.CellSize, _grid.Width, _grid.Height);

        [Fdp.Core.WorldDerived("grid cleared and refilled from world every frame")]
        private SpatialHashGrid _grid;

        // ⭐ CE-10006 (R-10029) — the aircraft beyond the grid this frame (rounds still meet them); fixed capacity, never reallocated
        [Fdp.Core.FrameScratch("the airborne entities outside the grid: refilled from index 0 each run and published with this frame's grid")]
        private Fdp.Core.Collections.NativeArray<Entity> _airOutside = new(SpatialHashConstants.MaxAirOutside, Allocator.Persistent);

        /// <summary>⭐ CE-10006 — aircraft beyond the grid this frame, still met by rounds (not counted in <see cref="Dropped"/>).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic count of air-outside entities, assigned each pass and read by rails")]
        public int AirOutside { get; private set; }

        // ⭐ CE-3018 — the terrain this grid was last fitted to (reference compare: a commit swaps the singleton object).
        private TerrainWorld? _fittedTo;

        // ⭐ CE-2193 — the colliders already warned about since the last fit: one warning per entity per terrain fit, never per frame.
        [Fdp.Core.FrameScratch("a warn-once log set (cleared on a new terrain fit); changes no behaviour")]
        private readonly System.Collections.Generic.HashSet<Entity> _warned = new();

        /// <summary>⭐ <c>CE-2193</c> — colliders the grid could NOT place this frame (outside it, or over its capacity): no round, near
        /// miss, avoidance or radius search can meet them. 0 when every collider is in.</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public int Dropped { get; private set; }

        /// <summary>⭐ <c>CE-2193</c> — warnings logged so far (one per dropped entity per terrain fit).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public int Warnings { get; private set; }

        public SpatialHashSystem()
        {
            // Grid dimensions and origin are defined in SpatialHashConstants.
            // GridWidth x CellSizeMeters = 1500 m X coverage; origin at (-750,-750)
            // centres the grid on world origin and covers larger scenario extents.
            _grid = SpatialHashGrid.Create(
                SpatialHashConstants.GridWidth,
                SpatialHashConstants.GridHeight,
                SpatialHashConstants.CellSizeMeters,
                SpatialHashConstants.MaxEntities,
                Allocator.Persistent,
                originX: SpatialHashConstants.OriginX,
                originY: SpatialHashConstants.OriginY,
                maxSide: SpatialHashConstants.MaxGridSide);   // ⭐ CE-5099 — allocated once; a terrain only sizes the used part
        }

        private bool _disposed;

        /// <summary>⭐ CE-5099 — a test seam: the grid's native memory has been freed.</summary>
        public bool IsDisposed => _disposed;

        /// <summary>
        /// ⭐ CE-5099 — frees the collider grid's native memory (≈ 17 MB at the 2048² cap — it was 0.35 MB at 300², so a never-freed grid did not matter
        /// then; it does now). Its owning module disposes it at teardown; nothing may read the grid (or the <c>SpatialGridData</c> copy) after. Idempotent.
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _grid.Dispose();
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(SpatialHashSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            // ⭐ CE-3018 (W9) — follow the resident terrain: on a new world, REBASE (same memory, new origin/cell) so an
            //    entity outside today's [-750,750)² is no longer silently missing from avoidance. Main thread, the grid's
            //    only writer — the same thread that already clears it every frame (docs/DESIGN_Terrain_World.md §4.4).
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (!ReferenceEquals(world, _fittedTo))
            {
                _fittedTo = world;
                var g = SpatialGridFit.For(
                    new Vector2(SpatialHashConstants.OriginX, SpatialHashConstants.OriginY),
                    SpatialHashConstants.GridWidth, SpatialHashConstants.GridHeight, SpatialHashConstants.CellSizeMeters, world,
                    _grid.MaxWidth, _grid.MaxHeight);
                _grid.Rebase(g.OriginX, g.OriginY, g.CellSize, g.Width, g.Height);
                _warned.Clear();   // ⭐ CE-2193 — a new fit: warn afresh about whoever is still outside it
            }

            _grid.Clear();

            // Query only physics-collidable entities (SimTransform + PhysicsCollider).
            // Using WithComponentId avoids a circular project dependency: FDP.Toolkit.Physics
            // already references FDP.Toolkit.CarKinem, so CarKinem cannot reference Physics.
            // GlobalComponentIds.PhysicsCollider is defined in Fdp.Core which CarKinem already references.
            var query = repo.Query()
                .With<SimTransform>()
                .WithComponentId(GlobalComponentIds.PhysicsCollider)
                .Build();

            Dropped = 0;
            int airOutside = 0;
            float maxRadius = 0f;   // ⭐ CE-3209 (HL-2) — the cell walk's pad
            foreach (var entity in query)
            {
                // ⭐ CE-3110 I-2c (R-271) — the collider hash is the door for bullets (RaycastSolverSystem), near misses, the radius search,
                //   network raycasts and avoidance: an enclosed passenger is not in it, so none of them can find, hit or avoid it.
                if (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, entity)) continue;
                var tf = repo.GetComponent<SimTransform>(entity);
                if (_grid.Add(entity, new Vector2(tf.Position.X, tf.Position.Y)))
                {
                    if (repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(entity))
                        maxRadius = MathF.Max(maxRadius, repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(entity).Radius);
                    continue;
                }
                // ⭐⭐ CE-2193 (DESIGN_Terrain_World §4.4) — a collider the grid cannot place is invisible to every round: SAY SO, once.
                //   ⛔ The grid is NOT widened to it: it follows the terrain by design (W9) — a unit off its terrain is an authoring
                //   error to surface, not to absorb. 📐 Measured live (ua-air-attack): a truck at (0, 6 000) took 0 of 1 358 rounds.
                // ⭐⭐ CE-10006 (air combat AC-8, R-10029) — an AIRCRAFT beyond the terrain is not an authoring error: a show's jets fight
                //   over the arena around a small range, an A-10 strikes from beyond the map edge. 📐 ac-dogfight-2v2: 233 gun rounds passed
                //   within ~1 m of the bandit's centre and none hit — the fight was outside this ±1 050 m grid. The few such bodies are kept
                //   aside and every round tests them (RaycastSolverSystem); a ground unit off its terrain stays the error below.
                if (airOutside < _airOutside.Length && Fdp.Toolkit.Motion.Locomotions.InAir(repo, entity))
                {
                    _airOutside[airOutside++] = entity;
                    if (repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(entity))
                        maxRadius = MathF.Max(maxRadius, repo.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(entity).Radius);
                    continue;
                }
                Dropped++;
                if (_warned.Add(entity))
                {
                    Warnings++;
                    Fdp.Core.Logging.FdpLog<SpatialHashSystem>.Warn(
                        $"[SpatialHash] Entity #{entity.Index} at ({tf.Position.X:F0}, {tf.Position.Y:F0}) is outside the collider grid " +
                        $"[{_grid.OriginX:F0}..{_grid.OriginX + _grid.Width * _grid.CellSize:F0}] × " +
                        $"[{_grid.OriginY:F0}..{_grid.OriginY + _grid.Height * _grid.CellSize:F0}] (or over its capacity): " +
                        "no round, avoidance or radius search can meet it.");
                }
            }

            // Publish as singleton (Data-Oriented pattern)
            AirOutside = airOutside;
            repo.SetSingleton(new SpatialGridData { Grid = _grid, MaxRadius = maxRadius, AirOutside = _airOutside, AirOutsideCount = airOutside });
        }
    }
}
