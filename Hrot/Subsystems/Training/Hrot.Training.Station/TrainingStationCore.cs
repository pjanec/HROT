using System.Collections.Generic;
using System;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Hrot.Gameplay;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.Panels;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ CE-4815 C-2a (§19a.6 CF-2 / RV-1) — what the NON-UI station core needs of its host, in ONE record the host builds in ONE place. Every member is a <c>Func</c>: the node, the cluster view and the training
    /// composition are built after the host is constructed, so each is read when used (the silent-default rule: the host HAS them and passes them).
    /// </summary>
    /// <param name="World">The node's world (the sim's).</param>
    /// <param name="EntityMap">The node's network entity map.</param>
    /// <param name="Geo">The node's geographic transform.</param>
    /// <param name="NodeId">This node's id (seat <c>n</c> is <c>StationId.Of(node, n − 1)</c>).</param>
    /// <param name="NodeName">This node's name (the self-training desk is the one whose stations.json node is this).</param>
    /// <param name="Gate">The training gate the deploy server asks (from <see cref="TrainingComposition"/>).</param>
    /// <param name="Cluster">The node's cluster view (<c>State</c> / <c>ExerciseId</c> / <c>LoadedScenario</c> / load outcomes); null while the node does not exist yet ⇒ no flow environment.</param>
    /// <param name="Send">Sends a transition to the master (the load path).</param>
    /// <param name="Host">The training host in use (a verify run's fresh one while a run lasts).</param>
    /// <param name="Service">The service every flow calls: the host's, behind the spool (<see cref="TrainingComposition.SpooledService"/>).</param>
    /// <param name="TimeTransport">The host's ONE time facade, for Watch replay.</param>
    /// <param name="RecordingFile">The file the node's ACTIVE recording writes (null = none).</param>
    /// <param name="UiWorld">The world the run's AimedShots are read from (the UI's, as the gizmos).</param>
    /// <param name="DebriefBody">The existing trainee debrief window the generic debrief body wraps (SS-5).</param>
    /// <param name="Staged">Whether the node runs on its own sim thread: then a verb and the seats' tick are POSTED to it.</param>
    /// <param name="PostToSim">Posts an action to the sim thread (used only when <paramref name="Staged"/>).</param>
    /// <param name="ManageEpisode">⭐ CE-6510 (§47 SE-1) — the host's master's episode op; a host that holds a master passes it (null ⇒ an episode step is refused with the reason).</param>
    /// <param name="InputKind">⭐ CE-2514 (drone §9.8 DT4-5) — how the run was flown (<c>gamepad</c> / <c>keyboard</c>): the host's station input (null ⇒ the attempt records ""). <c>ResetInput</c> starts a run fresh. A host that has a station input must pass both.</param>
    /// <param name="CourseInstanceGone">The host's finder of an episode's course instance (null ⇒ never gone, see <see cref="TrainingFlowEnv"/>).</param>
    public sealed record TrainingStationServices(
        Func<EntityRepository?> World, Func<Fdp.Toolkit.Replication.Services.NetworkEntityMap?> EntityMap, Func<Fdp.Modules.Geographic.IGeographicTransform?> Geo, Func<NodeId> NodeId, Func<string> NodeName,
        Func<TrainingGate?> Gate, Func<ClusterView?> Cluster, Action<TransitionStateIntent> Send,
        Func<TrainingHost?> Host, Func<ITrainingService?> Service,
        Func<ITimeTransportFacade?> TimeTransport, Func<string?> RecordingFile, Func<EntityRepository?> UiWorld, Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> DebriefBody,
        Func<bool> Staged, Action<string, Action> PostToSim,
        Func<EntityRepository, Guid, bool>? CourseInstanceGone = null,
        Action<ManageEpisodeIntent>? ManageEpisode = null,
        Func<string>? InputKind = null, Action? ResetInput = null,
        Func<bool>? PadConnected = null,
        Func<TrainingComposition?>? Composition = null);   // ⭐ CE-3566 (§49 DM-2): the node's ONE training composition (File › Training management… starts its HTTP host); a host that has it must pass it   // ⭐ CE-2514 DT4-6 (drone §9.10 DC-7): whether the station has a pad — a stick step is locked while it has none

    /// <summary>What the debug routes need of a host's training station (CF-3): the host and the seats.</summary>
    public interface ITrainingStationHost
    {
        TrainingHost? Host { get; }
        TrainingSeats Seats { get; }
        /// <summary>⭐ CE-4851 — the station adapter of seat n (holds its debrief controller); null while the seat has no flow.</summary>
        StationSession? StationOf(int n);
    }

    /// <summary>⭐ CE-4815 C-2b (CF-3) — a subsystem that hosts a trainee station and lets the runner find it, so the cluster debug API serves <c>/training/*</c> from it (<c>ClusterDebugApiComposition</c>).</summary>
    public interface IProvidesTrainingStation
    {
        /// <summary>The station host (null before the node boots).</summary>
        ITrainingStationHost? TrainingStation { get; }
    }

    /// <summary>
    /// ⭐ CE-4815 C-2a (§19a.6 CF-2, RV-1) — the NON-UI trainee station core: the <see cref="TrainingSeats"/>, the port over seat 1 (<see cref="StationSession"/>), the end owner and the seats' tick. ⛔ No window, no bundle:
    /// a HEADLESS host composes it too (about 38 <c>tr-*</c> scenarios run <c>--headless</c>) and ticks it in its OWN <c>Update</c> (<see cref="Tick"/>: posted to the sim thread when staged). The screens read it through
    /// <see cref="TrainingStationBundle"/>. One implementation, built from the host's <see cref="TrainingStationServices"/>.
    /// </summary>
    public sealed class TrainingStationCore : ITrainingStationHost
    {
        private readonly TrainingStationServices _s;
        private readonly TrainingSeats _seats;
        private StationSession? _session1;
        private DebriefControllers? _debriefControllers;
        private Action? _tickSeats;
        private EntityRepository? _publishedOn;

        public TrainingStationCore(TrainingStationServices services)
        {
            _s = services ?? throw new ArgumentNullException(nameof(services));
            _seats = new TrainingSeats(_s.World, _s.EntityMap, _s.Geo, () => _s.NodeId(), _s.Gate, FlowEnvironment);
        }

        public TrainingHost? Host => _s.Host();
        public TrainingSeats Seats => _seats;

        /// <summary>The flow environment: null while the node does not exist yet.</summary>
        private TrainingFlowEnv? FlowEnvironment()
        {
            if (_s.Cluster() is not { } view) return null;
            return new TrainingFlowEnv(
                World: _s.World, State: () => view.State, ExerciseId: () => (Guid)view.ExerciseId, LoadedScenario: () => view.LastLoadScenario,
                Send: _s.Send,
                LoadFailed: id => view.OutcomeOf(id) is { } o && o.Status is not (OrchestrationStatusCode.Success or OrchestrationStatusCode.InProgress or OrchestrationStatusCode.Pending) ? (o.Reason ?? o.Status.ToString()) : null,
                Host: _s.Host, Service: _s.Service,
                RecordingFile: _s.RecordingFile,   // ⭐ CE-4776 (§43 OS-5) — the host run's recording an episode attempt's window points into
                CourseInstanceGone: _s.CourseInstanceGone,
                ManageEpisode: _s.ManageEpisode,
                InputKind: _s.InputKind, ResetInput: _s.ResetInput,   // ⭐ CE-2514 (DT4-5)
                PadConnected: _s.PadConnected);   // ⭐ CE-2514 DT4-6
        }

        /// <summary>⭐ CE-6510 (§47 SE-1) — a forwarding rail: the CONSTRUCTED flow environment carries the host's master's episode op (a host that holds a master must pass it).</summary>
        public bool PassesManageEpisode => FlowEnvironment()?.ManageEpisode is not null;

        /// <summary>⭐ CE-2514 (DT4-5) — a forwarding rail: the CONSTRUCTED flow environment carries the host's station input (how the run was flown) and its reset (a host that has a station input must pass both).</summary>
        public bool PassesInputKind => FlowEnvironment() is { InputKind: not null, ResetInput: not null, PadConnected: not null };

        /// <summary>⭐ U-2 (§5e) — the debrief controllers by kind, built once.</summary>
        private DebriefControllers Debriefs => _debriefControllers ??= DebriefControllers.Standard(_s.DebriefBody);

        /// <summary>⭐ §19a — the port over seat 1's training flow; null until that flow exists (a non-training host has none). ⛔ Never creates a seat or a flow.</summary>
        public StationSession? StationOf1()
        {
            if (_seats.ExistingFlow(1) is null) return null;
            return _session1 ??= new StationSession(_seats, 1, _s.Service, _s.Staged() ? _s.PostToSim : null, _s.TimeTransport, _s.UiWorld, Debriefs, DevAccountsHint);   // ⭐ U-4 the ONE time facade · U-2 the world and the debrief controllers
        }

        private readonly Dictionary<int, StationSession> _sessions = new();

        /// <summary>⭐ CE-4851 — the port over seat <paramref name="n"/>'s flow (seat 1 is <see cref="StationOf1"/>): a check-in seat's episode debrief is read through the same adapter (the cues' <c>flow(n).debrief.*</c>). ⛔ Never creates a seat or a flow.</summary>
        public StationSession? StationOf(int n)
        {
            if (n == 1) return StationOf1();
            if (_seats.ExistingFlow(n) is null) return null;
            if (!_sessions.TryGetValue(n, out var s)) _sessions[n] = s = new StationSession(_seats, n, _s.Service, _s.Staged() ? _s.PostToSim : null, _s.TimeTransport, _s.UiWorld, Debriefs, DevAccountsHint);
            return s;
        }

        /// <summary>⭐ CE-4755 (§19a.2 EP-3) — the station that owns the END of a run: seat 1's session, ONLY while its flow is in SELF mode and past Idle (an instructor-led host keeps its Mission summary); else null.</summary>
        public IStationFlow? EndOwner()
            => _seats.ExistingFlow(1) is { Mode: TrainingFlowMode.Self, State: not TrainingFlowState.Idle } ? StationOf1() : null;

        /// <summary>⭐ CE-4726a (SE-2) — the seats' frame, on the thread that owns the node's world (the sim's, when staged). Called from the host's own <c>Update</c>.</summary>
        public void Tick(float deltaTime)
        {
            // ⭐ gateway DD-039 P-5 (R-165) — the seats on the node's world, so a node extension (the SimNetGateway's DPS seats as instructor-led trainee stations)
            //   drives THESE seats' TrainingFlow, never a second one; the same on the editor and the CGF brain (one core, one place). Re-published for a new world.
            if (_s.World() is { } world && !ReferenceEquals(world, _publishedOn)) { world.SetSingletonManaged(_seats); _publishedOn = world; }
            if (_seats is not { Count: > 0 } seats) return;
            if (_s.Staged()) _s.PostToSim("training seats", _tickSeats ??= () => seats.Tick()); else seats.Tick(deltaTime);
        }

        // ── ⭐ CE-4814 S-1 — the Self-training… command's three delegates (ST-2 / ST-3): ONE implementation for every host's Start surface ──

        /// <summary>The desk Self-training… starts at (<see cref="StationPick.Desk"/>), from the training host's stations.json; null when there is no host or no such desk.</summary>
        public StationRow? SelfTrainingDesk()
            => (Host?.Equipment as FileStationCatalog)?.Files.Stations.Stations is { } rows ? StationPick.Desk(rows, _s.NodeName()) : null;

        /// <summary>Binds seat 1 to the desk and makes its flow (the debug route's two calls); nothing when there is no desk.</summary>
        public void StartSelfTraining()
        {
            if (SelfTrainingDesk() is { } desk) { _seats.Bind(1, desk.Id); _seats.FlowOf(1); }
        }

        /// <summary>Why Self-training… is greyed (null = enabled).</summary>
        public string? SelfTrainingDisabledReason()
            => Host is null ? "no training host (no NAS training store)" : SelfTrainingDesk() is null ? "no self-training desk in training/stations.json" : null;

        /// <summary>The tooltip text (desk id, name, source); null when there is no desk.</summary>
        public string? SelfTrainingDeskLabel() => SelfTrainingDesk() is { } d ? $"{d.Id}\n{d.Name} (training/stations.json)" : null;

        // ── ⭐ CE-3566 (training §49 DM-2) — File › Training management…'s two delegates: ONE implementation for every host's File menu and Start surface ──

        /// <summary>Starts the training backend if it is not running (the composition's HTTP host + web app) and opens the browser on it.</summary>
        public void OpenTrainingManagement() => _s.Composition?.Invoke()?.OpenTrainingManagement(OpenBrowser);

        /// <summary>Why Training management… is greyed (null = enabled).</summary>
        public string? TrainingManagementDisabledReason()
            => _s.Composition?.Invoke() is { } c ? c.TrainingManagementDisabledReason() : "no training host (no NAS training store)";

        /// <summary>The tooltip: the URL it opens, and the last problem when there was one.</summary>
        public string? TrainingManagementTooltip()
            => _s.Composition?.Invoke() is { } c
                ? $"Open the training web app at {Hrot.Training.Http.TrainingHttpComposition.UrlOf(c.ManagementPort)}" + (c.ManagementNote is { } note ? $"\n⚠ {note}" : "")
                : null;

        /// <summary>The URL the last click opened (rails); null before one.</summary>
        public string? LastOpenedUrl { get; private set; }

        /// <summary>Opens <paramref name="url"/> in the system's browser (the shell's handler); a desktop without one records why.</summary>
        private void OpenBrowser(string url)
        {
            LastOpenedUrl = url;
            if (BrowserOverride is { } over) { over(url); return; }
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or PlatformNotSupportedException)
            {
                Console.Error.WriteLine($"[Training] could not open a browser on {url}: {e.Message}");
            }
        }

        // ── ⭐ CE-3566 (training §49 DM-1) — T1's dev-account hint: read from the host's store at most every few seconds (the page draws every frame — no store read per frame) ──

        /// <summary>The dev PIN the seed sets (SD-3); printed only beside dev accounts.</summary>
        public const string DevPin = "000000";
        private TrainingHost? _hintHost; private long _hintAt; private string? _hint;

        /// <summary>"Development accounts: DEV-001 · DEMO-001 … — PIN 000000" over the host's ACTIVE, unlocked DEV trainees; null when there is none.</summary>
        public string? DevAccountsHint()
        {
            var host = Host;
            if (host is null) return null;
            long now = Environment.TickCount64;
            if (ReferenceEquals(host, _hintHost) && now - _hintAt < 5000) return _hint;
            _hintHost = host; _hintAt = now;
            var ids = new List<string>();
            var utc = host.Clock.UtcNow;
            foreach (var t in host.Store.Trainees(includeDeleted: false))
                if (t.Dev && t.Active && !(host.Store.Lockout("trainee:" + t.Key).Value?.LockedUntil is { } until && until > utc)) ids.Add(t.MilitaryId);
            ids.Sort(StringComparer.Ordinal);
            return _hint = ids.Count == 0 ? null : $"Development accounts: {string.Join(" · ", ids)} — PIN {DevPin}";
        }

        /// <summary>A rail's browser (null = the system's).</summary>
        public Action<string>? BrowserOverride { get; set; }
    }
}
