<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — drone; PLAN_Tutorials R70, CE-13250)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R70) and what "done" means (§1); this file is T80's takes
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS standing, walking and smoke on a ship (§5l), and driving onto a ferry
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the lift (§7.6a)
  - TUTORIAL_T17_Moving_Rooms.md — teaches placing a lift; this one what it does with a man in its door
-->
# Tutorial T80 — Life aboard

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a place can be ON something that moves.** One field, *On*, turns a spot on the map into a spot on a ship's deck.

## 1. The takes

### A. Below deck — `tut-80-life-aboard`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 80.1 | 🖥 | *New scenario… ▸* **sparse-sea-tiny** ▸ `tutorials` ▸ `tut-80-life-aboard` ▸ Create; **Small ship (patrol / support)** ▸ drag east at (400, 500), `Blue Ship` | A ship, sixty metres long. | ✅ **CE-15025** |
| 80.2 | 🖥 | zoom in to her foredeck; two **Rifleman**, one **Grenadier** ▸ clicks ON the deck; names `Sailor 1`, `Sailor 2`, `Grenadier` | Three men on deck. | ✅ |
| 80.3 | 🖥 | `Grenadier` ▸ *Orders ▸* **Move to location** ▸ *On* `Blue Ship`, *Location* −3, 2, 0.3, *Speed* 1.4 ▸ **Fire at point** ▸ *Place* **Pick on map** ▸ in the cabin; *Z* 0.4, *Mount* 1, *Rounds* 1, *Round* 1 ▸ **Apply** | On: the ship. Now this is a spot in her cabin — wherever she sails. Then: a smoke grenade, below deck. | ✅ **CE-15024** |
| 80.4 | 🖥 | `Blue Ship` ▸ **Idle** ▸ *when a unit finishes a task* ▸ `Grenadier`, task 2 ▸ **Move to location** (1100, 500) ▸ **Apply** | The ship waits for the grenade. Then she sails. | ✅ |
| 80.5 | 🖥 | both sailors ▸ **Idle** until `Blue Ship` finishes task 1 ▸ **Move to location** ▸ *On* `Blue Ship` ▸ their own places ▸ **Apply**; *File ▸ Save*; Play | The others go below while she is under way. | ✅ |
| 80.6 | 🎬 | watch: down the stair behind a sailor · in the cabin | The deck moves, the stair moves — he just walks down. / And the smoke sails with them. | §3 |

### B. The car ferry — `tut-80b-car-ferry`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 80.7 | 🖥 | *New Scenario… ▸* **beach-yard** ▸ `tut-80b-car-ferry` ▸ Create; **Car ferry (LCT)** ▸ drag at the beach, (200, 411), `Ferry`; **HMMWV (M2, crewed)** ▸ (212, 487), `Jeep` | A ferry, her bow on the beach. A jeep. | ✅ |
| 80.8 | 🖥 | `Jeep` ▸ **Move to location** ▸ *On* `Ferry`, 4, 0, 0.85, speed 4 ▸ **Apply** | One order: onto that deck. | ✅ |
| 80.9 | 🖥 | `Ferry` ▸ **Idle** until `Jeep` finishes task 1 ▸ **Move to location** (200, 83), speed 6 ▸ **Move to location** ▸ the waterline (200, 450) ▸ **Apply**; *File ▸ Save*; Play | She waits for the jeep, sails out — and back onto the beach. | ✅ |
| 80.10 | 🎬 | watch: from the beach · on the car deck | The ramp comes down for it. It drives up. The ramp closes. / Out, and back. | §3 |

### C. The lift — `tut-80c-the-lift`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 80.11 | 🖥 | *New Scenario… ▸* **basic-desert** ▸ `tut-80c-the-lift` ▸ Create; *Neutral… ▸* **Lift house**; *Map Graphics… ▸* **Lift car** ▸ drag west from the middle of the shaft (as in T17) | A house with a lift and no stairs. | ✅ |
| 80.12 | 🖥 | two **Rifleman** inside; `Rider` ▸ **Move** ▸ a spot in the room, height **6** ▸ **Apply** | He is to go to the top floor. | ✅ |
| 80.13 | 🖥 | `Stander` ▸ **Idle** *after* 0.12 min ▸ **Move to location** ▸ the lift's doorway ▸ **Idle** *after* 0.3 min ▸ **Move to location** ▸ away from it ▸ **Apply**; *File ▸ Save*; Play | And he will stand in the door. For a while. | ✅ |
| 80.14 | 🎬 | watch: from the room, looking at the lift | With a man in the door, it does not move. He steps away — and it goes. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🔴 **CE-15027** | the lift stood open for good with the rider inside, when the second man stepped in just as its door was closing | ✅ fixed: it remembers where it was going |
| 🔴 **CE-15026** | a scenario made in this session was not in *Load Scenario…* until a restart | ✅ fixed |
| 🟠 **CE-15025** | the ship was a five-metre magenta box: nobody could tell where her deck is | ✅ fixed: her hull at her size |
| 🟠 **CE-15024** | *Fire at point* took its place as three typed numbers | ✅ fixed: *Pick on map* |
| 🟠 **CE-15028** | the ramp comes down for a jeep that drives ON, but not for one that wants to drive OFF: it stands blocked on the deck. A man who gets out lowers it | → ship; the tutorial brings the jeep back aboard |
| P3 | the editor asks to save a new scenario in which only the view was moved | noted |
| P3 | a place on a ship is still three typed numbers, from her middle · a thrower's *Mount* and *Round* are numbers whose meaning is in a tooltip | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-80-life-aboard tut-80b-car-ferry tut-80c-the-lift` — all green.

| key | what it checks |
|---|---|
| `tut-80-life-aboard` | each man at his place in the cabin, down the stair, through no wall, never in the water; one goes below while she sails; the smoke forms in the cabin and sails with her |
| `tut-80b-car-ferry` | the jeep drives to its place, the ferry sails 250 m out and comes back; it keeps its place all the way, never under water, never through her side |
| `tut-80c-the-lift` | with a man in the door the lift never moves; he steps away and it takes the rider to the top; nobody falls down the shaft |
