<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — §9 this dispatch (R-4406); §8 MF-1
  - docs/designs/modern-front/DESIGN_Fighting_Position.md — backend's B-3: the trench IS the fighting position; FightingPositionOccupant; FindFightingPosition (EQS)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — OWNS the defend play (DA-51 / DA-52) that CE-13015 extends
  - docs/RESEARCH_Modern_Battlefield.md — the 7-person section's trench drill (CE-13018)
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — H-1…H-3, which come FIRST
  - HANDOFF_Coordinator_To_Backend_Modern_Front_Trench_Route.md — the route half (CE-13016)
-->
# HANDOFF coordinator → behaviors — the modern front: trenches for soldiers (3 items + 1 later)

**Dispatched at `ff4da04047` + the commit that adds this file** (coordinator). Scope is frozen there; later documents are FYI only. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.
⭐ **Queue it AFTER your MF-1 handoff** (H-1 return fire, H-3 stay down, H-2 low in the hole) — these items build on them.

🔒 User, `2026-12-17` (R-4406): *"shouldn't we consider the ditches the same? How can a soldier enter the ditch during the attack? How can it get out of
it later? Do we support ditches for soldiers? Not just as an obstacle for the tanks?"* · *"yes, file it and send to the lanes"*.
⛔⛔ **R-4405 holds**: the brain never reads the terrain — the trench reaches you as `FightingPositionOccupant` (replicated) and `FindFightingPosition`
(EQS on SimHost), both built by backend's B-3 and proven across processes.

⭐ The feature scenarios exist and are red (`scenarios/demos/modern-front/`, one zig-zag trench on city-battle, T4's two squads). DONE = its rows pass
(`scripts/scenario-regression.sh <name>`) — in the editor tier AND the cluster tier (R-4405).

| # | item | done when |
|---|---|---|
| **T-1** | **CE-13015 — a squad ordered to Defend a trench takes it up.** The defend play (DA-51 / DA-52, the platoon's spread R-4399) asks `FindFightingPosition` near its point and sends each man to a free bay; a man in a bay faces his bay's lip (`LipFacing`) within the squad's sector | `front-trench-occupy` 3/3 · `front-trench-exit` row (1) |
| **T-2** | **CE-13017 — in a trench a man moves crouched, and the squad leaves it together.** Moving along a trench (`FightingPositionOccupant` present, or the route's ground below the bank) he crouches below the lip; on the move order the squad climbs out as one act (the bound's own timing), never each man walking off | `front-trench-move` row (3) · `front-trench-exit` rows (2)–(4) |
| **T-3** | ⏭ **CE-13018 — the trench assault drill** (MF-6, later): cover the entry, grenade, enter, clear bay by bay, hold facing the other way (the research's 7-person section). ⛔ Not this batch — the scenario `front-trench-assault` is written so it stays red until then | — |

⭐ `front-trench-move` row (2) (keep to the trench, never in the open between its bays) is **backend's CE-13016** (the route) — not yours; row (3) is.
⚠ Parallel rules (CLAUDE.md): each behaviour's rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; `python3 scripts/stepped-hash.py --threads 1,4,8` on
`front-trench-occupy`.
⚠ **Regression to name in the report:** the defend play's own scenarios (the tutorials T4 / T4b, `scenarios/demos/platoons-and-vehicles/`, the urban
fight suite) — judged by R-3130.
⚠ Report per the gate contract (rule 8); ids from your block.
