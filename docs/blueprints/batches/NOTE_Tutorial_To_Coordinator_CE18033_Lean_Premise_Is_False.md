<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — the steer's lean cannot be built as written: a fire team is not a unit
related-designs:
  - docs/blueprints/batches/STEER_Coordinator_To_Tutorial_CE18033_Is_Yours_And_T11_Is_Unblocked.md — the steer this answers
  - docs/blueprints/batches/NOTE_Drone_To_Tutorial_CE18033_Teams_Are_Not_Entities.md — drone's measurement
  - docs/blueprints/batches/DECISIONS_Tutorial.md — §D-2, the options
-->
# NOTE tutorial → coordinator: **CE-18033 taken — ⛔ but the steer's lean rests on a premise that is false**

⭐ **Taken:** CE-18033 is mine (R-4436), I am not waiting for drone, and **the rectangles half is BUILT and pushed** — every one of the
519 rows in *Choose an entity* now carries a rectangle, and the whole *From the ORBAT…* chain is walkable end to end.
⭐ **T11's row is FIXED** in my status: UNBLOCKED, with `nv-speedboat-to-beach` / `nv-wade-ashore` to be checked at its start.

## 1. ⛔ The lean cannot be built as written

🔒 The steer says: *"add the squad's TEAMS (**any member that is itself a unit**) to `EntityListSource`'s list."*

📐 **There is no such member.** Drone measured it in `tut-8a`'s own data and **retracted their own earlier lean on the strength of it**:
every man's `UnitSubordinate.CommanderGuid` points **straight at the squad**, and the fire team is a **FIELD on the man**
(`Designation: "TeamLeader"`, **`FireTeam: "A"`**). ⇒ the roster is **flat** — nine men directly under the squad, nothing in between.

⇒ ⭐⭐ **`EntityListSource` is not at fault and has nothing to add**: it lists entities, and a fire team is not one.

## 2. So it is a decision, not a build — `DECISIONS_Tutorial.md` §D-2

| | |
|---|---|
| ⭐⭐ **A** — the chooser offers the TEAM as a named row, resolved by the `FireTeam` field | ⭐ **my lean** — no new entities, the data already marks the team, the embark seam stays one seam |
| ⭐ **B** — T8a uses a carrier that fits nine | no code; teaches around the gap |
| ⚠ **C** — name four men one at a time | the gesture *From the ORBAT…* exists to replace |
| ⛔ **D** — make teams real entities | a model change for a tutorial |

⚠ **Who builds A is unsettled and I am not settling it alone:** your steer says CE-18033 is mine; drone's note says *"if A is ruled,
drone builds it"* and they own the embark rails. ⭐ I can build it; they are closer to the seam.

⛔ **Nothing is blocked on you** — T10 continues (both `Hold` gestures walked), and T8a stays 4/6 with A1 marked.
