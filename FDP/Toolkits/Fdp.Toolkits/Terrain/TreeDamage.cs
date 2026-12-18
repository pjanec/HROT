using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-4603</c> (B-6; 📄 docs/DESIGN_Vehicle_Breaching.md §7.7, D-6 R-4241) — the lone trunks ONE deciding node felled in ONE ground cell: each trunk by its
    /// centimetre position (a trunk never moves, so its position IS its stable key — a piece index renumbers when the overlay re-sorts). Unmanaged, recorded, replicated
    /// (<c>dtTreeDamage</c>), read by every node through <see cref="FelledTrees"/> on <see cref="DoorStates.Trees"/>. The <see cref="GroundDamage"/> shape.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.TreeDamage)]
    [DataPolicy(DataPolicy.NoScenario)]
    public unsafe struct TreeDamage : ICellRecord<FelledTrunk>
    {
        int ICellRecord<FelledTrunk>.CellX { get => CellX; set => CellX = value; }
        int ICellRecord<FelledTrunk>.CellY { get => CellY; set => CellY = value; }
        readonly int ICellRecord<FelledTrunk>.ItemCount => Count;
        readonly bool ICellRecord<FelledTrunk>.IsFull => Count >= Capacity;
        readonly FelledTrunk ICellRecord<FelledTrunk>.Item(int i) => Trunk(i);
        bool ICellRecord<FelledTrunk>.TryAdd(in FelledTrunk item, out bool full) => TreeDamages.Add(ref this, item, out full);

        public const int Capacity = 16;
        public int CellX;
        public int CellY;
        public byte Count;
        /// <summary>Each felled trunk's centre, centimetres.</summary>
        public fixed int X[Capacity];
        public fixed int Y[Capacity];
        /// <summary>
        /// ⭐ <c>CE-11110</c> (📄 docs/DESIGN_Vehicle_Breaching.md §7.7 as built) — per trunk: WHEN it fell, seconds of sim time (<c>SimClock.TotalTime</c>, the clock the
        /// recorder and the gateway read — <see cref="BuildingDamage.MadeAt"/>'s convention); 0 = felled in a SAVE this run loaded (no live fall) ⇒ <see cref="FallYaw"/> is
        /// meaningless. The deciding tick's time (<see cref="TreeFellEvent.At"/>).
        /// </summary>
        public fixed double FelledAt[Capacity];
        /// <summary>⭐ <c>CE-11110</c> — per trunk: the direction its CROWN fell, radians, ENU, counter-clockwise from east (<c>atan2(dy, dx)</c>): away from a burst,
        /// along a hull's travel. Meaningless when <see cref="FelledAt"/> is 0.</summary>
        public fixed float FallYaw[Capacity];

        /// <summary>⭐ <c>CE-11110</c> — trunk <paramref name="i"/> with its fall.</summary>
        public readonly FelledTrunk Trunk(int i)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            return new FelledTrunk(X[i], Y[i], FallYaw[i], FelledAt[i]);
        }

        public readonly (int X, int Y) Get(int i)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            return (X[i], Y[i]);
        }

        public void Set(int i, (int X, int Y) key)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            X[i] = key.X; Y[i] = key.Y;
        }

        /// <summary>⭐ <c>CE-11110</c> — writes trunk <paramref name="i"/> with its fall.</summary>
        public void Set(int i, in FelledTrunk t)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            X[i] = t.X; Y[i] = t.Y; FallYaw[i] = t.Yaw; FelledAt[i] = t.At;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-11110</c> — one felled trunk: its KEY (the centre in centimetres — a trunk never moves) and its fall (<see cref="Yaw"/>, <see cref="At"/>; see
    /// <see cref="TreeDamage.FelledAt"/>). ⭐ Equality is the KEY only: a trunk felled twice (a second blast, a hull over the stump) is one trunk, and its FIRST fall stays.
    /// </summary>
    public readonly struct FelledTrunk : IEquatable<FelledTrunk>
    {
        public readonly int X;
        public readonly int Y;
        public readonly float Yaw;
        public readonly double At;
        public FelledTrunk(int x, int y, float yaw, double at) { X = x; Y = y; Yaw = yaw; At = at; }
        public (int X, int Y) Key => (X, Y);
        public bool Equals(FelledTrunk other) => X == other.X && Y == other.Y;
        public override bool Equals(object? obj) => obj is FelledTrunk t && Equals(t);
        public override int GetHashCode() => HashCode.Combine(X, Y);
    }

    /// <summary>⭐ <c>CE-4603</c> — the rules of a <see cref="TreeDamage"/>: a trunk's key, its cell, adding one.</summary>
    public static class TreeDamages
    {
        /// <summary>⭐ The TKB type of a tree-damage entity (bare).</summary>
        public const long TkbType = 7205;

        /// <summary>A trunk's key: its box centre in centimetres.</summary>
        public static (int X, int Y) KeyOf(TerrainPrism trunk)
            => ((int)MathF.Round((trunk.Min.X + trunk.Max.X) * 50f), (int)MathF.Round((trunk.Min.Y + trunk.Max.Y) * 50f));

        public static (int X, int Y) CellOf((int X, int Y) key)
            => ((int)MathF.Floor(key.X / (GroundDamage.CellSize * 100f)), (int)MathF.Floor(key.Y / (GroundDamage.CellSize * 100f)));

        /// <summary>Adds a trunk with no live fall (a save's load: <see cref="TreeDamage.FelledAt"/> 0).</summary>
        public static bool Add(ref TreeDamage d, (int X, int Y) key, out bool full) => Add(ref d, new FelledTrunk(key.X, key.Y, 0f, 0.0), out full);

        /// <summary>Adds <paramref name="trunk"/>: false when its key is already there (its first fall stays) or the record is full.</summary>
        public static bool Add(ref TreeDamage d, in FelledTrunk trunk, out bool full)
        {
            full = false;
            for (int i = 0; i < d.Count; i++) if (d.Get(i) == trunk.Key) return false;
            if (d.Count >= TreeDamage.Capacity) { full = true; return false; }
            d.Set(d.Count, in trunk); d.Count++;
            return true;
        }

        /// <summary>⭐ <c>CE-11110</c> — the yaw (rad, ENU, ccw from east) of <paramref name="dir"/>; <paramref name="fallback"/> when it has no length.</summary>
        public static float YawOf(Vector2 dir, Vector2 fallback)
        {
            if (dir.LengthSquared() < 1e-8f) dir = fallback;
            return dir.LengthSquared() < 1e-8f ? 0f : MathF.Atan2(dir.Y, dir.X);
        }

        /// <summary>⭐ <c>CE-11110</c> — a trunk's centre (metres) from its key.</summary>
        public static Vector2 CentreOf((int X, int Y) key) => new(key.X * 0.01f, key.Y * 0.01f);
    }

    /// <summary>⭐ <c>CE-4603</c> — "this trunk was felled": published by the deciding node (a blast, a player's hull), read by <see cref="TreeDamageSystem"/> the frame after. LOCAL.</summary>
    [EventId(TerrainEventIds.TreeFell)]
    [StructLayout(LayoutKind.Sequential)]
    public struct TreeFellEvent
    {
        public int X;
        public int Y;
        public Entity By;
        /// <summary>⭐ <c>CE-11110</c> — the direction the crown falls (rad, ENU, ccw from east): a burst ⇒ from the burst to the trunk; a hull ⇒ its travel.</summary>
        public float FallYaw;
        /// <summary>⭐ <c>CE-11110</c> — the deciding tick's sim time (s); 0 ⇒ the writer stamps its own frame's.</summary>
        public double At;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4603</c> — the felled trunks AS ONE VIEW SEES THEM (the union of every <see cref="TreeDamage"/> entity): sight, fire and the hull skip a felled trunk at
    /// QUERY time (R-4232's rule; the bake only removes it from the navmesh and the drawing). Rides on <see cref="DoorStates.Trees"/>; built when the records change.
    /// </summary>
    public sealed class FelledTrees
    {
        private readonly HashSet<long> _keys;
        private readonly (int X, int Y)[] _sorted;
        private readonly float[] _yaw;   // ⭐ CE-13046 — each trunk's fall (rad, ENU), parallel to _sorted: where its log lies
        private FelledTrees(List<(int X, int Y, double At, float Yaw)> sorted)
        {
            _sorted = new (int, int)[sorted.Count];
            _yaw = new float[sorted.Count];
            for (int i = 0; i < sorted.Count; i++) { _sorted[i] = (sorted[i].X, sorted[i].Y); _yaw[i] = sorted[i].Yaw; }
            _keys = new HashSet<long>(_sorted.Length);
            ulong h = 1469598103934665603UL;
            foreach (var k in _sorted) { _keys.Add(Key(k)); h ^= (ulong)Key(k); h *= 1099511628211UL; }
            Hash = h == 0 ? 1 : h;
        }

        /// <summary>⭐ <c>CE-13046</c> — the fall of trunk <paramref name="i"/> (rad, ENU, ccw from east; 0 for a trunk felled in a loaded save — no live fall).</summary>
        public float YawAt(int i) => _yaw[i];

        /// <summary>⭐ <c>CE-13046</c> — the fall of the felled trunk at <paramref name="key"/>; false when it is not felled. ⛔ No allocation.</summary>
        public bool TryYaw((int X, int Y) key, out float yaw)
        {
            int i = Array.BinarySearch(_sorted, key);
            yaw = i >= 0 ? _yaw[i] : 0f;
            return i >= 0;
        }

        /// <summary>⭐ <c>CE-13046</c> — the stumps and logs of the felled trunks <paramref name="world"/> still STANDS (a world not yet rebaked for them; the rebaked one holds
        /// them as pieces already, <see cref="TerrainObstacles"/>), for the query loops to test after the pieces. Built once per world; ⛔ no allocation after that.</summary>
        public TerrainPrism[] PiecesStandingIn(TerrainWorld world)
        {
            var c = Volatile.Read(ref _pieces);
            if (c != null && ReferenceEquals(c.World, world)) return c.Pieces;
            var built = new PiecesCache(world, FallenTrunks.PiecesOf(world, this));   // a parallel query may build it twice — the same pieces, the last one kept
            Volatile.Write(ref _pieces, built);
            return built.Pieces;
        }

        private sealed record PiecesCache(TerrainWorld World, TerrainPrism[] Pieces);
        private PiecesCache? _pieces;

        private static long Key((int X, int Y) k) => ((long)k.X << 32) | (uint)k.Y;

        public int Count => _sorted.Length;
        public (int X, int Y) this[int i] => _sorted[i];
        /// <summary>A hash of the felled set (never 0): the bake's input signature.</summary>
        public ulong Hash { get; }

        /// <summary>True when <paramref name="prism"/> is a lone trunk (or a torn net bay's prism) this view has felled. ⛔ No allocation.</summary>
        public bool Felled(TerrainPrism prism)
            => (prism.Kind == TerrainPrismKind.Tree || prism.Material is { CatchesFlyers: true }) && _keys.Contains(Key(TreeDamages.KeyOf(prism)));   // ⭐ CE-13021 (NR-5) — a TORN net bay (a catcher prism) is "felled" the same way

        public bool Contains((int X, int Y) key) => _keys.Contains(Key(key));

        public static FelledTrees? Of(ISimulationView view)
        {
            if (view is not EntityRepository repo)
            {
                var q = view.Query().With<TreeDamage>().WithLifecycle(EntityLifecycle.All).Build();
                var scratch = new List<(int X, int Y, double At, float Yaw)>();
                foreach (var e in q) Collect(view.GetComponentRO<TreeDamage>(e), scratch);
                return Make(scratch);
            }
            if (!repo.IsComponentTypeRegistered<TreeDamage>()) return null;
            if (ViewTableCache<TreeDamage>.Holds(repo)) return t_last;   // ⭐ CE-5000 — the one stamp cache
            var list = t_scratch ??= new List<(int X, int Y, double At, float Yaw)>(32);
            list.Clear();
            foreach (var e in ViewTableCache<TreeDamage>.Begin(repo))
            {
                Collect(repo.GetComponentRO<TreeDamage>(e), list);
                ViewTableCache<TreeDamage>.Read(e);
            }
            ViewTableCache<TreeDamage>.Taken(repo);
            Dedupe(list);
            if (t_last is { } last && last.Same(list)) return last;
            if (list.Count == 0) return t_last = null;
            return t_last = new FelledTrees(list);
        }

        private bool Same(List<(int X, int Y, double At, float Yaw)> sorted)
        {
            if (sorted.Count != _sorted.Length) return false;
            for (int i = 0; i < _sorted.Length; i++) if (_sorted[i] != (sorted[i].X, sorted[i].Y) || _yaw[i] != sorted[i].Yaw) return false;
            return true;
        }

        private static FelledTrees? Make(List<(int X, int Y, double At, float Yaw)> list)
        {
            if (list.Count == 0) return null;
            Dedupe(list);
            return new FelledTrees(list);
        }

        /// <summary>Sorted by key, one entry per key: ⭐ <c>CE-13046</c> — two records holding one trunk keep the EARLIEST fall (sorted by key, then time), on every node alike.</summary>
        private static void Dedupe(List<(int X, int Y, double At, float Yaw)> list)
        {
            list.Sort();
            for (int i = list.Count - 1; i > 0; i--) if (list[i].X == list[i - 1].X && list[i].Y == list[i - 1].Y) list.RemoveAt(i);
        }

        private static void Collect(in TreeDamage d, List<(int X, int Y, double At, float Yaw)> into)
        {
            int n = Math.Min((int)d.Count, TreeDamage.Capacity);
            for (int i = 0; i < n; i++) { var t = d.Trunk(i); into.Add((t.X, t.Y, t.At, t.Yaw)); }
        }

        [ThreadStatic] private static FelledTrees? t_last;
        [ThreadStatic] private static List<(int X, int Y, double At, float Yaw)>? t_scratch;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4603</c> (B-6) — turns <see cref="TreeFellEvent"/>s into <see cref="TreeDamage"/> entities: THE cell-record writer (<see cref="CellRecordSystem{TRecord, TItem}"/>,
    /// CE-5000) with the felling event and a trunk's cell. ⛔ Never in a replay; writes only entities this node owns.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class TreeDamageSystem : CellRecordSystem<TreeDamage, FelledTrunk>
    {
        /// <summary>The wire ordinal of <c>EDescriptorType.dtTreeDamage</c> (NED). ⚠ A rail pins the two equal.</summary>
        public const long DescriptorOrdinal = 185;
        public static readonly long OwnershipKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(DescriptorOrdinal, 0);

        protected override long DescriptorKey => OwnershipKey;
        protected override long TkbType => TreeDamages.TkbType;
        protected override (int X, int Y) CellOf(in FelledTrunk item) => TreeDamages.CellOf(item.Key);

        protected override void ReadItems(EntityRepository repo, List<FelledTrunk> into)
        {
            if (!repo.Bus.IsRegistered<TreeFellEvent>()) return;
            var events = repo.ReadEvents<TreeFellEvent>();
            if (events.Length == 0) return;
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);   // allocation-free; only when an event carries no time
            for (int i = 0; i < events.Length; i++)
            {
                ref readonly var e = ref events[i];
                into.Add(new FelledTrunk(e.X, e.Y, e.FallYaw, e.At > 0.0 ? e.At : now));   // ⭐ CE-11110 — the fall rides with the trunk
            }
        }

        public static bool OwnsDamage(EntityRepository repo, Entity e) => OwnsRecord(repo, e, OwnershipKey);
    }

    /// <summary>⭐ <c>CE-4603</c> — <c>trees.json</c>: which lone trunks a blast fells.</summary>
    public sealed class TreeFellTable
    {
        public float MinKg { get; init; } = 2f;
        public float FellPerCbrtKg { get; init; } = 1.2f;

        private static readonly Lazy<TreeFellTable> s_shared = new(() =>
        {
            using var s = typeof(TreeFellTable).Assembly.GetManifestResourceStream("Fdp.Toolkit.Terrain.trees.json") ?? throw new InvalidOperationException("trees.json is not embedded");
            using var r = new System.IO.StreamReader(s);
            using var doc = System.Text.Json.JsonDocument.Parse(r.ReadToEnd());
            return new TreeFellTable { MinKg = doc.RootElement.GetProperty("minKg").GetSingle(), FellPerCbrtKg = doc.RootElement.GetProperty("fellPerCbrtKg").GetSingle() };
        });
        public static TreeFellTable Shared => s_shared.Value;

        /// <summary>The radius a blast of <paramref name="kg"/> fells lone trunks in, 0 below the threshold.</summary>
        public float Radius(float kg) => kg >= MinKg ? FellPerCbrtKg * MathF.Cbrt(kg) : 0f;
    }

    /// <summary>
    /// ⭐ <c>CE-4603</c> — the LONE tree trunks of a world, indexed by a 16 m grid (built once per world): "which trunks stand near a point" for a blast and the
    /// bulldozer's resolver, never a scan of every piece.
    /// </summary>
    public static class LoneTrees
    {
        private const float Cell = 16f;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TerrainWorld, Dictionary<long, int[]>> s_index = new();

        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;

        /// <summary>Appends to <paramref name="into"/> every lone trunk (a prism index) whose centre lies within <paramref name="radius"/> of <paramref name="at"/>.</summary>
        public static void Near(TerrainWorld world, Vector2 at, float radius, List<int> into)
        {
            var index = s_index.GetValue(world, Build);
            int x0 = (int)MathF.Floor((at.X - radius) / Cell), x1 = (int)MathF.Floor((at.X + radius) / Cell);
            int y0 = (int)MathF.Floor((at.Y - radius) / Cell), y1 = (int)MathF.Floor((at.Y + radius) / Cell);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (index.TryGetValue(Key(x, y), out var list))
                        foreach (int i in list)
                        {
                            var p = world.Prisms[i];
                            if (Vector2.Distance((p.Min + p.Max) * 0.5f, at) <= radius) into.Add(i);
                        }
        }

        private static Dictionary<long, int[]> Build(TerrainWorld world)
        {
            var lists = new Dictionary<long, List<int>>();
            for (int i = 0; i < world.Prisms.Count; i++)
            {
                var p = world.Prisms[i];
                if (p.Kind != TerrainPrismKind.Tree) continue;
                var c = (p.Min + p.Max) * 0.5f;
                long k = Key((int)MathF.Floor(c.X / Cell), (int)MathF.Floor(c.Y / Cell));
                if (!lists.TryGetValue(k, out var l)) lists[k] = l = new List<int>(4);
                l.Add(i);
            }
            var d = new Dictionary<long, int[]>(lists.Count);
            foreach (var (k, l) in lists) d[k] = l.ToArray();
            return d;
        }
    }
}
