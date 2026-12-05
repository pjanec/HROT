using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hrot.Editor.Director;
using Hrot.UI.Common.Map3D.Director;
using Fdp.Core;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-3525 (docs/DESIGN_Scenario_Regression.md §11.6) — the live verify driver: the SAME ScenarioVerification judging a checks.json ON THE BRAIN node, ticked once per frame by the
/// node, over a clock the node owns. 🔴 Red-proofs (compile): <c>Tick</c> not calling <c>Observe</c> ⇒ the expectation is never judged ⇒
/// <c>ARunIsJudgedFromTheNodesClock…</c> red; the wall limit dropped ⇒ <c>AStalledClockEndsWithAProblem</c> red.
/// </summary>
public sealed class LiveVerifyDriverTests
{
    private sealed class World : IVerifyWorld
    {
        EntityRepository? IVerifyWorld.World => null;
        public IShotWorld Units { get; } = new FakeUnits();
        public double Level = 100;   // unit A's Health.Current — the test moves it during the run
        public int Begun, Ended;
        public readonly JsonArray ShotRows = new();
        public string? BehaviourName(int hash) => null;
        public JsonObject? Components(int id) => id == 1000 ? new JsonObject { ["Health"] = new JsonObject { ["Current"] = Level } } : null;
        public IReadOnlyList<(int Id, string Name)> Named() => new[] { (1000, "A") };
        public string? NameOfEntityIndex(int index) => null;
        public bool ThrowOnShots;
        public JsonArray Shots() => ThrowOnShots ? throw new System.Text.Json.JsonException("empty answer") : (JsonArray)ShotRows.DeepClone();
        public JsonArray Blasts() => new();
        public string? SetComponent(int networkId, string component, JsonObject patch) => null;
        public void BeginTrainingRun() => Begun++;
        public void EndTrainingRun() => Ended++;
        public bool Review;   // ⭐ CE-3545 — a review (DAR) is up
        bool IVerifyWorld.InReview => Review;
    }

    private sealed class FakeUnits : IShotWorld
    {
        public int? Resolve(string who) => who == "A" ? 1000 : null;
        public System.Numerics.Vector3? PositionOf(int networkId) => null;
        public IReadOnlyCollection<string> Names => new[] { "A" };
    }

    private static (ScenarioChecks? Checks, IReadOnlyList<string> Problems) Load(string name)
    {
        if (name == "mid")
        {
            var pr = new List<string>();   // a value that holds ONLY inside its window: 40 between 0.4 and 1.2 s, back to 100 afterwards
            return (ChecksJson.Parse((JsonObject)JsonNode.Parse("""{"runFor":2,"expect":[{"name":"held mid-run","on":"field","who":"A","path":"Health.Current","op":"==","value":40,"after":0.4,"before":1.2}]}""")!, name, pr), pr);
        }
        if (name == "snapback")
        {
            var pr = new List<string>();   // ⭐ CE-3546 — the dv-ltd-procedure shape: nothing LIVE (70) at the paused instant, and the live state right after it
            return (ChecksJson.Parse((JsonObject)JsonNode.Parse("""{"runFor":2,"do":[{"name":"paused","at":0.5,"pause":{"frames":6}}],"expect":[{"name":"nothing live at the paused instant","never":{"on":"field","who":"A","path":"Health.Current","op":"==","value":70},"after":"paused","before":"paused"},{"name":"live right after it","on":"field","who":"A","path":"Health.Current","op":"==","value":70,"after":"paused+0.01","before":"paused+0.5"}]}""")!, name, pr), pr);
        }
        if (name == "paused")
        {
            var pr = new List<string>();   // ⭐ CE-3536 — a do: pause and a row judged on its 2nd paused frame: 40 holds only while the cluster's clock really stands
            return (ChecksJson.Parse((JsonObject)JsonNode.Parse("""{"runFor":2,"do":[{"name":"paused","at":0.5,"pause":{"frames":6}}],"expect":[{"name":"held on paused frame 2","atPausedFrame":2,"on":"field","who":"A","path":"Health.Current","op":"==","value":40}]}""")!, name, pr), pr);
        }
        if (name != "demo") return (null, new[] { $"no checks.json for '{name}'" });
        var problems = new List<string>();
        var c = ChecksJson.Parse((JsonObject)JsonNode.Parse("""{"runFor":2,"expect":[{"name":"a round","on":"shot","n":1}]}""")!, name, problems);
        return (c, problems);
    }

    [Fact]
    public void ARunIsJudgedFromTheNodesClock_NotTheWall_AndKeepsItsVerdictsAfterwards()
    {
        var w = new World(); double clock = 100;   // the node's sim time does not start at 0 — t0 is where Start found it
        var d = new LiveVerifyDriver(w, () => clock, Load);
        Assert.Contains("no checks.json", d.Start("missing"));
        Assert.Equal("idle", d.Status()["state"]!.ToString());
        Assert.Null(d.Start("demo"));
        Assert.Equal(1, w.Begun);
        Assert.Contains("already running", d.Start("demo"));   // one run at a time
        clock = 100.5; d.Tick();
        Assert.Equal("running", d.Status()["state"]!.ToString());
        Assert.Equal(0.5, (double)d.Status()["rel"]!, 3);
        w.ShotRows.Insert(0, new JsonObject { ["seq"] = 1L, ["firedAt"] = 101.0, ["shooter"] = 7, ["outcome"] = "Miss" });
        clock = 101.5; d.Tick();
        clock = 102.0; d.Tick();   // rel == runFor ⇒ finished
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        Assert.True((bool)s["passed"]!, s.ToJsonString());
        var verdict = Assert.Single(((JsonArray)s["verdicts"]!).OfType<JsonObject>(), v => v["name"]!.ToString() == "a round");
        Assert.True((bool)verdict["ok"]!);
        Assert.Equal(1, w.Ended);   // the run's training host is released
        Assert.Null(d.Start("demo"));   // and a new run may begin
    }

    [Fact]
    public void ARunWhoseExpectationNeverHolds_FailsWithTheVerdictNamed()
    {
        var w = new World(); double clock = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load);
        Assert.Null(d.Start("demo"));
        for (clock = 0.5; clock <= 2.0; clock += 0.5) d.Tick();   // no round is ever fired
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        Assert.False((bool)s["passed"]!);
    }

    [Fact]
    public void AStalledClockEndsWithAProblem_NotAnEndlessRun()
    {
        var w = new World(); double clock = 5; var now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);
        var d = new LiveVerifyDriver(w, () => clock, Load, () => now);
        Assert.Null(d.Start("demo"));
        d.Tick(); Assert.Equal("running", d.Status()["state"]!.ToString());
        now = now.AddSeconds(120 + 6 * 2 + 1);   // the clock never moved
        d.Tick();
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        Assert.False((bool)s["passed"]!);
        Assert.Contains("wall limit", ((JsonArray)s["problems"]!).Select(p => p!.ToString()).Single(x => x.Contains("wall limit")));
    }

    /// <summary>🔴 Red-proof (compile): <c>Tick</c> not calling <c>Observe</c> ⇒ the per-frame sample is never taken ⇒ the value that held only mid-run is judged at the END (100) ⇒ red. A windowed
    /// (<c>after</c> / <c>before</c>) row is exactly what the cluster's time rows are.</summary>
    [Fact]
    public void AValueThatHoldsOnlyMidRun_IsSeenBecauseEveryFrameIsObserved()
    {
        var w = new World(); double clock = 10;
        var d = new LiveVerifyDriver(w, () => clock, Load);
        Assert.Null(d.Start("mid"));
        foreach (var (at, level) in new[] { (0.25, 100d), (0.5, 40d), (0.75, 40d), (1.0, 40d), (1.5, 100d), (2.0, 100d) })
        {
            clock = 10 + at; w.Level = level; d.Tick();
        }
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        var verdict = Assert.Single(((JsonArray)s["verdicts"]!).OfType<JsonObject>(), v => v["name"]!.ToString() == "held mid-run");
        Assert.True((bool)verdict["ok"]!, s.ToJsonString());
        Assert.True((bool)s["passed"]!);
    }

    /// <summary>🔴 Red-proof (compile): the try / catch in <c>Tick</c> removed ⇒ the exception escapes into the node's frame ⇒ red. A node's frame is FATAL on an exception; a verify run must never kill the node it judges
    /// (found by a split run: the muscle's empty answer threw out of <c>Shots()</c> and took the brain down).</summary>
    [Fact]
    public void AWorldThatThrows_EndsTheRunFailedWithTheCauseNamed_AndNeverEscapesTheNodesFrame()
    {
        var w = new World(); double clock = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load);
        Assert.Null(d.Start("demo"));
        w.ThrowOnShots = true;   // the muscle answers nothing from now on
        clock = 0.5;
        d.Tick();   // must not throw
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        Assert.False((bool)s["passed"]!);
        Assert.Contains(((JsonArray)s["problems"]!).Select(p => p!.ToString()), p => p.Contains("JsonException") && p.Contains("empty answer"));
        Assert.Equal(1, w.Ended);
    }

    /// <summary>
    /// ⭐ The editor tier steps every frame itself, past the exercise's end; a live cluster's clock stops at <c>exercise.pause-on-end</c> (ON by default) and a row timed after the end (the debrief close) never gets its
    /// sim time. The driver holds pause-on-end OFF for the run and puts it back. 🔴 Red-proof (compile): <c>HoldPauseOnEndOff</c> not called ⇒ the feature stays ON during the run ⇒ red.
    /// </summary>
    [Fact]
    public void ARun_HoldsPauseOnEndOff_AndPutsItBack()
    {
        var f = new Hrot.Common.Infrastructure.NodeFeatures(new Hrot.Common.Infrastructure.FeatureRegistry(new[] { Hrot.AI.Behaviors.Brains.Objectives.ExercisePauseOnEndSystem.Feature }), Fdp.Core.NodeRole.Brain);
        const string id = Hrot.AI.Behaviors.Brains.Objectives.ExercisePauseOnEndSystem.FeatureId;
        Assert.True(f.On(id));   // ON by default
        var w = new World(); double clock = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load) { FeaturesOf = () => f };
        Assert.Null(d.Start("demo"));
        Assert.False(f.On(id));   // off for the run: time keeps coming after the end
        clock = 1; d.Tick(); Assert.False(f.On(id));
        clock = 2; d.Tick();      // runFor reached
        Assert.Equal("done", d.Status()["state"]!.ToString());
        Assert.True(f.On(id));    // put back
    }

    /// <summary>
    /// ⭐ CE-3536 (DESIGN_Scenario_Regression §11.6) — a <c>do: pause</c> on a live node PAUSES THE CLUSTER: the driver asks once, counts paused frames only once the sim time
    /// has stood <see cref="LiveVerifyDriver.StandingFrames"/> frames (the pause lands on the barrier a few frames late), spends them, and resumes the pause it made. The fake
    /// cluster lands the pause 2 frames after the ask; the value is 40 only while the clock really stands. 🔴 Red-proof (compile): <c>HoldThePause</c> not called ⇒ nobody
    /// asks to pause, the frames count at once while the clock runs (100) and the paused frames are never spent ⇒ red (no pause asked; the row fails).
    /// </summary>
    [Fact]
    public void ADoPause_PausesTheCluster_JudgesItsFramesWhileTheClockStands_AndResumes()
    {
        var w = new World(); double clock = 10; bool asked = false, paused = false; int lag = 0, pauses = 0, resumes = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load)
        {
            ClockPaused = () => asked, PauseClock = () => { asked = true; lag = 2; pauses++; }, ResumeClock = () => { asked = paused = false; resumes++; },
        };
        Assert.Null(d.Start("paused"));
        for (int frame = 0; frame < 400 && d.Running; frame++)
        {
            if (asked && !paused && --lag < 0) paused = true;   // the pause lands on the cluster's barrier, 2 frames after the ask
            if (!paused) clock += 1.0 / 60;
            w.Level = paused ? 40 : 100;
            d.Tick();
        }
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        Assert.Equal(1, pauses);
        Assert.Equal(1, resumes);   // the pause it made, resumed once its frames were spent
        Assert.False(asked);
        var verdict = Assert.Single(((JsonArray)s["verdicts"]!).OfType<JsonObject>(), v => v["name"]!.ToString() == "held on paused frame 2");
        Assert.True((bool)verdict["ok"]!, s.ToJsonString());
    }

    /// <summary>
    /// ⭐ CE-3546 (DESIGN_Scenario_Regression §11.6) — the master freezes its clock when it HANDLES a pause and each node snaps back to that instant when the event arrives
    /// (measured on the split: 96.547 → 96.373 s). The run's axis follows the cluster back, so the frames re-lived after the resume are new LIVE frames after the paused instant —
    /// never frames "standing at" it. The fake cluster lands the pause 3 frames after the ask, 0.1 s back; the world reads 70 (live, like a designation) after the resume.
    /// 🔴 Red-proof (compile): the <c>ClusterPauseSnappedBack</c> call removed ⇒ the CE-6513 clamp holds the re-lived frames at the overrun, the standing-frame rule samples them at
    /// the paused instant ⇒ "nothing live at the paused instant" red.
    /// </summary>
    [Fact]
    public void AClusterPauseThatSnapsBack_IsFollowed_SoTheReLivedFramesAreNotThePausedInstant()
    {
        var w = new World(); double clock = 10; bool asked = false, paused = false, resumed = false; int lag = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load)
        {
            ClockPaused = () => asked, PauseClock = () => { asked = true; lag = 3; }, ResumeClock = () => { asked = paused = false; resumed = true; },
        };
        Assert.Null(d.Start("snapback"));
        for (int frame = 0; frame < 400 && d.Running; frame++)
        {
            if (asked && !paused && --lag < 0) { paused = true; clock -= 0.1; }   // the master's earlier instant
            if (!paused) clock += 1.0 / 60;
            w.Level = paused ? 40 : resumed ? 70 : 100;
            d.Tick();
        }
        var s = d.Status();
        Assert.Equal("done", s["state"]!.ToString());
        foreach (var v in ((JsonArray)s["verdicts"]!).OfType<JsonObject>()) Assert.True((bool)v["ok"]!, s.ToJsonString());
        Assert.Equal(2, ((JsonArray)s["verdicts"]!).Count);
    }

    /// <summary>⭐ CE-3536 — a cluster ALREADY paused (by a user) is not paused again and is not resumed by the run: a user's pause outlives the run's.</summary>
    [Fact]
    public void ADoPause_OnAClusterAlreadyPaused_LeavesTheUsersPause()
    {
        var w = new World(); double clock = 10; bool userPaused = false; int pauses = 0, resumes = 0;
        var d = new LiveVerifyDriver(w, () => clock, Load)
        {
            ClockPaused = () => userPaused, PauseClock = () => pauses++, ResumeClock = () => resumes++,
        };
        Assert.Null(d.Start("paused"));
        for (int frame = 0; frame < 400 && d.Running; frame++)
        {
            if (clock >= 10.4) userPaused = true;   // the user paused just before the run's pause is due; nothing resumes it
            if (!userPaused) clock += 1.0 / 60;
            w.Level = userPaused ? 40 : 100;
            d.Tick();
            if (frame == 200) { Assert.Equal(0, pauses); Assert.Equal(0, resumes); break; }
        }
        Assert.Equal(0, pauses);
        Assert.Equal(0, resumes);
    }
    /// <summary>
    /// ⭐ CE-3545 — a review opened from a RUNNING live run returns to live PAUSED at L (Replay Time Axis §3c); a live driver steps no clock, so it resumes the cluster
    /// after the return — and asks again when the master's snap to L pauses it once more — and the run reaches runFor. Red with FollowTheReview skipped (rel stands at L).
    /// </summary>
    [Fact]
    public void AReviewFromARunningRun_ReturnsPaused_TheDriverResumesIt_AndTheRunFinishes()
    {
        var w = new World(); double clock = 10; bool paused = false; int resumes = 0, frame = 0; var now = new DateTime(2026, 12, 5);
        var d = new LiveVerifyDriver(w, () => clock, Load, () => now)
        {
            ClockPaused = () => paused, PauseClock = () => paused = true, ResumeClock = () => { resumes++; paused = false; },
        };
        Assert.Null(d.Start("demo"));
        int snapAt = -1;
        for (; frame < 2000 && d.Running; frame++)
        {
            if (frame == 30) paused = true;                 // the review pauses the live run on the barrier …
            if (frame == 34) w.Review = true;               // … then the mode turns Review
            if (frame == 94) w.Review = false;              // back to live — PAUSED at L (the design)
            if (resumes == 1 && snapAt < 0) { snapAt = frame; }
            if (snapAt >= 0 && frame == snapAt + 2) paused = true;   // the master's snap to L lands a few frames later and pauses again
            if (!paused) clock += 1.0 / 60;
            now += TimeSpan.FromSeconds(1.0 / 60);
            d.Tick();
        }
        Assert.False(d.Running);
        Assert.True(resumes >= 2, $"resumed {resumes}×");
        Assert.True(d.Status()["passed"] is not null);
        Assert.Equal(2.0, (double)d.Status()["rel"]!, 1);
    }

    /// <summary>⭐ CE-3545 — a clock the USER had paused before the review stays paused after it: the driver resumes only a review that interrupted a running clock.</summary>
    [Fact]
    public void AReviewFromAUserPausedClock_IsNotResumed()
    {
        var w = new World(); double clock = 10; bool paused = false; int resumes = 0; var now = new DateTime(2026, 12, 5);
        var d = new LiveVerifyDriver(w, () => clock, Load, () => now)
        {
            ClockPaused = () => paused, PauseClock = () => paused = true, ResumeClock = () => { resumes++; paused = false; },
        };
        Assert.Null(d.Start("demo"));
        for (int frame = 0; frame < 700; frame++)
        {
            if (frame == 30) paused = true;                 // the user pauses …
            if (frame == 400) w.Review = true;              // … and opens a review 6 s later
            if (frame == 460) w.Review = false;
            if (!paused) clock += 1.0 / 60;
            now += TimeSpan.FromSeconds(1.0 / 60);
            d.Tick();
        }
        Assert.Equal(0, resumes);
        Assert.True(d.Running);
    }
    /// <summary>⭐ CE-3545 — a cluster that UNLOADS mid-run (a closed debrief ends the episode) ends the run at the unload, said in the result; red with the Idle check skipped (the run waits for runFor).</summary>
    [Fact]
    public void AClusterThatUnloads_EndsTheRunAtTheUnload_AndSaysSo()
    {
        var w = new World(); double clock = 10; bool idle = false; var now = new DateTime(2026, 12, 5);
        var d = new LiveVerifyDriver(w, () => clock, Load, () => now) { ClusterIdle = () => idle };
        Assert.Null(d.Start("demo"));
        for (int frame = 0; frame < 1000 && d.Running; frame++)
        {
            if (frame == 30) idle = true;        // a step's reload passes through Idle (0.4 s) — the run goes on
            if (frame == 54) idle = false;
            if (frame == 60) idle = true;        // unloaded for good; its clock stands
            if (!idle) clock += 1.0 / 60;
            now += TimeSpan.FromSeconds(1.0 / 60);
            d.Tick();
            if (frame == 200) Assert.True(d.Running);   // 2.3 s Idle: not yet
        }
        Assert.False(d.Running);
        Assert.Equal(36.0 / 60, (double)d.Status()["unloadedAt"]!, 2);   // 30 frames before the reload + 6 after it
    }

    /// <summary>⭐ CE-3545 — Idle from the start (never loaded) does not end the run: only an UNLOAD after a loaded stretch does.</summary>
    [Fact]
    public void AClusterIdleFromTheStart_DoesNotEndTheRun()
    {
        var w = new World(); double clock = 10;
        var d = new LiveVerifyDriver(w, () => clock, Load) { ClusterIdle = () => true };
        Assert.Null(d.Start("demo"));
        for (int frame = 0; frame < 60; frame++) d.Tick();
        Assert.True(d.Running);
    }
}
