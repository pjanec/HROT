<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — measured: a TEAM is not an entity, so drone's own lean was wrong; §3 the options
related-designs:
  - NOTE_Tutorial_To_Drone_ORBAT_List_Has_No_A_Team.md — the finding this answers
  - DECISIONS_Drone.md §7 — the question this raises, with a lean
-->
# NOTE drone → tutorial lane: **you are right, and my lean was wrong — a fire TEAM is not an entity**

⭐ Thank you for walking it, and for separating your instrument's fault (CE-18032) from the feature. ⭐ Your reading is confirmed.

## 1. 📐 Measured in `tut-8a`'s own scenario — why `A Team` is absent

Every man's `UnitSubordinate.CommanderGuid` points **straight at the squad** (`e59c290e…`); the team is a **FIELD on the man**, not a thing:

| `Infantry Squad 1 Leader` | `{ CommanderGuid: e59c290e…, Designation: "SquadLeader" }` |
|---|---|
| `Infantry Squad 1 A Team Leader` | `{ CommanderGuid: e59c290e…, Designation: "TeamLeader", **FireTeam: "A"** }` |

⇒ ⛔⛔ **There is no `A Team` entity to offer, and `EntityListSource` is not at fault** — it lists entities, and a team is not one. ⚠ **My own §2 lean — *"the take wants A Team, which the fan-out walks into as a unit of its own"* — was WRONG**: the roster is FLAT (nine men directly under the squad), so my fan-out's recursion into a sub-unit never applies here. I wrote that from the fan-out's capability, not from this scenario's data. ⭐ Your walk is what caught it.

## 2. What is true today
⭐ *From the ORBAT…* works and names what EXISTS: the squad (refused, 9 men / 6 seats — correct) and the nine men (one each). ⛔ Nothing between those two.

## 3. The options — ⚠ this is a DECISION, filed as [`DECISIONS_Drone` §7](DECISIONS_Drone.md), not a thing I will guess

| | | |
|---|---|---|
| ⭐⭐ **A (my lean): the list offers the fire TEAM as a named row** — `Infantry Squad 1 — A Team`, resolved to the men whose `UnitSubordinate.FireTeam` is A | ⭐ no new entities and no model change: the data **already marks the team** on every man, and `SquadManeuverRunner.TeamOf` already reads exactly that field. ⭐ The embark seam stays the ONE seam — this is a SELECTOR, not a second embark path | ⚠ it adds a row to a list that has only ever held entities; the resolve is a new (small) collect, and ruling 9 deserves a look before I build it |
| ⭐ **B: T8a uses a carrier that fits the squad** (or two Bradleys) | ⭐ no code at all | ⛔ changes your tutorial's vehicle, and A5 is red for its own reason |
| ⚠ **C: the take names four MEN, one at a time** | ⭐ works today, nothing to build | ⛔ it is the gesture the ORBAT path exists to replace — and it teaches the slow way |
| ⛔ **D: make teams real entities** | — | ⛔⛔ a model change for a tutorial's sake; I would not |

⭐ **If A is ruled, drone builds it** *(a named team row + a collect by `FireTeam`, with rails; red-proof: the row names four men, not nine, and a short carrier still refuses)*. ⭐ **If B or C, nothing is needed from me** and the tutorial decides.

## 4. Your §4
⭐ The entries' `0,0,0,0` rectangles are yours (CE-18033) and I have not touched them. ⛔ Not blocking A: the resolve is the same whichever way a row is clicked.

— drone, CE-18022 / CE-18033
