using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Hrot.Map.Common.Components;
using Xunit;

namespace Hrot.Traffic.Tests;

/// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §7) — the lane the police closed round an accident, as the traffic meets it.</summary>
public sealed class AClosedLaneIsPassedInTurnTests
{
    private static readonly SumoNetPlacement Placement = SumoNetPlacement.For(
        Sim.Ingest.NetworkParser.ParseXml(System.IO.File.ReadAllText(System.IO.Path.Combine(Repo(), "assets", "terrain", "living-town", "living-town.net.xml"))),
        new Fdp.Toolkit.Terrain.TerrainSumoNet("living-town.net.xml", 0.0, 0.0), null);

    private static string Repo()
    {
        var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir.FullName, "HROT.sln"))) dir = dir.Parent;
        return dir!.FullName;
    }

    // an eastbound lane on y = -1.75, closed from x = 20 to x = 80; the oncoming lane is 3.5 m to its left (y = +1.75)
    private static LaneClosure Closed(byte go) => new() { From = new WorldPoint(20, -1.75f, 0), To = new WorldPoint(80, -1.75f, 0), Shift = 3.5f, Go = go };

    private static List<TrafficBody> Gates(byte go, bool blocked = false)
    {
        var into = new List<TrafficBody>();
        LaneDetour.AddGates(new[] { Closed(go) }, new[] { blocked }, Placement, into);
        return into;
    }

    [Fact]
    public void CE13364_OnlyTheSideWithItsTurnHasNoGate()
    {
        var closedSide = Assert.Single(Gates(LaneClosure.ClosedSide));       // the closed lane passes ⇒ the ONCOMING side is held, at the far end, in its own lane
        Assert.Equal(80, closedSide.X, 2); Assert.Equal(1.75, closedSide.Y, 2);
        var oncoming = Assert.Single(Gates(LaneClosure.OncomingSide));       // the oncoming side passes ⇒ the closed lane is held where the stretch begins
        Assert.Equal(20, oncoming.X, 2); Assert.Equal(-1.75, oncoming.Y, 2);
        Assert.Equal(2, Gates(LaneClosure.Nobody).Count);
        Assert.Equal(2, Gates(LaneClosure.OncomingSide, blocked: true).Count);
        Assert.Equal(2, Gates(LaneClosure.ClosedSide, blocked: true).Count); // a vehicle of ours beside the stretch ⇒ nobody passes it
    }

    [Fact]
    public void CE13364_WhatStandsInTheClosedLane_IsNotTold_WhatStandsBesideItIs()
    {
        var c = new[] { Closed(LaneClosure.ClosedSide) };
        Assert.True(LaneDetour.Hides(c, new Vector2(50, -1.75f)));    // a wreck
        Assert.False(LaneDetour.Hides(c, new Vector2(50, 1.75f)));    // an ambulance in the oncoming lane
        Assert.False(LaneDetour.Hides(c, new Vector2(90, -1.75f)));   // past the stretch
        Assert.True(LaneDetour.Blocks(in c[0], new Vector2(50, 1.75f)));
        Assert.False(LaneDetour.Blocks(in c[0], new Vector2(50, 12f)));
    }

    [Fact]
    public void CE13364_OnlyACarOfTheClosedLaneIsMovedOver_AndItIsBackBeforeTheEnd()
    {
        var c = new[] { Closed(LaneClosure.ClosedSide) };
        Assert.Equal(3.5f, LaneDetour.ShiftOf(c, new Vector2(50, -1.75f), 0f));
        Assert.Equal(0f, LaneDetour.ShiftOf(c, new Vector2(50, 1.75f), MathF.PI));       // the oncoming side keeps its lane
        Assert.Equal(0f, LaneDetour.ShiftOf(c, new Vector2(10, -1.75f), 0f));
        Assert.Equal(0f, LaneDetour.ShiftOf(c, new Vector2(75, -1.75f), 0f));            // 5 m before the end: on its way back
        Assert.Equal(0f, LaneDetour.ShiftOf(new[] { default(LaneClosure) }, new Vector2(0, 0), 0f));
    }

    [Fact]
    public void CE13364_AnOpenedLaneIsNoClosure()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<LaneClosure>();
        var group = w.CreateEntity();
        w.AddComponent(group, Closed(LaneClosure.ClosedSide));
        Span<LaneClosure> into = stackalloc LaneClosure[LaneDetour.Max];
        Assert.Equal(1, LaneDetour.Gather(w, into));
        w.SetComponent(group, default(LaneClosure));
        Assert.Equal(0, LaneDetour.Gather(w, into));
    }
}
