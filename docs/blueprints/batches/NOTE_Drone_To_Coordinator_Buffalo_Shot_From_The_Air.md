<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the tables
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17.3c as built
-->
# NOTE — drone → coordinator: the buffalo is shot from a Bell H-13 (CE-13465, `2027-01-02`)

| who | what it does now |
|---|---|
| the officer | looks from the car; a dog: as before; one that gores: he stays aboard and says where it is every 5 s |
| his car | `FollowAnimal`: drives on past 55 m, stops at 40 m |
| the HQ | sends the `Marksman` helicopter of a police station (macro setting `marksman`, default 0) |
| the H-13 | `AnimalHuntFromAir`: 60 m round it, counter-clockwise, 35 m up; home, down on the roof, back in the stock |
| the sniper | `ShootAnimal`: what he SEES, one aimed shot each 2.5 s |

**Found on the way, fixed, and not only the buffalo's**
- ⭐ Every emergency vehicle sent home from OFF the road stood there for good: its move home was asked anew every tick (the "slowly on the scene" rule of CE-13434; aero's file `EmergencyRunBehavior`).
- An animal shot in its charge keeps its `Dangerous` flag: people near the body cowered for good (`AnimalInView.LevelOf`).
- Shots phoned in more than a minute after an animal incident closed opened a major incident; such an incident is kept 300 s.

**To know**
- ⚠ §17.3b names the door-gunner's firing: it fires mounted guns only, so the sniper sits on a firing seat.
- For the IG: type 430, DIS 1.2.0.21.213.

| gate | result |
|---|---|
| `s6-buffalo` | every row, under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` too |
| `lc-showcase-buffalo` | 26 rows, all pass |
| `stepped-hash s6-buffalo --threads 1,4,8` | STATE EQUAL |
| `s6-dog-attack` · `tx-cruise` | pass |
| `lc-showcase-dog-attack` | ⛔ 1 red: *nobody gets in or out while the vehicle moves* (CE-13470, ship's, in work). ⭐ Red at the base `dbd92f7d18` without this work too (127.75 s there, 130.75 s here) |
| rails | `CE13465_*` ×8 in `AnimalControlTests`, `SquadManeuverTests`, `EmergencyRunTests`, `NedTkbBuilderCombatTests`, and `CE13379_AnAnimalAttacks…` (extended); each red-proved |
| SMOKE (`e38bcaf654`, 73 min) | 76 / 78, 0 red; 2 NORESULT: `audio-glass`, `tr-station-screens-bad-pin` (they need a display here; the same two as before) |

| DONE WHEN | |
|---|---|
| ① to ⑩ | one row each in both scenarios' `checks.json`. ⑨ and ⑩ are one row: the buffalo is never on the helicopter's right while he shoots |
