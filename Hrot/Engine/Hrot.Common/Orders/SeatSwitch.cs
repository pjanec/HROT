using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;

namespace Hrot.Common.Orders;

/// <summary>
/// ⭐ <c>CE-1210</c> (docs/DESIGN_Entity_Control.md §8n MS-1…MS-6, R-1018) — SEAT SWITCHING in a vehicle with crewed weapons: its seats are
/// the vehicle itself (the driver / pilot seat — possessing the vehicle, as today) and, for each STATION whose operating seat holds a man,
/// that man (possessed, the vehicle is released and flies its order, MS-1). An empty gunner seat is skipped (MS-4). Read off the replicated
/// passenger list and the type's stations, so it answers on the possessing node.
/// </summary>
public static class SeatSwitch
{
    /// <summary>A seated gunner's eye above the seat's place (the seat's Z is the hips, Carriage.InSeat) (m).</summary>
    public const float EyeAboveHips = 0.72f;

    /// <summary>The vehicle <paramref name="unit"/> plays a seat of: itself when it has stations, else the vehicle he sits in; null otherwise.</summary>
    public static Entity VehicleOf(EntityRepository w, Entity unit) => DriveHandOver.VehicleOf(w, unit);

    /// <summary>The seats of <paramref name="vehicle"/> in order: the vehicle (its driver / pilot seat), then each operating seat's man.</summary>
    public static List<Entity> Seats(EntityRepository w, Entity vehicle)
    {
        var seats = new List<Entity>();
        Seats(w, vehicle, seats);
        return seats;
    }

    /// <summary>⭐ <c>CE-11099</c> — <see cref="Seats(EntityRepository, Entity)"/> into a list the caller keeps (cleared first): no allocation per call, for a per-frame reader (the gateway's HUD).</summary>
    public static void Seats(EntityRepository w, Entity vehicle, List<Entity> into)
    {
        into.Clear();
        if (vehicle.IsNull || !w.IsAlive(vehicle) || !Has<CarrierStations>(w, vehicle) || !Has<PassengerBuffer>(w, vehicle)) return;
        into.Add(vehicle);
        ref readonly var list = ref w.GetComponentRO<PassengerBuffer>(vehicle);
        ref readonly var stations = ref w.GetComponentRO<CarrierStations>(vehicle);
        for (int i = 0; i < PassengerBuffer.Capacity; i++)
        {
            if (!stations.IsStation(i) || list.Passengers[i].IsNull) continue;
            int g = stations.Seats[i].OperatedBy;
            if (g < 0 || g >= PassengerBuffer.Capacity) continue;
            var man = list.Passengers[g];
            if (!man.IsNull && w.IsAlive(man) && Fdp.Toolkit.Combat.Injury.IsInTheFight(w, man) && !into.Contains(man)) into.Add(man);
        }
    }

    /// <summary>
    /// ⭐ <c>R-4096</c> (C-3′, MW-1 seat switching) — the seats <paramref name="unit"/>'s player may go to: <see cref="Seats(EntityRepository, Entity)"/> without the
    /// ones ANOTHER live station holds (the vehicle itself when another player drives it, a gunner another player plays). He never pushes
    /// anyone from a seat; a seat nobody holds — an AI gunner's, an empty driver's — still switches. <paramref name="unit"/> itself
    /// stays in the list (the place the next seat is counted from).
    /// </summary>
    public static List<Entity> SeatsFor(EntityRepository w, Entity unit)
    {
        var seats = new List<Entity>();
        SeatsFor(w, unit, seats);
        return seats;
    }

    /// <summary>⭐ <c>CE-11099</c> — <see cref="SeatsFor(EntityRepository, Entity)"/> into a list the caller keeps (cleared first): no allocation per call.</summary>
    public static void SeatsFor(EntityRepository w, Entity unit, List<Entity> into)
    {
        int? me = Fdp.Toolkit.Behavior.Possession.PossessionSystem.HolderOf(w, unit);
        Seats(w, VehicleOf(w, unit), into);
        for (int i = into.Count - 1; i >= 0; i--)
            if (into[i] != unit && Fdp.Toolkit.Behavior.Possession.StationClaims.TryHeldByOther(w, into[i], me, out _)) into.RemoveAt(i);
    }

    [ThreadStatic] private static List<Entity>? _scratch;

    /// <summary>
    /// ⭐⭐ <c>CE-11099</c> follow-up (found live by the DPS client: a seat switch on the editor's DEPLOY flow ended the possession) — does <paramref name="station"/> hold ANY seat of the vehicle <paramref name="unit"/>
    /// plays a seat of (<see cref="Seats(EntityRepository, Entity)"/>: the vehicle itself, then each manned gun)? The deploy server's Playing slot names the unit the Player DEPLOYED (the vehicle), and a seat switch
    /// moves the station's possession to the gunner and lets the vehicle go (<c>EntityOrders.Possess</c> releases the station's other Fps unit, C-8): the slot must stay Playing while the station holds a seat of it,
    /// else it reads "released" and drops to Choosing. One rule for HROT's own G and the gateway's seat switch. A unit in no vehicle holds no other seat: false. No allocation after the first call on a thread.
    /// </summary>
    public static bool HoldsASeatOf(EntityRepository w, Entity unit, int station)
    {
        var vehicle = VehicleOf(w, unit);
        if (vehicle.IsNull) return false;
        var seats = _scratch ??= new List<Entity>(8);
        Seats(w, vehicle, seats);
        for (int i = 0; i < seats.Count; i++)
            if (Fdp.Toolkit.Behavior.Possession.PossessionSystem.HolderOf(w, seats[i]) == station) return true;
        return false;
    }

    /// <summary>The seat after <paramref name="unit"/>'s (wrapping), or null when the vehicle has no other.</summary>
    public static Entity Next(EntityRepository w, Entity unit)
    {
        var seats = SeatsFor(w, unit);
        if (seats.Count < 2) return Entity.Null;
        int at = Math.Max(0, seats.IndexOf(unit));
        return seats[(at + 1) % seats.Count];
    }

    /// <summary>The station <paramref name="man"/>'s seat operates (its arc), when he sits in one; false otherwise.</summary>
    public static bool StationOf(EntityRepository w, Entity man, out Entity vehicle, out StationSeat station, out Entity weapon)
    {
        vehicle = weapon = Entity.Null;
        station = default;
        if (!Has<IsEmbarkedTag>(w, man)) return false;
        var tag = w.GetComponentRO<IsEmbarkedTag>(man);
        vehicle = tag.VehicleEntity;
        if (!w.IsAlive(vehicle) || !Has<CarrierStations>(w, vehicle) || !Has<PassengerBuffer>(w, vehicle)) return false;
        ref readonly var stations = ref w.GetComponentRO<CarrierStations>(vehicle);
        ref readonly var list = ref w.GetComponentRO<PassengerBuffer>(vehicle);
        for (int i = 0; i < PassengerBuffer.Capacity; i++)
            if (stations.IsStation(i) && stations.Seats[i].OperatedBy == tag.Seat && !list.Passengers[i].IsNull)
            {
                station = stations.Seats[i];
                weapon = list.Passengers[i];
                return true;
            }
        return false;
    }

    /// <summary>⭐ MS-5 — a seated man's eye in the world: his seat's place on the vehicle's pose (the type's <c>SeatDto</c>), up to the eyes;
    /// false when the type gives the seat no place.</summary>
    public static bool TryEye(EntityRepository w, Entity man, ITkbDatabase? tkb, out Vector3 eye) => TryEye(w, man, tkb, Matrix4x4.Identity, out eye);

    /// <summary>⭐ CE-4634 — the same eye on the vehicle's DRAWN pose: <paramref name="sway"/> is the carrier's drawn sway (a dragon's wingbeat bob, a motorcycle's bank — the presentation's
    /// <c>SeatEyes.TryEye</c> reads it off the body layer) applied before the pose, so the rider's view rises and sinks with the body he sees under him. Identity ⇒ the sim pose (an aim's arc check stays on it).
    /// ⭐ CE-11099 — the rule moved here from <c>Hrot.Presentation</c> (the gateway's seat switch shares it); only the body-layer lookup stayed behind.</summary>
    public static bool TryEye(EntityRepository w, Entity man, ITkbDatabase? tkb, in Matrix4x4 sway, out Vector3 eye)
    {
        eye = default;
        if (!Has<IsEmbarkedTag>(w, man)) return false;
        var tag = w.GetComponentRO<IsEmbarkedTag>(man);
        if (!Has<SimTransform>(w, tag.VehicleEntity) || Hrot.UI.Common.Map3D.Carriage.SeatOf(w, tag.VehicleEntity, tag.Seat, tkb) is not { HasPlace: true } seat) return false;
        var tf = w.GetComponentRO<SimTransform>(tag.VehicleEntity);
        var body = Matrix4x4.CreateFromQuaternion(tf.Rotation) * Matrix4x4.CreateTranslation(tf.Position);
        if (!sway.IsIdentity) body = sway * body;
        eye = Vector3.Transform(new Vector3(0f, 0f, EyeAboveHips), Hrot.UI.Common.Map3D.Carriage.InSeat(body, seat));
        return true;
    }

    /// <summary>⭐ MS-5 (LK-6) — the world look <paramref name="yaw"/> / <paramref name="pitch"/> (radians) held inside <paramref name="station"/>'s arc, measured in the
    /// HULL's frame; unchanged inside the arc, and for a station that states no arc.
    /// ⭐ CE-13011 (MF-1 B-2a VG-7; 📄 docs/DESIGN_Terrain_Height.md §10.1) — the arc is the hull's: traverse and elevation through <c>BallisticAim.AnglesOf</c>, the AI gun's
    /// own conversion (one implementation), so on a pitched or rolled hull a gunner meets his limit where the gun does. ⛔ SUPERSEDED: traverse off the hull's
    /// HEADING and elevation off the HORIZON — off by the tilt once hulls rest on slopes.</summary>
    public static (float Yaw, float Pitch) Clamp(in StationSeat station, in SimTransform hull, float yaw, float pitch)
    {
        if (station.HasArc == 0) return (yaw, pitch);
        float cp = MathF.Cos(pitch);
        var (az, el) = Fdp.Toolkit.Combat.BallisticAim.AnglesOf(in hull, new Vector3(cp * MathF.Cos(yaw), cp * MathF.Sin(yaw), MathF.Sin(pitch)));
        az = Fdp.Toolkit.Perception.Look.LookOf.Wrap(az);
        float ca = Math.Clamp(az, station.TraverseMin, station.TraverseMax), ce = Math.Clamp(el, station.ElevationMin, station.ElevationMax);
        if (ca == az && ce == el) return (yaw, pitch);
        float cc = MathF.Cos(ce);
        var w = Vector3.Transform(new Vector3(cc * MathF.Cos(ca), cc * MathF.Sin(ca), MathF.Sin(ce)), hull.Rotation);
        return (MathF.Atan2(w.Y, w.X), MathF.Asin(Math.Clamp(w.Z, -1f, 1f)));
    }

    private static bool Has<T>(EntityRepository w, Entity e) where T : unmanaged
        => w.IsComponentTypeRegistered<T>() && w.HasComponent<T>(e);
}
