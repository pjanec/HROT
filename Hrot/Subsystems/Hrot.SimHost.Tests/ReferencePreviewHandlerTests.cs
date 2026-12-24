using System;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Xunit;

namespace Hrot.SimHost.Tests
{
    // ── Minimal test component (ComponentId 507) ─────────────────────────────
    // ⚠ Was 210 — PRODUCTION's IEqsTemplateRegistry id. The component-type registry is process-global,
    // so once any test in this process installed an EQS registry (EqsModuleTests, 2026-09-30) the first
    // of the two to register threw "Component ID collision" and failed unrelated classes — the exact
    // EpisodeTestPos/215 precedent (EpisodeInjectionTests). A TEST component lives at the top of the
    // id space (MAX_COMPONENT_TYPES = 512), away from anything production grows into.

    // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture: a bare `new EntityRepository()` registers no
    //   systems, so nothing can act on it (DESIGN_Tests_Use_Production_Components §4a).

    /// <summary>
    /// Tests for <see cref="ReferencePreviewHandler"/> — THE dry-run handler (CGF1-S0309 success conditions).
    /// <para>⭐ <c>D14</c> — re-homed from the editor's twin (<c>PreviewClusterOpHandler</c>, deleted): the same claims, now
    /// through the cluster slave's intent path AND the editor's local entry points, which reach the one handler.
    /// 📄 docs/DESIGN_Checkpoint_And_Dry_Run_Restore.md §1b U1.</para>
    /// </summary>
    public sealed class ReferencePreviewHandlerTests : IDisposable
    {
        private readonly EntityRepository _liveRepo;

        public ReferencePreviewHandlerTests()
        {
            _liveRepo = new EntityRepository();
            _liveRepo.RegisterComponent<SimTransform>();
        }

        public void Dispose() => _liveRepo.Dispose();

        /// <summary>⭐ <c>CE-1025</c> (R-1031) — a dry run left by a LOAD is forgotten, not rewound: the world stays as it is, the restore
        /// point is gone, and the next Play captures afresh (it used to keep the OLD capture, so Stop rewound the new world to the old).
        /// 🔴 Red-proof: make <c>TriggerForgetPreview</c> call <c>UnloadingPreviewCommit</c> ⇒ red (the extra entity is rewound away).</summary>
        [Fact]
        public void CE1025_AForgottenDryRun_IsNotRewound_AndTheNextPlayCapturesAfresh()
        {
            for (int i = 0; i < 4; i++) _liveRepo.CreateEntity();
            var handler = new ReferencePreviewHandler(_liveRepo);
            handler.TriggerLoadingPreview();
            _liveRepo.CreateEntity();                                          // the "new world" after the load
            handler.TriggerForgetPreview();
            Assert.Null(handler.TestHook_Keyframe);
            Assert.Equal(5, _liveRepo.EntityCount);                            // not rewound

            handler.TriggerLoadingPreview();                                   // the next Play
            _liveRepo.CreateEntity();
            handler.TriggerUnloadingPreview();                                 // Stop
            Assert.Equal(5, _liveRepo.EntityCount);                            // back to the NEW world, not the old 4
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static ExecuteNodeOpIntent MakePrepareStateCmd(ClusterState target) => new()
        {
            TransactionId = Guid.NewGuid(),
            Operation     = NodeOpType.PrepareState,
            DomainPayload = new EditLoadHandlerPayload(ScenarioId: null, TargetState: target),
        };

        /// <summary>
        /// ⭐⭐ CE-4326 (Presets §9a) — a Preview WITH a preset: the LoadingPreview payload's args are applied IN PLACE after the keyframe (an entity whose presence
        /// roll fails is gone during the Preview), and the rewind brings the authored world back WHOLE — the entity, its place and its authored forms (a NoReplay
        /// component) — so a later save still writes the scenario as authored. A Preview with no args applies nothing.
        /// 🔴 Red-proof (compiles): the applier called BEFORE the capture ⇒ the rewind restores the preset world ⇒ the entity stays gone ⇒ red.
        /// </summary>
        [Fact]
        public async Task CE4326_APresetPreview_AppliesInPlaceAfterTheKeyframe_AndTheRewindRestoresTheAuthoredWorld()
        {
            _liveRepo.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
            _liveRepo.RegisterManagedComponent<Fdp.Toolkit.Scenario.VariantForms>();
            var guid = Guid.Parse("cccc0000-0000-4000-8000-000000000002");
            var maybe = _liveRepo.CreateEntity();
            _liveRepo.AddComponent(maybe, new Fdp.Toolkit.Scenario.EntityGuid(guid));
            _liveRepo.SetManagedComponent(maybe, new Fdp.Toolkit.Scenario.VariantForms { Variant = 0, Presence = 0.5 });
            _liveRepo.SetComponent(maybe, new SimTransform { Position = new WorldPoint(7f, 0f, 0f) });
            int v = 1;   // a variant whose roll REMOVES it — found with the load's own decision
            while (Fdp.Toolkit.Scenario.ScenarioVariants.IsPresent(v, Guid.Empty, guid.ToString(), 0.5)) v++;

            var handler = new ReferencePreviewHandler(_liveRepo);
            var enter = new ExecuteNodeOpIntent
            {
                TransactionId = Guid.NewGuid(), Operation = NodeOpType.PrepareState,
                DomainPayload = new EditLoadHandlerPayload(ScenarioId: null, TargetState: ClusterState.LoadingPreview, ScenarioArgsJson: "{\"$variant\": " + v + "}"),
            };
            await handler.PrepareAsync(enter, default);
            handler.Commit(enter, _liveRepo);
            Assert.Equal(1, handler.LastPresetApplied!.Value.Removed);
            Assert.False(_liveRepo.IsAlive(maybe));                                   // the Preview runs the preset's world

            var exit = MakePrepareStateCmd(ClusterState.UnloadingPreview);
            await handler.PrepareAsync(exit, default);
            handler.Commit(exit, _liveRepo);
            Entity back = TheOneWithAGuid(_liveRepo);
            Assert.True(_liveRepo.IsAlive(back));                                      // the rewind brings it back …
            Assert.Equal(7f, _liveRepo.GetComponent<SimTransform>(back).Position.X);
            var forms = ((Fdp.ModuleHost.Abstractions.ISimulationView)_liveRepo).GetManagedComponentRO<Fdp.Toolkit.Scenario.VariantForms>(back);
            Assert.NotNull(forms);                                                     // … with its authored forms (NoReplay)
            Assert.Equal(0, forms!.Variant);
            Assert.Equal(0.5, forms.Presence);
        }

        /// <summary>
        /// ⭐⭐ CE-4317 (L-10, R-4168 — the ui acceptance of "a Preview of a preset shows an unsaved edit"): the edit world holds an UNSAVED edit (an entity moved, one added since the load); a Preview of a preset runs the preset applied ON TOP of
        /// that edited world — the edit is in the Preview's world AND the preset's change is — so the Preview's world differs from the edit world; and after ■ the edit world is exactly as it was (the edit kept, the preset gone). A Preview with
        /// no setup is the edit world as it is. 🔴 Red-proof (compiles): the applier called BEFORE the capture (⇒ the rewind restores the preset world) ⇒ the final asserts fail; or a reload of the SAVED scenario (⇒ the edit is missing) ⇒ the edit asserts fail.
        /// </summary>
        [Fact]
        public async Task CE4317_APresetPreview_ShowsAnUnsavedEdit_AndStopLeavesTheEditWorldUntouched()
        {
            _liveRepo.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
            _liveRepo.RegisterManagedComponent<Fdp.Toolkit.Scenario.VariantForms>();
            var guid = Guid.Parse("cccc0000-0000-4000-8000-000000000003");
            var maybe = _liveRepo.CreateEntity();                                       // authored with a 50 % presence
            _liveRepo.AddComponent(maybe, new Fdp.Toolkit.Scenario.EntityGuid(guid));
            _liveRepo.SetManagedComponent(maybe, new Fdp.Toolkit.Scenario.VariantForms { Variant = 0, Presence = 0.5 });
            _liveRepo.SetComponent(maybe, new SimTransform { Position = new WorldPoint(7f, 0f, 0f) });
            var kept = _liveRepo.CreateEntity();                                        // an entity the user added since the last save (unsaved)
            _liveRepo.SetComponent(kept, new SimTransform { Position = new WorldPoint(100f, 0f, 0f) });
            _liveRepo.SetComponent(maybe, new SimTransform { Position = new WorldPoint(9f, 0f, 0f) });               // … and moved the first one (unsaved)
            int v = 1;
            while (Fdp.Toolkit.Scenario.ScenarioVariants.IsPresent(v, Guid.Empty, guid.ToString(), 0.5)) v++;

            var handler = new ReferencePreviewHandler(_liveRepo);
            var enter = new ExecuteNodeOpIntent
            {
                TransactionId = Guid.NewGuid(), Operation = NodeOpType.PrepareState,
                DomainPayload = new EditLoadHandlerPayload(ScenarioId: null, TargetState: ClusterState.LoadingPreview, ScenarioArgsJson: "{\"$variant\": " + v + "}"),
            };
            int editEntities = _liveRepo.EntityCount;
            await handler.PrepareAsync(enter, default);
            handler.Commit(enter, _liveRepo);
            Assert.False(_liveRepo.IsAlive(maybe));                                      // the preset's change is in the Preview's world …
            Assert.True(_liveRepo.IsAlive(kept));                                        // … on top of the unsaved edit (the added entity is there)
            Assert.Equal(100f, _liveRepo.GetComponent<SimTransform>(kept).Position.X);
            Assert.NotEqual(editEntities, _liveRepo.EntityCount);                        // the Preview's world differs from the edit world

            var exit = MakePrepareStateCmd(ClusterState.UnloadingPreview);
            await handler.PrepareAsync(exit, default);
            handler.Commit(exit, _liveRepo);
            Assert.Equal(editEntities, _liveRepo.EntityCount);                           // ■: the edit world is whole again …
            Assert.Equal(9f, _liveRepo.GetComponent<SimTransform>(TheOneWithAGuid(_liveRepo)).Position.X);   // … with the unsaved move …
            Assert.Equal(1, CountWithX(_liveRepo, 100f));                                // … and the unsaved addition
        }

        private static int CountWithX(EntityRepository repo, float x)
        {
            int n = 0;
            foreach (var e in repo.Query().With<SimTransform>().Build()) if (repo.GetComponent<SimTransform>(e).Position.X == x) n++;
            return n;
        }

        private static Entity TheOneWithAGuid(EntityRepository repo)
        {
            Entity back = default;
            foreach (var e in repo.Query().With<Fdp.Toolkit.Scenario.EntityGuid>().Build()) back = e;
            return back;
        }

        // ── S0309-T1: LoadingPreview captures live state ───────────────────────

        /// <summary>
        /// After a LoadingPreview commit the handler must hold a snapshot whose
        /// content matches the live repository at capture time.
        /// <para>
        /// Uses four entities to match the §CGF1-S0309 TASK-DETAIL success text
        /// ("four entities … <c>EntityCount == 4</c> on snapshot").
        /// </para>
        /// </summary>
        [Fact]
        public async Task LoadingPreview_SnapshotCapturesLiveState()
        {
            // Build a 4-entity live repo with known, distinct positions.
            var entities = new Entity[4];
            for (int i = 0; i < 4; i++)
            {
                entities[i] = _liveRepo.CreateEntity();
                _liveRepo.SetComponent(entities[i], new SimTransform { Position = new WorldPoint(i + 1f, i + 2f, i + 3f) });
            }
            Assert.Equal(4, _liveRepo.EntityCount);

            var handler = new ReferencePreviewHandler(_liveRepo);
            var cmd     = MakePrepareStateCmd(ClusterState.LoadingPreview);

            await handler.PrepareAsync(cmd, default);
            handler.Commit(cmd, _liveRepo);

            // ⭐ CE-3299 B2 — the capture is a RAM keyframe (the flight recorder's format), not a repository: what it holds is proven by
            //   putting it back. Mutate every entity, rewind, and the four captured values return.
            Assert.NotNull(handler.TestHook_Keyframe);
            Assert.True(handler.TestHook_Keyframe!.SizeBytes > 0);
            for (int i = 0; i < 4; i++) _liveRepo.SetComponent(entities[i], new SimTransform { Position = new WorldPoint(-1f, -1f, -1f) });

            var unload = MakePrepareStateCmd(ClusterState.UnloadingPreview);
            await handler.PrepareAsync(unload, default);
            handler.Commit(unload, _liveRepo);

            Assert.Equal(4, _liveRepo.EntityCount);  // §CGF1-S0309: EntityCount == 4 at the capture
            Assert.True(_liveRepo.HasComponent<SimTransform>(entities[0]));
            var snapPos = _liveRepo.GetComponent<SimTransform>(entities[0]).Position;
            Assert.Equal(1f, snapPos.X);
            Assert.Equal(2f, snapPos.Y);
            Assert.Equal(3f, snapPos.Z);
        }

        // ── S0309-T2: UnloadingPreview restores pre-dry-run state ─────────────

        /// <summary>
        /// After an UnloadingPreview commit the live repository must reflect the state
        /// that was snapshotted at LoadingPreview time — reversing both component mutations
        /// AND entity creations that occurred during the dry-run session.
        ///
        /// <para>Specifically: a 5th entity spawned during the dry run must be absent
        /// after rewind (EntityCount == 4), proving that SyncFrom removes entities
        /// created during the dry run, not only rewinding component values.</para>
        /// </summary>
        [Fact]
        public async Task UnloadingPreview_RewindsLiveRepo()
        {
            // 1. Build a 4-entity live repo with known positions.
            var entities = new Entity[4];
            for (int i = 0; i < 4; i++)
            {
                entities[i] = _liveRepo.CreateEntity();
                _liveRepo.SetComponent(entities[i], new SimTransform { Position = new WorldPoint(i * 10f, i * 20f, i * 30f) });
            }
            Assert.Equal(4, _liveRepo.EntityCount);

            var handler = new ReferencePreviewHandler(_liveRepo);

            // 2. Enter dry run — snapshot captures 4 entities with original positions.
            var loadCmd = MakePrepareStateCmd(ClusterState.LoadingPreview);
            await handler.PrepareAsync(loadCmd, default);
            handler.Commit(loadCmd, _liveRepo);

            // 3. Advance one frame so SyncDirtyChunks detects mutations after the snapshot.
            _liveRepo.Tick();

            // 4. Mutate an existing entity's component during the dry-run session.
            _liveRepo.SetComponent(entities[0], new SimTransform { Position = new WorldPoint(99f, 99f, 99f) });

            // 5. Spawn an extra (5th) entity during the dry-run session.
            _liveRepo.CreateEntity();
            Assert.Equal(5, _liveRepo.EntityCount);

            // 6. Exit dry run — live repo must rewind to pre-dry-run state.
            var unloadCmd = MakePrepareStateCmd(ClusterState.UnloadingPreview);
            await handler.PrepareAsync(unloadCmd, default);
            handler.Commit(unloadCmd, _liveRepo);

            // 7. Entity count must be back to 4 (5th entity removed by SyncFrom).
            Assert.Equal(4, _liveRepo.EntityCount);

            // 8. Mutated component must be reverted to its original value.
            var pos = _liveRepo.GetComponent<SimTransform>(entities[0]).Position;
            Assert.Equal(0f, pos.X);
            Assert.Equal(0f, pos.Y);
            Assert.Equal(0f, pos.Z);
        }

        // ── S0309-T3: UnloadingPreview disposes snapshot ───────────────────────

        /// <summary>
        /// After <see cref="ClusterState.UnloadingPreview"/> the internal snapshot must be
        /// nulled out so repeated calls do not attempt a second rewind.
        /// </summary>
        [Fact]
        public async Task UnloadingPreview_DisposesSnapshot()
        {
            var handler  = new ReferencePreviewHandler(_liveRepo);
            var loadCmd  = MakePrepareStateCmd(ClusterState.LoadingPreview);
            var unloadCmd = MakePrepareStateCmd(ClusterState.UnloadingPreview);

            await handler.PrepareAsync(loadCmd, default);
            handler.Commit(loadCmd, _liveRepo);

            Assert.NotNull(handler.TestHook_Keyframe);

            await handler.PrepareAsync(unloadCmd, default);
            handler.Commit(unloadCmd, _liveRepo);

            Assert.Null(handler.TestHook_Keyframe);
        }

        // ── S0309-T4: Abort during dry run discards snapshot ─────────────────

        /// <summary>
        /// If the prepare/commit cycle is aborted during a dry-run session the
        /// snapshot must be discarded and the internal field nulled.
        /// </summary>
        [Fact]
        public async Task Abort_DuringLoadingPreview_DiscardsSnap()
        {
            var handler = new ReferencePreviewHandler(_liveRepo);
            var loadCmd = MakePrepareStateCmd(ClusterState.LoadingPreview);

            await handler.PrepareAsync(loadCmd, default);
            handler.Commit(loadCmd, _liveRepo);

            Assert.NotNull(handler.TestHook_Keyframe);

            handler.Abort(loadCmd, _liveRepo);

            Assert.Null(handler.TestHook_Keyframe);
        }

        // ── S0309-T5: Non-dry-run PrepareState targets are no-ops ────────────

        /// <summary>
        /// A <see cref="NodeOpType.PrepareState"/> targeting any state other than
        /// LoadingPreview or UnloadingPreview must not mutate the snapshot or live repo.
        /// </summary>
        [Fact]
        public async Task OtherPrepareStateTargets_AreNoOps()
        {
            var handler = new ReferencePreviewHandler(_liveRepo);

            foreach (var state in new[]
            {
                ClusterState.Idle, ClusterState.LoadingEdit, ClusterState.OperatingEdit,
                ClusterState.LoadingLive, ClusterState.OperatingLive, ClusterState.LoadingReplay,
            })
            {
                var cmd = MakePrepareStateCmd(state);
                Assert.False(handler.CanHandle(cmd));   // the slave never hands it to this handler
                await handler.PrepareAsync(cmd, default);
                handler.Commit(cmd, _liveRepo);

                Assert.Null(handler.TestHook_Keyframe);
            }
        }

        // ── S0309-T6: UnloadingPreview with no snapshot logs warning silently ──

        /// <summary>
        /// Calling UnloadingPreview when no snapshot is held (e.g. a missed LoadingPreview)
        /// must not throw; it should log a warning and return without mutating state.
        /// </summary>
        [Fact]
        public async Task UnloadingPreview_WithNullSnap_LogsWarningAndReturns()
        {
            var e = _liveRepo.CreateEntity();
            _liveRepo.SetComponent(e, new SimTransform { Position = new WorldPoint(5f, 5f, 5f) });

            var handler   = new ReferencePreviewHandler(_liveRepo);
            var unloadCmd = MakePrepareStateCmd(ClusterState.UnloadingPreview);

            // No LoadingPreview was committed — snapshot is null.
            var ex = await Record.ExceptionAsync(async () =>
            {
                await handler.PrepareAsync(unloadCmd, default);
                handler.Commit(unloadCmd, _liveRepo);
            });

            Assert.Null(ex);

            // Live repo must be unchanged.
            var pos = _liveRepo.GetComponent<SimTransform>(e).Position;
            Assert.Equal(5f, pos.X);
        }

        // ── D14: the local entry points reach the same handler ─────────────────

        /// <summary>
        /// ⭐ <c>D14</c> — the editor's toolbar drives <see cref="ReferencePreviewHandler.TriggerLoadingPreview"/> /
        /// <see cref="ReferencePreviewHandler.TriggerUnloadingPreview"/> on the SAME instance its slave holds; they capture
        /// and rewind exactly as the master's PrepareState does.
        /// </summary>
        [Fact]
        public void LocalEntryPoints_CaptureAndRewind()
        {
            var e = _liveRepo.CreateEntity();
            _liveRepo.SetComponent(e, new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
            var handler = new ReferencePreviewHandler(_liveRepo);

            handler.TriggerLoadingPreview();
            Assert.True(handler.HasSnapshot);
            _liveRepo.Tick();
            _liveRepo.SetComponent(e, new SimTransform { Position = new WorldPoint(42f, 0f, 0f) });
            _liveRepo.CreateEntity();

            handler.TriggerUnloadingPreview();
            Assert.False(handler.HasSnapshot);
            Assert.Equal(1, _liveRepo.EntityCount);
            Assert.Equal(1f, _liveRepo.GetComponent<SimTransform>(e).Position.X);
        }

        /// <summary>
        /// ⭐ <c>D14</c> — two entry points reach one handler (the master's LoadingPreview, the editor's Play). A second
        /// capture while one is held must NOT move the rewind point: the Stop puts back the FIRST capture.
        /// </summary>
        [Fact]
        public async Task SecondCapture_WhileHeld_KeepsTheFirst()
        {
            var e = _liveRepo.CreateEntity();
            _liveRepo.SetComponent(e, new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
            var handler = new ReferencePreviewHandler(_liveRepo);

            handler.TriggerLoadingPreview();               // the toolbar's Play
            _liveRepo.Tick();
            _liveRepo.SetComponent(e, new SimTransform { Position = new WorldPoint(7f, 0f, 0f) });

            var load = MakePrepareStateCmd(ClusterState.LoadingPreview);   // then the master's Preview
            await handler.PrepareAsync(load, default);
            handler.Commit(load, _liveRepo);

            handler.TriggerUnloadingPreview();
            Assert.Equal(1f, _liveRepo.GetComponent<SimTransform>(e).Position.X);
        }
    }
}
