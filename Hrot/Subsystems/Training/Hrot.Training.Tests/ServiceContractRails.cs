using System.Globalization;
using System.Text.RegularExpressions;
using Hrot.Training.Contracts;
using Hrot.Training.Testing;

namespace Hrot.Training.Tests;

/// <summary>H-1 — the ITrainingService contract and its in-memory fake (DESIGN_Training_Data_And_Rules §21).</summary>
public class ServiceContractRails
{
    private static (FakeTrainingService Svc, FakeClock Clock) Make()
    {
        var clock = new FakeClock();
        var seed = new FakeSeed(
            new[]
            {
                new FakeTrainee("CZ-1", "k1", "Pvt. Adam Král", "2coy", "111111"),
                new FakeTrainee("CZ-2", "k2", "Pvt. Jan Dvořák", "2coy", "222222"),
            },
            new[] { new FakeStation("lane-3"), new FakeStation("lane-5"), new FakeStation("cabin-2"), new FakeStation("off", false) },
            new[] { new FakeReplica("R-1", "rifle", 650), new FakeReplica("R-2", "rifle", 650), new FakeReplica("R-OFF", "rifle", 650, false) });
        return (new FakeTrainingService(clock, seed), clock);
    }

    private static CheckInRequest Req(string id, string station, string who, params string[] replicas) =>
        new(id, station, who, null, replicas, null, CheckInMode.SelfTraining);

    private static Result<CheckInInfo> CheckIn(FakeTrainingService s, CheckInRequest r) => s.CheckInAsync(r).R();

    [Fact]
    public void Fake_CheckIn_Idempotent_ByRequestId()
    {
        var (s, clock) = Make();
        var first = CheckIn(s, Req("req-1", "lane-3", "CZ-1", "R-1"));
        Assert.True(first.Ok);
        Assert.Equal("ci-0001", first.Value!.CheckIn);
        Assert.Equal("ready", first.Value.State);
        Assert.Equal(clock.UtcNow, first.Value.CheckedInUtc);
        Assert.Equal(new TraineeInfo("k1", "CZ-1", "Pvt. Adam Král", "2coy"), first.Value.Trainee);
        Assert.Equal(650, first.Value.Replicas.Single().DeviceType);

        clock.Advance(TimeSpan.FromMinutes(5));
        var retry = CheckIn(s, Req("req-1", "lane-3", "CZ-1", "R-1"));   // a lost answer, retried: the SAME check-in, not a second one, not "busy"
        Assert.True(retry.Ok);
        Assert.Equal(first.Value, retry.Value);
        Assert.Equal("ci-0002", CheckIn(s, Req("req-2", "lane-5", "CZ-2", "R-2")).Value!.CheckIn);   // no id was burnt by the retry
        Assert.Equal(new[] { "CheckIn req-1 @lane-3", "CheckIn req-1 @lane-3", "CheckIn req-2 @lane-5" }, s.Calls.ToArray());
    }

    [Fact]
    public void Fake_ReplicaBusy()
    {
        var (s, _) = Make();
        Assert.True(CheckIn(s, Req("a", "lane-3", "CZ-1", "R-1")).Ok);

        var busy = CheckIn(s, Req("b", "lane-5", "CZ-2", "R-1"));
        Assert.False(busy.Ok);
        Assert.Equal(RefusalCode.ReplicaBusy, busy.Refusal!.Code);
        Assert.Contains("R-1", busy.Refusal.Message); Assert.Contains("Pvt. Adam Král", busy.Refusal.Message); Assert.Contains("lane-3", busy.Refusal.Message);

        // a refusal holds nothing: nothing was taken from the free replica named beside the busy one, and no id was burnt
        var both = CheckIn(s, Req("c", "lane-5", "CZ-2", "R-2", "R-1"));
        Assert.Equal(RefusalCode.ReplicaBusy, both.Refusal!.Code);
        var ok = CheckIn(s, Req("d", "lane-5", "CZ-2", "R-2"));
        Assert.True(ok.Ok); Assert.Equal("ci-0002", ok.Value!.CheckIn);

    }

    [Fact]
    public void Fake_CheckIn_Refusals()
    {
        var (s, _) = Make();
        Assert.Equal(RefusalCode.UnknownStation, CheckIn(s, Req("1", "nowhere", "CZ-1")).Refusal!.Code);
        Assert.Equal(RefusalCode.StationInactive, CheckIn(s, Req("2", "off", "CZ-1")).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownTrainee, CheckIn(s, Req("3", "lane-3", "CZ-9")).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownReplica, CheckIn(s, Req("4", "lane-3", "CZ-1", "R-9")).Refusal!.Code);
        Assert.Equal(RefusalCode.ReplicaInactive, CheckIn(s, Req("5", "lane-3", "CZ-1", "R-OFF")).Refusal!.Code);
        Assert.Equal(RefusalCode.WrongPin, CheckIn(s, Req("6", "lane-3", "CZ-1") with { Pin = "000000" }).Refusal!.Code);
        Assert.True(CheckIn(s, Req("7", "lane-3", "CZ-1") with { Pin = "111111" }).Ok);
        Assert.Equal(RefusalCode.SessionElsewhere, CheckIn(s, Req("8", "lane-5", "CZ-1")).Refusal!.Code);

        // a cabin: one holder per position
        var driver = CheckIn(s, Req("9", "cabin-2", "CZ-2") with { Position = "Driver" });
        Assert.Equal("Driver", driver.Value!.Position!.Name);
        var (s2, _) = Make();
        Assert.True(CheckIn(s2, Req("a", "cabin-2", "CZ-1") with { Position = "Driver" }).Ok);
        var taken = CheckIn(s2, Req("b", "cabin-2", "CZ-2") with { Position = "Driver" });
        Assert.Equal(RefusalCode.PositionTaken, taken.Refusal!.Code);
        Assert.Contains("Pvt. Adam Král", taken.Refusal.Message);
        Assert.True(CheckIn(s2, Req("c", "cabin-2", "CZ-2") with { Position = "Gunner" }).Ok);
    }

    [Fact]
    public void Fake_ValidateCheckIn()
    {
        var (s, _) = Make();
        string ci = CheckIn(s, Req("a", "lane-3", "CZ-1", "R-1")).Value!.CheckIn;

        var ok = s.ValidateCheckInAsync(ci, "lane-3").R();
        Assert.True(ok.Ok);
        Assert.Equal(ci, ok.Value!.CheckIn);
        Assert.Equal("k1", ok.Value.Trainee.Key);

        var elsewhere = s.ValidateCheckInAsync(ci, "lane-5").R();                                   // right check-in, wrong station
        Assert.Equal(RefusalCode.CheckInElsewhere, elsewhere.Refusal!.Code);
        Assert.Equal(RefusalCode.NotCheckedIn, s.ValidateCheckInAsync("ci-9999", "lane-3").R().Refusal!.Code);

        Assert.True(s.CheckOutAsync(ci, "done").R().Ok);
        Assert.Equal(RefusalCode.CheckedOut, s.ValidateCheckInAsync(ci, "lane-3").R().Refusal!.Code);   // after check-out
        Assert.Equal("ValidateCheckIn ci-0001 @lane-3", s.Calls[1]);
    }

    /// <summary>⭐ FS-G6 FR-4 — the fake records ReportReplica on the check-in like the embedded service (the contract suite runs the same story over embedded and HTTP).</summary>
    [Fact]
    public void Fake_ReportReplica_RecordsLostOnTheCheckIn()
    {
        var (s, _) = Make();
        var ci = CheckIn(s, Req("a", "lane-3", "CZ-1", "R-1")).Value!;
        Assert.True(s.ReportReplicaAsync(ci.CheckIn, "R-1", true).R().Ok);
        Assert.True(s.ValidateCheckInAsync(ci.CheckIn, "lane-3").R().Value!.Replicas.Single().Lost);
        Assert.True(s.ReportReplicaAsync(ci.CheckIn, "R-1", false).R().Ok);
        Assert.False(s.ValidateCheckInAsync(ci.CheckIn, "lane-3").R().Value!.Replicas.Single().Lost);
        Assert.Equal(RefusalCode.UnknownReplica, s.ReportReplicaAsync(ci.CheckIn, "R-2", true).R().Refusal!.Code);
        Assert.Equal(RefusalCode.NotCheckedIn, s.ReportReplicaAsync("ci-9999", "R-1", true).R().Refusal!.Code);
        Assert.Contains("ReportReplica ci-0001 R-1 lost", s.Calls.ToArray());
    }

    [Fact]
    public void Fake_ReportDeparture_FreesReplicas()
    {
        var (s, clock) = Make();
        string ci = CheckIn(s, Req("a", "lane-3", "CZ-1", "R-1", "R-2")).Value!.CheckIn;
        Assert.Equal(RefusalCode.ReplicaBusy, CheckIn(s, Req("b", "lane-5", "CZ-2", "R-1")).Refusal!.Code);

        Assert.True(s.ReportDepartureAsync(ci, "NodeDeparted").R().Ok);
        Assert.Equal(RefusalCode.CheckedOut, s.ValidateCheckInAsync(ci, "lane-3").R().Refusal!.Code);   // the check-in is closed
        Assert.True(CheckIn(s, Req("b", "lane-5", "CZ-2", "R-1", "R-2")).Ok);                              // both replicas are free again
        Assert.True(s.ReportDepartureAsync(ci, "again").R().Ok);                                        // idempotent
        Assert.Equal(RefusalCode.NotCheckedIn, s.ReportDepartureAsync("ci-9999", "x").R().Refusal!.Code);
        Assert.Contains("ReportDeparture ci-0001 NodeDeparted", s.Calls.ToArray());

        // and the same freeing through a normal check-out, which also reports what it released
        var (s2, _) = Make();
        string c2 = CheckIn(s2, Req("a", "lane-3", "CZ-1", "R-1")).Value!.CheckIn;
        var res = s2.CheckOutAsync(c2, "returned the weapon").R().Value!;
        Assert.Equal(new[] { "R-1" }, res.Released);
        Assert.Null(res.Attempt);
        Assert.Equal(RefusalCode.CheckedOut, s2.CheckOutAsync(c2, "again").R().Refusal!.Code);
        Assert.True(CheckIn(s2, Req("b", "lane-5", "CZ-2", "R-1")).Ok);
        clock.Advance(TimeSpan.Zero);
    }

    [Fact]
    public async Task Fake_WaitCheckIn_CompletesOnCheckIn()
    {
        var (s, _) = Make();
        var wait = s.WaitCheckInAsync("lane-3");
        Assert.False(wait.IsCompleted);
        var other = s.WaitCheckInAsync("lane-5");

        Assert.True(CheckIn(s, Req("a", "lane-3", "CZ-1", "R-1")).Ok);
        var got = await wait.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("ci-0001", got.Value!.CheckIn);
        Assert.False(other.IsCompleted);                                                    // another station's wait is untouched

        var next = s.WaitCheckInAsync("lane-3", "ci-0001");                                  // the cursor: after the one already seen
        Assert.False(next.IsCompleted);
        Assert.True(CheckIn(s, Req("b", "lane-3", "CZ-2", "R-2")).Ok);
        Assert.Equal("ci-0002", (await next.WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);

        // a check-in made BEFORE the wait is returned at once, once
        Assert.True(CheckIn(s, Req("c", "lane-5", "CZ-1")).Ok == false);                    // (CZ-1 is at lane-3: refused, so nothing waits for lane-5)
        Assert.False(other.IsCompleted);

        // the token is honoured
        using var cts = new CancellationTokenSource();
        var cancellable = s.WaitCheckInAsync("cabin-2", ct: cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancellable);
        Assert.True((await s.WaitCheckInAsync("nowhere")).Refusal!.Code == RefusalCode.UnknownStation);
    }

    [Fact]
    public void Fake_WaitCheckIn_ReturnsAnExistingCheckInAtOnce()
    {
        var (s, _) = Make();
        CheckIn(s, Req("a", "lane-3", "CZ-1"));
        var w = s.WaitCheckInAsync("lane-3");
        Assert.True(w.IsCompleted);
        Assert.Equal("ci-0001", w.R().Value!.CheckIn);
        Assert.True(s.WaitCheckInAsync("lane-3").IsCompleted);                              // no delivered state: asked again, it answers again
        Assert.False(s.WaitCheckInAsync("lane-3", "ci-0001").IsCompleted);                  // …until the caller says it has SEEN it
    }

    [Fact]
    public void Fake_Session_And_Attempts()
    {
        var (s, _) = Make();
        Assert.Equal(RefusalCode.WrongPin, s.LogInAsync("CZ-1", "000000", "lane-3").R().Refusal!.Code);
        var tok = s.LogInAsync("CZ-1", "111111", "lane-3").R().Value!.Token;
        Assert.Equal("s-0001", tok.Value);
        Assert.Empty(s.GetAreasAsync(tok).R().Value!);
        Assert.Empty(s.GetOfferAsync(tok, "navigation").R().Value!.Steps);
        Assert.Empty(s.GetProgressAsync(tok).R().Value!.Areas);

        var step = new StepRef("nav-basic", 1, "N-1");
        var run = new ScenarioRunStamp("r-1", new ContentRef("training/navigation/n1", 1, "sha256:x"));
        var id = new AttemptId("att-lane-3-0001");
        Assert.Equal(id, s.StartAttemptAsync(tok, step, run, id).R().Value);
        Assert.Equal(id, s.StartAttemptAsync(tok, step, run, id).R().Value);      // a known id answers the existing attempt

        // leaving a running scope: the check-out closes the attempt (E-29)
        var ci = CheckIn(s, Req("a", "lane-3", "CZ-1")).Value!;
        var out1 = s.CheckOutAsync(ci.CheckIn, "left").R().Value!;
        Assert.Equal(new ClosedAttempt("att-lane-3-0001", Outcome.Aborted, "left the lane"), out1.Attempt);

        Assert.True(s.LogOutAsync(tok).R().Ok);
        Assert.Equal(RefusalCode.SessionExpired, s.GetProgressAsync(tok).R().Refusal!.Code);
        Assert.Equal(RefusalCode.SessionExpired, s.LogOutAsync(tok).R().Refusal!.Code);
    }

    [Fact]
    public void Contract_Json_RoundTrip()
    {
        var culture = CultureInfo.CurrentCulture; var ui = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("cs-CZ");
            Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);

            var t0 = new DateTime(2026, 11, 29, 14, 1, 55, DateTimeKind.Utc);
            var trainee = new TraineeInfo("k1", "CZ-1", "Pvt. Adam Král", "2coy");
            var replica = new ReplicaInfo("R-0417", "rifle", 650, Samples.Json("""{ "type": "replica-usb-hid" }"""),
                                          Samples.Json("""{ "trackerToMuzzleM": [0.42, 0.0, -0.03], "sightHeightM": 0.065 }"""), Samples.Json("""{ "k": 1.5 }"""), true);
            var position = new PositionInfo("Driver", 65557, "Driver", "wheel-usb-hid", true);
            var step = new StepRef("nav-basic", 2, "N-2");
            var scenarioRun = new ScenarioRunStamp("r-1", new ContentRef("rehearsal/x", 3, "sha256:aa"));
            var episodeRun = new EpisodeRunStamp("e-1", new ContentRef("courses/ff", 2, "sha256:bb"), Samples.Json("""{ "upSeconds": [5, 10.5] }"""), "sha256:cc",
                                                 new ContentRef("ranges/flat", 0, "sha256:dd"), "@Lane3", Guid.Parse("c7e10000-0000-0000-0000-000000000001"));
            var draft = new AttemptDraft(new AttemptId("att-lane-3-0001"), episodeRun, VerdictSource.EpisodeRoot, Outcome.NoGo, "time limit", t0, t0.AddSeconds(448.6),
                                         1312.4, 1460.9, Samples.Indicators(), Samples.Json("""{ "groupMm": 24.5 }"""), new EpisodeRecordingRef("e.fdp", "r-1", 1312.4, 1460.9));
            var snap = new ProgressSnapshot(new[]
            {
                new AreaProgress("navigation", 1, new() { ["navigation.route"] = 0.71 }, 0.8, Readiness.Ready, t0, 2),
            });
            var rec = new OfferRecommendation(step, "N-2 trains pace (0.41), your weakest skill");

            object[] dtos =
            {
                new CheckInRequest("req-1", "lane-3", "CZ-1", "Driver", new[] { "R-0417" }, Samples.Json("""{ "Driver": { "steeringDeadzone": 0.02 } }"""), CheckInMode.InstructorLed, null, "sp-1", "role"),
                new CheckInInfo("req-1", "ci-0001", "s-0001", "lane-3", trainee, new[] { replica }, position, CheckInMode.SelfTraining, "ready", t0),
                replica, position,
                new CheckOutResult("ci-0001", t0, new[] { "R-0417" }, new ClosedAttempt("c7e1", Outcome.Aborted, "left the lane")),
                new Session(new SessionToken("s-0001"), trainee, new[] { "nav-basic" }),
                new AreaOverview("navigation", "Navigation", "route", 1, "Basic", 0.82, Readiness.Nearly, rec),
                new Offer(new[] { new OfferStep(step, "Three checkpoints", "rehearsal", 1, StepOpen.Gated, "rehearsal opens in 6 h", "0.62", 3) }, new[] { rec }, true),
                new Briefing(step, scenarioRun, "T", "what", new[] { new IndicatorInfo("cp", "Checkpoints", "flag", "count", 3.5, 0.0, "all", true) }, "rules", null),
                draft,
                new AttemptPreview(snap, snap, 2, new[] { step }, new[] { rec }),
                snap,
                new ProgressHistory(new() { ["navigation.route"] = new[] { new SeriesPoint(t0, 0.71) } },
                                    new() { ["cp"] = new[] { new AttemptPoint(t0, 2.5, 0.67, Outcome.Go) } }, new[] { new LevelPoint(t0, 1) }),
                new AttemptId("att-lane-3-0002"),
            };
            foreach (object dto in dtos)
            {
                var type = dto.GetType();
                string json = System.Text.Json.JsonSerializer.Serialize(dto, type, TrainingJson.Options);
                var back = System.Text.Json.JsonSerializer.Deserialize(json, type, TrainingJson.Options)!;
                Assert.Equal(json, System.Text.Json.JsonSerializer.Serialize(back, type, TrainingJson.Options));
                Assert.DoesNotMatch(@"\d,\d", json);
                foreach (Match m in Regex.Matches(json, @"""\d{4}-\d{2}-\d{2}T[0-9:.]+(?<z>Z?)"""))
                    Assert.Equal("Z", m.Groups["z"].Value);
            }

            // the polymorphic parts survive as their own kind, and the enums read as camelCase strings
            var d2 = TrainingJson.Deserialize<AttemptDraft>(TrainingJson.Serialize(draft))!;
            Assert.IsType<EpisodeRunStamp>(d2.Run); Assert.IsType<EpisodeRecordingRef>(d2.Recording);
            Assert.Equal(448.6, (d2.EndedUtc - d2.StartedUtc).TotalSeconds, 6);
            // ⭐ CE-4744 B-6 — the optional JoinedAtSimTime round-trips, and a draft written WITHOUT it (an older client) reads it as null
            Assert.Null(d2.JoinedAtSimTime);
            Assert.Equal(14.25, TrainingJson.Deserialize<AttemptDraft>(TrainingJson.Serialize(draft with { JoinedAtSimTime = 14.25 }))!.JoinedAtSimTime);
            // ⭐ CE-2515 B (drone §9.9 DB-6) — a stamp written BEFORE the draw was kept reads Variant / Salt null (additive JSON), and one with them reads them back
            var withDraw = Assert.IsType<EpisodeRunStamp>(d2.Run) with { Variant = 7, DrawSeed = Guid.Parse("5a170000-0000-4000-8000-000000000042") };
            var drawBack = TrainingJson.Deserialize<AttemptDraft>(TrainingJson.Serialize(draft with { Run = withDraw }))!.Run as EpisodeRunStamp;
            Assert.Equal((7, withDraw.DrawSeed), (drawBack!.Variant, drawBack.DrawSeed));
            var old = System.Text.Json.Nodes.JsonNode.Parse(TrainingJson.Serialize(draft with { Run = withDraw }))!.AsObject();
            old["run"]!.AsObject().Remove("variant"); old["run"]!.AsObject().Remove("drawSeed");
            var oldBack = TrainingJson.Deserialize<AttemptDraft>(old.ToJsonString())!.Run as EpisodeRunStamp;
            Assert.Null(oldBack!.Variant); Assert.Null(oldBack.DrawSeed);
            // ⭐ CE-2515 C — the optional Malfunctions round-trips; a draft without it reads null
            Assert.Null(d2.Malfunctions);
            Assert.Equal(new[] { "drone.gps-loss" }, TrainingJson.Deserialize<AttemptDraft>(TrainingJson.Serialize(draft with { Malfunctions = new[] { "drone.gps-loss" } }))!.Malfunctions);
            // ⭐ CE-2514 (DT4-5) — the optional Input round-trips; a draft without it (an older client) reads ""
            Assert.Equal("", d2.Input);
            Assert.Equal("keyboard", TrainingJson.Deserialize<AttemptDraft>(TrainingJson.Serialize(draft with { Input = "keyboard" }))!.Input);
            string req = TrainingJson.Serialize(new CheckInRequest("r", "s", "CZ-1", null, Array.Empty<string>(), null, CheckInMode.SelfTraining));
            Assert.Contains("\"mode\": \"selfTraining\"", req);
        }
        finally { CultureInfo.CurrentCulture = culture; CultureInfo.CurrentUICulture = ui; }
    }

    /// <summary>CE-4753 A — the fake's instructor half: login, scope, create, PIN, release and plan events (no attempts, so empty figures).</summary>
    [Fact]
    public async Task Fake_Instructor_LoginScopeCreateReleaseAssign()
    {
        var clock = new FakeClock();
        var seed = new FakeSeed(new[] { new FakeTrainee("CZ-1", "k1", "Pvt. Adam Král", "2coy", "111111") },
            new[] { new FakeStation("lane-3") }, Array.Empty<FakeReplica>(),
            new[] { new FakeInstructor("ins", "pw", "Ins", "instructor", new[] { "2coy" }), new FakeInstructor("adm", "pw", "Adm", "admin", Array.Empty<string>()) });
        var svc = new FakeTrainingService(clock, seed);
        Assert.Equal(RefusalCode.WrongPin, (await svc.LogInInstructorAsync("ins", "bad")).Refusal!.Code);
        var i = (await svc.LogInInstructorAsync("ins", "pw")).Value!;
        var a = (await svc.LogInInstructorAsync("adm", "pw")).Value!;
        Assert.True((await svc.GetUnitAsync(i, "2coy", "navigation")).Ok);
        Assert.Equal(RefusalCode.OutOfScope, (await svc.GetUnitAsync(i, "other", "navigation")).Refusal!.Code);
        Assert.True((await svc.GetUnitAsync(a, "other", "navigation")).Ok);                                    // an admin sees all
        Assert.Equal(RefusalCode.InvalidInput, (await svc.CreateTraineeAsync(i, new NewTrainee("x", "", null, "", ""))).Refusal!.Code);
        Assert.True((await svc.CreateTraineeAsync(i, new NewTrainee("NEW-1", "Jan", null, "Novak", "2coy"))).Ok);
        Assert.Matches("^[0-9]{6}$", (await svc.ResetPinAsync(i, "new-1")).Value!);
        Assert.Equal(RefusalCode.InvalidInput, (await svc.ReleaseLevelAsync(i, "new-1", "navigation", 1, " ")).Refusal!.Code);
        Assert.True((await svc.ReleaseLevelAsync(i, "new-1", "navigation", 1, "ok")).Ok);
        Assert.True((await svc.AssignPlanAsync(i, "new-1", "nav-basic", true)).Ok);
        var kinds = (await svc.GetEventsAsync(i, "new-1")).Value!.Select(e => e.Kind).ToArray();
        Assert.Contains("release", kinds); Assert.Contains("planAssign", kinds); Assert.Contains("created", kinds);
    }
}
