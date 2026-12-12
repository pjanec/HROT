using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Hrot.Training;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

namespace Hrot.Training.Station
{
    /// <summary>⭐ CE-4727 MR-1 — one attempt of a <c>history</c> row: <c>ago</c> is relative to the run's (frozen) training clock; <c>scores</c> are indicator id ⇒ score (default: 1 for a go, 0.3 otherwise).</summary>
    public sealed record HistoryAttempt(string Step, string? Plan, Outcome Outcome, TimeSpan Ago, IReadOnlyDictionary<string, double> Scores, IReadOnlyList<string>? Malfunctions = null);   // ⭐ CE-2515 C: the malfunction kinds the seeded attempt met

    /// <summary>⭐ CE-4727 MR-1 — one progress event of a <c>history</c> row (levelSet · release · levelReset …).</summary>
    public sealed record HistoryEvent(string Kind, string? Area, int? Level, string? Step, TimeSpan Ago);

    /// <summary>⭐ CE-4727 MR-1 — a plan fixture: a copy of plan <see cref="From"/> under <see cref="Id"/> (guided or not) that the trainee follows ALONE from then on. Never edits a seeded plan.</summary>
    public sealed record HistoryPlan(string Id, string From, bool Guided);

    /// <summary>⭐ CE-4727 MR-1 — the <c>history</c> row: what the trainee has already done, written through <c>ITrainingStore</c> into the run's temp store.</summary>
    public sealed record HistoryAction(string Trainee, HistoryPlan? Plan, IReadOnlyList<HistoryAttempt> Attempts, IReadOnlyList<HistoryEvent> Events);

    /// <summary>
    /// ⭐ CE-4727 MR-1 (DESIGN_Training_Data_And_Rules §35) — the <c>history</c> writer: records the trainee "already has", written through <see cref="ITrainingStore"/>. The catalogue
    /// fills <c>area</c> / <c>level</c> / <c>kind</c> / <c>runKey</c>; times are relative to the host's training clock (<c>ago</c>). A plan fixture copies a seeded plan under a new id
    /// (guided or not) and makes the trainee follow ONLY that one — a seeded plan is never edited.
    /// ⭐ CE-3566 (§49 DM-6) — MOVED here from the editor so every host shares it: a verify run's <c>history</c> do-row and the demo trainees' seed (<see cref="DemoHistory"/>)
    /// are the SAME parser and the SAME writer.
    /// </summary>
    public static class TrainingHistory
    {
        /// <summary>⭐ The ONE parser of a history object: <c>{trainee, plan?: {id, from, guided?}, attempts?: [{step, outcome, ago?, plan?, scores?, malfunctions?}], events?: [{kind, area?, level?, step?, ago?}]}</c>.
        /// Null (with <paramref name="problems"/>) when it is not one.</summary>
        public static HistoryAction? Parse(JsonNode? node, string where, List<string> problems)
        {
            if (node is not JsonObject h) { problems.Add($"{where}: history is {{trainee, plan?, attempts?, events?}}"); return null; }
            foreach (var (k, _) in h) if (k is not ("trainee" or "plan" or "attempts" or "events")) problems.Add($"{where}: history: unknown key '{k}'");
            string? trainee = h["trainee"] is JsonValue tv && tv.TryGetValue<string>(out var ts) && ts.Length > 0 ? ts : null;
            if (trainee is null) problems.Add($"{where}: history.trainee is a trainee key");
            HistoryPlan? plan = null;
            if (h["plan"] is { } pn)
            {
                if (pn is JsonObject po && po["id"] is JsonValue pid && pid.TryGetValue<string>(out var pids) && pids.Length > 0 && po["from"] is JsonValue pf && pf.TryGetValue<string>(out var pfs) && pfs.Length > 0)
                {
                    foreach (var (k, _) in po) if (k is not ("id" or "from" or "guided")) problems.Add($"{where}: history.plan: unknown key '{k}'");
                    plan = new HistoryPlan(pids, pfs, po["guided"] is JsonValue gv && gv.TryGetValue<bool>(out var g) && g);
                }
                else problems.Add($"{where}: history.plan is {{id, from, guided?}}");
            }
            var attempts = new List<HistoryAttempt>();
            if (h["attempts"] is { } an)
            {
                if (an is not JsonArray aa) problems.Add($"{where}: history.attempts is a list");
                else for (int i = 0; i < aa.Count; i++)
                {
                    string at = $"{where}: history.attempts[{i}]";
                    if (aa[i] is not JsonObject ao) { problems.Add($"{at} is not an object"); continue; }
                    foreach (var (k, _) in ao) if (k is not ("step" or "outcome" or "ago" or "plan" or "scores" or "malfunctions")) problems.Add($"{at}: unknown key '{k}'");
                    string? step = ao["step"] is JsonValue sv && sv.TryGetValue<string>(out var ss) && ss.Length > 0 ? ss : null;
                    if (step is null) problems.Add($"{at}: step is a plan step id");
                    Outcome outcome = default; bool okOutcome = ao["outcome"] is JsonValue ovv && ovv.TryGetValue<string>(out var os) && Enum.TryParse(os, ignoreCase: true, out outcome);
                    if (!okOutcome) problems.Add($"{at}: outcome is go, noGo, aborted or abandoned");
                    var ago = AgoOf(ao["ago"], at, problems);
                    var scores = new Dictionary<string, double>(StringComparer.Ordinal);
                    if (ao["scores"] is { } sn)
                    {
                        if (sn is JsonObject so) { foreach (var (k, v) in so) if (v is JsonValue vv && vv.TryGetValue<double>(out var d) && d is >= 0 and <= 1) scores[k] = d; else problems.Add($"{at}: scores.{k} is a number 0…1"); }
                        else problems.Add($"{at}: scores is {{indicator id: 0…1}}");
                    }
                    var met = new List<string>();
                    if (ao["malfunctions"] is { } mn)
                    {
                        if (mn is JsonArray ma && ma.All(x => x is JsonValue xv && xv.TryGetValue<string>(out var xs) && xs.Length > 0)) met.AddRange(ma.Select(x => x!.GetValue<string>()));
                        else problems.Add($"{at}: malfunctions is a list of kind names");
                    }
                    if (step is not null && okOutcome && ago is { } agoV) attempts.Add(new HistoryAttempt(step, ao["plan"]?.ToString(), outcome, agoV, scores, met));
                }
            }
            var events = new List<HistoryEvent>();
            if (h["events"] is { } en)
            {
                if (en is not JsonArray ea) problems.Add($"{where}: history.events is a list");
                else for (int i = 0; i < ea.Count; i++)
                {
                    string at = $"{where}: history.events[{i}]";
                    if (ea[i] is not JsonObject eo) { problems.Add($"{at} is not an object"); continue; }
                    foreach (var (k, _) in eo) if (k is not ("kind" or "area" or "level" or "step" or "ago")) problems.Add($"{at}: unknown key '{k}'");
                    string? kind = eo["kind"] is JsonValue kv && kv.TryGetValue<string>(out var ks) && ks.Length > 0 ? ks : null;
                    if (kind is null) problems.Add($"{at}: kind is an event kind (levelSet, release, levelReset …)");
                    int? level = eo["level"] is JsonValue lv && lv.TryGetValue<int>(out var li) ? li : null;
                    if (eo["level"] is not null && level is null) problems.Add($"{at}: level is a number");
                    var ago = AgoOf(eo["ago"], at, problems);
                    if (kind is not null && ago is { } agoV) events.Add(new HistoryEvent(kind, eo["area"]?.ToString(), level, eo["step"]?.ToString(), agoV));
                }
            }
            if (trainee is null) return null;
            return new HistoryAction(trainee, plan, attempts, events);
        }

        /// <summary>An ISO-8601 duration (<c>PT1H</c>, <c>P60D</c>); absent = zero.</summary>
        public static TimeSpan? AgoOf(JsonNode? n, string where, List<string> problems)
        {
            if (n is null) return TimeSpan.Zero;
            try { if (n is JsonValue v && v.TryGetValue<string>(out var text)) return System.Xml.XmlConvert.ToTimeSpan(text); }
            catch (Exception e) when (e is FormatException or OverflowException) { }
            problems.Add($"{where}: ago '{n}' is not an ISO-8601 duration (PT1H, P60D)");
            return null;
        }

        /// <summary>Applies <paramref name="h"/>; returns the problems (empty = all written).</summary>
        public static IReadOnlyList<string> Apply(TrainingHost host, HistoryAction h)
        {
            var problems = new List<string>();
            var store = host.Store;
            var trainee = store.Trainee(h.Trainee);
            if (!trainee.Ok) { problems.Add($"no trainee '{h.Trainee}' in the run's store"); return problems; }
            var now = host.Clock.UtcNow;

            if (h.Plan is { } fixture)
            {
                var from = store.Plan(fixture.From);
                if (!from.Ok) { problems.Add($"plan fixture: no plan '{fixture.From}'"); return problems; }
                var copy = from.Value! with { Id = fixture.Id, Version = 1, Name = fixture.Id, Guided = fixture.Guided };
                var put = store.PutPlan(copy, 0);
                if (!put.Ok && put.Refusal!.Code != RefusalCode.StaleWrite) { problems.Add($"plan fixture: {put.Refusal.Message}"); return problems; }
                var t = store.Trainee(h.Trainee).Value!;
                var assigned = store.PutTrainee(t with { Plans = new[] { fixture.Id } }, t.Version);
                if (!assigned.Ok) { problems.Add($"plan fixture: {assigned.Refusal!.Message}"); return problems; }
                trainee = store.Trainee(h.Trainee);
            }

            int n = store.Attempts(h.Trainee).Value?.Length ?? 0;
            foreach (var a in h.Attempts)
            {
                string? planId = a.Plan ?? trainee.Value!.Plans.FirstOrDefault(p => host.Catalogue.Step(p, a.Step) is not null);
                var info = planId is null ? null : host.Catalogue.Step(planId, a.Step);
                var plan = planId is null ? null : store.Plan(planId).Value;
                if (info is null || plan is null) { problems.Add($"attempt {a.Step}: no plan of {h.Trainee} holds that step in the catalogue"); continue; }
                var st = plan.Parts.SelectMany(p => p.Steps).First(s => s.Id == a.Step);
                string path = st.Run?.Scenario ?? st.Scenario ?? "";
                var catalogued = host.Catalogue.Scenario(path);
                // ⭐ CE-3566 — an EPISODE step (run.episode, no scenario) is judged by its course's per-trainee evaluation, as a real episode attempt is (TrainingFlow.Episodes: MemberMacro);
                //   🔴 before, it got no indicator at all, so a history of drone courses left every drone skill at 0
                string? course = path.Length == 0 ? st.Run?.Episode : null;
                var macro = course is not null ? host.Headers.EpisodeEvaluation(course) : host.Headers.Resolve(path) is { Ok: true } r ? Result<MacroTraining>.Success(r.Value!.Macro) : Result<MacroTraining>.Fail(RefusalCode.NotFound, path);
                if (course is not null) path = course;
                var indicators = new List<IndicatorValue>();
                foreach (var ind in macro.Ok ? macro.Value!.Indicators : Array.Empty<MacroIndicator>())
                {
                    double score = a.Scores.TryGetValue(ind.Id, out var given) ? given : a.Outcome == Outcome.Go ? 1.0 : 0.3;
                    indicators.Add(new IndicatorValue { Id = ind.Id, Skill = ind.Skill, Score = score, Unit = ind.Unit, State = score >= 0.6 ? "Achieved" : "Failed" });
                }
                foreach (var extra in a.Scores.Where(k => indicators.All(i => i.Id != k.Key)))
                    problems.Add($"attempt {a.Step}: the scenario names no indicator '{extra.Key}'");
                n++;
                string id = $"hist-{h.Trainee}-{n:0000}";
                var ended = now - a.Ago;
                var rec = new AttemptRecord
                {
                    Id = id, Trainee = h.Trainee, Unit = trainee.Value!.Unit, Station = "history", Plan = new PlanStamp { Id = plan.Id, Version = plan.Version, Step = a.Step },
                    Run = new ScenarioRunStamp(id, course is not null ? host.Headers.Course(course) : new ContentRef(path, catalogued?.TrainingVersion ?? 0, catalogued?.ContentHash ?? "")), RunKey = id,   // ⭐ CE-3566 — a course's own ref
                    Area = info.Area, Level = info.Level, Kind = info.Kind, StartedUtc = ended.AddMinutes(-2), EndedUtc = ended, Outcome = a.Outcome, EndReason = "history",
                    RootScore = indicators.Count == 0 ? (a.Outcome == Outcome.Go ? 1.0 : 0.3) : indicators.Average(i => i.Score), Indicators = indicators.ToArray(),
                    Malfunctions = a.Malfunctions?.ToArray() ?? Array.Empty<string>(),   // ⭐ CE-2515 C
                };
                var appended = store.AppendAttempt(rec);
                if (!appended.Ok) problems.Add($"attempt {a.Step}: {appended.Refusal!.Message}");
            }

            int e = 0;
            foreach (var ev in h.Events)
            {
                var payload = new Dictionary<string, object?>();
                if (ev.Area is not null) payload["area"] = ev.Area;
                if (ev.Level is { } level) payload["level"] = level;
                if (ev.Step is not null) payload["step"] = ev.Step;
                e++;
                var appended = store.AppendEvent(new ProgressEventRecord
                {
                    Id = $"hist-ev-{h.Trainee}-{e:0000}-{(now - ev.Ago).Ticks}", Trainee = h.Trainee, Utc = now - ev.Ago, By = "system", Kind = ev.Kind,
                    Payload = JsonSerializer.SerializeToElement(payload),
                });
                if (!appended.Ok) problems.Add($"event {ev.Kind}: {appended.Refusal!.Message}");
            }
            return problems;
        }
    }
}
