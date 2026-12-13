using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Http;

/// <summary>
/// ⭐ §30 HT-1…HT-4 — <see cref="ITrainingService"/> over HTTP: each call is one route of <see cref="TrainingHttpHost"/>, the session token goes as <c>Authorization: Bearer</c>.
/// A connection failure, a timeout or a 5xx is <c>Refusal(Unavailable, "The training server cannot be reached.")</c> (A-3: the spool keys on it); a 4xx is a bug of the caller and
/// is <c>InvalidInput</c>. Hrot.Training.Http references the contracts only.
/// </summary>
public sealed class HttpTrainingServiceClient : ITrainingService, IInstructorService
{
    public const string UnreachableMessage = "The training server cannot be reached.";

    private readonly HttpClient _http;
    private readonly Uri _base;

    /// <summary>How long the server may hold a check-in long poll (s) — the client loops on a 204 anyway.</summary>
    public int WaitSeconds { get; init; } = Wire.DefaultWaitSeconds;

    public HttpTrainingServiceClient(Uri baseUri, HttpClient? http = null)
    {
        _base = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
        _http = http ?? new HttpClient();
    }

    public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) =>
        Send<Session>(HttpMethod.Post, Wire.Sessions, new Wire.LogInBody(militaryId, pin, station), null, ct);
    public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => Send<bool>(HttpMethod.Delete, Wire.SessionCurrent, null, s, ct);
    public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => Send<AreaOverview[]>(HttpMethod.Get, Wire.Areas, null, s, ct);
    public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) =>
        Send<Offer>(HttpMethod.Get, $"{Wire.Areas}/{Uri.EscapeDataString(area)}/offer", null, s, ct);
    public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) =>
        Send<Briefing>(HttpMethod.Post, Wire.Briefing, new Wire.StepBody(step), s, ct);
    public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) =>
        Send<AttemptId>(HttpMethod.Post, Wire.Attempts, new Wire.StartAttemptBody(step, run, id), s, ct);
    public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) =>
        Send<AttemptPreview>(HttpMethod.Post, Wire.AttemptPreview, new Wire.DraftBody(draft), s, ct);
    public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) =>
        Send<ProgressSnapshot>(HttpMethod.Put, $"{Wire.Attempts}/{Uri.EscapeDataString(draft.Id.Value)}", new Wire.DraftBody(draft), s, ct);
    public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => Send<ProgressSnapshot>(HttpMethod.Get, Wire.Progress, null, s, ct);
    public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        Send<ProgressHistory>(HttpMethod.Get,
            $"{Wire.History}?area={Uri.EscapeDataString(area)}&fromUtc={Uri.EscapeDataString(Iso(fromUtc))}&toUtc={Uri.EscapeDataString(Iso(toUtc))}&grain={grain.ToString().ToLowerInvariant()}", null, s, ct);

    public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) =>
        Send<CheckInInfo>(HttpMethod.Post, Wire.CheckIns, new Wire.CheckInBody(request), null, ct);
    public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) =>
        Send<CheckOutResult>(HttpMethod.Post, $"{Wire.CheckIns}/{Uri.EscapeDataString(checkIn)}/checkout", new Wire.ReasonBody(reason), null, ct);
    public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) =>
        Send<CheckInInfo>(HttpMethod.Get, $"{Wire.CheckIns}/{Uri.EscapeDataString(checkIn)}?station={Uri.EscapeDataString(station)}", null, null, ct);
    public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"{Wire.CheckIns}/{Uri.EscapeDataString(checkIn)}/replicas/{Uri.EscapeDataString(replicaId)}", new Wire.LostBody(lost), null, ct);
    public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"{Wire.CheckIns}/{Uri.EscapeDataString(checkIn)}/departure", new Wire.ReasonBody(reason), null, ct);

    /// <summary>§30 HT-4 — loops on 204 until a check-in came, a refusal, an unreachable server (Unavailable), or <paramref name="ct"/> is cancelled (the OperationCanceledException).</summary>
    public async Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default)
    {
        string path = $"{Wire.Stations}/{Uri.EscapeDataString(station)}/checkin?waitSeconds={WaitSeconds.ToString(CultureInfo.InvariantCulture)}" + (after is null ? "" : $"&after={Uri.EscapeDataString(after)}");
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var (noContent, r) = await Exchange<CheckInInfo>(HttpMethod.Get, path, null, null, ct).ConfigureAwait(false);
            if (!noContent) return r;   // a check-in, a refusal, or Unavailable; a 204 (nothing came in the hold) polls again
        }
    }

    // ⭐ CE-4753 part A (§36 IA-6) — the instructor face: the same wire, the instructor's token as the Bearer
    public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) =>
        Send<InstructorSession>(HttpMethod.Post, "/api/v1/instructor/sessions", new Wire.InstructorLogInBody(login, password), null, ct);
    public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default) => Send<bool>(HttpMethod.Delete, "/api/v1/instructor/sessions/current", null, s.Token, ct);
    public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default) =>
        Send<UnitOverview>(HttpMethod.Get, $"/api/v1/units/{Uri.EscapeDataString(unit)}?area={Uri.EscapeDataString(area ?? "")}", null, s.Token, ct);
    public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default) => Send<TraineePage>(HttpMethod.Get, $"/api/v1/trainees/{Uri.EscapeDataString(key)}", null, s.Token, ct);
    public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        Send<ProgressHistory>(HttpMethod.Get, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/history?area={Uri.EscapeDataString(area)}&from={Uri.EscapeDataString(Iso(fromUtc))}&to={Uri.EscapeDataString(Iso(toUtc))}&grain={grain.ToString().ToLowerInvariant()}", null, s.Token, ct);
    public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee trainee, CancellationToken ct = default) => Send<TraineeInfo>(HttpMethod.Post, "/api/v1/trainees", new Wire.NewTraineeBody(trainee), s.Token, ct);
    public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default) => Send<string>(HttpMethod.Post, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/pin", new { }, s.Token, ct);
    public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/release", new Wire.ReleaseBody(area, level, reason), s.Token, ct);
    public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/plans", new Wire.PlanBody(plan, on), s.Token, ct);
    public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        Send<ScenarioStats>(HttpMethod.Get, $"/api/v1/stats/steps/{Uri.EscapeDataString(plan)}/{Uri.EscapeDataString(step)}?from={Uri.EscapeDataString(Iso(fromUtc))}&to={Uri.EscapeDataString(Iso(toUtc))}", null, s.Token, ct);
    public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default) => Send<ProgressEventRecord[]>(HttpMethod.Get, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/events", null, s.Token, ct);

    // ⭐ CE-3567 (§50 PE-2) — the plans half
    public Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default) =>
        Send<PlanSummary[]>(HttpMethod.Get, "/api/v1/plans?includeRetired=" + (includeRetired ? "true" : "false"), null, s.Token, ct);
    public Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default) => Send<PlanPage>(HttpMethod.Get, $"/api/v1/plans/{Uri.EscapeDataString(id)}", null, s.Token, ct);
    public Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default) =>
        Send<PlanPage>(HttpMethod.Post, $"/api/v1/plans/{Uri.EscapeDataString(id)}", new Wire.CreatePlanBody(name), s.Token, ct);
    public Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default) =>
        Send<PlanPage>(HttpMethod.Put, $"/api/v1/plans/{Uri.EscapeDataString(draft.Id)}/draft", new Wire.SaveDraftBody(draft, expectedDraftVersion), s.Token, ct);
    public Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default) =>
        Send<PlanPage>(HttpMethod.Post, $"/api/v1/plans/{Uri.EscapeDataString(id)}/publish", new Wire.PublishBody(expectedVersion), s.Token, ct);
    public Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default) => Send<bool>(HttpMethod.Delete, $"/api/v1/plans/{Uri.EscapeDataString(id)}/draft", null, s.Token, ct);
    public Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"/api/v1/plans/{Uri.EscapeDataString(id)}/retire", new Wire.RetireBody(on), s.Token, ct);
    public Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default) =>
        Send<PlanPage>(HttpMethod.Post, $"/api/v1/plans/{Uri.EscapeDataString(id)}/take-installed", new { }, s.Token, ct);
    public Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default) => Send<ContentEntry[]>(HttpMethod.Get, "/api/v1/content", null, s.Token, ct);
    public Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default) =>
        Send<bool>(HttpMethod.Post, $"/api/v1/trainees/{Uri.EscapeDataString(key)}/release-step", new Wire.ReleaseStepBody(plan, step, reason), s.Token, ct);
    public Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default) =>
        Send<ProgressEventRecord[]>(HttpMethod.Get, $"/api/v1/events?from={Uri.EscapeDataString(Iso(fromUtc))}&to={Uri.EscapeDataString(Iso(toUtc))}&kind={Uri.EscapeDataString(kind ?? "")}&by={Uri.EscapeDataString(by ?? "")}", null, s.Token, ct);

    private static string Iso(DateTime utc) => utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture);

    private async Task<Result<T>> Send<T>(HttpMethod method, string path, object? body, SessionToken? token, CancellationToken ct) => (await Exchange<T>(method, path, body, token, ct).ConfigureAwait(false)).Result;

    private async Task<(bool NoContent, Result<T> Result)> Exchange<T>(HttpMethod method, string path, object? body, SessionToken? token, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, new Uri(_base, path.TrimStart('/')));
        if (token is { } t) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", t.Value);
        if (body is not null) req.Content = new StringContent(TrainingJson.Serialize(body), Encoding.UTF8, "application/json");
        try
        {
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (resp.StatusCode == HttpStatusCode.NoContent) return (true, default);
            if ((int)resp.StatusCode >= 500) return (false, Unavailable<T>());
            if (resp.StatusCode != HttpStatusCode.OK) return (false, Result<T>.Fail(RefusalCode.InvalidInput, $"The training server rejected the request ({(int)resp.StatusCode})."));
            byte[] bytes = await resp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
            return (false, TrainingJson.FromBytes<Result<T>>(bytes));
        }
        catch (HttpRequestException) { return (false, Unavailable<T>()); }
        catch (JsonException) { return (false, Unavailable<T>()); }   // not our server's body: the same as unreachable
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return (false, Unavailable<T>()); }   // the HttpClient's own timeout
    }

    private static Result<T> Unavailable<T>() => Result<T>.Fail(RefusalCode.Unavailable, UnreachableMessage);
}
