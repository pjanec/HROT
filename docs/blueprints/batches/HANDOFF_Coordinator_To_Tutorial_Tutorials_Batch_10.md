<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R83–R87 (batch 10)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → tutorial: tutorial batch 10 — orders, the platoon attack, houses, units on the march, underground

Dispatched at `f685360120` on `coordinator` by the hourly check: your batch 9 is walked (T84–T88, every key green). Scope frozen at the dispatch sha.
⛔ R-4445: no FPV, bomber-drone or swarm work — every model checked free of them (`front-house-drone-first` deliberately left out).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R83 **T93 Orders and commanders** (CE-13263) | an order given while paused takes effect on the next tick; an operator order holds the mission plan until Resume; a direct attack order on a man, a vehicle or a squad is carried through | `intent-order-while-paused · plan-held-by-order · ia-attack-order-live · va-attack-order-live` | `tut-93-orders-and-commanders` |
| 2 | R84 **T94 The platoon attack** (CE-13264) | a platoon attacks across open ground with support; contacted on one squad it keeps manoeuvring with the others; it suppresses a machine-gun house and flanks it; it bounds squad by squad on reports | `platoon-attack · of-platoon-flank-contact · village-street-mg-flank · cc-platoon-bound` | `tut-94-the-platoon-attack` |
| 3 | R85 **T95 Houses held and cleared** (CE-13265) | soldiers hunt through a house room by room; an alerted defender fires at the man approaching; defenders deal with an enemy hugging their wall; an anti-tank man fires from a window and moves | `ia-house-hunt · bd-sixth-sense-clear · rf-wall-hugger · ua-rpg-window` | `tut-95-houses-held-and-cleared` |
| 4 | R86 **T96 Units on the march** (CE-13266) | an aggregate unit marches as a column, mounted; it re-requests a dropped route; an enemy close forces it to break into men; a squad holding a house breaks out with its rooms | `agg-march-mounted · agg-route-dropped · agg-forced-handover · agg-squad-holds-house` | `tut-96-units-on-the-march` |
| 5 | R87 **T97 Into the earth** (CE-13267) | a man goes down the stair into a two-storey underground post; from a trench through a door into a side dugout; sight and fire pass its doorway; he climbs out of a V trench low | `ug-underground-post · front-side-dugout · ug-dugout-doorway-fire · lt-trench-climb-out` | `tut-97-into-the-earth` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
