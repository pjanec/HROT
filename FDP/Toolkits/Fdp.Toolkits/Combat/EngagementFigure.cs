using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ §24 EO-3…EO-5 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md) — one ROW per figure of a trainee's lane, on an entity of its OWN (untagged), so it OUTLIVES the figure and the course: a course stop closes, then REMOVES its tagged
    /// entities (EP-21 / EP-22) and the debrief opens after that. Everything an engagement indicator or card needs about a man that the shot records do not carry is here: who he was (<see cref="Name"/>, the name the scenario's units use), whose lane
    /// (<see cref="Site"/>), whether he is a no-shoot figure (<see cref="NoShoot"/>, <see cref="Engagement.IsNoShoot"/> read while he lived), when the lane's trainee first saw him (<see cref="FirstSeenAt"/>) and when he stopped being a fighter
    /// (<see cref="DownAt"/>). Hits and rounds are NOT stored: they are counted from the <see cref="AimedShot"/> records whose <c>Target</c> is <see cref="Figure"/> (an <c>Entity</c> keeps its generation, so a dead id cannot alias). Written ONLY by
    /// <see cref="Systems.EngagementFigureSystem"/>. Unmanaged, recorded, never saved into a scenario. Replaces E-2's <c>FigureExposure</c> (id 105, RETIRED — never reuse it).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EngagementFigure)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EngagementFigure
    {
        /// <summary><see cref="FirstSeenAt"/> / <see cref="DownAt"/> when it has not happened (never seen / still up).</summary>
        public const double None = -1d;

        /// <summary>The figure (it may be gone: a row whose figure is dead and has no <see cref="DownAt"/> was REMOVED, not downed).</summary>
        public Entity Figure;
        /// <summary>His <c>EntityInfo.Name</c> (the name a scenario's checks use), truncated to 32 bytes.</summary>
        public FixedString32 Name;
        /// <summary>The network id of the training site (lane) he is a figure of.</summary>
        public int Site;
        /// <summary>1 = a no-shoot figure (a civilian), decided once when the row was made.</summary>
        public byte NoShoot;
        /// <summary>The sim time the lane's trainee first SAW him (<c>SightNow.Sees</c>, E-2's rule), <see cref="None"/> = never.</summary>
        public SimInstant FirstSeenAt;
        /// <summary>The sim time he stopped being a fighter (<c>!Injury.IsInTheFight</c>: the time of the change, <c>Health.StateSince</c>), <see cref="None"/> = still up.</summary>
        public SimInstant DownAt;

        /// <summary>⭐ §25 BR-7 (CE-4809; ui's run-scope NOTE) — the RUN the figure was met in: the <c>EpisodeId</c> of his <c>EpisodeTag</c>, stamped when the row is made (<see cref="EpisodeId.Empty"/> = a figure of a plain scenario). A site spans every course run on it
        /// (a second course on the same lane meets the first course's rows), so the measures and the card take only the rows of THEIR OWN run. ⛔ A time filter is not enough: a figure never seen in this run is still one of its enemies.</summary>
        public EpisodeId Episode;

        /// <summary>⭐ §25 BR-1 / BR-5 (CE-3519) — where the row was MADE: 0 = on this node; otherwise the sending Muscle's node id and the row's key there (<see cref="RowSeq"/>) — a COPY the brain's ingress built. A copy is never sent on again.</summary>
        public int OriginNode, RowSeq;

        /// <summary>⭐ §25 BR-4 (CE-3519) — on a COPY: the figure's ORIGIN network id, kept even when the figure does not resolve on the brain (<see cref="Figure"/> is then <c>Entity.Null</c>); the records of a copy name the same id (<c>AimedShot.TargetNet</c>). 0 on a row made here.</summary>
        public int FigureNet;

        public readonly bool Seen => FirstSeenAt.Seconds >= 0d;
        public readonly bool Down => DownAt.Seconds >= 0d;
    }
}

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ §24 EO-3…EO-5 — the ONE writer of <see cref="EngagementFigure"/>: serial, in the BRAIN's Simulation (⭐ CE-3533, §26 D-1: <c>CgfLogicPack</c>, after the sensors — training logic never runs on the muscle). For each trainee man (<c>TraineeOf</c>) it meets the figures of his lane
    /// (<see cref="Engagement.Figures(EntityRepository, int, Entity, List{Entity}, bool)"/>): the FIRST tick a figure is met a row is created (name, site, <c>NoShoot</c>) — LIVE, so it exists long before any close and cannot race the removal — and
    /// stamped on the same tick if he is already seen; after that, each tick, the row gets <c>FirstSeenAt</c> the first tick the trainee sees him (<see cref="SightNow.Sees"/>; no sight model ⇒ from his first tick) and <c>DownAt</c> the first
    /// tick he is alive and no longer a fighter. A trainee's own men and the men of his own SIDE get no row (they are no one's target). 0 B in a steady tick: cached queries, reused buffers, no LINQ. Does nothing while a replay is shown.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class EngagementFigureSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;

        /// <param name="gateOnAuthority">⭐ CE-3533 — the brain pack's one execution gate: when set, only the node owning a trainee makes and stamps his rows.</param>
        public EngagementFigureSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        private readonly List<Entity> _figures = new();      // grown, never shrunk
        private readonly List<Entity> _trainees = new();
        private readonly List<int> _traineeSites = new();
        private readonly List<Entity> _newFigures = new();
        private readonly List<Entity> _newTrainees = new();
        private readonly HashSet<Entity> _known = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _traineeQuery, _rowQuery;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<EngagementFigure>() || !repo.IsComponentTypeRegistered<Hrot.Common.TraineeOf>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _traineeQuery is null || _rowQuery is null)
            {
                _queryWorld = repo;
                _traineeQuery = repo.Query().With<Hrot.Common.TraineeOf>().With<SimTransform>().Build();
                _rowQuery = repo.Query().With<EngagementFigure>().Build();
            }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;

            _trainees.Clear(); _traineeSites.Clear();
            foreach (var trainee in _traineeQuery)
                if (repo.IsAlive(trainee) && (!_gateOnAuthority || Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, trainee))) { _trainees.Add(trainee); _traineeSites.Add(repo.GetComponentRO<Hrot.Common.TraineeOf>(trainee).Site.NetworkId); }
            if (_trainees.Count == 0) return;

            // ── 1) who already has a row ───────────────────────────────────────────────────────────────────────────────────────────────────
            _known.Clear();
            foreach (var row in _rowQuery) _known.Add(repo.GetComponentRO<EngagementFigure>(row).Figure);

            // ── 2) meet the lane's figures: a row for each new one ────────────────────────────────────────────────────────────────────────────
            _newFigures.Clear(); _newTrainees.Clear();
            for (int t = 0; t < _trainees.Count; t++)
            {
                var trainee = _trainees[t];
                if (Engagement.Figures(repo, _traineeSites[t], trainee, _figures) == 0) continue;
                for (int i = 0; i < _figures.Count; i++)
                {
                    var f = _figures[i];
                    if (repo.HasComponent<Hrot.Common.TraineeOf>(f) || _known.Contains(f) || SameSide(repo, trainee, f)) continue;   // his own men and side are no one's target; one row per figure
                    _known.Add(f); _newFigures.Add(f); _newTrainees.Add(trainee);
                }
            }
            for (int i = 0; i < _newFigures.Count; i++)
            {
                var f = _newFigures[i]; var trainee = _newTrainees[i];
                var row = new EngagementFigure
                {
                    Figure = f, Site = SiteOf(repo, trainee), NoShoot = Engagement.IsNoShoot(repo, f) ? (byte)1 : (byte)0,
                    FirstSeenAt = (SimInstant)(SightNow.Sees(repo, trainee, f) ? now : EngagementFigure.None), DownAt = (SimInstant)EngagementFigure.None,
                };
                if (repo.IsComponentTypeRegistered<EpisodeTag>() && repo.HasComponent<EpisodeTag>(f)) row.Episode = repo.GetComponentRO<EpisodeTag>(f).EpisodeId;   // §25 BR-7: the run he was met in
                if (repo.HasComponent<EntityInfo>(f)) row.Name = new FixedString32(repo.GetComponentRO<EntityInfo>(f).Name.ToString());
                var e = repo.CreateEntity();
                repo.AddComponent(e, row);   // an entity of its own, untagged: the course's removal does not reach it
            }

            // ── 3) stamp: seen, down — each once ───────────────────────────────────────────────────────────────────────────────────────────
            foreach (var rowEntity in _rowQuery)
            {
                ref var r = ref repo.GetComponentRW<EngagementFigure>(rowEntity);
                if (r.Figure.IsNull || !repo.IsAlive(r.Figure)) continue;   // gone: a row with no DownAt was removed, not downed
                if (!r.Seen)
                    for (int t = 0; t < _trainees.Count; t++)
                        if (_traineeSites[t] == r.Site && SightNow.Sees(repo, _trainees[t], r.Figure)) { r.FirstSeenAt = (SimInstant)now; break; }
                if (!r.Down && !Injury.IsInTheFight(repo, r.Figure))
                {
                    double since = repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(r.Figure) ? repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(r.Figure).StateSince : 0d;
                    r.DownAt = (SimInstant)(since > 0d && since <= now ? since : now);   // the time of the change (Health.StateSince), not of its being noticed — E-2's rule
                }
            }
        }

        private static int SiteOf(EntityRepository repo, Entity trainee) => repo.GetComponentRO<Hrot.Common.TraineeOf>(trainee).Site.NetworkId;

        private static bool SameSide(EntityRepository repo, Entity trainee, Entity f)
            => repo.HasComponent<EntityInfo>(trainee) && repo.HasComponent<EntityInfo>(f) && repo.GetComponentRO<EntityInfo>(trainee).ForceId == repo.GetComponentRO<EntityInfo>(f).ForceId;
    }
}
