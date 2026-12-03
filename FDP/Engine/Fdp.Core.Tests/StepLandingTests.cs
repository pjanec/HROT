using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Core.Jobs;
using Xunit;

namespace Fdp.Core.Tests;

/// <summary>
/// ⭐ CE-4794 (DESIGN_Time_Architecture.md §17.y.1) — the ONE landing rule for a result made off the frame: Deterministic ⇒ a paused frame lands it only when it
/// is complete, the first advancing frame after its submit frame WAITS for it; Throughput ⇒ only when complete.
/// </summary>
[Collection("FdpWorkerPool")]   // ParallelEntities.Mode is process-wide
public class StepLandingTests
{
    private static EntityRepository WorldAt(long frame, float dt)
    {
        var w = new EntityRepository();
        w.SetSingletonUnmanaged(new GlobalTime { FrameNumber = frame, DeltaTime = dt, TotalTime = frame * 0.0167 });
        return w;
    }

    [Fact]
    public void Deterministic_TheFirstStepAfterTheSubmit_WaitsForTheResult()
    {
        try
        {
            ParallelEntities.Mode = SimulationMode.Deterministic;
            var gate = new ManualResetEventSlim(false);
            var task = Task.Run(() => { gate.Wait(); return 7; });
            using var paused = WorldAt(11, 0f);
            using var sameFrame = WorldAt(10, 0.0167f);
            Assert.False(StepLanding.MayLand(task, 10, paused));      // a paused frame: only when complete
            Assert.False(StepLanding.MayLand(task, 10, sameFrame));   // the submit frame itself never lands it
            using var step = WorldAt(11, 0.0167f);
            ThreadPool.QueueUserWorkItem(_ => { Thread.Sleep(50); gate.Set(); });
            Assert.True(StepLanding.MayLand(task, 10, step));         // the next step: waited for
            Assert.True(task.IsCompleted);
        }
        finally { ParallelEntities.Mode = SimulationMode.Deterministic; }
    }

    [Fact]
    public void Throughput_LandsOnlyWhenComplete_NeverWaits()
    {
        try
        {
            ParallelEntities.Mode = SimulationMode.Throughput;
            var gate = new ManualResetEventSlim(false);
            var task = Task.Run(() => gate.Wait());
            using var step = WorldAt(11, 0.0167f);
            Assert.False(StepLanding.MayLand(task, 10, step));
            gate.Set(); task.Wait();
            Assert.True(StepLanding.MayLand(task, 10, step));
        }
        finally { ParallelEntities.Mode = SimulationMode.Deterministic; }
    }

    [Fact]
    public void APausedFrame_LandsACompleteResult_AndAFaultLandsAsSuch()
    {
        try
        {
            ParallelEntities.Mode = SimulationMode.Deterministic;
            using var paused = WorldAt(50, 0f);
            Assert.True(StepLanding.MayLand(Task.CompletedTask, 49, paused));   // a load before step 1 still lands (R-243)
            var faulted = Task.Run(() => throw new System.InvalidOperationException("x"));
            using var step = WorldAt(51, 0.0167f);
            Assert.True(StepLanding.MayLand(faulted, 50, step));
            Assert.True(faulted.IsFaulted);
            Assert.Equal(-1, StepLanding.FrameOf(null));
            Assert.Equal(51, StepLanding.FrameOf(step));
        }
        finally { ParallelEntities.Mode = SimulationMode.Deterministic; }
    }
}
