using System;
using Fdp.Toolkit.Behavior;
using Hrot.Gameplay;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.Training.Http;

namespace Hrot.Training.Station
{
    /// <summary>What differs between the hosts that compose training (everything else is the one composition).</summary>
    public sealed class TrainingCompositionOptions
    {
        /// <summary>The NAS root the training host works over (its <c>training/</c> tree holds stations, replicas, the roster).</summary>
        public string NasRoot { get; init; } = "";
        /// <summary>The service's host role: <c>"editor"</c> (default) or <c>"cgf"</c> — the run key <c>&lt;runId&gt;@&lt;role&gt;</c> tells the hosts apart (CF-5).</summary>
        public string HostRole { get; init; } = "editor";
        /// <summary>This node's id: a station node maps to a stations.json id by the files (its node name, a cabin position's seat).</summary>
        public int NodeId { get; init; }
        /// <summary>This node's name — read per request (it is set after the boot starts).</summary>
        public Func<string?> NodeName { get; init; } = () => null;
        /// <summary>The node's behaviour registry (a device's params are checked strictly against its behaviour) — read per request, it is built later.</summary>
        public Func<BehaviorRegistry?> Registry { get; init; } = () => null;
        /// <summary>⭐ The editor's option: a <see cref="TrainingHostSlot"/> so a verify run stands on a fresh host. Off (CGF) = one host for the node's life.</summary>
        public bool PerRunSlot { get; init; }
        /// <summary>⭐ CE-4730 (stations §23 RS-3) — the device clock the replica feeds run on; the service's replica SIGHTINGS read it. Null = no replica input source on this host
        /// (a CGF node: a station's hardware is heard where the station runs), so a non-virtual replica is refused there with that reason.</summary>
        public Func<double>? DeviceClock { get; init; }
        /// <summary><c>HROT_TRAINING_HTTP_PORT</c> / <c>HROT_TRAINING_WEB_ROOT</c> / the source tree: the opt-in HTTP host (unset = nothing listens).</summary>
        public string? HttpPort { get; init; }
        public string? WebRoot { get; init; }
        /// <summary>⭐ CE-3566 (§49 DM-3) — the port File › Training management… starts the host on when <see cref="HttpPort"/> is unset (null = <see cref="TrainingHttpComposition.DefaultPort"/>; a rail picks a free one).</summary>
        public int? ManagementDefaultPort { get; init; }
        public string? RepoRoot { get; init; }
        /// <summary>⭐ CF-6 — the spool's folder for the host in use (<c>inRun</c>: a verify run's fresh host gets its own folder); null = no spool, <see cref="TrainingComposition.SpooledService"/> is the host's service.</summary>
        public Func<bool, string>? SpoolFolder { get; init; }
    }

    /// <summary>
    /// ⭐ CE-4815 C-1 (DESIGN_Trainee_Training_And_Assessment §19a.6 CF-1) — the ONE training composition: the <see cref="TrainingGate"/> the deploy server checks a trainee request against, the
    /// <see cref="TrainingHost"/> over the NAS (optionally behind a per-run <see cref="TrainingHostSlot"/>), the opt-in training HTTP host and the gameplay server pack carrying the gate.
    /// It REPLACES <c>CgfTraining</c> and the editor's inline copy. ⭐ Two phases because the editor builds its gate BEFORE the node bootstraps and its host AFTER the content seed: <see cref="Create"/> builds the gate
    /// (it resolves the host lazily, per request), <see cref="Start"/> builds the host, the slot and the HTTP host. <see cref="Compose"/> is both (CGF).
    /// ⛔ the gate is constructed HERE and nowhere else in production.
    /// </summary>
    public sealed class TrainingComposition : IDisposable
    {
        private readonly TrainingCompositionOptions _o;
        private TrainingHost? _host;
        private SpoolingTrainingService? _spooled; private TrainingHost? _spooledFor;

        public TrainingGate Gate { get; }
        /// <summary>The per-run slot (null unless <see cref="TrainingCompositionOptions.PerRunSlot"/>); set by <see cref="Start"/>.</summary>
        public TrainingHostSlot? Slot { get; private set; }
        /// <summary>The training host in use now (a verify run's while one lasts); null before <see cref="Start"/>.</summary>
        public TrainingHost? CurrentHost => Slot?.Current ?? _host;
        /// <summary>The host; throws before <see cref="Start"/>.</summary>
        public TrainingHost Host => CurrentHost ?? throw new InvalidOperationException("the training composition has not started its host");
        /// <summary>Null unless the port is set.</summary>
        public TrainingHttpEndpoint? Http { get; private set; }

        private TrainingComposition(TrainingCompositionOptions o)
        {
            _o = o;
            Gate = new TrainingGate(() => CurrentHost?.Service,   // ⭐ a verify run's fresh host answers during the run (the editor's slot); the CGF's one host otherwise
                id => (CurrentHost?.Equipment as FileStationCatalog)?.Files.StationIdOf(id, node => node == o.NodeId ? o.NodeName() : null))
            {
                ValidateParams = (behavior, json) => o.Registry() is { } r ? BehaviorParamsValidation.Validate(r, behavior, json) : new[] { "the behaviour registry is not ready" },   // ⭐ CE-4735 (TST-14/15)
                CloseEvaluation = Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.CloseFor,                                                                                 // ⭐ CE-4733
            };
        }

        /// <summary>Phase 1: the gate only (no NAS is touched).</summary>
        public static TrainingComposition Create(TrainingCompositionOptions options) => new(options ?? throw new ArgumentNullException(nameof(options)));

        /// <summary>Both phases at once.</summary>
        public static TrainingComposition Compose(TrainingCompositionOptions options) { var c = Create(options); c.Start(); return c; }

        /// <summary>Phase 2: the host over the NAS (pure construction: the store is touched on the first call), the slot if asked for, and the opt-in HTTP host.</summary>
        public TrainingComposition Start()
        {
            if (_host is not null) return this;
            if (string.IsNullOrWhiteSpace(_o.NasRoot)) throw new InvalidOperationException("TrainingCompositionOptions.NasRoot is required");
            _host = TrainingHost.ForNas(_o.NasRoot, new TrainingServiceOptions { HostRole = _o.HostRole },
                stations: TrainingEquipment.Read(System.IO.Path.Combine(_o.NasRoot, "training")), sightings: TrainingHostSlot.SightingsOver(_o.DeviceClock));   // ⭐ CE-4730 — the installer's stations / replicas, the ONE reader
            // ⭐ CE-3566 (§49 DM-6) — the demo trainees' history, ONCE, into this node's OWN store (a verify run's fresh host never gets it — DM-7)
            var demo = DemoHistory.ApplyOnce(_host);
            if (demo.Written.Count > 0) Console.WriteLine($"[Training] demo history written for {string.Join(", ", demo.Written)} (CE-3566)");
            foreach (var problem in demo.Problems) Console.Error.WriteLine($"[Training] demo history: {problem}");
            if (_o.PerRunSlot) Slot = new TrainingHostSlot(_host, _o.DeviceClock);
            Http = TrainingHttpComposition.Start(() => CurrentHost, _o.HttpPort, _o.WebRoot, _o.RepoRoot);   // ⭐ CE-4761 (§38) — follows the slot's CURRENT host
            return this;
        }

        /// <summary>The gameplay deploy server (§7c) with this node's training gate — the pack the host composes (<paramref name="local"/>: the editor's in-process server, no election; <paramref name="joined"/>: DDS + the node's hub — a brain node hosting self-training).</summary>
        public GameplayServerPack ServerPack(Func<Hrot.Common.Infrastructure.HrotNodeContext, DeployServerElection?>? election, Func<Hrot.Common.EntityCreation.EntityCreation?>? creation, bool local = false, bool joined = false)
            => new(election, creation, local, training: Gate, joined: joined);

        /// <summary>
        /// ⭐ CF-6 — the service every training flow calls: the host's, behind the SPOOL when <see cref="TrainingCompositionOptions.SpoolFolder"/> is set (an attempt is written to disk before it is sent; a verify run's fresh host gets its own folder).
        /// Null before <see cref="Start"/>.
        /// </summary>
        public ITrainingService? SpooledService()
        {
            var host = CurrentHost;
            if (host is null) return null;
            if (_o.SpoolFolder is not { } folder) return host.Service;
            if (!ReferenceEquals(host, _spooledFor))
            {
                _spooled = new SpoolingTrainingService(host.Link, folder(Slot?.InRun ?? false), host.Clock);
                _spooledFor = host;
            }
            return _spooled;
        }

        // ── ⭐ CE-3566 (DESIGN_Training_Data_And_Rules §49 DM-2…DM-4) — File › Training management…: start the HTTP host + web app if not running, then open the browser ──

        private readonly object _managementGate = new();
        private System.Threading.Tasks.Task? _publishing;
        private string? _managementNote;

        /// <summary>The port Training management… uses: <c>HROT_TRAINING_HTTP_PORT</c> if set, else <see cref="TrainingHttpComposition.DefaultPort"/>.</summary>
        public int ManagementPort => Http?.Port ?? TrainingHttpComposition.PortOf(_o.HttpPort) ?? _o.ManagementDefaultPort ?? TrainingHttpComposition.DefaultPort;

        /// <summary>The last thing that went wrong (a busy port, a failed publish, no browser) — the item's tooltip; null when nothing did.</summary>
        public string? ManagementNote => _managementNote;

        /// <summary>Why Training management… is greyed (null = enabled): the first-use publish is running, or there is neither a published app nor a source tree to publish it from.</summary>
        public string? TrainingManagementDisabledReason()
        {
            if (Http is not null) return null;
            if (_publishing is { IsCompleted: false }) return "publishing the web app, first time — about a minute";
            if (TrainingHttpComposition.ResolveWebRoot(_o.WebRoot, _o.RepoRoot) is not null || TrainingWebPublish.CanPublish(_o.RepoRoot)) return null;
            return "the web app is not published (scripts/publish-training-web.sh)";
        }

        /// <summary>
        /// Opens the training web app: when the host already listens, <paramref name="openUrl"/> gets its URL at once; else it starts it on <see cref="ManagementPort"/> over the published app —
        /// publishing it first, in the background, when a source checkout has none — and then calls <paramref name="openUrl"/>. ⛔ The ordinary build never publishes (WA-3).
        /// </summary>
        public void OpenTrainingManagement(Action<string> openUrl)
        {
            ArgumentNullException.ThrowIfNull(openUrl);
            lock (_managementGate)
            {
                if (Http is { } running) { openUrl(TrainingHttpComposition.UrlOf(running.Port)); return; }
                if (_publishing is { IsCompleted: false }) return;
                if (TrainingHttpComposition.ResolveWebRoot(_o.WebRoot, _o.RepoRoot) is { } root) { StartAndOpen(root, openUrl); return; }
                if (!TrainingWebPublish.CanPublish(_o.RepoRoot)) { _managementNote = TrainingManagementDisabledReason(); return; }
                string repo = _o.RepoRoot!;
                _publishing = System.Threading.Tasks.Task.Run(async () =>
                {
                    var (published, error) = await TrainingWebPublish.PublishAsync(repo).ConfigureAwait(false);
                    lock (_managementGate)
                    {
                        if (published is null) { _managementNote = error; return; }
                        StartAndOpen(published, openUrl);
                    }
                });
            }
        }

        private void StartAndOpen(string webRoot, Action<string> openUrl)
        {
            int port = ManagementPort;
            try { Http = TrainingHttpComposition.StartOn(() => CurrentHost, port, webRoot); }
            catch (Exception e) when (e is System.Net.HttpListenerException or InvalidOperationException or System.Net.Sockets.SocketException)
            {
                _managementNote = $"port {port} is busy ({e.Message}) — set HROT_TRAINING_HTTP_PORT to another port";
                return;
            }
            _managementNote = null;
            openUrl(TrainingHttpComposition.UrlOf(port));
        }

        public void Dispose() { Http?.Dispose(); Http = null; }
    }
}
