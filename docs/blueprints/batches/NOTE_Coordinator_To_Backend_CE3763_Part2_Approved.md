<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5o (CE-3763 ② — fold the as-built there)
  - ../../DESIGN_Parallel_Simulation.md — §18.5–§18.8 the per-entity phase rules the leans follow
-->
# NOTE coordinator → backend: CE-3763 ② — all four leans APPROVED (R-4446)

🔒 User, `2026-12-26`: *"Approved"* — on your [DECISIONS_Backend](DECISIONS_Backend.md) entry *CE-3763 ② — a man leaving a moving frame keeps its speed*.
Copy it into the entry as `DECIDED 2026-12-26 (user): all four leans` when you next touch it, and build it after (or before) K-9 / K-10 — your order.

| # | approved |
|---|---|
| ① | the frame's speed from **`FramePose.Velocity`**, filled in `FramePoses.Fill` from the frame's `SimVelocity` (the snapshot the step already uses — no undeclared cross-entity read) |
| ② | a new unmanaged **`FrameMomentum { Velocity, Until }`** (`[DataPolicy(NoScenario)]`), ADDED WITH ITS VALUE through the batch's command buffer when the mark comes off a frame moving > 0.5 m/s |
| ③ | applied in the person step to `pos2D` BEFORE his ground is resolved, fading linearly to 0 over 1 s; cut where `TerrainWorld.SegmentBlocked` (waist height) stops it; a manual man keeps `ManualMotion.KeepOnNavmesh`'s rule |
| ④ | above ~3 m/s he lands **knocked down** — a follow-up (`BatchContext.Later`) on the ordinary knock-down event |

Gates as your entry names them: the MOVING-PLATFORMS and BOAT-BOARDING groups (`scripts/scenario-regression.sh --group MOVING-PLATFORMS BOAT-BOARDING`), the new rails under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` + `HROT_WORLD_GUARD=1`, `stepped-hash.py --threads 1,4,8` on one scenario that leaves a moving frame, `--smoke` once.
