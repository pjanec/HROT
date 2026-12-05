using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>
/// §5.5 / §13 / RE-8 — the offer for one plan: every step's state (open / locked / gated + why) and up to <c>maxSuggestions</c> recommendations. The same call
/// answers the station's list and re-checks a StartAttempt (R-2). Pure; <c>now</c> is in the context.
/// </summary>
public static class Recommender
{
    public static Result<RuleOffer> Offer(RuleContext ctx)
    {
        var plan = ctx.Plan;
        var settings = plan.Recommend ?? new RecommendSettings();
        var states = new List<StepState>(); var ordered = new List<(StepState State, StepInfo? Info)>();

        foreach (var part in plan.Parts)
        {
            var partClause = UnlockParser.ParseOptional(part.Unlock);
            if (!partClause.Ok) return Result<RuleOffer>.Fail(RefusalCode.InvalidInput, $"Part {part.Id}: {partClause.Refusal!.Message}");
            foreach (var step in part.Steps)
            {
                var stepClause = UnlockParser.ParseOptional(step.Unlock);
                if (!stepClause.Ok) return Result<RuleOffer>.Fail(RefusalCode.InvalidInput, $"Step {step.Id}: {stepClause.Refusal!.Message}");
                var info = ctx.StepOf(step.Id);
                StepState st;
                if (info is null)
                    st = new StepState(step.Id, false, false, ctx.Passed(step.Id), "This step is not in the catalogue.");
                else
                {
                    var pr = UnlockEvaluator.Evaluate(partClause.Value!, ctx, info);
                    var sr = pr.Met ? UnlockEvaluator.Evaluate(stepClause.Value!, ctx, info) : pr;
                    if (!sr.Met) st = new StepState(step.Id, false, false, ctx.Passed(step.Id), sr.Reason);
                    else if (info.IsRehearsal)
                    {
                        var g = RehearsalGate.State(ctx.AreaOf(info.Area).Params, ctx.AttemptsOf(info.Area), ctx.Events, info, ctx.Now);
                        st = new StepState(step.Id, true, !g.Open, ctx.Passed(step.Id), g.Open ? null : g.Sentence, g.OpensUtc);
                    }
                    else st = new StepState(step.Id, true, false, ctx.Passed(step.Id), null);
                }
                states.Add(st); ordered.Add((st, info));
            }
        }

        var recs = settings.Policy switch
        {
            "in-order" => InOrder(ordered, settings),
            "weakest-skill" => Weakest(ctx, ordered, settings),
            _ => null,
        };
        if (recs is null) return Result<RuleOffer>.Fail(RefusalCode.InvalidInput, $"Unknown recommend policy '{settings.Policy}'.");
        return Result<RuleOffer>.Success(new RuleOffer(states.ToArray(), recs.Take(Math.Max(0, settings.MaxSuggestions)).ToArray(), plan.Guided));
    }

    private static List<Recommendation> InOrder(List<(StepState State, StepInfo? Info)> ordered, RecommendSettings s) =>
        ordered.Where(o => o.State.Open && !o.State.Passed).Select(o => new Recommendation(o.State.Step, $"{o.State.Step} — next in the course")).ToList();

    private static List<Recommendation> Weakest(RuleContext ctx, List<(StepState State, StepInfo? Info)> ordered, RecommendSettings s)
    {
        var result = new List<Recommendation>();
        var open = ordered.Select((o, index) => (o.State, o.Info, Index: index)).Where(o => o.State.Open && o.Info is not null).ToList();

        // 1. an eligible rehearsal: the level is not held yet and he has reached the plan's rehearsalWhen
        foreach (var o in open.Where(o => o.Info!.IsRehearsal).OrderBy(o => o.Info!.Level).ThenBy(o => o.Index))
        {
            var area = ctx.AreaOf(o.Info!.Area);
            if (Levels.Held(area.Id, ctx.Attempts, ctx.Events).Level >= o.Info.Level) continue;
            var prof = Proficiency.Area(area, ctx.Attempts, ctx.Now);
            string? why = s.RehearsalWhen switch
            {
                "unlocked" => "it is open",
                "nearly" => prof.Readiness >= Readiness.Nearly ? "you are nearly ready" : null,
                _ => prof.Readiness == Readiness.Ready ? "you are ready" : null,
            };
            if (why is not null) result.Add(new Recommendation(o.State.Step, $"Rehearsal {o.State.Step} — {why} (proficiency {Proficiency.Fmt(prof.Value)})"));
        }

        // 2. training steps by need = 1 − the weakest skill (untrained = 0); ties: lower level · least recently attempted · plan order
        var training = new List<(StepState State, StepInfo Info, int Index, double Need, string? Weakest, double? WeakValue, DateTime Last)>();
        foreach (var o in open.Where(o => !o.Info!.IsRehearsal))
        {
            var info = o.Info!; var area = ctx.AreaOf(info.Area); var mine = ctx.AttemptsOf(info.Area);
            double min = info.Skills.Length == 0 ? 0 : double.MaxValue; string? weakest = null; double? weakValue = null;
            foreach (string skill in info.Skills)
            {
                double? v = Proficiency.Skill(area.Params, mine, skill, ctx.Now);
                double eff = v ?? 0;
                if (eff < min) { min = eff; weakest = skill; weakValue = v; }
            }
            var last = ctx.Attempts.Where(a => a.Plan.Id == ctx.Plan.Id && a.Plan.Step == info.Step).Select(a => (DateTime?)a.StartedUtc).Max() ?? DateTime.MinValue;
            training.Add((o.State, info, o.Index, 1 - min, weakest, weakValue, last));
        }
        foreach (var t in training.OrderByDescending(t => t.Need).ThenBy(t => t.Info.Level).ThenBy(t => t.Last).ThenBy(t => t.Index))
        {
            var area = ctx.AreaOf(t.Info.Area);
            string reason;
            if (t.Weakest is null) reason = $"{t.State.Step} — practice";
            else
            {
                string name = area.Skills.FirstOrDefault(k => k.Id == t.Weakest)?.Name ?? t.Weakest;
                reason = $"{t.State.Step} trains {name} ({(t.WeakValue is { } w ? Proficiency.Fmt(w) : "not yet trained")}), your weakest skill";
            }
            if (t.Last != DateTime.MinValue && (ctx.Now - t.Last).TotalDays >= s.StaleDays)
                reason += $"; not tried for {((int)(ctx.Now - t.Last).TotalDays).ToString(CultureInfo.InvariantCulture)} days";
            result.Add(new Recommendation(t.State.Step, reason));
        }
        return result;
    }
}
