using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ Buildings Stage 5b (📄 docs/DESIGN_Building_Interiors.md §3a, §3b, §3j) — a door entity's live state. The ONE writer is
    /// the door's owner (its creator today; door commands in 5d); every other node receives it through the <c>EntityDoorState</c>
    /// descriptor (R-136: entity state comes from the TKB or a published TransientLocal descriptor, never a per-node default).
    /// Every reader builds a <see cref="DoorStates"/> table from the view it runs on (R-219) — sight, fire and (5c) the navmesh.
    /// <para>⛔ <c>NoScenario</c>: a door entity is never saved (§3b K5 — the terrain recreates it); its state is saved by the
    /// scenario's <c>terrainObjects</c> section (5e), keyed by <see cref="TerrainObjectKey"/>.</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.DoorState)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct DoorState
    {
        public TerrainDoorState State;
    }

    /// <summary>
    /// ⭐ §3b K2 — the terrain-provided key of the object this entity stands for: <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>.
    /// A STRING, so it can never be mistaken for a scenario entity's saved (numeric) id. Immutable; set at birth.
    /// <para>⭐ The entities that carry it ARE the §3b K3 key → runtime-id map: <see cref="TerrainObjects.Find"/> walks them.
    /// ⛔ No second table is kept beside them — it would be a second representation of one fact.</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.TerrainObjectKey)]
    [DataPolicy(DataPolicy.NoScenario)]
    public sealed record TerrainObjectKey
    {
        public string Key { get; init; } = "";
    }

    /// <summary>Reads over the terrain-object entities (Stage 5b).</summary>
    public static class TerrainObjects
    {
        /// <summary>§3b K2 — a door's key, <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>; a world built without a name drops the first part.</summary>
        public static string DoorKey(string? terrain, string? building, string doorId)
            => string.Join('/', new[] { terrain, building, doorId }.Where(p => !string.IsNullOrEmpty(p)));

        /// <summary>The live entity standing for terrain object <paramref name="key"/>, or <see cref="Entity.Null"/>.</summary>
        public static Entity Find(EntityRepository repo, string key)
        {
            foreach (var e in repo.Query().WithManaged<TerrainObjectKey>().WithLifecycle(EntityLifecycle.All).Build())
                if (repo.GetComponent<TerrainObjectKey>(e).Key == key) return e;
            return Entity.Null;
        }

        /// <summary>Every terrain-object key that already has an entity in <paramref name="repo"/>.</summary>
        public static HashSet<string> ExistingKeys(EntityRepository repo)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in repo.Query().WithManaged<TerrainObjectKey>().WithLifecycle(EntityLifecycle.All).Build())
                keys.Add(repo.GetComponent<TerrainObjectKey>(e).Key);
            return keys;
        }
    }

    /// <summary>
    /// ⭐⭐ R-219 (📄 docs/DESIGN_Building_Interiors.md §3j "5b′") — the door states AS ONE VIEW SEES THEM: built from the
    /// <see cref="DoorState"/> + <see cref="TerrainObjectKey"/> entities of that view, index-aligned with <see cref="TerrainWorld.Doors"/>,
    /// immutable. A background module builds it from ITS snapshot, so its sight / fire / path queries see the doors of the tick it
    /// runs on — never a live value written mid-batch on the main thread.
    /// <para>⛔ Why not a field on <see cref="TerrainWorld"/> (5a/5b as first built): the terrain is shared BY REFERENCE into every
    /// background snapshot, so live state on it reaches every thread at once. ⛔ Why not a singleton: a background snapshot SHARES
    /// singleton tables with the live world (<c>EntityRepository.SyncSingletonById</c>), so a singleton swap reaches every snapshot
    /// too. Per-entity components are the one thing a snapshot really copies.</para>
    /// </summary>
    [Fdp.Core.WorldDerived("door table recomputed from door entities each call")]
    public sealed class DoorStates
    {
        private readonly byte[] _states;

        private DoorStates(byte[] states, BuildingDamageTable? damage = null, CraterTable? craters = null, FelledTrees? trees = null, PlaceKnowledgeTable? knowledge = null, WindowTable? windows = null, UnderFireTable? underFire = null, UnderFireSight? underFireSight = null, DeckTable? decks = null, CollapsedSolids? solids = null, FramePoses? frames = null) { _states = states; Solids = solids; Frames = frames; Damage = damage; Craters = craters; Trees = trees; Knowledge = knowledge ?? PlaceKnowledgeTable.Empty; Windows = windows; UnderFire = underFire ?? UnderFireTable.Empty; UnderFireSight = underFireSight ?? UnderFireSight.Empty; Decks = decks; }

        /// <summary>⭐ <c>CE-3606</c> (underground C2, design §7.1) — the framed entities of this view and where each stands this tick (null = none): every
        /// floor, sight, fire and hull reader that takes this table reads the moving buildings too, with no new parameter. ⚠ The per-thread
        /// <see cref="FramePoses"/> table, refilled in place — see its remarks.</summary>
        public FramePoses? Frames { get; }

        /// <summary>⭐ CE-4692 BL-3 — the laid-bridge decks still standing in this view (null = the view has no static obstacles): a baked deck not in it has fallen and is skipped.</summary>
        public DeckTable? Decks { get; }

        /// <summary>⭐ CE-2468 UF-4 / UF-5 (K5) — the ground known enemies cover and the route-cost maps, as the serial pass last published them for this view's world.</summary>
        public UnderFireSight UnderFireSight { get; }

        /// <summary>⭐ CE-2468 UF-4 (DESIGN_Minefields.md §9b.1 K11) — what every side knows of places under fire, as this view sees it (<see cref="UnderFireTable"/>): rides here like
        /// the minefield knowledge, on its OWN cache; the same instance while nothing changed.</summary>
        public UnderFireTable UnderFire { get; }

        /// <summary>⭐ <c>CE-5033</c> GW-2 (D-7) — the damaged windows of this view (null = none hit): a BROKEN pane is skipped at query time, as a felled trunk.</summary>
        public WindowTable? Windows { get; }

        /// <summary>⭐ <c>CE-4624</c> MS-T2 (KR-8) — what every side knows of every minefield, as this view sees it (<see cref="PlaceKnowledgeTable"/>): rides here like the craters, so
        /// every route / sight caller has it with no new parameter; the same instance while nothing changed.</summary>
        public PlaceKnowledgeTable Knowledge { get; }

        /// <summary>⭐ <c>CE-4603</c> (B-6) — the lone trunks this view has felled (null = none): sight, fire and the hull skip them at query time.</summary>
        public FelledTrees? Trees { get; }

        /// <summary>⭐ <c>CE-11116</c> (R-11025, R-4232) — the solid buildings (garages, sheds) this view has collapsed (null = none): sight, fire and the hull test a collapsed one at its rubble height at query time.</summary>
        public CollapsedSolids? Solids { get; }

        /// <summary>
        /// ⭐⭐ <c>CE-4591</c> (P-4, D-1) — the craters of this view (the union of every <see cref="GroundDamage"/> entity), or null when it holds none: the
        /// cratered ground every sight / fire / ground-height question of this view answers from, in the same tick. Rides here for the reason
        /// <see cref="Damage"/> does — every caller already passes ONE <see cref="DoorStates"/>.
        /// </summary>
        public CraterTable? Craters { get; }

        /// <summary>
        /// ⭐ <c>CE-4391</c> S-1 (UTM §8.2 B-3) — the wall breaches of this view (the union of every <see cref="BuildingDamage"/> entity), or null when
        /// it holds none. Rides here because every sight / fire / sound / path caller already passes ONE <see cref="DoorStates"/> (a second parameter
        /// through ~30 files is the silent-default pattern). A table held by a caller keeps the breaches it was built with; the next
        /// <see cref="Of(ISimulationView, TerrainWorld)"/> hands a new instance over the same door array when the damage changed.
        /// </summary>
        public BuildingDamageTable? Damage { get; }

        /// <summary>Door <paramref name="index"/>'s state in this view.</summary>
        public TerrainDoorState this[int index]
            => Damage != null && Damage.DoorDestroyed(index) ? TerrainDoorState.Destroyed   // ⭐ CE-4391 S-2 — a collapsed building's doors are gone
               : (TerrainDoorState)_states[index];

        public int Count => _states.Length;

        /// <summary>The doors of <paramref name="world"/> as the terrain authored them (no door entity says otherwise).</summary>
        /// <summary>⭐ <c>CE-3609</c> (C5) — a MOVING building's own doors (a frame's template, index-aligned with its local world's doors): the states only.</summary>
        internal static DoorStates OfFrame(byte[] states, BuildingDamageTable? damage = null, WindowTable? windows = null) => new(states, damage, windows: windows);   // ⭐ CE-3609 slice 2 — and its breaches; ⭐ CE-3754 — and its windows
        /// <summary>⭐ <c>CE-3609</c> — the states, for a frame's table to be compared before it is rebuilt.</summary>
        internal ReadOnlySpan<byte> States => _states;

        public static DoorStates Authored(TerrainWorld world)
        {
            var a = new byte[world.Doors.Count];
            for (int i = 0; i < a.Length; i++) a[i] = (byte)world.Doors[i].Initial;
            return new DoorStates(a);
        }

        /// <summary>
        /// The doors of <paramref name="world"/> as <paramref name="view"/> sees them: each door entity's <see cref="DoorState"/>, else
        /// the authored state. Cheap — one pass over the door entities; build it once per batch / per system tick.
        /// <para>⭐ R-220 — allocates nothing while the doors are unchanged: it ALWAYS re-reads the door entities (into this thread's
        /// scratch) and hands back this thread's previous table when every state is the same. ⛔ Never keyed on a version — a door
        /// written within the tick would be served stale. A table is immutable once returned, so a caller may hold it for its batch.</para>
        /// </summary>
        public static DoorStates Of(ISimulationView view, TerrainWorld world)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427
            var r = OfCore(view, world);
            // ⭐ CE-4391 S-1 (B-3) — the breaches of this view ride along. The door table (above) is cached on its own; the damage table has its
            //   own stamp, so a breach written this frame forces a rebuild of IT and of nothing else, and an unchanged frame hands back the same instance.
            var damage = world.Panels.Count > 0 || world.Buildings.Count > 0 ? BuildingDamageTable.Of(view, world) : null;   // ⭐ CE-4599 — free walls too; ⭐ CE-5096 — and a structure with no panel (a bridge's deck)
            var craters = CraterTable.Of(view);   // ⭐ CE-4591 (D-1) — the craters, the same way: their own stamp, the same instance while unchanged
            var trees = FelledTrees.Of(view);   // ⭐ CE-4603 (B-6) — the felled trunks, the same way
            var solids = CollapsedSolids.Of(view);   // ⭐ CE-11116 — the collapsed solid buildings, the same way
            var knowledge = PlaceKnowledgeTable.Of(view);   // ⭐ CE-4624 (KR-8) — the sides' minefield knowledge, the same way
            var windows = WindowTable.Of(view);   // ⭐ CE-5033 (GW-2) — the damaged window panes, the same way
            var underFire = UnderFireTable.Of(view);   // ⭐ CE-2468 UF-4 (K11) — the places under fire, on their own cache
            var underFireSight = UnderFireSight.Of(view);   // ⭐ CE-2468 UF-4 (K5) — the serial pass's published grids + cost maps
            var decks = world.HasObstacleDecks ? DeckTable.Of(view) : null;   // ⭐ CE-4692 BL-3 — the standing laid-bridge decks (only a world that holds one asks)
            var poses = FramePoses.Of(view, world.FrameAssets);   // ⭐ CE-3606 (C2) — the moving buildings, as this view sees them this tick
            var frames = poses.Count > 0 ? poses : null;
            if (!ReferenceEquals(r.Frames, frames) || !ReferenceEquals(r.Damage, damage) || !ReferenceEquals(r.Craters, craters) || !ReferenceEquals(r.Trees, trees) || !ReferenceEquals(r.Knowledge, knowledge) || !ReferenceEquals(r.Windows, windows)
                || !ReferenceEquals(r.UnderFire, underFire) || !ReferenceEquals(r.UnderFireSight, underFireSight) || !ReferenceEquals(r.Decks, decks) || !ReferenceEquals(r.Solids, solids))
                r = t_last = new DoorStates(r._states, damage, craters, trees, knowledge, windows, underFire, underFireSight, decks, solids, frames);   // a new instance over the SAME door array
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Of, t0);
            return r;
        }
        private static readonly int S_Of = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("doors.DoorStates.Of");

        private static DoorStates OfCore(ISimulationView view, TerrainWorld world)
        {
            // ⭐ CE-2414 — the table this thread built THIS frame is handed back while nothing of the doors was written since the frame
            //   began and every door entity it read is still a door (FrameStamp: R-220's "a door written within the tick" forces a rebuild).
            //   📐 It walked every entity per sight / fire query: ~8 % of the SimHost thread on the CE-2408 stress world.
            // ⭐ CE-3427 — and while NOTHING structural happened since (no entity destroyed, no component added or removed —
            //   EntityRepository.StructuralChanges), the door entities it read are still doors without walking them: O(1). 📐 The walk
            //   was 239 µs per call on scale-1 (6 911 doors), ~59 % of the EQS sensors' time at 1 000 men; a background solve's snapshot
            //   has no structural change within its run, so every call after the first is the O(1) answer. After a structural change the
            //   walk decides, as before, and a passing walk refreshes the mark. ⚠ A snapshot's SyncFrom does NOT count structural changes —
            //   safe because it takes the live GlobalVersion, so a re-synced snapshot always fails the frame stamp above first (a module
            //   syncs at most once per live frame).
            if (view is EntityRepository live && t_last is { } held && ReferenceEquals(world, t_world)
                && t_stamp.Holds(live, typeof(DoorState)))
            {
                if (live.StructuralChanges == t_structural) return held;
                if (StillDoors(live)) { t_structural = live.StructuralChanges; return held; }
            }
            // ⭐ CE-3427 — a NEW frame: the table still holds when no door state was written since it was built, no door entity was added
            //   (the add counter), and every door entity it read is still one (the walk — it always runs here, so a destroy a snapshot's
            //   sync did not count is still seen). 📐 The rebuild (a query + a key lookup per door entity) was ≈ 2 ms a frame on the CGF
            //   main thread on scale-1; the walk is a fraction of it.
            else if (view is EntityRepository next && t_last is { } kept && ReferenceEquals(world, t_world)
                     && t_stamp.HoldsSinceTaken(next, typeof(DoorState))
                     && next.ComponentsAddedOf(ComponentType<DoorState>.ID) == t_doorsAdded && StillDoors(next))
            {
                t_stamp.Take(next);
                t_structural = next.StructuralChanges;
                return kept;
            }
            t_builds++;
            int n = world.Doors.Count;
            var a = t_scratch is { } sc && sc.Length == n ? sc : (t_scratch = new byte[n]);
            for (int i = 0; i < n; i++) a[i] = (byte)world.Doors[i].Initial;
            if (n > 0)
            {
                var query = DoorQuery(view);
                t_doorCount = 0;
                if (query != null)
                    foreach (var e in query)
                    {
                        int i = world.DoorIndexOf(view.GetManagedComponentRO<TerrainObjectKey>(e).Key);
                        if (i >= 0) a[i] = (byte)view.GetComponentRO<DoorState>(e).State;
                        var doors = t_doors ??= new Entity[16];
                        if (t_doorCount == doors.Length) Array.Resize(ref t_doors, doors.Length * 2);
                        t_doors![t_doorCount++] = e;
                    }
            }
            if (view is EntityRepository built)
            {
                t_stamp.Take(built); t_world = world; t_structural = built.StructuralChanges;
                t_doorsAdded = built.IsComponentTypeRegistered<DoorState>() ? built.ComponentsAddedOf(ComponentType<DoorState>.ID) : -1;
            }
            else t_stamp.Clear();

            if (t_last is { } last && last._states.AsSpan().SequenceEqual(a)) return last;
            return t_last = new DoorStates(a.ToArray());   // the doors changed (or a new world/thread) — the one allocation
        }

        private static bool StillDoors(EntityRepository repo)
        {
            t_walks++;
            for (int k = 0; k < t_doorCount; k++)
                if (!repo.IsAlive(t_doors![k]) || !repo.HasComponent<DoorState>(t_doors[k])) return false;
            return true;
        }

        [ThreadStatic] private static Fdp.Toolkit.Replication.Utilities.FrameStamp t_stamp;
        [ThreadStatic] private static TerrainWorld? t_world;
        [ThreadStatic] private static Entity[]? t_doors;
        [ThreadStatic] private static int t_doorCount;
        [ThreadStatic] private static long t_structural;   // ⭐ CE-3427 — EntityRepository.StructuralChanges when the door entities were last known
        [ThreadStatic] private static int t_walks;
        [ThreadStatic] private static long t_doorsAdded;
        [ThreadStatic] private static int t_builds;

        /// <summary>⭐ CE-3427 — how many times THIS thread rebuilt the door table from the door entities (rails).</summary>
        internal static int DoorTableBuildsOnThisThread => t_builds;

        /// <summary>⭐ CE-3427 — how many times THIS thread walked the door entities to re-check them (rails).</summary>
        internal static int DoorWalksOnThisThread => t_walks;

        // ⭐ R-220 — per THREAD (a background module reads its own snapshot on its own thread): the scratch the doors are read into,
        //   the last table handed out, and the door query of the last repository (an EntityQuery is immutable and reusable).
        [ThreadStatic] private static byte[]? t_scratch;
        [ThreadStatic] private static DoorStates? t_last;
        [ThreadStatic] private static EntityRepository? t_queryRepo;
        [ThreadStatic] private static EntityQuery? t_query;

        private static EntityQuery? DoorQuery(ISimulationView view)
        {
            if (view is not EntityRepository repo)
                return view.Query().With<DoorState>().WithManaged<TerrainObjectKey>().WithLifecycle(EntityLifecycle.All).Build();
            if (ReferenceEquals(repo, t_queryRepo)) return t_query;
            if (!repo.IsComponentTypeRegistered<DoorState>()) return null;   // not cached: the type may be registered later
            t_query = repo.Query().With<DoorState>().WithManaged<TerrainObjectKey>().WithLifecycle(EntityLifecycle.All).Build();
            t_queryRepo = repo;
            return t_query;
        }

        /// <summary>The resident terrain's doors (and, ⭐ CE-4391, breaches) as <paramref name="view"/> sees them, or null when no terrain is resident / it has neither doors nor buildings.</summary>
        public static DoorStates? Of(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>() && repo.GetSingletonManaged<TerrainWorld>() is { HasLiveState: true } w
                ? Of(view, w) : null;
    }
}
