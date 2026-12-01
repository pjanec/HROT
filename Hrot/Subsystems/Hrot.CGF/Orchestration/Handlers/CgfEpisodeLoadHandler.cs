using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.NetworkSpawning;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.Replication.Extensions;
using Hrot.AI.Behaviors.Brains.Objectives.Verbs;
using Hrot.Core.Network;

namespace Hrot.CGF.Orchestration.Handlers
{
    /// <summary>
    /// CGF-authoritative episode load handler (TASK-C007 / BATCH-04).
    ///
    /// <para>
    /// On <c>StartEpisode</c>, extracts episode entities via <see cref="StagingEntityExtractor"/>
    /// and publishes them on the world's FDP bus at Commit time (<c>CE-3228</c>, Entity Creation §3.4d).
    /// On <c>StopEpisode</c>, collects the network IDs of live/constructing entities tagged with
    /// the episode and publishes a <see cref="DestroyEntityCommand"/> per entity at Commit time.
    /// Uses the event bus so proper ELM lifecycle teardown is triggered rather than
    /// calling <c>DestroyEntity</c> directly.
    /// </para>
    /// <para>
    /// ⭐ CE-4764 / CE-4765 (DESIGN_Training_Data_And_Rules §40) — built by the ONE factory <see cref="EpisodeHandlers.For"/> on BOTH hosts (the CGF node and the editor). Serves a SCENARIO
    /// episode (as above) and a COURSE episode (<see cref="EpisodeSpec.Course"/> at the place whose <c>RefKey</c> is <see cref="EpisodeSpec.At"/>: ONE macro-instance creation request, built by
    /// <see cref="MacroInstanceRequest"/> — the brain's own builder — and tagged <c>EpisodeTag(EpisodeId)</c>).
    /// </para>
    /// </summary>
    public sealed class CgfEpisodeLoadHandler : IClusterStateHandler
    {
        private readonly ScenarioSerializer _serializer;
        private readonly IScenarioLoader _scenarioLoader;
        private readonly StagingEntityExtractor _extractor;
        private readonly INetworkIdAllocator _idAllocator;
        private readonly EntityRepository _world;
        private readonly ScenarioBehaviorRemapper? _remapper;

        private IReadOnlyList<EntityCreationRequest>? _pendingRequests;
        private List<int>? _pendingDestroyNetworkIds;
        private EpisodeSpec _pendingStop;
        private Entity _pendingInstance;   // ⭐ CE-4766 — the course instance of a stop (null = a scenario episode: destroy by tag)
        private Guid? _pendingTransactionId;
        private bool _pendingIsParticipating;

        public CgfEpisodeLoadHandler(
            ScenarioSerializer serializer,
            IScenarioLoader scenarioLoader,
            StagingEntityExtractor extractor,
            INetworkIdAllocator idAllocator,
            EntityRepository world,
            ScenarioBehaviorRemapper? remapper = null)
        {
            _serializer    = serializer    ?? throw new ArgumentNullException(nameof(serializer));
            _scenarioLoader = scenarioLoader ?? throw new ArgumentNullException(nameof(scenarioLoader));
            _extractor     = extractor     ?? throw new ArgumentNullException(nameof(extractor));
            _idAllocator   = idAllocator   ?? throw new ArgumentNullException(nameof(idAllocator));
            _world         = world         ?? throw new ArgumentNullException(nameof(world));
            _remapper      = remapper;
        }

        /// <inheritdoc />
        public bool CanHandle(NodeOpType operation) =>
            operation == NodeOpType.StartEpisode ||
            operation == NodeOpType.StopEpisode;

        /// <inheritdoc />
        public Task<object?> PrepareAsync(ExecuteNodeOpIntent intent, CancellationToken ct)
        {
            _pendingRequests          = null;
            _pendingDestroyNetworkIds = null;
            _pendingTransactionId     = null;
            _pendingIsParticipating   = false;

            if (intent.Operation == NodeOpType.StartEpisode)
                return PrepareStartEpisode(intent);

            if (intent.Operation == NodeOpType.StopEpisode)
                return PrepareStopEpisode(intent);

            return Task.FromResult<object?>(null);
        }

        /// <inheritdoc />
        public void Commit(ExecuteNodeOpIntent intent, EntityRepository? repo)
        {
            if (_pendingTransactionId != intent.TransactionId) return;

            if (intent.Operation == NodeOpType.StartEpisode)
                CommitStartEpisode();
            else if (intent.Operation == NodeOpType.StopEpisode)
                CommitStopEpisode();
        }

        /// <inheritdoc />
        public void Abort(ExecuteNodeOpIntent intent, EntityRepository? repo)
        {
            _pendingRequests          = null;
            _pendingDestroyNetworkIds = null;
            _pendingInstance          = Entity.Null;
            _pendingTransactionId     = null;
            _pendingIsParticipating   = false;
        }

        // ── StartEpisode ──────────────────────────────────────────────────────────

        private Task<object?> PrepareStartEpisode(ExecuteNodeOpIntent intent)
        {
            var spec      = intent.DomainPayload is EpisodeSpec p ? p : default;
            var episodeId = spec.EpisodeId;

            _pendingTransactionId = intent.TransactionId;
            if (episodeId == Guid.Empty || spec.Validate() is not null)
            {
                _pendingIsParticipating = false;
                return Task.FromResult<object?>(null);
            }

            if (spec.IsCourse) return PrepareCourseEpisode(spec);

            var scenarioId = spec.ScenarioId!;
            var json = _scenarioLoader.TryLoadScenarioJson(scenarioId);
            if (json == null)
            {
                _pendingIsParticipating = false;
                return Task.FromResult<object?>(null);
            }

            _pendingRequests        = _extractor.Extract(_serializer, json, _idAllocator, episodeId: episodeId, behaviorRemapper: _remapper);
            _pendingIsParticipating = true;
            return Task.FromResult<object?>(null);
        }

        /// <summary>⭐ EP-12 — the course path: resolve <c>At</c> as the entity whose <c>RefKey</c> equals it (the lookup the station flow uses for <c>@Start</c>), take its position and heading, and
        /// build ONE request. No such place on this node ⇒ NOT participating, the reason in the log (a node that does not hold the place is not an error: another node does).</summary>
        private Task<object?> PrepareCourseEpisode(EpisodeSpec spec)
        {
            string at = spec.At!.TrimStart('@');
            if (!TryFindPlace(_world, at, out var position, out var headingDeg, out int siteNetworkId))
            {
                Fdp.Core.Logging.FdpLog<CgfEpisodeLoadHandler>.Warn(
                    $"[Episode] course '{spec.Course}' of episode {spec.EpisodeId}: no place '{at}' on this node — not participating.");
                _pendingIsParticipating = false;
                return Task.FromResult<object?>(null);
            }

            var guid = EntityGuidDerivation.Derive((Guid)spec.EpisodeId, "episode-course:" + spec.Course);
            _pendingRequests = new[]
            {
                MacroInstanceRequest.Build(spec.Course!, position, new Bearing(headingDeg), spec.ArgsJson ?? "{}", guid, new EpisodeTag { EpisodeId = spec.EpisodeId, SiteNetworkId = siteNetworkId, StartedAt = Hrot.AI.Behaviors.Brains.Objectives.ObjectiveHost.Now(_world) }),   // ⭐ CE-4776 (§43 OS-1) — the site travels on the tag
            };
            _pendingIsParticipating = true;
            return Task.FromResult<object?>(null);
        }

        private static bool TryFindPlace(EntityRepository world, string key, out WorldPoint position, out float headingDeg, out int siteNetworkId)
        {
            position = default; headingDeg = 0f; siteNetworkId = 0;
            if (!world.IsComponentTypeRegistered<RefKey>() || !world.IsComponentTypeRegistered<SimTransform>()) return false;
            foreach (var e in world.Query().With<RefKey>().With<SimTransform>().Build())
            {
                if (world.GetComponentRO<RefKey>(e).Value.ToString() != key) continue;
                ref readonly var t = ref world.GetComponentRO<SimTransform>(e);
                position = t.Position;
                headingDeg = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(t.Rotation);
                siteNetworkId = world.IsComponentTypeRegistered<NetworkIdentity>() && world.HasComponent<NetworkIdentity>(e) ? world.GetComponentRO<NetworkIdentity>(e).Value : 0;   // ⭐ CE-4776 — the place IS the site
                return true;
            }
            return false;
        }

        private void CommitStartEpisode()
        {
            if (_pendingRequests == null)
            {
                _pendingTransactionId   = null;
                _pendingIsParticipating = false;
                return;
            }

            try
            {
                foreach (var request in _pendingRequests)
                    _world.Bus.PublishManaged(request);
            }
            finally
            {
                _pendingRequests      = null;
                _pendingTransactionId = null;
            }
        }

        // ── StopEpisode ───────────────────────────────────────────────────────────

        private Task<object?> PrepareStopEpisode(ExecuteNodeOpIntent intent)
        {
            var payload   = intent.DomainPayload is EpisodeSpec p ? p : default;
            var episodeId = payload.EpisodeId;

            if (episodeId == Guid.Empty)
            {
                _pendingTransactionId   = intent.TransactionId;
                _pendingIsParticipating = false;
                return Task.FromResult<object?>(null);
            }

            _pendingStop              = payload;
            _pendingInstance          = FindCourseInstance(_world, episodeId);
            _pendingDestroyNetworkIds = _pendingInstance.IsNull ? CollectEpisodeNetworkIds(_world, episodeId) : null;   // a scenario episode: today's direct destroy-by-tag
            _pendingTransactionId     = intent.TransactionId;
            _pendingIsParticipating   = true;
            return Task.FromResult<object?>(null);
        }

        private void CommitStopEpisode()
        {
            if (!_pendingIsParticipating)
            {
                _pendingTransactionId     = null;
                _pendingDestroyNetworkIds = null;
                _pendingInstance          = Entity.Null;
                return;
            }

            try
            {
                if (!_pendingInstance.IsNull) { CloseThenRemove(); return; }   // ⭐ CE-4766 — a COURSE episode: the two-step stop
                var networkIds = _pendingDestroyNetworkIds ?? new List<int>();
                foreach (var networkId in networkIds)
                {
                    _world.Bus.PublishManaged(new DestroyEntityCommand
                    {
                        NetworkId = networkId,
                        Reason    = "CgfEpisodeStop",
                    });
                }
            }
            finally
            {
                _pendingDestroyNetworkIds = null;
                _pendingInstance          = Entity.Null;
                _pendingTransactionId     = null;
                _pendingIsParticipating   = false;
            }
        }

        /// <summary>
        /// ⭐ CE-4766 (§42 EP-21 / EP-23) — step ONE: the course instance is CLOSED here (unless already Closing / Ended, and only on the node that OWNS it: the instance's objectives live there and are judged
        /// there); step TWO — the removal — is handed to <see cref="EpisodeRemovalSystem"/>, which waits for Ended (or the deadline) so the verdict stands first. <c>Keep</c> = close only.
        /// </summary>
        private void CloseThenRemove()
        {
            var instance = _pendingInstance; var spec = _pendingStop;
            double now = Hrot.AI.Behaviors.Brains.Objectives.ObjectiveHost.Now(_world);
            if (_world.IsComponentTypeRegistered<EvaluationClose>() && _world.HasAuthority(instance))
            {
                bool done = _world.HasComponent<EvaluationClose>(instance) && _world.GetComponentRO<EvaluationClose>(instance).Phase != ExercisePhase.Running;
                if (!done) InstanceClose.Close(_world, instance, (SimInstant)now, "stopped");
                // ⭐ CE-4776 (§43 OS-3) — the course's MEMBER instances are not nested in it (they are inserted by the evaluation, with the tag only): a stop closes each beside it
                var members = MemberInstances(_world, (Guid)spec.EpisodeId);
                Fdp.Core.Logging.FdpLog<CgfEpisodeLoadHandler>.Info($"[Episode] {spec.EpisodeId}: stop closes the course (already closed: {done}) and {members.Count} member instance(s).");
                foreach (var member in members)
                    if (!(_world.HasComponent<EvaluationClose>(member) && _world.GetComponentRO<EvaluationClose>(member).Phase != ExercisePhase.Running)) InstanceClose.Close(_world, member, (SimInstant)now, "stopped");
            }
            // ⭐ CE-4746 B-3 (§46 L-5) — the pending removal is a COMPONENT of the course instance (added with its final value), so a restore carries the stop's intent; a kept stop adds none
            if (!spec.Keep && !instance.IsNull && _world.IsAlive(instance) && !_world.HasComponent<EpisodeRemoval>(instance))
                _world.AddComponent(instance, new EpisodeRemoval { Deadline = (SimInstant)(now + EpisodeRemovalSystem.MaxCloseSeconds), Sent = 0 });
        }

        /// <summary>The course instance of an episode: the tagged <c>MacroInstance</c> entity that is not nested in another (no <c>MacroOrigin</c>); <see cref="Entity.Null"/> for a scenario episode.</summary>
        public static Entity FindCourseInstance(EntityRepository world, Guid episodeId)
        {
            if (!world.IsComponentTypeRegistered<EpisodeTag>()) return Entity.Null;
            bool origins = world.IsComponentTypeRegistered<MacroOrigin>();
            foreach (var e in world.Query().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build())
            {
                if (world.GetComponentRO<EpisodeTag>(e).EpisodeId != episodeId || !world.HasManagedComponent<MacroInstance>(e)) continue;
                if (origins && world.HasComponent<MacroOrigin>(e)) continue;
                if (IsMemberInstance(world, e)) continue;   // ⭐ CE-4776 — a MEMBER's evaluation instance carries the course's tag too (CE-4740) but is not the course
                return e;
            }
            return Entity.Null;
        }

        /// <summary>⭐ CE-4776 (§43 OS-3) — a per-trainee evaluation instance <c>MemberEvaluation</c> inserted: its args carry the reserved <c>subject</c> AND <c>parent</c> keys.</summary>
        public static bool IsMemberInstance(EntityRepository world, Entity e) =>
            world.HasManagedComponent<MacroInstance>(e) && Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.IsMemberArgs(((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<MacroInstance>(e).ArgsJson);

        /// <summary>⭐ CE-4776 — the episode's member instances (tagged, per-trainee), in a new list: what a course stop closes beside the course.</summary>
        public static List<Entity> MemberInstances(EntityRepository world, Guid episodeId)
        {
            var list = new List<Entity>();
            if (!world.IsComponentTypeRegistered<EpisodeTag>()) return list;
            foreach (var e in world.Query().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build())
                if (world.GetComponentRO<EpisodeTag>(e).EpisodeId == episodeId && IsMemberInstance(world, e)) list.Add(e);
            return list;
        }

        /// <summary>
        /// Collects network IDs of all entities tagged with <paramref name="episodeId"/>.
        /// Uses <c>WithLifecycle(EntityLifecycle.All)</c> to also catch entities in the
        /// <c>Constructing</c> state.
        /// </summary>
        public static List<int> CollectEpisodeNetworkIds(EntityRepository repo, Guid episodeId)
        {
            var result = new List<int>();
            if (!repo.IsComponentTypeRegistered<EpisodeTag>()) return result;

            var query = repo.Query().With<EpisodeTag>().With<NetworkIdentity>().WithLifecycle(EntityLifecycle.All).Build();
            foreach (var entity in query)
            {
                ref readonly var tag = ref repo.GetComponentRO<EpisodeTag>(entity);
                if (tag.EpisodeId != episodeId) continue;

                ref readonly var netId = ref repo.GetComponentRO<NetworkIdentity>(entity);
                result.Add(netId.Value);
            }
            return result;
        }
    }
}
