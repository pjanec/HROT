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
}
