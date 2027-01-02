using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Toolkit.Perception.Components;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Perception.Systems
{
    /// <summary>
    /// ⭐⭐ <b>What an observer can look at</b> — the vision broadphase the visual EQS sensor
    /// (<c>VisualSensorGenerator</c>, <c>CE-3038</c>) calls. ⭐ <c>CE-3052</c>: its other caller, the toolkit's own
    /// <c>VisionBroadphaseSystem</c> chain, is retired; the rule — other forces, range, the FOV cone with forward =
    /// <c>Vector3.Transform(Vector3.UnitX, rotation)</c> (X east, Y north) — is unchanged. 📄 docs/DESIGN_Sensors_And_Doctrine.md §5.5.
    /// <para>Per tick: <see cref="Rebuild"/> buckets every live entity with an <see cref="EntityInfo"/> into 50 m cells from
    /// the fine perception grid. Per observer: <see cref="Select"/> keeps the other forces within range and the FOV cone,
    /// the NEAREST <see cref="MaxCandidatesPerObserver"/> first (ties by entity index — deterministic).</para>
    /// </summary>
    public sealed class VisionBroadphase
    {
        /// <summary>
        /// ⭐ CE-3032 — at most this many sight checks per observer per tick: the NEAREST that pass the filters.
        /// 🔴 It was 256, taken in grid-scan order. ⭐ 2 × <see cref="PerceptionConstants.MaxTrackedTargets"/>: a unit
        /// remembers 16 contacts, so checking 256 was mostly work no memory could hold; the margin covers candidates
        /// a wall hides. Measured (2026-10-04): the sight checks are the dominant per-tick cost (~2 µs each).
        /// </summary>
        public const int MaxCandidatesPerObserver = 2 * PerceptionConstants.MaxTrackedTargets;

        /// <summary>⭐ CE-3032 — the edge of the coarse cells an observer's vision query walks (metres).</summary>
        public const float CoarseCellSize = 50f;

        // ⭐ CE-3032 — a COARSE index over the fine grid's contents, rebuilt once per tick. 🔴 The fine perception grid
        //   has 5 m cells; a 500 m vision query walked ~40 000 of them per observer — measured (2026-10-04) 175 ms for
        //   500 observers, alone past the module's 100 ms limit. The fine grid is still the source of truth (same
        //   entity set, same positions, same footprint); this only changes how an observer FINDS its neighbours.
        private readonly Dictionary<long, List<(Entity Entity, Vector2 Pos, ForceId Force)>> _coarse = new();
        private readonly Stack<List<(Entity, Vector2, ForceId)>> _pool = new();
        private readonly List<(float DistSq, Entity Target)> _passed = new();

        /// <summary>
        /// ⭐ <c>CE-5101</c> (sparse terrain B8a, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.3, spike Z7 §19.7) — the OCCUPIED coarse cells,
        /// sorted ROW-MAJOR (y, then x) by <see cref="RowKey"/>, rebuilt with the index. A query whose box holds more cells than are occupied walks THIS
        /// list instead of the box: 🔴 a 30 km observer over an empty sea walked 360 000 cells (7.7 ms, §9d M-3). Row-major is the box walk's own order,
        /// so the candidates come out in the SAME order either way (no golden moves). Grown, never shrunk (no steady-state allocation).
        /// </summary>
        private long[] _rows = new long[64];
        private int _rowCount;

        /// <summary>⭐ CE-5101 — a test seam: force the box walk (to prove the two walks give identical results).</summary>
        internal bool ForceBoxWalk { get; set; }

        /// <summary>The row-major sort key of a coarse cell: y in the high word, x biased so a signed x sorts as unsigned.</summary>
        private static long RowKey(int x, int y) => ((long)y << 32) | (uint)(x ^ int.MinValue);

        // ⭐ CE-5099 — the fine grid's occupied cells, row-major (grown, never shrunk)
        private int[] _fineCells = new int[64];

        /// <summary>⭐ CE-3146 — how many <see cref="Rebuild"/>s have seen a malformed chain; rate-limits the warning.</summary>
        private int _malformedRebuilds;

        /// <summary>
        /// The candidates <paramref name="observer"/> can look at (it needs <see cref="EntityInfo"/> and
        /// <see cref="SimTransform"/>; otherwise none), nearest first when over the cap, else in cell-scan order.
        /// The list is reused by the next call.
        /// </summary>
        private static readonly int S_Select = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.Select");
        private static readonly int S_Cells = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.cellsWalked (count)");
        private static readonly int S_Filled = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.cellsFilled (count)");
        private static readonly int S_Entries = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.entries (count)");
        private static readonly int S_Passed = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.passed (count)");

        public IReadOnlyList<(float DistSq, Entity Target)> Select(ISimulationView view, Entity observer, float range, float fovCos)
        {
            _passed.Clear();
            if (!view.HasComponent<EntityInfo>(observer) || !view.HasComponent<SimTransform>(observer)) return _passed;
            ref readonly var obsInfo = ref view.GetComponentRO<EntityInfo>(observer);
            ref readonly var obsTf   = ref view.GetComponentRO<SimTransform>(observer);

            var obsPos2D = new Vector2(obsTf.Position.X, obsTf.Position.Y);

            // Derive 2-D forward from quaternion — X-forward (east) convention.
            // Using Vector3.UnitX (not UnitY) to match the FDP yaw convention:
            //   yaw=0 → facing east (+X), yaw=90° → facing north (+Y).
            //   ⭐ CE-3252 (LD-2) — the EYES: the body's forward turned by the head (LookOf; unchanged with no look).
            Vector3 fwd3D   = Fdp.Toolkit.Perception.Look.LookOf.EyeForward(view, observer, obsTf.Rotation);
            Vector2 forward = Vector2.Normalize(new Vector2(fwd3D.X, fwd3D.Y));

            float rangeSq = range * range;
            var obsForce = obsInfo.ForceId;   // ⭐ CE-5101 — a plain copy: the shared Visit below cannot capture a ref local

            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427 — the walk's time and its counts
            int cellsWalked = 0, cellsFilled = 0, entries = 0;
            int x0 = Cell(obsPos2D.X - range), x1 = Cell(obsPos2D.X + range);
            int y0 = Cell(obsPos2D.Y - range), y1 = Cell(obsPos2D.Y + range);
            long boxCells = (long)(x1 - x0 + 1) * (y1 - y0 + 1);
            if (!ForceBoxWalk && boxCells > _rowCount)
            {
                // ⭐ CE-5101 — the occupied walk: from the first occupied cell at or after (x0, y0), row-major, to the last at or before (x1, y1)
                long lo = RowKey(x0, y0), hi = RowKey(x1, y1);
                int i = LowerBound(_rows, _rowCount, lo);
                for (; i < _rowCount && _rows[i] <= hi; i++)
                {
                    cellsWalked++;
                    int cx = (int)((uint)_rows[i] ^ unchecked((uint)int.MinValue)), cy = (int)(_rows[i] >> 32);
                    if (cx < x0 || cx > x1) continue;   // the same row, outside the box's columns
                    if (!_coarse.TryGetValue(Key(cx, cy), out var cell)) continue;
                    cellsFilled++;
                    entries += cell.Count;
                    Visit(cell);
                }
            }
            else
            for (int cy = y0; cy <= y1; cy++)
            {
                for (int cx = x0; cx <= x1; cx++)
                {
                    cellsWalked++;
                    if (!_coarse.TryGetValue(Key(cx, cy), out var cell)) continue;
                    cellsFilled++;
                    entries += cell.Count;
                    Visit(cell);
                }
            }

            void Visit(List<(Entity Entity, Vector2 Pos, ForceId Force)> cell)
            {
                    foreach (var (target, targetPos2D, targetForce) in cell)
                    {
                        if (target.Index == observer.Index) continue; // skip self

                        // Same-force exclusion — allies are invisible to the broadphase. (Liveness and the
                        // EntityInfo requirement were applied ONCE per entity when the index was built.)
                        if (targetForce == obsForce) continue;

                        // Distance — the same inclusive test the fine grid's QueryNeighbors applied.
                        float distSq = Vector2.DistanceSquared(obsPos2D, targetPos2D);
                        if (distSq > rangeSq) continue;

                        Vector2 toTarget = targetPos2D - obsPos2D;
                        float dist = MathF.Sqrt(distSq);
                        // ⭐ M7 (DESIGN_FPV_Drone §1) — a target straight ABOVE (or below) the observer has no horizontal bearing: it was
                        //   dropped here as "degenerate", so a drone overhead was neither seen nor heard. The observer itself is already
                        //   skipped by index; an overhead target passes (no cone to test) and the line of sight decides the rest.
                        if (dist < float.Epsilon) { _passed.Add((distSq, target)); continue; }

                        // FOV cone check: dot(forward, dir_to_target) >= cos(half_FOV).
                        float dot = Vector2.Dot(forward, toTarget / dist);
                        if (dot < fovCos) continue; // outside FOV cone

                        _passed.Add((distSq, target));
                    }
            }

            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Select, t0);
            Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Cells, cellsWalked);
            Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Filled, cellsFilled);
            Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Entries, entries);
            Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Passed, _passed.Count);

            // ⭐ CE-3032 — over the cap, the NEAREST candidates win (ties by entity index — deterministic).
            //   🔴 It used to keep whichever 256 the cell scan reached first, FRIENDLIES INCLUDED, so in a dense
            //   scene a near enemy could be dropped for a far one.
            if (_passed.Count > MaxCandidatesPerObserver)
            {
                _passed.Sort(static (a, b) => a.DistSq != b.DistSq ? a.DistSq.CompareTo(b.DistSq) : a.Target.Index.CompareTo(b.Target.Index));
                _passed.RemoveRange(MaxCandidatesPerObserver, _passed.Count - MaxCandidatesPerObserver);
            }
            return _passed;
        }

        /// <summary>Walks the fine grid's OCCUPIED cells once (row-major, ⭐ CE-5099 — never the whole grid) and buckets every entry that can be SEEN — alive, with an
        /// <see cref="EntityInfo"/> — by coarse cell, with its force read once (not once per observer).</summary>
        /// <param name="tkb">⭐ <c>CE-13486</c> — the live TKB: a solver's snapshot has none of its own, and what an animal IS (one that attacks) stands there only.</param>
        public void Rebuild(ISimulationView view, SpatialHashGrid grid, Fdp.Interfaces.ITkbDatabase? tkb = null)
        {
            foreach (var list in _coarse.Values) { list.Clear(); _pool.Push(list); }
            _coarse.Clear();
            _rowCount = 0;
            if (!grid.GridHead.IsCreated) return;

            int touched = grid.TouchedCount;
            if (_fineCells.Length < touched) _fineCells = new int[Math.Max(_fineCells.Length * 2, touched)];
            int cells = grid.CopyOccupiedCells(_fineCells);

            // ⭐⭐⭐ CE-3146 — THE CHAIN GUARD. 🔴 This walk follows the perception grid's INTRUSIVE linked list and
            //   terminates ONLY when that list does: a cycle (`GridNext[i] == i`, or any loop) spins here forever, and
            //   a duplicate explosion makes it effectively forever. 📌 Reported by the user `2026-10-09` as "the editor
            //   easily gets stuck, looping inside Rebuild"; corroborated the same evening by this module's own breaker
            //   firing on a `--mode all` run (`Module 'Eqs' timed out after 400ms` → `CIRCUIT-OPEN`). ⚠ The timeout
            //   ABANDONS the task ("may continue running in background as zombie"), so the thread keeps spinning —
            //   which is why it presents as "stuck" rather than as a clean 400 ms miss.
            //
            //   ⭐ The bound is EXACT, not a heuristic: every live entry occupies one slot, so a well-formed chain can
            //   never be longer than the slot capacity. Exceeding it is PROOF the list is malformed — never a false
            //   positive on a merely dense cell.
            //   ⭐ On breach: abandon THAT cell and keep going. Perception degrades for one cell instead of hanging the
            //   host, and the log names the cell so the producer can be found. ⛔ Do not throw — this runs on a
            //   background module thread whose exceptions the module host SWALLOWS.
            int slotCapacity = grid.GridValues.Length;
            bool reportedMalformedChain = false;   // ⭐ once per Rebuild: a warning that floods is a warning nobody reads

            // ⭐⭐⭐ THE BOUND IS GLOBAL, NOT PER-CELL — 📌 measured `2026-10-09`, and the per-cell version was MY OWN
            //   defect: with a 50 000-slot capacity and 40 000 cells, a per-cell bound still permits 2·10⁹ steps per
            //   Rebuild, which is a hang with extra steps. ⭐ Every live entry is visited exactly once across the WHOLE
            //   walk, so the TOTAL can never exceed the slot capacity either. That makes the whole Rebuild O(cells +
            //   capacity) even on a fully corrupt grid.
            int walkedTotal = 0;

            // ⭐ the outer condition is what makes the GLOBAL bound actually stop the walk, not just this cell's.
            for (int k = 0; k < cells && walkedTotal <= slotCapacity; k++)
            {
                int c = _fineCells[k];
                int steps = 0;
                for (int head = grid.GridHead[c]; head >= 0; head = grid.GridNext[head])
                {
                    steps++;
                    walkedTotal++;
                    if (steps > slotCapacity || walkedTotal > slotCapacity)
                    {
                        // ⚠ RATE-LIMITED ACROSS REBUILDS, not just within one. 📌 User, `2026-10-09`: "prints lots of
                        //   messages" — `reportedMalformedChain` alone is per-Rebuild and this runs at 10 Hz, so a
                        //   standing corruption printed ~10 lines/s and buried the log it exists to serve.
                        bool first = _malformedRebuilds == 0;
                        if (!reportedMalformedChain)
                        {
                            reportedMalformedChain = true;
                            _malformedRebuilds++;
                            if (first || _malformedRebuilds % 600 == 0)   // ⭐ the first, then ~once a minute at 10 Hz
                            {
                                // ⚠ FdpLog.Warn takes at most 4 format args — pre-format instead of splitting it.
                                int next = grid.GridNext[head];
                                Fdp.Core.Logging.FdpLog<VisionBroadphase>.Warn(
                                    $"[VisionBroadphase] CE-3146 — MALFORMED grid chain in cell {c}: walked {steps} "
                                    + $"slots, capacity is {slotCapacity}. head={head}, GridNext[head]={next}"
                                    + (next == head ? " (SELF-CYCLE)" : string.Empty)
                                    + $". Abandoning this cell; perception under-reports here. [rebuild #{_malformedRebuilds} "
                                    + "with a malformed grid] ⭐ CE-3152 found ONE producer — SpatialHashGrid.Create did "
                                    + "not initialise GridHead to -1, so a grid was malformed until its first Clear(); "
                                    + "if this still fires AFTER that fix, the producer is a different one.");
                            }
                        }
                        break;
                    }

                    var entity = grid.GridValues[head];
                    // Generational liveness check — grid stores full Entity handles.
                    if (!view.IsAlive(entity)) continue;
                    // Target must have an EntityInfo to participate in vision checks.
                    if (!view.HasComponent<EntityInfo>(entity)) continue;
                    var force = view.GetComponentRO<EntityInfo>(entity).ForceId;
                    // ⭐ CE-13380 — a NEUTRAL in civilian clothes who shows a weapon is looked at by everyone, his own side too: people see the gunman among them (a covert man, a player)
                    if (force == ForceId.Neutral && view is EntityRepository world && Fdp.Toolkit.Combat.Armament.IsCivilianClass(world.GetDisType(entity))
                        && Fdp.Toolkit.Combat.Armament.LethalInHand(world, entity)) force = SeenByAll;
                    // ⭐⭐ CE-13379 — and an ANIMAL THAT ATTACKS: a stray is Neutral as the passers-by are. 📐 s6-dog-attack: it stood 3 m from a man for two minutes and nobody saw it
                    //   ⭐ and one of a kind that attacks, calm too (CE-13425). 📐 lc-showcase-dog-attack: police and dog both Neutral; the dog had let go of its man, and the officer walked past it at 1.5 m
                    if (Fdp.Toolkit.Animals.Animals.IsDangerous(view, entity)
                        || (tkb != null ? Fdp.Toolkit.Civilians.AnimalInView.Attacks(view, tkb, entity)
                                        : view is EntityRepository w && Fdp.Toolkit.Civilians.AnimalInView.Attacks(w, entity))) force = SeenByAll;

                    var pos = grid.Positions[head];
                    long key = Key(Cell(pos.X), Cell(pos.Y));
                    if (!_coarse.TryGetValue(key, out var list))
                    {
                        list = _pool.Count > 0 ? _pool.Pop() : new List<(Entity, Vector2, ForceId)>(8);
                        _coarse[key] = list;
                        if (_rowCount == _rows.Length) Array.Resize(ref _rows, _rows.Length * 2);   // ⭐ CE-5101 — grown, never shrunk
                        _rows[_rowCount++] = RowKey(Cell(pos.X), Cell(pos.Y));
                    }
                    list.Add((entity, pos, force));
                }
            }
            Array.Sort(_rows, 0, _rowCount);   // ⭐ CE-5101 — row-major (no allocation: introsort on a long[])
        }

        /// <summary>⭐ CE-13380 — the bucket's side of a man no observer shares.</summary>
        private const ForceId SeenByAll = (ForceId)byte.MaxValue;

        private static int Cell(float v) => (int)MathF.Floor(v / CoarseCellSize);

        /// <summary>⭐ CE-5101 — the first index whose key is ≥ <paramref name="key"/> in the sorted prefix of <paramref name="a"/>.</summary>
        private static int LowerBound(long[] a, int n, long key)
        {
            int lo = 0, hi = n;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (a[mid] < key) lo = mid + 1; else hi = mid; }
            return lo;
        }
        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1055</c> — a sensor generator's broadphase, rebuilt once per (view, tick), ONE PER CALLING THREAD.
    /// 🔴 A generator has two callers on two threads: the EQS module's solver (its background run) and the map's
    /// <c>EqsSensorGizmo</c> verdict (the draw thread, DESIGN_Peek_And_Fire §9.8 — the AI's own generator on purpose, so the
    /// map cannot show another answer). Each passes its OWN view, so one shared broadphase was rebuilt (Clear + refill)
    /// by the gizmo while the solver read it — measured: <c>Dictionary.TryGetValue</c> "concurrent update … corrupted its
    /// state" in <see cref="VisionBroadphase.Select"/>, five <c>Module Eqs failed</c>. Per thread, neither caller touches
    /// the other's index; within one solver run (one thread) every sensor still shares one rebuild.
    /// ⚠ The FINE grid the rebuild reads stays the module's: an off-thread reader may see it mid-rebuild — bounded by the
    /// <c>CE-3146</c> chain guard, it can only mis-draw a gizmo frame, never corrupt the solver.
    /// </summary>
    public sealed class BroadphaseCache
    {
        private sealed class Slot
        {
            public readonly VisionBroadphase Broadphase = new();
            public ISimulationView? BuiltFor;
            public uint BuiltTick;
        }

        private readonly System.Threading.ThreadLocal<Slot> _slots = new(() => new Slot());
        private long _rebuilds;
        private static readonly int S_Rebuild = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("percept.broadphase.Rebuild");

        /// <summary>How many rebuilds this cache has made, over every thread (rails).</summary>
        public long Rebuilds => System.Threading.Interlocked.Read(ref _rebuilds);

        /// <summary>This thread's broadphase, rebuilt from <paramref name="grid"/> when <paramref name="view"/> or its tick
        /// changed since this thread last asked.</summary>
        public VisionBroadphase For(ISimulationView view, SpatialHashGrid grid, Fdp.Interfaces.ITkbDatabase? tkb = null)
        {
            var slot = _slots.Value!;
            if (!ReferenceEquals(view, slot.BuiltFor) || view.Tick != slot.BuiltTick)
            {
                long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427
                slot.Broadphase.Rebuild(view, grid, tkb);
                Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Rebuild, t0);
                slot.BuiltFor  = view;
                slot.BuiltTick = view.Tick;
                System.Threading.Interlocked.Increment(ref _rebuilds);
            }
            return slot.Broadphase;
        }
    }
}
