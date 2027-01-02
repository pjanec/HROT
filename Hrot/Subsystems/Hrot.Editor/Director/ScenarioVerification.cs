using Hrot.Training.Station;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.ReplayBrowser.Diff;
using Hrot.UI.Common.Map3D.Director;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ <c>CE-4042</c> (docs/DESIGN_Scenario_Regression.md §2) — what the verifier reads and changes in the world, through what the engine
    /// already has: the entity dump (<c>GET /entities/{id}</c>), the shot and burst rows (<c>/combat/shots</c>, <c>/combat/detonations</c>) and
    /// the component edit (<c>POST /entities/{id}/component</c>). ⭐ An interface so the rails verify with no editor. Main thread only.
    /// </summary>
    public interface IVerifyWorld
    {
        EntityRepository? World { get; }

        /// <summary>⭐ CE-5130 — the points (x, y) and length of the ground trajectory <paramref name="trajectoryId"/> the host's mover follows; false = this host holds no pool (the recorded
        /// <c>PathTrace</c> is read instead).</summary>
        bool TryGetPath(int trajectoryId, List<System.Numerics.Vector2> into, out float length) { length = 0f; return false; }

        /// <summary>⭐ CE-4778 (TI-1, docs/DESIGN_Simulated_User_Input.md §8; R-4305) — the world TEST input enters: where a person's does. On a composed / threaded node that is the PRESENTATION world A (the scripted
        /// stations and the fake replicas publish on its bus; the A→S hop carries the events to S, as for a user's station — ⛔ never straight into S, which is how CE-1993 hid); on a single-world host the one world.</summary>
        EntityRepository? InputWorld => World;

        /// <summary>⭐ CE-4746 B-4 — the SIMULATION's world (S on a composed / threaded node, where <see cref="World"/> is the presentation's A): what <c>GET /world/hash</c> hashes, so the verify result's <c>worldHash</c> is the same number.</summary>
        EntityRepository? SimWorld => World;

        /// <summary>The units by name (the director's <see cref="WorldUnits"/>) — ⚠ ONE id per name.</summary>
        IShotWorld Units { get; }

        /// <summary>⭐ EVERY named unit with its network id, two that share a name included (📌 <c>hill-attack</c>'s two "M1 Abrams",
        /// <c>test-fire</c>'s two Bradleys) — a name in a check matches every unit that carries it.</summary>
        IReadOnlyList<(int Id, string Name)> Named();

        /// <summary>⭐ CE-19004 (acro) — where a unit was when <see cref="Named"/> was last read, every unit at the SAME moment; null where the host cannot say (then its own dump is read).</summary>
        System.Numerics.Vector3? PositionNow(int networkId) => null;

        /// <summary>⭐ <c>CE-13290</c> (§25) — the network id of the entity whose <c>RefKey</c> is <paramref name="key"/> (<c>"@Key"</c> in a cue); null when none, or the host cannot say.</summary>
        int? KeyedUnit(string key) => null;

        /// <summary>⭐ <c>CE-13290</c> — the SUMO edges closed now (<c>TrafficRuntime.ClosedEdges</c>); null when this host runs no traffic (an <c>edge</c> cue then fails its row).</summary>
        IReadOnlyList<string>? ClosedEdges() => null;
        /// <summary>⭐ <c>CE-13290</c> — whether the SUMO network has this edge; null = no traffic network here (an <c>edge</c> row fails "no traffic").</summary>
        bool? TrafficEdge(string id) => null;

        /// <summary>⭐ CE-13151 — the network ids of every unit of a TKB type, named or not (the <c>type:&lt;n&gt;</c> selector); empty where the host cannot say.</summary>
        IReadOnlyList<int> OfType(long type) => Array.Empty<int>();

        /// <summary>The name of the unit at entity INDEX <paramref name="index"/> (the dump writes a held handle as <c>"[index, vGen]"</c>);
        /// null when it has none.</summary>
        string? NameOfEntityIndex(int index);

        /// <summary>A behaviour's name by its hash (the <c>task</c> cue).</summary>
        string? BehaviourName(int hash);

        /// <summary>The unit's components as the entity dump writes them (<c>{"Health": {...}, ...}</c>); null when it is gone.</summary>
        JsonObject? Components(int networkId);

        /// <summary>The shot log's rows, newest first (the <c>/combat/shots</c> rows).</summary>
        JsonArray Shots();

        /// <summary>The detonation log's rows, newest first (the <c>/combat/detonations</c> rows).</summary>
        JsonArray Blasts();

        /// <summary>⭐ §24 EO-3 (CE-4809) — the engagement rows (<c>EngagementFigure</c>, one per figure of a trainee's lane: name, site, noShoot, seenAt, downAt, alive; the <c>figures</c> array of <c>/combat/shots</c>). They outlive the figures (a course stop removes them); empty where the host serves none.</summary>
        JsonArray Figures() => new();

        /// <summary>⭐ CE-2515 (drone §9.6) — the drones' sealed flight segments, one row per drone (<c>flights</c> of the <c>/combat/shots</c> reply): name, segments, contiguous, points, firstPointTakeOff, and the sim time of the first point with each event bit.</summary>
        JsonArray Flights() => new();

        /// <summary>⭐ CE-4676 — the reports the brain node's inbox saw, newest first (the <c>GET /squad/reports</c> rows: serial, seenAt, from, to — network
        /// ids — and kind); empty where the host serves none.</summary>
        JsonArray Reports() => new();

        /// <summary>⭐ CE-4679 — a commander seat holds the clock for its mind (think-pause): the run steps no further until it answers. False where
        /// the host has no seats.</summary>
        bool CommanderHoldsClock() => false;

        /// <summary>Patches one component; null when written, else why not.</summary>
        string? SetComponent(int networkId, string component, JsonObject patch);

        /// <summary>⭐ CE-3494 F3 — gives the unit an operator order (a <c>POST /orders</c> item, no <c>networkId</c>); null when accepted, else why not.</summary>
        string? Order(int networkId, JsonObject order) => "this host gives no orders";

        /// <summary>⭐ CE-2504 — the instructor's malfunction request to the unit (a <c>POST /entities/{id}/malfunction</c> body); the request id, or why not.</summary>
        (Guid? RequestId, string? Error) Malfunction(int networkId, JsonObject body) => (null, "this host asks for no malfunctions");

        /// <summary>⭐ CE-2504 — the LATEST outcome this node knows of an edit request (<c>GET /edits/{requestId}</c>): its status and reason; null when none yet.</summary>
        (string Status, string Reason)? EditOutcome(Guid requestId) => null;

        /// <summary>⭐ CE-3494 F3 — resumes the unit's held mission plan (<c>POST /missions/{id}/resume</c>); null when sent, else why not.</summary>
        string? ResumePlan(int networkId) => "this host resumes no plans";

        /// <summary>⭐ Living City S1 — an operator's door command on <c>&lt;terrain&gt;/&lt;building&gt;/&lt;door&gt;</c>; null when sent, else why not.</summary>
        string? Door(string building, string door, Fdp.Toolkit.Terrain.DoorVerb verb) => "this host commands no doors";

        /// <summary>⭐ Living City S1 — switches the unit's emergency beacon (<c>VehicleRequests.SwitchBeacon</c>); null when asked, else why not.</summary>
        string? Beacon(int networkId, bool on) => "this host switches no beacons";

        /// <summary>⭐ CE-11061 — revives the unit (<c>POST /entities/{id}/revive</c>); null when revived or asked of its owner, else why not.</summary>
        string? Revive(int networkId) => "this host revives no units";
        /// <summary>⭐ CE-13143 — the unit reports to its superior (<c>POST /entities/{id}/reports</c>); null = sent.</summary>
        string? Report(int networkId, JsonObject body) => "this host sends no reports";
        /// <summary>⭐ CE-13428 — the instructor inserts an incident (the body of <c>POST /incidents/insert</c>); null = done, else why not.</summary>
        string? InsertIncident(JsonObject body) => "this host inserts no incidents";

        /// <summary>⭐⭐ Simulated devices S1e-2 (DESIGN_Simulated_Devices §5a) — this node's station, driven by the checks (<c>do: possess / control / view</c>);
        /// null where the host has none (a do row then says so).</summary>
        IVerifyStation? Station => null;

        /// <summary>⭐ CE-1996 / TI-4 — a <c>ui</c> do-row on this host's REAL UI (<paramref name="unit"/>: a <c>menu</c> row's unit, resolved by name); null when
        /// queued, else why not. Default: no UI (a headless host) — the row refuses.</summary>
        string? Ui(UiAction ui, int? unit) => "this host draws no UI (headless) — a ui row needs the windowed run (\"windowed\": true, under xvfb)";

        /// <summary>⭐ CE-4767 (§18 ED-1) — the cluster master's control, the one issuer path for an <c>episode</c> do-row; null where the host holds none (a row then says so).</summary>
        Hrot.Presentation.DebugApi.IClusterMasterControl? Master => null;

        /// <summary>⭐ CE-4724 (DESIGN_Scenario_Regression §12 ST2-2) — scripted station <paramref name="n"/> (1…<see cref="ScenarioChecks.MaxScriptedStations"/>): 1 is
        /// <see cref="Station"/>, the node's own; a host with more answers 2…n too. Null where the host has no such station (a do row then says so).</summary>
        IVerifyStation? StationAt(int n) => n == 1 ? Station : null;

        /// <summary>⭐ CE-4723 part 1 (TG-1/TG-3) — the training host this run reads and drives (the editor's, fresh per verify run, TG-5); null where the host has none
        /// (a training row then says so).</summary>
        Hrot.Training.Hosting.TrainingHost? Training => null;

        /// <summary>⭐ CE-4726c (§34 FC-2) — the editor's training seats (the station flows the <c>training</c> flow rows drive); null where the host has none.</summary>
        TrainingSeats? TrainingSeats => null;

        /// <summary>⭐ U-4 — the cluster shows a REVIEW (a During Action Review the product started): the editor's time facade's mode, the one source the trainee station reads; false where the host has none.</summary>
        bool InReview => false;

        /// <summary>⭐ U-2 — the debrief controller the station adapter of station <paramref name="n"/> holds (the <c>flow(n).debrief</c> cue's source); null where there is none.</summary>
        Hrot.UI.Common.Panels.IDebriefController? DebriefOf(int n) => null;

        /// <summary>⭐ CE-4723 (TG-4) — the network id of the man the check-in named <paramref name="checkIn"/> (a scenario's row name) brought; null = none yet.
        /// Backend's CE-4732 implements it from <c>TraineeOf.checkIn</c>.</summary>
        int? TraineeMan(string checkIn) => null;

        /// <summary>⭐ CE-4732 (TG-4) — the network id of the man whose <c>TraineeOf.CheckIn</c> is the SERVICE's check-in id <paramref name="checkInId"/>; null = none.
        /// The verifier maps a row name to that id (its accepted check-in) and asks here when <see cref="TraineeMan"/> knows none.</summary>
        int? TraineeManById(string checkInId) => null;

        /// <summary>⭐ CE-4750 (FS-G8, backend) — <c>who: "cabin:&lt;cabin id&gt;"</c>: the network id of the vehicle carrying <c>CabinOf.Cabin == cabin</c>; null = none (yet, or gone).</summary>
        int? CabinVehicle(string cabin) => null;

        /// <summary>⭐ CE-4750 — <c>cabin:&lt;id&gt;/station:&lt;n&gt;</c>: the device aboard the cabin vehicle's passenger slot <paramref name="station"/> (its device station); null = none.</summary>
        int? CabinStationDevice(string cabin, int station) => null;

        /// <summary>⭐ CE-4723 (TG-5) — a verify run begins: the host builds its fresh training host. No-op where there is none.</summary>
        void BeginTrainingRun() { }

        /// <summary>⭐ CE-4723 — the run ended: the editor's own training host stands again.</summary>
        void EndTrainingRun() { }

        /// <summary>⭐ CE-4724 — every station that exists now, for the per-frame <c>Frame</c> (a station never asked for is not created just to tick).</summary>
        IEnumerable<IVerifyStation> Stations => Station is { } s ? new[] { s } : Array.Empty<IVerifyStation>();

        /// <summary>⭐ S1e-2 — the unit's <c>[UnitMemory]</c> struct named <paramref name="type"/> as JSON (enums by name, an entity as the name of the unit it
        /// holds), read on the unit's BRAIN; null when the unit or the type is unknown here.</summary>
        JsonObject? Memory(int networkId, string type) => null;

        /// <summary>⭐ S1e-2 — the HUD run a view bound to <paramref name="source"/> (a network id) draws in the frame's PUBLISHED primitives: its texts into
        /// <paramref name="texts"/>, the run's primitive count returned (0 = no run); −1 where the host reads no gizmo feed.</summary>
        int HudRun(long source, List<string> texts) => -1;

        /// <summary>⭐ S1e-2 — keeps the host's gizmo feed DRAWING (the headless editor's gate, CE-11045, shuts after an idle spell): called on every
        /// frame of a run whose checks read a HUD, so a <c>hud</c> row judged only later (an <c>atPausedFrame</c> row) reads a drawn frame, not one
        /// published while the gate was shut.</summary>
        void KeepHudFeed() { }

        /// <summary>⭐ U-3 — how many primitives of debug layer <paramref name="layer"/> (and of <paramref name="shape"/>, −1 = any) the host's PUBLISHED gizmo frame holds: the frame is already the layer mask's — a layer the mask hides
        /// has none; −1 where the host reads no gizmo feed.</summary>
        int GizmoCount(byte layer, int shape) => -1;
    }

    /// <summary>
    /// ⭐⭐ Simulated devices S1e-2 (docs/designs/devices/DESIGN_Simulated_Devices.md §5a) — a station the checks drive as a scripted TRAINEE: possess a unit (as
    /// the HTTP possess does), bind its view to a device, and control that device — through the SAME device-frame sender a keyboard, a gamepad or a replica
    /// fills (<c>DeviceInputEncoder</c>, SD-S5v). <see cref="Frame"/> is called on EVERY frame of the run (paused ones too): it sends one frame per device the station
    /// operates, as the real station does each input frame. Main thread.
    /// </summary>
    public interface IVerifyStation
    {
        /// <summary>The station possesses the unit; null when asked, else why not.</summary>
        string? Possess(int networkId);
        /// <summary>The view is bound to the device (a network id; 0 = the plain eye); null when bound, else why not (he does not operate it).</summary>
        string? View(long deviceNetworkId);
        /// <summary>Presses the bound device's buttons by NAME, holds its axes for <c>for</c> s, aims the look; null when taken, else why not.</summary>
        string? Control(StationAction action, double rel);
        /// <summary>One input frame (every frame of the run).</summary>
        void Frame(double rel);
        /// <summary>The network id the station's view is bound to (0 = the plain eye) — the <c>hud</c> cue's <c>"source": "station:1"</c>.</summary>
        long BoundSource { get; }

        /// <summary>⭐ SD-S5v (<c>do: click</c>) — clicks the bound device's HUD button by its element NAME, through the panel's click path; null when clicked, else why not.</summary>
        string? Click(StationAction action, double rel) => "this station cannot click a HUD button";

        /// <summary>⭐ SD-S5e (<c>do: body</c>) — drives the possessed BODY: walk to a unit / point, press USE once on a unit; null when taken, else why not.</summary>
        string? Body(StationAction action, double rel) => "this station cannot drive the body";

        /// <summary>⭐ CE-4726c — the man the station drives now (0 = none), and <see cref="Adopt"/>: drive a man the station's TRAINING SEAT took through the deploy flow (no second possess).</summary>
        int BodyId => 0;
        void Adopt(int networkId) { }
    }

    /// <summary>One expectation's verdict: <see cref="Time"/> is when it held (or, for <c>never</c>, when it was broken).</summary>
    /// <remarks><see cref="Outside"/>: a failed expectation's cue DID hold, but outside its window (at that time) — "it moved" is not
    /// "it never happened", and the report must tell them apart.</remarks>
    /// <remarks>⭐ <c>CE-2458</c> <see cref="By"/>: a broken <c>never</c> over units (<c>cover</c>, <c>still</c>, <c>exposed</c>, <c>field</c>) names the unit that
    /// broke it — a layer-1 realism row is only actionable when it says WHO (📐 uf-car-shootout: "someone stood in sight 15 s").</remarks>
    public sealed record Verdict(string Name, bool Ok, double? Time, string Kind, double? Outside = null, string? By = null, double? Value = null, string? Note = null)
    {
        public JsonObject ToJson() => new()
        {
            ["name"] = Name, ["ok"] = Ok, ["t"] = Time is { } t ? Math.Round(t, 4) : null, ["kind"] = Kind,
            ["heldOutsideItsWindowAt"] = Outside is { } o ? Math.Round(o, 4) : null,
            ["by"] = By,
            ["value"] = Value,   // ⭐ CE-3880 — what a load row measured (s or MB)
            ["note"] = Note,
        };
    }

    /// <summary>
    /// ⭐ <c>CE-4042</c> (§3) — the scenario's conditions in this run: each anchor's, action's and expectation's first time, each <c>never</c>
    /// broken. Read at the checks' sample cadence. A shot holds at its own firing time; a state cue at the sample that sees it.
    /// </summary>
    public sealed class ConditionBook
    {
        private readonly ScenarioChecks _checks;
        private readonly IVerifyWorld _w;
        private double _t0;   // ⭐ CE-6655 — moves back with a mid-run world load (ClockRebased)
        private readonly Dictionary<string, double> _times = new(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _broken = new(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _outside = new(StringComparer.Ordinal);
        private readonly SortedDictionary<long, JsonObject> _shots = new();
        private readonly List<JsonObject> _blasts = new();
        // ⭐ CE-4676 — the reports this node's inbox saw (SquadReportLog), in arrival order: {serial, t (run-relative), from, to, kind}
        private readonly List<JsonObject> _reports = new();
        private long _reportSeen;
        private long _shotFloor = -1, _blastFloor = -1, _blastSeen = -1;
        private Dictionary<int, string> _nameOf = new();
        /// <summary>⭐ CE-3580 — every unit's name seen during the run (a reused id takes the newest): an EVENT row names its units through this, so a unit gone before its
        /// row is read keeps its name (📐 ua-drone-shelter: an FPV is gone the frame after its burst, and its blast row read "shooter 2041" — no "Drone B"). The field cues
        /// keep <see cref="_nameOf"/> (live units only: a gone unit is no member of "all of them").</summary>
        private readonly Dictionary<int, string> _nameEver = new();
        private double _rel;
        private readonly Dictionary<int, JsonObject?> _comps = new();
        // ⭐ CE-2455 — "for": since when each (cue, unit) has held without a break (unit -1 = the cue itself); "still": where each (cue, unit) settled
        private readonly Dictionary<(CheckCue Cue, int Unit), double> _heldSince = new();
        private readonly Dictionary<(CheckCue Cue, int Unit), System.Numerics.Vector2> _settledAt = new();
        private readonly Dictionary<(CheckCue Cue, int Unit), float> _yawAt = new();
        private readonly Dictionary<(CheckCue Cue, int Unit), float> _awayAt = new();   // ⭐ CE-13290 — grows: the distance at `since`
        private readonly CheckCue[] _growsCues;
        private readonly CheckCue[] _everCues;   // ⭐ CE-13446 — every exists cue with ever: its seen set grows every sample
        private readonly CheckCue[] _headingCues;   // ⭐ CE-4774 — every heading cue: its reference yaw is taken every sample, whether or not its row is judged then (an atEnd row is judged once)   // ⭐ CE-4774 — heading: the yaw at `since`
        // ⭐ CE-2456 — the standing vehicles' cover points of THIS sample (the AI's own live rule), built on the first cover cue that asks
        private List<Fdp.Toolkit.Spatial.Eqs.CoverPoint>? _vehiclePoints;
        // ⭐ CE-2458 — the unit that made each per-unit cue hold THIS sample, and who broke each never row
        private readonly Dictionary<CheckCue, int> _holder = new();
        // ⭐⭐ CE-13146 — fighting aboard: the throughwall cues' last place per (cue, unit, vehicle) and who crossed a wall since the last sample (and, for the sample
        //   being judged, during it); the event cues' while intervals (sample intervals in which the inner cue held); the share rows' counted and held seconds
        private readonly CheckCue[] _wallCues, _whileEventCues;
        private readonly Dictionary<(CheckCue Cue, int Unit, int Vehicle), (System.Numerics.Vector3 Local, bool Seated)> _wallPrev = new();
        private HashSet<(CheckCue, int)> _crossed = new(), _crossedNow = new();
        private readonly List<Fdp.Toolkit.Terrain.TerrainWorld.FireCrossing> _wallScratch = new();
        private readonly Dictionary<CheckCue, List<(double Start, double End)>> _whileSpans = new();
        private readonly Dictionary<Expectation, (double Held, double Total)> _shares = new(ReferenceEqualityComparer.Instance);
        private double _prevSample = double.NegativeInfinity;
        private bool _gateShut;   // a while cue is not holding: every Lasted of the gated cue reads false (its for starts again)
        private readonly bool _readsCrossings;
        private readonly Dictionary<long, JsonArray> _crossings = new();
        private readonly Dictionary<string, string> _brokenBy = new(StringComparer.Ordinal);

        /// <param name="t0">The sim time the run started at (rows carry absolute sim times).</param>
        // ⭐ CE-2504 — the malfunction requests this run's do-rows sent: (the unit's network id, the request id), read by the request cue
        private readonly List<(int Unit, Guid RequestId)> _requests = new();

        /// <summary>⭐ CE-2504 — a <c>malfunction</c> do-row sent a request to <paramref name="unit"/>; the <c>request</c> cue reads its outcome.</summary>
        public void Requested(int unit, Guid requestId) => _requests.Add((unit, requestId));

        public ConditionBook(ScenarioChecks checks, IVerifyWorld world, double t0)
        {
            _checks = checks ?? throw new ArgumentNullException(nameof(checks));
            _w = world ?? throw new ArgumentNullException(nameof(world));
            _t0 = t0;
            // ⚠ the logs live beside the world and outlast a load: only what happens from now on counts
            var cues = checks.Expect.Select(e => e.Cue).Concat(checks.Anchors.Values).SelectMany(c => c.Tree()).ToArray();
            _headingCues = cues.Where(c => c.On == "heading").ToArray();
            _everCues = cues.Where(c => c.On == "exists" && c.Ever).ToArray();   // ⭐ CE-13446
            _growsCues = cues.Where(c => c.On == "grows").ToArray();
            _wallCues = cues.Where(c => c.On == "throughwall").ToArray();
            _whileEventCues = cues.Where(c => c.While != null && CheckCue.IsEvent(c.On)).ToArray();
            _readsCrossings = cues.Any(c => c.ThroughText != null || c.NotThrough != null);
            _shotFloor = MaxSeq(world.Shots());
            _hitCues = cues.Any(c => c.On == "shot" && c.Hit != null);
            _blastFloor = MaxSeq(world.Blasts());
        }

        /// <summary>Every name's first time in this run (anchors, actions, expectations).</summary>
        public IReadOnlyDictionary<string, double> Times => _times;

        /// <summary>The rounds of this run (seq ascending), names resolved.</summary>
        public IEnumerable<JsonObject> ShotRows => _shots.Values;

        public IReadOnlyList<JsonObject> BlastRows => _blasts;

        public void Record(string name, double rel) => _times.TryAdd(name, rel);

        /// <summary>⭐ CE-6655 — see <see cref="ScenarioVerification.ClockRebased"/>.</summary>
        public void ClockRebased(double shift) => _t0 -= shift;

        public double? TimeOf(AtExpr? at) => at?.Resolve(n => _times.TryGetValue(n, out var t) ? t : null);

        /// <summary>One sample: the rows since the last, then every anchor and expectation still open. ⭐ S1e-2 — <paramref name="pausedFrame"/>: the n-th
        /// frame of a <c>do: pause</c> (0 = not paused) — an <c>atPausedFrame</c> row is judged on that frame only.</summary>
        public void Observe(double rel, int pausedFrame = 0)
        {
            _rel = rel;
            _memo.Clear();
            _comps.Clear();
            _vehiclePoints = null;
            _holder.Clear();
            _nameOf = _w.Named().GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First().Name);
            foreach (var (id, n) in _nameOf) _nameEver[id] = n;   // ⭐ CE-3580
            // ⭐ CE-2539 — when each named man was first seen dead (a round that strikes a BODY is not a hit on a man: no friendly fire)
            if (_hitCues) foreach (var id in _nameOf.Keys) if (!_diedAt.ContainsKey(id) && HealthOf(id) is <= 0f) _diedAt[id] = rel;
            ReadRows();
            ResolveReferences();
            for (int i = 0; i < _headingCues.Length; i++) CaptureHeading(_headingCues[i]);
            for (int i = 0; i < _everCues.Length; i++) ExistsHolds(_everCues[i]);   // ⭐ CE-13446 — an ever cue sees every sample, whether or not its row is judged then (an atEnd row is judged once)
            for (int i = 0; i < _growsCues.Length; i++) CaptureDistance(_growsCues[i]);
            TrackFrame();
            (_crossed, _crossedNow) = (_crossedNow, _crossed);
            _crossed.Clear();
            foreach (var cue in _whileEventCues) RecordSpan(cue, rel);
            foreach (var (name, cue) in _checks.Anchors)
                if (!_times.ContainsKey(name) && When(cue) is { } t) _times[name] = t;
            foreach (var e in _checks.Expect)
            {
                if (e.AtEnd) continue;
                if (e.AtPausedFrame is { } apf)   // ⭐ S1e-2 — judged on that paused frame only (the sim time stands still there)
                {
                    if (pausedFrame == apf && !_times.ContainsKey(e.Name) && When(e.Cue) is not null) _times[e.Name] = rel;
                    continue;
                }
                double? lo = TimeOf(e.After), hi = TimeOf(e.Before);
                if (e.After is { Anchor: not null } && lo is null) continue;   // its window opens on a beat not seen yet
                if (e.Never)
                {
                    if (SettlesLate(e.Cue)) continue;   // ⭐ CE-3541 — judged on the rows' FINAL state, in Finish
                    if (_broken.ContainsKey(e.Name) || (hi is { } h0 && rel > h0 + 1e-9)) continue;
                    if (When(e.Cue, lo) is { } b && (lo is null || b >= lo - 1e-9) && (hi is null || b <= hi + 1e-9))
                    {
                        _broken[e.Name] = b;
                        if (_holder.TryGetValue(e.Cue, out var who) && _nameOf.TryGetValue(who, out var name)) _brokenBy[e.Name] = name;   // ⭐ CE-2458
                    }
                }
                else if (!_times.ContainsKey(e.Name) && When(e.Cue, lo) is { } t && (lo is null || t >= lo - 1e-9) && (hi is null || t <= hi + 1e-9))
                    _times[e.Name] = t;
                else if (!_times.ContainsKey(e.Name) && !_outside.ContainsKey(e.Name) && When(e.Cue) is { } any)
                    _outside[e.Name] = any;   // held, but not in its window — kept to tell "moved" from "never"
            }
            SampleShares(rel);
            _prevSample = rel;
        }

        /// <summary>
        /// ⭐ CE-3541 (Scenario Regression §11.6) — a <c>never</c> on a SHOT row (<c>shot</c> / <c>hit</c>) is judged on the row's FINAL state, when the run is over: a round is logged when FIRED and
        /// its row is completed IN PLACE (the end point while it flies, the outcome when it lands, and — on a split — the brain's record joined in a round trip later). Judged mid-flight, a
        /// never broke on a row that was not finished yet (📐 <c>mk-engage-record</c> on the split: figureRange null at the shot, 24.006 m in the same row at the end). The break time is the
        /// row's own <c>firedAt</c>, as before.
        /// </summary>
        private static bool SettlesLate(CheckCue c) => c.On is "shot" or "hit";

        /// <summary>The run is over: a last sample, then the <c>atEnd</c> expectations.</summary>
        public void Finish(double rel)
        {
            Observe(rel);
            foreach (var e in _checks.Expect)
            {
                if (!e.Never || e.AtEnd || e.AtPausedFrame is not null || !SettlesLate(e.Cue) || _broken.ContainsKey(e.Name)) continue;
                double? lo = TimeOf(e.After), hi = TimeOf(e.Before);
                if (e.After is { Anchor: not null } && lo is null) continue;
                if (When(e.Cue, lo) is { } b && (lo is null || b >= lo - 1e-9) && (hi is null || b <= hi + 1e-9))
                {
                    _broken[e.Name] = b;
                    if (_holder.TryGetValue(e.Cue, out var who) && _nameOf.TryGetValue(who, out var name)) _brokenBy[e.Name] = name;
                }
            }
            foreach (var e in _checks.Expect.Where(x => x.AtEnd))
                if (e.Cue.On == "share" ? ShareHolds(e) : When(e.Cue) is not null) _times[e.Name] = rel;
        }

        public IReadOnlyList<Verdict> Verdicts() => _checks.Expect.Select(e =>
            // ⭐ CE-5103 — a route cue reads the mover's path in the world (editor tier); a host with none says so rather than failing it
            e.Cue.On == "route" && _w.World is null && _w.SimWorld is null ? new Verdict(e.Name, true, null, "skipped", Note: "the route cue is judged in the editor tier only")
            : e.Cue.On == "fire" && _w.World is null ? new Verdict(e.Name, true, null, "skipped", Note: "the fire cue is judged in the editor tier only")   // ⭐ CE-3904
            // ⭐ CE-13290 — a reference that never resolved (a typo) FAILS the row: a `never` on it would otherwise pass vacuously
            : UnresolvedOf(e) is { } missing ? new Verdict(e.Name, false, null, e.Never ? "never" : e.AtEnd ? "atEnd" : "once", Note: missing)
            : (e.If != null && !_times.ContainsKey(e.If)) || (e.Unless != null && _times.ContainsKey(e.Unless)) ? new Verdict(e.Name, true, null, "skipped")
            : e.AtPausedFrame is { } apf ? new Verdict(e.Name, _times.ContainsKey(e.Name), _times.TryGetValue(e.Name, out var pt) ? pt : null, $"pausedFrame:{apf}")
            : e.Never ? new Verdict(e.Name, !_broken.ContainsKey(e.Name), _broken.TryGetValue(e.Name, out var b) ? b : null, "never",
                                    By: _brokenBy.TryGetValue(e.Name, out var by) ? by : null)
                    : new Verdict(e.Name, _times.ContainsKey(e.Name), _times.TryGetValue(e.Name, out var t) ? t : null, e.AtEnd ? "atEnd" : "once",
                                  _times.ContainsKey(e.Name) ? null : _outside.TryGetValue(e.Name, out var o) ? o : null))
            .ToList();

        // ── the cues ──────────────────────────────────────────────────────────────────────────

        /// <summary>When the cue holds in this run (for an event, the n-th at or after <paramref name="from"/>); null when not (yet).</summary>
        private double? When(CheckCue c, double? from = null)
        {
            // ⭐ CE-13146 — while: a state cue holds only at a sample where the inner cue holds too (its own event filter is InWhile)
            if (c.While is not { } gate || CheckCue.IsEvent(c.On) || c.On == "share") return Holds(c, from);
            bool open = When(gate) is not null;
            _gateShut = !open;
            var t = Holds(c, from);
            _gateShut = false;
            return open ? t : null;
        }

        private double? Holds(CheckCue c, double? from)
        {
            var a = c.Spec;
            switch (c.On)
            {
                case "shot":
                {
                    var rows = _shots.Where(kv => (a.By == null || Is(kv.Value["shooter"], a.By)) && (a.Target == null || Is(kv.Value["target"], a.Target))
                                                        && (c.Hit == null || (Is(kv.Value["hit"], c.Hit) && !OnABody(kv.Value))) && WhereOk(kv.Value, c.Where) && ThroughOk(kv.Key, c))
                        .Select(kv => Rel(kv.Value["firedAt"])).Where(t => InWhile(c, t) && (from is null || t >= from - 1e-9)).ToList();
                    return rows.Count >= a.N ? rows[a.N - 1] : null;
                }
                case "request":   // ⭐ CE-2504 (DESIGN_Malfunctions.md §8b) — the LATEST outcome of a malfunction request a do-row sent to who: its status is one of is, its reason matches
                {
                    var asked = UnitsNamed(a.Who!).ToHashSet();
                    foreach (var (unit, rid) in _requests)
                    {
                        if (!asked.Contains(unit) || _w.EditOutcome(rid) is not { } o) continue;
                        if (a.Is != null && !KindIs(o.Status, a.Is)) continue;
                        if (c.Reason is { } why && !Compare(JsonValue.Create(o.Reason), why.Op, why.Value)) continue;
                        return _rel;
                    }
                    return null;
                }
                case "figure":   // ⭐ §24 EO-3 (CE-4809) — a state cue on the engagement ROWS (they outlive the figure): a row named <who> whose <path> (name · site · noShoot · seenAt · downAt · alive) compares by op; path "count" = how many rows the name matches
                {
                    var frows = _w.Figures().OfType<JsonObject>().Where(r => Is(r["name"], a.Who!)).ToList();
                    bool fok = c.Path == "count" ? Compare(JsonValue.Create(frows.Count), c.Op, c.Value) : frows.Any(r => Compare(r[c.Path!], c.Op, c.Value));
                    return Lasted(c, -1, fok) ? _rel : null;
                }
                case "flight":   // ⭐ CE-2515 (drone §9.6) — a state cue on the drone's SEALED flight segments: the row of the drone named <who>; <path> (segments · contiguous · points · lastIndex · firstPointTakeOff · takeOffAt · touchdownAt · linkLostAt · linkBackAt · malfunctionStartAt · malfunctionEndAt · gpsLostAt · gpsBackAt) compares by op
                {
                    var flrows = _w.Flights().OfType<JsonObject>().Where(r => Is(r["name"], a.Who!)).ToList();
                    return Lasted(c, -1, flrows.Any(r => Compare(r[c.Path!], c.Op, c.Value))) ? _rel : null;
                }
                case "report":   // ⭐ CE-4676 — the n-th report BY a unit (its sender) TO a unit (target), of a kind (is: "Spot" or ["Spot", "Contact"])
                {
                    var rows = _reports.Where(r => (a.By == null || Is(r["from"], a.By)) && (a.Target == null || Is(r["to"], a.Target))
                                                   && (a.Is == null || KindIs(r["kind"]?.ToString(), a.Is)))
                        .Select(r => Num(r["t"])!.Value).Where(t => InWhile(c, t) && (from is null || t >= from - 1e-9)).ToList();
                    return rows.Count >= a.N ? rows[a.N - 1] : null;
                }
                case "radio":   // ⭐ CE-13499 — the n-th dispatch-radio line: of a kind (is), with this in its words (says); overlap: two lines on air at once
                {
                    var rows = _reports.Where(r => r["line"] is not null && (a.By == null || Is(r["from"], a.By)) && (a.Target == null || Is(r["to"], a.Target))
                                                   && (a.Is == null || KindIs(r["kind"]?.ToString(), a.Is))
                                                   && (c.Says == null || r["line"]!.ToString().Contains(c.Says, StringComparison.OrdinalIgnoreCase)));
                    if (c.Overlap) rows = rows.Where(r => _reports.Any(o => !ReferenceEquals(o, r) && o["line"] is not null && Num(o["t"]) <= Num(r["t"]) && Num(o["serial"]) < Num(r["serial"])
                                                                            && Num(o["t"]) + Num(o["seconds"]) > Num(r["t"]) + 1e-6));
                    var times = rows.Select(r => Num(r["t"])!.Value).Where(t => InWhile(c, t) && (from is null || t >= from - 1e-9)).ToList();
                    return times.Count >= a.N ? times[a.N - 1] : null;
                }
                case "blast":
                {
                    var rows = _blasts.Where(r => (a.By == null || Is(r["shooter"], a.By)) && WhereOk(r, c.Where) && VictimsOk(r, c))
                        .Select(r => Num(r["seenAt"])!.Value).Where(t => InWhile(c, t) && (from is null || t >= from - 1e-9)).ToList();
                    return rows.Count >= a.N ? rows[a.N - 1] : null;
                }
                case "hit":
                {
                    if (a.Target == null) return null;
                    var hits = _shots.Values.Where(r => r["outcome"]?.ToString() == "Hit" && Is(r["hit"], a.Target)).Select(r => Rel(r["firedAt"]))
                        // ⭐ a burst that STRUCK the unit (a drone's dive, a round's warhead on it) — as AnchorBook.Hit reads it — or hurt it
                        .Concat(_blasts.Where(r => Is(r["struck"], a.Target)
                                                   || r["effects"] is JsonArray fx && fx.Any(x => Is(x?["entity"], a.Target) && Num(x?["totalDamage"]) > 0))
                                       .Select(r => Num(r["seenAt"])!.Value))
                        .Where(t => InWhile(c, t) && (from is null || t >= from - 1e-9)).OrderBy(t => t).ToList();
                    return hits.Count >= a.N ? hits[a.N - 1] : null;
                }
                case "field":
                {
                    var units = UnitsNamed(a.Who!).ToList();
                    if (c.SinceEach is { } sinceEach) units = units.Where(id => SinceOpen(c, sinceEach, id)).ToList();   // ⭐ CE-13049 — each from when it held for him
                    if (c.Dead) units = units.Where(id => HealthOf(id) is <= 0f).ToList();   // ⭐ CE-4672 — only the dead the name matches
                    if (c.Fighting) units = units.Where(InTheFight).ToList();                // ⭐ CE-2455 — only the men still in the fight
                    var want = c.Value is JsonValue v && v.ToString() == "$now" ? JsonValue.Create(_rel + _t0) : c.Value;
                    // ⭐ S1e-2 — with memory: the unit's [UnitMemory] struct by name, read on its brain, instead of its dumped components
                    int held = units.Count(id => Lasted(c, id, FieldHolds(FieldSource(c, id), c.Path!, c.Op, want, c.Elements, c.Where)
                                                 && c.Also.All(x => FieldHolds(FieldSource(c, id), x.Path, x.Op, x.Value, 1))));   // ⭐ CE-2443 — the same unit meets every "also" too · CE-2455 for
                    return Quantified(c.Quantifier, units.Count, held) ? _rel : null;
                }
                case "knowledge":
                    return Lasted(c, -1, _w.World is { } kw && KnowledgeHolds(kw, c)) ? _rel : null;
                case "window":
                    return Lasted(c, -1, _w.World is { } ww && (c.Of != null ? FrameWindowHolds(ww, c) : WindowHolds(ww, c))) ? _rel : null;
                case "aboard":
                    return AboardHolds(c) ? _rel : null;       // ⭐ CE-13146 — per unit
                case "crossing":
                    return CrossingHolds(c) ? _rel : null;     // ⭐ CE-13366 — a crossing that HAPPENED (latched at its start)
                case "pops":
                    return PopsHolds(c) ? _rel : null;         // ⭐ CE-13447 — for PopSeconds after it happened
                case "throughwall":
                    return ThroughWallHolds(c) ? _rel : null;  // ⭐ CE-13146 — per unit
                case "bearing":
                    return BearingHolds(c) ? _rel : null;      // ⭐ CE-13146 — per unit
                case "share":
                    return null;                               // ⭐ CE-13146 — judged at the end (ShareHolds)
                case "route":
                    return RouteHolds(c) ? _rel : null;        // ⭐ CE-5130 — per unit
                case "near" when c.In != null:
                    return NearInHolds(c) ? _rel : null;       // ⭐ CE-13146 — per unit, in the vehicle's frame
                case "solid":   // ⭐ CE-11116 — a solid building (garage, shed) standing / collapsed, as the record says
                    return Lasted(c, -1, _w.World is { } sw && SolidHolds(sw, c)) ? _rel : null;
                case "far":
                case "close":
                    return DistanceHolds(c) ? _rel : null;   // ⭐ CE-13290 — counted per unit, `for` per unit
                case "grows":
                    return GrowsHolds(c) ? _rel : null;
                case "indoors":
                    return IndoorsHolds(c) ? _rel : null;
                case "edge":
                    return Lasted(c, -1, EdgeHolds(c)) ? _rel : null;
                case "door":
                    return Lasted(c, -1, DoorHolds(c)) ? _rel : null;
                case "between":
                    return Lasted(c, -1, BetweenHolds(c)) ? _rel : null;
                case "cover":
                    return CoverHolds(c) ? _rel : null;      // per unit (CE-2455 for)
                case "fire":
                    return Lasted(c, -1, FireHolds(c)) ? _rel : null;   // ⭐ CE-3904 (flame §9) — a fire burns near a point
                case "exists":
                    return ExistsHolds(c) ? _rel : null;     // ⭐ CE-13113 — how many live entities the name matches
                case "land":
                    return LandHolds(c) ? _rel : null;       // ⭐ CE-13113 — per unit
                case "heading":
                    return HeadingHolds(c) ? _rel : null;    // ⭐ CE-4774 — per unit
                case "grade":
                    return GradeHolds(c) ? _rel : null;      // ⭐ CE-13004 — per unit
                case "still":
                    return StillHolds(c) ? _rel : null;      // ⭐ CE-2455 — per unit
                case "exposed":
                    return ExposedHolds(c) ? _rel : null;    // ⭐ CE-2456 — per unit
                case "flicker":
                    return FlickerHolds(c) ? _rel : null;    // ⭐ CE-2539 — per unit (the realism pack)
                case "slow":
                    return SlowHolds(c) ? _rel : null;       // ⭐ CE-2539 — per unit
                case "perceives":
                    return PerceivesHolds(c) ? _rel : null;  // ⭐ CE-2476 — per unit
                case "bunched":
                    return Lasted(c, -1, BunchedHolds(c)) ? _rel : null;
                case "inhull":
                    return InHullHolds(c) ? _rel : null;       // ⭐ CE-13490 — per unit
                case "touch":
                    return Lasted(c, -1, TouchHolds(c)) ? _rel : null;   // ⭐ CE-18128
                case "hud":
                    return Lasted(c, -1, HudHolds(c)) ? _rel : null;   // ⭐ S1e-2
                case "gizmo":
                    return Lasted(c, -1, c.Path is { } gp && GizmoCue.TryParse(gp, out byte gl, out int gs) && c.Count is { } gc && (c.InReview is not { } wantReview || _w.InReview == wantReview) && _w.GizmoCount(gl, gs) is var gn && gn >= 0 && Compare(JsonValue.Create(gn), gc.Op, gc.Value)) ? _rel : null;   // ⭐ U-3
                case "audio":
                    return Lasted(c, -1, c.Path is { } ap && AudioCue.TryParse(ap, out long audioType) && c.Count is { } ac && Compare(JsonValue.Create(Hrot.UI.Common.Audio.SoundVerifyLog.Count(audioType, c.Source)), ac.Op, ac.Value)) ? _rel : null;   // ⭐ R-4277 — the mixer's log of what STARTED
                case "face":
                    return Lasted(c, -1, c.Path is { } fp && FaceCue.TryParse(fp, out int faceType) && Compare(JsonValue.Create(Hrot.UI.Common.Map3D.TargetFacePictures.Loaded(faceType)), c.Op, c.Value)) ? _rel : null;   // ⭐ U-1c
                case "view":
                    return Lasted(c, -1, ViewHolds(c)) ? _rel : null;   // ⭐ CE-4751 (SV-6) — what a cabin position's display shows
                case "training":
                    return Lasted(c, -1, TrainingHolds(c)) ? _rel : null;   // ⭐ CE-4723 part 1 (TG-3) — a value read through the training service
                default:
                {
                    // a task cue may name several behaviours: any of them
                    var b = SpecOf(c);   // ⭐ CE-13290 — near "@Key": the key's position this sample
                    var specs = b.Is is JsonArray many ? many.Select(x => b with { Is = x?.DeepClone() }) : new[] { b };
                    // ⭐ CE-4732 (backend, cross-lane) — "trainee:<row>" is no NAME the world's unit table knows (the man exists only after the check-in):
                    //   it is resolved by UnitsNamed and read per unit below, as the field cue reads it. ⛔ Before, a live near / task cue on it read false.
                    // ⭐⭐ CE-13383 — a COUNTED near / task / side / health / embark / gesture cue (all · atLeast:n · atLeast:P%) counts the units the name matches, each
                    //   judged by the same per-unit test. ⛔ Before, the quantifier was parsed and IGNORED: "atLeast:250 near the point" held when ONE unit was there
                    //   (29 rows in 22 scenarios read "any" while saying "all" / "atLeast"; 📌 found by S6's gate probe, 290 "out" at 5.5 s).
                    if (c.Quantifier != "any" && a.Who is { } countedWho)
                    {
                        int units = 0, held = 0;
                        var world_ = _w.World;
                        foreach (var id in UnitsNamed(countedWho))
                        {
                            bool on;
                            if (world_ != null)
                            {
                                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world_);
                                if (e.IsNull) continue;
                                on = specs.Any(s => AnchorBook.HoldsOn(s, world_, e, _w.BehaviourName));
                            }
                            else
                            {
                                if (Components(id) is not { } comps) continue;
                                on = specs.Any(s => StateHolds(s, comps));
                            }
                            units++;
                            if (Lasted(c, id, on)) held++;
                        }
                        return Quantified(c.Quantifier, units, held) ? _rel : null;
                    }
                    if (_w.World is { } world && !TraineeRef.Is(a.Who ?? "") && !CabinRef.Is(a.Who)) return Lasted(c, -1, specs.Any(s => AnchorBook.HoldsFor(s, world, _w.Units, _w.BehaviourName))) ? _rel : null;
                    // ⭐ RT-5 (R-3094) — a world with no repository (the cluster tier reads a node over HTTP): the SAME value comparisons
                    //   (AnchorBook's TaskHolds / SideHolds / HealthHolds / EmbarkHolds / GestureHolds, CE-4117 N6) on the unit's dumped components.
                    //   ⛔ Before, every near / task / side / health / embark / gesture cue silently read false there.
                    var who = UnitsNamed(a.Who!).ToList();
                    return Lasted(c, -1, specs.Any(s => who.Any(id => Components(id) is { } comps && StateHolds(s, comps)))) ? _rel : null;
                }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-4624</c> (Minefields MR-19, R-4277) — what <see cref="CheckCue.Side"/> knows of the minefield <see cref="AnchorSpec.Who"/> names, as the side's
        /// own readers see it (<see cref="Fdp.Toolkit.Terrain.PlaceKnowledgeTable"/>, the union of every node's records): <c>Marked</c> holds when the side knows it in full
        /// (marked, or known at start); a cell state holds when the COUNT of the field's grid cells the side knows in that state compares by <c>op</c> / <c>value</c>.
        /// For any field the name matches.
        /// </summary>
        private bool KnowledgeHolds(EntityRepository world, CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Side is null || !Enum.TryParse<ForceId>(c.Side, true, out var force)) return false;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Minefield>()) return false;
            var state = c.Spec.Is is JsonValue sv ? sv.ToString() : "";
            var table = Fdp.Toolkit.Terrain.PlaceKnowledgeTable.Of(world);
            var outline = new List<System.Numerics.Vector2>();
            foreach (var id in UnitsNamed(who))
            {
                var field = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (field.IsNull || !world.HasComponent<Fdp.Toolkit.Terrain.Minefield>(field)) continue;
                if (state == "Marked") { if (table.Marked((int)force, field)) return true; continue; }
                if (state == "Lane")   // ⭐ CE-2443 (MF-10) — the lane is in the side's knowledge as a lane RECORD of its side (a marked field reads every cell known-mined)
                {
                    if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MinefieldLanes>() || !Fdp.Toolkit.Terrain.MinefieldIds.TryGuid(world, field, out var fg)) continue;
                    var lanes = new List<Fdp.Toolkit.Terrain.LaneItem>();
                    Fdp.Toolkit.Terrain.MinefieldLanesSystem.LanesOf(world, fg, lanes);
                    int own = 0;
                    foreach (var l in lanes) if (l.SidePlus1 == (int)force + 1) own++;
                    if (Compare(JsonValue.Create(own), c.Op, c.Value)) return true;
                    continue;
                }
                if (!Enum.TryParse<Fdp.Toolkit.Terrain.MineCellKnowledge>(state, out var want)) return false;
                outline.Clear();
                if (!Fdp.Toolkit.Terrain.MinefieldKnowledgeOps.TryOutline(world, field, outline, out var anchor)) continue;
                var g = Fdp.Toolkit.Terrain.MinefieldKnowledgeOps.Grid(world.GetComponentRO<Fdp.Toolkit.Terrain.Minefield>(field), anchor, outline);
                int n = 0;
                for (int r = 0; r < g.Rows; r++)
                    for (int col = 0; col < g.Cols; col++)
                        if (table.Knows((int)force, field, col, r) == want) n++;
                if (Compare(JsonValue.Create(n), c.Op, c.Value)) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-5033</c> (glass windows, docs/DESIGN_Glass_Windows.md §7) — a <c>window</c> cue: some glazed window of <see cref="CheckCue.Building"/> (or, with a
        /// <c>point</c>, the one whose pane is nearest to it horizontally, within <c>within</c> m — default 3) is in the state <c>is</c> names, as the world's own
        /// readers see it (<c>DoorStates.Windows</c>, the union of every node's records): <c>intact</c> = never hit, <c>cracked</c> = at least <c>n</c> hits (default 1)
        /// and not broken, <c>broken</c>.
        /// </summary>
        private bool WindowHolds(EntityRepository world, CheckCue c)
        {
            if (c.Building is not { } key || !world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return false;
            var terrain = world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            if (terrain == null) return false;
            int building = Fdp.Toolkit.Terrain.BuildingDamages.IndexOfKey(terrain, key);
            if (building < 0) return false;
            return AnyPane(terrain, building, WindowsNow(world), c);
        }

        /// <summary>⭐ CE-13146 — <c>window</c> with <c>of</c>: a pane of the vehicle's own layout (<c>point</c> in the vehicle's frame), its state read from the
        /// frame's window table (<c>FramePose.Doors.Windows</c>; null until CE-3754 ⇒ every pane is intact).</summary>
        private bool FrameWindowHolds(EntityRepository world, CheckCue c)
        {
            if (c.Of is not { } of || Frames(world) is not { } frames) return false;
            foreach (var id in UnitsNamed(of))
            {
                int at = frames.IndexOf(new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world));
                if (at < 0) continue;
                ref readonly var pose = ref frames[at];
                if (AnyPane(pose.Pieces.Local, pose.Pieces.Building, pose.Doors?.Windows, c)) return true;
            }
            return false;
        }

        /// <summary>The ONE pane test of the two <c>window</c> forms: some glazed window of <paramref name="building"/> (or, with a <c>point</c>, the one whose pane is
        /// nearest to it horizontally, within <c>within</c> m) is in the state the cue names.</summary>
        private bool AnyPane(Fdp.Toolkit.Terrain.TerrainWorld terrain, int building, Fdp.Toolkit.Terrain.WindowTable? windows, CheckCue c)
        {
            string state = c.Spec.Is is JsonValue sv ? sv.ToString() : "";
            int hits = c.Spec.N;
            float within = c.Spec.Within;
            var panes = terrain.PaneLeaves;
            if (c.PointKey != null && PointOf(c) is null) return false;   // ⭐ CE-13290 — an unknown key names no pane (never "any pane")
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < panes.Count; i++)
            {
                if (panes[i].Building != building) continue;
                var (panel, opening) = terrain.Panes[i];
                if (PointOf(c) is { } p)
                {
                    float d = System.Numerics.Vector2.Distance((panes[i].Min + panes[i].Max) * 0.5f, new System.Numerics.Vector2(p.X, p.Y));
                    if (d <= within && d < bestD) { bestD = d; best = i; }
                    continue;
                }
                if (WindowIs(windows, panel, opening, state, hits)) return true;
            }
            return best >= 0 && WindowIs(windows, terrain.Panes[best].Panel, terrain.Panes[best].Opening, state, hits);
        }

        /// <summary>
        /// ⭐ <c>CE-11116</c> — a <c>solid</c> cue: the solid building labelled <c>building</c> (the terrain label, or <c>"&lt;terrain&gt;/&lt;label&gt;"</c>) is <c>collapsed</c> (a <see cref="Fdp.Toolkit.Terrain.SolidDamage"/> record names its
        /// key, as every reader sees it) or <c>standing</c>. ⚠ Read from the BASE world's prisms, the world a bake replaces: a baked world holds the mound, not the solid — the cue reads the collapsed set first.
        /// </summary>
        private bool SolidHolds(EntityRepository world, CheckCue c)
        {
            if (c.Building is not { } key || !world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return false;
            var terrain = world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            if (terrain == null) return false;
            string label = key.Contains('/') ? key[(key.LastIndexOf('/') + 1)..] : key;
            var solids = world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.SolidDamage>() ? Fdp.Toolkit.Terrain.CollapsedSolids.Fresh(world) : null;
            bool want = c.Spec.Is is JsonValue sv && sv.ToString() == "collapsed";
            foreach (var p in terrain.Prisms)
            {
                // the standing solid (the base world) or its mound (the baked world: the label + " (rubble)")
                bool body = p.Label == label && Fdp.Toolkit.Terrain.SolidBuildings.IsSolid(p) && !Fdp.Toolkit.Terrain.SolidBuildings.IsRoofCap(p);
                bool mound = p.Label == label + Fdp.Toolkit.Terrain.SolidBuildings.RubbleSuffix;
                if (!body && !mound) continue;
                bool collapsed = mound || (solids != null && solids.Collapsed(p));
                if (collapsed == want) return true;
            }
            return false;
        }

        // the windows read from the components THIS sample (a judge, never per frame of the sim — the cached view table is the sim's)
        private static Fdp.Toolkit.Terrain.WindowTable? WindowsNow(EntityRepository world)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.WindowDamage>() ? Fdp.Toolkit.Terrain.WindowTable.Fresh(world) : null;

        private static bool WindowIs(Fdp.Toolkit.Terrain.WindowTable? windows, int panel, int opening, string state, int hits)
        {
            Fdp.Toolkit.Terrain.WindowEntry e = default;
            bool known = windows != null && windows.TryGet(panel, opening, out e);
            return state switch
            {
                "intact" => !known,
                "cracked" => known && !e.Broken && e.Hits >= hits,
                "broken" => known && e.Broken,
                _ => false,
            };
        }

        /// <summary>
        /// ⭐ CE-10002 (air combat RV-15, R-10012) — <c>far</c> / <c>close</c>: some unit <see cref="AnchorSpec.Who"/> names is more than (<c>far</c>) /
        /// within (<c>close</c>) <see cref="CheckCue.M"/> of the unit <see cref="CheckCue.From"/> names (3-D; the nearest of them) or of
        /// <see cref="AnchorSpec.Point"/> (horizontal). A dead or absent unit holds nothing. ⭐ CE-9009 — through <see cref="PositionOf"/>, so it holds in the
        /// cluster tier too (⛔ before, it read only a live repository and never held there).
        /// </summary>
        private bool DistanceHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            bool far = c.On == "far";
            var point = c.From == null ? PointOf(c) : null;
            if (c.From == null && point == null) return false;
            if (c.Around > 0) return AroundHolds(c, who);
            bool counted = c.Quantifier != "any";   // ⭐ CE-13290 — all / atLeast count the live units (as land does); "any" keeps reading whoever is there
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;   // ⭐ CE-2466 — a dead man cannot walk back in: only the men still in the fight
                if (counted && HealthOf(id) is <= 0f) continue;
                if (c.Gesturing != null && !Gestures(c, id)) continue;
                if (PositionOf(id) is not { } at) continue;
                units++;
                float d = float.MaxValue;
                if (c.From != null)
                {
                    foreach (var fid in UnitsNamed(c.From))
                        if (fid != id && PositionOf(fid) is { } f) d = MathF.Min(d, System.Numerics.Vector3.Distance(at, f));
                }
                else if (point is { } p) d = System.Numerics.Vector2.Distance(new System.Numerics.Vector2(at.X, at.Y), p);
                if (Lasted(c, id, d != float.MaxValue && (far ? d > c.M : d <= c.M))) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        private bool Gestures(CheckCue c, int id)
            => Components(id) is { } comps && string.Equals(At(comps, "Demeanour.Kind")?.ToString(), c.Gesturing, StringComparison.OrdinalIgnoreCase);

        /// <summary>⭐ <c>CE-13436</c> — <c>close</c> with <c>around</c>: at least <see cref="CheckCue.Around"/> of the live units <c>who</c> names (making <see cref="CheckCue.Gesturing"/>, when asked) are within
        /// <see cref="CheckCue.M"/> of the SAME unit <see cref="CheckCue.From"/> names; <c>for</c> is per such unit. 📌 Several medics treating one casualty (the user, watching `lc-showcase-square`).</summary>
        private bool AroundHolds(CheckCue c, string who)
        {
            var at = new List<(int Id, System.Numerics.Vector3 At)>();
            foreach (var id in UnitsNamed(who))
                if (HealthOf(id) is not <= 0f && (c.Gesturing == null || Gestures(c, id)) && PositionOf(id) is { } p) at.Add((id, p));
            bool any = false;
            foreach (var fid in UnitsNamed(c.From!))
            {
                if (PositionOf(fid) is not { } f) continue;
                int n = 0;
                for (int i = 0; i < at.Count; i++) if (at[i].Id != fid && System.Numerics.Vector3.Distance(at[i].At, f) <= c.M) n++;
                any |= Lasted(c, fid, n >= c.Around);
            }
            return any;
        }

        /// <summary>⭐ <c>CE-13290</c> (§25) — the cue's point this sample: the <c>@Key</c> entity's position (horizontal), else the number pair; null when the key names nothing.</summary>
        private System.Numerics.Vector2? PointOf(CheckCue c)
        {
            if (c.PointKey is not { } key) return c.Spec.Point;
            return _w.KeyedUnit(key) is { } id && PositionOf(id) is { } at ? new System.Numerics.Vector2(at.X, at.Y) : null;
        }

        private AnchorSpec SpecOf(CheckCue c) => c.PointKey == null ? c.Spec : c.Spec with { Point = PointOf(c) };

        /// <summary>⭐ <c>CE-13290</c> — the distance of unit <paramref name="id"/> from what a <c>grows</c> cue measures from: a unit (or <c>@Key</c>) in 3-D, a pair / point horizontally.</summary>
        private float? DistanceFrom(CheckCue c, int id)
        {
            if (PositionOf(id) is not { } at) return null;
            if (c.From != null)
            {
                float best = float.MaxValue;
                foreach (var fid in UnitsNamed(c.From))
                    if (fid != id && PositionOf(fid) is { } f) best = MathF.Min(best, System.Numerics.Vector3.Distance(at, f));
                return best == float.MaxValue ? null : best;
            }
            return (c.FromPoint ?? PointOf(c)) is { } p ? System.Numerics.Vector2.Distance(new System.Numerics.Vector2(at.X, at.Y), p) : null;
        }

        /// <summary>⭐ <c>CE-13290</c> — the first sample once <c>since</c> has happened is each unit's reference distance (the <c>heading</c> pattern).</summary>
        private void CaptureDistance(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Since is not { } since || !_times.ContainsKey(since)) return;
            foreach (var id in UnitsNamed(who))
                if (!_awayAt.ContainsKey((c, id)) && DistanceFrom(c, id) is { } d) _awayAt[(c, id)] = d;
        }

        /// <summary>⭐ <c>CE-13290</c> — <c>grows</c>: the unit's distance now minus its distance at <c>since</c> is at least <c>by</c> metres; counted by the quantifier.</summary>
        private bool GrowsHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Since is not { } since || !_times.ContainsKey(since)) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                if (DistanceFrom(c, id) is not { } now) continue;
                if (!_awayAt.TryGetValue((c, id), out var then)) { _awayAt[(c, id)] = now; then = now; }
                units++;
                if (Lasted(c, id, now - then >= c.GrowBy)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        // ── ⭐ CE-13290 — the cues' references to the world (a building label, a door id, a SUMO edge) ──

        private readonly Dictionary<CheckCue, string> _unresolved = new(ReferenceEqualityComparer.Instance);   // never resolved yet, and why
        private readonly HashSet<CheckCue> _resolved = new(ReferenceEqualityComparer.Instance);
        private CheckCue[]? _referenceCues;

        private static void AddReferenceCues(CheckCue? c, List<CheckCue> into)
        {
            if (c is null) return;
            if (c.On is "edge" or "door" || (c.On == "indoors" && c.Building != null)) into.Add(c);
            AddReferenceCues(c.While, into);
            AddReferenceCues(c.Inner, into);
        }

        /// <summary>Every sample, for each cue whose reference has not resolved yet: a terrain or a traffic net that arrives late resolves it then.</summary>
        private void ResolveReferences()
        {
            if (_referenceCues is null)
            {
                var all = new List<CheckCue>();
                foreach (var e in _checks.Expect) AddReferenceCues(e.Cue, all);
                foreach (var a in _checks.Anchors.Values) AddReferenceCues(a, all);
                _referenceCues = all.ToArray();
            }
            for (int i = 0; i < _referenceCues.Length; i++)
            {
                var c = _referenceCues[i];
                if (_resolved.Contains(c)) continue;
                if (Missing(c) is { } why) _unresolved[c] = why;
                else { _resolved.Add(c); _unresolved.Remove(c); }
            }
        }

        /// <summary>Why the cue's reference does not resolve now; null when it does.</summary>
        private string? Missing(CheckCue c)
        {
            if (c.On == "edge")
                return _w.TrafficEdge(c.Edge!) switch { null => $"no traffic (edge '{c.Edge}')", false => $"no SUMO edge '{c.Edge}'", _ => null };
            if (TerrainOfWorld() is not { } terrain) return $"no terrain world here to resolve building '{c.Building}'";
            string label = LabelOf(c.Building!);
            bool found = false;
            for (int i = 0; i < terrain.Buildings.Count && !found; i++) found = terrain.Buildings[i].Label == label;
            if (!found) return $"no building '{label}' in terrain '{terrain.Name}'";
            if (c.On != "door") return null;
            return _w.World is { } world && world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()
                   && !Fdp.Toolkit.Terrain.TerrainObjects.Find(world, Fdp.Toolkit.Terrain.TerrainObjects.DoorKey(terrain.Name, label, c.Door!)).IsNull
                ? null : $"no door '{c.Door}' in building '{label}'";
        }

        private static string LabelOf(string key) => key.Contains('/') ? key[(key.LastIndexOf('/') + 1)..] : key;

        /// <summary>The first unresolved reference a row depends on: its own cue's, or that of an anchor its window or condition names.</summary>
        private string? UnresolvedOf(Expectation e)
        {
            if (_unresolved.Count == 0) return null;
            return Of(e.Cue) ?? Anchor(e.After?.Anchor) ?? Anchor(e.Before?.Anchor) ?? Anchor(e.If) ?? Anchor(e.Unless);

            string? Anchor(string? name) => name != null && _checks.Anchors.TryGetValue(name, out var a) ? Of(a) : null;
            string? Of(CheckCue? c) => c is null ? null : _unresolved.TryGetValue(c, out var why) ? why : Of(c.While) ?? Of(c.Inner);
        }

        /// <summary>⭐ <c>CE-13290</c> — <c>indoors</c>: the live unit is inside a non-solid building (<c>BuildingLayoutCache.BuildingAt</c>), the one labelled <c>building</c> when the cue names one. Editor tier only.</summary>
        private bool IndoorsHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || TerrainOfWorld() is not { } terrain) return false;
            string? label = c.Building is { } key ? LabelOf(key) : null;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                if (HealthOf(id) is <= 0f || PositionOf(id) is not { } at) continue;
                units++;
                int b = Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new System.Numerics.Vector2(at.X, at.Y), at.Z);
                if (Lasted(c, id, b >= 0 && (label == null || terrain.Buildings[b].Label == label))) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ <c>CE-13290</c> — <c>edge</c>: the SUMO edge is in the closed set (<c>closed</c>) or not (<c>open</c>). Nothing holds where no traffic runs or the net has no such edge.</summary>
        private bool EdgeHolds(CheckCue c)
        {
            if (c.Edge is not { } edge || _w.TrafficEdge(edge) != true || _w.ClosedEdges() is not { } closed) return false;
            bool isClosed = false;
            for (int i = 0; i < closed.Count; i++) if (closed[i] == edge) { isClosed = true; break; }
            return isClosed == (c.Spec.Is?.ToString() == "closed");
        }

        /// <summary>⭐ <c>CE-13290</c> — <c>door</c>: the live <c>DoorState</c> of the door entity of <c>&lt;terrain&gt;/&lt;building&gt;/&lt;door&gt;</c>. Editor tier only.</summary>
        private bool DoorHolds(CheckCue c)
        {
            if (c.Building is not { } key || c.Door is not { } door || _w.World is not { } world || TerrainOfWorld() is not { } terrain) return false;
            string label = LabelOf(key);
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()) return false;
            var e = Fdp.Toolkit.Terrain.TerrainObjects.Find(world, Fdp.Toolkit.Terrain.TerrainObjects.DoorKey(terrain.Name, label, door));
            return !e.IsNull && world.HasComponent<Fdp.Toolkit.Terrain.DoorState>(e)
                && world.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(e).State.ToString() == c.Spec.Is?.ToString();
        }

        private Fdp.Toolkit.Terrain.TerrainWorld? TerrainOfWorld()
            => _w.World is { } world && world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;

        /// <summary>
        /// ⭐ <c>CE-9009</c> (docs/DESIGN_Scenario_Regression.md §3; the convoy's "no cutting in", R-4277) — <c>between</c>: some unit <see cref="AnchorSpec.Who"/>
        /// names lies in the CORRIDOR between the unit <see cref="CheckCue.From"/> names and the unit <see cref="CheckCue.To"/> names: strictly between them
        /// along the line that joins them (its projection inside the segment, the two ends' own bodies excluded by <see cref="CheckCue.Margin"/> metres at
        /// each end) and within <see cref="CheckCue.M"/> metres of that line (horizontal). A car in the next lane beside the column is OUTSIDE a corridor of
        /// half a lane; a car in the gap is inside. The same reading in both tiers (<see cref="PositionOf"/>).
        /// </summary>
        private bool BetweenHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.From is null || c.To is null) return false;
            foreach (var aid in UnitsNamed(c.From))
            {
                if (PositionOf(aid) is not { } a3) continue;
                foreach (var bid in UnitsNamed(c.To))
                {
                    if (bid == aid || PositionOf(bid) is not { } b3) continue;
                    var a = new System.Numerics.Vector2(a3.X, a3.Y); var b = new System.Numerics.Vector2(b3.X, b3.Y);
                    var ab = b - a; float len = ab.Length();
                    if (len <= 2f * c.Margin) continue;   // the two ends touch: no gap to cut into
                    var dir = ab / len;
                    foreach (var id in UnitsNamed(who))
                    {
                        if (id == aid || id == bid || PositionOf(id) is not { } p3) continue;
                        var ap = new System.Numerics.Vector2(p3.X, p3.Y) - a;
                        float along = System.Numerics.Vector2.Dot(ap, dir);
                        if (along <= c.Margin || along >= len - c.Margin) continue;
                        float side = MathF.Abs(ap.X * dir.Y - ap.Y * dir.X);
                        if (side <= c.M) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-4672</c> (the street fight, R-4277) — <c>cover</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, <c>in</c> holds for a unit with a point of the
        /// terrain's cover database (the world's <see cref="Fdp.Toolkit.Spatial.Eqs.ICoverProvider"/> — what the EQS cover search reads) within <see cref="CheckCue.M"/>
        /// (horizontal, within 2 m in height); <c>open</c> for a unit with none; <see cref="CheckCue.Quantifier"/> counts them (<c>any</c> · <c>all</c> · <c>atLeast:n</c>).
        /// ⚠ The editor tier only: the cluster tier reads entities over HTTP and has no cover database — the cue reads false there.
        /// </summary>
        private bool CoverHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || _w.World is not { } world || !world.HasSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>()
                || world.GetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>() is not { } cover) return false;
            bool wantOpen = c.Spec.Is?.ToString() == "open";
            Span<Fdp.Toolkit.Spatial.Eqs.CoverPoint> found = stackalloc Fdp.Toolkit.Spatial.Eqs.CoverPoint[32];
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f || PositionOf(id) is not { } at) continue;
                if (c.Fighting && !InTheFight(id)) continue;   // ⭐ CE-2455
                units++;
                bool near = NearCover(world, cover, at, c.M, found);
                // ⭐ CE-8316 — "upright": a man lying prone uses the ground (never "standing in the open")
                if (c.Upright && Components(id)?["StanceStatus"]?["CurrentStance"]?.ToString() == "Prone") near = true;
                if (Lasted(c, id, near != wantOpen)) held++;   // ⭐ CE-2455 — "for": this man, that long
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>
        /// ⭐ <c>CE-13113</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.6a rows 1 / 7) — <c>exists</c>: the LIVE entities <see cref="AnchorSpec.Who"/> names
        /// (a unit with no health — a boat, a squad — counts while it exists); <see cref="CheckCue.Quantifier"/> counts them (<c>any</c> · <c>atLeast:n</c>); under
        /// <c>never</c> it says "gone" (📌 "both landing craft are gone": <c>"never": {"on": "exists", "who": "*W1 LCM"}, "after": …</c>). Both tiers.
        /// </summary>
        [ThreadStatic] private static System.Collections.Generic.List<System.Numerics.Vector4>? t_fires;

        /// <summary>
        /// ⭐ <c>CE-3904</c> (docs/designs/weapons/DESIGN_Flame_Weapons.md §9; DESIGN_Scenario_Regression §3) — <c>fire</c>: some fire spot burns within
        /// <see cref="AnchorSpec.Within"/> of <see cref="AnchorSpec.Point"/> (its disc reaches that far) — every <c>FireState</c> holder (a ground record, a building
        /// record, a wreck), by <c>FireZones.Collect</c> (the one formula). Under <c>never</c> it reads "no fire there". ⚠ The editor tier only (the world).
        /// </summary>
        [System.ThreadStatic] private static System.Collections.Generic.List<float>? t_strengths;

        private bool FireHolds(CheckCue c)
        {
            if (PointOf(c) is not { } p || _w.World is not { } world) return false;
            var fires = t_fires ??= new System.Collections.Generic.List<System.Numerics.Vector4>();
            var strengths = t_strengths ??= new System.Collections.Generic.List<float>();
            fires.Clear(); strengths.Clear();
            Fdp.Toolkit.Combat.FireZones.CollectSpots(world, Fdp.Toolkit.Combat.FireZones.NowOf(world), fires, strengths);
            float strongest = 0f;
            bool any = false;
            for (int i = 0; i < fires.Count; i++)
            {
                if (c.Spec.PointZ is { } pz && MathF.Abs(fires[i].Z - pz) > c.Spec.Dz) continue;   // ⭐ CE-3906 — [x, y, z]: that floor's fire, not the room above or below
                float dx = fires[i].X - p.X, dy = fires[i].Y - p.Y, r = c.Spec.Within + fires[i].W;
                if (dx * dx + dy * dy > r * r) continue;
                if (c.Strength == null) return true;
                any = true;
                if (strengths[i] > strongest) strongest = strengths[i];
            }
            // ⭐ CE-13495 — strength: the strongest spot there against [op, value]; nothing burning there is strength 0
            return c.Strength is { } want ? Compare(System.Text.Json.Nodes.JsonValue.Create(any ? strongest : 0f), want.Op, want.Value) : false;
        }

        /// <summary>⭐ CE-13446 — an <c>ever</c> exists cue's ids seen so far.</summary>
        private readonly Dictionary<CheckCue, HashSet<int>> _everSeen = new();

        private bool ExistsHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            int n = 0;
            HashSet<int>? seen = null;
            if (c.Ever && !_everSeen.TryGetValue(c, out seen)) _everSeen[c] = seen = new HashSet<int>();   // ⭐ CE-13446 — grown once per cue, not per frame
            foreach (var id in UnitsNamed(who))
                if (HealthOf(id) is not { } hp || hp > 0f) { n++; seen?.Add(id); }
            if (seen != null) n = seen.Count;
            return Quantified(c.Quantifier, n, n);
        }

        /// <summary>
        /// ⭐ <c>CE-13113</c> (§10.6a row 5) — <c>land</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, <c>dry</c> holds for a unit whose position is NOT in the
        /// terrain's water (<c>BridgeLaying.InWater</c>, the one water rule), <c>water</c> for one that is; counted by the quantifier. ⚠ The editor tier only (the
        /// terrain): false on the cluster tier.
        /// </summary>
        private bool LandHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || _w.World is not { } world || !world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()
                || world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return false;
            bool wantWater = c.Spec.Is?.ToString() == "water";
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f || PositionOf(id) is not { } at) continue;
                units++;
                bool wet = Fdp.Toolkit.Terrain.BridgeLaying.InWater(terrain, new System.Numerics.Vector2(at.X, at.Y));
                if (Lasted(c, id, wet == wantWater)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ <c>CE-4672</c> / <c>CE-2456</c> — the ONE "is a cover point within <paramref name="m"/> of <paramref name="at"/>" of the judge (the <c>cover</c> and
        /// <c>exposed</c> cues): the terrain's database (within 2 m in height), and a STANDING vehicle's sides read live as the AI's cover search reads them
        /// (<c>VehicleCover.StandingPoints</c>, CE-3142 — never in the database. ⛔ Before: a man crouched behind a parked car read "in the open").</summary>
        private bool NearCover(EntityRepository world, Fdp.Toolkit.Spatial.Eqs.ICoverProvider cover, System.Numerics.Vector3 at, float m, Span<Fdp.Toolkit.Spatial.Eqs.CoverPoint> found)
        {
            int n = cover.GetCoverPointsInRadius(new System.Numerics.Vector2(at.X, at.Y), m, found);
            for (int i = 0; i < n; i++) if (MathF.Abs(found[i].PositionZ - at.Z) <= 2f) return true;
            foreach (var vp in VehiclePoints(world))
                if (System.Numerics.Vector2.Distance(new System.Numerics.Vector2(vp.PositionX, vp.PositionY), new System.Numerics.Vector2(at.X, at.Y)) <= m
                    && MathF.Abs(vp.PositionZ - at.Z) <= 2f) return true;
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-2455</c> (the urban fight suite, R-4277) — <c>still</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, a unit holds once he has stayed within
        /// <see cref="CheckCue.M"/> (horizontal) of where he settled for <see cref="CheckCue.For"/> s — he settles again wherever he ends up when he moves further.
        /// <see cref="CheckCue.Quantifier"/> counts them. 📌 With <c>fighting</c> and a window after the first contact: "a man in the fight stood still 20 s".
        /// Both tiers (<see cref="PositionOf"/>).
        /// </summary>
        private bool HeadingHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            // ⭐ CE-13446 (pl-open-lot ②) — an ABSOLUTE heading (`yaw`): judged against it, from the start; else against the unit's heading at the named time
            if (c.Yaw == null && (c.Since is not { } since || !_times.ContainsKey(since))) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (YawOf(id, c.Frame == "mount") is not { } yaw) continue;
                float then;
                if (c.Yaw is { } target) then = (float)target;
                else if (!_yawAt.TryGetValue((c, id), out then)) { _yawAt[(c, id)] = yaw; then = yaw; }
                float d = MathF.Abs(yaw - then) % 360f;
                if (d > 180f) d = 360f - d;
                units++;
                if (Compare(JsonValue.Create((double)d), c.Op, c.Value)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13004</c> (MF-1 B-2 / B-2a; 📄 docs/DESIGN_Terrain_Height.md §10.1) — the <c>grade</c> cue, per unit <see cref="AnchorSpec.Who"/> names, in degrees: <c>ground</c> |the
        /// ground's grade under it along its heading| — a hull's from its four corners (<c>BodyGeometry.HullPose</c>), a man's from the grid (<c>GroundGrade.Along</c>): the
        /// movement model's OWN readings · <c>pitch</c> its rotation's pitch (nose up +) · <c>tilt</c> |pitch − the ground's signed grade| · <c>excess</c> |ground| − its type's
        /// grade (<c>VehicleGrade.ClimbOf</c>; a man <c>HumanGait.MaxSlopeDegrees</c>). <see cref="CheckCue.Speed"/> &gt; 0 ⇒ only units moving faster count.
        /// <see cref="CheckCue.Quantifier"/> counts them. ⚠ Editor tier (the live world query).
        /// </summary>
        private bool GradeHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || _w.World is not { } world || Fdp.Toolkit.World.WorldQuery.Of(world) is not { } query) return false;
            const float Deg = 180f / MathF.PI;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e) || !world.HasComponent<SimTransform>(e)) continue;
                var tf = world.GetComponentRO<SimTransform>(e);
                if (c.Speed > 0d && (!world.HasComponent<SimVelocity>(e)
                    || new System.Numerics.Vector2(world.GetComponentRO<SimVelocity>(e).Linear.X, world.GetComponentRO<SimVelocity>(e).Linear.Y).Length() <= c.Speed)) continue;
                var f3 = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, tf.Rotation);
                var dir = new System.Numerics.Vector2(f3.X, f3.Y);
                if (dir.LengthSquared() < 1e-6f) continue;
                dir = System.Numerics.Vector2.Normalize(dir);
                var at = new System.Numerics.Vector2(tf.Position.X, tf.Position.Y);
                bool hasParams = world.HasComponent<CarKinem.Core.VehicleParams>(e);
                var p = hasParams ? world.GetComponentRO<CarKinem.Core.VehicleParams>(e) : default;
                bool hull = hasParams && CarKinem.Controllers.HullClearance.HasHull(in p);
                float ground = (hull
                    ? (float)Fdp.Toolkit.Tkb.Domain.BodyGeometry.HullPose(p.Length, p.Width, at, MathF.Atan2(dir.Y, dir.X), query, tf.Position.Z).Pitch
                    : MathF.Atan(CarKinem.Controllers.GroundGrade.Along(query, at, dir))) * Deg;
                float pitch = MathF.Asin(Math.Clamp(f3.Z, -1f, 1f)) * Deg;
                float climb = hull ? CarKinem.Controllers.VehicleGrade.ClimbOf(in p) : CarKinem.Controllers.HumanGait.MaxSlopeDegrees;
                double value = c.Metric switch
                {
                    "ground" => MathF.Abs(ground),
                    "pitch" => pitch,
                    "tilt" => MathF.Abs(pitch - ground),
                    _ => MathF.Abs(ground) - climb,   // excess
                };
                units++;
                if (Compare(JsonValue.Create(value), c.Op, c.Value)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ CE-4774 — the first sample once <c>since</c> has happened is each unit's reference yaw, stored once per row and unit (no allocation after that).</summary>
        private void CaptureHeading(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Since is not { } since || !_times.ContainsKey(since)) return;
            foreach (var id in UnitsNamed(who))
                if (!_yawAt.ContainsKey((c, id)) && YawOf(id, c.Frame == "mount") is { } yaw) _yawAt[(c, id)] = yaw;
        }

        /// <summary>⭐ CE-4774 — a unit's / device's yaw in degrees through THE heading helper (<c>SimTransformBridgeSystem.RotationToHeadingDeg</c>): mount = its
        /// <c>DevicePose.Orientation</c>; world = a device's <c>DevicePoses.TryWorld</c> rotation, else a unit's <c>SimTransform.Rotation</c>. Live repository only.</summary>
        private float? YawOf(int id, bool mount)
        {
            if (_w.World is not { } world) return null;
            var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
            if (e.IsNull || !world.IsAlive(e)) return null;
            bool device = world.HasComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>(e);
            if (mount) return device ? Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(world.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(e).Orientation) : null;
            if (device && Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(world, e, out _, out var rot)) return Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(rot);
            return world.HasComponent<SimTransform>(e) ? Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(world.GetComponentRO<SimTransform>(e).Rotation) : null;
        }

        /// <summary>
        /// ⭐ CE-4751 (devices §3v-C SV-6) — the <c>view</c> cue: station n's <c>shared</c> display (the cabin's, from the commander eyepoint its <c>stations.json</c> <c>display.source</c> names) or its <c>own</c> monitor (the device
        /// its seat operates) shows <c>source</c>; with <c>yawOf</c>, the display's yaw differs from that unit's heading by <c>op</c> <c>tol</c> degrees (the short way round; default within). The SAME <c>CabinViews</c> the
        /// station's camera calls, on the node's world — so a run judges what the window would draw. False when there is no cabin man, no display or no pose.
        /// </summary>
        private bool ViewHolds(CheckCue c)
        {
            if (_w.SimWorld is not { } world || _w.TrainingSeats is not { } seats) return false;
            var station = seats.StationOf(c.ViewStation);
            Hrot.UI.Common.Map3D.CabinViewPose pose;
            if (c.Display == "shared")
            {
                if (Hrot.UI.Common.Map3D.CabinViews.CabinIdOf(world, station) is not { } cabin || _w.Training?.Stations.Station(cabin)?.Display is not { Source: { } src }) return false;
                if (!Hrot.UI.Common.Map3D.CabinViews.Shared(world, station, src.VehicleSeat, src.Eye, out pose)) return false;
            }
            else if (!Hrot.UI.Common.Map3D.CabinViews.Own(world, station, out pose)) return false;
            if (!string.Equals(pose.Label, c.Source, StringComparison.Ordinal)) return false;
            if (c.YawOf is not { } of) return true;
            float shown = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(pose.Rotation);
            foreach (var id in UnitsNamed(of))
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e)) continue;
                float? target = null;
                if (world.HasComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>(e) && Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(world, e, out _, out var rot)) target = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(rot);
                else if (world.HasComponent<SimTransform>(e)) target = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(world.GetComponentRO<SimTransform>(e).Rotation);
                if (target is not { } t) continue;
                double delta = Math.Abs(((shown - t) % 360d + 540d) % 360d - 180d);   // 0..180, the short way round
                return Compare(JsonValue.Create(delta), c.Op, JsonValue.Create(c.Tol));
            }
            return false;
        }

        private bool StillHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f || PositionOf(id) is not { } p) continue;
                if (c.Fighting && !InTheFight(id)) continue;
                units++;
                var at = new System.Numerics.Vector2(p.X, p.Y);
                // first seen ⇒ he settles here; moved more than m ⇒ he settles where he is now and his time starts again (a break this sample)
                bool settled = !_settledAt.TryGetValue((c, id), out var anchor) || System.Numerics.Vector2.Distance(anchor, at) <= c.M;
                if (!_settledAt.ContainsKey((c, id)) || !settled) _settledAt[(c, id)] = at;
                if (Lasted(c, id, settled)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ CE-2539 — what a <c>flicker</c> / <c>slow</c> cue remembers of one unit between samples.</summary>
        private sealed class Track
        {
            public string? Stance;
            public float Yaw; public bool HasYaw; public int Dir; public float Swing;
            public readonly Queue<double> Changes = new();
            public System.Numerics.Vector2 Last; public double LastAt;   // CE-13461 — the sample before
            public System.Numerics.Vector2 Was; public double WasAt = double.NaN; public bool Slow;
            public readonly Queue<(double At, float Yaw)> Yaws = new();   // ⭐ CE-13468 — the gait rows' recent headings
        }
        private readonly Dictionary<(CheckCue Cue, int Unit), Track> _tracks = new();
        private Track TrackOf(CheckCue c, int id) { if (!_tracks.TryGetValue((c, id), out var t)) _tracks[(c, id)] = t = new Track(); return t; }

        /// <summary>
        /// ⭐ <c>CE-2539</c> (DESIGN_Combat_Realism_Pack §4) — <c>flicker</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, a unit holds when within the last
        /// <see cref="CheckCue.Over"/> s his stance ORDER changed (<c>what: stance</c> — <c>StanceIntent.TargetStance</c>; 📐 the body's <c>StanceStatus</c> reads Standing in
        /// the headless editor) or his yaw REVERSED direction after a swing of more than <see cref="CheckCue.Deg"/> (<c>what: heading</c>) at least
        /// <see cref="CheckCue.Changes"/> times; <c>what: turn</c> (CE-13461) — he turned one way through more than <c>deg</c> within <c>m</c> metres. 📌 The car shootout's crouch-stand-crouch and left-right turning (user, `2026-12-12`).
        /// </summary>
        private bool FlickerHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f) continue;
                if (c.Fighting && !InTheFight(id)) continue;
                var t = TrackOf(c, id);
                if (c.What == "stance")
                {
                    if (Components(id)?["StanceIntent"]?["TargetStance"]?.ToString() is not { } stance) continue;
                    if (t.Stance != null && t.Stance != stance) t.Changes.Enqueue(_rel);
                    t.Stance = stance;
                }
                else if (c.What == "field")   // ⭐ CE-13436 — any replicated value that should be steady
                {
                    if (Components(id) is not { } comps || At(comps, c.Path!)?.ToString() is not { } value) continue;
                    if (c.Mask != 0) value = (Num(At(comps, c.Path!)) is { } bits ? (long)bits & c.Mask : 0L).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (t.Stance != null && t.Stance != value) t.Changes.Enqueue(_rel);
                    t.Stance = value;
                }
                else if (c.What is "backward" or "creep" or "snap" or "spin")   // ⭐ CE-13468 — the walking rows (DESIGN_Combat_Realism_Pack §4a)
                {
                    // ⭐ a walker not walking this sample (down, aboard) breaks any run the row was timing: 📐 crowd-panic Concertgoer 91 slowed at 4.9 s, lay in the
                    //   blast's drop to 12.6 s and got up through 0.3 m/s in 0.1 s — the skipped samples left the timer running and 4.9 → 12.75 s read as a creep
                    if (GaitSample(id) is not { } g) { Lasted(c, id, false); continue; }
                    units++;
                    if (Lasted(c, id, !(c.Free && InBodyContact(id)) && GaitBreaks(c, t, g.Yaw, g.Velocity))) held++;
                    continue;
                }
                else if (c.What == "turn")   // ⭐ CE-13461 — turned one way through more than deg without leaving the m metres it began to turn in: a circle about a junction's middle, never a corner nor the way round a block
                {
                    if (YawOf(id, mount: false) is not { } yaw || PositionOf(id) is not { } p) continue;
                    var at = new System.Numerics.Vector2(p.X, p.Y);
                    float d = t.HasYaw ? yaw - t.Yaw : 0f; d -= 360f * MathF.Round(d / 360f);
                    int dir = d > 0.5f ? 1 : d < -0.5f ? -1 : 0;
                    bool stood = t.HasYaw && _rel > t.LastAt && System.Numerics.Vector2.Distance(t.Last, at) < 0.05f && dir == 0;   // it stood: what it turns next is another manoeuvre (📐 into the hospital's yard, its patient handed over, and out again: 263 degrees)
                    t.Last = at; t.LastAt = _rel;   // ⚠ a cue is judged more than once a sample: the second time nothing has moved
                    if (!t.HasYaw || stood || (dir != 0 && dir != t.Dir) || System.Numerics.Vector2.Distance(t.Was, at) > c.M) { t.Was = at; t.Swing = 0f; t.Dir = dir; }
                    if (dir != 0) t.Swing += MathF.Abs(d);
                    t.Yaw = yaw; t.HasYaw = true;
                    units++;
                    if (Lasted(c, id, t.Swing > c.Deg)) held++;
                    continue;
                }
                else
                {
                    if (YawOf(id, mount: false) is not { } yaw) continue;
                    if (t.HasYaw)
                    {
                        float d = yaw - t.Yaw; d -= 360f * MathF.Round(d / 360f);
                        int dir = d > 0.5f ? 1 : d < -0.5f ? -1 : 0;
                        if (dir != 0)
                        {
                            if (dir == t.Dir) t.Swing += MathF.Abs(d);
                            else { if (t.Dir != 0 && t.Swing >= c.Deg && (c.Max >= 180f || t.Swing <= c.Max)) t.Changes.Enqueue(_rel); t.Dir = dir; t.Swing = MathF.Abs(d); }
                        }
                    }
                    t.Yaw = yaw; t.HasYaw = true;
                }
                while (t.Changes.Count > 0 && t.Changes.Peek() < _rel - c.Over) t.Changes.Dequeue();
                units++;
                if (Lasted(c, id, t.Changes.Count >= c.Changes)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        private double _contactAt = double.NaN;
        private readonly List<(int Id, System.Numerics.Vector3 At)> _people = new();

        /// <summary>⭐ <c>CE-13468</c> (the coordinator's answer 1) — is anybody within body contact of <paramref name="id"/> (<c>CarKinematicsSystem.ContactDistanceM</c>,
        /// the contact rule's own distance, on his storey): a person in a crush, who may shuffle. The live people are listed once per sample.</summary>
        private bool InBodyContact(int id)
        {
            if (_w.World is not { } world) return false;
            if (_contactAt != _rel)
            {
                _contactAt = _rel;
                _people.Clear();
                foreach (var e in world.Query().With<CarKinem.Core.VehicleParams>().With<SimTransform>().Build())
                    if (world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class == CarKinem.Core.VehicleClass.Pedestrian && !Fdp.Toolkit.Combat.Effects.IsDown(world, e))
                        _people.Add(((int)e.Index, world.GetComponentRO<SimTransform>(e).Position));
            }
            var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
            if (me.IsNull || !world.HasComponent<SimTransform>(me)) return false;
            var at = world.GetComponentRO<SimTransform>(me).Position;
            const float reach = CarKinem.Systems.CarKinematicsSystem.ContactDistanceM, storey = 1.5f;
            foreach (var (other, p) in _people)
                if (other != (int)me.Index && MathF.Abs(p.Z - at.Z) < storey
                    && (p.X - at.X) * (p.X - at.X) + (p.Y - at.Y) * (p.Y - at.Y) < reach * reach) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-13468</c> — a walker's heading (deg) and planar velocity this sample, from the live repository (the gait rows: editor tier).</summary>
        private (float Yaw, System.Numerics.Vector2 Velocity)? GaitSample(int id)
        {
            if (_w.World is not { } world || YawOf(id, mount: false) is not { } yaw) return null;
            var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
            if (e.IsNull || !world.IsAlive(e) || !world.HasComponent<SimVelocity>(e)) return null;
            if (!world.HasComponent<CarKinem.Core.VehicleParams>(e) || world.GetComponentRO<CarKinem.Core.VehicleParams>(e).Class != CarKinem.Core.VehicleClass.Pedestrian) return null;   // a walker: never a car on the side
            if (Fdp.Toolkit.Combat.Effects.IsDown(world, e) || world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e)) return null;   // down, or carried by a vehicle: not walking
            var v = world.GetComponentRO<SimVelocity>(e).Linear;
            return (yaw, new System.Numerics.Vector2(v.X, v.Y));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13468</c> (DESIGN_Combat_Realism_Pack §4a) — one sample of a gait row: <c>backward</c> — moving at <see cref="CheckCue.Speed"/> or more, more than
        /// <see cref="CheckCue.Deg"/> off his heading · <c>creep</c> — moving, but slower than <see cref="CheckCue.Speed"/> (above 0.01 m/s: standing is velocity 0) ·
        /// <c>snap</c> — walking (at <c>speed</c> or more), his heading changed more than <c>deg</c> within the last <see cref="CheckCue.Over"/> s · <c>spin</c> —
        /// standing (below <c>speed</c>), his heading turned faster than <c>deg</c> degrees per second since the last sample. <c>for</c> (Lasted) holds it.
        /// </summary>
        private bool GaitBreaks(CheckCue c, Track t, float yaw, System.Numerics.Vector2 velocity)
        {
            float speed = velocity.Length();
            static float Off(float a, float b) { float d = a - b; d -= 360f * MathF.Round(d / 360f); return MathF.Abs(d); }
            switch (c.What)
            {
                case "backward":
                {
                    if (speed < c.Speed) return false;
                    float moving = MathF.Atan2(velocity.X, velocity.Y) * 180f / MathF.PI;   // a compass bearing, as YawOf (0 = north, clockwise)
                    return Off(moving, yaw) > c.Deg;
                }
                case "creep":
                    return speed > 0.01f && speed < c.Speed;
                default:
                {
                    double since = c.What == "snap" ? c.Over : 1d;
                    while (t.Yaws.Count > 0 && t.Yaws.Peek().At < _rel - since - 1e-9) t.Yaws.Dequeue();
                    bool breaks = false;
                    if (c.What == "snap")
                    {
                        if (speed >= c.Speed) foreach (var (_, was) in t.Yaws) if (Off(yaw, was) > c.Deg) { breaks = true; break; }
                    }
                    else if (speed < c.Speed && t.HasYaw && _rel - t.WasAt > 1e-6)
                        breaks = Off(yaw, t.Yaw) / (_rel - t.WasAt) > c.Deg;
                    t.Yaws.Enqueue((_rel, yaw));
                    t.Yaw = yaw; t.HasYaw = true; t.WasAt = _rel;
                    return breaks;
                }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2539</c> — <c>slow</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, a unit holds when he MOVED over the last second (≥ 0.3 m) but slower
        /// than <see cref="CheckCue.Speed"/> m/s, upright (not prone), while a live enemy <see cref="AnchorSpec.By"/> names, in the fight, SEES him (the AI's own
        /// <c>SightNow.Sees</c>, as <c>exposed</c>). 📌 The drill is a 3–5 s rush (R-2156); a man crawling forward in a crouch under the enemy's eyes is the sin.
        /// ⚠ The editor tier only (live sight).
        /// </summary>
        private bool SlowHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Spec.By is not { } by || _w.World is not { } world) return false;
            var eyes = Eyes(world, by);
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f || PositionOf(id) is not { } p) continue;
                if (c.Fighting && !InTheFight(id)) continue;
                var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (me.IsNull || !world.IsAlive(me)) continue;
                units++;
                var t = TrackOf(c, id);
                var at = new System.Numerics.Vector2(p.X, p.Y);
                if (double.IsNaN(t.WasAt)) { t.Was = at; t.WasAt = _rel; }
                bool slow = false;
                double span = _rel - t.WasAt;
                if (span >= 1d - 1e-9)
                {
                    float moved = System.Numerics.Vector2.Distance(t.Was, at);
                    t.Slow = moved >= 0.3f && moved / span < c.Speed;   // the last whole second's verdict, kept until the next
                    t.Was = at; t.WasAt = _rel;
                }
                if (t.Slow)
                {
                    bool prone = Components(id)?["StanceIntent"]?["TargetStance"]?.ToString() == "Prone";
                    if (!prone) foreach (var o in eyes) if (Fdp.Toolkit.Perception.SightNow.Sees(world, o, me)) { slow = true; break; }
                }
                if (Lasted(c, id, slow)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>
        /// ⭐ <c>CE-2456</c> (the urban fight suite, R-4277) — <c>exposed</c>: for the LIVE units <see cref="AnchorSpec.Who"/> names, a unit holds when some live
        /// enemy <see cref="AnchorSpec.By"/> names, still in the fight, SEES him now — by the AI's own rule (<c>SightNow.Sees</c>, the one the weapon brain fires
        /// on). <c>upright</c>: a man lying prone is not counted. <see cref="CheckCue.Quantifier"/> counts them; <c>for</c> per unit. 📐 Why not <c>cover</c>: in a town
        /// a man inside a building or behind one is safe with no cover point near him (uf-car-shootout) — exposure is the doctrine's sin, not distance
        /// from a marker. ⚠ The editor tier only (it reads the observers' live sensor tracks).
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-2617</c> — the EYES of an <c>exposed</c> / <c>slow</c> cue: the live units <paramref name="by"/> names, in the fight, that HAVE a sight model
        /// (<see cref="Fdp.Toolkit.Perception.Components.ActiveSensorTracks"/>). ⛔ A unit with none — a squad's command entity, a bodiless HQ — is no eye:
        /// <c>SightNow.Sees</c> answers <c>true</c> for it by design (nothing can say it is hidden), so it "saw" every man. 📌 Measured on <c>uf-car-shootout</c>:
        /// P1's break by Blue Grenadier 5 (46.5 s) was 195 / 195 samples "seen" by <c>Red Squad</c> (the command entity) and by no Red man.
        /// </summary>
        private List<Entity> Eyes(EntityRepository world, string by)
        {
            var eyes = new List<Entity>();
            bool tracked = world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            foreach (var oid in UnitsNamed(by))
            {
                if (!InTheFight(oid)) continue;
                var o = new Fdp.Toolkit.Replication.EntityRef(oid).Resolve(world);
                if (o.IsNull || !world.IsAlive(o)) continue;
                if (tracked && !world.HasComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(o)) continue;   // no sight model: no eye
                eyes.Add(o);
            }
            return eyes;
        }

        private bool ExposedHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Spec.By is not { } by || _w.World is not { } world) return false;
            var eyes = Eyes(world, by);
            // ⭐ CE-2459 — with m: only a man with NO cover within m counts (seen while firing over a car is a firing position, not the sin)
            var cover = c.M > 0f && world.HasSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>() ? world.GetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>() : null;
            Span<Fdp.Toolkit.Spatial.Eqs.CoverPoint> found = stackalloc Fdp.Toolkit.Spatial.Eqs.CoverPoint[32];
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f) continue;
                if (c.Fighting && !InTheFight(id)) continue;
                var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (me.IsNull || !world.IsAlive(me)) continue;
                units++;
                bool prone = Components(id)?["StanceStatus"]?["CurrentStance"]?.ToString() == "Prone";
                // ⭐ CE-13206 (user, `2026-12-26`: "count the trench as cover. firing over the trench lip counts as a firing position" — if he stands
                //   INSIDE it, feet below the ground) — "upright" also passes over a man in a fighting position (the occupant state the muscle writes
                //   only while he stands in a bay or a hole): seen over its lip is a firing position, not standing in the open
                if (Components(id)?["FightingPositionOccupant"] is JsonObject) prone = true;
                bool seen = false;
                bool sheltered = cover != null && PositionOf(id) is { } at && NearCover(world, cover, at, c.M, found);
                if (!(c.Upright && prone) && !sheltered)
                    foreach (var o in eyes) if (Fdp.Toolkit.Perception.SightNow.Sees(world, o, me)) { seen = true; break; }
                if (Lasted(c, id, seen)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2476</c> (Sensing §8.6e) — <c>perceives</c>: for each unit <see cref="AnchorSpec.Who"/> names (with <c>squad</c>, each commander's pool), its
        /// beliefs scored against the live enemies <see cref="CheckCue.Truth"/> names (<see cref="PerceptionScore"/>); the unit holds when the chosen
        /// <see cref="CheckCue.Metric"/> compares by <c>op</c> / <c>value</c>. <see cref="CheckCue.Quantifier"/> counts them; <c>for</c> per unit.
        /// ⚠ The editor tier only (the live memory: the cluster dump hides heard contacts).
        /// </summary>
        private bool PerceivesHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Truth is not { } truthName || c.Metric is not { } metric || _w.World is not { } world) return false;
            var truth = new List<(Entity, System.Numerics.Vector3)>();
            foreach (var tid in UnitsNamed(truthName))
            {
                if (!InTheFight(tid)) continue;
                var te = new Fdp.Toolkit.Replication.EntityRef(tid).Resolve(world);
                if (te.IsNull || !world.IsAlive(te) || !world.HasComponent<SimTransform>(te)) continue;
                truth.Add((te, world.GetComponent<SimTransform>(te).Position));
            }
            float m = c.M > 0f ? c.M : c.Squad ? 10f : 5f;
            int want = c.Value is JsonValue v && v.TryGetValue<int>(out var n) ? n : 0;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e)) continue;
                if (!c.Squad && HealthOf(id) is not > 0f) continue;
                units++;
                int got = PerceptionScore.Of(world, e, truth, c.Squad, m, c.Through).Of(metric);
                bool ok = c.Op switch
                {
                    "==" => got == want, "!=" => got != want, "<" => got < want, "<=" => got <= want, ">" => got > want, ">=" => got >= want,
                    _ => false,
                };
                if (Lasted(c, id, ok)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        // ⭐ S1e-2 — the memory structs read this sample (a judge's cache, never per frame of the sim)
        private readonly Dictionary<(int, string), JsonObject?> _memo = new();
        private readonly List<string> _hudTexts = new();

        /// <summary>⭐ S1e-2 — what a <c>field</c> cue reads on <paramref name="id"/>: its <c>[UnitMemory]</c> struct when the cue names one, else its dump.</summary>
        private JsonNode? FieldSource(CheckCue c, int id)
        {
            if (c.Memory is not { } type) return Components(id);
            if (!_memo.TryGetValue((id, type), out var m)) _memo[(id, type)] = m = _w.Memory(id, type);
            return m;
        }

        /// <summary>
        /// ⭐⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — <c>hud</c>: the frame's PUBLISHED primitives as a view bound to the source draws them (<c>HudScopes.Keep</c>):
        /// its run's primitive count compares by <c>count</c>, and some text of the run by <c>text</c> (both when both are given). The source is the unit
        /// the name matches (its network id — what a HUD run is scoped by, D-41).
        /// </summary>
        private bool HudHolds(CheckCue c)
        {
            if (c.Source is not { } name) return false;
            if (c.Element is { } element) return HudElementHolds(c, name, element);   // ⭐ CE-4754
            // ⭐ "station:1" — what the station's VIEW shows: the run of the source it is bound to now (the eye ⇒ no run)
            //   — read as a view bound to source 0, whose run is empty and whose texts are the unscoped ones (so "count == 0" holds on the eye)
            IEnumerable<int> sources = CheckCue.StationViewOf(name) is { } stationN ? (_w.StationAt(stationN) is { } st ? new[] { (int)st.BoundSource } : Array.Empty<int>()) : UnitsNamed(name);
            foreach (var id in sources)
            {
                _hudTexts.Clear();
                int n = _w.HudRun(id, _hudTexts);
                if (n < 0) return false;
                if (c.Count is { } cnt && !Compare(JsonValue.Create(n), cnt.Op, cnt.Value)) continue;
                if (c.Text is { } t)
                {
                    bool any = false;
                    foreach (var text in _hudTexts) if (Compare(JsonValue.Create(text), t.Op, t.Value)) { any = true; break; }
                    if (!any) continue;
                }
                return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ CE-4754 (trainee design §19a SS-6) — <c>hud</c> with <c>element</c>: the Player HUD's element as it is COMPOSED for the man the source drives
        /// (<c>station:n</c> ⇒ the station's body; else the named units) — <see cref="Hrot.UI.Common.Map3D.PlayerHudLayer.Compose"/>, the model the HUD draws. Each own-evaluation
        /// row reads as <c>"&lt;name&gt; &lt;value&gt;"</c> (a bar's value text, else the row's text); <c>count</c> = the rows.
        /// </summary>
        private bool HudElementHolds(CheckCue c, string name, string element)
        {
            if (_w.World is not { } world) return false;
            // a station driving no man shows NO rows (so "the bars are gone at the end" can be said: count == 0); a named unit that is gone shows none either
            var units = CheckCue.StationViewOf(name) is { } stationN ? (_w.StationAt(stationN) is { BodyId: > 0 } st ? new List<int> { st.BodyId } : new List<int> { 0 }) : UnitsNamed(name).ToList();
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(world);
            foreach (var id in units)
            {
                var unit = id == 0 ? Entity.Null : Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, id);
                _hudTexts.Clear();
                if (!unit.IsNull && Hrot.UI.Common.Map3D.PlayerHudLayer.Compose(world, unit, now, f => f == element).Training is { } t)
                    foreach (var row in t.Standards) _hudTexts.Add(row.Title + " " + (row.Bar is { } b ? b.ValueText : row.Text));
                if (c.Count is { } cnt && !Compare(JsonValue.Create(_hudTexts.Count), cnt.Op, cnt.Value)) continue;
                if (c.Text is { } tx)
                {
                    bool any = false;
                    foreach (var text in _hudTexts) if (Compare(JsonValue.Create(text), tx.Op, tx.Value)) { any = true; break; }
                    if (!any) continue;
                }
                return true;
            }
            return false;
        }

        // ── ⭐⭐ CE-13146 — fighting aboard a moving vehicle (docs/DESIGN_Scenario_Regression.md §3) ─────────────────────────

        /// <summary>The moving buildings as the engine's readers see them now (<c>DoorStates.Frames</c>), or null.</summary>
        private static Fdp.Toolkit.Terrain.FramePoses? Frames(EntityRepository world)
            => world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() && world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } terrain
                ? Fdp.Toolkit.Terrain.DoorStates.Of(world, terrain).Frames : null;

        /// <summary>The entities a name (or <c>*part</c>) matches in the live world.</summary>
        private List<Entity> EntitiesNamed(EntityRepository world, string name)
        {
            var list = new List<Entity>();
            foreach (var id in UnitsNamed(name))
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (!e.IsNull && world.IsAlive(e)) list.Add(e);
            }
            return list;
        }

        private static bool Seated(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e);

        /// <summary><c>near</c> with <c>in</c>: the unit's position taken into the vehicle's <c>SimTransform</c> frame passes <see cref="AnchorSpec.NearHolds"/>. Editor tier only.</summary>
        private bool NearInHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.In is not { } vehicle || _w.World is not { } world) return false;
            var vehicles = EntitiesNamed(world, vehicle);
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                units++;
                bool near = false;
                if (PositionOf(id) is { } at)
                    foreach (var v in vehicles)
                    {
                        if (!world.HasComponent<SimTransform>(v)) continue;
                        var tr = world.GetComponentRO<SimTransform>(v);
                        var local = System.Numerics.Vector3.Transform(at - tr.Position.AsVector3, System.Numerics.Quaternion.Conjugate(LevelIfUnset(tr.Rotation)));
                        if (c.Spec.NearHolds(local)) { near = true; break; }
                    }
                if (Lasted(c, id, near)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        private static System.Numerics.Quaternion LevelIfUnset(System.Numerics.Quaternion q)
            => q.LengthSquared() > 1e-12f ? System.Numerics.Quaternion.Normalize(q) : System.Numerics.Quaternion.Identity;

        /// <summary><c>aboard</c>: <c>standing</c> = his <c>Aboard.Frame</c> is the vehicle; <c>seated</c> = <c>IsEmbarkedTag</c> on it. Editor tier only.</summary>
        // ⭐⭐⭐ CE-13366 (coordinator steer, 2026-12-30) — the CROSSING cue: boarding, a ladder, a shore link, a lift and the boat-side climb all cross by
        //   `LinkTraversal`, and until now NOTHING in the grammar could see one.
        // ⛔ Why a LATCH and not a sampled read: a crossing is TRANSIENT (~3 s). 📐 Measured (ship, NOTE f9627746): a `field` row on `LinkTraversal.To.X` is
        //   accepted by the gate and then ALWAYS RED — a false FAIL, the worst kind — because the component is usually absent when the row is judged.
        //   ⇒ every crossing is recorded THE TICK IT APPEARS and kept, so a row can ask about one that has long since finished.
        /// <summary>⭐ <c>CE-13366</c> — every crossing seen, per unit: its kind, where it went from and to, and when it started.</summary>
        private readonly Dictionary<int, List<(string Kind, System.Numerics.Vector3 From, System.Numerics.Vector3 To, double At)>> _linkCrossings = new();

        /// <summary>⭐ <c>CE-13366</c> — records a unit's crossing the tick it appears; the same one is not recorded twice (it lives several ticks).</summary>
        private void NoteCrossings()
        {
            if (_w.World is not { } w || !w.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>()) return;
            foreach (var e in w.Query().With<Fdp.Toolkit.Navigation.LinkTraversal>().Build())
            {
                ref readonly var t = ref w.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(e);
                // ⛔ keyed by NETWORK id, not Entity.Index: `UnitsNamed` yields network ids and the cues resolve them with
                //   `new EntityRef(id).Resolve(world)` (see AboardHolds). 📌 Keying by Index made the latch unfindable and every row a false FAIL.
                if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
                    || !w.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e)) continue;
                int key = (int)w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value;
                if (!_linkCrossings.TryGetValue(key, out var list)) _linkCrossings[key] = list = new();
                string kind = t.Kind.ToString();
                // the SAME crossing across its ticks: same kind and same ends
                if (list.Count > 0)
                {
                    var last = list[^1];
                    if (last.Kind == kind && System.Numerics.Vector3.Distance(last.From, t.From) < 0.01f && System.Numerics.Vector3.Distance(last.To, t.To) < 0.01f) continue;
                }
                list.Add((kind, t.From, t.To, _rel));
            }
        }

        /// <summary>⭐ <c>CE-13447</c> — who was in a seat the frame before and now stands outside with no crossing, or the other way round (<see cref="Fdp.Toolkit.Behavior.SeatPops"/>), and when.</summary>
        private readonly Fdp.Toolkit.Behavior.SeatPops _seatPops = new();
        private readonly List<(Fdp.Core.Entity Man, Fdp.Core.Entity Vehicle, bool Out)> _poppedNow = new();
        private readonly Dictionary<int, (bool Out, double At)> _pops = new();
        private readonly List<(Fdp.Core.Entity Man, Fdp.Core.Entity Vehicle)> _movingNow = new();
        private readonly Dictionary<int, double> _crossedMoving = new();
        /// <summary>How long a pop is seen by a row (s): longer than a row's sample, short enough that a row's window means what it says.</summary>
        private const double PopSeconds = 0.6;

        private void NotePops()
        {
            if (_w.World is not { } w || !w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) return;
            _seatPops.Note(w, _poppedNow);
            _seatPops.NoteMoving(w, _rel, _movingNow);   // ⭐ CE-13470
            foreach (var (man, _) in _movingNow)
                if (w.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(man)) _crossedMoving[(int)w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(man).Value] = _rel;
            foreach (var (man, _, @out) in _poppedNow)
                if (w.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(man))
                    _pops[(int)w.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(man).Value] = (@out, _rel);
        }

        private bool PopsHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                units++;
                bool popped = c.Spec.Is?.ToString() == "moving" ? _crossedMoving.TryGetValue(id, out double at) && _rel - at <= PopSeconds
                              : _pops.TryGetValue(id, out var p) && _rel - p.At <= PopSeconds && (c.Spec.Is?.ToString() is not { } how || (how == "out") == p.Out);
                if (Lasted(c, id, popped)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ <c>CE-13366</c> — holds when the units <see cref="AnchorSpec.Who"/> names made a crossing: of <c>kind</c> when given, from <c>point</c>
        /// and/or to <c>to</c> within <c>m</c> when given. ⭐ It asks about a crossing that HAPPENED, so it is true ever after.</summary>
        private bool CrossingHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                units++;
                if (!_linkCrossings.TryGetValue(id, out var list)) continue;
                float m = c.M > 0f ? c.M : 2f;   // a default tolerance: a crossing's ends are a navmesh link's, not an exact pose
                bool any = false;
                foreach (var x in list)
                {
                    if (c.Spec.Is?.ToString() is { } k && !string.Equals(k, x.Kind, StringComparison.OrdinalIgnoreCase)) continue;
                    // ⭐ `point` + `m`: EITHER end of the crossing. ⚠ The grammar has one point per cue (`c.Spec.Point`, resolved by `PointOf`), and `to` is
                    //   already a NAME elsewhere — so a row says "he crossed near HERE", which is what a scenario asks; it cannot pin both ends at once.
                    if (PointOf(c) is { } want)
                    {
                        double df = Math.Sqrt((want.X - x.From.X) * (want.X - x.From.X) + (want.Y - x.From.Y) * (want.Y - x.From.Y));
                        double dt = Math.Sqrt((want.X - x.To.X) * (want.X - x.To.X) + (want.Y - x.To.Y) * (want.Y - x.To.Y));
                        if (df > m && dt > m) continue;
                    }
                    any = true; break;
                }
                if (Lasted(c, id, any)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        private bool AboardHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || c.Of is not { } of || _w.World is not { } world) return false;
            var vehicles = EntitiesNamed(world, of);
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                units++;
                var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                bool alive = !me.IsNull && world.IsAlive(me);
                bool standing = alive && world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(me)
                                && vehicles.Contains(world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(me).Frame.Resolve(world));
                bool seated = alive && Seated(world, me) && vehicles.Contains(world.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(me).VehicleEntity);
                if (Lasted(c, id, c.How switch { "standing" => standing, "seated" => seated, _ => standing || seated })) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>
        /// ⭐ CE-13146 — <c>throughwall</c>'s track: called EVERY frame by the run (and by <see cref="Observe(double)"/>): each unit's place in each vehicle's frame
        /// against his place the frame before (the vehicle's motion cancels). A segment 0.4 m above his feet that meets a wall panel, a shut door of the vehicle's
        /// layout or its raised ramp marks him until the next sample. A man seated at either end is skipped; the first frame of a unit never holds.
        /// ⚠ Editor tier only (the live repository); at a sample cadence a corner cut of a doorway jamb could be a false hit, so it is sampled per frame.
        /// </summary>
        public void TrackFrame()
        {
            if (_wallCues.Length == 0 || _w.InReview || _w.World is not { } world) return;
            TrackBuildings(world);
            if (Frames(world) is not { } frames) return;
            foreach (var c in _wallCues)
            {
                if (c.Spec.Who is not { } who || c.Of is not { } of) continue;
                foreach (var vid in UnitsNamed(of))
                {
                    int at = frames.IndexOf(new Fdp.Toolkit.Replication.EntityRef(vid).Resolve(world));
                    if (at < 0) continue;
                    ref readonly var pose = ref frames[at];
                    foreach (var id in UnitsNamed(who))
                    {
                        if (id == vid) continue;
                        var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                        if (me.IsNull || !world.IsAlive(me) || PositionOf(id) is not { } p) continue;
                        bool seated = Seated(world, me);
                        var local = pose.ToLocal(p) + new System.Numerics.Vector3(0f, 0f, WallProbeM);
                        if (_wallPrev.TryGetValue((c, id, vid), out var was) && !seated && !was.Seated && (!c.Fighting || InTheFight(id))
                            && System.Numerics.Vector3.DistanceSquared(was.Local, local) > 1e-8f && CrossesWall(in pose, was.Local, local))
                            _crossed.Add((c, id));
                        _wallPrev[(c, id, vid)] = (local, seated);
                    }
                }
            }
        }

        /// <summary>The height above the feet the <c>throughwall</c> segment is taken at (m).</summary>
        private const float WallProbeM = 0.4f;

        /// <summary>The height the terrain's buildings are judged at (m over his feet): his body meets the pane over a low sill, not the sill he steps on.</summary>
        private const float BodyProbeM = 0.9f;

        /// <summary>⭐ <c>CE-13469</c> — <c>throughwall</c> with no <c>of</c>: the terrain's own buildings. A wall panel, a shut door or an unbroken pane between his place the frame before and now. On foot, out of a vehicle, not crossing a link (a ladder, a door of a car).</summary>
        private void TrackBuildings(Fdp.Core.EntityRepository world)
        {
            Fdp.Toolkit.Terrain.TerrainWorld? terrain = null; Fdp.Toolkit.Terrain.DoorStates? doors = null;
            foreach (var c in _wallCues)
            {
                if (c.Of != null || c.Spec.Who is not { } who) continue;
                if (terrain == null)
                {
                    if (!world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || (terrain = world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) == null) return;
                    doors = Fdp.Toolkit.Terrain.DoorStates.Of(world, terrain);
                }
                foreach (var id in UnitsNamed(who))
                {
                    var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                    if (me.IsNull || !world.IsAlive(me) || PositionOf(id) is not { } p) continue;
                    bool off = Seated(world, me) || world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && world.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(me)
                               && world.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(me).Kind != default;
                    var at = p + new System.Numerics.Vector3(0f, 0f, BodyProbeM);
                    if (_wallPrev.TryGetValue((c, id, 0), out var was) && !off && !was.Seated && (!c.Fighting || InTheFight(id)) && System.Numerics.Vector3.DistanceSquared(was.Local, at) > 1e-8f)
                    {
                        terrain.QueryFire(was.Local, at, _wallScratch, doors);
                        foreach (var x in _wallScratch)
                            if (x.Building != null && x.Kind is "panel" or "door" or Fdp.Toolkit.Terrain.TerrainWorld.PaneKind) { _crossed.Add((c, id)); break; }
                    }
                    _wallPrev[(c, id, 0)] = (at, off);
                }
            }
        }

        private bool CrossesWall(in Fdp.Toolkit.Terrain.FramePose pose, System.Numerics.Vector3 from, System.Numerics.Vector3 to)
        {
            // the terrain's own closed-barrier rule (the walker's), without floors and stairs; the frame's raised ramp is not a template piece
            pose.Pieces.Local.QueryFire(from, to, _wallScratch, pose.Doors);
            foreach (var x in _wallScratch)
                if (x.Kind is not ("slab" or "ramp") && Fdp.Toolkit.Terrain.TerrainWorldQuery.IsClosedBarrier(x.Kind, x.Building, x.Label)) return true;
            return pose.RampOn != 0 && pose.RampDown == 0 && pose.RampSegment(from, to, out _, out _);
        }

        private bool ThroughWallHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || _w.World is null) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                units++;
                if (Lasted(c, id, _crossedNow.Contains((c, id)))) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary><c>bearing</c>: the angle (0..180°) between the unit's heading (its <c>SimTransform</c> +X, level) and the horizontal direction to the nearest
        /// live unit <c>of</c> names lies in [min, max], with the distance within / beyond. Editor tier only.</summary>
        private bool BearingHolds(CheckCue c)
        {
            var at = c.Of == null ? PointOf(c) : null;   // ⭐ CE-13290 — bearing to a point / "@Key" instead of a unit
            if (c.Spec.Who is not { } who || (c.Of == null && at == null) || _w.World is not { } world) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (c.Fighting && !InTheFight(id)) continue;
                var me = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (me.IsNull || !world.HasComponent<SimTransform>(me)) continue;
                units++;
                var tr = world.GetComponentRO<SimTransform>(me);
                System.Numerics.Vector2? nearest = at is { } pt ? pt - new System.Numerics.Vector2(tr.Position.AsVector3.X, tr.Position.AsVector3.Y) : null;
                foreach (var other in c.Of is { } of ? UnitsNamed(of) : Enumerable.Empty<int>())
                {
                    if (other == id || HealthOf(other) is <= 0f || PositionOf(other) is not { } q) continue;
                    var d = new System.Numerics.Vector2(q.X - tr.Position.AsVector3.X, q.Y - tr.Position.AsVector3.Y);
                    if (nearest is not { } n || d.LengthSquared() < n.LengthSquared()) nearest = d;
                }
                bool ok = false;
                var fwd = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, LevelIfUnset(tr.Rotation));
                var f = new System.Numerics.Vector2(fwd.X, fwd.Y);
                if (nearest is { } to && f.LengthSquared() > 1e-8f && to.LengthSquared() > 1e-8f)
                {
                    float deg = MathF.Acos(Math.Clamp(System.Numerics.Vector2.Dot(f, to) / (f.Length() * to.Length()), -1f, 1f)) * (180f / MathF.PI);
                    ok = deg >= c.Min - 1e-3f && deg <= c.Max + 1e-3f && (c.WithinM is not { } w || to.Length() <= w) && (c.BeyondM is not { } b || to.Length() >= b);
                }
                if (Lasted(c, id, ok)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        /// <summary>⭐ CE-13146 — the sample intervals in which an event cue's <c>while</c> held: (previous sample, this sample], merged.</summary>
        private void RecordSpan(CheckCue c, double rel)
        {
            if (c.While is not { } gate || When(gate) is null) return;
            if (!_whileSpans.TryGetValue(c, out var spans)) _whileSpans[c] = spans = new();
            if (spans.Count > 0 && spans[^1].End >= _prevSample - 1e-9) spans[^1] = (spans[^1].Start, rel);
            else spans.Add((_prevSample, rel));
        }

        private bool InWhile(CheckCue c, double t)
        {
            if (c.While is null) return true;
            if (!_whileSpans.TryGetValue(c, out var spans)) return false;
            foreach (var (start, end) in spans) if (t > start + 1e-9 && t <= end + 1e-9) return true;
            return false;
        }

        /// <summary>⭐ CE-13146 — <c>share</c>: the sim time between samples is weighed to the sample that ends it, inside the row's after / before window.</summary>
        private void SampleShares(double rel)
        {
            foreach (var e in _checks.Expect)
            {
                if (e.Cue is not { On: "share", Inner: { } inner }) continue;
                double? lo = TimeOf(e.After), hi = TimeOf(e.Before);
                if ((e.After is { Anchor: not null } && lo is null) || double.IsNegativeInfinity(_prevSample) || (hi is { } h && rel > h + 1e-9)) continue;
                double weight = rel - Math.Max(_prevSample, lo ?? _prevSample);
                if (weight <= 0d || (e.Cue.While is { } gate && When(gate) is null)) continue;
                var (held, total) = _shares.TryGetValue(e, out var v) ? v : default;
                _shares[e] = (When(inner) is not null ? held + weight : held, total + weight);
            }
        }

        private bool ShareHolds(Expectation e)
        {
            var (held, total) = _shares.TryGetValue(e, out var v) ? v : default;
            return total > 0d && total >= e.Cue.AtLeastSeconds - 1e-9 && Compare(JsonValue.Create(held / total), e.Cue.Op, e.Cue.Value);
        }

        /// <summary>⭐ CE-13146 — <c>through</c> / <c>notThrough</c>: the round's PASSED crossings (kind or material) contain / contain no such text.</summary>
        private bool ThroughOk(long seq, CheckCue c)
        {
            if (c.ThroughText is null && c.NotThrough is null) return true;
            _crossings.TryGetValue(seq, out var list);
            bool Has(string text)
            {
                if (list != null)
                    foreach (var x in list)
                        if (x is JsonObject o && o["passed"] is JsonValue p && p.TryGetValue<bool>(out var ok) && ok
                            && ((o["kind"]?.ToString() ?? "").Contains(text, StringComparison.Ordinal) || (o["material"]?.ToString() ?? "").Contains(text, StringComparison.Ordinal))) return true;
                return false;
            }
            return (c.ThroughText is not { } t || Has(t)) && (c.NotThrough is not { } n || !Has(n));
        }

        /// <summary>⭐ <c>CE-2455</c> — <paramref name="holds"/> for <paramref name="unit"/> (−1 = the cue itself) at this sample, and it has held at every sample
        /// for <see cref="CheckCue.For"/> s; a break starts it again. 0 ⇒ at once.</summary>
        private bool Lasted(CheckCue c, int unit, bool holds)
        {
            var key = (c, unit);
            holds &= !_gateShut;   // ⭐ CE-13146 — while: not counted, and for starts again
            if (!holds) { _heldSince.Remove(key); return false; }
            if (!_heldSince.TryGetValue(key, out var since)) _heldSince[key] = since = _rel;
            bool lasted = _rel - since >= c.For - 1e-9;
            if (lasted && unit >= 0) _holder[c] = unit;   // ⭐ CE-2458 — who
            return lasted;
        }

        /// <summary>⭐ <c>CE-2455</c> — the unit is still in the fight: alive and not incapacitated — <c>Injury.IsInTheFight</c>
        /// on a live repository; on dumped components (the cluster tier) the same rule read from <c>Health</c> and <c>InjuryThresholds</c> (the RT-5 precedent).</summary>
        private bool InTheFight(int id)
        {
            if (_w.World is { } world)
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (!e.IsNull && world.IsAlive(e)) return Fdp.Toolkit.Combat.Injury.IsInTheFight(world, e);
            }
            var comps = Components(id);
            if (comps?["Health"] is not JsonObject hp || Num(hp["Current"]) is not { } cur) return true;   // no health: nothing takes it out of the fight
            if (cur <= 0) return false;
            double max = Num(hp["Max"]) ?? 0;
            double below = Num(comps["InjuryThresholds"]?["IncapacitatedBelow"]) ?? 0;
            return max <= 0 || cur / max >= below;
        }

        private List<Fdp.Toolkit.Spatial.Eqs.CoverPoint> VehiclePoints(EntityRepository world)
        {
            if (_vehiclePoints != null) return _vehiclePoints;
            _vehiclePoints = new List<Fdp.Toolkit.Spatial.Eqs.CoverPoint>();
            var terrain = world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
            Fdp.Toolkit.Spatial.Eqs.VehicleCover.StandingPoints(world, terrain, _vehiclePoints);
            return _vehiclePoints;
        }

        /// <summary>⭐ <c>CE-4672</c> — <c>bunched</c>: at least two LIVE units <see cref="AnchorSpec.Who"/> names, and EVERY one of them within <see cref="CheckCue.M"/> of
        /// their centre (horizontal) — a squad standing in a knot. Both tiers (<see cref="PositionOf"/>).</summary>
        private bool BunchedHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who) return false;
            var at = new List<System.Numerics.Vector2>();
            foreach (var id in UnitsNamed(who))
                if (HealthOf(id) is > 0f && (!c.Fighting || InTheFight(id)) && PositionOf(id) is { } p) at.Add(new System.Numerics.Vector2(p.X, p.Y));
            if (at.Count < Math.Max(2, c.Men)) return false;   // ⭐ CE-2466 — fewer than men is no knot
            var centre = System.Numerics.Vector2.Zero;
            foreach (var p in at) centre += p;
            centre /= at.Count;
            foreach (var p in at) if (System.Numerics.Vector2.Distance(p, centre) > c.M) return false;
            return true;
        }

        private readonly List<(CarKinem.Controllers.ParkedHull Hull, float Z)> _hulls = new();

        /// <summary>⭐ <c>CE-18128</c> — <c>touch</c>: the hulls of two LIVE vehicles <see cref="AnchorSpec.Who"/> names stand at least <c>m</c> metres inside each other (their footprints, turned as they are, on
        /// one level). 📌 The user saw two ambulances of the showcase drawn through each other; a health row misses a slow one. People and groups the name matches have no hull and do not count.</summary>
        private bool TouchHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || (_w.SimWorld ?? _w.World) is not { } world || !world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) return false;
            _hulls.Clear();
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f) continue;
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e) || !world.HasComponent<SimTransform>(e) || !world.HasComponent<CarKinem.Core.VehicleParams>(e)
                    || !CarKinem.Controllers.HullClearance.HasHull(in world.GetComponentRO<CarKinem.Core.VehicleParams>(e))) continue;
                Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.Dimensions(world, e, out float length, out float width);
                length -= c.M; width -= c.M;
                if (length <= 0f || width <= 0f) continue;
                var t = world.GetComponentRO<SimTransform>(e);
                var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, t.Rotation);
                var at = new System.Numerics.Vector2(t.Position.X, t.Position.Y);
                var fwd = System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(f.X, f.Y) + new System.Numerics.Vector2(1e-6f, 0f));
                foreach (var (hull, z) in _hulls)
                    if (MathF.Abs(z - t.Position.Z) < 2f && hull.Overlaps(at, fwd, length, width)) return true;
                _hulls.Add((new CarKinem.Controllers.ParkedHull(at, fwd, length * 0.5f, width * 0.5f), t.Position.Z));
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13490</c> — <c>inhull</c>: a LIVE man <see cref="AnchorSpec.Who"/> names, on his own feet (no seat, no deck, in no doorway), stands at least <c>m</c> metres inside a vehicle's hull, on its level.
        /// 📌 The user saw a policeman standing in the middle of his car: he had been authored into a seat somebody else was spawned into, and no row could say it. Quantified.</summary>
        private bool InHullHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || (_w.SimWorld ?? _w.World) is not { } world || !world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) return false;
            _hulls.Clear();
            foreach (var v in world.Query().With<CarKinem.Core.VehicleParams>().With<SimTransform>().Build())
            {
                if (!CarKinem.Controllers.HullClearance.HasHull(in world.GetComponentRO<CarKinem.Core.VehicleParams>(v))) continue;
                Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.Dimensions(world, v, out float length, out float width);
                if (length <= 2f * c.M || width <= 2f * c.M) continue;
                var t = world.GetComponentRO<SimTransform>(v);
                var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, t.Rotation);
                _hulls.Add((new CarKinem.Controllers.ParkedHull(new System.Numerics.Vector2(t.Position.X, t.Position.Y),
                    System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(f.X, f.Y) + new System.Numerics.Vector2(1e-6f, 0f)), length * 0.5f - c.M, width * 0.5f - c.M), t.Position.Z));
            }
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                if (HealthOf(id) is not > 0f) continue;
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e) || !world.HasComponent<SimTransform>(e)
                    || world.HasComponent<CarKinem.Core.VehicleParams>(e) && CarKinem.Controllers.HullClearance.HasHull(in world.GetComponentRO<CarKinem.Core.VehicleParams>(e))) continue;
                units++;
                bool inside = false;
                if (!Seated(world, e) && !(world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(e))
                    && !(world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>() && world.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(e)))
                {
                    var p = world.GetComponentRO<SimTransform>(e).Position;
                    foreach (var (hull, z) in _hulls)
                        if (MathF.Abs(z - p.Z) < 1.5f && hull.Overlaps(new System.Numerics.Vector2(p.X, p.Y), System.Numerics.Vector2.UnitX, 0.01f, 0.01f)) { inside = true; break; }
                }
                if (Lasted(c, id, inside)) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        // ── ⭐⭐ CE-5130 — the route cue (DESIGN_Sparse_Terrain_Build §7a): the path the mover HOLDS, never a second plan ──────

        /// <summary>A GROUND plan "ends at the order's point" within this (m), or the order's arrival radius when larger: a vehicle's plan may be partial and read the same
        /// (NOTE_Backend_To_Zones_Partial_Ground_Plan).</summary>
        public const float GroundRouteEndM = 5f;

        /// <summary>The same for a boat's or an aircraft's path: an open-water route ends within a cell of its point, its end pulled back half a ship.</summary>
        public const float AirPathEndM = 250f;

        private readonly List<System.Numerics.Vector2> _route = new();

        private bool RouteHolds(CheckCue c)
        {
            if (c.Spec.Who is not { } who || (_w.SimWorld ?? _w.World) is not { } world) return false;
            int units = 0, held = 0;
            foreach (var id in UnitsNamed(who))
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (e.IsNull || !world.IsAlive(e)) continue;
                units++;
                if (Lasted(c, id, RouteOf(world, e, out float length, out bool planned) && RouteMatches(c, length, planned))) held++;
            }
            return Quantified(c.Quantifier, units, held);
        }

        private bool RouteMatches(CheckCue c, float length, bool planned)
        {
            if (c.Planned is { } wanted && wanted != planned) return false;
            if (c.RouteLength is { } l && !Compare(JsonValue.Create((double)length), l.Op, l.Value)) return false;
            float within = c.Spec.Within;
            if (c.Ends is { } end && System.Numerics.Vector2.Distance(_route[^1], end) > within) return false;
            if (c.Passes is { } pass && DistanceToRoute(pass) > within) return false;
            if (c.Avoids is { } avoid && DistanceToRoute(avoid) <= within) return false;
            return true;
        }

        private float DistanceToRoute(System.Numerics.Vector2 p)
        {
            float best = System.Numerics.Vector2.Distance(_route[0], p);
            for (int i = 1; i < _route.Count; i++)
            {
                var a = _route[i - 1];
                var d = _route[i] - a;
                float len = d.LengthSquared();
                float t = len > 1e-9f ? Math.Clamp(System.Numerics.Vector2.Dot(p - a, d) / len, 0f, 1f) : 0f;
                best = MathF.Min(best, System.Numerics.Vector2.Distance(p, a + d * t));
            }
            return best;
        }

        /// <summary>
        /// Fills <c>_route</c> with the path the mover of <paramref name="e"/> holds for its CURRENT order: a boat's / aircraft's <c>AirPath</c>, else the ground mover's
        /// trajectory (<c>NavState.TrajectoryId</c>: the host's pool, or the recorded <c>PathTrace</c> — thinned to 32 points — where the host has none).
        /// <paramref name="planned"/> = it is a whole one: its end is at the order's point.
        /// </summary>
        private bool RouteOf(EntityRepository world, Entity e, out float length, out bool planned)
        {
            _route.Clear();
            length = 0f;
            planned = false;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>() || !world.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e)) return false;
            var intent = world.GetComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e);
            if (intent.Mode == Fdp.Toolkit.Navigation.NavigationMode.None) return false;
            bool toPoint = intent.Mode is Fdp.Toolkit.Navigation.NavigationMode.PathToPoint or Fdp.Toolkit.Navigation.NavigationMode.DirectPoint;

            if (world.TryGetTable(typeof(Fdp.Toolkit.Motion.AirPath), out _) && world.HasManagedComponent<Fdp.Toolkit.Motion.AirPath>(e))
            {
                var path = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<Fdp.Toolkit.Motion.AirPath>(e);
                if (path.IntentId != intent.IntentId || path.Points.Length < 2) return false;
                foreach (var p in path.Points) _route.Add(new System.Numerics.Vector2(p.X, p.Y));
                length = path.Length;
                var goal = (System.Numerics.Vector3)intent.FinalDestination;
                planned = !toPoint || System.Numerics.Vector2.Distance(_route[^1], new(goal.X, goal.Y)) <= MathF.Max(intent.ArrivalRadius, AirPathEndM);
                return true;
            }

            if (!world.IsComponentTypeRegistered<CarKinem.Core.NavState>() || !world.HasComponent<CarKinem.Core.NavState>(e)) return false;
            var nav = world.GetComponentRO<CarKinem.Core.NavState>(e);
            if (nav.Mode != CarKinem.Core.KinematicsMode.CustomTrajectory || nav.TrajectoryId == 0) return false;
            if (!world.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(e) || world.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(e).IntentId != intent.IntentId) return false;
            if (!_w.TryGetPath(nav.TrajectoryId, _route, out length))
            {
                if (!world.IsComponentTypeRegistered<CarKinem.Core.PathTrace>() || !world.HasComponent<CarKinem.Core.PathTrace>(e)) return false;
                var trace = world.GetComponent<CarKinem.Core.PathTrace>(e);
                if (trace.TrajectoryId != nav.TrajectoryId) return false;
                foreach (var p in trace.PointsRO()) _route.Add(new System.Numerics.Vector2(p.Position.X, p.Position.Y));
                length = trace.TotalLength;
            }
            if (_route.Count < 2) return false;
            var to = Fdp.Toolkit.Navigation.NavigationDestination.Of(world, e, intent);
            planned = !toPoint || System.Numerics.Vector2.Distance(_route[^1], new(to.X, to.Y)) <= MathF.Max(intent.ArrivalRadius, GroundRouteEndM);
            return true;
        }

        private static bool Quantified(string quantifier, int units, int held) => quantifier switch
        {
            "any" => held > 0,
            "all" => units > 0 && held == units,
            _ when quantifier.EndsWith('%') => units > 0 && held * 100 >= int.Parse(quantifier.AsSpan(8, quantifier.Length - 9), NumberStyles.None, CultureInfo.InvariantCulture) * units,
            _ => held >= int.Parse(quantifier.AsSpan(8), NumberStyles.Integer, CultureInfo.InvariantCulture),
        };

        /// <summary>A unit's current health from its dump; null when it has none (a squad, a vehicle without one).</summary>
        private float? HealthOf(int id) => Components(id)?["Health"] is JsonObject hp && Num(hp["Current"]) is { } h ? (float)h : null;

        /// <summary>⭐ CE-9009 — a unit's position in either tier: the live repository's <c>SimTransform</c>, else its dumped components (the cluster tier).</summary>
        private System.Numerics.Vector3? PositionOf(int id)
        {
            if (_w.World is { } world)
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(id).Resolve(world);
                if (!e.IsNull && world.HasComponent<SimTransform>(e)) return world.GetComponentRO<SimTransform>(e).Position;
                // ⭐ CE-4672 — a unit the repository does not hold (a rail's dumped unit beside a real cover database) is read from its dump below
            }
            if (_w.PositionNow(id) is { } now) return now;   // ⭐ CE-19004 — all of one frame
            return Components(id) is { } comps && At(comps, "SimTransform.Position") is JsonArray pos && pos.Count >= 3
                ? new System.Numerics.Vector3((float)(Num(pos[0]) ?? 0), (float)(Num(pos[1]) ?? 0), (float)(Num(pos[2]) ?? 0)) : null;
        }

        private double Rel(JsonNode? firedAt) => (Num(firedAt) ?? _t0 + _rel) - _t0;

        /// <summary>⭐ RT-5 (R-3094) — a STATE cue on one unit's DUMPED components (enum fields by name, a vector as [x, y, z]): the comparison is
        /// AnchorBook's own, value for value; only the reading differs.</summary>
        private bool StateHolds(AnchorSpec a, JsonObject comps)
        {
            switch (a.On)
            {
                case "near":
                    if (a.Point is null || At(comps, "SimTransform.Position") is not JsonArray pos || pos.Count < 2) return false;
                    // ⭐ CE-3712 — THE near test (AnchorSpec.NearHolds): 3-D when the row gives a height
                    return a.NearHolds(new System.Numerics.Vector3((float)(Num(pos[0]) ?? 0), (float)(Num(pos[1]) ?? 0), pos.Count > 2 ? (float)(Num(pos[2]) ?? 0) : 0f));
                case "task":
                    if (comps["BehaviorState"] is not JsonObject bs) return false;
                    int hash = (int)(Num(bs["ActiveBehaviorHash"]) ?? 0);
                    // the hash's name: the world's own map, else the start record of the behaviour now running (the dump carries no registry)
                    string? started = comps["BehaviorStartRecord"]?["BehaviorName"]?.ToString();
                    return AnchorBook.TaskHolds(a, hash, h => _w.BehaviourName(h) ?? started);
                case "side":
                    return Enum.TryParse<Fdp.Core.ForceId>(At(comps, "EntityInfo.ForceId")?.ToString(), true, out var side) && AnchorBook.SideHolds(a, side);
                case "health":
                    if (comps["Health"] is not JsonObject hp) return false;
                    return AnchorBook.HealthHolds(a, (float)(Num(hp["Current"]) ?? 0), (float)(Num(hp["Max"]) ?? 0));
                case "embark":
                    return AnchorBook.EmbarkHolds(a, comps["IsEmbarkedTag"] is JsonObject);
                case "gesture":
                    return AnchorBook.GestureHolds(a, Enum.TryParse<Fdp.Toolkit.Combat.GestureKind>(At(comps, "Demeanour.Kind")?.ToString(), true, out var g) ? g : Fdp.Toolkit.Combat.GestureKind.None);
                default:
                    return false;
            }
        }

        private JsonObject? Components(int id)
        {
            if (!_comps.TryGetValue(id, out var c)) _comps[id] = c = _w.Components(id);
            return c;
        }

        /// <summary>⭐ CE-4723 — what the run's training do-rows were answered (by row name).</summary>
        public TrainingAnswers TrainingAnswers { get; } = new();

        /// <summary>⭐ CE-2515 B — what the run saw of each course episode's malfunctions (fed every frame by <see cref="Observe(double)"/>).</summary>
        public EpisodeFaultLog Faults { get; } = new();

        /// <summary>⭐ CE-4723 (TG-3) — the cue's path, read through the run's training service (never the files), compared by <c>op</c> / <c>value</c>.</summary>
        private bool TrainingHolds(CheckCue c)
        {
            if (c.Path is null) return false;
            var parsed = TrainingPath.Parse(c.Path);
            if (parsed.Ok && parsed.Kind.StartsWith("episode", StringComparison.Ordinal))   // ⭐ CE-4767 (§18 ED-3) — read from the WORLD, not the training service
                return _w.World is { } ew && Compare(EpisodeCue.Read(ew, EpisodeAction.EpisodeIdOf(_checks.Scenario, parsed.Arg1), parsed.Kind), c.Op, c.Value);
            if (parsed.Ok && parsed.Kind == "flowEpisodeFaults")   // ⭐ CE-2515 B — what the run saw of the n-th episode's malfunctions (the drone is gone with its episode; the log is not)
                return int.TryParse(parsed.Arg2, out int fi) && Faults.Faults(fi) is { } fs && Compare(System.Text.Json.Nodes.JsonValue.Create(fs), c.Op, c.Value);
            if (parsed.Ok && parsed.Kind == "flowEpisodeFaultsSame")
                return int.TryParse(parsed.Arg2, out int si) && int.TryParse(parsed.Arg3, out int sj) && Compare(System.Text.Json.Nodes.JsonValue.Create(Faults.Same(si, sj)), c.Op, c.Value);
            if (parsed.Ok && parsed.Kind == "flowEpisodeEntities")   // ⭐ CE-6510 (§47) — the n-th attempt's course entities still in the WORLD (the flow's own list says WHICH episode)
            {
                var eps = _w.TrainingSeats?.ExistingFlow(int.TryParse(parsed.Arg1, out int fn) ? fn : -1)?.Episodes;
                return eps is not null && int.TryParse(parsed.Arg2, out int ix) && ix >= 1 && ix <= eps.Count && _w.World is { } fw
                    && Compare(EpisodeCue.Read(fw, eps[ix - 1].EpisodeId, "episodeEntities"), c.Op, c.Value);
            }
            if (parsed.Ok && parsed.Kind.StartsWith("rule", StringComparison.Ordinal))   // ⭐ CE-4796 — a rule's status by TITLE, from the world
                return _w.World is { } rw && Compare(RuleCue.Read(rw, parsed.Arg1, parsed.Kind), c.Op, c.Value);
            if (_w.Training is not { } host) return false;
            return parsed.Ok && Compare(TrainingPath.Read(host, TrainingAnswers, parsed, _w.TrainingSeats, _w.InReview, _w.DebriefOf), c.Op, c.Value);
        }

        /// <summary>⭐ CE-4732 (TG-4) — the man a check-in ROW brought: the world's own answer by name, else the man stamped with that row's accepted check-in id.</summary>
        internal int? ManOfCheckIn(string row)
            => FlowManOf(row) ?? _w.TraineeMan(row) ?? (TrainingAnswers.CheckIns.TryGetValue(row, out var ci) && ci.Ok ? _w.TraineeManById(ci.Value!.CheckIn) : null);

        /// <summary>⭐ backend (LV-3, DESIGN_Scenario_Regression.md) — the <paramref name="n"/>-th device (1-based) made with <paramref name="man"/>: the one
        /// deploy client's answer (<c>DeployFlowSystem.DeviceNetIds</c>), held by the station flow that ran him; null when no flow ran him or he has fewer.</summary>
        private int? DeviceOfMan(int man, int n)
        {
            if (n < 1 || _w.TrainingSeats is not { } seats) return null;
            for (int s = 1; s <= Math.Max(seats.Count, 8); s++)   // the seats are numbered 1…8 (ST2-3)
                if (seats.ExistingFlow(s) is { } f && f.ManNetId == man) return n <= f.DeviceNetIds.Count ? f.DeviceNetIds[n - 1] : null;
            return null;
        }

        /// <summary>⭐ CE-3510 (training §22.6 R-5) — <paramref name="man"/>'s PRIMARY weapon by the executor's own rule (<c>WeaponSystems.PrimaryMount</c>): the weapon in his
        /// hands, or he himself when he carries a mount of his own; null when he is not in the world or has nothing to fire.</summary>
        private int? PrimaryOfMan(int man)
        {
            if (_w.World is not { } world) return null;
            var e = Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(world, man);
            if (e.IsNull || !world.IsAlive(e)) return null;
            if (Fdp.Toolkit.Combat.WeaponSystems.PrimaryMount(world, e, out var mount) == 0 && !world.HasComponent<Fdp.Toolkit.Combat.Components.WeaponState>(e)) return null;
            int id = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, mount);
            return id > 0 ? id : null;
        }

        /// <summary>⭐ CE-4750 — the device <paramref name="man"/>'s cabin seat operates, from the flow that ran him; null when none.</summary>
        private int? SeatDeviceOfMan(int man)
        {
            if (_w.TrainingSeats is not { } seats) return null;
            for (int s = 1; s <= Math.Max(seats.Count, 8); s++)
                if (seats.ExistingFlow(s) is { } f && f.ManNetId == man) return f.SeatDeviceNetId > 0 ? f.SeatDeviceNetId : null;
            return null;
        }

        /// <summary>⭐ CE-4726c — <c>trainee:flow(n)</c>: the man station n's training flow spawned (the flow's own check-in has no row name); null when there is none yet.</summary>
        private int? FlowManOf(string row)
        {
            if (!row.StartsWith("flow(", StringComparison.Ordinal) || !row.EndsWith(')') || !int.TryParse(row.AsSpan(5, row.Length - 6), NumberStyles.None, CultureInfo.InvariantCulture, out int n)) return null;
            return _w.TrainingSeats?.ExistingFlow(n) is { ManNetId: > 0 } f ? f.ManNetId : null;
        }

        internal IEnumerable<int> UnitsNamed(string who)
        {
            if (CheckCue.IsKey(who))   // ⭐ CE-13290 — "@Key": the one entity carrying that RefKey (in from / to / of)
            {
                if (_w.KeyedUnit(who[1..]) is { } keyed) yield return keyed;
                yield break;
            }
            if (TypeRef.Is(who))   // ⭐ CE-13151 — the units of a type, a nameless one born during the run included
            {
                if (TypeRef.TryParse(who, out long type))
                    foreach (int id in _w.OfType(type)) yield return id;
                yield break;
            }
            if (SideRef.Is(who))   // ⭐ CE-2524 — the units of a side, narrowed by a name or *part; a side that does not parse names nobody
            {
                if (!SideRef.TryParse(who, out var side, out var pattern)) yield break;
                foreach (int id in UnitsNamed(pattern))
                    if (SideOf(id) == side) yield return id;
                yield break;
            }
            if (who.StartsWith(CabinRef.Prefix, StringComparison.Ordinal))   // ⭐ CE-4750 (FS-G8) — the cabin's vehicle, found by CabinOf (none ⇒ no unit)
            {
                string rest = who.Substring(CabinRef.Prefix.Length);
                int st = rest.IndexOf(CabinRef.StationInfix, StringComparison.Ordinal);
                if (st >= 0)
                {
                    if (int.TryParse(rest.AsSpan(st + CabinRef.StationInfix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int n) && _w.CabinStationDevice(rest.Substring(0, st), n) is { } device) yield return device;
                    yield break;
                }
                if (_w.CabinVehicle(rest) is { } vehicle) yield return vehicle;
                yield break;
            }
            if (TraineeRef.Is(who))   // ⭐ CE-4723 (TG-4) — the man a check-in brought, through the world's seam (none yet ⇒ no unit)
            {
                if (ManOfCheckIn(TraineeRef.CheckInOf(who)) is not { } man) yield break;
                if (TraineeRef.IsSeat(who)) { if (SeatDeviceOfMan(man) is { } seatDevice) yield return seatDevice; yield break; }   // ⭐ CE-4750 — his cabin seat's device
                if (TraineeRef.IsWeapon(who)) { if (PrimaryOfMan(man) is { } weapon) yield return weapon; yield break; }   // ⭐ CE-3510 — his primary (the weapon in his hands)
                int device = TraineeRef.DeviceOf(who);
                if (device == 0) { yield return man; yield break; }
                if (DeviceOfMan(man, device) is { } d) yield return d;   // ⭐ backend (LV-3) — trainee:<row>/device:<n>
                yield break;
            }
            // ⭐ R-8335 (agg-behaviors, cross-lane) — a NETWORK ID names the unit too, as the near / task cues already read it (WorldUnits.Resolve): an
            //   UNNAMED entity (a stochastic unit's split children, which carry no name) is otherwise out of every field cue's reach
            if (who.Length > 0 && char.IsAsciiDigit(who[0]) && int.TryParse(who, NumberStyles.None, CultureInfo.InvariantCulture, out int networkId))
            {
                yield return networkId;
                yield break;
            }
            if (who.StartsWith('*'))
            {
                var part = who[1..];
                foreach (var (id, n) in _nameOf)
                    if (n.Contains(part, StringComparison.Ordinal)) yield return id;
            }
            else
                foreach (var (id, n) in _nameOf)
                    if (string.Equals(n, who, StringComparison.Ordinal)) yield return id;   // every unit that carries the name
        }

        /// <summary>⭐ CE-2524 — a unit's side from its dumped <c>EntityInfo.ForceId</c>, read once per unit and kept (a side does not change mid-run); null with none.</summary>
        private Fdp.Core.ForceId? SideOf(int id)
        {
            if (_sideOf.TryGetValue(id, out var known)) return known;
            Fdp.Core.ForceId? side = _w.Components(id)?["EntityInfo"]?["ForceId"]?.ToString() is { } text
                                     && Enum.TryParse<Fdp.Core.ForceId>(text, true, out var f) ? f : null;
            _sideOf[id] = side;
            return side;
        }
        private readonly Dictionary<int, Fdp.Core.ForceId?> _sideOf = new();
        private readonly bool _hitCues;
        private readonly Dictionary<int, double> _diedAt = new();

        /// <summary>⭐ <c>CE-2539</c> — the round struck a man already DEAD (seen dead at an earlier sample than it was fired): a body in the line, not a
        /// hit on a man. 📐 uf-car-shootout: a Red round struck Red Rifleman 1 3 s after he died, and the friendly-fire rows broke.</summary>
        private bool OnABody(JsonObject r)
        {
            if (r["hit"] is not { } hit || Num(r["firedAt"]) is null) return false;
            int? id = Num(hit) is { } n ? (int)n : null;
            if (id is null) foreach (var (k, v) in _nameOf) if (string.Equals(v, hit.ToString(), StringComparison.Ordinal)) { id = k; break; }
            return id is { } i && _diedAt.TryGetValue(i, out var died) && died < Rel(r["firedAt"]) - 1e-9;
        }

        /// <summary>A row's unit (a network id, or the name already resolved) against a name or <c>*part</c>.</summary>
        private bool Is(JsonNode? unit, string who)
        {
            if (unit is null) return false;
            // ⭐ CE-4805 — "trainee:<row>[/weapon|/device:n]" is no NAME: it is the unit the check-in brought, resolved at run time as the field cues resolve it (UnitsNamed); the record's unit is its network id
            if (TraineeRef.Is(who))
            {
                // the row holds the unit's network id, or its NAME when the unit's table names it (ReadRows replaces an id by the name it knows): match either
                foreach (int member in UnitsNamed(who))
                    if (Num(unit) is { } uid ? (int)uid == member : _nameOf.TryGetValue(member, out var nm) && string.Equals(nm, unit.ToString(), StringComparison.Ordinal)) return true;
                return false;
            }
            // ⭐ CE-2539 — "side:<Force>[:<name>]" (the realism pack's rows): the round's unit is one of the side's units, by network id or by name
            if (SideRef.Is(who) || TypeRef.Is(who))
            {
                foreach (int member in UnitsNamed(who))
                    if (Num(unit) is { } sid ? (int)sid == member : _nameOf.TryGetValue(member, out var snm) && string.Equals(snm, unit.ToString(), StringComparison.Ordinal)) return true;
                return false;
            }
            string? name = Num(unit) is { } id ? (_nameEver.TryGetValue((int)id, out var n) ? n : null) : unit.ToString();
            if (name == null) return false;
            return who.StartsWith('*') ? name.Contains(who[1..], StringComparison.Ordinal) : string.Equals(name, who, StringComparison.Ordinal);
        }

        private static bool KindIs(string? kind, JsonNode want)
            => kind != null && (want is JsonArray many ? many.Any(x => string.Equals(x?.ToString(), kind, StringComparison.OrdinalIgnoreCase))
                                                       : string.Equals(want.ToString(), kind, StringComparison.OrdinalIgnoreCase));

        /// <summary>⭐ CE-4676 — the reports the inbox saw since the last sample, oldest first — through the verify world (the debug service's
        /// <c>GET /squad/reports</c>, which reads the BRAIN world; ⛔ not <see cref="IVerifyWorld.World"/>, which in the threaded editor is the UI's
        /// mirror and has no report log).</summary>
        private void ReadReports()
        {
            var fresh = new List<JsonObject>();
            foreach (var r in _w.Reports().OfType<JsonObject>())
            {
                long serial = (long)(Num(r["serial"]) ?? -1);
                if (serial <= _reportSeen) continue;
                var row = new JsonObject
                {
                    ["serial"] = serial, ["t"] = Math.Round((Num(r["seenAt"]) ?? 0d) - _t0, 4), ["kind"] = r["kind"]?.ToString(),
                    ["from"] = r["from"]?.DeepClone(), ["to"] = r["to"]?.DeepClone(),
                };
                if (r["line"] is { } said) { row["line"] = said.DeepClone(); row["seconds"] = r["seconds"]?.DeepClone(); }   // ⭐ CE-13499
                foreach (var k in new[] { "from", "to" })
                    if (Num(row[k]) is { } id && _nameEver.TryGetValue((int)id, out var n)) row[k] = n;
                fresh.Add(row);
            }
            foreach (var row in fresh.OrderBy(r => Num(r["serial"])))
            {
                _reports.Add(row);
                _reportSeen = Math.Max(_reportSeen, (long)(Num(row["serial"]) ?? -1));
            }
        }

        private void ReadRows()
        {
            // ⭐ the event rows (shots, blasts, reports) ACCUMULATE over the live run, and a REVIEW restores PAST records: reading the rows while one is up would count them twice. (An IndexOutOfRangeException in QueryCandidateIndex.Build during a review's restore is a SEPARATE engine finding — this guard does not fix it.)
            if (_w.InReview) return;
            ReadReports();
            NotePops();        // ⭐ CE-13447
            NoteCrossings();   // ⭐ CE-13366 — a crossing is transient (~3 s): record it the tick it appears, or a row can never see it
            foreach (var r in _w.Shots().OfType<JsonObject>())
            {
                long seq = (long)(Num(r["seq"]) ?? -1);
                if (seq <= _shotFloor) continue;
                // ⚠ a round is logged when FIRED and ends later in place: keep its latest row
                var row = (JsonObject)r.DeepClone();
                if (_readsCrossings && row["crossings"] is JsonArray cr) _crossings[seq] = (JsonArray)cr.DeepClone();   // ⭐ CE-13146 — through
                row.Remove("crossings");
                foreach (var k in new[] { "shooter", "target", "hit" })
                    if (Num(row[k]) is { } id && _nameEver.TryGetValue((int)id, out var n)) row[k] = n;
                _shots[seq] = row;
            }
            var fresh = new List<JsonObject>();
            foreach (var r in _w.Blasts().OfType<JsonObject>())
            {
                long seq = (long)(Num(r["seq"]) ?? -1);
                if (seq <= _blastFloor || seq <= _blastSeen) continue;
                var row = (JsonObject)r.DeepClone();
                row.Remove("rays");
                foreach (var k in new[] { "shooter", "struck" })
                    if (Num(row[k]) is { } id && _nameEver.TryGetValue((int)id, out var n)) row[k] = n;
                if (row["effects"] is JsonArray fx)
                    foreach (var x in fx.OfType<JsonObject>())
                        if (Num(x["entity"]) is { } eid && _nameEver.TryGetValue((int)eid, out var en)) x["entity"] = en;
                row["seenAt"] = Math.Round(_rel, 4);
                row["near"] = NearBurst(row["burst"]);   // ⭐ CE-13049 — who stood near it as it burst (the victims cue)
                fresh.Add(row);
            }
            foreach (var row in fresh.OrderBy(r => Num(r["seq"])))
            {
                _blasts.Add(row);
                _blastSeen = Math.Max(_blastSeen, (long)(Num(row["seq"]) ?? -1));
            }
        }

        private readonly Dictionary<CheckCue, HashSet<int>> _sinceOpen = new(ReferenceEqualityComparer.Instance);

        /// <summary>⭐ <c>CE-13049</c> — has <paramref name="since"/> held for unit <paramref name="id"/> at any sample so far (this one included)? Sticky per unit.</summary>
        private bool SinceOpen(CheckCue c, CheckCue since, int id)
        {
            if (!_sinceOpen.TryGetValue(c, out var open)) _sinceOpen[c] = open = new HashSet<int>();
            if (open.Contains(id)) return true;
            if (!FieldHolds(FieldSource(since, id), since.Path!, since.Op, since.Value, since.Elements, since.Where)) return false;
            open.Add(id);
            return true;
        }

        /// <summary>⭐ <c>CE-13049</c> — how far from a burst (m) the verifier records who stood there (the victims cue's reach).</summary>
        public const float VictimsReachMetres = 15f;

        /// <summary>⭐ <c>CE-13049</c> — the live units within <see cref="VictimsReachMetres"/> of a burst when it is first seen: <c>[{entity, d}]</c>.</summary>
        private JsonArray NearBurst(JsonNode? burst)
        {
            var near = new JsonArray();
            if (burst is not JsonArray b || b.Count < 3 || Num(b[0]) is not { } bx || Num(b[1]) is not { } by || Num(b[2]) is not { } bz) return near;
            var at = new System.Numerics.Vector3((float)bx, (float)by, (float)bz);
            foreach (var (id, name) in _nameEver)
            {
                if (HealthOf(id) is <= 0f || PositionOf(id) is not { } p) continue;
                float d = System.Numerics.Vector3.Distance(at, p);
                if (d <= VictimsReachMetres) near.Add(new JsonObject { ["entity"] = name, ["d"] = Math.Round(d, 2) });
            }
            return near;
        }

        /// <summary>⭐ <c>CE-13049</c> — a blast row passes the cue's <c>victims</c> filter (none set ⇒ every row).</summary>
        private bool VictimsOk(JsonObject row, CheckCue c)
            => c.VictimsWho == null
               || row["near"] is JsonArray near && near.OfType<JsonObject>().Any(x => Is(x["entity"], c.VictimsWho) && Num(x["d"]) <= c.VictimsWithinM);

        private static long MaxSeq(JsonArray rows) => rows.OfType<JsonObject>().Select(r => (long)(Num(r["seq"]) ?? -1)).DefaultIfEmpty(-1).Max();

        // ── values ────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// A number, whatever CLR type the row or dump built it from. ⚠ <c>TryGetValue&lt;double&gt;</c> alone answers false for a value
        /// created from a <c>long</c> or a <c>float</c> (a shot's <c>seq</c>, a position) — measured: every row was skipped as "no number".
        /// </summary>
        public static double? Num(JsonNode? n)
        {
            if (n is not JsonValue v) return null;
            if (v.TryGetValue<double>(out var d)) return d;
            if (v.TryGetValue<long>(out var l)) return l;
            if (v.TryGetValue<int>(out var i)) return i;
            if (v.TryGetValue<float>(out var f)) return f;
            if (v.TryGetValue<ulong>(out var ul)) return ul;
            if (v.TryGetValue<uint>(out var ui)) return ui;
            if (v.TryGetValue<short>(out var sh)) return sh;
            if (v.TryGetValue<ushort>(out var us)) return us;
            if (v.TryGetValue<byte>(out var b)) return b;
            if (v.TryGetValue<sbyte>(out var sb)) return sb;
            if (v.TryGetValue<decimal>(out var m)) return (double)m;
            return null;
        }

        /// <summary>The value at <c>A.B.C</c> (an array index is a number part).</summary>
        /// <summary>⭐ R-8320 — a <c>field</c> cue's test on one unit: a plain path compares the value there; a path with a <c>*</c> part (<c>UnitSlotTable.Slots.*.Health</c>) holds when at
        /// least <paramref name="elements"/> elements of that array satisfy the comparison — among those a <c>where</c> row passes (the unused slots of a fixed array are all zeros: <c>"where": {"CompositeSlot": [">", 0]}</c>) (the ONE wildcard: the first <c>*</c> walks an array, the rest of the path is read per element).</summary>
        public static bool FieldHolds(JsonNode? comps, string path, string op, JsonNode? want, int elements, IReadOnlyList<(string Field, string Op, JsonNode? Value)>? where = null)
        {
            int star = path.IndexOf(".*.", StringComparison.Ordinal);
            if (star < 0) return Compare(At(comps, path), op, want);
            if (At(comps, path[..star]) is not JsonArray arr) return false;
            string rest = path[(star + 3)..];
            int n = 0;
            for (int i = 0; i < arr.Count; i++)
                if ((where == null || where.Count == 0 || (arr[i] is JsonObject elt && WhereOk(elt, where))) && Compare(At(arr[i], rest), op, want) && ++n >= elements) return true;
            return false;
        }

        public static JsonNode? At(JsonNode? node, string path) => Fdp.Toolkit.Scenario.ComponentJsonPath.Get(node, path);

        public static bool Compare(JsonNode? value, string op, JsonNode? want)
        {
            if (value is null) return op == "==" && want is null;
            double? a = Num(value) ?? Length(value), b = Num(want);
            switch (op)
            {
                case "==": return a is { } x && b is { } y ? Math.Abs(x - y) <= 1e-3 : Text(value) == Text(want);
                case "!=": return !Compare(value, "==", want);
                case "<": return a < b;
                case "<=": return a <= b;
                case ">": return a > b;
                case ">=": return a >= b;
                case "in": return want is JsonArray set && set.Any(w => Compare(value, "==", w));
                case "contains": return Text(value).Contains(Text(want), StringComparison.Ordinal);
                default: return false;
            }
        }

        /// <summary>⭐ <c>CE-13472</c> — a VECTOR (2 or 3 numbers) compared with a number is its length: <c>"path": "SimVelocity.Linear", "op": ">=", "value": 0.9</c> is a speed.</summary>
        private static double? Length(JsonNode? n)
        {
            if (n is not JsonArray { Count: 2 or 3 } v) return null;
            double sum = 0d;
            foreach (var x in v) { if (Num(x) is not { } c) return null; sum += c * c; }
            return Math.Sqrt(sum);
        }

        private static string Text(JsonNode? n) => n is JsonValue v ? v.ToString() : n?.ToJsonString() ?? "";

        private static bool WhereOk(JsonObject row, IReadOnlyList<(string Field, string Op, JsonNode? Value)> where)
            => where.All(w => Compare(At(row, w.Field), w.Op, w.Value));
    }

    /// <summary>
    /// ⭐ <c>CE-4042</c> (§4) — the run as a golden: the times, the rows, and every named unit at every <c>golden.every</c> seconds — its
    /// position and health in full, every component as a short hash of its dump (a full dump of a 7-unit scenario was 1.7 MB a minute;
    /// a hash still names the FIRST component to differ, which is where a bisect starts).
    /// </summary>
    public sealed class ScenarioGolden
    {
        public const string FileName = "golden.json";

        /// <summary>⭐ <c>CE-3334</c> — the version of the by-meaning rules a golden was captured with (<c>"meaning"</c> in the file): handles by
        /// meaning. (2 also wrote per-run creation request ids by meaning; that component is gone — CE-4266 — so nothing per-run is left.)</summary>
        public const int MeaningVersion = 2;

        private readonly IVerifyWorld _w;
        private readonly bool _full;
        private readonly JsonArray _snapshots = new();
        private readonly string[] _visible;

        /// <param name="full">Keep each component in full, not its hash (<c>golden.full</c> — to run a difference down).</param>
        /// <param name="checkPaths">⭐ RT-3 — the paths the scenario's checks read: kept in each snapshot's VISIBLE state beside
        /// <see cref="VisibleState.Paths"/>.</param>
        public ScenarioGolden(IVerifyWorld world, bool full = false, IEnumerable<string>? checkPaths = null)
        {
            _w = world ?? throw new ArgumentNullException(nameof(world));
            _full = full;
            _visible = VisibleState.Paths.Concat(checkPaths ?? Array.Empty<string>()).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        public int Snapshots => _snapshots.Count;

        /// <summary>The time of the last snapshot (−∞ when none).</summary>
        public double LastTime { get; private set; } = double.NegativeInfinity;

        public void Snapshot(double rel)
        {
            var units = new JsonObject();
            // ⭐ two units that share a name are both kept: "M1 Abrams", "M1 Abrams #2" (in network-id order — ids repeat per world)
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            var all = new List<(string Name, JsonObject Comps)>();
            foreach (var (id, unitName) in _w.Named().OrderBy(x => x.Name, StringComparer.Ordinal).ThenBy(x => x.Id))
            {
                int k = seen[unitName] = seen.TryGetValue(unitName, out var c) ? c + 1 : 1;
                if (_w.Components(id) is { } found) all.Add((k == 1 ? unitName : $"{unitName} #{k}", found));
            }
            foreach (var (name, comps) in all)
            {
                var hashes = new JsonObject();
                foreach (var (type, value) in comps.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    var meant = ByMeaning(value?.DeepClone());
                    // ⭐ CE-3814 — NavigationIntent.OrderedOffDeck is derived from BehaviorState.Origin (hashed here already): left out, so a golden captured before it
                    //   existed still compares.
                    // ⭐ CE-3824 — NavigationIntent.MaySwim likewise (derived from the order's mask and its goal): left out, so a golden captured before it existed still compares.
                    if (type == "NavigationIntent" && meant is JsonObject intent) { intent.Remove("OrderedOffDeck"); intent.Remove("MaySwim"); }
                    hashes[type] = _full ? meant : Hash(meant);
                }
                var p = ConditionBook.At(comps, "SimTransform.Position");
                units[name] = new JsonObject
                {
                    ["position"] = p switch
                    {
                        JsonObject o => new JsonArray(R(o["X"]), R(o["Y"]), R(o["Z"])),
                        JsonArray a => new JsonArray(a.Select(R).ToArray()),   // the dump writes a vector as [x, y, z]
                        _ => p?.DeepClone(),
                    },
                    ["health"] = ConditionBook.At(comps, "Health.Current")?.DeepClone(),
                    ["visible"] = Visible(comps),
                    ["components"] = hashes,
                };
            }
            _snapshots.Add(new JsonObject { ["t"] = Math.Round(rel, 4), ["units"] = units });
            LastTime = rel;
        }

        /// <summary>⭐ RT-3 — the unit's VISIBLE state: each of <see cref="VisibleState.Paths"/> and the checks' paths it carries (handles by
        /// meaning, numbers to 0.001).</summary>
        private JsonObject Visible(JsonObject comps)
        {
            var o = new JsonObject();
            foreach (var path in _visible)
                if (ConditionBook.At(comps, path) is { } v) o[path] = RoundAll(ByMeaning(v.DeepClone()));
            return o;
        }

        private static JsonNode? RoundAll(JsonNode? n)
        {
            switch (n)
            {
                case JsonObject o: foreach (var k in o.Select(kv => kv.Key).ToList()) if (o[k] is JsonValue) o[k] = R(o[k]); else RoundAll(o[k]); return o;
                case JsonArray a: for (int i = 0; i < a.Count; i++) if (a[i] is JsonValue) a[i] = R(a[i]); else RoundAll(a[i]); return a;
                default: return R(n);
            }
        }

        private static readonly System.Text.RegularExpressions.Regex HandleShape = new(@"^\[(\d+), v\d+\]$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        /// <summary>
        /// ⭐ A held entity handle (<c>"[12, v1]"</c> — its INDEX, i.e. allocation order) becomes the unit it means (<c>"@Technical"</c>, or
        /// <c>"@?"</c> unnamed): ⛔ otherwise one entity more or less renumbers every later handle and every holder's hash changes with no
        /// change in meaning. 📌 Measured by backend on <c>ua-tank-ammo</c> (CE-2349 created one item fewer ⇒ <c>IsEmbarkedTag</c> and
        /// <c>PassengerBuffer</c> differed). ⚠ A network id held as a NUMBER is not rewritten — it cannot be told from any other number.
        /// </summary>
        private JsonNode? ByMeaning(JsonNode? n) => Meant(n) ?? n;

        /// <summary>The name a held handle means, or null when <paramref name="n"/> is not one — containers are rewritten in place, and only
        /// a REPLACED child is assigned back (⛔ assigning a node to its own slot throws "The node already has a parent").</summary>
        private JsonNode? Meant(JsonNode? n)
        {
            switch (n)
            {
                case JsonObject o:
                    foreach (var k in o.Select(kv => kv.Key).ToList()) if (Meant(o[k]) is { } r) o[k] = r;
                    return null;
                case JsonArray a:
                    for (int i = 0; i < a.Count; i++) if (Meant(a[i]) is { } r) a[i] = r;
                    return null;
                case JsonValue v when v.TryGetValue<string>(out var text) && HandleShape.Match(text) is { Success: true } m:
                    return JsonValue.Create("@" + (_w.NameOfEntityIndex(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)) ?? "?"));
                case JsonValue v when ConditionBook.Num(v) is { } d && !double.IsFinite(d):
                    return Unwritable(d);
                default:
                    return null;
            }
        }

        private static JsonNode? R(JsonNode? n) => ConditionBook.Num(n) is { } d
            ? (double.IsFinite(d) ? JsonValue.Create(Math.Round(d, 3)) : Unwritable(d))
            : n?.DeepClone();

        /// <summary>⛔ JSON cannot write a non-finite number (it throws) — 📐 measured: a component held one and the whole verify failed at
        /// step 256. Written as its name instead: deterministic, and still says what the value was.</summary>
        private static JsonNode Unwritable(double d) => JsonValue.Create(double.IsNaN(d) ? "NaN" : d > 0 ? "Infinity" : "-Infinity");

        /// <summary>FNV-1a 64 of the value's JSON — the dump writes a component's fields in one fixed order, so equal values hash alike.</summary>
        public static string Hash(JsonNode? value)
        {
            ulong h = 14695981039346656037UL;
            foreach (byte b in Encoding.UTF8.GetBytes(value?.ToJsonString() ?? "null")) { h ^= b; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        /// <summary>⭐ CE-4045 H1a — only the snapshots (what <see cref="CompareFrom"/> reads): a recorded run has no condition book.</summary>
        public JsonObject SnapshotsJson() => new() { ["snapshots"] = _snapshots.DeepClone() };

        /// <summary>
        /// ⭐ The component names a recording carries — its OWN schema manifest (<c>&lt;file&gt;.meta.json</c>), as a snapshot names them (the
        /// short type name). One reader for R1's checkpoint (CE-3299 B5) and H1a's live recording (CE-4045): a checkpoint IS a one-frame
        /// recording. Null when the file has no manifest beside it.
        /// </summary>
        public static Func<string, bool>? CarriedBy(string recording)
        {
            var metaPath = recording + ".meta.json";
            if (!System.IO.File.Exists(metaPath)) return null;
            var meta = Fdp.Core.FlightRecorder.Metadata.MetadataSerializer.Deserialize(System.IO.File.ReadAllText(metaPath));
            var names = new HashSet<string>((meta.SchemaManifest ?? new()).Values.Select(v => v.Name.Replace('+', '.').Split('.')[^1]), StringComparer.Ordinal);
            return names.Contains;
        }

        public JsonObject ToJson(string scenario, long steps, ConditionBook book) => new()
        {
            ["$doc"] = "scenario golden — docs/DESIGN_Scenario_Regression.md §4; re-record: Hrot.ClusterRunner --mode editor --headless --verify "
                       + scenario + " --verify-capture (or POST /director/verify {scenario, capture: true})",
            ["scenario"] = scenario,
            ["meaning"] = MeaningVersion,
            ["steps"] = steps,
            ["times"] = new JsonObject(book.Times.OrderBy(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal)
                                           .Select(kv => KeyValuePair.Create(kv.Key, (JsonNode?)Math.Round(kv.Value, 4)))),
            ["shots"] = new JsonArray(book.ShotRows.Select(r => (JsonNode?)Pick(r, "seq", "firedAt", "shooter", "target", "hit", "outcome", "penetration", "weaponIndex")).ToArray()),
            ["blasts"] = new JsonArray(book.BlastRows.Select(r => (JsonNode?)Pick(r, "seq", "seenAt", "shooter", "warheadSource", "burst")).ToArray()),
            ["snapshots"] = _snapshots.DeepClone(),
        };

        private static JsonObject Pick(JsonObject row, params string[] keys)
        {
            var o = new JsonObject();
            foreach (var k in keys) o[k] = row[k] is JsonValue v && ConditionBook.Num(v) is { } d ? JsonValue.Create(Math.Round(d, 4)) : row[k]?.DeepClone();
            return o;
        }

        /// <summary>
        /// Every difference of <paramref name="run"/> from <paramref name="golden"/> (numbers within 0.001 — <see cref="ComponentDiffService"/>,
        /// the <c>/diff/compare</c> tolerance), ordered so the FIRST line answers "when did it start to differ, and in whom".
        /// </summary>
        public static IReadOnlyList<string> Compare(JsonObject golden, JsonObject run) => CompareCore(WithoutVisible(golden), WithoutVisible(run));

        /// <summary>⭐ RT-3 — the FULL comparison leaves the visible map out: it repeats what the components already hold, and the replay harness
        /// (H1–H5, R1) compares by component, with its own carried-by-the-recording filter.</summary>
        private static JsonObject WithoutVisible(JsonObject g)
        {
            if ((g["snapshots"] as JsonArray)?.OfType<JsonObject>().Any(s => (s["units"] as JsonObject)?.Any(u => (u.Value as JsonObject)?.ContainsKey("visible") == true) == true) != true) return g;
            var c = (JsonObject)g.DeepClone();
            foreach (var s in c["snapshots"]!.AsArray().OfType<JsonObject>())
                foreach (var (_, u) in (s["units"] as JsonObject ?? new JsonObject())) (u as JsonObject)?.Remove("visible");
            return c;
        }

        private static IReadOnlyList<string> CompareCore(JsonObject golden, JsonObject run)
        {
            var diff = new ComponentDiffService();
            var lines = new List<string>();
            foreach (var key in new[] { "steps", "times", "shots", "blasts" })
            {
                var paths = Modified(diff.ComputeDiff(key, golden[key], run[key], 0.001), key).ToList();
                if (paths.Count == 0) continue;
                lines.Add($"{key}: {paths.Count} difference(s), first {paths[0]}");
            }
            var gs = golden["snapshots"] as JsonArray ?? new JsonArray();
            var rs = run["snapshots"] as JsonArray ?? new JsonArray();
            if (gs.Count != rs.Count) lines.Add($"snapshots: golden {gs.Count}, run {rs.Count}");
            for (int i = 0; i < Math.Min(gs.Count, rs.Count); i++)
            {
                var paths = Modified(diff.ComputeDiff("t", gs[i], rs[i], 0.001), "").ToList();
                if (paths.Count == 0) continue;
                var t = gs[i]?["t"];
                var units = paths.Select(p => p.Split('.', 3) is { Length: >= 2 } s && s[0] == "units" ? s[1] : "?").Distinct().ToList();
                lines.Insert(0, $"FIRST differing snapshot at t={t} s — {paths.Count} value(s) in {string.Join(", ", units.Take(6))}{(units.Count > 6 ? " …" : "")}");
                lines.InsertRange(1, paths.Take(8).Select(p => "    " + p));
                break;
            }
            return lines;
        }

        /// <summary>
        /// ⭐ RT-3 (R-4279, docs/DESIGN_Scenario_Regression.md §11) — the golden as a scenario's WARNING: what a user could SEE differ — the
        /// times of its anchors and expectations, its rounds and bursts, and per snapshot each unit's position, health and VISIBLE state
        /// (<see cref="VisibleState.Paths"/> + the fields its checks read). ⛔ Not internal blackboards, brain diagnostics or a component added
        /// since the capture: 📐 measured `2026-11-16`, every golden red on <c>farm-under-fire</c> / <c>ua-drone-shelter</c> was one of those
        /// while all 19 expectations passed. (<see cref="Compare"/> stays the FULL comparison the replay harness needs.)
        /// </summary>
        public static IReadOnlyList<string> CompareVisible(JsonObject golden, JsonObject run)
        {
            var lines = new List<string>(CompareCore(Seen(golden), Seen(run)));
            if ((golden["snapshots"] as JsonArray)?.OfType<JsonObject>().Any(s => (s["units"] as JsonObject)?.Select(u => u.Value).OfType<JsonObject>().Any(u => u["visible"] is null) == true) == true)
                lines.Insert(0, "the golden predates the visible-state comparison (RT-3) — re-capture it once: --verify <scenario> --verify-capture");
            return lines;
        }

        /// <summary>A golden reduced to what <see cref="CompareVisible"/> compares.</summary>
        private static JsonObject Seen(JsonObject g)
        {
            var o = new JsonObject();
            foreach (var key in new[] { "times", "shots", "blasts" }) o[key] = g[key]?.DeepClone();
            var snaps = new JsonArray();
            foreach (var s in (g["snapshots"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
            {
                var units = new JsonObject();
                foreach (var (name, u) in (s["units"] as JsonObject ?? new JsonObject()))
                    if (u is JsonObject uo)
                        units[name] = new JsonObject { ["position"] = uo["position"]?.DeepClone(), ["health"] = uo["health"]?.DeepClone(), ["visible"] = uo["visible"]?.DeepClone() ?? new JsonObject() };
                snaps.Add(new JsonObject { ["t"] = s["t"]?.DeepClone(), ["units"] = units });
            }
            o["snapshots"] = snaps;
            return o;
        }

        /// <summary>
        /// ⭐ <c>CE-3299</c> B5 (R1, restore design §1k) — two runs' snapshots from <paramref name="t1"/> on, compared as
        /// <see cref="Compare"/> does: <paramref name="straight"/> ran from 0, <paramref name="restored"/> began from a checkpoint at
        /// <paramref name="t1"/>. ⛔ The rows before t1 (times, shots, blasts) are not the restored run's to have, so only state is compared.
        /// <para>⭐ <paramref name="carried"/> (a component's name ⇒ the checkpoint carries it; null = every one): with it, only the CARRIED
        /// components (and the position and health) are compared here — a component a checkpoint does not carry by design (<c>NoReplay</c>)
        /// is listed by <see cref="CompareNotCarried"/> instead, since what it changes shows up in the carried state.</para>
        /// </summary>
        public static IReadOnlyList<string> CompareFrom(JsonObject straight, JsonObject restored, double t1, Func<string, bool>? carried = null)
            => Compare(From(straight, t1, carried, true), From(restored, t1, carried, true));

        /// <summary>⭐ B5 — the differences from <paramref name="t1"/> on in the components the checkpoint does NOT carry (for information).</summary>
        public static IReadOnlyList<string> CompareNotCarried(JsonObject straight, JsonObject restored, double t1, Func<string, bool> carried)
            => Compare(From(straight, t1, carried, false), From(restored, t1, carried, false));

        private static JsonObject From(JsonObject run, double t1, Func<string, bool>? carried, bool keepCarried)
        {
            var snapshots = new JsonArray();
            foreach (var n in (run["snapshots"] as JsonArray) ?? new JsonArray())
            {
                if (ConditionBook.Num(n?["t"]) is not { } t || t < t1 - 1e-6) continue;
                var snap = n!.DeepClone().AsObject();
                if (carried != null && snap["units"] is JsonObject units)
                    foreach (var (_, unit) in units)
                    {
                        if (unit is not JsonObject u) continue;
                        u.Remove("visible");   // ⭐ RT-3 — the harness compares by component (the visible map repeats them)
                        if (!keepCarried) { u.Remove("position"); u.Remove("health"); }
                        if (u["components"] is JsonObject comps)
                            foreach (var name in comps.Select(kv => kv.Key).ToList())
                                if (carried(name) != keepCarried) comps.Remove(name);
                    }
                snapshots.Add(snap);
            }
            return new JsonObject { ["snapshots"] = snapshots };
        }

        private static IEnumerable<string> Modified(DiffNode? node, string path)
        {
            if (node is null || !node.IsModified) yield break;
            switch (node)
            {
                case DiffValue v:
                    yield return $"{path}: golden {Short(v.OldValue)} run {Short(v.NewValue)}";
                    break;
                case DiffObject o:
                    foreach (var c in o.Children)
                        foreach (var p in Modified(c, path.Length == 0 ? c.Name : c.Name.Length == 0 ? path : path + "." + c.Name))
                            yield return p;
                    break;
            }
        }

        private static string Short(string s) => s.Length > 60 ? s[..57] + "…" : s;
    }

    /// <summary>What one verification found.</summary>
    public sealed class VerifyResult : IRunResult
    {
        public List<Verdict> Verdicts { get; } = new();
        /// <summary>none (a demo) · same · different · missing · captured · not-captured</summary>
        public string Golden { get; set; } = "none";
        public List<string> GoldenDiff { get; } = new();
        public List<string> Problems { get; } = new();
        public List<string> Written { get; } = new();
        public JsonObject? GoldenJson { get; set; }

        /// <summary>⭐ CE-4746 B-4 (DESIGN_Training_Data_And_Rules.md §46, L-6) — <c>Hrot.Editor.DebugApi.WorldHashReport</c> of the run's world at <c>runFor</c>, taken BEFORE the live stop (a stopped live world is torn down): the very report <c>GET /world/hash?byType=1</c>
        /// answers — <c>{hash, simTime, tick, entities, types}</c>. What <c>stepped-hash.py --verify</c> compares across thread counts. Null on a host with no world of its own (a cluster node read over HTTP).</summary>
        public JsonObject? WorldHash { get; set; }

        /// <summary>The run was a RELOAD in a process that had loaded a scenario before (CE-3294: state that outlives a load).</summary>
        public bool Reload { get; private set; }

        /// <summary>⭐ <c>CE-4045</c> H1a — the live run against its own recording (Scenario Regression §10-1): null (not asked) · same ·
        /// different · failed (it could not be compared — <see cref="ReplayDiff"/> says why).</summary>
        public string? Replay { get; set; }
        /// <summary>The first difference in what the recording carries (as <see cref="GoldenDiff"/>), or why the comparison failed.</summary>
        public List<string> ReplayDiff { get; } = new();
        /// <summary>⭐ For information, never a failure (RH-4): differences in components the recording does NOT carry by its manifest.</summary>
        public List<string> ReplayNotCarried { get; } = new();
        /// <summary>The live snapshots matched to a recorded frame.</summary>
        public int ReplaySnapshots { get; set; }

        /// <summary>⭐ <c>CE-4045</c> H5 — the review of the live run against the live run: null (not asked) · same · different.</summary>
        public LookBackResult? Review { get; set; }
        /// <summary>⭐ The world after the return against the world the run left — EVERY component (the full checkpoint, R-3063).</summary>
        public List<string> ReturnDiff { get; } = new();

        /// <summary>⭐ <c>CE-4045</c> H1b — the product's cluster REPLAY of the finished run (entered, sought by recorded sim time) against the
        /// live run: null (not asked) · same · different.</summary>
        public LookBackResult? Playback { get; set; }

        /// <summary>⭐ CE-4045 H2 (docs/DESIGN_Scenario_Regression.md §10, RH-6) — the replay SOUGHT again in a shuffled, seeded order (backward seeks
        /// included), each moment compared with what the in-order playback (H1b) showed there; null when not asked.</summary>
        public LookBackResult? Seek { get; set; }

        /// <summary>⭐ CE-4045 H3 (docs/DESIGN_Scenario_Regression.md §10-7, RH-7) — a LIVE run BRANCHED from the replay at <see cref="BranchAt"/>
        /// and run on, against the straight live run from there (R1's comparison, on what the recording carries); null when not asked.</summary>
        public LookBackResult? Branch { get; set; }
        /// <summary>The run time H3 branched at (a live snapshot's).</summary>
        public double? BranchAt { get; set; }
        /// <summary>📐 The branch's own clock when it came live at <see cref="BranchAt"/> — CE-4065 while it is not the same sim time.</summary>
        public double? BranchClock { get; set; }

        /// <summary>⭐ CE-4061 — the key a director report writes this under.</summary>
        public string Kind => "verify";

        /// <summary>⭐ RT-3 (R-4279) — what the run reports but does NOT fail on: a golden that differs (in VISIBLE state) or is missing.</summary>
        public IReadOnlyList<string> Warnings => Golden is "different" or "missing"
            ? new[] { $"golden {Golden} — re-capture with --verify-capture if the change is intended" }.Concat(LoadWarnings).ToArray()
            : LoadWarnings;

        /// <summary>⭐ <c>CE-3887</c> (CE-15005) — what the scenario's load IGNORED under CE-168, one line per component type (<see cref="Fdp.Toolkit.Scenario.ScenarioSerializer.DropText"/>):
        /// a value authored there on purpose was lost. A WARNING, never a failure (an old save's leftover is common and harmless).</summary>
        public List<string> LoadWarnings { get; } = new();

        public bool Passed => Problems.Count == 0 && Verdicts.All(v => v.Ok) && Golden is not "not-captured" && Replay is (null or "same")
                              && Review is (null or { Verdict: "same" }) && ReturnDiff.Count == 0 && Playback is (null or { Verdict: "same" }) && Seek is (null or { Verdict: "same" })
                              && Branch is (null or { Verdict: "same" });

        /// <summary>
        /// ⭐ This run was a reload: a capture is REFUSED (a reload's golden bakes CE-3294 in — measured: <c>SopState</c> and the animation
        /// definition handle differ from a first load), and a difference is labelled as possibly the reload's, not a regression.
        /// </summary>
        public void MarkReload()
        {
            Reload = true;
            const string Fresh = "verify in a FRESH process: --verify <s> [--verify-capture], or POST /director/verify {scenario, fresh: true}";
            if (Golden == "captured") { Golden = "not-captured"; GoldenDiff.Insert(0, "this run was a RELOAD (CE-3294) — a golden is recorded only from a first load: " + Fresh); }
            else if (Golden == "different") GoldenDiff.Insert(0, "⚠ this run was a RELOAD (CE-3294): a difference may be the reload's, not a regression — " + Fresh);
        }

        public JsonObject ToJson() => new()
        {
            ["passed"] = Passed,
            ["reload"] = Reload,
            ["verdicts"] = new JsonArray(Verdicts.Select(v => (JsonNode?)v.ToJson()).ToArray()),
            ["golden"] = Golden,
            ["warnings"] = new JsonArray(Warnings.Select(x => (JsonNode?)x).ToArray()),
            ["goldenDiff"] = new JsonArray(GoldenDiff.Select(x => (JsonNode?)x).ToArray()),
            ["written"] = new JsonArray(Written.Select(x => (JsonNode?)x).ToArray()),
            ["problems"] = new JsonArray(Problems.Select(x => (JsonNode?)x).ToArray()),
            ["replay"] = Replay,
            ["replaySnapshots"] = Replay is null ? null : ReplaySnapshots,
            ["replayDiff"] = Replay is null ? null : new JsonArray(ReplayDiff.Select(x => (JsonNode?)x).ToArray()),
            ["replayNotCarried"] = Replay is null ? null : new JsonArray(ReplayNotCarried.Select(x => (JsonNode?)x).ToArray()),
            ["review"] = Review?.ToJson(),
            ["returnDiff"] = Review is null ? null : new JsonArray(ReturnDiff.Select(x => (JsonNode?)x).ToArray()),
            ["playback"] = Playback?.ToJson(),
            ["seek"] = Seek?.ToJson(),
            ["branch"] = Branch?.ToJson(),
            ["branchAt"] = BranchAt,
            ["branchClock"] = BranchClock is { } c ? Math.Round(c, 4) : null,
            ["worldHash"] = WorldHash?.DeepClone(),
        };
    }

    /// <summary>
    /// ⭐ <c>CE-4045</c> — what ONE look-back found: the run's live snapshots against the world the product shows when it looks back at
    /// the same moments — a review of the live run (H5) or a replay of the finished one (H1b). One shape, one loop
    /// (<c>DirectorRunner</c>'s look-back), one comparator (<see cref="ScenarioGolden.CompareFrom"/>).
    /// </summary>
    public sealed class LookBackResult
    {
        /// <summary>same · different (also when a seek never landed, or the way back never came — <see cref="Problems"/> says which).</summary>
        public string Verdict { get; set; } = "different";
        /// <summary>The live snapshots looked back at (the times the product actually STOOD at).</summary>
        public int Snapshots { get; set; }
        /// <summary>The first difference from the live run, on what the recording carries.</summary>
        public List<string> Diff { get; } = new();
        /// <summary>For information (RH-4): what differs in components the recording does NOT carry by its manifest.</summary>
        public List<string> NotCarried { get; } = new();
        /// <summary>Seeks that did not land, a way back that did not come.</summary>
        public List<string> Problems { get; } = new();

        public JsonObject ToJson() => new()
        {
            ["verdict"] = Verdict,
            ["snapshots"] = Snapshots,
            ["diff"] = new JsonArray(Diff.Select(x => (JsonNode?)x).ToArray()),
            ["notCarried"] = new JsonArray(NotCarried.Select(x => (JsonNode?)x).ToArray()),
            ["problems"] = new JsonArray(Problems.Select(x => (JsonNode?)x).ToArray()),
        };
    }

    /// <summary>
    /// ⭐ <c>CE-4042</c> (§2a) — one scenario verified: the runner calls <see cref="Observe"/> and <see cref="ApplyDue"/> on EVERY frame (one
    /// step each — so an action lands on its exact step), and <see cref="Finish"/> when <c>runFor</c> is reached.
    /// </summary>
    public sealed class ScenarioVerification
    {
        private readonly ScenarioChecks _checks;
        private readonly JsonObject? _golden;
        private readonly bool _capture;
        private readonly IVerifyWorld _w;
        private readonly ConditionBook _book;
        private readonly ScenarioGolden? _run;
        private readonly HashSet<CheckAction> _done = new();
        private readonly double? _every;
        private double _nextSample, _nextSnapshot;
        public List<string> ActionProblems { get; } = new();

        /// <param name="startAt">⭐ <c>CE-3299</c> B5 (R1) — the run begins at this relative time (a checkpoint restored at T1): samples and
        /// snapshots fall on the same grid as a run from 0, so the two can be compared snapshot for snapshot.</param>
        /// <param name="snapshotEvery">⭐ B5 — snapshot every this many seconds, every component in full, whatever the checks say (R1
        /// compares full component state, and a red must name the component).</param>
        public ScenarioVerification(ScenarioChecks checks, JsonObject? golden, bool capture, IVerifyWorld world, double t0,
                                    double startAt = 0, double? snapshotEvery = null)
        {
            _checks = checks ?? throw new ArgumentNullException(nameof(checks));
            _golden = golden;
            _capture = capture;
            _w = world ?? throw new ArgumentNullException(nameof(world));
            _book = new ConditionBook(checks, world, t0);
            if (checks.Listener is { } listener && checks.Expect.Any(e => e.Cue.On == "audio")) Hrot.UI.Common.Audio.SoundVerifyLog.Begin(listener);   // ⭐ R-4277 — the map's sound listens (into a recording output) for the run
            _every = snapshotEvery ?? checks.GoldenEvery;
            _run = _every is null ? null : new ScenarioGolden(world, checks.GoldenFull || snapshotEvery != null, checks.Paths());
            _nextSample = FirstAtOrAfter(startAt, checks.SampleEvery);
            _nextSnapshot = _every is { } e ? FirstAtOrAfter(startAt, e) : 0;
        }

        private static double FirstAtOrAfter(double t, double step) => t <= 0 || !(step > 0) ? 0 : Math.Ceiling(t / step - 1e-4) * step;   // a run's time carries float dust

        /// <summary>⭐ B5 — the indexes (in <see cref="ScenarioChecks.Do"/>) of the actions applied so far: a checkpoint carries them to the
        /// process that restores it, which must not apply them again.</summary>
        public IReadOnlyList<int> DoneActions => _checks.Do.Select((a, i) => (a, i)).Where(x => _done.Contains(x.a)).Select(x => x.i).ToList();

        /// <summary>⭐ B5 — the actions the checkpoint's own run had already applied count as done here.</summary>
        public void MarkDone(IEnumerable<int> indexes)
        {
            foreach (var i in indexes) if (i >= 0 && i < _checks.Do.Count) _done.Add(_checks.Do[i]);
        }

        public ScenarioChecks Checks => _checks;
        public ConditionBook Book => _book;

        /// <summary>⭐ CE-6655 (DESIGN_Scenario_Regression §3) — a mid-run world load reset the sim clock and the host moved the run's zero back by
        /// <paramref name="shift"/>: rows stamped by the new world (<c>firedAt</c>, <c>$now</c>) map onto the same run-time line.</summary>
        public void ClockRebased(double shift) => _book.ClockRebased(shift);

        /// <summary>⭐ <c>CE-3880</c> — what the load cost, set by the host when the scenario starts running (<see cref="RunLoad"/>); judged at <see cref="Finish"/> against
        /// the checks' <c>load</c>. Null with a <c>load</c> entry ⇒ its rows are red ("not measured").</summary>
        public LoadMeasure? Load { get; set; }

        /// <summary>⭐ <c>CE-5136</c> — the measured process holds every node of the cluster (--mode all): the per-node memory bound is not judged.</summary>
        public bool OneProcessHoldsEveryNode { get; set; }

        /// <summary>⭐ CE-4045 H5 — the run's own snapshots so far (null when the checks snapshot nothing).</summary>
        public ScenarioGolden? Run => _run;

        /// <summary>The names the checks use that this scenario's cast does not carry (a <c>*part</c> needs one).</summary>
        /// <para>⭐ A name the checks declare <see cref="ScenarioChecks.Later"/> (inserted during the run) — or a <c>*part</c> one of them contains — is not
        /// asked of the start's cast.</para>
        /// <para>⭐ <c>CE-13290</c> — and the <c>@Key</c>s no entity carries (<paramref name="keys"/>; null = this host knows none): a load problem, never a row that silently holds nothing.</para>
        public static IReadOnlyList<string> MissingNames(ScenarioChecks checks, IShotWorld units, IVerifyWorld? keys) =>
            checks.Names().Where(n => !checks.Later.Any(l => n.StartsWith('*') ? l.Contains(n[1..], StringComparison.Ordinal) : string.Equals(l, n, StringComparison.Ordinal)))
                  .Where(n => n.StartsWith('*') ? !units.Names.Any(x => x.Contains(n[1..], StringComparison.Ordinal)) : units.Resolve(n) is null)
                  .Select(n => $"no unit named '{n}' in {checks.Scenario}")
                  .Concat(checks.Keys().Where(k => !checks.Later.Contains("@" + k) && keys?.KeyedUnit(k) is null).Select(k => $"no entity with RefKey '@{k}' in {checks.Scenario}"))
                  .ToList();

        /// <summary>
        /// Called on EVERY frame of the run. ⭐ S1e-2 (DESIGN_Simulated_Devices §5a) — inside a <c>do: pause</c> each frame is a PAUSED FRAME: its
        /// <c>atPausedFrame</c> actions land, the book samples it (so a <c>never</c> row is judged on every paused frame, and an <c>atPausedFrame</c> row on its
        /// own), and the scripted station sends its frames — every frame, paused or not, as a real station does.
        /// </summary>
        public void Observe(double rel)
        {
            // ⭐ CE-6513 (docs/DESIGN_Scenario_Regression.md §22 RV-1) — the run's axis NEVER goes back: a review shows the recording in world A, so its clock jumps back to the reviewed moment — and (measured, task 36) ~1 s BEFORE the review
            // flag flips, so the rule keys on the CLOCK, not the flag. A row windowed `after` the click is then sampled inside the review, and a frame-counted action still lands
            if (rel < _liveRel) rel = _liveRel; else _liveRel = rel;
            // ⭐ R-3120 DCP-5 — a verify run's paused frames move EVERY device clock of the process (the input world A's and the node's S) a FIXED step (1/60 s), cleared at Finish — so `atPausedFrame: N` is a reproducible input time
            // (CE-4778's per-world setter folded into this one value)
            if (!_clockFixed) { Fdp.Toolkit.Behavior.Devices.DeviceClock.RunPausedStep = VerifyPausedStep; _clockFixed = true; }
            if (_w.InputWorld is { } iw)
            {
                var clock = Fdp.Toolkit.Behavior.Devices.DeviceClock.Of(iw);
                clock.Advance(iw, this);   // ⭐ a no-op where the world's device tick advances it; the advancer where the devices tick on another node (a cluster run)
            }
            if ((_w.SimWorld ?? _w.World) is { } faultWorld) _book.Faults.Observe(faultWorld);   // ⭐ CE-2515 B — every frame (the cue reads what the run saw of each episode's malfunctions)
            _frame++;
            _book.TrackFrame();   // ⭐ CE-13146 — throughwall is tracked every frame, not only at the samples
            LandFrameRelativeActions(rel);
            if (_asks.Count > 0) AnswerAsks(rel);   // ⭐ CE-13322 — an answered probe moves its markers before this frame is sampled
            bool paused = _pauseLeft > 0 && PauseHeld;   // ⭐ CE-3536 — a live host counts paused frames only once its clock really stands
            if (paused)
            {
                _pausedFrame++;
                if (_pausedFrame == 1 && _pauseName != null) _book.Record(_pauseName, rel);
                foreach (var a in _checks.Do)
                    if (a.AtPausedFrame == _pausedFrame && !_done.Contains(a)) { _done.Add(a); Apply(a, rel); }
            }
            foreach (var station in _w.Stations) station.Frame(rel);   // ⭐ CE-4724 — every CREATED station each frame
            _replicas?.Frame(rel);   // ⭐ FS-G6 — every fake replica's input frame
            if (_readsHud || _readsGizmo) _w.KeepHudFeed();   // ⭐ S1e-2 — every frame: the HUD must be drawing when a hud row is judged
            if (paused) _book.Observe(rel, _pausedFrame);
            else if (rel + 1e-9 >= _nextSample) { _book.Observe(rel); _nextSample += _checks.SampleEvery; }
            else if (rel > 0d && rel <= _lastRel + 1e-9) _book.Observe(rel);   // ⭐ one rule: a frame whose sim time STANDS is sampled (a product review freezes the sim time; a do: pause already samples every frame)
            _lastRel = rel;
            if (_run != null && rel + 1e-9 >= _nextSnapshot) { _run.Snapshot(rel); _nextSnapshot += _every!.Value; }
        }

        // ⭐ S1e-2 — the pause in progress: frames still to hold, the paused frame we are on, the pause's name (recorded on its first paused frame)
        private int _pauseLeft, _pausedFrame;
        // ⭐ `after` + `frames` — the run's frame counter, the frame each NAMED action landed on, and the last sampled sim time (a standing frame)
        private long _frame; private double _lastRel = double.NegativeInfinity;
        private double _liveRel = double.NegativeInfinity;   // ⭐ CE-6513 — the last rel seen while NOT in a review
        private readonly Dictionary<string, long> _landedFrame = new(StringComparer.Ordinal);

        /// <summary>⭐ <c>{"after": "<row>", "frames": N}</c> — an action lands on the N-th rendered frame after the named action landed, whatever the sim time does.</summary>
        private void LandFrameRelativeActions(double rel)
        {
            foreach (var a in _checks.Do)
            {
                if (a.AfterAction is not { } after || _done.Contains(a) || !_landedFrame.TryGetValue(after, out long landed) || _frame - landed < a.AfterFrames) continue;
                _done.Add(a);
                Apply(a, rel);
                if (a.Name != null) _landedFrame[a.Name] = _frame;
            }
        }
        /// <summary>⭐ R-3120 DCP-5 — the device clock's step per paused frame in a verify run (s).</summary>
        public const double VerifyPausedStep = 1.0 / 60.0;
        private bool _clockFixed;
        // ⭐ SD-S5v — a do: click reads the HUD too (its PanelButtons): the gizmo feed must be drawing when the click lands
        private bool _readsHud => _hudChecks ??= _checks.Expect.Select(e => e.Cue).Concat(_checks.Anchors.Values).SelectMany(c => c.Tree()).Any(c => c.On == "hud")
                                              || _checks.Do.Any(a => a.Station?.Kind == "click");
        private bool? _hudChecks;
        private bool _readsGizmo => _gizmoChecks ??= _checks.Expect.Select(e => e.Cue).Concat(_checks.Anchors.Values).SelectMany(c => c.Tree()).Any(c => c.On == "gizmo");
        private bool? _gizmoChecks;
        private string? _pauseName;

        /// <summary>⭐ S1e-2 — the run's step is HELD this frame (a <c>do: pause</c> holds the sim time for its frames; the frames go on). Called once a frame.</summary>
        public bool HoldStep()
        {
            if (_pauseLeft <= 0) return false;
            _pauseLeft--;
            return true;
        }

        /// <summary>⭐ S1e-2 — a pause is in progress (rails).</summary>
        public bool Paused => _pauseLeft > 0;

        /// <summary>⭐ CE-3546 (docs/DESIGN_Scenario_Regression.md §11.6) — a CLUSTER pause the live driver asked for landed at an EARLIER sim time than the node had run to:
        /// the master freezes its clock when it handles the pause and every slave snaps back to that instant when the event reaches it (measured on the split: 96.547 → 96.373 s,
        /// the event's ~4-frame trip). The run's axis follows the cluster there — the paused instant is the one the cluster holds, as the editor tier's held step is — instead of
        /// the CE-6513 clamp holding it at the overrun, which made the re-lived LIVE frames after the resume look like frames standing at the paused instant.
        /// ⛔ Only for this: a review's jump back is still clamped.</summary>
        public void ClusterPauseSnappedBack() => _liveRel = double.NegativeInfinity;

        /// <summary>⭐ CE-3536 (DESIGN_Scenario_Regression §11.6) — whether the host's clock is HELD this frame while a pause is in progress. The editor tier holds its own
        /// step at once (<c>HoldsStep</c>), so it is always true there; the live driver asks the CLUSTER to pause, which lands on the barrier a few frames later — until
        /// the brain's sim time stands, the frames are not paused frames (an <c>atPausedFrame</c> action must not land while the world still runs).</summary>
        public bool PauseHeld { get; set; } = true;

        /// <summary>Each action due by <paramref name="rel"/> is applied now (before this frame's step).</summary>
        public void ApplyDue(double rel)
        {
            foreach (var a in _checks.Do)
            {
                if (a.AtPausedFrame != null || a.AfterAction != null) continue;   // ⭐ S1e-2 — lands on its paused frame (Observe); ⭐ after + frames — on its frame (Observe)
                if (_done.Contains(a) || _book.TimeOf(a.At) is not { } at || rel + 1e-9 < at) continue;
                _done.Add(a);
                Apply(a, rel);
                if (a.Name != null) _landedFrame[a.Name] = _frame;
            }
        }

        /// <summary>⭐ <c>CE-13146</c> (ship) — an order given during the run names other units as <c>"unit:&lt;name&gt;"</c> anywhere in its params (a vehicle to board, an enemy to fight): each becomes that
        /// unit's network id here. ⛔ A scenario GUID is resolved only when a scenario loads — in an order it named nobody, silently.</summary>
        private JsonObject WithUnits(JsonObject order, double rel)
        {
            if (order["params"] is not JsonObject ps || !ps.Any(p => p.Value is JsonValue v && v.TryGetValue<string>(out var s) && s.StartsWith("unit:", StringComparison.Ordinal))) return order;
            var o = (JsonObject)order.DeepClone();
            var into = (JsonObject)o["params"]!;
            foreach (var (key, value) in ps)
            {
                if (value is not JsonValue v || !v.TryGetValue<string>(out var s) || !s.StartsWith("unit:", StringComparison.Ordinal)) continue;
                var name = s["unit:".Length..];
                int id = _w.Named().Where(x => string.Equals(x.Name, name, StringComparison.Ordinal)).Select(x => x.Id).FirstOrDefault();
                if (id == 0) ActionProblems.Add($"do at {rel:0.###} s: {NoMan(name, "unit")}");
                into[key] = id;
            }
            return o;
        }

        // ⭐ CE-13322 — the EQS probes waiting for their answer: the sensor entity, the do-row that asked
        private readonly List<(Entity Sensor, CheckAction Row)> _asks = new();

        /// <summary>⭐ CE-13322 — the unit of this name in the simulation world (the first), or <see cref="Entity.Null"/>.</summary>
        private static Entity ByName(EntityRepository world, string name)
        {
            foreach (var e in world.Query().With<EntityInfo>().With<SimTransform>().Build())
                if (world.GetComponentRO<EntityInfo>(e).Name.ToString() == name) return e;
            return Entity.Null;
        }

        /// <summary>⭐ CE-13322 — asks the production EQS solver: a sensor entity in the simulation world, answered by the host's own solve and result systems.</summary>
        private void ApplyAsk(CheckAction a, AskAction q, double rel)
        {
            string row = $"do at {rel:0.###} s: ask {q.Template}";
            var world = _w.SimWorld ?? _w.World;
            var registry = world is { } r && r.HasSingletonManaged<Fdp.Toolkit.Spatial.Eqs.IEqsTemplateRegistry>()
                ? r.GetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.IEqsTemplateRegistry>() as Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry : null;
            if (world is null || registry is null) { ActionProblems.Add($"{row}: this host solves no EQS"); return; }
            var entry = registry.Entries.FirstOrDefault(e => e.Name.EndsWith("." + q.Template, StringComparison.Ordinal));
            if (entry.BlueprintId == 0) { ActionProblems.Add($"{row}: no EQS template of that name"); return; }
            Entity Need(string? name, ref bool ok)
            {
                if (name is null) return Entity.Null;
                var e = ByName(world, name);
                if (e.IsNull) { ActionProblems.Add($"{row}: {NoMan(name, "unit")}"); ok = false; }
                return e;
            }
            bool ok = true;
            var asker = Need(q.Asker, ref ok);
            var toward = Need(q.Toward, ref ok);
            var lane = new Fdp.Toolkit.Spatial.Eqs.EqsContextPoints();
            foreach (var name in q.Lane)
            {
                var at = Need(name, ref ok);
                if (!at.IsNull && lane.Count < Fdp.Toolkit.Spatial.Eqs.EqsContextPoints.Capacity) { lane.Set(lane.Count, world.GetComponentRO<SimTransform>(at).Position); lane.Count++; }
            }
            foreach (var name in q.Mark) Need(name, ref ok);
            if (!ok) return;
            var sensor = world.CreateEntity();
            world.AddComponent(sensor, new Fdp.Toolkit.Spatial.Eqs.EqsSensor
            {
                BlueprintId = entry.BlueprintId, Epoch = 1, SearchRadius = q.Radius, KeepOutRadius = q.KeepOut,
                ContextSlot0 = asker, ContextSlot2 = toward, ContextPoint1 = q.Scene, ContextPointMask = Fdp.Toolkit.Spatial.Eqs.EqsSensor.Point1Bit,
            });
            if (lane.Count > 0) world.AddComponent(sensor, lane);
            world.AddComponent(sensor, new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer());
            _asks.Add((sensor, a));
        }

        /// <summary>⭐ CE-13322 — every answered probe: the i-th answer moves the i-th marker; the row is recorded then, and the sensor destroyed.</summary>
        private void AnswerAsks(double rel)
        {
            var world = _w.SimWorld ?? _w.World;
            if (world is null) return;
            for (int k = _asks.Count - 1; k >= 0; k--)
            {
                var (sensor, a) = _asks[k];
                if (!world.IsAlive(sensor)) { _asks.RemoveAt(k); continue; }
                if (!world.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(sensor).IsReady) continue;
                var buffer = world.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(sensor);
                var found = buffer.GetSpanRO();
                var q = a.Ask!;
                if (buffer.Count == 0) ActionProblems.Add($"do at {rel:0.###} s: ask {q.Template}: no answer");
                for (int i = 0; i < q.Mark.Count && i < buffer.Count; i++)
                {
                    var marker = ByName(world, q.Mark[i]);
                    if (marker.IsNull) continue;
                    ref var tf = ref world.GetComponentRW<SimTransform>(marker);
                    tf.Position = new System.Numerics.Vector3(found[i].PositionX, found[i].PositionY, found[i].PositionZ);
                }
                world.DestroyEntity(sensor);
                _asks.RemoveAt(k);
                if (a.Name != null) _book.Record(a.Name, rel);
            }
        }

        private void Apply(CheckAction a, double rel)
        {
            {
                if (a.Ask is { } ask) { ApplyAsk(a, ask, rel); return; }
                if (a.Ui is { } ui) { ApplyUi(a, ui, rel); return; }   // ⭐ CE-1996 / TI-4
                if (a.Station is { } st) { ApplyStation(a, st, rel); return; }
                if (a.Training is { } tr) { ApplyTraining(a, tr, rel); return; }
                if (a.Clock is { } ck) { ApplyClock(a, ck, rel); return; }
                if (a.Episode is { } ep) { ApplyEpisode(a, ep, rel); return; }
                if (a.Incident is { } inc)   // ⭐ CE-13428 — the instructor inserts an incident (no unit named)
                {
                    if (_w.InsertIncident(inc) is { } refused) ActionProblems.Add($"do at {rel:0.###} s: incident {(string?)inc["macro"]}: {refused}");
                    if (a.Name != null) _book.Record(a.Name, rel);
                    return;
                }
                if (a.Replica is { } rp)   // ⭐ FS-G6 — a fake replica's input, through a Replica-source encoder
                {
                    _replicas ??= new ReplicaFeeds(() => _w.InputWorld, sightings: () => _w.Training?.Sightings);   // ⭐ CE-4730 RS-2 — and the run's training host hears what it feeds   // ⭐ backend — the node's world, as the scripted stations' (⛔ the mirror: its bus has no device tick ⇒ never heard)
                    if (_replicas.Apply(rp, rel) is { } why) ActionProblems.Add($"do at {rel:0.###} s: replica {rp.Id}: {why}");
                    if (a.Name != null) _book.Record(a.Name, rel);
                    return;
                }
                if (a.DoorCommand is { } door)   // ⭐ Living City S1 — it names a door, not a unit
                {
                    if (_w.Door(door.Building, door.Door, door.Verb) is { } refused) ActionProblems.Add($"do at {rel:0.###} s: door {door.Building}/{door.Door}: {refused}");
                    if (a.Name != null) _book.Record(a.Name, rel);
                    return;
                }
                var ids = TraineeRef.Is(a.Who) ? _book.UnitsNamed(a.Who).ToList()   // ⭐ CE-4723 (TG-4) — the man a check-in brought; ⭐ CE-4644: and his device / seat / weapon (trainee:<row>/device:<n> …) as the cues resolve them — a malfunction row reaches a trainee's DEVICE
                    : _w.Named().Where(x => a.Who.StartsWith('*') ? x.Name.Contains(a.Who[1..], StringComparison.Ordinal)
                                                                       : string.Equals(x.Name, a.Who, StringComparison.Ordinal))
                                    .Select(x => x.Id).Distinct().ToList();
                if (ids.Count == 0) ActionProblems.Add($"do at {rel:0.###} s: {NoMan(a.Who, "unit")}");
                foreach (var id in ids)
                {
                    if (a.Malfunction is { } mal)   // ⭐ CE-2504 — the request id is kept for the request cue
                    {
                        var (rid, merr) = _w.Malfunction(id, mal);
                        if (rid is { } g) _book.Requested(id, g);
                        if (merr != null) ActionProblems.Add($"do at {rel:0.###} s: {a.Who}.malfunction: {merr}");
                        continue;
                    }
                    if (a.Beacon is { } beaconOn)
                    {
                        if (_w.Beacon(id, beaconOn) is { } noBeacon) ActionProblems.Add($"do at {rel:0.###} s: {a.Who}.lights: {noBeacon}");
                        continue;
                    }
                    string? why = a.Order is { } order ? _w.Order(id, WithUnits(order, rel))
                                : a.Resume ? _w.ResumePlan(id)
                                : a.Revive ? _w.Revive(id)
                                : a.Report is { } said ? _w.Report(id, said)
                                : _w.SetComponent(id, a.Component, a.Patch);
                    string what = a.Order != null ? "order" : a.Resume ? "resume" : a.Revive ? "revive" : a.Report != null ? "report" : a.Component;
                    if (why != null) ActionProblems.Add($"do at {rel:0.###} s: {a.Who}.{what}: {why}");
                }
                if (a.Name != null) _book.Record(a.Name, rel);
            }
        }

        // ⭐ CE-4767 (§18 ED-4) — the episodes this run started and has not stopped (by name)
        private readonly HashSet<string> _runningEpisodes = new(StringComparer.Ordinal);

        /// <summary>⭐ CE-4767 (§18 ED-2 / ED-4) — an <c>episode</c> row: an <c>EpisodeSpec</c> (the id derived from the scenario and the name) handed to the cluster master through <see cref="IVerifyWorld.Master"/>.
        /// A stop of an unknown name and a second start of a running name are named problems.</summary>
        private void ApplyEpisode(CheckAction a, EpisodeAction ep, double rel)
        {
            string row = $"do at {rel:0.###} s: episode {ep.Kind} '{ep.EpisodeName}'";
            if (_w.Master is not { } master) { ActionProblems.Add($"{row}: this host has no cluster master"); return; }
            bool start = ep.Kind == "start";
            if (start && _runningEpisodes.Contains(ep.EpisodeName)) { ActionProblems.Add($"{row}: an episode of that name is already running"); return; }
            if (!start && !_runningEpisodes.Contains(ep.EpisodeName)) { ActionProblems.Add($"{row}: no running episode of that name"); return; }
            var id = new Fdp.Core.EpisodeId(EpisodeAction.EpisodeIdOf(_checks.Scenario, ep.EpisodeName));
            var spec = start ? new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, ep.ScenarioId, ep.Course, ep.At, ep.ArgsJson, true)
                             : new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, null, null, null, false, ep.Keep);
            if (spec.Validate() is { } bad) { ActionProblems.Add($"{row}: {bad}"); return; }
            try { master.ManageEpisode(new Fdp.Toolkit.Orchestration.ManageEpisodeIntent { TransactionId = Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive((Guid)id, "txn:" + ep.Kind), Spec = spec }); }
            catch (Exception e) { ActionProblems.Add($"{row}: {e.Message}"); return; }
            if (start) _runningEpisodes.Add(ep.EpisodeName); else _runningEpisodes.Remove(ep.EpisodeName);
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>
        /// ⭐ CE-4723 part 1 (TG-1) — a <c>training</c> row: the scripted check-in source, through the run's <see cref="Hrot.Training.Contracts.ITrainingService"/>. The embedded
        /// service completes each call on the thread pool (never on this thread), so the task is awaited SYNCHRONOUSLY here — the verifier applies a row between two
        /// steps, and an expected refusal is a VALUE kept under the row's name (the cue and a later check-out read it), never a problem of the row.
        /// </summary>
        private void ApplyTraining(CheckAction a, TrainingAction tr, double rel)
        {
            if (_w.Training is not { } host) { ActionProblems.Add($"do at {rel:0.###} s: training: this host has no training service"); return; }
            var answers = _book.TrainingAnswers;
            if (tr.Kind == "reportReplica")
            {
                if (!answers.CheckIns.TryGetValue(tr.ReportOf!, out var rci) || !rci.Ok)
                { ActionProblems.Add($"do at {rel:0.###} s: training.reportReplica: no accepted check-in named '{tr.ReportOf}'"); return; }
                var rres = host.Service.ReportReplicaAsync(rci.Value!.CheckIn, tr.ReplicaId!, tr.Lost).GetAwaiter().GetResult();
                if (!rres.Ok) ActionProblems.Add($"do at {rel:0.###} s: training.reportReplica: {rres.Refusal!.Message}");
                if (a.Name != null) _book.Record(a.Name, rel);
                return;
            }
            if (tr.Kind == "offline")
            {
                host.Link.Offline = tr.Offline;   // ⭐ CE-4727 MR-2 — the run's service link (beneath the spool)
                if (a.Name != null) _book.Record(a.Name, rel);
                return;
            }
            if (tr.Kind == "deploy") { ApplyDeploy(a, tr.Deploy!, rel); return; }
            if (tr.Kind == "instructor") { ApplyInstructor(a, tr.Instructor!, host, answers, rel); return; }
            if (tr.Kind == "stationLost")
            {
                // ⭐ backend (CE-4733 TST-15) — the station's NODE departs, as ClusterCapabilityIngestSystem raises it when a node's heartbeat goes not-alive: the SAME event the deploy server reads
                if (_w.TrainingSeats is not { } lostSeats || _w.SimWorld is not { } lostWorld) { ActionProblems.Add($"do at {rel:0.###} s: training.stationLost: this host has no training seats / world"); return; }
                if (!lostWorld.Bus.IsRegistered<Fdp.Toolkit.Replication.Messages.NodeDeparted>()) lostWorld.Bus.Register<Fdp.Toolkit.Replication.Messages.NodeDeparted>();
                lostWorld.Bus.Publish(new Fdp.Toolkit.Replication.Messages.NodeDeparted { NodeId = lostSeats.StationOf(tr.FlowStation).Node });
                if (a.Name != null) _book.Record(a.Name, rel);
                return;
            }
            if (tr.Kind == "history")
            {
                foreach (var why in TrainingHistory.Apply(host, tr.History!)) ActionProblems.Add($"do at {rel:0.###} s: training.history: {why}");
                if (a.Name != null) _book.Record(a.Name, rel);
                return;
            }
            if (tr.Kind is "login" or "logOut" or "choose" or "start" or "back" or "giveUp" or "closeDebrief" or "repeatSame" or "bind")
            {
                // ⭐ CE-4726c (§34 FC-2) — a station-flow row: the SAME call a screen button makes (D-1), never the service
                if (_w.TrainingSeats is not { } seats) { ActionProblems.Add($"do at {rel:0.###} s: training.{tr.Kind}: this host has no training seats"); return; }
                string? why; bool refusal = false;
                try
                {
                    if (tr.Kind == "bind")
                    {
                        seats.Bind(tr.FlowStation, tr.BindId!);
                        seats.FlowOf(tr.FlowStation);   // ⭐ backend (CE-4732 scenarios) — the bound station's flow exists from the bind, so it WAITS for a check-in (instructor-led); before, only a later flow row made it and a scripted check-in spawned nobody
                        why = null;
                    }
                    else
                    {
                        var flow = seats.FlowOf(tr.FlowStation);
                        why = tr.Kind switch
                        {
                            "login" => flow.LogIn(tr.MilitaryId, tr.Pin ?? ""),
                            "logOut" => flow.LogOut(),
                            "choose" => flow.Choose(tr.StepId!),
                            "start" => flow.Start(),
                            "back" => flow.Back(),
                            "giveUp" => flow.GiveUp(),
                            "repeatSame" => flow.RepeatSame(),   // ⭐ CE-2515 B (drone §9.9 DB-5) — the debrief's "Repeat — same": the same call its button makes
                            _ => flow.CloseDebrief(),
                        };
                    }
                }
                catch (InvalidOperationException e) { why = e.Message; }
                // ⭐ CE-4727 — a refusal the flow RECORDED (its code is on flow(n).refusal.*) is a value the expect rows read, like a refused check-in: never a problem of the row
                if (why != null && tr.Kind != "bind" && _w.TrainingSeats?.ExistingFlow(tr.FlowStation) is { LastRefusalCode.Length: > 0 } rf && rf.LastRefusal == why) refusal = true;
                if (why != null && !refusal) ActionProblems.Add($"do at {rel:0.###} s: training.{tr.Kind} (station {tr.FlowStation}): {why}");
                if (a.Name != null) _book.Record(a.Name, rel);
                return;
            }
            if (tr.Kind == "checkIn")
            {
                // ⭐ CE-2522 (stations §24 PK-1a) — a drone named in the row is resolved to its LIVE network id now (the station UI / instructor pick from the live list)
                var picks = new List<Hrot.Training.Contracts.ControlPick>();
                foreach (var (replica, droneName) in tr.Controls)
                {
                    int droneId = _w.Named().Where(x => string.Equals(x.Name, droneName, StringComparison.Ordinal)).Select(x => x.Id).FirstOrDefault();
                    if (droneId <= 0) ActionProblems.Add($"do at {rel:0.###} s: training.checkIn: controls: no unit named '{droneName}' for {replica}");
                    else picks.Add(new Hrot.Training.Contracts.ControlPick(replica, droneId));
                }
                var request = new Hrot.Training.Contracts.CheckInRequest(a.Name ?? Guid.NewGuid().ToString("N"), tr.Station, tr.MilitaryId, tr.Position, tr.Replicas.ToArray(),
                    tr.Params is null ? null : System.Text.Json.JsonDocument.Parse(tr.Params.ToJsonString()).RootElement.Clone(), tr.Mode,
                    Links: tr.Links.Count > 0 ? tr.Links.ToArray() : null,   // ⭐ CE-4737 LK-1
                    Controls: picks.Count > 0 ? picks.ToArray() : null);   // ⭐ CE-2522 PK-1a
                var result = host.Service.CheckInAsync(request).GetAwaiter().GetResult();
                // ⭐ CE-4794 (Time Architecture §17.y.1) — the station's long poll learns of it through one pool hop; settle it here so the flow lands it on its next tick (a fixed frame)
                if (result.Ok) _w.TrainingSeats?.SettleCheckInWaits(tr.Station);
                if (a.Name != null) answers.CheckIns[a.Name] = result;
            }
            else
            {
                if (!answers.CheckIns.TryGetValue(tr.CheckOutOf!, out var ci) || !ci.Ok)
                { ActionProblems.Add($"do at {rel:0.###} s: training.checkOut: no accepted check-in named '{tr.CheckOutOf}'"); return; }
                var result = host.Service.CheckOutAsync(ci.Value!.CheckIn, tr.Reason ?? "scripted check-out").GetAwaiter().GetResult();
                if (a.Name != null) answers.CheckOuts[a.Name] = result;
            }
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>
        /// ⭐ CE-3567 (training §50; cross-lane: the checks grammar) — an <c>instructor</c> row: logs in as the dev-seed instructor (the seed PIN) and makes the ONE plan call through the host's service (the instance the HTTP face serves);
        /// <c>publish</c> expects the CURRENT published version, <c>saveDraft</c> the CURRENT draft version. The answer (<c>ok</c> / the refusal code) is kept under the row's name — a refusal is a value the expect rows read, never a problem of the row.
        /// </summary>
        private void ApplyInstructor(CheckAction a, InstructorAction i, Hrot.Training.Hosting.TrainingHost host, TrainingAnswers answers, double rel)
        {
            string at = $"do at {rel:0.###} s: training.instructor ({i.As} {i.Call} {i.Plan})";
            var svc = host.Service;
            var login = svc.LogInInstructorAsync(i.As, "000000").GetAwaiter().GetResult();   // the dev seed's password is the seed PIN (SeedRails)
            if (!login.Ok) { ActionProblems.Add($"{at}: log-in refused: {login.Refusal!.Message}"); return; }
            var s = login.Value!;
            try
            {
                var page = svc.GetPlanAsync(s, i.Plan).GetAwaiter().GetResult().Value;
                Hrot.Training.Contracts.Refusal? refusal = null;
                switch (i.Call)
                {
                    case "saveDraft":
                        var record = Hrot.Training.Contracts.TrainingJson.FromBytes<Hrot.Training.Contracts.PlanRecord>(System.Text.Encoding.UTF8.GetBytes(i.Draft!.ToJsonString()));
                        if (record is null) { ActionProblems.Add($"{at}: the draft is not a plan record"); return; }
                        refusal = svc.SaveDraftAsync(s, record, page?.Draft?.Version ?? 0).GetAwaiter().GetResult().Refusal; break;
                    case "publish": refusal = svc.PublishPlanAsync(s, i.Plan, page?.Published?.Version ?? 0).GetAwaiter().GetResult().Refusal; break;
                    case "discard": refusal = svc.DiscardDraftAsync(s, i.Plan).GetAwaiter().GetResult().Refusal; break;
                    case "retire": refusal = svc.RetirePlanAsync(s, i.Plan, i.On ?? true).GetAwaiter().GetResult().Refusal; break;
                    case "create": refusal = svc.CreatePlanAsync(s, i.Plan, i.Name!).GetAwaiter().GetResult().Refusal; break;   // ⭐ CE-6654
                    case "assign": refusal = svc.AssignPlanAsync(s, i.Trainee!, i.Plan, i.On ?? true).GetAwaiter().GetResult().Refusal; break;
                    default: refusal = svc.ReleaseStepAsync(s, i.Trainee!, i.Plan, i.Step!, i.Reason!).GetAwaiter().GetResult().Refusal; break;
                }
                if (a.Name != null) answers.Instructor[a.Name] = refusal is null ? "ok" : System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(refusal.Code.ToString());
            }
            catch (System.Text.Json.JsonException e) { ActionProblems.Add($"{at}: the draft is not a plan record ({e.Message})"); return; }
            finally { svc.LogOutInstructorAsync(s).GetAwaiter().GetResult(); }
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>
        /// ⭐ backend (CE-4728 / CE-4729 / CE-4732 / CE-4733 scenarios) — a <c>deploy</c> row: a request through station n's ONE deploy client, the wire the training flow itself uses (a game player's join, a
        /// trainee's request with a check-in the scenario made or one the service does not know, a retry, a leave). ⛔ No log read: the answer is the seat's own (<c>deploy(n).state</c> / <c>.refusal</c>) and the world's.
        /// </summary>
        private void ApplyDeploy(CheckAction a, DeployAction d, double rel)
        {
            string at = $"do at {rel:0.###} s: training.deploy (station {d.Station})";
            if (_w.TrainingSeats is not { } seats || _w.SimWorld is not { } world) { ActionProblems.Add($"{at}: this host has no training seats / world"); return; }
            try
            {
                if (d.StationId != null) seats.Bind(d.Station, d.StationId);   // the gate maps the seat's requests to this stations.json id — and no training FLOW is made, so nothing else deploys for the check-in
                var flow = seats.SeatOf(d.Station).Flow;
                if (!d.Leave && d.Role is null && d.Implicit == 0) { }   // OPEN: the seat now exists and ticks; the next frame it reads the server's offers
                else if (d.Leave)
                {
                    if (!flow.Leave()) ActionProblems.Add($"{at}: nothing to leave (the seat has joined nothing)");
                }
                else
                {
                    var side = ForceId.Friend;
                    int roleNet = 0, pointNet = 0;
                    if (d.Implicit != 0) roleNet = checked((int)-d.Implicit);
                    else if (world.IsComponentTypeRegistered<Hrot.Common.DeployRole>() && world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>())
                        foreach (var e in world.Query().With<Hrot.Common.DeployRole>().With<Fdp.Toolkit.Replication.Components.NetworkIdentity>().Build())
                        {
                            ref readonly var r = ref world.GetComponentRO<Hrot.Common.DeployRole>(e);
                            if (!string.Equals(r.Name.ToString(), d.Role, StringComparison.Ordinal)) continue;
                            side = r.Side; roleNet = world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value; break;
                        }
                    if (roleNet == 0) { ActionProblems.Add($"{at}: the scenario has no deploy role '{d.Role}'"); return; }
                    if (d.Side != null && !Enum.TryParse(d.Side, ignoreCase: true, out side)) { ActionProblems.Add($"{at}: side '{d.Side}' is no force"); return; }
                    if (d.Point != null)
                    {
                        string key = d.Point.TrimStart('@');
                        pointNet = VerifyWorldNames.Keyed(world, key) ?? 0;
                        if (pointNet == 0) { ActionProblems.Add($"{at}: the scenario has no point '@{key}'"); return; }
                    }
                    string? checkIn = d.CheckInId;
                    if (d.CheckInRow != null)
                    {
                        if (!_book.TrainingAnswers.CheckIns.TryGetValue(d.CheckInRow, out var ci) || !ci.Ok) { ActionProblems.Add($"{at}: no accepted check-in named '{d.CheckInRow}'"); return; }
                        checkIn = ci.Value!.CheckIn;
                    }
                    bool sent = d.Trainee != null
                        ? flow.RequestTraining(side, roleNet, pointNet, d.Trainee, checkIn!, null, d.Kit)
                        : flow.Request(side, roleNet, d.Kit, pointNet);
                    if (!sent) { ActionProblems.Add($"{at}: the deploy client is {flow.State}, not Choosing — it takes a request only once it has read the server's offers"); return; }
                    if (d.Twice && !flow.Resend()) ActionProblems.Add($"{at}: nothing in flight to send twice");
                }
            }
            catch (InvalidOperationException e) { ActionProblems.Add($"{at}: {e.Message}"); }
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>⭐ CE-4723 part 1 (TG-2) — moves the run's training clock ONLY; the sim time is untouched.</summary>
        private void ApplyClock(CheckAction a, ClockAction ck, double rel)
        {
            if (_w.Training is not { } host) { ActionProblems.Add($"do at {rel:0.###} s: clock: this host has no training service"); return; }
            if (ck.Advance is { } by) host.Clock.Add(by); else host.Clock.Set(ck.SetUtc!.Value);
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>⭐ CE-1996 / TI-4 (DESIGN_Simulated_User_Input §11) — a person's input on the REAL UI, through the host's <c>/ui</c> service (the window's input
        /// frame, the station's HUD, the map menu, ImGui). A host with no window refuses — a problem in the verdict, never a silent skip.</summary>
        private void ApplyUi(CheckAction a, UiAction ui, double rel)
        {
            int? unit = null;
            if (ui.Who is { } who)
            {
                unit = _w.Named().Where(x => string.Equals(x.Name, who, StringComparison.Ordinal)).Select(x => (int?)x.Id).FirstOrDefault();
                if (unit is null) { ActionProblems.Add($"do at {rel:0.###} s: ui {ui.Kind}: no unit '{who}'"); return; }
            }
            if (_w.Ui(ui, unit) is { } why) ActionProblems.Add($"do at {rel:0.###} s: ui {ui.Kind} '{ui.Value}'{(ui.Type != null ? " (typing)" : "")}: {why}");
            if (a.Name != null) _book.Record(a.Name, rel);
        }

        /// <summary>⭐ S1e-2 — a trainee's action: through the host's station (possess · control · view), or the verifier's own pause.</summary>
        private void ApplyStation(CheckAction a, StationAction st, double rel)
        {
            string when = a.AtPausedFrame is { } pf ? $"paused frame {pf}" : $"{rel:0.###} s";
            if (st.Kind == "pause")
            {
                _pauseLeft = st.Frames;
                _pausedFrame = 0;
                _pauseName = a.Name;   // recorded on the first paused frame (the instant the sim time stands at)
                return;
            }
            string? why;
            if (_w.StationAt(st.Station) is not { } station) why = st.Station == 1 ? "this host has no station to drive" : $"this host has no station {st.Station} to drive";
            else
            {
                // ⭐ CE-4726c — the man a station's training flow spawned for it is the one the body / control rows drive (SE-3: the seat possessed him; the scripted station adopts)
                if (st.Kind is "body" or "control" or "view" or "click" && _w.TrainingSeats?.ExistingFlow(st.Station) is { ManNetId: > 0 } flowOf && station.BodyId != flowOf.ManNetId) station.Adopt(flowOf.ManNetId);
                int? IdOf(string? name) => name == null ? null : TraineeRef.Is(name) || CabinRef.Is(name) ? _book.UnitsNamed(name).Select(x => (int?)x).FirstOrDefault() : _w.Named().Where(x => string.Equals(x.Name, name, StringComparison.Ordinal)).Select(x => (int?)x.Id).FirstOrDefault();
                why = st.Kind switch
                {
                    "possess" => IdOf(st.Who) is { } who ? station.Possess(who) : NoMan(st.Who, "unit"),
                    "view" => st.Who == null ? station.View(0) : IdOf(st.Who) is { } dev ? station.View(dev) : NoMan(st.Who, "device"),
                    "click" => station.Click(st, rel),
                    "body" => station.Body(st, rel),
                    _ => station.Control(st, rel),
                };
            }
            if (why != null) ActionProblems.Add($"do at {when}: {st.Kind}: {why}");
            if (a.Name != null && st.Kind != "pause") _book.Record(a.Name, rel);
        }

        private ReplicaFeeds? _replicas;

        private int? ManOfCheckIn(string row) => _book.ManOfCheckIn(row);

        private static string NoMan(string? who, string what) => TraineeRef.Is(who) ? $"no man for check-in {TraineeRef.CheckInOf(who!)} yet" : $"no {what} '{who}'";

        /// <summary>The world hash of the result; <c>HROT_VERIFY_HASH_ROWS=Type[:bytes]</c> adds that type's rows (which ENTITIES differ between two runs, and which bytes) — what <c>stepped-hash.py --verify --rows</c> asks.</summary>
        private static JsonObject HashOf(EntityRepository world)
        {
            var spec = Fdp.Core.EnvVars.Read(Fdp.Core.EnvVars.HrotVerifyHashRows) ?? "";
            if (spec.Length == 0) return Hrot.Editor.DebugApi.WorldHashReport.Of(world, byType: true);
            bool bytes = spec.EndsWith(":bytes", StringComparison.Ordinal);
            return Hrot.Editor.DebugApi.WorldHashReport.Of(world, byType: true, rowsOf: bytes ? spec[..^6] : spec, rowBytes: bytes);
        }

        public VerifyResult Finish(double rel, long steps)
        {
            if (_clockFixed) { Fdp.Toolkit.Behavior.Devices.DeviceClock.RunPausedStep = null; _clockFixed = false; }   // ⭐ DCP-5 — a live session after the run steps on the wall again
            _book.Finish(rel);
            Hrot.UI.Common.Audio.SoundVerifyLog.End();   // ⭐ R-4277
            var r = new VerifyResult();
            if (_w.SimWorld is { } hashed) r.WorldHash = HashOf(hashed);   // ⭐ CE-4746 B-4 — at runFor, before the live stop, by the ONE function /world/hash uses
            r.Verdicts.AddRange(_book.Verdicts());
            r.Problems.AddRange(ActionProblems);
            foreach (var a in _checks.Do.Where(a => !_done.Contains(a))) r.Problems.Add($"an action never ran (its time '{a.At}' was not reached)");
            if (_run == null) { r.Verdicts.AddRange(RunLoad.Judge(_checks.Load, Load, OneProcessHoldsEveryNode)); return r; }
            if (_run.LastTime < rel - 1e-6) _run.Snapshot(rel);   // the end state is always in the golden
            var json = _run.ToJson(_checks.Scenario, steps, _book);
            json["verdicts"] = new JsonObject(r.Verdicts.Select(v => KeyValuePair.Create(v.Name, (JsonNode?)(v.Time is { } t ? Math.Round(t, 4) : null))));
            r.GoldenJson = json;
            r.Verdicts.AddRange(RunLoad.Judge(_checks.Load, Load, OneProcessHoldsEveryNode));   // ⭐ CE-3880 — after the golden's verdicts: what a load costs is the machine's, never part of the world's golden
            if (_capture)
            {
                bool ok = r.Problems.Count == 0 && r.Verdicts.All(v => v.Ok);
                r.Golden = ok ? "captured" : "not-captured";
                if (!ok) r.GoldenDiff.Add("a golden of a failing run would bless the failure — fix the run, then capture");
            }
            else if (_golden == null) r.Golden = "missing";
            else
            {
                var diff = ScenarioGolden.CompareVisible(_golden, json);   // ⭐ RT-3 — visible state; a difference is a WARNING
                r.Golden = diff.Count == 0 ? "same" : "different";
                r.GoldenDiff.AddRange(diff);
            }
            return r;
        }
    }

    /// <summary>
    /// ⭐ RT-3 (R-4279) — the state a scenario's golden compares beside each unit's position and health: what a user SEES of a unit (its side,
    /// whether it is aboard, its movement phase, its mode as a civilian / an animal / a flock, its weapon posture, what it shows). ⭐ A
    /// scenario's checks add the fields THEY read. ⛔ Never internal state (blackboards, brain diagnostics, start records).
    /// </summary>
    public static class VisibleState
    {
        public static readonly IReadOnlyList<string> Paths = new[]
        {
            "EntityInfo.ForceId", "IsEmbarkedTag", "NavigationStatus.Phase", "WeaponPosture", "CivilianState.Mode", "Demeanour", "Custody",
            "AnimalState", "FlockState",
        };
    }
}
