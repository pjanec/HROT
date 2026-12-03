using System.Collections.Generic;
using System.Text.Json;

namespace Hrot.Training.Contracts;

/// <summary>A cabin position of a station (stations §17 / §18): the seat station id, the vehicle seat it operates, its hardware, and whether that hardware is seen.</summary>
public sealed record PositionDef(string Name, long SeatStation, string VehicleSeat, string Hardware, bool Seen = true);

/// <summary>What the service must know about a station (stations §8). <c>Positions</c> is empty for a lane or a desk, non-empty for a cabin.</summary>
/// <summary>⭐ CE-4750 (backend) — a cabin's vehicle: its TKB type (made at the first check-in when none stands) and its spawn point per SCENARIO path (a RefKey such as <c>@Motorpool</c>).</summary>
public sealed record CabinVehicleDef(long Type, IReadOnlyDictionary<string, string>? Spawn);

/// <summary>⭐ CE-4751 (devices §3v-C SV-3) — a cabin's SHARED DISPLAY: where its picture is taken from (<see cref="CabinDisplaySource"/>) and its projector channels. The IG's projectors draw the channels; the editor draws channel 0.</summary>
public sealed record CabinDisplay(CabinDisplaySource Source, CabinDisplayChannel[] Channels);

/// <summary>The cabin vehicle's seat (<c>vehicleSeat</c>: a <c>SeatRole</c> name — Commander …) and the eye taken from it (<c>seat</c> | <c>hatch</c>, <c>VehicleEyepoint</c>).</summary>
public sealed record CabinDisplaySource(string VehicleSeat, string Eye);

/// <summary>One projector channel: its yaw offset from the source's facing and its field of view, degrees.</summary>
public sealed record CabinDisplayChannel(double YawDeg, double FovDeg);

/// <summary>⭐ CE-4745 B-7 (§45, stations §8) — <see cref="Spawns"/>: the station's spawn point per SCENARIO path (a key such as <c>@Start2</c>); it wins over the scenario header's <c>start</c> for a trainee checked in here.</summary>
public sealed record StationDef(string Id, bool Active, string Kind, PositionDef[] Positions, CabinVehicleDef? Vehicle = null, IReadOnlyDictionary<string, string>? Spawns = null, string[]? Rack = null)
{
    /// <summary>⭐ ui (trainee §19a.3 RP-5, a cross-lane edit) — the replica ids normally kept at this station: the T1 picker's list (not ownership). Never null.</summary>
    public string[] Rack { get; init; } = Rack ?? System.Array.Empty<string>();
    /// <summary>⭐ CE-4751 — the cabin's shared display (kind cabin only); null = none.</summary>
    public CabinDisplay? Display { get; init; }
}

/// <summary>What the service must know about a replica (stations §9): the weapon replica a trainee carries.</summary>
/// <summary>⭐ CE-4735 — <see cref="Params"/>: the replica's own device params (E-43 layer ②); a check-in's params for it override them key by key.</summary>
/// <summary>⭐ ui (trainee §19a.3 RP-5) — <see cref="Name"/>: the replica's display name (the T1 picker row); null when the row has none.</summary>
/// <summary>⭐ CE-3510 (training §22 RW-3) — <see cref="Weapon"/>: the carried weapon TKB type this replica stands for (0 = none); the station puts it in the deploy entry.</summary>
public sealed record ReplicaDef(string Id, string Kind, long DeviceType, bool Active, JsonElement? Driver = null, JsonElement? Calibration = null, JsonElement? Params = null, long Weapon = 0, string? Name = null)
{
    /// <summary>⭐ CE-4730 (stations §23 RS-1, E-28) — true when this replica is physical: its <c>driver.type</c> is something other than <c>virtual</c>, so its station must HEAR it before a check-in may hold it.
    /// A replica with no driver block has no hardware to hear (the files require one — <c>EquipmentCatalog.Validate</c>; an in-memory def may omit it).</summary>
    public bool NeedsHearing => ReplicaDriver.TypeOf(Driver) is { } t && !string.Equals(t, "virtual", StringComparison.Ordinal);
}

/// <summary>⭐ CE-4730 — the one reader of a replica's <c>driver.type</c> (the file row and the service's def both ask it).</summary>
public static class ReplicaDriver
{
    public static string? TypeOf(JsonElement? driver) => driver is { ValueKind: JsonValueKind.Object } d && d.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;
}
