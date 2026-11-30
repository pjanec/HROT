<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — YOUR design (CE-1994); §8 (coordinator, user-approved, R-4305) adds where test input enters and the rows TI-1…TI-5
  - docs/DESIGN_Scenario_Regression.md — the scripted station and the checks grammar (TI-4 adds the ui: do-row there)
supersedes: NOTE_Coordinator_To_UI_Simulated_Input_And_Scripted_Station.md (sent before the user's discussion; its point ⑤ is withdrawn)
-->
# HANDOFF coordinator → ui: simulated user input — build it (TI-2…TI-5)

Dispatched at `<see the commit that adds this file>` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that INVALIDATES an item ⇒ stop that item and report it.

🔒 **User, `2026-11-30`:** *"my goal was to allow testing stuff the tests were not able to catch, like the device HUD buttons not-responding to clicks, and to make it possible to test the bugs by replicating user inputs … deterministic regression is not same as user bug report hunting."* · *"yes go ahead writing the design on the testable player input (you can amend the one the ui lane prepared to avoid duplicating anything), write handoff to ui about whatever it should do"*

## What was decided (R-4305, `DESIGN_Simulated_User_Input.md` §8)

| | |
|---|---|
| ✅ your design, §1–§7 with R-1…R-13 and the user's §7 rulings | **approved as written** — build it |
| ⭐ the scripted station stays a SEMANTIC, headless input (it does NOT become raw clicks) | the deterministic suite needs layout-free input; ⛔ my earlier note's point ⑤ (unify the two stations) is withdrawn |
| ⭐ coordinator moves scripted / fake-replica input into the presentation world A (TI-1, CE-4778) | measured: on S it was blind to CE-1993 (8/8 green with the bug), on A 7/8 red; deterministic; one tick later. ⛔ Not yours — but it changes 17 dv goldens when it lands; merge `coordinator` before re-recording any device golden |
| ⭐ below `DevicePanelClick` there is ONE path for every source | your `/ui/hud/click` clicks the element's CENTRE through `InjectedInput` (your R-2) — ⛔ never a direct `DevicePanelClick` call from HTTP |

## Your rows

| row | what | done when |
|---|---|---|
| **TI-2** (your CE-1994) | layers ①② + §7.1 + §7.2, exactly as §2/§6/§7 | your rails U-R1…U-R4 as §5 lists them; ⭐ U-R3 red-proved by reverting CE-1993's registration (`HrotSharedComponentRegistry.cs:240`); the R-4 direct-read rail green; a 0-B steady frame for `InjectedInput` (hot-path rule) |
| **TI-3** | **input record / replay** through `InjectedInput` (it is the one place that sees hardware AND injected events): `POST /ui/input/record {start\|stop}` → a file; `POST /ui/input/replay {file}` queues it back frame by frame | ⭐ design it first in §8 (a class + sequence diagram, the file format); ⚠ best effort — it reproduces the INPUT, not a real-time run's outcome; say so in `/help`. A rail: record N frames of injected events, replay, the applied log is identical |
| **TI-4** | **`ui:` do-row** in `checks.json` — `{"do":"ui","hud":"POWER"}` · `{"do":"ui","key":"B"}` · `{"do":"ui","imgui":"Properties/Apply"}`, calling your `UiInputService`; a scenario with one carries `"windowed": true` and runs in the windowed (xvfb) verify run; headless ⇒ the row REFUSES with a reason (never a silent skip) | cross-lane edit of `DESIGN_Scenario_Regression.md` §3 (the grammar) — allowed, say it in the commit; a `ScenarioChecksTests` rail for the parse and the headless refusal |
| **TI-5** | `dv-hud-click` — possess Observer, `ui: hud POWER`, expect the designator ON (`checks.json` expect rows + golden) | ⭐ `scripts/scenario-regression.sh dv-hud-click` passes in the windowed run; red with CE-1993's registration reverted |

Order: TI-2 → TI-4 → TI-5 → TI-3 (the regression that would have caught CE-1993 lands before the bug-hunting layer).

## Rules that bind it

- Allocate the new tracker ids for TI-3/TI-4/TI-5 from YOUR block; state them in your report.
- Hot path: `InjectedInput.BeginFrame` runs every frame ⇒ no allocation, no LINQ (`GC.GetAllocatedBytesForCurrentThread` rail).
- Display-only rails skip without a display ⇒ run frame rails under `xvfb-run -a` and report counts, never a skip as a pass.
- Fold the as-built into §2/§8 of the design before the batch closes; the diagrams stay in the design, not in your report.
- Gates per rule 8: one row per gate (command, counts, delta, `--no-build` column), reds proven pre-existing at a named base sha.
