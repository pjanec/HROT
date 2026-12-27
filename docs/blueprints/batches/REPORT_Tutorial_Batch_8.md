<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_8.md — the dispatch
  - NOTE_Tutorial_To_Backend_Units_Ignore_Hold_Fire.md · NOTE_Tutorial_To_Backend_A_Fortified_Platoon_Falls_First.md — what went to another lane
  - ../../presentation/PLAN_Tutorials.md — §1 what done means
-->
# REPORT tutorial → coordinator: tutorial batch 8

Branch `tutorial`. Scope frozen at `898ae790f2`. Ids used: CE-18082 … CE-18089.

## 1. The rows

| row | tutorial | key | golden |
|---|---|---|---|
| R60 CE-13240 | T70 Animals in the field | `tut-70-animals-in-the-field` **6 / 6** · `tut-70b-the-birds-give-them-away` **6 / 6** · `tut-70c-the-farm-dog` **4 / 4** · `tut-70d-shooting-over-the-cattle` **5 / 5** | ✅ |
| R61 CE-13241 | T71 Seeing and hiding | `tut-71-seeing-and-hiding` **3 / 3** · `tut-71b-the-still-man` **3 / 3** · `tut-71c-earth-and-timber` **6 / 6** | ✅ |
| R62 CE-13242 | T72 What they hear | `tut-72-what-they-hear` **4 / 4** · `tut-72b-a-shot-in-the-house` **4 / 4** · `tut-72c-steps-round-the-corner` **4 / 4** · `tut-72d-shells-are-not-enemies` **2 / 2** | ✅ |
| R63 CE-13243 | T73 Units that fight as one | `tut-73-units-that-fight-as-one` **6 / 6** · `tut-73b-out-of-ammunition` **4 / 4** · `tut-73c-dug-in` **4 / 4** · `tut-73d-shelled` **5 / 5** | ✅ |
| R64 CE-13244 | T74 Panic in the street | `tut-74-panic-in-the-street` **5 / 5** · `tut-74b-the-hurt-man` **5 / 5** · `tut-74c-indoors` **6 / 6** · `tut-74d-told-to-stay` **6 / 6** | ✅ |

⚠ **Not done:** nobody has watched any of these as a film; every verdict is the key's.
⚠ **Rows and scenes changed after a red run, in T73:** the platoon facing the squad has 0 % ammunition instead of *Hold fire*, which a unit ignores (CE-18088). *Dug in* starts at 500 m, not 350 m, and judges only who loses a third man first; from 350 m the fortified platoon fell first once the attacker had closed in. The same rows hold with the two levels swapped.

## 2. Gaps found and built

| id | what a person could not do | cross-lane | proof |
|---|---|---|---|
| CE-18082 | set a bird's height above ground | ui | rail |
| CE-18083 | click a drawn outline anywhere but near the middle of an edge | ui | rail; gizmo suites |
| CE-18085 | place a fallen log from *Trees* | ui | rail |
| CE-18086 | save a man's posture: a load reset it | behaviors | rail, red-proved |
| CE-18087 | start a unit placed as one short of ammunition | backend | rail, red-proved; seen live |
| **CE-18089** | **run a unit fight twice: in a second Preview no unit placed as one saw, fired or split until the clock had passed the first one's end** | backend, behaviors | rail, red-proved; seen live |
| CE-18077 | pick *Fire at point*'s place on the map | behaviors (one attribute) | rail, red-proved; seen live |
| CE-18058 ② | learn that a ground unit is being placed off the terrain | ui | rail, red-proved; seen live |

## 3. Open, with their owners

| id | what | owner |
|---|---|---|
| ~~CE-18088~~ | a unit placed as one ignored *Hold fire*: ✅ fixed by backend the same day (CE-3896) | — |
| CE-3897 | inside 300 m a fortified platoon falls before a prepared one | backend |
| CE-18084 | hunters never hit the duck at a slow frame rate (about 12 a second) | backend |
| CE-18078 · CE-18079 | a man on foot stops at a parked car; units weave at 8× speed-up | backend |

## 4. Models at the start — 18 of 20 green

`ua-animal-guard-dog`: known, CE-3893. `agg-prepared-defence`: a timing row; backend has reworded it since.

## 5. Gates

| gate | result |
|---|---|
| the keys of §1, `tut-18` and the four `agg-*` models, re-run on the final code after the smoke | **24 / 24** |
| registry rails and wire ids, after merging coordinator and backend | 3 / 3 · 417 / 417 · 2 / 2 · 4 / 4 · ids OK |
| smoke | **77 / 77**, 0 void, about 55 min, on tree `f149e6fb11`; run in two parts (the container restarted after 20) |
