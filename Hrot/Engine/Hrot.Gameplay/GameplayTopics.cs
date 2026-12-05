using CycloneDDS.Schema;

namespace Hrot.Gameplay;

/// <summary>A player slot's state (<see cref="PlayerSlotTopic.State"/>).</summary>
public enum PlayerSlotState : byte
{
    /// <summary>The station is observing / choosing a unit; it holds no unit.</summary>
    Choosing = 0,
    /// <summary>The server reserved a unit for the station; the station has not possessed it yet (lapses at <see cref="PlayerSlotTopic.ReservedUntilSim"/>).</summary>
    TakingControl = 1,
    /// <summary>The station possesses the unit.</summary>
    Playing = 2,
    /// <summary>⭐ S2 (D-14) — the Player's man died; <see cref="PlayerSlotTopic.RespawnAtSim"/> says when the slot goes back to Choosing (0 = never: the Player observes for good).</summary>
    Dead = 3,
}

// ⭐ DESIGN_Player_Join.md §9 (S1-a) — the gameplay wire is owned by the PACKS (GameplayWire: lazy readers/writers), not by NED translators:
//   a topic exists on the bus only where a gameplay pack is composed AND its feature is on. ⛔ Never touched by the military-sim wire (R-4102).

/// <summary>A Player station asks the deploy server for a unit (or to observe). A queue: Volatile, KeepAll.</summary>
[DdsTopic]
[DdsIdlFile("hrot-gameplay")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.Volatile, HistoryKind = DdsHistoryKind.KeepAll)]
public partial struct DeployRequestTopic
{
    /// <summary>The caller's id for this request; the status echoes it.</summary>
    [DdsManaged] public string RequestId;
    /// <summary>The requesting station's node id.</summary>
    public int StationNodeId;
    /// <summary>The side the station wants (<c>Fdp.Core.ForceId</c>).</summary>
    public byte Side;
    /// <summary>The unit's network id; 0 for an observer.</summary>
    public int UnitNetId;
    /// <summary>True ⇒ the station only observes (its slot is <see cref="PlayerSlotState.Choosing"/>).</summary>
    public bool Observe;
    /// <summary>⭐ S3 — which kit of the role (0 = the role's own type, 1…3 = its extra kits). APPENDED (R-42).</summary>
    public byte Kit;
    /// <summary>⭐ S3 — the spawn area the Player chose (an offer's <c>UnitNetId</c> of Kind Area); 0 = any area of the side. APPENDED.</summary>
    public int AreaNetId;
    /// <summary>⭐ CE-11027 S12-3 (Q114 E) — the station LEAVES: the server frees its slot and its answer at once and tells the possession system to release every unit the station holds. APPENDED LAST.</summary>
    public bool Leave;

    // ── ⭐ CE-4731 (training stations §19 TST-5, the house pattern) — the training fields, all APPENDED (R-42: an older node reads the fields it knows) ──
    /// <summary>⭐ CE-4731 — the trainee's KEY (a GUID as text); null / empty = a game player. A training <see cref="Leave"/> carries it (TST-6).</summary>
    [DdsManaged] public string Trainee;
    /// <summary>⭐ CE-4731 — the CHECK-IN id the training service issued (TST-8): the server accepts a trainee request only for a check-in the service confirms open at this station.</summary>
    [DdsManaged] public string CheckIn;
    /// <summary>⭐ CE-4731 — the devices to equip on the man, in order (TST-3); null / empty = none. The status answers their network ids in this order.</summary>
    [DdsManaged] public List<DeployDeviceWire> Devices;
    /// <summary>⭐ CE-4731 — a CABIN check-in: the cabin's id (stations §17, TST-9); null / empty = not a cabin.</summary>
    [DdsManaged] public string Cabin;
    /// <summary>⭐ CE-4731 — a cabin: the vehicle's TKB type, created when the cabin has none yet.</summary>
    public long VehicleType;
    /// <summary>⭐ CE-4731 — a cabin: the spawn point (a <c>SpawnArea</c> network id) the vehicle is created at; 0 = none.</summary>
    public int VehicleSpawnNetId;
    /// <summary>⭐ CE-4731 — a cabin: the vehicle seat this position takes ("Driver", "Gunner"); the man is spawned in it.</summary>
    [DdsManaged] public string VehicleSeat;
}

/// <summary>⭐ CE-4731 (stations TST-5) — one device a deploy request asks the server to equip on the man.</summary>
[DdsStruct]
[DdsIdlFile("hrot-gameplay")]
[DdsManaged]
public partial struct DeployDeviceWire
{
    /// <summary>The device's TKB type (641 binoculars, 643 the laser designator …).</summary>
    public long TkbType;
    /// <summary>The replica it serves ("R-0417"); the server records it on the device (<c>ReplicaOf</c>) and the station attaches that replica's adapter. Empty = none.</summary>
    [DdsManaged] public string Replica;
    /// <summary>The check-in's device parameters (a JSON object, TST-14); empty = none.</summary>
    [DdsManaged] public string ParamsJson;
    /// <summary>The carry station to equip into; −1 = the first free one that accepts it.</summary>
    public sbyte Seat;
    /// <summary>⭐ CE-3510 (training §22 RW-3 / RW-4, R-3122) — the WEAPON the replica stands for: a carried weapon-system TKB type the server makes in the man's
    /// HANDS (seat 1) in the same batch; 0 = a device with no weapon. ⚠ APPENDED to a DDS struct: every node ships together (§22.6 R-9).</summary>
    public long WeaponTkbType;
    /// <summary>⭐ CE-4737 (training §23 LK-2) — LINKED from its first frame to the device at this index of the SAME request's <c>Devices</c> (−1 = none): the server writes
    /// <c>DeviceLinks.Peer0</c> with that device's pre-allocated id, in the creation batch. ⚠ APPENDED to a DDS struct: every node ships together (§22.6 R-9). An unset (0) is index 0 — a station writes −1.</summary>
    public sbyte LinkTo;
    /// <summary>⭐ CE-4737 — a second link (<c>DeviceLinks.Peer1</c>); −1 = none. A device has two link slots.</summary>
    public sbyte LinkTo2;
    /// <summary>⭐ CE-2522 (training stations §24 PK-1b) — the scenario DRONE this device (a drone ground station) commands: &gt; 0 = that drone's network id (the check-in named it), −1 = the scenario's ONLY drone
    /// (exactly one live entity carrying <c>DroneLink</c>; any other count ⇒ no pairing), 0 = none. The deploy server pairs it with <c>DeviceCommands.Control(device, 0, drone)</c> the frame the device
    /// exists — the ONE pairing write (devices D-147a). ⚠ APPENDED to a DDS struct: every node ships together (§22.6 R-9).</summary>
    public long Controls;
}

/// <summary>The server's answer to the station's last request. Readers filter by <see cref="RequestId"/>.</summary>
[DdsTopic]
[DdsIdlFile("hrot-gameplay")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1)]
public partial struct DeployStatusTopic
{
    [DdsKey] public int StationNodeId;
    [DdsManaged] public string RequestId;
    public bool Accepted;
    /// <summary>Why it was refused (<c>NoSuchUnit</c>, <c>NotPlayable</c>, <c>WrongSide</c>, <c>Dead</c>, <c>HeldByAnotherStation</c>, <c>ReservedForAnother</c>, <c>OtherSide</c>); empty when accepted.</summary>
    [DdsManaged] public string Reason;
    public int UnitNetId;
    /// <summary>The station that holds / has reserved the unit when it was refused for that; 0 otherwise.</summary>
    public int HolderStation;

    // ── ⭐ CE-4731 (stations TST-5) — APPENDED (R-42) ──
    /// <summary>⭐ CE-4731 — the equipped devices' network ids, in the request's <c>Devices</c> order; null / empty = none asked.</summary>
    [DdsManaged] public List<int> DeviceNetIds;
    /// <summary>⭐ CE-4731 — a cabin: the cabin's vehicle network id; 0 = not a cabin.</summary>
    public int VehicleNetId;
    /// <summary>⭐ CE-4731 — a cabin: true when THIS request created the vehicle (the cabin had none).</summary>
    public bool VehicleCreated;
    /// <summary>⭐ CE-4731 — a cabin: the network id of the seat's device this position operates (the driver's <c>DriveControl</c>, the gunner's designator); 0 = none.</summary>
    public int SeatDeviceNetId;
}

/// <summary>A station's player slot (D-8): its side and the unit reserved for it. Keyed by station; disposed when the slot ends.</summary>
[DdsTopic]
[DdsIdlFile("hrot-gameplay")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1)]
public partial struct PlayerSlotTopic
{
    [DdsKey] public int StationNodeId;
    [DdsManaged] public string Name;
    public byte Side;
    /// <summary><see cref="PlayerSlotState"/> as a byte.</summary>
    public byte State;
    public int UnitNetId;
    /// <summary>Sim time (s) at which an untaken reservation lapses.</summary>
    public double ReservedUntilSim;
    /// <summary>⭐ S2 — sim time (s) a <see cref="PlayerSlotState.Dead"/> slot returns to Choosing; 0 = never (the respawn delay is 0).</summary>
    public double RespawnAtSim;
}

/// <summary>One playable unit as the server offers it to the Players (S1-b). HolderStation 0 = free.</summary>
[DdsTopic]
[DdsIdlFile("hrot-gameplay")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1)]
public partial struct DeployOfferTopic
{
    [DdsKey] public int UnitNetId;
    public byte Side;
    [DdsManaged] public string SlotName;
    public int HolderStation;
    /// <summary>⭐ S2 — <see cref="DeployOfferKind"/> as a byte: 0 a placed unit, 1 a role (a man is spawned for the Player).</summary>
    public byte Kind;
    /// <summary>A role: how many of its men are alive now.</summary>
    public int Count;
    /// <summary>A role: the most that may be alive (0 = unlimited).</summary>
    public int Max;
    /// <summary>⭐ S3 — a role's kit labels by kit number (index 0 = the role's own, "" = an unset kit); null/empty when the role has no extra kit. ⭐ APPENDED LAST, like <c>NodeHeartbeat.FeaturesOn</c>.</summary>
    [DdsManaged] public List<string> Kits;
}

/// <summary>⭐ S2 — what a <see cref="DeployOfferTopic"/> offers. A Role's <c>UnitNetId</c> is its Deploy Role entity's network id; an IMPLICIT role (none declared on the side) is <c>-(person TKB type)</c>.</summary>
public enum DeployOfferKind : byte { Placed = 0, Role = 1, /* ⭐ S3 — a SPAWN AREA the Player may choose: UnitNetId = the area entity's network id, Side, SlotName = its name */ Area = 2 }
