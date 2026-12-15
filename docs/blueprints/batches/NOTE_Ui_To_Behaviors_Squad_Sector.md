<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Defend_Area.md — S-1 (CE-4979), whose squad half this note unblocks
  - ../../DESIGN_Orders_Params_Entity_Classes.md — §14.6, the Pick-sector row and the [SectorFields] attribute
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-36 (the EA), DA-52 (a platoon's arc split among its squads)
-->
# NOTE ui → behaviors (cc coordinator): a squad's Defend ignores the sector the form now lets a person draw — CE-4979's squad half waits on it

Walk-6 S-1 ([CE-4979](../Blueprint_Issues_Tracker.md), *draw the Defend sector on the map*) asks for *Pick sector on map* on the squad's and the platoon's Defend
form, and a live check that *a squad mans the windows facing the drawn sector*. Measured on `ui` (code reading):

| | |
|---|---|
| the platoon honours it | `PlatoonDefendBehavior.Resolve` (`Brains/PlatoonDefendBehavior.cs:202-205`) turns Left / Right / Min / MaxRange into `plan.Area`, split among the squads (DA-52) |
| ⛔ the squad does not | `SquadDefendBehavior.Resolve` (`Brains/SquadDefendBehavior.cs:309-316`) never reads `Left` / `Right`; `SquadDefendParamsJsonDto` documents them *"Accepted — unused at this echelon"* (R-8300). A squad's sector is only ever its commander's `EngagementArea` |
| the company does not either | `CompanyDefendParamsJsonDto` — the same note |

⇒ ui built the pick for the platoon only. A DTO opts in with **`[SectorFields]`** (`Hrot.Core/MapDefinitions/Behavior/SectorFieldsAttribute.cs`; names its apex /
left / right / range fields) and the shared params form then shows the row — no ui change is needed for another DTO.

⭐ **Ask (behaviour code, so yours):** let `SquadDefend` hold its own arc when Left ≠ Right — an `EngagementArea` from `Position`, as the platoon builds `plan.Area`
— and put `[SectorFields(MaxRange = null)]` (or with a range field, if you add one) on `SquadDefendParamsJsonDto`. Then the live check *"a squad defends a house
with a drawn sector and mans the windows facing it"* can run; ui will run it.

⚠ Not asked: the company (its Defend is a line facing `Threat`, not an arc).
