using Hrot.Training.Station;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Hrot.Editor.Director;
using Hrot.UI.Common.Map3D.Director;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.Editor.Tests.Director;

/// <summary>
/// ⭐ <c>CE-4042</c> (docs/DESIGN_Scenario_Regression.md §3, §4) — a scenario's checks as data: the grammar names every mistake; an expectation
/// holds once in its window, a <c>never</c> is broken by the first sample that sees it, an <c>atEnd</c> is judged on the last; a shot holds at its
/// own firing time and filters on its row; the golden names the FIRST snapshot and unit that differ.
/// </summary>
public sealed class ScenarioChecksTests
{
    private static ScenarioChecks Parse(string json, out List<string> problems)
    {
        problems = new List<string>();
        return ChecksJson.Parse((JsonObject)JsonNode.Parse(json)!, "s", problems);
    }

    /// <summary>⭐ CE-13322 — an <c>ask</c> probe parses; one without a template / scene / markers is a named problem, and its units are named references.
    /// 🔴 Red-proof: let the parser accept a missing mark list ⇒ no problem.</summary>
    [Fact]
    public void CE13322_AnAskProbe_Parses_AndAMalformedOneIsNamed()
    {
        var ok = Parse("""{"do":[{"name":"q","at":1,"ask":{"template":"FindRendezvous","scene":[1,2,3],"radius":60,"keepOut":25,"toward":"HQ","mark":["M"]}}]}""", out var none);
        Assert.DoesNotContain(none, x => x.Contains("ask"));
        var ask = Assert.Single(ok.Do).Ask!;
        Assert.Equal(("FindRendezvous", 60f, 25f, "HQ", 3f), (ask.Template, ask.Radius, ask.KeepOut, ask.Toward, ask.Scene.Z));
        Assert.Contains("HQ", ok.Names());
        Assert.Contains("M", ok.Names());

        Parse("""{"do":[{"name":"q","at":1,"ask":{"template":"FindRendezvous","scene":[1,2],"radius":60,"mark":[]}}]}""", out var problems);
        Assert.Contains(problems, x => x.Contains("ask is"));
    }

    /// <summary>⭐ CE-13428 — an <c>incident</c> row (the instructor's input, the POST /incidents/insert body) parses with no unit named; a body with no
    /// place is a named problem. 🔴 Red-proof: drop "incident" from the known keys ⇒ "unknown key".</summary>
    [Fact]
    public void CE13428_AnIncidentRow_Parses_AndOneWithNoPlaceIsNamed()
    {
        var ok = Parse("""{"do":[{"name":"drop","at":3,"incident":{"macro":"inject/incident-car-bomb","at":[200,118],"heading":90}}]}""", out var none);
        Assert.DoesNotContain(none, x => x.Contains("incident") || x.Contains("do["));
        var row = Assert.Single(ok.Do);
        Assert.Equal("inject/incident-car-bomb", (string?)row.Incident!["macro"]);
        Assert.Equal("", row.Who);

        Parse("""{"do":[{"at":3,"incident":{"macro":"inject/incident-car-bomb"}}]}""", out var problems);
        Assert.Contains(problems, x => x.Contains("incident is"));
    }

    /// <summary>⭐ Every mistake is named (none guessed): an unknown key, an unknown cue, a field cue with no path, a time naming nothing.</summary>
    [Fact]
    public void CE4042_TheGrammar_NamesEveryMistake()
    {
        Parse("""
            { "runFor": 30, "golden": {"every": 5}, "anchors": {"go": {"on": "task", "who": "A", "is": "Move"}},
              "do": [{"name": "hurt", "at": "go+2", "set": {"who": "A", "component": "Health", "patch": {"Current": 40}}}],
              "expect": [{"name": "fires", "on": "shot", "by": "A", "at": "B", "where": {"penetration": [">", 400]}, "after": "hurt", "before": 20},
                         {"name": "no friendly fire", "never": {"on": "shot", "by": "*Blue", "hit": "*Blue"}},
                         {"name": "alive", "on": "field", "who": "A", "path": "Health.Current", "op": ">", "value": 0, "atEnd": true}] }
            """, out var ok);
        Assert.Empty(ok);

        var bad = Parse("""
            { "runFor": 30, "colour": 1,
              "expect": [{"name": "x", "on": "teleport"},
                         {"name": "y", "on": "field", "who": "A"},
                         {"name": "z", "on": "task", "who": "A", "is": "Move", "after": "nowhere"},
                         {"name": "w", "on": "health", "who": "A", "below": 0.5, "where": {"a": 1}}] }
            """, out var problems);
        Assert.Contains(problems, p => p.Contains("unknown key 'colour'"));
        Assert.Contains(problems, p => p.Contains("cue 'teleport'"));
        Assert.Contains(problems, p => p.Contains("needs path"));
        Assert.Contains(problems, p => p.Contains("'nowhere'"));
        Assert.Contains(problems, p => p.Contains("where filters a shot or a blast"));
    }

    /// <summary>⭐ showcase scenarios — <c>"later"</c> names the units a trigger inserts DURING the run (a QRF macro): the start-of-run cast check does not
    /// refuse them (nor a <c>*part</c> one of them carries), while any other missing name is still refused; a malformed list is named.
    /// 🔴 Red-proof: drop the Later filter in <c>MissingNames</c> ⇒ "Red QRF" is reported missing.</summary>
    [Fact]
    public void Later_UnitsInsertedDuringTheRun_PassTheStartCastCheck()
    {
        var checks = Parse("""
            { "runFor": 10, "later": ["Red QRF", "Red QRF Squad 1 Leader"],
              "expect": [{"name": "the QRF attacks", "on": "task", "who": "Red QRF", "is": "PlatoonAttack"},
                         {"name": "its men", "on": "health", "who": "*QRF Squad", "below": 0.5},
                         {"name": "a typo", "on": "task", "who": "Blue Platon", "is": "SquadMarch"}] }
            """, out var problems);
        Assert.Empty(problems);
        Assert.Equal(new[] { "Red QRF", "Red QRF Squad 1 Leader" }, checks.Later);
        var units = new Units(); units.Ids["Blue Platoon"] = 1;
        var missing = ScenarioVerification.MissingNames(checks, units, null);
        Assert.Equal(new[] { "no unit named 'Blue Platon' in s" }, missing);

        Parse("""{ "runFor": 10, "later": "Red QRF", "expect": [{"name": "x", "on": "task", "who": "A", "is": "B"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("later must be a list"));
    }

    /// <summary>
    /// ⭐ <c>if</c>: a row about an event the run need not produce is judged only when that event happened — else <c>skipped</c> (ok, no time);
    /// when it happened the row is judged as usual. 🔴 Red-proof: drop the <c>If</c> term in <c>Verdicts</c> ⇒ the skipped row FAILS.
    /// </summary>
    [Fact]
    public void If_ARowAboutAnEventThatDidNotHappen_IsSkipped_AndJudgedWhenItDid()
    {
        const string json = """
            { "runFor": 10, "anchors": {"harm": {"on": "field", "who": "Villager", "path": "Health.Current", "op": "<", "value": 100}},
              "expect": [{"name": "the tree fails", "on": "field", "who": "Tree", "path": "State", "op": "==", "value": "Failed", "after": "harm", "if": "harm"}] }
            """;
        var checks = Parse(json, out var problems);
        Assert.Empty(problems);
        Assert.Equal("harm", checks.Expect[0].If);

        var calm = new FakeWorld().Unit("Villager", 1, 100, 0).Unit("Tree", 2, 100, 0);
        var book = new ConditionBook(checks, calm, 0);
        book.Observe(0); book.Finish(10);
        var skipped = book.Verdicts().Single();
        Assert.True(skipped.Ok); Assert.Equal("skipped", skipped.Kind); Assert.Null(skipped.Time);

        var hurt = new FakeWorld().Unit("Villager", 1, 100, 0).Unit("Tree", 2, 100, 0);
        var book2 = new ConditionBook(checks, hurt, 0);
        book2.Observe(0);
        hurt.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 40 } };
        book2.Observe(3);
        book2.Finish(10);
        Assert.False(book2.Verdicts().Single().Ok);   // the harm happened and the tree never read Failed

        Parse(json.Replace("\"if\": \"harm\"", "\"if\": \"nope\""), out var bad);
        Assert.Contains(bad, p => p.Contains("if names 'nope'"));
    }

    /// <summary>⭐ CE-19004 (acro) — a distance between units is read from the positions of ONE moment when the host has them, not from each unit's own dump, taken while they move. 🔴 Red-proof: <c>PositionNow</c> not asked ⇒ the dumps' 5 m breaks the row.</summary>
    [Fact]
    public void CE19004_ADistance_IsOfOneMoment()
    {
        var checks = Parse("""{ "runFor": 10, "expect": [{"name": "apart", "never": {"on": "close", "who": "*jet", "from": "*jet", "m": 9}}] }""", out var problems);
        Assert.Empty(problems);
        foreach (bool together in new[] { true, false })
        {
            var w = new FakeWorld().Unit("1 jet", 1, 0, 0).Unit("2 jet", 2, 5, 0);
            for (int id = 1; id <= 2; id++) w.Comps[id] = new JsonObject { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(5 * id, 0, 0) } };
            if (together) { w.Now[1] = new(0, 0, 0); w.Now[2] = new(32, 0, 0); }
            var book = new ConditionBook(checks, w, 0);
            book.Observe(0); book.Finish(10);
            Assert.Equal(together, book.Verdicts().Single().Ok);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-4693</c> <c>unless</c> — the mirror of <c>if</c>: the row is judged only when the named event did NOT happen, else <c>skipped</c>. Two outcomes
    /// keyed on one event (📌 <c>bl-river-crossing</c>: no charge ⇒ the bridge held; the charge ⇒ the fall). 🔴 Red-proof: drop the <c>Unless</c> term in
    /// <c>Verdicts</c> ⇒ the row is judged in the hurt run and FAILS.
    /// </summary>
    [Fact]
    public void CE4693_Unless_ARowIsJudgedOnlyWhenTheEventDidNotHappen()
    {
        const string json = """
            { "runFor": 10, "anchors": {"harm": {"on": "field", "who": "Villager", "path": "Health.Current", "op": "<", "value": 100}},
              "expect": [{"name": "the village is safe", "on": "field", "who": "Tree", "path": "State", "op": "==", "value": "Safe", "atEnd": true, "unless": "harm"}] }
            """;
        var checks = Parse(json, out var problems);
        Assert.Empty(problems);
        Assert.Equal("harm", checks.Expect[0].Unless);

        var calm = new FakeWorld().Unit("Villager", 1, 100, 0).Unit("Tree", 2, 100, 0);
        var book = new ConditionBook(checks, calm, 0);
        book.Observe(0); book.Finish(10);
        Assert.False(book.Verdicts().Single().Ok);   // no harm: judged, and the tree never read Safe

        var hurt = new FakeWorld().Unit("Villager", 1, 100, 0).Unit("Tree", 2, 100, 0);
        var book2 = new ConditionBook(checks, hurt, 0);
        book2.Observe(0);
        hurt.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 40 } };
        book2.Observe(3);
        book2.Finish(10);
        var skipped = book2.Verdicts().Single();
        Assert.True(skipped.Ok); Assert.Equal("skipped", skipped.Kind);

        Parse(json.Replace("\"unless\": \"harm\"", "\"unless\": \"nope\""), out var bad);
        Assert.Contains(bad, p => p.Contains("unless names 'nope'"));
        Parse(json.Replace("\"unless\": \"harm\"", "\"unless\": \"harm\", \"if\": \"harm\""), out var both);
        Assert.Contains(both, p => p.Contains("if and unless together"));
    }

    // ── a world the book reads ────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ RT-5 (R-3094) — a world with NO repository (the cluster tier reads a node over HTTP) judges the state cues on the unit's DUMPED components,
    /// through AnchorBook's own value comparisons: near (a position as [x, y, z]), embark, task (the hash, named by the start record), side,
    /// health. 🔴 Red-proof: the old <c>World is null ⇒ null</c> ⇒ every row fails.
    /// </summary>
    [Fact]
    public void RT5_StateCues_HoldOnDumpedComponents_WhenTheWorldHasNoRepository()
    {
        var checks = Parse("""
            {"runFor":5,"expect":[
              {"name":"near","on":"near","who":"Bike","point":[200,200],"within":20},
              {"name":"aboard","on":"embark","who":"Rider","is":true},
              {"name":"off","on":"embark","who":"Bike","is":false},
              {"name":"task","on":"task","who":"Bike","is":"DriveBy"},
              {"name":"side","on":"side","who":"Bike","is":"Hostile"},
              {"name":"health","on":"health","who":"Rider","below":0.5}]}
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        w.U.Ids["Bike"] = 1; w.U.Ids["Rider"] = 2;
        w.Comps[1] = new JsonObject
        {
            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(195, 205, 0) },
            ["BehaviorState"] = new JsonObject { ["ActiveBehaviorHash"] = 420206978 },
            ["BehaviorStartRecord"] = new JsonObject { ["BehaviorName"] = "DriveBy" },
            ["EntityInfo"] = new JsonObject { ["ForceId"] = "Hostile" },
        };
        w.Comps[2] = new JsonObject
        {
            ["IsEmbarkedTag"] = new JsonObject { ["Vehicle"] = "[0, v1]", ["Seat"] = 0 },
            ["Health"] = new JsonObject { ["Current"] = 30, ["Max"] = 100 },
        };
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(5);
        foreach (var v in book.Verdicts()) Assert.True(v.Ok, v.Name + " should hold on the dumped components");
    }

    /// <summary>
    /// ⭐ <c>CE-3712</c> — <c>near</c> honours a HEIGHT when the row gives one: a man on the ground OVER a buried room (z 2.0) is not at the room's point [628, 60, −3.8]
    /// (📐 <c>ug-underground-post</c> F1 once passed so), a man in the room (z −3.8) is; a 2-D row (<c>[x, y]</c>) holds for both, as before; <c>dz</c> widens the band
    /// (6 m holds the man on the ground). 🔴 Red-proof: <c>NearHolds</c> ignoring <c>PointZ</c> ⇒ the "on the ground is not in the room" row holds ⇒ red.
    /// </summary>
    [Fact]
    public void CE3712_Near_HonoursTheRowsHeight_AndATwoDRowStaysTwoD()
    {
        var checks = Parse("""
            {"runFor":5,"expect":[
              {"name":"the man in the room is there","on":"near","who":"Below","point":[628,60,-3.8],"within":3},
              {"name":"the man on the ground is not in the room","never":{"on":"near","who":"Above","point":[628,60,-3.8],"within":3}},
              {"name":"2-D: the man on the ground is there","on":"near","who":"Above","point":[628,60],"within":3},
              {"name":"2-D: the man in the room is there","on":"near","who":"Below","point":[628,60],"within":3},
              {"name":"a wide dz holds the man on the ground","on":"near","who":"Above","point":[628,60,-3.8],"within":3,"dz":6}]}
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        w.U.Ids["Above"] = 1; w.U.Ids["Below"] = 2;
        w.Comps[1] = new JsonObject { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(628.5, 60.5, 2.0) } };
        w.Comps[2] = new JsonObject { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(628.5, 60.5, -3.8) } };
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(5);
        foreach (var v in book.Verdicts()) Assert.True(v.Ok, v.Name);
    }

    /// <summary>
    /// ⭐ <c>CE-9009</c> (the convoy's "no cutting in", R-4277) — <c>between</c>: a unit IN the corridor between two others holds (a car in the convoy's
    /// gap); a unit beside it — the next lane — does not, nor one past either end; it needs who, from, to and m. And <c>far</c> / <c>close</c> now hold on
    /// DUMPED positions too (the cluster tier) — before, they read only a live repository and never held there. 🔴 Red-proofs: <c>BetweenHolds</c> ignoring
    /// the lateral limit ⇒ the next-lane row holds ⇒ red; <c>DistanceHolds</c> back on a live repository only ⇒ the close row fails ⇒ red.
    /// </summary>
    [Fact]
    public void CE9009_Between_HoldsForAUnitInTheGap_NotBesideIt_AndCloseHoldsOnDumpedPositions()
    {
        var checks = Parse("""
            {"runFor":5,"expect":[
              {"name":"a car cut in","on":"between","who":"*SUMO ","from":"Escort 1","to":"Escort 2","m":1.6},
              {"name":"a car in the next lane is not in the gap","never":{"on":"between","who":"SUMO beside","from":"Escort 1","to":"Escort 2","m":1.6}},
              {"name":"a car past the column is not in the gap","never":{"on":"between","who":"SUMO ahead","from":"Escort 1","to":"Escort 2","m":1.6}},
              {"name":"close on dumped positions","on":"close","who":"Escort 2","from":"Escort 1","m":16}]}
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        void At(string name, int id, double x, double y)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, y, 0) } };
        }
        At("Escort 1", 1, 100, 0); At("Escort 2", 2, 85, 0);   // a 15 m gap on y 0
        At("SUMO in gap", 3, 92.5, 0.4);                      // in the gap
        At("SUMO beside", 4, 92.5, 3.2);                      // the next lane
        At("SUMO ahead", 5, 120, 0);                          // past the lead
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(5);
        foreach (var v in book.Verdicts()) Assert.True(v.Ok, v.Name + " should hold");

        Parse("""{"runFor":5,"expect":[{"name":"x","on":"between","who":"*SUMO ","from":"Escort 1","m":1.6}]}""", out var noTo);
        Assert.Contains(noTo, p => p.Contains("needs from and to"));
        Parse("""{"runFor":5,"expect":[{"name":"x","on":"near","who":"Escort 1","point":[0,0],"to":"Escort 2"}]}""", out var stray);
        Assert.Contains(stray, p => p.Contains("belong to a between cue"));
    }

    /// <summary>⭐ <c>CE-2466</c> (Urban Fight Suite U2) — <c>close</c> / <c>far</c> take <c>fighting: true</c>: a DEAD man lying at the point does not break "never a man
    /// within 15 m" (a dead man cannot walk back in); without the flag he does. ✅ Red-proof: the fighting filter removed from <c>DistanceHolds</c> ⇒ the flagged row breaks ⇒ red.</summary>
    [Fact]
    public void CE2466_Close_WithFighting_IgnoresTheDead()
    {
        var checks = Parse("""
            {"runFor":5,"expect":[
              {"name":"plain","never":{"on":"close","who":"*Blue ","point":[630,384],"m":15}},
              {"name":"fighting","never":{"on":"close","who":"*Blue ","point":[630,384],"m":15,"fighting":true}}]}
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        w.U.Ids["Blue Rifleman 1"] = 1;
        w.Comps[1] = new JsonObject
        {
            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(627, 388, 0) },
            ["Health"] = new JsonObject { ["Current"] = 0, ["Max"] = 100 },
        };
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(5);
        var v = book.Verdicts().ToDictionary(x => x.Name, x => x.Ok);
        Assert.False(v["plain"], "a dead man at the corner breaks the plain row");
        Assert.True(v["fighting"], "but not the row over the men in the fight");
    }

    [Fact]
    public void CE2466_Bunched_Men_APairIsNoKnotOfThree()
    {
        var checks = Parse("""
            {"runFor":5,"expect":[
              {"name":"two","never":{"on":"bunched","who":"*Red ","m":3}},
              {"name":"three","never":{"on":"bunched","who":"*Red ","m":3,"men":3}}]}
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        for (int i = 1; i <= 2; i++)
        {
            w.U.Ids[$"Red Rifleman {i}"] = i;
            w.Comps[i] = new JsonObject
            {
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(668 + 2 * i, 381, 0) },
                ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
            };
        }
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(5);
        var v = book.Verdicts().ToDictionary(x => x.Name, x => x.Ok);
        Assert.False(v["two"], "a pair 2 m apart is a knot of two");
        Assert.True(v["three"], "but not a knot of three");
        Parse("""{ "runFor": 1, "expect": [{"name": "a", "on": "close", "who": "A", "point": [0,0], "m": 1, "men": 3}, {"name": "b", "on": "bunched", "who": "A", "m": 1, "men": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("men belongs to a bunched cue", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("men is an integer >= 2", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-3494 F3 (DESIGN_Unit_Intent.md R1, R5) — <c>do</c> carries an operator order (a <c>POST /orders</c> item) and a plan
    /// resume; each lands through the world's own order / resume service at its time, by name, with its time recorded. 🔴 Red-proof: the
    /// order branch removed from <c>ApplyDue</c> ⇒ no order call.</summary>
    [Fact]
    public void CE3494_ADoGivesAnOrderAndResumesAPlan_ThroughTheWorldsServices()
    {
        var c = Parse("""{"runFor":10,"do":[{"name":"ordered","at":2,"order":{"who":"Tank","kind":"behavior","behavior":"MoveToLocation","params":{"speed":5}}},{"name":"resumed","at":5,"resume":"Tank"}],"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Null(c.Do[0].Order!["who"]);                                    // the item the route takes: no "who"
        var w = new FakeWorld().Unit("Tank", 7, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(1);
        Assert.Empty(w.Calls);
        v.ApplyDue(2);
        Assert.Equal(new[] { "order 7 {\"kind\":\"behavior\",\"behavior\":\"MoveToLocation\",\"params\":{\"speed\":5}}" }, w.Calls);
        v.ApplyDue(5);
        Assert.Equal("resume 7", w.Calls[^1]);
        Assert.Empty(v.ActionProblems);
        Assert.Equal(2, v.Book.TimeOf(new AtExpr(0, "ordered")));
        Parse("""{"runFor":1,"do":[{"at":1,"order":{"who":"Tank","kind":"x"},"resume":"Tank"},{"at":1,"order":{"kind":"x"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("exactly one of set, order, resume", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("order is {who, kind", StringComparison.Ordinal));
    }

    /// <summary>⭐ Living City S1 — the operator's <c>door</c> and <c>lights</c> do-rows reach the host's door command and beacon switch. 🔴 Red-proof: the door branch removed from <c>ApplyDue</c> ⇒ no call.</summary>
    [Fact]
    public void LivingCityS1_ADoCommandsADoorAndABeacon()
    {
        var c = Parse("""{"runFor":10,"do":[{"name":"opened","at":2,"door":{"building":"house","door":"bay","verb":"Open"}},{"name":"lit","at":3,"lights":{"who":"Tank","beacon":"On"}}],"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Tank", 7, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(2);
        v.ApplyDue(3);
        Assert.Equal(new[] { "door house/bay Open", "beacon 7 On" }, w.Calls);
        Assert.DoesNotContain("", c.Names());   // a door row names no unit
        Assert.Equal(2, v.Book.TimeOf(new AtExpr(0, "opened")));
        Parse("""{"runFor":1,"do":[{"at":1,"door":{"building":"house","verb":"Open"}},{"at":1,"lights":{"who":"Tank","beacon":"Flash"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("door is {building, door, verb", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("lights is {who, beacon", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-13143 — <c>do</c> makes a unit REPORT to its superior (the body of <c>POST /entities/{id}/reports</c>), through the world's own service. 🔴 Red-proof: the report branch removed from <c>ApplyDue</c> ⇒ no call.</summary>
    [Fact]
    public void CE13143_ADoMakesAUnitReport()
    {
        var c = Parse("""{"runFor":10,"do":[{"name":"asks","at":2,"report":{"who":"Tank","kind":"Request","subtype":"FireSupport"}}],"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Tank", 7, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(2);
        Assert.Equal(new[] { "report 7 {\"kind\":\"Request\",\"subtype\":\"FireSupport\"}" }, w.Calls);
        Assert.Equal(2, v.Book.TimeOf(new AtExpr(0, "asks")));
        Parse("""{"runFor":1,"do":[{"at":1,"report":{"who":"Tank"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("report is {who, kind", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — <c>"variant": N</c> names the run variant a LIVE run loads; it needs <c>"live": true</c> and a whole number ≥ 0.</summary>
    [Fact]
    public void CE2511_AVariantNamesTheLiveRunsVariant_AndBelongsToALiveRunOnly()
    {
        var c = Parse("""{"runFor": 5, "live": true, "variant": 7, "expect": [{"name": "a", "on": "health", "who": "X", "atEnd": true}]}""", out var ok);
        Assert.Empty(ok);
        Assert.Equal(7, c.Variant);
        Assert.Equal(0, Parse("""{"runFor": 5, "live": true, "expect": [{"name": "a", "on": "health", "who": "X", "atEnd": true}]}""", out _).Variant);
        Parse("""{"runFor": 5, "variant": 7, "expect": [{"name": "a", "on": "health", "who": "X", "atEnd": true}]}""", out var notLive);
        Assert.Contains(notLive, p => p.Contains("a variant belongs to a live run", StringComparison.Ordinal));
        Parse("""{"runFor": 5, "live": true, "variant": -1, "expect": [{"name": "a", "on": "health", "who": "X", "atEnd": true}]}""", out var negative);
        Assert.Contains(negative, p => p.Contains("variant is a whole number", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-2504 (docs/designs/malfunctions/DESIGN_Malfunctions.md §8b) — a <c>malfunction</c> do-row asks the unit through the world's request service at its time (the body is the
    /// route's: no "who"), and the <c>request</c> cue holds once the LATEST outcome of a request sent to that unit has the status and the reason; every mistake is named.
    /// 🔴 Red-proof: the malfunction branch removed from <c>ApplyDue</c> ⇒ no call, the request rows fail.</summary>
    [Fact]
    public void CE2504_AMalfunctionRowAsksTheUnit_AndTheRequestCueReadsItsOutcome()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "asked", "at": 2, "malfunction": {"who": "Rf", "op": "start", "kind": "drone.gps-loss", "for": 5}},
                     {"name": "ended", "at": 6, "malfunction": {"who": "Rf", "op": "end", "kind": "device.power-loss"}}],
              "expect": [{"name": "refused", "on": "request", "who": "Rf", "is": "Refused", "reason": ["contains", "not in this type"], "after": "asked"},
                         {"name": "applied", "on": "request", "who": "Rf", "is": ["Applied"], "after": "ended"},
                         {"name": "never pending", "never": {"on": "request", "who": "Rf", "is": "Pending"}}] }
            """, out var problems);
        Assert.Empty(problems);
        Assert.Null(c.Do[0].Malfunction!["who"]);
        var w = new FakeWorld().Unit("Rf", 7, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        for (double t = 0; t <= 10; t += 0.5)
        {
            v.ApplyDue(t);
            if (w.Requests.Count >= 1) w.Outcomes[w.Requests[0]] = ("Refused", "the kind 'drone.gps-loss' is not in this type's list");
            if (w.Requests.Count >= 2) w.Outcomes[w.Requests[1]] = ("Applied", "row #1 ended: Repaired");
            v.Observe(t);
        }
        var result = v.Finish(10, 20);
        Assert.Equal(new[] { "malfunction 7 {\"op\":\"start\",\"kind\":\"drone.gps-loss\",\"for\":5}", "malfunction 7 {\"op\":\"end\",\"kind\":\"device.power-loss\"}" }, w.Calls);
        Assert.Empty(result.Problems);
        foreach (var verdict in result.Verdicts) Assert.True(verdict.Ok, verdict.Name);

        Parse("""
            { "runFor": 1,
              "do": [{"at": 1, "malfunction": {"op": "start", "kind": "x"}}, {"at": 1, "malfunction": {"who": "Rf", "op": "fix"}},
                     {"at": 1, "malfunction": {"who": "Rf", "op": "start"}}, {"at": 1, "malfunction": {"who": "Rf", "op": "end"}},
                     {"at": 1, "malfunction": {"who": "Rf", "kind": "x", "colour": 1}}],
              "expect": [{"name": "a", "on": "request", "is": "Applied"}, {"name": "b", "on": "request", "who": "Rf", "is": "Done"},
                         {"name": "c", "on": "field", "who": "Rf", "path": "X", "reason": ["contains", "y"]}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("malfunction is {who", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("malfunction op is start or end", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a malfunction start names its kind", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a malfunction end names its kind or its row", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("malfunction: unknown key 'colour'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a request cue needs who", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a request cue's is is one of Applied, Refused, Pending", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("reason belongs to a request cue", StringComparison.Ordinal));
    }

    // ── ⭐⭐ Simulated devices S1e-2 (docs/designs/devices/DESIGN_Simulated_Devices.md §5a) — the trainee's grammar ─────────────────────────

    /// <summary>⭐ S1e-2 — possess / view / control / pause parse into station actions (a press by NAME, an aim at a unit), atPausedFrame on a do row and
    /// an expect row, the field cue's memory and the hud cue; every mistake is named.</summary>
    [Fact]
    public void S1e2_TheTraineeGrammar_Parses_AndNamesEveryMistake()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "p", "at": 0.5, "possess": {"who": "Obs", "station": 1}},
                     {"name": "v", "at": 1, "view": {"source": "Rf"}},
                     {"name": "a", "at": 1.5, "control": {"aim": "Target", "press": ["MENU", "SELECT"], "axis": {"0": 0.5}, "for": 2}},
                     {"name": "z", "at": 2, "pause": {"frames": 30}},
                     {"name": "m", "atPausedFrame": 10, "control": {"press": "RANGE"}},
                     {"name": "h", "at": 3, "control": {"hold": "FIRE", "for": 2.5}},
                     {"name": "r", "at": 4, "control": {"hold": ["FIRE", "ARM"], "release": "ARM"}}],
              "expect": [{"name": "menu", "atPausedFrame": 12, "on": "field", "who": "Rf", "memory": "RangefinderState", "field": "MenuOpen", "op": "==", "value": 1},
                         {"name": "hud", "on": "hud", "source": "station:1", "text": ["contains", "452"]},
                         {"name": "hud2", "on": "hud", "source": "Rf", "count": [">", 0]}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(new[] { "possess", "view", "control", "pause", "control", "control", "control" }, c.Do.Select(d => d.Station!.Kind));
        Assert.Equal(new[] { "FIRE" }, c.Do[5].Station!.Hold);   // SD-S4c - a trigger held down for 2.5 s, then let go
        Assert.Equal(2.5, c.Do[5].Station!.For);
        Assert.Equal(new[] { "FIRE", "ARM" }, c.Do[6].Station!.Hold);
        Assert.Equal(new[] { "ARM" }, c.Do[6].Station!.Release);
        Assert.Equal(new[] { "MENU", "SELECT" }, c.Do[2].Station!.Press);
        Assert.Equal("Target", c.Do[2].Station!.AimAt);
        Assert.Equal(30, c.Do[3].Station!.Frames);
        Assert.Equal(10, c.Do[4].AtPausedFrame);
        Assert.Equal(12, c.Expect[0].AtPausedFrame);
        Assert.Equal("RangefinderState", c.Expect[0].Cue.Memory);
        Assert.Equal("MenuOpen", c.Expect[0].Cue.Path);
        Assert.Contains("Target", c.Names());
        Assert.DoesNotContain("station:1", c.Names());   // the view, not a unit
        Assert.DoesNotContain("MenuOpen", c.Paths());     // a memory field is not a component path

        Parse("""
            { "runFor": 10,
              "do": [{"at": 1, "possess": {"who": "Obs", "station": 9}},
                     {"atPausedFrame": 3, "pause": {"frames": 2}},
                     {"at": 1, "atPausedFrame": 2, "control": {"press": "X"}},
                     {"at": 1, "control": {}},
                     {"at": 1, "pause": {"frames": 0}},
                     {"atPausedFrame": 2, "set": {"who": "A", "component": "Health", "patch": {}}}],
              "expect": [{"name": "a", "on": "hud", "text": ["==", "x"]},
                         {"name": "b", "on": "task", "who": "A", "is": "X", "memory": "S"}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("station is 1", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a pause starts at a time", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("at and atPausedFrame together", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("control needs press, axis or aim", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("pause is {\"frames\": n}", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("atPausedFrame belongs to a station action", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a hud cue needs source", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("memory belongs to a field cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ S1e-2 — <c>do: pause</c> HOLDS the step for its frames while the run's frames go on; each is a paused frame: its <c>atPausedFrame</c> action lands
    /// there, the book samples EVERY one (a <c>never</c> broken on paused frame 4 is caught — at the 0.25 s cadence the paused instant is one sample), an
    /// <c>atPausedFrame</c> row is judged on its frame only; the station sends a frame every frame. 🔴 Red-proof: sampling paused frames on the cadence
    /// only ⇒ the never row passes.
    /// </summary>
    [Fact]
    public void S1e2_APause_HoldsTheStep_SamplesEveryPausedFrame_AndLandsItsPausedActions()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "p", "at": 0.1, "possess": {"who": "Obs"}},
                     {"name": "paused", "at": 0.2, "pause": {"frames": 6}},
                     {"name": "pressed", "atPausedFrame": 2, "control": {"press": "MENU"}}],
              "expect": [{"name": "open at paused frame 3", "atPausedFrame": 3, "on": "field", "who": "Rf", "memory": "RangefinderState", "field": "MenuOpen", "op": "==", "value": 1},
                         {"name": "closed at paused frame 1", "atPausedFrame": 1, "on": "field", "who": "Rf", "memory": "RangefinderState", "field": "MenuOpen", "op": "==", "value": 1},
                         {"name": "the marker never moves in the pause", "never": {"on": "field", "who": "Rf", "memory": "RangefinderState", "field": "Moved", "op": "==", "value": 1}, "after": "paused", "before": "paused"}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Obs", 1, 100, 0).Unit("Rf", 2, 100, 0);
        w.St = new FakeStation();
        var menu = new JsonObject { ["MenuOpen"] = 0, ["Moved"] = 0 };
        w.Memories[(2, "RangefinderState")] = menu;
        var v = new ScenarioVerification(c, null, false, w, 0);
        double rel = 0;
        int held = 0;
        for (int frame = 0; frame < 40; frame++)
        {
            v.Observe(rel);
            if (w.St.Calls.Count >= 2 && menu["MenuOpen"]!.GetValue<int>() == 0) menu["MenuOpen"] = 1;   // the press lands on paused frame 2; the device answers
            if (held == 3) menu["Moved"] = 1;            // broken on paused frame 4 — between two cadence samples
            if (held == 4) menu["Moved"] = 0;
            if (v.HoldStep()) { held++; continue; }      // no step: the sim time stands still
            v.ApplyDue(rel);
            rel += 1d / 60d;
        }
        Assert.Equal(6, held);
        Assert.Equal(new[] { "possess 1", "control MENU aim=" }, w.St.Calls);
        Assert.Equal(40, w.St.Frames);                    // every frame, paused ones too
        Assert.Equal(0, w.HudFeedKept);                   // no hud row: the gizmo gate is left alone
        var verdicts = v.Finish(rel, 0).Verdicts.ToDictionary(x => x.Name, x => x.Ok);
        Assert.True(verdicts["open at paused frame 3"]);
        Assert.False(verdicts["closed at paused frame 1"], "judged on paused frame 1 only — before the press");
        Assert.False(verdicts["the marker never moves in the pause"], "every paused frame is sampled");
    }

    /// <summary>⭐ S1e-2 — the <c>hud</c> cue: a source's run (count, a text that compares) through the world's published frame; <c>"station:1"</c> reads
    /// whatever the station's view is bound to now (the eye ⇒ nothing); the field cue's <c>also</c> reads the same memory struct.</summary>
    [Fact]
    public void S1e2_TheHudCue_JudgesTheSourcesRun_AndTheStationsView()
    {
        var c = Parse("""
            { "runFor": 10,
              "expect": [{"name": "the rangefinder's run shows 452 m", "on": "hud", "source": "Rf", "text": ["contains", "452"]},
                         {"name": "the view shows the binoculars", "on": "hud", "source": "station:1", "text": ["==", "BINOCULARS"]},
                         {"name": "the binoculars draw a run", "on": "hud", "source": "Bn", "count": [">", 1]},
                         {"name": "a range within", "on": "field", "who": "Rf", "memory": "RangefinderState", "field": "LastRange", "op": ">=", "value": 450, "also": [{"path": "LastRange", "op": "<=", "value": 455}]}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Rf", 2, 100, 0).Unit("Bn", 3, 100, 0);
        w.St = new FakeStation();
        w.Huds[2] = new() { "LAST RANGE", "452 m" };
        w.Huds[3] = new() { "BINOCULARS", "7×" };
        w.Memories[(2, "RangefinderState")] = new JsonObject { ["LastRange"] = 460.0 };
        var v = new ScenarioVerification(c, null, false, w, 0);
        for (int i = 0; i < 3; i++) v.Observe(0.01 * i);
        Assert.Equal(3, w.HudFeedKept);                   // ⭐ a run that reads a HUD holds the headless gizmo gate open on EVERY frame (CE-11045)
        var book = new ConditionBook(c, w, 0);
        book.Observe(1);
        Assert.True(book.Times.ContainsKey("the rangefinder's run shows 452 m"));
        Assert.True(book.Times.ContainsKey("the binoculars draw a run"));
        Assert.False(book.Times.ContainsKey("the view shows the binoculars"), "the view is the plain eye");
        Assert.False(book.Times.ContainsKey("a range within"), "460 is outside 450…455 (also)");
        w.St.BoundSource = 3;
        w.Memories[(2, "RangefinderState")] = new JsonObject { ["LastRange"] = 452.0 };
        book.Observe(2);
        Assert.True(book.Times.ContainsKey("the view shows the binoculars"));
        Assert.True(book.Times.ContainsKey("a range within"));
    }

    /// <summary>
    /// ⭐⭐ S1e-2 — the SCRIPTED STATION on a real world: possessed (the body's row names its station), its view bound to one of the devices that station
    /// operates, a press by the device type's channel NAME and an aim: one frame per operated device every frame through the shared sender — the press on
    /// the BOUND device only, Viewed on it only, its look pointing at the aimed unit's centre; a press on an unknown button is refused with the type's
    /// channels; a steady frame allocates nothing.
    /// </summary>
    [Fact]
    public void S1e2_TheScriptedStation_SendsAFramePerOperatedDevice_PressesByName_AimsTheLook()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
        w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var type = new Fdp.Interfaces.TkbTemplate("Rangefinder", 640);
        type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DeviceDefDto { Behavior = "DeviceRangefinder", Elements = { B("RANGE"), B("MODE"), B("MENU"), B("SELECT") } });
        db.Register(type);
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var station = (StationId)9;
        static Fdp.Toolkit.Tkb.Domain.DeviceElementDto B(string n) => Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button(n);
        Entity Make(int id, string name, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity { Value = id });
            w.AddComponent(e, new EntityInfo { Name = name });
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            map.Register(id, e);
            return e;
        }
        var obs = Make(1, "Obs", Vector3.Zero);
        var target = Make(5, "Target", new Vector3(100f, 100f, 0f));
        var rf = Make(2, "Rf", Vector3.Zero); var other = Make(3, "Other", Vector3.Zero);
        foreach (var d in new[] { rf, other })
        {
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 640 });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = station, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
        }
        var s = new ScriptedStation(() => w, id =>
        {
            w.AddComponent(obs, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = station, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            return null;
        });
        Assert.NotNull(s.View(2));                                  // nothing possessed yet
        Assert.Null(s.Possess(1));
        s.Encoder.Clock = () => 0d;                                  // ⭐ SD-S5v — no wall-clock heal inside this rail
        Assert.NotNull(s.View(77));                                 // not a device he operates
        Assert.Null(s.View(2));
        Assert.Equal(2, s.BoundSource);
        Assert.Contains("RANGE, MODE, MENU, SELECT", s.Control(new StationAction { Kind = "control", Press = new[] { "FIRE" } }, 0)!);
        Assert.Null(s.Control(new StationAction { Kind = "control", Press = new[] { "menu" }, AimAt = "Target" }, 0));
        s.Frame(0);
        w.Bus.SwapBuffers();
        var frames = ((Fdp.ModuleHost.Abstractions.ISimulationView)w).ReadEvents<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>().ToArray();
        Assert.Equal(2, frames.Length);                             // one per operated device (its first: the look, Viewed)
        var mine = frames.Single(f => f.Device == rf); var theirs = frames.Single(f => f.Device == other);
        Assert.Equal(station, mine.Station);
        Assert.Equal(Fdp.Toolkit.Behavior.Devices.DeviceInputSource.Script, mine.Source);
        bool Pressed(Fdp.Toolkit.Behavior.Devices.DeviceInputEvent e, int button)
        {
            for (int i = 0; i < e.Count; i++)
                if (e.Changes[i].Kind == Fdp.Toolkit.Behavior.Devices.InputChangeKind.ButtonDown && e.Changes[i].Element == button) return true;
            return false;
        }
        Assert.True(Pressed(mine, 2));                              // MENU = button 2, on the bound device only
        Assert.False(Pressed(theirs, 2));
        Assert.NotEqual(0, mine.PoseMask & Fdp.Toolkit.Behavior.Devices.DeviceInputEvent.ViewedOn);
        Assert.Equal(0, theirs.PoseMask & Fdp.Toolkit.Behavior.Devices.DeviceInputEvent.ViewedOn);
        var dir = Vector3.Transform(Vector3.UnitX, mine.Orientation);
        Assert.True(Vector3.Dot(Vector3.Normalize(dir), Vector3.Normalize(new Vector3(100f, 100f, ScriptedStation.AimHeight))) > 0.9999f, $"the look points at the target ({dir})");
        for (int i = 0; i < 20; i++) { s.Frame(0); w.Bus.SwapBuffers(); }
        // ⭐ S1e-3 — nothing changed: nothing sent (a device's recorded input must not depend on how many frames a sim instant had — dv-replay-hud)
        long sent = s.FramesSent;
        Assert.Equal(2, sent);
        Assert.Null(s.Control(new StationAction { Kind = "control", Press = new[] { "RANGE" } }, 0));
        s.Frame(0);
        Assert.Equal(sent + 1, s.FramesSent);                        // the press: the bound device's frame only
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 50; i++) { s.Frame(0); w.Bus.SwapBuffers(); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>
    /// ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-180, the grammar's <c>do: body</c>) — the scripted trainee drives the possessed BODY
    /// through its control frames (the host's control service): <c>walk</c> heads him for a unit (forward, facing it) and stops him within
    /// <see cref="ScriptedStation.ArriveM"/>; <c>use</c> presses USE once on a unit (a new UseSeq, verb 0, the unit's network id); frames go only ON CHANGE (never
    /// frame-paced); the grammar parses <c>body</c> and names its mistakes; with no possession or no control service it says why. ✅ Red-proof (compiles): the
    /// on-change test removed ⇒ 21 frames for 21 unchanged instants ⇒ red.
    /// </summary>
    /// <summary>⭐ CE-4810 G-4b — <c>body.gait</c>: <c>"run"</c> sends the body's Gait 0 (the type's top speed), <c>"walk"</c> Gait 1; absent leaves the gait as it was; anything else is refused.
    /// 🔴 Red-proof (compiles): the parse ignoring <c>gait</c> ⇒ <c>Run</c> stays null ⇒ red.</summary>
    [Fact]
    public void G4b_TheScriptedBody_TakesAGait_RunOrWalk()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "r", "at": 1, "body": {"station": 1, "walk": [5, 6], "gait": "run"}}, {"name": "w", "at": 2, "body": {"walk": [7, 8], "gait": "walk"}}, {"name": "n", "at": 3, "body": {"walk": [9, 9]}}],
              "expect": [{"name": "x", "on": "field", "who": "Device", "path": "IsEmbarkedTag.Seat", "op": "==", "value": 4, "after": "n"}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.True(c.Do[0].Station!.Run); Assert.False(c.Do[1].Station!.Run); Assert.Null(c.Do[2].Station!.Run);
        Parse("""{ "runFor": 10, "do": [{"at": 1, "body": {"walk": [1, 1], "gait": "sprint"}}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("body.gait is", StringComparison.Ordinal));
    }

    [Fact]
    public void SDS5e_TheScriptedBody_WalksToAUnit_AndPressesUseOnIt_OnChangeOnly()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "w", "at": 1, "body": {"station": 1, "walk": "Device"}}, {"name": "u", "at": 3, "body": {"use": "Device"}},
                     {"at": 4, "body": {"walk": [5, 6]}}],
              "expect": [{"name": "x", "on": "field", "who": "Device", "path": "IsEmbarkedTag.Seat", "op": "==", "value": 4, "after": "u"}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(("body", "Device", (string?)null), (c.Do[0].Station!.Kind, c.Do[0].Station!.WalkTo, c.Do[0].Station!.UseOn));
        Assert.Equal("Device", c.Do[1].Station!.UseOn);
        Assert.Equal(new Vector3(5f, 6f, 0f), c.Do[2].Station!.WalkPoint);
        Parse("""{ "runFor": 10, "do": [{"at": 1, "body": {"station": 1}}, {"at": 1, "body": {"use": 3, "jump": 1}}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("body needs walk, use, drive or climb", StringComparison.Ordinal));   // ⭐ CE-13062 — climb is the third
        var cl = Parse("""{ "runFor": 10, "do": [{"at": 1, "body": {"climb": true}}, {"at": 2, "body": {"walk": [1, 2], "climb": false}}], "expect": [{"name": "x", "on": "field", "who": "Device", "path": "Health.Current", "op": ">", "value": 0}] }""", out var clOk);
        Assert.Empty(clOk);
        Assert.Equal((true, false), (cl.Do[0].Station!.Climb, cl.Do[1].Station!.Climb));
        Parse("""{ "runFor": 10, "do": [{"at": 1, "body": {"climb": "yes"}}] }""", out var clBad);
        Assert.Contains(clBad, p => p.Contains("body.climb is true or false", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("body: unknown key 'jump'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("body.use is a unit's name", StringComparison.Ordinal));

        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        Entity Make(int id, string name, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity { Value = id });
            w.AddComponent(e, new EntityInfo { Name = name });
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            map.Register(id, e);
            return e;
        }
        var man = Make(1, "Man", Vector3.Zero);
        Make(2, "Device", new Vector3(0f, 6f, 0f));
        var sent = new List<Fdp.Toolkit.Behavior.Possession.OperatorControlFrameEvent>();
        var noControl = new ScriptedStation(() => w, _ => null);
        Assert.Null(noControl.Possess(1));
        Assert.Contains("no control service", noControl.Body(new StationAction { Kind = "body", WalkTo = "Device" }, 0)!);
        var s = new ScriptedStation(() => w, _ => null, control: (id, f) => { Assert.Equal(1, id); sent.Add(f); return null; });
        Assert.Contains("do: possess first", s.Body(new StationAction { Kind = "body", WalkTo = "Device" }, 0)!);
        Assert.Null(s.Possess(1));
        Assert.Contains("no unit 'Ghost'", s.Body(new StationAction { Kind = "body", WalkTo = "Ghost" }, 0)!);

        Assert.Null(s.Body(new StationAction { Kind = "body", WalkTo = "Device" }, 0));
        var walk = Assert.Single(sent);
        Assert.Equal((1f, MathF.Round(MathF.PI / 2f * 50f) / 50f, (byte)0), (walk.Forward, walk.Yaw, walk.UseSeq));   // north, toward the device
        for (int i = 0; i < 20; i++) s.Frame(0);
        Assert.Single(sent);                                                                                        // nothing changed: nothing sent
        w.GetComponentRW<SimTransform>(man).Position = new Vector3(0f, 5.5f, 0f);                                   // he arrived (within ArriveM)
        s.Frame(0);
        Assert.Equal(0f, sent[^1].Forward);
        Assert.Null(s.Body(new StationAction { Kind = "body", UseOn = "Device" }, 0));
        Assert.Equal(((byte)1, (byte)0, 2), (sent[^1].UseSeq, sent[^1].UseVerb, sent[^1].UseTarget));             // one use press, the primary, on the device
        int n = sent.Count;
        for (int i = 0; i < 20; i++) s.Frame(0);
        Assert.Equal(n, sent.Count);
    }

    /// <summary>⭐ <c>CE-13466</c> (<c>do: body drive</c>) — once the station holds the vehicle its man drives, his frames go to the VEHICLE: throttle and the wheel toward the point (+ = left), nothing once
    /// there; before that (on foot, or a host with no hand-over) none do.</summary>
    [Fact]
    public void CE13466_TheStationDrivesTheVehicleItsManSitsAtTheWheelOf()
    {
        var c = Parse("""{ "runFor": 10, "do": [{"at": 1, "body": {"station": 1, "drive": [100, 0]}}, {"at": 2, "body": {"drive": "Van"}}], "expect": [{"name": "x", "on": "exists", "who": "Van"}] }""", out var ok);
        Assert.Empty(ok);
        Assert.Equal((new Vector3(100f, 0f, 0f), "Van"), (c.Do[0].Station!.DrivePoint!.Value, c.Do[1].Station!.DriveTo));

        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        Entity Make(int id, string name, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity { Value = id });
            w.AddComponent(e, new EntityInfo { Name = name });
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            map.Register(id, e);
            return e;
        }
        Make(1, "Man", Vector3.Zero);
        var car = Make(2, "Car", Vector3.Zero);
        var orders = new Hrot.Common.Orders.EntityOrders(w, map, geo: null);
        var sent = new List<(int Id, Fdp.Toolkit.Behavior.Possession.OperatorControlFrameEvent F)>();
        string? Sent(int id, Fdp.Toolkit.Behavior.Possession.OperatorControlFrameEvent f) { sent.Add((id, f)); return null; }
        var drive = new StationAction { Kind = "body", DrivePoint = new Vector3(0f, 100f, 0f) };

        var footOnly = new ScriptedStation(() => w, _ => null, control: Sent);
        Assert.Null(footOnly.Possess(1));
        Assert.Contains("cannot take the wheel", footOnly.Body(drive, 0)!);

        var s = new ScriptedStation(() => w, _ => null, control: Sent, handOver: new Hrot.Common.Orders.DriveHandOver(() => w, () => orders));
        Assert.Null(s.Possess(1));
        Assert.Null(s.Body(drive, 0));
        Assert.DoesNotContain(sent, x => x.Id == 2);   // he does not sit at the wheel

        w.AddComponent(car, new Fdp.Toolkit.Behavior.Possession.PossessedBy { Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1, StationNodeId = (StationId)orders.StationFor(car) });
        s.Frame(0.1);
        Assert.Equal(2, sent[^1].Id);
        Assert.True(sent[^1].F.Forward > 0f);
        Assert.Equal(1f, sent[^1].F.Steer);            // the point is to his left
        w.GetComponentRW<SimTransform>(car).Position = new Vector3(0f, 97f, 0f);
        s.Frame(0.2);
        Assert.Equal((2, 0f, 0f), (sent[^1].Id, sent[^1].F.Forward, sent[^1].F.Steer));   // there: he lets go
    }

    /// <summary>
    /// ⭐⭐ SD-S5v (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13e D-122 / D-125 / D-130, the grammar's <c>do: click</c>) — the scripted trainee CLICKS a HUD
    /// button by its element NAME through the panel's one click path: the button's rectangle is found in the HUD run a view bound to the device keeps (the chip's
    /// PanelButton, drawn by <c>HudPanel.Button</c>) and its centre is hit-tested — the event is EXACTLY the one <c>press</c> makes (one press, every source); a chip
    /// the HUD does not draw cannot be clicked, an unknown name is refused with the type's elements; the grammar parses <c>click</c> and names its mistakes.
    /// 🔴 Red-proof (compiles): <c>Click</c> pressing the element without the hit test (the HUD bypassed) ⇒ the undrawn-chip row passes a click ⇒ red.
    /// </summary>
    [Fact]
    public void SDS5v_AScriptedClick_HitsTheChipsPanelButton_AndIsExactlyAPress()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "k", "at": 1, "click": {"station": 1, "button": "MENU"}}],
              "expect": [{"name": "open", "on": "field", "who": "Rf", "memory": "RangefinderState", "field": "MenuOpen", "op": "==", "value": 1, "after": "k"}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(("click", "MENU"), (c.Do[0].Station!.Kind, c.Do[0].Station!.Button));
        Parse("""{ "runFor": 10, "do": [{"at": 1, "click": {"station": 1}}, {"at": 1, "click": {"button": "X", "extra": 1}}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("click is {station, button}", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("click: unknown key 'extra'", StringComparison.Ordinal));

        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
        w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var type = new Fdp.Interfaces.TkbTemplate("Rangefinder", 640);
        static Fdp.Toolkit.Tkb.Domain.DeviceElementDto B(string n) => Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button(n);
        type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DeviceDefDto { Behavior = "DeviceRangefinder", Elements = { B("RANGE"), B("MODE"), B("MENU"), B("SELECT") } });
        db.Register(type);
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var station = (StationId)9;
        var obs = w.CreateEntity(); w.AddComponent(obs, new NetworkIdentity { Value = 1 }); map.Register(1, obs);
        var rf = w.CreateEntity(); w.AddComponent(rf, new NetworkIdentity { Value = 2 }); map.Register(2, rf);
        w.AddComponent(rf, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 640 });
        w.AddComponent(rf, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = station, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
        // the device's HUD run, as its projector draws it: MENU's chip only (RANGE is not drawn)
        var hud = new DebugPrimitiveBuffer(64);
        hud.BeginScope(2);
        HudPanel.Button(hud, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, 2, new Vector2(1000f, 300f), new Vector2(200f, 50f), new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32("MENU"),
                        HudPanel.Badge("P"), PanelButtonState.Normal, HudPanel.HotkeyCode("P"), DebugTraceLayers.DeviceHud);
        hud.EndScope();
        var s = new ScriptedStation(() => w, id =>
        {
            w.AddComponent(obs, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = station, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            return null;
        }, () => hud.GetFrame());
        s.Encoder.Clock = () => 0d;
        Assert.Null(s.Possess(1));
        Assert.Null(s.View(2));

        Fdp.Toolkit.Behavior.Devices.InputChange[] Changes()
        {
            s.Frame(0);
            w.Bus.SwapBuffers();
            var events = ((Fdp.ModuleHost.Abstractions.ISimulationView)w).ReadEvents<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>().ToArray().Where(e => e.Device == rf).ToArray();
            return events.SelectMany(e => Enumerable.Range(0, e.Count).Select(i => e.Changes[i])).ToArray();
        }
        Changes();                                                   // the first: the look and Viewed
        Assert.Null(s.Click(new StationAction { Kind = "click", Button = "MENU" }, 0));
        var clicked = Changes();
        Assert.Null(s.Control(new StationAction { Kind = "control", Press = new[] { "MENU" } }, 0));
        var pressed = Changes();
        Assert.Equal(pressed, clicked);                              // the same bytes
        Assert.Equal((Fdp.Toolkit.Behavior.Devices.InputChangeKind.ButtonDown, (byte)2), (clicked[0].Kind, clicked[0].Element));
        Assert.Contains("no 'RANGE' button", s.Click(new StationAction { Kind = "click", Button = "RANGE" }, 0)!);   // not drawn ⇒ not clickable
        Assert.Contains("RANGE, MODE, MENU, SELECT", s.Click(new StationAction { Kind = "click", Button = "FIRE" }, 0)!);
        Assert.Empty(Changes());
    }

    /// <summary>A world with two devices Operated by stations 2 and 3 (a cabin's driver controls and designator) — and NO body anywhere (TST-10).</summary>
    private static (EntityRepository W, Entity Drive, Entity Laser) BodylessCabin()
    {
        var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
        w.Bus.Register<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var drive = new Fdp.Interfaces.TkbTemplate("Driver controls", 650);
        drive.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DeviceDefDto { Behavior = "DeviceDriverControls", Elements = { Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ENGINE"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("THROTTLE") } });
        db.Register(drive);
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        Entity Device(int net, long type, int station)
        {
            var d = w.CreateEntity(); w.AddComponent(d, new NetworkIdentity { Value = net }); map.Register(net, d);
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = type });
            w.AddComponent(d, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (StationId)station, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
            return d;
        }
        return (w, Device(20, 650, 0x20001), Device(21, 643, 0x30001));
    }

    private static Fdp.Toolkit.Behavior.Devices.DeviceInputEvent[] Sent(EntityRepository w, ScriptedStation s)
    {
        s.Frame(0);
        w.Bus.SwapBuffers();
        return ((Fdp.ModuleHost.Abstractions.ISimulationView)w).ReadEvents<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>().ToArray();
    }

    /// <summary>
    /// ⭐ §16 (DESIGN_Scenario_Regression, user-approved 2026-11-30; CE-4750 cabins) — a station WITHOUT a body operates the devices whose <c>Operated</c> row names its
    /// OWN id: <c>view</c> binds the cabin seat's device, <c>control</c> presses ENGINE and sets THROTTLE on it, and the frames go out under the station's id. With no own
    /// id it still refuses as before. 🔴 Red-proof: <c>Sources</c> without the own-id fallback (body-only) ⇒ the view is refused ⇒ red.
    /// </summary>
    [Fact]
    public void Scripted_NoBody_OperatesItsStationsDevice()
    {
        var (w, drive, _) = BodylessCabin();
        using var _w = w;
        Assert.Contains("operates no device", new ScriptedStation(() => w, _ => null).View(20)!);   // no body, no own id: refused as before
        var s = new ScriptedStation(() => w, _ => "no possess here", ownStation: () => (StationId)0x20001);
        s.Encoder.Clock = () => 0d;
        Assert.Null(s.View(20));
        Assert.Equal(drive, s.BoundDevice);
        Assert.Null(s.Control(new StationAction { Kind = "control", Press = new[] { "ENGINE" }, Axes = new[] { (0, 0.6f) } }, 0));
        var sent = Sent(w, s);
        Assert.NotEmpty(sent);
        Assert.All(sent, e => Assert.Equal((drive, (StationId)0x20001), (e.Device, e.Station)));   // its device, under its own id
        Assert.Contains(sent, e => Enumerable.Range(0, e.Count).Any(i => e.Changes[i].Kind == Fdp.Toolkit.Behavior.Devices.InputChangeKind.ButtonDown));
    }

    /// <summary>
    /// ⭐ §16 — the device's OWN row is the authority: a body-less station cannot view, press or send to a device Operated by ANOTHER station (the gunner's designator
    /// from the driver's seat — <c>tr-cabin-driver-alone</c> / <c>-only-gunner-lases</c>). 🔴 Red-proof: <c>Sources</c> ignoring the station (every Operated device) ⇒ red.
    /// </summary>
    [Fact]
    public void Scripted_NoBody_CannotReachAnotherStationsDevice()
    {
        var (w, _, laser) = BodylessCabin();
        using var _w = w;
        var driverSeat = new ScriptedStation(() => w, _ => "no possess here", ownStation: () => (StationId)0x20001);
        driverSeat.Encoder.Clock = () => 0d;
        Assert.Contains("is not operated by this station", driverSeat.View(21)!);   // the designator names station 3
        Assert.Null(driverSeat.View(20));
        Assert.Null(driverSeat.Control(new StationAction { Kind = "control", Press = new[] { "ENGINE" } }, 0));
        Assert.DoesNotContain(Sent(w, driverSeat), e => e.Device == laser);
    }

    public enum S1e2Mode : byte { One = 0, Two = 1 }

    [UnitMemory]
    public struct S1e2Memory
    {
        public S1e2Mode Mode;
        public float Range;
        public Entity Hit;
    }

    /// <summary>⭐ S1e-2 — the <c>field</c> cue's <c>memory</c> reads a unit's <c>[UnitMemory]</c> struct BY NAME on a real store: enums by name, numbers,
    /// an entity as the name of the unit it holds; an unknown struct name is null (the row then holds nothing).</summary>
    [Fact]
    public void S1e2_UnitMemoryJson_ReadsAStructByName()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<EntityInfo>();
        Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(w);
        var marker = w.CreateEntity();
        w.AddComponent(marker, new EntityInfo { Name = "Marker 450" });
        var device = w.CreateEntity();
        Fdp.Toolkit.Behavior.UnitMemory.Set(w, device, new S1e2Memory { Mode = S1e2Mode.Two, Range = 451.5f, Hit = marker });
        var json = UnitMemoryJson.Read(w, device, nameof(S1e2Memory))!;
        Assert.Equal("Two", json["Mode"]!.GetValue<string>());
        Assert.Equal(451.5, json["Range"]!.GetValue<double>(), 3);
        Assert.Equal("Marker 450", json["Hit"]!.GetValue<string>());
        Assert.Null(UnitMemoryJson.Read(w, device, "NoSuchMemory"));
    }

    /// <summary>⭐ S1e-2 — the HUD reader: the frame as a view BOUND to a source draws it (<c>HudScopes.Keep</c>): that run's texts kept, another source's
    /// removed, the run's size counted; the plain eye's run is empty.</summary>
    [Fact]
    public void S1e2_HudRuns_ReadTheBoundSourcesRun_Only()
    {
        static Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive Text(string t)
            => new() { Shape = Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Text, TextContent = new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32(t) };
        var frame = new[]
        {
            Text("a unit label"),
            Fdp.Toolkit.Diagnostics.Gizmos.HudScopes.Make(2, 2), Text("LASER RANGEFINDER"), Text("452 m"),
            Fdp.Toolkit.Diagnostics.Gizmos.HudScopes.Make(3, 1), Text("BINOCULARS"),
        };
        Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive[] a = Array.Empty<Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive>(), b = a;
        var texts = new List<string>();
        Assert.Equal(2, HudRuns.Read(frame, 2, texts, ref a, ref b));
        Assert.Equal(new[] { "a unit label", "LASER RANGEFINDER", "452 m" }, texts);
        texts.Clear();
        Assert.Equal(1, HudRuns.Read(frame, 3, texts, ref a, ref b));
        Assert.DoesNotContain("452 m", texts);
        texts.Clear();
        Assert.Equal(0, HudRuns.Read(frame, 0, texts, ref a, ref b));
    }

    // ── ⭐⭐ CE-13146 — fighting aboard a moving vehicle ─────────────────────────────────────────

    /// <summary>A flat world with one framed vehicle (<paramref name="template"/>) named <c>Boat</c> (id 1) and the units a test adds.</summary>
    private sealed class Deck : IDisposable
    {
        public readonly EntityRepository W = new();
        public readonly FakeWorld F = new();
        public readonly Entity Vehicle;
        private readonly Fdp.Toolkit.Replication.Services.NetworkEntityMap _map = new();

        public Deck(string template = "lcm-well")
        {
            W.RegisterComponent<NetworkIdentity>(); W.RegisterComponent<SimTransform>();
            W.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>(); W.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            W.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            W.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>(); W.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            W.SetSingletonManaged(_map);
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""",
                "c13146", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder)));
            F.World = W;
            Vehicle = Unit(1, "Boat", Vector3.Zero);
            W.AddComponent(Vehicle, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new Fdp.Core.FixedString32(template) });
        }

        public Entity Unit(int id, string name, Vector3 at, float yawDeg = 0f)
        {
            var e = W.CreateEntity();
            W.AddComponent(e, new NetworkIdentity { Value = id });
            W.AddComponent(e, new SimTransform { Position = at, Rotation = Yawed(yawDeg) });
            _map.Register(id, e);
            F.U.Ids[name] = id;
            return e;
        }

        public void Move(Entity e, Vector3 at, float yawDeg = 0f)
        {
            W.Tick();
            W.SetComponent(e, new SimTransform { Position = at, Rotation = Yawed(yawDeg) });
        }

        private static Quaternion Yawed(float deg) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, deg * MathF.PI / 180f);
        public void Dispose() => W.Dispose();
    }

    private static ConditionBook Book(string json, FakeWorld w)
    {
        var checks = Parse(json, out var problems);
        Assert.Empty(problems);
        return new ConditionBook(checks, w, 0);
    }

    private static Verdict Of(ConditionBook book, string name) => book.Verdicts().Single(v => v.Name == name);

    /// <summary>🔴 Red-proof: <c>NearInHolds</c> not taking the position into the vehicle's frame ⇒ the turned boat's man is not at the frame point ⇒ red.</summary>
    [Fact]
    public void CE13146_NearIn_TakesThePointInTheTurningVehiclesOwnFrame()
    {
        using var d = new Deck();
        d.Move(d.Vehicle, new Vector3(100f, 100f, 0f), 90f);
        d.Unit(2, "Man", new Vector3(100f, 103f, 0.27f));
        const string json = """
            { "runFor": 10, "expect": [{"name": "forward", "on": "near", "who": "Man", "in": "Boat", "point": [3, 0], "within": 0.5},
                                       {"name": "not left", "on": "near", "who": "Man", "in": "Boat", "point": [0, 3], "within": 0.5},
                                       {"name": "wrong height", "on": "near", "who": "Man", "in": "Boat", "point": [3, 0, 3], "within": 0.5},
                                       {"name": "all aboard", "on": "near", "who": "*Man", "in": "Boat", "point": [3, 0], "within": 0.5, "quantifier": "all"}] }
            """;
        var book = Book(json, d.F);
        book.Observe(1);
        Assert.True(Of(book, "forward").Ok); Assert.False(Of(book, "not left").Ok); Assert.False(Of(book, "wrong height").Ok); Assert.True(Of(book, "all aboard").Ok);
        // the boat turns and the man does not: he is no longer forward of it
        var later = Book(json, d.F);
        d.Move(d.Vehicle, new Vector3(100f, 100f, 0f), 0f);
        later.Observe(1);
        Assert.False(Of(later, "forward").Ok); Assert.True(Of(later, "not left").Ok);
        Assert.Equal(new[] { "Man", "Boat" }.OrderBy(x => x), Parse(json.Replace("*Man", "Man"), out _).Expect[0].Cue.Names().OrderBy(x => x));
    }

    [Fact]
    public void CE13146_Aboard_StandingSeatedOrEither_OnTheNamedVehicleOnly()
    {
        using var d = new Deck();
        var stands = d.Unit(2, "Stander", Vector3.Zero);
        var sits = d.Unit(3, "Sitter", Vector3.Zero);
        d.Unit(4, "Ashore", Vector3.Zero);
        d.W.AddComponent(stands, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(1) });
        d.W.AddComponent(sits, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = d.Vehicle });
        var book = Book("""
            { "runFor": 10, "expect": [{"name": "stand", "on": "aboard", "who": "Stander", "of": "Boat", "how": "standing"},
                {"name": "stand is not seated", "on": "aboard", "who": "Stander", "of": "Boat", "how": "seated"},
                {"name": "sit", "on": "aboard", "who": "Sitter", "of": "Boat", "how": "seated"},
                {"name": "both", "on": "aboard", "who": "*S", "of": "Boat", "quantifier": "all"},
                {"name": "ashore", "on": "aboard", "who": "Ashore", "of": "Boat"},
                {"name": "not the man", "on": "aboard", "who": "Stander", "of": "Sitter"}] }
            """, d.F);
        book.Observe(1);
        Assert.True(Of(book, "stand").Ok); Assert.False(Of(book, "stand is not seated").Ok); Assert.True(Of(book, "sit").Ok);
        Assert.True(Of(book, "both").Ok); Assert.False(Of(book, "ashore").Ok); Assert.False(Of(book, "not the man").Ok);
    }

    /// <summary>🔴 Red-proof: the segment traced from the current place only (no previous) ⇒ the gunwale crossing is never seen ⇒ red.</summary>
    [Fact]
    public void CE13146_ThroughWall_AWalkThroughTheGunwale_NotThroughTheOpenBow_NorTheBoatsOwnMotion()
    {
        const string json = """{ "runFor": 10, "expect": [{"name": "w", "never": {"on": "throughwall", "who": "Man", "of": "Boat"}}] }""";
        bool Walk(Vector3 from, Vector3 to, bool seated = false, bool moveBoat = false)
        {
            using var d = new Deck();
            var man = d.Unit(2, "Man", from);
            if (seated) d.W.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = d.Vehicle });
            var book = Book(json, d.F);
            book.Observe(0);
            Assert.True(Of(book, "w").Ok);   // the first sample never holds
            if (moveBoat) d.Move(d.Vehicle, new Vector3(0f, 3f, 0f));
            d.Move(man, to);
            book.Observe(0.25);
            return !Of(book, "w").Ok;
        }
        Assert.True(Walk(new Vector3(0f, 0f, 0.27f), new Vector3(0f, 3.5f, 0.27f)));        // through the side
        Assert.False(Walk(new Vector3(6f, 0f, 0.27f), new Vector3(9f, 0f, 0.27f)));          // out over the open bow
        Assert.False(Walk(new Vector3(0f, 0f, 0.27f), new Vector3(0f, 1f, 0.27f)));          // across the deck
        Assert.False(Walk(new Vector3(0f, 0f, 0.27f), new Vector3(0f, 3.5f, 0.27f), seated: true));
        Assert.False(Walk(new Vector3(0f, 0f, 0.27f), new Vector3(0f, 3f, 0.27f), moveBoat: true));   // the boat carried him

        // tracked every FRAME: out and back between two samples is still seen
        using var f = new Deck();
        var m = f.Unit(2, "Man", new Vector3(0f, 0f, 0.27f));
        var b = Book(json, f.F);
        b.Observe(0);
        f.Move(m, new Vector3(0f, 3.5f, 0.27f)); b.TrackFrame();
        f.Move(m, new Vector3(0f, 0f, 0.27f)); b.TrackFrame();
        b.Observe(0.25);
        var v = Of(b, "w");
        Assert.False(v.Ok); Assert.Equal("Man", v.By);
    }

    /// <summary>⭐ <c>CE-13469</c> — with no vehicle named it judges the terrain's own buildings: the pane, the wall and the shut door count; along the wall, across the room and on a seat do not.</summary>
    [Fact]
    public void CE13469_ThroughWall_OfTheTerrainsBuildings_ThePaneTheWallTheShutDoor()
    {
        const string json = """{ "runFor": 10, "expect": [{"name": "w", "never": {"on": "throughwall", "who": "Man"}}] }""";
        bool Walk(Vector2 from, Vector2 to, bool seated = false)
        {
            using var d = new Deck();
            d.W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"building","label":"Shop","building":
                  {"storeys":[{"height":3.5,"walls":[
                    {"from":[0,0],"to":[12,0],"thickness":0.3,"material":"brick","openings":[{"kind":"window","at":1,"width":3,"sillZ":0.4,"headZ":2.6},{"kind":"door","at":6,"width":1.2,"doorId":"front","initial":"closed"},{"kind":"gap","at":9,"width":1.5}]},
                    {"from":[12,0],"to":[12,8],"thickness":0.3,"material":"brick"},{"from":[12,8],"to":[0,8],"thickness":0.3,"material":"brick"},{"from":[0,8],"to":[0,0],"thickness":0.3,"material":"brick"}]}]}},
                  "geometry":{"type":"Point","coordinates":[20,20]}}]}
                """, "shop"));
            var man = d.Unit(2, "Man", new Vector3(from, 0f));
            if (seated) d.W.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = d.Vehicle });
            var book = Book(json, d.F);
            book.Observe(0);
            d.Move(man, new Vector3(to, 0f));
            book.Observe(0.25);
            return !Of(book, "w").Ok;
        }
        Assert.True(Walk(new(22f, 19f), new(22f, 21f)));       // through the pane
        Assert.True(Walk(new(25f, 19f), new(25f, 21f)));       // through the wall
        Assert.True(Walk(new(26.6f, 19f), new(26.6f, 21f)));   // through the shut door
        Assert.False(Walk(new(29.7f, 19f), new(29.7f, 21f)));  // by the gap
        Assert.False(Walk(new(22f, 21f), new(30f, 25f)));      // across the shop
        Assert.False(Walk(new(25f, 19f), new(25f, 21f), seated: true));
    }

    [Fact]
    public void CE13146_WindowOf_ReadsTheVehiclesOwnPanes_IntactWithNoWindowTable()
    {
        using var d = new Deck("bus-saloon");
        var book = Book("""
            { "runFor": 10, "expect": [{"name": "intact", "on": "window", "of": "Boat", "is": "intact"},
                {"name": "broken", "on": "window", "of": "Boat", "is": "broken"},
                {"name": "a pane by the point", "on": "window", "of": "Boat", "is": "intact", "point": [1, 1.22], "within": 3},
                {"name": "no pane out there", "on": "window", "of": "Boat", "is": "intact", "point": [50, 0], "within": 3}] }
            """, d.F);
        book.Observe(1);
        Assert.True(Of(book, "intact").Ok); Assert.False(Of(book, "broken").Ok);
        Assert.True(Of(book, "a pane by the point").Ok); Assert.False(Of(book, "no pane out there").Ok);
    }

    [Fact]
    public void CE13146_Bearing_TheAngleOffTheBowToTheNearestLiveEnemy_WithinAndBeyond()
    {
        using var d = new Deck();
        d.Unit(2, "Enemy A", new Vector3(0f, 100f, 0f));
        d.Unit(3, "Enemy B", new Vector3(-20f, 0f, 0f));   // nearer, astern
        const string json = """
            { "runFor": 10, "expect": [{"name": "astern", "on": "bearing", "who": "Boat", "of": "*Enemy", "min": 170, "max": 180, "within": 25},
                {"name": "abeam", "on": "bearing", "who": "Boat", "of": "*Enemy", "min": 30, "max": 150},
                {"name": "too far", "on": "bearing", "who": "Boat", "of": "*Enemy", "min": 170, "max": 180, "beyond": 30}] }
            """;
        var book = Book(json, d.F);
        book.Observe(1);
        Assert.True(Of(book, "astern").Ok); Assert.False(Of(book, "abeam").Ok); Assert.False(Of(book, "too far").Ok);
        d.F.Comps[3] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 0 } };   // B dead: the nearest live one is abeam
        var second = Book(json, d.F);
        second.Observe(1);
        Assert.False(Of(second, "astern").Ok); Assert.True(Of(second, "abeam").Ok);
    }

    // ── ⭐ CE-13290 — the Living City cues (docs/DESIGN_Scenario_Regression.md §25) ──────────────────────

    /// <summary>⭐ Each new cue parses its good row; each mistake is named.</summary>
    [Theory]
    [InlineData("""{"name":"x","on":"near","who":"A","point":"@Hq","within":5}""", null)]
    [InlineData("""{"name":"x","on":"close","who":"A","from":"@Hq","m":5,"quantifier":"atLeast:50%"}""", null)]
    [InlineData("""{"name":"x","on":"grows","who":"A","from":[1,2],"since":"go","by":10}""", null)]
    [InlineData("""{"name":"x","on":"grows","who":"A","from":"@Hq","since":"go","by":10}""", null)]
    [InlineData("""{"name":"x","on":"indoors","who":"A","building":"H"}""", null)]
    [InlineData("""{"name":"x","on":"bearing","who":"A","point":"@Hq","min":90,"max":180}""", null)]
    [InlineData("""{"name":"x","on":"edge","edge":"e1","is":"closed"}""", null)]
    [InlineData("""{"name":"x","on":"door","building":"H","door":"front","is":"Open"}""", null)]
    [InlineData("""{"name":"x","on":"near","who":"A","point":"@","within":5}""", "point '@' names no key")]
    [InlineData("""{"name":"x","on":"close","who":"A","from":"B","m":5,"quantifier":"atLeast:0%"}""", "quantifier is any, all, atLeast:n or atLeast:P%")]
    [InlineData("""{"name":"x","on":"grows","who":"A","from":[1,2],"since":"go"}""", "a grows cue needs by")]
    [InlineData("""{"name":"x","on":"grows","who":"A","since":"go","by":1}""", "a grows cue needs from")]
    [InlineData("""{"name":"x","on":"close","who":"A","from":[1,2],"m":5}""", "a pair belongs to a grows cue")]
    [InlineData("""{"name":"x","on":"indoors","building":"H"}""", "an indoors cue needs who")]
    [InlineData("""{"name":"x","on":"bearing","who":"A","of":"B","point":[0,0],"min":90,"max":180}""", "a bearing cue needs of (the enemy) or point, exactly one")]
    [InlineData("""{"name":"x","on":"edge","edge":"e1","is":"busy"}""", "an edge cue's is is one of closed, open")]
    [InlineData("""{"name":"x","on":"door","building":"H","is":"Open"}""", "a door cue needs building")]
    [InlineData("""{"name":"x","on":"door","building":"H","door":"front","is":"Ajar"}""", "a door cue's is is one of Closed, Open, Locked, Destroyed")]
    [InlineData("""{"name":"x","on":"health","who":"A","below":0.5,"door":"front"}""", "door belongs to a door cue")]
    public void CE13290_TheNewCues_Parse_AndEachMistakeIsNamed(string row, string? problem)
    {
        Parse($$"""{"runFor":10,"anchors":{"go":{"on":"health","who":"A","below":0.5} },"expect":[{{row}}]}""", out var problems);
        if (problem == null) Assert.Empty(problems);
        else Assert.Contains(problems, p => p.Contains(problem, StringComparison.Ordinal));
    }

    /// <summary>⭐ "@Key": the key's position this sample, for <c>point</c> (near) and <c>from</c> (close). An unknown key holds nothing and is named at the start.
    /// 🔴 Red-proof: <c>PointOf</c> ignoring the key ⇒ "near the post" is red.</summary>
    [Fact]
    public void CE13290_AKey_IsTheKeyedEntitysPosition_EachSample()
    {
        using var d = new Deck();
        var man = d.Unit(2, "Man", new Vector3(10f, 0f, 0f));
        var post = d.Unit(3, "Post", new Vector3(100f, 0f, 0f));
        d.F.Keyed["Post"] = 3;
        const string json = """
            {"runFor":10,"expect":[{"name":"near the post","on":"near","who":"Man","point":"@Post","within":5},
              {"name":"close to the post","on":"close","who":"Man","from":"@Post","m":5},
              {"name":"near nothing","on":"near","who":"Man","point":"@Nowhere","within":500},
              {"name":"close to nothing","on":"close","who":"Man","from":"@Nowhere","m":500}]}
            """;
        var book = Book(json, d.F);
        book.Observe(1);
        Assert.False(Of(book, "near the post").Ok);
        d.Move(post, new Vector3(12f, 0f, 0f));      // the keyed entity moves to the man
        book.Observe(2);
        Assert.True(Of(book, "near the post").Ok);
        Assert.True(Of(book, "close to the post").Ok);
        Assert.False(Of(book, "near nothing").Ok);
        Assert.False(Of(book, "close to nothing").Ok);

        var checks = Parse(json, out _);
        var units = new Units(); units.Ids["Man"] = 2;
        Assert.Equal(new[] { "no entity with RefKey '@Nowhere' in s" }, ScenarioVerification.MissingNames(checks, units, d.F));
    }

    /// <summary>⭐ <c>close</c> / <c>far</c> count their units: <c>all</c> · <c>atLeast:n</c> · <c>atLeast:P%</c> (the dead not counted). 🔴 Red-proof: the percent form always met ⇒ "three quarters" is green with 2 of 4.</summary>
    [Fact]
    public void CE13290_CloseAndFar_HonourTheQuantifier()
    {
        using var d = new Deck();
        d.Unit(2, "Blue A", new Vector3(1f, 0f, 0f));
        d.Unit(3, "Blue B", new Vector3(2f, 0f, 0f));
        d.Unit(4, "Blue C", new Vector3(50f, 0f, 0f));
        d.Unit(5, "Blue D", new Vector3(60f, 0f, 0f));
        d.Unit(6, "Blue E", new Vector3(70f, 0f, 0f));
        d.F.Comps[6] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 0 } };   // dead: not counted
        var book = Book("""
            {"runFor":10,"expect":[{"name":"some","on":"close","who":"*Blue","point":[0,0],"m":5},
              {"name":"all","on":"close","who":"*Blue","point":[0,0],"m":5,"quantifier":"all"},
              {"name":"two","on":"close","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:2"},
              {"name":"half","on":"close","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:50%"},
              {"name":"three quarters","on":"close","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:75%"},
              {"name":"half far","on":"far","who":"*Blue","point":[0,0],"m":40,"quantifier":"atLeast:50%"}]}
            """, d.F);
        book.Observe(1);
        Assert.True(Of(book, "some").Ok);
        Assert.False(Of(book, "all").Ok);
        Assert.True(Of(book, "two").Ok);
        Assert.True(Of(book, "half").Ok);
        Assert.False(Of(book, "three quarters").Ok);
        Assert.True(Of(book, "half far").Ok);
    }

    /// <summary>⭐⭐ <c>CE-13383</c> — a counted <c>near</c> / <c>embark</c> cue counts its units (the same per-unit test as "any"). 📌 S6's gate probe: "atLeast:250 near the point"
    /// held with ONE man there; 29 rows in 22 scenarios said "all" / "atLeast" and read "any". 🔴 Red-proof: drop the counted branch ⇒ "all near" and "three aboard" are green.</summary>
    [Fact]
    public void CE13383_NearAndEmbark_HonourTheQuantifier()
    {
        using var d = new Deck();
        var a = d.Unit(2, "Blue A", new Vector3(1f, 0f, 0f));
        var b = d.Unit(3, "Blue B", new Vector3(2f, 0f, 0f));
        d.Unit(4, "Blue C", new Vector3(50f, 0f, 0f));
        d.Unit(5, "Blue D", new Vector3(60f, 0f, 0f));
        d.W.AddComponent(a, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
        d.W.AddComponent(b, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
        var book = Book("""
            {"runFor":10,"expect":[{"name":"some near","on":"near","who":"*Blue","point":[0,0],"m":5},
              {"name":"all near","on":"near","who":"*Blue","point":[0,0],"m":5,"quantifier":"all"},
              {"name":"two near","on":"near","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:2"},
              {"name":"three near","on":"near","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:3"},
              {"name":"half near","on":"near","who":"*Blue","point":[0,0],"m":5,"quantifier":"atLeast:50%"},
              {"name":"two aboard","on":"embark","who":"*Blue","is":true,"quantifier":"atLeast:2"},
              {"name":"three aboard","on":"embark","who":"*Blue","is":true,"quantifier":"atLeast:3"}]}
            """, d.F);
        book.Observe(1);
        Assert.True(Of(book, "some near").Ok);
        Assert.False(Of(book, "all near").Ok);
        Assert.True(Of(book, "two near").Ok);
        Assert.False(Of(book, "three near").Ok);
        Assert.True(Of(book, "half near").Ok);
        Assert.True(Of(book, "two aboard").Ok);
        Assert.False(Of(book, "three aboard").Ok);
    }

    /// <summary>⭐ <c>CE-13383</c> — a quantifier on a cue that cannot count units is refused at LOAD, never silently read as "any". 🔴 Red-proof: drop the check ⇒ no problem named.</summary>
    [Theory]
    [InlineData("""{"name":"x","on":"fire","who":"house","quantifier":"all"}""", true)]
    [InlineData("""{"name":"x","on":"window","who":"A","of":"house","quantifier":"atLeast:2"}""", true)]
    [InlineData("""{"name":"x","on":"near","who":"A","point":[0,0],"m":5,"quantifier":"atLeast:2"}""", false)]
    [InlineData("""{"name":"x","on":"close","who":"A","point":[0,0],"m":5,"quantifier":"all"}""", false)]
    public void CE13383_AQuantifier_OnACueThatCannotCount_IsRefusedAtLoad(string row, bool refused)
    {
        Parse("{\"runFor\":10,\"expect\":[" + row + "]}", out var problems);
        Assert.Equal(refused, problems.Any(p => p.Contains("quantifier belongs to a cue that counts units", StringComparison.Ordinal)));
    }

    /// <summary>⭐ <c>grows</c>: the distance now minus the distance when <c>since</c> happened. 🔴 Red-proof: <c>by</c> ignored ⇒ "ran 50 m" is green after 20 m.</summary>
    [Fact]
    public void CE13290_Grows_IsTheDistanceGainedSinceATime()
    {
        using var d = new Deck();
        var man = d.Unit(2, "Man", new Vector3(10f, 0f, 0f));
        var book = Book("""
            {"runFor":10,"anchors":{"go":{"on":"near","who":"Man","point":[10,0],"within":1}},
              "expect":[{"name":"fled 15 m","on":"grows","who":"Man","from":[0,0],"since":"go","by":15},
                        {"name":"fled 50 m","on":"grows","who":"Man","from":[0,0],"since":"go","by":50}]}
            """, d.F);
        book.Observe(1);
        d.Move(man, new Vector3(30f, 0f, 0f));
        book.Observe(2);
        Assert.True(Of(book, "fled 15 m").Ok);
        Assert.False(Of(book, "fled 50 m").Ok);
    }

    /// <summary>⭐ <c>bearing</c> to a point / key: facing away from it. 🔴 Red-proof: the point taken as no target ⇒ "facing away" is red.</summary>
    [Fact]
    public void CE13290_Bearing_ToAPoint_OrAKey()
    {
        using var d = new Deck();
        d.Unit(2, "Man", new Vector3(10f, 0f, 0f), 0f);   // faces east, away from the origin
        d.Unit(3, "Fire", Vector3.Zero);
        d.F.Keyed["Fire"] = 3;
        var book = Book("""
            {"runFor":10,"expect":[{"name":"facing away","on":"bearing","who":"Man","point":[0,0],"min":135,"max":180},
              {"name":"facing away from the key","on":"bearing","who":"Man","point":"@Fire","min":135,"max":180},
              {"name":"facing it","on":"bearing","who":"Man","point":[0,0],"min":0,"max":45}]}
            """, d.F);
        book.Observe(1);
        Assert.True(Of(book, "facing away").Ok);
        Assert.True(Of(book, "facing away from the key").Ok);
        Assert.False(Of(book, "facing it").Ok);
    }

    // a 10 x 8 m house "H" at (20,20) with a door "front" in its south wall, in a terrain named "t"
    private const string CueHouse = """
        {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,60,60],"groundZ":0},"features":[
          {"type":"Feature","properties":{"kind":"building","label":"H","building":{"footprint":[[0,0],[10,0],[10,8],[0,8]],
             "storeys":[{"height":3,"walls":[{"from":[0,0],"to":[10,0],"openings":[{"kind":"door","at":4.5,"width":1.2,"doorId":"front","initial":"closed"}]}]}]}},
           "geometry":{"type":"Point","coordinates":[20,20]}}]}
        """;

    /// <summary>⭐ <c>indoors</c>: inside the named (or any) building. 🔴 Red-proof: any position counted as indoors ⇒ "in H" is green outside.</summary>
    [Fact]
    public void CE13290_Indoors_IsInsideABuilding()
    {
        using var d = new Deck();
        d.W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(CueHouse, "t"));
        var man = d.Unit(2, "Man", new Vector3(5f, 5f, 0f));
        var book = Book("""
            {"runFor":10,"expect":[{"name":"in H","on":"indoors","who":"Man","building":"H"},
              {"name":"in any","on":"indoors","who":"Man"},
              {"name":"in K","on":"indoors","who":"Man","building":"K"}]}
            """, d.F);
        book.Observe(1);
        Assert.False(Of(book, "in H").Ok);
        Assert.False(Of(book, "in any").Ok);
        d.Move(man, new Vector3(25f, 24f, 0f));
        book.Observe(2);
        Assert.True(Of(book, "in H").Ok);
        Assert.True(Of(book, "in any").Ok);
        Assert.False(Of(book, "in K").Ok);
    }

    /// <summary>⭐ <c>edge</c>: the SUMO edge closed / open; nothing holds where no traffic runs. 🔴 Red-proof: the closed set not read ⇒ "e1 closed" is red.</summary>
    [Fact]
    public void CE13290_Edge_IsClosedOrOpen()
    {
        const string json = """
            {"runFor":10,"expect":[{"name":"e1 closed","on":"edge","edge":"e1","is":"closed"},{"name":"e1 open","on":"edge","edge":"e1","is":"open"},
              {"name":"e2 open","on":"edge","edge":"e2","is":"open"}]}
            """;
        var w = new FakeWorld { Closed = new List<string> { "e1" } };
        var book = Book(json, w);
        book.Observe(1);
        Assert.True(Of(book, "e1 closed").Ok); Assert.False(Of(book, "e1 open").Ok); Assert.True(Of(book, "e2 open").Ok);
        var none = Book(json, new FakeWorld());   // no traffic
        none.Observe(1);
        Assert.False(Of(none, "e1 closed").Ok); Assert.False(Of(none, "e2 open").Ok);
    }

    /// <summary>⭐ <c>door</c>: the live <c>DoorState</c> of the door's entity. 🔴 Red-proof: the state not compared ⇒ "open" is green while shut.</summary>
    [Fact]
    public void CE13290_Door_IsTheDoorEntitysState()
    {
        using var d = new Deck();
        d.W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(CueHouse, "t"));
        var door = d.W.CreateEntity();
        d.W.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Closed });
        d.W.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = "t/H/front" });
        const string json = """
            {"runFor":10,"expect":[{"name":"shut","on":"door","building":"H","door":"front","is":"Closed"},
              {"name":"open","on":"door","building":"H","door":"front","is":"Open"},
              {"name":"no such door","on":"door","building":"H","door":"back","is":"Closed"}]}
            """;
        var book = Book(json, d.F);
        book.Observe(1);
        Assert.True(Of(book, "shut").Ok); Assert.False(Of(book, "open").Ok); Assert.False(Of(book, "no such door").Ok);
        d.W.Tick();
        d.W.SetComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
        book.Observe(2);
        Assert.True(Of(book, "open").Ok);
    }

    /// <summary>⭐ <c>CE-13290</c> — a `never` row on a building label that does not exist FAILS, naming it. 🔴 Red-proof: unresolved references ignored in Verdicts ⇒ all three green.</summary>
    [Fact]
    public void CE13290_ANeverOnAnUnknownBuilding_Fails()
    {
        using var d = new Deck();
        d.W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(CueHouse, "t"));
        d.Unit(2, "Man", new Vector3(5f, 5f, 0f));
        var book = Book("""
            {"runFor":10,"expect":[{"name":"typo","never":{"on":"indoors","who":"Man","building":"K"}},
              {"name":"fine","never":{"on":"indoors","who":"Man","building":"H"}}]}
            """, d.F);
        book.Observe(1);
        Assert.False(Of(book, "typo").Ok);
        Assert.Contains("no building 'K'", Of(book, "typo").Note);
        Assert.True(Of(book, "fine").Ok);
    }

    /// <summary>⭐ <c>CE-13290</c> — a `never` on a door id that does not exist FAILS, naming it.</summary>
    [Fact]
    public void CE13290_ANeverOnAnUnknownDoor_Fails()
    {
        using var d = new Deck();
        d.W.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(CueHouse, "t"));
        var door = d.W.CreateEntity();
        d.W.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Closed });
        d.W.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = "t/H/front" });
        var book = Book("""
            {"runFor":10,"expect":[{"name":"typo","never":{"on":"door","building":"H","door":"back","is":"Open"}},
              {"name":"fine","never":{"on":"door","building":"H","door":"front","is":"Open"}}]}
            """, d.F);
        book.Observe(1);
        Assert.False(Of(book, "typo").Ok);
        Assert.Contains("no door 'back'", Of(book, "typo").Note);
        Assert.True(Of(book, "fine").Ok);
    }

    /// <summary>⭐ <c>CE-13290</c> — a `never` on an edge the net has not, or where no traffic runs, FAILS with the reason.</summary>
    [Fact]
    public void CE13290_ANeverOnAnUnknownEdge_Fails()
    {
        const string json = """
            {"runFor":10,"expect":[{"name":"typo","never":{"on":"edge","edge":"e9","is":"closed"}},
              {"name":"fine","never":{"on":"edge","edge":"e2","is":"closed"}}]}
            """;
        var book = Book(json, new FakeWorld { Closed = new List<string> { "e1" } });
        book.Observe(1);
        Assert.False(Of(book, "typo").Ok);
        Assert.Contains("no SUMO edge 'e9'", Of(book, "typo").Note);
        Assert.True(Of(book, "fine").Ok);
        var none = Book(json, new FakeWorld());
        none.Observe(1);
        Assert.False(Of(none, "fine").Ok);
        Assert.Contains("no traffic", Of(none, "fine").Note);
    }

    /// <summary>⭐ An ORDERING needs no cue of its own (§25): "all A before any B" = a state row with <c>quantifier: all</c>, and a <c>never</c> of B <c>before</c> it.</summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void CE13290_AllABeforeAnyB_IsAStateRowAndANeverBeforeIt(bool bFirst, bool ordered)
    {
        using var d = new Deck();
        var a1 = d.Unit(2, "A one", new Vector3(100f, 0f, 0f));
        var a2 = d.Unit(3, "A two", new Vector3(100f, 0f, 0f));
        var b = d.Unit(4, "B one", new Vector3(100f, 0f, 0f));
        var book = Book("""
            {"runFor":10,"expect":[{"name":"all A in","on":"close","who":"*A ","point":[0,0],"m":5,"quantifier":"all"},
              {"name":"no B before","never":{"on":"close","who":"*B ","point":[0,0],"m":5},"before":"all A in"}]}
            """, d.F);
        book.Observe(1);
        d.Move(a1, new Vector3(1f, 0f, 0f));
        if (bFirst) d.Move(b, new Vector3(2f, 0f, 0f));
        book.Observe(2);
        d.Move(a2, new Vector3(2f, 0f, 0f));
        book.Observe(3);
        d.Move(b, new Vector3(2f, 0f, 0f));
        book.Observe(4);
        book.Finish(10);
        Assert.True(Of(book, "all A in").Ok);
        Assert.Equal(ordered, Of(book, "no B before").Ok);
    }

    private static JsonObject ShotAt(int seq, double t, int shooter, params (string Kind, string Material, bool Passed)[] crossed) => new()
    {
        ["seq"] = seq, ["firedAt"] = t, ["shooter"] = shooter,
        ["crossings"] = new JsonArray(crossed.Select(c => (JsonNode)new JsonObject { ["kind"] = c.Kind, ["material"] = c.Material, ["passed"] = c.Passed }).ToArray()),
    };

    /// <summary>🔴 Red-proof: <c>InWhile</c> always true ⇒ the shot outside the interval counts ⇒ red.</summary>
    [Fact]
    public void CE13146_While_AShotCountsOnlyInASampleIntervalWhereTheInnerCueHeld_AndAStateCueOnlyWhileItHolds()
    {
        var w = new FakeWorld().Unit("Man", 1, 100, 0).Unit("Gate", 2, 100, 0);
        var book = Book("""
            { "runFor": 10, "expect": [{"name": "one", "on": "shot", "by": "Man", "while": {"on": "health", "who": "Gate", "below": 0.5}},
                {"name": "two", "on": "shot", "by": "Man", "n": 2, "while": {"on": "health", "who": "Gate", "below": 0.5}},
                {"name": "quiet", "never": {"on": "shot", "by": "Man"}, "while": {"on": "health", "who": "Gate", "below": 0.5}},
                {"name": "field gated", "on": "field", "who": "Man", "path": "Health.Current", "op": ">", "value": 0, "while": {"on": "health", "who": "Gate", "below": 0.5}}] }
            """, w);
        void Gate(int hp) => w.Comps[2] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 } };
        w.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 } };
        Gate(100); book.Observe(0); book.Observe(1);
        w.ShotRows.Add(ShotAt(1, 0.5, 1));                 // fired while the gate was up
        book.Observe(1);
        Assert.False(book.Times.ContainsKey("field gated"));
        Gate(10); book.Observe(2);                          // the inner cue holds for (1, 2]
        w.ShotRows.Add(ShotAt(2, 1.5, 1)); book.Observe(2);
        Gate(100); book.Observe(3);
        w.ShotRows.Add(ShotAt(3, 2.5, 1)); book.Observe(4);
        book.Finish(5);
        Assert.Equal(1.5, Of(book, "one").Time);
        Assert.False(Of(book, "two").Ok);                   // only one qualifying shot
        Assert.False(Of(book, "quiet").Ok); Assert.Equal(1.5, Of(book, "quiet").Time);
        Assert.Equal(2d, Of(book, "field gated").Time);
    }

    /// <summary>🔴 Red-proof: each sample weighing 1 instead of the sim time since the last ⇒ the uneven-step share is wrong ⇒ red.</summary>
    [Fact]
    public void CE13146_Share_TheTimeWeightedShareOfTheWindow_WhereTheCueHeld_AmongWhereWhileHeld()
    {
        var w = new FakeWorld().Unit("Man", 1, 100, 0).Unit("Gate", 2, 100, 0);
        var book = Book("""
            { "runFor": 20, "expect": [{"name": "half", "on": "share", "cue": {"on": "health", "who": "Man", "below": 0.5}, "value": 0.5, "atEnd": true},
                {"name": "over half", "on": "share", "cue": {"on": "health", "who": "Man", "below": 0.5}, "op": ">", "value": 0.5, "atEnd": true},
                {"name": "of the gated time", "on": "share", "cue": {"on": "health", "who": "Man", "below": 0.5}, "while": {"on": "health", "who": "Gate", "below": 0.5}, "value": 0.9, "atEnd": true},
                {"name": "too little time", "on": "share", "cue": {"on": "health", "who": "Man", "below": 0.5}, "value": 0.5, "atLeast": 30, "atEnd": true}] }
            """, w);
        void Hp(int unit, int hp) => w.Comps[unit] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 } };
        Hp(1, 100); Hp(2, 100); book.Observe(0);
        Hp(1, 10); Hp(2, 10); book.Observe(6);      // 6 s held (and gated)
        Hp(1, 100); Hp(2, 100); book.Observe(8);    // 2 s not held, not gated
        book.Observe(12);                           // 4 s not held, not gated
        book.Finish(12);
        Assert.True(Of(book, "half").Ok);           // 6 of 12 s = 0.5 exactly
        Assert.False(Of(book, "over half").Ok);
        Assert.True(Of(book, "of the gated time").Ok);   // 6 of 6 gated seconds
        Assert.False(Of(book, "too little time").Ok);
    }

    [Fact]
    public void CE13146_Through_APassedCrossingByKindOrMaterial()
    {
        var w = new FakeWorld().Unit("Man", 1, 100, 0);
        var book = Book("""
            { "runFor": 10, "expect": [{"name": "glass", "on": "shot", "by": "Man", "through": "glass"},
                {"name": "stopped is not through", "on": "shot", "by": "Man", "through": "steel"},
                {"name": "clean", "on": "shot", "by": "Man", "notThrough": "steel"},
                {"name": "never clean", "never": {"on": "shot", "by": "Man", "notThrough": "glass"}}] }
            """, w);
        book.Observe(0);
        w.ShotRows.Add(ShotAt(1, 0.5, 1, ("window", "glass", true), ("panel", "hull-side", false)));
        book.Observe(1); book.Finish(10);
        Assert.True(Of(book, "glass").Ok); Assert.False(Of(book, "stopped is not through").Ok); Assert.True(Of(book, "clean").Ok); Assert.True(Of(book, "never clean").Ok);
        Assert.All(book.ShotRows, r => Assert.False(r.ContainsKey("crossings")));   // the golden rows stay as they were
    }

    [Fact]
    public void CE13146_TheNewKeys_AreRefusedWithAReason()
    {
        Parse("""
            { "runFor": 10, "anchors": {"s": {"on": "share", "cue": {"on": "near", "who": "A", "point": [1, 1]}, "value": 1}},
              "expect": [{"name": "a", "on": "aboard", "who": "A"}, {"name": "b", "on": "aboard", "who": "A", "of": "B", "how": "lying"},
                {"name": "c", "on": "window", "is": "intact"}, {"name": "d", "on": "window", "is": "intact", "building": "x", "of": "B"},
                {"name": "e", "on": "bearing", "who": "A", "of": "B", "min": 90, "max": 30}, {"name": "f", "on": "near", "who": "A", "in": "B"},
                {"name": "g", "on": "health", "who": "A", "below": 0.5, "in": "B"}, {"name": "h", "on": "share", "cue": {"on": "shot", "by": "A"}, "value": 2},
                {"name": "i", "on": "health", "who": "A", "below": 0.5, "while": {"on": "hit", "target": "B"}},
                {"name": "j", "on": "task", "who": "A", "is": "Move", "through": "glass", "of": "B", "beyond": 3}] }
            """, out var problems);
        string all = string.Join(" | ", problems);
        foreach (var expected in new[]
        {
            "a share cue is judged by an atEnd expect row, not as an anchor", "an aboard cue needs of", "how is standing", "exactly one", "needs min and max",
            "a near cue with in needs who and point", "in belongs to a near cue", "takes a state cue, not a shot", "value is a share", "a share cue is judged with atEnd",
            "takes a state cue, not a hit", "through is true or false", "of belongs to", "beyond belongs to",
        })
            Assert.True(all.Contains(expected, StringComparison.Ordinal), expected + " — got: " + all);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5130</c> (DESIGN_Sparse_Terrain_Build §7a) — the <c>route</c> cue reads the path the mover HOLDS: planned (whole, ending at the order's point),
    /// length, ends, passes, avoids; a partial plan is not planned; a host with no pool reads the recorded <c>PathTrace</c>.
    /// 🔴 Red-proofs: planned without the end-of-path test ⇒ the partial plan reads planned; avoids inverted ⇒ red.
    /// </summary>
    [Fact]
    public void CE5130_TheRouteCue_JudgesThePathTheMoverHolds()
    {
        var c = Parse("""
            { "runFor": 10, "expect": [
              {"name": "planned", "on": "route", "who": "A", "planned": true},
              {"name": "length", "on": "route", "who": "A", "length": ["<=", 1500]},
              {"name": "long", "on": "route", "who": "A", "length": ["<=", 1100]},
              {"name": "ends", "on": "route", "who": "A", "ends": [1000, 0], "within": 5},
              {"name": "passes", "on": "route", "who": "A", "passes": [250, 200], "within": 5},
              {"name": "misses", "on": "route", "who": "A", "passes": [500, 0], "within": 100},
              {"name": "avoids", "on": "route", "who": "A", "avoids": [500, 0], "within": 100},
              {"name": "hits", "on": "route", "who": "A", "avoids": [500, 400], "within": 100}] }
            """, out var problems);
        Assert.Empty(problems);

        using var pool = new CarKinem.Trajectory.TrajectoryPoolManager();
        using var repo = new EntityRepository();
        repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
        repo.RegisterComponent<CarKinem.Core.NavState>();
        repo.RegisterComponent<CarKinem.Core.PathTrace>();
        repo.RegisterComponent<NetworkIdentity>();
        repo.RegisterComponent<EntityInfo>();
        var e = repo.CreateEntity();
        repo.AddComponent(e, new NetworkIdentity { Value = 7 });
        repo.AddComponent(e, new EntityInfo { Name = new FixedString64("A") });
        int path = pool.RegisterTrajectory(new Vector3[] { new(0, 0, 0), new(500, 400, 0), new(1000, 0, 0) }, null);
        repo.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent { IntentId = 3, Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint, FinalDestination = new Vector3(1000, 0, 0), ArrivalRadius = 2f });
        repo.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = 3 });
        repo.AddComponent(e, new CarKinem.Core.NavState { Mode = CarKinem.Core.KinematicsMode.CustomTrajectory, TrajectoryId = path });

        Dictionary<string, bool> Judge(bool withPool)
        {
            var world = new EditorVerifyWorld(() => repo, new Units(), _ => null, () => null, trajectories: withPool ? () => pool : null);
            var run = new ScenarioVerification(c, null, false, new FakeWorld { World = repo, Paths = world }.Unit("A", 7, 0, 0), 0);
            run.Observe(1);
            return run.Book.Verdicts().ToDictionary(v => v.Name, v => v.Ok);
        }

        var whole = Judge(true);
        foreach (var name in new[] { "planned", "length", "ends", "passes", "avoids" }) Assert.True(whole[name], name);
        foreach (var name in new[] { "long", "misses", "hits" }) Assert.False(whole[name], name);

        // a partial plan: 20 m short of the order's point
        int partial = pool.RegisterTrajectory(new Vector3[] { new(0, 0, 0), new(500, 400, 0), new(980, 0, 0) }, null);
        repo.SetComponent(e, new CarKinem.Core.NavState { Mode = CarKinem.Core.KinematicsMode.CustomTrajectory, TrajectoryId = partial });
        Assert.False(Judge(true)["planned"]);
        Assert.True(Judge(true)["length"]);

        // no pool (a host that holds none): the recorded trace
        Assert.False(Judge(false)["length"]);
        Assert.True(pool.TryGetTrajectory(path, out var traj));
        repo.SetComponent(e, new CarKinem.Core.NavState { Mode = CarKinem.Core.KinematicsMode.CustomTrajectory, TrajectoryId = path });
        repo.AddComponent(e, CarKinem.Systems.PathTraceSystem.Build(in traj));
        Assert.True(Judge(false)["planned"]);
        Assert.True(Judge(false)["passes"]);

        // an order the plan is not for yet: no route
        repo.SetComponent(e, new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = 2 });
        Assert.DoesNotContain(Judge(true), kv => kv.Value);

        // ⭐ CE-5103 — a host with no world (the cluster tier) does not judge the cue: skipped, not red
        var cluster = new ScenarioVerification(c, null, false, new FakeWorld().Unit("A", 7, 0, 0), 0);
        cluster.Observe(1);
        Assert.All(cluster.Book.Verdicts(), v => Assert.Equal("skipped", v.Kind));
    }

    [Fact]
    public void CE5130_TheRouteKeys_AreRefusedWithAReason()
    {
        Parse("""{ "runFor": 1, "expect": [{"name": "a", "on": "route", "who": "A"}, {"name": "b", "on": "route", "who": "A", "passes": [1, 2]}, {"name": "c", "on": "near", "who": "A", "point": [0, 0], "planned": true}] }""", out var problems);
        string all = string.Join(" | ", problems);
        foreach (var expected in new[] { "a route cue needs planned", "need within", "unknown key 'planned'" })
            Assert.True(all.Contains(expected, StringComparison.Ordinal), expected + " — got: " + all);
    }

    private sealed class Units : IShotWorld
    {
        public readonly Dictionary<string, int> Ids = new(StringComparer.Ordinal);
        public int? Resolve(string who) => Ids.TryGetValue(who, out var id) ? id : null;
        public Vector3? PositionOf(int networkId) => null;
        public IReadOnlyCollection<string> Names => Ids.Keys;
    }

    private sealed class FakeStation : IVerifyStation
    {
        public readonly List<string> Calls = new();
        public int Frames;
        public long BoundSource { get; set; }
        public string? Possess(int networkId) { Calls.Add($"possess {networkId}"); return null; }
        public string? View(long device) { Calls.Add($"view {device}"); BoundSource = device; return null; }
        public string? Control(StationAction a, double rel) { Calls.Add($"control {string.Join("+", a.Press)} aim={a.AimAt}"); return null; }
        public void Frame(double rel) => Frames++;
    }

    /// <summary>
    /// ⭐ CE-4724 (docs/DESIGN_Scenario_Regression.md §12 ST2-1 / ST2-4) — <c>station</c> accepts 1…8 on every station action and <c>hud</c>'s source reads
    /// <c>station:n</c>; 0, a negative number and 9 are refused with the range named. 🔴 Red-proof: accepting only 1 again ⇒ red.
    /// </summary>
    [Fact]
    public void StationsTwoToEight_Parse()
    {
        var c = Parse("""
            { "runFor": 5,
              "do": [{"at": 1, "possess": {"who": "A", "station": 1}},
                     {"at": 2, "possess": {"who": "B", "station": 2}},
                     {"at": 3, "body": {"station": 8, "walk": [1, 2]}},
                     {"at": 3, "view": {"station": 3, "source": "none"}},
                     {"at": 3, "click": {"station": 4, "button": "X"}},
                     {"at": 3, "control": {"station": 2, "press": "X"}},
                     {"at": 4, "possess": {"who": "C"}}],
              "expect": [{"name": "h2", "on": "hud", "source": "station:2", "count": ["==", 0]},
                         {"name": "h9", "on": "hud", "source": "station:9", "count": ["==", 0]}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(new[] { 1, 2, 8, 3, 4, 2, 1 }, c.Do.Select(d => d.Station!.Station));   // none named ⇒ the node's own, 1
        Assert.Equal(2, CheckCue.StationViewOf("station:2"));
        Assert.Equal(8, CheckCue.StationViewOf("station:8"));
        Assert.Null(CheckCue.StationViewOf("station:9"));
        Assert.Null(CheckCue.StationViewOf("station:0"));
        Assert.Null(CheckCue.StationViewOf("Observer"));
        Assert.DoesNotContain("station:2", c.Names());   // a station's view, not a unit
        Assert.Contains("station:9", c.Names());          // not a station: it names a unit (that does not exist, and is reported as such at run time)

        foreach (string n in new[] { "0", "9", "-1", "100" })
        {
            Parse("{\"runFor\": 3, \"do\": [{\"at\": 1, \"possess\": {\"who\": \"A\", \"station\": " + n + "}}]}", out var bad);
            Assert.Contains(bad, p => p.Contains("station is 1…8", StringComparison.Ordinal));
        }
    }

    // ── ⭐ CE-4723 part 1 (docs/DESIGN_Scenario_Regression.md §13) — the training grammar ─────────────────────────────────────────────────

    /// <summary>⭐ TG-1…TG-4 — the training do-rows, the clock row, the training cue's path grammar and <c>who: "trainee:&lt;n&gt;"</c> parse; the station-flow rows
    /// parse in the next rail (CE-4726c); a bad path, a bad duration and a nameless check-in are named.</summary>
    /// <summary>⭐ CE-4726c (§34 FC-2/FC-3) — the station-flow do-rows and the flow cue forms parse; a malformed row is named, never a stub.</summary>
    [Fact]
    public void TrainingGrammar_FlowRows()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"at": 0, "training": {"station": {"n": 2, "id": "lane-3-pc"}}},
                     {"at": 1, "training": {"login": {"militaryId": "DEV-001", "pin": "000000"}}},
                     {"at": 2, "training": {"choose": "N-1", "station": 2}},
                     {"at": 3, "training": {"start": true}},
                     {"at": 4, "training": {"back": true}},
                     {"at": 5, "training": {"giveUp": true}},
                     {"at": 6, "training": {"closeDebrief": true}},
                     {"at": 7, "training": {"logOut": true, "station": 2}}],
              "expect": [{"name": "f1", "on": "training", "path": "flow(1).state", "value": "running"},
                         {"name": "f2", "on": "training", "path": "flow(1).verdict", "value": "go"},
                         {"name": "f3", "on": "training", "path": "flow(2).attempt", "value": null},
                         {"name": "f4", "on": "training", "path": "flow(1).refusal.code", "value": "notYours"},
                         {"name": "f5", "on": "training", "path": "lastAttempt.outcome", "value": "go"},
                         {"name": "f6", "on": "training", "path": "lastAttempt.step", "value": "N-1"}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(new[] { "bind", "login", "choose", "start", "back", "giveUp", "closeDebrief", "logOut" }, c.Do.Select(a => a.Training!.Kind));
        Assert.Equal(2, c.Do[0].Training!.FlowStation); Assert.Equal("lane-3-pc", c.Do[0].Training!.BindId);
        Assert.Equal("DEV-001", c.Do[1].Training!.MilitaryId); Assert.Equal("000000", c.Do[1].Training!.Pin); Assert.Equal(1, c.Do[1].Training!.FlowStation);
        Assert.Equal("N-1", c.Do[2].Training!.StepId); Assert.Equal(2, c.Do[2].Training!.FlowStation);
        Assert.Equal(2, c.Do[7].Training!.FlowStation);
        Assert.All(new[] { "flow(1).state", "flow(3).verdict", "flow(2).attempt", "flow(1).refusal.code", "lastAttempt.outcome", "lastAttempt.step", "lastAttempt.endReason" },
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        Assert.False(Hrot.Editor.Director.TrainingPath.Parse("flow(x).state").Ok);

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "training": {"login": {"militaryId": "D"}}},
                     {"at": 1, "training": {"choose": ""}},
                     {"at": 1, "training": {"start": false}},
                     {"at": 1, "training": {"start": true, "back": true}},
                     {"at": 1, "training": {"station": {"n": 0, "id": "x"}}},
                     {"at": 1, "training": {"station": {"n": 2}}},
                     {"at": 1, "training": {"start": true, "oops": 1}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("login is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("choose is a plan step id", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("start is true", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("exactly one of login, choose", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("training.station.n is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("training.station.id is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("unknown key 'oops'", StringComparison.Ordinal));
        Assert.DoesNotContain(bad, p => p.Contains("CE-4726", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-4727 MR-1 / MR-2 / MR-4 — the <c>history</c> and <c>offline</c> do-rows and the management cue forms parse; a malformed row is named.</summary>
    [Fact]
    public void TrainingGrammar_HistoryOfflineAndManagementCues()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"at": 0, "training": {"history": {"trainee": "dev-trainee-1",
                        "plan": {"id": "nav-guided", "from": "nav-basic", "guided": true},
                        "attempts": [{"step": "N-2", "outcome": "noGo", "ago": "PT25H", "scores": {"cp-reached": 0.6}}, {"step": "N-1", "outcome": "go"}],
                        "events": [{"kind": "levelSet", "area": "navigation", "level": 1, "ago": "P1D"}]}}},
                     {"at": 1, "training": {"offline": true}},
                     {"at": 2, "training": {"offline": false}}],
              "expect": [{"name": "m1", "on": "training", "path": "trainee(dev-trainee-1).recommended", "value": "N-1"},
                         {"name": "m2", "on": "training", "path": "trainee(dev-trainee-1).step(N-1).proficiency", "op": "<", "value": 0.8},
                         {"name": "m3", "on": "training", "path": "trainee(dev-trainee-1).level(navigation)", "value": 1},
                         {"name": "m4", "on": "training", "path": "flow(1).refusal.reason", "op": "contains", "value": "24 h"},
                         {"name": "m5", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.indicator(cp-reached).score", "value": 0.6}] }
            """, out var ok);
        Assert.Empty(ok);
        var h = c.Do[0].Training!.History!;
        Assert.Equal("history", c.Do[0].Training!.Kind); Assert.Equal("dev-trainee-1", h.Trainee);
        Assert.Equal(("nav-guided", "nav-basic", true), (h.Plan!.Id, h.Plan.From, h.Plan.Guided));
        Assert.Equal(2, h.Attempts.Count);
        Assert.Equal((Hrot.Training.Contracts.Outcome.NoGo, TimeSpan.FromHours(25), 0.6), (h.Attempts[0].Outcome, h.Attempts[0].Ago, h.Attempts[0].Scores["cp-reached"]));
        Assert.Equal(TimeSpan.Zero, h.Attempts[1].Ago);
        Assert.Equal(("levelSet", "navigation", 1, TimeSpan.FromDays(1)), (h.Events[0].Kind, h.Events[0].Area, h.Events[0].Level, h.Events[0].Ago));
        Assert.True(c.Do[1].Training!.Offline); Assert.False(c.Do[2].Training!.Offline); Assert.Equal("offline", c.Do[1].Training!.Kind);
        Assert.All(new[] { "trainee(k).recommended", "trainee(k).step(N-1).proficiency", "trainee(k).level(navigation)", "flow(1).refusal.reason", "trainee(k).lastAttempt.indicator(cp-reached).score",
                         "trainee(k).lastAttempt.indicator(group).value", "trainee(k).lastAttempt.indicator(group).state" },   // ⭐ CH-1 CH1-7: the indicator's measured value and state
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "training": {"history": {}}},
                     {"at": 1, "training": {"history": {"trainee": "k", "attempts": [{"step": "N-1", "outcome": "fine"}]}}},
                     {"at": 1, "training": {"history": {"trainee": "k", "attempts": [{"outcome": "go"}]}}},
                     {"at": 1, "training": {"history": {"trainee": "k", "attempts": [{"step": "N-1", "outcome": "go", "ago": "yesterday", "scores": {"a": 3}}]}}},
                     {"at": 1, "training": {"history": {"trainee": "k", "plan": {"id": "x"}, "oops": 1}}},
                     {"at": 1, "training": {"offline": "yes"}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("history.trainee is a trainee key", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("outcome is go, noGo, aborted or abandoned", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("step is a plan step id", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("'yesterday' is not an ISO-8601 duration", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("scores.a is a number 0…1", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("history.plan is {id, from, guided?}", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("history: unknown key 'oops'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("offline is true or false", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-4727 MR-1 / MR-4 — the history row writes ONLY the host's store, through <c>ITrainingStore</c>: the catalogue fills area / level / kind / runKey, <c>ago</c> is relative to the
    /// frozen clock, a plan fixture is a guided COPY the trainee follows alone (the seeded plan is untouched), and the management cue forms read the result through the service.
    /// </summary>
    [Fact]
    public void TrainingHistory_WritesTheRunStore_AndTheCuesReadIt()
    {
        string root = AppContext.BaseDirectory;
        while (root is not null && !(System.IO.Directory.Exists(System.IO.Path.Combine(root, "training")) && System.IO.Directory.Exists(System.IO.Path.Combine(root, "scenarios")))) root = System.IO.Path.GetDirectoryName(root)!;
        Assert.NotNull(root);
        string nas = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-hist-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (string sub in new[] { "plans", "trainees" })
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.Combine(nas, "training", sub));
                foreach (string f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "training", sub), sub == "trainees" ? "dev-trainee-1.json" : "*.json"))
                    System.IO.File.Copy(f, System.IO.Path.Combine(nas, "training", sub, System.IO.Path.GetFileName(f)));
            }
            System.IO.File.Copy(System.IO.Path.Combine(root, "training", "areas.json"), System.IO.Path.Combine(nas, "training", "areas.json"));
            var host = Hrot.Training.Hosting.TrainingHost.ForNas(nas, contentRoot: root);
            host.Clock.Freeze(Hrot.Training.Station.TrainingHostSlot.RunStartUtc);
            var now = host.Clock.UtcNow;

            var h = new HistoryAction("dev-trainee-1", new HistoryPlan("nav-guided", "nav-basic", true), new[]
            {
                new HistoryAttempt("N-1", null, Hrot.Training.Contracts.Outcome.Go, TimeSpan.FromDays(60), new Dictionary<string, double>()),
                new HistoryAttempt("N-2", null, Hrot.Training.Contracts.Outcome.NoGo, TimeSpan.FromHours(25), new Dictionary<string, double> { ["cp-reached"] = 0.6 }),
            }, new[] { new HistoryEvent("levelSet", "navigation", 1, null, TimeSpan.FromHours(2)) });
            Assert.Empty(Hrot.Training.Station.TrainingHistory.Apply(host, h));

            var attempts = host.Store.Attempts("dev-trainee-1").Value!;
            Assert.Equal(2, attempts.Length);
            var n2 = attempts.Single(a => a.Plan.Step == "N-2");
            Assert.Equal(("navigation", 1, "rehearsal", Hrot.Training.Contracts.Outcome.NoGo, "nav-guided"), (n2.Area, n2.Level, n2.Kind, n2.Outcome, n2.Plan.Id));
            Assert.Equal(now - TimeSpan.FromHours(25), n2.EndedUtc);
            Assert.False(string.IsNullOrEmpty(n2.RunKey));
            var cp = n2.Indicators.Single(i => i.Id == "cp-reached");
            Assert.Equal((0.6, "navigation.route"), (cp.Score, cp.Skill));
            Assert.Equal(1.0, attempts.Single(a => a.Plan.Step == "N-1").Indicators.Single(i => i.Id == "course-time").Score);   // a go with no scores: every indicator 1

            Assert.True(host.Store.Plan("nav-guided").Value!.Guided);
            Assert.False(host.Store.Plan("nav-basic").Value!.Guided);                                    // the seeded plan is never edited
            Assert.Equal(new[] { "nav-guided" }, host.Store.Trainee("dev-trainee-1").Value!.Plans);

            // the cue forms read it through the service core
            object? Read(string path, Hrot.Editor.Director.TrainingAnswers? a = null) => Hrot.Editor.Director.TrainingPath.Read(host, a ?? new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse(path));
            Assert.Equal(1, ((JsonNode)Read("trainee(dev-trainee-1).level(navigation)")!).GetValue<int>());
            // ⭐ weakest-skill (nav-basic): the levelSet holds level 1 ⇒ part 2 opens; N-3 (CE-4763's scenario, in the catalogue since then) trains a skill he
            //   never practised (need 1.0) and outranks N-1 (its skills at ~0.78, need ~0.22). Before CE-4763 N-3 had no header, so N-1 was the answer.
            Assert.Equal("N-3", ((JsonNode)Read("trainee(dev-trainee-1).recommended")!).GetValue<string>());
            double prof = ((JsonNode)Read("trainee(dev-trainee-1).step(N-1).proficiency")!).GetValue<double>();
            Assert.InRange(prof, 0.77, 0.79);                                                           // the MIN of its skills: pace 1.0 → 0.3 (the N-2 no-go's default score) by α 0.3, faded 25 h
            Assert.Equal(0.6, ((JsonNode)Read("trainee(dev-trainee-1).lastAttempt.indicator(cp-reached).score")!).GetValue<double>());
            Assert.NotNull(Read("trainee(dev-trainee-1).lastAttempt.indicator(cp-reached).value"));   // ⭐ CH-1 CH1-7 — the record's Value (a seeded history attempt carries 0)
            Assert.Null(Read("trainee(dev-trainee-1).lastAttempt.indicator(nope).value"));            // an indicator the attempt does not have reads null, never a throw

            // a bad row is a named problem, never a throw
            Assert.Contains(Hrot.Training.Station.TrainingHistory.Apply(host, h with { Trainee = "nobody", Plan = null }), p => p.Contains("no trainee 'nobody'", StringComparison.Ordinal));
            Assert.Contains(Hrot.Training.Station.TrainingHistory.Apply(host, new HistoryAction("dev-trainee-1", null, new[] { new HistoryAttempt("N-9", null, Hrot.Training.Contracts.Outcome.Go, TimeSpan.Zero, new Dictionary<string, double>()) }, Array.Empty<HistoryEvent>())),
                p => p.Contains("N-9", StringComparison.Ordinal));
        }
        finally { try { System.IO.Directory.Delete(nas, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>⭐ CE-4759 LV-1 — <c>"live": true</c> parses into <see cref="ScenarioChecks.Live"/> (default false); a non-boolean is named.</summary>
    [Fact]
    public void Checks_Live_Parses()
    {
        Assert.True(Parse("""{ "runFor": 3, "live": true, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok).Live);
        Assert.Empty(ok);
        Assert.False(Parse("""{ "runFor": 3, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok2).Live);
        Assert.Empty(ok2);
        Assert.False(Parse("""{ "runFor": 3, "live": false, "golden": {"every": 1}, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok3).Live);   // not live: a golden is fine
        Assert.Empty(ok3);
        Parse("""{ "runFor": 3, "live": "yes", "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("live is true or false", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-4746 B-6 (§46) — <c>"review": {"at": s}</c> parses into <see cref="ScenarioChecks.Review"/> (default null) beside <c>"live": true</c>; a malformed one is named.</summary>
    [Fact]
    public void Checks_Review_Parses()
    {
        Assert.Equal(20d, Parse("""{ "runFor": 34, "live": true, "review": {"at": 20}, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok).Review);
        Assert.Empty(ok);
        Assert.Null(Parse("""{ "runFor": 3, "live": true, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok2).Review);
        Assert.Empty(ok2);
        Parse("""{ "runFor": 3, "live": true, "review": 20, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("review is {\"at\": seconds}", StringComparison.Ordinal));
        Parse("""{ "runFor": 3, "live": true, "review": {"at": 5, "to": 1}, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad2);
        Assert.Contains(bad2, p => p.Contains("review: unknown key 'to'", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-4746 B-6 — a review is of a LIVE run: <c>review</c> without <c>live</c> is refused. 🔴 Red-proof (compiles): dropping the refusal ⇒ red.</summary>
    [Fact]
    public void Checks_ReviewWithoutLive_IsRefused()
    {
        Parse("""{ "runFor": 3, "review": {"at": 2}, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a review is of a LIVE run", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-4746 B-4 (§46, L-6) — the verify result carries the world hash at <c>runFor</c>: the SAME report <c>GET /world/hash?byType=1</c> answers (<see cref="Hrot.Editor.DebugApi.WorldHashReport"/>, one function), with its per-type folds.
    /// 🔴 Red-proof (compiles): the line in <c>ScenarioVerification.Finish</c> removed ⇒ null ⇒ red.
    /// </summary>
    [Fact]
    public void Verify_RecordsTheWorldHash_AtRunFor()
    {
        using var repo = new EntityRepository();
        repo.RegisterComponent<Hrot.Common.TraineeOf>();
        var e = repo.CreateEntity();
        repo.AddComponent(e, new Hrot.Common.TraineeOf { TraineeKey = new Fdp.Core.FixedString64("k"), CheckIn = new Fdp.Core.FixedString32("ci") });
        var c = Parse("""{ "runFor": 2, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1, "atEnd": true}] }""", out var problems);
        Assert.Empty(problems);
        var v = new ScenarioVerification(c, null, false, new FakeWorld { World = repo }, 0);
        var result = v.Finish(2, 4);
        var expected = Hrot.Editor.DebugApi.WorldHashReport.Of(repo, byType: true);
        Assert.NotNull(result.WorldHash);
        Assert.Equal((string?)expected["hash"], (string?)result.WorldHash!["hash"]);
        Assert.Equal(expected["types"]!.ToJsonString(), result.WorldHash["types"]!.ToJsonString());
        Assert.Contains("TraineeOf", result.WorldHash["types"]!.AsObject().Select(kv => kv.Key));
        Assert.Equal((string?)expected["hash"], (string?)result.ToJson()["worldHash"]?["hash"]);
        Assert.Null(new ScenarioVerification(c, null, false, new FakeWorld(), 0).Finish(2, 4).WorldHash);   // a host with no world of its own records none
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13495</c> — the <c>fire</c> cue's <c>strength</c>: the strongest burning spot near the point against [op, value] (0 when none burns), so a row can say a fire DIES DOWN
    /// ("down to 0.6 within 20 s of the water" · "never back near full once doused"). A fire held at full strength fails both; one falling steadily passes both; a strength outside
    /// the fire cue is refused. 🔴 Red-proof (compiles): the strength ignored ⇒ the held fire passes ⇒ red.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CE13495_AFiresStrength_IsJudged(bool diesDown)
    {
        using var repo = new EntityRepository();
        repo.RegisterComponent<SimTransform>();
        repo.RegisterComponent<Fdp.Toolkit.Perception.Signatures.FireState>();
        var hall = repo.CreateEntity();
        repo.AddComponent(hall, new SimTransform { Position = new System.Numerics.Vector3(100f, 100f, 0f), Rotation = System.Numerics.Quaternion.Identity });
        void Burn(float intensity, double now)
        {
            var f = new Fdp.Toolkit.Perception.Signatures.FireState();
            f.TryAdd(new Fdp.Toolkit.Perception.Signatures.FireSpot(0f, 0f, 1f, 10f, (Fdp.Core.SimInstant)0.0, 900f, intensity), now);
            if (repo.HasComponent<Fdp.Toolkit.Perception.Signatures.FireState>(hall)) repo.SetComponent(hall, f); else repo.AddComponent(hall, f);
        }
        var c = Parse("""{ "runFor": 30, "expect": [{"name": "down", "on": "fire", "point": [100, 100, 1], "within": 5, "strength": ["<=", 0.6], "after": 10, "before": 20}, {"name": "never full", "never": {"on": "fire", "point": [100, 100, 1], "within": 5, "strength": [">", 0.95]}, "after": 12}] }""", out var problems);
        Assert.Empty(problems);
        var v = new ScenarioVerification(c, null, false, new FakeWorld { World = repo }, 0);
        for (int t = 0; t <= 30; t++)
        {
            repo.SetSimulationTime(t);
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = t, DeltaTime = 1f, TimeScale = 1f });
            Burn(diesDown && t >= 10 ? MathF.Max(0.06f, 1f - 0.05f * (t - 10)) : 1f, t);
            v.Observe(t);
        }
        var verdicts = v.Finish(30, 31).Verdicts;
        Assert.Equal(diesDown, verdicts.Single(x => x.Name == "down").Ok);
        Assert.Equal(diesDown, verdicts.Single(x => x.Name == "never full").Ok);
        Parse("""{ "runFor": 3, "expect": [{"name": "x", "on": "field", "who": "R", "path": "Health.Current", "value": 1, "strength": ["<", 1]}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("strength is a fire cue's", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-4759 LV-2 — <c>live</c> with <c>golden</c> is refused when the checks load, with the §15 sentence. 🔴 Red-proof (compiles): dropping the refusal ⇒ red.</summary>
    [Fact]
    public void Checks_LiveWithGolden_IsRefused()
    {
        Parse("""{ "runFor": 3, "live": true, "golden": {"every": 1}, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a live run records no golden (§15 LV-2)", StringComparison.Ordinal));
        Parse("""{ "runFor": 3, "live": true, "golden": true, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var bad2);
        Assert.Contains(bad2, p => p.Contains("a live run records no golden (§15 LV-2)", StringComparison.Ordinal));
        Parse("""{ "runFor": 3, "live": true, "golden": false, "expect": [{"name": "e", "on": "field", "who": "R", "path": "Health.Current", "value": 1}] }""", out var ok);   // golden: false is no golden
        Assert.Empty(ok);
    }

    /// <summary>⭐ FS-G6 FR-1 / FR-4 — the <c>replica</c> do-row (press · axis + for · drop), the <c>reportReplica</c> training row and the <c>replica(id).lost</c> cue parse; a malformed row is named.</summary>
    [Fact]
    public void ReplicaRow_Parses()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"at": 1, "replica": {"id": "R-0417", "press": "Trigger"}},
                     {"at": 2, "replica": {"id": "R-0417", "axis": {"Throttle": 0.6}, "for": 3}},
                     {"at": 3, "replica": {"id": "R-0417", "drop": true}},
                     {"at": 4, "replica": {"id": "R-0417", "drop": false, "press": ["Trigger", "Mode"]}},
                     {"name": "ci", "at": 0, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["R-1"]}}},
                     {"at": 5, "training": {"reportReplica": {"checkIn": "ci", "replica": "R-1", "lost": true}}}],
              "expect": [{"name": "l", "on": "training", "path": "replica(R-1).lost", "value": true}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(new[] { "Trigger" }, c.Do[0].Replica!.Press); Assert.Null(c.Do[0].Replica!.Drop);
        Assert.Equal(("Throttle", 0.6f), c.Do[1].Replica!.Axes[0]); Assert.Equal(3d, c.Do[1].Replica!.For);
        Assert.True(c.Do[2].Replica!.Drop); Assert.False(c.Do[3].Replica!.Drop); Assert.Equal(2, c.Do[3].Replica!.Press.Count);
        Assert.Equal(("reportReplica", "ci", "R-1", true), (c.Do[5].Training!.Kind, c.Do[5].Training!.ReportOf, c.Do[5].Training!.ReplicaId, c.Do[5].Training!.Lost));
        Assert.True(Hrot.Editor.Director.TrainingPath.Parse("replica(R-1).lost").Ok);
        Assert.Empty(c.Names());   // ⭐ backend — a replica row names no unit (⛔ before, each gave '' ⇒ "no unit named ''" at load, tr-device-replica-drop)

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "replica": {}},
                     {"at": 1, "replica": {"id": "R"}},
                     {"at": 1, "replica": {"id": "R", "axis": {"Throttle": 3}}},
                     {"at": 1, "replica": {"id": "R", "for": 2, "press": "T"}},
                     {"at": 1, "replica": {"id": "R", "drop": "yes"}},
                     {"at": 1, "replica": {"id": "R", "oops": 1, "drop": true}},
                     {"at": 1, "replica": {"id": "R", "drop": true}, "control": {"press": "T"}},
                     {"at": 1, "training": {"reportReplica": {"checkIn": "ci"}}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("replica.id is the replica's id", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica needs press, axis, drop or heartbeat", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica.axis 'Throttle': the value is -1…1", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica.for is seconds (> 0) and goes with axis", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica.drop is true or false", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica: unknown key 'oops'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("exactly one of", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("reportReplica.replica is a replica id", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-6654 (tutorial T39) — <c>create</c> and <c>assign</c> parse (the web app's New plan and Plans card), and say what they miss.
    /// 🔴 Red-proof: the calls not in <c>InstructorCalls</c> ⇒ "instructor.call is one of" ⇒ red.</summary>
    [Fact]
    public void CE6654_InstructorCreateAndAssign_Parse()
    {
        var c = Parse("""
            { "runFor": 5, "live": true,
              "do": [{"name": "new", "at": 1, "training": {"instructor": {"as": "dev-admin", "call": "create", "plan": "rr", "name": "Rifle range"}}},
                     {"name": "give", "at": 2, "training": {"instructor": {"as": "dev-admin", "call": "assign", "plan": "rr", "trainee": "dev-trainee-1"}}}],
              "expect": [{"name": "r", "on": "training", "path": "instructor(give).result", "value": "ok"}] }
            """, out var problems);
        Assert.Empty(problems);
        Assert.Equal(("create", "Rifle range"), (c.Do[0].Training!.Instructor!.Call, c.Do[0].Training!.Instructor!.Name));
        Assert.Equal(("assign", "dev-trainee-1"), (c.Do[1].Training!.Instructor!.Call, c.Do[1].Training!.Instructor!.Trainee));
    }

    /// <summary>⭐ CE-3567 (training §50) — the <c>instructor</c> do-row (saveDraft · publish · discard · retire · releaseStep) and its three cue paths parse; a missing name, an unknown key or call, a missing draft / trainee is named.</summary>
    [Fact]
    public void InstructorRow_Parses()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "save", "at": 1, "training": {"instructor": {"as": "dev-admin", "call": "saveDraft", "plan": "nav-basic", "draft": {"id": "nav-basic", "name": "x", "parts": []}}}},
                     {"name": "pub", "at": 2, "training": {"instructor": {"as": "dev-admin", "call": "publish", "plan": "nav-basic"}}},
                     {"name": "ret", "at": 3, "training": {"instructor": {"as": "dev-admin", "call": "retire", "plan": "nav-basic", "on": true}}},
                     {"name": "rel", "at": 4, "training": {"instructor": {"as": "dev-instructor", "call": "releaseStep", "plan": "nav-basic", "trainee": "dev-trainee-1", "step": "N-2", "reason": "why"}}}],
              "expect": [{"name": "r", "on": "training", "path": "instructor(pub).result", "value": "ok"},
                         {"name": "v", "on": "training", "path": "plan(nav-basic).version", "value": 2},
                         {"name": "e", "on": "training", "path": "plan(nav-basic).errors", "value": 0}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(("instructor", "dev-admin", "saveDraft", "nav-basic"), (c.Do[0].Training!.Kind, c.Do[0].Training!.Instructor!.As, c.Do[0].Training!.Instructor!.Call, c.Do[0].Training!.Instructor!.Plan));
        Assert.NotNull(c.Do[0].Training!.Instructor!.Draft);
        Assert.True(c.Do[2].Training!.Instructor!.On);
        Assert.Equal(("dev-trainee-1", "N-2", "why"), (c.Do[3].Training!.Instructor!.Trainee, c.Do[3].Training!.Instructor!.Step, c.Do[3].Training!.Instructor!.Reason));
        Assert.True(Hrot.Editor.Director.TrainingPath.Parse("instructor(pub).result").Ok);
        Assert.True(Hrot.Editor.Director.TrainingPath.Parse("plan(nav-basic).version").Ok);
        Assert.True(Hrot.Editor.Director.TrainingPath.Parse("plan(nav-basic).errors").Ok);

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "training": {"instructor": {"as": "a", "call": "publish", "plan": "p"}}},
                     {"name": "a", "at": 1, "training": {"instructor": {"as": "a", "call": "explode", "plan": "p"}}},
                     {"name": "b", "at": 1, "training": {"instructor": {"as": "a", "call": "publish", "plan": "p", "oops": 1}}},
                     {"name": "c", "at": 1, "training": {"instructor": {"as": "a", "call": "saveDraft", "plan": "p"}}},
                     {"name": "d", "at": 1, "training": {"instructor": {"as": "a", "call": "releaseStep", "plan": "p"}}},
                     {"name": "e", "at": 1, "training": {"instructor": {"as": "a", "call": "retire", "plan": "p"}}},
                     {"name": "f", "at": 1, "training": {"instructor": {"call": "publish"}}},
                     {"name": "g", "at": 1, "training": {"instructor": {"as": "a", "call": "publish", "plan": "p", "draft": {}}}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("an instructor row needs a name", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor.call is one of", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor: unknown key 'oops'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor.draft is the plan record", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("releaseStep needs trainee, step and reason", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor.on is true", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor.as is a dev-seed instructor login", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instructor.draft goes with saveDraft only", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-4751 (devices §3v-C SV-6) — the <c>view</c> cue: station, display (shared | own), source label, yawOf + tol (+ op) parse; a malformed row is named.</summary>
    [Fact]
    public void ViewCue_Parses()
    {
        var c = Parse("""
            { "runFor": 10,
              "expect": [{"name": "a", "on": "view", "station": 3, "display": "shared", "source": "vehicleSeat:Commander/hatch", "yawOf": "cabin:cabin-1", "tol": 2.5},
                         {"name": "b", "never": {"on": "view", "display": "own", "source": "LASER DESIGNATOR", "yawOf": "cabin:cabin-1", "op": ">", "tol": 1}},
                         {"name": "c", "on": "view", "display": "own", "source": "LASER DESIGNATOR"}] }
            """, out var ok);
        Assert.Empty(ok);
        var a = c.Expect[0].Cue;
        Assert.Equal((3, "shared", "vehicleSeat:Commander/hatch", "cabin:cabin-1", 2.5, "<="), (a.ViewStation, a.Display, a.Source, a.YawOf, a.Tol, a.Op));   // within by default
        Assert.Equal(">", c.Expect[1].Cue.Op); Assert.Equal(1, c.Expect[2].Cue.ViewStation); Assert.Null(c.Expect[2].Cue.YawOf);

        Parse("""
            { "runFor": 3,
              "expect": [{"name": "a", "on": "view", "display": "both", "source": "x"},
                         {"name": "b", "on": "view", "display": "own"},
                         {"name": "c", "on": "view", "display": "own", "source": "x", "station": 9},
                         {"name": "d", "on": "view", "display": "own", "source": "x", "tol": 400},
                         {"name": "e", "on": "view", "display": "own", "source": "x", "text": ["==", "x"]},
                         {"name": "f", "on": "near", "who": "A", "point": [0, 0], "within": 1, "display": "own"}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("a view cue's display is shared or own", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a view cue needs source", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("station is 1", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("tol is degrees", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("text and count belong to a hud cue", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("belong to a view cue", StringComparison.Ordinal));
    }

    /// <summary>⭐ backend (CE-4728 / 4729 / 4732 / 4733 scenarios) — the <c>deploy</c> and <c>stationLost</c> training rows and the <c>deploy(n).state</c> / <c>.refusal</c> cue parse; a malformed row is named.</summary>
    [Fact]
    public void DeployRows_Parse()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "ci", "at": 0, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}}}},
                     {"name": "g", "at": 1, "training": {"deploy": {"station": 2, "role": "Trainee", "point": "@Start"}}},
                     {"name": "t", "at": 2, "training": {"deploy": {"station": 1, "stationId": "desk-01", "role": "Trainee", "kit": 1, "side": "Foe", "trainee": "dev-trainee-1", "checkIn": "ci", "twice": true}}},
                     {"name": "u", "at": 3, "training": {"deploy": {"implicit": 2002, "trainee": "k", "checkInId": "no-such"}}},
                     {"name": "l", "at": 4, "training": {"deploy": {"station": 2, "leave": true}}},
                     {"name": "lost", "at": 5, "training": {"stationLost": 3}},
                     {"name": "open", "at": 0, "training": {"deploy": {"station": 2, "stationId": "desk-02"}}}],
              "expect": [{"name": "s", "on": "training", "path": "deploy(1).state", "value": "playing"},
                         {"name": "r", "on": "training", "path": "deploy(2).refusal", "op": "contains", "value": "NoCheckIn"}] }
            """, out var ok);
        Assert.Empty(ok);
        var g = c.Do[1].Training!.Deploy!;
        Assert.Equal(("deploy", 2, "Trainee", "@Start", null, false), (c.Do[1].Training!.Kind, g.Station, g.Role, g.Point, g.Trainee, g.Leave));
        var t = c.Do[2].Training!.Deploy!;
        Assert.Equal((1, "desk-01", (byte)1, "Foe", "dev-trainee-1", "ci", true), (t.Station, t.StationId, t.Kit, t.Side, t.Trainee, t.CheckInRow, t.Twice));
        var u = c.Do[3].Training!.Deploy!;
        Assert.Equal((1, 2002L, "no-such", (string?)null), (u.Station, u.Implicit, u.CheckInId, u.CheckInRow));
        Assert.True(c.Do[4].Training!.Deploy!.Leave);
        Assert.Equal(("desk-02", null, 0L), (c.Do[6].Training!.Deploy!.StationId, c.Do[6].Training!.Deploy!.Role, c.Do[6].Training!.Deploy!.Implicit));   // OPEN: the seat only
        Assert.Equal(("stationLost", 3), (c.Do[5].Training!.Kind, c.Do[5].Training!.FlowStation));
        Assert.All(new[] { "deploy(1).state", "deploy(2).refusal" }, path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        Assert.False(Hrot.Editor.Director.TrainingPath.Parse("deploy(x).state").Ok);

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "training": {"deploy": {"station": 1}}},
                     {"at": 1, "training": {"deploy": {"station": 9, "role": "R"}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "implicit": 2002}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "trainee": "k"}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "checkIn": "ci"}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "trainee": "k", "checkIn": "ci", "checkInId": "x"}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "kit": 300}}},
                     {"at": 1, "training": {"deploy": {"role": "R", "oops": 1}}},
                     {"at": 1, "training": {"deploy": {"leave": true, "role": "R"}}},
                     {"at": 1, "training": {"stationLost": 0}},
                     {"at": 1, "training": {"stationLost": 1, "oops": 1}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("deploy needs exactly one of role", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("deploy.station is 1", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a trainee request carries a check-in", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a check-in goes with a trainee", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("deploy.checkIn and deploy.checkInId together", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("deploy.kit is 0", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("deploy: unknown key 'oops'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("deploy.leave stands with station only", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("stationLost is the station number", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("unknown key 'oops' beside stationLost", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-4730 (stations §23 RS-2, grammar §14 FR-5) — <c>replica: {id, heartbeat: true}</c> parses (a feed with no device yet: the station hears the replica at check-in);
    /// <c>heartbeat</c> goes alone (a press or an axis needs a device) and is only <c>true</c>. 🔴 Red-proof: <c>heartbeat</c> dropped from the key list ⇒ "unknown key" ⇒ red.
    /// </summary>
    [Fact]
    public void ReplicaRow_Heartbeat_Parses()
    {
        var c = Parse("""{ "runFor": 5, "do": [{"at": 1, "replica": {"id": "RF-H01", "heartbeat": true}}], "expect": [{"name": "l", "on": "training", "path": "replica(R-1).lost", "value": true}] }""", out var ok);
        Assert.Empty(ok);
        Assert.True(c.Do[0].Replica!.Heartbeat); Assert.Equal("RF-H01", c.Do[0].Replica!.Id);
        Assert.Empty(c.Names());
        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "replica": {"id": "R", "heartbeat": false}},
                     {"at": 1, "replica": {"id": "R", "heartbeat": true, "press": "T"}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("replica.heartbeat is true", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("replica.heartbeat goes alone", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-4737 (stations §23 LK-1, grammar §13 TG-1) — <c>checkIn.links: [[a, b], …]</c> parses into <c>TrainingAction.Links</c> (pairs of replica ids); anything that is not a list
    /// of pairs of strings is named. (The service checks the pairs against the request's replicas.) 🔴 Red-proof: <c>links</c> dropped from the key list ⇒ "unknown key" ⇒ red.
    /// </summary>
    [Fact]
    public void CheckInLinks_Parse()
    {
        var c = Parse("""
            { "runFor": 5,
              "do": [{"name": "ci", "at": 1, "training": {"checkIn": {"station": "lane-3", "trainee": {"militaryId": "DEV-001"}, "replicas": ["RF-V01", "B-V01"], "links": [["RF-V01", "B-V01"]]}}},
                     {"name": "plain", "at": 2, "training": {"checkIn": {"station": "lane-3", "trainee": {"militaryId": "DEV-001"}, "replicas": ["B-V01"]}}}], "expect": [{"name": "l", "on": "training", "path": "replica(R-1).lost", "value": true}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(new[] { "RF-V01", "B-V01" }, Assert.Single(c.Do[0].Training!.Links));
        Assert.Empty(c.Do[1].Training!.Links);
        Parse("""
            { "runFor": 3,
              "do": [{"name": "a", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["A", "B"], "links": [["A"]]}}},
                     {"name": "b", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["A", "B"], "links": "A-B"}}},
                     {"name": "c", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["A", "B"], "links": [["A", 2]]}}}] }
            """, out var bad);
        Assert.Equal(3, bad.Count(p => p.Contains("checkIn.links is a list of PAIRS of replica ids", StringComparison.Ordinal)));
    }

    /// <summary>
    /// ⭐ CE-2522 (stations §24 PK-1a, grammar §13 TG-1) — <c>checkIn.controls: {"&lt;replica&gt;": "&lt;drone name&gt;"}</c> parses into <c>TrainingAction.Controls</c> (the verifier resolves the name to the LIVE
    /// network id, never an authored one — S8); anything that is not an object of strings is named. 🔴 Red-proof: <c>controls</c> dropped from the key list ⇒ "unknown key" ⇒ red.
    /// </summary>
    [Fact]
    public void CheckInControls_Parse()
    {
        var c = Parse("""
            { "runFor": 5,
              "do": [{"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["DS-V01"], "controls": {"DS-V01": "Drone 2"}}}},
                     {"name": "plain", "at": 2, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["DS-V01"]}}}], "expect": [{"name": "l", "on": "training", "path": "replica(R-1).lost", "value": true}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal(("DS-V01", "Drone 2"), Assert.Single(c.Do[0].Training!.Controls));
        Assert.Empty(c.Do[1].Training!.Controls);
        Parse("""
            { "runFor": 3,
              "do": [{"name": "a", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["A"], "controls": {"A": 7}}}},
                     {"name": "b", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "replicas": ["A"], "controls": ["A"]}}}] }
            """, out var bad);
        Assert.Equal(2, bad.Count(p => p.Contains("checkIn.controls maps a replica id to the NAME of a scenario drone", StringComparison.Ordinal)));
    }

    /// <summary>
    /// ⭐⭐ CE-4730 (stations §23 RS-3 — the silent-default rule: the host that HAS the sightings must PASS them) — asserted on the CONSTRUCTED object: the slot built over the device clock
    /// hands every run's FRESH host its own <c>ReplicaSightings</c> (a run starts having heard nothing), and the service that host built asks THEM: a hardware replica is refused
    /// <c>ReplicaNotSeen</c> until the run's sightings hear it, then accepted; the editor's own host carries sightings too. 🔴 Red-proof: <c>BeginRun</c> not passing <c>sightings:</c> ⇒
    /// the second check-in is still refused ("no replica sighting source") ⇒ red.
    /// </summary>
    [Fact]
    public void TrainingHostSlot_PassesItsSightings_ToTheRunsService()
    {
        string nas = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-sight-" + Guid.NewGuid().ToString("N"));
        try
        {
            double now = 50;
            var own = Hrot.Training.Hosting.TrainingHost.ForNas(nas, sightings: Hrot.Training.Station.TrainingHostSlot.SightingsOver(() => now));
            Assert.NotNull(own.Sightings);
            Assert.True(own.Store.PutAreas(new Hrot.Training.Contracts.AreasRecord { Areas = new[] { new Hrot.Training.Contracts.AreaRecord { Id = "navigation", Name = "Nav" } } }).Ok);
            Assert.True(own.Store.PutTrainee(new Hrot.Training.Contracts.TraineeRecord { Key = "dev-trainee-1", MilitaryId = "DEV-001", Dev = true, Unit = "dev" }, 0).Ok);
            var slot = new Hrot.Training.Station.TrainingHostSlot(own, () => now);
            var run = slot.BeginRun();
            Assert.NotNull(run.Sightings); Assert.NotSame(own.Sightings, run.Sightings);   // fresh per run
            run.Stations.Add(new Hrot.Training.Contracts.StationDef("lane-3", true, "lane", Array.Empty<Hrot.Training.Contracts.PositionDef>()));
            run.Stations.Add(new Hrot.Training.Contracts.ReplicaDef("RF-H01", "rangefinder", 640, true, Driver: System.Text.Json.JsonDocument.Parse("""{"type":"replica-usb-hid"}""").RootElement.Clone()));
            Hrot.Training.Contracts.CheckInRequest Req(string id) => new(id, "lane-3", "DEV-001", null, new[] { "RF-H01" }, null, Hrot.Training.Contracts.CheckInMode.SelfTraining);
            var refused = run.Service.CheckInAsync(Req("a")).Result;
            Assert.Equal(Hrot.Training.Contracts.RefusalCode.ReplicaNotSeen, refused.Refusal!.Code);
            Assert.Contains("nothing has been heard", refused.Refusal.Message);        // a sighting source exists; it just heard nothing
            run.Sightings!.Heard("RF-H01", now);
            var ok = run.Service.CheckInAsync(Req("b")).Result;
            Assert.True(ok.Ok, ok.Refusal?.Message);
            slot.EndRun();

            var bareOwn = Hrot.Training.Hosting.TrainingHost.ForNas(nas + "-bare");
            Assert.True(bareOwn.Store.PutAreas(new Hrot.Training.Contracts.AreasRecord { Areas = new[] { new Hrot.Training.Contracts.AreaRecord { Id = "navigation", Name = "Nav" } } }).Ok);
            var bare = new Hrot.Training.Station.TrainingHostSlot(bareOwn);   // a slot with no device clock: no sighting source (rails)
            Assert.Null(bare.BeginRun().Sightings);
        }
        finally { foreach (var d in new[] { nas, nas + "-bare" }) { try { System.IO.Directory.Delete(d, true); } catch (System.IO.IOException) { } } }
    }

    [Fact]
    public void TrainingGrammar_Parses()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "ci-a", "at": 1, "training": {"checkIn": {"station": "lane-3", "trainee": {"militaryId": "DEV-001"}, "position": "Driver", "replicas": ["R-1"], "params": {"R-1": {"k": 1}}, "mode": "instructorLed"}}},
                     {"name": "out", "at": 5, "training": {"checkOut": "ci-a", "reason": "returned"}},
                     {"name": "day", "at": 6, "clock": {"advance": "P1D"}},
                     {"name": "set", "at": 7, "clock": {"set": "2026-03-01T00:00:00Z"}},
                     {"at": 8, "clock": {"advance": "PT36H"}},
                     {"at": 2, "possess": {"who": "trainee:ci-a", "station": 1}}],
              "expect": [{"name": "c1", "on": "training", "path": "clock.utc", "op": "==", "value": "2026-01-02T00:00:00Z"},
                         {"name": "c2", "on": "training", "path": "checkIn(ci-a).state", "value": "ready"},
                         {"name": "c3", "on": "training", "path": "refusal(ci-x).code", "value": "unknownStation"},
                         {"name": "c4", "on": "training", "path": "replica(R-1).heldBy", "value": null},
                         {"name": "c5", "on": "training", "path": "trainee(dev-trainee-1).attempts", "value": 0},
                         {"name": "c6", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "value": "go"},
                         {"name": "c7", "on": "training", "path": "trainee(dev-trainee-1).step(N-1).state", "value": "open"},
                         {"name": "c8", "on": "field", "who": "trainee:ci-a", "path": "Health.Current", "op": ">", "value": 0}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.Equal("checkIn", c.Do[0].Training!.Kind);
        Assert.Equal("lane-3", c.Do[0].Training!.Station);
        Assert.Equal("DEV-001", c.Do[0].Training!.MilitaryId);
        Assert.Equal("Driver", c.Do[0].Training!.Position);
        Assert.Equal(new[] { "R-1" }, c.Do[0].Training!.Replicas);
        Assert.Equal(Hrot.Training.Contracts.CheckInMode.InstructorLed, c.Do[0].Training!.Mode);
        Assert.Equal("ci-a", c.Do[1].Training!.CheckOutOf); Assert.Equal("returned", c.Do[1].Training!.Reason);
        Assert.Equal(TimeSpan.FromDays(1), c.Do[2].Clock!.Advance);
        Assert.Equal(new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), c.Do[3].Clock!.SetUtc);
        Assert.Equal(TimeSpan.FromHours(36), c.Do[4].Clock!.Advance);
        Assert.DoesNotContain("trainee:ci-a", c.Names());   // a man resolved at run time, not a unit of the scenario
        Assert.DoesNotContain("", c.Names());
        Assert.All(new[] { "clock.utc", "checkIn(ci-a).state", "refusal(x).code", "replica(R-1).heldBy", "trainee(k).attempts", "trainee(k).lastAttempt.outcome", "trainee(k).step(N-1).state", "trainee(k).attempt(1).joinedAt", "trainee(k).attempt(1).indicator(Step1).state" },
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));

        Parse("""
            { "runFor": 3,
              "do": [{"at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}}}},
                     {"name": "x", "at": 1, "training": {"checkIn": {"station": "s"}}},
                     {"name": "y", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"}, "mode": "nope"}}},
                     {"at": 1, "clock": {"advance": "tomorrow"}},
                     {"at": 1, "clock": {"set": "soon"}},
                     {"at": 1, "clock": {"advance": "P1D", "set": "2026-01-01T00:00:00Z"}},
                     {"at": 1, "clock": {}},
                     {"at": 1, "training": {"checkOut": ""}},
                     {"at": 1, "clock": {"advance": "P1D"}, "training": {"checkOut": "x"}}],
              "expect": [{"name": "a", "on": "training", "path": "clock.now", "value": "x"},
                         {"name": "b", "on": "training", "value": "x"},
                         {"name": "c", "on": "training", "path": "trainee(k).step().state", "value": "x"}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("a checkIn row needs a name", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("checkIn.trainee is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("checkIn.mode is selfTraining or instructorLed", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("'tomorrow' is not an ISO-8601 duration", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("'soon' is not an ISO-8601 UTC time", StringComparison.Ordinal));
        Assert.Equal(2, bad.Count(p => p.Contains("clock takes exactly one of advance and set", StringComparison.Ordinal)));
        Assert.Contains(bad, p => p.Contains("checkOut is the name of the checkIn row", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("exactly one of set, order", StringComparison.Ordinal));
        Assert.Equal(3, bad.Count(p => p.Contains("a training cue's path is one of", StringComparison.Ordinal)));
    }

    /// <summary>
    /// ⭐ TG-1 / TG-3 — the executor against a host whose station catalogue holds a station: the check-in is accepted (kept under its row name), the cue reads
    /// <c>checkIn(n).state == ready</c> and <c>replica(id).heldBy</c> = its check-in id THROUGH THE SERVICE, the check-out frees the replica; an unknown station is
    /// a refusal the cue names (<c>unknownStation</c>), never a row problem; a host with no training service says so.
    /// </summary>
    [Fact]
    public void TrainingDo_CheckIn_AgainstASeededCatalog()
    {
        string nas = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-tgrail-" + Guid.NewGuid().ToString("N"));
        try
        {
            var host = Hrot.Training.Hosting.TrainingHost.ForNas(nas);
            host.Clock.Freeze(Hrot.Training.Station.TrainingHostSlot.RunStartUtc);
            host.Stations.Add(new Hrot.Training.Contracts.StationDef("lane-3", true, "lane", Array.Empty<Hrot.Training.Contracts.PositionDef>()))
                         .Add(new Hrot.Training.Contracts.ReplicaDef("R-1", "rifle", 650, true));
            Assert.True(host.Store.PutTrainee(new Hrot.Training.Contracts.TraineeRecord { Key = "dev-trainee-1", MilitaryId = "DEV-001", FirstName = "Dev", LastName = "One", Unit = "dev" }, 0).Ok);

            var c = Parse("""
                { "runFor": 10,
                  "do": [{"name": "ci-a", "at": 1, "training": {"checkIn": {"station": "lane-3", "trainee": {"militaryId": "DEV-001"}, "replicas": ["R-1"]}}},
                         {"name": "ci-x", "at": 1.5, "training": {"checkIn": {"station": "no-such-station", "trainee": {"militaryId": "DEV-001"}}}},
                         {"name": "out", "at": 4, "training": {"checkOut": "ci-a", "reason": "done"}}],
                  "expect": [{"name": "ready", "on": "training", "path": "checkIn(ci-a).state", "value": "ready", "after": "ci-a", "before": "out"},
                             {"name": "held", "on": "training", "path": "replica(R-1).heldBy", "op": "!=", "value": null, "after": "ci-a", "before": "out"},
                             {"name": "refused", "on": "training", "path": "refusal(ci-x).code", "value": "unknownStation", "after": "ci-x"},
                             {"name": "no refusal for the accepted one", "never": {"on": "training", "path": "refusal(ci-a).code", "op": "!=", "value": null}},
                             {"name": "freed", "on": "training", "path": "replica(R-1).heldBy", "value": null, "after": "out"},
                             {"name": "checked out", "on": "training", "path": "checkIn(ci-a).state", "value": "checkedOut", "after": "out", "atEnd": true},
                             {"name": "the clock stands still", "on": "training", "path": "clock.utc", "value": "2026-01-01T00:00:00Z", "atEnd": true}] }
                """, out var problems);
            Assert.Empty(problems);
            var w = new FakeWorld { TrainingHost = host };
            var v = new ScenarioVerification(c, null, false, w, 0);
            for (double t = 0; t <= 10; t += 0.5) { v.ApplyDue(t); v.Observe(t); }
            var result = v.Finish(10, 20);

            Assert.Empty(result.Problems);
            foreach (var verdict in result.Verdicts) Assert.True(verdict.Ok, verdict.Name);
            Assert.Equal(7, result.Verdicts.Count);

            // a host with no training service says so, once per row, and does not pretend
            var none = new ScenarioVerification(c, null, false, new FakeWorld(), 0);
            none.ApplyDue(1);
            Assert.Contains(none.ActionProblems, p => p.Contains("this host has no training service", StringComparison.Ordinal));
        }
        finally { try { System.IO.Directory.Delete(nas, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>
    /// ⭐ CE-4732 (TG-4) — <c>who: "trainee:&lt;row&gt;"</c> resolves to the man the deploy server STAMPED with that row's check-in: the editor world finds the man whose
    /// <c>TraineeOf.CheckIn</c> is the service's check-in id, and the verifier maps the row name to that id. 🔴 Red-proof: <c>TraineeManById</c> → null ⇒ red.
    /// </summary>
    [Fact]
    public void CE4732_ATraineeRow_ResolvesToTheManStampedWithItsCheckIn()
    {
        using var repo = new EntityRepository();
        repo.RegisterComponent<Hrot.Common.TraineeOf>();
        repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        foreach (var (net, ci) in new[] { (501, "ci-other"), (502, "ci-mine") })
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = net });
            repo.AddComponent(e, new Hrot.Common.TraineeOf { TraineeKey = new Fdp.Core.FixedString64("k"), CheckIn = new Fdp.Core.FixedString32(ci) });
        }
        var world = new Hrot.Editor.Director.EditorVerifyWorld(() => repo, new Units(), _ => null, () => null);
        Assert.Equal(502, world.TraineeManById("ci-mine"));
        Assert.Null(world.TraineeManById("ci-none"));
    }

    /// <summary>⭐ CE-4735 (E-43; user 2026-11-30 "per concrete device") — a check-in's params are PER REPLICA: an entry <c>{"id", "params"}</c> and the keyed
    /// <c>params</c> object both land in the request's Params keyed by replica id; a non-object entry params or a non-object keyed value is named.</summary>
    [Fact]
    public void CE4735_ACheckInsParams_ArePerReplica()
    {
        var c = Parse("""
            { "runFor": 5,
              "do": [{"name": "ci", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"},
                      "replicas": ["B-V01", {"id": "B-V03", "params": {"zoom": 5}}], "params": {"B-V01": {"zoom": 10}}}}}],
              "expect": [{"name": "ok", "on": "training", "path": "refusal(ci).code", "value": null, "atEnd": true}] }
            """, out var ok);
        Assert.Empty(ok);
        var tr = c.Do[0].Training!;
        Assert.Equal(new[] { "B-V01", "B-V03" }, tr.Replicas);
        Assert.Equal("""{"B-V01":{"zoom":10},"B-V03":{"zoom":5}}""", tr.Params!.ToJsonString());
        Parse("""
            { "runFor": 5,
              "do": [{"name": "ci", "at": 1, "training": {"checkIn": {"station": "s", "trainee": {"militaryId": "D"},
                      "replicas": [{"id": "B-V03", "params": 5}], "params": {"B-V01": 10}}}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("checkIn.replicas 'B-V03': params is an object", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("checkIn.params.B-V01 is an object", StringComparison.Ordinal));
    }

    /// <summary>⭐ LV-3 (backend) — <c>trainee:&lt;row&gt;/device:&lt;n&gt;</c>: the row is the check-in's, n its 1-based device; the man himself is device 0; a bad
    /// number is -1 (resolves to nothing). The end-to-end resolution is judged by <c>tr-checkin-spawn</c> ④.</summary>
    [Fact]
    public void LV3_ATraineeDeviceRef_SplitsIntoTheRowAndTheDevice()
    {
        Assert.Equal("ci", Hrot.Editor.Director.TraineeRef.CheckInOf("trainee:ci/device:2"));
        Assert.Equal(2, Hrot.Editor.Director.TraineeRef.DeviceOf("trainee:ci/device:2"));
        Assert.Equal("flow(1)", Hrot.Editor.Director.TraineeRef.CheckInOf("trainee:flow(1)"));
        Assert.Equal(0, Hrot.Editor.Director.TraineeRef.DeviceOf("trainee:flow(1)"));
        Assert.Equal(-1, Hrot.Editor.Director.TraineeRef.DeviceOf("trainee:ci/device:0"));
        Assert.Equal(-1, Hrot.Editor.Director.TraineeRef.DeviceOf("trainee:ci/device:x"));
    }

    /// <summary>⭐ CE-4805 (the by-grammar gap, backend NOTE H-3) — a shot cue's <c>by</c> takes the trainee forms the field cues take (<c>trainee:&lt;row&gt;</c>, <c>/weapon</c>, <c>trainee:flow(n)</c>): they parse, and name no unit of the scenario's cast.</summary>
    [Fact]
    public void ShotCue_By_TakesATraineeRef()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"name": "ci-a", "at": 1, "training": {"checkIn": {"station": "lane-3", "trainee": {"militaryId": "DEV-001"}}}}],
              "expect": [{"name": "ten", "on": "shot", "by": "trainee:ci-a/weapon", "n": 10, "where": {"zone": ["!=", null]}},
                         {"name": "flow", "on": "shot", "by": "trainee:flow(1)/weapon", "n": 3}] }
            """, out var ok);
        Assert.Empty(ok);
        Assert.DoesNotContain("trainee:ci-a/weapon", c.Names());
        Assert.DoesNotContain("trainee:flow(1)/weapon", c.Names());
        Assert.Equal("trainee:flow(1)/weapon", c.Expect[1].Cue.Spec.By);
    }

    /// <summary>
    /// ⭐ TG-5 — every verify run gets a FRESH training host: a temp copy of the NAS training tree (definitions and the DEV roster — never an attempt, an event or a
    /// real trainee), a fresh service, the clock FROZEN at 2026-01-01T00:00:00Z; a second run sees no check-in of the first and the clock reads the fixed start; the
    /// editor's own host is untouched and stands again at the end. 🔴 Red-proof: the run reusing the editor's host ⇒ red.
    /// </summary>
    [Fact]
    public void TrainingRun_StartsFresh()
    {
        string nas = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-tgfresh-" + Guid.NewGuid().ToString("N"));
        try
        {
            var own = Hrot.Training.Hosting.TrainingHost.ForNas(nas);
            Assert.True(own.Store.PutAreas(new Hrot.Training.Contracts.AreasRecord { Areas = new[] { new Hrot.Training.Contracts.AreaRecord { Id = "navigation", Name = "Nav" } } }).Ok);
            Assert.True(own.Store.PutTrainee(new Hrot.Training.Contracts.TraineeRecord { Key = "dev-trainee-1", MilitaryId = "DEV-001", Dev = true, Unit = "dev" }, 0).Ok);
            Assert.True(own.Store.PutTrainee(new Hrot.Training.Contracts.TraineeRecord { Key = "real-1", MilitaryId = "R-1", Dev = false, Unit = "real" }, 0).Ok);
            Assert.True(own.Store.AppendAttempt(new Hrot.Training.Contracts.AttemptRecord { Id = "a1", Trainee = "dev-trainee-1", StartedUtc = DateTime.UtcNow, EndedUtc = DateTime.UtcNow }).Ok);
            var slot = new Hrot.Training.Station.TrainingHostSlot(own);
            Assert.Same(own, slot.Current);

            var run1 = slot.BeginRun();
            Assert.NotSame(own, run1);
            Assert.Same(run1, slot.Current);                                                            // the editor's TrainingHost property points at the run's
            Assert.Equal(Hrot.Training.Station.TrainingHostSlot.RunStartUtc, run1.Clock.UtcNow);
            Assert.Equal(new[] { "dev-trainee-1" }, run1.Store.Trainees(true).Select(t => t.Key).ToArray());   // the dev roster, not the real trainee
            Assert.Empty(run1.Store.Attempts("dev-trainee-1").Value!);                                  // never an attempt
            run1.Stations.Add(new Hrot.Training.Contracts.StationDef("lane-3", true, "lane", Array.Empty<Hrot.Training.Contracts.PositionDef>()));
            var ci = run1.Service.CheckInAsync(new Hrot.Training.Contracts.CheckInRequest("r1", "lane-3", "DEV-001", null, Array.Empty<string>(), null, Hrot.Training.Contracts.CheckInMode.SelfTraining)).Result;
            Assert.True(ci.Ok);
            run1.Clock.Add(TimeSpan.FromDays(3));
            Assert.Equal(Hrot.Training.CheckInPhase.Open, run1.Core.PhaseOf(ci.Value!.CheckIn));
            slot.EndRun();
            Assert.Same(own, slot.Current);                                                             // the editor's own host stands again

            var run2 = slot.BeginRun();                                                                 // a second run
            Assert.NotSame(run1, run2); Assert.NotSame(own, run2);
            Assert.Null(run2.Core.PhaseOf(ci.Value!.CheckIn));                                          // sees no check-in of the first
            Assert.Equal(Hrot.Training.Station.TrainingHostSlot.RunStartUtc, run2.Clock.UtcNow);                    // the clock reads the fixed start, not run 1's moved one
            Assert.True(run2.Clock.IsFrozen);
            Assert.Empty(own.Store.Attempts("real-1").Value!);
            Assert.Equal(new[] { "a1" }, own.Store.Attempts("dev-trainee-1").Value!.Select(a => a.Id).ToArray());   // the editor's own store keeps its attempt
            slot.EndRun();
        }
        finally { try { System.IO.Directory.Delete(nas, true); } catch (System.IO.IOException) { } }
    }

    /// <summary>
    /// ⭐ CE-4778 (TI-1, DESIGN_Simulated_User_Input §8.4; DCP-5) — the verify run's process-wide paused step (<c>DeviceClock.RunPausedStep</c>) reaches the device clock of BOTH worlds when the input world is A and the node's is S:
    /// on a paused frame each clock moves the run's fixed step, whatever the wall does (S's merge times the hold and the signal window). 🔴 Red-proof: the <c>RunPausedStep</c> assignment in <c>Observe</c> removed ⇒ the step stays unset ⇒ red.
    /// </summary>
    [Fact]
    public void TI1_TheRunsPausedStep_ReachesBothWorldsClocks()
    {
        var a = new EntityRepository(); var s = new EntityRepository();
        var w = new FakeWorld { World = a, InputWorld = a };
        var v = new ScenarioVerification(Parse("""{"runFor":10,"do":[]}""", out _), null, false, w, 0);
        // ⭐ backend R-3120 DCP-5 (as merged) — ONE process-wide step (DeviceClock.RunPausedStep) replaces the per-world setter: assert the BEHAVIOUR — on a paused
        //   frame BOTH worlds' clocks (A, the input world; S, the node's) move the run's fixed step, with a wall that never moves
        try
        {
            v.Observe(0);
            Assert.Equal(ScenarioVerification.VerifyPausedStep, Fdp.Toolkit.Behavior.Devices.DeviceClock.RunPausedStep);
            foreach (var world in new[] { a, s })
            {
                var c = Fdp.Toolkit.Behavior.Devices.DeviceClock.Of(world);
                c.Wall = () => 0;
                world.SetSingleton(new Fdp.Core.GlobalTime { TotalTime = 2.0, DeltaTime = 0f });
                c.Advance(world);                       // on the paused clock (sim time 2.0)
                double before = c.Now;
                c.Advance(world); c.Advance(world);     // two paused frames
                Assert.Equal(2 * ScenarioVerification.VerifyPausedStep, c.Now - before, 9);
            }
        }
        finally { Fdp.Toolkit.Behavior.Devices.DeviceClock.RunPausedStep = null; }
    }

    /// <summary>A host with no UI — every member but the ones the interface must have, so its DEFAULT <c>Ui</c> answers.</summary>
    /// <summary>⭐ <c>CE-3880</c> (zones handoff ①, R-5079; DESIGN_Scenario_Regression §3) — <c>"load": {"maxSeconds", "maxMb"}</c> parses, either bound alone; every mistake is named.
    /// 🔴 Red-proof: "load" removed from the known keys ⇒ "unknown key 'load'".</summary>
    [Fact]
    public void CE3880_ALoadEntry_ParsesEitherBound_AndNamesEveryMistake()
    {
        var c = Parse("""{"runFor":5,"load":{"maxSeconds":30,"maxMb":4096},"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Equal(new LoadLimit(30, 4096), c.Load);
        Assert.Equal(new LoadLimit(null, 512), Parse("""{"runFor":5,"load":{"maxMb":512},"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var p1).Load);
        Assert.Empty(p1);
        Assert.Null(Parse("""{"runFor":5}""", out _).Load);
        Parse("""{"runFor":5,"load":{"maxSeconds":0,"maxMb":"x","limit":3}}""", out var bad);
        Assert.Contains("load.maxSeconds must be a number > 0", bad);
        Assert.Contains("load.maxMb must be a number > 0", bad);
        Assert.Contains("load: unknown key 'limit'", bad);
        Parse("""{"runFor":5,"load":{}}""", out var empty);
        Assert.Contains("load needs maxSeconds or maxMb (or both)", empty);
        Parse("""{"runFor":5,"load":30}""", out var shape);
        Assert.Contains(shape, x => x.StartsWith("load is {", StringComparison.Ordinal));
    }

    /// <summary>⭐ <c>CE-3880</c> / <c>CE-5103</c> — ONE judge, one verdict per bound: the load's time to running LESS the import inside it (R-5079 limits the load, not the
    /// import); the PEAK memory, and NOT judged (a skipped row, never red, never a pass) when an import ran in the process; no measure is red, never a pass; no limit, no rows.
    /// 🔴 Red-proof: <c>s &lt;= maxS</c> → <c>s &lt; 0</c> ⇒ the in-bound row reds; the memory judged after an import ⇒ the 5000 MB import peak reds.</summary>
    [Fact]
    public void CE3880_TheLoad_IsJudgedPerBound_TheTimeLessTheImport_TheMemoryNotJudgedAfterOne()
    {
        var limit = new LoadLimit(30, 4096);
        var ok = RunLoad.Judge(limit, new LoadMeasure(Seconds: 12, ImportSeconds: 0, PeakMb: 3000, WorkingSetMb: 2500));
        Assert.Equal(new[] { "load ≤ 30 s", "load ≤ 4096 MB" }, ok.Select(v => v.Name));
        Assert.All(ok, v => { Assert.True(v.Ok); Assert.Equal(RunLoad.Kind, v.Kind); });
        Assert.Equal(12, ok[0].Value);
        Assert.Equal(3000, ok[1].Value);                                     // the PEAK, not the working set

        var slow = RunLoad.Judge(limit, new LoadMeasure(31, 0, 3000, 2500));
        Assert.False(slow[0].Ok); Assert.True(slow[1].Ok);
        var big = RunLoad.Judge(limit, new LoadMeasure(12, 0, 4097, 2500));
        Assert.True(big[0].Ok); Assert.False(big[1].Ok);

        // 40 s from the load's start, 15 s of it an import: 25 s of LOAD; the memory is not judged (the peak is the import's)
        var imported = RunLoad.Judge(limit, new LoadMeasure(Seconds: 40, ImportSeconds: 15, PeakMb: 5000, WorkingSetMb: 4500, LoadImportSeconds: 15));
        Assert.True(imported[0].Ok);
        Assert.Equal(25, imported[0].Value);
        Assert.Contains("terrain import", imported[0].Note);
        Assert.Equal("skipped", imported[1].Kind);
        Assert.Contains("terrain import ran", imported[1].Note);
        // an import BEFORE the load (the master's): the time is all load, the memory still not judged
        var before = RunLoad.Judge(limit, new LoadMeasure(Seconds: 31, ImportSeconds: 200, PeakMb: 5000, WorkingSetMb: 4500));
        Assert.False(before[0].Ok);
        Assert.Equal("skipped", before[1].Kind);

        var unmeasured = RunLoad.Judge(limit, null);
        Assert.All(unmeasured, v => { Assert.False(v.Ok); Assert.Equal("not measured", v.Note); });
        Assert.Empty(RunLoad.Judge(null, new LoadMeasure(99, 0, 99999, 99999)));
        Assert.Single(RunLoad.Judge(new LoadLimit(30, null), null));
    }

    /// <summary>⭐ <c>CE-5136</c> — where one process holds every node (the cluster tier's --mode all), the per-node memory bound is a skipped row with its reason —
    /// whatever was measured, never red, never a pass; the time is judged as ever. 🔴 Red-proof: the flag ignored in <c>Judge</c> ⇒ the 5000 MB peak reds.</summary>
    [Fact]
    public void CE5136_AClusterInOneProcess_DoesNotJudgeThePerNodeMemoryBound()
    {
        var limit = new LoadLimit(30, 4096);
        foreach (var measure in new LoadMeasure?[] { new LoadMeasure(12, 0, 5000, 4500), new LoadMeasure(12, 0, 100, 100), null })
        {
            var rows = RunLoad.Judge(limit, measure, oneProcessHoldsEveryNode: true);
            Assert.Equal("skipped", rows[1].Kind);
            Assert.Contains("the limit is per node", rows[1].Note);
        }
        Assert.False(RunLoad.Judge(limit, new LoadMeasure(31, 0, 100, 100), oneProcessHoldsEveryNode: true)[0].Ok);   // the time is still judged

        var c = Parse("""{"runFor":1,"load":{"maxMb":10},"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out _);
        var v = new ScenarioVerification(c, null, false, new FakeWorld().Unit("Tank", 7, 100, 0), 0) { Load = new LoadMeasure(1, 0, 999, 999), OneProcessHoldsEveryNode = true };
        for (double t = 0; t <= 1; t += 0.25) v.Observe(t);
        var done = v.Finish(1, 4);
        Assert.All(done.Verdicts.Where(x => x.Name.StartsWith("load", StringComparison.Ordinal)), x => Assert.Equal("skipped", x.Kind));   // the run's result carries the skipped row
        Assert.Single(done.Verdicts, x => x.Name.StartsWith("load", StringComparison.Ordinal));
    }

    /// <summary>⭐ <c>CE-3880</c> — the load rows are in the run's verdicts (so in <c>&lt;scenario&gt;.json</c>, like any expect row) and fail it — ⛔ never in the GOLDEN
    /// (a load is the machine's, not the world's); a scenario without the entry gets no row; the cluster tier reads the node's numbers back as written.
    /// 🔴 Red-proof: the Judge call removed from <c>Finish</c> ⇒ no load row; moved before the golden's verdicts ⇒ the golden carries it.</summary>
    [Fact]
    public void CE3880_TheLoadRows_AreInTheResultAndFailIt_NeverInTheGolden_AndAbsentWithoutTheEntry()
    {
        var c = Parse("""{"runFor":2,"golden":{"every":1},"load":{"maxSeconds":30},"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Tank", 7, 100, 0);
        var v = new ScenarioVerification(c, null, true, w, 0) { Load = new LoadMeasure(45, 0, 100, 100) };
        for (double t = 0; t <= 2; t += 0.25) v.Observe(t);
        var r = v.Finish(2, 8);
        var row = Assert.Single(r.Verdicts, x => x.Kind == RunLoad.Kind);
        Assert.False(row.Ok);
        Assert.False(r.Passed);
        Assert.Equal(45d, (double)r.ToJson()["verdicts"]!.AsArray().Single(x => (string?)x!["kind"] == "load")!["value"]!);
        Assert.False(((JsonObject)r.GoldenJson!["verdicts"]!).ContainsKey(row.Name));
        Assert.Equal("not-captured", r.Golden);                              // a failing load blesses nothing

        var plain = Parse("""{"runFor":1,"expect":[{"name":"alive","on":"health","who":"Tank","atEnd":true}]}""", out _);
        var v2 = new ScenarioVerification(plain, null, false, new FakeWorld().Unit("Tank", 7, 100, 0), 0) { Load = new LoadMeasure(999, 0, 1, 1) };
        v2.Observe(1);
        Assert.DoesNotContain(v2.Finish(1, 4).Verdicts, x => x.Kind == RunLoad.Kind);

        var process = new JsonObject { ["peakWorkingSetBytes"] = 3L * 1024 * 1024 * 1024, ["workingSetBytes"] = 2L * 1024 * 1024 * 1024 };
        RunLoad.Write(process, new LoadMeasure(21.5, 4, 0, 0, 3));
        Assert.Equal(new LoadMeasure(21.5, 4, 3072, 2048, 3), RunLoad.FromProcessJson(process));
        Assert.Null(RunLoad.FromProcessJson(new JsonObject { ["workingSetBytes"] = 1 }));
    }

    /// <summary>⭐ <c>CE-5103</c> — the load is timed from the LOAD's start (<see cref="LoadClock"/>), an import inside it counted apart.
    /// 🔴 Red-proof: <c>Now</c> timing from the process start ⇒ the time is the test run's age, red.</summary>
    [Fact]
    public void CE5103_TheLoadsTime_IsFromTheLoadsStart_NotTheProcess()
    {
        System.Threading.Thread.Sleep(1500);
        LoadClock.Start();
        LoadClock.AddImport(System.Diagnostics.Stopwatch.Frequency * 2);
        System.Threading.Thread.Sleep(60);
        var m = RunLoad.Now();
        Assert.InRange(m.Seconds, 0.05, 1.0);
        Assert.Equal(2.0, m.LoadImportSeconds, 2);
    }

    private sealed class NoWindowWorld : IVerifyWorld
    {
        public EntityRepository? World => null;
        public IShotWorld Units => null!;
        public string? BehaviourName(int hash) => null;
        public JsonObject? Components(int id) => null;
        public IReadOnlyList<(int Id, string Name)> Named() => Array.Empty<(int, string)>();
        public string? NameOfEntityIndex(int index) => null;
        public JsonArray Shots() => new();
        public JsonArray Blasts() => new();
        public string? SetComponent(int networkId, string component, JsonObject patch) => null;
    }

    /// <summary>
    /// ⭐⭐ CE-1996 / TI-4 (DESIGN_Simulated_User_Input §8 TI-4, §11) — the <c>ui</c> do-row: every kind parses (hud · hudKey · key · click · menu · imgui); a scenario with
    /// one must say <c>"windowed": true</c>; a mistake is named; the row lands at its time through the HOST'S <c>Ui</c> (a menu row's unit resolved by name); a host
    /// with no window REFUSES it — a problem in the verdict, never a silent skip. 🔴 Red-proof (compiles): the ui branch dropped from <c>Apply</c> ⇒ no call ⇒ red.
    /// </summary>
    [Fact]
    public void CE1996_AUiRow_ParsesEveryKind_NeedsWindowed_LandsThroughTheHost_AndHeadlessRefusesIt()
    {
        var c = Parse("""{"runFor":6,"windowed":true,"do":[{"name":"possessed","at":0.5,"ui":{"menu":{"who":"Observer","item":"Possess (FPS)"}}},{"name":"viewed","at":1.5,"ui":{"key":"B"}},{"name":"powered","at":2.5,"ui":{"hudKey":"POWER"}},{"at":3,"ui":{"hud":"CODE"}},{"at":3,"ui":{"click":{"x":10,"y":20}}},{"at":3,"ui":{"imgui":"Props/Apply"}},{"at":3,"ui":{"button":"left"}}],"expect":[{"name":"alive","on":"health","who":"Observer","atEnd":true}]}""", out var problems);
        Assert.Empty(problems);
        Assert.True(c.Windowed);
        Assert.Equal(new[] { "menu", "key", "hudKey", "hud", "click", "imgui", "button" }, c.Do.Select(a => a.Ui!.Kind).ToArray());
        Assert.Equal("left", c.Do[6].Ui!.Value);   // ⭐ SD-S7 R-1 — LMB where the pointer is
        Assert.Equal(("Observer", "Possess (FPS)"), (c.Do[0].Ui!.Who, c.Do[0].Ui!.Value));
        Assert.Equal((10f, 20f), (c.Do[4].Ui!.X, c.Do[4].Ui!.Y));
        Assert.Equal(new[] { "Observer" }, c.Names().ToArray());   // ⭐ only a menu row names a unit (found live: a ui row's empty Who was asked of the cast)

        var w = new FakeWorld().Unit("Observer", 1000, 100, 0);
        w.HasWindow = true;
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(1);
        Assert.Equal("ui menu Possess (FPS) 1000", Assert.Single(w.Calls));   // ⭐ the unit by name → its network id
        v.ApplyDue(1.5); v.ApplyDue(2.5); v.ApplyDue(3);
        Assert.Equal(7, w.Calls.Count);
        Assert.Empty(v.ActionProblems);
        Assert.Equal(2.5, v.Book.TimeOf(new AtExpr(0, "powered")));

        var headless = new FakeWorld().Unit("Observer", 1000, 100, 0);
        var hv = new ScenarioVerification(c, null, false, headless, 0);
        hv.ApplyDue(3);
        Assert.Empty(headless.Calls);
        Assert.All(hv.ActionProblems, p => Assert.Contains("draws no UI (headless)", p));
        Assert.Equal(7, hv.ActionProblems.Count);                              // ⭐ every row refused, named — never skipped

        Parse("""{"runFor":1,"do":[{"at":1,"ui":{"key":"B"}}]}""", out var noWindow);
        Assert.Contains(noWindow, p => p.Contains("\"windowed\": true", StringComparison.Ordinal));
        Parse("""{"runFor":1,"windowed":true,"do":[{"at":1,"ui":{"key":"B","hud":"X"}},{"at":1,"ui":{"tap":"B"}},{"at":1,"ui":{"menu":{"who":"A"}}},{"at":1,"ui":{"click":{"x":1}}},{"at":1,"ui":{"button":"thumb"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("exactly one of hud, hudKey, key, click, mapClick, mapView, button, menu, imgui", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("button is left, right or middle", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("ui: unknown key 'tap'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("menu is {who, item}", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("click is {x, y}", StringComparison.Ordinal));
        Parse("""{"runFor":1,"windowed":"yes"}""", out var badFlag);
        Assert.Contains(badFlag, p => p.Contains("windowed is true or false", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-4814 (task 22) — the <c>ui</c> row <c>{"command": id}</c> parses to Kind <c>command</c> with the id; an empty or non-string id, or a second kind beside it, is a problem. 🔴 Red-proof (compiles): <c>"command"</c> dropped from the
    /// allowed-keys list ⇒ the parse row reds with "unknown key 'command'".
    /// </summary>
    [Fact]
    public void CE4814_TheCommandUiRow_ParsesWithItsId_AndABadOneIsAProblem()
    {
        var c = Parse("""{"runFor":6,"windowed":true,"do":[{"name":"close","at":0.5,"ui":{"command":"scenario.close"}}],"expect":[{"name":"alive","on":"health","op":">","value":0}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Equal(("command", "scenario.close"), (c.Do[0].Ui!.Kind, c.Do[0].Ui!.Value));
        Parse("""{"runFor":6,"windowed":true,"do":[{"at":1,"ui":{"command":""}},{"at":2,"ui":{"command":7}},{"at":3,"ui":{"command":"a","key":"B"}}],"expect":[{"name":"alive","on":"health","op":">","value":0}]}""", out var bad);
        Assert.Equal(3, bad.Count(p => p.Contains("ui:", StringComparison.Ordinal)));
    }

    /// <summary>⭐ The ui row TYPES (§20): <c>{"imgui": path, "type": text, "enter": bool}</c> parses with its text and enter; type / enter without imgui, enter without type, or a non-boolean enter are problems.
    /// 🔴 Red-proof (compiles): the kind check dropped (type allowed beside any kind) ⇒ the "imgui only" row goes red.</summary>
    [Fact]
    public void CE1996_AnImguiUiRow_CanType_ButOnlyAnImguiRow()
    {
        var c = Parse("""{"runFor":10,"windowed":true,"do":[{"at":1,"ui":{"imgui":"W/##f","type":"DEV-001","enter":true}},{"at":2,"ui":{"imgui":"W/##g","type":"x"}},{"at":3,"ui":{"imgui":"W/b"}}],"expect":[{"name":"alive","on":"health","who":"Observer","atEnd":true}]}""", out var ok);
        Assert.True(ok.Count == 0, string.Join(" | ", ok));
        Assert.Equal(("imgui", "W/##f", "DEV-001", true), (c.Do[0].Ui!.Kind, c.Do[0].Ui!.Value, c.Do[0].Ui!.Type, c.Do[0].Ui!.Enter));
        Assert.Equal(("x", false), (c.Do[1].Ui!.Type, c.Do[1].Ui!.Enter));
        Assert.Null(c.Do[2].Ui!.Type);                                       // a plain imgui row still ACTIVATES
        Parse("""{"runFor":1,"windowed":true,"do":[{"at":1,"ui":{"key":"B","type":"x"}}]}""", out var withKey);
        Assert.Contains(withKey, p => p.Contains("type and enter go with imgui only", StringComparison.Ordinal));
        Parse("""{"runFor":1,"windowed":true,"do":[{"at":1,"ui":{"imgui":"W/f","enter":true}},{"at":2,"ui":{"imgui":"W/f","type":"x","enter":"yes"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("imgui type is the text to type", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("enter is true or false", StringComparison.Ordinal));
    }

    private sealed class SummaryController : Hrot.UI.Common.Panels.IDebriefController
    {
        public string Kind => "fake"; public bool ShowsHits => true;
        public void Begin(Hrot.UI.Common.Panels.DebriefRun run) { }
        public void Draw(System.Numerics.Vector2 size) { }
        public double? TakeReplay() => null;
        public Hrot.UI.Common.Panels.DebriefSummary Summary() => new("targetView",
            new[] { new Hrot.UI.Common.Panels.DebriefTargetSummary("A", 2023, 3, 2, 18, 42.43f, default, 0f, -1f, -1f, -1f, 0f), new Hrot.UI.Common.Panels.DebriefTargetSummary("B", 2024, 1, 1, 10, 0f, default, 0f, -1f, -1f, -1f, 0f) }, 4, 3, 28);
    }

    /// <summary>⭐ U-2 (U2-8) — the <c>flow(n).debrief</c> paths of the <c>training</c> cue parse, and read the debrief controller's summary (the station adapter's, the ONE the screen draws from): the state, the targets, the totals, and per target (1-based) its
    /// points, holes (rounds), hits and group (mm); null with no controller or an index out of range.
    /// 🔴 Red-proof (compiles): <c>holes</c> read from <c>Hits</c> instead of <c>Rounds</c> ⇒ the holes row goes red.</summary>
    [Fact]
    public void U2_TheDebriefCue_ParsesItsPaths_AndReadsTheControllersSummary()
    {
        Assert.All(new[] { "flow(1).debrief.state", "flow(1).debrief.targets", "flow(1).debrief.rounds", "flow(2).debrief.hits", "flow(1).debrief.points", "flow(1).debrief.target(1).points", "flow(1).debrief.target(2).holes", "flow(1).debrief.target(1).hits", "flow(1).debrief.target(1).group" },
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        Assert.All(new[] { "flow(x).debrief.state", "flow(1).debrief.target.points", "flow(1).debrief.target(1).state", "flow(1).debrief.nothing", "flow(1).debrief.target(a).group" },
            path => Assert.False(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        var c = new SummaryController();
        object? Read(string path, bool has = true) => Hrot.Editor.Director.TrainingPath.Read(null!, new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse(path), null, false, n => has && n == 1 ? c : null)?.GetValue<object>();
        Assert.Equal("targetView", Read("flow(1).debrief.state")); Assert.Equal(2, Read("flow(1).debrief.targets")); Assert.Equal(4, Read("flow(1).debrief.rounds"));
        Assert.Equal(3, Read("flow(1).debrief.hits")); Assert.Equal(28, Read("flow(1).debrief.points"));
        Assert.Equal(18, Read("flow(1).debrief.target(1).points")); Assert.Equal(3, Read("flow(1).debrief.target(1).holes")); Assert.Equal(2, Read("flow(1).debrief.target(1).hits"));
        Assert.Equal(42.4, Read("flow(1).debrief.target(1).group")); Assert.Equal(10, Read("flow(1).debrief.target(2).points"));
        Assert.Null(Read("flow(1).debrief.target(3).points"));                       // no third target
        Assert.Null(Read("flow(1).debrief.target(0).points"));                       // 1-based
        Assert.Null(Read("flow(2).debrief.state")); Assert.Null(Read("flow(1).debrief.state", has: false));   // another station / no controller
    }

    /// <summary>⭐ CE-4817 E9-5 — the <c>flow(n).debrief.figure(i).*</c> paths (the ENGAGEMENT debrief) parse and read the controller's figure rows: name · noShoot · outcome · rounds · hits · marks · markError (null until drawn); 1-based; null out of range / for a controller with no figures.
    /// 🔴 Red-proof (compiles): <c>outcome</c> read from the name ⇒ the outcome row goes red.</summary>
    [Fact]
    public void E9_TheEngagementFigureCue_ParsesItsPaths_AndReadsTheFigures()
    {
        Assert.All(new[] { "flow(1).debrief.figure(1).name", "flow(1).debrief.figure(2).noShoot", "flow(1).debrief.figure(1).outcome", "flow(1).debrief.figure(1).rounds", "flow(1).debrief.figure(1).hits", "flow(1).debrief.figure(1).marks", "flow(1).debrief.figure(1).markError" },
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        Assert.All(new[] { "flow(1).debrief.figure.name", "flow(1).debrief.figure(1).state", "flow(1).debrief.figure(a).name" }, path => Assert.False(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        var c = new FigureController();
        object? Read(string path) => Hrot.Editor.Director.TrainingPath.Read(null!, new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse(path), null, false, n => n == 1 ? c : null)?.GetValue<object>();
        Assert.Equal("Enemy 1", Read("flow(1).debrief.figure(1).name")); Assert.Equal(true, Read("flow(1).debrief.figure(2).noShoot")); Assert.Equal("down", Read("flow(1).debrief.figure(1).outcome"));
        Assert.Equal(4, Read("flow(1).debrief.figure(1).rounds")); Assert.Equal(2, Read("flow(1).debrief.figure(1).hits")); Assert.Equal(2, Read("flow(1).debrief.figure(1).marks"));
        Assert.Equal(0.75, Read("flow(1).debrief.figure(1).markError")); Assert.Null(Read("flow(1).debrief.figure(2).markError"));   // not drawn yet
        Assert.Null(Read("flow(1).debrief.figure(3).name")); Assert.Null(Read("flow(1).debrief.figure(0).name"));
        Assert.Equal("engagement", Read("flow(1).debrief.kind")); Assert.Equal(2, Read("flow(1).debrief.openFigure"));   // which body, which figure is open
        Assert.Null(Hrot.Editor.Director.TrainingPath.Read(null!, new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse("flow(1).debrief.kind"), null, false, n => new SummaryController())?.GetValue<object>());   // marksmanship: null
        Assert.Null(Hrot.Editor.Director.TrainingPath.Read(null!, new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse("flow(1).debrief.figure(1).name"), null, false, n => new SummaryController())?.GetValue<object>());   // marksmanship: no figures
    }

    /// <summary>⭐ CE-4851 — the <c>flow(n).debrief.malfunctions</c> count and the <c>flow(n).debrief.malfunction(i).*</c> paths (the DRONE debrief) parse and read the controller's cards: number · kind · verdict · reacted ·
    /// seconds · title, 1-based; null for a body with no cards (the kind's own paths stay null). 🔴 Red-proof (compiles): <c>verdict</c> read from the kind ⇒ the verdict row goes red.</summary>
    [Fact]
    public void CE4851_TheDroneDebriefCue_ParsesItsPaths_AndReadsTheMalfunctionCards()
    {
        Assert.All(new[] { "flow(1).debrief.malfunctions", "flow(1).debrief.malfunction(1).kind", "flow(2).debrief.malfunction(3).verdict", "flow(1).debrief.malfunction(1).reacted", "flow(1).debrief.malfunction(1).seconds",
                           "flow(1).debrief.malfunction(1).number", "flow(1).debrief.malfunction(1).title", "flow(1).debrief.pathPoints", "flow(1).debrief.runLine" },
            path => Assert.True(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        Assert.All(new[] { "flow(1).debrief.malfunction.kind", "flow(1).debrief.malfunction(1).state", "flow(1).debrief.malfunction(a).kind" }, path => Assert.False(Hrot.Editor.Director.TrainingPath.Parse(path).Ok, path));
        var c = new DroneController();
        object? Read(string path, Hrot.UI.Common.Panels.IDebriefController? with = null) => Hrot.Editor.Director.TrainingPath.Read(null!, new Hrot.Editor.Director.TrainingAnswers(), Hrot.Editor.Director.TrainingPath.Parse(path), null, false, n => n == 1 ? (with ?? c) : null)?.GetValue<object>();
        Assert.Equal(2, Read("flow(1).debrief.malfunctions")); Assert.Equal("drone", Read("flow(1).debrief.kind"));
        Assert.Equal("drone.link-loss", Read("flow(1).debrief.malfunction(1).kind")); Assert.Equal("missed", Read("flow(1).debrief.malfunction(1).verdict")); Assert.Equal(true, Read("flow(1).debrief.malfunction(1).reacted"));
        Assert.Equal(19.0, Read("flow(1).debrief.malfunction(1).seconds")); Assert.Equal(2, Read("flow(1).debrief.malfunction(1).number"));
        Assert.Equal("drone.gps-loss", Read("flow(1).debrief.malfunction(2).kind")); Assert.Equal("met", Read("flow(1).debrief.malfunction(2).verdict")); Assert.Equal("#1  GPS LOST \u00b7 2:34", Read("flow(1).debrief.malfunction(2).title"));
        Assert.Null(Read("flow(1).debrief.malfunction(3).kind")); Assert.Null(Read("flow(1).debrief.malfunction(0).kind"));   // 1-based, two cards
        Assert.Equal(12, Read("flow(1).debrief.pathPoints")); Assert.Equal("run variant 3 \u00b7 input keyboard", Read("flow(1).debrief.runLine"));   // ⭐ CE-4851 part 2: the flight history's point count and the header's run line
        Assert.Null(Read("flow(1).debrief.pathPoints", new FigureController())); Assert.Null(Read("flow(1).debrief.runLine", new FigureController()));      // another body: not a drone page
        Assert.Null(Read("flow(2).debrief.malfunctions"));                                                                      // another station: no controller
        Assert.Null(Read("flow(1).debrief.malfunctions", new FigureController())); Assert.Null(Read("flow(1).debrief.malfunction(1).kind", new FigureController()));   // another body: no cards
    }

    private sealed class DroneController : Hrot.UI.Common.Panels.IDebriefController
    {
        public string Kind => "drone"; public bool ShowsHits => true; public void Begin(Hrot.UI.Common.Panels.DebriefRun run) { } public void Draw(System.Numerics.Vector2 size) { } public double? TakeReplay() => null;
        public Hrot.UI.Common.Panels.DebriefSummary Summary() => new Hrot.UI.Common.Panels.DebriefSummary("page", System.Array.Empty<Hrot.UI.Common.Panels.DebriefTargetSummary>(), 0, 0, 0)
        { Kind = "drone", PathPoints = 12, RunLine = "run variant 3 \u00b7 input keyboard", Malfunctions = new[] { new Hrot.UI.Common.Panels.DebriefMalfunction(2, "drone.link-loss", "missed", true, 19f, "#2  LINK LOST"), new Hrot.UI.Common.Panels.DebriefMalfunction(1, "drone.gps-loss", "met", true, 22f, "#1  GPS LOST \u00b7 2:34") } };
    }

    private sealed class FigureController : Hrot.UI.Common.Panels.IDebriefController
    {
        public string Kind => "engagement"; public bool ShowsHits => true; public void Begin(Hrot.UI.Common.Panels.DebriefRun run) { } public void Draw(System.Numerics.Vector2 size) { } public double? TakeReplay() => null;
        public Hrot.UI.Common.Panels.DebriefSummary Summary() => new Hrot.UI.Common.Panels.DebriefSummary("overview", System.Array.Empty<Hrot.UI.Common.Panels.DebriefTargetSummary>(), 6, 2, 0)
        { Figures = new[] { new Hrot.UI.Common.Panels.DebriefFigureSummary("Enemy 1", false, "down", 4, 2, 2, 0.75f), new Hrot.UI.Common.Panels.DebriefFigureSummary("Civilian", true, "unhurt", 2, 0, 0) }, Kind = "engagement", OpenFigure = 2 };
    }

    /// <summary>⭐ U-3 — the <c>gizmo</c> cue: <c>path</c> is a debug layer (a <c>DebugTraceLayers</c> name or number) with an optional primitive shape, <c>count</c> is [op, n], <c>inReview</c> a bool; every malformed form is a named problem.
    /// 🔴 Red-proof (compiles): <c>GizmoCue.TryParse</c> accepting any layer name ⇒ the "no such layer" row goes red.</summary>
    [Fact]
    public void U3_TheGizmoCue_ParsesALayerAndAShapeAndACount_AndRefusesEveryMalformedForm()
    {
        var c = Parse("""{"runFor":10,"windowed":true,"do":[{"at":1,"ui":{"key":"B"}}],"expect":[{"name":"a","on":"gizmo","path":"TrainingAim.Sphere","count":["==",3],"inReview":true},{"name":"b","on":"gizmo","path":"34","count":[">=",1]}]}""", out var ok);
        Assert.True(ok.Count == 0, string.Join(" | ", ok));
        Assert.Equal(("TrainingAim.Sphere", true), (c.Expect[0].Cue.Path, c.Expect[0].Cue.InReview));
        Assert.True(Hrot.Editor.Director.GizmoCue.TryParse("TrainingAim.Sphere", out byte layer, out int shape) && layer == Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.TrainingAim && shape == (int)Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Sphere);
        Assert.True(Hrot.Editor.Director.GizmoCue.TryParse("34", out layer, out shape) && layer == 34 && shape == -1);
        Assert.True(Hrot.Editor.Director.GizmoCue.TryParse("TrainingAim.active", out layer, out shape) && layer == 34 && shape == Hrot.Editor.Director.GizmoCue.ActiveShape);
        Parse("""{"runFor":10,"expect":[{"name":"a","on":"gizmo","path":"NoSuchLayer","count":["==",1]},{"name":"b","on":"gizmo","path":"TrainingAim.Blob","count":["==",1]},{"name":"c","on":"gizmo","path":"TrainingAim"},{"name":"d","on":"gizmo","count":["==",1]},{"name":"e","on":"gizmo","path":"TrainingAim","count":["==",1],"inReview":"yes"},{"name":"f","on":"field","who":"X","path":"A.B","value":1,"inReview":true}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("a gizmo cue's path is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a gizmo cue needs count", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("inReview is true or false", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("inReview belongs to a gizmo cue", StringComparison.Ordinal));
        Assert.True(bad.Count(p => p.Contains("a gizmo cue's path is", StringComparison.Ordinal)) >= 3);   // NoSuchLayer, TrainingAim.Blob, and the missing path
    }

    /// <summary>⭐ R-4277 — the <c>audio</c> cue: <c>path</c> is a sound type id or a catalogue name, <c>source</c> model | synth, <c>count</c> [op, n]; it needs <c>windowed</c> and a <c>listener</c>; the verdict counts what the mixer's log holds by source.
    /// 🔴 Red-proof (compiles): <c>AudioCue.TryParse</c> accepting any name, or the source filter dropped from <c>SoundVerifyLog.Count</c> ⇒ a row goes red.</summary>
    [Fact]
    public void R4277_TheAudioCue_ParsesASoundAndASourceAndACount_RefusesEveryMalformedForm_AndCountsBySource()
    {
        var c = Parse("""{"runFor":10,"windowed":true,"listener":[1,2,3],"expect":[{"name":"a","on":"audio","path":"7313","source":"model","count":[">=",1]},{"name":"b","on":"audio","path":"shot large","count":["==",0]},{"name":"c","on":"audio","path":"Animal s5 l2","source":"synth","count":[">",2]}]}""", out var ok);
        Assert.True(ok.Count == 0, string.Join(" | ", ok));
        Assert.Equal(new System.Numerics.Vector3(1, 2, 3), c.Listener);
        Assert.True(Hrot.Editor.Director.AudioCue.TryParse("7313", out long t) && t == 7313);
        Assert.True(Hrot.Editor.Director.AudioCue.TryParse("shot large", out t) && t == TkbEntityTypes.Sound_ShotLarge);
        Assert.True(Hrot.Editor.Director.AudioCue.TryParse("Sound: crash", out t) && t == TkbEntityTypes.Sound_Crash);
        Assert.True(Hrot.Editor.Director.AudioCue.TryParse("Animal s5 l2", out t) && t == Hrot.Core.Tkb.AnimalSoundCatalog.TypeOf(5, 2));
        Assert.False(Hrot.Editor.Director.AudioCue.TryParse("no such sound", out _));
        Parse("""{"runFor":10,"expect":[{"name":"a","on":"audio","path":"no such sound","count":["==",1]},{"name":"b","on":"audio","path":"7313"},{"name":"c","on":"audio","path":"7313","source":"recorded","count":["==",1]}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("an audio cue's path is", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("an audio cue needs count", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("an audio cue's source is model or synth", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("\"windowed\": true", StringComparison.Ordinal));      // headless: no AudioLayer to hear
        Assert.Contains(bad, p => p.Contains("\"listener\"", StringComparison.Ordinal));
        // the log: a start counts by sound and by source
        Hrot.UI.Common.Audio.SoundVerifyLog.Begin(null);
        try
        {
            Hrot.UI.Common.Audio.SoundVerifyLog.Record(7313, model: true, loop: false, 1f);
            Hrot.UI.Common.Audio.SoundVerifyLog.Record(7313, model: true, loop: false, 1f);
            Hrot.UI.Common.Audio.SoundVerifyLog.Record(7313, model: false, loop: false, 1f);
            Hrot.UI.Common.Audio.SoundVerifyLog.Record(7355, model: false, loop: true, 1f);
            Assert.Equal(2, Hrot.UI.Common.Audio.SoundVerifyLog.Count(7313, "model"));
            Assert.Equal(1, Hrot.UI.Common.Audio.SoundVerifyLog.Count(7313, "synth"));
            Assert.Equal(3, Hrot.UI.Common.Audio.SoundVerifyLog.Count(7313, null));
            Assert.Equal(0, Hrot.UI.Common.Audio.SoundVerifyLog.Count(7311, null));
        }
        finally { Hrot.UI.Common.Audio.SoundVerifyLog.End(); }
        Assert.Equal(0, Hrot.UI.Common.Audio.SoundVerifyLog.Count(7313, null));   // off: nothing is kept
    }

    /// <summary>⭐ U-1c — the <c>mapClick</c> ui row: <c>{"at":[x,y(,z)],"button"?}</c> parses to the world point (and optional height) and the button; every malformed form is a named problem.
    /// 🔴 Red-proof (compiles): the point swapped (<c>WorldX</c> taken from <c>at[1]</c>) ⇒ the first row goes red.</summary>
    [Fact]
    public void U1c_AMapClickUiRow_ParsesAWorldPoint_AndRefusesEveryMalformedForm()
    {
        var c = Parse("""{"runFor":10,"windowed":true,"do":[{"at":1,"ui":{"mapClick":{"at":[-450.5,-80]}}},{"at":2,"ui":{"mapClick":{"at":[1,2,3],"button":"right"}}},{"at":3,"ui":{"mapView":"3d"}},{"at":4,"ui":{"mapView":{"lookAt":[0,-140],"distance":40,"pitchDeg":-50}}}],"expect":[{"name":"alive","on":"health","who":"Observer","atEnd":true}]}""", out var ok);
        Assert.True(ok.Count == 0, string.Join(" | ", ok));
        var a = c.Do[0].Ui!;
        Assert.Equal(("mapClick", -450.5f, -80f, (float?)null, "left"), (a.Kind, a.WorldX, a.WorldY, a.WorldZ, a.MapButton));
        var b = c.Do[1].Ui!;
        Assert.Equal((1f, 2f, (float?)3f, "right"), (b.WorldX, b.WorldY, b.WorldZ, b.MapButton));
        Assert.Equal(("mapView", "3d"), (c.Do[2].Ui!.Kind, c.Do[2].Ui!.Value));
        Assert.Equal(new MapViewPose(0f, -140f, 0f, 40f, -50f, null), c.Do[3].Ui!.Pose);   // north up (yaw null), the ground height 0
        Parse("""{"runFor":1,"windowed":true,"do":[{"at":1,"ui":{"mapView":"sideways"}},{"at":2,"ui":{"mapView":{"lookAt":[0],"distance":5}}},{"at":3,"ui":{"mapView":{"lookAt":[0,0],"distance":0}}},{"at":4,"ui":{"mapView":{"lookAt":[0,0],"distance":5,"zoom":2}}}]}""", out var badView);
        Assert.Equal(4, badView.Count(p => p.Contains("mapView", StringComparison.Ordinal)));   // three bad forms + the unknown key (the pose itself still parses)
        Assert.Contains(badView, p => p.Contains("mapView is 3d, 2d", StringComparison.Ordinal));
        Parse("""{"runFor":1,"windowed":true,"do":[{"at":1,"ui":{"mapClick":{"at":[1]}}},{"at":2,"ui":{"mapClick":{"at":[1,2,3,4]}}},{"at":3,"ui":{"mapClick":{"at":["a",2]}}},{"at":4,"ui":{"mapClick":{}}},{"at":5,"ui":{"mapClick":{"at":[1,2],"button":"middle"}}},{"at":6,"ui":{"mapClick":{"at":[1,2],"x":3}}},{"at":7,"ui":{"mapClick":{"at":[1,2]},"key":"B"}}]}""", out var bad);
        Assert.Equal(7, bad.Count(p => p.Contains("mapClick", StringComparison.Ordinal) || p.Contains("exactly one of", StringComparison.Ordinal)));
        Assert.Contains(bad, p => p.Contains("mapClick button is left or right", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("mapClick: unknown key 'x'", StringComparison.Ordinal));
        Parse("""{"runFor":1,"do":[{"at":1,"ui":{"mapClick":{"at":[1,2]}}}]}""", out var noWindow);
        Assert.Contains(noWindow, p => p.Contains("windowed", StringComparison.Ordinal));   // a mapClick drives the real UI too
    }

    /// <summary>⭐ CE-6585 (the tutorial walk, R-4434) — <c>POST /ui/input</c>'s <c>mapClick</c> / <c>mapView</c> body is parsed by the do-row's OWN parser (<see cref="ChecksJson.UiActionOf"/>): the same
    /// world point, height, button and pose, and the same named problems. 🔴 Red-proof (compiles): <c>UiActionOf</c>'s mapClick height dropped (<c>WorldZ = null</c>) ⇒ the first row goes red.</summary>
    [Fact]
    public void CE6585_APostUiInputMapBody_ParsesThroughTheDoRowGrammar()
    {
        var problems = new List<string>();
        var click = ChecksJson.UiActionOf(System.Text.Json.Nodes.JsonNode.Parse("""{"mapClick":{"at":[620,100,1.5],"button":"right"}}""")!, "body", problems)!;
        Assert.Equal(("mapClick", 620f, 100f, (float?)1.5f, "right"), (click.Kind, click.WorldX, click.WorldY, click.WorldZ, click.MapButton));
        var view = ChecksJson.UiActionOf(System.Text.Json.Nodes.JsonNode.Parse("""{"mapView":{"lookAt":[620,100],"distance":120,"pitchDeg":-45}}""")!, "body", problems)!;
        Assert.Equal(new MapViewPose(620f, 100f, 0f, 120f, -45f, null), view.Pose);
        Assert.Empty(problems);
        ChecksJson.UiActionOf(System.Text.Json.Nodes.JsonNode.Parse("""{"mapClick":{"at":[1]}}""")!, "body", problems);
        Assert.Contains(problems, p => p.StartsWith("body: ui: mapClick is", StringComparison.Ordinal));
    }

    /// <summary>⭐ CE-6585 — <c>mapDrag</c>'s world points: <c>[x, y]</c> (the ground) or <c>[x, y, z]</c>; any other shape is refused. 🔴 Red-proof (compiles): the z dropped (<c>Z = null</c> always) ⇒ the second row goes red.</summary>
    [Fact]
    public void CE6585_AMapDragPoint_IsTwoOrThreeWorldNumbers()
    {
        Assert.Equal((605f, 112.7f, (float?)null), Hrot.Editor.DebugApi.DebugApiService.WorldPoint(System.Text.Json.Nodes.JsonNode.Parse("[605, 112.7]")));
        Assert.Equal((605f, 108f, (float?)2f), Hrot.Editor.DebugApi.DebugApiService.WorldPoint(System.Text.Json.Nodes.JsonNode.Parse("[605, 108, 2]")));
        Assert.Null(Hrot.Editor.DebugApi.DebugApiService.WorldPoint(System.Text.Json.Nodes.JsonNode.Parse("[1]")));
        Assert.Null(Hrot.Editor.DebugApi.DebugApiService.WorldPoint(System.Text.Json.Nodes.JsonNode.Parse("[1, \"a\"]")));
        Assert.Null(Hrot.Editor.DebugApi.DebugApiService.WorldPoint(System.Text.Json.Nodes.JsonNode.Parse("{\"x\": 1}")));
    }

    /// <summary>⭐ A do-row lands N RENDERED frames after another row (<c>"after": "<row>", "frames": N</c>), on any action kind — a product review freezes the sim time, so no <c>at</c> can follow it. Parses with its two fields; every
    /// mistake is named; and the executor applies it on its frame whatever the sim time does (here the time never moves).
    /// 🔴 Red-proof (compiles): the frame count off by one (lands a frame early) ⇒ the "not yet" row goes red.</summary>
    [Fact]
    public void CE1996_AfterAndFrames_LandAFrameRelativeRow_OnAnyKind_AndNameEveryMistake()
    {
        var c = Parse("""{"runFor":10,"windowed":true,"do":[{"name":"a","at":1,"ui":{"imgui":"W/a"}},{"name":"b","after":"a","frames":3,"ui":{"imgui":"W/b"}},{"after":"b","frames":1,"training":{"giveUp":true}}],"expect":[{"name":"alive","on":"health","who":"Observer","atEnd":true}]}""", out var ok);
        Assert.True(ok.Count == 0, string.Join(" | ", ok));
        Assert.Equal((null, 0), (c.Do[0].AfterAction, c.Do[0].AfterFrames));
        Assert.Equal(("a", 3), (c.Do[1].AfterAction, c.Do[1].AfterFrames)); Assert.Equal(("b", 1), (c.Do[2].AfterAction, c.Do[2].AfterFrames));

        Parse("""{"runFor":10,"windowed":true,"do":[{"name":"a","at":1,"ui":{"imgui":"W/a"}},{"after":"a","ui":{"imgui":"W/b"}},{"frames":2,"ui":{"imgui":"W/b"}},{"at":3,"after":"a","frames":2,"ui":{"imgui":"W/b"}},{"after":"zzz","frames":2,"ui":{"imgui":"W/b"}},{"after":"a","frames":0,"ui":{"imgui":"W/b"}},{"atPausedFrame":2,"after":"a","frames":2,"control":{"press":"X"}}]}""", out var bad);
        Assert.Contains(bad, p => p.Contains("after without frames", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("frames without after", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("instead of at or atPausedFrame, not together", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("no earlier do-row", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("frames is a whole number of frames >= 1", StringComparison.Ordinal));
        Parse("""{"runFor":10,"windowed":true,"do":[{"after":"later","frames":1,"ui":{"imgui":"W/b"}},{"name":"later","at":1,"ui":{"imgui":"W/a"}}]}""", out var order);
        Assert.Contains(order, p => p.Contains("no earlier do-row", StringComparison.Ordinal));   // a row counts from an EARLIER one

        var w = new FakeWorld { HasWindow = true };
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(1);
        Assert.Single(w.Calls);
        v.Observe(1); v.Observe(1);                                              // the sim time stands still: two frames
        Assert.Single(w.Calls);                                                   // not yet
        v.Observe(1);
        Assert.Equal(2, w.Calls.Count); Assert.Equal("ui imgui W/b ", w.Calls[1].TrimEnd() + " ");   // the third frame after a
        Assert.Empty(v.ActionProblems);
        v.Observe(1);                                                             // and one frame after b: the training row lands (this host has no seats ⇒ it says so — proof it was applied)
        Assert.Contains(v.ActionProblems, p => p.Contains("training", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ CE-6513 (DESIGN_Scenario_Regression.md §22 RV-1) — a review shows the recording in world A, so the run's clock goes BACK (here 10.7 s live → 5 s for 3 frames → 11 s). While the review stands the verifier keeps the LIVE axis:
    /// a row <c>after</c> an anchor (the click at 10.5 s) whose cue is true ONLY inside the review passes (it was sampled there); a timed action <c>at</c> 10.8 s does not land on the review's frames (the clock is back at 5 s) and does
    /// once live; a frame-counted action (2 frames after the click) lands inside the review. 🔴 Red-proof (compiles): the hold removed ⇒ the review's samples are at 5 s, outside the row's window ⇒ red.
    /// </summary>
    [Fact]
    public void CE6513_AReview_KeepsTheLiveAxis_SoRowsAfterTheClickAreSampledInIt()
    {
        var c = Parse("""{"runFor":20,"windowed":true,"sampleEvery":0.25,"do":[{"name":"click","at":10.5,"ui":{"imgui":"W/click"}},{"name":"timed","at":10.8,"ui":{"imgui":"W/timed"}},{"name":"framed","after":"click","frames":2,"ui":{"imgui":"W/framed"}}],"expect":[{"name":"seen in the review","on":"field","who":"Villager","path":"Health.Current","op":"==","value":40,"after":"click"}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld { HasWindow = true }.Unit("Villager", 1, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(10); v.Observe(10);
        v.ApplyDue(10.5); v.Observe(10.5);                                    // the click lands (an anchor at 10.5)
        Assert.Single(w.Calls);
        v.ApplyDue(10.7); v.Observe(10.7);
        w.InReviewValue = true; w.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 40 } };
        for (int i = 0; i < 3; i++) { v.ApplyDue(5); v.Observe(5); }          // the review: world A's clock is back at 5 s
        Assert.DoesNotContain(w.Calls, x => x.Contains("W/timed", StringComparison.Ordinal));   // 10.8 does not land while the clock is at 5
        Assert.Contains(w.Calls, x => x.Contains("W/framed", StringComparison.Ordinal));        // the frame-counted one did
        w.InReviewValue = false; w.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100 } };
        v.ApplyDue(11); v.Observe(11);
        Assert.Contains(w.Calls, x => x.Contains("W/timed", StringComparison.Ordinal));          // live again: it lands
        var result = v.Finish(20, 0);
        Assert.True(result.Verdicts.Single().Ok, "the row was not sampled inside the review");
    }

    /// <summary>
    /// ⭐ CE-6513 RV-1 (the measured shape, task 36) — after the click at the live point (89.06) the shown clock jumps BACK to 56.5 for several frames while <c>InReview</c> is still FALSE, then the flag turns true with the clock at ~39.6 advancing; the axis
    /// held is the live point throughout, so the row after the click (true only once the review stands) is sampled and PASSES, the timed action does not land, the frame-counted one does. 🔴 Red-proof: the flag-keyed hold (task 35) ⇒ the lag frames
    /// capture 56.5 as the live axis ⇒ the row is sampled outside its window ⇒ red.
    /// </summary>
    [Fact]
    public void CE6513_TheAxisNeverGoesBack_EvenBeforeTheReviewFlagFlips()
    {
        var c = Parse("""{"runFor":200,"windowed":true,"sampleEvery":0.25,"do":[{"name":"click","at":89,"ui":{"imgui":"W/click"}},{"name":"timed","at":89.5,"ui":{"imgui":"W/timed"}},{"name":"framed","after":"click","frames":8,"ui":{"imgui":"W/framed"}}],"expect":[{"name":"seen in the review","on":"field","who":"Villager","path":"Health.Current","op":"==","value":40,"after":"click","before":"framed"}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld { HasWindow = true }.Unit("Villager", 1, 100, 0);
        var v = new ScenarioVerification(c, null, false, w, 0);
        v.ApplyDue(88.9); v.Observe(88.9);
        v.ApplyDue(89.0); v.Observe(89.0);                                       // the click lands at 89.0
        v.ApplyDue(89.062); v.Observe(89.062);                                   // the live point
        for (int i = 0; i < 3; i++) { v.ApplyDue(56.5); v.Observe(56.5); }       // the clock is back; the flag has NOT flipped yet
        w.InReviewValue = true; w.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 40 } };
        for (int i = 0; i < 4; i++) { v.ApplyDue(39.6 + i * 0.07); v.Observe(39.6 + i * 0.07); }   // the review stands, the replay clock advances
        Assert.DoesNotContain(w.Calls, x => x.Contains("W/timed", StringComparison.Ordinal));
        Assert.Contains(w.Calls, x => x.Contains("W/framed", StringComparison.Ordinal));
        w.InReviewValue = false; w.Comps[1] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100 } };
        v.ApplyDue(89.5); v.Observe(89.5);
        var result = v.Finish(200, 0);
        Assert.True(result.Verdicts.Single().Ok, "the row was not sampled inside the review");
    }

    private sealed class FakeWorld : IVerifyWorld
    {
        public IVerifyWorld? Paths { get; init; }   // ⭐ CE-5130 — the host's own path reader
        public bool TryGetPath(int id, List<Vector2> into, out float length) { length = 0f; return Paths?.TryGetPath(id, into, out length) ?? false; }
        public readonly Units U = new();
        public readonly Dictionary<long, JsonObject> Comps = new();
        public readonly JsonArray ShotRows = new();
        public readonly JsonArray BlastRows = new();
        public EntityRepository? World { get; set; }
        public EntityRepository? InputWorld { get => _input ?? World; set => _input = value; }   // ⭐ CE-4778 — default: the world
        private EntityRepository? _input;
        public IShotWorld Units => U;
        public string? BehaviourName(int hash) => null;
        public JsonObject? Components(int id) => Comps.TryGetValue(id, out var c) ? c : null;
        public IReadOnlyList<(int Id, string Name)> Named() => U.Ids.Select(kv => (kv.Value, kv.Key)).Concat(Extra).ToList();
        /// <summary>Units that share a name with another (the name index keeps only one).</summary>
        public readonly List<(int Id, string Name)> Extra = new();
        /// <summary>⭐ CE-13151 — the units of a type, named or not.</summary>
        public readonly Dictionary<long, List<int>> Types = new();
        public IReadOnlyList<int> OfType(long type) => Types.TryGetValue(type, out var ids) ? ids : new List<int>();
        public string? NameOfEntityIndex(int index) => U.Ids.FirstOrDefault(kv => kv.Value == index).Key;
        public JsonArray Shots() => (JsonArray)ShotRows.DeepClone();
        public JsonArray Blasts() => (JsonArray)BlastRows.DeepClone();
        public readonly JsonArray ReportRows = new();
        public JsonArray Reports() => (JsonArray)ReportRows.DeepClone();
        public string? SetComponent(int networkId, string component, JsonObject patch) => null;
        public readonly List<string> Calls = new();
        public string? Order(int networkId, JsonObject order) { Calls.Add($"order {networkId} {order.ToJsonString()}"); return null; }
        public string? ResumePlan(int networkId) { Calls.Add($"resume {networkId}"); return null; }
        public string? Report(int networkId, JsonObject body) { Calls.Add($"report {networkId} {body.ToJsonString()}"); return null; }
        public string? Door(string building, string door, Fdp.Toolkit.Terrain.DoorVerb verb) { Calls.Add($"door {building}/{door} {verb}"); return null; }
        public string? Beacon(int networkId, bool on) { Calls.Add($"beacon {networkId} {(on ? "On" : "Off")}"); return null; }
        // ⭐ CE-2504 — the instructor's malfunction request and the outcome log it is answered in
        public readonly Dictionary<Guid, (string Status, string Reason)> Outcomes = new();
        public readonly List<Guid> Requests = new();
        public (Guid? RequestId, string? Error) Malfunction(int networkId, JsonObject body)
        {
            Calls.Add($"malfunction {networkId} {body.ToJsonString()}");
            var id = Guid.NewGuid(); Requests.Add(id);
            return (id, null);
        }
        public (string Status, string Reason)? EditOutcome(Guid requestId) => Outcomes.TryGetValue(requestId, out var o) ? o : null;
        // ⭐ CE-1996 / TI-4 — a host with a window takes ui rows (recorded); without one, the interface's default refuses them
        public bool HasWindow;
        /// <summary>⭐ a review is up (the book reads no rows then).</summary>
        public bool InReviewValue; public bool InReview => InReviewValue;
        public string? Ui(UiAction ui, int? unit)
        {
            if (!HasWindow) return ((IVerifyWorld)new NoWindowWorld()).Ui(ui, unit);
            Calls.Add($"ui {ui.Kind} {ui.Value} {unit}");
            return null;
        }
        // ⭐ S1e-2 — a station the checks drive, a unit's memory structs, and the published HUD runs (texts per source network id)
        public FakeStation? St;
        public IVerifyStation? Station => St;
        public Hrot.Presentation.DebugApi.IClusterMasterControl? MasterControl;   // ⭐ CE-4767 — the cluster master an episode row goes through
        public Hrot.Presentation.DebugApi.IClusterMasterControl? Master => MasterControl;
        public Hrot.Training.Hosting.TrainingHost? TrainingHost;   // ⭐ CE-4723 — the run's training host (null: this host has none)
        public Hrot.Training.Hosting.TrainingHost? Training => TrainingHost;
        public readonly Dictionary<string, int> Men = new();
        public int? TraineeMan(string checkIn) => Men.TryGetValue(checkIn, out var m) ? m : null;
        public readonly Dictionary<(int, string), JsonObject> Memories = new();
        public JsonObject? Memory(int networkId, string type) => Memories.TryGetValue((networkId, type), out var m) ? m : null;
        public readonly Dictionary<long, List<string>> Huds = new();
        public int HudFeedKept;
        public void KeepHudFeed() => HudFeedKept++;
        public int HudRun(long source, List<string> texts)
        {
            if (!Huds.TryGetValue(source, out var t)) return 0;
            texts.AddRange(t);
            return t.Count;
        }

        // ⭐ CE-13290 — the RefKeys and the closed SUMO edges (null = no traffic)
        public readonly Dictionary<string, int> Keyed = new();
        public int? KeyedUnit(string key) => Keyed.TryGetValue(key, out var id) ? id : null;
        public List<string>? Closed;
        public IReadOnlyList<string>? ClosedEdges() => Closed;
        public readonly HashSet<string> Edges = new() { "e1", "e2" };
        public bool? TrafficEdge(string id) => Closed is null ? null : Edges.Contains(id);

        public readonly Dictionary<int, System.Numerics.Vector3> Now = new();
        public System.Numerics.Vector3? PositionNow(int id) => Now.TryGetValue(id, out var at) ? at : null;

        public FakeWorld Unit(string name, int id, double health, double x)
        {
            U.Ids[name] = id;
            Comps[id] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = health, ["Max"] = 100 },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonObject { ["X"] = x, ["Y"] = 0, ["Z"] = 0 } },
            };
            return this;
        }

        /// <summary>A shot row as <c>/combat/shots</c> writes it (newest first).</summary>
        public void Shot(long seq, double firedAt, int shooter, int? target, double penetration, long? hit = null)
            => ShotRows.Insert(0, new JsonObject
            {
                ["seq"] = seq, ["firedAt"] = firedAt, ["shooter"] = shooter, ["target"] = target, ["penetration"] = penetration,
                ["outcome"] = hit is null ? "Miss" : "Hit", ["hit"] = hit,
            });
    }

    /// <summary>⭐ U-4 — the rows (shots, blasts, reports) ACCUMULATE over the live run and a review restores PAST records: the book reads no rows while a review is up, so a round is never counted twice.
    /// 🔴 Red-proof: the <c>InReview</c> guard dropped from <c>ReadRows</c> ⇒ the in-review shot is counted ⇒ red.</summary>
    [Fact]
    public void Book_ReadsNoRowsWhileAReviewIsUp()
    {
        var checks = Parse("""{"runFor":10,"expect":[{"name":"two rounds","on":"shot","n":2}]}""", out var problems);
        Assert.Empty(problems);
        bool Holds(bool inReview)
        {
            var w = new FakeWorld();
            var book = new ConditionBook(checks, w, t0: 100.0);
            book.Observe(0.0);
            w.Shot(1, 101.0, 1, null, 5);
            book.Observe(1.5);                                   // live: one round read
            w.InReviewValue = inReview; w.Shot(2, 101.5, 1, null, 5);
            book.Observe(2.0);                                   // the second round: read live, NOT read in a review
            book.Finish(3);
            return book.Verdicts().Single().Ok;
        }
        Assert.True(Holds(false), "control: live, both rounds are read");
        Assert.False(Holds(true), "a row that appears while a review is up is not counted");
    }

    /// <summary>
    /// ⭐⭐ The windows: a shot holds at its FIRING time (the t0 offset taken off), filtered by its row and counted (n); an expectation whose
    /// window opens on a beat waits for it; a never is broken by the first matching row; a field cue counts its units (atLeast); atEnd reads
    /// the last sample. 🔴 Red-proof: drop the <c>after</c> check in Observe ⇒ "the second round after the first" holds at the first.
    /// </summary>
    [Fact]
    public void CE4042_TheBook_HoldsAtTheEventsTime_InItsWindow()
    {
        var checks = Parse("""
            { "runFor": 10, "anchors": {"first": {"on": "shot", "by": "Tank"}},
              "expect": [{"name": "an APFSDS round at the T-72", "on": "shot", "by": "Tank", "at": "T-72", "where": {"penetration": [">", 400]}},
                         {"name": "the second round after the first", "on": "shot", "by": "Tank", "after": "first+0.5"},
                         {"name": "never hits a friend", "never": {"on": "shot", "by": "Tank", "hit": "*Friend"}},
                         {"name": "two riflemen hurt", "on": "field", "who": "*Rifleman", "path": "Health.Current", "op": "<", "value": 50, "quantifier": "atLeast:2"},
                         {"name": "the tank ends alive", "on": "field", "who": "Tank", "path": "Health.Current", "op": ">", "value": 0, "atEnd": true}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Tank", 1, 100, 0).Unit("T-72", 2, 100, 0).Unit("Rifleman 1", 3, 100, 0).Unit("Rifleman 2", 4, 100, 0).Unit("Friend 1", 5, 100, 0);
        w.Shot(0, 99.0, 9, null, 5);                         // before the run: below the floor, never counted
        var book = new ConditionBook(checks, w, t0: 100.0);
        book.Observe(0.0);
        w.Shot(1, 101.25, 1, 3, 30);                         // HE at a rifleman
        w.Shot(2, 101.50, 1, 2, 600);                        // APFSDS at the T-72 — the event's own time, not the sample's
        book.Observe(1.75);
        Assert.Equal(1.25, book.Times["first"], 6);
        Assert.Equal(1.50, book.Times["an APFSDS round at the T-72"], 6);
        Assert.False(book.Times.ContainsKey("the second round after the first"), "1.50 is before first+0.5 = 1.75");
        w.Shot(3, 101.80, 1, 3, 30);
        w.Comps[3]["Health"]!["Current"] = 20;
        book.Observe(2.0);
        Assert.Equal(1.80, book.Times["the second round after the first"], 6);
        Assert.False(book.Times.ContainsKey("two riflemen hurt"), "one of two");
        w.Comps[4]["Health"]!["Current"] = 10;
        w.Shot(4, 102.10, 1, 3, 30, hit: 5);                 // a round strikes Friend 1
        book.Finish(2.5);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["two riflemen hurt"].Ok);
        Assert.Equal(2.5, v["two riflemen hurt"].Time!.Value, 6);
        Assert.False(v["never hits a friend"].Ok);
        Assert.Equal(2.10, v["never hits a friend"].Time!.Value, 6);
        Assert.True(v["the tank ends alive"].Ok);
    }

    /// <summary>
    /// ⭐ CE-3541 (Scenario Regression §11.6) — a <c>never</c> on a shot row is judged on the row's FINAL state: a round is logged when fired and completed IN PLACE (on a split the brain's
    /// record joins a round trip later). 📌 <c>mk-engage-record</c> on the split: figureRange null at the shot, 24.006 m in the same row at the end. A row that ENDS with the value still breaks it,
    /// at its own firedAt. 🔴 Red-proof: judge it per sample (drop the SettlesLate skip in Observe) ⇒ the first round breaks it at 1.25.
    /// </summary>
    [Fact]
    public void CE3541_ANeverOnAShotRow_JudgesTheRowsFinalState_NotItsStateInFlight()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [{"name": "every round carries a figureRange", "never": {"on": "shot", "by": "Tank", "where": {"figureRange": null}}},
                                       {"name": "never before 2 s", "never": {"on": "shot", "by": "Tank", "where": {"figureRange": null}}, "before": "2"}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("Tank", 1, 100, 0).Unit("Man", 2, 100, 0);
        var book = new ConditionBook(checks, w, t0: 100.0);
        book.Observe(0.0);
        w.Shot(1, 101.25, 1, 2, 30);                         // logged at the fire: no record joined yet
        ((JsonObject)w.ShotRows[0]!)["figureRange"] = null;
        book.Observe(1.5);
        ((JsonObject)w.ShotRows[0]!)["figureRange"] = 24.006; // the record arrives: the same row, completed in place
        book.Observe(1.75);
        w.Shot(2, 102.5, 1, 2, 30);                          // a round whose row ENDS without one
        ((JsonObject)w.ShotRows[0]!)["figureRange"] = null;
        book.Finish(3.0);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.False(v["every round carries a figureRange"].Ok);
        Assert.Equal(2.5, v["every round carries a figureRange"].Time!.Value, 6);
        Assert.True(v["never before 2 s"].Ok, "the round at 1.25 ended with its figureRange; the one at 2.5 is outside the window");
    }

    /// <summary>
    /// ⭐ A name matches EVERY unit that carries it — 📌 <c>test-fire</c>'s two "M2 Bradley IFV": the round strikes the SECOND one, which a
    /// one-id-per-name index does not know. 🔒 Red-proof: resolve exact names through <c>Units.Resolve</c> ⇒ the hit is never seen.
    /// </summary>
    [Fact]
    public void CE4042_AName_MatchesEveryUnitThatCarriesIt()
    {
        var checks = Parse("""{ "runFor": 10, "expect": [{"name": "a Bradley is struck", "on": "shot", "hit": "M2 Bradley IFV"}, {"name": "both Bradleys alive", "on": "field", "who": "M2 Bradley IFV", "path": "Health.Current", "op": ">", "value": 0, "quantifier": "all", "atEnd": true}] }""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("M2 Bradley IFV", 1, 100, 0);
        w.Extra.Add((2, "M2 Bradley IFV"));
        w.Comps[2] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 70 } };
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0);
        w.Shot(0, 3.0, 1, 2, 30, hit: 2);
        book.Finish(10);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.Equal(3.0, v["a Bradley is struck"].Time!.Value, 6);
        Assert.True(v["both Bradleys alive"].Ok);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4624</c> (Minefields MR-19, R-4277) — the <c>knowledge</c> cue reads what a SIDE knows of a named minefield, as the side's own readers do
    /// (<c>PlaceKnowledgeTable</c>): <c>Marked</c> holds for the side that knows it (here: known at start) and not for another; a cell state counts the
    /// field's grid cells the side knows in it (default <c>&gt;= 1</c>). The grammar names a knowledge cue with no side or an unknown state.
    /// 🔴 Red-proof: read the knowledge of side 0 for every cue ⇒ Friend's rows fail.
    /// </summary>
    [Fact]
    public void CE4624_TheKnowledgeCue_ReadsWhatASideKnowsOfAField()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "Friend knows the field", "on": "knowledge", "who": "Field A", "side": "Friend", "is": "Marked"},
                {"name": "Hostile knows the field", "on": "knowledge", "who": "Field A", "side": "Hostile", "is": "Marked"},
                {"name": "Friend knows every cell mined", "on": "knowledge", "who": "Field A", "side": "Friend", "is": "KnownMined", "op": "==", "value": 16},
                {"name": "Friend suspects a cell", "on": "knowledge", "who": "Field A", "side": "Friend", "is": "Suspected"},
                {"name": "Hostile knows nothing", "on": "knowledge", "who": "Field A", "side": "Hostile", "is": "Unknown", "op": "==", "value": 16}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.Minefield>(); world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldKnowledge>();
        world.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
        var field = world.CreateEntity();
        world.AddComponent(field, new SimTransform { Position = new Vector3(500f, 200f, 0f), Rotation = Quaternion.Identity });
        world.AddComponent(field, new Fdp.Toolkit.Terrain.Minefield { Type = Fdp.Toolkit.Terrain.MineType.AntiPersonnel, SpacingM = 4f, KnownAtStartSides = 1 << (int)ForceId.Friend });
        world.AddComponent(field, new NetworkIdentity { Value = 77 });
        world.SetManagedComponent(field, new Hrot.Map.Common.Components.EditablePolyline   // 40 × 40 m ⇒ a 4 × 4 grid of 10 m cells
        {
            Points = new[] { new Vector2(0f, 0f), new Vector2(40f, 0f), new Vector2(40f, 40f), new Vector2(0f, 40f) },
        });
        var w = new FakeWorld { World = world };
        w.U.Ids["Field A"] = 77;
        var book = new ConditionBook(checks, w, 0);
        book.Finish(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["Friend knows the field"].Ok);
        Assert.False(v["Hostile knows the field"].Ok);
        Assert.True(v["Friend knows every cell mined"].Ok);
        Assert.False(v["Friend suspects a cell"].Ok);
        Assert.True(v["Hostile knows nothing"].Ok);

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "knowledge", "who": "Field A", "is": "Mined"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("needs side", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("is is one of", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2443</c> (Minefields MF-10) — <c>is: "Lane"</c>: the COUNT of cleared lanes the side holds on the field (its lane records; default <c>&gt;= 1</c>) —
    /// a marked field reads every cell known-mined, so the lane is in the side's knowledge as a lane record, never as cell levels.
    /// 🔴 Red-proof: count every side's lanes ⇒ "Hostile holds no lane" fails.
    /// </summary>
    [Fact]
    public void CE2443_TheKnowledgeCue_Lane_CountsTheSidesClearedLanes()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "Friend holds a lane", "on": "knowledge", "who": "Field A", "side": "Friend", "is": "Lane"},
                {"name": "Friend holds one lane", "on": "knowledge", "who": "Field A", "side": "Friend", "is": "Lane", "op": "==", "value": 1},
                {"name": "Hostile holds no lane", "on": "knowledge", "who": "Field A", "side": "Hostile", "is": "Lane", "op": "==", "value": 0}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.Minefield>(); world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldKnowledge>(); world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldLanes>();
        world.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
        var guid = Guid.NewGuid();
        var field = world.CreateEntity();
        world.AddComponent(field, new SimTransform { Position = new Vector3(500f, 200f, 0f), Rotation = Quaternion.Identity });
        world.AddComponent(field, new Fdp.Toolkit.Terrain.Minefield { Type = Fdp.Toolkit.Terrain.MineType.AntiPersonnel, SpacingM = 4f });
        world.AddComponent(field, new NetworkIdentity { Value = 77 });
        world.AddComponent(field, new Fdp.Toolkit.Scenario.EntityGuid(guid));
        world.SetManagedComponent(field, new Hrot.Map.Common.Components.EditablePolyline
        {
            Points = new[] { new Vector2(0f, 0f), new Vector2(40f, 0f), new Vector2(40f, 40f), new Vector2(0f, 40f) },
        });
        var lanes = new Fdp.Toolkit.Terrain.MinefieldLanes { Field = guid };
        Assert.True(lanes.TryAdd(new Fdp.Toolkit.Terrain.LaneItem(guid, new Vector2(490f, 220f), new Vector2(550f, 220f), 4.5f, (byte)((int)ForceId.Friend + 1))));
        world.AddComponent(world.CreateEntity(), lanes);
        var w = new FakeWorld { World = world };
        w.U.Ids["Field A"] = 77;
        var book = new ConditionBook(checks, w, 0);
        book.Finish(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["Friend holds a lane"].Ok);
        Assert.True(v["Friend holds one lane"].Ok);
        Assert.True(v["Hostile holds no lane"].Ok);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5033</c> (glass windows, docs/DESIGN_Glass_Windows.md §7) — the <c>window</c> cue reads a building's glazed window as every reader of the world does
    /// (<c>DoorStates.Windows</c>): the one nearest a point (or any of the building's) is <c>intact</c>, <c>cracked</c> (at least <c>n</c> hits) or <c>broken</c>.
    /// The grammar names a window cue with no building or an unknown state. 🔴 Red-proof: judge "broken" by <c>Hits &gt;= 1</c> ⇒ the cracked window reads broken.
    /// </summary>
    [Fact]
    public void CE5033_TheWindowCue_ReadsAPanesState()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "the west window is cracked twice", "on": "window", "building": "range/H", "point": [22.6, 20], "within": 1, "is": "cracked", "n": 2},
                {"name": "the west window is broken", "on": "window", "building": "range/H", "point": [22.6, 20], "within": 1, "is": "broken"},
                {"name": "the east window is broken", "on": "window", "building": "range/H", "point": [27.6, 20], "within": 1, "is": "broken"},
                {"name": "some window of H is broken", "on": "window", "building": "range/H", "is": "broken"},
                {"name": "the east window is intact", "on": "window", "building": "range/H", "point": [27.6, 20], "within": 1, "is": "intact"}] }
            """, out var problems);
        Assert.Empty(problems);
        var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "kind": "building", "label": "H",
                "building": { "footprint": [[0,0],[10,0],[10,8],[0,8]], "storeys": [ { "height": 3, "walls": [
                  { "from": [0,0], "to": [10,0], "thickness": 0.3, "openings": [ { "kind": "window", "at": 2, "width": 1.2 }, { "kind": "window", "at": 7, "width": 1.2 } ] },
                  { "from": [10,0], "to": [10,8] }, { "from": [10,8], "to": [0,8] }, { "from": [0,8], "to": [0,0] } ] } ] } },
              "geometry": { "type": "Point", "coordinates": [20, 20] } } ] }
            """, "range");
        var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Terrain.WindowDamage>();
        world.SetSingletonManaged(terrain);
        var (panel, west) = terrain.Panes[0];
        var d = new Fdp.Toolkit.Terrain.WindowDamage { Building = 0 };
        Fdp.Toolkit.Terrain.WindowDamages.Hit(ref d, panel, west, 0.5f, 0.5f);
        Fdp.Toolkit.Terrain.WindowDamages.Hit(ref d, panel, west, 0.2f, 0.2f);
        Fdp.Toolkit.Terrain.WindowDamages.Break(ref d, terrain.Panes[1].Panel, terrain.Panes[1].Opening);
        world.AddComponent(world.CreateEntity(), d);
        var book = new ConditionBook(checks, new FakeWorld { World = world }, 0);
        book.Finish(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["the west window is cracked twice"].Ok);
        Assert.False(v["the west window is broken"].Ok);
        Assert.True(v["the east window is broken"].Ok);
        Assert.True(v["some window of H is broken"].Ok);
        Assert.False(v["the east window is intact"].Ok);

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "window", "is": "shattered"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("needs building", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("is is one of", StringComparison.Ordinal));
    }

    /// <summary>⭐ <c>CE-13446</c> (pl-rush-hour ①) — <c>exists</c> with <c>ever</c> counts every distinct entity the name has matched since the start, gone or not (trips whose
    /// cars left the world); without it only the live ones. <c>ever</c> on another cue is refused. 🔴 Red-proof: the seen set ignored ⇒ the live count (1) ⇒ red.</summary>
    [Fact]
    public void CE13446_ExistsEver_CountsEveryOneSinceTheStart()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "three cars have been out", "on": "exists", "who": "*Household car", "ever": true, "quantifier": "atLeast:3", "atEnd": true},
                {"name": "never three at once", "never": {"on": "exists", "who": "*Household car", "quantifier": "atLeast:3"}}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld { World = new EntityRepository() };
        using var _w = w.World;
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 8; t++)
        {
            w.U.Ids.Clear(); w.Comps.Clear();
            int car = t < 3 ? 1 : t < 6 ? 2 : 3;   // one car at a time: each leaves the world before the next is made
            w.U.Ids["Household car 9." + car] = 100 + car;
            w.Comps[100 + car] = new JsonObject();
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["three cars have been out"].Ok);
        Assert.True(v["never three at once"].Ok);
        Parse("""{ "runFor": 10, "expect": [{"name": "a", "on": "still", "who": "Tank", "m": 1, "for": 1, "ever": true}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("ever belongs to an exists cue"));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13113</c> (Water &amp; Boats §10.6a rows 1 / 5 / 7) — <c>exists</c> counts the live entities a name matches (a boat with no health counts; a dead man
    /// does not), and under <c>never</c> says "gone"; <c>land</c> reads each live unit's position against the terrain's water (dry / water). The grammar names a
    /// land cue with no state and an exists / land cue with no who. 🔴 Red-proof: <c>LandHolds</c> ignoring the water ⇒ the wading man reads dry ⇒ red.
    /// </summary>
    [Fact]
    public void CE13113_ExistsCountsAndLandReadsTheWater()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "two craft exist", "on": "exists", "who": "*W1 LCM", "quantifier": "atLeast:2"},
                {"name": "three craft exist", "on": "exists", "who": "*W1 LCM", "quantifier": "atLeast:3"},
                {"name": "no speedboat ever", "never": {"on": "exists", "who": "*Speedboat"}},
                {"name": "the squad is all ashore", "on": "land", "who": "*Alpha 1 ", "is": "dry", "quantifier": "all"},
                {"name": "someone of the squad is in the water", "on": "land", "who": "*Alpha 1 ", "is": "water"},
                {"name": "two of the squad are on dry ground", "on": "land", "who": "*Alpha 1 ", "is": "dry", "quantifier": "atLeast:2"}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        var sea = new Fdp.Toolkit.Terrain.TerrainSurface
        {
            Type = Fdp.Toolkit.Terrain.TerrainSurfaceType.Water,
            Polygon = new[] { new System.Numerics.Vector2(-100, 0), new System.Numerics.Vector2(100, 0), new System.Numerics.Vector2(100, -100), new System.Numerics.Vector2(-100, -100) },
            Min = new System.Numerics.Vector2(-100, -100), Max = new System.Numerics.Vector2(100, 0),
        };
        world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Surfaces = new[] { sea } });
        var w = new FakeWorld { World = world };
        void Unit(string name, int id, double? hp, double y)
        {
            w.U.Ids[name] = id;
            var o = new JsonObject { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, y, 0) } };
            if (hp is { } h) o["Health"] = new JsonObject { ["Current"] = h, ["Max"] = 100 };
            w.Comps[id] = o;
        }
        Unit("LHD W1 LCM 1", 1, null, -20);         // afloat, no health: exists
        Unit("LHD W1 LCM 2", 2, null, -1);          // beached at the waterline
        Unit("Alpha 1 Rifleman 1", 3, 100, 5);      // ashore
        Unit("Alpha 1 Rifleman 2", 4, 100, 12);     // ashore
        Unit("Alpha 1 Grenadier 1", 5, 100, -3);    // still wading
        Unit("Alpha 1 Rifleman 3", 6, 0, -40);      // dead in the water: counts for nothing
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(10);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["two craft exist"].Ok);
        Assert.False(v["three craft exist"].Ok);
        Assert.True(v["no speedboat ever"].Ok);
        Assert.False(v["the squad is all ashore"].Ok);              // the grenadier wades
        Assert.True(v["someone of the squad is in the water"].Ok);
        Assert.True(v["two of the squad are on dry ground"].Ok);

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "land", "who": "A"}, {"name": "y", "on": "exists"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a land cue's is is one of", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("an exists cue needs who", StringComparison.Ordinal));
    }

    /// <summary>⭐ <c>CE-13490</c> — <c>inhull</c>: a man on his feet in the middle of a car; beside it, or in a seat of it, he is not. 🔴 Red-proof: the seat not read ⇒ the seated one counts.</summary>
    [Theory]
    [InlineData(0.3, 0.2, false, true)]
    [InlineData(0.3, 0.2, true, false)]    // he sits in it
    [InlineData(0.3, 1.4, false, false)]   // beside its door
    public void CE13490_InHull_AManStandingInACar(double x, double y, bool seated, bool inside)
    {
        var checks = Parse("""{ "runFor": 10, "expect": [ {"name": "in", "on": "inhull", "who": "*Officer", "m": 0.2} ] }""", out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<CarKinem.Core.VehicleParams>(); world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var w = new FakeWorld { World = world };
        Entity Unit(string name, int id, System.Numerics.Vector3 at)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });
            world.AddComponent(e, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 } };
            return e;
        }
        var car = Unit("Police car", 11, default);
        world.AddComponent(car, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.PersonalCar, Length = 5f, Width = 2f });
        var man = Unit("Officer", 12, new System.Numerics.Vector3((float)x, (float)y, 0f));
        if (seated) world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = car });
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1); book.Finish(10);
        Assert.Equal(inside, book.Verdicts().Single().Ok);
    }

    /// <summary>⭐⭐ <c>CE-18128</c> — <c>touch</c>: two vehicles, 5 × 2 m, one across the other's nose. Overlapping by half a metre ⇒ they touch; side by side with a hand's breadth between ⇒ not, a third one far off
    /// counts for nothing. 🔴 Red-proof: <c>TouchHolds</c> with the hulls unturned (heading ignored) ⇒ the row 4 m ahead.</summary>
    [Theory]
    [InlineData(4.0, 90, true)]     // its centre 3 m ahead, turned across: half a metre into the nose
    [InlineData(5.0, 90, false)]    // 4 m ahead, turned across: half a metre clear (unturned they would overlap)
    [InlineData(2.1, 0, false)]     // side by side, 10 cm apart
    [InlineData(1.6, 0, true)]      // side by side, 40 cm into each other
    public void CE18128_Touch_TwoHullsInsideEachOther(double off, double yawDeg, bool touches)
    {
        var checks = Parse("""{ "runFor": 10, "expect": [ {"name": "they touch", "on": "touch", "who": "* strike ", "m": 0.2} ] }""", out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<CarKinem.Core.VehicleParams>(); world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var w = new FakeWorld { World = world };
        void Car(string name, int id, System.Numerics.Vector3 at, double yaw)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });
            world.AddComponent(e, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, (float)(yaw * Math.PI / 180)) });
            world.AddComponent(e, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.PersonalCar, Length = 5f, Width = 2f });
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 }, ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(at.X, at.Y, 0) } };
        }
        Car("Hospital strike 1 #1", 11, default, 0);
        Car("Hospital strike 2 #1", 12, yawDeg == 0 ? new System.Numerics.Vector3(0f, (float)off, 0f) : new System.Numerics.Vector3((float)off - 1f, 0f, 0f), yawDeg);
        Car("Fire strike 1 #1", 13, new System.Numerics.Vector3(50f, 0f, 0f), 0);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1); book.Finish(10);
        Assert.Equal(touches, book.Verdicts().Single().Ok);
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "touch", "who": "* strike "}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a touch cue needs m", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4672</c> (the street fight, R-4277) — <c>cover</c> reads the terrain's cover database (the world's <c>ICoverProvider</c>): a live man within <c>m</c> of a cover point
    /// is <c>in</c>, one with none is <c>open</c>, counted by the quantifier; a dead one counts for neither. <c>bunched</c> holds when every live man of the group stands within
    /// <c>m</c> of their centre. <c>dead</c> on a field cue judges only the dead the name matches. The grammar names a cover cue with no state or no m.
    /// 🔴 Red-proof: <c>BunchedHolds</c> ignoring the dead ⇒ the dead man far away still counts ⇒ the bunched squad reads spread ⇒ red.
    /// </summary>
    [Fact]
    public void CE4672_CoverBunchedAndDead()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "someone of the squad is in cover", "on": "cover", "who": "*Sq ", "is": "in", "m": 2},
                {"name": "the whole squad is in cover", "on": "cover", "who": "*Sq ", "is": "in", "m": 2, "quantifier": "all"},
                {"name": "two of the squad stand in the open", "on": "cover", "who": "*Sq ", "is": "open", "m": 2, "quantifier": "atLeast:2"},
                {"name": "the squad is bunched", "on": "bunched", "who": "*Sq ", "m": 2},
                {"name": "a dead man still runs a behaviour", "on": "field", "who": "*Sq ", "dead": true, "path": "BehaviorState.ActiveBehaviorHash", "op": "!=", "value": 0},
                {"name": "a dead man runs nothing", "never": {"on": "field", "who": "*Sq ", "dead": true, "path": "BehaviorState.ActiveBehaviorHash", "op": "==", "value": 0}}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
            { new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 10, PositionY = 0, PositionZ = 0, DirectionX = 1, Quality = 1 } }));
        var w = new FakeWorld { World = world };
        void Man(string name, int id, double hp, double x, int behaviour)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) },
                ["BehaviorState"] = new JsonObject { ["ActiveBehaviorHash"] = behaviour },
            };
        }
        Man("Sq Leader", 1, 100, 10.5, 7);     // by the cover point
        Man("Sq Rifleman 1", 2, 100, 12.5, 7); // 2.5 m off it: in the open
        Man("Sq Rifleman 2", 3, 100, 13.0, 7); // in the open
        Man("Sq Rifleman 3", 4, 0, 60, 9);     // dead, far away, still "running" a behaviour
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(10);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["someone of the squad is in cover"].Ok);
        Assert.False(v["the whole squad is in cover"].Ok);
        Assert.True(v["two of the squad stand in the open"].Ok);
        Assert.True(v["the squad is bunched"].Ok);                 // the three live men within 2 m of their centre (11.3): the dead one is not counted
        Assert.True(v["a dead man still runs a behaviour"].Ok);
        Assert.True(v["a dead man runs nothing"].Ok);               // no dead man has hash 0 ⇒ the never row holds

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "cover", "who": "A"}, {"name": "y", "on": "bunched", "who": "*Sq "}, {"name": "z", "on": "near", "who": "A", "point": [0,0], "dead": true}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("cover cue's is is one of", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a cover cue needs m", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("a bunched cue needs m", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("dead belongs to a field cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-8316</c> — <c>upright</c> on a cover cue: a man lying PRONE counts as using the ground, never as standing in the open — two men in the open, one
    /// of them prone: "all in the open" holds without it and fails with it. 🔴 Red-proof: ignore <c>upright</c> ⇒ the upright row holds ⇒ red.
    /// </summary>
    [Fact]
    public void CE8316_Upright_AProneManIsNotStandingInTheOpen()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "the squad is all in the open", "on": "cover", "who": "*Sq ", "is": "open", "m": 2, "quantifier": "all"},
                {"name": "the squad all STANDS in the open", "on": "cover", "who": "*Sq ", "is": "open", "m": 2, "quantifier": "all", "upright": true}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
            { new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 100, PositionY = 0, PositionZ = 0, DirectionX = 1, Quality = 1 } }));
        var w = new FakeWorld { World = world };
        void Man(string name, int id, double x, string stance)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) },
                ["StanceStatus"] = new JsonObject { ["CurrentStance"] = stance },
            };
        }
        Man("Sq Leader", 1, 10, "Prone");      // suppressing, lying down in the open
        Man("Sq Rifleman 1", 2, 14, "Crouched"); // bounding
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        book.Finish(10);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["the squad is all in the open"].Ok);
        Assert.False(v["the squad all STANDS in the open"].Ok);
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "near", "who": "A", "point": [0,0], "upright": true}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("upright belongs to a cover or exposed cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2455</c> (the urban fight suite, R-4277) — <c>still</c>, <c>for</c> and <c>fighting</c>: a man who stays within 1 m for 20 s holds "still for 15 s";
    /// one who keeps moving never does; a DOWNED man lying still is not counted with <c>fighting</c> (📌 the stair "stand-off" of 2026-11-20 was a dead man);
    /// <c>for</c> on <c>cover</c> counts a man only after HE has been in the open that long — a one-sample break starts his time again.
    /// 🔴 Red-proofs: <c>Lasted</c> ignoring <c>For</c> ⇒ the walker's "still" and the broken "open 10 s" hold ⇒ red; <c>InTheFight</c> always true ⇒ the downed man counts ⇒ red.
    /// </summary>
    private const string CourseRow = "\"episode\": {\"start\": {\"name\": \"c1\", \"course\": \"test/tr-episode-course\", \"at\": \"@Start\", \"args\": {\"n\": 2}}}";

    /// <summary>⭐ CE-4767 (§18 ED-2 / ED-3) — the episode do-row's grammar and the episode(&lt;name&gt;) cue's paths.</summary>
    [Fact]
    public void Episode_Parses()
    {
        var ok = Parse("{ \"runFor\": 10, \"do\": [{\"name\": \"go\", \"at\": 1, " + CourseRow + "}, {\"name\": \"scn\", \"at\": 2, \"episode\": {\"start\": {\"name\": \"s1\", \"scenario\": \"tests/x\"}}}, "
            + "{\"name\": \"end\", \"at\": 3, \"episode\": {\"stop\": {\"name\": \"c1\", \"keep\": true}}}], \"expect\": ["
            + "{\"name\": \"p\", \"on\": \"training\", \"path\": \"episode(c1).phase\", \"op\": \"==\", \"value\": \"Ended\", \"after\": \"end\"}, {\"name\": \"s\", \"on\": \"training\", \"path\": \"episode(c1).root.state\", \"value\": \"Achieved\"}, "
            + "{\"name\": \"sc\", \"on\": \"training\", \"path\": \"episode(c1).root.score\", \"op\": \">=\", \"value\": 0.5}, {\"name\": \"n\", \"on\": \"training\", \"path\": \"episode(c1).entities\", \"value\": 0}] }", out var problems);
        Assert.Empty(problems);
        Assert.Equal(3, ok.Do.Count);
        Assert.Equal(("start", "c1", "test/tr-episode-course", "@Start", "{\"n\":2}"), (ok.Do[0].Episode!.Kind, ok.Do[0].Episode!.EpisodeName, ok.Do[0].Episode!.Course, ok.Do[0].Episode!.At, ok.Do[0].Episode!.ArgsJson));
        Assert.Equal("tests/x", ok.Do[1].Episode!.ScenarioId);
        Assert.True(ok.Do[2].Episode!.Keep);
        Parse("{ \"runFor\": 10, \"do\": [{\"at\": 1, \"episode\": {\"start\": {\"name\": \"a\", \"course\": \"m\"}}}, {\"at\": 1, \"episode\": {\"start\": {\"name\": \"b\", \"course\": \"m\", \"scenario\": \"s\", \"at\": \"@P\"}}}, "
              + "{\"at\": 1, \"episode\": {\"stop\": {\"keep\": true}}}, {\"at\": 1, \"episode\": {\"start\": {\"name\": \"c\"}}}, {\"at\": 1, \"episode\": {\"pause\": {}}}], \"expect\": [{\"name\": \"x\", \"on\": \"training\", \"path\": \"episode(c1).nope\", \"value\": 1}] }", out var bad);
        Assert.Contains(bad, p => p.Contains("needs at (the RefKey"));
        Assert.Contains(bad, p => p.Contains("a course OR a scenario"));
        Assert.Contains(bad, p => p.Contains("an episode row needs a name"));
        Assert.Contains(bad, p => p.Contains("episode is {start:"));
        Assert.Contains(bad, p => p.Contains("training cue's path"));
    }

    /// <summary>⭐ CE-4767 (§18 ED-1 / ED-2 / ED-4) — a start / stop row publishes ONE ManageEpisodeIntent through the master (the spec: course, place, args / keep; the id derived from the scenario and the name); a stop of an unknown name and a second start are named problems.</summary>
    [Fact]
    public void ManageEpisode_PublishesTheIntent()
    {
        var checks = Parse("{ \"runFor\": 10, \"do\": [{\"name\": \"go\", \"at\": 1, " + CourseRow + "}, {\"at\": 2, \"episode\": {\"start\": {\"name\": \"c1\", \"course\": \"m\", \"at\": \"@P\"}}}, "
            + "{\"at\": 3, \"episode\": {\"stop\": {\"name\": \"nope\"}}}, {\"name\": \"end\", \"at\": 4, \"episode\": {\"stop\": {\"name\": \"c1\", \"keep\": true}}}], \"expect\": [{\"name\": \"a\", \"on\": \"training\", \"path\": \"episode(c1).entities\", \"value\": 0}] }", out var problems);
        Assert.Empty(problems);
        var master = new Hrot.Editor.Tests.DebugApi.RecordingMasterControl();
        var w = new FakeWorld { MasterControl = master };
        var v = new ScenarioVerification(checks, null, false, w, 0);
        for (int t = 0; t <= 4; t++) { v.ApplyDue(t); v.Observe(t); }
        Assert.Equal(2, master.Sent.Count);
        var start = (Fdp.Toolkit.Orchestration.ManageEpisodeIntent)master.Sent[0];
        var stop = (Fdp.Toolkit.Orchestration.ManageEpisodeIntent)master.Sent[1];
        Assert.True(start.Spec.IsStart);
        Assert.Equal(("test/tr-episode-course", "@Start", "{\"n\":2}"), (start.Spec.Course, start.Spec.At, start.Spec.ArgsJson));
        Assert.Equal(EpisodeAction.EpisodeIdOf(checks.Scenario, "c1"), (Guid)start.Spec.EpisodeId);
        Assert.False(stop.Spec.IsStart);
        Assert.True(stop.Spec.Keep);
        Assert.Equal(start.Spec.EpisodeId, stop.Spec.EpisodeId);
        Assert.Contains(v.ActionProblems, p => p.Contains("already running"));
        Assert.Contains(v.ActionProblems, p => p.Contains("no running episode of that name"));
        // no master (a cluster-tier host) ⇒ the row says so
        var none = new ScenarioVerification(checks, null, false, new FakeWorld(), 0);
        none.ApplyDue(1);
        Assert.Contains(none.ActionProblems, p => p.Contains("no cluster master"));
    }

    /// <summary>⭐ CE-4767 (§18 ED-2) — the id is a pure function of the scenario and the name: the same in a re-run, different for another name or scenario, never empty.</summary>
    [Fact]
    public void EpisodeId_IsStableForAName()
    {
        var a = EpisodeAction.EpisodeIdOf("tests/s", "c1");
        Assert.Equal(a, EpisodeAction.EpisodeIdOf("tests/s", "c1"));
        Assert.NotEqual(a, EpisodeAction.EpisodeIdOf("tests/s", "c2"));
        Assert.NotEqual(a, EpisodeAction.EpisodeIdOf("tests/t", "c1"));
        Assert.NotEqual(Guid.Empty, a);
    }

    /// <summary>⭐ CE-4777 (§19) — the control row's <c>handles</c>: each −1…1, <c>null</c> gives the look back, and it counts as the row's one action.</summary>
    [Fact]
    public void Control_Handles_Parses()
    {
        var ok = Parse("""
            { "runFor": 10, "do": [
              {"name": "h", "at": 1, "control": {"station": 3, "handles": {"traverse": 1, "elevation": -0.5}, "for": 2}},
              {"name": "t", "at": 2, "control": {"handles": {"traverse": 0.25}}},
              {"name": "off", "at": 3, "control": {"handles": null}}], "expect": [{"name": "x", "on": "near", "who": "A", "point": [0, 0], "within": 5}] }
            """, out var problems);
        Assert.Empty(problems);
        Assert.Equal((1f, -0.5f), ok.Do[0].Station!.Handles!.Value);
        Assert.Equal(2d, ok.Do[0].Station!.For);
        Assert.Equal((0.25f, 0f), ok.Do[1].Station!.Handles!.Value);
        Assert.True(ok.Do[2].Station!.HandlesSet && ok.Do[2].Station!.Handles is null);
        Parse("""
            { "runFor": 10, "do": [
              {"at": 1, "control": {"handles": {"traverse": 2}}}, {"at": 1, "control": {"handles": {"yaw": 1}}}, {"at": 1, "control": {"handles": 5}}, {"at": 1, "control": {"for": 1}}] }
            """, out var bad);
        Assert.Equal(4, bad.Count(p => p.Contains("handles") || p.Contains("control needs")));
    }

    private static double s_handlesNow;

    private static (EntityRepository W, Entity Carrier, Entity Device, ScriptedStation S) HandlesCabin()
    {
        var (w, _, laser) = BodylessCabin();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
        w.AddComponent(laser, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        w.AddComponent(laser, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity });
        var s = new ScriptedStation(() => w, _ => "no possess here", ownStation: () => (StationId)0x30001);
        s.Encoder.Clock = () => s_handlesNow;   // the run's time as the encoders' wall clock: a heal falls due every second, as in a real run
        Assert.Null(s.View(21));
        return (w, laser, laser, s);
    }

    /// <summary>One run frame: the station's frame at <paramref name="rel"/>, the bus swapped, the events read; the device takes the Replica source's last orientation (as the merge does — priority 2 over the Script's 1).</summary>
    private static Fdp.Toolkit.Behavior.Devices.DeviceInputEvent[] HandlesFrame(EntityRepository w, ScriptedStation s, Entity device, double rel)
    {
        s_handlesNow = rel;
        s.Frame(rel);
        w.Bus.SwapBuffers();
        var events = ((Fdp.ModuleHost.Abstractions.ISimulationView)w).ReadEvents<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>().ToArray();
        var pose = w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(device);
        foreach (var e in events)
            if (e.Device == device && e.Source == Fdp.Toolkit.Behavior.Devices.DeviceInputSource.Replica && (e.PoseMask & Fdp.Toolkit.Behavior.Devices.DeviceInputEvent.OrientationPresent) != 0)
                w.SetComponent(device, pose with { Orientation = e.Orientation });
        return events;
    }

    private static float Heading(Quaternion q) => Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(q);

    /// <summary>⭐ CE-4777 — traverse right for 1 s turns the look 30° RELATIVE TO THE MOUNT (a full handle is 30°/s), through the adapter's Replica-source events; the look returns to the station on <c>handles: null</c>.</summary>
    [Fact]
    public void Handles_Traverse_TurnsRelativeToTheMount()
    {
        var (w, _, dev, s) = HandlesCabin();
        using var _w = w;
        HandlesFrame(w, s, dev, 0);
        float before = Heading(w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(dev).Orientation);
        Assert.Null(s.Control(new StationAction { Kind = "control", Handles = (1f, 0f), HandlesSet = true, For = 1d }, 0));
        var replica = 0;
        for (int i = 1; i <= 10; i++)
            foreach (var e in HandlesFrame(w, s, dev, i * 0.1))
                if (e.Source == Fdp.Toolkit.Behavior.Devices.DeviceInputSource.Replica) replica++;
        Assert.True(replica > 0, "the adapter's Replica-source encoder was flushed");
        float after = Heading(w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(dev).Orientation);
        Assert.Equal(30f, MathF.Abs(after - before), 1);                       // 30 degrees in 1 s, relative to the mount
        Assert.True(after > before, "traverse + is right (the heading grows)");
        for (int i = 11; i <= 20; i++) HandlesFrame(w, s, dev, i * 0.1);          // the `for` is over: 0 / 0 — the look rests
        Assert.Equal(after, Heading(w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(dev).Orientation), 1);
    }

    /// <summary>
    /// ⭐ CE-4777 — handles STILL ⇒ the device turns WITH the carrier: its mount-relative heading stays put while the carrier turns 90°, so its WORLD heading follows the carrier. Once the adapter owns the
    /// look the station sends NO world look for that device (a Script-source orientation event after the row would hold the aim in the world and fight the adapter).
    /// 🔴 Red-proof: send the world look anyway ⇒ Script-source orientation events keep coming ⇒ red.
    /// </summary>
    [Fact]
    public void Handles_Still_DeviceTurnsWithTheCarrier()
    {
        var (w, _, dev, s) = HandlesCabin();
        using var _w = w;
        HandlesFrame(w, s, dev, 0);
        Assert.Null(s.Control(new StationAction { Kind = "control", Handles = (0f, 0f), HandlesSet = true }, 0));
        var scriptLooksAfter = new List<double>();
        float mount0 = float.NaN, world0 = float.NaN;
        for (int i = 1; i <= 80; i++)
        {
            double rel = i * 0.05;
            if (i >= 10)   // the carrier turns 90 degrees over 1.5 s while the handles rest; the engine places the embarked device at its carrier's place
            {
                float yaw = MathF.Min(i - 10, 30) / 30f * (MathF.PI / 2f);
                w.SetComponent(dev, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            }
            foreach (var e in HandlesFrame(w, s, dev, rel))
                if (e.Source == Fdp.Toolkit.Behavior.Devices.DeviceInputSource.Script && (e.PoseMask & Fdp.Toolkit.Behavior.Devices.DeviceInputEvent.OrientationPresent) != 0) scriptLooksAfter.Add(rel);
            if (i == 9)
            {
                mount0 = Heading(w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(dev).Orientation);
                Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(w, dev, out _, out var r0); world0 = Heading(r0);
            }
        }
        Assert.Empty(scriptLooksAfter);
        float mount1 = Heading(w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DevicePose>(dev).Orientation);
        Fdp.Toolkit.Behavior.Devices.DevicePoses.TryWorld(w, dev, out _, out var r1);
        Assert.True(MathF.Abs(mount1 - mount0) < 3f, $"the mount-relative heading stays put ({mount0} -> {mount1})");
        float turned = MathF.Abs(Heading(r1) - world0); if (turned > 180f) turned = 360f - turned;
        Assert.True(turned > 80f, $"the world heading follows the carrier ({world0} -> {Heading(r1)})");
    }

    private const string HeadingDo = "\"do\": [{\"name\": \"go\", \"at\": 2, \"set\": {\"who\": \"Tank\", \"component\": \"Health\", \"patch\": {\"Current\": 99}}}]";

    /// <summary>⭐ CE-4774 (HC-1) — the heading cue's grammar: who, since (a known name), frame, a 0..180 value.</summary>
    [Fact]
    public void Heading_Parses()
    {
        Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": [{\"name\": \"turned\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"frame\": \"mount\", \"op\": \">=\", \"value\": 45}] }", out var ok);
        Assert.Empty(ok);
        Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": [{\"name\": \"turned\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"op\": \">\", \"value\": 10}] }", out var dflt);
        Assert.Empty(dflt);   // frame defaults to world
        Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": [{\"name\": \"a\", \"on\": \"heading\", \"who\": \"Tank\", \"value\": 10}, {\"name\": \"b\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"nope\", \"value\": 10}, "
              + "{\"name\": \"c\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"frame\": \"sky\", \"value\": 10}, {\"name\": \"d\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"value\": 270}, "
              + "{\"name\": \"e\", \"on\": \"still\", \"who\": \"Tank\", \"m\": 1, \"for\": 1, \"since\": \"go\"}] }", out var bad);
        Assert.Contains(bad, p => p.Contains("needs since"));
        Assert.Contains(bad, p => p.Contains("since names 'nope'"));
        Assert.Contains(bad, p => p.Contains("frame is mount or world"));
        Assert.Contains(bad, p => p.Contains("0..180"));
        Assert.Contains(bad, p => p.Contains("belong to a heading cue"));
    }

    private static (EntityRepository W, Entity Carrier, Entity Device) HeadingWorld(FakeWorld fw)
    {
        var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        w.SetSingletonManaged(map);
        Entity Make(int id, string name)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new NetworkIdentity { Value = id });
            w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            map.Register(id, e);
            fw.U.Ids[name] = id;
            fw.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 } };
            return e;
        }
        var carrier = Make(1, "Tank");
        var device = Make(2, "Sight");
        w.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.DevicePose { Orientation = Quaternion.Identity });
        fw.World = w;
        return (w, carrier, device);
    }

    private static void Face(EntityRepository w, Entity e, float headingDeg)
    {
        var t = w.GetComponentRO<SimTransform>(e);
        w.SetComponent(e, t with { Rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.HeadingDegToRotation(headingDeg) });
    }

    /// <summary>⭐ CE-4774 — world frame: the unit's yaw since the named time, the SHORT way round (350 → 10 is 20°, not 340°).</summary>
    [Fact]
    public void Heading_World_FollowsTheUnitsTurn()
    {
        var checks = Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": ["
            + "{\"name\": \"turned a quarter\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"op\": \">=\", \"value\": 80}, "
            + "{\"name\": \"never turned a half\", \"never\": {\"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"op\": \">\", \"value\": 100}}] }", out var problems);
        Assert.Empty(problems);
        var fw = new FakeWorld();
        var (w, tank, _) = HeadingWorld(fw);
        using var _w = w;
        var book = new ConditionBook(checks, fw, 0);
        Face(w, tank, 350f);
        for (int t = 0; t <= 8; t++)
        {
            if (t == 2) book.Record("go", 2);
            if (t >= 5) Face(w, tank, 350f + 90f);   // 80 degrees past north-wrapped: a 90-degree turn from the reference, through 0
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["turned a quarter"].Ok);
        Assert.True(v["never turned a half"].Ok);
    }

    /// <summary>⭐ CE-13446 (pl-open-lot ②) — an ABSOLUTE heading: <c>yaw</c> (compass) in place of <c>since</c>, judged the short way round (355 is 5° from 0); yaw and since together, or
    /// yaw on another cue, are refused.</summary>
    [Fact]
    public void CE13446_Heading_Yaw_IsAnAbsoluteHeading()
    {
        var checks = Parse("{ \"runFor\": 10, \"expect\": ["
            + "{\"name\": \"nose in\", \"on\": \"heading\", \"who\": \"Tank\", \"yaw\": 180, \"op\": \"<=\", \"value\": 10}, "
            + "{\"name\": \"never sideways\", \"never\": {\"on\": \"heading\", \"who\": \"Tank\", \"yaw\": 0, \"op\": \"<=\", \"value\": 10}}] }", out var problems);
        Assert.Empty(problems);
        var fw = new FakeWorld();
        var (w, tank, _) = HeadingWorld(fw);
        using var _w = w;
        var book = new ConditionBook(checks, fw, 0);
        for (int t = 0; t <= 8; t++)
        {
            Face(w, tank, t < 5 ? 90f : 175f);   // along the aisle, then nose in (5° off the bay's axis)
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["nose in"].Ok);
        Assert.True(v["never sideways"].Ok);

        Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": [{\"name\": \"a\", \"on\": \"heading\", \"who\": \"Tank\", \"since\": \"go\", \"yaw\": 90, \"value\": 10}, "
              + "{\"name\": \"b\", \"on\": \"still\", \"who\": \"Tank\", \"m\": 1, \"for\": 1, \"yaw\": 90}, {\"name\": \"c\", \"on\": \"heading\", \"who\": \"Tank\", \"yaw\": 400, \"value\": 10}] }", out var bad);
        Assert.Contains(bad, p => p.Contains("since OR yaw"));
        Assert.Contains(bad, p => p.Contains("yaw belongs to a heading cue"));
        Assert.Contains(bad, p => p.Contains("yaw is a compass heading"));
    }

    /// <summary>⭐ CE-4774 — mount frame: relative to the carrier. The carrier turns while the device holds still ⇒ mount ≈ 0, world &gt; 0.</summary>
    [Fact]
    public void Heading_Mount_IsRelativeToTheCarrier()
    {
        var checks = Parse("{ \"runFor\": 10, " + HeadingDo + ", \"expect\": ["
            + "{\"name\": \"mount held\", \"on\": \"heading\", \"who\": \"Sight\", \"since\": \"go\", \"frame\": \"mount\", \"op\": \"<\", \"value\": 1, \"atEnd\": true}, "
            + "{\"name\": \"world turned\", \"on\": \"heading\", \"who\": \"Sight\", \"since\": \"go\", \"frame\": \"world\", \"op\": \">\", \"value\": 40, \"atEnd\": true}] }", out var problems);
        Assert.Empty(problems);
        var fw = new FakeWorld();
        var (w, tank, sight) = HeadingWorld(fw);
        using var _w = w;
        var book = new ConditionBook(checks, fw, 0);
        for (int t = 0; t <= 8; t++)
        {
            if (t == 2) book.Record("go", 2);
            if (t >= 4) { Face(w, tank, 0f); Face(w, sight, 0f); }   // the engine places the embarked device at its carrier's place; its own pose is unchanged
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["mount held"].Ok);
        Assert.True(v["world turned"].Ok);
    }

    [Fact]
    public void CE2455_StillForAndFighting_JudgeAManOverTime()
    {
        var checks = Parse("""
            { "runFor": 30, "expect": [
                {"name": "the sentry stood still 15 s", "on": "still", "who": "Sentry", "m": 1, "for": 15},
                {"name": "the walker stood still 15 s", "on": "still", "who": "Walker", "m": 1, "for": 15},
                {"name": "someone in the fight stood still 15 s", "on": "still", "who": "*Down", "m": 1, "for": 15, "fighting": true},
                {"name": "the gappy man was in the open 10 s", "on": "cover", "who": "Gappy", "is": "open", "m": 2, "for": 10},
                {"name": "the open man was in the open 10 s", "on": "cover", "who": "Open", "is": "open", "m": 2, "for": 10}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
            { new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 500, PositionY = 0, PositionZ = 0, DirectionX = 1, Quality = 1 } }));
        var w = new FakeWorld { World = world };
        void Man(string name, int id, double hp, double x)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 },
                ["InjuryThresholds"] = new JsonObject { ["IncapacitatedBelow"] = 0.3 },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) },
            };
        }
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 25; t++)
        {
            Man("Sentry", 1, 100, 10 + 0.02 * t);         // shuffles 0.5 m in 25 s: still
            Man("Walker", 2, 100, 50 + 2.0 * t);          // 2 m every second: never still
            Man("Man Down", 3, 10, 90);                   // incapacitated, lying still
            Man("Gappy", 4, 100, t == 6 ? 500 : 130);     // in the open, but in cover for one sample at 6 s
            Man("Open", 5, 100, 170);                     // in the open all the time
            book.Observe(t);
        }
        book.Finish(26);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["the sentry stood still 15 s"].Ok);
        Assert.Equal(15, v["the sentry stood still 15 s"].Time!.Value, 3);
        Assert.False(v["the walker stood still 15 s"].Ok);
        Assert.False(v["someone in the fight stood still 15 s"].Ok);   // the only one is down
        Assert.True(v["the gappy man was in the open 10 s"].Ok);
        Assert.Equal(17, v["the gappy man was in the open 10 s"].Time!.Value, 3);   // his time started again at 7 s
        Assert.Equal(10, v["the open man was in the open 10 s"].Time!.Value, 3);

        // ⭐ CE-2458 — a broken never row over units names the man who broke it
        var nev = Parse("""{ "runFor": 30, "expect": [{"name": "nobody stands still 15 s", "never": {"on": "still", "who": "*Squad ", "m": 1, "for": 15}}] }""", out var np);
        Assert.Empty(np);
        var w2 = new FakeWorld { World = world };
        void Man2(string name, int id, double x)
        {
            w2.U.Ids[name] = id;
            w2.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                                            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) } };
        }
        var nb = new ConditionBook(nev, w2, 0);
        for (int t = 0; t <= 20; t++) { Man2("Squad Walker", 2, 50 + 2.0 * t); Man2("Squad Sentry", 1, 10); nb.Observe(t); }
        var broken = nb.Verdicts().Single();
        Assert.False(broken.Ok);
        Assert.Equal("Squad Sentry", broken.By);

        Parse("""{ "runFor": 1, "expect": [{"name": "a", "on": "still", "who": "A", "m": 1}, {"name": "b", "on": "shot", "by": "A", "for": 3}, {"name": "c", "on": "near", "who": "A", "point": [0,0], "fighting": true}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a still cue needs for", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("for belongs to a state cue", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("fighting belongs to a cover, still, field, bunched, exposed, close, far, flicker or slow cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2456</c> (U1, the car shootout) — the <c>cover</c> cue reads a STANDING vehicle's sides as cover, as the AI's own cover search does
    /// (<c>VehicleCover.StandingPoints</c>, CE-3142): a man crouched beside a parked car is not "in the open"; a man 30 m away is; the same car DRIVING is no cover.
    /// 🔴 Red-proof: drop the vehicle loop in <c>CoverHolds</c> ⇒ the man by the car reads open ⇒ red.
    /// </summary>
    [Fact]
    public void CE2456_Cover_AStandingCarIsCover_AsTheAiReadsIt()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "the man by the car is in the open", "on": "cover", "who": "By Car", "is": "open", "m": 1.5},
                {"name": "the man far off is in the open", "on": "cover", "who": "Far Off", "is": "open", "m": 1.5}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        world.RegisterComponent<global::CarKinem.Core.VehicleParams>();
        world.RegisterComponent<global::CarKinem.Core.VehicleState>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.StaticObstacle>();
        world.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(new Fdp.Toolkit.Terrain.TerrainWorld()));
        var car = world.CreateEntity();
        world.AddComponent(car, new SimTransform { Position = new Vector3(30, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
        world.AddComponent(car, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.4f, Height = 1.5f, CollisionLayer = 1 });
        world.AddComponent(car, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.PersonalCar, Length = 4.5f, Width = 1.8f });
        world.AddComponent(car, new global::CarKinem.Core.VehicleState { Speed = 0f });
        var w = new FakeWorld { World = world };
        void Man(string name, int id, double x, double y)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, y, 0) },
            };
        }
        Man("By Car", 101, 30, -1.6);
        Man("Far Off", 102, 60, 0);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.False(v["the man by the car is in the open"].Ok);
        Assert.True(v["the man far off is in the open"].Ok);

        world.SetComponent(car, new global::CarKinem.Core.VehicleState { Speed = 5f });   // driving: no cover
        var moving = new ConditionBook(checks, w, 0);
        moving.Observe(1);
        Assert.True(moving.Verdicts().Single(x => x.Name == "the man by the car is in the open").Ok);
    }

    /// <summary>
    /// ⭐ <c>CE-2539</c> (R-2157, DESIGN_Combat_Realism_Pack §3) — <c>"realism": "combat"</c> adds the pack's rows for BOTH sides, each after the other side's first
    /// round; a waiver needs a reason; and the friendly-fire row (a side selector on a shot) breaks on a Friend round that hits a Friend, naming the side by
    /// <c>EntityInfo.ForceId</c>. 🔴 Red-proof: <c>RealismPack.Merge</c> returning the json unchanged ⇒ no pack rows ⇒ red.
    /// </summary>
    [Fact]
    public void CE2539_RealismPack_AddsTheSharedRows_ForBothSides()
    {
        var checks = Parse("""{ "runFor": 30, "realism": "combat", "realismOff": {"P4": "a test"}, "expect": [] }""", out var problems);
        Assert.Empty(problems);
        var names = checks.Expect.Select(e => e.Name).ToList();
        Assert.Equal(8, names.Count);   // P1 P2 P3 P5 × Friend, Hostile (P4 waived)
        Assert.Contains("R P2 no Friend round hits a Friend man", names);
        Assert.Contains("R P3 no Hostile man in the fight changes stance 4 times in 10 s", names);
        Assert.DoesNotContain(names, n => n.StartsWith("R P4", StringComparison.Ordinal));
        Assert.All(checks.Expect, e => Assert.True(e.Never));

        Parse("""{ "runFor": 1, "realism": "combat", "realismOff": {"P3": ""} }""", out var noReason);
        Assert.Contains(noReason, p => p.Contains("'P3' needs a reason", StringComparison.Ordinal));
        Parse("""{ "runFor": 1, "realism": "fancy" }""", out var badKind);
        Assert.Contains(badKind, p => p.Contains("realism is \"combat\"", StringComparison.Ordinal));

        var w = new FakeWorld();
        void Man(string name, int id, string force) { w.U.Ids[name] = id; w.Comps[id] = new JsonObject {
            ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 }, ["EntityInfo"] = new JsonObject { ["ForceId"] = force },
            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, 0, 0) } }; }
        Man("Blue 1", 1, "Friend"); Man("Blue 2", 2, "Friend"); Man("Red 1", 3, "Hostile");
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0);
        w.Shot(1, 1.0, shooter: 3, target: 1, penetration: 1);          // Red fires: the Friend rows start
        book.Observe(1);
        w.Shot(2, 2.0, shooter: 1, target: 3, penetration: 1, hit: 2);   // Blue 1's round strikes Blue 2
        book.Observe(2);
        book.Finish(3);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.False(v["R P2 no Friend round hits a Friend man"].Ok);
        Assert.True(v["R P2 no Hostile round hits a Hostile man"].Ok);

        // a round that strikes a man already DEAD (a body in the line) is no friendly fire (📐 uf-car-shootout, 23 s)
        var w2 = new FakeWorld();
        void Man2(string name, int id, string force, double hp) { w2.U.Ids[name] = id; w2.Comps[id] = new JsonObject {
            ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 }, ["EntityInfo"] = new JsonObject { ["ForceId"] = force },
            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, 0, 0) } }; }
        Man2("Blue 1", 1, "Friend", 100); Man2("Blue 2", 2, "Friend", 0); Man2("Red 1", 3, "Hostile", 100);
        var book2 = new ConditionBook(checks, w2, 0);
        book2.Observe(0);
        w2.Shot(1, 1.0, shooter: 3, target: 1, penetration: 1);
        book2.Observe(1);
        w2.Shot(2, 2.0, shooter: 1, target: 3, penetration: 1, hit: 2);   // Blue 1's round strikes Blue 2's body
        book2.Observe(2);
        book2.Finish(3);
        Assert.True(book2.Verdicts().Single(x => x.Name == "R P2 no Friend round hits a Friend man").Ok);
    }

    /// <summary>⭐ <c>CE-13468</c> (the coordinator's answer 1) — the walking pack's W2 counts only a walker FREE to stand (<c>"free": true</c>); <c>free</c> belongs to a creep
    /// flicker cue and nowhere else. 🔴 Red-proof: the pack's W2 without <c>free</c> ⇒ red.</summary>
    [Fact]
    public void CE13468_WalkingPack_W2_CountsOnlyAWalkerFreeToStand()
    {
        var checks = Parse("""{ "runFor": 30, "realism": "walking", "walkers": "side:Neutral", "expect": [] }""", out var problems);
        Assert.Empty(problems);
        var w2 = checks.Expect.Single(e => e.Name.StartsWith("R W2", StringComparison.Ordinal));
        Assert.True(w2.Cue!.Free);
        Assert.Equal("creep", w2.Cue.What);
        Assert.False(checks.Expect.Single(e => e.Name.StartsWith("R W1", StringComparison.Ordinal)).Cue!.Free);
        Parse("""{ "runFor": 1, "expect": [ {"name": "x", "on": "flicker", "what": "backward", "who": "A", "speed": 0.3, "deg": 120, "for": 1, "free": true} ] }""", out var misplaced);
        Assert.Contains(misplaced, p => p.Contains("free belongs to a creep flicker cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-13436</c> (the user, watching <c>lc-showcase-square</c>) — <c>flicker</c> <c>what: field</c>: a beacon that goes on and off holds, one that came on once does not; <c>close</c> with <c>around</c> and
    /// <c>gesturing</c>: two medics TREATING the same casualty hold, two treating one each, or a second one only standing by, do not. 🔴 Red-proof: counting each medic near ANY casualty ⇒ "one each" holds ⇒ red.
    /// </summary>
    [Fact]
    public void CE13436_ABeaconFlickers_AndTwoMedicsTreatOneCasualty()
    {
        var checks = Parse("""
            { "runFor": 30, "expect": [
                {"name": "flapping beacon", "on": "flicker", "what": "field", "path": "VehicleLights.Emergency", "who": "Flapper", "changes": 4, "over": 30},
                {"name": "its siren bit", "on": "flicker", "what": "field", "path": "VehicleLights.Emergency", "mask": 2, "who": "Siren", "changes": 4, "over": 30},
                {"name": "its beacon bit", "on": "flicker", "what": "field", "path": "VehicleLights.Emergency", "mask": 1, "who": "Siren", "changes": 4, "over": 30},
                {"name": "steady beacon", "on": "flicker", "what": "field", "path": "VehicleLights.Emergency", "who": "Steady", "changes": 4, "over": 30},
                {"name": "two on one", "on": "close", "who": "*Medic A", "gesturing": "Treating", "from": "*Hurt A", "m": 2, "around": 2, "for": 3},
                {"name": "one each", "on": "close", "who": "*Medic B", "gesturing": "Treating", "from": "*Hurt B", "m": 2, "around": 2, "for": 3},
                {"name": "one stands by", "on": "close", "who": "*Medic C", "gesturing": "Treating", "from": "*Hurt C", "m": 2, "around": 2, "for": 3}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld { World = new EntityRepository() };
        void Body(string name, int id, float x, string? gesture = null, int emergency = 0)
        {
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                                           ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) },
                                           ["VehicleLights"] = new JsonObject { ["Emergency"] = emergency } };
            if (gesture != null) w.Comps[id]["Demeanour"] = new JsonObject { ["Kind"] = gesture };
        }
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 12; t++)
        {
            Body("Flapper", 1, 500, emergency: t % 2 == 0 ? 3 : 0);
            Body("Steady", 2, 600, emergency: t < 2 ? 0 : 3);
            Body("Siren", 3, 700, emergency: t % 2 == 0 ? 3 : 1);   // the beacon burns on, the siren comes and goes
            Body("Hurt A 1", 10, 0); Body("Medic A 1", 11, 1, "Treating"); Body("Medic A 2", 12, -1, "Treating");
            Body("Hurt B 1", 20, 100); Body("Hurt B 2", 21, 110); Body("Medic B 1", 22, 101, "Treating"); Body("Medic B 2", 23, 111, "Treating");
            Body("Hurt C 1", 30, 200); Body("Medic C 1", 31, 201, "Treating"); Body("Medic C 2", 32, 199);
            book.Observe(t);
        }
        book.Finish(13);
        var v = book.Verdicts().ToDictionary(x => x.Name, x => x.Ok);
        Assert.Equal((true, false), (v["its siren bit"], v["its beacon bit"]));
        Assert.Equal((true, false, true, false, false), (v["flapping beacon"], v["steady beacon"], v["two on one"], v["one each"], v["one stands by"]));
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "near", "who": "A", "point": [0,0], "around": 2}, {"name": "y", "on": "close", "who": "A", "from": "B", "m": 1, "around": 1}, {"name": "z", "on": "flicker", "what": "field", "who": "A", "changes": 2, "over": 5}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("around and gesturing belong", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("around is a whole count", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("needs path with what field", StringComparison.Ordinal));
    }

    /// <summary>⭐ <c>CE-13461</c> — <c>flicker what heading</c> with <c>max</c>: a car that turns a corner, goes round a man and turns the next corner does not weave; one that swings ±50° again and again does. 🔴 Red-proof: <c>max</c> not asked ⇒ the first holds too.</summary>
    [Fact]
    public void CE13461_Flicker_Heading_Max_ACornerIsNoSwing()
    {
        string Row(string who) => "{\"name\": \"" + who + "\", \"on\": \"flicker\", \"what\": \"heading\", \"who\": \"" + who + "\", \"deg\": 25, \"max\": 70, \"changes\": 3, \"over\": 20}";
        var checks = Parse("{ \"runFor\": 30, \"expect\": [" + Row("Driver") + "," + Row("Drunk") + "] }", out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<SimTransform>();
        var w = new FakeWorld { World = world };
        var bodies = new Dictionary<int, Entity>();
        void Car(string name, int id, float yawDeg)
        {
            if (!bodies.TryGetValue(id, out var e)) { e = world.CreateEntity(); world.AddComponent(e, new NetworkIdentity { Value = id }); world.AddComponent(e, new SimTransform()); bodies[id] = e; }
            world.SetComponent(e, new SimTransform { Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yawDeg * MathF.PI / 180f) });
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 }, ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, 0, 0) } };
        }
        var book = new ConditionBook(checks, w, 0);
        float[] driver = { -90, -45, 0, 0, 0, -35, 0, 10, 5, 0, -45, -90, -90, -85 }, drunk = { 0, 50, 0, 50, 0, 50, 0, 50, 0, 50, 0, 50, 0, 50 };
        for (int t = 0; t < driver.Length; t++) { Car("Driver", 1, driver[t]); Car("Drunk", 2, drunk[t]); book.Observe(t); }
        book.Finish(15);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.Equal((false, true), (v["Driver"].Ok, v["Drunk"].Ok));
    }

    /// <summary>⭐ <c>CE-13461</c> — <c>flicker what turn</c>: a vehicle that circles in a junction (5 m radius, 240°) holds; one turning a corner (90°), one that goes 270° round a city block, one weaving ±60° and one that stands between two turns do not.
    /// 🔴 Red-proofs: the place not asked ⇒ the block · the way it turns not asked ⇒ the weaver.</summary>
    [Fact]
    public void CE13461_Flicker_Turn_ACircleInAJunction_NotACornerNorABlock()
    {
        string Row(string who) => "{\"name\": \"" + who + "\", \"on\": \"flicker\", \"what\": \"turn\", \"who\": \"" + who + "\", \"deg\": 200, \"m\": 15}";
        var checks = Parse("{ \"runFor\": 30, \"expect\": [" + string.Join(",", new[] { "Circler", "Corner", "Block", "Weaver", "Parker" }.Select(Row)) + "] }", out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<SimTransform>();
        var w = new FakeWorld { World = world };
        var bodies = new Dictionary<int, Entity>();
        void Car(string name, int id, float x, float y, float yawDeg)
        {
            if (!bodies.TryGetValue(id, out var e)) { e = world.CreateEntity(); world.AddComponent(e, new NetworkIdentity { Value = id }); world.AddComponent(e, new SimTransform()); bodies[id] = e; }
            world.SetComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, y, 0f), Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yawDeg * MathF.PI / 180f) });
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 }, ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, y, 0) } };
        }
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 12; t++)
        {
            float a = t * 20f * MathF.PI / 180f;
            Car("Circler", 1, 5f * MathF.Sin(a), 5f - 5f * MathF.Cos(a), t * 20f);
            Car("Corner", 2, t * 3f, t > 6 ? (t - 6) * 3f : 0f, Math.Clamp((t - 4) * 30f, 0f, 90f));
            Car("Block", 3, 40f * MathF.Sin(a), 40f - 40f * MathF.Cos(a), t * 22f);
            Car("Weaver", 4, t, 0f, t % 2 == 0 ? 0f : 60f);
            int q = t < 6 ? t : t < 8 ? 6 : t - 2;   // turns into a yard, stands two samples, turns on out of it
            Car("Parker", 5, 3f * MathF.Sin(q * 0.44f), 3f - 3f * MathF.Cos(q * 0.44f), q * 25f);
            book.Observe(t);
        }
        book.Finish(13);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.Equal((true, false, false, false, false), (v["Circler"].Ok, v["Corner"].Ok, v["Block"].Ok, v["Weaver"].Ok, v["Parker"].Ok));
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "flicker", "who": "A", "what": "turn", "deg": 200}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("needs m", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2539</c> — <c>flicker</c>: a man whose stance ORDER flips 4 times in 10 s holds; one change (going prone at a post) does not; a man whose heading
    /// swings back and forth by 60° four times in 6 s holds; one turn to a new threat does not. 🔴 Red-proof: no change counted ⇒ red.
    /// </summary>
    [Fact]
    public void CE2539_Flicker_StanceAndHeading()
    {
        var checks = Parse("""
            { "runFor": 30, "expect": [
                {"name": "flipper flickers", "on": "flicker", "what": "stance", "who": "Flipper", "changes": 4, "over": 10},
                {"name": "poster flickers", "on": "flicker", "what": "stance", "who": "Poster", "changes": 4, "over": 10},
                {"name": "swinger swings", "on": "flicker", "what": "heading", "who": "Swinger", "changes": 4, "over": 6, "deg": 45},
                {"name": "turner swings", "on": "flicker", "what": "heading", "who": "Turner", "changes": 4, "over": 6, "deg": 45}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<SimTransform>();
        var w = new FakeWorld { World = world };
        var bodies = new Dictionary<int, Entity>();
        void Man(string name, int id, string stance, float yawDeg)
        {
            if (!bodies.TryGetValue(id, out var e)) { e = world.CreateEntity(); world.AddComponent(e, new NetworkIdentity { Value = id }); world.AddComponent(e, new SimTransform()); bodies[id] = e; }
            world.SetComponent(e, new SimTransform { Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yawDeg * MathF.PI / 180f) });
            w.U.Ids[name] = id;
            w.Comps[id] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                                           ["StanceIntent"] = new JsonObject { ["TargetStance"] = stance },
                                           ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, 0, 0) } };
        }
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 8; t++)
        {
            Man("Flipper", 1, t % 2 == 0 ? "Crouching" : "Standing", 0f);   // flips every second
            Man("Poster", 2, t < 3 ? "Crouching" : "Prone", 0f);            // goes prone once
            Man("Swinger", 3, "Crouching", t % 2 == 0 ? 0f : 60f);           // left, right, left …
            Man("Turner", 4, "Crouching", t < 3 ? 0f : 90f);                 // one turn
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["flipper flickers"].Ok);
        Assert.False(v["poster flickers"].Ok);
        Assert.True(v["swinger swings"].Ok);
        Assert.False(v["turner swings"].Ok);
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "flicker", "who": "A", "what": "mood", "changes": 1}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("what is stance or heading", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("needs changes", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("needs over", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2539</c> — <c>slow</c>: a man an enemy sees who moves 0.8 m/s holds after 3 s; one rushing 2.5 m/s does not; a slow man prone does not; a slow man no
    /// enemy sees does not; a man standing still (not moving) does not. 🔴 Red-proof: the sight test dropped ⇒ the unseen man holds ⇒ red.
    /// </summary>
    [Fact]
    public unsafe void CE2539_Slow_IsAWalkUnderTheEnemysEyes()
    {
        var checks = Parse("""
            { "runFor": 30, "expect": [
                {"name": "creeper", "on": "slow", "who": "Creeper", "by": "*Red ", "speed": 1.5, "for": 3},
                {"name": "rusher", "on": "slow", "who": "Rusher", "by": "*Red ", "speed": 1.5, "for": 3},
                {"name": "crawler", "on": "slow", "who": "Crawler", "by": "*Red ", "speed": 1.5, "for": 3},
                {"name": "unseen", "on": "slow", "who": "Unseen", "by": "*Red ", "speed": 1.5, "for": 3},
                {"name": "sitter", "on": "slow", "who": "Sitter", "by": "*Red ", "speed": 1.5, "for": 3}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var w = new FakeWorld { World = world };
        var ents = new Dictionary<int, Entity>();
        void Unit(string name, int nid, double x, string stance = "Crouching")
        {
            if (!ents.ContainsKey(nid))
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new NetworkIdentity { Value = nid });
                world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                ents[nid] = e;
            }
            w.U.Ids[name] = nid;
            w.Comps[nid] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 },
                                            ["StanceIntent"] = new JsonObject { ["TargetStance"] = stance },
                                            ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) } };
        }
        var book = new ConditionBook(checks, w, 0);
        for (int t = 0; t <= 8; t++)
        {
            Unit("Creeper", 1, 0.8 * t); Unit("Rusher", 2, 100 + 2.5 * t); Unit("Crawler", 3, 200 + 0.8 * t, "Prone");
            Unit("Unseen", 4, 300 + 0.8 * t); Unit("Sitter", 5, 400); Unit("Red Eye", 9, 1000);
            if (t == 0)
            {
                var tr = new Fdp.Toolkit.Perception.Components.ActiveSensorTracks { Count = 4 };
                int i = 0;
                foreach (var nid in new[] { 1, 2, 3, 5 }) { tr.EntityIds[i] = (long)ents[nid].PackedValue; tr.Modalities[i] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual; i++; }
                world.AddComponent(ents[9], tr);
            }
            book.Observe(t);
        }
        book.Finish(9);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["creeper"].Ok);
        Assert.False(v["rusher"].Ok);
        Assert.False(v["crawler"].Ok);
        Assert.False(v["unseen"].Ok);
        Assert.False(v["sitter"].Ok);
    }

    /// <summary>
    /// ⭐ <c>CE-2456</c> (U1) — <c>exposed</c>: a man an enemy SEES now (the AI's own sight, <c>SightNow.Sees</c> — the observer's visual track) holds; a man no
    /// enemy tracks does not (behind or inside a building, whatever cover points lie near); with <c>upright</c> a prone man does not; a DOWN enemy's eyes do not
    /// count. 🔴 Red-proof: <c>ExposedHolds</c> ignoring the observers (always seen) ⇒ the unseen man holds ⇒ red. ⭐ <c>CE-2617</c>: a squad's command entity
    /// (no sight model) among the observers is no eye — 🔴 red-proof: <c>Eyes</c> keeping it ⇒ it "sees" the unseen man ⇒ red.
    /// </summary>
    [Fact]
    public unsafe void CE2456_Exposed_IsWhatAnEnemySeesNow()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "seen", "on": "exposed", "who": "Seen Man", "by": "*Red "},
                {"name": "unseen", "on": "exposed", "who": "Hidden Man", "by": "*Red "},
                {"name": "prone, upright", "on": "exposed", "who": "Prone Man", "by": "*Red ", "upright": true},
                {"name": "prone", "on": "exposed", "who": "Prone Man", "by": "*Red "},
                {"name": "seen by the dead only", "on": "exposed", "who": "Watched By Dead", "by": "*Red "},
                {"name": "seen beside cover, cover counted", "on": "exposed", "who": "Seen Man", "by": "*Red ", "m": 2},
                {"name": "seen in the open, cover counted", "on": "exposed", "who": "Open Man", "by": "*Red ", "m": 2},
                {"name": "in his bay, upright", "on": "exposed", "who": "Bay Man", "by": "*Red ", "upright": true},
                {"name": "in his bay", "on": "exposed", "who": "Bay Man", "by": "*Red "}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
            { new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 10, PositionY = 0, PositionZ = 0, DirectionX = 1, Quality = 1 } }));   // beside the Seen Man
        var w = new FakeWorld { World = world };
        Entity Unit(string name, int nid, string stance = "Standing", float hp = 100f, double x = 10)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new NetworkIdentity { Value = nid });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = hp, Max = 100f });
            w.U.Ids[name] = nid;
            w.Comps[nid] = new JsonObject
            {
                ["Health"] = new JsonObject { ["Current"] = hp, ["Max"] = 100 },
                ["StanceStatus"] = new JsonObject { ["CurrentStance"] = stance },
                ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) },
            };
            return e;
        }
        var seen = Unit("Seen Man", 101); Unit("Hidden Man", 102);
        var prone = Unit("Prone Man", 103, "Prone"); var watched = Unit("Watched By Dead", 104);
        var open = Unit("Open Man", 105, x: 60);
        var bay = Unit("Bay Man", 106, "Crouched");   // ⭐ CE-13206 — crouched in a trench bay, firing over its lip
        w.Comps[106]!["FightingPositionOccupant"] = new JsonObject { ["Depth"] = 1.5 };
        var red = Unit("Red Eye", 201, x: 100); var dead = Unit("Red Dead", 202, hp: 0f, x: 100);
        Unit("Red Squad", 203, x: 100);   // ⭐ CE-2617 — a squad's COMMAND entity: no sight model (no tracks) ⇒ no eye (SightNow.Sees answers true for it by design)
        void Track(Entity eye, params Entity[] targets)
        {
            var t = new Fdp.Toolkit.Perception.Components.ActiveSensorTracks { Count = targets.Length };
            for (int i = 0; i < targets.Length; i++)
            {
                t.EntityIds[i] = (long)targets[i].PackedValue;
                t.Modalities[i] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual;
            }
            world.AddComponent(eye, t);
        }
        Track(red, seen, prone, open, bay);
        Track(dead, watched);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["seen"].Ok);
        Assert.False(v["unseen"].Ok);
        Assert.False(v["prone, upright"].Ok);
        Assert.True(v["prone"].Ok);
        Assert.False(v["in his bay, upright"].Ok);   // ⭐ CE-13206 — a fighting position is a firing position, not standing in the open
        Assert.True(v["in his bay"].Ok);
        Assert.False(v["seen by the dead only"].Ok);
        Assert.False(v["seen beside cover, cover counted"].Ok);   // ⭐ CE-2459 — firing over cover is a firing position
        Assert.True(v["seen in the open, cover counted"].Ok);
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "exposed", "who": "A"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("an exposed cue needs by", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2476</c> (Sensing §8.6e) — <c>perceives</c>: a man's beliefs scored against the real enemy. One heard contact inside its circle of the
    /// shooter is MATCHED; two are a DUPLICATE (U2b's four-for-one); one far off is a PHANTOM and leaves the shooter MISSED; a burst is no claim
    /// (R-2071); an identified civilian is no error; a squad's pool is judged with <c>squad: true</c>. 🔴 Red-proofs: <c>PerceptionScore</c> not
    /// skipping bursts ⇒ "the shelled man believes nothing" red; counting a second match as matched instead of a duplicate ⇒ "two for one" red.
    /// </summary>
    [Fact]
    public unsafe void CE2476_Perceives_IsBeliefAgainstTruth()
    {
        var checks = Parse("""
            { "runFor": 10, "expect": [
                {"name": "one for one", "on": "perceives", "who": "Ear One", "truth": "*Red", "metric": "matched", "value": 1},
                {"name": "one for one, no phantom", "on": "perceives", "who": "Ear One", "truth": "*Red", "metric": "phantom", "value": 0},
                {"name": "two for one", "on": "perceives", "who": "Ear Two", "truth": "*Red", "metric": "duplicate", "value": 1},
                {"name": "far off is a phantom", "on": "perceives", "who": "Ear Far", "truth": "*Red", "metric": "phantom", "value": 1},
                {"name": "far off misses him", "on": "perceives", "who": "Ear Far", "truth": "*Red", "metric": "missed", "value": 1},
                {"name": "the shelled man believes nothing", "on": "perceives", "who": "Ear Shelled", "truth": "*Red", "metric": "contacts", "value": 0},
                {"name": "a seen civilian is no error", "on": "perceives", "who": "Ear Civ", "truth": "*Red", "metric": "phantom", "value": 0},
                {"name": "four of the five ears hear something", "on": "perceives", "who": "*Ear", "truth": "*Red", "metric": "contacts", "op": ">=", "value": 1, "quantifier": "atLeast:4"},
                {"name": "the squad counts two for one", "on": "perceives", "who": "Blue Squad", "squad": true, "truth": "*Red", "metric": "duplicate", "value": 1}] }
            """, out var problems);
        Assert.Empty(problems);
        var world = new EntityRepository();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
        world.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var w = new FakeWorld { World = world };
        Entity Unit(string name, int nid, float x)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new NetworkIdentity { Value = nid });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            world.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            w.U.Ids[name] = nid;
            w.Comps[nid] = new JsonObject { ["Health"] = new JsonObject { ["Current"] = 100, ["Max"] = 100 } };
            return e;
        }
        const byte rifle = 4;
        Unit("Red", 201, 100f);
        var civ = Unit("Civilian", 301, 50f);
        void Hears(Entity ear, params (float X, byte Cls)[] heard)
        {
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            uint tick = 1;
            foreach (var (x, cls) in heard)
                Fdp.Toolkit.Perception.Components.TargetMemory.HearContact(ref mem, x, 0f, 0f, 5f, cls, 50f, tick++, sound: tick);
            world.AddComponent(ear, mem);
        }
        Hears(Unit("Ear One", 101, 0f), (103f, rifle));
        Hears(Unit("Ear Two", 102, 0f), (103f, rifle), (90f, rifle));            // two circles that do not meet: two contacts, one shooter
        Hears(Unit("Ear Far", 103, 0f), (300f, rifle));
        Hears(Unit("Ear Shelled", 104, 0f), (99f, Fdp.Toolkit.Perception.Components.TargetMemory.BurstClass));
        var civEar = Unit("Ear Civ", 105, 0f);
        var seen = new Fdp.Toolkit.Perception.Components.TargetMemory();
        Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref seen, (long)civ.PackedValue, 50f, 0f, 50f, 1);
        Fdp.Toolkit.Perception.Components.TargetMemory.HearContact(ref seen, 101f, 0f, 0f, 5f, rifle, 50f, 2);
        world.AddComponent(civEar, seen);
        var squad = Unit("Blue Squad", 100, 0f);
        var state = new Fdp.Toolkit.Squad.SquadCognitiveState();
        var slots = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
            ref System.Runtime.CompilerServices.Unsafe.As<Fdp.Toolkit.Squad.SquadContactPoolSlots, Fdp.Toolkit.Squad.SquadContact>(ref state.Contacts.Contacts), 16);
        slots[0] = new Fdp.Toolkit.Squad.SquadContact { EntityId = -1, PositionX = 104, Flags = Fdp.Toolkit.Squad.SquadContact.AnonymousFlag };
        slots[1] = new Fdp.Toolkit.Squad.SquadContact { EntityId = -2, PositionX = 95, Flags = Fdp.Toolkit.Squad.SquadContact.AnonymousFlag };
        state.Contacts.Count = 2;
        world.AddComponent(squad, state);

        var book = new ConditionBook(checks, w, 0);
        book.Observe(1);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        foreach (var (name, verdict) in v) Assert.True(verdict.Ok, name);

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "perceives", "who": "A", "truth": "*Red", "metric": "ghosts", "value": 0}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("metric is one of", StringComparison.Ordinal));
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "field", "who": "A", "path": "Health.Current", "value": 1, "truth": "*Red"}] }""", out var stray);
        Assert.Contains(stray, p => p.Contains("belong to a perceives cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-4676</c> — the <c>report</c> cue: the n-th report the inbox saw, by its sender, to its addressee, of a kind — at the time the inbox took
    /// it; a report to someone else or of another kind does not count; an unknown kind is refused at parse.
    /// 🔴 Mutation: the addressee filter dropped ⇒ "nothing to the company" holds.
    /// </summary>
    [Fact]
    public void CE4676_TheReportCue_FindsTheNthReportBySenderAddresseeAndKind()
    {
        var checks = Parse("""
            { "runFor": 10, "anchors": {"spotted": {"on": "report", "target": "Platoon", "is": ["Spot", "Contact"]}},
              "expect": [
                {"name": "alpha reports", "on": "report", "by": "Alpha", "target": "Platoon"},
                {"name": "bravo's second report", "on": "report", "by": "Bravo", "target": "Platoon", "n": 2},
                {"name": "nothing to the company", "never": {"on": "report", "target": "Company"}},
                {"name": "no request", "never": {"on": "report", "is": "Request"}}] }
            """, out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld();
        w.U.Ids["Platoon"] = 1; w.U.Ids["Alpha"] = 2; w.U.Ids["Bravo"] = 3; w.U.Ids["Company"] = 4;
        long serial = 0;
        void Saw(int from, string kind, double at)   // as GET /squad/reports writes a row: newest first
            => w.ReportRows.Insert(0, new JsonObject { ["serial"] = ++serial, ["seenAt"] = at, ["from"] = from, ["to"] = 1, ["kind"] = kind });
        var book = new ConditionBook(checks, w, 0);
        Saw(3, "Sitrep", 1.0);
        book.Observe(1.5);
        Saw(2, "Spot", 2.0);
        Saw(3, "Contact", 2.5);
        book.Observe(3.0);
        Assert.Equal(2.0, book.Times["spotted"], 3);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.True(v["alpha reports"].Ok);
        Assert.Equal(2.5, v["bravo's second report"].Time!.Value, 3);
        Assert.True(v["nothing to the company"].Ok);
        Assert.True(v["no request"].Ok);

        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "report", "is": "Shout"}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("a report cue's is is a report kind", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ <c>CE-2443</c> — <c>also</c> on a field cue: every extra condition holds on the SAME unit ("a man inside the field's x-span AND above the lane's band");
    /// a man who meets one condition and another man the other does not make it hold. 🔴 Red-proof: judge <c>also</c> on ANY unit ⇒ the split pair holds ⇒ red.
    /// </summary>
    [Fact]
    public void CE2443_Also_AllConditionsOnTheSameUnit()
    {
        var checks = Parse("""
            { "runFor": 5, "expect": [
                {"name": "a man in the field above the lane", "on": "field", "who": "*Man", "path": "SimTransform.Position.1", "op": ">", "value": 83,
                 "also": [{"path": "SimTransform.Position.0", "op": ">", "value": 120}, {"path": "SimTransform.Position.0", "op": "<", "value": 140}]}] }
            """, out var problems);
        Assert.Empty(problems);
        JsonObject At(double x, double y) => new() { ["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, y, 0) } };
        var split = new FakeWorld();
        split.U.Ids["Man A"] = 1; split.Comps[1] = At(100, 90);   // above the band, but outside the field
        split.U.Ids["Man B"] = 2; split.Comps[2] = At(130, 80);   // in the field, but inside the lane
        var b1 = new ConditionBook(checks, split, 0); b1.Observe(1); b1.Finish(5);
        Assert.False(b1.Verdicts().Single().Ok);
        var one = new FakeWorld();
        one.U.Ids["Man C"] = 3; one.Comps[3] = At(130, 90);       // in the field AND above the band
        var b2 = new ConditionBook(checks, one, 0); b2.Observe(1); b2.Finish(5);
        Assert.True(b2.Verdicts().Single().Ok);
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "near", "who": "A", "point": [0,0], "also": [{"path": "a", "op": "==", "value": 1}]}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("also belongs to a field cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ A <c>hit</c> cue sees a burst that STRUCK the unit (a drone diving onto a tank), as the take's <c>AnchorBook.Hit</c> does — 📌
    /// measured on <c>ua-drone-shelter</c>: without it, "the deck tank is never hit" was vacuous. 🔴 Red-proof: drop the <c>struck</c> term.
    /// </summary>
    [Fact]
    public void CE4042_AHitCue_SeesABurstThatStruckTheUnit()
    {
        var checks = Parse("""{ "runFor": 10, "expect": [{"name": "the tank is hit", "on": "hit", "target": "Tank"}] }""", out _);
        var w = new FakeWorld().Unit("Tank", 1, 100, 0).Unit("Drone", 2, 10, 0);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0);
        w.BlastRows.Insert(0, new JsonObject { ["seq"] = 0, ["shooter"] = 2, ["struck"] = 1, ["effects"] = new JsonArray() });
        book.Observe(2.5);
        Assert.Equal(2.5, book.Verdicts().Single().Time!.Value, 6);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13049</c> (the trench realism steer, row 2) — a <c>field</c> cue's <c>sinceEach</c>: each man is judged only from the sample at which its inner cue first held
    /// FOR HIM. "Never on top once in": Man A gets in (a fighting position) at 1 s and climbs out at 2 s ⇒ the row fails; Man B is on top all along but never got in
    /// ⇒ he does not count. The key is checked (field only, a field cue inside). 🔴 Red-proof: SinceOpen always true ⇒ Man B fails the row at 0 s.
    /// </summary>
    [Fact]
    public void CE13049_AFieldCuesSinceEach_JudgesEachManFromWhenItHeldForHim()
    {
        var w = new FakeWorld().Unit("Squad 2 A", 1, 100, 0).Unit("Squad 2 B", 2, 100, 10);
        void At(int id, double z, bool inHole)
        {
            w.Comps[id]["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(0, 0, z) };
            if (inHole) w.Comps[id]["FightingPositionOccupant"] = new JsonObject { ["Depth"] = 1.5 }; else w.Comps[id].Remove("FightingPositionOccupant");
        }
        var checks = Parse("""{ "runFor": 10, "expect": [ {"name": "never on top once in", "never": {"on": "field", "who": "*Squad 2 ", "path": "SimTransform.Position.2", "op": ">", "value": 1.4, "sinceEach": {"on": "field", "who": "*Squad 2 ", "path": "FightingPositionOccupant.Depth", "op": ">", "value": 0.5}}} ] }""", out var problems);
        Assert.Empty(problems);
        var book = new ConditionBook(checks, w, 0);
        At(1, 2.0, false); At(2, 2.0, false); book.Observe(0);     // both on top: neither has got in
        At(1, 0.5, true); book.Observe(1);                          // A gets in
        At(1, 2.0, false); book.Observe(2);                         // A climbs out onto the top
        book.Finish(10);
        Assert.False(book.Verdicts().Single().Ok);
        var w2 = new FakeWorld().Unit("Squad 2 A", 1, 100, 0).Unit("Squad 2 B", 2, 100, 10);
        w = w2; At(1, 2.0, false); At(2, 2.0, false);
        var b2 = new ConditionBook(checks, w2, 0); b2.Observe(0); At(1, 0.5, true); b2.Observe(1); b2.Observe(2); b2.Finish(10);
        Assert.True(b2.Verdicts().Single().Ok);                     // A stays in; B on top all along never got in
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "near", "who": "A", "point": [0,0], "within": 1, "sinceEach": {"on": "field", "who": "A", "path": "a", "op": "==", "value": 1}}] }""", out var bad);
        Assert.Contains(bad, p => p.Contains("sinceEach belongs to a field cue", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13049</c> (the trench realism steer, row 3) — a <c>blast</c> cue's <c>victims</c>: only the bursts with a live unit of that name within
    /// <c>within</c> m of its point when it burst count. A Squad 2 man 3 m from the first burst and 10 m from the second: within 5 m only the first counts,
    /// so "never a burst with a friend within 5 m" fails at the first; without victims both count. The key is checked (an object, within 0..15, blast only).
    /// 🔴 Red-proof: VictimsOk always true ⇒ the second burst counts too.
    /// </summary>
    [Fact]
    public void CE13049_ABlastCue_NamesItsVictims_TheFriendsWithinItsRadius()
    {
        var w = new FakeWorld().Unit("Squad 2 A", 1, 100, 3).Unit("Squad 2 B", 2, 100, 100).Unit("Squad 1 X", 3, 100, 50);
        foreach (var (id, x) in new[] { (1, 3d), (2, 100d), (3, 50d) })   // the position as the real dump writes it (an array)
            w.Comps[id]["SimTransform"] = new JsonObject { ["Position"] = new JsonArray(x, 0, 0) };
        var checks = Parse("""{ "runFor": 10, "expect": [ {"name": "near friends", "on": "blast", "by": "*Squad 2 ", "victims": {"who": "*Squad 2 ", "within": 5}, "n": 2}, {"name": "never a friend in its radius", "never": {"on": "blast", "by": "*Squad 2 ", "victims": {"who": "*Squad 2 ", "within": 5}}}, {"name": "any burst", "on": "blast", "by": "*Squad 2 ", "n": 2}] }""", out var problems);
        Assert.Empty(problems);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0);
        w.BlastRows.Insert(0, new JsonObject { ["seq"] = 0, ["shooter"] = 2, ["burst"] = new JsonArray(0, 0, 0), ["effects"] = new JsonArray() });   // A 3 m off
        book.Observe(1);
        w.BlastRows.Insert(0, new JsonObject { ["seq"] = 1, ["shooter"] = 2, ["burst"] = new JsonArray(90, 0, 0), ["effects"] = new JsonArray() });  // B 10 m off
        book.Observe(2);
        book.Finish(10);
        var v = book.Verdicts().ToDictionary(x => x.Name, x => x.Ok);
        Assert.False(v["near friends"]);                  // only ONE burst had a friend within 5 m
        Assert.False(v["never a friend in its radius"]);  // the first burst had one
        Assert.True(v["any burst"]);                      // without victims both count
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "shot", "by": "A", "victims": {"who": "A", "within": 5}}] }""", out var bad1);
        Assert.Contains(bad1, p => p.Contains("victims belongs to a blast cue", StringComparison.Ordinal));
        Parse("""{ "runFor": 1, "expect": [{"name": "x", "on": "blast", "by": "A", "victims": {"who": "A", "within": 40}}] }""", out var bad2);
        Assert.Contains(bad2, p => p.Contains("victims is", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐ A held handle hashes as the unit it MEANS: the passenger points at "Technical" under index 2 in one run and index 3 in another
    /// (one entity created more before it — allocation order) and the golden is the SAME. 🔴 Red-proof: hash the raw value ⇒ different.
    /// </summary>
    [Fact]
    public void CE4042_AHeldHandle_HashesAsTheUnitItMeans()
    {
        var checks = Parse("""{ "runFor": 1, "golden": {"every": 1}, "expect": [{"name": "x", "on": "field", "who": "Rider", "path": "Health.Current", "op": ">", "value": 0}] }""", out _);
        JsonObject Run(int technicalId)
        {
            var w = new FakeWorld().Unit("Rider", 1, 100, 0).Unit("Technical", technicalId, 100, 0);
            // ⭐ a plain field beside the handle, and one inside an array: the real dump's shape (a handle-only component hid a throw)
            w.Comps[1]["IsEmbarkedTag"] = new JsonObject { ["VehicleEntity"] = $"[{technicalId}, v1]", ["Seat"] = 2, ["Slots"] = new JsonArray(1, $"[{technicalId}, v1]") };
            var g = new ScenarioGolden(w);
            g.Snapshot(0);
            var book = new ConditionBook(checks, w, 0);
            book.Finish(0);
            return g.ToJson("s", 1, book);
        }
        Assert.Empty(ScenarioGolden.Compare(Run(2), Run(3)));
    }

    /// <summary>
    /// ⭐ A non-finite number in a component is written by NAME — JSON cannot hold one, and 📐 a component carrying +∞ made the whole verify
    /// of ua-casualty-care-heavy fail at step 256. 🔴 Red-proof: drop the non-finite case ⇒ ArgumentException from the hash.
    /// </summary>
    [Fact]
    public void CE4042_ANonFiniteNumber_IsWrittenByName()
    {
        var checks = Parse("""{ "runFor": 1, "golden": {"every": 1, "full": true}, "expect": [{"name": "x", "on": "field", "who": "Rider", "path": "Health.Current", "op": ">", "value": 0}] }""", out _);
        var w = new FakeWorld().Unit("Rider", 1, 100, 0);
        w.Comps[1]["SquadMemberSense"] = new JsonObject { ["Since"] = JsonValue.Create(float.PositiveInfinity), ["Gap"] = JsonValue.Create(double.NaN), ["Ok"] = 1.5 };
        var g = new ScenarioGolden(w, full: true);
        g.Snapshot(0);
        var book = new ConditionBook(checks, w, 0);
        book.Finish(0);
        var json = g.ToJson("s", 1, book).ToJsonString();
        Assert.Contains("\"Infinity\"", json);
        Assert.Contains("\"NaN\"", json);
        var hashed = new ScenarioGolden(w);
        hashed.Snapshot(0);
        _ = hashed.ToJson("s", 1, book).ToJsonString();   // the hash path does not throw either
    }

    /// <summary>
    /// ⭐ A failed expectation whose cue held LATE says when ("it moved" is not "it never happened" — measured on pc-defend-house, whose
    /// Red line opened fire after its window). 🔴 Red-proof: drop the outside record ⇒ heldOutsideItsWindowAt is null.
    /// </summary>
    [Fact]
    public void CE4042_AFailedExpectation_SaysWhenItHeldOutsideItsWindow()
    {
        var checks = Parse("""{ "runFor": 60, "expect": [{"name": "fires early", "on": "shot", "by": "Tank", "before": 10}, {"name": "never fires", "on": "shot", "by": "Ghost"}] }""", out _);
        var w = new FakeWorld().Unit("Tank", 1, 100, 0).Unit("Ghost", 2, 100, 0);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0);
        w.Shot(0, 42.0, 1, null, 30);
        book.Finish(60);
        var v = book.Verdicts().ToDictionary(x => x.Name);
        Assert.False(v["fires early"].Ok);
        Assert.Equal(42.0, v["fires early"].Outside!.Value, 6);
        Assert.Null(v["never fires"].Outside);
    }

    /// <summary>
    /// ⭐⭐ The golden: two equal runs compare SAME; a unit moved 0.2 m at the second snapshot is named — the FIRST differing snapshot, the
    /// unit, the value — and a component that differs only in a field the golden hashes is named by its component. Positions and health are
    /// compared within 0.001 (the /diff/compare tolerance); a component's hash is exact. 🔴 Red-proof: compare snapshots in reverse ⇒ the first line names t=2, not t=1.
    /// </summary>
    [Fact]
    public void CE4042_TheGolden_NamesTheFirstSnapshotAndUnitThatDiffer()
    {
        var checks = Parse("""{ "runFor": 2, "golden": {"every": 1}, "expect": [{"name": "x", "on": "field", "who": "A", "path": "Health.Current", "op": ">", "value": 0}] }""", out _);
        JsonObject Run(double xAt1, double xAt2, string mood)
        {
            var w = new FakeWorld().Unit("A", 1, 100, 0).Unit("B", 2, 100, 5);
            var book = new ConditionBook(checks, w, 0);
            var g = new ScenarioGolden(w);
            g.Snapshot(0);
            w.Comps[1]["SimTransform"]!["Position"]!["X"] = xAt1;
            w.Comps[2]["Mood"] = new JsonObject { ["Value"] = mood };
            g.Snapshot(1);
            w.Comps[1]["SimTransform"]!["Position"]!["X"] = xAt2;
            g.Snapshot(2);
            book.Finish(2);
            return g.ToJson("s", 120, book);
        }
        var golden = Run(1.0, 2.0, "calm");
        Assert.Empty(ScenarioGolden.Compare(golden, Run(1.0, 2.0, "calm")));

        // ⚠ a position is compared within 0.001, but a component's HASH is exact (a stepped run repeats bit for bit — Regression_Net N1)
        var tiny = ScenarioGolden.Compare(golden, Run(1.0004, 2.0, "calm"));
        Assert.Contains(tiny, l => l.Contains("units.A.components.SimTransform"));
        Assert.DoesNotContain(tiny, l => l.Contains("units.A.position"));

        var moved = ScenarioGolden.Compare(golden, Run(1.2, 2.0, "calm"));
        Assert.StartsWith("FIRST differing snapshot at t=1 s", moved[0]);
        Assert.Contains("A", moved[0]);
        Assert.Contains(moved, l => l.Contains("units.A.position") && l.Contains("1.2"));

        var mood = ScenarioGolden.Compare(golden, Run(1.0, 2.0, "angry"));
        Assert.Contains(mood, l => l.Contains("units.B.components.Mood"));
    }

    /// <summary>⭐ R-8320 — a field path with a <c>*</c> part counts the ARRAY's elements that satisfy the comparison (the stochastic unit's slot table): <c>elements</c> is the least count.</summary>
    [Fact]
    public void R8320_AFieldPathWithAStar_CountsTheElementsThatHold()
    {
        var comps = JsonNode.Parse("""{"UnitSlotTable": {"Count": 3, "Slots": [{"Health": 25, "CompositeSlot": 1}, {"Health": 0, "CompositeSlot": 2}, {"Health": 0, "CompositeSlot": 3}, {"Health": 0, "CompositeSlot": 0}]}}""")!;
        JsonNode Zero = JsonValue.Create(0)!;
        Assert.True(ConditionBook.FieldHolds(comps, "UnitSlotTable.Slots.*.Health", "<=", Zero, 3));          // the unused fourth slot is all zeros too
        Assert.False(ConditionBook.FieldHolds(comps, "UnitSlotTable.Slots.*.Health", "<=", Zero, 4));
        var used = new List<(string, string, JsonNode?)> { ("CompositeSlot", ">", JsonValue.Create(0)) };   // where: only the slots a composite filled
        Assert.True(ConditionBook.FieldHolds(comps, "UnitSlotTable.Slots.*.Health", "<=", Zero, 2, used));
        Assert.False(ConditionBook.FieldHolds(comps, "UnitSlotTable.Slots.*.Health", "<=", Zero, 3, used));
        Assert.False(ConditionBook.FieldHolds(comps, "UnitSlotTable.Nope.*.Health", "<=", Zero, 1));
        Assert.True(ConditionBook.FieldHolds(comps, "UnitSlotTable.Count", "==", JsonValue.Create(3), 1));   // no star: the plain read
        var checks = Parse("""{"runFor": 5, "expect": [{"name": "two down", "on": "field", "who": "U", "path": "UnitSlotTable.Slots.*.Health", "op": "<=", "value": 0, "elements": 2}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Equal(2, checks.Expect[0].Cue.Elements);
        Parse("""{"runFor": 5, "expect": [{"name": "x", "on": "field", "who": "U", "path": "A.*.B", "elements": 0}]}""", out var bad);
        Assert.Contains(bad, l => l.Contains("elements"));
        Parse("""{"runFor": 5, "expect": [{"name": "x", "on": "field", "who": "U", "path": "A.B", "where": {"C": 1}}]}""", out var plain);
        Assert.Contains(plain, l => l.Contains("where"));
        Parse("""{"runFor": 5, "expect": [{"name": "x", "on": "field", "who": "U", "path": "A.*.B", "where": {"C": [">", 0]}}]}""", out var starred);
        Assert.Empty(starred);
    }

    /// <summary>
    /// ⭐ R-8335 (agg-behaviors) — a <c>field</c> cue's <c>who</c> may be a NETWORK ID (as the near / task cues read one): an UNNAMED entity — a
    /// stochastic unit's split child — is judged by it. 🔴 Red-proof: drop the id branch of <c>UnitsNamed</c> ⇒ the unnamed child never holds.
    /// </summary>
    [Fact]
    public void R8335_AFieldCueNamesAnUnnamedEntityByItsNetworkId()
    {
        var checks = Parse("""{"runFor": 1, "expect": [{"name": "the child's key", "on": "field", "who": "1007", "path": "EntityGuid.Value", "op": "==", "value": "0b02c05f-cb97-5c94-b354-0ba5ec6c6ac9"}, {"name": "a gone id", "on": "field", "who": "1099", "path": "EntityGuid.Value", "op": "==", "value": "x"}]}""", out var problems);
        Assert.Empty(problems);
        var w = new FakeWorld().Unit("A", 1, 100, 0);
        w.Comps[1007] = new JsonObject { ["EntityGuid"] = new JsonObject { ["Value"] = "0b02c05f-cb97-5c94-b354-0ba5ec6c6ac9" } };   // no name: not in Named()
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0.5);
        book.Finish(1);
        var v = book.Verdicts();
        Assert.True(v.Single(x => x.Name == "the child's key").Ok);
        Assert.False(v.Single(x => x.Name == "a gone id").Ok);
    }

    /// <summary>
    /// ⭐ CE-13151 — <c>who: "type:206"</c> finds a unit with NO name, born during the run (an ejected pilot): nothing before it exists, its fields and <c>exists</c> after; the cast check asks nothing; a type that is no number names nobody.
    /// 🔴 Red-proof: drop the <c>TypeRef</c> arm from <c>UnitsNamed</c> ⇒ the pilot is never found ⇒ red.
    /// </summary>
    [Fact]
    public void CE13151_ATypeSelector_FindsANamelessUnitBornDuringTheRun()
    {
        var checks = Parse("""{"runFor": 2, "expect": [{"name": "a pilot is down", "on": "field", "who": "type:206", "path": "X.V", "op": "==", "value": 5}, {"name": "never a pilot early", "never": {"on": "exists", "who": "type:206"}, "before": 1}, {"name": "never two", "never": {"on": "exists", "who": "type:206", "quantifier": "atLeast:2"}}, {"name": "no such type", "on": "exists", "who": "type:Pilot"}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Empty(checks.Names());
        var w = new FakeWorld().Unit("A-10", 11, 100, 0);
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0.5);
        w.Types[206] = new() { 40 };
        w.Comps[40] = new JsonObject { ["X"] = new JsonObject { ["V"] = 5 } };
        book.Observe(1.5);
        book.Finish(2);
        var v = book.Verdicts();
        Assert.True(v.Single(x => x.Name == "a pilot is down").Ok);
        Assert.True(v.Single(x => x.Name == "never a pilot early").Ok);
        Assert.True(v.Single(x => x.Name == "never two").Ok);
        Assert.False(v.Single(x => x.Name == "no such type").Ok);
    }

    /// <summary>
    /// ⭐⭐ CE-2524 (CE-4866) — <c>who: "side:&lt;Force&gt;[:&lt;name or *part&gt;]"</c> selects the units of a SIDE (their <c>EntityInfo.ForceId</c>), narrowed by the
    /// name as any <c>who</c>: two men named alike on opposite sides (the city battle's "Squad 1 Rifleman") are told apart; a side that is not a
    /// <c>ForceId</c> names nobody; the cast check validates only the narrowing name. 🔴 Red-proof: the side filter dropped from <c>UnitsNamed</c> ⇒ the
    /// Friend's value is seen on the Hostile row ⇒ red.
    /// </summary>
    [Fact]
    public void CE2524_ASideSelector_PicksTheUnitsOfOneSide_NarrowedByName()
    {
        var checks = Parse("""{"runFor": 1, "expect": [{"name": "a hostile rifleman reads 1", "on": "field", "who": "side:Hostile:*Rifleman", "path": "X.V", "op": "==", "value": 1}, {"name": "a hostile rifleman reads 2", "on": "field", "who": "side:Hostile:*Rifleman", "path": "X.V", "op": "==", "value": 2}, {"name": "a friend reads 2", "on": "field", "who": "side:Friend", "path": "X.V", "op": "==", "value": 2}, {"name": "no such side", "on": "field", "who": "side:Martian", "path": "X.V", "op": ">", "value": 0}]}""", out var problems);
        Assert.Empty(problems);
        Assert.Equal(new[] { "*Rifleman" }, checks.Names().ToArray());   // a bare side names no cast member; the narrowed one validates its name
        var w = new FakeWorld().Unit("Squad 1 Rifleman", 11, 100, 0);
        w.Extra.Add((12, "Squad 1 Rifleman"));
        w.Comps[11]["EntityInfo"] = new JsonObject { ["ForceId"] = "Friend" };
        w.Comps[11]["X"] = new JsonObject { ["V"] = 2 };
        w.Comps[12] = new JsonObject { ["EntityInfo"] = new JsonObject { ["ForceId"] = "Hostile" }, ["X"] = new JsonObject { ["V"] = 1 } };
        var book = new ConditionBook(checks, w, 0);
        book.Observe(0.5);
        book.Finish(1);
        var v = book.Verdicts();
        Assert.True(v.Single(x => x.Name == "a hostile rifleman reads 1").Ok);
        Assert.False(v.Single(x => x.Name == "a hostile rifleman reads 2").Ok);    // the Friend of the same name is not on this side
        Assert.True(v.Single(x => x.Name == "a friend reads 2").Ok);
        Assert.False(v.Single(x => x.Name == "no such side").Ok);
    }

    /// <summary>
    /// ⭐⭐ RT-3 (R-4279) — the golden compares VISIBLE state: an internal blackboard / diagnostics component that differs (or a component
    /// added since the capture) is NOT a difference; a visible mode (<c>AnimalState</c>), a field the checks read (<c>Fuel.Litres</c>) and a
    /// position ARE; a golden from before the visible mode asks to be re-captured; and a golden difference is a WARNING — the run still
    /// PASSES. 🔴 Red-proofs: compare with <c>Compare</c> (the full one) ⇒ the blackboard line appears; keep the golden in <c>Passed</c> ⇒ red.
    /// </summary>
    [Fact]
    public void RT3_TheGolden_ComparesVisibleState_AndADifferenceIsAWarning()
    {
        var checks = Parse("""{ "runFor": 1, "golden": {"every": 1}, "expect": [{"name": "fuel", "on": "field", "who": "A", "path": "Fuel.Litres", "op": ">", "value": 0}] }""", out _);
        JsonObject Run(string blackboard, string mode, double litres, double x, bool addedComponent = false)
        {
            var w = new FakeWorld().Unit("A", 1, 100, x);
            w.Comps[1]["BlueprintBlackboard1024"] = new JsonObject { ["Bytes"] = blackboard };
            w.Comps[1]["AnimalState"] = new JsonObject { ["Mode"] = mode };
            w.Comps[1]["Fuel"] = new JsonObject { ["Litres"] = litres, ["Internal"] = blackboard };
            if (addedComponent) w.Comps[1]["RadarSignature"] = new JsonObject { ["Rcs"] = 3 };
            var g = new ScenarioGolden(w, checkPaths: checks.Paths());
            g.Snapshot(0);
            var book = new ConditionBook(checks, w, 0);
            book.Finish(0);
            return g.ToJson("s", 60, book);
        }
        var golden = Run("aa", "Calm", 10, 0);
        Assert.Empty(ScenarioGolden.CompareVisible(golden, Run("bb", "Calm", 10, 0, addedComponent: true)));   // internals and a new component: same
        Assert.Contains(ScenarioGolden.CompareVisible(golden, Run("aa", "Flee", 10, 0)), l => l.Contains("visible.AnimalState"));
        Assert.Contains(ScenarioGolden.CompareVisible(golden, Run("aa", "Calm", 4, 0)), l => l.Contains("visible.Fuel.Litres"));
        Assert.Contains(ScenarioGolden.CompareVisible(golden, Run("aa", "Calm", 10, 2)), l => l.Contains("units.A.position"));

        // a golden captured before the visible mode: compared on what it has, and asked to be re-captured
        var old = (JsonObject)golden.DeepClone();
        foreach (var snap in old["snapshots"]!.AsArray()) foreach (var u in snap!["units"]!.AsObject()) u.Value!.AsObject().Remove("visible");
        Assert.StartsWith("the golden predates", ScenarioGolden.CompareVisible(old, golden)[0]);

        // a difference is a WARNING: the run passes and says so
        var result = new VerifyResult { Golden = "different" };
        result.Verdicts.Add(new Verdict("fuel", true, 0, "field"));
        Assert.True(result.Passed);
        Assert.Single(result.Warnings);
        Assert.Single(result.ToJson()["warnings"]!.AsArray());
    }

    // ── ⭐ B-1 (CE-4801; DESIGN_Marksmanship_Training §14) — the TEST AIM: an offset on the target face and a seeded sway ─────────────────────────────────────────────

    /// <summary>The grammar: <c>control.aim</c> as <c>{at, offsetMm}</c> and <c>control.sway</c> parse to the row's fields; the old aim forms are untouched; a sway-only row is a control row.</summary>
    [Fact]
    public void B1_TheTestAim_Parses_AimObjectAndSway()
    {
        var c = Parse("""
            { "runFor": 10,
              "do": [{"at": 1, "control": {"aim": {"at": "Face", "offsetMm": [100, -20.5]}, "sway": {"amplitudeMil": 2, "hz": 0.7, "seed": 3}}},
                     {"at": 2, "control": {"aim": {"at": [10, 20]}}},
                     {"at": 3, "control": {"sway": null}},
                     {"at": 4, "control": {"sway": {"amplitudeMil": 0}}},
                     {"at": 5, "control": {"aim": "Face"}},
                     {"at": 6, "control": {"aim": [1, 2, 3]}}],
              "expect": [{"name": "s", "on": "shot", "by": "M"}] }
            """, out var problems);
        Assert.Empty(problems);
        var a = c.Do[0].Station!;
        Assert.Equal("Face", a.AimAt);
        Assert.Equal(new Vector2(100f, -20.5f), a.AimOffsetMm);
        Assert.True(a.SwaySet); Assert.Equal(2f, a.SwayAmplitudeMil); Assert.Equal(0.7f, a.SwayHz); Assert.Equal(3, a.SwaySeed);
        Assert.Equal(new Vector3(10f, 20f, 0f), c.Do[1].Station!.AimPoint); Assert.Null(c.Do[1].Station!.AimOffsetMm); Assert.False(c.Do[1].Station!.SwaySet);
        Assert.True(c.Do[2].Station!.SwaySet); Assert.Equal(0f, c.Do[2].Station!.SwayAmplitudeMil);   // null: stop
        Assert.True(c.Do[3].Station!.SwaySet); Assert.Equal(1, c.Do[3].Station!.SwaySeed);            // the seed defaults to 1
        Assert.Equal("Face", c.Do[4].Station!.AimAt); Assert.Null(c.Do[4].Station!.AimOffsetMm); Assert.False(c.Do[4].Station!.SwaySet);
        Assert.Equal(new Vector3(1f, 2f, 3f), c.Do[5].Station!.AimPoint);
    }

    /// <summary>The grammar names every mistake of the new forms.</summary>
    [Fact]
    public void B1_TheTestAim_Rejects_BadForms()
    {
        Parse("""
            { "runFor": 10,
              "do": [{"at": 1, "control": {"aim": {"offsetMm": [1, 2]}}},
                     {"at": 1, "control": {"aim": {"at": "F", "offsetMm": [1]}}},
                     {"at": 1, "control": {"aim": {"at": "F", "offset": [1, 2]}}},
                     {"at": 1, "control": {"sway": {"amplitudeMil": -1, "hz": 1}}},
                     {"at": 1, "control": {"sway": {"amplitudeMil": 2, "hz": 0}}},
                     {"at": 1, "control": {"sway": {"amplitudeMil": 2}}},
                     {"at": 1, "control": {"sway": {"amplitudeMil": 2, "hz": 1, "seed": 1.5}}},
                     {"at": 1, "control": {"sway": {"amplitudeMil": 2, "hz": 1, "wobble": 1}}},
                     {"at": 1, "control": {"sway": 5}}] }
            """, out var bad);
        Assert.Contains(bad, p => p.Contains("control.aim needs at", StringComparison.Ordinal));
        Assert.Equal(1, bad.Count(p => p.Contains("offsetMm is [x, y]", StringComparison.Ordinal)));
        Assert.Contains(bad, p => p.Contains("control.aim: unknown key 'offset'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("amplitudeMil is milliradians (>= 0)", StringComparison.Ordinal));
        Assert.Equal(2, bad.Count(p => p.Contains("control.sway.hz is a frequency (> 0)", StringComparison.Ordinal)));
        Assert.Contains(bad, p => p.Contains("control.sway.seed is a whole number", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("control.sway: unknown key 'wobble'", StringComparison.Ordinal));
        Assert.Contains(bad, p => p.Contains("control.sway is {amplitudeMil, hz, seed} or null", StringComparison.Ordinal));
    }

    /// <summary>The sway is bounded by its amplitude on each axis (mrad → rad), deterministic per seed, different between seeds, 0 at amplitude 0 — and allocates nothing.</summary>
    [Fact]
    public void B1_TestSway_IsBounded_Deterministic_SeedDependent_AndAllocatesNothing()
    {
        float maxYaw = 0f, maxPitch = 0f; bool seedsDiffer = false;
        for (int i = 0; i < 2000; i++)
        {
            double t = i * 0.013d;
            var (y, p) = TestSway.Angles(t, 2f, 1f, 3);
            Assert.Equal((y, p), TestSway.Angles(t, 2f, 1f, 3));
            maxYaw = MathF.Max(maxYaw, MathF.Abs(y)); maxPitch = MathF.Max(maxPitch, MathF.Abs(p));
            if (TestSway.Angles(t, 2f, 1f, 4) != (y, p)) seedsDiffer = true;
            Assert.Equal((0f, 0f), TestSway.Angles(t, 0f, 1f, 3));
        }
        Assert.InRange(maxYaw, 0.0019f, 0.002001f);       // 2 mrad, reached (the sine does swing the whole band)
        Assert.InRange(maxPitch, 0.0019f, 0.002001f);
        Assert.True(seedsDiffer);
        Assert.NotEqual(TestSway.Angles(0.37, 2f, 1f, 1), TestSway.Angles(0.37, 2f, 1f, 2));
        float sink = 0f;
        TestSway.Angles(1d, 2f, 1f, 3);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) sink += TestSway.Angles(i * 0.016d, 2f, 1f, 3).Yaw;
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.NotEqual(float.NaN, sink);
    }

    private static Vector3 LookDirection(EntityRepository w, ScriptedStation s, Entity device, double rel)
    {
        s.Frame(rel);
        w.Bus.SwapBuffers();
        foreach (var e in ((Fdp.ModuleHost.Abstractions.ISimulationView)w).ReadEvents<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>().ToArray())
            if (e.Device == device && (e.PoseMask & Fdp.Toolkit.Behavior.Devices.DeviceInputEvent.OrientationPresent) != 0) return Vector3.Transform(Vector3.UnitX, e.Orientation);
        return Vector3.Zero;
    }

    /// <summary>
    /// The offset lies on the plane facing the shooter: shooting down +x (Z-up), +x of the offset is his RIGHT (world -y) and +y is UP (+z) — read at the face's plane, 25 m out; an aim row resets
    /// the offset; the sway moves the look by at most its amplitude. 🔴 Red-proof: the right vector's sign flipped ⇒ the first assertion fails.
    /// </summary>
    [Fact]
    public void B1_TheTestAim_OffsetIsOnTheFace_RightAndUp_AndTheSwayIsBounded()
    {
        var (w, _, dev, s) = HandlesCabin();
        using var _w = w;
        s_handlesNow = 0d;
        var face = new Vector3(25f, 0f, 1f);
        Assert.Null(s.Control(new StationAction { Kind = "control", AimPoint = face, AimOffsetMm = new Vector2(100f, 0f) }, 0d));
        var d = LookDirection(w, s, dev, 0d);
        var hit = d * (25f / d.X);                                  // where the look crosses the face's plane
        Assert.Equal(-0.100f, hit.Y, 0.0005f);                      // +x = to the shooter's right = world -y when he looks down +x
        Assert.Equal(1.000f, hit.Z, 0.0005f);
        Assert.Null(s.Control(new StationAction { Kind = "control", AimPoint = face, AimOffsetMm = new Vector2(0f, 100f) }, 1d));
        hit = LookDirection(w, s, dev, 1d); hit *= 25f / hit.X;
        Assert.Equal(0f, hit.Y, 0.0005f);
        Assert.Equal(1.100f, hit.Z, 0.0005f);                       // +y = up
        Assert.Null(s.Control(new StationAction { Kind = "control", AimPoint = face }, 2d));   // an aim row without an offset resets it
        hit = LookDirection(w, s, dev, 2d); hit *= 25f / hit.X;
        Assert.Equal(0f, hit.Y, 0.0005f); Assert.Equal(1f, hit.Z, 0.0005f);
        // the sway: 2 mrad at 25 m = 50 mm per axis at most; a row without `sway` keeps it, `sway: null` stops it
        Assert.Null(s.Control(new StationAction { Kind = "control", SwaySet = true, SwayAmplitudeMil = 2f, SwayHz = 1f, SwaySeed = 3 }, 3d));
        float worst = 0f;
        for (int i = 0; i < 40; i++)
        {
            double t = 3d + i * 0.05d;
            hit = LookDirection(w, s, dev, t); hit *= 25f / hit.X;
            Assert.InRange(MathF.Abs(hit.Y), 0f, 0.0502f); Assert.InRange(MathF.Abs(hit.Z - 1f), 0f, 0.0502f);
            worst = MathF.Max(worst, MathF.Abs(hit.Y));
        }
        Assert.True(worst > 0.01f, $"the sway moved the look ({worst} m)");
        Assert.Null(s.Control(new StationAction { Kind = "control", SwaySet = true }, 5.5d));   // sway: null
        hit = LookDirection(w, s, dev, 5.55d); hit *= 25f / hit.X;
        Assert.Equal(0f, hit.Y, 0.0005f); Assert.Equal(1f, hit.Z, 0.0005f);
    }

    /// <summary>A steady frame under a sway allocates nothing (the look is rebuilt per frame — a struct, no object).</summary>
    [Fact]
    public void B1_TheTestAim_AFrameUnderSway_AllocatesNothing()
    {
        var (w, _, dev, s) = HandlesCabin();
        using var _w = w;
        s_handlesNow = 0d;
        Assert.Null(s.Control(new StationAction { Kind = "control", AimPoint = new Vector3(25f, 0f, 1f), AimOffsetMm = new Vector2(10f, 10f), SwaySet = true, SwayAmplitudeMil = 2f, SwayHz = 1f, SwaySeed = 3 }, 0d));
        for (int i = 0; i < 60; i++) { s.Frame(i * 0.016d); w.Bus.SwapBuffers(); }   // warm: first sends, buffers grown
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 60; i < 160; i++) { s.Frame(i * 0.016d); w.Bus.SwapBuffers(); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>The new grammar's problem messages and a sway's numbers are language-neutral: the parse and the look do not depend on the culture (cs-CZ: a decimal comma).</summary>
    [Fact]
    public void B1_TheTestAim_IsCultureInvariant()
    {
        var saved = (System.Globalization.CultureInfo.CurrentCulture, System.Globalization.CultureInfo.CurrentUICulture);
        try
        {
            var cz = new System.Globalization.CultureInfo("cs-CZ");
            System.Globalization.CultureInfo.CurrentCulture = cz; System.Globalization.CultureInfo.CurrentUICulture = cz;
            var c = Parse("""{ "runFor": 10, "do": [{"at": 1, "control": {"aim": {"at": "F", "offsetMm": [1.5, -2.25]}, "sway": {"amplitudeMil": 0.5, "hz": 0.7}}}], "expect": [{"name": "s", "on": "shot", "by": "M"}] }""", out var problems);
            Assert.Empty(problems);
            Assert.Equal(new Vector2(1.5f, -2.25f), c.Do[0].Station!.AimOffsetMm);
            Assert.Equal(0.7f, c.Do[0].Station!.SwayHz);
            Parse("""{ "runFor": 10, "do": [{"at": 1, "control": {"sway": {"amplitudeMil": -0.5, "hz": 0.7}}}] }""", out var bad);
            Assert.DoesNotContain(bad, p => p.Contains(',') && p.Contains("0,5"));   // no decimal comma in a message
            var a = TestSway.Angles(0.37d, 0.5f, 0.7f, 3);
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Assert.Equal(a, TestSway.Angles(0.37d, 0.5f, 0.7f, 3));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = saved.CurrentCulture; System.Globalization.CultureInfo.CurrentUICulture = saved.CurrentUICulture; }
    }

    /// <summary>
    /// ⭐ CE-3539 (DESIGN_Scenario_Regression §11.6) — a stick held <c>for</c> T is integrated over EXACTLY T at any frame rate: each value is integrated over the NEXT frame's dt, and the
    /// hold's last frame sends only the fraction left (<see cref="ScriptedStation.HoldScale"/>). 📐 The split's brain runs ~18 Hz: whole frames there left a 0.4 s slew away + 0.4 s slew
    /// back ±0.002 rad apart (dv-rws-point missed its truck at 600 m). Driven here at 60 Hz (the editor — a whole-frame hold is unchanged) and at a jittered 55 ms; 0.09 s (5.4 editor
    /// frames) is exact too. 🔴 Red-proof (compile): <c>HoldScale</c> returning 1 ⇒ the 18 Hz sum overshoots by up to a frame ⇒ red.
    /// </summary>
    [Theory]
    [InlineData(1.0 / 60, 0.4)]
    [InlineData(1.0 / 60, 0.09)]
    [InlineData(0.055, 0.4)]
    [InlineData(0.055, 0.09)]
    [InlineData(0.055, 1.333)]
    public void CE3539_AStickHeldForT_IsIntegratedOverExactlyT_AtAnyFrameRate(double frame, double hold)
    {
        var rng = new Random(7);
        double rel = 6.0, until = rel + hold, integrated = 0d;
        float liveDt = (float)frame;
        double nextDt = frame;
        while (rel < until - 1e-9)
        {
            float scale = ScriptedStation.HoldScale(rel, until, liveDt);   // the value sent on this frame …
            nextDt = frame == 1.0 / 60 ? frame : frame * (0.97 + 0.06 * rng.NextDouble());   // … integrated over the coming frame (the split's dt jitters a few %)
            integrated += scale * nextDt;
            rel += nextDt; liveDt = (float)nextDt;
        }
        Assert.InRange(integrated, hold - 0.04 * frame, hold + 0.04 * frame);   // within the dt jitter of ONE frame, never a whole frame
        if (frame == 1.0 / 60 && Math.Abs(hold * 60 - Math.Round(hold * 60)) < 1e-9)
            Assert.Equal(Math.Round(hold * 60), Math.Round(integrated * 60), 9);   // a whole-frame editor hold: every frame at the full value (unchanged)
        Assert.Equal(1f, ScriptedStation.HoldScale(rel, double.PositiveInfinity, liveDt));   // a hold with no end
    }

    /// <summary>⭐ <c>CE-2618</c> — a scenario's STORY never lives in checks.json <c>do</c> orders: a <c>do</c> row plays only under
    /// <c>--verify</c>, so a demo whose boats are sent by <c>do</c> rows stands idle in the editor, the cluster and Unreal (📌 the user's
    /// Unreal watch, `2026-12-27`: 12 of 13 scenarios did nothing). ⭐ The timed order belongs in a scenario Trigger
    /// (<c>scripts/do-orders-to-triggers.py</c>); a scenario whose orders ARE the test says so with
    /// <see cref="ChecksJson.OperatorOrdersKey"/>.</summary>
    [Fact]
    public void CE2618_NoScenarioCarriesItsStory_InTimedDoOrders()
    {
        string? root = AppContext.BaseDirectory;
        while (root is not null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "scenarios", "tests"))) root = System.IO.Path.GetDirectoryName(root);
        Assert.NotNull(root);
        var offenders = new List<string>();
        int files = 0;
        foreach (string f in System.IO.Directory.EnumerateFiles(System.IO.Path.Combine(root!, "scenarios"), ChecksJson.FileName, System.IO.SearchOption.AllDirectories))
        {
            files++;
            if (JsonNode.Parse(System.IO.File.ReadAllText(f)) is not JsonObject json) continue;
            var rows = ChecksJson.StoryOrderRows(json);
            if (rows.Count > 0) offenders.Add($"{System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(f))}: {string.Join("; ", rows)}");
        }
        Assert.True(files > 100, $"walked only {files} checks.json — wrong root?");
        Assert.True(offenders.Count == 0, $"{offenders.Count} scenario(s) carry their story in timed do orders (convert with scripts/do-orders-to-triggers.py, "
            + $"or mark \"{ChecksJson.OperatorOrdersKey}\": \"<why>\" when the orders ARE the test):\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void CE2618_StoryOrderRows_NamesTimedOrders_NotAnchoredOnes_NorOtherRows_AndHonoursTheOptOut()
    {
        var json = JsonNode.Parse("""
            { "do": [
              { "name": "go", "at": 2, "order": { "who": "Boat", "kind": "move", "x": 1, "y": 2 } },
              { "at": 5, "order": { "who": "Boat", "kind": "behavior", "behavior": "MoveToLocation" } },
              { "at": "taxi+1", "order": { "who": "Truck", "kind": "behavior", "behavior": "MoveToLocation" } },
              { "at": 3, "after": "x", "order": { "who": "Truck", "kind": "behavior", "behavior": "MoveToLocation" } },
              { "at": 4, "set": { "who": "Truck" } }
            ] }
            """)!.AsObject();
        Assert.Equal(new[] { "do[0] go", "do[1] Boat" }, ChecksJson.StoryOrderRows(json));
        json[ChecksJson.OperatorOrdersKey] = "the order's refusal is the test";
        Assert.Empty(ChecksJson.StoryOrderRows(json));
        var problems = new List<string>();
        ChecksJson.Parse(json, "t", problems);
        Assert.DoesNotContain(problems, p => p.Contains(ChecksJson.OperatorOrdersKey));   // the opt-out key is part of the grammar
    }
}

