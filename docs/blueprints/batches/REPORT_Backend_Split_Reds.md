<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Split_Reds.md — the handoff this answers (dispatched at 05fafee9f3)
  - REPORT_Backend_Split_Tier_Anchors_Pause_Weather.md — the report that filed every item
  - ../../DESIGN_Scenario_Regression.md — §11.6 (every item's as-built; the CE-3544 row is the wait-on-state rule)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3.8 CE-3538 / CE-3539 / CE-3544 as built
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §26 (CE-3541…3543, CE-3544 as built)
-->
# REPORT backend → coordinator: the split reds (F-1 … F-5)

| item | tracker | outcome |
|---|---|---|
| F-1 | CE-3538 laser wire | ✅ FIXED (`985e5b9ff`, closed `9cd50836a`): LaserPointing 264 + DevicePose 265 brain→muscle, LaserSpot 266 muscle→brain; the ten laser scenarios pass on the split (unloaded) and in the editor |
| F-2 | CE-3541 · CE-3542 · CE-3543 | ✅ FIXED: a `never` on a shot row judged on its final state (`bb8109874`); off-face rows state `outcome: Hit` (`62fe55c51`); a point-mass round's long tick hit-tested along its arc (`e51002206`) |
| F-3 | CE-3539 · CE-3545 · CE-3546 | ✅ FIXED: a round lives sim seconds, stick hold exact (`b2bd26dc6`, `bb8109874`); a review the run did not ask for is resumed (`65f6fdefc`); the driver follows a cluster pause's snap back (`37a1895bb`). ⛔ **CE-3540 BLOCKED on CE-3547** (a user decision: nodes re-live pause time; cause measured `79e1fcff0`) |
| F-4 | (wait-on-state rule) | folded into F-5 |
| F-5 | **CE-3544** | ✅ DONE for the editor tier and the UNLOADED split (14 of 14); under artificial load 8 of the 14 pass and 6 keep loaded-only reds, all filed as **CE-3550** (cause not found; no scripted lead, nothing loosened) |

**Ids allocated this run:** `CE-3550` (next free `CE-3551`; `CE-3549` is named in the tracker header with no row — not mine).

## F-5 as built (design basis: drone §13.5a, Scenario Regression §11.6 CE-3544 row, devices §3.8, marksmanship §26)

| cause (📐 measured loaded) | fix, in the generator / transform | scenarios |
|---|---|---|
| a press waits on the muscle's readback | `sighted` (SightHit), `on lay` | dv-rws-lock, dv-rws-mg, dv-rws-paused |
| 🔴 two timed stick rows overlap — `ScriptedStation` has ONE `_axesUntil`, the nudge lasted through the yaw hold, line 5° into the ground | the yaw row waits on the nudge's release (`nudging`) | dv-rws-mg, dv-rws-paused |
| in-flight presses keyed to the FIRE press (the round leaves 0.5–1.1 s later) | timed from `launched` (a shot anchor) | dv-steer-manual, dv-steer-view-toggle, dv-retarget-in-flight (+ twin dv-nolink-fixed) |
| a row ends at `press+0.45` | ends at the next press (`scenario_anchoring.py` `bound_rows_by_next_press`, run once: the mk-* have no generator) | mk-shot-record ×2, mk-face-zones |
| pop-up state rows at `p1+0.5` | end at the world's next exposure; "stays down" starts when the target IS down (`popup_state_waits`; one row renamed) | mk-popup ×2 |
| per-round rows also demanded `trace: 15` | decoupled, the trace has its own row (`decouple_trace_from_records`) | mk-shot-record ×2 |
| never-HUD window ends at the switch frame | `-0.01`, and the raise judged from its arrival (`raised`) | dv-switch-devices |

⛔ **Not changed (Opus ruling):** `AimedShotSystem.TraceSeconds` stays 1.5 (a 2.1 trial was reverted; it is the miss deadline); no scripted lead for the steer scenarios.

## Gates (rule 8)

| gate | command | `--no-build` | result |
|---|---|---|---|
| AimedShotSystemTests | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --filter AimedShotSystemTests` | after building the TEST project (and ClusterRunner) with the revert, mtime touched | 30 / 0 / 0 |
| editor tier, the 14 | `NO_BUILD=1 scripts/scenario-regression.sh <14>` | runner built after the revert | **14 of 14 pass** |
| split, unloaded | `cluster-verify-split.py` each of the 14 | prebuilt | **13 of 14 first run**; `dv-rws-mg` failed once at the start (console never left TEST — a cold first run, not reproduced) and passed 3 of 3 re-runs ⇒ 14 of 14 |
| split, loaded (one busy loop per core) | same under `for i in $(seq $(nproc))…` (killed after) | prebuilt | **8 of 14** (one round; flaky rows vary run to run): pass dv-rws-lock, -mg, -paused, dv-switch-devices, mk-face-zones, mk-popup-review, dv-retarget-in-flight, dv-nolink-fixed. Red, all CE-3550: dv-steer-in-flight, dv-steer-manual (Shot 2), dv-steer-view-toggle (flight 1 + D-91 rows), mk-popup (reaction ≤ 1.25 s), mk-shot-record ×2 (trace 15; first round 9 mm low) |
| regeneration | `python3 scripts/gen-devices-scenarios.py` | — | `git status` changes only the intended `checks.json` |
| goldens | `--verify-capture` on the changed scenarios | prebuilt runner | diff shape in the commit message (retimed keys, new anchors; nothing else) |
| reds proven pre-existing | each loaded red failed at the pre-F-5 checks too (`4fa1bc125`, loaded baseline run, same rows) | — | none is F-5's |
| tracker | `python3 scripts/tracker-counts.py --check` | — | OK |
| CE-5050 | a run that lost the muscle would be counted and re-run | — | none lost |
| integration suite (row 8) | n/a — no clock / kernel / transport / orchestrator change; the harness and scenario data only | — | — |
