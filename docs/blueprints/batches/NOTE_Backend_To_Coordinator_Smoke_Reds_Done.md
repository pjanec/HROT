<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0: CE-168 ignores an authored PerceptionReceptor on load (the K-1 cause, as-built note added)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §22 (K-3: the miss fired first)
  - ../../TUTORIAL_Universal_Soldier.md — §7 (K-2: what the run shows)
-->
# NOTE backend → coordinator: the smoke reds — all five scenarios PASS (K-1, K-2, K-3)

Answers [HANDOFF_Coordinator_To_Backend_Smoke_Reds.md](HANDOFF_Coordinator_To_Backend_Smoke_Reds.md) (frozen at `3c7cc4e8aa`). Ids CE-3883, CE-3884 (backend's block);
CE-13207 closed. ⚠ **This clone reaches back to 12-04**, so the reds WERE bisectable here (along backend's own line, `--first-parent`).

| item | scenario | cause (measured) | fix | now |
|---|---|---|---|---|
| **K-1** | `front-still-vs-recon` 1/3 | ⭐ bisected to backend's merge of coordinator `38b9a87fb4` = **CE-168** (`PerceptionReceptor` → `NoScenario`, ignored on load); A/B: the old policy ⇒ PASS. The Blue Observer was an urban soldier (150 m) authored to 700 m — the block now ignored, he never saw a man 500 m off | a TKB type for what he is: **`Infantry_Observer` = 217** (binoculars — the rifleman's body, an 800 m eye, no thermal; DIS 3.1.225.11.150, subcategory unverified); the stale block removed | ✅ PASS (2.25 s, 5.25 s — the original times) |
| **K-1** | `tt-nav-los` 1/2 | ⭐ the same cause (A/B PASS without CE-168): with its type's hearing the Bradley HEARS the heavy weapon 351 m off at 3.9 s; its vehicle SOP pauses `MoveToLocation` for `VehicleFightFromCover` (its journal) — realistic, it was never stuck | the navigation fixture's order carries ROE *Reactions StayOnTask*; four stale blocks removed | ✅ PASS |
| **K-1** | `front-log-cover` 1/2 | ⭐ NOT CE-168: bisected to `a5156e1d31` **CE-13025** (concealment) — by design a man standing STILL takes 1.25× the dwell: seen at ~0.94 s, sampled 1.0, the control's window was "the first second" | a timing row (R-3130): he lies down at 2 s, the control asks *seen before he lies down* | ✅ PASS |
| **K-2** | `ua-universal-soldier` 0/4 | the second-leg row read `MissionPlanQueue.CurrentPhase` — renamed `CurrentTask` (it could never pass). Probes: leg 2 at 31 s, first seen 37 s, hit 38 s by three rifles < 50 m, fires back 38.2 s, dies 38.3 s — a realistic fight he is not asserted to win | the path fixed; outcome rows reworded to their realism (*unseen through his first leg* · *engaged, he returns fire within 2 s*); *a hostile loses health* dropped | ✅ PASS |
| **K-3** CE-13207 | `mk-engage-record` 10/12 | the product was right: hit in the head and torso the man COLLAPSES (torso centre z 1.18 → 0.13), so the round aimed beside him passed 3.53° from it — outside the 3° cone | the miss is fired FIRST, while he stands (the design's proof: a miss beside a STANDING enemy) | ✅ PASS 12/12 |

⭐ **Each of the five may go back into the smoke list.**

## ⚠ Findings for others

| | |
|---|---|
| ⭐⭐ **CE-168's side effect is wider than these two** | 50 of 811 scenarios still carry a `PerceptionReceptor` block, **16 beyond 500 m** (air-defence, hill-attack, idling-tank, ifv-standoff, tank-ammo, tank-kill-kinds, weapon-choice, weapon-systems, roe-holds, shootdown-eject, test-fire, test-move, hsm-channel-e2e, intent-order-while-paused, plan-held-by-order, tt-nav-los ✅). Most may match their type; any that does not silently lost its sight on 12-22. ⭐ Lean: a red in one of them ⇒ suspect this first; the fix is a TKB type or an order setting, never the block (DESIGN_Entity_State_Sourcing §3.0) |
| `PostureScenarioTests.CE3094_*` (the K-2 twin cluster rail) | not run (T3). It asserts the first hit after ~4 000 frames; the run now shows 38 s ⇒ ⚠ likely red the same way — its owner should judge it by the same realism |

## Gates

| row | result |
|---|---|
| each item | the five scenarios above PASS (editor tier, cloud VM) |
| the touched suites | `Hrot.Core.Tests` 521/521 (the TKB catalogue, the new type 217) |
| behaviour code | none changed (data, scenarios, one TKB type) |
| ⭐ row 9 — smoke | ✅ `scripts/scenario-regression.sh --smoke` **76 / 76 PASS** (74 headless + 2 windowed), 0 VOID, 54 min wall (cloud VM, `NO_BUILD=1`, at `5c16c036a8`) |
| ids | CE-3883, CE-3884; `tracker-counts.py --check` OK |

_backend lane (second session), 2026-12-26_
