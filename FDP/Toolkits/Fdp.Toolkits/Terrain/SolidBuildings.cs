using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> (R-11025; 📄 docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md §3) — THE rule for a SOLID building (a garage, a shed, a hut: R-4193's solid prisms,
    /// <c>Kind = Building</c>, no panel, no building index, not an obstacle's box): what one is, its key (the trunk's shape: the prism's box centre in centimetres, so a pitched solid's body and its
    /// <c>&lt;id&gt;-roof</c> cap share ONE key and go together), its footprint area, the rubble it leaves (the HOUSE mound's rule, <see cref="BuildingDamageTable.RubbleOfFootprint"/>) and the
    /// solids near a point (a footprint grid, built once per world).
    /// </summary>
    public static class SolidBuildings
    {
        /// <summary>True when <paramref name="p"/> is a solid building (or its roof cap): <c>Kind = Building</c>, <c>Panel</c> and <c>Building</c> −1, not an obstacle's prism, not a rubble mound.</summary>
        public static bool IsSolid(TerrainPrism p)
        {
            if (p.Kind != TerrainPrismKind.Building || p.Panel >= 0 || p.Building >= 0) return false;
            if (p.Material is { } m && string.Equals(m.Name, BuildingDamageTable.RubbleMaterial, StringComparison.Ordinal)) return false;
            if (p.Label is { } l && (l.StartsWith(TerrainObstacles.LabelPrefix, StringComparison.Ordinal) || l.EndsWith(RubbleSuffix, StringComparison.Ordinal))) return false;
            return p.Footprint.Length >= 3;
        }

        /// <summary>The suffix a rubble mound's label carries (<see cref="BuildingDamageTable"/>'s).</summary>
        public const string RubbleSuffix = " (rubble)";

        /// <summary>True when <paramref name="p"/> is the pitched roof's CAP of a solid (its label ends <c>-roof</c>, no floors): it goes with the body and leaves no mound of its own.</summary>
        public static bool IsRoofCap(TerrainPrism p) => p.Floors == 0 && p.Label is { } l && l.EndsWith("-roof", StringComparison.Ordinal);

        /// <summary>A solid's key: its box centre in centimetres (a solid never moves; a piece index renumbers).</summary>
        public static (int X, int Y) KeyOf(TerrainPrism p)
            => ((int)MathF.Round((p.Min.X + p.Max.X) * 50f), (int)MathF.Round((p.Min.Y + p.Max.Y) * 50f));

        /// <summary>The ground cell that owns a solid's key (the trunk rule).</summary>
        public static (int X, int Y) CellOf((int X, int Y) key) => TreeDamages.CellOf(key);

        /// <summary>The footprint's area (m²).</summary>
        public static float AreaOf(TerrainPrism p)
        {
            var fp = p.Footprint;
            float a = 0f;
            for (int i = 0; i < fp.Length; i++) { var u = fp[i]; var v = fp[(i + 1) % fp.Length]; a += u.X * v.Y - v.X * u.Y; }
            return MathF.Abs(a) * 0.5f;
        }

        /// <summary>The distance from <paramref name="at"/> to the footprint (0 inside it).</summary>
        public static float DistanceTo(TerrainPrism p, Vector2 at)
        {
            if (PolygonMath.Contains(p.Footprint, at)) return 0f;
            var fp = p.Footprint;
            float best = float.MaxValue;
            for (int i = 0; i < fp.Length; i++)
            {
                var a = fp[i]; var b = fp[(i + 1) % fp.Length];
                var ab = b - a;
                float t = ab.LengthSquared() > 1e-9f ? Math.Clamp(Vector2.Dot(at - a, ab) / ab.LengthSquared(), 0f, 1f) : 0f;
                best = MathF.Min(best, Vector2.Distance(at, a + ab * t));
            }
            return best;
        }

        /// <summary>
        /// The mound a collapsed solid leaves: the HOUSE rule (<see cref="BuildingDamageTable.RubbleOfFootprint"/> — the footprint, a third of its height, material <c>rubble</c>), cached per prism so a
        /// trace asking for it every query allocates nothing after the first. A roof cap has none (<c>null</c>).
        /// </summary>
        public static TerrainPrism? RubbleOf(TerrainWorld world, TerrainPrism p)
        {
            if (IsRoofCap(p)) return null;
            if (s_rubble.TryGetValue(p, out var cached)) return cached;   // ⛔ no closure: a steady query allocates nothing
            var made = BuildingDamageTable.RubbleOfFootprint(world, p.Footprint, p.BaseZ, p.Height, p.Label ?? "solid", -1, SolidCollapseTable.Of(world).RubbleFraction);
            lock (s_rubble) { if (s_rubble.TryGetValue(p, out cached)) return cached; s_rubble.Add(p, made); }
            return made;
        }
        private static readonly ConditionalWeakTable<TerrainPrism, TerrainPrism> s_rubble = new();

        /// <summary>The mound clipped to land (<see cref="RubbleMound"/> — one piece, or one per dry run when water is in its way): what the BAKE adds.</summary>
        public static List<TerrainPrism> RubblePiecesOf(TerrainWorld world, TerrainPrism p)
        {
            var whole = RubbleOf(world, p);
            return whole == null ? new List<TerrainPrism>() : RubbleMound.Pieces(world, -1, whole);
        }

        // ── ⭐ CE-11120 — a solid's CLIENT key: <terrain>/<label> of its BODY, built the way BuildingDamages.KeyOf builds a house's ────────────────────────────────────────────
        private static readonly ConditionalWeakTable<TerrainWorld, Dictionary<long, string>> s_labelKeys = new();
        private static long LabelSlot(int x, int y) => ((long)x << 32) | (uint)y;

        /// <summary>
        /// ⭐ <c>CE-11120</c> (gateway DD-043 P-4) — the key a client files solid <paramref name="key"/> (<see cref="KeyOf"/>: the prism's box centre in cm) under: <c>"&lt;terrain&gt;/&lt;body label&gt;"</c>, the SAME form as
        /// <see cref="BuildingDamages.KeyOf"/> (<c>world.Name + "/" + label</c>, no prefix when the world has no name). The BODY's label, never the <c>-roof</c> cap's (they share the key). <c>null</c> when no solid
        /// body of <paramref name="world"/> has that key, or the body has no label. Built once per world; a call is one dictionary lookup, 0 B (the strings are made at the build). ⛔ No LINQ.
        /// </summary>
        public static string? LabelKeyOf(TerrainWorld world, (int X, int Y) key)
            => s_labelKeys.GetValue(world, BuildLabelKeys).TryGetValue(LabelSlot(key.X, key.Y), out var label) ? label : null;

        private static Dictionary<long, string> BuildLabelKeys(TerrainWorld world)
        {
            var d = new Dictionary<long, string>();
            for (int i = 0; i < world.Prisms.Count; i++)
            {
                var p = world.Prisms[i];
                if (!IsSolid(p) || IsRoofCap(p) || string.IsNullOrEmpty(p.Label)) continue;
                var k = KeyOf(p);
                long slot = LabelSlot(k.X, k.Y);
                if (d.ContainsKey(slot)) continue;   // two bodies on one key: the first (the bake order) names it
                d[slot] = string.IsNullOrEmpty(world.Name) ? p.Label! : world.Name + "/" + p.Label;
            }
            return d;
        }

        // ── the solids near a point: a 16 m grid of footprint boxes, built once per world ────────────────────────────────────────────────────────────────────────
        private const float Cell = 16f;
        private static readonly ConditionalWeakTable<TerrainWorld, Dictionary<long, int[]>> s_index = new();
        private static long CellKey(int x, int y) => ((long)x << 32) | (uint)y;

        /// <summary>
        /// Appends to <paramref name="into"/> every solid BODY (a prism index; a roof cap is not listed: it follows its body by key) whose footprint lies within <paramref name="reach"/> of
        /// <paramref name="at"/>. ⛔ No LINQ; the list is the caller's scratch.
        /// </summary>
        public static void Near(TerrainWorld world, Vector2 at, float reach, List<int> into)
        {
            var index = s_index.GetValue(world, Build);
            int x0 = (int)MathF.Floor((at.X - reach) / Cell), x1 = (int)MathF.Floor((at.X + reach) / Cell);
            int y0 = (int)MathF.Floor((at.Y - reach) / Cell), y1 = (int)MathF.Floor((at.Y + reach) / Cell);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (index.TryGetValue(CellKey(x, y), out var list))
                        for (int k = 0; k < list.Length; k++)
                        {
                            int i = list[k];
                            if (into.Contains(i)) continue;   // a prism spanning several cells
                            if (DistanceTo(world.Prisms[i], at) <= reach) into.Add(i);
                        }
        }

        private static Dictionary<long, int[]> Build(TerrainWorld world)
        {
            var lists = new Dictionary<long, List<int>>();
            for (int i = 0; i < world.Prisms.Count; i++)
            {
                var p = world.Prisms[i];
                if (!IsSolid(p) || IsRoofCap(p)) continue;
                int x0 = (int)MathF.Floor(p.Min.X / Cell), x1 = (int)MathF.Floor(p.Max.X / Cell);
                int y0 = (int)MathF.Floor(p.Min.Y / Cell), y1 = (int)MathF.Floor(p.Max.Y / Cell);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        long k = CellKey(x, y);
                        if (!lists.TryGetValue(k, out var l)) lists[k] = l = new List<int>(4);
                        l.Add(i);
                    }
            }
            var d = new Dictionary<long, int[]>(lists.Count);
            foreach (var (k, l) in lists) d[k] = l.ToArray();
            return d;
        }

        /// <summary>
        /// ⭐ P-4 — would a burst of <paramref name="kg"/> kg of explosive at <paramref name="burst"/> flatten solid <paramref name="p"/>? The explosive must reach <c>max(minKg, kgPerSquareMetre × area)</c> and
        /// the burst lie inside the footprint or within <c>reachZ × ∛kg</c> of it (and not above the roof by more than that).
        /// </summary>
        public static bool Collapses(SolidCollapseTable table, TerrainPrism p, Vector3 burst, float kg)
        {
            if (kg < table.MinKg || kg < table.KgPerSquareMetre * AreaOf(p)) return false;
            float reach = table.ReachZ * MathF.Cbrt(kg);
            if (burst.Z > p.TopZ + reach || burst.Z < p.BaseZ - reach) return false;
            return DistanceTo(p, new Vector2(burst.X, burst.Y)) <= reach;
        }
    }

    /// <summary>⭐ <c>CE-11116</c> — <c>solids.json</c>: when a blast flattens a solid building, and what it leaves (the embedded table, overlaid by a terrain folder's own <c>solids.json</c> the way <c>breaches.json</c> is).</summary>
    public sealed class SolidCollapseTable
    {
        /// <summary>A warhead below this many kg of explosive never flattens a solid.</summary>
        public float MinKg { get; init; } = 1.5f;
        /// <summary>The explosive needed per square metre of footprint (kg/m²): a solid needs at least <c>kgPerSquareMetre × area</c>.</summary>
        public float KgPerSquareMetre { get; init; } = 0.07f;
        /// <summary>The burst's reach beyond the footprint, per ∛kg.</summary>
        public float ReachZ { get; init; } = 0.5f;
        /// <summary>The mound's height as a share of the solid's: 0.18, under the hull's step (the house rule's third is 0.87 m for a garage and holds a hull).</summary>
        public float RubbleFraction { get; init; } = 0.18f;

        private static readonly Lazy<SolidCollapseTable> s_shared = new(() =>
        {
            using var s = typeof(SolidCollapseTable).Assembly.GetManifestResourceStream("Fdp.Toolkit.Terrain.solids.json") ?? throw new InvalidOperationException("solids.json is not embedded");
            using var r = new System.IO.StreamReader(s);
            return Parse(r.ReadToEnd(), "shared solids.json");
        });
        public static SolidCollapseTable Shared => s_shared.Value;

        /// <summary>The table <paramref name="world"/> was parsed with (the shared one overlaid by its folder's <c>solids.json</c>).</summary>
        public static SolidCollapseTable Of(TerrainWorld? world) => world?.Solids ?? Shared;

        public static SolidCollapseTable Parse(string json, string source)
        {
            JsonNode? root;
            try { root = JsonNode.Parse(json); }
            catch (JsonException ex) { throw new ArgumentException($"Solid table '{source}' is not valid JSON: {ex.Message}", ex); }
            if (root is not JsonObject o) throw new ArgumentException($"Solid table '{source}' is not an object.");
            float F(string k) => o[k] is { } n ? (float)n.GetValue<double>() : throw new ArgumentException($"Solid table '{source}': '{k}' is missing.");
            var t = new SolidCollapseTable { MinKg = F("minKg"), KgPerSquareMetre = F("kgPerSquareMetre"), ReachZ = F("reachZ"), RubbleFraction = F("rubbleFraction") };
            if (t.MinKg < 0f || t.KgPerSquareMetre < 0f || t.ReachZ < 0f || t.RubbleFraction <= 0f || t.RubbleFraction > 1f)
                throw new ArgumentException($"Solid table '{source}': minKg, kgPerSquareMetre and reachZ must not be negative and rubbleFraction must lie in (0, 1].");
            return t;
        }

        /// <summary>This table with the keys <paramref name="overrideJson"/> names replaced (a terrain folder's own <c>solids.json</c>).</summary>
        public SolidCollapseTable WithOverrides(string? overrideJson, string source)
        {
            if (string.IsNullOrWhiteSpace(overrideJson)) return this;
            JsonNode? root;
            try { root = JsonNode.Parse(overrideJson); }
            catch (JsonException ex) { throw new ArgumentException($"Solid table '{source}' is not valid JSON: {ex.Message}", ex); }
            if (root is not JsonObject over) throw new ArgumentException($"Solid table '{source}' is not an object.");
            var merged = new JsonObject { ["minKg"] = MinKg, ["kgPerSquareMetre"] = KgPerSquareMetre, ["reachZ"] = ReachZ, ["rubbleFraction"] = RubbleFraction };
            foreach (var (k, v) in over) if (k != "//" && k != "$comment") merged[k] = v?.DeepClone();
            return Parse(merged.ToJsonString(), source);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> (P-2) — one solid building's collapse: its key (the box centre, centimetres — an identity, so the record dedups by it), WHEN (sim seconds), WHY (<see cref="BreachCause"/>) and the
    /// blast point (the debris is thrown away from it, as a house's). The item of a <see cref="SolidDamage"/> cell record.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SolidCollapse : IEquatable<SolidCollapse>
    {
        public int X;
        public int Y;
        public float At;
        public byte Cause;
        public float BlastX, BlastY, BlastZ;
        public readonly bool Equals(SolidCollapse o) => X == o.X && Y == o.Y;   // identity: the key
        public override readonly bool Equals(object? obj) => obj is SolidCollapse o && Equals(o);
        public override readonly int GetHashCode() => HashCode.Combine(X, Y);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> (P-2) — the solid buildings ONE deciding node collapsed in ONE ground cell: per entry the prism's centre key, when, the cause and the blast point. Unmanaged, recorded, replicated
    /// (<c>dtSolidDamage</c>), saved as <c>TerrainObjects["#solids"]</c>, read by every node through <see cref="CollapsedSolids"/> on <see cref="DoorStates.Solids"/>. The <see cref="TreeDamage"/> shape,
    /// a SIBLING on the shared <see cref="CellRecordSystem{TRecord, TItem}"/> (it needs facts a trunk has not).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.SolidDamage)]
    [DataPolicy(DataPolicy.NoScenario)]
    public unsafe struct SolidDamage : ICellRecord<SolidCollapse>
    {
        int ICellRecord<SolidCollapse>.CellX { get => CellX; set => CellX = value; }
        int ICellRecord<SolidCollapse>.CellY { get => CellY; set => CellY = value; }
        readonly int ICellRecord<SolidCollapse>.ItemCount => Count;
        readonly bool ICellRecord<SolidCollapse>.IsFull => Count >= Capacity;
        readonly SolidCollapse ICellRecord<SolidCollapse>.Item(int i) => Get(i);
        bool ICellRecord<SolidCollapse>.TryAdd(in SolidCollapse item, out bool full) => SolidDamages.Add(ref this, item, out full);

        public const int Capacity = 16;
        public int CellX;
        public int CellY;
        public byte Count;
        /// <summary>Each collapsed solid's centre, centimetres.</summary>
        public fixed int X[Capacity];
        public fixed int Y[Capacity];
        /// <summary>Sim seconds it collapsed at.</summary>
        public fixed float At[Capacity];
        /// <summary><see cref="BreachCause"/>.</summary>
        public fixed byte Cause[Capacity];
        public fixed float BlastX[Capacity];
        public fixed float BlastY[Capacity];
        public fixed float BlastZ[Capacity];

        public readonly SolidCollapse Get(int i)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            return new SolidCollapse { X = X[i], Y = Y[i], At = At[i], Cause = Cause[i], BlastX = BlastX[i], BlastY = BlastY[i], BlastZ = BlastZ[i] };
        }

        public void Set(int i, in SolidCollapse c)
        {
            if ((uint)i >= Capacity) throw new ArgumentOutOfRangeException(nameof(i));
            X[i] = c.X; Y[i] = c.Y; At[i] = c.At; Cause[i] = c.Cause; BlastX[i] = c.BlastX; BlastY[i] = c.BlastY; BlastZ[i] = c.BlastZ;
        }
    }

    /// <summary>⭐ <c>CE-11116</c> — the rules of a <see cref="SolidDamage"/>.</summary>
    public static class SolidDamages
    {
        /// <summary>⭐ The TKB type of a solid-damage entity (bare).</summary>
        public const long TkbType = 7212;

        public static bool Add(ref SolidDamage d, in SolidCollapse item, out bool full)
        {
            full = false;
            for (int i = 0; i < d.Count; i++) { var g = d.Get(i); if (g.X == item.X && g.Y == item.Y) return false; }
            if (d.Count >= SolidDamage.Capacity) { full = true; return false; }
            d.Set(d.Count, in item); d.Count++;
            return true;
        }
    }

    /// <summary>⭐ <c>CE-11116</c> — "this solid building collapsed": published by the deciding node (a blast, a player's hull), read by <see cref="SolidDamageSystem"/> the frame after. LOCAL.</summary>
    [EventId(TerrainEventIds.SolidCollapse)]
    [StructLayout(LayoutKind.Sequential)]
    public struct SolidCollapseEvent
    {
        public int X;
        public int Y;
        /// <summary><see cref="BreachCause"/>.</summary>
        public byte Cause;
        public float BlastX, BlastY, BlastZ;
        public float ExplosiveKg;
        public Entity By;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> — the solid buildings AS ONE VIEW SEES THEM collapsed (the union of every <see cref="SolidDamage"/> entity): sight, fire and the hull test a collapsed solid at its RUBBLE height at
    /// QUERY time (R-4232's rule; the bake only swaps the prism for the mound in the navmesh and the drawing). Rides on <see cref="DoorStates.Solids"/>; built when the records change.
    /// </summary>
    public sealed class CollapsedSolids
    {
        private readonly HashSet<long> _keys;
        private readonly SolidCollapse[] _sorted;
        private CollapsedSolids(SolidCollapse[] sorted)
        {
            _sorted = sorted;
            _keys = new HashSet<long>(sorted.Length);
            ulong h = 1469598103934665603UL;
            foreach (var k in sorted) { _keys.Add(Key(k.X, k.Y)); h ^= (ulong)Key(k.X, k.Y); h *= 1099511628211UL; }
            Hash = h == 0 ? 1 : h;
        }

        private static long Key(int x, int y) => ((long)x << 32) | (uint)y;

        public int Count => _sorted.Length;
        public SolidCollapse this[int i] => _sorted[i];
        /// <summary>A hash of the collapsed set (never 0): the bake's input signature.</summary>
        public ulong Hash { get; }

        /// <summary>True when <paramref name="prism"/> is a solid building (or its roof cap) this view has collapsed. ⛔ No allocation (the key test first: a view with none costs nothing).</summary>
        public bool Collapsed(TerrainPrism prism)
            => prism.Kind == TerrainPrismKind.Building && _keys.Contains(CollapsedKey(prism)) && SolidBuildings.IsSolid(prism);

        private static long CollapsedKey(TerrainPrism p) { var k = SolidBuildings.KeyOf(p); return Key(k.X, k.Y); }

        public bool Contains((int X, int Y) key) => _keys.Contains(Key(key.X, key.Y));

        /// <summary>The collapse of <paramref name="key"/> (when, why, the blast), or false.</summary>
        public bool TryGet((int X, int Y) key, out SolidCollapse c)
        {
            for (int i = 0; i < _sorted.Length; i++) if (_sorted[i].X == key.X && _sorted[i].Y == key.Y) { c = _sorted[i]; return true; }
            c = default; return false;
        }

        public static CollapsedSolids? Of(ISimulationView view)
        {
            if (view is not EntityRepository repo)
            {
                var q = view.Query().With<SolidDamage>().WithLifecycle(EntityLifecycle.All).Build();
                var scratch = new List<SolidCollapse>();
                foreach (var e in q) Collect(view.GetComponentRO<SolidDamage>(e), scratch);
                return Make(scratch);
            }
            if (!repo.IsComponentTypeRegistered<SolidDamage>()) return null;
            if (ViewTableCache<SolidDamage>.Holds(repo)) return t_last;   // ⭐ CE-5000 — the one stamp cache
            var list = t_scratch ??= new List<SolidCollapse>(32);
            list.Clear();
            foreach (var e in ViewTableCache<SolidDamage>.Begin(repo))
            {
                Collect(repo.GetComponentRO<SolidDamage>(e), list);
                ViewTableCache<SolidDamage>.Read(e);
            }
            ViewTableCache<SolidDamage>.Taken(repo);
            Normalise(list);
            if (t_last is { } last && last.Same(list)) return last;
            if (list.Count == 0) return t_last = null;
            return t_last = new CollapsedSolids(list.ToArray());
        }

        /// <summary>The collapsed set read from the records NOW, never from the per-thread cache (a judge samples between ticks), or null when none.</summary>
        public static CollapsedSolids? Fresh(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<SolidDamage>()) return null;
            var list = new List<SolidCollapse>();
            foreach (var e in repo.Query().With<SolidDamage>().WithLifecycle(EntityLifecycle.AllButTearDown).Build()) Collect(repo.GetComponentRO<SolidDamage>(e), list);
            return Make(list);
        }

        private static void Normalise(List<SolidCollapse> list)
        {
            list.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            for (int i = list.Count - 1; i > 0; i--) if (list[i].Equals(list[i - 1])) list.RemoveAt(i);
        }

        private bool Same(List<SolidCollapse> sorted)
        {
            if (sorted.Count != _sorted.Length) return false;
            for (int i = 0; i < _sorted.Length; i++)
            {
                var a = _sorted[i]; var b = sorted[i];
                if (a.X != b.X || a.Y != b.Y || a.At != b.At || a.Cause != b.Cause || a.BlastX != b.BlastX || a.BlastY != b.BlastY || a.BlastZ != b.BlastZ) return false;
            }
            return true;
        }

        private static CollapsedSolids? Make(List<SolidCollapse> list)
        {
            if (list.Count == 0) return null;
            Normalise(list);
            return new CollapsedSolids(list.ToArray());
        }

        private static void Collect(in SolidDamage d, List<SolidCollapse> into)
        {
            int n = Math.Min((int)d.Count, SolidDamage.Capacity);
            for (int i = 0; i < n; i++) into.Add(d.Get(i));
        }

        [ThreadStatic] private static CollapsedSolids? t_last;
        [ThreadStatic] private static List<SolidCollapse>? t_scratch;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> — turns <see cref="SolidCollapseEvent"/>s into <see cref="SolidDamage"/> entities: THE cell-record writer (<see cref="CellRecordSystem{TRecord, TItem}"/>) with the collapse
    /// event and a solid's cell. ⛔ Never in a replay; writes only entities this node owns.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class SolidDamageSystem : CellRecordSystem<SolidDamage, SolidCollapse>
    {
        /// <summary>The wire ordinal of <c>EDescriptorType.dtSolidDamage</c> (NED). ⚠ A rail pins the two equal.</summary>
        public const long DescriptorOrdinal = 269;
        public static readonly long OwnershipKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(DescriptorOrdinal, 0);

        protected override long DescriptorKey => OwnershipKey;
        protected override long TkbType => SolidDamages.TkbType;
        protected override (int X, int Y) CellOf(in SolidCollapse item) => SolidBuildings.CellOf((item.X, item.Y));

        protected override void ReadItems(EntityRepository repo, List<SolidCollapse> into)
        {
            if (!repo.Bus.IsRegistered<SolidCollapseEvent>()) return;
            var events = repo.ReadEvents<SolidCollapseEvent>();
            float now = (float)Fdp.Toolkit.Time.SimClock.Of(repo).TotalTime;
            for (int i = 0; i < events.Length; i++)
                into.Add(new SolidCollapse { X = events[i].X, Y = events[i].Y, At = now, Cause = events[i].Cause, BlastX = events[i].BlastX, BlastY = events[i].BlastY, BlastZ = events[i].BlastZ });
        }

        public static bool OwnsDamage(EntityRepository repo, Entity e) => OwnsRecord(repo, e, OwnershipKey);
    }
}
