namespace Hrot.Gameplay;

/// <summary>A player slot's state (<see cref="PlayerSlotMessage.State"/>).</summary>
public enum PlayerSlotState : byte
{
    /// <summary>The station is observing / choosing a unit; it holds no unit.</summary>
    Choosing = 0,
    /// <summary>The server reserved a unit for the station; the station has not possessed it yet (lapses at <see cref="PlayerSlotMessage.ReservedUntilSim"/>).</summary>
    TakingControl = 1,
    /// <summary>The station possesses the unit.</summary>
    Playing = 2,
    /// <summary>⭐ S2 (D-14) — the Player's man died; <see cref="PlayerSlotMessage.RespawnAtSim"/> says when the slot goes back to Choosing (0 = never: the Player observes for good).</summary>
    Dead = 3,
}

/// <summary>⭐ S2 — what a <see cref="DeployOfferMessage"/> offers. A Role's <c>UnitNetId</c> is its Deploy Role entity's network id; an IMPLICIT role (none declared on the side) is <c>-(person TKB type)</c>.</summary>
public enum DeployOfferKind : byte { Placed = 0, Role = 1, /* ⭐ S3 — a SPAWN AREA the Player may choose: UnitNetId = the area entity's network id, Side, SlotName = its name */ Area = 2 }
