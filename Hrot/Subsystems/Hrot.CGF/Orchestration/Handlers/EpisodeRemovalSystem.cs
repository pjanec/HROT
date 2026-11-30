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
    /// ONE per world, serial: it runs in the brains' serial pre-pass (<c>BrainPhase.Contribute</c>, registered by <see cref="EpisodeHandlers.For"/>), AFTER <c>ClosePhaseIndex.PrepareFrame</c> has settled the close, on every
    /// host that runs brains (the CGF node and the editor). An idle tick (nothing pending) allocates nothing. The removal is the handler's own destroy-by-tag (<c>CollectEpisodeNetworkIds</c> + <c>DestroyEntityCommand</c>).
    /// </summary>
    public sealed class EpisodeRemovalSystem
    {
        /// <summary>EP-22 — how long (sim s) a close may take before the course is removed anyway.</summary>
        public const double MaxCloseSeconds = 10.0;

        private static readonly ConditionalWeakTable<EntityRepository, EpisodeRemovalSystem> s_of = new();
        private readonly List<Pending> _pending = new();

        private readonly record struct Pending(EpisodeId Episode, Entity Instance, double Deadline);

        /// <summary>The world's one system.</summary>
        public static EpisodeRemovalSystem Of(EntityRepository world) => s_of.GetValue(world, static _ => new EpisodeRemovalSystem());

        /// <summary>How many removals wait (a rail reads it).</summary>
        public int Count => _pending.Count;

        /// <summary>Registers the serial pre-pass (idempotent, process-wide: every world's own list is separate).</summary>
        public static void Register() => BrainPhase.Contribute("Hrot.CGF.EpisodeRemoval", null, PrepareFrame);

        /// <summary>Queues the removal of the episode's tagged entities once <paramref name="instance"/> is Ended (or at <c>now + MaxCloseSeconds</c>).</summary>
        public void Add(EpisodeId episode, Entity instance, double now) => _pending.Add(new Pending(episode, instance, now + MaxCloseSeconds));

        /// <summary>The serial pre-pass: removes what is due. 0 B when nothing is pending.</summary>
        public static void PrepareFrame(EntityRepository world)
        {
            if (!s_of.TryGetValue(world, out var sys) || sys._pending.Count == 0) return;
            sys.Tick(world, Hrot.AI.Behaviors.Brains.Objectives.ObjectiveHost.Now(world));
        }

        private static bool MembersEnded(EntityRepository world, EpisodeId episode)
        {
            if (!world.IsComponentTypeRegistered<EvaluationClose>()) return true;
            foreach (var m in CgfEpisodeLoadHandler.MemberInstances(world, (Guid)episode))
                if (!(world.HasComponent<EvaluationClose>(m) && world.GetComponentRO<EvaluationClose>(m).Phase == ExercisePhase.Ended)) return false;
            return true;
        }

        /// <summary>Removes every due entry (an Ended or vanished instance, or a passed deadline).</summary>
        public void Tick(EntityRepository world, double now)
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                bool ended = !world.IsAlive(p.Instance) || (world.IsComponentTypeRegistered<EvaluationClose>() && world.HasComponent<EvaluationClose>(p.Instance)
                                                           && world.GetComponentRO<EvaluationClose>(p.Instance).Phase == ExercisePhase.Ended);
                if (ended) ended = MembersEnded(world, p.Episode);   // ⭐ CE-4776 — the verdict of every trainee's member instance stands before the course goes
                bool late = now >= p.Deadline;
                if (!ended && !late) continue;
                if (ended) Fdp.Core.Logging.FdpLog<EpisodeRemovalSystem>.Info($"[Episode] {p.Episode}: the course and its members ended — removing it.");
                if (!ended) Fdp.Core.Logging.FdpLog<EpisodeRemovalSystem>.Warn($"[Episode] {p.Episode}: the course did not end within {MaxCloseSeconds:0} s of sim time — removing it anyway.");
                foreach (int networkId in CgfEpisodeLoadHandler.CollectEpisodeNetworkIds(world, p.Episode))
                    world.Bus.PublishManaged(new DestroyEntityCommand { NetworkId = networkId, Reason = "CgfEpisodeStop" });
                _pending.RemoveAt(i);
            }
        }
    }
}
