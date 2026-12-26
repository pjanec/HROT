#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-5097</c> (sparse terrain B6 ②, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.2 "Portals") — the JOINED routes: a path whose ends lie on
/// different meshes (or whose outer line crosses an inset) goes through PORTALS, points of an inset's ring that stand on both meshes.
/// <list type="bullet">
/// <item>Portals are built with the provider (so at every publish): where a road crosses the middle of a ring, and every 100 m along that middle, kept when both
/// meshes have ground within one outer cell. In a sorted, stable order.</item>
/// <item>The portal of a route is chosen by two one-to-many searches (from the start over all portals, from the goal over all portals), the least sum; then the legs
/// are planned and joined. STATELESS: a start or goal in a ring is on both meshes, so a re-plan from there plans straight on.</item>
/// <item>No complete route ⇒ the legs to the best portal and the last leg's partial path (the callers rely on partial paths).</item>
/// <item>The last route of a thread is kept, so <c>PathCost</c> then <c>PlanPath</c> of one pair searches once. Warm queries allocate nothing.</item>
/// </list>
/// </summary>
public sealed partial class DomainNavmeshProvider
{
    /// <summary>The spacing of the sampled portals along a ring's middle line (m).</summary>
    public const float PortalSpacingM = 100f;
    /// <summary>A search that must reach every portal, however far (m).</summary>
    private const float Everywhere = 1e7f;
    /// <summary>The longest joined route kept (waypoints); a longer one is partial.</summary>
    private const int MaxRoute = 8192;
    /// <summary>The most portals a batch of targets is costed through (each target's likeliest, by cost from the start and straight line on).</summary>
    private const int BatchPortals = 8;

    /// <summary>One portal: the point as each mesh has it (at most one outer cell apart), on the ground.</summary>
    public readonly record struct Portal(Vector3 OnFine, Vector3 OnOuter);

    private static readonly NavLayerMask[] LandLayers = { NavLayerMask.Infantry, NavLayerMask.Vehicle };
    private Portal[][][] _portals = Array.Empty<Portal[][]>();   // [land layer][inset]
    private readonly List<string> _warnings = new();

    /// <summary>One line per ring and land layer that got no portal (also logged): routes cannot cross that ring.</summary>
    public IReadOnlyList<string> PortalWarnings => _warnings;

    /// <summary>The portals of inset <paramref name="inset"/> for the mask's layer (infantry when the mask names both).</summary>
    public ReadOnlySpan<Portal> Portals(int inset, uint layerMask) => _portals.Length == 0 ? default : _portals[LayerOf(layerMask)][inset];

    private static int LayerOf(uint mask) => (mask & (uint)NavLayerMask.Infantry) != 0 ? 0 : 1;

    private void BuildPortals()
    {
        var insets = _world.Insets;
        if (Fine == null || Outer == null || _world.Outer is not { } outer) return;
        float cell = NavmeshBakeSettings.Outer.CoarseCellSize;
        var at = new List<Vector2>();
        var list = new List<Portal>();
        _portals = new Portal[LandLayers.Length][][];
        for (int l = 0; l < LandLayers.Length; l++) _portals[l] = new Portal[insets.Count][];
        for (int i = 0; i < insets.Count; i++)
        {
            var s = insets[i];
            var half = new Vector2(_ring * 0.5f);
            Vector2 min = s.Min - half, max = s.Max + half;
            at.Clear();
            // (a) each road crossing the ring's middle line
            foreach (var chain in outer.Roads ?? (IReadOnlyList<CrossingLinks.RoadChain>)Array.Empty<CrossingLinks.RoadChain>())
                for (int k = 1; k < chain.Line.Length; k++)
                    Crossed(chain.Line[k - 1], chain.Line[k], min, max, at);
            // (b) samples along the middle line, from its south-west corner round
            var size = max - min;
            float around = 2f * (size.X + size.Y);
            for (float d = 0f; d < around; d += PortalSpacingM)
                at.Add(d < size.X ? new Vector2(min.X + d, min.Y)
                     : d < size.X + size.Y ? new Vector2(max.X, min.Y + d - size.X)
                     : d < 2f * size.X + size.Y ? new Vector2(max.X - (d - size.X - size.Y), max.Y)
                     : new Vector2(min.X, max.Y - (d - 2f * size.X - size.Y)));
            at.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            for (int l = 0; l < LandLayers.Length; l++)
            {
                uint mask = (uint)LandLayers[l];
                list.Clear();
                if (Fine.HasLayer(mask) && Outer.HasLayer(mask))
                    foreach (var q in at)
                    {
                        var p = OnGround(new Vector3(q, 0f));
                        if (!Fine.ProjectNear(p, cell, out var fine, mask) || Across(p, fine) > cell) continue;
                        fine = OnGround(fine);
                        if (!OuterSnap(fine, cell, near: true, mask, out var coarse)) continue;
                        list.Add(new Portal(fine, coarse));
                    }
                _portals[l][i] = list.ToArray();
                if (list.Count == 0 && Outer.HasLayer(mask))
                {
                    string warning = FormattableString.Invariant($"terrain '{_world.Name}': the ring of inset {i} has no {LandLayers[l]} portal — no route crosses it");
                    _warnings.Add(warning);
                    Fdp.Core.Logging.FdpLog<DomainNavmeshProvider>.Warn("[Navmesh] {0}", warning);
                }
            }
        }
    }

    private static float Across(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

    /// <summary>Adds where the piece a-b meets the rectangle's edges.</summary>
    private static void Crossed(Vector2 a, Vector2 b, Vector2 min, Vector2 max, List<Vector2> into)
    {
        var d = b - a;
        if (d.X != 0f)
            foreach (float x in stackalloc[] { min.X, max.X })
            {
                float t = (x - a.X) / d.X, y = a.Y + t * d.Y;
                if (t >= 0f && t < 1f && y >= min.Y && y <= max.Y) into.Add(new Vector2(x, y));
            }
        if (d.Y != 0f)
            foreach (float y in stackalloc[] { min.Y, max.Y })
            {
                float t = (y - a.Y) / d.Y, x = a.X + t * d.X;
                if (t >= 0f && t < 1f && x >= min.X && x <= max.X) into.Add(new Vector2(x, y));
            }
    }

    // ── which pairs are joined ───────────────────────────────────────────────────────────────

    /// <summary>Where one end of a path stands: the inset whose rectangle or ring holds it (−1: none), and whether the outer mesh has it.</summary>
    private void End(Vector3 p, uint mask, out int inset, out bool outer)
    {
        Locate(p, out inset, out outer);
        if (outer) outer = OuterSnap(p, SnapAcrossM, near: false, mask, out _);
    }

    /// <summary>The first inset whose interior the straight line a-b passes through, or −1.</summary>
    private int CrossedInset(Vector3 a, Vector3 b)
    {
        var insets = _world.Insets;
        for (int i = 0; i < insets.Count; i++)
        {
            var s = insets[i];
            float t0 = 0f, t1 = 1f, dx = b.X - a.X, dy = b.Y - a.Y;
            if (Clip(-dx, a.X - s.Min.X, ref t0, ref t1) && Clip(dx, s.Max.X - a.X, ref t0, ref t1)
                && Clip(-dy, a.Y - s.Min.Y, ref t0, ref t1) && Clip(dy, s.Max.Y - a.Y, ref t0, ref t1) && t1 > t0) return i;
        }
        return -1;

        static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (p == 0f) return q > 0f;
            float r = q / p;
            if (p < 0f) t0 = MathF.Max(t0, r); else t1 = MathF.Min(t1, r);
            return t0 <= t1;
        }
    }

    /// <summary>Does the pair need portals: ends on different meshes, or two outer ends whose line crosses an inset (through may be cheaper than round)?</summary>
    private bool Joins(Vector3 from, Vector3 to, uint mask)
    {
        if ((mask & Land) == 0 || Fine == null || Outer == null || _portals.Length == 0) return false;
        End(from, mask, out int a, out bool aOuter); End(to, mask, out int b, out bool bOuter);
        if (a >= 0 && a == b) return false;                                        // one inset: the fine mesh
        if (aOuter && bOuter) return CrossedInset(from, to) >= 0;
        return (aOuter || a >= 0) && (bOuter || b >= 0);                           // an end on no mesh: nothing to join
    }

    // ── the route ────────────────────────────────────────────────────────────────────────────

    /// <summary>Per thread: the last joined route and the scratch it was made in.</summary>
    private sealed class Scratch
    {
        public readonly NavWaypoint[] Route = new NavWaypoint[MaxRoute];
        public readonly NavWaypoint[] Leg = new NavWaypoint[NavmeshBakeSettings.Outer.MaxPath];
        public readonly NavWaypoint[] Direct = new NavWaypoint[MaxRoute];
        public Vector3[] Points = new Vector3[64];
        public float[] FromStart = new float[64], FromGoal = new float[64], Middle = new float[64];
        public readonly int[] Chosen = new int[BatchPortals];
        public int Count;
        public bool Whole;
        public DomainNavmeshProvider? Owner;
        public Vector3 From, To;
        public uint Mask, Version;
        public DoorStates? Doors;

        public void Room(int portals)
        {
            if (Points.Length >= portals) return;
            Points = new Vector3[portals]; FromStart = new float[portals]; FromGoal = new float[portals]; Middle = new float[portals];
        }
    }

    [ThreadStatic] private static Scratch? t_join;

    /// <summary>The joined route from <paramref name="from"/> to <paramref name="to"/> (this thread's scratch: valid until its next joined query).</summary>
    private ReadOnlySpan<NavWaypoint> Joined(Vector3 from, Vector3 to, uint mask, DoorStates? doors, out bool whole)
    {
        var x = t_join ??= new Scratch();
        uint version = QueryVersion();
        if (!(ReferenceEquals(x.Owner, this) && x.From == from && x.To == to && x.Mask == mask && x.Version == version && ReferenceEquals(x.Doors, doors)))
        {
            x.Count = 0; x.Whole = false;
            Route(x, from, to, mask, doors);
            x.Owner = this; x.From = from; x.To = to; x.Mask = mask; x.Version = version; x.Doors = doors;
        }
        whole = x.Whole;
        return x.Route.AsSpan(0, x.Count);
    }

    private void Route(Scratch x, Vector3 from, Vector3 to, uint mask, DoorStates? doors)
    {
        End(from, mask, out int a, out bool aOuter); End(to, mask, out int b, out bool bOuter);
        var insets = _portals[LayerOf(mask)];
        if (aOuter && bOuter)
        {
            // round (the outer alone) or through the inset the line crosses: the cheaper
            int i = CrossedInset(from, to);
            x.Whole = true;
            Leg(x, Outer!, from, to, mask, doors);
            bool round = x.Whole;
            float roundCost = round ? Length(x.Route.AsSpan(0, x.Count)) : float.MaxValue;
            int roundCount = x.Count;
            if (!Two(x, Outer!, insets[i], Fine!, insets[i], Outer!, from, to, mask, doors, out var p, out var q)) return;
            x.Route.AsSpan(0, roundCount).CopyTo(x.Direct);
            x.Count = 0; x.Whole = true;
            Leg(x, Outer!, from, p.OnOuter, mask, doors);
            Leg(x, Fine!, p.OnFine, q.OnFine, mask, doors);
            Leg(x, Outer!, q.OnOuter, to, mask, doors);
            if (x.Whole && Length(x.Route.AsSpan(0, x.Count)) < roundCost) return;
            x.Direct.AsSpan(0, roundCount).CopyTo(x.Route);
            x.Count = roundCount; x.Whole = round;
            return;
        }
        x.Whole = true;
        if (!aOuter && !bOuter)   // inset → inset, through the outer
        {
            if (Two(x, Fine!, insets[a], Outer!, insets[b], Fine!, from, to, mask, doors, out var p, out var q))
            {
                Leg(x, Fine!, from, p.OnFine, mask, doors);
                Leg(x, Outer!, p.OnOuter, q.OnOuter, mask, doors);
                Leg(x, Fine!, q.OnFine, to, mask, doors);
            }
            else if (Toward(x, Fine!, insets[a], from, to, mask, doors, out var out1))
            {
                Leg(x, Fine!, from, out1.OnFine, mask, doors);
                Leg(x, Outer!, out1.OnOuter, to, mask, doors);
                x.Whole = false;
            }
            else x.Whole = false;
            return;
        }
        // one portal: out of the start's inset, or into the goal's
        var set = insets[aOuter ? b : a];
        DotRecastNavmeshProvider first = aOuter ? Outer! : Fine!, last = aOuter ? Fine! : Outer!;
        if (set.Length == 0) { x.Whole = false; return; }
        x.Room(set.Length);
        Costs(x, first, set, from, mask, doors, x.FromStart);
        Costs(x, last, set, to, mask, doors, x.FromGoal);
        int best = -1; float least = float.MaxValue;
        for (int i = 0; i < set.Length; i++)
        {
            if (x.FromStart[i] == float.MaxValue || x.FromGoal[i] == float.MaxValue) continue;
            float sum = x.FromStart[i] + x.FromGoal[i];
            if (sum < least) { least = sum; best = i; }
        }
        if (best < 0) { best = Nearest(x.FromStart, set, to); x.Whole = false; }   // partial: to the best portal, then as near as the last mesh gets
        if (best < 0) return;
        var portal = set[best];
        Leg(x, first, from, aOuter ? portal.OnOuter : portal.OnFine, mask, doors);
        Leg(x, last, aOuter ? portal.OnFine : portal.OnOuter, to, mask, doors);
    }

    /// <summary>The portal reachable from the start with the least cost plus straight line to the goal, or −1.</summary>
    private static int Nearest(float[] fromStart, Portal[] set, Vector3 to)
    {
        int best = -1; float least = float.MaxValue;
        for (int i = 0; i < set.Length; i++)
        {
            if (fromStart[i] == float.MaxValue) continue;
            float sum = fromStart[i] + Across(set[i].OnFine, to);
            if (sum < least) { least = sum; best = i; }
        }
        return best;
    }

    private bool Toward(Scratch x, DotRecastNavmeshProvider mesh, Portal[] set, Vector3 from, Vector3 to, uint mask, DoorStates? doors, out Portal portal)
    {
        portal = default;
        if (set.Length == 0) return false;
        x.Room(set.Length);
        Costs(x, mesh, set, from, mask, doors, x.FromStart);
        int i = Nearest(x.FromStart, set, to);
        if (i < 0) return false;
        portal = set[i];
        return true;
    }

    /// <summary>
    /// The entry and exit portals of a three-leg route: the costs from the start and from the goal, then the middle mesh searched from the likeliest exit to fix the
    /// entry, and from that entry to fix the exit (two searches, not one per pair).
    /// </summary>
    private bool Two(Scratch x, DotRecastNavmeshProvider first, Portal[] entries, DotRecastNavmeshProvider middle, Portal[] exits, DotRecastNavmeshProvider last,
        Vector3 from, Vector3 to, uint mask, DoorStates? doors, out Portal entry, out Portal exit)
    {
        entry = default; exit = default;
        if (entries.Length == 0 || exits.Length == 0) return false;
        x.Room(Math.Max(entries.Length, exits.Length));
        Costs(x, first, entries, from, mask, doors, x.FromStart);
        Costs(x, last, exits, to, mask, doors, x.FromGoal);
        int guess = -1; float least = float.MaxValue;
        for (int i = 0; i < exits.Length; i++)
        {
            if (x.FromGoal[i] == float.MaxValue) continue;
            float sum = x.FromGoal[i] + Across(exits[i].OnFine, from);
            if (sum < least) { least = sum; guess = i; }
        }
        if (guess < 0) return false;
        bool fineMiddle = ReferenceEquals(middle, Fine);
        Costs(x, middle, entries, fineMiddle ? exits[guess].OnFine : exits[guess].OnOuter, mask, doors, x.Middle);
        int a = -1; least = float.MaxValue;
        for (int i = 0; i < entries.Length; i++)
        {
            if (x.FromStart[i] == float.MaxValue || x.Middle[i] == float.MaxValue) continue;
            float sum = x.FromStart[i] + x.Middle[i];
            if (sum < least) { least = sum; a = i; }
        }
        if (a < 0) return false;
        Costs(x, middle, exits, fineMiddle ? entries[a].OnFine : entries[a].OnOuter, mask, doors, x.Middle);
        int b = -1; least = float.MaxValue;
        for (int i = 0; i < exits.Length; i++)
        {
            if (x.Middle[i] == float.MaxValue || x.FromGoal[i] == float.MaxValue) continue;
            float sum = x.Middle[i] + x.FromGoal[i];
            if (sum < least) { least = sum; b = i; }
        }
        if (b < 0) return false;
        entry = entries[a]; exit = exits[b];
        return true;
    }

    /// <summary>One search from <paramref name="from"/> over every portal of <paramref name="set"/> on <paramref name="mesh"/>.</summary>
    private void Costs(Scratch x, DotRecastNavmeshProvider mesh, Portal[] set, Vector3 from, uint mask, DoorStates? doors, float[] costs)
    {
        bool fine = ReferenceEquals(mesh, Fine);
        for (int i = 0; i < set.Length; i++) x.Points[i] = fine ? set[i].OnFine : set[i].OnOuter;
        mesh.PathCosts(from, x.Points.AsSpan(0, set.Length), costs.AsSpan(0, set.Length), Everywhere, mask, doors);
    }

    /// <summary>Plans one leg and joins it on; a leg that is incomplete or does not fit makes the route partial.</summary>
    private void Leg(Scratch x, DotRecastNavmeshProvider mesh, Vector3 from, Vector3 to, uint mask, DoorStates? doors)
    {
        int n = mesh.PlanPathCore(from, to, x.Leg, mask, doors, out bool complete);
        if (n == 0 || !complete || n >= mesh.MaxStraight) x.Whole = false;
        for (int i = 0; i < n; i++)
        {
            if (i == 0 && x.Count > 0 && Across(x.Route[x.Count - 1].Position, x.Leg[0].Position) < 0.5f) continue;
            if (x.Count == x.Route.Length) { x.Whole = false; return; }
            x.Route[x.Count++] = x.Leg[i];
        }
    }

    private static float Length(ReadOnlySpan<NavWaypoint> route)
    {
        float length = 0f;
        for (int i = 1; i < route.Length; i++) length += Vector3.Distance(route[i - 1].Position, route[i].Position);
        return length;
    }

    // ── a batch of targets ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// The batch's targets on the OTHER mesh than the start: one search from the start over the portals, then one from each target's likeliest portal over all of
    /// them (at most <see cref="BatchPortals"/>: the cost does not grow with the targets). Inset-to-inset targets are planned one by one. ⚠ An outer target whose line crosses an inset keeps its round cost.
    /// </summary>
    private int JoinedCosts(Vector3 from, ReadOnlySpan<Vector3> to, Span<float> costs, float reach, uint mask, DoorStates? doors)
    {
        if ((mask & Land) == 0 || Fine == null || Outer == null || _portals.Length == 0) return 0;
        End(from, mask, out int a, out bool aOuter);
        if (!aOuter && a < 0) return 0;
        var insets = _portals[LayerOf(mask)];
        int searched = 0;
        // the targets behind ONE ring: the start's (start inside, targets outside) or inset j's (start outside, targets in j)
        for (int j = 0; j < insets.Length; j++)
        {
            if (aOuter ? j == a : j != a) continue;
            var set = insets[j];
            if (set.Length == 0) continue;
            int n = 0;
            for (int i = 0; i < to.Length; i++)
            {
                if (costs[i] != float.MaxValue || Vector2.Distance(new(from.X, from.Y), new(to[i].X, to[i].Y)) > reach) continue;
                End(to[i], mask, out int b, out bool bOuter);
                if (aOuter ? (bOuter || b != j) : (!bOuter || b == a)) continue;
                t_to![n] = to[i]; t_index![n] = i; t_cost![n] = float.MaxValue; n++;
            }
            if (n == 0) continue;
            var x = t_join ??= new Scratch();
            x.Owner = null;   // its scratch is reused: the kept route is gone
            x.Room(Math.Max(set.Length, n));
            Costs(x, aOuter ? Outer : Fine, set, from, mask, doors, x.FromStart);
            int chosen = 0;
            for (int i = 0; i < n && chosen < BatchPortals; i++)
            {
                int best = Nearest(x.FromStart, set, t_to![i]);
                if (best >= 0 && x.Chosen.AsSpan(0, chosen).IndexOf(best) < 0) x.Chosen[chosen++] = best;
            }
            var mesh = aOuter ? Fine : Outer;
            for (int k = 0; k < chosen; k++)
            {
                int p = x.Chosen[k];
                searched += Math.Max(0, mesh.PathCosts(aOuter ? set[p].OnFine : set[p].OnOuter, t_to.AsSpan(0, n), x.Middle.AsSpan(0, n), Everywhere, mask, doors));
                for (int i = 0; i < n; i++)
                    if (x.Middle[i] != float.MaxValue) t_cost![i] = MathF.Min(t_cost[i], x.FromStart[p] + x.Middle[i]);
            }
            for (int i = 0; i < n; i++) costs[t_index![i]] = t_cost![i];
        }
        if (aOuter) return searched;
        for (int i = 0; i < to.Length; i++)   // inset → another inset
        {
            if (costs[i] != float.MaxValue || Vector2.Distance(new(from.X, from.Y), new(to[i].X, to[i].Y)) > reach) continue;
            End(to[i], mask, out int b, out bool bOuter);
            if (!bOuter && b >= 0 && b != a) costs[i] = PathCost(from, to[i], mask, doors);
        }
        return searched;
    }
}
