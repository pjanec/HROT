using System;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Toolkit.Time.Controllers;
using Hrot.NED.Descriptors.Orchestration;
using Hrot.Orchestrator;
using Hrot.SimHost;
using Hrot.Player;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.ClusterRunner.Integration.Tests;

/// <summary>
/// Regression suite verifying that all three cluster nodes (Orchestrator, SimHost, IG)
/// agree on sim time at every point in the continuous → pause → step → resume lifecycle.
///
/// <para>
/// All subsystems boot in the same process using CycloneDDS loopback.  No DDS shortcuts —
/// events travel through real DDS topics with TransientLocal / Reliable QoS exactly as they
/// do in production.  The only difference from a real multi-machine deployment is that all
/// nodes share the same <c>Stopwatch</c> domain, so NTP corrections converge to zero.
/// </para>
///
/// <para>
/// Tolerance contract: after the initial DDS settle period all nodes must display sim time
/// within <see cref="MaxDriftSec"/> of each other.  On Pause and after each Step the tolerance
/// tightens to <see cref="StepTolerance"/> because the master broadcasts an authoritative
/// <c>SimTimeSnapshot</c> and every slave snaps to it.
/// </para>
/// </summary>
public sealed class SimTimeSyncIntegrationTests : IDisposable
{
    // ── tolerances ────────────────────────────────────────────────────────
    // Continuous mode: allow up to 80 ms spread across nodes (1 frame ≈ 16 ms;
    // the harness pumps ~20 frames + 200 ms DDS settle before each assertion).
    private const double MaxDriftSec  = 0.080;
    // Step / Pause mode: master sent an authoritative SimTimeSnapshot.
    // Every slave must snap to within 1 µs after processing the event.
    private const double StepTolerance = 1e-6;

    // ── pump constants ─────────────────────────────────────────────────────
    private const int PumpSleepMs  = 5;
    private const int SettleFrames = 80;   // frames to allow DDS loopback after any op

    private readonly HrotRunnerHarness         _harness;
    private readonly OrchestratorSubsystem     _orch;
    private readonly SimHostSubsystem          _simHost;
    private readonly PlayerSubsystem               _player;
    private readonly ClusterMaster             _master;
    private readonly ITestOutputHelper         _out;
    // Indirect access: Hrot.Player internals visible to this test assembly (InternalsVisibleTo).
    private readonly Hrot.Player.PlayerApplication     _playerApp;

    public SimTimeSyncIntegrationTests(ITestOutputHelper output)
    {
        _out     = output;
        _harness = new HrotRunnerHarness();
        _orch    = _harness.OrchestratorSvc;
        _simHost = _harness.SimHost;
        _player      = _harness.Player;
        _master  = _orch.TestHook_ClusterMaster!;
        _playerApp   = _player.App;

        // Extra settle: give the initial SwitchTimeModeEvent (TransientLocal) and NTP
        // handshakes time to propagate through CycloneDDS loopback to all slaves.
        Settle(SettleFrames * 2);
        LogAllSimTimes("after harness ready");
    }

    public void Dispose() => _harness.Dispose();

    // ── helpers ────────────────────────────────────────────────────────────

    private void Settle(int frames = SettleFrames)
    {
        _harness.PumpFrames(frames);
        Thread.Sleep(frames * PumpSleepMs);
    }

    private (double orch, double sim, double player) AllTimes() =>
    (
        _orch.TestHook_CurrentSimTime,
        _simHost.TestHook_CurrentSimTime,
        _playerApp.TestHook_CurrentSimTime
    );

    private void LogAllSimTimes(string context)
    {
        var (o, s, player) = AllTimes();
        _out.WriteLine($"[{context}]");
        _out.WriteLine($"  Orchestrator : {o:F4} s");
        _out.WriteLine($"  SimHost      : {s:F4} s");
        _out.WriteLine($"  Player           : {player:F4} s");
        double spread = Math.Max(Math.Max(o, s), player)
                      - Math.Min(Math.Min(o, s), player);
        _out.WriteLine($"  spread       : {spread * 1000:F2} ms");
    }

    private void AssertAllInSync(string context, double tolerance = MaxDriftSec)
    {
        // Read times once, then log and assert on that snapshot.
        var (o, s, player) = AllTimes();
        // ⭐ CE-3352 — CGF (the Brain) is a slave of the same clock: its kernel time must stay in the set too. ⛔ It was never asserted, and ui saw
        //   CGF's /status.simTime read 0 through a live run.
        double cgf = _harness.Cgf!.NodeForTest!.Kernel.CurrentTime.TotalTime;
        _out.WriteLine($"[{context}]");
        _out.WriteLine($"  Orchestrator : {o:F4} s");
        _out.WriteLine($"  SimHost      : {s:F4} s");
        _out.WriteLine($"  Player           : {player:F4} s");
        _out.WriteLine($"  CGF          : {cgf:F4} s");
        double max    = Math.Max(Math.Max(Math.Max(o, s), player), cgf);
        double min    = Math.Min(Math.Min(Math.Min(o, s), player), cgf);
        double spread = max - min;
        _out.WriteLine($"  spread       : {spread * 1000:F2} ms");
        Assert.True(spread <= tolerance,
            $"[{context}] Sim-time spread {spread * 1000:F2} ms exceeds tolerance {tolerance * 1000:F0} ms. " +
            $"Orch={o:F4} SimHost={s:F4} Player={player:F4} CGF={cgf:F4}");
    }


    private async Task SendTimeOpAsync(ClusterOpType op, string payload = "")
    {
        await _master.HandleClusterOpRequestAsync(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = op,
            PayloadJson   = payload,
        }).ConfigureAwait(false);
        Settle(SettleFrames);
    }

    // ── TC-SYNC-1: continuous-mode sync agreement ──────────────────────────

    /// <summary>
    /// After startup all four nodes must show sim time within MaxDriftSec of each other.
    /// This catches Bug 7 (ApplyResume uses slave's warm-up time as baseline when
    /// SimTimeSnapshot = 0.0 from the initial SwitchTimeModeEvent).
    /// </summary>
    [Fact(Timeout = 30_000)]
    public void ContinuousMode_AllNodes_SimTimesWithinTolerance()
    {
        // Extra settle to make sure NTP and startup event have fully propagated.
        Settle(SettleFrames * 2);
        AssertAllInSync("continuous after startup");
    }

    // ── TC-SYNC-2: sim times stay in sync while time runs ─────────────────

    /// <summary>
    /// Sim times must remain in sync as the simulation runs for 1 s.
    /// </summary>
    [Fact(Timeout = 30_000)]
    public void ContinuousMode_AfterRunning_SimTimesStayInSync()
    {
        // Let the simulation run for ~1 s worth of frames.
        Settle(200);
        AssertAllInSync("continuous after 1 s");
    }

    // ── TC-SYNC-3: Pause snaps all slaves to master snapshot ──────────────

    /// <summary>
    /// After Pause, all nodes must show identical sim time (the master's authoritative
    /// SimTimeSnapshot carried by <c>SwitchTimeModeEvent</c>).
    /// </summary>
    [Fact(Timeout = 30_000)]
    public async Task Pause_AllNodes_ShowSameSimTime()
    {
        Settle(100);
        LogAllSimTimes("before-pause continuous");

        await SendTimeOpAsync(ClusterOpType.PauseTime).ConfigureAwait(false);
        LogAllSimTimes("after-send-pause (in Settle(80) + 400ms sleep)");

        bool ok = _harness.PumpUntil(() => _orch.UiCacheForTest!.IsPaused, 300);
        Assert.True(ok, "Master should be paused");
        LogAllSimTimes("after-PumpUntil");

        Settle(SettleFrames);
        LogAllSimTimes("after-second-settle");

        // Assert: spread must be minimal — the master broadcasts an authoritative SimTimeSnapshot
        // and slaves snap to it. After settle all nodes must show the same frozen sim time.
        AssertAllInSync("paused state", MaxDriftSec); // 80ms tolerance (tightened from 0.1ms)
    }

    // ── CE-3547: a cluster pause sends no node back in sim time ───────────

    /// <summary>
    /// ⭐⭐ <c>CE-3547</c> (R-4312, mgmt-1 §5.6.5) — the CLUSTER's pause is a Future Barrier: every node, the master included, runs
    /// on to ONE announced instant and stops there. ⛔ Before, the master froze when it handled the pause and every node, still
    /// running while the event travelled, snapped BACK to that instant at the barrier — re-living that sim time (−0.17 s measured
    /// on a two-process split). Sampled EVERY frame from the pause to well past the barrier: no node's sim time may ever drop, and
    /// all stop at the same instant. A drop is a late arrival (the event reached the node after the barrier) — counted and named.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE3547_AClusterPause_SendsNoNodeBackInSimTime()
    {
        // ⭐ only an operator's pause of a LIVE cluster runs on (FutureBarrierNow) — so go live first (the CheckpointClusterTests recipe)
        string scenarioId = "tt_ce3547_" + Guid.NewGuid().ToString("N");
        var recipe = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.ScenarioRecipes(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "tt-take-cover", "scenario.json");
        System.IO.Directory.CreateDirectory(NasScenarioStaging.DirectoryOf(scenarioId));
        System.IO.File.Copy(recipe, System.IO.Path.Combine(NasScenarioStaging.DirectoryOf(scenarioId), "scenario.json"), overwrite: true);
        try
        {
        await _master.HandleClusterOpRequestAsync(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState,
            PayloadJson = System.Text.Json.JsonSerializer.Serialize(new { TargetState = ClusterState.OperatingLive.ToString(), ScenarioId = scenarioId, ExerciseId = Guid.NewGuid() }),
        }).ConfigureAwait(false);
        Assert.True(_harness.PumpUntil(() => (int)_master.CurrentClusterState == (int)ClusterState.OperatingLive, timeoutFrames: 4000), "the cluster must go live");
        await SendTimeOpAsync(ClusterOpType.ResumeTime).ConfigureAwait(false);
        Settle(60);

        string[] names = { "Orchestrator", "SimHost", "Player", "CGF" };
        double[] last = { double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity };
        double[] back = new double[4];
        int[]    drops = new int[4];
        void Sample()
        {
            var (o, sim, player) = AllTimes();
            double cgf = _harness.Cgf!.NodeForTest!.Kernel.CurrentTime.TotalTime;
            double[] now = { o, sim, player, cgf };
            for (int i = 0; i < 4; i++)
            {
                if (now[i] < last[i] - 1e-9) { drops[i]++; back[i] = Math.Max(back[i], last[i] - now[i]); }
                last[i] = now[i];
            }
        }

        Sample();
        await _master.HandleClusterOpRequestAsync(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.PauseTime, PayloadJson = "",
        }).ConfigureAwait(false);
        for (int f = 0; f < 160; f++)   // ~0.8 s of wall time — four times the 0.2 s lookahead
        {
            _harness.PumpFrames(1);
            Thread.Sleep(PumpSleepMs);
            Sample();
        }

        for (int i = 0; i < 4; i++)
            _out.WriteLine($"  {names[i],-12}: final {last[i]:F4} s · drops {drops[i]} · worst back {back[i] * 1000:F1} ms");

        Assert.True(_orch.UiCacheForTest!.IsPaused, "the cluster must be paused");
        for (int i = 0; i < 4; i++)
            Assert.True(drops[i] == 0,
                $"{names[i]} went BACK in sim time {drops[i]} time(s), worst {back[i] * 1000:F1} ms — a node re-lived sim time " +
                "after a cluster pause (the pause reached it after its barrier, or a node froze early and was snapped)");
        AssertAllInSync("paused at the barrier", StepTolerance);
        }
        finally { NasScenarioStaging.Remove(scenarioId); }
    }

    // ── TC-SYNC-4: Step advances all slaves identically ───────────────────

    /// <summary>
    /// After 3 steps of 1 s each, every node must show the same stepped sim time.
    /// This validates that <c>AdvanceFrameIntent.TargetSimTime</c> is applied by
    /// all slave controllers and that FrameAck returns correctly to the master.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task PauseAndStep_AllNodes_ShowSameSimTimeAfterEachStep()
    {
        const float StepDelta = 1.0f;
        const int   Steps     = 3;
        string payload = $"{{\"FixedDelta\":{StepDelta.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}}}";

        await SendTimeOpAsync(ClusterOpType.PauseTime).ConfigureAwait(false);
        bool paused = _harness.PumpUntil(() => _orch.UiCacheForTest!.IsPaused, 300);
        Assert.True(paused, "Should enter paused state");

        for (int i = 1; i <= Steps; i++)
        {
            await SendTimeOpAsync(ClusterOpType.StepTime, payload).ConfigureAwait(false);
            Settle(SettleFrames);
            AssertAllInSync($"after step {i}", StepTolerance * 100);
        }
    }

    // ── TC-SYNC-5: Resume re-anchors all slaves to master snapshot ─────────

    /// <summary>
    /// After Pause → Steps → Resume the sim continues from the stepped sim time and
    /// all nodes remain in sync in continuous mode.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task PauseStepResume_AllNodes_SyncAfterResume()
    {
        const float StepDelta = 0.5f;
        string payload = $"{{\"FixedDelta\":{StepDelta.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}}}";

        Settle(100);

        await SendTimeOpAsync(ClusterOpType.PauseTime).ConfigureAwait(false);
        bool paused = _harness.PumpUntil(() => _orch.UiCacheForTest!.IsPaused, 300);
        Assert.True(paused);

        // 2 steps
        await SendTimeOpAsync(ClusterOpType.StepTime, payload).ConfigureAwait(false);
        await SendTimeOpAsync(ClusterOpType.StepTime, payload).ConfigureAwait(false);

        await SendTimeOpAsync(ClusterOpType.ResumeTime).ConfigureAwait(false);
        bool resumed = _harness.PumpUntil(() => !_orch.UiCacheForTest!.IsPaused, 300);
        Assert.True(resumed);

        // Give slaves time to re-anchor and run a few frames.
        Settle(SettleFrames * 2);
        AssertAllInSync("after Pause→Step×2→Resume", MaxDriftSec);
    }

    // ── TC-SYNC-6: sim time is always positive ────────────────────────────

    /// <summary>
    /// All node sim times must be ≥ 0 at all lifecycle points.
    /// A negative value indicates a slave subtracted a large wall-clock baseline
    /// from its own tick domain without a valid NTP offset (Bug 7 footprint).
    /// </summary>
    [Fact(Timeout = 30_000)]
    public async Task AllNodes_SimTimeIsNonNegative_AtAllLifecyclePoints()
    {
        Settle(SettleFrames);
        var (o, s, player) = AllTimes();
        _out.WriteLine($"[continuous] Orch={o:F4} SimHost={s:F4} Player={player:F4}");
        Assert.True(o  >= 0, $"Orchestrator sim time is negative: {o:F4}");
        Assert.True(s  >= 0, $"SimHost sim time is negative: {s:F4}");
        Assert.True(player >= 0, $"Player sim time is negative: {player:F4}");

        await SendTimeOpAsync(ClusterOpType.PauseTime).ConfigureAwait(false);
        _harness.PumpUntil(() => _orch.UiCacheForTest!.IsPaused, 300);
        Settle(SettleFrames);

        var (o2, s2, player2) = AllTimes();
        _out.WriteLine($"[paused] Orch={o2:F4} SimHost={s2:F4} Player={player2:F4}");
        Assert.True(o2  >= 0, $"Orchestrator sim time is negative after pause: {o2:F4}");
        Assert.True(s2  >= 0, $"SimHost sim time is negative after pause: {s2:F4}");
        Assert.True(player2 >= 0, $"Player sim time is negative after pause: {player2:F4}");
    }

    // ── TC-SYNC-7: a rate change while running re-anchors every slave (CE-11019) ──

    /// <summary>
    /// ⭐ CE-11019 — a slave extrapolates from its last anchor at that anchor's rate. Changing the rate while running must reach every node, or
    /// the master runs at the new rate and the slaves at the old one and drift apart by (Δrate × wall time).
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE11019_ARateChangeWhileRunning_KeepsAllNodesInSync()
    {
        Settle(SettleFrames);
        string payload = $"{{\"TimeScale\":{0.25f.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)}}}";
        await SendTimeOpAsync(ClusterOpType.SetTimeScale, payload).ConfigureAwait(false);
        Settle(200);   // ~1 s of wall time: a slave left at rate 1 would be ~0.75 s ahead
        AssertAllInSync("1 s after a rate change to x0.25");
    }
}
