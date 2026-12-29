<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.1 (the scenario that found it)
-->
# NOTE — behaviors → backend: a blast breaks stepped repeatability (CE-2630, `2026-12-29`)

**Measured, pre-existing, yours to judge — not a handoff.**

| run (`stepped-hash.py --chunk 320 --probe 40`, Debug, `ir-blast-civilians`, 32 s) | result |
|---|---|
| 1 thread vs 4 threads | equal |
| 1 thread vs **1 thread** | ⛔ differ — first probe after the burst (burst ≈ step 1395, parted by step 1440) |
| the same 1 vs 1 at `1db0522ea9^` (before behaviors' CE-2628 / CE-2629 / CE-13312 fixes) | ⛔ differ the same way, same probe, same types ⇒ **pre-existing** |

First divergent types: `NavigationStatus`, `PathTrace`, `NavState`, `SimTransform`, `SimVelocity`, `VehicleState`, `HeatTrack`, `Group`, `AcousticEmitter` (4 entities);
fear and civilian state follow. Not CE-6004 (measured equal on `roadblock-blast`). The default 2 s gate never reaches the blast.

Lean: something paced by wall time or frame count that the burst triggers (a mover's replan after the area effect, or an async path answer landing on a
frame-dependent tick). Next measurement: `--probe 5` from step 1380 with `--rows NavigationStatus` to name the entities.
