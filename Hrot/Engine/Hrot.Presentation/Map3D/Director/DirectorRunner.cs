using Fdp.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Hrot.UI.Common.Map3D;

namespace Hrot.UI.Common.Map3D.Director
{
    /// <summary>How the director runs a reel: on screen in real time, frame by frame to files, as a scout that bakes anchor times, or as
    /// an extension's <see cref="RunPlan"/> (the editor's verifier — CE-4042, CE-4061).</summary>
    public enum DirectorMode { Live, Capture, Scout, Plan }

    /// <summary>Where and how a capture writes: frames under <see cref="Dir"/>, one movie at <see cref="Movie"/> (§4a: a reel is ONE movie).</summary>
    public sealed record CaptureOptions(string Dir, int Fps = 30, int Width = 1280, int Height = 720, int Supersample = 1,
                                        bool BurnCaptions = true, string? Movie = null, bool Encode = true,
                                        Hrot.Common.Infrastructure.FilmFrames Frames = Hrot.Common.Infrastructure.FilmFrames.Auto,   // ⭐ CE-11018 (Q113-B) — "frames: auto | map"
                                        Hrot.Common.Infrastructure.FilmSound Sound = Hrot.Common.Infrastructure.FilmSound.Hrot);   // ⭐ CE-11021 (Q113-E) — "sound: hrot | client"

    /// <summary>A reel to play, at <see cref="Speed"/> (live only), live / to files (<see cref="Capture"/>) / as a scout.</summary>
    /// <remarks><see cref="Inline"/>: takes given with the request (by <c>scenario/take</c>), not read from a file — film.py's one-off
    /// plans (D-9). A scout of an inline take bakes nothing. ⭐ <c>CE-4061</c> — <see cref="Plan"/>: run by the runner's
    /// <see cref="IRunExtension"/> instead of takes. ⭐ <c>CE-1303</c> P2a (§11m D5, D7) — <see cref="StartAt"/>: the first item starts at that
    /// film second (a seekable source seeks there; the editor fast-forwards); <see cref="Cinema"/> false keeps the panels on screen (an
    /// iteration pass, not a film).</remarks>
    public sealed record PlayRequest(Reel Reel, double Speed = 1d, bool Loop = false, CaptureOptions? Capture = null, bool Scout = false,
                                     IReadOnlyDictionary<string, Take>? Inline = null, bool Bake = true, RunPlan? Plan = null,
                                     double StartAt = 0d, bool Cinema = true)
    {
        public DirectorMode Mode => Plan != null ? DirectorMode.Plan : Scout ? DirectorMode.Scout : Capture != null ? DirectorMode.Capture : DirectorMode.Live;
    }

    /// <remarks><see cref="Extension"/>: ⭐ CE-4061 — the runner's extension has the frames (its own phases, named by
    /// <see cref="IRunExtension.PhaseName"/>). ⭐ <c>CE-4117</c> — <see cref="Resolving"/>: on a recording, the <c>near</c> cues are refined by seeking before the plan.</remarks>
    public enum DirectorPhase { Idle, Loading, Entering, Playing, Encoding, Done, Stopped, Extension, Resolving, Failing }

    /// <summary>⭐ What one reel item did — the per-take report of §3a (missing beats, anchor mismatches, the realtime factor) and the
    /// stepping rule's own evidence (the most steps taken in one frame, steps the master had not retired by the next frame).</summary>
    public sealed class ItemReport
    {
        public string Scenario { get; init; } = "";
        public string Take { get; init; } = "";
        public string? Title { get; init; }
        /// <summary>⭐ <c>CE-1391</c> — the recording this item played over (its own <see cref="ReelItem.Recording"/>, else the one the play started on); null:
        /// the host's source (a live host, or nothing open).</summary>
        public string? Recording { get; set; }
        /// <summary>pending · loading · playing · ok · beat-missing · failed · stopped — a verify run: pass · fail</summary>
        public string Status { get; set; } = "pending";
        public List<string> Problems { get; } = new();
        public List<string> Missing { get; } = new();
        public List<string> Mismatches { get; } = new();
        public List<int> SkippedReplays { get; } = new();
        public List<string> Unresolved { get; } = new();
        public Dictionary<string, double> Found { get; } = new(StringComparer.Ordinal);
        public int TickHz { get; set; }
        public bool UsedBake { get; set; }
        public double RealtimeFactor { get; set; } = 1d;
        public long Steps { get; set; }
        public long LateFrames { get; set; }
        /// <summary>Frames with no step because the master had not taken the last TWO (it fell behind; 0 on a healthy run).</summary>
        public long WaitFrames { get; set; }
        /// <summary>⭐ The most steps the master took in one frame, measured from the clock — 1 when the stepping rule holds at the KERNEL.</summary>
        public int MaxRetiredInAFrame { get; set; }
        public int MaxStepsInAFrame { get; set; }
        public int Frames { get; set; }
        public double SimEnd { get; set; }
        public double WallSeconds { get; set; }
        /// <summary>⭐ B0′ (R-3038) — the world at every cut: each named unit's position and health, and the rounds fired so far — what two
        /// runs of one take must agree on once stepped runs repeat (CE-3293 S5).</summary>
        public List<CutSnapshot> Cuts { get; } = new();
        /// <summary>⭐ CE-4061 — what the runner's extension judged the item to be (the verifier's verdicts and golden); null on a film or a scout.</summary>
        public IRunResult? Result { get; set; }

        public JsonObject ToJson()
        {
            static JsonArray A(IEnumerable<string> xs) => new(xs.Select(x => (JsonNode?)x).ToArray());
            var found = new JsonObject();
            foreach (var (k, v) in Found.OrderBy(kv => kv.Value)) found[k] = Math.Round(v, 3);
            var o = new JsonObject
            {
                ["scenario"] = Scenario, ["take"] = Take, ["title"] = Title, ["recording"] = Recording, ["status"] = Status,
                ["problems"] = A(Problems), ["missing"] = A(Missing), ["mismatches"] = A(Mismatches),
                ["skippedReplays"] = new JsonArray(SkippedReplays.Select(x => (JsonNode?)x).ToArray()), ["unresolved"] = A(Unresolved),
                ["found"] = found, ["tickHz"] = TickHz, ["usedBake"] = UsedBake,
                ["realtimeFactor"] = Math.Round(RealtimeFactor, 3), ["steps"] = Steps, ["lateFrames"] = LateFrames,
                ["waitFrames"] = WaitFrames, ["maxStepsInAFrame"] = MaxStepsInAFrame, ["maxRetiredInAFrame"] = MaxRetiredInAFrame, ["frames"] = Frames,
                ["simEnd"] = Math.Round(SimEnd, 3), ["wallSeconds"] = Math.Round(WallSeconds, 2),
                ["cuts"] = new JsonArray(Cuts.Select(c => (JsonNode?)c.ToJson()).ToArray()),
            };
            if (Result != null) o[Result.Kind] = Result.ToJson();
            return o;
        }
    }

    /// <summary>⭐ B0′ — the world at one cut (sim time <see cref="Time"/>, the shot starting): every named unit's position and health.</summary>
    public sealed record CutSnapshot(int Shot, double Time, long Rounds, IReadOnlyDictionary<string, (System.Numerics.Vector3 At, float Health)> Units)
    {
        public JsonObject ToJson()
        {
            var units = new JsonObject();
            foreach (var (name, u) in Units.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                units[name] = new JsonArray(Math.Round(u.At.X, 3), Math.Round(u.At.Y, 3), Math.Round(u.At.Z, 3),
                                            float.IsNaN(u.Health) ? null : (JsonNode)Math.Round(u.Health, 2));   // ⚠ JSON has no NaN
            return new JsonObject { ["shot"] = Shot, ["t"] = Math.Round(Time, 4), ["rounds"] = Rounds, ["units"] = units };
        }

        /// <summary>The world now, as a cut sees it.</summary>
        public static CutSnapshot Of(Fdp.Core.EntityRepository world, int shot, double time, long rounds)
        {
            var units = new Dictionary<string, (System.Numerics.Vector3, float)>(StringComparer.Ordinal);
            bool hp = world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>();
            foreach (var e in world.Query().With<Fdp.Core.EntityInfo>().With<Fdp.Core.SimTransform>().Build())
            {
                var name = world.GetComponentRO<Fdp.Core.EntityInfo>(e).Name.ToString();
                if (name.Length == 0) continue;
                float health = hp && world.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e)
                    ? world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e).Current : float.NaN;
                units.TryAdd(name, (world.GetComponentRO<Fdp.Core.SimTransform>(e).Position, health));
            }
            return new CutSnapshot(shot, time, rounds, units);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4038</c> B3 (docs/DESIGN_Film_Director.md §0, §1a, §3a, §3b; D-1, D-11, D-17; R-3038) — plays a reel in the editor: for
    /// each item it opens the scenario from its file, waits for the load (<see cref="ScenarioReadyProbe"/>), enters the PREVIEW paused, and
    /// steps the run while it holds the take's shot on the film camera (<see cref="FilmStudio"/>), then leaves the preview and loads the next
    /// (⛔ never a rewind — R-3034). One runner, three modes (live · capture · scout), two remotes (the <c>/director/*</c> routes and the panel).
    ///
    /// <para>⭐⭐⭐ <b>THE STEPPING RULE (§0): exactly one step per rendered frame — never zero, never two.</b> <see cref="Tick"/> is called once
    /// per frame (<c>EditorSubsystem.Update</c>, after the debug jobs drain) and takes at most one step through the ONE place that steps
    /// (<see cref="StepOnce"/>, which throws on a second). Live, the frame is HELD to real time (<see cref="PacedClock"/>) instead of skipping
    /// or doubling a step. 📐 <b>Measured in the editor (`2026-10-21`): the master takes a step ONE FRAME after it is asked for</b> (the intent
    /// crosses the orchestration bus), so one step is always in flight; a frame that finds TWO outstanding takes none (counted,
    /// <see cref="ItemReport.WaitFrames"/>), so the master can never be handed two to take at once. The most it took in one frame is measured
    /// from the clock (<see cref="ItemReport.MaxRetiredInAFrame"/>). ⛔ SUPERSEDED: "a step not retired by the next frame is not followed by
    /// another" — with the editor's one-frame lag that stepped every OTHER frame, a paused frame between every two steps.</para>
    ///
    /// <para>⭐ Every system it adds runs every frame, paused or not (it is the director, and the preview is paused): intended
    /// <c>[TickMode(EveryFrame)]</c> once CE-3293 S1 lands — it is not a kernel system today, it is called by the editor's update.</para>
    /// </summary>
    public sealed class DirectorRunner : IRunContext
    {
        public const double LoadTimeoutSeconds = 30d;

        /// <summary>⭐ CE-4267 — how long a take that cannot play keeps its card with the reason on screen (Live) before the next take — ⛔ never a silent skip.</summary>
        public const double FailCardSeconds = 4d;

        /// <summary>⭐ CE-4267 — how often a load the door refused as "not ready yet" is asked again.</summary>
        public const double LoadRetrySeconds = 0.5d;
        private double _failUntil, _loadAskedAt;
        private bool _loadAsked;
        /// <summary>How long a scout or a take with an unseen anchor runs before it gives up (sim seconds).</summary>
        public const double CapSeconds = 180d;

        private readonly IDirectorHost _host;
        private readonly ICinema _cinema;
        private readonly ILayerOverride _layers;
        private readonly IFrameSink? _sink;
        private readonly IDirectorSound? _sound;
        /// <summary>⭐ CE-4061 (§11h) — the one seam a host adds a kind of run through (the editor: the scenario verifier).</summary>
        private readonly IRunExtension? _ext;
        private readonly WorldUnits _units;

        private PlayRequest? _request;
        private int _item;
        private Take? _take;
        private AnchorBook? _book;
        private TakeTimeline? _timeline;
        private IReadOnlyList<CameraKey> _keys = Array.Empty<CameraKey>();
        private PacedClock? _clock;
        private ScenarioReadyProbe? _probe;
        private double _phaseStartWall, _itemStartWall, _t0;
        private long _roundsAtStart;
        private bool _exitedForLoad;
        private int _enterFrames;
        private TimelineShot? _shot;
        private bool _inGap = true;
        private int _stepsThisTick;
        private long _issued, _retiredSeen;
        private bool _paused;
        private int _liveCount;
        // ⭐ CE-1303 P2a — play from a film second (D5) · loop refused once on a host that cannot seek (D6)
        private double _startAt;
        /// <summary>⭐ CE-4861 — the source second a seekable play began at: <see cref="CapSeconds"/> counts from HERE, not from the recording's start (a play sought to 180 s was finished the instant it began).</summary>
        private double _capFrom;
        private bool _loopRefused;
        // ⭐ CE-1303 P2b — CR-7 (§11o): the film's segments (identity = none), the one playing, the live run's fast-forward, the replays it skipped
        private FilmTimeMap _film = FilmTimeMap.Identity;
        private int _seg = -1;
        private bool _filmOver, _fastForwarding, _gapCard;
        private readonly HashSet<int> _skippedBack = new();
        // ⭐ CR-11 — the take's subtitles (its captions read as subtitles when it has none) and the one on screen
        private IReadOnlyList<Subtitle> _subs = Array.Empty<Subtitle>();
        private SubtitleFrame? _subNow;
        // ⭐ CE-1304 P6 (§11t V4) — the View track (its layers read as views when it has none) and the view in force; ⭐ CE-1305 (§11t G2) — the graphics
        private IReadOnlyList<ViewChange> _views = Array.Empty<ViewChange>();
        private ViewFrame? _viewNow;
        private IReadOnlyList<FilmGraphic> _graphics = Array.Empty<FilmGraphic>();
        private IReadOnlyList<GraphicFrame> _graphicsNow = Array.Empty<GraphicFrame>();
        // capture
        private int _frameNo;
        private double _nextFrameAt;
        private Task? _pendingCapture;
        // ⭐ CE-11018 (§2c) — the capture as ONE job for the sink (Begin … End): its record, its Begin's task (the first frame waits for it), whether it was ended
        private Hrot.Common.Infrastructure.FilmJob? _job;
        private Task? _jobBegin;
        private long _landedBase;   // ⭐ CE-11094 — the host's LandedSeeks when this job was begun on the sink
        private readonly List<(int Frame, int Item, int Shot, double SimTime)> _manifest = new();
        private readonly List<(int FirstFrame, string Title)> _chapters = new();
        private Task<string?>? _encoding;

        /// <param name="extension">⭐ CE-4061 — a kind of run the host adds (the editor: <c>ScenarioVerifyRun</c>); a request with a
        /// <see cref="PlayRequest.Plan"/> is refused without one.</param>
        /// <summary>⭐ CE-11018 — the frame sink this runner films through (rails: the pack's one sink).</summary>
        public IFrameSink? Sink => _sink;

        /// <summary>⭐ CE-11018 (Q113-E) — the sound track the linked client made for the last capture (null: none, or the map filmed it). The mux is CE-11021's.</summary>
        public Hrot.Common.Infrastructure.FilmTrack? ClientTrack { get; private set; }

        public DirectorRunner(IDirectorHost host, ICinema cinema, ILayerOverride layers, IFrameSink? sink = null, IDirectorSound? sound = null,
                              IRunExtension? extension = null)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _cinema = cinema ?? throw new ArgumentNullException(nameof(cinema));
            _layers = layers ?? throw new ArgumentNullException(nameof(layers));
            _sink = sink;
            _sound = sound;
            _units = new WorldUnits(() => _host.World);
            _ext = extension;
            _ext?.Attach(this);
        }

        public DirectorPhase Phase { get; private set; } = DirectorPhase.Idle;

        /// <summary>
        /// ⭐ <c>CE-1303</c> P2a — CR-4 (docs/DESIGN_Director_Timeline_Editor.md §11m D4): the take OPEN for editing, by scenario and take (null =
        /// none open). A film or a capture plays it instead of the saved file, so an unsaved edit is what the next play — and the next pass of a
        /// looped shot — shows. ⛔ Never a scout: a scout bakes and SAVES its take, which would write the unsaved edits. Set by
        /// <see cref="DirectorPack"/> from its <see cref="DirectorTakeSession"/>.
        /// </summary>
        public Func<string, string, Take?>? OpenTake { get; set; }

        /// <summary>
        /// ⭐⭐ <c>CE-1304</c> P4 — CR-5 (docs/DESIGN_Director_Timeline_Editor.md §11s): the run's timeline index — the live index on a live host, the open
        /// recording's on a recording — that the take's EVENT anchors (<c>shot</c> / <c>blast</c> / <c>hit</c>) are found in (<see cref="AnchorBook"/>). Set by
        /// <see cref="DirectorPack"/> from the host's own shown index (<see cref="DirectorPackHost.Index"/>), so every host's runner has it by construction.
        /// Null: event anchors stay unseen (a baked time still places them).
        /// </summary>
        public Func<Fdp.Toolkit.ReplayBrowser.Timeline.TimelineIndex?>? Index { get; set; }

        /// <summary>
        /// ⭐⭐ <c>CE-1391</c> (TE-16; docs/DESIGN_Director_Timeline_Editor.md §11u "as built: CE-1391") — the host's ONE recording opener (the Replay Browser's:
        /// the one <c>POST /replay</c> ends in). A reel item naming a <see cref="ReelItem.Recording"/> has it opened before the item loads, so one play — one
        /// movie — spans recordings; an item naming none plays over the recording the play STARTED on (opened again if an earlier item moved off it). Set by
        /// <see cref="DirectorPack"/> from <see cref="DirectorPackHost.Recordings"/>. Null (the editor): a reel with such an item is refused (<see cref="NoRecordings"/>).
        /// </summary>
        public Hrot.Presentation.DebugApi.IRecordingOpener? Recordings { get; set; }

        /// <summary>⭐ CE-1391 — the refusal of a reel item that names a recording on a host that opens none.</summary>
        public const string NoRecordings =
            "names a recording, and this host opens no recordings (only the Replay Browser does) - play the reel there, or leave the item's recording out to play it on this host's scenario";

        /// <summary>⭐ CE-1391 — frames the runner waits after an item's recording opened before the item loads (the open settles into the host's frame).</summary>
        public const int OpenSettleFrames = 2;

        /// <summary>⭐ CE-1391 — the recording the play started on (what an item naming none plays over).</summary>
        private Hrot.Presentation.DebugApi.RecordingName? _startRecording;
        private bool _recordingChecked;
        private int _openSettle;

        /// <summary>⭐ CR-5 — the take's anchors in this run, over the run's index (a recording's index leads over a bake: <see cref="AnchorBook"/>).</summary>
        private AnchorBook NewBook(Take take, IReadOnlyDictionary<string, double>? baked)
            => new(take.Anchors, baked, _host.BehaviourName, Index, _t0, indexIsTheRun: _host.CanSeek);

        /// <summary>
        /// ⭐ <c>CE-1305</c> TE-10 (docs/DESIGN_Director_Timeline_Editor.md §11v S1) — where <paramref name="take"/>'s anchors fall on the run THIS host shows, the way a
        /// play of it places them: the ONE resolver (<see cref="AnchorBook"/>: a bake made for this scenario file, the index's events — leading on a recording, CR-5).
        /// ⭐ What a stills plan maps keys through, so a verify run's recording gets its still keys at ITS events (a promoted take carries no bake, or another run's).
        /// </summary>
        public Func<string, double?> AnchorTimesOf(Take take) => AnchorsOf(take).TimeOf;

        /// <summary>⭐ <c>CE-4125</c> — <see cref="AnchorTimesOf"/>, with WHY an anchor has no time (<see cref="AnchorBook.WhyUnseen"/>, over the same book and the same names).</summary>
        public (Func<string, double?> TimeOf, Func<string, string?> WhyUnseen) AnchorsOf(Take take)
        {
            if (take is null) throw new ArgumentNullException(nameof(take));
            if (!Busy) _units.Reset();   // a run that is not playing: the names are read from the world as it is now (another recording may be open)
            bool fresh = take.Baked is { } baked && !baked.IsStaleFor(_host.Takes.ScenarioHash(take.Scenario), "", take.TickHz);
            var book = new AnchorBook(take.Anchors, fresh ? take.Baked!.Times : null, _host.BehaviourName, Index, _host.CanSeek ? 0d : _host.SimTime,
                                      indexIsTheRun: _host.CanSeek);
            book.ObserveEvents(_units);
            foreach (var w in book.NearWindows(_units)) book.Resolve(w.Anchor, w.Estimate);   // ⭐ CE-4117 N4: the coarse estimate; a stills plan never seeks
            return (book.TimeOf, a => book.WhyUnseen(a, _units));
        }

        /// <summary>⭐ CE-1303 P2a (§11m D6) — at the end of the shot on screen the source goes back to the shot's start (a seekable host) and the
        /// take is read again (D4), so an edit shows on the next pass. A host that cannot seek reports it once and plays on.</summary>
        public bool LoopShot { get; set; }

        /// <summary>⭐ CE-1303 — the host's one extension (the editor's verifier); null on a films-only host.</summary>
        public IRunExtension? Extension => _ext;
        public DirectorMode Mode => _request?.Mode ?? DirectorMode.Live;
        /// <summary>⭐ <c>CE-1306</c> R4 (§11u D7) — the request the runner plays or last played (the render queue knows its own job by it: another
        /// <see cref="Play"/> replaces it).</summary>
        public PlayRequest? Request => _request;
        public bool Busy => Phase is DirectorPhase.Loading or DirectorPhase.Entering or DirectorPhase.Playing or DirectorPhase.Encoding
                                  or DirectorPhase.Extension or DirectorPhase.Resolving or DirectorPhase.Failing;   // ⭐ CE-4267 — the reason card is part of the run

        // ── ⭐ CE-4061 — IRunContext: what the extension reads and asks ─────────────────────────────
        IDirectorHost IRunContext.Host => _host;
        WorldUnits IRunContext.Units => _units;
        PlayRequest IRunContext.Request => _request!;
        ReelItem IRunContext.Item => Item;
        ItemReport IRunContext.Report => Report;
        double IRunContext.Rel => Rel;
        void IRunContext.Fail(string why) => Fail(why);
        void IRunContext.EndItem() => EndItem();
        void IRunContext.EnterExtensionPhase() => Phase = DirectorPhase.Extension;
        void IRunContext.ResumePlaying(double? t0)
        {
            if (!_host.Paused) _host.Pause();
            if (t0 is { } start && _clock != null)   // ⭐ CE-4045 H3 — the steps "retired" are counted from the new clock, as SeekSource does
            {
                _t0 = start;
                if (_host.SeekPending) BeginSeekWait(rebaseNextFrame: false);   // ⭐ CE-11091 — the seek has not landed: Rel is not the source's yet
                else _issued = _retiredSeen = (long)Math.Round(Rel / _clock.StepSeconds);
            }
            Phase = DirectorPhase.Playing;
            _clock?.Start(_host.WallNow);
        }

        /// <summary>The item runs LIVE through the extension (it records) rather than in the preview.</summary>
        private bool LiveRun => _ext != null && _request!.Mode == DirectorMode.Plan && _ext.LoadsLive(_request);
        public IReadOnlyList<ItemReport> Reports => _reports;
        private readonly List<ItemReport> _reports = new();
        public string? Error { get; private set; }
        public string? MoviePath { get; private set; }
        private string? _movieAsked;
        /// <summary>Frames <see cref="Tick"/> has run (rails).</summary>
        public long Frames { get; private set; }

        // ── remote control (the routes and the panel call these) ──────────────────────────────

        /// <summary>Starts <paramref name="request"/> (stopping whatever plays). Every take of the reel must load, or nothing starts.</summary>
        public IReadOnlyList<string> Play(PlayRequest request)
        {
            if (request is null) throw new ArgumentNullException(nameof(request));
            var problems = new List<string>();
            if (request.Reel.Items.Count == 0) problems.Add("the reel has no items");
            if (request.Mode == DirectorMode.Plan)   // ⭐ CE-4061 — the extension's plan, judged by the extension
            {
                if (_ext == null) problems.Add($"this host has no extension to run a {request.Plan!.GetType().Name}");
                else problems.AddRange(_ext.Validate(request));
            }
            else
                for (int i = 0; i < request.Reel.Items.Count; i++)
                {
                    var it = request.Reel.Items[i];
                    // ⭐ CE-1391 — an item over ANOTHER recording: its take lives beside THAT recording, so it is validated at its turn (TickEntering), once
                    //   its recording is open; a host that opens none refuses it here
                    if (it.Recording != null)
                    {
                        if (Recordings == null) problems.Add($"item {i + 1} ({it.Scenario}/{it.Take}) {NoRecordings}");
                        else if (Hrot.Presentation.DebugApi.RecordingName.Parse(it.Recording).Error is { } bad)
                            problems.Add($"item {i + 1} ({it.Scenario}/{it.Take}): recording '{it.Recording}': {bad}");
                        continue;
                    }
                    var t = LoadTake(request, it);
                    foreach (var p in t.Problems) problems.Add($"{it.Scenario}/{it.Take}: {p}");
                }
            if (request.Capture != null && _sink == null) problems.Add("this host cannot capture (no map to film)");
            if (problems.Count > 0) return problems;

            if (Busy) Stop();
            _request = request;
            _startRecording = Recordings?.Shown;   // ⭐ CE-1391 — an item naming no recording plays over THIS one
            _reports.Clear();
            foreach (var it in request.Reel.Items) _reports.Add(new ItemReport { Scenario = it.Scenario, Take = it.Take, Title = it.Title });
            _manifest.Clear();
            _chapters.Clear();
            _frameNo = 0;
            _encoding = null;
            Error = null;
            MoviePath = null;
            _paused = false;
            if (request.Capture != null) { Directory.CreateDirectory(FramesDir); FilmStudio.Pilot = false; FilmStudio.CameraLocked = true; }   // ⭐ Seats H4 — a capture films the program   // ⭐ P2b — a capture films the program
            // ⭐ CE-1304 P6 (§11t V5) — the map's 2-D ⇄ 3-D switch animates on screen; a capture CUTS (its frames are film frames, not wall-clock ones)
            FilmStudio.AnimateViewSwitch = request.Capture == null;
            if (request.Mode == DirectorMode.Capture) _sound?.BeginLog();
            // ⭐ CE-11018 (§2c) — the capture is ONE job: the sink chooses its frames' source now (the linked client, or the map) and the first frame waits for it
            ClientTrack = null;
            _job = null; _jobBegin = null; _landedBase = 0;
            if (request.Mode == DirectorMode.Capture)
            {
                var c = request.Capture!;
                _job = new Hrot.Common.Infrastructure.FilmJob(Guid.NewGuid(), Hrot.Common.Infrastructure.FilmJobKind.Reel, request.Reel.Name, c.Fps, c.Width, c.Height, c.Supersample, FramesDir, Sound: c.Sound, Frames: c.Frames);
                _jobBegin = _sink!.Begin(_job);
                _landedBase = _host.LandedSeeks ?? 0;   // ⭐ CE-11094 — the job begins HERE, before the first seek (BeginItem below): the gateway counts a job's landed seeks from its Begin
            }
            // ⭐ an extension's run (verify) leaves the editor as it is: no camera, no cinema; ⭐ CE-1303 D7 — nor does an iteration pass
            if (request.Mode != DirectorMode.Plan && request.Cinema) _cinema.Enter();
            BeginItem(0);
            return Array.Empty<string>();
        }

        /// <summary>
        /// ⭐ <c>CE-1303</c> P2a — CR-4 (§11m D5): plays <paramref name="request"/> from film second <paramref name="filmTime"/> of its first item —
        /// the shot, camera and layers of that moment. A seekable source (a recording) is SOUGHT there; a live one (the editor) is fast-forwarded:
        /// stepped one step per frame with no hold and no capture until it gets there (R-3038 — never two steps in a frame).
        /// </summary>
        public IReadOnlyList<string> PlayFrom(PlayRequest request, double filmTime)
            => Play((request ?? throw new ArgumentNullException(nameof(request))) with { StartAt = Math.Max(0d, filmTime) });

        /// <summary>The film second the item playing starts at (0 = its start); on a live host, until the fast-forward reaches it.</summary>
        public double StartAt => _startAt;

        /// <summary>
        /// ⭐ <c>CE-1303</c> P2b — CR-7 (§11o S5): the FILM second of <paramref name="request"/>'s first take that shows SOURCE second <paramref name="sourceSim"/>
        /// (the first segment that holds it, else the next one after it) — what <i>Play from playhead</i> hands <see cref="PlayFrom"/>, since a playhead is a
        /// source second. A take with no segments: the same second. The take is the one a play would read (the open one, unsaved edits included).
        /// </summary>
        public double FilmTimeAt(PlayRequest request, double sourceSim)
        {
            if (request is null) throw new ArgumentNullException(nameof(request));
            if (request.Reel.Items.Count == 0 || LoadTake(request, request.Reel.Items[0]).Value is not { } take) return sourceSim;
            var times = take.Baked?.Times;
            return FilmTimeMap.Of(take, n => times != null && times.TryGetValue(n, out var t) ? t : null).FilmOf(sourceSim);
        }

        /// <summary>⭐ <c>CE-4059</c> P3 (§11r) — the take a play of <paramref name="request"/> reads for its first item (the open one, unsaved edits
        /// included; else the file) — what the stills plan is made from, so a still shows what Play would.</summary>
        public Loaded<Take> TakeOf(PlayRequest request)
        {
            if (request is null) throw new ArgumentNullException(nameof(request));
            return request.Reel.Items.Count == 0 ? new Loaded<Take>(null, new[] { "the reel has no items" }) : LoadTake(request, request.Reel.Items[0]);
        }

        /// <summary>⭐ CR-7 — the film second now (NaN when not playing): the source second inside the segment on screen, through <see cref="FilmTimeMap"/>.</summary>
        public double FilmTime => Phase == DirectorPhase.Playing ? FilmAt(Rel) : double.NaN;

        /// <summary>⭐ CR-7 — sim seconds per film second now: the request's speed × the shot's × the segment's (the clock holds each step for it).</summary>
        public double Rate => (_request?.Speed ?? 1d) * SourcePerFilmSecond;

        /// <summary>⭐ CR-11 — the subtitle on screen now (null: none) — what the cinema was handed this frame.</summary>
        public SubtitleFrame? SubtitleNow => _subNow;

        /// <summary>⭐ <c>CE-1304</c> P6 — the view in force now (null: no item playing yet) — what the layer override and <see cref="FilmStudio.TwoD"/> were handed.</summary>
        public ViewFrame? ViewNow => _viewNow;

        /// <summary>⭐ <c>CE-1305</c> P6 — the film graphics on screen now (their world points resolved this frame).</summary>
        public IReadOnlyList<GraphicFrame> GraphicsNow => _graphicsNow;

        /// <summary>⭐ CE-1305 — what a captured frame burns in now: the subtitle (when <paramref name="captions"/>) and the graphics — one value for the
        /// capture of a film and a still (<see cref="DirectorStills"/>).</summary>
        public FilmOverlay OverlayNow(bool captions) => new(captions ? _subNow : null, _graphicsNow);

        /// <summary>
        /// ⭐ <c>CE-4059</c> / CR-7 (§11q K3) — the segment on screen while the runner PLAYS <paramref name="scenario"/>/<paramref name="take"/> (null: another take, not
        /// playing, or a take with no segments). K and <i>update key from view</i> scope a new key to it when it is a replay (<see cref="FilmSegment.Back"/>).
        /// </summary>
        public FilmSegment? SegmentOf(string scenario, string take)
            => Phase == DirectorPhase.Playing && _request != null && _item < _request.Reel.Items.Count
               && Item.Scenario == scenario && Item.Take == take ? Segment : null;

        /// <summary>The segment playing (null: the take has none, or none plays).</summary>
        private FilmSegment? Segment => _seg >= 0 && _seg < _film.Segments.Count ? _film.Segments[_seg] : null;

        private double SourcePerFilmSecond => (_shot?.Shot.Speed ?? 1d) * (Segment?.Speed ?? 1d);

        private double FilmAt(double rel) => _film.IsIdentity ? rel : Segment is { } s ? s.FilmOf(rel) : _film.FilmEnd;

        /// <summary>⭐ CR-7 — the clock paces each step at the request × shot × segment rate.</summary>
        private void ApplyRate() { if (_clock != null && _request != null) _clock.SetSpeed(_request.Speed * SourcePerFilmSecond, _host.WallNow); }

        public void Stop()
        {
            if (!Busy) return;
            _ext?.Stop();
            if (_item < _reports.Count && _reports[_item].Status is "loading" or "playing") _reports[_item].Status = "stopped";
            EndRun();
            Phase = DirectorPhase.Stopped;
        }

        /// <summary>Ends this item (reported as stopped) and goes on to the next.</summary>
        public void Next()
        {
            if (Phase is not (DirectorPhase.Loading or DirectorPhase.Entering or DirectorPhase.Resolving or DirectorPhase.Playing)) return;
            if (_reports[_item].Status is "loading" or "playing") _reports[_item].Status = "stopped";
            FinishItem();
        }

        /// <summary>⚠ A pause between steps changes the run (§0) — reported, so a paused live show is not mistaken for the film.</summary>
        public void Pause() { if (Phase == DirectorPhase.Playing) { _paused = true; _reports[_item].Problems.Add($"paused at {Rel:0.##} s (a paused frame changes the run)"); } }

        public void Resume()
        {
            if (!_paused) return;
            _paused = false;
            _clock?.Start(_host.WallNow);
        }

        public bool Paused => _paused;

        public void SetSpeed(double speed)
        {
            if (_request == null || !(speed > 0)) return;
            _request = _request with { Speed = speed };
            if (_shot != null || Segment != null) ApplyRate();
        }

        // ── the frame ─────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ Once per rendered frame, on the main thread (after the debug jobs drain, before the map's update).</summary>
        public void Tick()
        {
            if (!Busy) return;
            Frames++;
            _stepsThisTick = 0;
            try
            {
                switch (Phase)
                {
                    case DirectorPhase.Loading: TickLoading(); break;
                    case DirectorPhase.Entering: TickEntering(); break;
                    case DirectorPhase.Resolving: TickResolving(); break;
                    case DirectorPhase.Playing: TickPlaying(); break;
                    case DirectorPhase.Encoding: TickEncoding(); break;
                    case DirectorPhase.Extension: _ext!.Tick(); break;
                    case DirectorPhase.Failing: if (_host.WallNow >= _failUntil) FinishItem(); break;   // ⭐ CE-4267
                }
            }
            catch (Exception ex) when (ex is not DirectorSteppingException)
            {
                Error = $"{ex.GetType().Name}: {ex.Message}";
                // ⭐ the report keeps the message only; the stack goes to the log so a failed run says WHERE (2026-10-23: six verify runs
                //   failed on "infinity cannot be written as JSON" with no trace to follow).
                Console.Error.WriteLine($"[Director] the run stopped on an exception:\n{ex}");
                _ext?.Stop();
                if (_item < _reports.Count) { _reports[_item].Status = "failed"; _reports[_item].Problems.Add(Error); }
                EndRun();
                Phase = DirectorPhase.Stopped;
            }
        }

        private double Rel => _host.SimTime - _t0;

        /// <summary>The film's one timeline for the sound track: this item's sim time, offset by its place in the reel.</summary>
        public double FilmSimTime => Phase == DirectorPhase.Playing ? ItemOffset(_item) + Rel : double.NaN;

        /// <summary>The reel item playing (−1 when none).</summary>
        public int CurrentItem => Busy ? _item : -1;
        private ReelItem Item => _request!.Reel.Items[_item];
        private ItemReport Report => _reports[_item];
        private string FramesDir => Path.Combine(_request!.Capture!.Dir, "frames");

        private void BeginItem(int index)
        {
            _item = index;
            _take = null; _book = null; _timeline = null; _clock = null; _probe = null; _shot = null; _inGap = true; _loadAsked = false;
            _exitedForLoad = false; _enterFrames = 0; _issued = 0; _retiredSeen = 0; _behindSince = null; _pendingCapture = null; _liveCount = 0;
            _capFrom = 0d;
            _startAt = index == 0 && _request!.Mode is DirectorMode.Live or DirectorMode.Capture ? Math.Max(0d, _request.StartAt) : 0d;
            _loopRefused = false;
            _film = FilmTimeMap.Identity; _seg = -1; _filmOver = false; _fastForwarding = false; _gapCard = false; _skippedBack.Clear();
            _seekStepDue = false;   // ⭐ CE-4127 — a step owed by the last item is not this one's
            _seekWait = _seekRebase = _seekJudge = false;   // ⭐ CE-11091
            _subs = Array.Empty<Subtitle>(); _subNow = null;
            _views = Array.Empty<ViewChange>(); _viewNow = null; _graphics = Array.Empty<FilmGraphic>(); _graphicsNow = Array.Empty<GraphicFrame>();
            _ext?.Reset();
            _recordingChecked = false; _openSettle = 0; _openWaiting = false;
            _stall.Reset();
            Phase = DirectorPhase.Loading;
            _phaseStartWall = _itemStartWall = _host.WallNow;
            Report.Status = "loading";
            var title = Item.Title ?? TakeTitleOf(_request!, Item) ?? Item.Scenario;   // ⭐ CE-4121: the opening card says the take's title, not the scenario's name
            var card = Item.ChapterCard is { } chapter ? chapter + "\n" + title : title;
            _cinema.Card(card);
            _cinema.Caption(null);
            if (_request!.Mode == DirectorMode.Capture) WriteCard(card);
        }

        /// <summary>
        /// ⭐ <c>CE-1391</c> — the item's recording, before its load: the item's own (<see cref="ReelItem.Recording"/>), else the one the play started on; opened
        /// through the ONE opener when it is not the one shown, then <see cref="OpenSettleFrames"/> frames to settle. True while it holds the load back.
        /// </summary>
        private bool TickItemRecording()
        {
            if (_openSettle > 0) { _openSettle--; return true; }
            if (_openWaiting && Recordings != null)
            {
                // ⭐ CE-11023 — an opener whose open runs through the cluster (the editor) holds the load until the replay's world is ready
                if (Recordings.OpenFailure is { } openFailed) { _openWaiting = false; Fail($"recording '{Report.Recording}' did not open: {openFailed}"); return true; }
                if (Recordings.Opening) return true;
                _openWaiting = false;
            }
            if (_recordingChecked || _request!.Mode == DirectorMode.Plan || Recordings == null) return false;
            _recordingChecked = true;
            var want = _startRecording;
            if (Item.Recording is { } named)
            {
                var (name, bad) = Hrot.Presentation.DebugApi.RecordingName.Parse(named);
                if (name is null) { Fail($"recording '{named}': {bad}"); return true; }
                want = name;
            }
            Report.Recording = Item.Recording ?? want?.Text;
            if (want == null || want.Same(Recordings.Shown)) return false;
            string? error;
            try { error = Recordings.Open(want, 0d); }
            catch (Exception ex) { error = $"{ex.GetType().Name}: {ex.Message}"; }
            if (error != null) { Fail($"recording '{Report.Recording}' did not open: {error}"); return true; }
            _openSettle = OpenSettleFrames;
            _openWaiting = true;
            return true;
        }

        private void TickLoading()
        {
            if (TickItemRecording()) return;
            if (_probe == null)
            {
                // ⛔ never a rewind as a run (R-3034): leave the last preview, then open the file again
                // ⚠ a live run can read as "in preview" (CE-4054) — never left as a preview (that is a rewind); the live load stops it
                if (_host.InPreview && !_exitedForLoad && !LiveRun) { _host.ExitPreview(); _exitedForLoad = true; return; }
                int? before = _host.EntityCount;
                if (_host is IDirectorLoadOutcome door)
                {
                    // ⭐ CE-4267 — the editor's load goes through the scenario door: ask, then wait until it WENT (or say why it cannot)
                    // ⭐ CE-6508 — the LIVE load too: its door may refuse while no cluster state has reached the editor yet (a windowed editor's first frames) — a wait, asked again
                    if (!_loadAsked || (door.LoadMayRetry && _host.WallNow - _loadAskedAt >= LoadRetrySeconds))
                    {
                        if (!_loadAsked) { _phaseStartWall = _host.WallNow; if (_request!.Mode == DirectorMode.Plan) _ext!.BeforeLoad(); }
                        _loadAsked = true; _loadAskedAt = _host.WallNow;
                        if (LiveRun) _ext!.Load(Item.Scenario);   // ⭐ a live run records (R-3053); the preview never does
                        else _host.LoadScenario(Item.Scenario);
                    }
                    if (!door.LoadWent)
                    {
                        if (door.LoadRefusal is { } why && !door.LoadMayRetry) { Fail($"the scenario '{Item.Scenario}' was not loaded: {why}"); return; }
                        if (_host.WallNow - _phaseStartWall > LoadTimeoutSeconds)
                            Fail($"the scenario '{Item.Scenario}' was not loaded within {LoadTimeoutSeconds:0} s: {door.LoadRefusal ?? "the editor did not take the load"}");
                        return;
                    }
                    _probe = new ScenarioReadyProbe(before);
                    _host.MapBuild?.Request3D();
                    _phaseStartWall = _host.WallNow;
                    return;
                }
                if (_request!.Mode == DirectorMode.Plan) _ext!.BeforeLoad();
                if (LiveRun) _ext!.Load(Item.Scenario);   // ⭐ a live run records (R-3053); the preview never does
                else _host.LoadScenario(Item.Scenario);
                _probe = new ScenarioReadyProbe(before);
                _host.MapBuild?.Request3D();   // ⭐ R-1046 — a take needs the 3-D map: ask for it now (it builds once the new terrain exists), and wait for it below
                _phaseStartWall = _host.WallNow;
                return;
            }
            double waited = _host.WallNow - _phaseStartWall;
            if (_host.MapBuild?.Failure is { } mapFailure) { Fail($"the 3-D map did not build: {mapFailure}"); return; }
            if (_host.LoadError is { } clusterError) { Fail($"the scenario did not load: the cluster is in error — {clusterError}"); return; }
            if (_probe.Observe(LiveRun ? _ext!.IsLoaded : _host.IsOperatingEdit, _host.EntityCount, waited, mapBuilt: _host.MapBuild?.IsBuilt ?? true))
            {
                Phase = DirectorPhase.Entering;
                if (!LiveRun) _host.EnterPreview(startPaused: true);
                return;
            }
            // ⭐⭐ CE-11023 — no fixed wall while the load ADVANCES (a large terrain loads for longer than any fixed limit): it fails only when nothing
            //   it reports moved for LoadStallSeconds — the load's step (the cluster's progress), the entity count or the map's build
            if (LoadStalled()) Fail($"the scenario's load made no progress for {LoadStallSeconds:0} s ({_probe.Polls} polls, count {_probe.LastCount}"
                                    + (_stall.Seen is { Length: > 0 } at ? $", at: {at}" : "") + ")");
        }

        /// <summary>⭐ CE-11023 — how long a load may report no progress at all before it fails (the old fixed wall, now measured from the last change).</summary>
        public const double LoadStallSeconds = LoadStall.Seconds;

        // ⭐ CE-11023 — the one stall rule (LoadStall; a load that advances is never failed by a fixed wall)
        private readonly LoadStall _stall = new();
        private bool _openWaiting;

        private bool LoadStalled()
            => _stall.Stalled(_host.WallNow, _host.LoadProgress, _host.EntityCount ?? -1, _host.MapBuild?.IsBuilt ?? true);

        private void TickEntering()
        {
            if (!LiveRun && !_host.InPreview) { if (++_enterFrames > 120) Fail("the preview did not start"); return; }
            if (!_host.Paused) { _host.Pause(); return; }

            if (_request!.Mode == DirectorMode.Plan)   // ⭐ CE-4061 — the extension prepares its item, then hands back the take it runs
            {
                if (_ext!.BeginItem() is { } start) StartPlan(start);
                return;
            }
            var loaded = LoadTake(_request!, Item);
            if (loaded.Value is not { } take) { Fail(string.Join("; ", loaded.Problems)); return; }
            _units.Reset();
            var invalid = TakeStore.Validate(take, _units);
            if (invalid.Count > 0) { Report.Problems.AddRange(invalid); Fail("the take names what this scenario does not have"); return; }
            _take = take;
            Report.TickHz = take.TickHz;

            var baked = take.Baked;
            bool fresh = BakeIsFresh(take);
            if (baked != null && !fresh && _request!.Mode != DirectorMode.Scout)
                Report.Problems.Add($"the baked anchors are stale (scouted at {baked.TickHz} Hz for scenario {baked.ScenarioHash}) — re-scout; cutting on live cues");
            Report.UsedBake = fresh;
            // ⭐ CE-1303 D3 — a seekable source's sim clock IS the run's (a recording of it), so a take's times mean the same there as in the editor
            _t0 = _host.CanSeek ? 0d : _host.SimTime;
            WatchLoads();
            _book = NewBook(take, fresh ? baked!.Times : null);
            _book.ObserveEvents(_units);   // ⭐ CR-5 — a recording's index already holds the run: the plan below places every event anchor it names
            // ⭐ CE-4117 (§11s-1 N2) — on a recording, the `near` cues are answered ahead of play: the coarse window from the position track, refined by seeking
            if (_host.CanSeek && _book.NearWindows(_units) is { Count: > 0 } windows)
            {
                _resolveQueue = new Queue<NearWindow>(windows); _resolveCur = null; _resolveWait = 0; _resolveReturned = false; _resolveTicks = 0;
                Phase = DirectorPhase.Resolving;
                Report.Status = "resolving";
                return;
            }
            FinishEntering();
        }

        /// <summary>⭐ CE-4117 — the rest of <see cref="TickEntering"/> (the plan, then Playing), run when the entering is done or, on a recording, when <see cref="TickResolving"/> is.</summary>
        private void FinishEntering()
        {
            var take = _take!;
            _roundsAtStart = _host.World is { } w0 ? Fdp.Toolkit.Combat.ShotLog.Peek(w0)?.Count ?? 0 : 0;
            Replan();
            Report.SkippedReplays.AddRange(_timeline!.SkippedReplays);
            _clock = new PacedClock(take.TickHz, _request!.Speed);
            // ⭐ CE-1304 P6 (§11t V4) — the view of the take's start: through the View track (a take without one: its layers read as views — the same set as before)
            _viewNow = null;
            ApplyView(Rel);
            _sound?.SetTakeSound(take.Sound);
            if (_request.Mode == DirectorMode.Capture) _chapters.Add((_frameNo, Item.Title ?? take.Title ?? Item.Scenario));   // ⭐ CE-4121: the take's title, not the scenario's name
            // ⭐ CE-1303 D5 — play from a film second: a recording is sought there (the shot, camera and layers of that moment follow from the
            //   first frame's EnterShot); a live run fast-forwards (TickPlaying)
            //   ⭐ CE-1303 P2b — CR-7 (§11o S5): through the FILM map — the segment that plays film second t, at its source second
            _seg = _film.IsIdentity ? -1 : 0;
            if (_host.CanSeek && (_startAt > 0d || !_film.IsIdentity))
            {
                if (_film.At(_startAt) is { } at) { _seg = at.Segment; _capFrom = at.Source; SeekSource(at.Source); }
                else { _seg = _film.Segments.Count - 1; _capFrom = _film.Segments[^1].To; SeekSource(_film.Segments[^1].To); }   // past the film's end: it ends at once
                _startAt = 0d;
            }
            ApplyRate();
            DirectUpcoming(Rel);
            _cinema.Card(null);
            Phase = DirectorPhase.Playing;
            Report.Status = "playing";
            _clock.Start(_host.WallNow);
        }


        // ── ⭐ CE-4117 — the near cues, refined by seeking ─────────────────────────────────────────
        private Queue<NearWindow> _resolveQueue = new();
        private NearWindow? _resolveCur;
        private int _resolveWait, _resolveTicks;
        private bool _resolveReturned;

        /// <summary>
        /// ⭐ <c>CE-4117</c> (§11s-1 N2) — per window: seek to its start, wait a tick, then each tick: the cue holds ⇒ resolve at the sim time shown; the playhead is past the window ⇒ the
        /// coarse estimate; else one step. Then the playhead goes back to the take's start and the entering finishes (plan, Playing).
        /// </summary>
        private void TickResolving()
        {
            if (_resolveWait > 0) { _resolveWait--; return; }
            if (_resolveCur is null)
            {
                if (_resolveQueue.Count == 0)
                {
                    if (!_resolveReturned) { _host.Seek(_t0); _resolveReturned = true; _resolveWait = 1; return; }
                    FinishEntering();
                    return;
                }
                _resolveCur = _resolveQueue.Dequeue(); _resolveTicks = 0;
                _host.Seek(_t0 + _resolveCur.From);
                _resolveWait = 1;   // the world shows the seek on the NEXT tick
                return;
            }
            var cur = _resolveCur;
            double rel = _host.SimTime - _t0;
            var spec = _take!.Anchors[cur.Anchor];
            if (_host.World is { } world && AnchorBook.HoldsFor(spec, world, _units, _host.BehaviourName)) { _book!.Resolve(cur.Anchor, rel); _resolveCur = null; return; }
            if (rel > cur.To + 1e-6 || ++_resolveTicks > 10 * Math.Max(1, _take.TickHz)) { _book!.Resolve(cur.Anchor, cur.Estimate); _resolveCur = null; return; }
            _host.StepBy(1f / _take.TickHz);
        }

        /// <summary>⭐ CE-4061 — the extension's item: its take (no camera, no layers, no sound — a verify run leaves the editor as it is),
        /// one step per frame from <see cref="RunStart.T0"/>.</summary>
        private void StartPlan(RunStart start)
        {
            _take = start.Take;
            Report.TickHz = start.Take.TickHz;
            _t0 = start.T0;
            WatchLoads();
            _book = NewBook(start.Take, null);
            _roundsAtStart = _host.World is { } w0 ? Fdp.Toolkit.Combat.ShotLog.Peek(w0)?.Count ?? 0 : 0;
            Replan();
            _clock = new PacedClock(start.Take.TickHz, 1d);
            Phase = DirectorPhase.Playing;
            Report.Status = "playing";
            _clock.Start(_host.WallNow);
        }

        /// <summary>⭐ CE-4121 — the take's own title (the open take, an inline one, or the file), for the opening card; null when it has none or cannot be read yet.</summary>
        private string? TakeTitleOf(PlayRequest request, ReelItem item)
        {
            try { return LoadTake(request, item).Value?.Title is { Length: > 0 } t ? t : null; }
            catch (Exception) { return null; }
        }

        private Loaded<Take> LoadTake(PlayRequest request, ReelItem item)
        {
            if (request.Inline != null && request.Inline.TryGetValue(item.Scenario + "/" + item.Take, out var inline))
                return new Loaded<Take>(inline, Array.Empty<string>());
            // ⭐ CE-1303 CR-4 (§11m D4) — the OPEN take, edits and all (a film or a capture; ⛔ never a scout, which saves what it bakes)
            if (OpenTakeFor(request, item) is { } open) return new Loaded<Take>(open, Array.Empty<string>());
            return _host.Takes.Load(item.Scenario, item.Take);
        }

        private Take? OpenTakeFor(PlayRequest request, ReelItem item)
            => request.Mode is DirectorMode.Live or DirectorMode.Capture && request.Inline?.ContainsKey(item.Scenario + "/" + item.Take) != true
                ? OpenTake?.Invoke(item.Scenario, item.Take) : null;

        private bool BakeIsFresh(Take take)
            => take.Baked is { } baked && _request!.Mode != DirectorMode.Scout
               && !baked.IsStaleFor(_host.Takes.ScenarioHash(take.Scenario), "", take.TickHz);

        /// <summary>⭐ CE-1303 D4 — at a loop wrap: the open take again, if it was edited since this pass began (its anchors' book with it).</summary>
        private void RefreshOpenTake()
        {
            if (OpenTakeFor(_request!, Item) is not { } now || ReferenceEquals(now, _take)) return;
            bool anchorsMoved = !ReferenceEquals(now.Anchors, _take!.Anchors) || !ReferenceEquals(now.Baked, _take.Baked);
            _take = now;
            if (anchorsMoved)
            {
                var previous = _book;
                _book = NewBook(now, BakeIsFresh(now) ? now.Baked!.Times : null);
                _book.ObserveEvents(_units);
                // ⭐ CE-4117 — keep what Resolving found for an UNCHANGED anchor; a changed `near` gets the coarse estimate (no seeking mid-loop)
                if (previous != null) _book.CarryOverResolved(previous);
                if (_host.CanSeek) foreach (var w in _book.NearWindows(_units)) _book.Resolve(w.Anchor, w.Estimate);
            }
            Replan();
        }

        /// <summary>
        /// ⭐ CE-1303 D5 / D6 — the source to film second <paramref name="rel"/> of this item (a seekable host only), and the stepping rule's
        /// bookkeeping rebased on it: the steps "retired" are counted from the sim clock, which a seek moves backwards or far forwards.
        /// </summary>
        private void SeekSource(double rel)
        {
            _host.Seek(_t0 + rel);
            // ⭐ CE-11091 — a source that seeks THROUGH THE CLUSTER (the editor's review) lands a few frames later: until then Rel is the OLD position, so the
            //   rebase waits (TickPlaying completes it). ⭐ A host whose seek lands at once (SeekPending false) rebases here, byte-identical to before.
            if (_host.SeekPending) { BeginSeekWait(rebaseNextFrame: true); return; }
            RebaseOnSource(true);
        }

        private void RebaseOnSource(bool nextFrame)
        {
            _issued = _retiredSeen = (long)Math.Round(Rel / _clock!.StepSeconds);
            _clock.Start(_host.WallNow);
            if (nextFrame) _nextFrameAt = Rel;   // ⭐ P2b — a capture's next frame is due HERE (a replay seeks back past it)
        }

        // ⭐ CE-11091 — a seek asked and not landed (IDirectorHost.SeekPending): the runner neither steps, frames nor judges the source until it has
        private bool _seekWait, _seekRebase, _seekRebaseNextFrame, _seekJudge;
        private double _seekWaitSince;
        private int _seekWaitFrames;

        /// <summary>How long (wall seconds) / how many frames a seek may stay pending before the item fails (the stills' wait budget).</summary>
        public const double SeekLandSeconds = 5d;
        public const int SeekLandFrames = DirectorStills.WaitFrames;

        private void BeginSeekWait(bool rebaseNextFrame)
        {
            _seekWait = true; _seekRebase = true; _seekRebaseNextFrame = rebaseNextFrame;
            _seekWaitSince = _host.WallNow; _seekWaitFrames = 0;
        }

        /// <summary>⭐ CE-11091 — true while this tick must do nothing for a seek in flight; on landing, completes the owed rebase / "did it move" judgement.</summary>
        private bool AwaitingSeek()
        {
            if (!_seekWait && !_seekJudge) return false;
            if (_host.SeekPending)
            {
                if (++_seekWaitFrames > SeekLandFrames || _host.WallNow - _seekWaitSince > SeekLandSeconds)
                {
                    _seekWait = _seekRebase = _seekJudge = false;
                    _seekStepDue = false;
                    Fail($"the source's seek did not land in {SeekLandSeconds:0} s / {SeekLandFrames} frames (at {Rel:0.###} s)");
                }
                return true;
            }
            if (_seekRebase) { _seekRebase = false; RebaseOnSource(_seekRebaseNextFrame); }
            _seekWait = false;
            if (_seekJudge)
            {
                _seekJudge = false;
                // ⭐ CE-1303 P2a — a seekable source whose step did not move it has ENDED (judged here once the step's seek has landed)
                if (Rel <= _seekStepFrom + 1e-9)
                {
                    Report.Problems.Add($"the source ends at {_seekStepFrom:0.###} s, before the take does ({_timeline!.End:0.###} s)");
                    FinishItem();
                    return true;
                }
            }
            return false;
        }

        private void Replan()
        {
            Func<string, double?> anchors = a => _book!.TimeOf(a);
            _timeline = TakeTimeline.Plan(_take!, anchors, Item.From, Item.To);
            _keys = CameraKeys.Played(_take!, _timeline);
            // ⭐ CE-1303 P2b — CR-7: the film's segments play on a film or a capture; ⛔ a scout and an extension's run see the whole source
            _film = _request!.Mode is DirectorMode.Live or DirectorMode.Capture ? FilmTimeMap.Of(_take!, anchors) : FilmTimeMap.Identity;
            if (_seg >= _film.Segments.Count) _seg = _film.Segments.Count - 1;
            if (!_film.IsIdentity && _seg < 0 && Phase == DirectorPhase.Playing) _seg = 0;
            _subs = TakeSubtitles.Of(_take!, _timeline);   // ⭐ CR-11
            _views = TakeViews.Of(_take!, _timeline);      // ⭐ CE-1304 P6 (§11t V2)
            _graphics = _take!.Graphics;                   // ⭐ CE-1305 P6 (§11t G2)
            Report.Unresolved.Clear();
            Report.Unresolved.AddRange(_timeline.Unresolved);
            Report.Unresolved.AddRange(_film.Unresolved);
            NameStateCuesThatAwaitPlay();
        }

        /// <summary>
        /// ⭐ <c>CE-4117</c> (§11s-1 N5) — on a recording, a STATE cue the plan hangs something on (<c>task side health embark gesture</c>; <c>near</c> is answered ahead, event cues by the index)
        /// that is not seen yet is observed only as the playhead passes it: say so, so the agent knows why its cut has no time. Once per anchor.
        /// </summary>
        private void NameStateCuesThatAwaitPlay()
        {
            if (!_host.CanSeek || _take is null || _book is null) return;
            var referenced = new HashSet<string>(StringComparer.Ordinal);
            void Note(AtExpr? at) { if (at?.Anchor is { } a) referenced.Add(a); }
            foreach (var k in _take.Keys) Note(k.At);
            foreach (var sh in _take.Shots) Note(sh.At);
            foreach (var g in _take.Segments) { Note(g.From); Note(g.To); }
            Note(_take.EndAt);
            foreach (var name in referenced)
            {
                if (!_take.Anchors.TryGetValue(name, out var spec) || spec.On == "near" || EventAnchors.IsEventCue(spec.On) || _book.Live.ContainsKey(name) || _book.IndexAnswers(name)) continue;   // N6: a recording whose index has the lane answers it ahead
                string line = $"{name}: awaits play (a state cue — observed as the playhead passes)";
                if (!Report.Unresolved.Contains(line)) Report.Unresolved.Add(line);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1303</c> P2b — CR-7 (docs/DESIGN_Director_Timeline_Editor.md §11o S3 / S4): at the end of the segment on screen, the next one. A seekable source
        /// SEEKS to its start — a skip forward or an instant replay back; a live one cannot rewind (R-3034): a segment that would go back is skipped and said
        /// once, a gap forward is stepped through (the fast-forward of <see cref="TickPlaying"/>). Past the last segment the film is over.
        /// </summary>
        private void AdvanceSegments(ref double rel)
        {
            double step = _clock!.StepSeconds;   // a source within one step of a segment's start is AT it (a step can overshoot an end)
            while (Segment is { } seg && rel >= seg.To - 1e-9)
            {
                int next = _seg + 1;
                for (; next < _film.Segments.Count && !_host.CanSeek && _film.Segments[next].From < rel - step - 1e-9; next++)
                    if (_skippedBack.Add(_film.Segments[next].Number))
                        Report.Problems.Add($"segment {_film.Segments[next].Number} goes back to {_film.Segments[next].From:0.###} s: a live run cannot replay (R-3034) — skipped");
                if (next >= _film.Segments.Count) { _filmOver = true; return; }
                var n = _film.Segments[next];
                _seg = next;
                if (_host.CanSeek && Math.Abs(n.From - rel) > step + 1e-9) { SeekSource(n.From); if (_seekWait) return; rel = Rel; }   // a cut: forward over a gap, or back (a replay)
                ApplyRate();
            }
        }

        // ⭐ CE-6655 (DESIGN_Scenario_Regression §3) — a mid-run world load (a training course's CommitLoad) resets the sim clock; the run's time stays
        //   monotonic: once the host has counted the load, the first frame whose clock is below the highest seen moves t0 back by the drop. A review's jump
        //   back counts no load, so it is left to the verifier's own clamp (CE-6513). Non-seeking hosts only (a recording's times are the source's own).
        private long _loadsSeen;
        private bool _loadPending;
        private double _highSim;

        private void WatchLoads()
        {
            _loadsSeen = _host.WorldLoads;
            _loadPending = false;
            _highSim = _host.SimTime;
        }

        private void RebaseAfterLoad()
        {
            if (_host.CanSeek) return;
            double sim = _host.SimTime;
            long loads = _host.WorldLoads;
            if (loads != _loadsSeen) { _loadsSeen = loads; _loadPending = true; }
            if (_loadPending && sim < _highSim - 1e-9)
            {
                double shift = _highSim - sim;
                _t0 -= shift;
                _ext?.ClockRebased(shift);
                _loadPending = false;
                _highSim = sim;
            }
            else if (sim > _highSim)
            {
                if (_loadPending && sim > _highSim + 1d) _loadPending = false;   // the load went FORWARD: nothing to shift
                _highSim = sim;
            }
        }

        private void TickPlaying()
        {
            RebaseAfterLoad();
            if (AwaitingSeek()) return;   // ⭐ CE-11091 — no step, no frame, no judgement while a seek is in flight
            // ⭐ CE-4127 — on a SEEKING host the step of the last frame is taken HERE, at the start of the next one: a recording moves at once
            //   when stepped, and the map draws AFTER this tick — stepped at the end, every picture showed the world one step past the moment its
            //   camera, subtitle and graphics were framed for (the body jumped against an over-the-shoulder camera whenever the step crossed one of
            //   the recording's ~18 Hz states). A live run steps a frame later by itself, so it keeps the end-of-tick step.
            if (_seekStepDue)
            {
                _seekStepDue = false;
                StepOnce(_seekStepPaced);
                if (_host.SeekPending) { _seekWait = _seekJudge = true; _seekWaitSince = _host.WallNow; _seekWaitFrames = 0; return; }   // ⭐ CE-11091 — judged on landing
                // ⭐ CE-1303 P2a — a seekable source that did not move has ENDED (a take longer than its recording): the item ends there, said in
                //   the report — ⛔ not a run that waits forever on a clock that cannot advance
                if (Rel <= _seekStepFrom + 1e-9)
                {
                    Report.Problems.Add($"the source ends at {_seekStepFrom:0.###} s, before the take does ({_timeline!.End:0.###} s)");
                    FinishItem();
                    return;
                }
            }
            var mode = _request!.Mode;
            double rel = Rel;

            // ⭐ CE-1303 P2b — CR-7: the segment on screen ended ⇒ the next one (a seek, a skipped replay on live, or the film's end)
            if (!_film.IsIdentity)
            {
                AdvanceSegments(ref rel);
                if (_seekWait) return;   // ⭐ CE-11091 — the cut's seek has not landed
                if (_filmOver) { FinishItem(); return; }
            }

            // ⭐ CE-1303 D6 — loop the shot: past its end, back to its start (the take read again — D4); ⛔ a live run never rewinds (R-3034)
            //   ⭐ P2b (§11o S6) — within the segment on screen: a replay's loop stays in the replay
            if (LoopShot && mode == DirectorMode.Live && _shot != null && rel >= Math.Min(_shot.End, Segment?.To ?? double.PositiveInfinity) - 1e-6)
            {
                if (_host.CanSeek)
                {
                    int number = _shot.Number;
                    RefreshOpenTake();
                    var again = _timeline!.Shots.FirstOrDefault(s => s.Number == number) ?? _timeline.At(_shot.Start) ?? _shot;
                    SeekSource(Math.Max(again.Start, Segment?.From ?? double.NegativeInfinity));
                    if (_seekWait) return;   // ⭐ CE-11091
                    rel = Rel;
                }
                else if (!_loopRefused)
                {
                    _loopRefused = true;
                    Report.Problems.Add("Loop shot needs a source that seeks (a recording): a live run plays on (R-3034)");
                }
            }
            // ⭐ CE-1303 D5 — a live run fast-forwards to the film second it plays from; ⭐ P2b (§11o S3) — and through a gap between two segments
            //   (it cannot seek): one step a frame, no hold, no capture; once over, real time from here
            bool inGap = Segment is { } playing && rel < playing.From - 1e-9;
            bool fastForward = (_startAt > 0d && FilmAt(rel) + 1e-9 < _startAt) || inGap;
            if (_startAt > 0d && !(FilmAt(rel) + 1e-9 < _startAt)) _startAt = 0d;
            if (!fastForward && (_fastForwarding || _startAt > 0d)) { _clock!.Start(_host.WallNow); _nextFrameAt = Math.Max(_nextFrameAt, rel); }
            _fastForwarding = fastForward;
            if (inGap != _gapCard) { _gapCard = inGap; if (!inGap) _cinema.Card(null); }
            if (inGap) _cinema.Card($"fast-forward +{Segment!.From - rel:0} s");   // TE-7's card (drawn in the cinema only)

            // ⭐ the master takes a step a frame after it is asked (one is in flight); with TWO outstanding it would take both at once
            long retired = (long)Math.Round(rel / _clock!.StepSeconds);
            Report.MaxRetiredInAFrame = Math.Max(Report.MaxRetiredInAFrame, (int)(retired - _retiredSeen));
            _retiredSeen = retired;
            bool masterBehind = _issued - retired >= 2;

            _book!.Observe(_host.World!, _units, rel);
            bool plan = mode == DirectorMode.Plan;
            if (plan) _ext!.OnFrame(rel);
            if (_book.Live.Count != _liveCount)
            {
                _liveCount = _book.Live.Count;
                if (_timeline!.Unresolved.Count > 0 || mode == DirectorMode.Scout) Replan();
            }

            if (Finished(rel)) { FinishItem(); return; }
            if (plan && _ext!.HoldsStep(rel, retired, _issued)) return;   // ⭐ CE-4061 — the extension holds the step (the H5 review takes over)

            var shot = _timeline!.At(rel);
            if (!ReferenceEquals(shot, _shot) || (shot == null) != _inGap) EnterShot(shot);
            ApplyView(rel);   // ⭐ CE-1304 P6 (§11t V4) — the view of this source second (applied only when it changes)
            DirectUpcoming(rel);
            // ⭐ CE-1303 P2b — CR-11 (§11o S9): the subtitle of this source second, to the cinema every frame (its text is also what a capture burns in)
            _subNow = TakeSubtitles.At(_subs, a => _book!.TimeOf(a), rel);
            _cinema.Subtitle(_subNow);
            FilmStudio.Caption = _subNow;   // ⭐ CE-11035 (R-11015, §3.4) — the same subtitle, for a live client (the suggested camera's caption)
            // ⭐ CE-1305 P6 (§11t G2) — the film graphics of this source second, their units read now: to the map's screen pass every frame (a capture burns the same in)
            if (mode != DirectorMode.Plan)
            {
                _graphicsNow = FilmGraphics.At(_graphics, a => _book!.TimeOf(a), rel, _units);
                FilmStudio.Graphics = _graphicsNow;
            }
            if (!_film.IsIdentity) FilmStudio.Fade = Math.Max(FilmStudio.Fade, _film.GapFade(FilmAt(rel)));   // ⭐ CR-7 S3 — a dip gap's black
            // ⭐ CE-1305 TE-11 (§11v A2) — the scene is heard at the film's rate: request × shot × segment; paused silent; a fast-forward far past 2×
            if (!plan) _sound?.SetRate(_paused ? 0d : fastForward ? double.PositiveInfinity : Rate);

            if (_paused) { _behindSince = null; return; }
            if (masterBehind)
            {
                Report.WaitFrames++;
                if (StepsStalled(retired))   // ⭐ CE-6686 — a master that never takes the asked steps fails the item by name, never a hang
                    Fail($"the master took no step for {StepStallSeconds:0} s: {_issued} steps asked, {retired} taken, sim time {rel:0.###} s");
                return;
            }
            _behindSince = null;

            // a film frame is paced in a shot — ⭐ P2b: and anywhere inside a segment of a take that has them
            bool paced = !fastForward && (shot != null || Segment != null);
            if (fastForward) { }   // ⭐ CE-1303 D5 — no hold, no capture: one step per frame, as fast as frames come
            else if (mode == DirectorMode.Capture)
            {
                if (_jobBegin is { IsCompleted: false }) { Report.WaitFrames++; return; }   // ⭐ CE-11018 — the frame source is warming up for the job
                if (_jobBegin is { IsFaulted: true } refused) throw new InvalidOperationException("the frame source refused the job: " + refused.Exception!.GetBaseException().Message);
                if (_pendingCapture is { IsCompleted: false }) { Report.LateFrames++; return; }   // the map has not served it yet: hold
                if (_pendingCapture is { IsFaulted: true } faulted) throw new InvalidOperationException("capture failed: " + faulted.Exception!.GetBaseException().Message);
                if (shot != null && rel >= _nextFrameAt - 1e-6) Capture(shot, rel);
            }
            else if (mode == DirectorMode.Live && paced)
            {
                _host.Hold(_clock!.HoldFor(_host.WallNow));
            }
            if (plan) _ext!.BeforeStep(rel);   // ⭐ CE-4061 — e.g. R1's checkpoint, an action due on this exact step
            if (_host.CanSeek) { _seekStepDue = true; _seekStepPaced = paced; _seekStepFrom = rel; }   // ⭐ CE-4127 — taken at the next tick's start, after this frame is drawn
            else StepOnce(paced);
        }

        /// <summary>⭐ CE-6686 (DESIGN_Scenario_Regression §24) — how long (wall seconds) asked steps may stay untaken, with none retired, before the item fails.</summary>
        public const double StepStallSeconds = 60d;
        private double? _behindSince;
        private long _behindRetired;

        private bool StepsStalled(long retired)
        {
            if (_behindSince is not { } since || retired != _behindRetired) { _behindSince = _host.WallNow; _behindRetired = retired; return false; }
            return _host.WallNow - since >= StepStallSeconds;
        }

        /// <summary>⭐ <c>CE-4127</c> — a seeking host's step of this frame, owed to the next tick (taken there, before anything is framed).</summary>
        private bool _seekStepDue, _seekStepPaced;
        private double _seekStepFrom;

        /// <summary>The ONE place a step is taken. ⛔ A second in the same frame is a defect of the director, not of the run.</summary>
        private void StepOnce(bool paced)
        {
            if (++_stepsThisTick > 1) throw new DirectorSteppingException($"two steps in one frame (frame {Frames})");
            _issued++;
            _host.StepBy(_clock!.StepSeconds);
            if (paced && _request!.Mode == DirectorMode.Live) _clock.Stepped(_host.WallNow);
            Report.Steps++;
            Report.MaxStepsInAFrame = Math.Max(Report.MaxStepsInAFrame, _stepsThisTick);
        }

        /// <summary>How long a take waits, past its last placed shot, for a beat it has not seen (then the beat is reported missing).</summary>
        public const double UnseenGraceSeconds = 30d;

        private bool Finished(double rel)
        {
            double cap = _take!.EndAt is { IsFixed: true } end ? end.Offset : _capFrom + CapSeconds;
            if (_request!.Mode == DirectorMode.Plan) return rel >= cap - 1e-9;
            if (rel >= cap) return true;
            if (_request!.Mode == DirectorMode.Scout) return !_book!.Unseen.Any() && rel >= _timeline!.End;
            if (!_film.IsIdentity) return _filmOver;   // ⭐ CE-1303 P2b — CR-7: the segments ARE the film (it ends after the last one, or at the cap)
            if (_timeline!.Unresolved.Count > 0) return rel >= _timeline.End + UnseenGraceSeconds;
            // ⭐ CE-1304 CR-5 (§11s D4) — a live index publishes at most every quarter second: an event anchor it has not shown yet is not judged missing
            //   until it has caught up with the run (or IndexGraceSeconds past the end)
            return rel >= _timeline.End - 1e-6 && !(rel < _timeline.End + IndexGraceSeconds && _book!.AwaitsIndex(rel));
        }

        /// <summary>⭐ CR-5 — how long past its end a live take plays on while the live index catches up with an event anchor not seen yet.</summary>
        public const double IndexGraceSeconds = 1d;

        /// <summary>
        /// ⭐ <c>CE-1376</c> — the rounds fired since the take began: counted on the run's INDEX (<see cref="AnchorBook.RoundsUntil"/>), which a recording has and the
        /// live run publishes, so both report the same figure. ⚠ A LIVE index lags the run by up to a quarter second of wall time; until it covers the cut the
        /// world's own <c>ShotLog</c> (exact, but a side store a recording never carries) gives the figure — the one place the director still names it.
        /// </summary>
        private long RoundsFired(Fdp.Core.EntityRepository world)
            => _book?.RoundsUntil(Rel) ?? (Fdp.Toolkit.Combat.ShotLog.Peek(world)?.Count ?? 0) - _roundsAtStart;

        private void EnterShot(TimelineShot? shot)
        {
            _shot = shot;
            _inGap = shot == null;
            var take = _take!;
            if (shot == null) return;   // ⭐ CE-1303 P2b — the caption is the subtitle of each frame now (TakeSubtitles: a gap has none)
            var s = shot.Shot;
            if (_host.World is { } world)
                Report.Cuts.Add(CutSnapshot.Of(world, shot.Number, Rel, RoundsFired(world)));
            // ⭐ CE-1304 P6 (§11t V2) — a shot's layers are no longer applied here: TakeViews reads them as view items at the shot's start (ApplyView)
            _sound?.SetTakeSound(s.Sound ?? take.Sound);
            ApplyRate();   // ⭐ P2b — request × shot × segment
            _nextFrameAt = Math.Max(shot.Start, Rel);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1304</c> P6 (docs/DESIGN_Director_Timeline_Editor.md §11t V4) — the view of SOURCE second <paramref name="rel"/> (<see cref="TakeViews.At"/>), handed on only
        /// when it changes: its layer set to the ONE <see cref="ILayerOverride"/> (R-4060 — the same call a take's and a shot's layers always made), its map to the film's
        /// mailbox (<see cref="FilmStudio.TwoD"/>, which the map on screen honours while it holds the film camera — <see cref="FilmCaptureLayer"/>).
        /// </summary>
        private void ApplyView(double rel)
        {
            // ⛔ an extension's run (verify) leaves the editor's layers and map as they are (CE-4061, StartPlan) — a verify take with no shots never touched them
            if (_request?.Mode == DirectorMode.Plan) return;
            var view = TakeViews.At(_views, a => _book?.TimeOf(a), rel);
            if (view.Same(_viewNow)) return;
            _viewNow = view;
            _layers.Apply(view.Layers.On, view.Layers.Off);
            FilmStudio.TwoD = view.TwoD;
        }

        /// <summary>
        /// Holds the camera of this moment — in a gap, the NEXT shot at its start, so the camera is there when it begins. ⭐ <c>T4</c> (TE-2, TE-6):
        /// the camera is what <see cref="TakeTimeline.ProgramAt"/> says over the take's KEYS (<see cref="CameraKeys.Played"/> — its own, else its shots
        /// read as keys where the layout put them), and the dip's black is the same frame's fade; the shots here only gate WHEN the film runs (captions, layers, speed).
        /// </summary>
        private CameraKey? _cutKey;   // ⭐ Seats H4 — the key on screen, to tell a cut

        /// <summary>The program frame of this moment (in a gap, of the next shot's start) and the moment it was taken at; null when nothing is to be shown.</summary>
        private ProgramFrame? FrameAt(double rel, out double at, out IReadOnlyList<CameraKey> keys)
        {
            at = rel; keys = Array.Empty<CameraKey>();
            var inShot = _timeline!.At(rel);
            var target = inShot ?? _timeline.Next(rel);
            if (target == null) return null;
            Func<string, double?> anchors = a => _book!.TimeOf(a);
            at = inShot != null ? rel : target.Start;
            // ⭐ CE-4059 / CR-7 (§11q K1) — the keys of the segment on screen: the unscoped ones, and its own from its first on (none playing: unscoped only)
            keys = CameraKeys.OnScreenIn(_keys, Segment?.Id, anchors);
            return TakeTimeline.ProgramAt(keys, anchors, at);
        }

        private void DirectUpcoming(double rel)
        {
            if (_timeline!.At(rel) == null && _timeline.Next(rel) == null) return;
            var frame = FrameAt(rel, out var at, out var keys);
            Func<string, double?> anchors = a => _book!.TimeOf(a);
            if (frame != null && !ReferenceEquals(frame.Key, _cutKey)) { _cutKey = frame.Key; FilmStudio.NextCut(); }   // ⭐ Seats H4 — a new key on screen is the director's next shot
            if (frame != null && ShotEvaluator.Evaluate(frame, _units) is { } fs) { FilmStudio.Direct(fs); FilmStudio.ShotName = Segment?.Id; }   // ⭐ CE-11006 (RR-6) — its name
            FilmStudio.Fade = (at == rel ? frame : TakeTimeline.ProgramAt(keys, anchors, rel))?.Fade ?? 0f;   // the black is of NOW, the camera may be the next shot's
        }

        /// <summary>
        /// ⭐ CE-11093 — why the camera of THIS moment cannot be placed: the key is there (<c>ProgramAt</c> has a frame) but the shown world cannot give
        /// it a position (a unit absent / without a position). Null when it can, or there is no key. Built on failure only; a still asks it at Settle.
        /// </summary>
        public string? WhyCameraUnplaced()
        {
            if (_timeline == null || _book == null || Phase != DirectorPhase.Playing) return null;
            var frame = FrameAt(Rel, out _, out _);
            if (frame == null) return null;
            ShotEvaluator.Evaluate(frame, _units, out var why);
            return why;
        }

        private void Capture(TimelineShot shot, double rel)
        {
            var c = _request!.Capture!;
            var path = Path.Combine(FramesDir, $"{_frameNo:D6}.png");
            // ⭐ CE-1303 P2b / CE-1370 — the subtitle on screen, with its position and fade; ⭐ CE-1305 — and the film graphics (always: they are the film's content)
            var ctx = FrameContext();
            _pendingCapture = _sink!.Frame(path, c.Width, c.Height, c.Supersample, OverlayNow(c.BurnCaptions), ctx);
            _manifest.Add((_frameNo, _item, shot.Number, rel));
            _frameNo++;
            Report.Frames++;
            double speed = SourcePerFilmSecond;   // ⭐ P2b — the shot's speed × the segment's
            double perFrame = speed / c.Fps;
            _nextFrameAt += perFrame;
            // ⭐ slow motion past one frame per step: the same picture again (a step cannot be split)
            while (_nextFrameAt <= rel + _clock!.StepSeconds - 1e-6 && speed * _take!.TickHz < c.Fps)
            {
                var dup = Path.Combine(FramesDir, $"{_frameNo:D6}.png");
                var src = path;
                var copied = _pendingCapture.ContinueWith(t => { if (t.IsFaulted) t.GetAwaiter().GetResult(); File.Copy(src, dup, overwrite: true); }, TaskScheduler.Default);
                _pendingCapture = Task.WhenAll(copied, _sink.Advance(Hrot.Common.Infrastructure.FilmFrameKind.Repeat, ctx.At(_frameNo)));   // ⭐ CE-11018 — the frame index reaches a linked client too
                _manifest.Add((_frameNo, _item, shot.Number, rel));
                _frameNo++;
                Report.Frames++;
                _nextFrameAt += perFrame;
            }
        }

        private void WriteCard(string text)
        {
            var c = _request!.Capture!;
            int n = Math.Max(1, (int)Math.Round(_request.Reel.GapSeconds * c.Fps));
            var first = Path.Combine(FramesDir, $"{_frameNo:D6}.png");
            var task = _sink!.Card(first, c.Width, c.Height, text);
            // ⭐ CE-11018 (D-4) — the card is the map's picture; a linked client gets a Silence frame for each card frame (its track stays frame for frame)
            var ctx = FrameContext();
            for (int i = 0; i < n; i++) task = Task.WhenAll(task, _sink.Advance(Hrot.Common.Infrastructure.FilmFrameKind.Silence, ctx.At(_frameNo + i)));
            for (int i = 1; i < n; i++)
            {
                var dup = Path.Combine(FramesDir, $"{_frameNo + i:D6}.png");
                task = task.ContinueWith(_ => File.Copy(first, dup, overwrite: true), TaskScheduler.Default);
            }
            for (int i = 0; i < n; i++) _manifest.Add((_frameNo + i, _item, 0, 0d));
            _frameNo += n;
            _pendingCapture = task;
        }

        private void Fail(string why)
        {
            Report.Status = "failed";
            Report.Problems.Add(why);
            // ⭐ CE-4267 — a take that cannot play SAYS WHY on screen before the next one (Live): the reason used to live only in the report while the
            //   next title replaced the card in the same frame — the user saw "a title on black, then the next title"
            if (_request!.Mode == DirectorMode.Live)
            {
                var title = Item.Title ?? TakeTitleOf(_request, Item) ?? Item.Scenario;
                _cinema.Card(title + "\n\ncannot play: " + why);
                _failUntil = _host.WallNow + FailCardSeconds;
                Phase = DirectorPhase.Failing;
                return;
            }
            FinishItem();
        }

        private void FinishItem()
        {
            var r = Report;
            if (_book != null)
            {
                foreach (var (k, v) in _book.Live) r.Found[k] = v;
                r.Missing.AddRange(_book.Unseen.Where(k => !r.Missing.Contains(k)));
                foreach (var m in _book.Mismatches(double.PositiveInfinity)) r.Mismatches.Add(m.ToString());   // the run is over: unseen = not seen
            }
            if (_clock != null) { r.RealtimeFactor = _clock.RealtimeFactor; r.LateFrames += _clock.LateFrames; }
            r.SimEnd = _take != null ? Rel : 0d;
            r.WallSeconds = _host.WallNow - _itemStartWall;
            // ⭐ CE-4061 — the extension judges its item; it may take the end over (its own phases, then EndItem)
            if (_request!.Mode == DirectorMode.Plan && r.Status == "playing" && _ext!.Finish(r)) return;
            EndItem();
        }

        /// <summary>The item is over (judged): release what it held, then the next item, the movie, or the end.</summary>
        private void EndItem()
        {
            var r = Report;
            if (r.Status == "playing") r.Status = r.Missing.Count > 0 ? "beat-missing" : "ok";
            if (_request!.Mode == DirectorMode.Scout && _request.Bake && _take != null && _request.Inline?.ContainsKey(Item.Scenario + "/" + Item.Take) != true) Bake(r);

            FilmStudio.Release();
            _layers.Clear();
            _cinema.Caption(null);
            if (_host.InPreview && !LiveRun) _host.ExitPreview();   // ⚠ a live run may read as "in preview" (CE-4054) — it is stopped, not left

            int next = _item + 1;
            if (next >= _request.Reel.Items.Count && _request.Loop && _request.Mode == DirectorMode.Live) next = 0;
            if (next < _request.Reel.Items.Count)
            {
                if (next == 0) foreach (var it in _reports) it.Status = "pending";
                BeginItem(next);
                return;
            }
            if (_request.Mode == DirectorMode.Capture && _request.Capture!.Encode)
            {
                Phase = DirectorPhase.Encoding;
                _cinema.Card("encoding the movie…");
                _encoding = StartEncoding();
                return;
            }
            EndJob(Hrot.Common.Infrastructure.FilmJobOutcome.Ok);   // ⭐ CE-11018 — a capture with no encode ends OK here
            EndRun();
            Phase = DirectorPhase.Done;
        }

        /// <summary>⭐ B7 — the scout's run becomes the take's baked anchors (its step rate, the scenario's hash), saved to the take's file.</summary>
        private void Bake(ItemReport r)
        {
            var take = _take!;
            var baked = new BakedAnchors
            {
                Times = new Dictionary<string, double>(r.Found, StringComparer.Ordinal),
                TickHz = take.TickHz,
                ScenarioHash = _host.Takes.ScenarioHash(take.Scenario),
                BuildSha = BuildSha(),
                Missing = r.Missing.ToList(),
            };
            if (take.Baked != null && take.Baked.TickHz == take.TickHz)
                foreach (var (k, v) in take.Baked.Times)
                    if (r.Found.TryGetValue(k, out var now) && Math.Abs(now - v) > AnchorBook.Tolerance
                        && take.Baked.ScenarioHash == baked.ScenarioHash)
                        r.Mismatches.Add($"{k}: this scout {now:0.###} s, the last {v:0.###} s (a determinism finding — R-3038)");
            _host.Takes.Save(take with { Baked = baked });
        }

        private static string BuildSha() =>
            EnvVars.Read(EnvVars.HrotBuildSha)
            ?? typeof(DirectorRunner).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                   .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "";

        private void TickEncoding()
        {
            if (_encoding is not { IsCompleted: true } done) return;
            if (done.IsFaulted) Error = "encoding failed: " + done.Exception!.GetBaseException().Message;
            else if (done.Result is { } err) Error = err;
            else MoviePath = _movieAsked;   // ⭐ CE-11068 — the movie is named only when it was written
            EndRun();
            Phase = DirectorPhase.Done;
        }

        /// <summary>⭐ B8 (§4a, D-15) — ONE movie of the whole reel: the frames numbered across items, a chapter per item, the sound track.</summary>
        private Task<string?> StartEncoding()
        {
            var c = _request!.Capture!;
            var movie = Path.GetFullPath(c.Movie ?? Path.Combine(c.Dir, (_request.Reel.Name.Replace('/', '-')) + ".mp4"));
            _movieAsked = movie;   // ⭐ CE-11068 — MoviePath is set only once the encode WROTE it (TickEncoding)
            var frames = FramesDir;
            var dir = c.Dir;
            var manifest = new JsonArray(_manifest.Select(m => (JsonNode?)new JsonObject
            {
                ["frame"] = m.Frame, ["item"] = m.Item, ["shot"] = m.Shot, ["simTime"] = Math.Round(m.SimTime, 4),
            }).ToArray());
            File.WriteAllText(Path.Combine(dir, "manifest.json"), new JsonObject
            {
                ["reel"] = _request.Reel.Name, ["fps"] = c.Fps, ["frames"] = _frameNo, ["items"] = new JsonArray(_reports.Select(r => (JsonNode?)r.ToJson()).ToArray()),
                ["map"] = manifest,
            }.ToJsonString(Fdp.Core.Serialization.FdpJsonOptionsRegistry.Indented));
            var meta = new System.Text.StringBuilder(";FFMETADATA1\ntitle=" + (_request.Reel.Title ?? _request.Reel.Name) + "\n");
            for (int i = 0; i < _chapters.Count; i++)
            {
                long start = _chapters[i].FirstFrame * 1000L / c.Fps;
                long end = (i + 1 < _chapters.Count ? _chapters[i + 1].FirstFrame : _frameNo) * 1000L / c.Fps;
                meta.Append($"[CHAPTER]\nTIMEBASE=1/1000\nSTART={start}\nEND={end}\ntitle={_chapters[i].Title}\n");
            }
            var metaPath = Path.Combine(dir, "chapters.txt");
            File.WriteAllText(metaPath, meta.ToString());
            string? wav = Path.Combine(dir, "sound.wav");
            var simTimes = _manifest.OrderBy(m => m.Frame).Select(m => m.Shot == 0 ? double.NaN : m.SimTime + ItemOffset(m.Item)).ToList();
            // ⭐ CE-11021 — the soundtrack is the linked client's: HROT's own is not made. ⭐ CE-11068 (unreal-ig H-8) — only when the client FILMED the job: a job whose frames
            //   went to HROT's map (frames: map, or no client could film) has no client track, so it takes HROT's own sound instead of failing
            bool clientSound = c.Sound == Hrot.Common.Infrastructure.FilmSound.Client && _sink?.FilmsOnClient == true;
            if (clientSound || _sound == null || !_sound.EndLog(wav, simTimes, c.Fps)) wav = null;
            int fps = c.Fps, frameCount = _frameNo;
            var pending = _pendingCapture ?? Task.CompletedTask;
            // ⭐ CE-11018 — the job ends OK: the frame source hands back its track (the linked client's), and the encode waits for it
            var ended = EndJob(Hrot.Common.Infrastructure.FilmJobOutcome.Ok);
            pending = Task.WhenAll(pending, ended);
            return pending.ContinueWith(_ =>
            {
                if (clientSound)
                {
                    // ⭐ CE-11021 — mux the client's track, after checking it covers the film
                    if (ClientTrack is not { } track) return "the job asked for the client's sound (sound: client) but the linked client returned no track";
                    if (CheckTrack(track, frameCount, fps) is { } miss) return miss;
                    wav = track.Path;
                }

                return Encoder(frames, fps, metaPath, wav, movie);
            }, TaskScheduler.Default);
        }

        /// <summary>⭐ CE-11021 — how far the client's track total may be from <c>round(frames x SampleRate / Fps)</c>: one mixer buffer (measured by the gateway: 71 552 against 72 000).</summary>
        public const long TrackSampleTolerance = 1024;

        /// <summary>⭐ CE-11021 — null when <paramref name="track"/> covers <paramref name="frames"/> film frames at <paramref name="fps"/> within <see cref="TrackSampleTolerance"/>; else the failure reason with both numbers.</summary>
        internal static string? CheckTrack(Hrot.Common.Infrastructure.FilmTrack track, int frames, int fps)
        {
            long expected = (long)Math.Round(frames * (double)track.SampleRate / fps, MidpointRounding.AwayFromZero);
            return Math.Abs(track.Samples - expected) <= TrackSampleTolerance ? null
                : $"the client's sound track has {track.Samples} samples, the film's {frames} frames at {fps} fps need {expected} at {track.SampleRate} Hz (the tolerance is {TrackSampleTolerance})";
        }

        /// <summary>The movie encoder (ffmpeg); a rail swaps it for one that records its inputs.</summary>
        internal Func<string, int, string, string?, string, string?> Encoder { get; set; } = Ffmpeg.Encode;

        /// <summary>Items restart at sim time 0; the sound track needs one timeline, so each item is offset far apart.</summary>
        internal static double ItemOffset(int item) => item * 100_000d;

        /// <summary>⭐ CE-11018 — the context of film frame <see cref="_frameNo"/>: the job, its index, the film rate, the steps so far, the take's layers.</summary>
        private FilmFrameContext FrameContext() => ContextFor(_job?.JobId ?? Guid.Empty, _frameNo, _landedBase);

        /// <summary>⭐ CE-11018 — a frame context of THIS moment of the run for job <paramref name="jobId"/>'s frame <paramref name="index"/> (the stills' frames too).</summary>
        internal FilmFrameContext ContextFor(Guid jobId, int index, long landedBase = 0, bool still = false)
        {
            var layers = _viewNow?.Layers ?? LayerChange.None;
            // ⭐ CE-11094 — a host whose seeks the gateway sees as epochs: the frame owns the seeks LANDED since the job began (the gateway counts jumps only while its job is active, from 0);
            //   every other host keeps today's values: a film its issued steps, a still none (CE-11090 ST-3 — a live still owns no step)
            long step = _host.LandedSeeks is { } landed ? landed - landedBase : still ? 0 : _issued;
            return new FilmFrameContext(jobId, index, SourcePerFilmSecond, step, layers.On, layers.Off);
        }

        /// <summary>⭐ CE-11094 — the host's landed-seek count now (0 for a host that has none): a job's baseline.</summary>
        internal long LandedNow => _host.LandedSeeks ?? 0;

        /// <summary>⭐ CE-11018 — ends the job ONCE (later calls do nothing); the task completes with the frame source's track, kept in <see cref="ClientTrack"/>.</summary>
        private Task EndJob(Hrot.Common.Infrastructure.FilmJobOutcome outcome)
        {
            if (_job is not { } job || _sink == null) return Task.CompletedTask;
            _job = null;
            _jobBegin = null;
            return _sink.End(job, outcome).ContinueWith(t => { if (t.IsCompletedSuccessfully) ClientTrack = t.Result; }, TaskScheduler.Default);
        }

        private void EndRun()
        {
            // ⭐ CE-11018 — a job still open here did not end well: stopped by the user, or failed (with the run's reason)
            if (_job != null) _ = EndJob(Error is { } why ? new Hrot.Common.Infrastructure.FilmJobOutcome(Hrot.Common.Infrastructure.FilmJobEnd.Failed, why) : new Hrot.Common.Infrastructure.FilmJobOutcome(Hrot.Common.Infrastructure.FilmJobEnd.Stopped));
            FilmStudio.Release();
            _layers.Clear();
            _sound?.Reset();
            _cinema.Card(null);
            _cinema.Caption(null);
            _cinema.Exit();
            if (_host.InPreview) _host.ExitPreview();
        }

        // ── status ────────────────────────────────────────────────────────────────────────────

        public JsonObject Status()
        {
            var o = new JsonObject
            {
                ["phase"] = Phase == DirectorPhase.Extension ? _ext!.PhaseName : Phase.ToString(),
                ["mode"] = _request?.Mode == DirectorMode.Plan ? _ext?.ModeName : _request?.Mode.ToString(),
                ["reel"] = _request?.Reel.Name,
                ["item"] = _request == null ? null : _item,
                ["items"] = _request?.Reel.Items.Count,
                ["paused"] = _paused,
                ["speed"] = _request?.Speed,
                ["loopShot"] = LoopShot,   // ⭐ CE-1303 D6
                ["shot"] = _shot?.Number,
                ["simTime"] = Phase == DirectorPhase.Playing ? Math.Round(Rel, 3) : null,
                // ⭐ CE-1303 P2b — CR-7 / CR-11: the film second, the segment (1-based) and the rate; the subtitle on screen
                ["filmTime"] = Phase == DirectorPhase.Playing ? Math.Round(FilmAt(Rel), 3) : null,
                ["segment"] = Segment?.Number,
                ["rate"] = Phase == DirectorPhase.Playing ? Math.Round(Rate, 3) : null,
                ["subtitle"] = _subNow?.Text,
                ["realtimeFactor"] = _clock is { Started: true } ? Math.Round(_clock.RealtimeFactor, 3) : null,
                ["tickHz"] = _take?.TickHz,
                ["frames"] = _request?.Capture != null ? _frameNo : null,
                ["movie"] = MoviePath,
                ["framesTo"] = _request?.Capture != null ? _sink?.Route : null,   // ⭐ CE-11067 — where this capture's frames go (the linked client or HROT's map, with why)
                ["error"] = Error,
                ["reports"] = new JsonArray(_reports.Select(r => (JsonNode?)r.ToJson()).ToArray()),
            };
            if (Phase == DirectorPhase.Playing && _book != null)
            {
                var live = new JsonObject();
                foreach (var (k, v) in _book.Live) live[k] = Math.Round(v, 3);
                o["anchorsSeen"] = live;
                o["mismatches"] = new JsonArray(_book.Mismatches(Rel).Select(m => (JsonNode?)m.ToString()).ToArray());
            }
            return o;
        }
    }

    /// <summary>⛔ The director took two steps in one frame — the stepping rule (§0) broken by the director itself.</summary>
    public sealed class DirectorSteppingException : InvalidOperationException
    {
        public DirectorSteppingException(string message) : base(message) { }
    }

    /// <summary>⭐ B8 — joins the frames into the movie (ffmpeg): chapters from the metadata, the sound track muxed when there is one.</summary>
    internal static class Ffmpeg
    {
        /// <summary>Null when the movie was written; else why not.</summary>
        public static string? Encode(string framesDir, int fps, string chaptersPath, string? wavPath, string moviePath)
        {
            var args = new List<string> { "-y", "-loglevel", "error", "-framerate", fps.ToString(), "-i", Path.Combine(framesDir, "%06d.png"),
                                          "-i", chaptersPath };
            if (wavPath != null) args.AddRange(new[] { "-i", wavPath });
            args.AddRange(new[] { "-map_metadata", "1", "-map", "0:v" });
            if (wavPath != null) args.AddRange(new[] { "-map", "2:a", "-c:a", "aac", "-shortest" });
            args.AddRange(new[] { "-c:v", "libx264", "-pix_fmt", "yuv420p", "-crf", "20", "-movflags", "+faststart", moviePath });
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("ffmpeg") { RedirectStandardError = true, UseShellExecute = false };
                foreach (var a in args) psi.ArgumentList.Add(a);
                using var p = System.Diagnostics.Process.Start(psi)!;
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode == 0 ? null : $"ffmpeg exited {p.ExitCode}: {err.Trim()}";
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return "ffmpeg is not installed — the frames are in " + framesDir;
            }
        }
    }
}
