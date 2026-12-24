using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Perception.Systems
{
    /// <summary>
    /// Async module system that rebuilds the <see cref="PerceptionModule"/>'s private
    /// <see cref="SpatialHashGrid"/> from the current simulation snapshot each tick.
    /// <para>
    /// This system runs <b>first</b> inside <see cref="PerceptionModule.Tick"/> so that
    /// subsequent readers (e.g. the visual sensor's <see cref="VisionBroadphase"/>) can query the freshly
    /// rebuilt grid without touching the main-thread's <see cref="SpatialHashGrid"/> singleton.
    /// </para>
    /// <para>
    /// <b>SoD contract:</b> uses only <c>view.GetComponentRO&lt;SimTransform&gt;</c>.
    /// Zero direct world writes — all output is expressed through the shared native-memory
    /// backing of the grid struct passed in at construction time.
    /// </para>
    /// <para>
    /// <b>Struct-copy / shared-memory note:</b>
    /// <see cref="SpatialHashGrid"/> is a value type whose fields are
    /// <see cref="Fdp.Core.Collections.NativeArray{T}"/> wrappers around native pointers.
    /// Passing a struct copy here shares those native pointers with the caller's copy, so
    /// all <c>Clear()</c>, <c>Add()</c>, and <c>Remove()</c> mutations are visible to every
    /// other holder of a struct copy (e.g. the visual template's <c>VisualSensorGenerator</c>).
    /// <see cref="EntityCount"/> and <see cref="SpatialHashGrid.FreeListCount"/> are updated
    /// locally in this system's copy; they do not need to match the caller's copy because
    /// <c>QueryNeighbors</c> iterates linked-list chains, not a count-bounded range.
    /// </para>
    /// <para>
    /// <b>Incremental update strategy (BATCH-09 / BATCH-10):</b>
    /// Per-entity delta tracking avoids the O(n) <c>Clear()</c>+re-insert when only a subset
    /// of entities have moved.  Keying <c>_prevPositions</c> by the full <see cref="Entity"/>
    /// handle (Index + Generation) rather than <c>Index</c> alone prevents stale-position
    /// mismatches when entity count stays constant but an index is recycled (destroy + create
    /// same count).
    /// <list type="bullet">
    ///   <item><b>Static frame (nothing moved):</b> O(n) dirty-scan, no grid writes — early exit.</item>
    ///   <item><b>Partial movement (k &lt; n entities moved):</b> O(k) <c>Remove</c>+<c>Add</c> pairs.
    ///     Each <c>Remove</c> is O(cell_chain_length) ≈ O(1) for a well-tuned grid.</item>
    ///   <item><b>Count changed (spawn/destroy):</b> full <c>Clear()</c>+re-insert — entity-level
    ///     bookkeeping is invalidated when the entity set changes.</item>
    ///   <item><b>Index recycled at stable count:</b> the new entity has a different
    ///     <c>Generation</c>, so <c>_prevPositions.TryGetValue</c> misses and the new entity
    ///     is treated as a fresh insert.  <c>_liveByIndex</c> (a
    ///     <c>Dictionary&lt;int,&nbsp;Entity&gt;</c> keyed by <c>entity.Index</c>) detects that
    ///     the slot owner has changed and calls <c>_grid.Remove</c> for the dead entity's
    ///     last-known position before the new entity is inserted — ensuring
    ///     <c>QueryNeighbors</c> never returns a stale dead-entity handle (BATCH-11
    ///     stale-slot fix).</item>
    ///   <item><b>Worst case (all entities moved):</b> identical cost to the old full-rebuild
    ///     path, but now with the added benefit of free-list slot reuse reducing allocation
    ///     pressure in the underlying <see cref="SpatialHashGrid.EntityCount"/> counter.</item>
    /// </list>
    /// Memory cost: one <see cref="Vector2"/> per live entity in <c>_prevPositions</c>.
    /// </para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Manual)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public class LocalGridBuilderSystem : IEcsModuleSystem
    {
        // Value-copy of the PerceptionModule's grid struct.
        // Shares native-memory pointers with the caller's copy and the visual template's copy.
        [Fdp.Core.WorldDerived("spatial grid rebuilt from world by FullRebuild when state empty")]
        private SpatialHashGrid _grid;

        // Per-entity position tracking: full Entity handle (Index + Generation) → last known XY position.
        // Keyed by the complete Entity struct so that index reuse after destroy+create at a stable
        // entity count does not incorrectly match the previous entity's position.
        [Fdp.Core.WorldDerived("incremental-update cache; rebuilt from world, cleared on WorldEpoch")]
        private readonly Dictionary<Entity, Vector2> _prevPositions;
        [Fdp.Core.WorldDerived("change-detect for full rebuild; -1 forces rebuild")]
        private int _lastEntityCount = -1;

        // ⭐ CE-3018 — the terrain the grid is fitted to, and the placement it had at composition.
        private readonly Func<TerrainWorld?>? _terrainSource;
        private readonly GridGeometry _defaultGeometry;
        private TerrainWorld? _fittedTo;

        // ⭐ CE-2194 — the entities already warned about since the last fit: one warning per entity per terrain fit, never per frame.
        [Fdp.Core.WorldDerived("warn-once set, log throttle")]
        private readonly HashSet<Entity> _warned = new();

        /// <summary>⭐ <c>CE-2194</c> — warnings logged so far (one per entity the perception grid could not place, per terrain fit).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter — read by tests and diagnostics only")]
        public int Warnings { get; private set; }

        // Maps entity Index → the currently live entity occupying that index.
        // Used during the incremental path to detect and evict stale grid slots left
        // when an old entity is destroyed and a new one reuses the same index at a
        // stable entity count (the count-unchanged path skips FullRebuild).
        [Fdp.Core.WorldDerived("slot-owner cache rebuilt by FullRebuild")]
        private readonly Dictionary<int, Entity> _liveByIndex;
        private int _epoch;   // ⭐ CE-3294 — the world the remembered positions describe (the snapshot carries the epoch)

        /// <summary>
        /// Initialises the builder with a copy of the module's private grid.
        /// Ownership of the underlying native memory remains with <see cref="PerceptionModule"/>.
        /// </summary>
        /// <param name="terrainSource">⭐ CE-3018 (W9) — the live resident terrain (<see cref="TerrainWorldSource.Live"/>). When it
        /// changes, this system — the perception grid's only writer, on the perception thread — REBASES the grid to cover it
        /// and rebuilds. Null ⇒ the grid keeps its composition-time placement (a host with no terrain).</param>
        public LocalGridBuilderSystem(SpatialHashGrid grid, Func<TerrainWorld?>? terrainSource = null)
        {
            _grid = grid;
            _terrainSource = terrainSource;
            _defaultGeometry = new GridGeometry(grid.OriginX, grid.OriginY, grid.CellSize, grid.Width, grid.Height);
            _prevPositions = new Dictionary<Entity, Vector2>();
            _liveByIndex   = new Dictionary<int, Entity>();
        }

        /// <inheritdoc/>
        public void Execute(ISimulationView view, float deltaTime)
        {
            // ⭐ CE-2125 (R-272) / CE-3110 I-2c (R-271) — a unit is not a body and an enclosed passenger is not visible: every pass skips
            //   PhysicalPresence.IsHidden, and the incremental pass EVICTS an entity that became hidden (a boarding cancelled by a spawn
            //   keeps the count equal, so the count check alone would leave it in the grid).
            var query = view.Query().With<SimTransform>().Build();

            // ⭐ CE-3294 — a reload is a new world under the same handles: forget every remembered position and rebuild
            // ⭐ CE-4694 ① — the terrain fit comes FIRST: the first tick of a world is an epoch move, and its rebuild ran on the
            //   composition-time placement ([0..1000]²) before the fit — 📐 measured on stechovice-battle: 4 455 "outside the
            //   perception grid" warnings in that one tick (everyone past 1 km unseen for it), then the fit and silence.
            bool refit = false;
            if (_terrainSource != null)
            {
                var world = _terrainSource();
                if (!ReferenceEquals(world, _fittedTo))
                {
                    // ⭐ CE-3018 — a new terrain REBASES the grid (same memory: the visual template's copy sees the shared
                    //    geometry) and invalidates every remembered position, which was hashed with the old geometry.
                    _fittedTo = world;
                    var g = SpatialGridFit.For(new System.Numerics.Vector2(_defaultGeometry.OriginX, _defaultGeometry.OriginY),
                        _defaultGeometry.Width, _defaultGeometry.Height, _defaultGeometry.CellSize, world, _grid.MaxWidth, _grid.MaxHeight);
                    _grid.Rebase(g.OriginX, g.OriginY, g.CellSize, g.Width, g.Height);
                    _warned.Clear();   // ⭐ CE-2194 — a new fit: warn afresh about whoever is still outside it
                    refit = true;
                }
            }
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch)) { _prevPositions.Clear(); _liveByIndex.Clear(); _lastEntityCount = -1; FullRebuild(view, query); return; }
            if (refit) { FullRebuild(view, query); return; }

            // ── Count pass — O(n) reads, no grid mutations ────────────────────
            // Count entities and detect whether the entity set has changed.
            int newCount = 0;
            foreach (var entity in query)
                if (!PhysicalPresence.IsHidden(view, entity)) newCount++;

            if (newCount != _lastEntityCount)
            {
                // Entity count changed (spawn or destroy) — full rebuild is cheaper and
                // simpler than reconciling individual additions/removals against the
                // prev-position map, which may reference deleted entity indices.
                FullRebuild(view, query);
                return;
            }

            // ── Incremental update — O(k) where k = number of moved entities ──
            // For each entity whose position changed: remove from old cell and re-insert
            // at the new cell.  Unchanged entities stay in the grid as-is.
            foreach (var entity in query)
            {
                if (PhysicalPresence.IsHidden(view, entity))
                {
                    if (_prevPositions.TryGetValue(entity, out var hiddenAt))
                    {
                        _grid.Remove(entity, hiddenAt);
                        _prevPositions.Remove(entity);
                    }
                    continue;
                }
                ref readonly var tf = ref view.GetComponentRO<SimTransform>(entity);
                var newPos = new Vector2(tf.Position.X, tf.Position.Y);

                if (_prevPositions.TryGetValue(entity, out var oldPos))
                {
                    if (oldPos == newPos)
                        continue; // Entity did not move — leave in grid.

                    // Entity moved: splice out of old cell, insert at new cell.
                    _grid.Remove(entity, oldPos);
                }
                else
                {
                    // New entity at a stable count: this index was recycled by a destroy+create
                    // pair within the same tick.  Evict the stale slot for the dead entity so
                    // QueryNeighbors never returns a dead handle.
                    if (_liveByIndex.TryGetValue(entity.Index, out var staleEntity) && staleEntity != entity)
                    {
                        if (_prevPositions.TryGetValue(staleEntity, out var stalePos))
                        {
                            _grid.Remove(staleEntity, stalePos);
                            _prevPositions.Remove(staleEntity);
                        }
                    }
                    // Map this index to the new (current) entity.
                    _liveByIndex[entity.Index] = entity;
                }

                Place(entity, newPos);
                _prevPositions[entity] = newPos;
            }
        }

        // ── Private helpers ───────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-2194</c> (DESIGN_Terrain_World §4.4; the perception twin of CE-2193) — adds <paramref name="entity"/> to the grid; one the
        /// grid cannot place is seen and heard by NOBODY, so SAY SO, once per entity per terrain fit. ⛔ The grid is not widened: it follows
        /// the terrain by design (W9) — a unit off its terrain is an authoring error to surface. 📐 Measured live (basic-desert, [0, 600]²):
        /// a truck at (−150, 150) was hittable (the collider grid is [−750, 750)) and invisible (this grid is [0, 1000)) for 40 s.
        /// </summary>
        private void Place(Entity entity, Vector2 pos)
        {
            if (_grid.Add(entity, pos) || !_warned.Add(entity)) return;
            Warnings++;
            Fdp.Core.Logging.FdpLog<LocalGridBuilderSystem>.Warn(
                $"[Perception] Entity #{entity.Index} at ({pos.X:F0}, {pos.Y:F0}) is outside the perception grid " +
                $"[{_grid.OriginX:F0}..{_grid.OriginX + _grid.Width * _grid.CellSize:F0}] × " +
                $"[{_grid.OriginY:F0}..{_grid.OriginY + _grid.Height * _grid.CellSize:F0}] (or over its capacity): nobody can see or hear it.");
        }

        /// <summary>
        /// Full clear-and-rebuild.  Called when the entity count changes (spawn/destroy).
        /// Resets all grid state and repopulates <c>_prevPositions</c> from the snapshot.
        /// </summary>
        private void FullRebuild(ISimulationView view, EntityQuery query)
        {
            _grid.Clear();
            _prevPositions.Clear();
            _liveByIndex.Clear();
            _lastEntityCount = 0;

            foreach (var entity in query)
            {
                if (PhysicalPresence.IsHidden(view, entity)) continue;
                ref readonly var tf = ref view.GetComponentRO<SimTransform>(entity);
                var pos = new Vector2(tf.Position.X, tf.Position.Y);
                _prevPositions[entity] = pos;
                _liveByIndex[entity.Index] = entity;
                Place(entity, pos);
                _lastEntityCount++;
            }
        }
    }
}
