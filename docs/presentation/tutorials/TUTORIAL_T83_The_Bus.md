<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — drone; PLAN_Tutorials R73, CE-13253)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R73) and what "done" means (§1); this file is T83's takes
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — OWNS men in a vehicle's cabin: doors, seats, standing, under fire, firing from the windows (§11)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS vehicles men walk about in (§5, the bus)
  - TUTORIAL_T80_Life_Aboard.md — teaches the same aboard a ship
-->
# Tutorial T83 — The bus

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a bus is a room on wheels.** Men get in through its doors, sit, stand up in the aisle, get out at a stop — and when somebody shoots at it, they know what to do without
an order.

## 1. The takes

### A. Two stops — `tut-83-the-bus`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 83.1 | 🖥 | *New scenario… ▸* **indirect-fire-range** ▸ `tutorials` ▸ `tut-83-the-bus` ▸ Create; *Friendly… ▸* **CityBus** ▸ drag at (360, 110) facing east; `City Bus` | A city bus. | ✅ |
| 83.2 | 🖥 | a **Rifleman** beside it, `Driver`; `City Bus` ▸ *Crew & cargo ▸ Driver's seat ▸* **Put at the wheel…** ▸ click him | It needs a driver. | ✅ (the line is new: CE-15032) |
| 83.3 | 🖥 | eight **Rifleman** at (400…404, 105), `Trooper 1…8` | Eight men at the stop. | ✅ |
| 83.4 | 🖥 | `City Bus` ▸ *Orders*: **Move to location** (400, 112), 8 m/s · **Idle** 0.7 min · **Move to location** (600, 110), 8 m/s ▸ **Apply** | It pulls in, waits, and drives on to the next stop. | ✅ |
| 83.5 | 🖥 | `Trooper 2` ▸ **Idle** 0.3 min · **Embark** `City Bus`, 2 m/s · **Idle** 1.1 min · **Disembark** ▸ **Apply** | Get on. Ride. Get off. | ✅ |
| 83.6 | 🖥 | ORBAT ▸ right-click `Trooper 2` ▸ **Copy plan**; right-click each of the others ▸ **Paste plan** | The same for the others. | ✅ |
| 83.7 | 🖥 | `Trooper 1` instead: … **Idle** 0.5 · **Stand up** · **Idle** 0.25 · **Sit down** · **Idle** 0.4 · **Disembark** | This one will not sit still. | ✅ |
| 83.8 | 🖥 | each ▸ a last **Move to location** on a line, (594.5…605, 98), 1.4 m/s; *File ▸ Save*; Play | And at the end, form up. | ✅ |
| 83.9 | 🎬 | watch: the doors · inside, along the aisle · the second stop | In by the doors. / Up … and down again. / And out. | §3 |

### B. Under fire — `tut-83b-under-fire`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 83.10 | 🖥 | *File ▸ Save As…* `tut-83b-under-fire`; the plans deleted (row ▸ ⋮ ▸ *Delete*); `City Bus` ▸ *Crew & cargo ▸* **From the ORBAT…** ▸ `Trooper 1` … `8` | Now they are in it from the start, and it stands. | ✅ |
| 83.11 | 🖥 | *Hostile… ▸* **Machine gunner (PKM)** (360, 205), `Red Gunner` ▸ **Idle** 0.07 min · **Fire at point**, *Place ▸* **Pick on map** ▸ the bus; *Z* 1.4, *Rounds* 120, *Cooldown* 0.1 ▸ **Apply**; Save; Play | A machine gun, on the side without doors. | ✅ |
| 83.12 | 🎬 | watch: inside · from the door side | Nobody gave them an order. / Down on the floor. / Out — on the side away from the gun. | §3 |

### C. On the move — `tut-83c-on-the-move`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 83.13 | 🖥 | `tut-83-the-bus` ▸ *Save As…* `tut-83c-on-the-move`; the bus' last stop moved on to (960, 110), its speed there 14; the troopers' last *Move* deleted; *Neutral… ▸* **Barn** at (794, 148) beside the road; two hostile **Rifleman** behind it, (811, 153) and (813, 150), `Red 1`, `Red 2` ▸ *Brain ▸ Assign ▸ Reactions* **Stay on task**; *Orders*: **Idle** 1.4 min · **Fire at target** `City Bus`, 30 rounds, *Cooldown* 0.8 ▸ **Apply**; Save; Play | The same kind of ride. But somebody waits behind the barn. | ✅ (first in the open: they opened fire at 400 m, on a bus still at its stop, and nobody got away) |
| 83.14 | 🎬 | watch: the enemy · inside, along the windows · the second stop | They shoot. / It cannot stop here. So they shoot back, out of the windows. / And through. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| CE-15032 | nothing in the editor could put a man at the wheel: *Put aboard…* always gives a passenger's seat | ✅ *Crew & cargo* shows a line for each empty crew seat: *Driver's*, *Gunner's*, *Commander's seat* |
| CE-15033 | the first men out of a bus stopped half a metre from its door; the others could not get past — of eight, three got out, even under machine-gun fire (and the model `bus-stand-and-sit` was red) | ✅ a man who is out walks on to a place of his own clear of the door |
| P3 | the picker says *CityBus* · a seat's row unfolds to nothing, and *Take off* is called *Delete* in its menu · *Stop the plan* does nothing while editing · *Fire at target* calls its target *Target network id* | noted |
| NOTE → ship | a bus under fire at its stop drives off while a man is still stepping through its door | [NOTE](../../blueprints/batches/NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md) row 10 |

## 3. The answer keys

`scripts/scenario-regression.sh tut-83-the-bus tut-83b-under-fire tut-83c-on-the-move`

| key | what it checks |
|---|---|
| `tut-83-the-bus` | all eight ride while it drives; one stands up in the aisle on the way and sits down again; at the second stop all eight are out, on the side of the doors; nobody passes a wall, nobody is left on the road |
| `tut-83b-under-fire` | after six seconds nobody able to move still sits at a window; men drop to the floor; four or more get out on the side away from the fire; nobody runs towards it |
| `tut-83c-on-the-move` | the enemy opens fire; a man in the bus fires while it moves; it drives on to the second stop with all eight aboard |
