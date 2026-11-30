using Hrot.Training.Contracts;
using Hrot.Training.Hosting;

namespace Hrot.Training.Tests;

/// <summary>CE-4722 — the host the editor owns: the adjustable clock, ForNas, ProgressOf.</summary>
public class HostingRails
{
    [Fact]
    public void AdjustableClock_MovesAndKeepsRunning()
    {
        var c = new AdjustableTrainingClock();
        Assert.InRange((c.UtcNow - DateTime.UtcNow).TotalSeconds, -1, 1);
        c.Add(TimeSpan.FromHours(25));
        Assert.InRange((c.UtcNow - DateTime.UtcNow).TotalHours, 24.99, 25.01);
        var target = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        c.Set(target);
        Assert.InRange((c.UtcNow - target).TotalSeconds, 0, 5);
        Assert.Throws<ArgumentException>(() => c.Set(DateTime.Now.AddYears(1)));
        c.Add(-c.Offset);
        Assert.InRange((c.UtcNow - DateTime.UtcNow).TotalSeconds, -1, 1);
    }

    [Fact]
    public void TrainingHost_ForNas_IsOneServiceOverTheNasTraining_AndProgressOfNeedsNoSession()
    {
        string nas = Path.Combine(Path.GetTempPath(), "hrot-host-" + Guid.NewGuid().ToString("N"));
        try
        {
            var host = TrainingHost.ForNas(nas);
            Assert.Same(host.Core, host.Service.Core);
            Assert.False(Directory.Exists(nas));                                   // pure construction: nothing touched yet
            Assert.Equal(RefusalCode.NotFound, host.Core.ProgressOf("nobody").Refusal!.Code);

            Assert.True(host.Store.PutTrainee(Samples.Trainee("t1"), 0).Ok);
            Assert.True(File.Exists(Path.Combine(nas, "training", "trainees", "t1.json")));
            Assert.True(host.Store.PutAreas(Samples.Areas()).Ok);
            Assert.True(host.Store.AppendAttempt(Samples.ScenarioAttempt("a1", "t1", started: host.Clock.UtcNow.AddHours(-1))).Ok);
            var p = host.Core.ProgressOf("t1");
            Assert.True(p.Ok);
            Assert.Equal("navigation", p.Value!.Areas.Single().Area);
            Assert.Equal(RefusalCode.InvalidInput, host.Core.ProgressOf("../x").Refusal!.Code);
        }
        finally { try { Directory.Delete(nas, true); } catch (IOException) { } }
    }

    /// <summary>⭐ CE-4727 MR-2 — the host's <c>Link</c> answers <c>Unavailable</c> to every call while Offline and forwards when not. 🔴 Red-proof: a switch that forwards while Offline ⇒ red.</summary>
    [Fact]
    public async Task OfflineSwitch_AnswersUnavailableWhileOffline_AndForwardsWhenOn()
    {
        string nas = Path.Combine(Path.GetTempPath(), "hrot-link-" + Guid.NewGuid().ToString("N"));
        try
        {
            var host = TrainingHost.ForNas(nas);
            Assert.True(host.Store.PutAreas(Samples.Areas()).Ok);
            Assert.True(host.Store.PutTrainee(Samples.Trainee("t1"), 0).Ok);
            var req = new CheckInRequest("r1", "no-such-station", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining);

            Assert.False(host.Link.Offline);
            Assert.NotEqual(RefusalCode.Unavailable, (await host.Link.CheckInAsync(req)).Refusal!.Code);   // on: the service's own answer (the station is unknown)

            host.Link.Offline = true;
            Assert.Equal(RefusalCode.Unavailable, (await host.Link.CheckInAsync(req)).Refusal!.Code);
            Assert.Equal(RefusalCode.Unavailable, (await host.Link.LogInAsync("DEV-001", "000000", "s")).Refusal!.Code);
            Assert.Equal(RefusalCode.Unavailable, (await host.Link.RecordAttemptAsync(new SessionToken("x"), new AttemptDraft(new AttemptId("a"), new ScenarioRunStamp("r", new ContentRef("p", 0, "")), VerdictSource.MemberRoot, Outcome.Go, "", DateTime.UtcNow, DateTime.UtcNow, 0, 1, Array.Empty<IndicatorValue>(), null, null))).Refusal!.Code);
            Assert.NotEqual(RefusalCode.Unavailable, (await host.Service.CheckInAsync(req)).Refusal!.Code);   // the embedded service itself is untouched

            host.Link.Offline = false;
            Assert.NotEqual(RefusalCode.Unavailable, (await host.Link.CheckInAsync(req)).Refusal!.Code);
        }
        finally { try { Directory.Delete(nas, true); } catch (IOException) { } }
    }
}
