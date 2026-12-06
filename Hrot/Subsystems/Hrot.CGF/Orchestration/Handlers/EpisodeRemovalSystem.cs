using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.ScenarioRules;

namespace Hrot.CGF.Orchestration.Handlers
{
    /// <summary>
    /// ⭐ CE-4766 (DESIGN_Training_Data_And_Rules §42 EP-22) — the wait between the two steps of an episode stop: a course episode was CLOSED (its instance is judging), and its tagged entities are REMOVED only once the
    /// instance is <c>Ended</c> (the verdict stands in the objectives' statuses first), or — so an objective that never closes cannot leak a course — when <see cref="MaxCloseSeconds"/> of sim time have passed (logged).
    /// ⭐ CE-4746 B-3 (§46, L-5) — STATELESS: the pending removal is the course instance's <see cref="EpisodeRemoval"/> component (the stop adds it unless <c>keep</c>), so a restore carries it; this class holds only a cached query.
    /// It runs in the brains' serial pre-pass (<c>BrainPhase.Contribute</c>, registered by <see cref="EpisodeHandlers.For"/>), AFTER <c>ClosePhaseIndex.PrepareFrame</c> has settled the close, on every
    /// host that runs brains (the CGF node and the editor). An idle tick (nothing pending) allocates nothing. The removal is the handler's own destroy-by-tag (<c>CollectEpisodeNetworkIds</c> + <c>DestroyEntityCommand</c>).
    /// </summary>
    public sealed class EpisodeRemovalSystem
    {
        /// <summary>EP-22 — how long (sim s) a close may take before the course is removed anyway.</summary>
        public const double MaxCloseSeconds = 10.0;

        private static readonly ConditionalWeakTable<EntityRepository, EpisodeRemovalSystem> s_of = new();
        private readonly EntityRepository _world;
        private EntityQuery? _query;   // a cache of the world's index, not state: a fresh system over a restored world finds the same removals

        private EpisodeRemovalSystem(EntityRepository world) => _world = world;

        /// <summary>The world's system (stateless: a fresh one over the same world behaves identically).</summary>
        public static EpisodeRemovalSystem Of(EntityRepository world) => s_of.GetValue(world, static w => new EpisodeRemovalSystem(w));

        /// <summary>How many removals wait in the world — an <see cref="EpisodeRemoval"/> not yet sent (a rail reads it).</summary>
        public int Count
        {
            get
            {
                if (!_world.IsComponentTypeRegistered<EpisodeRemoval>()) return 0;
                int n = 0;
                foreach (var e in Query()) if (_world.GetComponentRO<EpisodeRemoval>(e).Sent == 0) n++;
                return n;
            }
        }

        private EntityQuery Query() => _query ??= _world.Query().With<EpisodeRemoval>().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build();

        /// <summary>Registers the serial pre-pass (idempotent, process-wide: the removals live in each world).</summary>
        public static void Register() => BrainPhase.Contribute("Hrot.CGF.EpisodeRemoval", null, PrepareFrame);

        /// <summary>The serial pre-pass: removes what is due. 0 B when nothing is pending.</summary>
        public static void PrepareFrame(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<EpisodeRemoval>() || !world.IsComponentTypeRegistered<EpisodeTag>()) return;
            Of(world).Tick();
        }

        private static bool MembersEnded(EntityRepository world, EpisodeId episode)
        {
            if (!world.IsComponentTypeRegistered<EvaluationClose>()) return true;
            foreach (var m in Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.EpisodeMembers(world, episode))
                if (!(world.HasComponent<EvaluationClose>(m) && world.GetComponentRO<EvaluationClose>(m).Phase == ExercisePhase.Ended)) return false;
            return true;
        }

        /// <summary>Removes every due entry (an Ended instance, or a passed deadline) and marks it Sent.</summary>
        private void Tick()
        {
            double now = double.NaN;
            foreach (var instance in Query())
            {
                ref readonly var rem = ref _world.GetComponentRO<EpisodeRemoval>(instance);
                if (rem.Sent != 0) continue;
                if (double.IsNaN(now)) now = Hrot.AI.Behaviors.Brains.Objectives.ObjectiveHost.Now(_world);
                var episode = _world.GetComponentRO<EpisodeTag>(instance).EpisodeId;
                bool ended = _world.IsComponentTypeRegistered<EvaluationClose>() && _world.HasComponent<EvaluationClose>(instance)
                             && _world.GetComponentRO<EvaluationClose>(instance).Phase == ExercisePhase.Ended;
                if (ended) ended = MembersEnded(_world, episode);   // ⭐ CE-4776 — the verdict of every trainee's member instance stands before the course goes
                bool late = now >= (double)rem.Deadline;
                if (!ended && !late) continue;
                if (ended) Fdp.Core.Logging.FdpLog<EpisodeRemovalSystem>.Info($"[Episode] {episode}: the course and its members ended — removing it.");
                if (!ended) Fdp.Core.Logging.FdpLog<EpisodeRemovalSystem>.Warn($"[Episode] {episode}: the course did not end within {MaxCloseSeconds:0} s of sim time — removing it anyway.");
                _world.GetComponentRW<EpisodeRemoval>(instance).Sent = 1;   // (the destroys land a frame later: never published twice)
                foreach (int networkId in CgfEpisodeLoadHandler.CollectEpisodeNetworkIds(_world, episode))
                    _world.Bus.PublishManaged(new DestroyEntityCommand { NetworkId = networkId, Reason = "CgfEpisodeStop" });
            }
        }
    }
}
