using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Hrot.Training;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ CE-4727 MR-1 (DESIGN_Training_Data_And_Rules §35) — the <c>history</c> do-row: records the trainee "already has", written into the RUN's temp store through
    /// <see cref="ITrainingStore"/> (the verify run's host is fresh, TG-5: never production data). The catalogue fills <c>area</c> / <c>level</c> / <c>kind</c> /
    /// <c>runKey</c>; times are relative to the run's training clock (<c>ago</c>). A plan fixture copies a seeded plan under a new id (guided or not) and makes the trainee
    /// follow ONLY that one — a seeded plan is never edited.
    /// </summary>
    public static class TrainingHistory
    {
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
                string path = plan.Parts.SelectMany(p => p.Steps).First(s => s.Id == a.Step) is { } st ? st.Run?.Scenario ?? st.Scenario ?? "" : "";
                var catalogued = host.Catalogue.Scenario(path);
                var macro = host.Headers.Resolve(path);
                var indicators = new List<IndicatorValue>();
                foreach (var ind in macro.Ok ? macro.Value!.Macro.Indicators : Array.Empty<MacroIndicator>())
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
                    Run = new ScenarioRunStamp(id, new ContentRef(path, catalogued?.TrainingVersion ?? 0, catalogued?.ContentHash ?? "")), RunKey = id,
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
