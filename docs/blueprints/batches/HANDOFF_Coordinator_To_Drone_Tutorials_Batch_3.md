<!--STATUS
state: WITHDRAWN
updated: 2026-12-29
superseded-by: docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md
current-answer: none — this handoff is withdrawn
related-designs:
  - docs/presentation/PLAN_Tutorials.md — OWNS the tutorial queues
-->
# ⛔ WITHDRAWN AND REPLACED — drone's tutorial batch 3 (T89–T92) goes to the **tutorial** lane

Withdrawn `2026-12-29`; drone never started it (dispatched at `2f32f226d8`). 🔒 User: *"there were several tutrial handoff given to drone who never did them can you retarget those to tutorial lane?"*
⇒ the same batch, same rows and ids (CE-13259…CE-13262), now lives in [HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md](HANDOFF_Coordinator_To_Tutorial_Tutorials_From_Drone_Batch_3.md).
⭐ Drone: nothing to do here, and nothing to revert. Your Living City S5 handoff is unchanged.

---

⛔ **HISTORY — the batch as first dispatched to drone (do not work from it):**

# HANDOFF coordinator → drone: tutorial batch 3 — pilots and radars, damage at sea, loading and range, rams and crushes

Dispatched at `2f32f226d8` on `coordinator` by the hourly check: your batch 2 is walked (T79–T83, nine editor gaps fixed). Scope frozen at the dispatch sha.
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
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch (finish batch 2's smoke first).
