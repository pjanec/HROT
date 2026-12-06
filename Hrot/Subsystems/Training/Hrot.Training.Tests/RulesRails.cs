using Hrot.Training.Contracts;
using Hrot.Training.Rules;
using static Hrot.Training.Tests.RulesKit;

namespace Hrot.Training.Tests;

/// <summary>CE-4718 — proficiency, levels and the rehearsal gate (DESIGN_Training_Data_And_Rules §20). Inputs are tables; <c>now</c> is an argument.</summary>
public class RulesRails
{
    /// <summary>⭐ CE-4744 B-6 (L-1) — the instructor's "most failed" counts an indicator's attempts WITHOUT the ones that ended before the trainee joined: 1 Failed of 2 observed = 1/2, not 1/3. 🔴 Red-proof: the filter removed ⇒ total 3 ⇒ red.</summary>
    [Fact]
    public void MostFailed_Denominator_SkipsNotObserved()
    {
        IndicatorValue I(string state) => new() { Id = "cp", Skill = "navigation.route", Score = state == "Achieved" ? 1 : 0, State = state };
        AttemptRecord A(int n, string state) => Att(Day0.AddMinutes(n), Outcome.Go) with { Plan = new PlanStamp { Id = "p", Version = 1, Step = "S" }, Indicators = new[] { I(state) }, EndedUtc = Day0.AddMinutes(n + 5) };
        var st = InstructorStats.Stats("p", "S", new[] { A(0, "Failed"), A(10, "Achieved"), A(20, "NotObserved") }, Day0.AddDays(-1), Day0.AddDays(1));
        var cp = Assert.Single(st.MostFailed);
        Assert.Equal((1, 2), (cp.Failed, cp.Of));
    }

    /// <summary>⭐ CE-4744 B-6 (L-1) — a step that ENDED BEFORE he joined (<c>State = "NotObserved"</c>) is left out of a skill's score, not averaged in as a 0. 🔴 Red-proof: the skip removed ⇒ 0.5 not 1.0 ⇒ red.</summary>
    [Fact]
    public void SkillScore_SkipsNotObserved()
    {
        var a = Score(Day0, 1.0) with
        {
            Indicators = new[]
            {
                new IndicatorValue { Id = "step-1", Skill = "navigation.route", Score = 0, State = "NotObserved" },
                new IndicatorValue { Id = "step-2", Skill = "navigation.route", Score = 1, State = "Achieved" },
            },
        };
        Assert.Equal(1.0, Counted.SkillScore(a, "navigation.route")!.Value, 9);
        var onlyMissed = a with { Indicators = new[] { new IndicatorValue { Id = "step-1", Skill = "navigation.route", Score = 0, State = "NotObserved" } } };
        Assert.Null(Counted.SkillScore(onlyMissed, "navigation.route"));
    }

    [Fact]
    public void Proficiency_Ewma()
    {
        var p = Params(0.3);
        var now = Day0.AddMinutes(5 * 3);   // no fade worth speaking of: use the exact last end time
        var a = new[] { Score(Day0, 0.5), Score(Day0.AddMinutes(10), 0.7), Score(Day0.AddMinutes(20), 0.9) };
        double? v = Proficiency.Skill(p, a, "navigation.route", a[2].EndedUtc);
        Assert.Equal(0.662, v!.Value, 9);

        // Go, NoGo, Go from nothing: p0 = s0 ; p1 = α s1 + (1-α) p0 ; p2 = α s2 + (1-α) p1
        var b = new[] { Score(Day0, 0.9), Score(Day0.AddMinutes(10), 0.2, Outcome.NoGo), Score(Day0.AddMinutes(20), 0.8) };
        double p1 = 0.3 * 0.2 + 0.7 * 0.9, p2 = 0.3 * 0.8 + 0.7 * p1;
        Assert.Equal(p2, Proficiency.Skill(p, b, "navigation.route", b[2].EndedUtc)!.Value, 9);

        // an Aborted / Abandoned between them changes nothing; attempt order in the list does not matter
        var c = new[] { b[2], Score(Day0.AddMinutes(15), 0.0, Outcome.Aborted), b[0], Score(Day0.AddMinutes(12), 1.0, Outcome.Abandoned), b[1] };
        Assert.Equal(p2, Proficiency.Skill(p, c, "navigation.route", b[2].EndedUtc)!.Value, 9);

        // an attempt contributes the MEAN of its indicators naming the skill, and none for a skill it does not name
        var d = Att(Day0, Outcome.Go, ind: new[] { ("navigation.route", 0.4), ("navigation.route", 0.8), ("navigation.pace", 0.1) });
        Assert.Equal(0.6, Proficiency.Skill(p, new[] { d }, "navigation.route", d.EndedUtc)!.Value, 9);
        Assert.Null(Proficiency.Skill(p, new[] { d }, "navigation.discipline", d.EndedUtc));
    }

    [Fact]
    public void Proficiency_Fade()
    {
        var p = Params();
        var a = Score(Day0, 0.8);
        foreach (int days in new[] { 0, 30, 60 })
        {
            double v = Proficiency.Skill(p, new[] { a }, "navigation.route", a.EndedUtc.AddDays(days))!.Value;
            Assert.Equal(0.8 * Math.Pow(0.5, days / 60.0), v, 12);
        }
        Assert.Equal(0.4, Proficiency.Skill(p, new[] { a }, "navigation.route", a.EndedUtc.AddDays(60))!.Value, 12);

        // the bands are exact at 0.8 and 0.6, and one hair below is the band below
        Assert.Equal(Readiness.Ready, Proficiency.Band(0.8, p));
        Assert.Equal(Readiness.Nearly, Proficiency.Band(Math.BitDecrement(0.8), p));
        Assert.Equal(Readiness.Nearly, Proficiency.Band(0.6, p));
        Assert.Equal(Readiness.NotYet, Proficiency.Band(Math.BitDecrement(0.6), p));

        // an untrained skill is absent (not 0) and listed; the area value is the mean of the trained ones only
        var area = Area();
        var r = Proficiency.Area(area, new[] { a }, a.EndedUtc);
        Assert.Equal(new[] { "navigation.pace" }, r.Untrained);
        Assert.False(r.Skills.ContainsKey("navigation.pace"));
        Assert.Equal(0.8, r.Value, 12);
        Assert.Equal(Readiness.Ready, r.Readiness);
        var none = Proficiency.Area(area, Array.Empty<AttemptRecord>(), Day0);
        Assert.Equal(Readiness.NotYet, none.Readiness);
        Assert.Equal(2, none.Untrained.Length);
    }

    [Fact]
    public void Levels_Held()
    {
        var rehGo = Att(Day0, Outcome.Go, "rehearsal", level: 1);
        var trainGo = Att(Day0, Outcome.Go, "training", level: 2);
        Assert.Equal(1, Levels.Held("navigation", new[] { rehGo }, Array.Empty<ProgressEventRecord>()).Level);
        Assert.Equal(rehGo.EndedUtc, Levels.Held("navigation", new[] { rehGo }, Array.Empty<ProgressEventRecord>()).ProvenUtc);
        Assert.Equal(0, Levels.Held("navigation", new[] { trainGo }, Array.Empty<ProgressEventRecord>()).Level);   // a training Go does not
        Assert.Equal(0, Levels.Held("navigation", new[] { Att(Day0, Outcome.NoGo, "rehearsal") }, Array.Empty<ProgressEventRecord>()).Level);
        Assert.Equal(0, Levels.Held("marksmanship", new[] { rehGo }, Array.Empty<ProgressEventRecord>()).Level);   // another area

        var set = Evt(Day0.AddDays(1), "levelSet", level: 2);
        Assert.Equal(2, Levels.Held("navigation", new[] { rehGo }, new[] { set }).Level);
        Assert.Equal(3, Levels.Held("navigation", Array.Empty<AttemptRecord>(), new[] { Evt(Day0, "release", level: 3) }).Level);
        Assert.Equal(0, Levels.Held("navigation", Array.Empty<AttemptRecord>(), new[] { Evt(Day0, "release", step: "N-2") }).Level);   // a step release grants no level

        // a later levelReset of that level removes it; an earlier one does not; a regrant after it counts
        Assert.Equal(1, Levels.Held("navigation", new[] { rehGo }, new[] { set, Evt(Day0.AddDays(2), "levelReset", level: 2) }).Level);
        Assert.Equal(2, Levels.Held("navigation", new[] { rehGo }, new[] { Evt(Day0.AddHours(-1), "levelReset", level: 2), set }).Level);
        var regrant = Att(Day0.AddDays(3), Outcome.Go, "rehearsal", level: 2);
        Assert.Equal(2, Levels.Held("navigation", new[] { rehGo, regrant }, new[] { Evt(Day0.AddDays(2), "levelReset", level: 2) }).Level);
        Assert.Equal(0, Levels.Held("navigation", new[] { rehGo }, new[] { Evt(Day0.AddDays(2), "levelReset") }).Level);   // no level named: all cleared
    }

    [Fact]
    public void Rehearsal_Gate()
    {
        var p = Params();
        var step = Step("N-2", "rehearsal");
        var noGo = Att(Day0, Outcome.NoGo, "rehearsal");
        DateTime ended = noGo.EndedUtc;

        var gate = (DateTime now, AttemptRecord[] more, ProgressEventRecord[]? ev) =>
            RehearsalGate.State(p, new[] { noGo }.Concat(more), ev ?? Array.Empty<ProgressEventRecord>(), step, now);
        var run = (int minutesAfter, Outcome o) => Att(ended.AddMinutes(minutesAfter), o, "training");

        Assert.True(RehearsalGate.State(p, Array.Empty<AttemptRecord>(), Array.Empty<ProgressEventRecord>(), step, Day0).Open);   // never failed: open

        var early = gate(ended.AddHours(24).AddMinutes(-1), Array.Empty<AttemptRecord>(), null);
        Assert.False(early.Open);
        Assert.Equal(ended.AddHours(24), early.OpensUtc);
        Assert.Equal(2, early.TrainingOwed);
        Assert.Equal("rehearsal opens in 1 min · 2 more training runs", early.Sentence);

        var one = gate(ended.AddHours(24), new[] { run(10, Outcome.Go) }, null);   // 24:00 h, 1 training run
        Assert.False(one.Open);
        Assert.Equal(1, one.TrainingOwed);
        Assert.Equal("1 more training run", one.Sentence);

        Assert.True(gate(ended.AddHours(24), new[] { run(10, Outcome.Go), run(20, Outcome.NoGo) }, null).Open);   // 2 counted runs (Go or NoGo)

        // Aborted / Abandoned runs, runs before the NoGo, and runs of another level do not count
        var junk = new[] { run(10, Outcome.Aborted), run(20, Outcome.Abandoned), Att(ended.AddMinutes(-30), Outcome.Go, "training"),
                           Att(ended.AddMinutes(30), Outcome.Go, "training", level: 2) };
        var notCounted = gate(ended.AddHours(30), junk.Concat(new[] { run(40, Outcome.Go) }).ToArray(), null);
        Assert.False(notCounted.Open);
        Assert.Equal(1, notCounted.TrainingOwed);
        Assert.Equal("1 more training run", notCounted.Sentence);

        // a release naming the step opens it at once; one naming another step, or made before the NoGo, does not
        Assert.True(gate(ended.AddMinutes(1), Array.Empty<AttemptRecord>(), new[] { Evt(ended.AddMinutes(1), "release", step: "N-2") }).Open);
        Assert.False(gate(ended.AddMinutes(1), Array.Empty<AttemptRecord>(), new[] { Evt(ended.AddMinutes(1), "release", step: "N-4") }).Open);
        Assert.False(gate(ended.AddMinutes(1), Array.Empty<AttemptRecord>(), new[] { Evt(ended.AddMinutes(-1), "release", step: "N-2") }).Open);

        // hours are shown as hours
        Assert.Equal("rehearsal opens in 6 h · 2 more training runs", gate(ended.AddHours(18), Array.Empty<AttemptRecord>(), null).Sentence);
    }

    /// <summary>
    /// ⭐ CE-4753 (§36 IA-5) — the W1 chips, pure: <i>stalled</i> = the last <see cref="InstructorStats.StalledAttempts"/> counted attempts raised the proficiency by < <see cref="InstructorStats.StalledMinGain"/>;
    /// <i>falling</i> = proficiency now vs <see cref="InstructorStats.FallingWeeks"/> weeks ago dropped by more than 0.05 (a trainee who simply stopped training fades). Falling wins.
    /// 🔴 Red-proof (compiles): the stalled test inverted (<c>after - before > MinGain</c>) ⇒ red.
    /// </summary>
    [Fact]
    public void Flags_StalledAndFalling()
    {
        var area = Area("navigation", "navigation.route");
        var now = Day0.AddDays(60);

        // four attempts of the same score: the last three changed nothing ⇒ stalled
        var flat = Enumerable.Range(0, 4).Select(i => Score(now.AddDays(-4 + i), 0.8)).ToArray();
        Assert.Equal(TraineeFlag.Stalled, InstructorStats.Flag(area, flat, now));

        // an improving run is neither
        var rising = new[] { Score(now.AddDays(-4), 0.3), Score(now.AddDays(-3), 0.5), Score(now.AddDays(-2), 0.7), Score(now.AddDays(-1), 0.9) };
        Assert.Equal(TraineeFlag.None, InstructorStats.Flag(area, rising, now));

        // one good attempt five weeks ago and nothing since: proficiency faded by more than 0.05 over four weeks ⇒ falling (and falling wins over stalled)
        var lapsed = new[] { Score(now.AddDays(-35), 0.9) };
        Assert.Equal(TraineeFlag.Falling, InstructorStats.Flag(area, lapsed, now));
        var lapsedFlat = Enumerable.Range(0, 4).Select(i => Score(now.AddDays(-60 + i), 0.9)).ToArray();
        Assert.Equal(TraineeFlag.Falling, InstructorStats.Flag(area, lapsedFlat, now));

        // nothing trained yet, or only an attempt inside the window: no chip
        Assert.Equal(TraineeFlag.None, InstructorStats.Flag(area, Array.Empty<AttemptRecord>(), now));
        Assert.Equal(TraineeFlag.None, InstructorStats.Flag(area, new[] { Score(now.AddDays(-2), 0.9) }, now));

        // the roll-ups come from the same Proficiency.Area
        var row = InstructorStats.Row("t1", "T One", area, rising, Array.Empty<ProgressEventRecord>(), now);
        Assert.Equal(Math.Round(Proficiency.Area(area, rising, now).Value, 4), row.Proficiency);
        Assert.Equal(InstructorStats.SparklineWeeks, row.Weekly.Length);
        Assert.Equal(row.Proficiency, row.Weekly[^1]);
    }
}
