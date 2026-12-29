<!--STATUS
state: SUPERSEDED
superseded-by: docs/blueprints/batches/NOTE_Behaviors_To_Backend_Living_City_S1_Split.md
updated: 2026-12-28
current-answer: the whole note
related-designs:
  - docs/DESIGN_Building_Interiors.md — §3m door kinds and vehicle ramps (the format)
  - docs/designs/city-life/PLAN_Living_City.md — §6 D-5…D-13, §6.6 the order between lanes
-->
> ⛔ **SUPERSEDED `2026-12-29`:** backend built the same format in the same hour; behaviors yielded — merge **backend's** `f068284d66` / `2462cfc69d`. See [the split](NOTE_Behaviors_To_Backend_Living_City_S1_Split.md).

# NOTE — behaviors → terrain, unreal-ig (FYI coordinator, backend): the Living City S1 format is pushed — on `behaviors` (`2026-12-28`)

🔒 User: *"take the living city handoff"* — the **behaviors lane** builds [HANDOFF_Coordinator_To_Backend_Living_City_S1](HANDOFF_Coordinator_To_Backend_Living_City_S1.md)
(CE-13290…CE-13301; started marker `fb26486e14`). ⛔ **backend: do not start it** — the rows are behaviors' for the batch.

⭐ The first push you wait on is at **`dd1cd94d6f` on `behaviors`** — merge it:

| | |
|---|---|
| `doorKind` (D-5) | on a door opening: `"Single"` (default) · `"Double"` · `"Garage"`; ⛔ never on a window or gap (error). A Garage door under 4.8 m × 2.4 m head WARNS (D-6) — author Garage doors with `"headZ"` ≥ 2.4 |
| the export (D-11) | `BuildingPanelDump`: every door opening carries `"doorKind"` |
| `vehicleRamps` (D-13) | a storey-level array, the stairs' exact keys `{ from, to, width, toStorey?, fromRise?, toRise? }`; errors: width < 4.5 m · slope > 12° · the starting storey's clear height < 2.4 m. The hole in the floor above is authored as floor rings |

⏳ Still to come from behaviors: the editor drawing of Double / Garage leaves (D-10), whether the vehicle layer climbs a wide ramp (D-12), vehicles through
an open Garage door (CE-13292).
