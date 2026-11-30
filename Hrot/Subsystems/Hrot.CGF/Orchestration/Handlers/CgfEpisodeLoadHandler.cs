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
            if (!TryFindPlace(_world, at, out var position, out var headingDeg))
            {
                Fdp.Core.Logging.FdpLog<CgfEpisodeLoadHandler>.Warn(
                    $"[Episode] course '{spec.Course}' of episode {spec.EpisodeId}: no place '{at}' on this node — not participating.");
                _pendingIsParticipating = false;
                return Task.FromResult<object?>(null);
            }

            var guid = EntityGuidDerivation.Derive((Guid)spec.EpisodeId, "episode-course:" + spec.Course);
            _pendingRequests = new[]
            {
                MacroInstanceRequest.Build(spec.Course!, position, new Bearing(headingDeg), spec.ArgsJson ?? "{}", guid, new EpisodeTag { EpisodeId = spec.EpisodeId }),
            };
            _pendingIsParticipating = true;
            return Task.FromResult<object?>(null);
        }

        private static bool TryFindPlace(EntityRepository world, string key, out WorldPoint position, out float headingDeg)
        {
            position = default; headingDeg = 0f;
            if (!world.IsComponentTypeRegistered<RefKey>() || !world.IsComponentTypeRegistered<SimTransform>()) return false;
            foreach (var e in world.Query().With<RefKey>().With<SimTransform>().Build())
            {
                if (world.GetComponentRO<RefKey>(e).Value.ToString() != key) continue;
                ref readonly var t = ref world.GetComponentRO<SimTransform>(e);
                position = t.Position;
                headingDeg = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(t.Rotation);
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

            _pendingDestroyNetworkIds = CollectEpisodeNetworkIds(_world, episodeId);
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
                return;
            }

            try
            {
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
                _pendingTransactionId     = null;
                _pendingIsParticipating   = false;
            }
        }

        /// <summary>
        /// Collects network IDs of all entities tagged with <paramref name="episodeId"/>.
        /// Uses <c>WithLifecycle(EntityLifecycle.All)</c> to also catch entities in the
        /// <c>Constructing</c> state.
        /// </summary>
        private static List<int> CollectEpisodeNetworkIds(EntityRepository repo, Guid episodeId)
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
