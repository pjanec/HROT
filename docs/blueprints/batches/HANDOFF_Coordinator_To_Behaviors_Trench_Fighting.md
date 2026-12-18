<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — THE design (R-4412…R-4415): §4 TrenchClear, §5 TrenchDefend, §9 the corner format and the drill, §10 link-up, §11 the review's corrections, §12 the stages
  - docs/designs/group-maneuvers/DESIGN_Building_Clearing.md — the room drill whose grenade law TrenchClear reuses; ClearRoom for bunkers
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md — T-1 / T-2 / T-3 (CE-13015 / CE-13017 / CE-13018) and CE-13040, the precursors
-->
# HANDOFF coordinator → behaviors — trench fighting: TrenchClear, TrenchDefend, the link-up, the jammer, bunkers (6 items)

**Dispatched at `c8c7a4be5b` + the commit that adds this file** (coordinator). Scope frozen there; later documents FYI; stop an invalidated item, never the
batch (R-106). **Merge first:** `coordinator` and `backend` (Stage 1 — CE-13042, CE-13043 — is what you build on; build against the design until it lands).

🔒 Basis: [DESIGN_Trench_Fighting](../../designs/modern-front/DESIGN_Trench_Fighting.md), every decision approved (R-4412…R-4415). ⭐ The behaviours' states are the design's §4 / §5 diagrams with §11's
corrections (role succession, the rear guard's hold / recall / fall back, a two-man team valid, TrenchDefend for trench LINES). ⛔ R-4405: the corners
come from EQS, never the terrain. ⭐ Your precursors first: CE-3586 (the foxhole man fires again), T-1 / T-2 (CE-13015, CE-13017), CE-13040 (who may climb).

| # | item | stage | scenario rows |
|---|---|---|---|
| **H-1** | **CE-13049** — TrenchClear | 2 | `front-trench-clear`: the file on the boards · a grenade round each corner BEFORE the first man passes it · no friend in its radius · the branch grenaded before the file passes · a rear guard left at the junction |
| **H-2** | **CE-13050** — TrenchDefend (WatchCorner) | 2 | `front-trench-defend`: defenders stay on the boards · each aims at the nearest corner on the threatened side · a man at a corner is grenaded · the next section moves along the trench to help |
| **H-3** | **CE-13052** — CHALLENGE / ANSWER calls; the corner rule by knowledge | 2 | inside `front-trench-linkup` |
| **H-4** | **CE-13051** — the platoon's ClearTrench play: branches, limits, link-up | 2 | `front-trench-linkup`: neither squad throws or fires past its limit · the first holds · they join after the challenge · no friend hurt (strict) · the trench cleared end to end |
| **H-5** | **CE-13053** — UseJammer | 3 | `front-jammer-burst`: a diving radio FPV loses its link and falls short · off within ~20 s of the last drone · no fix |
| **H-6** | **CE-13054** — the bunker handover to ClearRoom | 3 | inside `front-trench-clear` (a bunker on a leg) |

⚠ Order H-1 → H-6 after your precursors; the drone-war queue (CE-13028…13034) can interleave — your call, say it in the report.
⚠ Parallel rules on every new behaviour (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; stepped-hash on one scenario); judge by realism (R-3130). Report per the
gate contract (rule 8); fold the as-built into the design.
