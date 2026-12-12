using System.Text.RegularExpressions;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;
using static Hrot.Training.Tests.RulesKit;

namespace Hrot.Training.Tests;

/// <summary>CE-4717 — the unlock grammar and the recommender (DESIGN_Training_Data_And_Rules §20, §4.2, §13).</summary>
public class UnlockRails
{
    private static readonly DateTime Now = Day0.AddDays(10);

    private static readonly StepInfo[] Catalogue =
    {
        Step("N-1", "training", 1, "navigation", "navigation.route"),
        Step("N-2", "rehearsal", 1, "navigation", "navigation.route", "navigation.pace"),
        Step("N-3", "training", 1, "navigation", "navigation.pace"),
        Step("N-4", "training", 2, "navigation", "navigation.route"),
    };

    private static PlanRecord Plan(RecommendSettings? rec = null, bool guided = false, string? part2Unlock = null) => new()
    {
        Id = "nav-basic", Version = 1, Name = "Nav", Recommend = rec, Guided = guided,
        Parts = new[]
        {
            new PlanPart { Id = "p1", Name = "L1", Unlock = Samples.Json("""{ "always": true }"""), Steps = new[]
            {
                new PlanStep { Id = "N-1" }, new PlanStep { Id = "N-2" }, new PlanStep { Id = "N-3" },
            } },
            new PlanPart { Id = "p2", Name = "L2", Unlock = Samples.Json(part2Unlock ?? """{ "levelHeld": { "area": "navigation", "level": 1 } }"""),
                           Steps = new[] { new PlanStep { Id = "N-4" } } },
        },
    };

    private static RuleContext Ctx(AttemptRecord[]? attempts = null, ProgressEventRecord[]? events = null, PlanRecord? plan = null, DateTime? now = null,
                                   AreasRecord? areas = null) =>
        new(plan ?? Plan(), Catalogue, areas ?? new AreasRecord { Areas = new[] { Area() } }, attempts ?? Array.Empty<AttemptRecord>(),
            events ?? Array.Empty<ProgressEventRecord>(), now ?? Now);

    private static UnlockResult Eval(string json, RuleContext ctx, string subject = "N-2")
    {
        var parsed = UnlockParser.Parse(Samples.Json(json));
        Assert.True(parsed.Ok, parsed.Refusal?.Message);
        return UnlockEvaluator.Evaluate(parsed.Value!, ctx, ctx.StepOf(subject)!);
    }

    private static AttemptRecord Passed(string step, DateTime at) =>
        Att(at, Outcome.Go, step: step, ind: ("navigation.route", 0.9));

    [Fact]
    public void UnlockGrammar_Always()
    {
        var r = Eval("""{ "always": true }""", Ctx());
        Assert.True(r.Met); Assert.Equal("", r.Reason);
        Assert.True(UnlockParser.ParseOptional(null).Value is Always);   // an absent unlock is always
    }

    [Fact]
    public void UnlockGrammar_LevelHeld()
    {
        const string j = """{ "levelHeld": { "area": "navigation", "level": 1 } }""";
        var no = Eval(j, Ctx());
        Assert.False(no.Met);
        Assert.Equal("Needs level 1 in Navigation (you hold 0).", no.Reason);
        Assert.False(Eval(j, Ctx(new[] { Att(Day0, Outcome.Go, "training", level: 1) })).Met);                  // a training Go does not
        Assert.True(Eval(j, Ctx(new[] { Att(Day0, Outcome.Go, "rehearsal", level: 1) })).Met);                  // a rehearsal Go does
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "levelSet", level: 1) })).Met);                       // so does a levelSet
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "release", level: 2) })).Met);                        // a higher held level holds the lower
    }

    [Fact]
    public void UnlockGrammar_StepPassed()
    {
        const string j = """{ "stepPassed": "N-1" }""";
        var no = Eval(j, Ctx());
        Assert.False(no.Met); Assert.Equal("Pass N-1 first.", no.Reason);
        Assert.False(Eval(j, Ctx(new[] { Att(Day0, Outcome.NoGo, step: "N-1") })).Met);
        Assert.False(Eval(j, Ctx(new[] { Att(Day0, Outcome.Go, step: "N-3") })).Met);                            // another step
        Assert.False(Eval(j, Ctx(new[] { Att(Day0, Outcome.Go, plan: "other", step: "N-1") })).Met);            // another plan
        Assert.True(Eval(j, Ctx(new[] { Passed("N-1", Day0) })).Met);
    }

    /// <summary>
    /// ⭐ CE-2515 C (drone §9.10 DC-4 / Q-2) — <c>metMalfunctions</c>: met when the union of the kinds of this trainee's COUNTED attempts covers every kind named; one kind missing names it; a kind met only in an UNCOUNTED attempt is not met; a bad clause is refused.
    /// 🔴 Red-proof: the evaluator not skipping uncounted attempts ⇒ the uncounted row reads met ⇒ red.
    /// </summary>
    [Fact]
    public void UnlockGrammar_MetMalfunctions()
    {
        const string j = """{ "metMalfunctions": ["drone.link-loss", "drone.gps-loss"] }""";
        AttemptRecord Met(string step, params string[] kinds) => Passed(step, Day0) with { Malfunctions = kinds };
        var none = Eval(j, Ctx());
        Assert.False(none.Met); Assert.Contains("drone.link-loss", none.Reason); Assert.Contains("drone.gps-loss", none.Reason);
        var one = Eval(j, Ctx(new[] { Met("N-1", "drone.link-loss") }));
        Assert.False(one.Met); Assert.DoesNotContain("drone.link-loss", one.Reason); Assert.Contains("drone.gps-loss", one.Reason);   // names ONLY the missing kind
        Assert.True(Eval(j, Ctx(new[] { Met("N-1", "drone.link-loss"), Met("N-3", "drone.gps-loss") })).Met);                             // the UNION over attempts
        Assert.True(Eval(j, Ctx(new[] { Met("N-1", "drone.link-loss", "drone.gps-loss", "drone.wind-gust") })).Met);
        var uncounted = Met("N-3", "drone.gps-loss") with { Uncounted = "keyboard on a stick step" };
        Assert.False(Eval(j, Ctx(new[] { Met("N-1", "drone.link-loss"), uncounted })).Met);                                               // met only in an uncounted attempt
        Assert.False(Eval(j, Ctx(new[] { Met("N-1", "drone.link-loss", "drone.gps-loss") with { Outcome = Outcome.Aborted } })).Met);     // an aborted run counts nowhere
        foreach (string bad in new[] { """{ "metMalfunctions": [] }""", """{ "metMalfunctions": "drone.link-loss" }""", """{ "metMalfunctions": [1] }""" })
            Assert.False(UnlockParser.Parse(Samples.Json(bad)).Ok, bad);
    }

    /// <summary>
    /// ⭐ CE-2514 DT4-6 (drone §9.10 DC-6) — an UNCOUNTED Go does not count anywhere: not <c>IsCounted</c>, does not pass a step (<c>stepPassed</c> — the one rule that read Go directly), does not raise the level (a rehearsal Go).
    /// 🔴 Red-proof: <c>IsCounted</c> ignoring <c>Uncounted</c> ⇒ the level is 1 ⇒ red.
    /// </summary>
    [Fact]
    public void Counted_AnUncountedGo_PassesNothingAndRaisesNoLevel()
    {
        var go = Passed("N-1", Day0);
        var unc = go with { Uncounted = "keyboard on a stick step" };
        Assert.True(Counted.IsCounted(go)); Assert.False(Counted.IsCounted(unc));
        Assert.True(Ctx(new[] { go }).Passed("N-1")); Assert.False(Ctx(new[] { unc }).Passed("N-1"));
        Assert.False(Eval("""{ "stepPassed": "N-1" }""", Ctx(new[] { unc })).Met);
        var reh = Att(Day0, Outcome.Go, kind: "rehearsal", level: 1, step: "N-2", ind: ("navigation.route", 0.9));
        Assert.Equal(1, Levels.Held("navigation", new[] { reh }, Array.Empty<ProgressEventRecord>()).Level);
        Assert.Equal(0, Levels.Held("navigation", new[] { reh with { Uncounted = "keyboard on a stick step" } }, Array.Empty<ProgressEventRecord>()).Level);
    }

    [Fact]
    public void UnlockGrammar_Proficiency()
    {
        var recent = Now.AddMinutes(-5).AddMinutes(-5);
        var strong = new[] { Att(recent, Outcome.Go, step: "N-1", ind: ("navigation.route", 0.85)) };
        var weak = new[] { Att(recent, Outcome.Go, step: "N-1", ind: ("navigation.route", 0.41)) };

        const string of = """{ "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } }""";
        Assert.True(Eval(of, Ctx(strong, now: strong[0].EndedUtc)).Met);
        var no = Eval(of, Ctx(weak, now: weak[0].EndedUtc));
        Assert.False(no.Met);
        Assert.Equal("Needs navigation.route at 0.80 (now 0.41).", no.Reason);
        Assert.Equal("Needs navigation.route at 0.80 (not yet trained).", Eval(of, Ctx()).Reason);

        Assert.True(Eval("""{ "proficiency": { "skills": ["navigation.route"], "atLeast": "nearly" } }""", Ctx(strong, now: strong[0].EndedUtc)).Met);
        Assert.False(Eval("""{ "proficiency": { "skills": ["navigation.route"], "atLeast": "nearly" } }""", Ctx(weak, now: weak[0].EndedUtc)).Met);
        Assert.True(Eval("""{ "proficiency": { "skills": ["navigation.route"], "atLeast": 0.4 } }""", Ctx(weak, now: weak[0].EndedUtc)).Met);
        Assert.False(Eval("""{ "proficiency": { "skills": ["navigation.route"], "atLeast": 0.9 } }""", Ctx(strong, now: strong[0].EndedUtc)).Met);
        // every named skill must reach the mark: N-2 trains route AND pace
        Assert.False(Eval("""{ "proficiency": { "skillsOf": "N-2", "atLeast": "ready" } }""", Ctx(strong, now: strong[0].EndedUtc)).Met);
        Assert.False(Eval("""{ "proficiency": { "skillsOf": "N-9", "atLeast": "ready" } }""", Ctx()).Met);        // unknown step
        // it fades
        Assert.False(Eval(of, Ctx(strong, now: strong[0].EndedUtc.AddDays(60))).Met);
    }

    [Fact]
    public void UnlockGrammar_PartComplete()
    {
        const string j = """{ "partComplete": "p1" }""";
        var some = new[] { Passed("N-1", Day0), Passed("N-2", Day0) };
        var no = Eval(j, Ctx(some));
        Assert.False(no.Met); Assert.Equal("Finish part p1 first (still to pass: N-3).", no.Reason);
        Assert.True(Eval(j, Ctx(some.Append(Passed("N-3", Day0)).ToArray())).Met);
        Assert.False(Eval("""{ "partComplete": "p9" }""", Ctx()).Met);
    }

    [Fact]
    public void UnlockGrammar_Released()
    {
        const string j = """{ "released": true }""";
        Assert.False(Eval(j, Ctx()).Met);
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-2") })).Met);                      // names the step
        Assert.False(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-3") })).Met);                     // another step
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "release", level: 1) })).Met);                         // names its level
        Assert.False(Eval(j, Ctx(events: new[] { Evt(Day0, "release", level: 2) })).Met);
        Assert.False(Eval(j, Ctx(events: new[] { Evt(Day0, "levelSet", step: "N-2") })).Met);                    // only a release
    }

    /// <summary>⭐ CE-3567 PE-14 — a release that names its PLAN opens that plan's step only (two plans may share a step id); an older release naming none still opens it.
    /// 🔴 Red-proof (compiles): <c>Names</c> ignoring the payload's plan ⇒ the other-plan row turns green ⇒ red.</summary>
    [Fact]
    public void UnlockGrammar_Released_NamesThePlanWhenItCarriesOne()
    {
        const string j = """{ "released": true }""";
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-2", plan: "nav-basic") })).Met);   // this plan's step
        Assert.False(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-2", plan: "mk-basic") })).Met);   // the same step id in ANOTHER plan
        Assert.True(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-2") })).Met);                      // an event with no plan (older) keeps working
    }

    [Fact]
    public void UnlockGrammar_AllOf()
    {
        const string t = """{ "always": true }""", f = """{ "stepPassed": "N-1" }""";
        Assert.True(Eval($$"""{ "allOf": [ {{t}}, {{t}} ] }""", Ctx()).Met);
        var no = Eval($$"""{ "allOf": [ {{t}}, {{f}} ] }""", Ctx());
        Assert.False(no.Met); Assert.Equal("Pass N-1 first.", no.Reason);
        Assert.True(Eval("""{ "allOf": [] }""", Ctx()).Met);
    }

    [Fact]
    public void UnlockGrammar_AnyOf()
    {
        const string t = """{ "always": true }""", f = """{ "stepPassed": "N-1" }""", g = """{ "released": true }""";
        Assert.True(Eval($$"""{ "anyOf": [ {{f}}, {{t}} ] }""", Ctx()).Met);
        var no = Eval($$"""{ "anyOf": [ {{f}}, {{g}} ] }""", Ctx());
        Assert.False(no.Met); Assert.Equal("Needs one of: Pass N-1 first. or Needs an instructor's release.", no.Reason);
        Assert.False(Eval("""{ "anyOf": [] }""", Ctx()).Met);
    }

    [Fact]
    public void UnlockGrammar_Nested()
    {
        // allOf( stepPassed N-1 , anyOf( released , levelHeld 1 ) )
        const string j = """
        { "allOf": [ { "stepPassed": "N-1" },
                     { "anyOf": [ { "released": true }, { "levelHeld": { "area": "navigation", "level": 1 } } ] } ] }
        """;
        var p = Passed("N-1", Day0);
        Assert.False(Eval(j, Ctx()).Met);                                                                       // neither
        Assert.False(Eval(j, Ctx(new[] { p })).Met);                                                            // passed, but the anyOf fails
        Assert.False(Eval(j, Ctx(events: new[] { Evt(Day0, "release", step: "N-2") })).Met);                    // anyOf holds, the step is not passed
        Assert.True(Eval(j, Ctx(new[] { p }, new[] { Evt(Day0, "release", step: "N-2") })).Met);                // both
        Assert.True(Eval(j, Ctx(new[] { p, Att(Day0, Outcome.Go, "rehearsal") })).Met);                        // the other branch of the anyOf
    }

    [Fact]
    public void UnlockGrammar_BadClause()
    {
        void Refused(string json, string naming)
        {
            var r = UnlockParser.Parse(Samples.Json(json));
            Assert.False(r.Ok, json);
            Assert.Equal(RefusalCode.InvalidInput, r.Refusal!.Code);
            Assert.Contains(naming, r.Refusal.Message);
        }
        Refused("""{ "frobnicate": true }""", "unknown clause 'frobnicate'");
        Refused("""{ "always": false }""", "unlock.always");
        Refused("""{ "always": true, "released": true }""", "exactly one key");
        Refused("""[ 1 ]""", "a clause is an object");
        Refused("""{ "stepPassed": 3 }""", "unlock.stepPassed");
        Refused("""{ "levelHeld": { "area": "navigation" } }""", "unlock.levelHeld");
        Refused("""{ "proficiency": { "skillsOf": "N-1" } }""", "atLeast is required");
        Refused("""{ "proficiency": { "skillsOf": "N-1", "skills": ["a"], "atLeast": "ready" } }""", "exactly one of skillsOf and skills");
        Refused("""{ "proficiency": { "skills": ["a"], "atLeast": "excellent" } }""", "atLeast must be");
        Refused("""{ "proficiency": { "skills": ["a"], "atLeast": 1.5 } }""", "atLeast must be");
        Refused("""{ "proficiency": { "skills": ["a"], "atLeast": "ready", "bogus": 1 } }""", "unknown key 'bogus'");
        Refused("""{ "allOf": [ { "always": true }, { "anyOf": [ { "nope": 1 } ] } ] }""", "unlock.allOf[1].anyOf[0].nope");   // the path names the nested clause
        Refused("""{ "anyOf": {} }""", "an array of clauses");
    }

    // ───────────────────────────── the recommender ─────────────────────────────

    private static List<string> Recs(RuleOffer o) => o.Recommended.Select(r => r.Step).ToList();

    [Fact]
    public void Recommender_Policies()
    {
        // a plan with only training steps (no rehearsal in the way): N-1 route, N-3 pace, N-4 route at level 2 (part 2 always open here)
        var open2 = """{ "always": true }""";
        var weakestPlan = Plan(new RecommendSettings { Policy = "weakest-skill", MaxSuggestions = 9 }, part2Unlock: open2);

        // ── weakest-skill: the highest need first; reason names the weakest skill and its value ──
        var t = Now.AddDays(-1);
        var att = new[] { Att(t, Outcome.Go, step: "N-1", ind: ("navigation.route", 0.9)), Att(t, Outcome.Go, step: "N-3", ind: ("navigation.pace", 0.3)) };
        var o = Recommender.Offer(Ctx(att, plan: weakestPlan, now: t.AddMinutes(5))).Value!;
        Assert.Equal(new[] { "N-3", "N-1", "N-4" }, Recs(o).ToArray());   // N-3 need .7; N-1 and N-4 both .1 (route .9): the tie goes to the lower level
        Assert.Equal("N-3 trains navigation.pace (0.30), your weakest skill", o.Recommended[0].Reason);

        // ── tie-breaks, isolated: nobody trained ⇒ every need is 1.0 ──
        // level: N-4 (level 2) after the level-1 steps
        var fresh = Recommender.Offer(Ctx(plan: weakestPlan)).Value!;
        Assert.Equal(new[] { "N-1", "N-3", "N-4" }, Recs(fresh).ToArray());
        Assert.Equal("N-1 trains navigation.route (not yet trained), your weakest skill", fresh.Recommended[0].Reason);

        // least recently attempted beats plan order: N-1 (plan first) was tried on day 5, N-3 on day 2 (both Aborted ⇒ still untrained), N-4 never
        var aborted = new[] { Att(Day0.AddDays(5), Outcome.Aborted, step: "N-1"), Att(Day0.AddDays(2), Outcome.Aborted, step: "N-3") };
        var recent = Recommender.Offer(Ctx(aborted, plan: weakestPlan, now: Day0.AddDays(6))).Value!;
        Assert.Equal(new[] { "N-3", "N-1", "N-4" }, Recs(recent).ToArray());   // equal need, equal level for N-3/N-1 ⇒ the least recent first; N-4 last on level
        // never attempted sorts before attempted at the same level and need; plan order breaks the rest
        var oneTried = Recommender.Offer(Ctx(new[] { Att(Day0.AddDays(5), Outcome.Aborted, step: "N-1") }, plan: weakestPlan, now: Day0.AddDays(6))).Value!;
        Assert.Equal(new[] { "N-3", "N-1", "N-4" }, Recs(oneTried).ToArray());

        // ── stale: a step not tried for staleDays says so ──
        var stale = Recommender.Offer(Ctx(new[] { Att(Day0, Outcome.Aborted, step: "N-1") }, plan: weakestPlan with { Recommend = new RecommendSettings { MaxSuggestions = 9, StaleDays = 21 } },
                                          now: Day0.AddDays(30))).Value!;
        Assert.Contains("; not tried for 30 days", stale.Recommended.Single(r => r.Step == "N-1").Reason);
        Assert.DoesNotContain("not tried", stale.Recommended.Single(r => r.Step == "N-3").Reason);

        // ── a ready trainee gets the rehearsal first ──
        var good = new[] { Att(t, Outcome.Go, step: "N-1", ind: ("navigation.route", 0.9)), Att(t.AddMinutes(10), Outcome.Go, step: "N-3", ind: ("navigation.pace", 0.9)) };
        var ready = Recommender.Offer(Ctx(good, plan: weakestPlan, now: t.AddMinutes(20))).Value!;
        Assert.Equal("N-2", ready.Recommended[0].Step);
        Assert.Equal("Rehearsal N-2 — you are ready (proficiency 0.90)", ready.Recommended[0].Reason);
        // …not when the level is already held, nor when he is not ready, unless rehearsalWhen says unlocked
        var held = good.Append(Att(t.AddMinutes(15), Outcome.Go, "rehearsal", step: "N-2")).ToArray();
        Assert.DoesNotContain("N-2", Recs(Recommender.Offer(Ctx(held, plan: weakestPlan, now: t.AddMinutes(20))).Value!));
        Assert.DoesNotContain("N-2", Recs(fresh));
        var always = weakestPlan with { Recommend = new RecommendSettings { RehearsalWhen = "unlocked", MaxSuggestions = 9 } };
        Assert.Equal("Rehearsal N-2 — it is open (proficiency 0.00)", Recommender.Offer(Ctx(plan: always)).Value!.Recommended[0].Reason);
        var nearlyAtt = new[] { Att(t, Outcome.Go, step: "N-1", ind: new[] { ("navigation.route", 0.65), ("navigation.pace", 0.65) }) };
        var nearlyPlan = weakestPlan with { Recommend = new RecommendSettings { RehearsalWhen = "nearly", MaxSuggestions = 9 } };
        Assert.Equal("N-2", Recommender.Offer(Ctx(nearlyAtt, plan: nearlyPlan, now: t.AddMinutes(5))).Value!.Recommended[0].Step);
        Assert.DoesNotContain("N-2", Recs(Recommender.Offer(Ctx(nearlyAtt, plan: weakestPlan, now: t.AddMinutes(5))).Value!));   // "ready" is the default

        // ── a gated rehearsal is not recommended, and says why ──
        var failed = new[] { Att(t, Outcome.NoGo, "rehearsal", step: "N-2") }.Concat(good).ToArray();
        var gatedOffer = Recommender.Offer(Ctx(failed, plan: weakestPlan, now: t.AddMinutes(30))).Value!;
        var gated = gatedOffer.Steps.Single(s => s.Step == "N-2");
        Assert.True(gated.Unlocked); Assert.True(gated.Gated); Assert.False(gated.Open);
        Assert.StartsWith("rehearsal opens in", gated.Reason);
        Assert.DoesNotContain("N-2", Recs(gatedOffer));

        // ── in-order: the first open step not yet passed, in plan order ──
        var inOrder = Plan(new RecommendSettings { Policy = "in-order", MaxSuggestions = 2 });
        var first = Recommender.Offer(Ctx(plan: inOrder)).Value!;
        Assert.Equal(new[] { "N-1", "N-2" }, Recs(first).ToArray());
        Assert.Equal("N-1 — next in the course", first.Recommended[0].Reason);
        var next = Recommender.Offer(Ctx(new[] { Passed("N-1", Day0) }, plan: inOrder)).Value!;
        Assert.Equal(new[] { "N-2", "N-3" }, Recs(next).ToArray());
        Assert.Equal(new[] { "N-2" }, Recs(Recommender.Offer(Ctx(new[] { Passed("N-1", Day0), Passed("N-3", Day0) }, plan: inOrder with { Recommend = new RecommendSettings { Policy = "in-order", MaxSuggestions = 1 } })).Value!).ToArray());

        // ── the offer's steps: locked with the reason, passed marked; maxSuggestions caps; guided passes through ──
        var locked = Recommender.Offer(Ctx(new[] { Passed("N-1", Day0) }, plan: inOrder)).Value!;
        var n4 = locked.Steps.Single(s => s.Step == "N-4");
        Assert.False(n4.Unlocked); Assert.Equal("Needs level 1 in Navigation (you hold 0).", n4.Reason);
        Assert.True(locked.Steps.Single(s => s.Step == "N-1").Passed);
        Assert.Equal(2, locked.Recommended.Length);
        Assert.False(locked.Guided);
        Assert.True(Recommender.Offer(Ctx(plan: Plan(guided: true))).Value!.Guided);
        Assert.Equal(3, Recommender.Offer(Ctx(plan: Plan(part2Unlock: open2))).Value!.Recommended.Length);   // the default cap is 3 (4 steps are open or unlocked)

        // ── refusals: a bad unlock in the plan, an unknown policy ──
        var bad = Recommender.Offer(Ctx(plan: Plan(part2Unlock: """{ "nope": 1 }""")));
        Assert.False(bad.Ok); Assert.Contains("Part p2", bad.Refusal!.Message); Assert.Contains("nope", bad.Refusal.Message);
        Assert.False(Recommender.Offer(Ctx(plan: Plan(new RecommendSettings { Policy = "random" }))).Ok);
        // a step missing from the catalogue is locked, not a crash
        var missing = Recommender.Offer(new RuleContext(Plan(), Catalogue.Where(s => s.Step != "N-3").ToArray(), new AreasRecord { Areas = new[] { Area() } },
                                                        Array.Empty<AttemptRecord>(), Array.Empty<ProgressEventRecord>(), Now)).Value!;
        Assert.False(missing.Steps.Single(s => s.Step == "N-3").Unlocked);
    }

    [Fact]
    public void Rules_Invariant()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture; var ui = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("cs-CZ");
            Assert.Equal(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);

            var t = Now.AddDays(-1);
            var att = new[] { Att(t, Outcome.Go, step: "N-1", ind: ("navigation.route", 0.41)), Att(t, Outcome.Go, step: "N-3", ind: ("navigation.pace", 0.9)),
                              Att(t.AddMinutes(-60), Outcome.NoGo, "rehearsal", step: "N-2") };
            var ctx = Ctx(att, now: t.AddMinutes(10), plan: Plan(new RecommendSettings { MaxSuggestions = 9 }, part2Unlock: """{ "always": true }"""));
            var sentences = new List<string>();

            // an unlock reason, a recommendation reason, a gate sentence
            sentences.Add(Eval("""{ "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } }""", ctx).Reason);
            sentences.Add(Eval("""{ "proficiency": { "skills": ["navigation.route"], "atLeast": 0.75 } }""", ctx).Reason);
            var offer = Recommender.Offer(ctx).Value!;
            sentences.AddRange(offer.Recommended.Select(r => r.Reason));
            sentences.AddRange(offer.Steps.Select(s => s.Reason ?? ""));
            var good = new[] { Att(t, Outcome.Go, step: "N-1", ind: new[] { ("navigation.route", 0.9), ("navigation.pace", 0.9) }) };
            sentences.AddRange(Recommender.Offer(Ctx(good, now: t.AddMinutes(5))).Value!.Recommended.Select(r => r.Reason));
            sentences.Add(RehearsalGate.State(Params(), att, Array.Empty<ProgressEventRecord>(), Step("N-2", "rehearsal"), t.AddMinutes(10)).Sentence);

            Assert.Contains(sentences, s => s.Contains("0.41"));
            Assert.Contains(sentences, s => s.Contains("0.75") || s.Contains("0.80"));
            Assert.Contains(sentences, s => s.Contains("(proficiency 0.90)"));
            foreach (string s in sentences) Assert.False(Regex.IsMatch(s, @"\d,\d"), s);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = culture; System.Globalization.CultureInfo.CurrentUICulture = ui; }
    }
}
