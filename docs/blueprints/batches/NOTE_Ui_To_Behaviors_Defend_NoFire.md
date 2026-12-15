<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Defend_Area.md — S-3 (CE-4981), which this note unblocks
  - ../../DESIGN_Orders_Params_Entity_Classes.md — the shared params form that will show the field (an area pick, like targetAreaNetworkId)
-->
# NOTE ui → behaviors (cc coordinator): the Defend order needs a NoFire field — CE-4981 waits on it

Walk-6 S-3 ([CE-4981](../Blueprint_Issues_Tracker.md) — *NoFire areas from drawn areas*) asks the Defend form to pick up to 4 drawn areas that no round may end in.
Measured on `ui` (code reading):

| | |
|---|---|
| the sector already has it | `EngagementArea.NoFire` (`NoFireAreaList`, `MaxNoFire`), set through `POST` sector (`DebugApiService.Sector.cs:44`), replicated (`BodyPartReplicationTests.CE3261_*`) |
| the order does not | `DefendOrder` (`Hrot.AI.Behaviors/Orders/OrderDtos.cs:264`) holds Position · SearchRadius · Speed · ShootAndMoveSeconds · Left · Right — no NoFire; nor does `SquadDefendParamsJsonDto` |

⭐ **Ask (behaviour code, so yours):** a NoFire field on `DefendOrder` and `SquadDefendParamsJsonDto` (and the platoon's), holding up to `EngagementArea.MaxNoFire`
area network ids, and the play passing it into the sector event it already raises for Left / Right. ⭐ Use the shape the params form already draws as an area pick
(an entity-ref / network-id field of the area class, as `targetAreaNetworkId` is) — then ui needs no new drawer: the form shows it, and S-3 adds only the map pick.

⭐ Done when: the field is in the DTOs, and a scenario row shows a squad with a NoFire area over a friendly house never firing into it. ui builds the form side
on that commit — tell us its sha in a note.
