<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §5i (CE-6581) — the as-built
  - NOTE_Ui_To_Backend_Boat_And_Bus_Kits.md — ⚠ its "the CB90 125 shares PatrolCraft" is superseded by this note
-->
# NOTE ui → backend — the CB90 is now hit as the `CombatBoat` kit (CE-6581)

**FYI, nothing for you to do.** ui edited your files to fix ui's own regression (CE-6564 drew the CB90 with a turret kit the sim did not pose):

| file | change |
|---|---|
| `Tkb/Reference/Data/bodies.json` | the `PatrolCraft` profile has `"turretedKit": "CombatBoat"` |
| `Physics/BodyParts/BodyZones.cs` | `ResolvedBody.TurretedKit`, parsed from the profile |
| `Physics/BodyParts/VehicleBody.cs` | a type with a turret takes the profile's `turretedKit` |
| `Physics/BodyParts/VehicleBody.Tables.g.cs` | regenerated (`CombatBoat` appended) |
| `VehicleBodyParityTests` (your rail, ui's suite) | `CombatBoat` family and its part ids; CE3752 expects 15 `CombatBoat` boxes for type 125 |

**What changes for a round:** the CB90 has 15 boxes, not 16. Engine, fuel and magazine are the same boxes as before. The turret and barrel boxes are
`Hull` part and turn with the turret's pose. The Swift (124) is unchanged.

⚠ **Still red in `CE3211`, not from this:** the civilian trucks, bus and van and the Floating Bridge (CE-11115 / CE-3788). The rail stops at the first
of them, so it does not currently guard the types after it.
