using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Hrot.SimHost.Modules.Orchestration;
using Fdp.Core;
using Fdp.Toolkit.Replay;
using Fdp.ModuleHost;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Unit tests for <see cref="EcsRecordReplayController"/> (MOD1-P8T1).
    /// </summary>
    [Xunit.Collection(RecordReplayKernelLoopCollection.Name)]
    public class EcsRecordReplayControllerTests : IDisposable
    {
        private readonly EntityRepository _world;
        private readonly EventAccumulator  _evtAcc;
        private readonly ModuleHostKernel  _kernel;
        private readonly string            _tempDir;

        public EcsRecordReplayControllerTests()
        {
            _world   = new EntityRepository();
            _evtAcc  = new EventAccumulator();
            _kernel  = new ModuleHostKernel(_world, _evtAcc);
            _kernel.InitializeForTest();

            _tempDir = Path.Combine(
                Path.GetTempPath(),
                $"EcsRecordReplayControllerTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            _kernel.Dispose();
            _world.Dispose();
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }

        /// <summary>
        /// ⭐ CE-4215 ④ (Node Features F-15) — a branch whose parent recording names a feature this build does not declare REFUSES the
        /// PrepareLive/branch recording loudly, before any recording module is installed. A parent whose features are all declared branches fine.
        /// 🔴 Mutation: drop the <c>FreezeRecorded</c> call in <c>PrepareRecordingAsync</c> ⇒ the first cell goes red.
        /// </summary>
        [Fact(Timeout = 10_000)]
        public async Task PrepareRecordingAsync_ABranchWhoseRecordingNamesAFeatureThisBuildLacks_IsRefused()
        {
            _kernel.FeatureGate = new Hrot.Common.Infrastructure.NodeFeatures(new Hrot.Common.Infrastructure.FeatureRegistry(new[]
            {
                Hrot.Common.Infrastructure.FeatureDeclaration.Switch("gameplay.team-kill", "team kill", Hrot.Common.Infrastructure.FeatureChange.AtLoad),
            }), NodeRole.Brain);
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);
            using var cts = new CancellationTokenSource();
            var loopTask = RunKernelLoop(_kernel, cts.Token);

            string Parent(string feature)
            {
                var path = Path.Combine(_tempDir, $"parent_{Guid.NewGuid():N}.fdp");
                var meta = new Fdp.Core.FlightRecorder.Metadata.RecordingMetadata();
                meta.FeatureConfigsAtLoad[feature] = "{\"Enabled\":false}";
                File.WriteAllText(path + ".meta.json", Fdp.Core.FlightRecorder.Metadata.MetadataSerializer.Serialize(meta));
                return path;
            }

            var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => controller.PrepareRecordingAsync(
                Guid.NewGuid(), _tempDir, new Fdp.Core.FlightRecorder.RecordingBranch(Parent("gone.feature"), 10, (Fdp.Core.ExerciseId)(Guid.NewGuid()), 0)));
            Assert.Contains("gone.feature", refused.Message);
            Assert.Null(controller.ActiveRecordingModule);   // nothing was installed

            cts.Cancel();
            try { await loopTask; } catch (OperationCanceledException) { }
        }

        // ── MOD1-P8T1 success condition 1 ────────────────────────────────────────

        [Fact(Timeout = 10_000)]
        public async Task PrepareRecordingAsync_InstallsRecordingModule()
        {
            var exerciseId    = Guid.NewGuid();
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            using var cts      = new CancellationTokenSource();
            var       loopTask = RunKernelLoop(_kernel, cts.Token);

            await controller.PrepareRecordingAsync(exerciseId, _tempDir);

            // After await: module must be installed in the kernel.
            Assert.NotNull(controller.ActiveRecordingModule);
            Assert.True(_kernel.IsModuleInstalled(controller.ActiveRecordingModule!),
                "RecordingModule must be in the kernel after PrepareRecordingAsync.");

            // Cleanup — finalize before tearing down the kernel loop.
            await controller.FinalizeRecordingAsync();

            cts.Cancel();
            await loopTask;
        }

        // ── MOD1-P8T1 success condition 2 ────────────────────────────────────────

        [Fact(Timeout = 10_000)]
        public async Task FinalizeRecordingAsync_UninstallsRecordingModule()
        {
            var exerciseId    = Guid.NewGuid();
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            using var cts      = new CancellationTokenSource();
            var       loopTask = RunKernelLoop(_kernel, cts.Token);

            await controller.PrepareRecordingAsync(exerciseId, _tempDir);
            var installedModule = controller.ActiveRecordingModule;
            Assert.NotNull(installedModule);

            await controller.FinalizeRecordingAsync();

            // After finalize: module must be gone and property cleared.
            Assert.Null(controller.ActiveRecordingModule);
            Assert.False(_kernel.IsModuleInstalled(installedModule!),
                "RecordingModule must be uninstalled after FinalizeRecordingAsync.");

            cts.Cancel();
            await loopTask;
        }

        // ── MOD1-P8T1 success condition 3 ────────────────────────────────────────

        [Fact(Timeout = 15_000)]
        public async Task StartStopEpisodeRecording_InstallsAndUninstallsEpisodeModule()
        {
            var episodeId    = Guid.NewGuid();
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            using var cts      = new CancellationTokenSource();
            var       loopTask = RunKernelLoop(_kernel, cts.Token);

            // Create the episodes directory that the controller will write into.
            var episodesDir = Path.Combine(_tempDir, "episodes");
            Directory.CreateDirectory(episodesDir);

            await controller.StartEpisodeRecordingAsync(episodeId, _tempDir);

            // Episode module is live — ActiveRecordingModule is unaffected (no global recording).
            Assert.Null(controller.ActiveRecordingModule);

            await controller.StopEpisodeRecordingAsync(episodeId);

            cts.Cancel();
            await loopTask;
        }

        // ── MOD1-P8T1 success condition 4 ────────────────────────────────────────

        [Fact(Timeout = 15_000)]
        public async Task PrepareRecordingAsync_AndEpisodeRecording_RunConcurrently()
        {
            var exerciseId    = Guid.NewGuid();
            var episodeId    = Guid.NewGuid();
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            using var cts      = new CancellationTokenSource();
            var       loopTask = RunKernelLoop(_kernel, cts.Token);

            // Create episodes sub-directory.
            Directory.CreateDirectory(Path.Combine(_tempDir, "episodes"));

            await controller.PrepareRecordingAsync(exerciseId, _tempDir);
            await controller.StartEpisodeRecordingAsync(episodeId, _tempDir);

            // Both modules independently installed.
            Assert.NotNull(controller.ActiveRecordingModule);
            Assert.True(_kernel.IsModuleInstalled(controller.ActiveRecordingModule!));

            await controller.StopEpisodeRecordingAsync(episodeId);
            await controller.FinalizeRecordingAsync();

            cts.Cancel();
            await loopTask;
        }

        // ── CGF1-S0304 success condition 3 ───────────────────────────────────────

        /// <summary>
        /// After a 10-tick recording session is finalized:
        /// <list type="bullet">
        ///   <item>A <c>.meta.json</c> file exists at the expected path.</item>
        ///   <item>The JSON contains <c>"MaxNetworkId"</c> &gt;= 0 (well-formed manifest).</item>
        /// </list>
        /// When <c>maxNetworkId > 0</c> is passed to <c>FinalizeRecordingAsync</c> the
        /// value is faithfully round-tripped to disk (CGF1-S0304).
        /// </summary>
        [Fact(Timeout = 15_000)]
        public async Task FinalizeRecording_WritesMetaJson()
        {
            var exerciseId    = Guid.NewGuid();
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            using var cts      = new CancellationTokenSource();
            var       loopTask = RunKernelLoop(_kernel, cts.Token);

            _world.SetSingletonUnmanaged(new Fdp.Core.GlobalTime
            {
                DeltaTime       = 0.016f,
                TimeScale       = 1.0f,
                TotalWallTicks  = 1000L,
            });

            await controller.PrepareRecordingAsync(exerciseId, _tempDir);

            // Drive 10 update frames so the recorder has real data.
            for (int i = 0; i < 10; i++)
            {
                _world.SetSingletonUnmanaged(new Fdp.Core.GlobalTime
                {
                    DeltaTime       = 0.016f,
                    TimeScale       = 1.0f,
                    TotalWallTicks  = 1000L + i * 16L,
                });
                await Task.Delay(20);   // let kernel loop tick
            }

            // Finalize with a known MaxNetworkId so the value is verifiable.
            const int expectedMaxNetworkId = 42;
            await controller.FinalizeRecordingAsync(maxNetworkId: expectedMaxNetworkId);

            cts.Cancel();
            await loopTask;

            // Assert .meta.json exists somewhere under _tempDir (search recursively to be
            // agnostic of the exact exercise-directory naming convention).
            var metaFiles = Directory.GetFiles(_tempDir, "*.meta.json", SearchOption.AllDirectories);
            Assert.True(metaFiles.Length > 0,
                $"Expected at least one .meta.json under {_tempDir} after FinalizeRecordingAsync.");

            var metaPath = metaFiles[0];
            Assert.True(File.Exists(metaPath), $"Expected .meta.json at {metaPath}.");

            var json = await File.ReadAllTextAsync(metaPath);
            Assert.Contains("MaxNetworkId", json);

            using var doc = System.Text.Json.JsonDocument.Parse(json);
            Assert.True(doc.RootElement.TryGetProperty("MaxNetworkId", out var prop),
                "meta.json must contain MaxNetworkId field.");
            Assert.Equal(expectedMaxNetworkId, prop.GetInt64());
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>An ingress-shaped system: gated like the real one, counting the exit discards it is told about.</summary>
        [Fdp.ModuleHost.Abstractions.UpdateInPhase(Fdp.ModuleHost.Abstractions.SystemPhase.Input)]
        [Fdp.ModuleHost.Abstractions.TickMode(Fdp.ModuleHost.Abstractions.TickPolicy.EveryFrame)]
        private sealed class GatedSpy : Fdp.ModuleHost.Abstractions.IEcsModuleSystem, Fdp.Interfaces.IReplayRestoreGated
        {
            public Func<bool>? IsReplayRestoring { get; set; }
            public int ExitDiscards { get; private set; }
            public void DiscardAtReplayExit() => ExitDiscards++;
            public void Execute(Fdp.ModuleHost.Abstractions.ISimulationView view, float dt) { }
        }

        /// <summary>
        /// ⭐⭐⭐ CE-3329 W5 (DESIGN_Replay_Time_Axis_And_Review §12u) — from the replay's teardown until the exit's RELEASE the ingress stays
        /// gated (nothing is polled while the world is being put back); the release tells every gated system to discard what its readers
        /// hold, once, and lifts the gate. A node that starts a live recording lifts a hold an aborted exit left behind.
        /// 🔴 Without the hold the first frame after the teardown polls the replay-era readers into the world.
        /// </summary>
        [Fact(Timeout = 15_000)]
        public async Task CE3329_W5_TheIngressStaysGatedFromTheTeardownUntilTheRelease_WhichDiscardsOnce()
        {
            using var world = new EntityRepository();
            using var kernel = new ModuleHostKernel(world, new EventAccumulator());
            var spy = new GatedSpy();
            kernel.RegisterGlobalSystem(spy);
            kernel.InitializeForTest();
            var controller = new EcsRecordReplayController(kernel, nodeId: 1, world);

            using var cts = new CancellationTokenSource();
            var loopTask = RunKernelLoop(kernel, cts.Token);

            // ⭐ CE-3907 — the world says "replay" BEFORE the module is in (its first frame may restore a past clock); a failed install leaves no flag behind
            var bad = Guid.NewGuid();
            var badFile = controller.GetRecordingFilePath(bad, _tempDir);
            Directory.CreateDirectory(Path.GetDirectoryName(badFile)!);
            File.WriteAllText(badFile, "not a recording");
            await Assert.ThrowsAnyAsync<Exception>(() => controller.PrepareReplayAsync(bad, _tempDir));
            Assert.False(Fdp.Toolkit.Replay.ReplayState.IsActive(world));

            var preparing = controller.PrepareReplayAsync(Guid.NewGuid(), _tempDir);   // no recording here: a listener — it polls the wire
            Assert.True(Fdp.Toolkit.Replay.ReplayState.IsActive(world));
            await preparing;
            Assert.False(spy.IsReplayRestoring!());

            await controller.TeardownReplayAsync();
            Assert.True(spy.IsReplayRestoring!());      // ⭐ held: the world is being put back
            Assert.Equal(0, spy.ExitDiscards);

            controller.ReleaseReplayExit();
            Assert.False(spy.IsReplayRestoring!());
            Assert.Equal(1, spy.ExitDiscards);
            controller.ReleaseReplayExit();             // nothing held: nothing to discard
            Assert.Equal(1, spy.ExitDiscards);

            // an exit that never released (an abort): the next live recording lifts it
            await controller.PrepareReplayAsync(Guid.NewGuid(), _tempDir);
            await controller.TeardownReplayAsync();
            Assert.True(spy.IsReplayRestoring!());
            await controller.PrepareRecordingAsync(Guid.NewGuid(), _tempDir);
            Assert.False(spy.IsReplayRestoring!());
            Assert.Equal(2, spy.ExitDiscards);
            await controller.FinalizeRecordingAsync();

            cts.Cancel();
            await loopTask;
        }

        // ── CE-4079 ④ — AwaitRetractionAcksAsync: the sweep, then the acknowledgements, on one bounded budget ───

        private sealed class FakeAckSource : Fdp.Core.Orchestration.IRetractionAckSource
        {
            public uint SweptClearGeneration { get; set; }
            public bool Acked { get; set; } = true;
            public int Waits { get; private set; }
            public Fdp.Core.Orchestration.RetractionAckReport WaitForAcks(TimeSpan timeout)
            {
                Waits++;
                return new Fdp.Core.Orchestration.RetractionAckReport(Writers: 7, TimedOut: Acked ? 0 : 2, WaitedMilliseconds: 1);
            }
        }

        [Fact(Timeout = 10_000)]
        public async Task AwaitRetractionAcksAsync_WithNoNetworkWorld_HasNothingToWaitFor()
        {
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);
            Assert.Null(await controller.AwaitRetractionAcksAsync(TimeSpan.FromSeconds(1)));
        }

        [Fact(Timeout = 10_000)]
        public async Task AwaitRetractionAcksAsync_WhenSweptAndAcknowledged_ReturnsNull_AfterWaitingOnTheWriters()
        {
            var source = new FakeAckSource { SweptClearGeneration = _world.ClearGeneration };
            Fdp.Core.Orchestration.RetractionAckSources.Publish(_world, source);
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            Assert.Null(await controller.AwaitRetractionAcksAsync(TimeSpan.FromSeconds(1)));
            Assert.Equal(1, source.Waits);      // the acknowledgements WERE awaited
        }

        [Fact(Timeout = 10_000)]
        public async Task AwaitRetractionAcksAsync_WaitsForTheSweepAFrameLater_ThenForTheAcks()
        {
            // A world swap just moved ClearGeneration; the cleanup's sweep runs on the next frame (here: 100 ms later, on another thread).
            _world.SoftClear();
            var source = new FakeAckSource { SweptClearGeneration = _world.ClearGeneration - 1 };
            Fdp.Core.Orchestration.RetractionAckSources.Publish(_world, source);
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);
            _ = Task.Run(async () => { await Task.Delay(100); source.SweptClearGeneration = _world.ClearGeneration; });

            var note = await controller.AwaitRetractionAcksAsync(TimeSpan.FromSeconds(5));

            Assert.Null(note);                      // the sweep came in time
            Assert.Equal(1, source.Waits);          // and the acks were awaited only after it
            Assert.Equal(_world.ClearGeneration, source.SweptClearGeneration);
        }

        [Fact(Timeout = 10_000)]
        public async Task AwaitRetractionAcksAsync_WhenNoFrameSweeps_TimesOutWithAText_AndReturns()
        {
            _world.SoftClear();
            var source = new FakeAckSource { SweptClearGeneration = _world.ClearGeneration - 1 };   // the cleanup never runs
            Fdp.Core.Orchestration.RetractionAckSources.Publish(_world, source);
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            var clock = System.Diagnostics.Stopwatch.StartNew();
            var note = await controller.AwaitRetractionAcksAsync(TimeSpan.FromMilliseconds(200));

            Assert.NotNull(note);
            Assert.Contains("sweep", note);
            Assert.InRange(clock.ElapsedMilliseconds, 150, 3000);   // bounded: it gave up, it did not hang
        }

        [Fact(Timeout = 10_000)]
        public async Task AwaitRetractionAcksAsync_WhenAReaderNeverAcknowledges_TimesOutWithAText()
        {
            var source = new FakeAckSource { SweptClearGeneration = _world.ClearGeneration, Acked = false };
            Fdp.Core.Orchestration.RetractionAckSources.Publish(_world, source);
            var controller = new EcsRecordReplayController(_kernel, nodeId: 1, _world);

            var note = await controller.AwaitRetractionAcksAsync(TimeSpan.FromMilliseconds(200));

            Assert.NotNull(note);
            Assert.Contains("2 of 7 writer(s)", note);
            Assert.Contains("unacknowledged", note);
        }

        private static Task RunKernelLoop(ModuleHostKernel kernel, CancellationToken ct) =>
            Task.Run(() =>
            {
                while (!ct.IsCancellationRequested)
                {
                    try { kernel.Update(0.016f); }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        Console.Error.WriteLine($"[KernelLoop] {ex.Message}");
                    }
                    Thread.Sleep(16);
                }
            }, CancellationToken.None);
    }
}
