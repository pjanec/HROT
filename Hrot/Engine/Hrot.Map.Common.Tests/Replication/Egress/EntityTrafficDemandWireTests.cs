using Fdp.Toolkit.Traffic;
using Hrot.Map.Common.Replication.Egress;

namespace Hrot.Map.Common.Tests.Replication.Egress;

/// <summary>⭐ AQ93 §12 N4 / §15 K1 — every field of the traffic settings reaches the wire: a field added to <see cref="TrafficDemand"/>
/// and not to <c>EntityTrafficDemand</c> (or not copied) would be silently lost on every receiver, the traffic node included.</summary>
public sealed class EntityTrafficDemandWireTests
{
    [Fact]
    public void EveryTrafficDemandField_IsOnTheWire_AndCopied()
    {
        var demand = new TrafficDemand
        {
            TargetCars = 11, Seed = 22, StepSeconds = 0.25f, TargetPedestrians = 33, ShotPanicRadius = 44f, BlastPanicRadius = 55f, MaxConverted = 66,
        };
        var wire = EntityTrafficDemandEgressTranslator.ToSample(7, demand);

        foreach (var f in typeof(TrafficDemand).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            if (f.Name == nameof(TrafficDemand.Hourly)) continue;   // ⭐ CE-13446 — packed into Hourly0..2 (below)
            var w = typeof(Hrot.NED.Descriptors.EntityTrafficDemand).GetField(f.Name);
            Assert.True(w is not null, $"TrafficDemand.{f.Name} has no wire field");
            Assert.Equal(f.GetValue(demand), w!.GetValue(wire));
        }
    }

    /// <summary>⭐ <c>CE-13446</c> B-1 — the ONE hourly profile crosses in three words, a byte per hour in tenths: every hour comes back (0.1 apart), and an unauthored curve stays flat.
    /// 🔴 Red-proof (compiling): a word's shift off by one byte ⇒ the hours come back in the wrong slots.</summary>
    [Fact]
    public void CE13446_TheHourlyProfile_CrossesTheWire_HourByHour()
    {
        var demand = new TrafficDemand { TargetCars = 10 };
        for (int h = 0; h < 24; h++) demand.Hourly[h] = 0.1f * h + 0.2f;
        var wire = EntityTrafficDemandEgressTranslator.ToSample(7, demand);
        var back = EntityTrafficDemandEgressTranslator.UnpackHours(wire.Hourly0, wire.Hourly1, wire.Hourly2);
        for (int h = 0; h < 24; h++) Assert.Equal(demand.Hourly[h], back[h], 3);
        Assert.Equal(1f, new TrafficDemand().HourWeight(8));   // not authored: flat
        Assert.Equal(1.0f, demand.HourWeight(8), 3);
    }
}
