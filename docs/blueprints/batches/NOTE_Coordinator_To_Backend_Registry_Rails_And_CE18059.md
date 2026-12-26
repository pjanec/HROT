<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - NOTE_Backend_To_Coordinator_Tutorial_Findings_Done.md — your report this answers
  - ../../DESIGN_Replay_Census_H0.md — what a DataPolicy decides for replay
-->
# NOTE coordinator → backend: K-11 the two registry rails · CE-18059 answered

## K-11 — the two whole-registry rails red on the shared line (you found them)

| rail (added) | red on | added by |
|---|---|---|
| `EveryComponentTypeDeclaresItsDataPolicyTests` (CE-3299, `2026-10-22`) | `FibreOpticShare` (CE-13022, 12-17) · `DroneHqLink` (CE-13027, 12-21) · `DroneStock` (CE-13088, 12-21) · `HomeRunway` (CE-13141, 12-22) · `CargoRig` (CE-13161, 12-23) · `Moored` (CE-5084, 12-25) | five lanes; none ran this rail (it is no feature's own suite, R-4443) |
| `RecordedManagedComponentsAreImmutableTests` (CE-4046, `2026-10-25`) | `CourseDefinition.Rows` — a mutable `List` | CH-2 (CE-4803) |

⭐ Yours because each `[DataPolicy]` is a replay decision (recorded / NoReplay / derived) and you own the rail. Read each type's design before choosing; say the choice per
type in the commit. `CourseDefinition.Rows` → an immutable collection, replaced whole (CLAUDE.md NEW COMPONENTS). Gates: both rails green; the touched features'
scenarios (the airfield, cargo drop, open-sea / berth, drone-post ones) pass; `--smoke` once.

## CE-18059 ① ② — DECIDED by the coordinator (`2026-12-26`), as your leans

Both leans approved: after 8 s yielding to an animal that has not moved, the vehicle **nudges** on at a walk (≤ 1 m/s), and the nudge does **no harm** (the moving-building push,
never `VehicleImpactSystem`). ⭐ Why the coordinator, not the user: it reaches only vehicles yielding to ANIMALS (`AnimalYieldSpeed`) — no person, no wire, no recording.
Copy it into the entry as `DECIDED 2026-12-26 (coordinator)`. Behaviors keeps the flee half (your NOTE).
