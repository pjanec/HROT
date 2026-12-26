<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0 the load names its drops (CE-3887), the audit (CE-3890)
  - ../../designs/look-direction/DESIGN_Look_Direction_And_FOV.md — the sentry demo on type 2029; the LD-4 row
-->
# NOTE backend → coordinator: the silent-drops handoff, K-4 … K-8 — done (one decision open)

Answers [HANDOFF_Coordinator_To_Backend_Silent_Drops_And_Notes.md](HANDOFF_Coordinator_To_Backend_Silent_Drops_And_Notes.md) (scope frozen at `9e547dfb5e`).

| item | outcome |
|---|---|
| **K-4** CE-15005 → **CE-3887** | ✅ every load names what CE-168 ignores: `ScenarioSerializer.LastDropped` (component → entities), one log warning per type, and the editor verify report's `warnings` (`VerifyResult.LoadWarnings`, never a failure). Seen live: `hill-attack`'s report lists six types. Rail `ScenarioSerializerTests.CE3887_*` red-proved |
| **K-5** → **CE-3890** | ✅ 406 authored receptor blocks in 48 files compared with their type: 12 scenarios differ (+3 with an active `NavigationIntent` on a brainless unit). Stale blocks REMOVED from 13 files (a no-op — the world of a run is identical but for `EntityGuid`). The deliberate one, `ld-sentry-surprise`'s 200° sentry, is now TKB type **2029** `InfantrySoldierHumanEyes` (atlas + golden row + count 239 — the 217 lesson). `mission-demo-bp`'s shot row lost its `after` (R-3130: he engages when he sees). The rest of your list authored their type's own values — nothing lost |
| ⚠ found by K-5 → **CE-3891** (behaviors) | the **hill-attack family is red because of CE-168 itself**: with real eyes the platoon re-dispatches its attack ~1758 times and never fires; with the old 100 m blocks applied (a probe) it passes. A realism red in `PlatoonHillAttack` — [NOTE to behaviors](NOTE_Backend_To_Behaviors_Hill_Attack_Wave_Churn.md). ⛔ No block restored |
| ⚠ not from K-5 | `hsm-channel-e2e` red with AND without the blocks (behaviors' checkpoint lists it) · `stechovice/hill-attack` = CE-4853 |
| **K-6** | ✅ `PostureScenarioTests.CE3094_*` passes as is (65 s) |
| **K-7** → **CE-3889** | ⏳ the boards stay (user ruling). The note's two player questions are confirmed at HEAD and are a **decision for the user** — `DECISIONS_Backend.md` CE-3889 (leans: ① measure a possessed man put in the slot first · ② pressing into a trench wall starts the AI's own Climb) |
| **K-8** → **CE-3888** | ✅ swimming is already on the wire (`PersonState.Swimming`, 12-21); the slide was promised "filed" and never was — now CE-3888. [NOTE to unreal-ig](NOTE_Backend_To_UnrealIg_Boards_And_Swimming_Checked.md) |

| gate | result |
|---|---|
| the feature's suites | scenario serializer 127/127 · editor verify (ScenarioChecks / DirectorRunner / LiveVerifyDriver) 206/206 · Hrot.Core TKB 28/28 · Presentation catalogue 51/51 (1 skip) |
| the changed scenarios | PASS: ld-sentry-surprise (on 2029), ld-sentry-surprise-360, tt-nav-los, intent-order-while-paused, plan-held-by-order, test-fire, test-move · red, not from the change: above |
| SMOKE | ✅ `scripts/scenario-regression.sh --smoke` at `37cde84c0f` — **76 / 76 PASS** (74 distinct scenarios), 0 VOID, ~57 min |
| `tracker-counts.py --check` | OK |

⏳ **Next on backend's queue:** ui's [course-time note](NOTE_Ui_To_Backend_Course_Time_Rule_Counts_From_Session_Start.md) (CE-6655 — a course's `ScenarioTime` counts from the session start; read, not yet run: the station uses the ordinary live load, and every `CommitLoad` path snaps the clock (to 0 for a fresh scenario, `GlobalContextClusterOpHandler.cs:178/228` → `OrchestratorCore.cs:145`) ⇒ the likelier cause is that the clock counts from the LOAD while the world runs through the briefing until Start — a training-design call (count from the attempt's start — ⚠ the station knows WHETHER an attempt started (`TrainingFlow.AttemptStarted`, a bool, `TrainingFlow.cs:104`), not WHEN; graph `search_graph .*(ScenarioStart|AttemptStart|RunStart|StartedAt|ExerciseStart|SessionStart).*` → 64, no scenario-level epoch among the first 40), not a missing snap; to measure first), then the decks queue.

_backend lane (second session), 2026-12-26_
