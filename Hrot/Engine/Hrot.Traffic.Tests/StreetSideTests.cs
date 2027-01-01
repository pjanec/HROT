using Sim.Ingest;

namespace Hrot.Traffic.Tests;

/// <summary>⭐ <c>CE-13444</c> (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.7) — a destination in the middle of the street is reached on the quicker side; one that is on a side stays there. Over demo-city-green's real net.</summary>
public sealed class StreetSideTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "assets", "terrain"))) dir = dir.Parent;
        return dir!.FullName;
    }

    /// <summary>
    /// Every street of the city: from a car driving it, to a point further on in the middle line between its two directions. ⇒ it is sent to its own direction, straight ahead, never the other. And a point 1 m to the
    /// other side of the middle stays on that side, however long the way. 🔴 Red-proofs: the nearest lane taken on a tie ⇒ some streets go the long way ⇒ red · the tie test dropped ⇒ the chosen side is overruled ⇒ red.
    /// </summary>
    [Fact]
    public void CE13444_AMiddleOfTheStreet_IsReachedOnTheQuickerSide_AChosenSideStays()
    {
        var net = NetworkParser.Parse(Path.Combine(Root(), "assets", "terrain", "demo-city-green", "demo-city-green.net.xml"));
        var router = new NetworkRouter(net);
        int streets = 0;
        foreach (var edge in net.Edges)
        {
            if (edge.Id.StartsWith(':')) continue;
            var lane = edge.Lanes.Where(l => l.AllowsRoadVehicle).OrderByDescending(l => l.Index).FirstOrDefault();   // the inmost: beside the middle line
            if (lane is null || lane.Length < 80) continue;
            var back = net.Edges.FirstOrDefault(e => e.From == edge.To && e.To == edge.From && !e.Id.StartsWith(':'))?.Lanes.Where(l => l.AllowsRoadVehicle).OrderByDescending(l => l.Index).FirstOrDefault();
            if (back is null) continue;
            var a = LaneGeometry.PositionAtOffset(lane.Shape, 15);
            var b = LaneGeometry.PositionAtOffset(lane.Shape, lane.Length - 20);
            double heading = Math.PI / 2 - a.AngleDeg * Math.PI / 180.0;
            var (o, _, gap) = LaneProjection.Project(back.Shape, b.X, b.Y);
            if (gap > 6) continue;
            var c = LaneGeometry.PositionAtOffset(back.Shape, o);
            double mx = (b.X + c.X) / 2, my = (b.Y + c.Y) / 2;
            if (net.LanesByHandle.Any(l => l.AllowsRoadVehicle && l.Shape.Count > 1 && l.EdgeId != edge.Id && l.EdgeId != back.EdgeId && !l.EdgeId.StartsWith(':')
                                           && LaneProjection.Project(l.Shape, mx, my).Distance < 1.5)) continue;   // another road crosses right here: not the middle of THIS street
            var got = StreetSide.Quicker(net, router, a.X, a.Y, heading, mx, my);
            Assert.True(Dist(got, (b.X, b.Y)) < 1.0, $"{edge.Id}: sent to ({got.X:0.0}, {got.Y:0.0}), its own side is ({b.X:0.0}, {b.Y:0.0})");
            double ux = (c.X - b.X) / gap, uy = (c.Y - b.Y) / gap;
            var far = (mx + ux, my + uy);
            var kept = StreetSide.Quicker(net, router, a.X, a.Y, heading, far.Item1, far.Item2);
            Assert.True(Dist(kept, (c.X, c.Y)) < Dist(kept, (b.X, b.Y)), $"{edge.Id}: asked for the other side, sent to ({kept.X:0.0}, {kept.Y:0.0}) on its own");
            streets++;
        }
        Assert.True(streets > 10, $"only {streets} streets were tried");
    }

    private static double Dist((double X, double Y) p, (double X, double Y) q) => Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));
}
