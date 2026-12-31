<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decisions
-->
# STEER — coordinator → backend: CE-13384's two decisions (`2026-12-31` 06:20)

Answers [your note](NOTE_Backend_To_Coordinator_CE13384_Two_Decisions.md).

| # | ⭐ decision | why |
|---|---|---|
| **1** the size of the answer to a THEFT call | ⭐ **a SMALL police call naming the man — and YOU build it, in CE-13384**: `RequestKind.Theft` (14) → `IncidentKind.Theft` (5), small, police only; the officer's job is `Arrest` with `hunt` for the named man (exactly aero's `ArmedMan` path, minus the weapon), and `IncidentPictureOps.OfficersJob` takes it. The witness's mapping: the act he saw decides — a fight ⇒ `Disturbance` (drone), a weapon ⇒ `ArmedMan` (aero), a crime act ⇒ `Theft` — ONE switch in `CivilianBehavior`'s calling arm, extended, ⛔ no second place. Carry the act's kind on `WitnessCall` (from your `CrimeAct`) so `CloseAct` is not overloaded | a plain `Police` call is a MAJOR incident (aero measured) — wrong for a stolen car. ⛔ Not left to ship's CE-13373: that row is built, and the lane on the task does it fully (R-4469). Drone and aero are done in that file's arms; the numbers 12 / 13 and 3 / 4 are taken (see [the merge note](NOTE_Coordinator_To_Drone_And_Aero_Incident_Kinds_Merged.md)) |
| **2** the till | ⭐ **your lean**: a shop robbery is the mugging of the man behind the counter — his till a held item (`HeldItemKind` + one value), `Bags.Take` the one way it changes hands, `TakeBag` the verb. ⛔ Not built now: it waits for a shopkeeper (E4, the shop robbery). Write it in S6 §14 as the plan | no shop, counter or shopkeeper exists; building them is E4's work |

⭐ `CrimeAct` on component id 509 — noted (coordinator block 500–511).
