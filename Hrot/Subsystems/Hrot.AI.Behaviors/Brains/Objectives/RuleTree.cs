using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐ CE-2384 (T3; docs/DESIGN_Evaluation_Cost_And_Cadence.md §3.5) — the rules' tree as an INDEX, built once per frame on first use: every rule
    /// entity (<c>ObjectiveLinks</c> + <c>ObjectiveStatus</c>), its children by resolved <c>Parent</c>, and the rules about each resolved <c>Subject</c>.
    /// 📐 Before, every aggregator (<c>ObjectiveChildren.Of</c> / <c>.PointsOf</c>, <c>BestBehavior.Find</c> / <c>.Sibling</c>, a bounty lookup) walked EVERY
    /// rule and resolved its parent, per call, per frame — O(rules²) on a round whose rule count grows with every respawn (CE-2381).
    /// <para>⭐ Order: every list is in ascending ENTITY INDEX — the order the query walk gave — so <c>Tally.FirstFailed</c> and "the first of a tie"
    /// do not move. ⭐ Freshness: rebuilt when the world's <c>GlobalVersion</c> moves (a frame) or <see cref="Invalidate"/> was called (a rule's
    /// links appeared or its parent changed — <c>ObjectiveHost.Enter</c>), so a link made mid-frame is seen by the next reader in the same frame.</para>
    /// </summary>
    public sealed class RuleTree
    {
        private static readonly ConditionalWeakTable<EntityRepository, RuleTree> s_trees = new();

        private readonly List<Entity> _all = new();
        private readonly Dictionary<Entity, List<Entity>> _children = new();
        private readonly Dictionary<Entity, List<Entity>> _bySubject = new();
        private readonly Stack<List<Entity>> _pool = new();
        private EntityQuery? _query;
        private EntityRepository? _queryWorld;
        private uint _version;
        private bool _dirty = true;

        /// <summary>The number of rebuilds — a rail reads it to prove the index is built once per frame, not per call.</summary>
        public int Builds { get; private set; }

        /// <summary>How many times <paramref name="world"/>'s index was built (0 before the first) — without refreshing it.</summary>
        public static int BuildsOf(EntityRepository world) => s_trees.TryGetValue(world, out var tree) ? tree.Builds : 0;

        /// <summary>The world's index, fresh for this frame.</summary>
        public static RuleTree Of(EntityRepository world)
        {
            var tree = s_trees.GetValue(world, static _ => new RuleTree());
            tree.Refresh(world);
            return tree;
        }

        /// <summary>A rule's links appeared, or its parent / subject changed: the next reader rebuilds.</summary>
        public static void Invalidate(EntityRepository world)
        {
            if (s_trees.TryGetValue(world, out var tree)) tree._dirty = true;
        }

        /// <summary>Every rule entity, ascending entity index.</summary>
        public IReadOnlyList<Entity> All => _all;

        /// <summary>The rules whose resolved <c>Parent</c> is <paramref name="parent"/>, ascending entity index (empty for none or a null parent).</summary>
        public IReadOnlyList<Entity> ChildrenOf(Entity parent)
            => !parent.IsNull && _children.TryGetValue(parent, out var list) ? list : System.Array.Empty<Entity>();

        /// <summary>The rules whose resolved <c>Subject</c> is <paramref name="subject"/>, ascending entity index.</summary>
        public IReadOnlyList<Entity> About(Entity subject)
            => !subject.IsNull && _bySubject.TryGetValue(subject, out var list) ? list : System.Array.Empty<Entity>();

        /// <summary>⭐ N-11 — refreshes <paramref name="world"/>'s index serially before the brains' per-entity phase (BrainPhase).</summary>
        public static void PrepareFrame(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<ObjectiveLinks>()) return;   // a world with no rules has no tree to keep fresh
            if (s_trees.GetValue(world, static _ => new RuleTree()).LinkNewRules(world))
            {
                Invalidate(world);
                // the last-tick view was taken BEFORE these rules' statuses existed: a composite's phase read of a child's ObjectiveStatus would find no row there
                //   (ParallelReadCheck throws) — so take it again, once, on a frame a rule appeared (copies by changed chunk: the new rows only)
                if (ParallelReadCheck.HasDeclarations) world.CaptureLastTick();
            }
            Of(world);
        }

        // ⭐ CE-4796 (docs/DESIGN_Scenario_Rules.md §11a) — the rules that appeared since the last pre-pass, linked to their AUTHORED parent / subject NOW, so a composite
        //   counts every child it was authored with from the frame they exist (before: each rule linked itself on its OWN first tick — a frame, or seconds, apart).
        private readonly List<Entity> _fresh = new();
        private readonly HashSet<Entity> _unreadable = new();   // a rule whose params could not be read: left to its own first tick, and not parsed again every frame
        private EntityQuery? _freshQuery, _pendingQuery;
        private EntityRepository? _freshWorld;

        /// <summary>A rule's params, read only as far as the <c>common</c> block (the kinds' own DTOs all begin with it).</summary>
        private struct CommonOnly { [JsonPropertyName("common")] public ObjectiveCommon Common { get; set; } }

        private bool LinkNewRules(EntityRepository world)
        {
            if (ParallelReadCheck.Defers(world)) return false;   // never a structural change inside a per-entity phase
            if (!world.IsComponentTypeRegistered<ObjectiveStatus>() || !world.IsComponentTypeRegistered<TkbIdentity>()) return false;
            bool hasRecord = world.TryGetTable(typeof(BehaviorStartRecord), out _), hasIntent = world.TryGetTable(typeof(UnitIntent), out _);
            if (!hasRecord && !hasIntent) return false;
            if (!ReferenceEquals(_freshWorld, world) || (hasRecord && _freshQuery is null) || (hasIntent && _pendingQuery is null))
            {
                _freshQuery = hasRecord ? world.Query().With<TkbIdentity>().Without<ObjectiveLinks>().WithManaged<BehaviorStartRecord>().Build() : null;
                _pendingQuery = hasIntent ? world.Query().With<TkbIdentity>().Without<ObjectiveLinks>().WithManaged<UnitIntent>().Build() : null;
                _freshWorld = world;
            }
            _fresh.Clear();
            // two sources of the SAME authored params: the start record (the ingress ran) and the pending authored slot (it has not yet — a rule created this very frame)
            if (_freshQuery is not null)
                foreach (var e in _freshQuery) if (IsNewRule(world, e)) _fresh.Add(e);
            if (_pendingQuery is not null)
                foreach (var e in _pendingQuery) if (IsNewRule(world, e) && !_fresh.Contains(e)) _fresh.Add(e);
            bool linked = false;
            for (int i = 0; i < _fresh.Count; i++)
            {
                var e = _fresh[i];
                var (kind, json) = Authored(world, e);
                if (!TryReadCommon(json, out var block)) { _unreadable.Add(e); continue; }
                // add-with-final-value (never add, then write); the rule's own first tick finds both and adds the rest
                world.AddComponent(e, new ObjectiveLinks { Parent = block.Parent, Subject = block.Subject });
                // ⭐ the KIND too: a status not yet begun must still classify (IsStandard / IsRootOf read `Kind`) — a nested MemberEvaluation's men are linked before it has begun
                if (!world.HasComponent<ObjectiveStatus>(e))
                    world.AddComponent(e, new ObjectiveStatus { State = ObjectiveState.Pending, Kind = new FixedString32(kind.Length > 31 ? kind[..31] : kind) });
                linked = true;
            }
            if (_unreadable.Count > 0) PruneUnreadable(world);   // (a separate method: a lambda over `world` here would allocate its closure on EVERY call)
            return linked;
        }

        private void PruneUnreadable(EntityRepository world)
        {
            _fresh.Clear();
            foreach (var e in _unreadable) if (!world.IsAlive(e)) _fresh.Add(e);
            for (int i = 0; i < _fresh.Count; i++) _unreadable.Remove(_fresh[i]);
        }

        private bool IsNewRule(EntityRepository world, Entity e)
            => (long)world.GetComponentRO<TkbIdentity>(e).TkbType == Hrot.Map.Common.TkbEntityTypes.Objective && !_unreadable.Contains(e);

        private static (string kind, string? json) Authored(EntityRepository world, Entity e)
        {
            var view = (Fdp.ModuleHost.Abstractions.ISimulationView)world;
            if (world.TryGetTable(typeof(BehaviorStartRecord), out _) && world.HasManagedComponent<BehaviorStartRecord>(e))
            {
                var r = view.GetManagedComponentRO<BehaviorStartRecord>(e);
                return (r?.BehaviorName ?? "", r?.JsonParams);
            }
            var slot = world.TryGetTable(typeof(UnitIntent), out _) && world.HasManagedComponent<UnitIntent>(e) ? view.GetManagedComponentRO<UnitIntent>(e)?.Behavior : null;
            return (slot?.Name ?? "", slot?.Params);
        }

        private static bool TryReadCommon(string? json, out ObjectiveCommonBlock block)
        {
            block = default;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { var dto = JsonSerializer.Deserialize<CommonOnly>(json!, BehaviorParams.JsonOptions); block = ObjectiveCommonBlock.From(dto.Common); return true; }
            catch (JsonException) { return false; }
        }

        private void Refresh(EntityRepository world)
        {
            // ⭐ N-11 (CE-4473) — inside a per-entity phase the index is FROZEN as BrainPhase prepared it: many threads read it, none rebuilds it
            //   (a link made in the phase is a deferred structural change anyway — it lands after the phase, seen next tick)
            if (ParallelReadCheck.Defers(world)) return;
            if (!_dirty && _version == world.GlobalVersion) return;
            _dirty = false;
            _version = world.GlobalVersion;
            Builds++;

            Recycle(_children);
            Recycle(_bySubject);
            _all.Clear();
            if (!world.IsComponentTypeRegistered<ObjectiveLinks>() || !world.IsComponentTypeRegistered<ObjectiveStatus>()) return;
            if (_query is null || !ReferenceEquals(_queryWorld, world))
            {
                _query = world.Query().With<ObjectiveLinks>().With<ObjectiveStatus>().Build();
                _queryWorld = world;
            }
            foreach (var e in _query)
            {
                _all.Add(e);
                ref readonly var l = ref world.GetComponentRO<ObjectiveLinks>(e);
                Add(_children, l.Parent.Resolve(world), e);
                Add(_bySubject, l.Subject.Resolve(world), e);
            }
        }

        private void Add(Dictionary<Entity, List<Entity>> map, Entity key, Entity e)
        {
            if (key.IsNull) return;
            if (!map.TryGetValue(key, out var list)) map[key] = list = _pool.Count > 0 ? _pool.Pop() : new List<Entity>();
            list.Add(e);
        }

        private void Recycle(Dictionary<Entity, List<Entity>> map)
        {
            foreach (var list in map.Values) { list.Clear(); _pool.Push(list); }
            map.Clear();
        }
    }
}
