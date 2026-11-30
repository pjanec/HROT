using System;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.Training.Http;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-4761 (DESIGN_Training_Data_And_Rules §38) — the service the editor's training HTTP host serves: <b>every call resolves <c>slot.Current.Service</c> afresh</b>, never a captured one,
    /// because a verify run swaps the slot's host (<see cref="TrainingHostSlot.BeginRun"/>) and a held reference would keep answering from the editor's own. Both faces; the embedded service implements both.
    /// </summary>
    public sealed class TrainingSlotForwarder : ITrainingService, IInstructorService
    {
        private readonly Func<TrainingHost> _current;
        public TrainingSlotForwarder(Func<TrainingHost> current) => _current = current ?? throw new ArgumentNullException(nameof(current));

        public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) => _current().Service.LogInAsync(militaryId, pin, station, default);
        public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => _current().Service.LogOutAsync(s, default);
        public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => _current().Service.GetAreasAsync(s, default);
        public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => _current().Service.GetOfferAsync(s, area, default);
        public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => _current().Service.GetBriefingAsync(s, step, default);
        public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) => _current().Service.StartAttemptAsync(s, step, run, id, default);
        public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _current().Service.PreviewAsync(s, draft, default);
        public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _current().Service.RecordAttemptAsync(s, draft, default);
        public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => _current().Service.GetProgressAsync(s, default);
        public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) => _current().Service.GetHistoryAsync(s, area, fromUtc, toUtc, grain, default);
        public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) => _current().Service.CheckInAsync(request, default);
        public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => _current().Service.WaitCheckInAsync(station, null, default);
        public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) => _current().Service.CheckOutAsync(checkIn, reason, default);
        public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) => _current().Service.ValidateCheckInAsync(checkIn, station, default);
        public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) => _current().Service.ReportDepartureAsync(checkIn, reason, default);
        public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) => _current().Service.ReportReplicaAsync(checkIn, replicaId, lost, default);
        public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) => _current().Service.LogInInstructorAsync(login, password, default);
        public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default) => _current().Service.LogOutInstructorAsync(s, default);
        public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default) => _current().Service.GetUnitAsync(s, unit, area, default);
        public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default) => _current().Service.GetTraineeAsync(s, key, default);
        public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) => _current().Service.GetTraineeHistoryAsync(s, key, area, fromUtc, toUtc, grain, default);
        public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee trainee, CancellationToken ct = default) => _current().Service.CreateTraineeAsync(s, trainee, default);
        public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default) => _current().Service.ResetPinAsync(s, key, default);
        public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default) => _current().Service.ReleaseLevelAsync(s, key, area, level, reason, default);
        public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) => _current().Service.AssignPlanAsync(s, key, plan, on, default);
        public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => _current().Service.GetScenarioStatsAsync(s, plan, step, fromUtc, toUtc, default);
        public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default) => _current().Service.GetEventsAsync(s, key, default);
    }

    /// <summary>The started endpoint: the host, the forwarder it serves (a rail asserts on it, CLAUDE.md's silent-default rule), its port and the web root (null = no app).</summary>
    public sealed class TrainingHttpEndpoint : IDisposable
    {
        public TrainingHttpHost Host { get; }
        public TrainingSlotForwarder Service { get; }
        public int Port { get; }
        public string? WebRoot { get; }
        internal TrainingHttpEndpoint(TrainingHttpHost host, TrainingSlotForwarder service, int port, string? webRoot) { Host = host; Service = service; Port = port; WebRoot = webRoot; }
        public void Dispose() => Host.Dispose();
    }

    /// <summary>⭐ CE-4761 — the ONE composition of the editor's training HTTP host; <c>EditorSubsystem</c> calls it and the rails call it too.</summary>
    public static class TrainingHttpComposition
    {
        /// <summary>The convention: <c>HROT_TRAINING_WEBROOT</c> if set (taken as given), else <c>&lt;repo&gt;/artifacts/training-web/wwwroot</c> if that folder exists, else null.</summary>
        public static string? ResolveWebRoot(string? env, string? repoRoot)
        {
            if (!string.IsNullOrWhiteSpace(env)) return env;
            if (string.IsNullOrWhiteSpace(repoRoot)) return null;
            string conventional = System.IO.Path.Combine(repoRoot, "artifacts", "training-web", "wwwroot");
            return System.IO.Directory.Exists(conventional) ? conventional : null;
        }

        /// <summary>Null when <paramref name="portEnv"/> is unset or not a port (off by default); else a STARTED host on <c>http://localhost:&lt;port&gt;/</c> over a forwarder to <paramref name="slot"/>.</summary>
        public static TrainingHttpEndpoint? Start(TrainingHostSlot slot, string? portEnv, string? webRootEnv, string? repoRoot)
        {
            if (string.IsNullOrWhiteSpace(portEnv) || !int.TryParse(portEnv, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port) || port <= 0) return null;
            var forwarder = new TrainingSlotForwarder(() => slot.Current);
            string? webRoot = ResolveWebRoot(webRootEnv, repoRoot);
            var host = new TrainingHttpHost(forwarder, $"http://localhost:{port.ToString(System.Globalization.CultureInfo.InvariantCulture)}/", forwarder, webRoot);
            host.Start();
            return new TrainingHttpEndpoint(host, forwarder, port, webRoot);
        }
    }
}
