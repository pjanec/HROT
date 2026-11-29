using System.Text.Json;

namespace Hrot.Training.Contracts;

/// <summary>A cabin position of a station (stations §17 / §18): the seat station id, the vehicle seat it operates, its hardware, and whether that hardware is seen.</summary>
public sealed record PositionDef(string Name, long SeatStation, string VehicleSeat, string Hardware, bool Seen = true);

/// <summary>What the service must know about a station (stations §8). <c>Positions</c> is empty for a lane or a desk, non-empty for a cabin.</summary>
public sealed record StationDef(string Id, bool Active, string Kind, PositionDef[] Positions);

/// <summary>What the service must know about a replica (stations §9): the weapon replica a trainee carries.</summary>
public sealed record ReplicaDef(string Id, string Kind, long DeviceType, bool Active, JsonElement? Driver = null, JsonElement? Calibration = null);
