using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Common;
using Hrot.Look.Devices;

namespace Hrot.UI.Common.Map3D;

/// <summary>⭐ CE-4751 (devices §3v-C SV-4) — what a cabin position's display shows: its label, the vehicle and seat it is taken from (Shared) or the device it is (Own), and its world pose.</summary>
public readonly record struct CabinViewPose(string Label, Entity Vehicle, int Seat, Entity Device, Vector3 Position, Quaternion Rotation);

/// <summary>
/// ⭐⭐ CE-4751 (DESIGN_Simulated_Devices §3v-C SV-4; training stations TST-11 / E-60) — THE reader of a cabin position's two displays, called where it already runs: the station's camera each frame
/// and the scenario verifier's <c>view</c> cue each sample. ⭐ <see cref="Shared"/> = the cabin's picture, taken from the vehicle's commander eyepoint (<see cref="VehicleEyepoint"/>: hull pose ∘ seat place ∘ eye height);
/// <see cref="Own"/> = the position's own monitor: the device its seat OPERATES (<see cref="OperatedDevices"/>), at <see cref="DevicePoses"/>' pose, labelled as the view source (<see cref="DeviceSources"/>).
/// A FUNCTION of the replicated, recorded world — nothing is stored, so a replay shows the same views. 0 B. (Lives in Presentation, beside the station that draws it — the editor's verifier reads it from here.)
/// </summary>
public static class CabinViews
{
    [ThreadStatic] private static EntityRepository? _queryFor;
    [ThreadStatic] private static EntityQuery? _men;

    /// <summary>The man whose cabin seat names <paramref name="station"/> (<c>CabinPosition.Station</c>), or <see cref="Entity.Null"/>.</summary>
    public static Entity ManOf(EntityRepository w, StationId station)
    {
        if (!w.IsComponentTypeRegistered<CabinPosition>()) return Entity.Null;
        if (_men == null || !ReferenceEquals(w, _queryFor)) { _men = w.Query().With<CabinPosition>().Build(); _queryFor = w; }
        foreach (var man in _men)
            if (w.IsAlive(man) && (int)w.GetComponentRO<CabinPosition>(man).Station == (int)station) return man;
        return Entity.Null;
    }

    /// <summary>The vehicle <paramref name="station"/>'s man sits in; <see cref="Entity.Null"/> when none. 0 B.</summary>
    public static Entity VehicleOf(EntityRepository w, StationId station)
    {
        var man = ManOf(w, station);
        if (man.IsNull || !w.HasComponent<IsEmbarkedTag>(man)) return Entity.Null;
        var vehicle = w.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity;
        return !vehicle.IsNull && w.IsAlive(vehicle) ? vehicle : Entity.Null;
    }

    /// <summary>The cabin id (<c>stations.json</c>) of the vehicle <paramref name="station"/>'s man sits in; null when none.</summary>
    public static string? CabinIdOf(EntityRepository w, StationId station)
    {
        var man = ManOf(w, station);
        if (man.IsNull || !w.HasComponent<IsEmbarkedTag>(man)) return null;
        var vehicle = w.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity;
        return !vehicle.IsNull && w.IsAlive(vehicle) && w.IsComponentTypeRegistered<CabinOf>() && w.HasComponent<CabinOf>(vehicle) ? w.GetComponentRO<CabinOf>(vehicle).Cabin.ToString() : null;
    }

    /// <summary>The SHARED view of <paramref name="station"/>'s cabin: the eye <paramref name="eye"/> (<c>seat</c> | <c>hatch</c>) of the vehicle's seat of role <paramref name="vehicleSeat"/> (a <c>SeatRole</c> name). Label <c>vehicleSeat:&lt;seat&gt;/&lt;eye&gt;</c>.</summary>
    public static bool Shared(EntityRepository w, StationId station, string vehicleSeat, string eye, out CabinViewPose pose)
    {
        pose = default;
        var man = ManOf(w, station);
        if (man.IsNull || !w.HasComponent<IsEmbarkedTag>(man) || !Enum.TryParse<SeatRole>(vehicleSeat, ignoreCase: false, out var role)) return false;
        var vehicle = w.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity;
        if (vehicle.IsNull || !w.IsAlive(vehicle) || !w.IsComponentTypeRegistered<TkbIdentity>() || !w.HasComponent<TkbIdentity>(vehicle)) return false;
        if (!w.HasSingletonManaged<ITkbDatabase>() || w.GetSingletonManaged<ITkbDatabase>() is not { } db || !db.TryGetByType((long)w.GetComponentRO<TkbIdentity>(vehicle).TkbType, out var template) || template is null) return false;
        var seats = template.GetDescriptor<CarrierDefDto>()?.Seats;
        if (seats is null || !VehicleEyepoint.TryWorld(w, vehicle, seats, role, eye, out var at, out var rot)) return false;
        int index = 0;
        while (index < seats.Count && seats[index].Role != role) index++;
        pose = new CabinViewPose("vehicleSeat:" + vehicleSeat + "/" + eye, vehicle, index, Entity.Null, at, rot);
        return true;
    }

    /// <summary>The OWN monitor of <paramref name="station"/>'s position: the first device it operates, labelled as the view source (<c>LASER DESIGNATOR</c>), at its world pose.</summary>
    public static bool Own(EntityRepository w, StationId station, out CabinViewPose pose)
    {
        pose = default;
        Span<Entity> devices = stackalloc Entity[4];
        if (OperatedDevices.Of(w, station, devices) == 0) return false;
        var device = devices[0];
        if (!DevicePoses.TryWorld(w, device, out var at, out var rot)) return false;
        pose = new CabinViewPose(DeviceSources.Of(w, device).Label, Entity.Null, 0, device, at, rot);
        return true;
    }
}
