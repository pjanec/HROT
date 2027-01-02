using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Traffic;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Common.Services;

namespace Hrot.Traffic.Tests;

/// <summary>
/// ⭐ AQ93 §15 (slice 5, R-4031/R-4032, CV-12) over demo-city's real net, through the runtime and mirror every serving node runs:
/// pedestrians walk named by OUR allocator (K2) and are civilian replicas near our bodies (K3); a shot near them gives them up from SUMO
/// (K4) as creation requests for terrified civilians keeping their ids (K5), never more than the cap (K6).
/// </summary>
public sealed class PedestriansPanicIntoCiviliansTests
{
    private const int Walkers = 60;

    [Fact]
    public void K2K3_PedestriansWalk_NamedByOurAllocator_AndAreCivilianReplicasNearOurBodies()
    {
        using var h = Harness.Start(Walkers);
        h.Run(60.0);
        Assert.NotEmpty(h.Mirror.Pedestrians);
        Assert.All(h.Mirror.Pedestrians, p => Assert.InRange(p.NetworkId, Harness.FirstId + 1, h.LastId));

        var ped = h.Mirror.Pedestrians[0];
        h.Body(ped.X, ped.Y);
        h.Run(0.5);

        var e = Assert.Single(h.Mirror.Replicas!.Pedestrians.Where(kv => kv.Key.NetworkId == ped.NetworkId)).Value;
        Assert.Equal(TrafficPanicSystem.TypeOf(ped.NetworkId), h.World.GetComponentRO<TkbIdentity>(e).TkbType.Value);   // CE-4031: the type he converts into
        Assert.Equal(TrafficCar.KindPedestrian, h.World.GetComponentRO<TrafficCar>(e).Kind);
        Assert.Equal(ForceId.Neutral, h.World.GetComponentRO<EntityInfo>(e).ForceId);
        Assert.True(h.Map.TryGetEntity(ped.NetworkId, out var mapped) && mapped == e);
        Assert.True(h.Mirror.Replicas.IsPedReplica(ped));
        Assert.Equal(TrafficReplicas.ReplicaHealth, h.World.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e).Current);   // a burst can hit him (K7)
    }

    [Fact]
    public void K4K5_AShotNearPedestrians_GivesThemUp_AsTerrifiedCivilianRequests_KeepingTheirIds()
    {
        using var h = Harness.Start(Walkers);
        h.Run(60.0);
        var ped = h.Mirror.Pedestrians[0];
        var at = new Vector3(ped.X, ped.Y, 0f);

        h.Shoot(at);
        var requests = h.RunCollecting(2.0);

        Assert.NotEmpty(requests);
        Assert.Contains(requests, r => r.PreAllocatedNetworkId == ped.NetworkId);
        foreach (var r in requests)
        {
            Assert.Equal(0, r.OwnerAppInstanceId);   // the system picks the brain node (R-4029)
            Assert.True(r.IsTransient);
            Assert.InRange((long)r.TkbType, Hrot.Map.Common.TkbEntityTypes.Civilian_AdultMale, Hrot.Map.Common.TkbEntityTypes.Civilian_Elderly);
            Assert.Equal(TrafficPanicSystem.TypeOf(r.PreAllocatedNetworkId), (long)r.TkbType);
            var tf = Assert.IsType<SimTransform>(Assert.Single(r.InitialComponents!));
            Assert.True(Vector2.Distance(new(tf.Position.X, tf.Position.Y), new(at.X, at.Y)) <= TrafficDemand.DefaultShotPanicRadius + 5f);
            Assert.Contains("\"Fear\":1", r.InitialAttributesJson);
        }
        Assert.DoesNotContain(h.Mirror.Pedestrians, p => p.NetworkId == ped.NetworkId);   // SUMO gave him up (the Despawn, H14 S2)
        Assert.Equal(requests.Count, requests.Select(r => r.PreAllocatedNetworkId).Distinct().Count());
    }

    /// <summary>⭐⭐ <c>CE-3248</c> (docs/DESIGN_Civilians_And_Crowd_Control.md §7.17a TC-6) — a stone THROWN where the shot above was fired
    /// frightens nobody off the street: a throw is no gunshot. ✅ Red-proof: <c>Threw</c> dropped from <c>TrafficPanicSystem</c> ⇒ he is
    /// given up as K4 ⇒ red.</summary>
    [Fact]
    public void CE3248_AThrowNearPedestrians_GivesNobodyUp()
    {
        using var h = Harness.Start(Walkers);
        h.Run(60.0);
        var ped = h.Mirror.Pedestrians[0];
        var at = new Vector3(ped.X, ped.Y, 0f);

        h.Throw(at);
        Assert.Empty(h.RunCollecting(2.0));
    }

    [Fact]
    public void K6_NoMoreThanTheCap_AreGivenUp()
    {
        using var h = Harness.Start(Walkers, maxConverted: 2);
        h.Run(60.0);
        var ped = h.Mirror.Pedestrians[0];

        h.Blast(new Vector3(ped.X, ped.Y, 0f));
        var first = h.RunCollecting(1.0);
        h.Blast(new Vector3(ped.X, ped.Y, 0f));
        var second = h.RunCollecting(1.0);

        Assert.Equal(2, first.Count + second.Count);
        Assert.Equal(2, h.Runtime.Session!.Converted);
    }

    /// <summary>⭐ CE-4027 (AQ93 §8 P7's second half) — above the cap the frightened pedestrians stay SUMO's and FLEE there (SumoSharp H16):
    /// same ids, still replicas on the wire, running away from the blast. ⛔ Before: they stayed in SUMO calm, walking their old trips.</summary>
    [Fact]
    public void K6_AboveTheCap_TheRestFleeInsideSumo_KeepingTheirIds()
    {
        using var h = Harness.Start(Walkers, maxConverted: 1);
        h.Run(60.0);
        const float Inside = TrafficDemand.DefaultBlastPanicRadius - 10f;
        var all = h.Mirror.Pedestrians;
        var ped = all.MaxBy(c => all.Count(p => Vector2.Distance(new(p.X, p.Y), new(c.X, c.Y)) < Inside))!;   // the blast where most walk
        var at = new Vector2(ped.X, ped.Y);
        float Dist(TrafficPedPose p) => Vector2.Distance(new(p.X, p.Y), at);
        var near = all.Where(p => Dist(p) < Inside).ToDictionary(p => p.NetworkId, Dist);
        Assert.True(near.Count >= 3, $"only {near.Count} pedestrians near the blast");

        h.Blast(new Vector3(at, 0f));
        var requests = h.RunCollecting(1.0);
        Assert.Single(requests);
        Assert.Equal(1, h.Runtime.Session!.Converted);
        Assert.True(h.Runtime.Session.Fled >= near.Count - 2, $"fled {h.Runtime.Session.Fled} of {near.Count - 1} left in SUMO");

        h.Run(10.0);
        var stayed = h.Mirror.Pedestrians.Where(p => near.ContainsKey(p.NetworkId) && p.NetworkId != requests[0].PreAllocatedNetworkId).ToList();
        Assert.NotEmpty(stayed);   // SUMO's still: same ids on the wire (a fleeing ped is a new leg, not a despawn)
        // ⚠ not EVERY one: H16's second pass takes any route ENDING ≥ minDistance off when no route leads straight away, and a street can
        //   bend back past the blast first (📌 measured: one of four, 81.7 → 58.8 m at 10 s). Most run away, and on average they do.
        Assert.True(stayed.Count(p => Dist(p) > near[p.NetworkId]) * 2 > stayed.Count,
            "most did not run away: " + string.Join(", ", stayed.Select(p => $"{p.NetworkId} {near[p.NetworkId]:0.#}→{Dist(p):0.#}")));
        Assert.True(stayed.Average(p => Dist(p) - near[p.NetworkId]) > 10f, "the rest did not run away from the blast");
    }

    [Fact]
    public void K7_AHitPedestrian_IsGivenUp_AndTheHitReachesTheCivilianHeBecomes()
    {
        using var h = Harness.Start(Walkers, maxConverted: 1);
        h.Run(60.0);
        var ped = h.Mirror.Pedestrians[0];
        h.Body(ped.X, ped.Y);
        h.Run(0.5);
        var replica = h.Mirror.Replicas!.Pedestrians.First(kv => kv.Key.NetworkId == ped.NetworkId).Value;

        h.World.Bus.Publish(new DamageAssessedEvent { HitEntity = replica, TotalDamage = 35f, IsRemote = true });
        var requests = h.RunCollecting(1.0);

        var r = Assert.Single(requests);   // only him: a hit is not an incident, and it is never capped
        Assert.Equal(ped.NetworkId, r.PreAllocatedNetworkId);
        Assert.Contains(ped.NetworkId, h.Panic.HeldHits);

        // the brain node made him (here: by hand, under the same id) — the held hit is re-published to him, as this node's own
        var civilian = h.World.CreateEntity();
        h.World.AddComponent(civilian, new NetworkIdentity(ped.NetworkId));
        h.Map.Register(ped.NetworkId, civilian);
        var hits = h.RunCollectingHits(0.5);

        var delivered = Assert.Single(hits, x => x.HitEntity == civilian);
        Assert.Equal(35f, delivered.TotalDamage);
        Assert.False(delivered.IsRemote);
        Assert.Empty(h.Panic.HeldHits);
    }

    [Fact]
    public void K7_AHitCar_LeavesSumo_AsOurStoppedCar_KeepingItsId_AndItsDriverGetsOutInPanic()
    {
        using var h = Harness.Start(Walkers);
        h.Run(60.0);
        var car = h.Mirror.Cars.First(c => c.NetworkId > 0 && !TrafficReplicas.IsShadow(c));
        h.Body(car.X + 3f, car.Y + 3f);
        h.Run(0.5);
        var replica = h.Mirror.Replicas!.Replicas.Values.First(e => h.World.GetComponentRO<NetworkIdentity>(e).Value == car.NetworkId);
        var paint = h.World.GetComponentRO<EntityAppearance>(replica);   // how the traffic car is drawn

        h.World.Bus.Publish(new DamageAssessedEvent { HitEntity = replica, TotalDamage = 120f, IsRemote = true });
        var requests = h.RunCollecting(1.0);

        var ours = Assert.Single(requests, r => r.PreAllocatedNetworkId == car.NetworkId);
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, (long)ours.TkbType);   // no TKB car types here (T1): our civilian car
        Assert.True(ours.IsTransient);
        var at = Assert.IsType<SimTransform>(ours.InitialComponents![0]).Position;
        // ⭐⭐ CE-13442 — it KEEPS its paint: the replica's own, as a component (kept where the request is processed) AND as the Appearance.Colour attribute (kept when
        //   it crosses to another node). 🔴 Red-proof (compiles): RequestCar without the look ⇒ no EntityAppearance in the request ⇒ red (the type's default colour in the world).
        Assert.True(paint.HasColour);
        Assert.Equal(paint.ColorRgba, Assert.Single(ours.InitialComponents!.OfType<EntityAppearance>()).ColorRgba);
        using (var attrs = System.Text.Json.JsonDocument.Parse(ours.InitialAttributesJson!))
            Assert.Equal(paint.ColorRgba, (uint)attrs.RootElement.GetProperty("Appearance").GetProperty("Colour").GetInt64());
        Assert.True(Vector2.Distance(new(at.X, at.Y), new(car.X, car.Y)) < 15f, "our car stands where SUMO's was");
        var driver = Assert.Single(requests, r => r.PreAllocatedNetworkId == 0);
        Assert.InRange((long)driver.TkbType, Hrot.Map.Common.TkbEntityTypes.Civilian_AdultMale, Hrot.Map.Common.TkbEntityTypes.Civilian_Elderly);
        Assert.Contains("\"Fear\":1", driver.InitialAttributesJson);
        // ⭐ the user, 2026-12-02 (Player Join D-9): the given-up car and its driver are PLAYABLE, Neutral, through the creation attributes
        //   (never InitialComponents: a forwarded request drops it). Both JSONs must parse; the Playable.* attribute path itself is TheFourRoutingTablesAgreeTests'.
        AssertPlayable(ours.InitialAttributesJson, "Car " + car.NetworkId);
        AssertPlayable(driver.InitialAttributesJson, "Driver " + car.NetworkId);
        Assert.DoesNotContain(h.Mirror.Cars, c => c.NetworkId == car.NetworkId);   // gone from SUMO's wire (H15)
        Assert.Contains(car.NetworkId, h.Panic.HeldHits);                          // its hit waits for our car
        Assert.False(h.World.IsAlive(replica));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q1–Q3 (📄 DESIGN_City_Pattern_Of_Life.md §8.4; C-2) — THE TWO SWITCHES, end to end on the traffic node: our car with a <c>TripLeg</c> and an in-traffic intent becomes a PLAIN
    /// SUMO car under its id (ours ended, a record kept), SUMO drives it, and at its end the one request makes it ours again — the SAME id, type and paint, and no panicking driver (that is K7's).
    /// 🔴 Red-proofs (compiling): the Plain hand-over dropped ⇒ a shadow, ours never ended · the record's paint not passed ⇒ the id's paint, not the car's.
    /// </summary>
    [Fact]
    public void CE13445_OurCarBecomesSumos_UnderItsId_AndComesBackAtItsEnd_WithItsTypeAndPaint()
    {
        static int Records(EntityRepository w) { int n = 0; foreach (var _ in w.Query().With<Fdp.Toolkit.Traffic.TripLeg>().Build()) n++; return n; }
        using var h = Harness.Start(0);
        h.Handover = new TrafficHandoverSystem(h.Runtime);
        h.Switch = new TrafficSwitchSystem(h.Runtime);
        if (!h.World.IsComponentTypeRegistered<Fdp.Toolkit.Traffic.TripLeg>()) h.World.RegisterComponent<Fdp.Toolkit.Traffic.TripLeg>();
        if (!h.World.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>()) h.World.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
        if (!h.World.IsComponentTypeRegistered<EntityAppearance>()) h.World.RegisterComponent<EntityAppearance>();
        if (!h.World.IsComponentTypeRegistered<TkbIdentity>()) h.World.RegisterComponent<TkbIdentity>();
        h.Run(60.0);
        // a route a SUMO car really drove: where each car is now, and where it is 20 s later
        var before = h.Mirror.Cars.Where(c => c.NetworkId > 0 && !TrafficReplicas.IsShadow(c)).ToList();
        h.Run(20.0);
        TrafficCarPose from = default, to = default;
        foreach (var b in before)
            if (h.Mirror.Cars.FirstOrDefault(c => c.NetworkId == b.NetworkId) is { Id: not null } a && Vector2.Distance(new(a.X, a.Y), new(b.X, b.Y)) > 100f) { from = b; to = a; break; }
        Assert.True(from.Id is not null, "no car drove 100 m in 20 s — the rail proves nothing");
        const int Ours = 77777;
        const uint Paint = 0x3366CCFFu;
        var car = h.World.CreateEntity();
        h.World.AddComponent(car, new SimTransform { Position = new Vector3(from.X + 0.5f, from.Y, 0f), Rotation = SimMath.FromYaw(from.YawRad) });
        h.World.AddComponent(car, new NetworkIdentity { Value = Ours });
        h.World.AddComponent(car, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar });
        h.World.AddComponent(car, new EntityAppearance { ColorRgba = Paint });
        var end = new Vector3(to.X, to.Y, 0f);
        h.World.AddComponent(car, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.Traffic, FinalDestination = end, IntentId = 1 });
        h.World.AddComponent(car, new Fdp.Toolkit.Traffic.TripLeg { State = Fdp.Toolkit.Traffic.TripLegState.Asked, Leg = Fdp.Toolkit.Traffic.TripLegKind.Switch, End = end, Taker = 5 });

        h.Run(2.0);
        Assert.False(h.World.IsAlive(car), "ours is ended once SUMO has it");
        Assert.Equal(1, Records(h.World));   // the record
        Assert.Contains(h.Mirror.Cars, c => c.NetworkId == Ours && !TrafficReplicas.IsShadow(c));   // SUMO drives it under OUR id

        var back = new List<EntityCreationRequest>();
        for (int i = 0; i < 100 && !back.Any(r => r.PreAllocatedNetworkId == Ours); i++) back.AddRange(h.RunCollecting(2.0));
        var ours = Assert.Single(back, r => r.PreAllocatedNetworkId == Ours);
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, (long)ours.TkbType);
        Assert.Equal(Paint, Assert.Single(ours.InitialComponents!.OfType<EntityAppearance>()).ColorRgba);   // the car's own paint, kept
        Assert.True(Vector3.Distance((Vector3)((SimTransform)ours.InitialComponents![0]).Position, end) < 40f, "made ours again at its end");
        Assert.DoesNotContain(back, r => r.InitialAttributesJson?.Contains("Driver " + Ours) == true);   // no panicking driver: that is K7's
        Assert.Equal(0, Records(h.World));   // the record dropped
    }

    /// <summary>⭐ <c>CE-13446</c> B-1 (PL-5) — SUMO's background target is the demand × the hour's weight MINUS the household cars on the road (the switched ones), so the trips and SUMO's demand
    /// share one profile and none is counted twice. No scenario clock ⇒ noon. 🔴 Red-proof (compiling): the household cars not taken off ⇒ 10, not 9.</summary>
    [Fact]
    public void CE13446_TheBackgroundTarget_IsTheDemandAtTheHour_LessTheHouseholdCarsOnTheRoad()
    {
        using var h = Harness.Start(0);
        if (!h.World.IsComponentTypeRegistered<Fdp.Toolkit.Traffic.TripLeg>()) h.World.RegisterComponent<Fdp.Toolkit.Traffic.TripLeg>();
        var sw = new TrafficSwitchSystem(h.Runtime);
        foreach (var e in h.World.Query().With<TrafficDemand>().Build())
        {
            var d = h.World.GetComponentRO<TrafficDemand>(e);
            Assert.Equal(20, d.TargetCars);
            for (int hour = 0; hour < 24; hour++) d.Hourly[hour] = 1f;
            d.Hourly[12] = 0.5f;
            h.World.SetComponent(e, d);
        }
        sw.Execute(h.World, 0.25f);
        Assert.Equal(10, sw.BackgroundTarget(h.World));   // 20 × 0.5 at noon
        var record = h.World.CreateEntity();
        h.World.AddComponent(record, new Fdp.Toolkit.Traffic.TripLeg { State = Fdp.Toolkit.Traffic.TripLegState.WithSumo, Car = 5 });
        Assert.Equal(9, sw.BackgroundTarget(h.World));    // one household car on the road: SUMO adds one less
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13419</c> (🔒 user: "panicked drivers going out of sumo vehicle … can now open vehicle door") — the driver of a car SUMO gives up is created IN it: at the driver's seat, with the seat he is boarded into; and
    /// every road-traffic type has that seat and a door for it. 🔴 Red-proofs (compiling): the seat not asked ⇒ he stands 1.8 m beside it, no PresetSeat · only a seat CALLED Driver taken ⇒ the CivilianCar's driver stands beside it.
    /// </summary>
    [Fact]
    public void CE13419_TheDriverOfAGivenUpCar_IsCreatedInHisSeat()
    {
        using var h = Harness.Start(Walkers);
        var types = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(types);
        h.World.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(types);
        h.Run(60.0);
        var car = h.Mirror.Cars.First(c => c.NetworkId > 0 && !TrafficReplicas.IsShadow(c));
        h.Body(car.X + 3f, car.Y + 3f);
        h.Run(0.5);
        var replica = h.Mirror.Replicas!.Replicas.Values.First(e => h.World.GetComponentRO<NetworkIdentity>(e).Value == car.NetworkId);
        h.World.Bus.Publish(new DamageAssessedEvent { HitEntity = replica, TotalDamage = 120f, IsRemote = true });
        long wasType = (long)h.World.GetComponentRO<TkbIdentity>(replica).TkbType;
        var requests = h.RunCollecting(1.0);
        var ours = Assert.Single(requests, r => r.PreAllocatedNetworkId == car.NetworkId);
        // ⭐ CE-13442 ② — a car of a MAPPED type comes back as that type (a hatchback stays a hatchback), never the Urban_CivilianCar fallback
        Assert.NotEqual(0L, wasType);
        Assert.Equal(wasType, (long)ours.TkbType);
        var driver = Assert.Single(requests, r => r.PreAllocatedNetworkId == 0);
        using var doc = System.Text.Json.JsonDocument.Parse(driver.InitialAttributesJson!);
        Assert.Equal(car.NetworkId, doc.RootElement.GetProperty("PresetSeat").GetProperty("Vehicle").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("PresetSeat").GetProperty("Index").GetInt32());
        Assert.Equal(1, doc.RootElement.GetProperty("Fear").GetInt32());
        var at = (SimTransform)ours.InitialComponents![0];
        var him = Vector3.Transform((Vector3)((SimTransform)driver.InitialComponents![0]).Position - (Vector3)at.Position, Quaternion.Conjugate(at.Rotation));
        Assert.True(Vector3.Distance(him, TrafficPanicSystem.DriversSeat(h.World, (long)ours.TkbType)!.Value) < 0.01f, $"in his seat: {him}");

        foreach (var type in new long[] { Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, 1050, 1051, 1053, 1054, 1055, 1056 })
        {
            Assert.True(types.TryGetByType(type, out var t));
            var seat = Assert.NotNull(TrafficPanicSystem.DriversSeat(h.World, type));
            float half = t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.VehicleParametersDto>()!.Width * 0.5f;
            var door = Assert.Single(Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(t), d => d.Seats.Contains(0));
            Assert.True(seat.Y > 0f && seat.Y < half && door.PointY > half && MathF.Abs(door.PointX - seat.X) < 0.5f, $"{type}: at the left, his door beside him");
        }
        Assert.NotNull(TrafficPanicSystem.DriversSeat(h.World, Hrot.Map.Common.TkbEntityTypes.Urban_TrafficBus));   // out through the bus's own door
    }

    private static void AssertPlayable(string? json, string slot)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json!);
        var p = doc.RootElement.GetProperty("Playable");
        Assert.Equal("FORCE_NEUTRAL", p.GetProperty("Side").GetString());
        Assert.Equal(slot, p.GetProperty("SlotName").GetString());
        Assert.True(System.Text.Encoding.UTF8.GetByteCount(slot) <= 31, "a slot name fits FixedString32");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1959</c> (the user, `2026-11-17`: "SUMO cars ignore hits — the car neither stops nor does its driver bail out") — in CAR-ONLY traffic (no SUMO
    /// pedestrians: <c>cv-red-lights</c> keeps 600 cars and 0 walkers) a HIT car is still given up (K7 / §8.7 G4) and a driver who hears the fight still abandons his
    /// car (CE-7011). 📐 The whole system returned at its top unless the demand had pedestrians (slice 5a's gate, kept when 5c's cars and CE-7011 joined it); every
    /// rail above starts WITH walkers, which is why none saw it. 🔴 Red-proof: gate on pedestrians again ⇒ no request for the car.
    /// </summary>
    [Fact]
    public void CE1959_InCarOnlyTraffic_AHitCarIsGivenUp_AndADriverHearingTheFightAbandonsHis()
    {
        using var h = Harness.Start(0);
        h.Run(60.0);
        var cars = h.Mirror.Cars.Where(c => c.NetworkId > 0 && !TrafficReplicas.IsShadow(c)).Take(2).ToList();
        Assert.Equal(2, cars.Count);
        foreach (var c in cars) h.Body(c.X + 3f, c.Y + 3f);
        h.Run(0.5);
        var hit = h.Mirror.Replicas!.Replicas.Values.First(e => h.World.GetComponentRO<NetworkIdentity>(e).Value == cars[0].NetworkId);
        h.World.Bus.Publish(new DamageAssessedEvent { HitEntity = hit, TotalDamage = 120f, IsRemote = true });
        var requests = h.RunCollecting(1.0);
        Assert.Contains(requests, r => r.PreAllocatedNetworkId == cars[0].NetworkId);   // the hit car: our stopped car
        Assert.Contains(cars[0].NetworkId, h.Panic.HeldHits);                           // its hit waits for it

        var heard = h.Mirror.Replicas!.Replicas.Values.FirstOrDefault(e => h.World.GetComponentRO<NetworkIdentity>(e).Value == cars[1].NetworkId);
        if (!heard.IsNull)
        {
            h.Shoot(h.World.GetComponentRO<SimTransform>(heard).Position + new Vector3(10f, 0f, 0f));
            Assert.Contains(h.RunCollecting(1.0), r => r.PreAllocatedNetworkId == cars[1].NetworkId);   // the driver who heard it
        }
    }

    /// <summary>⭐⭐ <c>CE-7011</c> (City Battle §3c; lane default R-7005) — a car whose driver HEARS the fight: a shot 10 m from a SUMO car gives it up
    /// as a hit car is given up (our stopped car keeping its id, its driver out in panic) — with no damage held; a second shot does not give it up
    /// twice, and a car 60 m away keeps driving. ✅ Red-proof: the noise arm removed ⇒ no request for the car.</summary>
    [Fact]
    public void CE7011_AShotBesideACar_ItsDriverAbandonsIt_ACarFarAwayDrivesOn()
    {
        using var h = Harness.Start(Walkers);
        h.Run(60.0);
        var car = h.Mirror.Cars.First(c => c.NetworkId > 0 && !TrafficReplicas.IsShadow(c));
        h.Body(car.X + 3f, car.Y + 3f);
        h.Run(0.5);
        var replica = h.Mirror.Replicas!.Replicas.Values.First(e => h.World.GetComponentRO<NetworkIdentity>(e).Value == car.NetworkId);
        var at = h.World.GetComponentRO<SimTransform>(replica).Position;

        h.Shoot(at + new Vector3(10f, 0f, 0f));
        var requests = h.RunCollecting(1.0);
        var ours = Assert.Single(requests, r => r.PreAllocatedNetworkId == car.NetworkId);
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, (long)ours.TkbType);
        var driver = Assert.Single(requests, r => r.PreAllocatedNetworkId == 0);
        Assert.Contains("\"Fear\":1", driver.InitialAttributesJson);
        Assert.Empty(h.Panic.HeldHits);                                                  // noise: no hit to deliver
        Assert.DoesNotContain(h.Mirror.Cars, c => c.NetworkId == car.NetworkId);         // gone from SUMO's wire

        h.Shoot(at + new Vector3(10f, 0f, 0f));
        Assert.DoesNotContain(h.RunCollecting(1.0), r => r.PreAllocatedNetworkId == car.NetworkId);   // once
        // ⭐ every car given up by this noise stood within DriverPanicMetres of the shot (the replica's pose when it was given up)
        Assert.All(requests.Where(r => r.TkbType == (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar),
                   r => Assert.True(Vector2.Distance(new(((SimTransform)r.InitialComponents![0]).Position.X, ((SimTransform)r.InitialComponents![0]).Position.Y), new(at.X + 10f, at.Y))
                                    <= TrafficPanicSystem.DriverPanicMetres + 15f));
    }

    [Fact]
    public void K5_AReleasedPedestrian_LosesItsReplica_AndIsNotRemade()
    {
        var world = new EntityRepository();
        TrafficRuntimeTests.RegisterReplicaComponents(world);
        var body = world.CreateEntity();
        world.AddComponent(body, new SimTransform { Rotation = Quaternion.Identity });
        world.AddComponent(body, new PhysicsCollider { Radius = 0.4f, Height = 1.8f, CollisionLayer = 1 });
        var map = new NetworkEntityMap();
        var replicas = new TrafficReplicas(world, map, localNodeId: 3);
        var ped = new TrafficPedPose(3, 4242, "4242", 10f, 0f, 0f, 0f);

        replicas.Update(Array.Empty<TrafficCarPose>(), new[] { ped });
        var e = replicas.Pedestrians[(3, 4242)];

        replicas.Release(4242);
        Assert.False(world.IsAlive(e));
        Assert.False(map.TryGetEntity(4242, out _));

        replicas.Update(Array.Empty<TrafficCarPose>(), new[] { ped });   // SUMO still shows him for a frame
        Assert.Empty(replicas.Pedestrians);
        replicas.Update(Array.Empty<TrafficCarPose>(), Array.Empty<TrafficPedPose>());
        replicas.Update(Array.Empty<TrafficCarPose>(), new[] { ped });   // a new pedestrian with that name later is a replica again
        Assert.Single(replicas.Pedestrians);
        world.Dispose();
    }

    /// <summary>⭐ CE-18111 (found running the Living City showcase) — a SUMO car whose id a live entity already holds is not made a second time; the same car under a NEW handle is remade once its old
    /// replica is gone. 🔴 Red-proof: the live-id test dropped ⇒ "NetworkId 4242 already registered" thrown out of the mirror, which aborts the whole sim step, every step.</summary>
    [Fact]
    public void CE18111_ACar_IsNeverMadeOverALiveId()
    {
        var world = new EntityRepository();
        TrafficRuntimeTests.RegisterReplicaComponents(world);
        var body = world.CreateEntity();
        world.AddComponent(body, new SimTransform { Rotation = Quaternion.Identity });
        world.AddComponent(body, new PhysicsCollider { Radius = 0.4f, Height = 1.8f, CollisionLayer = 1 });
        var map = new NetworkEntityMap();
        var replicas = new TrafficReplicas(world, map, localNodeId: 3);
        TrafficCarPose Car(uint index) => new(3, new Sim.Core.VehicleHandle(index, 1), "4242", 4242, (Fdp.Core.TkbTypeId)TkbEntityTypes.Urban_CivilianCar, 0u, 10f, 0f, 0f, 0f, 4.5f, 1.8f);

        map.Register(4242, body);                             // the id is somebody's
        int before = world.EntityCount;
        replicas.Update(new[] { Car(1) });
        Assert.Empty(replicas.Replicas);
        Assert.Equal(before, world.EntityCount);              // nothing left behind

        map.Unregister(4242, currentFrame: 0u);
        replicas.Update(new[] { Car(1) });
        Assert.Single(replicas.Replicas);
        replicas.Update(new[] { Car(2) });                    // the same car, a new handle: the old replica goes first
        replicas.Update(new[] { Car(2) });
        Assert.Equal(2u, (uint)Assert.Single(replicas.Replicas).Key.Handle.Index);
        world.Dispose();
    }

    [Fact]
    public void K5_TheFright_IsTheCreationAttributes()
    {
        Assert.Equal("{\"Heading\":90,\"Fear\":1,\"FrightFrom\":{\"X\":1.5,\"Y\":-2,\"Z\":0}}",
            TrafficPanicSystem.FrightJson(0.0, new Vector3(1.5f, -2f, 0f)));
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Civilian_Child, TrafficPanicSystem.TypeOf(18));
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Civilian_Elderly, TrafficPanicSystem.TypeOf(29));
    }

    private sealed class Harness : IDisposable
    {
        public const int FirstId = 90000;
        private int _next = FirstId;
        private double _t = 100.0;
        public EntityRepository World = null!;
        public TrafficRuntime Runtime = null!;
        public TrafficMirrorSystem Mirror = null!;
        public TrafficPanicSystem Panic = null!;
        /// <summary>⭐ CE-13445 — the hand-over and the switch, run each frame when set (the switch rail).</summary>
        public TrafficHandoverSystem? Handover;
        public TrafficSwitchSystem? Switch;
        public NetworkEntityMap Map = new();
        public int LastId => Interlocked.CompareExchange(ref _next, 0, 0);

        public static Harness Start(int walkers, int maxConverted = 0)
        {
            var h = new Harness();
            h.World = new EntityRepository();
            var residency = new TerrainResidency(new TerrainCatalog(new[] { TrafficRoadSceneTests.TerrainRoot() }), new CarKinem.Road.RoadNetworkHolder());
            residency.AttachContent(new SumoNetTerrainLoader());
            residency.Commit(h.World, residency.Prepare("demo-city"));
            TrafficRuntimeTests.RegisterReplicaComponents(h.World);
            h.World.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            h.World.RegisterComponent<TrafficDemand>();
            h.World.Bus.Register<WeaponFireNotification>();
            h.World.Bus.Register<DetonationNotification>();
            h.World.Bus.RegisterManaged<EntityCreationRequest>();
            h.World.Bus.Register<DamageAssessedEvent>();
            h.Runtime = new TrafficRuntime(new TrafficServeOptions(() => Interlocked.Increment(ref h._next), Participant: null, Source: 1));
            h.Mirror = new TrafficMirrorSystem(h.Runtime, participant: null, entityMap: h.Map, localNodeId: 1);
            var mirror = h.Mirror;
            h.Panic = new TrafficPanicSystem(h.Runtime, () => mirror.Replicas, h.Map);
            var traffic = h.World.CreateEntity();
            var demand = TrafficDemand.Default;
            demand.TargetCars = 20;
            demand.TargetPedestrians = walkers;
            demand.MaxConverted = maxConverted;
            h.World.AddComponent(traffic, demand);
            return h;
        }

        public void Body(float x, float y)
        {
            var e = World.CreateEntity();
            World.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            World.AddComponent(e, new PhysicsCollider { Radius = 0.4f, Height = 1.8f, CollisionLayer = 1 });
        }

        public void Shoot(Vector3 at) => World.Bus.Publish(new WeaponFireNotification { Origin = at, Quantity = 1 });

        // ⭐ CE-3248 — a man throwing from his HANDS mount (his type's last): the one test every fire reader asks is PersonHands.Threw
        public void Throw(Vector3 at)
        {
            const long ThrowerType = 9302;
            if (!World.IsComponentTypeRegistered<TkbIdentity>()) World.RegisterComponent<TkbIdentity>();
            var thrower = new Fdp.Interfaces.TkbTemplate("Thrower", ThrowerType);
            thrower.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { Fdp.Toolkit.Combat.PersonHands.Mount() } });
            if (World.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && World.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is Fdp.Toolkit.Tkb.TkbDatabase db)
                db.Register(thrower);
            else
            {
                var fresh = new Fdp.Toolkit.Tkb.TkbDatabase();
                fresh.Register(thrower);
                World.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(fresh);
            }
            var man = World.CreateEntity();
            World.AddComponent(man, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            World.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(ThrowerType) });
            World.Bus.Publish(new WeaponFireNotification { Shooter = man, WeaponIndex = 0, Origin = at, Quantity = 1 });
        }

        public void Blast(Vector3 at) => World.Bus.Publish(new DetonationNotification { HitX = at.X, HitY = at.Y, HitZ = at.Z });

        public void Run(double seconds) => RunCollecting(seconds);

        // One frame: the mirror and the panic system on the main thread, the stepping thread inline, as TrafficRuntimeTests.Frame.
        public List<EntityCreationRequest> RunCollecting(double seconds)
        {
            var got = new List<EntityCreationRequest>();
            for (double end = _t + seconds; _t < end;)
            {
                World.SetSingleton(new GlobalTime { TotalTime = _t += 0.25, DeltaTime = 0.25f, TimeScale = 1f });
                World.Bus.SwapBuffers();
                got.AddRange(World.Bus.ReadManaged<EntityCreationRequest>());
                Mirror.Execute(World, 0.25f);
                Panic.Execute(World, 0.25f);
                Handover?.Execute(World, 0.25f);
                Switch?.Execute(World, 0.25f);
                Runtime.SteppingTick();
            }
            World.Bus.SwapBuffers();
            got.AddRange(World.Bus.ReadManaged<EntityCreationRequest>());
            Mirror.Execute(World, 0f);
            Panic.Execute(World, 0f);
            World.Bus.SwapBuffers();
            got.AddRange(World.Bus.ReadManaged<EntityCreationRequest>());
            return got;
        }

        public List<DamageAssessedEvent> RunCollectingHits(double seconds)
        {
            var got = new List<DamageAssessedEvent>();
            for (double end = _t + seconds; _t < end;)
            {
                World.SetSingleton(new GlobalTime { TotalTime = _t += 0.25, DeltaTime = 0.25f, TimeScale = 1f });
                World.Bus.SwapBuffers();
                foreach (var hit in World.Bus.Read<DamageAssessedEvent>()) got.Add(hit);
                Mirror.Execute(World, 0.25f);
                Panic.Execute(World, 0.25f);
                Handover?.Execute(World, 0.25f);
                Switch?.Execute(World, 0.25f);
                Runtime.SteppingTick();
            }
            World.Bus.SwapBuffers();
            foreach (var hit in World.Bus.Read<DamageAssessedEvent>()) got.Add(hit);
            return got;
        }

        public void Dispose()
        {
            Runtime.Dispose();
            World.Dispose();
        }
    }
}
