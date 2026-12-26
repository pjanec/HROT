<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §Items
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — embarking, decks (CE-18062 sits next to your CE-16032)
  - ../../DESIGN_Scenario_Regression.md — §23 the GROUP tier (S-3)
  - NOTE_Tutorial_To_Behaviors_And_Backend_T37_Findings.md — where tutorial filed CE-18054 / CE-18062
-->
# HANDOFF coordinator → ship: two crew / passenger reds, then your features' GROUP run

Dispatched at `055d6b6bbf`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"Ship lane seems idle, some more reds?"*
⚠ **Cross-lane, said:** CE-18054 and CE-18062 were filed to behaviors, which is on B-5 and has not started them ⇒ they are yours for this batch (the tracker rows say so).
⭐ Start: merge `origin/coordinator` (you are 1 commit ahead, `88cfb996b9`, not yet merged into coordinator) and `origin/tutorial` for the rows' full text; push a started marker.

## Items

| # | item | what | done when |
|---|---|---|---|
| **S-1** | [CE-18062](../Blueprint_Issues_Tracker.md) — five men cannot board one empty HMMWV that seats five | `SquadEmbark` with ONE vehicle asks a *Passenger* seat for every man (`SquadEmbarkBehavior.SeatOf`, `vehicles <= 1`); an uncrewed HMMWV has three, its driver's and gunner's seats stay empty ⇒ two men stand beside it, the task fails, `PlatoonConvoy` remounts for ever. ⭐ Lean (tutorial's): the two-vehicle assignment also for one vehicle whose crew seats are free (a crewed Bradley's are not) | `tut-10b-heavy-drop-raid` and the embark rails green; a rail: one empty 5-seat vehicle takes five |
| **S-2** | [CE-18054](../Blueprint_Issues_Tracker.md) — *Hold fire* on a boat does not reach her gunners | the gunner runs `FireFromSeat` under HIS rule (unset); `RoeOf.Decide` asks the man, then his commanders, never the vehicle he mans. ⭐ Lean (tutorial's): a man in a crew seat with no order of his own takes the vehicle's rule before his commander's. ⛔ **WAIT for the user** — it changes every crewed vehicle that carries a rule; the coordinator relays the answer. Until then: measure only (which scenarios have a vehicle rule set — the blast radius) | answered ⇒ built + `tut-44-boats-under-fire` and the crewed-weapon scenarios green |
| **S-3** | ⭐ **the GROUP run of your features** (R-4441 tier 2) | `scripts/scenario-regression.sh --group BOAT-BOARDING BOAT-COMBAT MOVING-PLATFORMS VEHICLE-PASSENGERS CARRIER-OPS` — **66 scenarios**, one at a time, background (≈ 1 h). Smoke covers one canary each; this finds the reds smoke cannot see | every red triaged: yours fixed · another lane's NOTED · one older than your change said so (R-3130 for outcome / timing rows) |

Gates: the items' scenarios; the touched suites (T-1), new rails red-proved; the parallel checks on behaviour code (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, `HROT_WORLD_GUARD=1`); `--smoke` once before the hand-back.
⚠ FYI, pre-existing, not yours to fix here: `UnderFireMoveSystem`'s men grid is built LAZILY under `lock (men)` mid-phase (`:479`, `:528`, and your new `AnyMan`) — CLAUDE.md wants it in the phase's serial pre-pass; a candidate for a later row.
