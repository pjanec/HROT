using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Components;
using Sim.Ingest;
using Xunit;

namespace Hrot.Traffic.Tests;

/// <summary>
/// ⭐⭐ <c>CE-13320</c> (PD-5; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.2) — NO TRAFFIC INSIDE A POLICE CORDON: the
/// cordon closes every SUMO edge that enters its outer ring, so SUMO reroutes round the incident.
/// <para>On the SHIPPED <c>living-town</c> net (176 edges), with a cordon at the central junction — the real net, so the rail cannot pass on a
/// toy the terrain does not have.</para>
/// </summary>
public sealed class CordonClosesTheRoadsInTests
{
    private const float SceneX = 150f, SceneY = 150f, Outer = 50f;

    private static TrafficNetCache LivingTownNet()
    {
        string path = Path.Combine(Repo(), "assets", "terrain", "living-town", "living-town.net.xml");
        var model = NetworkParser.ParseXml(File.ReadAllText(path));
        var placement = SumoNetPlacement.For(model, new TerrainSumoNet("living-town.net.xml", 1000.0, 1000.0), null);
        return new TrafficNetCache("living-town.net.xml", path, model, "h", placement);
    }

    private static string Repo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "HROT.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static EntityRepository WithCordon(float x, float y, float outer)
    {
        var w = new EntityRepository();
        w.RegisterComponent<CordonState>();
        var e = w.CreateEntity();
        w.AddComponent(e, new CordonState { Scene = new WorldPoint(x, y, 0f), Outer = outer, Posts = 8, Held = 8, Secure = 1 });
        return w;
    }

    /// <summary>
    /// ⭐⭐ THE REALISM ROW: every road that enters the cordon is closed, and a road that stays outside it is NOT — otherwise either a car
    /// drives into the incident, or the whole town's traffic stops.
    /// 🔴 Red-proof (compiles): drop the <c>Enters</c> test and add every edge ⇒ the far edges close too and the second assertion fails.
    /// </summary>
    [Fact]
    public void CE13320_EveryRoadIntoTheCordon_IsClosed_AndOnlyThose()
    {
        var net = LivingTownNet();
        using var w = WithCordon(SceneX, SceneY, Outer);
        var closed = new List<string>();

        new CordonClosureSource().AddClosedEdges(w, net, closed);

        Assert.NotEmpty(closed);
        var toLocal = net.Placement.ToLocal;
        foreach (var id in closed)
        {
            var edge = Find(net, id);
            Assert.True(Enters(edge, toLocal), $"edge {id} really enters the ring");
        }
        // and every edge that enters is in the set — nothing into the cordon is left open
        foreach (var edge in net.Model.Edges)
        {
            if (edge.Lanes.Count == 0 || edge.Id.StartsWith(':')) continue;
            if (Enters(edge, toLocal)) Assert.Contains(edge.Id, closed);
            else Assert.DoesNotContain(edge.Id, closed);
        }
    }

    /// <summary>⭐ <c>CE-15046</c> — from the CALL a major incident's inner area closes the roads through it, with no cordon yet; a traffic accident closes none (its queue passes).
    /// 🔴 Red-proof (compiles): the incident's circle dropped ⇒ the first row closes nothing (📐 <c>ir-incident-medics</c>: the ambulance drove through the bombed square).</summary>
    [Theory]
    [InlineData(Fdp.Toolkit.Squad.Command.IncidentKind.Major, true)]
    [InlineData(Fdp.Toolkit.Squad.Command.IncidentKind.TrafficAccident, false)]
    public void CE15046_FromTheCall_NoRoadLeadsThroughAMajorIncident(Fdp.Toolkit.Squad.Command.IncidentKind kind, bool closes)
    {
        using var w = new EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Squad.Command.IncidentBook>();
        var source = new CordonClosureSource();
        source.Refresh(w);
        int before = source.Version;
        var book = new Fdp.Toolkit.Squad.Command.IncidentBook { NextId = 1 };
        book.Slots[0] = new Fdp.Toolkit.Squad.Command.IncidentPicture
            { Id = 1, State = Fdp.Toolkit.Squad.Command.IncidentState.Called, Kind = kind, Point = new Vector3(SceneX, SceneY, 0f) };
        w.AddComponent(w.CreateEntity(), book);
        source.Refresh(w);
        Assert.Equal(closes, source.Version != before);
        var closed = new List<string>();
        source.AddClosedEdges(w, LivingTownNet(), closed);
        Assert.Equal(closes, closed.Count > 0);
    }

    /// <summary>⛔ A cordon that has not been planned yet (no radius) closes nothing — the town keeps driving.</summary>
    [Fact]
    public void CE13320_WithNoRadiusYet_NothingIsClosed()
    {
        var net = LivingTownNet();
        using var w = WithCordon(SceneX, SceneY, 0f);
        var closed = new List<string>();

        new CordonClosureSource().AddClosedEdges(w, net, closed);

        Assert.Empty(closed);
    }

    /// <summary>⛔ No cordon at all, and a node with no net: nothing closed, never a throw.</summary>
    [Fact]
    public void CE13320_WithNoCordonAndWithNoNet_NothingIsClosed()
    {
        var net = LivingTownNet();
        using var empty = new EntityRepository();
        empty.RegisterComponent<CordonState>();
        var closed = new List<string>();
        new CordonClosureSource().AddClosedEdges(empty, net, closed);
        Assert.Empty(closed);

        using var w = WithCordon(SceneX, SceneY, Outer);
        new CordonClosureSource().AddClosedEdges(w, null, closed);
        Assert.Empty(closed);
    }

    /// <summary>
    /// ⭐ The writer recomputes only when the answer MOVES: <see cref="CordonClosureSource.Version"/> changes when a cordon is planned or
    /// moves, and does not when nothing has.
    /// 🔴 Red-proof (compiles): bump the version unconditionally in <c>Refresh</c> ⇒ the "unchanged" assertion fails and the writer rebuilds
    /// the closed set every frame.
    /// </summary>
    [Fact]
    public void CE13320_TheVersion_MovesOnlyWhenACordonDoes()
    {
        using var w = WithCordon(SceneX, SceneY, Outer);
        var source = new CordonClosureSource();

        source.Refresh(w);
        int planned = source.Version;
        source.Refresh(w);
        Assert.Equal(planned, source.Version);          // nothing moved

        foreach (var e in w.Query().With<CordonState>().Build())
        {
            ref var c = ref w.GetComponentRW<CordonState>(e);
            c.Scene = new WorldPoint(SceneX + 40f, SceneY, 0f);
            break;
        }
        source.Refresh(w);
        Assert.NotEqual(planned, source.Version);       // the cordon moved
    }

    private static Edge Find(TrafficNetCache net, string id)
    {
        foreach (var e in net.Model.Edges) if (e.Id == id) return e;
        throw new InvalidOperationException($"no edge {id}");
    }

    private static bool Enters(Edge edge, Func<double, double, (double X, double Y)> toLocal)
    {
        foreach (var lane in edge.Lanes)
            for (int i = 0; i < lane.Shape.Count; i++)
            {
                var (x, y) = toLocal(lane.Shape[i].X, lane.Shape[i].Y);
                if (Vector2.Distance(new Vector2((float)x, (float)y), new Vector2(SceneX, SceneY)) <= Outer) return true;
            }
        return false;
    }
}
