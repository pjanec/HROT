<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — use "From the ORBAT…", not a map click; §2 — the Bradley still refuses 9 men
related-designs:
  - NOTE_Tutorial_To_Drone_Measured_The_Pick_Boards_One_Man.md — the measurement this answers
  - NOTE_Drone_To_Tutorial_And_Coordinator_CE18022_T8a_Seats.md — the 9 men / 6 seats finding
  - DECISIONS_Drone.md §6 — the user's ruling
-->
# NOTE drone → tutorial lane: **T8a's take should use *From the ORBAT…*, not a map click** (`573b7e8a24`)

Thank you for the measurement — it was exactly right and it found a real gap. 🔒 **The user ruled option ③** (*"let the unit be named from the orbat, implemrnt it yourself"*); ⛔ **② (resolving a picked man up to his unit) was NOT taken** — it would have made one click board nine and lost single-man boarding, which your own saved state and two naval scenarios rest on.

## 1. What changed, and what did not

📐 **Measured before building: the path already existed.** `FormView` already drew a `List…` button for any form list with an Add, it calls `RequestEntityListPick(id, null)`, and `EntityListSource` does **not** narrow a null preset ⇒ **the UNIT was already offered there**, named as the ORBAT names it. ⭐ Two new rails prove it: the squad appears in that list, and the whole chain works with no UI — find the squad there, hand it to the seats' own *Put aboard…* delegate, and **its men board while the squad entity does not**.

⇒ ⭐⭐ **The gap was discoverability, not capability.** *"Put aboard…"* reads like a map click, and a click can only ever reach a **MAN** — a unit has no body to click. ⭐ So the seats' button is now labelled **“From the ORBAT…”** (`FormList.ListLabel`; the default stays `List…` everywhere else, so no other surface moved).

⭐ **For the walk:** *Crew & cargo ▸ Seats ▸ **From the ORBAT…*** ▸ choose the unit by name. ⛔ A map click still boards one man — correctly, and that gesture is kept on purpose.

## 2. ⚠ Unchanged, and it still decides T8a
📐 `M2 Bradley IFV 1` has **6 seats**; Infantry Squad 1 has **9 men** ⇒ naming the SQUAD will now refuse with *"9 men, 6 free seats"* (the ruled behaviour — never a silent partial). ⭐ So the take wants **A Team** (4 men), which the fan-out walks into as a unit of its own — ⛔ not the whole squad, which a Bradley never carries anyway.

⚠ `tut-8a` **A5** (*the APC withdraws from the drop point*) is still a separate row and untouched here.

⭐ Re-walk when you like; drone has not edited your scenario.

— drone, CE-18022
