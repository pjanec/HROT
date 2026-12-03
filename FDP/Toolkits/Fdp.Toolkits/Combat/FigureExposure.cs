using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ E-2 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md §23 EE-1 / EE-2) — when a figure was first SEEN by the trainee of his lane: stamped ONCE by <see cref="Systems.FigureExposureSystem"/> on the first
    /// tick <c>SightNow.Sees(trainee, figure)</c> holds (the AI's own sight rule; a trainee with no sight model sees him from his first tick), never again. The component's PRESENCE is "seen"; a figure with none was never seen.
    /// The ONE value <c>TimeToFirstHit</c>, <c>ExposureTime</c> and the debrief card's "exposed at" read. Unmanaged, recorded, never saved into a scenario.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.FigureExposure)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct FigureExposure
    {
        /// <summary>The sim time (s) the trainee first saw him.</summary>
        public SimInstant FirstSeenAt;
    }
}

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ E-2 (§23 EE-1) — the ONE writer of <see cref="FigureExposure"/>: serial, in the combat module's PostSimulation (after the sensors have run). For each trainee man (<c>TraineeOf</c>) it walks the figures of HIS lane
    /// (<see cref="Engagement.Figures(EntityRepository, int, Entity, List{Entity}, bool)"/> at his site) and stamps every one not yet stamped that he now sees (<see cref="SightNow.Sees"/>). A tick with no trainee, or no
    /// unseen figure, costs the cached queries only: 0 B, no LINQ. Does nothing while a replay is shown.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class FigureExposureSystem : IEcsModuleSystem
    {
        private readonly List<Entity> _figures = new();   // grown, never shrunk
        private EntityRepository? _queryWorld;
        private EntityQuery? _trainees;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FigureExposure>() || !repo.IsComponentTypeRegistered<Hrot.Common.TraineeOf>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _trainees is null) { _queryWorld = repo; _trainees = repo.Query().With<Hrot.Common.TraineeOf>().With<SimTransform>().Build(); }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            foreach (var trainee in _trainees)
            {
                if (!repo.IsAlive(trainee)) continue;
                int site = repo.GetComponentRO<Hrot.Common.TraineeOf>(trainee).Site.NetworkId;
                if (Engagement.Figures(repo, site, trainee, _figures) == 0) continue;
                for (int i = 0; i < _figures.Count; i++)
                {
                    var f = _figures[i];
                    if (repo.HasComponent<FigureExposure>(f) || repo.HasComponent<Hrot.Common.TraineeOf>(f)) continue;   // stamped once; a trainee is no one's target
                    if (SightNow.Sees(repo, trainee, f)) repo.AddComponent(f, new FigureExposure { FirstSeenAt = (SimInstant)now });   // added WITH its final value
                }
            }
        }
    }
}
