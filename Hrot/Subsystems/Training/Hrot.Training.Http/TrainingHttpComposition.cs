using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

namespace Hrot.Training.Http;

/// <summary>
/// ⭐ CE-4761 (DESIGN_Training_Data_And_Rules §38 / §41 CL-2) — the service a training HTTP host serves: <b>every call resolves the <see cref="TrainingHost"/> afresh</b> (<c>slot.Current</c> on the editor, whose
/// verify run swaps it; the one host on a CGF node), never a captured one. Both faces; the embedded service implements both. No host (null) ⇒ the refusal <c>Unavailable</c>, as an unreachable server.
/// </summary>
public sealed class TrainingHostForwarder : ITrainingService, IInstructorService
{
    public const string NoHostMessage = "The training service is not available.";

    private readonly Func<TrainingHost?> _current;
    public TrainingHostForwarder(Func<TrainingHost?> current) => _current = current ?? throw new ArgumentNullException(nameof(current));

    private static Task<Result<T>> Gone<T>() => Task.FromResult(Result<T>.Fail(RefusalCode.Unavailable, NoHostMessage));

        public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) => _current() is { } h ? h.Service.LogInAsync(militaryId, pin, station, ct) : Gone<Session>();
        public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => _current() is { } h ? h.Service.LogOutAsync(s, ct) : Gone<bool>();
        public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => _current() is { } h ? h.Service.GetAreasAsync(s, ct) : Gone<AreaOverview[]>();
        public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => _current() is { } h ? h.Service.GetOfferAsync(s, area, ct) : Gone<Offer>();
        public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => _current() is { } h ? h.Service.GetBriefingAsync(s, step, ct) : Gone<Briefing>();
        public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) => _current() is { } h ? h.Service.StartAttemptAsync(s, step, run, id, ct) : Gone<AttemptId>();
        public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _current() is { } h ? h.Service.PreviewAsync(s, draft, ct) : Gone<AttemptPreview>();
        public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _current() is { } h ? h.Service.RecordAttemptAsync(s, draft, ct) : Gone<ProgressSnapshot>();
        public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => _current() is { } h ? h.Service.GetProgressAsync(s, ct) : Gone<ProgressSnapshot>();
        public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) => _current() is { } h ? h.Service.GetHistoryAsync(s, area, fromUtc, toUtc, grain, ct) : Gone<ProgressHistory>();
        public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) => _current() is { } h ? h.Service.CheckInAsync(request, ct) : Gone<CheckInInfo>();
        public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => _current() is { } h ? h.Service.WaitCheckInAsync(station, after, ct) : Gone<CheckInInfo>();
        public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) => _current() is { } h ? h.Service.CheckOutAsync(checkIn, reason, ct) : Gone<CheckOutResult>();
        public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) => _current() is { } h ? h.Service.ValidateCheckInAsync(checkIn, station, ct) : Gone<CheckInInfo>();
        public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) => _current() is { } h ? h.Service.ReportDepartureAsync(checkIn, reason, ct) : Gone<bool>();
        public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) => _current() is { } h ? h.Service.ReportReplicaAsync(checkIn, replicaId, lost, ct) : Gone<bool>();
        public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) => _current() is { } h ? h.Service.LogInInstructorAsync(login, password, ct) : Gone<InstructorSession>();
        public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default) => _current() is { } h ? h.Service.LogOutInstructorAsync(s, ct) : Gone<bool>();
        public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default) => _current() is { } h ? h.Service.GetUnitAsync(s, unit, area, ct) : Gone<UnitOverview>();
        public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default) => _current() is { } h ? h.Service.GetTraineeAsync(s, key, ct) : Gone<TraineePage>();
        public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) => _current() is { } h ? h.Service.GetTraineeHistoryAsync(s, key, area, fromUtc, toUtc, grain, ct) : Gone<ProgressHistory>();
        public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee trainee, CancellationToken ct = default) => _current() is { } h ? h.Service.CreateTraineeAsync(s, trainee, ct) : Gone<TraineeInfo>();
        public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default) => _current() is { } h ? h.Service.ResetPinAsync(s, key, ct) : Gone<string>();
        public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default) => _current() is { } h ? h.Service.ReleaseLevelAsync(s, key, area, level, reason, ct) : Gone<bool>();
        public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) => _current() is { } h ? h.Service.AssignPlanAsync(s, key, plan, on, ct) : Gone<bool>();
        public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => _current() is { } h ? h.Service.GetScenarioStatsAsync(s, plan, step, fromUtc, toUtc, ct) : Gone<ScenarioStats>();
        public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default) => _current() is { } h ? h.Service.GetEventsAsync(s, key, ct) : Gone<ProgressEventRecord[]>();
        // ⭐ CE-3567 (§50) — the plans half: forwarded like every other call (a call left out would answer on no host — the silent-default pattern)
        public Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default) => _current() is { } h ? h.Service.ListPlansAsync(s, includeRetired, ct) : Gone<PlanSummary[]>();
        public Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default) => _current() is { } h ? h.Service.GetPlanAsync(s, id, ct) : Gone<PlanPage>();
        public Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default) => _current() is { } h ? h.Service.CreatePlanAsync(s, id, name, ct) : Gone<PlanPage>();
        public Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default) => _current() is { } h ? h.Service.SaveDraftAsync(s, draft, expectedDraftVersion, ct) : Gone<PlanPage>();
        public Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default) => _current() is { } h ? h.Service.PublishPlanAsync(s, id, expectedVersion, ct) : Gone<PlanPage>();
        public Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default) => _current() is { } h ? h.Service.DiscardDraftAsync(s, id, ct) : Gone<bool>();
        public Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default) => _current() is { } h ? h.Service.RetirePlanAsync(s, id, on, ct) : Gone<bool>();
        public Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default) => _current() is { } h ? h.Service.TakeInstalledAsync(s, id, ct) : Gone<PlanPage>();
        public Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default) => _current() is { } h ? h.Service.ListContentAsync(s, ct) : Gone<ContentEntry[]>();
        public Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default) => _current() is { } h ? h.Service.ReleaseStepAsync(s, key, plan, step, reason, ct) : Gone<bool>();
        public Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default) => _current() is { } h ? h.Service.ListEventsAsync(s, fromUtc, toUtc, kind, by, ct) : Gone<ProgressEventRecord[]>();
}

/// <summary>The started endpoint: the host, the forwarder it serves (a rail asserts on it, CLAUDE.md's silent-default rule), its port and the web root (null = no app).</summary>
public sealed class TrainingHttpEndpoint : IDisposable
{
    public TrainingHttpHost Host { get; }
    public TrainingHostForwarder Service { get; }
    public int Port { get; }
    public string? WebRoot { get; }
    internal TrainingHttpEndpoint(TrainingHttpHost host, TrainingHostForwarder service, int port, string? webRoot) { Host = host; Service = service; Port = port; WebRoot = webRoot; }
    public void Dispose() => Host.Dispose();
}

/// <summary>⭐ CE-4761 — the ONE composition of a node's training HTTP host (the editor's and the CGF node's); each host calls it with how it finds its <see cref="TrainingHost"/>.</summary>
public static class TrainingHttpComposition
{
    /// <summary>The convention: <c>HROT_TRAINING_WEBROOT</c> if set (taken as given), else <c>&lt;repo&gt;/artifacts/training-web/wwwroot</c> if that folder exists, else null.</summary>
    public static string? ResolveWebRoot(string? env, string? repoRoot)
    {
        if (!string.IsNullOrWhiteSpace(env)) return env;
        if (string.IsNullOrWhiteSpace(repoRoot)) return null;
        string conventional = Path.Combine(repoRoot, "artifacts", "training-web", "wwwroot");
        return Directory.Exists(conventional) ? conventional : null;
    }

    /// <summary>⭐ CE-3566 (§49 DM-3) — the port File › Training management… starts the host on when <c>HROT_TRAINING_HTTP_PORT</c> is unset (measured free in the repository, 2026-12-12).</summary>
    public const int DefaultPort = 8180;

    /// <summary>The port <paramref name="portEnv"/> names, or null when it is unset or not a port.</summary>
    public static int? PortOf(string? portEnv)
        => !string.IsNullOrWhiteSpace(portEnv) && int.TryParse(portEnv, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int port) && port > 0 ? port : null;

    /// <summary>The local URL of a host on <paramref name="port"/>.</summary>
    public static string UrlOf(int port) => $"http://localhost:{port.ToString(System.Globalization.CultureInfo.InvariantCulture)}/";

    /// <summary>Null when <paramref name="portEnv"/> is unset or not a port (off by default); else a STARTED host on <c>http://localhost:&lt;port&gt;/</c> over a forwarder to <paramref name="host"/>.</summary>
    public static TrainingHttpEndpoint? Start(Func<TrainingHost?> host, string? portEnv, string? webRootEnv, string? repoRoot)
        => PortOf(portEnv) is { } port ? StartOn(host, port, ResolveWebRoot(webRootEnv, repoRoot)) : null;

    /// <summary>⭐ CE-3566 — a STARTED host on <paramref name="port"/> serving <paramref name="webRoot"/> (null = the API only): the env-var start and File › Training management…'s start are this one call.</summary>
    public static TrainingHttpEndpoint StartOn(Func<TrainingHost?> host, int port, string? webRoot)
    {
        var forwarder = new TrainingHostForwarder(host);
        var http = new TrainingHttpHost(forwarder, UrlOf(port), forwarder, webRoot);
        http.Start();
        return new TrainingHttpEndpoint(http, forwarder, port, webRoot);
    }
}
