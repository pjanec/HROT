<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer key · §4 found and fixed
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R35 (this row, CE-13215)
  - ../../designs/animals/DESIGN_Animals.md — OWNS how an animal is afraid, freezes, flees and calms
  - ../../designs/weapons/DESIGN_Bows_And_Crossbows.md — OWNS the bow and the archery score
  - TUTORIAL_T21_Triggers_And_Objectives.md — the Rules window
-->
# T45 — Animals and archers *(batch 5 row 4, CE-13215)*

## 1 · The models

`an-rabbit-bolts` · `bw-archery-contest` · `audio-herd-road` — all pass (`2026-12-26`). The tutorial tells all three on `basic-desert` ⚠ whose ground runs 0 … 600 m: beyond it a vehicle's way is *unreachable*.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 45.1 | 🖥 | a blank scenario on `basic-desert` | A field, and nobody on it. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 45.2 | 🖥 | two friendly **Archers** at y 100, dragged north · 30 m on two **ArcheryTargets** ▸ *Side* **Neutral** | Two archers. Two bales of straw. | ✅ TKB 2013 · 2015 ⚠ leave them *Hostile* and everyone on the field fights the straw |
| 45.3 | 🖥 | each archer ▸ **Fire at point** ▸ X, Y of his target, Z **1**, *Rounds* **5** ▸ **Apply** | Five arrows each. | ✅ |
| 45.4 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Rules* ▸ **+ Add ▸ Add scores up** | A contest needs a score. | ✅ after CE-18055 |
| 45.5 | 🖥 | that rule selected: right-click each archer ▸ **Add rule about this unit…** ▸ **Archery score** | One for each man. It already knows who. | ✅ |
| 45.6 | 🖥 | the contest selected ▸ **+ Add ▸ Name the best** ▸ *Among* the contest, *Measure* **Archery score** ▸ **Apply** | And the best of them. | ✅ |
| 45.7 | 🖥 | *Neutral* **Rabbit** at (300, 100) · **Rifleman** 80 m off ▸ **Move to location** beside it, *Speed* 1.4 | He walks. It listens. | ✅ TKB 715 |
| 45.8 | 🖥 | *Add Entity ▸ Map Graphics… ▸* **Animal Area** ▸ four corners, 70 × 52 m ▸ Enter | Draw a pasture, and there are twelve cattle in it. | ✅ after CE-18057 |
| 45.9 | 🖥 | two **MilitaryAPCs** west of it ▸ **Move to location** on the far side, *Speed* 6 · *Ctrl+S* | Straight through the herd. | ✅ TKB 2001 |
| 45.10 | 🎬 | Preview: the arrows; the score | Five. Five. And a winner. | rows A |
| 45.11 | 🎬 | the rabbit | It freezes. And then it doesn't. | rows B |
| 45.12 | 🎬 | the convoy meets the herd | They run. And the driver waits. | rows C |

## 3 · The answer key

`scenarios/tutorials/tut-45-animals-and-archers` — ⭐ **PASS 11 / 11**, golden recorded (`2026-12-26`): five arrows each by 4 s, the rabbit crouches at 38 s and bolts at 47 s, the herd panics at 13 s, nobody is run over. ⛔ Not judged: that the vehicles drive on. In 3 of 5 runs some cattle stood "fleeing" on the spot and held them for good (CE-18059, → behaviors). ⚠ Film 45.12 up to the moment the driver waits.

## 4 · Found and fixed

| id | what |
|---|---|
| **CE-18056** P1 | adding a rule recorded no undo step, so the next Ctrl+Z wiped every rule added since, silently |
| **CE-18057** P2 | the Animal Area could not be drawn: tool and form existed, the picker did not list it |
| **CE-18055** P2 | the contest's rules stood only under their engine names in *More…* |
| CE-18059 | open, → behaviors: panicked cattle can stand on the spot; the vehicle that yields to them waits for ever |
| CE-18058 | open: deleting a vehicle leaves its driver and its gun standing there; a unit can be placed beyond the terrain's edge without a word |
