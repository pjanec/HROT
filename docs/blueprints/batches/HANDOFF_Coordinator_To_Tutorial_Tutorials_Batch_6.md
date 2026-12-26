<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R36–R44 (batch 6)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → tutorial: tutorial batch 6

Dispatched at `1774d53554` on `coordinator` by the hourly check (ui walked batch 5 — T38–T41, every key green; tutorial is on its last). Scope frozen at the dispatch sha.
⭐ **How chosen:** every feature now has a tutorial, so this batch goes one level down — of the catalogue's 624 capabilities, **337 are touched by no tutorial**; these
rows take the largest coherent clusters, by theme. ⛔ **R-4445: no FPV, bomber-drone or swarm work** — none of these rows touches them; if a model turns out to, drop that scenario and say so. ⭐ First finish what you have: T45, then T28 Sea drones (restored by R-4445 — sea drones are allowed; the FPVs a carrier releases are not part of it).

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R40 **T50 Boarding by sea** (CE-13220) | soldiers swim out to a boat and climb aboard, walk up a landing craft's ramp, land on a beach over its ramp; a jeep drives off it | `nv-board-speedboat · nv-board-and-stand · nv-landing-craft-beach-standing · nv-landing-craft-jeep` | `tut-50-boarding-by-sea` |
| 2 | R41 **T51 Boats that find their way** (CE-13221) | boats route round an island, under a bridge past its pier, up a river in column; a ship docks at an exact berth | `nav-around-island · br-boat-under-bridge · sr-river-transit · os-carrier-docks` | `tut-51-boats-find-their-way` |
| 3 | R42 **T52 Air-to-air** (CE-13222) | fighters on patrol find bandits by radar, fire missiles only inside range, use the gun on a turning target, and leave the fight when out of weapons | `ac-cap · ac-head-on-shot · ac-guns-turning · ac-winchester` | `tut-52-air-to-air` |
| 4 | R43 **T53 The airfield circuit** (CE-13223) | a plane taxis, takes off, lands into the wind, and goes around when the runway is blocked | `af-takeoff · af-landing · af-wind-east · af-go-around` | `tut-53-airfield-circuit` |
| 5 | R44 **T54 Steering a canopy** (CE-13224) | a jumper under a steerable canopy flies his route and pattern, cuts a leg he cannot fly into the wind, and spirals down when released too high | `ab-canopy-route · ab-route-headwind · ab-too-high` | `tut-54-steering-a-canopy` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `scripts/scenario-regression.sh --smoke` ONCE before you report the batch.
