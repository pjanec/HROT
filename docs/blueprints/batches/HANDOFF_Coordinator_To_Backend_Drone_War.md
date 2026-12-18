<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — THE design (R-4408, R-4409); every item cites its section
  - docs/RESEARCH_Modern_Battlefield.md — the evidence the design rests on (independent review: IDEA_Drones_Hide_Spot_Fire.md §8)
  - docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md — §8d SupportCommand, the path CE-13023 extends
  - docs/DESIGN_Sensors_And_Doctrine.md — §5.7, the delay CE-13025 extends
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md · docs/designs/sensor-view/DESIGN_Sensor_View.md §5g — CE-13026
-->
# HANDOFF coordinator → backend — the drone war: the kill chain, the drone kinds, concealment, thermal, the drone team post (5 items)

**Dispatched at `f6c194ef1f` + the commit that adds this file** (coordinator). Scope frozen there; later documents are FYI. A later document that
invalidates an item ⇒ stop that item, report it — never the batch (R-106). **Merge first:** `coordinator`. ⚠ Finish CE-13020 (the dugout,
[the reconcile note](NOTE_Coordinator_To_Backend_Dugout_Reconcile.md)) and C-2 (the netted road) first — this queue comes after them.

🔒 Basis: [DESIGN_Drone_War_Behaviours](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — DW-1…DW-8 approved (R-4408, *"Agreed."*), DW-9…DW-12 approved as one entity (R-4409, *"The one
block drone team post is approved. It should be one entity."*). The design carries the module, class, state and sequence diagrams; ⭐ step 1 of
each item: its feature scenario with the rows below, red; then build; fold the as-built into the design (obligation ⑤).
⛔ R-4405: a brain learns nothing from the terrain — perception computes, the brain gets a replicated contact.

| # | item | the design | feature scenario — rows upfront |
|---|---|---|---|
| **B-1** | **CE-13027 — the drone team post** (one static entity) | §12.1 | `front-team-post`: the post launches its drones; they fly inside its range; a drone sent beyond it loses the link · destroyed ⇒ its drones in the air go to failsafe |
| **B-2** | **CE-13023 — the kill chain** (SupportCommand → the drone team, the strike delay) | §7, DW-2 | `front-seen-then-struck`: a man recognised in the open is struck within the delay band · a man who hides within the delay is not |
| **B-3** | **CE-13024 — the drone kinds differ** (size the IG reads, speed, height, sound, cameras; the bomber's thermal camera) | §9.3, DW-6 | the rails on the three types' values; `front-cloak-vs-bomber` needs the thermal camera |
| **B-4** | **CE-13025 — the concealment factor** | §9.1, DW-8 | `front-still-vs-recon`: three camouflaged men under a recon orbit — the walker recognised first, the still man not before the linger budget, the mover soon after he moves |
| **B-5** | **CE-13026 — thermal: the face and the cloak** | §9.2, DW-7 | `front-cloak-vs-bomber` (night): the uncloaked still man is found, the cloaked one not · the cloaked man fires ⇒ found |

⭐ Order: **B-1 → B-2 → B-3 → B-4 → B-5** (the post and the chain give the drones something to hunt and a reason; the rest refines who is seen).
⚠ Behavior rows in these scenarios that need behaviors' items (the recon drone's LINGER, the FPV hunt) may stay red — say which, never bend them.
⚠ Parallel rules: rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; `stepped-hash.py --threads 1,4,8` on one scenario.
⚠ Regression to name: `front-foxhole-vs-fpv`, `front-fibre-vs-jammer`, `ua-drone-shelter`, the tutorials (`tut-*`), the air scenarios.
⚠ Report per the gate contract (rule 8); every new pick / setting's editor path named (the M-series tutorials need it).
