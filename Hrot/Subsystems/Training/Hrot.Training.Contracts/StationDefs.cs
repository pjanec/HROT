using System.Collections.Generic;
using System.Text.Json;

namespace Hrot.Training.Contracts;

/// <summary>A cabin position of a station (stations §17 / §18): the seat station id, the vehicle seat it operates, its hardware, and whether that hardware is seen.</summary>
public sealed record PositionDef(string Name, long SeatStation, string VehicleSeat, string Hardware, bool Seen = true);

/// <summary>What the service must know about a station (stations §8). <c>Positions</c> is empty for a lane or a desk, non-empty for a cabin.</summary>
/// <summary>⭐ CE-4750 (backend) — a cabin's vehicle: its TKB type (made at the first check-in when none stands) and its spawn point per SCENARIO path (a RefKey such as <c>@Motorpool</c>).</summary>
public sealed record CabinVehicleDef(long Type, IReadOnlyDictionary<string, string>? Spawn);

/// <summary>⭐ CE-4745 B-7 (§45, stations §8) — <see cref="Spawns"/>: the station's spawn point per SCENARIO path (a key such as <c>@Start2</c>); it wins over the scenario header's <c>start</c> for a trainee checked in here.</summary>
public sealed record StationDef(string Id, bool Active, string Kind, PositionDef[] Positions, CabinVehicleDef? Vehicle = null, IReadOnlyDictionary<string, string>? Spawns = null, string[]? Rack = null)
{
    /// <summary>⭐ ui (trainee §19a.3 RP-5, a cross-lane edit) — the replica ids normally kept at this station: the T1 picker's list (not ownership). Never null.</summary>
    public string[] Rack { get; init; } = Rack ?? System.Array.Empty<string>();
}

/// <summary>What the service must know about a replica (stations §9): the weapon replica a trainee carries.</summary>
/// <summary>⭐ CE-4735 — <see cref="Params"/>: the replica's own device params (E-43 layer ②); a check-in's params for it override them key by key.</summary>
/// <summary>⭐ ui (trainee §19a.3 RP-5) — <see cref="Name"/>: the replica's display name (the T1 picker row); null when the row has none.</summary>
/// <summary>⭐ CE-3510 (training §22 RW-3) — <see cref="Weapon"/>: the carried weapon TKB type this replica stands for (0 = none); the station puts it in the deploy entry.</summary>
public sealed record ReplicaDef(string Id, string Kind, long DeviceType, bool Active, JsonElement? Driver = null, JsonElement? Calibration = null, JsonElement? Params = null, long Weapon = 0, string? Name = null);
