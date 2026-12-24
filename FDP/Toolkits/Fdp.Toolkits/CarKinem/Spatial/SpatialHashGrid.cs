using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.Collections;

namespace CarKinem.Spatial
{
    /// <summary>
    /// 2D spatial hash grid for fast neighbor queries.
    /// Cell size, origin and the USED cell count are set at <see cref="Create"/> and moved by <see cref="Rebase"/>.
    /// <para>⭐ <c>CE-5099</c> (sparse terrain B8b, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.3, R-5076) — the GROWN DENSE grid: the
    /// cell array is allocated ONCE at a capped maximum (<see cref="MaxWidth"/> × <see cref="MaxHeight"/>), the used part is sized to the terrain,
    /// <see cref="Clear"/> resets only the TOUCHED cells, and a query whose box holds more cells than were touched walks the touched list instead.</para>
    /// <para>
    /// <b>Incremental update support (BATCH-09):</b>
    /// <see cref="Remove"/> splices an entity out of its cell's linked-list chain and
    /// recycles the freed slot via an internal free-list.  <see cref="Add"/> preferentially
    /// pops a free-list slot before allocating a new one by incrementing
    /// <see cref="EntityCount"/>.  This makes per-entity relocations O(chain_length) for
    /// removal (typically O(1) in sparse cells) without requiring a full
    /// <see cref="Clear"/> + re-insert on every movement.
    /// </para>
    /// </summary>
    public struct SpatialHashGrid : IDisposable
    {
        public NativeArray<int> GridHead;        // Cell -> first entity slot index
        public NativeArray<int> GridNext;        // Entity slot index -> next slot
        public NativeArray<Entity> GridValues;   // Entity slot index -> Entity (full handle with generation)
        public NativeArray<Vector2> Positions;   // Entity slot index -> position

        /// <summary>
        /// Stack of recycled slot indices returned by <see cref="Remove"/>.
        /// <see cref="Add"/> pops from here before allocating a fresh slot via
        /// <see cref="EntityCount"/>++.  Capacity == maxEntities so it never overflows.
        /// </summary>
        public NativeArray<int> FreeList;

        /// <summary>Number of valid entries currently stored in <see cref="FreeList"/>.</summary>
        public int FreeListCount;
        
        /// <summary>
        /// ⭐ CE-3018 — the grid's geometry <c>[cellSize, originX, originY, width, height]</c> in SHARED native memory, exactly like the
        /// cell arrays: every value copy of this struct (a system's field, the <c>SpatialGridData</c> singleton, a
        /// background snapshot) sees a <see cref="Rebase"/> at once. Before, these were plain fields, so a copy kept the
        /// geometry it was made with and a grid could not follow a terrain (docs/DESIGN_Terrain_World.md §4.4).
        /// </summary>
        public NativeArray<float> Geometry;

        /// <summary>Cell edge length in metres.</summary>
        public float CellSize => Geometry.IsCreated ? Geometry[0] : 0f;

        /// <summary>⭐ CE-5099 — the USED cell count along X: read from the shared <see cref="Geometry"/>, so every copy sees a <see cref="Rebase"/>.</summary>
        public int Width => Geometry.IsCreated ? (int)Geometry[3] : 0;

        /// <summary>⭐ CE-5099 — the USED cell count along Y (see <see cref="Width"/>).</summary>
        public int Height => Geometry.IsCreated ? (int)Geometry[4] : 0;

        /// <summary>⭐ CE-5099 — the allocated (largest usable) cell count along X; never changes after <see cref="Create"/>.</summary>
        public int MaxWidth { get; private set; }

        /// <summary>⭐ CE-5099 — the allocated (largest usable) cell count along Y; never changes after <see cref="Create"/>.</summary>
        public int MaxHeight { get; private set; }

        public int EntityCount;

        /// <summary>
        /// ⭐ CE-5099 — the TOUCHED cells, in shared native memory: every cell whose head is not <see cref="Untouched"/> is here exactly once
        /// (a cell emptied by <see cref="Remove"/> holds <see cref="Emptied"/> and stays listed until a compaction). Capacity = min(cells,
        /// 2 × maxEntities): occupied cells never exceed the entities, so <see cref="CompactTouched"/> always frees room.
        /// </summary>
        private NativeArray<int> _touched;
        private NativeArray<int> _touchedCount;   // [0], shared: every copy sees the same list length

        private const int Untouched = -1;   // never written since the last Clear
        private const int Emptied = -2;     // written, then emptied by Remove — still listed. Every chain walk stops at any negative.

        /// <summary>⭐ CE-5099 — how many cells are on the touched list (0 after <see cref="Clear"/>); bounded by its capacity.</summary>
        public int TouchedCount => _touchedCount.IsCreated ? Math.Min(_touchedCount[0], _touched.Length) : 0;

        /// <summary>⭐ CE-5099 — a test seam: force the box walk (to prove the two walks give identical results).</summary>
        internal bool ForceBoxWalk;

        // ⭐ CE-5099 — the cells of one wide query, per calling thread (grown, never shrunk: no steady-state allocation)
        [ThreadStatic] private static int[]? s_cells;

        /// <summary>
        /// World-space origin of the grid (bottom-left corner).
        /// Allows the grid to cover negative world coordinates.
        /// </summary>
        public float OriginX => Geometry.IsCreated ? Geometry[1] : 0f;
        public float OriginY => Geometry.IsCreated ? Geometry[2] : 0f;
        
        /// <summary>
        /// Create grid with specified dimensions. ⭐ CE-5099 — <paramref name="maxSide"/> &gt; 0 allocates room for up to that many cells per
        /// side (never less than the given size), so a later <see cref="Rebase"/> may use more of them; 0 ⇒ the given size is the maximum.
        /// </summary>
        public static SpatialHashGrid Create(int width, int height, float cellSize,
            int maxEntities, Allocator allocator, float originX = 0f, float originY = 0f, int maxSide = 0)
        {
            int maxWidth = Math.Max(width, maxSide), maxHeight = Math.Max(height, maxSide);
            int cells = maxWidth * maxHeight;
            var geometry = new NativeArray<float>(5, allocator);
            geometry[0] = cellSize;
            geometry[1] = originX;
            geometry[2] = originY;
            geometry[3] = width;
            geometry[4] = height;
            var grid = new SpatialHashGrid
            {
                Geometry = geometry,
                GridHead = new NativeArray<int>(cells, allocator),
                _touched = new NativeArray<int>((int)Math.Min(cells, 2L * maxEntities), allocator),
                _touchedCount = new NativeArray<int>(1, allocator),
                GridNext = new NativeArray<int>(maxEntities, allocator),
                GridValues = new NativeArray<Entity>(maxEntities, allocator),
                Positions = new NativeArray<Vector2>(maxEntities, allocator),
                FreeList = new NativeArray<int>(maxEntities, allocator),
                FreeListCount = 0,
                MaxWidth = maxWidth,
                MaxHeight = maxHeight,
                EntityCount = 0,
            };

            // ⭐⭐⭐ CE-3152 — ESTABLISH THE EMPTY-CELL INVARIANT HERE. 🔴 This one missing line was the producer behind
            //   CE-3146's hang, measured live on 2026-10-09: "cell 0 … head=0, GridNext[head]=0 (SELF-CYCLE)".
            //   📐 In this structure "-1" means "empty", but NativeArray DELIBERATELY zero-fills its block
            //   (NativeArray.cs:39-41 — "Marshal.AllocHGlobal does not zero-initialize. Clear the block …"), so a grid
            //   straight out of Create() has EVERY cell claiming slot 0 as its head, and GridNext[0] is 0 too ⇒ any
            //   walk of cell 0 follows 0 → 0 → 0 forever.
            //   ⛔ It was NOT a double-free / double hand-out of a slot: Clear() and Rebase() were the only writers of
            //   the -1 sentinel, so the grid was only well formed AFTER the first Clear(). It bites whenever anything
            //   reads the grid before the builder's first FullRebuild — on the editor host, scenario load does exactly
            //   that. ⭐ Contrast RoadNetworkBuilder.cs:203-204, which has always initialised its heads explicitly.
            // ⭐ CE-5099 — the ONE full pass over the cells; from here on Clear resets only the touched ones.
            for (int i = 0; i < grid.GridHead.Length; i++)
                grid.GridHead[i] = Untouched;
            return grid;
        }
        
        /// <summary>
        /// ⭐ CE-3018 — move the grid to a new origin and cell size, keeping its used cell count and capacity, and empty it.
        /// ⛔ Nothing is reallocated, so no other holder of this memory is left reading freed memory — the reason this is
        /// a rebase and not a resize (docs/DESIGN_Terrain_World.md §4.4). The caller re-inserts; a copy whose own
        /// <see cref="EntityCount"/> it tracks (the perception builder) must also full-rebuild.
        /// </summary>
        public void Rebase(float originX, float originY, float cellSize) => Rebase(originX, originY, cellSize, Width, Height);

        /// <summary>⭐ CE-5099 — <see cref="Rebase(float,float,float)"/> that also sizes the USED cells, within the allocated maximum.</summary>
        public void Rebase(float originX, float originY, float cellSize, int width, int height)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize), cellSize, "cell size must be positive");
            if (width <= 0 || width > MaxWidth) throw new ArgumentOutOfRangeException(nameof(width), width, $"1..{MaxWidth}");
            if (height <= 0 || height > MaxHeight) throw new ArgumentOutOfRangeException(nameof(height), height, $"1..{MaxHeight}");
            Clear();
            Geometry[0] = cellSize;
            Geometry[1] = originX;
            Geometry[2] = originY;
            Geometry[3] = width;
            Geometry[4] = height;
        }

        /// <summary>
        /// Clear grid (reset the touched heads to -1) and reset the free-list — cost ∝ touched cells, not the grid (⭐ CE-5099).
        /// After a full clear all slot state is gone, so the free-list must also be reset
        /// to prevent stale indices from being reused on the next <see cref="Add"/>.
        /// </summary>
        public void Clear()
        {
            int n = TouchedCount;
            for (int i = 0; i < n; i++)
                GridHead[_touched[i]] = Untouched;
            if (_touchedCount.IsCreated) _touchedCount[0] = 0;

            EntityCount = 0;
            FreeListCount = 0;
        }

        /// <summary>⭐ CE-5099 — drops the emptied cells from the full touched list; returns its new length.</summary>
        private int CompactTouched()
        {
            int n = TouchedCount, kept = 0;
            for (int i = 0; i < n; i++)
            {
                int cell = _touched[i];
                if (GridHead[cell] >= 0) _touched[kept++] = cell;
                else GridHead[cell] = Untouched;
            }
            _touchedCount[0] = kept;
            return kept;
        }

        /// <summary>
        /// ⭐ CE-5099 — writes the occupied cells' indices (<c>cy * Width + cx</c>) into <paramref name="destination"/> in ascending order (row-major,
        /// the dense walk's own order) and returns how many. Size it to <see cref="TouchedCount"/>. Cost ∝ touched cells.
        /// </summary>
        public int CopyOccupiedCells(Span<int> destination)
        {
            int touched = TouchedCount, n = 0;
            for (int i = 0; i < touched && n < destination.Length; i++)
            {
                int cell = _touched[i];
                if ((uint)cell < (uint)GridHead.Length && GridHead[cell] >= 0) destination[n++] = cell;
            }
            return SortedDistinct(destination.Slice(0, n));
        }

        /// <summary>Sorts and drops repeats (a reader on another thread may see the list move under a compaction).</summary>
        private static int SortedDistinct(Span<int> cells)
        {
            cells.Sort();
            int kept = 0;
            for (int i = 0; i < cells.Length; i++)
                if (kept == 0 || cells[i] != cells[kept - 1]) cells[kept++] = cells[i];
            return kept;
        }

        /// <summary>
        /// ⭐ CE-5099 — the touched cells inside the box, row-major: what the box walk would visit that can hold anything, in its own order
        /// (so a query's results come out identically either way).
        /// </summary>
        private ReadOnlySpan<int> TouchedInBox(int width, int minCellX, int maxCellX, int minCellY, int maxCellY)
        {
            int touched = TouchedCount;
            var cells = s_cells;
            if (cells == null || cells.Length < touched) s_cells = cells = new int[Math.Max(1024, touched * 2)];
            int n = 0;
            for (int i = 0; i < touched; i++)
            {
                int cell = _touched[i];
                if ((uint)cell >= (uint)GridHead.Length) continue;
                int cx = cell % width, cy = cell / width;
                if (cx >= minCellX && cx <= maxCellX && cy >= minCellY && cy <= maxCellY) cells[n++] = cell;
            }
            return cells.AsSpan(0, SortedDistinct(cells.AsSpan(0, n)));
        }

        /// <summary>⭐ CE-5099 — walk the touched list instead of the box when the box holds more cells than it.</summary>
        private bool WalksTouched(int minCellX, int maxCellX, int minCellY, int maxCellY)
            => !ForceBoxWalk && maxCellX >= minCellX && maxCellY >= minCellY
               && (long)(maxCellX - minCellX + 1) * (maxCellY - minCellY + 1) > TouchedCount;

        /// <summary>
        /// Add entity to grid. Stores the full <see cref="Entity"/> handle (Index + Generation)
        /// to preserve generational safety — never stores a raw index alone.
        /// <para>
        /// Preferentially reuses a recycled slot from the internal free-list (populated by
        /// <see cref="Remove"/>) before allocating a new slot by incrementing
        /// <see cref="EntityCount"/>.
        /// </para>
        /// </summary>
        /// <returns>⭐ <c>CE-2193</c> — false when <paramref name="position"/> is outside the grid and the entity was NOT added (no round,
        /// avoidance or radius search can meet it); <c>SpatialHashSystem</c> warns about it once.</returns>
        public bool Add(Entity entity, Vector2 position)
        {
            float CellSize = this.CellSize, OriginX = this.OriginX, OriginY = this.OriginY;
            int Width = this.Width, Height = this.Height;
            int cellX = (int)((position.X - OriginX) / CellSize);
            int cellY = (int)((position.Y - OriginY) / CellSize);

            if (cellX < 0 || cellX >= Width || cellY < 0 || cellY >= Height)
                return false; // Out of bounds
            
            int cellIdx = cellY * Width + cellX;

            // Prefer a recycled slot; fall back to the high-water-mark counter.
            int entityIdx;
            if (FreeListCount > 0)
                entityIdx = FreeList[--FreeListCount];
            else
            {
                entityIdx = EntityCount++;
                if (entityIdx >= GridValues.Length)
                    return false; // Exceeded max entities capacity
            }
            
            Positions[entityIdx] = position;
            GridValues[entityIdx] = entity;
            int head = GridHead[cellIdx];
            if (head == Untouched)
            {
                int n = _touchedCount[0];
                // ⭐ full, or mostly emptied cells (a grid updated by Remove + Add and seldom cleared): compact, so the walk stays ∝ bodies
                if (n >= _touched.Length || n >= 2 * (EntityCount - FreeListCount) + 1024) n = CompactTouched();
                _touched[n] = cellIdx;
                _touchedCount[0] = n + 1;
            }
            GridNext[entityIdx] = head >= 0 ? head : -1;
            GridHead[cellIdx] = entityIdx;
            return true;
        }

        /// <summary>
        /// Removes <paramref name="entity"/> from the cell corresponding to
        /// <paramref name="previousPosition"/> and recycles its slot into the
        /// internal free-list so that <see cref="Add"/> can reuse it.
        /// <para>
        /// Complexity: O(k) where k is the number of entities in the same cell.
        /// For a well-tuned spatial hash k ≈ 1–3, so this is effectively O(1).
        /// </para>
        /// </summary>
        /// <returns>
        /// <c>true</c> if the entity was found and removed; <c>false</c> if the position
        /// maps out of bounds or the entity is not present in that cell.
        /// </returns>
        public bool Remove(Entity entity, Vector2 previousPosition)
        {
            float CellSize = this.CellSize, OriginX = this.OriginX, OriginY = this.OriginY;
            int Width = this.Width, Height = this.Height;
            int cellX = (int)((previousPosition.X - OriginX) / CellSize);
            int cellY = (int)((previousPosition.Y - OriginY) / CellSize);

            if (cellX < 0 || cellX >= Width || cellY < 0 || cellY >= Height)
                return false;

            int cellIdx = cellY * Width + cellX;

            int prev = -1;
            int curr = GridHead[cellIdx];
            while (curr >= 0)
            {
                if (GridValues[curr] == entity)
                {
                    // Splice out of linked list.
                    if (prev < 0)
                        GridHead[cellIdx] = GridNext[curr] >= 0 ? GridNext[curr] : Emptied;
                    else
                        GridNext[prev] = GridNext[curr];

                    // Sentinel — mark the removed slot's next pointer as -1 so it
                    // is never mistakenly followed if a stale reference exists.
                    GridNext[curr] = -1;

                    // Recycle the slot for later use by Add().
                    if (FreeListCount < FreeList.Length)
                        FreeList[FreeListCount++] = curr;

                    return true;
                }
                prev = curr;
                curr = GridNext[curr];
            }
            return false; // Entity not in this cell.
        }
        
        /// <summary>
        /// Query neighbors within radius.
        /// Writes results to output array, returns count.
        /// Each result carries the full <see cref="Entity"/> handle (Index + Generation).
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-3209</c> (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-2, tier ①) — every entity whose grid point lies
        /// in a cell that comes within <paramref name="pad"/> of the segment <paramref name="a"/>→<paramref name="b"/>: the cells ALONG the
        /// segment, not a disc around its middle. <paramref name="pad"/> is the largest body radius the caller may meet (an entity's point is
        /// its body's centre). Returns how many were written; <paramref name="overflow"/> is true when <paramref name="output"/> was too small.
        /// </summary>
        public int QuerySegment(Vector2 a, Vector2 b, float pad, Span<(Entity entity, Vector2 pos)> output, out bool overflow)
        {
            overflow = false;
            float CellSize = this.CellSize, OriginX = this.OriginX, OriginY = this.OriginY;
            int Width = this.Width, Height = this.Height;
            int count = 0;
            int budget = GridValues.Length;   // ⭐ CE-5099 — bounded even while the owner rewrites the chains
            float reach = pad + CellSize * 0.70710678f;   // a cell is in when its centre is within pad + half its diagonal
            float reach2 = reach * reach;
            int minCellX = Math.Max(0, (int)MathF.Floor((MathF.Min(a.X, b.X) - pad - OriginX) / CellSize));
            int maxCellX = Math.Min(Width - 1, (int)MathF.Floor((MathF.Max(a.X, b.X) + pad - OriginX) / CellSize));
            int minCellY = Math.Max(0, (int)MathF.Floor((MathF.Min(a.Y, b.Y) - pad - OriginY) / CellSize));
            int maxCellY = Math.Min(Height - 1, (int)MathF.Floor((MathF.Max(a.Y, b.Y) + pad - OriginY) / CellSize));
            var ab = b - a;
            float len2 = ab.LengthSquared();
            var walk = new SegmentWalk(a, ab, len2, reach2, OriginX, OriginY, CellSize);
            if (WalksTouched(minCellX, maxCellX, minCellY, maxCellY))
            {
                var cells = TouchedInBox(Width, minCellX, maxCellX, minCellY, maxCellY);
                for (int i = 0; i < cells.Length; i++)
                    if (!SegmentCell(walk, cells[i] % Width, cells[i] / Width, Width, output, ref count, ref budget)) { overflow = true; break; }
                return count;
            }
            for (int cy = minCellY; cy <= maxCellY; cy++)
                for (int cx = minCellX; cx <= maxCellX; cx++)
                    if (!SegmentCell(walk, cx, cy, Width, output, ref count, ref budget)) { overflow = true; return count; }
            return count;
        }

        private readonly record struct SegmentWalk(Vector2 A, Vector2 Ab, float Len2, float Reach2, float OriginX, float OriginY, float CellSize);

        /// <summary>One cell of <see cref="QuerySegment"/>; false when <paramref name="output"/> is full.</summary>
        private bool SegmentCell(in SegmentWalk w, int cx, int cy, int width, Span<(Entity entity, Vector2 pos)> output, ref int count, ref int budget)
        {
            var centre = new Vector2(w.OriginX + (cx + 0.5f) * w.CellSize, w.OriginY + (cy + 0.5f) * w.CellSize);
            float t = w.Len2 > 1e-12f ? Math.Clamp(Vector2.Dot(centre - w.A, w.Ab) / w.Len2, 0f, 1f) : 0f;
            if (Vector2.DistanceSquared(w.A + w.Ab * t, centre) > w.Reach2) return true;
            int head = GridHead[cy * width + cx];
            while (head >= 0 && budget-- > 0)
            {
                if (count >= output.Length) return false;
                output[count++] = (GridValues[head], Positions[head]);
                head = GridNext[head];
            }
            return true;
        }

        public int QueryNeighbors(Vector2 position, float radius, 
            Span<(Entity entity, Vector2 pos)> output)
        {
            float CellSize = this.CellSize, OriginX = this.OriginX, OriginY = this.OriginY;   // one read of the shared geometry
            int Width = this.Width, Height = this.Height;
            int count = 0;
            int budget = GridValues.Length;   // ⭐ CE-5099 — bounded even while the owner rewrites the chains
            float radiusSq = radius * radius;
            
            // Get search bounds in grid space (subtract world origin to convert to cell space)
            int minCellX = (int)((position.X - radius - OriginX) / CellSize);
            int maxCellX = (int)((position.X + radius - OriginX) / CellSize);
            int minCellY = (int)((position.Y - radius - OriginY) / CellSize);
            int maxCellY = (int)((position.Y + radius - OriginY) / CellSize);
            
            // Clamp to grid bounds
            minCellX = Math.Max(0, minCellX);
            maxCellX = Math.Min(Width - 1, maxCellX);
            minCellY = Math.Max(0, minCellY);
            maxCellY = Math.Min(Height - 1, maxCellY);
            
            // ⭐ CE-5099 — a box with more cells than were touched walks the touched list, in the box walk's own order
            if (WalksTouched(minCellX, maxCellX, minCellY, maxCellY))
            {
                var cells = TouchedInBox(Width, minCellX, maxCellX, minCellY, maxCellY);
                for (int i = 0; i < cells.Length; i++)
                    NeighborCell(cells[i], position, radiusSq, output, ref count, ref budget);
                return count;
            }

            // Iterate cells
            for (int cy = minCellY; cy <= maxCellY; cy++)
            {
                for (int cx = minCellX; cx <= maxCellX; cx++)
                    NeighborCell(cy * Width + cx, position, radiusSq, output, ref count, ref budget);
            }

            return count;
        }

        private void NeighborCell(int cellIdx, Vector2 position, float radiusSq, Span<(Entity entity, Vector2 pos)> output,
            ref int count, ref int budget)
        {
            int head = GridHead[cellIdx];

            // Iterate linked list
            while (head >= 0 && budget-- > 0)
            {
                Vector2 neighborPos = Positions[head];
                float distSq = Vector2.DistanceSquared(position, neighborPos);

                if (distSq <= radiusSq)
                {
                    if (count < output.Length)
                    {
                        output[count] = (GridValues[head], neighborPos); // GridValues[head] is Entity
                        count++;
                    }
                }

                head = GridNext[head];
            }
        }

        public void Dispose()
        {
            if (GridHead.IsCreated) GridHead.Dispose();
            if (GridNext.IsCreated) GridNext.Dispose();
            if (GridValues.IsCreated) GridValues.Dispose();
            if (Positions.IsCreated) Positions.Dispose();
            if (FreeList.IsCreated) FreeList.Dispose();
            if (Geometry.IsCreated) Geometry.Dispose();
            if (_touched.IsCreated) _touched.Dispose();
            if (_touchedCount.IsCreated) _touchedCount.Dispose();
        }
    }
}
