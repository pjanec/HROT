using System;
using System.Linq;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Hrot.CGF.Orchestration;
using Hrot.CGF.Orchestration.Handlers;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4766 (DESIGN_Training_Data_And_Rules §42 EP-20…EP-23) — the TWO-STEP STOP of a course episode: ① CLOSE the course instance (<c>InstanceClose.Close</c>, "stopped") and let it judge, ② REMOVE the episode's
    /// tagged entities once the instance is <c>Ended</c> (or at the deadline), by <see cref="EpisodeRemovalSystem"/> in the brains' serial pre-pass (<c>BrainPhase.Prepare</c>, after <c>ClosePhaseIndex</c> settled the close).
    /// The world is built by hand: a tagged course instance (100), its root objective (101, open) and one tagged child (102).
    /// </summary>
    public sealed class EpisodeStopRails : IDisposable
    {
        private readonly EntityRepository _repo = new();
        private readonly EpisodeId _episode = EpisodeId.NewId();
        private Entity _instance, _root, _child;

        public EpisodeStopRails()
        {
            HrotSharedComponentRegistry.RegisterAll(_repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(_repo);
            if (!_repo.IsComponentTypeRegistered<EpisodeTag>()) _repo.RegisterComponent<EpisodeTag>();
            if (!_repo.Bus.IsRegisteredManaged<DestroyEntityCommand>()) _repo.RegisterManagedEvent<DestroyEntityCommand>();

            _instance = Tagged(100);
            _repo.SetManagedComponent(_instance, new MacroInstance { Macro = "courses/x", ArgsJson = "{}" });
            _root = Tagged(101);
            _repo.AddComponent(_root, new MacroOrigin { Instance = EntityRef.Of(_repo, _instance) });
            _repo.AddComponent(_root, new ObjectiveStatus { Role = ObjectiveRole.Objective, State = ObjectiveState.Active });
            _child = Tagged(102);
        }

        public void Dispose() => _repo.Dispose();

        private Entity Tagged(int networkId)
        {
            var e = _repo.CreateEntity();
            _repo.AddComponent(e, new NetworkIdentity { Value = networkId });
            _repo.AddComponent(e, new EpisodeTag { EpisodeId = _episode });
            return e;
        }

        private CgfEpisodeLoadHandler Handler()
            => EpisodeHandlers.For(new ScenarioSerializerBuilder("Test.Scenario").Build(), new NoScenarios(), new StagingEntityExtractor(), new StubIdAllocator(900), _repo, null)
                .OfType<CgfEpisodeLoadHandler>().Single();

        private sealed class NoScenarios : IScenarioLoader { public string? TryLoadScenarioJson(string scenarioId) => null; }

        private async Task Stop(bool keep = false)
        {
            var handler = Handler();
            var intent = new ExecuteNodeOpIntent
            {
                TransactionId = Guid.NewGuid(), TargetNodeId = (NodeId)0, Operation = NodeOpType.StopEpisode,
                DomainPayload = new EpisodeSpec(_episode, null, null, null, null, IsStart: false, Keep: keep),
            };
            await handler.PrepareAsync(intent, default);
            handler.Commit(intent, _repo);
        }

        /// <summary>One serial pre-pass: what a brain host runs each tick (<c>ClosePhaseIndex</c> settles the close, then the removal waits or fires).</summary>
        private int[] Tick(double simTime)
        {
            _repo.SetSimulationTime((float)simTime);
            BrainPhase.Prepare(_repo);
            _repo.Bus.SwapBuffers();
            return ((ISimulationView)_repo).ReadManagedEvents<DestroyEntityCommand>().ToArray().Select(c => c.NetworkId).OrderBy(i => i).ToArray();
        }

        private ExercisePhase PhaseOfInstance() => _repo.HasComponent<EvaluationClose>(_instance) ? _repo.GetComponentRO<EvaluationClose>(_instance).Phase : ExercisePhase.Running;
        private void CloseTheRoot() => _repo.GetComponentRW<ObjectiveStatus>(_root).Closed = 1;

        /// <summary>The instance is CLOSED by the stop, its objective takes its close rule, the instance becomes Ended — and ONLY THEN is anything removed: the verdict (the root's Closed status) is still readable at the tick of the removal.
        /// 🔴 Red-proof (compiles): the removal not waiting for <c>Ended</c> (<c>if (!ended &amp;&amp; !late) continue;</c> dropped) ⇒ the first tick removes while Closing ⇒ red.</summary>
        [Fact]
        public async Task Stop_ClosesThenRemoves()
        {
            await Stop();
            Assert.Equal(ExercisePhase.Closing, PhaseOfInstance());                                  // step ONE: closed, with the reason
            Assert.Equal("stopped", _repo.GetComponentRO<EvaluationClose>(_instance).Reason.ToString());
            Assert.Empty(Tick(1));                                                                   // judging: the root is still open ⇒ nothing is removed
            Assert.Empty(Tick(2));
            Assert.Equal(1, EpisodeRemovalSystem.Of(_repo).Count);

            CloseTheRoot();                                                                          // the objective closes by its own rule …
            Assert.Equal(new[] { 100, 101, 102 }, Tick(3));                                          // … the instance settles Ended, and THEN every tagged entity goes
            Assert.Equal(ExercisePhase.Ended, PhaseOfInstance());
            Assert.Equal(1, _repo.GetComponentRO<ObjectiveStatus>(_root).Closed);                    // the verdict stood when the removal was ordered
            Assert.Equal(0, EpisodeRemovalSystem.Of(_repo).Count);
        }

        [Fact]
        public async Task Stop_Keep_ClosesOnly()
        {
            await Stop(keep: true);
            Assert.Equal(ExercisePhase.Closing, PhaseOfInstance());
            CloseTheRoot();
            Assert.Empty(Tick(1)); Assert.Empty(Tick(2));                                            // (the index sees the close one tick, settles it the next)
            Assert.Equal(ExercisePhase.Ended, PhaseOfInstance());                                    // closed and judged …
            Assert.Empty(Tick(60));                                                                  // … and nothing is ever removed
            Assert.Equal(0, EpisodeRemovalSystem.Of(_repo).Count);
        }

        [Fact]
        public async Task Stop_AlreadyEnded_RemovesAtOnce()
        {
            _repo.AddComponent(_instance, new EvaluationClose { Phase = ExercisePhase.Ended, AtSimTime = (SimInstant)0.5, Reason = new FixedString64("done by itself") });
            await Stop();
            var close = _repo.GetComponentRO<EvaluationClose>(_instance);
            Assert.Equal(("done by itself", 0.5), (close.Reason.ToString(), (double)close.AtSimTime));   // not closed AGAIN, never downgraded
            Assert.Equal(new[] { 100, 101, 102 }, Tick(1));                                           // the first tick removes
        }

        [Fact]
        public async Task Stop_NeverClosing_RemovesAtTheDeadline()
        {
            _repo.SetSimulationTime(5f);
            await Stop();
            Assert.Empty(Tick(6));
            Assert.Empty(Tick(5 + EpisodeRemovalSystem.MaxCloseSeconds - 0.5));                       // the objective never closes: still waiting …
            Assert.Equal(ExercisePhase.Closing, PhaseOfInstance());
            Assert.Equal(new[] { 100, 101, 102 }, Tick(5 + EpisodeRemovalSystem.MaxCloseSeconds + 0.1));   // … until the deadline: removed anyway (logged)
        }

        // ═══════════ ⭐ CE-4746 B-3 (§46, L-5) — the pending removal is a COMPONENT of the course instance: a restore carries it ═══════════

        private static void ForgetTheSystem(EntityRepository world)
        {
            // a FRESH system over the same world (System State Inventory §7f.1): the system holds only a cache, so dropping it loses nothing
            var table = typeof(EpisodeRemovalSystem).GetField("s_of", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.GetValue(null)!;
            table.GetType().GetMethod("Remove")!.Invoke(table, new object[] { world });
        }

        /// <summary>The stop puts the removal ON the course instance (deadline = now + MaxCloseSeconds, not sent); the members and the other tagged entities carry none.
        /// 🔴 Red-proof (compiles): the handler adding no component ⇒ none on the instance ⇒ red.</summary>
        [Fact]
        public async Task Stop_PutsTheRemovalOnTheInstance()
        {
            _repo.SetSimulationTime(5f);
            await Stop();
            Assert.True(_repo.HasComponent<EpisodeRemoval>(_instance));
            var rem = _repo.GetComponentRO<EpisodeRemoval>(_instance);
            Assert.Equal(5d + EpisodeRemovalSystem.MaxCloseSeconds, (double)rem.Deadline, 3);
            Assert.Equal(0, rem.Sent);
            Assert.False(_repo.HasComponent<EpisodeRemoval>(_root));
            Assert.False(_repo.HasComponent<EpisodeRemoval>(_child));
        }

        /// <summary><c>keep</c> is in the world too: a kept stop puts NONE (so a restore cannot lose the choice, and a removal cannot appear from nowhere).</summary>
        [Fact]
        public async Task Keep_PutsNone()
        {
            await Stop(keep: true);
            Assert.False(_repo.HasComponent<EpisodeRemoval>(_instance));
        }

        /// <summary>A restore after the stop but before the removal: the world holds the removal, a FRESH system (nothing remembered) finishes it. The sent flag is in the world too.
        /// 🔴 Red-proof: the system's own list back (the handler not adding the component) ⇒ the fresh system removes nothing ⇒ red.</summary>
        [Fact]
        public async Task ARestoredWorld_BetweenStopAndRemoval_StillRemoves()
        {
            await Stop();
            Assert.Empty(Tick(1));
            var keyframe = Fdp.Toolkit.Replay.WorldKeyframes.Capture(_repo);
            Fdp.Toolkit.Replay.WorldKeyframes.Apply(_repo, keyframe);   // a restore in place …
            ForgetTheSystem(_repo);                                     // … on a node that holds nothing of the stop
            CloseTheRoot();
            Assert.Equal(new[] { 100, 101, 102 }, Tick(3));
            Assert.Equal(1, _repo.GetComponentRO<EpisodeRemoval>(_instance).Sent);
            Assert.Empty(Tick(4));                                      // sent once: the destroys are not published again while they take effect
        }

        /// <summary>A restore to BEFORE the stop: the world holds no removal, so nothing is destroyed — not at the deadline either (a running course is never destroyed by a stop that, in this world, has not happened).
        /// 🔴 Red-proof: the removal kept outside the world (the system's own list, which the restore cannot touch) ⇒ the course is destroyed at the deadline ⇒ red.</summary>
        [Fact]
        public async Task ARestoredWorld_BeforeTheStop_RemovesNothing()
        {
            var before = Fdp.Toolkit.Replay.WorldKeyframes.Capture(_repo);
            await Stop();
            Assert.True(_repo.HasComponent<EpisodeRemoval>(_instance));
            Fdp.Toolkit.Replay.WorldKeyframes.Apply(_repo, before);
            Assert.False(_repo.HasComponent<EpisodeRemoval>(_instance));
            Assert.False(_repo.HasComponent<EvaluationClose>(_instance));
            Assert.Empty(Tick(1));
            Assert.Empty(Tick(1 + EpisodeRemovalSystem.MaxCloseSeconds + 5));
        }

        /// <summary>⭐ HOT PATH (R-2084) — an idle tick of the removal (nothing pending) allocates 0 B.</summary>
        [Fact]
        public void Removal_IdleTick_ZeroAlloc()
        {
            EpisodeRemovalSystem.Of(_repo);                                                           // the world has its system, with nothing pending
            for (int i = 0; i < 50; i++) EpisodeRemovalSystem.PrepareFrame(_repo);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) EpisodeRemovalSystem.PrepareFrame(_repo);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
