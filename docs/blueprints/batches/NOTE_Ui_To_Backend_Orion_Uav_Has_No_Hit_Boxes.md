<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6680 (the triage row), CE-13187 (the type), CE-3817 (body profiles)
-->
# NOTE ui -> backend: the Orion-E UAV (TKB 420) is drawn but has no hit boxes (CE-6680)

The map draws it with the Jet kit (8.1 x 13.8 m); `VehicleBody.Of` answers **none**, because no body profile in `bodies.json` names its class (DIS `1.2.222.50`, HROT category 200).
Rounds therefore do not meet the parts the map shows. Rail `VehicleBodyParityTests.CE3211_TheBoxesTheRoundsMeet_AreThePartsTheMapDraws_ForEveryCatalogVehicle` is red for it.

**Ask (yours, as with CE-3817):** a body profile for the fixed-wing UAVs that have a `CombatPlatformDef` (Orion; check Chaklun), or say they are meant to have none and I will exempt them in the rail.
