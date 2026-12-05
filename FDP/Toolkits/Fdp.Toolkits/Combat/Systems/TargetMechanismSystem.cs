using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐ B-4 (CE-4802; docs/designs/training/DESIGN_Marksmanship_Training.md §17, B4-2) — the ONE writer of a pop-up target's state: serial, in the combat module's PostSimulation right after
    /// <see cref="AimedShotSystem"/> (so a record sees the state the shooter saw). Raises exposure i at <c>Rise[i]</c> (sim seconds from the mechanism's first tick; instant — the raise animation is ui's), lowers it when a
    /// <see cref="DetonationNotification"/> strikes it (<c>FallsWhenHit</c>, reason Hit) or when its <c>Hold[i]</c> is over (reason Timeout). <c>UpSince</c> and <c>Exposure</c> record the exposure. Does nothing while a replay is shown
    /// (<c>ReplayState.IsActive</c>: the recording owns the world). A world with no mechanism costs nothing (one cached query, no allocation per frame).
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class TargetMechanismSystem : IEcsModuleSystem
    {
        private EntityRepository? _queryRepo;
        private EntityQuery _query = null!;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<TargetMechanism>()) return;
            if (!ReferenceEquals(_queryRepo, repo)) { _query = repo.Query().With<TargetMechanism>().Build(); _queryRepo = repo; }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            var strikes = repo.Bus.IsRegistered<DetonationNotification>() ? repo.ReadEvents<DetonationNotification>() : default;
            foreach (var e in _query)
            {
                ref readonly var m = ref repo.GetComponentRO<TargetMechanism>(e);
                if (m.Kind != TargetMechanism.PopUp) continue;
                if (m.Armed == 0) { ref var a = ref repo.GetComponentRW<TargetMechanism>(e); a.Armed = 1; a.Origin = now; continue; }
                bool up = m.Up != 0;
                byte reason = 0;
                if (up)
                {
                    if (m.FallsWhenHit != 0)
                        for (int i = 0; i < strikes.Length; i++)
                            if (strikes[i].Target == e) { reason = TargetMechanism.DownByHit; break; }
                    if (reason == 0 && m.Exposure > 0 && m.Exposure <= TargetMechanism.MaxExposures && now - m.UpSince >= m.Hold[(int)m.Exposure - 1] - 1e-9) reason = TargetMechanism.DownByTimeout;
                    if (reason != 0) { ref var w = ref repo.GetComponentRW<TargetMechanism>(e); w.Up = 0; w.DownReason = reason; w.DownAt = now; }
                }
                else if (m.Exposure < m.Count && m.Exposure < TargetMechanism.MaxExposures && now - m.Origin >= m.Rise[(int)m.Exposure] - 1e-9)
                {
                    ref var w = ref repo.GetComponentRW<TargetMechanism>(e);
                    w.Up = 1; w.UpSince = now; w.DownAt = 0d; w.Exposure++; w.DownReason = TargetMechanism.NoReason;
                }
            }
        }
    }
}
