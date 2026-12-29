<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: walked early, DEFERRED until the Living City closes (STEER_Coordinator_To_Ui_Batch_13_Deferred.md) · §1 what it teaches · §2 the takes · §3 weak spots
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R107 (this row, CE-13346)
  - docs/designs/city-life/DESIGN_Living_Town.md — the town, the car park and the underground garage (Living City S1)
  - docs/DESIGN_Building_Interiors.md — §3m door kinds and vehicle ramps
-->
# T117 — Doors, garages and ramps

## 1 · What it teaches

A door is something you set and command; a garage and a car park are floors a car can drive between.
Models: `lc-door-kinds`, `lc-carpark-ramp`, `lc-underground` (all green). Answer key `scenarios/tutorials/tut-117-doors-garages-and-ramps` on
`living-town`: ⭐ **PASS 18 / 18**, golden recorded (`2026-12-29`): doors on command, up from the underground garage, up to the car park's deck

## 2 · The takes — walked `2026-12-29`, through the UI only

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 117.1 | 🖥 | click a house's front door; Details ▸ **State: closed** | a door is a thing you can set |
| 117.2 | 🖥 | the hospital's double door the same way; the garage door starts closed | three kinds, one gesture |
| 117.3 | 🖥 | `Add Entity ▸ Underground garage` on the free lot; a police car over it, then Details ▸ **Level: Basement** | the floor is a choice, not a height |
| 117.4 | 🖥 | the car: **Orders ▸ Move**, Pick Map on the street | up the ramp it must come |
| 117.5 | 🖥 | a second car by the car park: **Move**, pick the bay, type **z 3** | the upper deck is under a roof |
| 117.6 | 🎬 | Preview: open and close each door from its Details | the operator's hand |
| 117.7 | 🎬 | one car climbs out of the ground, the other up to the deck | ramps work both ways |

## 3 · Weak spots — shown, not hidden

| what you see | why | scenario |
|---|---|---|
| a map pick cannot reach a deck under a roof: the height is typed | the 2-D pick is ground height, the 3-D pick takes the roof (CE-18103) | `lc-carpark-ramp` |
| a car has no *Height* field; its floor is the **Level** row, which appears only where floors are stacked | by design (LC-34) | `lc-underground` |

**Found and fixed on this walk:** CE-6702 — *Underground garage* stood twice in the picker, and the first put the deck on the surface as a house.
