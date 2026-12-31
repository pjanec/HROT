using System;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Core.FlightRecorder;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Time;

namespace Fdp.Toolkit.Replay
{
    /// <summary>
    /// Data-plane module that strictly owns one <see cref="PlaybackController"/> and the
    /// <see cref="PlaybackTickSystem"/> that drives continuous frame-by-frame playback.
    /// <para>
    /// Lifecycle: <see cref="RegisterSystems"/> opens the <c>.fdp</c> file and validates
    /// the schema manifest via <see cref="SchemaValidator"/>.  An
    /// <see cref="System.IO.InvalidDataException"/> is thrown in the constructor if the
    /// file is malformed or the schema has drifted.
    /// </para>
    /// <para>
    /// Heavy, orchestrated seeks (SysOp-coordinated <c>ReplaySeek</c>) are performed via
    /// <see cref="SeekToFrameAsync"/> which wraps <see cref="PlaybackController.SeekToFrame"/>
    /// in a background <see cref="Task"/> so callers can fan-out multiple seeks and
    /// await them with <c>Task.WhenAll</c>.
    /// </para>
    /// </summary>
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class ReplayModule : IEcsModule, IDisposable
    {
        private readonly string _filePath;
        private readonly EntityRepository _repo;
        private readonly ITimeController _timeController;
        private readonly Action? _afterSeek;
        private PlaybackController? _playback;
        private PlaybackTickSystem? _tickSystem;

        /// <inheritdoc/>
        public string Name => "Replay";

        /// <inheritdoc/>
        /// <remarks>
        /// Synchronous policy so <see cref="PlaybackTickSystem"/> runs on the main
        /// thread and writes directly into the live <see cref="EntityRepository"/>.
        /// </remarks>
        public ExecutionPolicy Policy => ExecutionPolicy.Synchronous();

        /// <summary>
        /// Creates a replay module.  The <c>.fdp</c> file is not opened until
        /// <see cref="RegisterSystems"/> is called (lazy open inside the kernel's
        /// install barrier).
        /// </summary>
        /// <param name="filePath">Absolute path to the <c>.fdp</c> recording file.</param>
        /// <param name="repo">
        /// Live <see cref="EntityRepository"/> that playback data will be blasted into.
        /// Used by <see cref="SeekToFrameAsync"/> which runs off the main thread.
        /// </param>
        /// <param name="timeController">
        /// Active time controller from the kernel.  <see cref="PlaybackTickSystem"/> reads
        /// <c>TotalTime</c> from this on every tick and converts it to wall-clock ticks via
        /// <c>TimeSpan.TicksPerSecond</c> to drive the pull-model cursor.
        /// The time controller is seeded by the cluster master (via <c>SnapAndPause</c>)
        /// after each seek, re-anchoring the indexing cursor to the new position.
        /// </param>
        public ReplayModule(string filePath, EntityRepository repo, ITimeController timeController, Action? afterSeek = null)
        {
            _filePath        = filePath        ?? throw new ArgumentNullException(nameof(filePath));
            _repo            = repo            ?? throw new ArgumentNullException(nameof(repo));
            _timeController  = timeController  ?? throw new ArgumentNullException(nameof(timeController));
            _afterSeek       = afterSeek;
        }

        /// <inheritdoc/>
        /// <exception cref="System.IO.InvalidDataException">
        /// Thrown if the file format is invalid or the component schema has drifted since
        /// recording.  Thrown synchronously so the kernel's install barrier surfaces the
        /// error before any tick system is registered.
        /// </exception>
        public void RegisterSystems(ISystemRegistry registry)
        {
            // ⭐⭐ R-4012 (Q91 §4-P P5) — a node with NO recording of this exercise (absent while it ran) is a LISTENER, not
            //   a failed replay: it restores nothing and takes the world from the owners' flood.
            //   ⛔ Was: the metadata open threw and the node failed the whole replay transition.
            if (!System.IO.File.Exists(_filePath))   // ⛔ absent only — a file that exists but is corrupt still fails loudly
            {
                Fdp.Core.Logging.FdpLog<ReplayModule>.Info(
                    "[Replay] No recording at {0} — this node listens for the whole replay (R-4012).", _filePath);
                _playback = null;
            }
            else
            {
                // PlaybackController ctor validates magic bytes and schema via SchemaValidator.
                _playback = new PlaybackController(_filePath);
            }
            _tickSystem = new PlaybackTickSystem(_playback, _timeController, _afterSeek);
            registry.RegisterSystem(_tickSystem);
        }

        /// <summary>⭐ R-4012 — whether this node holds a recording of the replayed exercise.</summary>
        public bool HasRecording => _playback != null;

        /// <summary>⭐ R-4012 — restoring its own recording, listening, or not yet decided.</summary>
        public ReplaySpanState State => _tickSystem?.State ?? ReplaySpanState.Unsettled;

        /// <summary>⭐ R-4012 — true while this node restores the current moment from its own recording.</summary>
        public bool IsRestoring => State == ReplaySpanState.Restoring;

        /// <summary>
        /// ⭐⭐ R-4012 (Q91 §4-P P1) — the replay timeline's zero: the CLUSTER's anchor (the earliest first frame across
        /// every node), set from each seek. 0 until set — the node's own first frame is used.
        /// </summary>
        public long AnchorWallTicks
        {
            get => _tickSystem?.EffectiveAnchorWallTicks ?? 0;
            set { if (_tickSystem != null) _tickSystem.AnchorWallTicks = value; }
        }

        /// <inheritdoc/>
        public void Tick(ISimulationView view, float deltaTime) { /* driven by PlaybackTickSystem */ }


        /// <summary>
        /// Main-thread synchronous seek.  Delegates to
        /// <see cref="PlaybackController.SeekToFrame"/> synchronously to guarantee ECS
        /// memory safety. The async interface contract is satisfied by returning
        /// a completed task.
        /// Must not be called before <see cref="RegisterSystems"/>.
        /// </summary>
        /// <param name="targetFrameIndex">Zero-based frame index within the recording.</param>
        /// <summary>⭐ CE-3935 — advance <paramref name="count"/> recorded frames through the frame check (<see cref="PlaybackTickSystem.AdvanceFrames"/>). Main thread.</summary>
        public int AdvanceFrames(int count, out bool hit)
        {
            hit = false;
            return _tickSystem?.AdvanceFrames(_repo, count, out hit) ?? 0;
        }

        public Task SeekToFrameAsync(int targetFrameIndex)
        {
            if (_tickSystem == null)
                throw new InvalidOperationException(
                    "ReplayModule.RegisterSystems() must be called before SeekToFrameAsync.");
            if (_playback == null) return Task.CompletedTask;   // R-4012 — no recording: a listener

            // Execute strictly on the calling (main) thread to prevent ECS memory corruption.
            // The ECS repository is single-threaded for structural changes; seeking must not
            // race with UI rendering or other main-thread operations.
            _tickSystem.SeekToFrame(_repo, targetFrameIndex);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Main-thread synchronous wall-clock seek.  Delegates to
        /// <see cref="PlaybackController.SeekToWallClockTicks"/> synchronously to guarantee
        /// ECS memory safety. The async interface contract is satisfied by returning
        /// a completed task.
        /// Must not be called before <see cref="RegisterSystems"/>.
        /// </summary>
        /// <param name="targetWallTicks">
        /// UTC wall-clock ticks (<see cref="System.DateTime.UtcNow"/>.Ticks scale).
        /// The controller floor-seeks to the frame whose wall timestamp is ≤ this value.
        /// </param>
        /// <returns>
        /// ⭐⭐ R-4012 — <c>true</c> when this node's recording covers the moment and it restored it; <c>false</c> when it does
        /// not (or the node has no recording): the world was cleared and the node listens.
        /// </returns>
        public Task<bool> SeekToWallClockTicksAsync(long targetWallTicks)
        {
            if (_tickSystem == null)
                throw new InvalidOperationException(
                    "ReplayModule.RegisterSystems() must be called before SeekToWallClockTicksAsync.");

            // Execute strictly on the calling (main) thread to prevent ECS memory corruption.
            // The ECS repository is single-threaded for structural changes; seeking must not
            // race with UI rendering or other main-thread operations.
            // ⭐ R-4012 — the play loop's own rule: restore inside the span, clear and listen outside it.
            return Task.FromResult(_tickSystem.SeekTo(_repo, targetWallTicks));
        }

        /// <summary>
        /// Number of frames in the recording.
        /// Returns 0 if <see cref="RegisterSystems"/> has not been called yet.
        /// </summary>
        public int TotalFrames => _playback?.TotalFrames ?? 0;

        /// <summary>⭐ <c>CE-3299</c> B4 / <c>D18</c> — the frame on screen (0-based, in file order); -1 before the first is applied.</summary>
        public int CurrentFrame => _playback?.CurrentFrame ?? -1;

        /// <summary>⭐ <c>D18</c> — the wall time of <see cref="CurrentFrame"/> (0 when none).</summary>
        public long CurrentFrameWallTicks =>
            _playback is { CurrentFrame: >= 0 } p ? p.GetFrameMetadata(p.CurrentFrame).WallClockTicks : 0;

        /// <summary>⭐ <c>D18</c> — the recording this module replays.</summary>
        public string FilePath => _filePath;

        /// <summary>⭐ <c>D18</c> — the exercise the replayed recording belongs to (from its <c>.meta.json</c>; empty when none).</summary>
        public ExerciseId RecordedExerciseId => _playback?.Metadata.ExerciseId ?? ExerciseId.Empty;

        /// <summary>⭐ <c>CE-11090</c> — the scenario the replayed recording was made of (its metadata's name; null when none): the editor's director names the scenario of the open recording by it.</summary>
        public string? RecordedScenarioName => _playback?.Metadata.ScenarioName;

        /// <summary>
        /// Wall-clock duration of the recording, as stored in
        /// <see cref="Fdp.Core.FlightRecorder.Metadata.RecordingMetadata.Duration"/>.
        /// Returns <see cref="TimeSpan.Zero"/> if <see cref="RegisterSystems"/> has not been
        /// called yet or if the recording pre-dates duration support.
        /// </summary>
        public TimeSpan Duration => _playback?.Metadata.Duration ?? TimeSpan.Zero;

        /// <summary>⭐ CE-3329 P1 (row 7) — the recording's wall ↔ sim map, built once from the frame index (no frame decoded);
        /// <see cref="ReplayTimeMap.Empty"/> for a listener or a v6 recording.</summary>
        public ReplayTimeMap TimeMap => _timeMap ??= _playback != null ? ReplayTimeMap.FromRecording(_playback) : ReplayTimeMap.Empty;
        [Fdp.Core.WorldDerived("the recording's sim/wall time map (CE-3329 P1), derived lazily from the file's frame index")]
        private ReplayTimeMap? _timeMap;

        /// <summary>⭐ CE-3329 (§9f) — the recording's checkpoint marks (its <c>.meta.json</c>); empty for a listener.</summary>
        public Fdp.Core.FlightRecorder.Metadata.CheckpointMark[] Checkpoints
            => _playback?.Metadata.Checkpoints.ToArray() ?? System.Array.Empty<Fdp.Core.FlightRecorder.Metadata.CheckpointMark>();

        /// <summary>⭐ AQ107 C — the geodetic origin the recording was made under (its metadata); <see langword="null"/> for a listener
        /// or a recording that pre-dates the field.</summary>
        public Fdp.Core.FlightRecorder.Metadata.GeoOriginRecord? GeoOrigin => _playback?.Metadata.GeoOrigin;

        /// <summary>⭐ AQ107 C — the terrain that was resident while recording (its metadata); empty when none / pre-dates the field.</summary>
        public string TerrainName => _playback?.Metadata.TerrainName ?? string.Empty;

        /// <summary>⭐ CE-11025 — the terrain additions' content hash the recording was made with (its metadata); null for a listener or none.</summary>
        public string? OverlayHash => string.IsNullOrEmpty(_playback?.Metadata.OverlayHash) ? null : _playback!.Metadata.OverlayHash;

        /// <summary>
        /// The maximum network entity ID present in the recording, as reported by
        /// the recording session's <c>AsyncRecorder</c>.
        /// Returns <c>0</c> if the recording pre-dates <c>MaxNetworkId</c> support,
        /// if <see cref="RegisterSystems"/> has not been called, or if the
        /// <c>.meta.json</c> file was absent at open time.
        /// Used by <c>ReplayLoadClusterStateHandler</c> to populate <c>NodeOpStatus.ResultJson</c>
        /// so the orchestrator can reset the ID allocator above the replay's ID space
        /// (CGF1-S0304).
        /// </summary>
        public int MaxNetworkId => _playback?.Metadata.MaxNetworkId ?? 0;

        /// <summary>
        /// Starting wall-clock ticks of the recording timeline.
        /// Uses frame-0 wall ticks when frames are indexed; falls back to the
        /// file header timestamp for empty recordings.
        /// Returns <c>0</c> if <see cref="RegisterSystems"/> has not been called yet.
        /// </summary>
        public long RecordingStartWallTicks =>
            _playback == null ? 0 :
            _playback.TotalFrames > 0
                ? _playback.GetFrameMetadata(0).WallClockTicks
                : _playback.RecordingTimestamp;

        /// <summary>⭐ R-4012 — wall-clock ticks of this recording's last frame; 0 when it has none.</summary>
        public long RecordingEndWallTicks => _playback?.LastFrameWallTicks ?? 0;

        /// <summary>ACID-safe dispose: closes the <c>PlaybackController</c> file handles.</summary>
        public void Dispose()
        {
            _playback?.Dispose();
            _playback  = null;
            _tickSystem = null;
        }
    }
}
