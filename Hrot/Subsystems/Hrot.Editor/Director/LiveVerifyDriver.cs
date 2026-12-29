using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-3525 (docs/DESIGN_Scenario_Regression.md §11.6; marksmanship §25) — the MULTI-PROCESS tier's judge: the SAME <see cref="ScenarioVerification"/> over the SAME
    /// <c>checks.json</c>, run ON THE BRAIN NODE (a CGF with the editor's frame) over its live world, while the muscle runs in another process. A ticker around two existing
    /// classes: <see cref="Start"/> reads the checks and begins the run at the node's sim time, <see cref="Tick"/> (once per <c>EditorSubsystem.Update</c>, on the thread
    /// that owns the world) applies the due rows and observes at <c>rel = simTime − t0</c>, <see cref="Status"/> is what <c>GET /verify/live</c> answers.
    /// ⛔ No golden (a networked run does not repeat, §11.2). ⚠ The time rows behave as in the windowed editor tier — expect load sensitivity (CE-3522).
    /// </summary>
    public sealed class LiveVerifyDriver
    {
        private readonly IVerifyWorld _world;
        private readonly Func<double> _simTime;
        private readonly Func<string, (ScenarioChecks? Checks, IReadOnlyList<string> Problems)> _loadChecks;
        private readonly Func<DateTime> _now;

        private ScenarioVerification? _run;
        private ScenarioChecks? _checks;
        private string _scenario = "";
        private double _t0, _rel;
        private long _polls;
        private DateTime _wallStart;
        private TimeSpan _wallLimit;
        private string _state = "idle";
        private JsonObject? _result;
        private readonly List<string> _problems = new();

        public LiveVerifyDriver(IVerifyWorld world, Func<double> simTime, Func<string, (ScenarioChecks? Checks, IReadOnlyList<string> Problems)> loadChecks, Func<DateTime>? now = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _simTime = simTime ?? throw new ArgumentNullException(nameof(simTime));
            _loadChecks = loadChecks ?? throw new ArgumentNullException(nameof(loadChecks));
            _now = now ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// ⭐ THE ONE ENTRY POINT (shared and unified): every host that serves <c>/verify/live</c> gets its driver HERE — the editor's own service and the CGF brain's runner-composed one — so no host can
        /// lack it or differ (the silent-default rule: a caller that HOLDS the service passes the driver). The host calls <see cref="Tick"/> once per frame on the thread that owns the world.
        /// </summary>
        public static LiveVerifyDriver Attach(Hrot.Editor.DebugApi.DebugApiService service, Func<Fdp.Core.EntityRepository?> world, Func<int, string?> behaviourName,
            Func<Hrot.Training.Station.TrainingHostSlot?>? trainingSlot = null, Action? resetSeats = null, Func<Hrot.Presentation.DebugApi.IClusterMasterControl?>? master = null,
            Func<bool>? inReview = null, Func<int, Hrot.UI.Common.Panels.IDebriefController?>? debriefOf = null, Func<Hrot.Training.Hosting.TrainingHost?>? trainingHost = null, Func<int, IVerifyWorld?>? combatSourceOf = null, Func<Hrot.Common.Infrastructure.NodeFeatures?>? features = null, Func<CarKinem.Trajectory.TrajectoryPoolManager?>? trajectories = null, Func<IReadOnlyList<string>?>? closedEdges = null)
        {
            var verifyWorld = new EditorVerifyWorld(world, new Hrot.UI.Common.Map3D.Director.WorldUnits(world), behaviourName, () => service, trainingSlot, resetSeats, master, inReview, debriefOf, trainingHost, trajectories, closedEdges);
            var driver = new LiveVerifyDriver(verifyWorld, () => service.SimTimeNow, LoadChecksFromSource)
            {
                CombatSourceOf = combatSourceOf, FeaturesOf = features,
                // ⭐ CE-3536 — a do: pause holds the CLUSTER through the node's ONE pause path (PauseTimeIntent, as ⏸ and /sim/pause; the commander's think-pause, CE-4679)
                ClockPaused = () => service.TimePaused, PauseClock = () => service.Pause(), ResumeClock = () => service.Play(),
                ClusterIdle = () => service.ShowsIdle,   // ⭐ CE-3545 — a run whose scenario was unloaded ends at the unload
            };
            service.LiveVerify = driver;
            return driver;
        }

        /// <summary>A scenario's checks.json from the source tree (the lookup the cluster tier uses).</summary>
        public static (ScenarioChecks? Checks, IReadOnlyList<string> Problems) LoadChecksFromSource(string scenario)
        {
            var problems = new List<string>();
            var root = Hrot.ScenarioEditor.Services.CuratedScenarios.TryFindSourceScenariosDirectory();
            if (root is null) return (null, new[] { "no source scenarios directory found" });
            var folder = Fdp.Toolkit.Orchestration.ScenarioFolderIndex.Enumerate(root).FirstOrDefault(f => string.Equals(f.Name, scenario, StringComparison.Ordinal));
            var path = folder.Directory is null ? null : System.IO.Path.Combine(folder.Directory, ChecksJson.FileName);
            if (path is null || !System.IO.File.Exists(path)) return (null, new[] { $"no {ChecksJson.FileName} for '{scenario}'" });
            var checks = ChecksJson.Parse((JsonObject)JsonNode.Parse(System.IO.File.ReadAllText(path))!, scenario, problems);
            return problems.Count > 0 ? (null, problems) : (checks, problems);
        }

        /// <summary>Builds the reader of a muscle's combat log from its debug-API port (the runner passes the cluster tier's <c>ClusterVerifyWorld</c> — one router, not two).</summary>
        public Func<int, IVerifyWorld?>? CombatSourceOf { get; set; }

        /// <summary>
        /// ⭐ The node's feature reader, when the host has a real cluster clock. The editor tier steps EVERY frame itself (<c>StepOnce</c>, preview or live), so the exercise's end — <c>exercise.pause-on-end</c>,
        /// ON by default — pauses a clock the runner steps past anyway. A live driver cannot step a cluster's clock; the SAME rule is to turn pause-on-end OFF for the run (a node override layer, put back when the run ends), so
        /// both tiers judge one checks file under one rule: time keeps coming after the end (the debrief close, an <c>atEnd</c> row).
        /// </summary>
        public Func<Hrot.Common.Infrastructure.NodeFeatures?>? FeaturesOf { get; set; }
        private Hrot.Common.Infrastructure.NodeFeatures? _held;

        private void HoldPauseOnEndOff()
        {
            if (FeaturesOf?.Invoke() is { } f && f.Registry.Available(Hrot.AI.Behaviors.Brains.Objectives.ExercisePauseOnEndSystem.FeatureId))
            { f.SetNodeOverride(Hrot.AI.Behaviors.Brains.Objectives.ExercisePauseOnEndSystem.FeatureId, "{\"Enabled\":false}"); _held = f; }
        }

        private void ReleasePauseOnEnd()
        {
            _held?.ClearNodeOverrides(Hrot.AI.Behaviors.Brains.Objectives.ExercisePauseOnEndSystem.FeatureId);
            _held = null;
        }

        /// <summary>
        /// ⭐ CE-3536 (DESIGN_Scenario_Regression §11.6) — the cluster's clock, for a checks file's <c>do: pause</c>. The editor tier holds its own step for the paused
        /// frames; a live driver steps no clock, so it PAUSES the cluster (<see cref="PauseClock"/>) when a pause begins, counts the paused frames only once the brain's
        /// sim time has stood for <see cref="StandingFrames"/> frames (the pause lands on the cluster's barrier, a few frames late), and resumes (<see cref="ResumeClock"/>)
        /// when they are spent — only a pause it made itself (a user's pause outlives the run). Null ⇒ the pause holds nothing (the old behaviour, a host with no clock).
        /// </summary>
        public Func<bool>? ClockPaused { get; set; }
        /// <summary>⭐ CE-3536 — asks the cluster to pause (see <see cref="ClockPaused"/>).</summary>
        public Action? PauseClock { get; set; }
        /// <summary>⭐ CE-3536 — asks the cluster to resume (see <see cref="ClockPaused"/>).</summary>
        public Action? ResumeClock { get; set; }
        /// <summary>⭐ CE-3536 — frames the sim time must stand before a requested pause counts as held (the regression tier's "its clock standing (3 frames)").</summary>
        public const int StandingFrames = 3;

        // ⭐ CE-3536 — the pause in progress: requested by this run · paused by IT (so it resumes) · held (the sim time stands) · the last sim time and how long it stood
        private bool _pauseAsked, _pausedByUs, _pauseLanded;
        private double _pauseSim;
        private double _lastSim = double.NegativeInfinity;   // ⭐ CE-3546 — the previous frame's sim time (a pause's snap back shows as a drop)
        private int _standing;

        // ⭐ CE-3545 — a review the run did not ask for: the clock last moved (wall) · a review is up · the clock ran when it opened · resume after it · the sim time it returned at · frames since the last resume asked
        private DateTime _clockMovedAt;
        private bool _reviewUp, _reviewFromRunning, _resumeAfterReview;
        private double _reviewReturnSim;
        private int _resumeWait;
        /// <summary>⭐ CE-3545 — frames between two resume asks after a review (the master's snap to L lands a few frames after OperatingLive and pauses again).</summary>
        public const int ResumeEveryFrames = 15;
        /// <summary>⭐ CE-3545 — sim seconds past L before the driver stops watching (the snap to L comes ~0.1 s after OperatingLive, measured; a resume before it is undone).</summary>
        public const double ResumeSettleSeconds = 0.5;
        /// <summary>⭐ CE-3545 — the clock counts as RUNNING when a review opens if it moved within this wall time (the review pauses on the barrier before the mode turns Review).</summary>
        public static readonly TimeSpan ReviewFromRunningWithin = TimeSpan.FromSeconds(3);

        /// <summary>
        /// ⭐ CE-3545 (DESIGN_Scenario_Regression §11.6) — the cluster is Idle. The editor tier steps its own clock on through an empty world to <c>runFor</c>; a live
        /// cluster that unloaded (a closed debrief ends the episode) has nothing to advance, so a run that saw the cluster loaded ends once it has been Idle
        /// <see cref="UnloadedAfter"/> of wall time (a step's own reload passes through Idle), judging its end rows THEN (<c>unloadedAt</c> in the result). Null ⇒ the run waits for runFor (the old behaviour).
        /// </summary>
        public Func<bool>? ClusterIdle { get; set; }
        private bool _wentLive; private DateTime? _idleSince; private double? _unloadedAt;
        /// <summary>⭐ CE-3545 — wall time the cluster must stay Idle before the run counts it as unloaded: a training step's own reload passes through Idle (📐 ~0.4 s, mk-gizmo-visibility on the split), a closed episode stays.</summary>
        public static readonly TimeSpan UnloadedAfter = TimeSpan.FromSeconds(5);

        public bool Running => _state == "running";

        /// <summary>Begins the run of <paramref name="scenario"/>'s checks at the node's sim time; null when started, else why not.</summary>
        public string? Start(string scenario, int? musclePort = null)
        {
            if (Running) return $"a live verify of '{_scenario}' is already running (GET /verify/live).";
            if (string.IsNullOrWhiteSpace(scenario)) return "scenario is required.";
            var (checks, problems) = _loadChecks(scenario);
            if (checks is null) return problems.Count > 0 ? string.Join("; ", problems) : $"no checks.json for '{scenario}'.";
            checks = checks with { GoldenEvery = null };   // ⛔ no golden in this tier
            if (musclePort is { } mp && _world is EditorVerifyWorld ew && CombatSourceOf is { } make) { (ew.CombatSource as IDisposable)?.Dispose(); ew.CombatSource = make(mp); }   // the combat log is the muscle's
            _world.BeginTrainingRun();   // a FRESH training host for the run (as ScenarioVerifyRun does)
            var missing = ScenarioVerification.MissingNames(checks, _world.Units, _world);
            if (missing.Count > 0) { _world.EndTrainingRun(); return string.Join("; ", missing); }
            _checks = checks; _scenario = scenario; _t0 = _simTime(); _lastSim = _t0; _reviewUp = _reviewFromRunning = _resumeAfterReview = false; _wentLive = false; _idleSince = null; _unloadedAt = null; _lastMovedSim = _t0; _clockMovedAt = _now(); _rel = 0; _polls = 0; _result = null; _problems.Clear();
            _run = new ScenarioVerification(checks, golden: null, capture: false, _world, _t0);
            HoldPauseOnEndOff();
            _wallStart = _now(); _wallLimit = TimeSpan.FromSeconds(120 + 6 * checks.RunFor);
            _state = "running";
            return null;
        }

        /// <summary>One frame of the run — call from the thread that owns the world.</summary>
        public void Tick()
        {
            if (_state != "running" || _run is null || _checks is null) return;
            bool over;
            try
            {
                double sim = _simTime();
                if (_pauseAsked && sim < _lastSim) _run.ClusterPauseSnappedBack();   // ⭐ CE-3546 — the pause we asked for landed at the master's earlier instant: the axis follows it
                _lastSim = sim;
                _rel = sim - _t0;
                _run.ApplyDue(_rel);
                HoldThePause(sim);
                FollowTheReview(sim);
                _run.Observe(_rel);
                if (_pauseAsked && _pauseLanded)
                {
                    _run.HoldStep();   // one paused frame spent (the editor tier's HoldsStep, here after the frame's Observe as there)
                    if (!_run.Paused) EndThePause();
                }
                _polls++;
                over = _rel >= _checks.RunFor;
                if (!over && ClusterIdle is { } idle)   // ⭐ CE-3545 — the scenario was UNLOADED (a closed debrief ends the episode): no world is left to advance, so the run ends there
                {
                    if (!idle()) { _wentLive = true; _idleSince = null; }
                    else if (_wentLive && (_idleSince ??= _now()) is var since && _now() - since >= UnloadedAfter) { over = true; _unloadedAt = _rel; }
                }
            }
            catch (Exception e)   // ⛔ never let a verify run kill the node it judges (the host's frame is fatal on an exception): the run ends FAILED with the cause named
            {
                _problems.Add($"the live verify run threw at sim {_rel:0.##} s: {e.GetType().Name}: {e.Message}");
                over = true;
            }
            if (!over && _now() - _wallStart > _wallLimit)
            {
                _problems.Add($"the run reached sim {_rel:0.##} s of {_checks.RunFor} s in its wall limit ({_wallLimit.TotalSeconds:0} s)");
                over = true;
            }
            if (!over) return;
            JsonObject? finished = null;
            try { finished = _run.Finish(Math.Min(_rel, _checks.RunFor), _polls).ToJson(); }
            catch (Exception e) { _problems.Add($"Finish threw: {e.GetType().Name}: {e.Message}"); }
            _result = finished ?? new JsonObject { ["passed"] = false, ["verdicts"] = new JsonArray(), ["problems"] = new JsonArray() };
            if (_unloadedAt is { } ua) _result["unloadedAt"] = Math.Round(ua, 3);   // ⭐ CE-3545 — said, never silent: atEnd was judged at the unload
            if (_problems.Count > 0)
            {
                var all = _result["problems"] as JsonArray ?? new JsonArray();
                foreach (var p in _problems) all.Add(p);
                _result["problems"] = all;
                _result["passed"] = false;
            }
            _world.EndTrainingRun();
            ReleasePauseOnEnd();
            if (_pauseAsked) EndThePause();   // ⛔ never leave the cluster paused by a run that ended
            _run = null; _state = "done";
        }

        /// <summary>⭐ CE-3536 — a pause in progress: ask the cluster once, then mark it held once the sim time has stood <see cref="StandingFrames"/> frames.</summary>
        private void HoldThePause(double sim)
        {
            if (_run is null) return;
            if (!_run.Paused) { _run.PauseHeld = true; return; }
            if (!_pauseAsked)
            {
                _pauseAsked = true; _pauseLanded = PauseClock is null; _standing = 0; _pauseSim = sim;
                _pausedByUs = PauseClock is not null && ClockPaused?.Invoke() != true;
                if (_pausedByUs) PauseClock!();
            }
            else if (!_pauseLanded)
            {
                if (sim == _pauseSim) { if (++_standing >= StandingFrames) _pauseLanded = true; }
                else { _pauseSim = sim; _standing = 0; }
            }
            _run.PauseHeld = _pauseLanded;
        }

        /// <summary>
        /// ⭐ CE-3545 (DESIGN_Scenario_Regression §11.6) — a review (DAR) opened from a RUNNING live run returns to live PAUSED at L (Replay Time Axis §3c: "Live, paused").
        /// The editor tier steps its own clock through that; a live driver steps nothing, so the run would stand at L until its wall limit. ⇒ After a review the run did not
        /// ask for, and only if the clock was running when it opened, the driver resumes the cluster through the node's one pause path (as CE-3536's own pause) — re-asked
        /// every <see cref="ResumeEveryFrames"/> frames until the sim time is <see cref="ResumeSettleSeconds"/> past L (the snap to L lands after OperatingLive and pauses again). ⛔ A clock the user had
        /// paused before the review stays paused. 0 B per frame.
        /// </summary>
        private void FollowTheReview(double sim)
        {
            if (ClockPaused is null || ResumeClock is null || _pauseAsked) return;
            var now = _now();
            if (sim != _lastMovedSim) { _lastMovedSim = sim; _clockMovedAt = now; }
            if (_world.InReview)
            {
                if (!_reviewUp) { _reviewUp = true; _reviewFromRunning = now - _clockMovedAt <= ReviewFromRunningWithin; }
                _resumeAfterReview = false;
                return;
            }
            if (_reviewUp)
            {
                _reviewUp = false;
                _resumeAfterReview = _reviewFromRunning; _reviewReturnSim = sim; _resumeWait = 0;
            }
            if (!_resumeAfterReview) return;
            if (sim >= _reviewReturnSim + ResumeSettleSeconds && !ClockPaused()) { _resumeAfterReview = false; return; }   // past L by enough that the snap to L has landed
            if (ClockPaused() && _resumeWait-- <= 0) { ResumeClock(); _resumeWait = ResumeEveryFrames; }
        }
        private double _lastMovedSim = double.NaN;

        /// <summary>⭐ CE-3536 — the paused frames are spent (or the run ended): resume the pause this run made, and only that one.</summary>
        private void EndThePause()
        {
            if (_pausedByUs) ResumeClock?.Invoke();
            _pauseAsked = _pausedByUs = _pauseLanded = false; _standing = 0;
        }

        /// <summary><c>GET /verify/live</c>: <c>{state, scenario, rel, runFor, steps, passed?, verdicts?, problems?}</c>.</summary>
        public JsonObject Status()
        {
            var o = new JsonObject
            {
                ["state"] = _state, ["scenario"] = _scenario, ["rel"] = Math.Round(_rel, 3),
                ["runFor"] = _checks?.RunFor, ["steps"] = _polls,
            };
            if (_result is { } r)
                foreach (var (k, v) in r) o[k] = v?.DeepClone();
            return o;
        }
    }
}
