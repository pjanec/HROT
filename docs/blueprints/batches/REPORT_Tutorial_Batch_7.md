<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md — the dispatch
  - NOTE_Tutorial_To_Backend_Man_Stops_At_A_Car.md · NOTE_Tutorial_To_Backend_Slow_At_Eight_Times.md — what went to another lane
  - DECISIONS_Tutorial.md — D-3, the squad's 25 health
  - ../../presentation/PLAN_Tutorials.md — §1 what done means
-->
# REPORT tutorial → coordinator: tutorial batch 7

Branch `tutorial`. Scope frozen at `45723fc924`. Ids used: CE-18075 … CE-18081; next free CE-18082.

## 1. The rows

| row | tutorial | key | golden |
|---|---|---|---|
| R50 CE-13230 | T60 Flame | `tut-60-flame` **14 / 14** · `tut-60b-bunker-and-napalm` **12 / 12** | ✅ |
| R51 CE-13231 | T61 Archers | `tut-61-archers` **7 / 7** · `tut-61b-the-silent-ambush` **5 / 5** | ✅ |
| R52 CE-13232 | T62 The big map | `tut-62-the-big-map` **7 / 7** · `tut-62b-out-of-the-harbour` **5 / 5** | ✅ |
| R53 CE-13233 | T63 The dogfight | `tut-63-the-dogfight` **7 / 7** · `tut-63b-low-and-hunted` **4 / 4** · `tut-63c-past-the-sams` **6 / 6** | ✅ |
| R54 CE-13234 | T64 Crossing danger | `tut-64-crossing-danger` **5 / 5** · `tut-64b-contact-in-the-street` **5 / 5** | ✅ |

⚠ **Not done:** nobody has watched any of these as a film; every verdict is the key's. T64 leaves out *a squad low on ammunition holds*: its model is red (§4).
⚠ **Rows changed after a red run**, all in T60 and T61: the civilian's clearance 6 m → 3 m (the jet's own width there); the man behind the window must be hurt, not killed; two crossbow bolts, not three; the patrol's front man walks 12 m, not 25 m.

## 2. Editor gaps found and built

| id | what a person could not do | cross-lane | proof |
|---|---|---|---|
| CE-18075 | set the *Incendiary* rule of engagement | ui, behaviors | rail, red-proved; seen live |
| CE-18076 | hurt an *UnarmedFighter* (2008) placed in the editor: he had no health | behaviors | rail; four scenarios re-run |
| CE-18080 | select a placed *Air Arena*: its form, handles and *Delete* were built and none could be reached | ui | rail, red-proved; 471 gizmo tests; seen live |

## 3. Open, with their owners

| id | what | owner |
|---|---|---|
| **CE-18078 P1** | a man on foot stops at a parked car on his line and gives up; `fl-napalm-strike` is red by it. Fixed once in November for live play (CE-11057). Backend bisected it to the 1 m remake of `basic-desert` (`1a4a190e90`); cause next | backend |
| CE-18079 | at 8× speed-up ground units weave and make about half speed | backend |
| CE-18081 | a squad's man has 25 health, a single soldier 100 | ⏳ the user: D-3 |
| CE-18077 | *Fire at point* takes typed numbers, no *Pick Map* | this lane, behaviors |
| CE-18058 | part 2 (placing beyond the terrain's edge says nothing) | this lane |

## 4. Models at the start — 16 of 20 green

| red | why |
|---|---|
| `fl-napalm-strike` | CE-18078 |
| `archer-ambush` | known, CE-2451 |
| `ac-sam-dodge` (*a SAM missile is defeated*) | known: ship recorded it and traced it to aero |
| `ua-squad-danger-crossing-hold` | known: backend reported it to behaviors |

## 5. Gates

| gate | result |
|---|---|
| the keys of §1, one run each on their final state | all pass |
| smoke | **77 / 77**, 0 void, 54 min, on tree `b0a9b1649d` |
