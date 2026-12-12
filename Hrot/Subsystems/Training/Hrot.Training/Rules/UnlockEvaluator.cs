using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>RE-7 / R-2: evaluates a clause from scratch each time — no stored "unlocked" flag is trusted. Pure: <c>now</c> is in the context.</summary>
public static class UnlockEvaluator
{
    /// <param name="subject">The step being asked about (a part's clause is asked once per step: <c>released</c> names a step or its level).</param>
    public static UnlockResult Evaluate(UnlockClause clause, RuleContext ctx, StepInfo subject)
    {
        switch (clause)
        {
            case Always: return Ok;
            case LevelHeld lh:
            {
                int held = Levels.Held(lh.Area, ctx.Attempts, ctx.Events).Level;
                return held >= lh.Level ? Ok
                    : No($"Needs level {I(lh.Level)} in {ctx.AreaOf(lh.Area).Name} (you hold {I(held)}).");
            }
            case StepPassed sp:
                return ctx.Passed(sp.Step) ? Ok : No($"Pass {sp.Step} first.");
            case PartComplete pc:
            {
                var part = ctx.Plan.Parts.FirstOrDefault(p => p.Id == pc.Part);
                if (part is null) return No($"Unknown part {pc.Part}.");
                var open = part.Steps.Where(s => !ctx.Passed(s.Id)).Select(s => s.Id).ToList();
                return open.Count == 0 ? Ok : No($"Finish part {pc.Part} first (still to pass: {string.Join(", ", open)}).");
            }
            case MetMalfunctions mm:
            {
                var met = new HashSet<string>(StringComparer.Ordinal);
                foreach (var a in ctx.Attempts) if (Counted.IsCounted(a)) foreach (var k in a.Malfunctions) met.Add(k);
                var missing = mm.Kinds.Where(k => !met.Contains(k)).ToList();
                return missing.Count == 0 ? Ok : No("Meet every fault first (still to meet: " + string.Join(", ", missing) + ").");
            }
            case Released:
                return ctx.Events.Any(e => e.Kind == "release" && Names(e, subject)) ? Ok : No("Needs an instructor's release.");
            case ProficiencyAtLeast pr:
                return Proficient(pr, ctx, subject);
            case AllOf all:
                foreach (var c in all.Clauses) { var r = Evaluate(c, ctx, subject); if (!r.Met) return r; }
                return Ok;
            case AnyOf any:
            {
                if (any.Clauses.Length == 0) return No("Nothing can open this.");
                var why = new List<string>();
                foreach (var c in any.Clauses) { var r = Evaluate(c, ctx, subject); if (r.Met) return Ok; why.Add(r.Reason); }
                return No("Needs one of: " + string.Join(" or ", why));
            }
            default:
                return No($"Unknown clause {clause.GetType().Name}.");
        }
    }

    private static UnlockResult Ok => new(true, "");
    private static UnlockResult No(string reason) => new(false, reason);
    private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

    private static bool Names(ProgressEventRecord e, StepInfo s)
    {
        string? step = EventPayload.Str(e, "step");
        if (step is not null)
        {
            string? plan = EventPayload.Str(e, "plan");   // ⭐ CE-3567 PE-14 — a release that names its plan opens THAT plan's step only (two plans may share a step id); older events name none
            return step == s.Step && (plan is null || plan == s.Plan);
        }
        return EventPayload.Str(e, "area") == s.Area && EventPayload.Int(e, "level") == s.Level;
    }

    private static UnlockResult Proficient(ProficiencyAtLeast pr, RuleContext ctx, StepInfo subject)
    {
        var pairs = new List<(string Skill, string Area)>();
        if (pr.SkillsOf is not null)
        {
            var of = ctx.StepOf(pr.SkillsOf);
            if (of is null) return No($"Unknown step {pr.SkillsOf}.");
            if (of.Skills.Length == 0) return No($"Step {pr.SkillsOf} trains no skills.");
            pairs.AddRange(of.Skills.Select(s => (s, of.Area)));
        }
        else
        {
            foreach (string s in pr.Skills)
                pairs.Add((s, ctx.Areas.Areas.FirstOrDefault(a => a.Skills.Any(k => k.Id == s))?.Id ?? subject.Area));
        }

        var why = new List<string>();
        foreach (var (skill, areaId) in pairs)
        {
            var area = ctx.AreaOf(areaId);
            double need = pr.AtLeast.Threshold(area.Params);
            double? have = Proficiency.Skill(area.Params, ctx.AttemptsOf(areaId), skill, ctx.Now);
            string name = area.Skills.FirstOrDefault(k => k.Id == skill)?.Name ?? skill;
            if (have is null) why.Add($"Needs {name} at {Proficiency.Fmt(need)} (not yet trained).");
            else if (have.Value < need) why.Add($"Needs {name} at {Proficiency.Fmt(need)} (now {Proficiency.Fmt(have.Value)}).");
        }
        return why.Count == 0 ? Ok : No(string.Join(" ", why));
    }
}
