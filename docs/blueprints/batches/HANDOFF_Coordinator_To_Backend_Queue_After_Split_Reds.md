<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: §1 the queue
stale-below: none
related-designs:
  - ../designs/training/DESIGN_Marksmanship_Training.md — owns M-7…M-11 (G-4)
  - ../designs/devices/DESIGN_Simulated_Devices.md — owns dv-lock-lost (G-1)
-->
# Backend — the QUEUE after the split reds

**Dispatched at `6cda92bd82`. Scope FROZEN there; later documents are FYI only.**
⛔ **Start ONLY after [HANDOFF_Coordinator_To_Backend_Split_Reds.md](HANDOFF_Coordinator_To_Backend_Split_Reds.md) is reported done** (its report pushed). Merge `coordinator` first and name the sha in the started note.

## 1. The queue — in this order (R-106: a blocked item stops, the queue does not)

| # | ids | what | done when |
|---|---|---|---|
| G-1 | [CE-3548](../Blueprint_Issues_Tracker.md) (ten editor scenarios red at base) · [CE-3508](../Blueprint_Issues_Tracker.md) (`dv-lock-lost`: the Spike never reports no-lock behind cover) | root-cause first — ⭐ lean: look for ONE shared cause across the ten before fixing per scenario (they fail identically at base) | each scenario passes `scripts/scenario-regression.sh <name>`, or its row states the measured cause and the owning lane |
| G-2 | [CE-6512](../Blueprint_Issues_Tracker.md) (between two courses the self-trainee is not reset) | ⭐ lean (the row's): a deploy-server **"reset at a spawn point"** verb — position, stance, the course's `loadout` — that the flow calls in Stopping | a rail on the verb + a two-course scenario whose second course starts at the lane with the course's loadout |
| G-3 | [CE-3520](../Blueprint_Issues_Tracker.md) (a figure record's `Range` ~0.15 m short on a miss) · [CE-3522](../Blueprint_Issues_Tracker.md) (windowed marksmanship scenarios load-sensitive) | the range fix; for 3522 wait on state, never on wall time (the E-3 / F-5 anchors) | `mk-engage-record` exact; the windowed scenarios pass under the shard load that failed them |
| G-4 | [CE-4810](../Blueprint_Issues_Tracker.md) (LATER marksmanship: movers, shoot/no-shoot, stress, wind — M-7…M-11) | build per [marksmanship §2.3](../../designs/training/DESIGN_Marksmanship_Training.md); its scenarios are listed in the row | every scenario in the row passes; the design folds the as-built |
| G-5 | [CE-6016](../Blueprint_Issues_Tracker.md) (drone battery and armour have no scenario knob) | ⭐ lean (the row's): ONE recorded unmanaged override component; R-4018 (a scenario names no TKB) holds | a scenario sets a short endurance and the drone lands / falls on time |
| G-6 | [CE-2522](../Blueprint_Issues_Tracker.md) (mode A: pick a scenario drone at check-in) | ⚠ **only if behaviors' handoff for it has landed** — follow THAT handoff | per that handoff |

⛔ **Not in the queue:** [CE-3547](../Blueprint_Issues_Tracker.md) (a node re-lives the sim time the pause event travelled) — a time-protocol decision the user has not made yet. A later NOTE will carry it.

## 2. Gates
The gate report contract (CLAUDE.md rule 8). Every red named pre-existing against a base sha. Parallel checks on any behaviour-side change. Fold the as-built into the owning designs.
