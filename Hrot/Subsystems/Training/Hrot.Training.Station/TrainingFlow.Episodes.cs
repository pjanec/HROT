using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Brains.Objectives;
using Hrot.Gameplay;
using Hrot.Training;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.UI.Common.Rules;

namespace Hrot.Training.Station
{
    /// <summary>⭐ CE-4776 (§43 OS-3 / OS-6) — one episode attempt of the man on the site, as the flow shows it: the episode, its run, its attempt, where it stands, how it ended, and (CE-4746) the member instance it is bound to.</summary>
    public sealed record TrainingEpisodeInfo(Guid EpisodeId, string Course, string RunId, string AttemptId, string Phase, bool Recorded, string Outcome, double Score, int InstanceNet = 0, int Lives = 1, bool Died = false, int ManNet = 0, double SimStart = 0d);

    /// <summary>
    /// ⭐⭐⭐ CE-4776 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §43 OS-3, OS-5, OS-6) — the flow's EPISODE path. A check-in whose spawn point has a site spawns his man ONCE and the flow stays
    /// <see cref="TrainingFlowState.OnSite"/>; it watches for MEMBER instances of HIS man (an episode-tagged <c>MacroInstance</c> whose <c>subject</c> arg is his guid — what a course's <c>MemberEvaluation</c>
    /// with <c>members: "site"</c> inserts) and gives each one attempt: <c>StartAttempt(EpisodeRunStamp epi-…)</c> when it appears · <c>Preview</c> then <c>RecordAttempt</c> (with the host run's recording window)
    /// when its <see cref="EvaluationClose"/> reaches Ended. A SET of attempts runs at once (OS-6: two overlapping courses = two attempts). The scenario path (<see cref="TrainingFlowState.Running"/>) is untouched.
    /// ⛔ Read-only on the world: the close of a member that LEFT is the deploy server's (the check-out path, "left"), never written from here.
    /// </summary>
    public sealed partial class TrainingFlow
    {
        /// <summary>⭐ CE-4744 — how long after a course starts a trainee still counts as there from its start (the census tick + the expansion).</summary>
        public const double LateJoinSeconds = 1.0;

        private enum EpPhase { Running, Judged, Recording, Done }

        private sealed class EpisodeAttempt
        {
            public int InstanceNet, ManNet, Lives = 1; public bool Died; public Guid EpisodeId; public string Course = "", MemberMacro = "", RunId = "", AttemptId = "";
            public RunStamp Stamp = null!; public StepRef? Step; public bool StartAsked, Started, Recorded, PreviewAsked, PreviewDone;
            public double SimStart; public DateTime StartedUtc; public EpPhase Phase;
            public AttemptDraft? Draft, Provisional; public double? JoinedAt;   // ⭐ CE-4744: set when he joined a course that was already running
            public string Outcome = ""; public double Score;
            /// <summary>⭐ CE-4746 B-2 — the world moved (a restore / a review's return) while this attempt ran: its member instance may be gone until the census serves him again.</summary>
            public bool WorldMoved; public double DetachedAtSim = -1d;
            /// <summary>⭐ CE-4746 B-2 / L-1 — the exercise this attempt ran in (a Done attempt of ANOTHER exercise is not re-bound: a world restored into a new exercise opens a new attempt).</summary>
            public Guid ExerciseId;
        }

        private readonly List<EpisodeAttempt> _episodes = new();
        private readonly HashSet<int> _instancesSeen = new();   // every episode-tagged instance looked at (mine or not): parsed once
        private EntityQuery? _epQuery; private bool _epHave; private EntityRepository? _epWorld; private string _manSubject = "";
        private int _siteNet;
        private int _worldEpoch;                  // ⭐ CE-4746 B-2 — WorldEpoch.Moved's memory (the CE-4772 shape)
        private Guid _seenExercise;               // the exercise the instances above were seen in (a restore into a NEW exercise is L-1: a Done attempt is re-opened as a new attempt)

        /// <summary>The site the man was spawned at (the spawn point's <c>SpawnArea.Site</c> network id); 0 = the scenario path.</summary>
        public int SiteNetId => _siteNet;
        /// <summary>⭐ CE-6512 — the network id of the spawn POINT his man was made at (the lane's point the reset puts him back on); 0 before the spawn.</summary>
        public int PointNetId => _pointNet;

        /// <summary>The attempts of this check-in on the site, running and finished (the finished stay for the debrief until the next one starts).</summary>
        public IReadOnlyList<TrainingEpisodeInfo> Episodes
        {
            get
            {
                var list = new List<TrainingEpisodeInfo>(_episodes.Count);
                foreach (var e in _episodes) list.Add(InfoOf(e));
                return list;
            }
        }

        /// <summary>
        /// ⭐ CE-2515 C (drone §9.10 DC-5) — the malfunction KINDS that STARTED on this episode's drone during the attempt: the drone's own <c>Malfunctions</c> rows (kept after they end, capacity 8) with <c>StartedAt</c> at or after the attempt's
        /// start, named by <see cref="Fdp.Toolkit.Malfunctions.MalfunctionKinds"/>. Read where the draft is built — the course is still standing then (a stop that judges removes nothing); an attempt whose course is already GONE reads empty
        /// (it was aborted: it counts nowhere). The drone is found by the episode's tag (a course has one drone per trainee's kit; a shared course would list every drone's kinds).
        /// </summary>
        private static string[] MalfunctionsMet(EntityRepository world, EpisodeAttempt ep)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Malfunctions.Malfunctions>() || !world.IsComponentTypeRegistered<EpisodeTag>()) return Array.Empty<string>();
            SortedSet<string>? kinds = null;
            foreach (var e in world.Query().With<Fdp.Toolkit.Malfunctions.Malfunctions>().With<EpisodeTag>().Build())
            {
                if ((Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId != ep.EpisodeId) continue;
                ref readonly var reg = ref world.GetComponentRO<Fdp.Toolkit.Malfunctions.Malfunctions>(e);
                for (int i = 0; i < reg.Count && i < Fdp.Toolkit.Malfunctions.Malfunctions.Capacity; i++)
                {
                    var row = reg.Rows[i];
                    if (row.Kind != 0 && row.StartedAt >= ep.SimStart) (kinds ??= new SortedSet<string>(StringComparer.Ordinal)).Add(Fdp.Toolkit.Malfunctions.MalfunctionKinds.NameOf(row.Kind));
                }
            }
            return kinds is null ? Array.Empty<string>() : System.Linq.Enumerable.ToArray(kinds);
        }

        /// <summary>The attempt that finished last — the episode debrief (a view, cleared by <see cref="CloseDebrief"/>); null = none shown.</summary>
        public TrainingEpisodeInfo? EpisodeDebrief { get; private set; }

        /// <summary>The preview the service gave for the last finished episode attempt (the debrief's "what this did to my progress"); null = none.</summary>
        public AttemptPreview? EpisodePreview { get; private set; }

        /// <summary>How many episode attempts have been started on this check-in (running ones, done ones, free ones): a rail's counter.</summary>
        public int EpisodesSeen { get; private set; }

        private static TrainingEpisodeInfo InfoOf(EpisodeAttempt e) =>
            new(e.EpisodeId, e.Course, e.RunId, e.AttemptId, e.Phase.ToString(), e.Recorded, e.Outcome, e.Score, e.InstanceNet, e.Lives, e.Died, e.ManNet, e.SimStart);

        private void ResetEpisodes()
        {
            _episodes.Clear(); _instancesSeen.Clear(); _epHave = false; _epWorld = null; _manSubject = ""; _seenExercise = Guid.Empty;
            EpisodeDebrief = null; EpisodePreview = null; EpisodesSeen = 0; _siteNet = 0;
        }

        // ═══════════════════════════════════════════ the frame ══════════════════════════════════════════════════

        private void TickOnSite()
        {
            if (WatchHisLife()) return;   // the flow left the site to get him a new man
            var world = _env.World();
            if (world is null || !world.IsComponentTypeRegistered<EpisodeTag>()) return;   // OnSite waits, episode or none (the refusal after the end reads ExerciseResult only)
            if (_manSubject.Length == 0) _manSubject = ManSubject(world);
            if (_seenExercise == Guid.Empty) _seenExercise = _env.ExerciseId();
            bool moved = Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(world, ref _worldEpoch) && OnWorldMoved();
            if (_manSubject.Length > 0) ScanForEpisodes(world);
            if (moved) for (int i = 0; i < _episodes.Count; i++) if (_episodes[i].Phase != EpPhase.Running) _episodes[i].WorldMoved = false;   // a finished attempt needed the flag for ONE scan
            for (int i = 0; i < _episodes.Count; i++)
                if (Advance(world, _episodes[i])) break;   // one service call at a time
        }

        /// <summary>
        /// ⭐⭐⭐ CE-4746 B-2 (§46) — the world was REPLACED in place (a review's return, a checkpoint restore): the network ids seen so far describe entities that were just replaced (ids can repeat, <c>SequentialIdAllocator</c> is
        /// restorable), so the scan starts over and an instance of HIS man whose episode already has a Running attempt is a REBIND, never a second attempt. ⚠ A restore into a NEW exercise (L-1, user-approved
        /// <c>2026-12-01</c>) re-attaches a Running attempt the same way, but a Done attempt of the other exercise whose course is put back opens a NEW attempt (a late joiner, §44).
        /// </summary>
        private bool OnWorldMoved()
        {
            var exercise = _env.ExerciseId();
            _seenExercise = exercise;   // ⭐ L-1: a NEW exercise re-attaches the same way — the scan tells a Running attempt (rebind) from a Done one of another exercise (a new attempt)
            _instancesSeen.Clear();
            for (int i = 0; i < _episodes.Count; i++) { _episodes[i].WorldMoved = true; _episodes[i].DetachedAtSim = -1d; }
            return true;
        }

        /// <summary>
        /// ⭐ CE-4746 B-2 / CE-4745 B-5 — the ONE re-attach of a Running attempt to the member instance the world now holds: the attempt id, the stamp and the service's StartAttempt stay. <paramref name="newMan"/> ≠ his man
        /// of this attempt ⇒ a NEW LIFE (§45, <c>onDeath: continue</c>): the attempt follows his next man, the dead one no longer counts against it.
        /// </summary>
        private static void Rebind(EpisodeAttempt ep, int instanceNet, int newMan = 0)
        {
            ep.InstanceNet = instanceNet; ep.WorldMoved = false; ep.DetachedAtSim = -1d;
            if (newMan != 0 && newMan != ep.ManNet) { ep.ManNet = newMan; ep.Lives++; ep.Died = false; ep.Provisional = null; }
        }

        /// <summary>
        /// ⭐ CE-4745 B-4 (§45) — his man's life: the seat reads Dead ⇒ every Running attempt is marked <c>Died</c>; then Choosing again (the server's respawn delay passed) ⇒ the flow asks for a NEW man on the SAME check-in
        /// (the server stamps his <c>TraineeOf</c>) and goes back to the site without touching the attempts. A check-out is not a death: only a seat that went through Dead respawns.
        /// </summary>
        private bool WatchHisLife()
        {
            var sf = _seat.Flow;
            if (sf.State == DeployFlowState.Dead)
            {
                if (_sawDead) return false;
                _sawDead = true;
                for (int i = 0; i < _episodes.Count; i++) if (_episodes[i].Phase == EpPhase.Running) _episodes[i].Died = true;
            }
            else if (_sawDead && sf.State == DeployFlowState.Choosing && _now() >= _respawnRetryAt)
            {
                _manSubject = ""; _requested = false; _sawRequesting = false; _respawning = true;
                State = TrainingFlowState.Spawning;
                return true;
            }
            return false;
        }

        private EpisodeAttempt? AttemptOf(Guid episodeId)
        {
            for (int i = _episodes.Count - 1; i >= 0; i--) if (_episodes[i].EpisodeId == episodeId) return _episodes[i];   // the LATEST: a re-opened attempt (L-1) shares its episode with the Done one before it
            return null;
        }

        private string ManSubject(EntityRepository world)
        {
            if (_manNet == 0 || !world.IsComponentTypeRegistered<EntityGuid>()) return "";
            var man = new EntityRef(_manNet).Resolve(world);
            return man.IsNull || !world.IsAlive(man) || !world.HasComponent<EntityGuid>(man) ? "" : world.GetComponentRO<EntityGuid>(man).Value.ToString("D");
        }

        /// <summary>The new member instances of his man: an episode-tagged <c>MacroInstance</c> never looked at, whose <c>subject</c> arg is his guid. Each is looked at ONCE (0 B per tick when nothing is new).</summary>
        private void ScanForEpisodes(EntityRepository world)
        {
            if (!ReferenceEquals(_epWorld, world) || !_epHave) { _epWorld = world; _epQuery = world.Query().With<EpisodeTag>().Build(); _epHave = true; }
            foreach (var e in _epQuery!)
            {
                if (!world.HasManagedComponent<MacroInstance>(e)) continue;
                int net = EntityRef.Of(world, e).NetworkId;
                if (net == 0 || !_instancesSeen.Add(net)) continue;
                var mi = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<MacroInstance>(e);
                if (TraineeEvaluation.ArgOf(mi.ArgsJson, "subject") != _manSubject) continue;
                if (_episodes.Count > 0 && AttemptOf((Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId) is { } known && (known.Phase == EpPhase.Running || (known.WorldMoved && known.ExerciseId == _seenExercise)))
                {
                    // ⭐ CE-4746 B-2 — an instance of this episode that a RESTORE put back (re-found, or new under a new network id): the attempt stands — a Running one is REBOUND, a finished one is left.
                    // ⭐ CE-4745 B-5 — and a Running attempt of HIS episode meeting a new member instance of his is his NEXT LIFE (his respawned man under onDeath: continue): the same attempt, rebound
                    if (known.Phase == EpPhase.Running) { Rebind(known, net, _manNet); known.ExerciseId = _seenExercise; }
                    continue;
                }
                StartEpisode(world, net, mi, world.GetComponentRO<EpisodeTag>(e));
            }
        }

        // ═══════════════════════════════════════════ a new attempt (OS-3) ═══════════════════════════════════════

        private void StartEpisode(EntityRepository world, int instanceNet, MacroInstance member, EpisodeTag tag)
        {
            var host = _env.Host();
            Guid episodeId = (Guid)tag.EpisodeId;
            // ⚠ defaulted, said in the report: the COURSE is the episode's own course instance (tagged, nested in nothing, not a member's); without one the member's macro stands in
            string course = member.Macro, args = "{}";
            foreach (var c in _epQuery!)
            {
                if (!world.HasManagedComponent<MacroInstance>(c) || world.GetComponentRO<EpisodeTag>(c).EpisodeId != tag.EpisodeId) continue;
                if (world.IsComponentTypeRegistered<MacroOrigin>() && world.HasComponent<MacroOrigin>(c)) continue;
                var ci = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<MacroInstance>(c);
                if (TraineeEvaluation.IsMemberArgs(ci.ArgsJson)) continue;
                course = ci.Macro; args = ci.ArgsJson; break;
            }
            _attemptSeq++; EpisodesSeen++;
            var now = host?.Clock.UtcNow ?? DateTime.UtcNow;
            var ep = new EpisodeAttempt
            {
                InstanceNet = instanceNet, ManNet = _manNet, EpisodeId = episodeId, Course = course, MemberMacro = member.Macro, RunId = RunIds.Episode(episodeId),
                AttemptId = $"att-{Station}-{now:yyMMddHHmmss}-{_attemptSeq:0000}", ExerciseId = _seenExercise, SimStart = SimClockTime(world), StartedUtc = now, Phase = EpPhase.Running,
                Step = Mode == TrainingFlowMode.Self && _course.Length > 0 ? _step : host is null ? null : FindEpisodeStep(host, _trainee, course),   // ⭐ CE-6510: a self run's step is the one he chose
            };
            JsonElement? argsElement = null;
            if (args != "{}") { try { using var d = JsonDocument.Parse(args); argsElement = d.RootElement.Clone(); } catch (JsonException) { } }
            string hash = "sha256:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(args))).ToLowerInvariant();
            int siteNet = _siteNet != 0 ? _siteNet : tag.SiteNetworkId;
            // ⭐ CE-2515 B (drone §9.9 DB-1) — the draw this run RAN: the override its start carried (a "Repeat — same"), else the host's variant (-1 when this world cannot see it: the owner then draws under its own) and the
            //   derived instance GUID — the SAME helper the owner's handler calls
            var ran = episodeId == _episodeId && _startedDraw is { } over ? over
                    : new EpisodeDraw(HostVariantOf(world), EpisodeCourseIdentity.InstanceGuid(episodeId, course));
            ep.Stamp = new EpisodeRunStamp(ep.RunId, host?.Headers.Course(course) ?? new ContentRef(course, 0, ""), argsElement, hash,
                                           _content ?? new ContentRef(_scenarioPath, 0, ""), RefKeyOfNet(world, siteNet), episodeId, ran.Variant, ran.Salt);
            // ⭐ CE-4744 (§44 Q4, TDR-10) — he joined a course that was ALREADY running: more than LateJoinSeconds after its start (the census tick and the expansion are not "late")
            if (tag.StartedAt > 0d && ep.SimStart - tag.StartedAt > LateJoinSeconds) ep.JoinedAt = ep.SimStart;
            _env.ResetInput?.Invoke();   // ⭐ CE-2514 (DT4-5) — a run begins: how it is flown is read from here on
            _episodes.Add(ep);
            EpisodeDebrief = null;   // a new attempt starts: the last one's debrief is gone
        }

        /// <summary>The plan step of the trainee that runs <paramref name="course"/> as an episode (<c>run.episode</c>); null = none (a free episode: judged and shown, nothing kept).</summary>
        private static StepRef? FindEpisodeStep(TrainingHost host, string traineeKey, string course)
        {
            var t = host.Store.Trainee(traineeKey);
            if (!t.Ok) return null;
            foreach (string planId in t.Value!.Plans)
            {
                var p = host.Store.Plan(planId);
                if (!p.Ok) continue;
                foreach (var part in p.Value!.Parts)
                    foreach (var st in part.Steps)
                        if (string.Equals(st.Run?.Episode, course, StringComparison.Ordinal)) return new StepRef(p.Value.Id, p.Value.Version, st.Id);
            }
            return null;
        }

        /// <summary>The <c>RefKey</c> of the entity with network id <paramref name="net"/> (the lane's name); empty when none.</summary>
        private static string RefKeyOfNet(EntityRepository world, int net)
        {
            if (net == 0 || !world.IsComponentTypeRegistered<RefKey>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return "";
            foreach (var e in world.Query().With<RefKey>().With<NetworkIdentity>().Build())
                if (world.GetComponentRO<NetworkIdentity>(e).Value == net) return world.GetComponentRO<RefKey>(e).Value.ToString();
            return "";
        }

        // ═══════════════════════════════════════════ one attempt's life ═════════════════════════════════════════

        /// <summary>Advances one attempt; true when it used (or is waiting on) the one service call slot, so the caller stops for this tick.</summary>
        private bool Advance(EntityRepository world, EpisodeAttempt ep)
        {
            if (!ep.StartAsked)
            {
                if (ep.Step is not { } step || _env.Service() is not { } svc) ep.StartAsked = true;   // a free episode: nothing is kept
                else
                {
                    if (_call is not null) return true;
                    ep.StartAsked = true;
                    Call(svc.StartAttemptAsync(_session, step, ep.Stamp, new AttemptId(ep.AttemptId)), r =>
                    {
                        if (r.Ok) ep.Started = true; else { LastRefusal = "the attempt was not started: " + r.Refusal!.Message; LastRefusalCode = r.Refusal.Code.ToString(); }
                    });
                    return true;
                }
            }
            switch (ep.Phase)
            {
                case EpPhase.Running: JudgeWhenEnded(world, ep); return false;
                case EpPhase.Judged:
                    if (Mode == TrainingFlowMode.Self && _course.Length > 0 && ep.EpisodeId == _episodeId) return SelfJudged(ep);   // ⭐ CE-6510 (§47 SE-5): the scenario path's debrief and ONE save — never Advance's own record
                    if (_call is not null) return true;
                    if (!ep.Started || ep.Draft is null || _env.Service() is not { } service) { Finish(ep, recorded: false, note: null); return false; }
                    // Preview first (the debrief's progress change, stored nowhere), then the record: two calls, one at a time
                    if (!ep.PreviewAsked)
                    {
                        ep.PreviewAsked = true;
                        Call(service.PreviewAsync(_session, ep.Draft), pr => { if (pr.Ok) EpisodePreview = pr.Value; ep.PreviewDone = true; });
                        return true;
                    }
                    if (!ep.PreviewDone) return true;
                    ep.Phase = EpPhase.Recording;
                    Call(service.RecordAttemptAsync(_session, ep.Draft), r => Finish(ep, r.Ok || r.Refusal!.Code == RefusalCode.Unavailable, r.Ok ? null : r.Refusal!.Code == RefusalCode.Unavailable ? "saved, will be sent" : r.Refusal.Message));
                    return true;
                case EpPhase.Recording: return _call is not null;
            }
            return false;
        }

        /// <summary>⭐ CE-4744 — the close has reached HIS member root (its verdict is settled, a roll-up to NotObserved included): a draft built before that reads the root as it stood when the close only began. Runs only while the close is open (not steady state).</summary>
        private bool MemberRootClosed(EntityRepository world, EpisodeAttempt ep)
        {
            foreach (var e in TraineeDebrief.Roots(RulesReader.Read(world, includeAuthored: false)))
                if (e.SubjectNetworkId == ep.ManNet && world.IsComponentTypeRegistered<MacroOrigin>() && world.HasComponent<MacroOrigin>(e.Entity) && world.GetComponentRO<MacroOrigin>(e.Entity).Instance.NetworkId == ep.InstanceNet)
                    return e.Status.Closed != 0;
            return false;
        }

        /// <summary>
        /// ⭐ CE-4746 B-2 — his member instance is absent after a world move: wait <see cref="LateJoinSeconds"/> of sim time for the census to serve him again (the scan then rebinds); after that, if the episode's COURSE instance is gone
        /// too the world was restored to before this course — Aborted; if the course stands, keep waiting. True = the course is gone too: the caller's <c>gone</c> branch Aborts the attempt with the restore's reason; false = keep waiting.
        /// </summary>
        private bool RestoredBeforeThisCourse(EntityRepository world, EpisodeAttempt ep)
        {
            double now = SimClockTime(world);
            if (ep.DetachedAtSim < 0d) ep.DetachedAtSim = now;
            if (now - ep.DetachedAtSim < LateJoinSeconds) return false;
            return _env.CourseInstanceGone?.Invoke(world, ep.EpisodeId) ?? false;   // ⭐ C-2a — the host's finder (CGF's); none ⇒ keep waiting
        }

        private void JudgeWhenEnded(EntityRepository world, EpisodeAttempt ep)
        {
            var inst = new EntityRef(ep.InstanceNet).Resolve(world);
            bool gone = inst.IsNull || !world.IsAlive(inst);
            if (gone && ep.WorldMoved && ep.Provisional is null && !RestoredBeforeThisCourse(world, ep)) return;
            var phase = ExercisePhase.Running; string why = "";
            if (!gone && world.IsComponentTypeRegistered<EvaluationClose>() && world.HasComponent<EvaluationClose>(inst))
            {
                ref readonly var c = ref world.GetComponentRO<EvaluationClose>(inst);
                phase = c.Phase; why = c.Reason.ToString();
            }
            bool exerciseEnded = ExerciseResult.PhaseOf(world) == ExercisePhase.Ended;
            if (!gone && phase == ExercisePhase.Closing && why != TraineeEvaluation.Respawned && ep.Provisional is null && ep.Draft is null && MemberRootClosed(world, ep)) ep.Provisional = BuildEpisodeDraft(world, ep, why, aborted: false);   // what stood when the close began: kept in case the course is removed first
            if (gone) ep.Draft = ep.Provisional ?? BuildEpisodeDraft(world, ep, ep.WorldMoved ? "the world was restored to before this course" : "the course was removed", aborted: true);
            else if (phase == ExercisePhase.Ended && why != TraineeEvaluation.Respawned)   // ⭐ CE-4745: a life that ended "respawned" is not the attempt's end — his next life is bound by the scan
                ep.Draft = BuildEpisodeDraft(world, ep, ep.Died ? TraineeEvaluation.Died : why.Length > 0 ? why : "the course ended", aborted: why == "left");
            else if (exerciseEnded) ep.Draft = BuildEpisodeDraft(world, ep, ep.Died ? TraineeEvaluation.Died : "the exercise ended", aborted: true);
            else return;
            ep.Provisional = null;
            ep.Phase = EpPhase.Judged;
        }

        /// <summary>The attempt's verdict from the world: HIS member root of THIS instance (a child of an evaluation whose subject is his man, expanded from this member instance), the indicators the member macro's header names, the recording window.</summary>
        private AttemptDraft BuildEpisodeDraft(EntityRepository world, EpisodeAttempt ep, string reason, bool aborted)
        {
            var host = _env.Host();
            var entries = RulesReader.Read(world, includeAuthored: false);
            RulesReader.Entry? root = null;
            foreach (var e in TraineeDebrief.Roots(entries))
                if (e.SubjectNetworkId == ep.ManNet && world.IsComponentTypeRegistered<MacroOrigin>() && world.HasComponent<MacroOrigin>(e.Entity) && world.GetComponentRO<MacroOrigin>(e.Entity).Instance.NetworkId == ep.InstanceNet) { root = e; break; }
            Outcome outcome; double score = 0;
            var indicators = new List<IndicatorValue>();
            if (root is not null)
            {
                score = root.Status.Score;
                // ⭐ CE-4744 L-4 — every step ended before he joined (his root rolled up NotObserved): no verdict is possible, so Aborted, never NoGo
                if (root.Status.State == ObjectiveState.NotObserved) { outcome = Outcome.Aborted; reason = "joined after the last step"; }
                else outcome = aborted ? Outcome.Aborted : root.Status.State == ObjectiveState.Achieved ? Outcome.Go : Outcome.NoGo;
                if (host?.Headers.Macro(ep.MemberMacro) is { Ok: true } macro) indicators.AddRange(ReadIndicators(world, entries, macro.Value!, root));
            }
            else { outcome = Outcome.Aborted; reason = aborted ? reason : "no evaluation of his was found"; }
            ep.Outcome = outcome.ToString(); ep.Score = score;
            var endedUtc = host?.Clock.UtcNow ?? DateTime.UtcNow;
            if (endedUtc < ep.StartedUtc) endedUtc = ep.StartedUtc;
            double simEnd = SimClockTime(world);
            // ⭐ OS-5 — the recording is the HOST run's file and this attempt's window in it (the scenario path fills none today: the flow asks the node for the file now; EpisodeRecorderModule is NOT wired)
            RecordingRef? recording = _env.RecordingFile?.Invoke() is { Length: > 0 } file ? new EpisodeRecordingRef(file, _hostRunId.Length > 0 ? _hostRunId : _runId, ep.SimStart, simEnd) : null;
            return new AttemptDraft(new AttemptId(ep.AttemptId), ep.Stamp, VerdictSource.MemberRoot, outcome, reason, ep.StartedUtc, endedUtc, ep.SimStart, simEnd, indicators.ToArray(), null, recording, ep.JoinedAt, Input: _env.InputKind?.Invoke() ?? "", Malfunctions: MalfunctionsMet(world, ep));   // ⭐ CE-2514 — how it was flown
        }

        // ═══════════════════════════════════════════ ⭐ CE-6510 (§47) — the SELF episode path ═══════════════════════════════════════════

        private const long StopWaitMs = 30_000;

        /// <summary>Whether any entity of episode <see cref="_episodeId"/> is still in the world (the course instance, its members, its props).</summary>
        private bool EpisodeInWorld(EntityRepository? world)
        {
            if (world is null || _episodeId == Guid.Empty || !world.IsComponentTypeRegistered<EpisodeTag>()) return false;
            if (!ReferenceEquals(_epWorld, world) || !_epHave) { _epWorld = world; _epQuery = world.Query().With<EpisodeTag>().Build(); _epHave = true; }
            foreach (var e in _epQuery!)
                if ((Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId == _episodeId) return true;
            return false;
        }

        /// <summary>⭐ CE-2515 B — the variant of the host scenario as THIS world sees it (the load stamps it on the brain only: a split's station world does not hold it ⇒ <see cref="EpisodeDraw.HostVariant"/>).</summary>
        private static int HostVariantOf(EntityRepository world)
            => world.HasSingletonManaged<ScenarioDescriptionResident>()
                ? ScenarioVariants.VariantOf(world.GetSingletonManaged<ScenarioDescriptionResident>()?.Args) : EpisodeDraw.HostVariant;

        /// <summary>The draw the NEXT start repeats (set by <see cref="RepeatSame"/>), and the one the episode in flight was started with (null = a fresh draw).</summary>
        private EpisodeDraw? _repeatDraw, _startedDraw; private StepRef? _repeatStep;

        /// <summary>The refusal of a "Repeat — same" on an attempt whose stamp holds no draw (a record from before the draw was kept) — DB-6.</summary>
        public const string NoDrawRecorded = "this attempt did not record its draw";

        /// <summary>
        /// ⭐ CE-2515 B (drone §9.9 DB-4) — "Repeat — same": from the debrief of an EPISODE attempt, close it (the save) and arm the SAME draw for the next start of the same course. Refused when this attempt's stamp holds no
        /// draw (DB-6) or is not an episode's. <c>StationSession.RepeatSame</c> then chooses the same step again, as <c>CloseAndChoose</c> does; the next <see cref="Start"/> sends the draw with the spec.
        /// </summary>
        public string? RepeatSame()
        {
            if (State != TrainingFlowState.Debriefing) return $"the station is {State}";
            if (_draft?.Run is not EpisodeRunStamp stamp) return "only a course attempt can repeat its draw";
            if (stamp.DrawSeed is not { } salt) { LastRefusal = NoDrawRecorded; LastRefusalCode = ""; return NoDrawRecorded; }
            var why = CloseDebrief();
            if (why is not null) return why;
            _repeatDraw = new EpisodeDraw(stamp.Variant ?? EpisodeDraw.HostVariant, salt); _repeatStep = _step;
            return null;
        }

        /// <summary>The draw armed for the next start (a rail reads it); null = none.</summary>
        public EpisodeDraw? RepeatDraw => _repeatDraw;

        /// <summary>The draw the episode in flight was STARTED with (null = a fresh one).</summary>
        public EpisodeDraw? StartedDraw => _startedDraw;

        /// <summary>Starting: the ONE start — a fresh episode id, the course at the site's RefKey, the step's args. His member instance is found by the scan (the check-in path's code), never made here.</summary>
        private void TickStarting()
        {
            var world = _env.World();
            if (world is null || _env.ManageEpisode is not { } manage) return;
            string at = RefKeyOfNet(world, _siteNet);
            if (at.Length == 0) { FailEpisode("the site of the host's start has no name"); return; }
            var id = Guid.NewGuid();
            var spec = new EpisodeSpec(new EpisodeId(id), null, _course, at, _courseArgs, true, Draw: _repeatDraw);
            _startedDraw = _repeatDraw; _repeatDraw = null;   // ⭐ CE-2515 B — a repeat's draw is used ONCE: the next start is fresh again
            if (spec.Validate() is { } bad) { FailEpisode(bad); return; }
            _episodeId = id; _runId = RunIds.Episode(id); _manSubject = "";
            manage(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = spec });
            State = TrainingFlowState.OnSite;
        }

        /// <summary>Stopping: ONE stop of his last course (the two-step close, §42: judged, then removed), then wait until none of its entities remain; an attempt of it that was never judged is dropped, not recorded.</summary>
        private void TickStopping()
        {
            var world = _env.World();
            if (world is null || _env.ManageEpisode is not { } manage) return;
            if (!_stopSent)
            {
                _stopSent = true; _stopDeadline = _now() + StopWaitMs;
                for (int i = 0; i < _episodes.Count; i++) if (_episodes[i].EpisodeId == _episodeId && _episodes[i].Phase != EpPhase.Done) _episodes[i].Phase = EpPhase.Done;
                manage(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = new EpisodeSpec(new EpisodeId(_episodeId), null, null, null, null, false) });
                return;
            }
            if (!EpisodeInWorld(world)) { _stopSent = false; _resetSent = false; State = TrainingFlowState.Resetting; return; }
            if (_now() > _stopDeadline) FailEpisode("the previous course did not go away");
        }

        /// <summary>⭐ CE-6512 (§48 LR-5) — how near the lane point his man must stand before the next course starts (m), and how long the flow waits for it (sim s).</summary>
        private const float ResetWithinM = 0.5f; private const double ResetWaitS = 10d;

        /// <summary>
        /// ⭐⭐ CE-6512 (§48 LR-1…LR-5) — Resetting: his last course is gone. ONE <c>PlaceRequest</c> (the lane's point, its facing, <c>Seq</c> + 1) goes on his man — the position is the muscle's, so the flow asks and the owner
        /// applies it, exactly as a possession asks (<c>ManualDrive</c>) — and <see cref="StanceRequest.Set"/> asks for Standing; then the flow waits on STATE: his <c>SimTransform</c> within <see cref="ResetWithinM"/> of the point
        /// (never a fixed delay). Not there after <see cref="ResetWaitS"/> sim seconds ⇒ the reason names it in <see cref="LastRefusal"/> and the course starts anyway. A man or point the flow cannot find says so and starts the course too.
        /// </summary>
        private void TickResetting()
        {
            var world = _env.World();
            if (world is null) return;
            if (!_resetSent)
            {
                var man = new EntityRef(_manNet).Resolve(world);
                var point = new EntityRef(_pointNet).Resolve(world);
                if (man.IsNull || !world.IsAlive(man) || !world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(man)) { StartAfterReset("the lane reset found no man to place"); return; }
                if (point.IsNull || !world.IsAlive(point) || !SpawnPoints.IsPoint(world, point) || !world.HasComponent<SimTransform>(point)) { StartAfterReset("the lane reset found no lane point"); return; }
                _resetAt = SpawnPoints.PlaceOf(world, point, out float yawDeg);
                if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.PlaceRequest>()) { StartAfterReset("this node cannot place a man"); return; }
                var request = new Fdp.Toolkit.Navigation.PlaceRequest { Pos = _resetAt, Yaw = yawDeg * (MathF.PI / 180f), Seq = 1 };
                if (world.HasComponent<Fdp.Toolkit.Navigation.PlaceRequest>(man)) { request.Seq = world.GetComponentRO<Fdp.Toolkit.Navigation.PlaceRequest>(man).Seq + 1; world.GetComponentRW<Fdp.Toolkit.Navigation.PlaceRequest>(man) = request; }
                else world.AddComponent(man, request);   // ⭐ added WITH its final value (the parallel rule: never add, then write)
                Hrot.MuscleCharacter.Animation.Stance.StanceRequest.Set(world, man, Fdp.Toolkit.Tkb.Domain.StanceId.Standing, 0f);
                _resetSent = true; _resetDeadline = SimClockTime(world) + ResetWaitS;
                return;
            }
            var self = new EntityRef(_manNet).Resolve(world);
            if (self.IsNull || !world.IsAlive(self) || !world.HasComponent<SimTransform>(self)) { StartAfterReset("the lane reset lost his man"); return; }
            var at = world.GetComponentRO<SimTransform>(self).Position;
            float dx = at.X - _resetAt.X, dy = at.Y - _resetAt.Y;
            if (dx * dx + dy * dy <= ResetWithinM * ResetWithinM) { StartAfterReset(null); return; }
            if (SimClockTime(world) > _resetDeadline)
                StartAfterReset(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"the man was not at the lane point after {ResetWaitS:0} s ({MathF.Sqrt(dx * dx + dy * dy):0.0} m from it); the course starts anyway"));
        }

        private void StartAfterReset(string? reason) { if (reason is not null) LastRefusal = reason; _resetSent = false; State = TrainingFlowState.Starting; }

        /// <summary>A self episode could not start: back to choosing, the host Live and his man kept.</summary>
        private void FailEpisode(string why) { LastRefusal = why; _stopSent = false; State = TrainingFlowState.Choosing; }

        /// <summary>SE-5 — HIS attempt of the course the flow started is Judged: its draft IS the run's; Debriefing, and the one save (<see cref="CloseDebrief"/>) records it.</summary>
        private bool SelfJudged(EpisodeAttempt ep)
        {
            if (_call is not null) return true;   // StartAttempt's answer (ep.Started) lands first
            _draft = ep.Draft; _attemptId = ep.AttemptId; _attemptStarted = ep.Started; _simStart = ep.SimStart; _startedUtc = ep.StartedUtc; _runId = ep.RunId;
            Verdict = new TrainingVerdict(Enum.TryParse<Outcome>(ep.Outcome, out var o) ? o : Outcome.Aborted, ep.Score, ep.Draft?.EndReason ?? "", false, null);
            ep.Phase = EpPhase.Done; ep.Recorded = false;
            EpisodeDebrief = null;
            State = TrainingFlowState.Debriefing;
            return false;
        }

        private void Finish(EpisodeAttempt ep, bool recorded, string? note)
        {
            ep.Phase = EpPhase.Done; ep.Recorded = recorded;
            if (note is not null && !recorded) LastRefusal = note;
            Verdict = new TrainingVerdict(Enum.TryParse<Outcome>(ep.Outcome, out var o) ? o : Outcome.Aborted, ep.Score, ep.Draft?.EndReason ?? "", recorded, note);
            EpisodeDebrief = InfoOf(ep);
        }
    }
}
