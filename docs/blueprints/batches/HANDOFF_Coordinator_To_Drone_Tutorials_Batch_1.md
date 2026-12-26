<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R55–R59
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
  - docs/designs/undersea/DESIGN_Undersea_Warfare.md — T65
-->
# HANDOFF coordinator → drone: your first tutorial batch — water and air (T65–T69)

Dispatched at `da5d5b2b3c` on `coordinator`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"yes give drone a tutorial batch"* ⇒ **R-4449: drone is a
third tutorial walker** (beside ui and tutorial), after T55 showed how it walks one. ⛔ **R-4445 still holds: no FPV, bomber-drone or swarm work** — every model
below was checked to carry none; if a step turns out to need one, drop that step and say so. ⛔ If a tool or a safety filter refuses a step, record it and stop
that part — never route round it.

⭐ Start: merge `origin/coordinator`, push a started marker. ⭐ Water and air, because that is what you know (T55, the sea drones, the air reds).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R55 **T65 The submarine** (CE-13235) | a Type 209 dives when it sees an enemy and is hidden by the water, looks round and surfaces; on the surface it puts a squad ashore in rubber boats; the squad goes inland at night and attacks a guard post | `us-dive-and-hide · us-land-the-team · us-raid-ashore` | `tut-65-the-submarine` |
| 2 | R56 **T66 The amphibious raid** (CE-13236) | a platoon asks its ship for lift, the ship launches RHIBs with the stowed squads, a landing craft beaches and backs off, a gunboat covers the landing and shifts its fire off the beach | `sr-raid-opposed · sr-ship-raid-quiet · nav-beach` | `tut-66-amphibious-raid` |
| 3 | R57 **T67 The gunboat fight** (CE-13237) | two gunboats duel and the damaged one withdraws; a gun run of repeated firing passes; riflemen on a fast deck; men in an open well fight over its sides | `gb-duel · sr-gun-run · gb-deck-rifles · nv-well-firefight` | `tut-67-gunboat-fight` |
| 4 | R58 **T68 Eject and evade** (CE-13238) | a squad fast-ropes from a hovering helicopter onto a roof; a pilot ejects from a shot-up aircraft, lands under his canopy and moves away from the enemy | `ua-fast-rope-roof · ua-eject · ua-shootdown-eject` | `tut-68-eject-and-evade` |
| 5 | R59 **T69 Free-fall teams** (CE-13239) | soldiers walk up a C-130's ramp; a HAHO team opens high and glides as a stack behind its leader; a HALO team opens low and lands together; a jumper shot under canopy | `mb-c130-board · ab-haho-team · ab-halo-team · ab-route-shot-at` | `tut-69-free-fall-teams` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
