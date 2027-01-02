using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.NetworkSpawning;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Traffic;

namespace Hrot.Traffic;

/// <summary>
/// ⭐⭐ <c>CE-13445</c> Q1–Q3 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q1–Q3; §8.2 C-2 — 🔒 the user: "car is SUMO as long as it drives on the road network … and stops being SUMO
/// when it needs to do stuff SUMO cant") — THE TWO SWITCHES, one id, on the traffic node. ① ours → SUMO: a car whose brain put a <see cref="TripLeg"/> on it is handed over as a PLAIN vehicle named by its
/// id (<see cref="TrafficHandoverSystem.Gather"/>); once SUMO took it (<see cref="TrafficSession.TryTakeSwitched"/>) this keeps a record — the end, the taker, the car's type + paint — on a traffic-local
/// entity and ends our car through the one teardown (<see cref="NetworkEntityDestroy"/>). ⭐ No replica is made over a live id (<c>TrafficReplicas</c>), so SUMO's car is drawn only once ours is gone.
/// ② SUMO → ours: the record follows the plain vehicle's pose in the frame; when it vanishes (it ARRIVES at its end road point and leaves the sim) the car is made ours again through the one request
/// (<see cref="TrafficPanicSystem.PublishCar"/>: same id, pose, type, paint) and the record is dropped. A car hit on the way is SUMO's K7 conversion — its id is live again, the record is dropped.
/// </summary>
[UpdateInPhase(SystemPhase.Simulation)]
[TickMode(TickPolicy.WhenTimeAdvances)]
[Fdp.Core.NotState("a system, classified on its own")]
public sealed class TrafficSwitchSystem : IEcsModuleSystem
{
    private readonly TrafficRuntime _runtime;
    private EntityQuery? _cars, _records, _live, _demands;
    private EntityRepository? _queried;
    [Fdp.Core.FrameScratch("this tick's records to drop")]
    private readonly List<Entity> _drop = new();

    public TrafficSwitchSystem(TrafficRuntime runtime) => _runtime = runtime ?? throw new System.ArgumentNullException(nameof(runtime));

    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is not EntityRepository world || !world.IsComponentTypeRegistered<TripLeg>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return;
        if (!ReferenceEquals(world, _queried))
        {
            _cars = world.Query().With<TripLeg>().With<NetworkIdentity>().Build();
            _records = world.Query().With<TripLeg>().Without<NetworkIdentity>().Build();
            _live = world.Query().With<NetworkIdentity>().Build();
            _demands = world.IsComponentTypeRegistered<TrafficDemand>() ? world.Query().With<TrafficDemand>().Build() : null;
            _queried = world;
        }
        var session = _runtime.Session;
        while (session != null && session.TryTakeSwitched(out int id)) Switched(world, id);
        Follow(world, session);
        _runtime.SetCarTarget(BackgroundTarget(world));
    }

    /// <summary>⭐⭐ CE-13446 B-1 (PL-5) — SUMO's background target now: <c>TargetCars × Hourly[h]</c> minus the household cars on the road (the switched ones — SumoSharp does not count an external
    /// car toward its target), so the household trips and SUMO's demand share ONE profile and no trip is counted twice. −1 with no demand (the demand's own target stands).</summary>
    public int BackgroundTarget(EntityRepository world)
    {
        if (!world.IsComponentTypeRegistered<TrafficDemand>()) return -1;
        TrafficDemand demand = default; bool found = false;
        foreach (var e in _demands!) { demand = world.GetComponentRO<TrafficDemand>(e); found = true; break; }
        if (!found) return -1;
        int hour = Fdp.Toolkit.Weather.ScenarioTime.TryClock(world, out var clock)
            ? Fdp.Toolkit.CityLife.CityPacing.HourOf(clock.StartUtcTicks, clock.DisplayUtcOffsetMinutes, world.SimulationTime) : 12;
        int onTheRoad = 0;
        foreach (var r in _records!) if (world.GetComponentRO<TripLeg>(r).State == TripLegState.WithSumo) onTheRoad++;
        return Math.Max(0, (int)MathF.Round(Math.Max(0, demand.TargetCars) * demand.HourWeight(hour)) - onTheRoad);
    }

    // ① SUMO took car `id`: keep the record, end ours.
    private void Switched(EntityRepository world, int id)
    {
        foreach (var car in _cars!)
        {
            if (world.GetComponentRO<NetworkIdentity>(car).Value != id) continue;
            var asked = world.GetComponentRO<TripLeg>(car);
            if (asked.State != TripLegState.Asked || asked.Leg != TripLegKind.Switch) continue;
            var at = world.HasComponent<SimTransform>(car) ? world.GetComponentRO<SimTransform>(car) : default;
            var record = world.CreateEntity();
            world.AddComponent(record, new TripLeg
            {
                State = TripLegState.WithSumo, End = asked.End, Taker = asked.Taker, Car = id,
                Type = world.HasComponent<TkbIdentity>(car) ? (long)world.GetComponentRO<TkbIdentity>(car).TkbType : 0,
                Paint = world.HasComponent<EntityAppearance>(car) ? world.GetComponentRO<EntityAppearance>(car).ColorRgba : 0u,
                LastX = at.Position.X, LastY = at.Position.Y, LastZ = at.Position.Z, LastYaw = SimMath.ExtractYaw(at.Rotation),
            });
            if (!NetworkEntityDestroy.Request(world, car, "switched to a plain SUMO car (CE-13445 C-2)")) world.DestroyEntity(car);
            Fdp.Core.Logging.FdpLog<TrafficSwitchSystem>.Info("[Traffic] switch: car {0} is SUMO's — ours ended, its record kept", id);
            return;
        }
    }

    // ② each record follows its plain SUMO car; when SUMO lets it go, the car is ours again.
    private void Follow(EntityRepository world, TrafficSession? session)
    {
        var frame = TrafficFrame.Of(world);
        _drop.Clear();
        foreach (var record in _records!)
        {
            var leg = world.GetComponentRO<TripLeg>(record);
            if (leg.State != TripLegState.WithSumo) continue;
            bool inSumo = false;
            if (frame != null)
            {
                var cars = frame.Cars;
                for (int i = 0; i < cars.Count; i++)
                {
                    if (cars[i].NetworkId != leg.Car) continue;
                    leg.LastX = cars[i].X; leg.LastY = cars[i].Y; leg.LastZ = cars[i].Z; leg.LastYaw = cars[i].YawRad; leg.Seen = 1;
                    inSumo = true;
                    break;
                }
            }
            if (inSumo) { world.SetComponent(record, leg); continue; }
            if (leg.Seen == 0) continue;   // not shown yet (the step after the spawn)
            _drop.Add(record);
            if (Live(world, leg.Car)) continue;   // hit on the way (K7 made it ours), or ours still being torn down: nothing to make
            var at = new Vector3(leg.LastX, leg.LastY, leg.LastZ);
            // ⭐ SUMO ends the car AT the road point it was sent to (H13 arrivalPos); the last frame saw it up to a step before. Recomputed through the SAME two functions the hand-over used
            //   (VehicleEntrances.Of, TrafficRoadPoint.Near by direction), the car is made there — 📐 pl-house-garage: last seen 7.7 m short of garage-2's road point.
            if (EndRoadPoint(world, in leg, out var road) && Vector2.Distance(road, new Vector2(at.X, at.Y)) < ArrivalReachMetres) at = new Vector3(road, at.Z);
            TrafficPanicSystem.PublishCar(world, at, leg.LastYaw, leg.Car,
                leg.Type > 0 ? leg.Type : Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, leg.Paint);
            session?.ForgetSwitched(leg.Car);
            Fdp.Core.Logging.FdpLog<TrafficSwitchSystem>.Info("[Traffic] switch: car {0} left SUMO at ({1:0.0}, {2:0.0}) — ours again", leg.Car, leg.LastX, leg.LastY);
        }
        for (int i = 0; i < _drop.Count; i++) world.DestroyEntity(_drop[i]);
    }

    /// <summary>How far from its end road point a vanished car is taken as ARRIVED there (m) — a step at city speed and some.</summary>
    public const float ArrivalReachMetres = 20f;

    private static bool EndRoadPoint(EntityRepository world, in TripLeg leg, out Vector2 road)
    {
        road = default;
        var net = TrafficNetCache.Of(world);
        if (net is null) return false;
        var terrain = world.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
        var entrance = Fdp.Toolkit.Spatial.Eqs.VehicleEntrances.Of(terrain, leg.End);
        bool isEntrance = entrance != (Vector3)leg.End;
        return TrafficRoadPoint.Near(net.Model, net.Placement, new Vector2(entrance.X, entrance.Y), out road, out _, new Vector2(leg.LastX, leg.LastY), byDirection: isEntrance);
    }

    private bool Live(EntityRepository world, int id)
    {
        foreach (var e in _live!) if (world.GetComponentRO<NetworkIdentity>(e).Value == id) return true;
        return false;
    }
}
