using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Behavior.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3565</c> (restore design §1n) — <b>the run-token counter's world copy, kept on EVERY frame</b> (the shared resume protocol,
    /// <see cref="Fdp.Toolkit.Replay.ResumableCounter{TMark}"/>, CE-3337), just before <see cref="BehaviorIngressSystem"/> mints. ⭐ Its own system
    /// because the ingress runs only when time advances: 🔴 measured, a dry run captured at Play — after a paused Edit, no step since the load — held
    /// NO <see cref="RunTokenMark"/>, so its exit had nothing to resume from and the second Play numbered its runs on from the abandoned future's
    /// (+15 on every unit's SOP token). The navigation handles' twin (<c>TrajectoryRestoreSystem</c>) already ticks every frame.
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.EveryFrame)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class RunTokenMarkSystem : IEcsModuleSystem
    {
        [Fdp.Core.ProtocolCache("protocol — the world carries a recorded copy and the counter RESUMES from it on a restore's first step (CE-3318/CE-3337, restore design §1m); that resume IS the re-derive")]
        private readonly Fdp.Toolkit.Replay.ResumableCounter<RunTokenMark> _runTokens = new(
            () => RunTokens.Last, RunTokens.ResumeAt, m => (m.Last, m.At), (last, at) => new RunTokenMark { Last = last, At = (SimInstant)at });

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is EntityRepository repo) _runTokens.Step(repo, deltaTime);
        }
    }
}
