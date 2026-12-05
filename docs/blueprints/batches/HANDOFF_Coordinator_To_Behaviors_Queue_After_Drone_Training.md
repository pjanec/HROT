<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: §1 the queue
stale-below: none
related-designs:
  - ../designs/malfunctions/DESIGN_Malfunctions.md — owns the malfunction registry H-1 builds on
  - ../designs/weapons/DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — the draft H-1 turns into a design
  - ../designs/air-attack/DESIGN_Radar_SAM.md — RS-6, owns H-2's need
-->
# Behaviors — the QUEUE after the drone training

**Dispatched at `6cda92bd82`. Scope FROZEN there; later documents are FYI only.**
⛔ **Start ONLY after [HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md](HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md) is reported done.** Merge `coordinator` first and name the sha in the started note.

## 1. The queue

| # | ids | what | done when |
|---|---|---|---|
| H-0 | [CE-2522](../Blueprint_Issues_Tracker.md) (mode A: pick a scenario drone at check-in) | write the behaviors → backend handoff you planned (drone course §9.2c ⑥) | the handoff is pushed; backend picks it up as its G-6 |
| H-1 | [CE-4644](../Blueprint_Issues_Tracker.md) (weapon stoppages and the immediate-action drill) | ⭐⭐ **DESIGN FIRST**: turn the draft into `docs/designs/weapons/DESIGN_Weapon_Malfunctions.md` — INVENTORY (graph + grep), classDiagram, sequenceDiagram, module diagram, the feature-test scenarios with their `expect` rows. ⭐ lean: a stoppage is a **malfunction kind on the existing registry** (`rifle.stoppage`), never a second mechanism; the drill is the trainee's action that clears it. ⛔ **STOP after the design** — the user approves it before any build | the design is pushed, `design-digest.py --check` clean, and the reply names the sub-questions for the user with a lean each |
| H-2 | [CE-4619](../Blueprint_Issues_Tracker.md) (aircraft in transit and drones ignore missile/radar warnings) | design + build the evasion for `AirPlatformMove` and the drone profiles (RS-6) — reuse the attack profiles' `MissileWarning` reaction, never a second one | a scenario: a UH-60 on a move and a recon drone near `sam-site` react to the warning; parallel checks + `stepped-hash.py --threads 1,4,8` |

H-2 does not wait on H-1's approval — do it while the user reads the H-1 design.

## 2. Gates
The gate report contract (CLAUDE.md rule 8); the parallel machine checks on every new behaviour; fold the as-built into the designs.
