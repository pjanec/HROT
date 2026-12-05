using System;
using System.IO;
using System.Threading.Tasks;
using Hrot.Common.Infrastructure;

namespace Hrot.UI.Common.Map3D.Director
{
    /// <summary>
    /// ⭐⭐ <c>CE-11090</c> (docs/designs/IG/DESIGN_Linked_Client_Director.md §5, ST-2 / ST-3) — <b>capture NOW</b> through the director pack's ONE frame sink: <c>POST /film/capture</c>
    /// with <c>frames: auto | client</c>. It is ONE <see cref="FilmJobKind.Still"/> job of one scene frame at the sim time of this moment — <see cref="IFrameSink.Begin"/>, one
    /// <see cref="IFrameSink.Frame(string, int, int, int, FilmOverlay, FilmFrameContext)"/>, <see cref="IFrameSink.End"/> — exactly the calls a stills job makes, so the linked client
    /// films it as it films any still (<c>RenderKind.Stills</c>). ⛔ No second capture path: this class only frames the three calls; the sink chooses the source.
    /// <list type="bullet">
    ///   <item>the frame <b>owns no step</b> (<see cref="FilmFrameContext.Step"/> 0): the client renders the world as it stands, a live run keeps running (ST-3);</item>
    ///   <item>it takes the director while it works: refused when the runner, the stills or the render queue hold it (they own the sink's one job);</item>
    ///   <item>main thread: <see cref="Start"/> and <see cref="Run.End"/>; the frame's task is awaited anywhere.</item>
    /// </list>
    /// </summary>
    public sealed class DirectorCapture
    {
        private readonly RoutingFrameSink? _sink;
        private readonly Func<bool> _directorBusy;
        private readonly Func<double> _simNow;
        private Run? _open;

        /// <param name="sink">The pack's ONE sink (null: a headless host — nothing to capture through).</param>
        /// <param name="directorBusy">The runner, the stills or the render queue holds the sink's job.</param>
        /// <param name="simNow">The host's sim time now (what a capture-now shows).</param>
        public DirectorCapture(RoutingFrameSink? sink, Func<bool> directorBusy, Func<double> simNow)
        {
            _sink = sink;
            _directorBusy = directorBusy ?? throw new ArgumentNullException(nameof(directorBusy));
            _simNow = simNow ?? throw new ArgumentNullException(nameof(simNow));
        }

        /// <summary>The sink the capture goes through (rails: the pack's one).</summary>
        public RoutingFrameSink? Sink => _sink;

        /// <summary>Where a job of <paramref name="frames"/> is filmed now — the sink's own choice (<see cref="RoutingFrameSink.Choose"/>); null on a headless host.</summary>
        public (ILinkedClient? Client, string Route, string? Refusal)? Choose(FilmFrames frames) => _sink?.Choose(frames);

        /// <summary>One capture-now in flight: its job, the frame's task, where it goes and the sim time it shows.</summary>
        public sealed class Run
        {
            private readonly DirectorCapture _owner;
            private bool _ended;
            internal Run(DirectorCapture owner, FilmJob job, Task begin, Task frame, string? route, double simTime, string path)
            { _owner = owner; Job = job; Begin = begin; Frame = frame; Route = route; SimTime = simTime; Path = path; }
            public FilmJob Job { get; }
            /// <summary>The sink's <see cref="IFrameSink.Begin"/>: faulted when the job could not start (frames: client with no client that can film).</summary>
            public Task Begin { get; }
            /// <summary>The scene frame: completes when the file is written (the map's, or the linked client's).</summary>
            public Task Frame { get; }
            /// <summary>Where the frame goes, in words (<see cref="IFrameSink.Route"/>).</summary>
            public string? Route { get; }
            public double SimTime { get; }
            public string Path { get; }

            /// <summary>Ends the job ONCE (a later call returns the completed task); the sink is told how it ended either way. Main thread.</summary>
            public Task End(FilmJobOutcome outcome)
            {
                if (_ended) return Task.CompletedTask;
                _ended = true;
                if (ReferenceEquals(_owner._open, this)) _owner._open = null;
                return _owner._sink!.End(Job, outcome);
            }
        }

        /// <summary>
        /// Starts the capture: Begin, then the one scene frame. Null <see cref="Run"/> with the reason when it cannot start (headless · the director holds the sink · another
        /// capture is open). A <see cref="FilmFrames.Client"/> with no client that can film starts a run whose <see cref="Run.Begin"/> and <see cref="Run.Frame"/> are FAULTED
        /// with the reason (ST-1) — the sink fails the job, this class does not second-guess it.
        /// </summary>
        public (Run? Run, string? Refusal) Start(string path, int width, int height, int supersample, FilmFrames frames)
        {
            if (_sink == null) return (null, "this host has no frame sink: it is headless (no map is drawn, no linked client films)");
            if (_open != null) return (null, "a capture is already running — it ends in a moment");
            if (_directorBusy()) return (null, "the director holds the frame sink (a take plays, or stills / a render run) — capture when it is idle, or stop it (POST /director/stop)");
            string full = System.IO.Path.GetFullPath(path);
            var job = new FilmJob(Guid.NewGuid(), FilmJobKind.Still, "capture", 0, width, height, supersample, System.IO.Path.GetDirectoryName(full) ?? "", Frames: frames);
            var begin = _sink.Begin(job);
            // the world as it stands: no step owned (ST-3), the film rate of real time, no layer override
            var context = new FilmFrameContext(job.JobId, 0, 1d, 0, Array.Empty<string>(), Array.Empty<string>());
            var frame = _sink.Frame(full, width, height, supersample, FilmOverlay.None, context);
            return (_open = new Run(this, job, begin, frame, _sink.Route, _simNow(), full), null);
        }
    }
}
