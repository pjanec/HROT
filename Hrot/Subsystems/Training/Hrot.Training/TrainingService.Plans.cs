using System.Text.Json;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;

namespace Hrot.Training;

/// <summary>
/// ⭐ CE-3567 (DESIGN_Training_Data_And_Rules §50) — the PLANS half of the instructor face: list, read, create, save a draft, check and publish, discard, retire, take the installed copy, list the content, release a step,
/// list the audit events. ONE check (<see cref="PlanCheck"/>) serves the grid, the editor and Publish; the store keeps the published plan, its DRAFT beside it and the release's INSTALLED copy; only an Admin writes (PE-8);
/// every write is an event with <c>TraineeKey = "-"</c> (PE-13). Synchronous behind the same lock as the rest; <see cref="EmbeddedTrainingService"/> puts each call on the thread pool.
/// </summary>
public sealed partial class TrainingService
{
    /// <summary>The key plan events are filed under (they belong to no trainee); the Audit page lists them for everyone.</summary>
    public const string PlanEventKey = "-";

    private static bool IsAdmin(InstructorRecord i) => string.Equals(i.Role, AdminRole, StringComparison.OrdinalIgnoreCase);

    private static Result<T> NotAdmin<T>() => No<T>(RefusalCode.NotAllowed, "Only an administrator can change plans.");

    /// <summary>Per plan, per step: the attempts (and trainees) that name it — one pass over every trainee's history.</summary>
    private Dictionary<string, Dictionary<string, StepUse>> UsageAll()
    {
        var counts = new Dictionary<string, Dictionary<string, (int Attempts, HashSet<string> Who)>>(StringComparer.Ordinal);
        foreach (var t in _store.Trainees(includeDeleted: true))
            foreach (var a in _store.Attempts(t.Key).Value ?? Array.Empty<AttemptRecord>())
            {
                if (!counts.TryGetValue(a.Plan.Id, out var steps)) counts[a.Plan.Id] = steps = new Dictionary<string, (int, HashSet<string>)>(StringComparer.Ordinal);
                steps.TryGetValue(a.Plan.Step, out var c);
                (c.Who ??= new HashSet<string>(StringComparer.Ordinal)).Add(t.Key);
                steps[a.Plan.Step] = (c.Attempts + 1, c.Who);
            }
        return counts.ToDictionary(p => p.Key, p => p.Value.ToDictionary(s => s.Key, s => new StepUse(s.Key, s.Value.Attempts, s.Value.Who.Count), StringComparer.Ordinal), StringComparer.Ordinal);
    }

    private PlanProblem[] ProblemsOf(PlanRecord shown, PlanRecord? published, Dictionary<string, StepUse>? uses) =>
        PlanCheck.Check(shown, _steps, Areas(), uses, published);

    private bool InstalledDiffers(PlanRecord? published)
    {
        if (published is null) return false;
        var installed = _store.Installed(published.Id);
        if (!installed.Ok) return false;
        static string Shape(PlanRecord p) => TrainingJson.Serialize(p with { Version = 0, Retired = false });
        return Shape(installed.Value!) != Shape(published);
    }

    private PlanPage PageOf(string id, bool canEdit, Dictionary<string, Dictionary<string, StepUse>>? usage = null)
    {
        var published = _store.Plan(id).Value; var draft = _store.Draft(id).Value;
        usage ??= UsageAll();
        usage.TryGetValue(id, out var uses);
        var shown = draft ?? published!;
        var problems = ProblemsOf(shown, draft is null ? null : published, uses);
        var stepUse = (uses ?? new Dictionary<string, StepUse>()).Values.OrderBy(u => u.Step, StringComparer.Ordinal).ToArray();
        return new PlanPage(published, draft, problems, stepUse, canEdit, InstalledDiffers(published), draft is null ? null : _store.DraftSavedUtc(id));
    }

    private static int StepCount(PlanRecord p) => p.Parts.Sum(x => x.Steps.Length);

    // ───────────────────────────── reads (any signed-in instructor) ─────────────────────────────

    public Result<PlanSummary[]> ListPlans(InstructorSession s, bool includeRetired)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<PlanSummary[]>(who.Refusal!);
            var usage = UsageAll();
            var published = _store.Plans().ToDictionary(p => p.Id, StringComparer.Ordinal);
            var drafts = _store.Drafts().ToDictionary(p => p.Id, StringComparer.Ordinal);
            var trainees = _store.Trainees(includeDeleted: false).Where(t => InScope(who.Value!.Who, t.Unit)).ToArray();
            var rows = new List<PlanSummary>();
            foreach (string id in published.Keys.Concat(drafts.Keys).Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal))
            {
                published.TryGetValue(id, out var p); drafts.TryGetValue(id, out var d);
                if (!includeRetired && p is { Retired: true }) continue;
                var shown = d ?? p!;
                usage.TryGetValue(id, out var uses);
                var problems = ProblemsOf(shown, d is null ? null : p, uses);
                rows.Add(new PlanSummary(id, shown.Name, p?.Version ?? 0, StepCount(p ?? shown), trainees.Count(t => t.Plans.Contains(id)), d is not null,
                                         problems.Count(x => x.IsError), problems.Count(x => !x.IsError), p?.Retired ?? false, InstalledDiffers(p), d is null ? null : _store.DraftSavedUtc(id)));
            }
            return Result<PlanSummary[]>.Success(rows.ToArray());
        }
    }

    public Result<PlanPage> GetPlan(InstructorSession s, string id)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<PlanPage>(who.Refusal!);
            if (!_store.Plan(id ?? "").Ok && !_store.Draft(id ?? "").Ok) return No<PlanPage>(RefusalCode.NotFound, $"There is no plan '{id}'.");
            return Result<PlanPage>.Success(PageOf(id!, IsAdmin(who.Value!.Who)));
        }
    }

    public Result<ContentEntry[]> ListContent(InstructorSession s)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<ContentEntry[]>(who.Refusal!);
            return Result<ContentEntry[]>.Success(_steps.Content());
        }
    }

    // ───────────────────────────── writes (an Admin only, PE-8) ─────────────────────────────

    private Result<InstructorState> AdminOf(InstructorSession s)
    {
        var who = AuthInstructor(s); if (!who.Ok) return who;
        return IsAdmin(who.Value!.Who) ? who : No<InstructorState>(RefusalCode.NotAllowed, "Only an administrator can change plans.");
    }

    public Result<PlanPage> CreatePlan(InstructorSession s, string id, string name)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<PlanPage>(who.Refusal!);
            if (!SafeKey.IsSafe(id) || id.Any(char.IsWhiteSpace)) return No<PlanPage>(RefusalCode.InvalidInput, $"'{id}' is not a valid plan id (letters, digits, - _ . only; no spaces).");
            if (string.IsNullOrWhiteSpace(name)) return No<PlanPage>(RefusalCode.InvalidInput, "A plan needs a name.");
            if (_store.Plan(id).Ok || _store.Draft(id).Ok) return No<PlanPage>(RefusalCode.AlreadyExists, $"A plan '{id}' exists.");
            var put = _store.PutDraft(new PlanRecord { Id = id, Name = name.Trim() }, 0);
            if (!put.Ok) return No<PlanPage>(put.Refusal!);
            var ev = Event(who.Value!, PlanEventKey, "planCreate", new { plan = id, name = name.Trim() });
            return ev.Ok ? Result<PlanPage>.Success(PageOf(id, true)) : No<PlanPage>(ev.Refusal!);
        }
    }

    public Result<PlanPage> SaveDraft(InstructorSession s, PlanRecord draft, int expectedDraftVersion)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<PlanPage>(who.Refusal!);
            if (draft is null || !SafeKey.IsSafe(draft.Id)) return No<PlanPage>(RefusalCode.InvalidInput, $"'{draft?.Id}' is not a valid plan id.");
            if (!_store.Plan(draft.Id).Ok && !_store.Draft(draft.Id).Ok) return No<PlanPage>(RefusalCode.NotFound, $"There is no plan '{draft.Id}'.");
            var put = _store.PutDraft(draft, expectedDraftVersion);
            return put.Ok ? Result<PlanPage>.Success(PageOf(draft.Id, true)) : No<PlanPage>(put.Refusal!);
        }
    }

    public Result<PlanPage> PublishPlan(InstructorSession s, string id, int expectedVersion)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<PlanPage>(who.Refusal!);
            var draft = _store.Draft(id ?? "");
            if (!draft.Ok) return No<PlanPage>(RefusalCode.NotFound, $"Plan '{id}' has no draft to publish.");
            var published = _store.Plan(id!).Value;
            var usage = UsageAll(); usage.TryGetValue(id!, out var uses);
            var errors = ProblemsOf(draft.Value!, published, uses).Where(p => p.IsError).ToArray();
            if (errors.Length > 0)   // PE-3: any error refuses, nothing written
                return No<PlanPage>(RefusalCode.InvalidInput, $"The draft has {I(errors.Length)} {(errors.Length == 1 ? "error" : "errors")}: " + string.Join(" ", errors.Take(3).Select(e => (e.Where.Length > 0 ? e.Where + ": " : "") + e.Text)));
            var put = _store.PutPlan(draft.Value! with { Retired = published?.Retired ?? false }, expectedVersion);
            if (!put.Ok) return No<PlanPage>(put.Refusal!);
            _store.DeleteDraft(id!);
            var ev = Event(who.Value!, PlanEventKey, "planPublish", new { plan = id, version = put.Value });
            return ev.Ok ? Result<PlanPage>.Success(PageOf(id!, true)) : No<PlanPage>(ev.Refusal!);
        }
    }

    public Result<bool> DiscardDraft(InstructorSession s, string id)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<bool>(who.Refusal!);
            var del = _store.DeleteDraft(id ?? "");
            if (!del.Ok) return del;
            return Event(who.Value!, PlanEventKey, "planDiscard", new { plan = id });
        }
    }

    public Result<bool> RetirePlan(InstructorSession s, string id, bool on)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<bool>(who.Refusal!);
            var p = _store.Plan(id ?? "");
            if (!p.Ok) return No<bool>(RefusalCode.NotFound, $"There is no published plan '{id}' to retire.");
            if (p.Value!.Retired == on) return Result<bool>.Success(true);
            var put = _store.PutPlan(p.Value with { Retired = on }, p.Value.Version);
            if (!put.Ok) return No<bool>(put.Refusal!);
            return Event(who.Value!, PlanEventKey, "planRetire", new { plan = id, version = put.Value, retired = on });
        }
    }

    public Result<PlanPage> TakeInstalled(InstructorSession s, string id)
    {
        lock (_gate)
        {
            Sweep();
            var who = AdminOf(s); if (!who.Ok) return No<PlanPage>(who.Refusal!);
            var installed = _store.Installed(id ?? "");
            if (!installed.Ok) return No<PlanPage>(installed.Refusal!);
            int have = _store.Draft(id!).Value?.Version ?? 0;
            var put = _store.PutDraft(installed.Value! with { Retired = false }, have);
            return put.Ok ? Result<PlanPage>.Success(PageOf(id!, true)) : No<PlanPage>(put.Refusal!);
        }
    }

    // ───────────────────────────── PE-14 / PE-15 ─────────────────────────────

    public Result<bool> ReleaseStep(InstructorSession s, string key, string plan, string step, string reason)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<bool>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<bool>(t.Refusal!);
            if (string.IsNullOrWhiteSpace(reason)) return No<bool>(RefusalCode.InvalidInput, "A reason is required to release a step.");
            var p = _store.Plan(plan ?? "");
            if (!p.Ok) return No<bool>(RefusalCode.NotFound, $"There is no plan '{plan}'.");
            if (!p.Value!.Parts.Any(x => x.Steps.Any(st => st.Id == step))) return No<bool>(RefusalCode.UnknownStep, $"Plan {plan} has no step '{step}'.");
            if (!t.Value!.Plans.Contains(plan!)) return No<bool>(RefusalCode.InvalidInput, $"Plan {plan} is not assigned to this trainee.");
            var payload = new { plan, step, reason = reason.Trim() };
            var shut = StillShutAfter(t.Value!, plan!, step!, payload);
            if (!shut.Ok) return No<bool>(shut.Refusal!);
            if (shut.Value is { } why) return No<bool>(RefusalCode.InvalidInput, $"A release does not open {step}: its unlock rule names no instructor's release ({why}) — add \"Released\" to the rule in the plan.");
            return Event(who.Value!, key, "release", payload);
        }
    }

    /// <summary>⭐ CE-6653 — would the step be open with this release? Null = yes; else why it stays shut. ⛔ A release only opens a step whose rule names it
    /// (or a rehearsal's cool-down, RE-5): writing the event anyway told the instructor <i>Opens RR-2 now</i> and changed nothing.</summary>
    private Result<string?> StillShutAfter(TraineeRecord t, string plan, string step, object payload)
    {
        var (attempts, events) = History(t.Key);
        var probe = new ProgressEventRecord { Id = "probe", Trainee = t.Key, Utc = _clock.UtcNow, Kind = "release", Payload = System.Text.Json.JsonSerializer.SerializeToElement(payload, System.Text.Json.JsonSerializerOptions.Default) };   // the same bytes the real event is written with
        var offers = OffersOf(t, attempts, events.Append(probe).ToArray(), _clock.UtcNow);
        if (!offers.Ok) return No<string?>(offers.Refusal!);
        foreach (var po in offers.Value!)
        {
            if (po.Plan.Id != plan) continue;
            foreach (var st in po.Offer.Steps)
                if (st.Step == step) return Result<string?>.Success(st.Open || st.Passed ? null : st.Reason ?? "it stays locked");
        }
        return Result<string?>.Success(null);
    }

    public Result<ProgressEventRecord[]> ListEvents(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<ProgressEventRecord[]>(who.Refusal!);
            var all = _store.AllEvents();
            if (!all.Ok) return No<ProgressEventRecord[]>(all.Refusal!);
            var units = _store.Trainees(includeDeleted: true).ToDictionary(t => t.Key, t => t.Unit, StringComparer.Ordinal);
            bool Visible(ProgressEventRecord e) => e.Trainee == PlanEventKey || (units.TryGetValue(e.Trainee, out string? unit) ? InScope(who.Value!.Who, unit) : IsAdmin(who.Value!.Who));
            var rows = all.Value!.Where(e => e.Utc >= fromUtc && e.Utc <= toUtc && Visible(e)
                                             && (string.IsNullOrEmpty(kind) || e.Kind == kind)
                                             && (string.IsNullOrEmpty(by) || e.By == by || e.By == "instructor:" + by))
                                 .OrderByDescending(e => e.Utc).ThenByDescending(e => e.Id, StringComparer.Ordinal).ToArray();
            return Result<ProgressEventRecord[]>.Success(rows);
        }
    }

    /// <summary>PE-14 — a trainee's plans exactly as the station's offer computes them (<see cref="OffersOf"/>), for the trainee page's Plans tab.</summary>
    private TraineePlan[] PlansOf(TraineeRecord t, AttemptRecord[] attempts, ProgressEventRecord[] events, DateTime now)
    {
        var offers = OffersOf(t, attempts, events, now);
        if (!offers.Ok) return Array.Empty<TraineePlan>();   // an unparseable plan is the plan check's to name, not this page's to fail on
        var list = new List<TraineePlan>();
        foreach (var po in offers.Value!)
        {
            var steps = po.Offer.Steps.Select(st =>
            {
                var o = MapStep(po, st, attempts);
                return new TraineePlanStep(st.Step, o.Title, po.Ctx.StepOf(st.Step)?.Area ?? "", o.Level, o.Kind, st.Passed, st.Open, st.Gated, st.Reason, o.Attempts, o.Best);
            }).ToArray();
            list.Add(new TraineePlan(po.Plan.Id, po.Plan.Name, po.Plan.Version, steps, po.Offer.Recommended.FirstOrDefault()?.Step ?? ""));
        }
        return list.ToArray();
    }
}
