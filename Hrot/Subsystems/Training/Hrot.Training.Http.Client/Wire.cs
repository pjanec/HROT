using Hrot.Training.Contracts;

namespace Hrot.Training.Http;

/// <summary>§30 HT-2 — the request bodies and the route constants both halves share, so the host and the client cannot drift.</summary>
public static class Wire
{
    public const string Sessions = "/api/v1/sessions";
    public const string SessionCurrent = "/api/v1/sessions/current";
    public const string Areas = "/api/v1/me/areas";
    public const string Briefing = "/api/v1/me/briefing";
    public const string Attempts = "/api/v1/attempts";
    public const string AttemptPreview = "/api/v1/attempts/preview";
    public const string Progress = "/api/v1/me/progress";
    public const string History = "/api/v1/me/history";
    public const string CheckIns = "/api/v1/checkins";
    public const string Stations = "/api/v1/stations";

    /// <summary>§30 HT-4 — the default long-poll hold (s) and the most a client may ask for.</summary>
    public const int DefaultWaitSeconds = 25, MaxWaitSeconds = 60;

    public sealed record LogInBody(string MilitaryId, string Pin, string Station);
    public sealed record StepBody(StepRef Step);
    public sealed record StartAttemptBody(StepRef Step, RunStamp Run, AttemptId Id);
    public sealed record DraftBody(AttemptDraft Draft);
    public sealed record CheckInBody(CheckInRequest Request);
    public sealed record ReasonBody(string Reason);
    public sealed record LostBody(bool Lost);
    // ⭐ CE-4753 part A (§36 IA-6) — the instructor routes' bodies
    public sealed record InstructorLogInBody(string Login, string Password);
    public sealed record ReleaseBody(string Area, int Level, string Reason);
    public sealed record PlanBody(string Plan, bool On);
    public sealed record NewTraineeBody(NewTrainee Trainee);
    // ⭐ CE-3567 (§50 PE-2) — the plan routes' bodies
    public sealed record CreatePlanBody(string Name);
    public sealed record SaveDraftBody(PlanRecord Draft, int ExpectedDraftVersion);
    public sealed record PublishBody(int ExpectedVersion);
    public sealed record RetireBody(bool On);
    public sealed record ReleaseStepBody(string Plan, string Step, string Reason);
}
