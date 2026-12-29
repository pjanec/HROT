<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R79–R82
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_3.md — the same batch as first given to drone (withdrawn)
-->
# HANDOFF coordinator → tutorial: tutorial batch 3 from drone — pilots and radars, damage at sea, loading and range, rams and crushes

Dispatched at `fbda9ba9ad` on `coordinator`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-29`: *"there were several tutrial handoff given to drone who
never did them can you retarget those to tutorial lane?"* — drone never started this batch (first dispatched to it at `2f32f226d8`, `2026-12-27`; no started
commit, no work), and it is now on Living City S5. The rows and their ids are unchanged; only the lane moved.
⭐ The water-and-air side is nearly covered — these are its last uncovered capabilities, plus vehicle collisions. ⛔ R-4445: no FPV, bomber-drone or swarm work — every model
below checked free of them; a tool or filter refusing a step ⇒ record it, stop that part.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R79 **T89 Pilots and radars** (CE-13259) | a pilot's late warning or fixation changes who wins a duel; a helicopter dives under a radar's clutter floor; a SAM whose radar mast is hit loses its track | `ac-ir-hits-late · ac-stalemate-lapse · rs-transit-react · ad-radar-hit` | `tut-89-pilots-and-radars` |
| 2 | R80 **T90 Damage at sea** (CE-13260) | hits reach a boat's magazine and engine behind the plating; a rocket opens a hole that rifle fire then passes; a sailor under fire takes cover behind the deckhouse | `nv-cb90-magazine · nv-lcm-engine-hit · nv-lcm-he-hole · nv-deck-cover` | `tut-90-damage-at-sea` |
| 3 | R81 **T91 Loading, recovering and range** (CE-13261) | troops board a ship over a ramp at a quay and sail; a helicopter whose plan says return-to-base lands on its ship; a jet holds its leg altitude and flies past the map edge and back; a boat sent to unconnected water says so | `os-carrier-loads · nv-carrier-heli-plan-authored-return · ac-cruise-altitude · ac-map-edge · nav-unreachable` | `tut-91-loading-recovering-and-range` |
| 4 | R82 **T92 Rams and crushes** (CE-13262) | a ramming car stops at the truck it hits; a bulldozer shoves a car aside; a tank drives over a car; a heavy vehicle over a man kills him and spares the bystander | `vv-car-rams-truck · vv-dozer-pushes-car · vv-tank-crushes-car · ua-dozer-runover` | `tut-92-rams-and-crushes` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch .
