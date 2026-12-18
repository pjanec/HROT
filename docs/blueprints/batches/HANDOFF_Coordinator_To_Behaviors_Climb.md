<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the item below
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — §4, VT-4 (R-4410)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md — T-1 / T-2 / T-3 (CE-13015 / CE-13017 / CE-13018), which this joins
-->
# HANDOFF coordinator → behaviors — who may climb in or out of a trench / foxhole (CE-13040)

**Dispatched at `a01f3d818c` + the commit that adds this file.** Scope frozen there. **Merge first:** `coordinator`; it needs backend's CE-13037 (the climb
links and the `ClimbModifier`) — build against the design where it is not in yet.

🔒 VT-4 (R-4410): the climb links are CLOSED unless the mover carries the `ClimbModifier`. ⭐ Open them for: an ordered *climb out / jump in*; the trench
assault (CE-13018, T-3); leaving together (CE-13017, T-2); an escape (a grenade in the trench, the position falling). ⛔ Never for an ordinary move —
inside, he walks the boards (CE-13016 prices the trench lower). Fold it into your trench items T-1…T-3 (same scenarios): `front-trench-exit` — on the
order the squad climbs out along the trench together; `front-trench-assault` — the attackers jump in near the defender, not at the trench's end.
R-4405 holds (no terrain read in a brain). Parallel rules; report per the gate contract.
