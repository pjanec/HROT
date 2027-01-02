using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using VehicleHandle = Sim.Core.VehicleHandle;

namespace Hrot.Traffic.Tests;

/// <summary>⭐ AQ93 §14 G4–G6 (R-4023) — a body in <see cref="KinematicsMode.Traffic"/> follows its SUMO shadow <c>hrot:&lt;id&gt;</c> on the node
/// that moves it; it is taken back when the shadow is gone; a shadow is never a replica.</summary>
public sealed class AHandedOverVehicleFollowsItsShadowTests
{
    private const int Id = 4242;

    [Fact]
    public void G4_NoShadowYet_TheBodyHolds_AsADeliberateHold()
    {
        using var world = World(out var e);
        Frame(world, cars: Array.Empty<TrafficCarPose>(), now: 1.0);

        new TrafficShadowFollowSystem().Execute(world, 0.05f);

        Assert.Equal(1, world.GetComponent<NavState>(e).IsBlocked);   // NavigationExecutionSystem: not "stuck"
        Assert.Equal<Vector3>(new Vector3(10, 10, 0), world.GetComponent<SimTransform>(e).Position);
    }

    /// <summary>⭐ <c>CE-13364</c> — SUMO never spawned its shadow and the vehicle got ANOTHER order: the wait's hold ends with it. 📐 Before, IsBlocked stayed 1 and the car
    /// stood for good, its new move Running. 🔴 Red-proof (compiles): the release in the "not following" loop dropped ⇒ still 1.</summary>
    [Fact]
    public void CE13364_AnotherOrderWhileItWaitsForItsShadow_ReleasesTheHold()
    {
        using var world = World(out var e);
        var follow = new TrafficShadowFollowSystem();
        Frame(world, cars: Array.Empty<TrafficCarPose>(), now: 1.0);
        follow.Execute(world, 0.05f);
        Assert.Equal(1, world.GetComponent<NavState>(e).IsBlocked);

        var nav = world.GetComponent<NavState>(e);
        nav.Mode = KinematicsMode.Direct;
        world.SetComponent(e, nav);
        Frame(world, cars: Array.Empty<TrafficCarPose>(), now: 1.1);
        follow.Execute(world, 0.05f);

        Assert.Equal(0, world.GetComponent<NavState>(e).IsBlocked);
    }

    [Fact]
    public void G4_TheBody_TakesTheShadowsPose_AndItsSpeed()
    {
        using var world = World(out var e);
        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(100, 50, 0.5f) }, now: 1.0);
        follow.Execute(world, 0.05f);
        Frame(world, new[] { Shadow(105, 50, 0.5f) }, now: 1.5);
        follow.Execute(world, 0.05f);

        var tf = world.GetComponent<SimTransform>(e);
        Assert.Equal<Vector3>(new Vector3(105, 50, 0), tf.Position);
        Assert.Equal(0.5f, 2f * MathF.Atan2(tf.Rotation.Z, tf.Rotation.W), 3);
        Assert.Equal(10f, world.GetComponent<VehicleState>(e).Speed, 3);   // 5 m in 0.5 s
        Assert.Equal(0, world.GetComponent<NavState>(e).IsBlocked);
    }

    [Theory]
    [InlineData(395f, 400f, 1)]   // gone at the destination ⇒ Arrived
    [InlineData(150f, 50f, 0)]    // gone far from it (the traffic node died) ⇒ not arrived
    public void G5_TheShadowGone_EndsTheMode_ArrivedOnlyNearTheDestination(float x, float y, byte arrived)
    {
        using var world = World(out var e);
        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(x, y, 0f) }, now: 1.0);
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0 + TrafficShadowFollowSystem.SwapSeconds + 0.1);   // ⭐ CE-16048 — sooner it is being swapped
        follow.Execute(world, 0.05f);

        var nav = world.GetComponent<NavState>(e);
        Assert.Equal(KinematicsMode.None, nav.Mode);
        Assert.Equal(arrived, nav.HasArrived);
        Assert.Equal(0f, world.GetComponent<VehicleState>(e).Speed);
    }

    /// <summary>⭐ <c>CE-13461</c> — a vehicle waiting for SUMO to take it stands, and its velocity says so. 🔴 Red-proof: the motion left as it was ⇒ 6 m/s on the spot.</summary>
    [Fact]
    public void CE13461_WaitingToBeTaken_ItStands_AndItsVelocitySaysSo()
    {
        using var world = World(out var e);
        if (!world.IsComponentTypeRegistered<SimVelocity>()) world.RegisterComponent<SimVelocity>();
        if (world.HasComponent<SimVelocity>(e)) world.SetComponent(e, new SimVelocity { Linear = new Vector3(0f, 6f, 0f) }); else world.AddComponent(e, new SimVelocity { Linear = new Vector3(0f, 6f, 0f) });
        var follow = new TrafficShadowFollowSystem();
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0);
        follow.Execute(world, 0.05f);
        Assert.Equal(Vector3.Zero, world.GetComponent<SimVelocity>(e).Linear);
    }

    /// <summary>⭐⭐ <c>CE-13470</c> — the shadow gone at the destination while the car still drives: it is taken back AT ITS SPEED, to be braked, never stood still from one tick to the next
    /// (📐 12 m/s, then 0: an officer got out of it at once). 🔴 Red-proof: <c>ResetMotion</c> always ⇒ 0.</summary>
    [Fact]
    public void CE13470_TakenBackAtItsSpeed_NotStoodStill()
    {
        using var world = World(out var e);
        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(393f, 400f, 0f) }, now: 1.0);
        follow.Execute(world, 0.05f);
        Frame(world, new[] { Shadow(393.6f, 400f, 0f) }, now: 1.05);
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.1);
        follow.Execute(world, 0.05f);
        Assert.Equal(KinematicsMode.None, world.GetComponent<NavState>(e).Mode);
        Assert.InRange(world.GetComponent<VehicleState>(e).Speed, 11.5f, 12.5f);
        Assert.InRange(world.GetComponent<SimVelocity>(e).Linear.Length(), 11.5f, 12.5f);
    }

    /// <summary>⭐ <c>CE-9020</c> ③ — a hand-over SUMO will not take (no shadow ever comes) holds only <see cref="TrafficShadowFollowSystem.RefusedHoldSeconds"/>:
    /// then the traffic leg ends where the body stands (arrived — the move's executor drives on itself). 🔴 Red-proof: no time-out ⇒ it holds for ever
    /// (CE-9020, measured on <c>cv-mode-1-to-2</c>) ⇒ red.</summary>
    [Fact]
    public void CE9020_ARefusedHandover_HoldsOnlyUntilTheTimeOut()
    {
        using var world = World(out var e);
        var follow = new TrafficShadowFollowSystem();
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0);
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0 + TrafficShadowFollowSystem.RefusedHoldSeconds - 0.1);
        follow.Execute(world, 0.05f);
        Assert.Equal(KinematicsMode.Traffic, world.GetComponent<NavState>(e).Mode);   // still waiting
        Assert.Equal(1, world.GetComponent<NavState>(e).IsBlocked);

        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0 + TrafficShadowFollowSystem.RefusedHoldSeconds + 0.1);
        follow.Execute(world, 0.05f);
        var nav = world.GetComponent<NavState>(e);
        Assert.Equal(KinematicsMode.None, nav.Mode);
        Assert.Equal(1, nav.HasArrived);
        Assert.Equal(0, nav.IsBlocked);
        Assert.False(world.HasComponent<TrafficShadowFollow>(e));
    }

    /// <summary>⭐ <c>CE-2633</c> — a PRIORITY drive (beacon and siren) standing in SUMO's queue — behind a lane obstacle SUMO never passes — leaves the traffic
    /// after <see cref="TrafficShadowFollowSystem.PriorityStallSeconds"/>: the leg ends where it stands (arrived — <c>MoveToExecutor</c> drives on by our own
    /// planner). A civilian's waits; a priority one still creeping on waits. 🔴 Red-proof: no stall exit ⇒ it stands for ever (📌 ir-dispatch, both vehicles
    /// behind cars abandoned at the burst).</summary>
    [Theory]
    [InlineData(Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority, 0f, true)]
    [InlineData(Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority, 1f, false)]   // headway: 4 m each step
    [InlineData(Fdp.Toolkit.Navigation.RoadUse.InTraffic, 0f, false)]           // a civilian waits
    public void CE2633_APriorityDriveStandingInTheQueue_LeavesTheTraffic(Fdp.Toolkit.Navigation.RoadUse use, float creep, bool leaves)
    {
        using var world = World(out var e);
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        world.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent
        {
            Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 1,
            Flags = Fdp.Toolkit.Navigation.NavigationConstants.WithRoadUse(0, use),
        });
        var follow = new TrafficShadowFollowSystem();
        double stall = TrafficShadowFollowSystem.PriorityStallSeconds;
        double[] times = { 1.0, 1.0 + stall * 0.5, 1.0 + stall - 0.1 };
        for (int i = 0; i < times.Length; i++)
        {
            Frame(world, new[] { Shadow(100 + i * 4 * creep, 50, 0f) }, times[i]);
            follow.Execute(world, 0.05f);
        }
        Assert.Equal(KinematicsMode.Traffic, world.GetComponent<NavState>(e).Mode);   // not yet

        Frame(world, new[] { Shadow(100 + 3 * 4 * creep, 50, 0f) }, 1.0 + stall + 0.1);
        follow.Execute(world, 0.05f);

        var nav = world.GetComponent<NavState>(e);
        Assert.Equal(leaves ? KinematicsMode.None : KinematicsMode.Traffic, nav.Mode);
        Assert.Equal(leaves ? 1 : 0, nav.HasArrived);
        Assert.Equal(leaves, !world.HasComponent<TrafficShadowFollow>(e));
    }

    /// <summary>⭐ <c>CE-9020</c> ② — the destination (400, 400) is 100 m off the only road (y = 300): the hand-over sent SUMO the nearest road
    /// point (400, 300), and a shadow gone THERE is the traffic leg's arrival (the executor drives on); gone elsewhere it is still lost.
    /// 🔴 Red-proof: the follow judging only the destination ⇒ "lost" at the road point ⇒ red.</summary>
    [Theory]
    [InlineData(395f, 300f, 1)]   // at the road point
    [InlineData(150f, 300f, 0)]   // on the road, far from it
    public void CE9020_TheShadowGoneAtTheRoadPoint_IsTheTrafficLegsArrival(float x, float y, byte arrived)
    {
        using var world = World(out var e);
        world.RegisterManagedComponent<TrafficNetCache>();
        var model = Sim.Ingest.NetworkParser.ParseXml(
            "<net><location netOffset=\"0,0\" convBoundary=\"0,0,600,600\" projParameter=\"!\"/>"
            + "<edge id=\"e\" from=\"a\" to=\"b\"><lane id=\"e_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"0,300 600,300\"/></edge></net>");
        var place = SumoNetPlacement.For(model, new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null);
        world.SetSingletonManaged(new TrafficNetCache("x.net.xml", "x.net.xml", model, "0", place));
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 400), out var road, out bool onNet));
        Assert.False(onNet);
        Assert.Equal(400f, road.X, 1); Assert.Equal(300f, road.Y, 1);

        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(x, y, 0f) }, now: 1.0);
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.0 + TrafficShadowFollowSystem.SwapSeconds + 0.1);   // ⭐ CE-16048 — sooner it is being swapped
        follow.Execute(world, 0.05f);

        Assert.Equal(KinematicsMode.None, world.GetComponent<NavState>(e).Mode);
        Assert.Equal(arrived, world.GetComponent<NavState>(e).HasArrived);
    }

    /// <summary>⭐ <c>CE-9020</c> ① — a divided road: eastbound at y = 300, westbound at y = 320; the destination (400, 380) is nearest the
    /// WESTBOUND carriageway. A vehicle coming from the west is sent to the EASTBOUND one (the way it approaches, within the direction margin);
    /// with no approach, the nearest; a destination ON the net is sent as it is. 🔴 Red-proof: the nearest lane only ⇒ the opposite carriageway
    /// (measured on <c>cv-mode-1-to-2</c>: SUMO drove on past the destination looking for a way round) ⇒ red.</summary>
    [Fact]
    public void CE9020_TheRoadPoint_IsOnTheCarriagewayTheVehicleApproachesOn()
    {
        var model = Sim.Ingest.NetworkParser.ParseXml(
            "<net><location netOffset=\"0,0\" convBoundary=\"0,0,600,600\" projParameter=\"!\"/>"
            + "<edge id=\"east\" from=\"a\" to=\"b\"><lane id=\"east_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"0,300 600,300\"/></edge>"
            + "<edge id=\"west\" from=\"b\" to=\"a\"><lane id=\"west_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"600,320 0,320\"/></edge></net>");
        var place = SumoNetPlacement.For(model, new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null);

        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 380), out var road, out bool onNet, from: new Vector2(50, 300)));
        Assert.False(onNet);
        Assert.Equal(300f, road.Y, 1);                                       // the eastbound carriageway it drives
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 380), out road, out _, from: new Vector2(550, 320)));
        Assert.Equal(320f, road.Y, 1);                                       // coming from the east: the westbound one
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 380), out road, out _));
        Assert.Equal(320f, road.Y, 1);                                       // no approach: the nearest
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 305), out road, out onNet, from: new Vector2(550, 320)));
        Assert.True(onNet);                                                  // on the net: as it is
        Assert.Equal(new Vector2(400, 305), road);
    }

    /// <summary>⭐ <c>CE-13309</c> (📄 DESIGN_City_Pattern_Of_Life.md §8.1.1) — the near end's snap: a vehicle off the net is given the lane heading toward where it goes;
    /// one on the net is not moved. 🔴 Red-proof: the nearest lane only ⇒ the westbound carriageway.</summary>
    [Fact]
    public void CE13309_TheAccessLeg_GoesToTheCarriagewayThatLeadsOn()
    {
        var model = Sim.Ingest.NetworkParser.ParseXml(
            "<net><location netOffset=\"0,0\" convBoundary=\"0,0,600,600\" projParameter=\"!\"/>"
            + "<edge id=\"east\" from=\"a\" to=\"b\"><lane id=\"east_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"0,300 600,300\"/></edge>"
            + "<edge id=\"west\" from=\"b\" to=\"a\"><lane id=\"west_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"600,315 0,315\"/></edge></net>");
        var snap = new TrafficRoadSnap(model, SumoNetPlacement.For(model, new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null));

        Assert.True(snap.TryRoadStart(new Vector2(100, 380), new Vector2(500, 300), out var road, out float metres));
        Assert.Equal(300f, road.Y, 1);   // eastbound: toward the destination, though the westbound lane is nearer
        Assert.Equal((float)TrafficRoadPoint.SnapRadius, metres);
        Assert.False(snap.TryRoadStart(new Vector2(100, 305), new Vector2(500, 300), out _, out _));   // on the net
    }

    /// <summary>⭐ <c>CE-13298</c> — the snap never chooses a CLOSED edge: a destination nearest a closed road (or on it) goes to the nearest OPEN one, and every
    /// road closed ⇒ no road point. 🔴 Red-proof: the closed set ignored ⇒ the westbound (closed) carriageway ⇒ red.</summary>
    [Fact]
    public void CE13298_TheRoadPoint_SkipsAClosedEdge_ForTheNearestOpenOne()
    {
        var model = Sim.Ingest.NetworkParser.ParseXml(
            "<net><location netOffset=\"0,0\" convBoundary=\"0,0,600,600\" projParameter=\"!\"/>"
            + "<edge id=\"east\" from=\"a\" to=\"b\"><lane id=\"east_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"0,300 600,300\"/></edge>"
            + "<edge id=\"west\" from=\"b\" to=\"a\"><lane id=\"west_0\" index=\"0\" speed=\"13.9\" length=\"600\" shape=\"600,320 0,320\"/></edge></net>");
        var place = SumoNetPlacement.For(model, new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null);
        var closed = new[] { "west" };

        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 380), out var road, out bool onNet, closed: closed));
        Assert.False(onNet);
        Assert.Equal(300f, road.Y, 1);
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 320), out road, out onNet, closed: closed));   // ON the closed road: not "as it is"
        Assert.False(onNet);
        Assert.Equal(300f, road.Y, 1);
        Assert.True(TrafficRoadPoint.Near(model, place, new Vector2(400, 300), out road, out onNet, closed: closed));   // on the open one: as it is
        Assert.True(onNet);
        Assert.Equal(80.0, TrafficRoadPoint.OffNet(model, place, new Vector2(400, 380), closed), 1);
        Assert.False(TrafficRoadPoint.Near(model, place, new Vector2(400, 380), out _, out _, closed: new[] { "east", "west" }));
    }

    /// <summary>⭐⭐ <c>CE-16048</c> — ordered anew while SUMO drives it, through a stop in between (a run ordered again): the OLD intent's shadow is still in the frame and is seen for the new one, then SUMO swaps
    /// the two. That gap is a HOLD and the body follows the new shadow. 🔴 Red-proof (compiles): the swap test dropped ⇒ mode None in the gap, the drive failed (📐 <c>lc-showcase-square</c>: 17 times in a row).</summary>
    [Fact]
    public void CE16048_TheOldShadowSeenForTheNewOrder_ThenSwapped_IsAHold_NotALoss()
    {
        using var world = World(out var e);
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        world.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 2 });
        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(100, 50, 0f) }, now: 10.0);                                // intent 1's, still there
        follow.Execute(world, 0.05f);
        Frame(world, new[] { Shadow(105, 50, 0f) }, now: 10.5);
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 10.6);                                // taken back, the new one not there yet
        follow.Execute(world, 0.05f);
        Assert.Equal(KinematicsMode.Traffic, world.GetComponent<NavState>(e).Mode);           // ★ its drive goes on
        Assert.Equal(1, world.GetComponent<NavState>(e).IsBlocked);

        Frame(world, new[] { Shadow(106, 50, 0f) }, now: 11.1);                                // the new shadow
        follow.Execute(world, 0.05f);
        Assert.Equal<Vector3>(new Vector3(106, 50, 0), world.GetComponent<SimTransform>(e).Position);
        Assert.Equal(0, world.GetComponent<NavState>(e).IsBlocked);
    }

    /// <summary>⭐ <c>CE-9019</c> — a NEW Traffic intent replaces the shadow (the traffic node takes the old one back; the new one spawns a step later):
    /// that gap is a HOLD for the new intent, never "the shadow is gone" — while the SAME intent's shadow gone is still taken back.
    /// 🔴 Red-proof: the follow not keyed on the intent ⇒ mode None in the gap (📌 cv-blocked-road: every re-issue behind the breakdown lost its shadow).</summary>
    [Fact]
    public void CE9019_ANewIntentsShadowGap_IsAHold_NotALoss()
    {
        using var world = World(out var e);
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        world.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 1 });
        var follow = new TrafficShadowFollowSystem();
        Frame(world, new[] { Shadow(100, 50, 0f) }, now: 1.0);
        follow.Execute(world, 0.05f);

        world.GetComponentRW<Fdp.Toolkit.Navigation.NavigationIntent>(e).IntentId = 2;          // asked again: a new shadow
        Frame(world, Array.Empty<TrafficCarPose>(), now: 1.5);
        follow.Execute(world, 0.05f);
        Assert.Equal(KinematicsMode.Traffic, world.GetComponent<NavState>(e).Mode);           // waiting for it
        Assert.Equal(1, world.GetComponent<NavState>(e).IsBlocked);

        Frame(world, new[] { Shadow(101, 50, 0f) }, now: 2.0);                                 // the new shadow
        follow.Execute(world, 0.05f);
        Frame(world, Array.Empty<TrafficCarPose>(), now: 2.0 + TrafficShadowFollowSystem.SwapSeconds + 0.1);                                 // and it is gone, same intent: taken back
        follow.Execute(world, 0.05f);
        Assert.Equal(KinematicsMode.None, world.GetComponent<NavState>(e).Mode);
    }

    [Fact]
    public void G4_ABodyThisNodeDoesNotMove_IsLeftAlone()
    {
        using var world = World(out var e);
        world.SetAuthority<SimTransform>(e, false);
        Frame(world, new[] { Shadow(100, 50, 0f) }, now: 1.0);

        new TrafficShadowFollowSystem().Execute(world, 0.05f);

        Assert.Equal<Vector3>(new Vector3(10, 10, 0), world.GetComponent<SimTransform>(e).Position);
    }

    [Fact]
    public void G6_AShadow_IsNeverAReplica_AndIsDrawnAsAnEntity()
    {
        using var world = new EntityRepository();
        TrafficRuntimeTests.RegisterReplicaComponents(world);
        var body = world.CreateEntity();
        world.AddComponent(body, new SimTransform { Position = new Vector3(100, 50, 0), Rotation = Quaternion.Identity });
        world.AddComponent(body, new Fdp.Toolkit.Physics.Components.PhysicsCollider());
        var replicas = new TrafficReplicas(world, entityMap: null, localNodeId: 1);
        var shadow = Shadow(101, 50, 0f);

        replicas.Update(new[] { shadow });

        Assert.Empty(replicas.Replicas);
        Assert.True(replicas.IsEntity(shadow));
    }

    /// <summary>
    /// ⭐ <c>R-3039</c> S1 (docs/DESIGN_System_State_Inventory.md §6 #14) — the follow's memory survives a checkpoint restored into a fresh
    /// process: the shadow seen before the checkpoint and gone after it ends the mode (the body is taken back), and a shadow still there
    /// gives the body the speed of the step from the restored sighting. 🔴 Red-proof: as a field of the system, the fresh system read
    /// "never seen" — the body held (IsBlocked) forever instead of being taken back, and resumed at speed 0.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R3039_TheFollow_SurvivesACheckpointRestoredIntoAFreshSystem(bool shadowStillThere)
    {
        using var world = World(out var e);
        Frame(world, new[] { Shadow(100, 50, 0f) }, now: 1.0);
        new TrafficShadowFollowSystem().Execute(world, 0.05f);

        var kf = Fdp.Toolkit.Replay.WorldKeyframes.Capture(world, Fdp.Toolkit.Replay.CaptureOptions.Recording);
        using var fresh = new EntityRepository();
        Register(fresh);
        Fdp.Toolkit.Replay.WorldKeyframes.Apply(fresh, kf);
        fresh.SetAuthority<SimTransform>(e, true);
        Assert.True(fresh.HasComponent<TrafficShadowFollow>(e), "the keyframe carries the follow");

        Frame(fresh, shadowStillThere ? new[] { Shadow(105, 50, 0f) } : Array.Empty<TrafficCarPose>(), now: shadowStillThere ? 1.5 : 1.0 + TrafficShadowFollowSystem.SwapSeconds + 0.1);
        new TrafficShadowFollowSystem().Execute(fresh, 0.05f);

        var nav = fresh.GetComponent<NavState>(e);
        if (shadowStillThere)
        {
            Assert.Equal(KinematicsMode.Traffic, nav.Mode);
            Assert.Equal(10f, fresh.GetComponent<VehicleState>(e).Speed, 3);   // 5 m in 0.5 s, from the restored sighting
        }
        else
        {
            Assert.Equal(KinematicsMode.None, nav.Mode);   // taken back, not held
            Assert.Equal(0, nav.IsBlocked);
            Assert.False(fresh.HasComponent<TrafficShadowFollow>(e));
        }
    }

    /// <summary>⭐ <c>CE-9000</c> (C-1) — a body moving <c>InTrafficPriority</c> (a convoy's escort, beacon and siren on) is handed over FLAGGED priority; plain
    /// <c>InTraffic</c> is not. 🔴 Red-proof: drop the flag in <c>TrafficHandoverSystem.Gather</c> ⇒ red.</summary>
    [Fact]
    public void CE9000_TheEscortsHandover_CarriesItsPriority_APlainOneDoesNot()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        TrafficHandover[] Hand(Fdp.Toolkit.Navigation.RoadUse use)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(10, 10, 0), Rotation = Quaternion.Identity });
            world.AddComponent(e, new NetworkIdentity(7000 + e.Index));
            world.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent
            {
                Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 1,
                Flags = Fdp.Toolkit.Navigation.NavigationConstants.WithRoadUse(0, use),
            });
            var all = TrafficHandoverSystem.Gather(world, SumoNetPlacement.For(Sim.Ingest.NetworkParser.ParseXml("<net/>"), new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null));
            world.DestroyEntity(e);
            return all;
        }
        Assert.True(Assert.Single(Hand(Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority)).Priority);
        Assert.False(Assert.Single(Hand(Fdp.Toolkit.Navigation.RoadUse.InTraffic)).Priority);
    }

    /// <summary>⭐ <c>CE-13470</c> — a car in the traffic brakes for its destination: free far off, slower the nearer, a crawl at it; a point beside its line (round a corner, on the other carriageway) is not its final straight.</summary>
    [Fact]
    public void CE13470_ItBrakesForItsRoadPoint_OnItsFinalStraightOnly()
    {
        double? At(float ahead, float aside = 0f) => TrafficHandoverSystem.ApproachSpeed(Vector2.Zero, Vector2.UnitX, new Vector2(ahead, aside));
        Assert.Null(At(100f));
        Assert.InRange(At(30f)!.Value, 12.0, 12.6);
        Assert.InRange(At(5f)!.Value, 4.9, 5.4);
        Assert.Equal(TrafficHandoverSystem.ApproachEndMps, At(0f)!.Value, 3);
        Assert.Null(At(30f, 6f));
        Assert.Null(At(-10f));
    }

    /// <summary>⭐ <c>CE-9008</c> (C-6, generic) — a shadow's top speed is the speed its brain ASKED (the intent's <c>TargetSpeed</c>; none ⇒ SUMO's own), and a
    /// road column's lead is held lower while its tail lags — measured on the traffic node from the members' positions (no trail there on a cluster, C-8):
    /// a tight column keeps the asked speed, a stretched one is capped, a lagging tail at three gaps stops it. 🔴 Red-proofs: <c>Gather</c> ignoring
    /// <c>TargetSpeed</c> ⇒ the first row red; the column cap dropped ⇒ the stretched rows red.</summary>
    [Fact]
    public void CE9008_TheShadowsTopSpeed_IsTheAskedSpeed_AndAStretchedColumnsLeadIsHeldLower()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        world.RegisterComponent<CarKinem.Formation.FormationController>(); world.RegisterComponent<CarKinem.Formation.FormationFollower>();
        var place = SumoNetPlacement.For(Sim.Ingest.NetworkParser.ParseXml("<net/>"), new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null);
        Entity At(float x)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, 10, 0), Rotation = Quaternion.Identity });
            world.AddComponent(e, new NetworkIdentity(7100 + e.Index));
            return e;
        }
        var lead = At(100f);
        world.AddComponent(lead, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 1, TargetSpeed = 10f });
        double? Cap() => Assert.Single(TrafficHandoverSystem.Gather(world, place)).MaxSpeed;

        Assert.Equal(10.0, Cap()!.Value, 3);                                                  // the asked speed, no column

        world.AddComponent(lead, new CarKinem.Formation.FormationController
            { Type = CarKinem.Formation.FormationType.Column, Params = new CarKinem.Formation.FormationParams { Spacing = 15f } });
        var f1 = At(85f); var f2 = At(70f);
        world.AddComponent(f1, new CarKinem.Formation.FormationFollower { Leader = lead, SlotIndex = 1, IsInFormation = 1 });
        world.AddComponent(f2, new CarKinem.Formation.FormationFollower { Leader = lead, SlotIndex = 2, IsInFormation = 1 });
        Assert.Equal(10.0, Cap()!.Value, 3);                                                  // tight: 30 m for two gaps of 15

        world.GetComponentRW<SimTransform>(f2).Position = new Vector3(45f, 10, 0);           // the tail 25 m behind its place: 1⅔ gaps
        double held = Cap()!.Value;
        Assert.InRange(held, 4.0, 8.0);                                                       // 1 − (25 − 15)/30 = ⅔ of 10

        world.GetComponentRW<SimTransform>(f2).Position = new Vector3(10f, 10, 0);           // 60 m behind: past three gaps
        Assert.Equal(0.0, Cap()!.Value, 3);

        world.GetComponentRW<Fdp.Toolkit.Navigation.NavigationIntent>(lead).TargetSpeed = 0f;   // asked nothing: SUMO's own speed …
        world.GetComponentRW<SimTransform>(f2).Position = new Vector3(70f, 10, 0);
        Assert.Null(Cap());                                                                   // … and a tight column adds no cap
    }

    /// <summary>⭐⭐ <c>CE-13448</c> — SUMO takes the car into its lane, 2 m aside, in one step: whoever is aboard is moved with it, somebody beside it is not. 📐 lc-beacon: the policeman left behind for a tick "got in" again
    /// for 5.5 s. 🔴 Red-proof: <c>MoveThoseAboard</c> not called ⇒ red.</summary>
    [Fact]
    public void CE13448_TakenIntoItsLane_ThoseAboardAreMovedWithIt()
    {
        var world = World(out var e);
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        Entity Man() { var m = world.CreateEntity(); world.AddComponent(m, new SimTransform { Position = new Vector3(10, 10, 0), Rotation = Quaternion.Identity }); world.SetAuthority<SimTransform>(m, true); return m; }
        var aboard = Man(); var beside = Man();
        var seats = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 }; seats.Passengers[3] = aboard;
        world.AddComponent(e, seats);
        Frame(world, new[] { Shadow(10.5f, 8f, 0f) }, now: 1.0);
        new TrafficShadowFollowSystem().Execute(world, 0.05f);
        Assert.Equal((10.5f, 8f), ((float)world.GetComponent<SimTransform>(aboard).Position.X, (float)world.GetComponent<SimTransform>(aboard).Position.Y));
        Assert.Equal((10f, 10f), ((float)world.GetComponent<SimTransform>(beside).Position.X, (float)world.GetComponent<SimTransform>(beside).Position.Y));
    }

    /// <summary>⭐⭐ <c>CE-13448</c> (CE-13409 DB-4) — a man is in the car's door: SUMO is told to stand (top speed 0), and drives on when he sits. Somebody in ANOTHER car's door, or climbing elsewhere, holds nobody.
    /// 🔴 Red-proof: the cap dropped ⇒ row 1.</summary>
    [Theory]
    [InlineData(Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle, true, 0.0)]
    [InlineData(Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle, true, 0.0)]
    [InlineData(Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle, false, 10.0)]
    public void CE13448_AManInItsDoor_TheTrafficStandsForHim(Fdp.Toolkit.Navigation.TraversalKind kind, bool thisCar, double cap)
    {
        var world = new EntityRepository();
        Register(world);
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); world.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
        var car = world.CreateEntity();
        world.AddComponent(car, new SimTransform { Position = new Vector3(100, 10, 0), Rotation = Quaternion.Identity });
        world.AddComponent(car, new NetworkIdentity(7100));
        world.AddComponent(car, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, IntentId = 1, TargetSpeed = 10f });
        var other = world.CreateEntity(); var man = world.CreateEntity();
        world.AddComponent(man, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = kind, Vehicle = thisCar ? car : other });
        if (thisCar) Assert.Empty(TrafficHandoverSystem.Gather(world, SumoNetPlacement.For(Sim.Ingest.NetworkParser.ParseXml("<net/>"), new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null)));   // ⭐ CE-13470 — not in the traffic yet: it is not handed over before the man is in (SUMO would take it aside under him)
        Frame(world, new[] { Shadow(100f, 10f, 0f) with { Id = TrafficShadowFollowSystem.ShadowIdOf(7100), NetworkId = 7100 } }, now: 1.0);
        Assert.Equal(cap, Assert.Single(TrafficHandoverSystem.Gather(world, SumoNetPlacement.For(Sim.Ingest.NetworkParser.ParseXml("<net/>"), new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null))).MaxSpeed!.Value, 3);
        world.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man);
        Assert.Equal(10.0, Assert.Single(TrafficHandoverSystem.Gather(world, SumoNetPlacement.For(Sim.Ingest.NetworkParser.ParseXml("<net/>"), new Fdp.Toolkit.Terrain.TerrainSumoNet("x.net.xml", 0, 0), null))).MaxSpeed!.Value, 3);
    }

    private static TrafficCarPose Shadow(float x, float y, float yaw)
        => new(Owner: 800, Handle: new VehicleHandle(7, 1), Id: TrafficShadowFollowSystem.ShadowIdOf(Id), NetworkId: Id, TkbType: (Fdp.Core.TkbTypeId)(0), Color: 0,
               X: x, Y: y, Z: 0f, YawRad: yaw, Length: 5f, Width: 2f);

    private static void Frame(EntityRepository world, IReadOnlyList<TrafficCarPose> cars, double now)
    {
        world.SetSingleton(new GlobalTime { TotalTime = now, DeltaTime = 0.05f, TimeScale = 1f });
        world.SetSingletonManaged(new TrafficFrame(cars, _ => true, new Dictionary<int, byte>()));
    }

    private static EntityRepository World(out Entity e)
    {
        var world = new EntityRepository();
        Register(world);
        e = world.CreateEntity();
        world.AddComponent(e, new NavState { Mode = KinematicsMode.Traffic, FinalDestination = new Vector3(400, 400, 0), ArrivalRadius = 5f });
        world.AddComponent(e, new SimTransform { Position = new Vector3(10, 10, 0), Rotation = Quaternion.Identity });
        world.AddComponent(e, new SimVelocity());
        world.AddComponent(e, new VehicleState());
        world.AddComponent(e, new NetworkIdentity(Id));
        world.SetAuthority<SimTransform>(e, true);
        return world;
    }

    private static void Register(EntityRepository world)
    {
        world.RegisterComponent<NavState>();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();
        world.RegisterComponent<VehicleState>();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<TrafficShadowFollow>();
        world.RegisterManagedComponent<TrafficFrame>();
    }
}
