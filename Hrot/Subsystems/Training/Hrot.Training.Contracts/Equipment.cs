using System.Text.Json;

namespace Hrot.Training.Contracts;

// ⭐⭐ CE-4730 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §8, §9, §17, §19; data-and-rules §23 IStationCatalog) — the two EQUIPMENT
// files: training/stations.json (the stations and cabins: what a check-in names) and training/equipment/replicas.json (the physical replicas). ⭐ ONE
// shape, read by the deploy server (it maps its stationNodeId to a station id here) and by the service (its IStationCatalog returns these records).
// ⭐ ROWS vs DEFS (necessary, not a duplicate): a *Row is the FILE's line as an installer writes it (node NAMES, seat numbers, hardware JSON); the service's
// StationDef / ReplicaDef (StationDefs.cs, CE-4720) are the RESOLVED view (a cabin position's numeric seat station id, whether its hardware is seen) that a
// file cannot hold. EquipmentCatalog.ToStationDef / ToReplicaDef is the ONE mapping.
// The hardware-facing parts (driver, calibration, tracker calibration, maintenance) stay JsonElement: the station's adapters own their meaning.

/// <summary>§8 — <c>training/stations.json</c>.</summary>
public sealed record StationsFile(int SchemaVersion, StationRow[] Stations);

/// <summary>§8 / §17 — one station: a desk, a lane PC, or a CABIN (<see cref="Kind"/> <c>cabin</c>, with a vehicle and positions).</summary>
public sealed record StationRow(
    string Id, string Name, string Node, bool Active, CheckInMode[] Modes,
    // The default spawn point per SCENARIO path (a key such as <c>@Lane3FP</c>, meaningful inside that scenario only); empty = none.
    Dictionary<string, string>? Spawns,
    JsonElement? TrackerHub, JsonElement? TrackerCalibration,
    // The replicas normally kept here (the T1 picker's list; not ownership).
    string[]? Rack,
    StationCheckInRow CheckIn,
    int Version,
    // §17 E-48 — <c>station</c> (the default) or <c>cabin</c>.
    string? Kind = null,
    CabinVehicleRow? Vehicle = null,
    CabinPositionRow[]? Positions = null,
    // ⭐ CE-4751 (devices §3v-C SV-3) — the cabin's shared display (cabin only)
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] CabinDisplay? Display = null)
{
    [System.Text.Json.Serialization.JsonIgnore] public bool IsCabin => string.Equals(Kind, "cabin", StringComparison.Ordinal);
}

/// <summary>§8 — who may check trainees in at a station, and how many it holds.</summary>
public sealed record StationCheckInRow(bool Screen, string[]? External, int MaxTrainees);

/// <summary>§17 E-51 / E-52 — a cabin's vehicle: its TKB type and the spawn point per scenario, or a PLACED vehicle per scenario.</summary>
public sealed record CabinVehicleRow(long Type, Dictionary<string, string>? Spawn, Dictionary<string, string>? Placed);

/// <summary>§17 E-48 — one cabin position: its seat station (1, 2 …), the vehicle seat it occupies, and its fixed hardware.</summary>
public sealed record CabinPositionRow(int Seat, string VehicleSeat, JsonElement? Hardware);

/// <summary>§9 — <c>training/equipment/replicas.json</c>.</summary>
public sealed record ReplicasFile(int SchemaVersion, ReplicaRow[] Replicas);

/// <summary>§9 (TST-12: no <c>kit</c> — the server matches the kit by the device type's weapon mount) — one physical replica's CONFIGURATION; whether it
/// is HELD is the service's runtime state (E-6), never written here.</summary>
public sealed record ReplicaRow(
    string Id, string Name, string Kind, long DeviceType, bool Active,
    ReplicaTrackerRow? Tracker, JsonElement? Calibration, JsonElement? Driver, JsonElement? Maintenance, int Version,
    // ⭐ CE-4735 (E-43 layer ②) — the device params that belong to THIS physical replica (an object of its device behaviour's params); the check-in's for it override
    JsonElement? Params = null,
    // ⭐ CE-3510 (training §22 RW-3, R-3122) — the WEAPON this replica stands for: a carried weapon-system TKB type (625 the M4A1 …) the deploy server makes in the
    //   trainee's HANDS beside the replica's device; null = a device with no weapon (binoculars, a rangefinder). Never written when null (the file round-trips).
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] long? Weapon = null)
{
    /// <summary>The driver's <c>type</c> (<c>virtual</c> = no hardware, E-19); null when the row has none.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? DriverType => Driver is { ValueKind: JsonValueKind.Object } d && d.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() : null;

    [System.Text.Json.Serialization.JsonIgnore] public bool IsVirtual => string.Equals(DriverType, "virtual", StringComparison.Ordinal);
}

/// <summary>§9 — the tracker puck on a replica and the hub that sees it.</summary>
public sealed record ReplicaTrackerRow(string Id, string Hub);

/// <summary>
/// ⭐ CE-4730 — the two files loaded and VALIDATED together (a rack naming an unknown replica is an error only the pair can see). Load-time errors are
/// SENTENCES naming the file, the row and the field (shown to the installer); an empty list = valid. A host with no training has neither file: empty, valid.
/// </summary>
public sealed class EquipmentCatalog
{
    public const string StationsPath = "stations.json";
    public const string ReplicasPath = "equipment/replicas.json";

    private readonly Dictionary<string, StationRow> _stations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StationRow> _byNode = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ReplicaRow> _replicas = new(StringComparer.Ordinal);

    public EquipmentCatalog(StationsFile? stations, ReplicasFile? replicas)
    {
        Stations = stations ?? new StationsFile(1, Array.Empty<StationRow>());
        Replicas = replicas ?? new ReplicasFile(1, Array.Empty<ReplicaRow>());
        foreach (var s in Stations.Stations ?? Array.Empty<StationRow>())
        {
            if (s?.Id is { Length: > 0 }) _stations.TryAdd(s.Id, s);
            if (s?.Node is { Length: > 0 }) _byNode.TryAdd(s.Node, s);
        }
        foreach (var r in Replicas.Replicas ?? Array.Empty<ReplicaRow>())
            if (r?.Id is { Length: > 0 }) _replicas.TryAdd(r.Id, r);
    }

    public StationsFile Stations { get; }
    public ReplicasFile Replicas { get; }

    /// <summary>The station named <paramref name="id"/> (the id a check-in and the service use), or null.</summary>
    public StationRow? Station(string id) => _stations.TryGetValue(id, out var s) ? s : null;

    /// <summary>The station whose cluster NODE is <paramref name="node"/> — how the deploy server turns its <c>stationNodeId</c>'s node into a station id.</summary>
    public StationRow? StationOfNode(string node) => _byNode.TryGetValue(node, out var s) ? s : null;

    /// <summary>The replica tagged <paramref name="id"/>, or null.</summary>
    public ReplicaRow? Replica(string id) => _replicas.TryGetValue(id, out var r) ? r : null;

    /// <summary>⭐ CE-4732 — the station id of a deploy request's <c>StationNodeId</c> (<c>node | seat &lt;&lt; 16</c>) by the FILES: seat 0 ⇒ the station whose
    /// node is that node's name; seat n ⇒ the CABIN at that node with a position on seat n. <paramref name="nodeNameOf"/> names a node id (the cluster roster);
    /// null when the node is unknown or no row matches.</summary>
    public string? StationIdOf(int stationNodeId, Func<int, string?> nodeNameOf)
    {
        int node = stationNodeId & 0xFFFF, seat = (stationNodeId >> 16) & 0xFFFF;
        if (nodeNameOf(node) is not { Length: > 0 } name || StationOfNode(name) is not { } s) return null;
        if (seat == 0) return s.Id;
        if (s.IsCabin && s.Positions is { } ps) foreach (var p in ps) if (p.Seat == seat) return s.Id;
        return null;
    }

    /// <summary>⭐ The service's view of station <paramref name="id"/> (<c>IStationCatalog</c>): a cabin position's seat station is
    /// <c>node | seat &lt;&lt; 16</c> (<c>StationId.Of</c>) when <paramref name="nodeIdOf"/> knows the node's id, else the bare seat number; its name is its vehicle
    /// seat; its hardware is the hardware's <c>type</c>; seen = true (a hardware probe sets it later, E-28). Null when unknown.</summary>
    public StationDef? ToStationDef(string id, Func<string, int?>? nodeIdOf = null)
    {
        if (Station(id) is not { } s) return null;
        int? node = nodeIdOf?.Invoke(s.Node);
        var positions = new List<PositionDef>();
        foreach (var p in s.Positions ?? Array.Empty<CabinPositionRow>())
        {
            string hardware = p.Hardware is { ValueKind: JsonValueKind.Object } h && h.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String ? t.GetString() ?? "" : "";
            positions.Add(new PositionDef(p.VehicleSeat, node is { } n ? (long)(uint)n | ((long)p.Seat << 16) : p.Seat, p.VehicleSeat, hardware));
        }
        return new StationDef(s.Id, s.Active, s.Kind ?? "station", positions.ToArray(), s.Vehicle is { } v ? new CabinVehicleDef(v.Type, v.Spawn) : null, s.Spawns is { Count: > 0 } sp ? sp : null, s.Rack) { Display = s.Display };   // ⭐ CE-4750 — the cabin's vehicle; ⭐ ui RP-5 — the rack
    }

    /// <summary>⭐ The service's view of replica <paramref name="id"/>; null when unknown.</summary>
    public ReplicaDef? ToReplicaDef(string id)
        => Replica(id) is { } r ? new ReplicaDef(r.Id, r.Kind, r.DeviceType, r.Active, r.Driver, r.Calibration, r.Params, r.Weapon ?? 0, r.Name) : null;

    /// <summary>The two files' bytes (either may be null: absent) parsed and validated as a pair. ⛔ No file IO here (<c>Store_OnlyTheStoreTouchesFiles</c>): the
    /// caller reads <see cref="StationsPath"/> / <see cref="ReplicasPath"/> under its training root (the store, or the deploy server's host). A file that does
    /// not parse is an error naming it; the catalogue then holds what did parse.</summary>
    public static EquipmentCatalog FromBytes(byte[]? stationsUtf8, byte[]? replicasUtf8, out List<string> errors, Func<long, string, bool>? elementExists = null)
    {
        errors = new List<string>();
        var stations = Parse<StationsFile>(stationsUtf8, "stations.json", errors);
        var replicas = Parse<ReplicasFile>(replicasUtf8, "replicas.json", errors);
        var catalog = new EquipmentCatalog(stations, replicas);
        errors.AddRange(catalog.Validate(elementExists));
        return catalog;
    }

    private static T? Parse<T>(byte[]? utf8, string name, List<string> errors) where T : class
    {
        if (utf8 is null) return null;
        try { return TrainingJson.FromBytes<T>(utf8); }
        catch (JsonException e) { errors.Add($"{name}: does not parse — {e.Message}"); return null; }
    }

    /// <summary>
    /// The load-time rules (§8 / §9 / §17 field tables). <paramref name="elementExists"/> (device TKB type, element name) answers whether that device type
    /// declares the element a replica's <c>driver.inputs</c> names (§9: "a channel naming an element the device type lacks is a load-time error"); null skips that
    /// rule (a host without the TKB — the service).
    /// </summary>
    public List<string> Validate(Func<long, string, bool>? elementExists = null)
    {
        var e = new List<string>();
        const string sf = "stations.json", rf = "replicas.json";
        if (Stations.SchemaVersion != 1) e.Add($"{sf}: schemaVersion {Stations.SchemaVersion} is not supported (1).");
        if (Replicas.SchemaVersion != 1) e.Add($"{rf}: schemaVersion {Replicas.SchemaVersion} is not supported (1).");

        var ids = new HashSet<string>(StringComparer.Ordinal); var nodes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in Stations.Stations ?? Array.Empty<StationRow>())
        {
            if (s is null) { e.Add($"{sf}: an empty station row."); continue; }
            string at = $"{sf}: station '{s.Id}'";
            if (string.IsNullOrWhiteSpace(s.Id)) { e.Add($"{sf}: a station has no id."); continue; }
            if (!ids.Add(s.Id)) e.Add($"{at}: the id is used twice.");
            if (string.IsNullOrWhiteSpace(s.Node)) e.Add($"{at}: has no node.");
            else if (!nodes.Add(s.Node)) e.Add($"{at}: node '{s.Node}' is already another station's.");
            if (s.Modes is null || s.Modes.Length == 0) e.Add($"{at}: names no mode (selfTraining · instructorLed).");
            if (s.CheckIn is null) e.Add($"{at}: has no checkIn block.");
            else if (s.CheckIn.MaxTrainees < 1) e.Add($"{at}: checkIn.maxTrainees must be at least 1.");
            if (s.Version < 1) e.Add($"{at}: version must be at least 1.");
            foreach (var (scenario, point) in s.Spawns ?? new Dictionary<string, string>())
                if (string.IsNullOrEmpty(point) || point[0] != '@') e.Add($"{at}: spawns['{scenario}'] = '{point}' is not a spawn point key (@Name).");
            foreach (string r in s.Rack ?? Array.Empty<string>())
                if (Replica(r) is null) e.Add($"{at}: rack names replica '{r}', which replicas.json does not list.");
            if (s.Kind is { } kind && kind != "station" && kind != "cabin") e.Add($"{at}: kind '{kind}' is unknown (station · cabin).");
            if (s.IsCabin)
            {
                if (s.Vehicle is null || (s.Vehicle.Type <= 0 && (s.Vehicle.Placed is null || s.Vehicle.Placed.Count == 0)))
                    e.Add($"{at}: a cabin needs a vehicle (a TKB type to spawn, or a placed vehicle per scenario).");
                if (s.Positions is null || s.Positions.Length == 0) e.Add($"{at}: a cabin needs at least one position.");
                var seats = new HashSet<int>(); var vehicleSeats = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in s.Positions ?? Array.Empty<CabinPositionRow>())
                {
                    if (p.Seat < 1) e.Add($"{at}: position seat {p.Seat} must be 1 or more (seat 0 is the node's own station).");
                    else if (!seats.Add(p.Seat)) e.Add($"{at}: position seat {p.Seat} is used twice.");
                    if (string.IsNullOrWhiteSpace(p.VehicleSeat)) e.Add($"{at}: position seat {p.Seat} names no vehicle seat.");
                    else if (!vehicleSeats.Add(p.VehicleSeat)) e.Add($"{at}: vehicle seat '{p.VehicleSeat}' is taken by two positions.");
                }
                if (s.CheckIn is { } c && s.Positions is { Length: > 0 } ps && c.MaxTrainees > ps.Length)
                    e.Add($"{at}: checkIn.maxTrainees {c.MaxTrainees} is more than its {ps.Length} position(s).");
            }
            else if (s.Positions is { Length: > 0 } || s.Vehicle is not null) e.Add($"{at}: only a cabin (kind 'cabin') has a vehicle or positions.");
            if (s.Display is { } dsp)
            {
                if (!s.IsCabin) e.Add($"{at}: only a cabin (kind 'cabin') has a display.");
                if (dsp.Source is null || string.IsNullOrWhiteSpace(dsp.Source.VehicleSeat)) e.Add($"{at}: display.source names no vehicleSeat.");
                else if (dsp.Source.Eye is not ("seat" or "hatch")) e.Add($"{at}: display.source.eye '{dsp.Source.Eye}' is unknown (seat · hatch).");
                if (dsp.Channels is null || dsp.Channels.Length == 0) e.Add($"{at}: display has no channel.");
                else foreach (var ch in dsp.Channels) if (!(ch.FovDeg > 0 && ch.FovDeg < 180)) e.Add($"{at}: display channel fov {ch.FovDeg} is outside (0, 180).");
            }
        }

        var rids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in Replicas.Replicas ?? Array.Empty<ReplicaRow>())
        {
            if (r is null) { e.Add($"{rf}: an empty replica row."); continue; }
            string at = $"{rf}: replica '{r.Id}'";
            if (string.IsNullOrWhiteSpace(r.Id)) { e.Add($"{rf}: a replica has no id."); continue; }
            if (!rids.Add(r.Id)) e.Add($"{at}: the id is used twice.");
            if (string.IsNullOrWhiteSpace(r.Kind)) e.Add($"{at}: has no kind.");
            if (r.DeviceType <= 0) e.Add($"{at}: has no deviceType (the device TKB type created for it).");
            if (r.Version < 1) e.Add($"{at}: version must be at least 1.");
            if (r.Weapon is { } w && w <= 0) e.Add($"{at}: weapon must be a weapon TKB type (or left out for a replica with no weapon).");   // ⭐ CE-3510 (RW-3)
            if (r.Params is { } rp && rp.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null)) e.Add($"{at}: params must be an object (the device behaviour's params).");
            if (r.DriverType is null) e.Add($"{at}: has no driver.type (\"virtual\" for one with no hardware).");
            else if (r.IsVirtual && r.Tracker is not null) e.Add($"{at}: a virtual replica has no tracker.");
            else if (!r.IsVirtual && r.Tracker is null) e.Add($"{at}: a hardware replica needs its tracker (id and hub).");
            if (r.Driver is { ValueKind: JsonValueKind.Object } d && d.TryGetProperty("inputs", out var inputs) && inputs.ValueKind == JsonValueKind.Object)
                foreach (var ch in inputs.EnumerateObject())
                {
                    string? element = ch.Value.ValueKind == JsonValueKind.String ? ch.Value.GetString()
                        : ch.Value.ValueKind == JsonValueKind.Object && ch.Value.TryGetProperty("element", out var el) && el.ValueKind == JsonValueKind.String ? el.GetString() : null;
                    if (string.IsNullOrWhiteSpace(element)) e.Add($"{at}: driver.inputs.{ch.Name} names no element.");
                    else if (elementExists is not null && r.DeviceType > 0 && !elementExists(r.DeviceType, element))
                        e.Add($"{at}: driver.inputs.{ch.Name} names element '{element}', which device type {r.DeviceType} does not declare.");
                }
        }
        return e;
    }
}
