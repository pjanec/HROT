namespace Hrot.Gameplay;

/// <summary>
/// ⭐ CE-3943 (<c>docs/DESIGN_Player_Join.md</c> §9.6, R-134) — the copy between the engine's gameplay messages (<c>Hrot.Core/Gameplay/GameplayMessages.cs</c>)
/// and their DDS twins (<c>GameplayTopics.cs</c>): field for field, the strings and lists handed over, not copied (only a request's device list is
/// rebuilt — a user action, never per frame). ⛔ A field added to one struct and not here is caught by
/// <c>GameplayDeployServerOverDdsTests.EveryGameplayMessage_MatchesItsTopic_FieldForField_AndSurvivesTheWireCopy</c>.
/// </summary>
public static class GameplayWireConvert
{
    /// <summary>The engine's <see cref="DeployRequestMessage"/> as it goes on the wire.</summary>
    public static DeployRequestTopic ToTopic(in DeployRequestMessage from) => new DeployRequestTopic { RequestId = from.RequestId, StationNodeId = from.StationNodeId, Side = from.Side, UnitNetId = from.UnitNetId, Observe = from.Observe, Kit = from.Kit, AreaNetId = from.AreaNetId, Leave = from.Leave, Trainee = from.Trainee, CheckIn = from.CheckIn, Devices = ToWire(from.Devices), Cabin = from.Cabin, VehicleType = from.VehicleType, VehicleSpawnNetId = from.VehicleSpawnNetId, VehicleSeat = from.VehicleSeat };

    /// <summary>A <see cref="DeployRequestTopic"/> off the wire, as the engine reads it.</summary>
    public static DeployRequestMessage ToMessage(in DeployRequestTopic from) => new DeployRequestMessage { RequestId = from.RequestId, StationNodeId = from.StationNodeId, Side = from.Side, UnitNetId = from.UnitNetId, Observe = from.Observe, Kit = from.Kit, AreaNetId = from.AreaNetId, Leave = from.Leave, Trainee = from.Trainee, CheckIn = from.CheckIn, Devices = ToEngine(from.Devices), Cabin = from.Cabin, VehicleType = from.VehicleType, VehicleSpawnNetId = from.VehicleSpawnNetId, VehicleSeat = from.VehicleSeat };

    /// <summary>The engine's <see cref="DeployDeviceMessage"/> as it goes on the wire.</summary>
    public static DeployDeviceWire ToTopic(in DeployDeviceMessage from) => new DeployDeviceWire { TkbType = from.TkbType, Replica = from.Replica, ParamsJson = from.ParamsJson, Seat = from.Seat, WeaponTkbType = from.WeaponTkbType, LinkTo = from.LinkTo, LinkTo2 = from.LinkTo2, Controls = from.Controls };

    /// <summary>A <see cref="DeployDeviceWire"/> off the wire, as the engine reads it.</summary>
    public static DeployDeviceMessage ToMessage(in DeployDeviceWire from) => new DeployDeviceMessage { TkbType = from.TkbType, Replica = from.Replica, ParamsJson = from.ParamsJson, Seat = from.Seat, WeaponTkbType = from.WeaponTkbType, LinkTo = from.LinkTo, LinkTo2 = from.LinkTo2, Controls = from.Controls };

    /// <summary>The engine's <see cref="DeployStatusMessage"/> as it goes on the wire.</summary>
    public static DeployStatusTopic ToTopic(in DeployStatusMessage from) => new DeployStatusTopic { StationNodeId = from.StationNodeId, RequestId = from.RequestId, Accepted = from.Accepted, Reason = from.Reason, UnitNetId = from.UnitNetId, HolderStation = from.HolderStation, DeviceNetIds = from.DeviceNetIds, VehicleNetId = from.VehicleNetId, VehicleCreated = from.VehicleCreated, SeatDeviceNetId = from.SeatDeviceNetId };

    /// <summary>A <see cref="DeployStatusTopic"/> off the wire, as the engine reads it.</summary>
    public static DeployStatusMessage ToMessage(in DeployStatusTopic from) => new DeployStatusMessage { StationNodeId = from.StationNodeId, RequestId = from.RequestId, Accepted = from.Accepted, Reason = from.Reason, UnitNetId = from.UnitNetId, HolderStation = from.HolderStation, DeviceNetIds = from.DeviceNetIds, VehicleNetId = from.VehicleNetId, VehicleCreated = from.VehicleCreated, SeatDeviceNetId = from.SeatDeviceNetId };

    /// <summary>The engine's <see cref="PlayerSlotMessage"/> as it goes on the wire.</summary>
    public static PlayerSlotTopic ToTopic(in PlayerSlotMessage from) => new PlayerSlotTopic { StationNodeId = from.StationNodeId, Name = from.Name, Side = from.Side, State = from.State, UnitNetId = from.UnitNetId, ReservedUntilSim = from.ReservedUntilSim, RespawnAtSim = from.RespawnAtSim };

    /// <summary>A <see cref="PlayerSlotTopic"/> off the wire, as the engine reads it.</summary>
    public static PlayerSlotMessage ToMessage(in PlayerSlotTopic from) => new PlayerSlotMessage { StationNodeId = from.StationNodeId, Name = from.Name, Side = from.Side, State = from.State, UnitNetId = from.UnitNetId, ReservedUntilSim = from.ReservedUntilSim, RespawnAtSim = from.RespawnAtSim };

    /// <summary>The engine's <see cref="DeployOfferMessage"/> as it goes on the wire.</summary>
    public static DeployOfferTopic ToTopic(in DeployOfferMessage from) => new DeployOfferTopic { UnitNetId = from.UnitNetId, Side = from.Side, SlotName = from.SlotName, HolderStation = from.HolderStation, Kind = from.Kind, Count = from.Count, Max = from.Max, Kits = from.Kits };

    /// <summary>A <see cref="DeployOfferTopic"/> off the wire, as the engine reads it.</summary>
    public static DeployOfferMessage ToMessage(in DeployOfferTopic from) => new DeployOfferMessage { UnitNetId = from.UnitNetId, Side = from.Side, SlotName = from.SlotName, HolderStation = from.HolderStation, Kind = from.Kind, Count = from.Count, Max = from.Max, Kits = from.Kits };

    private static List<DeployDeviceWire> ToWire(List<DeployDeviceMessage>? from)
    {
        if (from is null) return null!;   // a request with no devices carries none, on either side
        var list = new List<DeployDeviceWire>(from.Count);
        for (int i = 0; i < from.Count; i++) { var d = from[i]; list.Add(ToTopic(in d)); }
        return list;
    }

    private static List<DeployDeviceMessage> ToEngine(List<DeployDeviceWire>? from)
    {
        if (from is null) return null!;   // a request with no devices carries none, on either side
        var list = new List<DeployDeviceMessage>(from.Count);
        for (int i = 0; i < from.Count; i++) { var d = from[i]; list.Add(ToMessage(in d)); }
        return list;
    }
}
