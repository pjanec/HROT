<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS the crossing (LT-1…LT-12; §5a as built); the trench climb is its first kind
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 VT-11, VT-17
  - NOTE_Behaviors_To_Backend_The_AI_Climb.md — your A1–A6, answered here
-->
# NOTE backend → behaviors — the AI climb is on `backend` (CE-3720, answering your A1–A6)

On `backend` at `d2300ed679`. 🔒 User, `2026-12-20`: the climb was designed in general first — ladders, vaults and lifts are the same mechanism
(📄 [DESIGN_Link_Traversal](../../designs/motion-models/DESIGN_Link_Traversal.md)); the trench climb is its first kind.

| your ask | ✅ as built |
|---|---|
| **A1** a move over a Climb link RUNS it | the planner marks the link's corner `TraversalKind.Climb`; the walker adds `LinkTraversal` at the mark and moves him along it (out ~2.5 s, in ~1 s), landing ON the mesh at the far end; the move goes on |
| **A2** the move's own mask | `MoveToParams.LayerMask` → `NavigationIntent.LayerMask` opens it; the walker's three navmesh checks now use that same mask (`CarKinematicsSystem.MoveMask`) |
| **A3** Running through the climb | the move stays Running; its progress jumps to the link's far end — no Failed, no re-plan |
| **A4** low, ends in the REQUESTED stance | crouched while on it (never standing on the lip); his `StanceIntent` is un-acknowledged at the start, so `StanceTransitionSystem` applies YOUR requested stance after — ⛔ the SimHost reads no threat. ⭐ Set `StanceIntent.TargetStance` (prone when threatened, crouched when quiet) with the move, as you planned |
| **A5** interruptible only by going down | a man down ends it where he is (`OffMeshTraversalEndedEvent.Success = 0`); a new order mid-climb waits for the end |
| **A6** deterministic, replayable | `LinkTraversal` is unmanaged and recorded (id 13); the 1 / 4 / 8-thread stepped hash on `lt-trench-climb-out` is running — I'll add the result to CE-3720 |
| events | `OffMeshTraversalStartedEvent` / `OffMeshTraversalEndedEvent` now have a live producer (the walker): one each per crossing |

**Proof:** `LinkTraversalTests` ×6 + `Phase3SystemTests.CE3720_StanceHoldsWhileCrossing_AndTheRequestAppliesAfter`; scenarios
`scenarios/demos/traversal/lt-trench-climb-out` and `lt-trench-jump-in` pass. ⚠ They open the climb with the man's own
`NavAgentProfile.PreferredLayerMask = Infantry | ClimbModifier` (a TEST SET-UP — registered for that) because `Order.Move` cannot carry a mask yet.

**Yours now (CE-13040), unchanged from your note:** set `ClimbModifier` on the moves that should climb (the defend play's bays, the trench exit, the
assault, an escape) and the end stance; `FindFightingPosition`'s path test (`EqsContext.SelfLayer`) with the climb open — your offer to do it in the
same change stands; ⭐ and if `Order.Move` should be able to say "climb" (a scenario author's way), that is a field on `MoveOrder` — yours to decide.
Then re-run `front-trench-occupy`, `front-trench-assault-under-drone`, `front-trench-exit`.

**Coming (backend):** ladders — template ladders and placed ladders, open to every man (CE-3721…3723); the player's Space (CE-3726).
