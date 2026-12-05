using System;
using Fdp.Toolkit.Orchestration;
using Hrot.Training;
using Hrot.Training.Hosting;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ CE-4723 part 1 (TG-5) — the editor's training host and, for the life of a VERIFY RUN, a FRESH one: a temp copy of the NAS <c>training/</c> tree
    /// (definitions and the dev roster by the seed's own rule — never attempts, events, progress or a real trainee), a fresh service, the clock FROZEN at
    /// 2026-01-01T00:00:00Z. A run therefore inherits no check-in, attempt or moved clock from an earlier one (D-5), and its expect values are stable.
    /// </summary>
    public sealed class TrainingHostSlot
    {
        /// <summary>The start of every verify run's training clock.</summary>
        public static readonly DateTime RunStartUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly TrainingHost _own;
        private TrainingHost? _run;
        private string? _temp;

        private readonly Func<double>? _deviceClock;

        /// <param name="own">The host's own training host.</param>
        /// <param name="deviceClock">⭐ CE-4730 (stations §23 RS-3, backend; ported into the shared slot at the CE-4815 merge) — the device clock the replica feeds run on (the input world's
        /// <c>DeviceClock</c>): each run's FRESH host gets its own <see cref="ReplicaSightings"/> over it, so a run starts having heard nothing and a verify run's "seen" is reproducible. Null = no sighting source.</param>
        public TrainingHostSlot(TrainingHost own, Func<double>? deviceClock = null) { _own = own ?? throw new ArgumentNullException(nameof(own)); _deviceClock = deviceClock; }

        /// <summary>⭐ CE-4730 RS-2 — the sightings a host built over <paramref name="deviceClock"/> carries: heard within <c>DeviceInputMerge.SignalSeconds</c> (null clock ⇒ none).</summary>
        public static ReplicaSightings? SightingsOver(Func<double>? deviceClock)
            => deviceClock is null ? null : new ReplicaSightings(deviceClock, Fdp.Toolkit.Behavior.Devices.DeviceInputMerge.SignalSeconds);

        /// <summary>The host in use: the run's while a verify run lasts, else the editor's own.</summary>
        public TrainingHost Current => _run ?? _own;

        /// <summary>True while a verify run's host stands in for the editor's own.</summary>
        public bool InRun => _run is not null;

        public TrainingHost BeginRun()
        {
            EndRun();
            _temp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-training-run-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(_temp, "training"));
            ContentSeed.SeedTrainingTree(System.IO.Path.Combine(_own.NasRoot, "training"), System.IO.Path.Combine(_temp, "training"));
            _run = TrainingHost.ForNas(_temp, stations: Hrot.Training.Http.TrainingEquipment.Read(System.IO.Path.Combine(_temp, "training")), contentRoot: _own.NasRoot, sightings: SightingsOver(_deviceClock));   // ⭐ CE-4730 — the run's copy of the stations / replicas
            _run.Clock.Freeze(RunStartUtc);
            _run.Ids.Sequence();   // ⭐ CE-4791 — and its ids in order: a check-in id is in the recorded TraineeOf, so two identical runs must mint the same
            return _run;
        }

        public void EndRun()
        {
            _run = null;
            if (_temp is not null)
            {
                try { System.IO.Directory.Delete(_temp, recursive: true); } catch (System.IO.IOException) { } catch (UnauthorizedAccessException) { }
                _temp = null;
            }
        }
    }
}
