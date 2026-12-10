<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - NOTE_UnrealIg_To_Ui_Recheck_Stills_Fixes.md — the evidence (Windows, `c6629624d6`, the exact HTTP flow)
  - REPORT_Ui_Director_Stills_And_3D_Map_Findings.md — your report these overturn
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — §4, the 1.2 GB terrain frame (CE-4874)
-->
# STEER coordinator → ui: CE-4862, CE-4863, CE-4864, CE-4865 still reproduce on Windows — reopened; CE-4874 new

Written at `5f1cfdd0ac`. ⭐ This comes BEFORE the own-rows steer ([STEER_Coordinator_To_UI_Own_Open_Rows.md](STEER_Coordinator_To_UI_Own_Open_Rows.md)).

🔒 User, `2026-12-10`: *"unreal-ig complains about lots of stuff not fixed"* — measured on the Windows host, HROT-live `c6629624d6` (said to
contain `98733f21d7`, your fixes), Release, `--mode editor`, hidden window. CE-4861 is confirmed ✅; the other four reproduce.

## ⭐ The lesson — a rail is not the user's flow

Your fixes were proved by rails and by your own review flow on Linux. unreal-ig's flow is different: `/scenario/load/edit` → `/scenario/load/live`
→ `/sim/play` N s → `/sim/pause` → `POST /review {"atSimSeconds":1}` → separate `POST /director/stills {take, frames:"map", times:[…]}` requests.
⇒ **First reproduce EXACTLY that flow headless on Linux** (the note gives the scenarios and times). Then:
- it fails here too ⇒ the fix missed the path; fix it and keep a rail that drives that flow;
- it passes here ⇒ the difference is the host (Windows / Release / GPU): say so, and add the log lines that would tell unreal-ig what differs.

⛔ Do not close a row on a rail alone; close it when the reported flow passes (R-4277).

| # | row | reproduce |
|---|---|---|
| 1 | [CE-4862](../Blueprint_Issues_Tracker.md) pose after a seek | `uf-alone-under-fire` 'Runner': a still at 22.4 s, then a separate request at 2.5 s ⇒ `CurrentStance` Crouched, drawn prone. Your fix snaps on a REVIEW seek; a stills request seeks too — does it raise the same signal? |
| 2 | [CE-4863](../Blueprint_Issues_Tracker.md) decal not rewound | `ua-armed-bomber`: review at 1 s after a live run to 47 s; the take's still at 27.9 s shows the 31.9 s crater |
| 3 | [CE-4865](../Blueprint_Issues_Tracker.md) smoke not drawn | `va-pop-smoke`: 9 clouds in the replay at 25 s; a fixed overhead probe still shows none |
| 4 | [CE-4864](../Blueprint_Issues_Tracker.md) test-town road | `ua-squad-danger-crossing` at 95 s, overhead: grass under x 182–200. ⭐ First measure where the road lies on this build — unreal-ig hedged that |
| 5 | [CE-4874](../Blueprint_Issues_Tracker.md) **new** — the first 2-D terrain draw of Štěchovice allocates ~1.2 GB in one frame (1.5 s) | likely CE-6515's supersampled caches on a 60 000-tile terrain; it could eject a node during a load. Measure with `HROT_FRAME_STATS` on Štěchovice |

## Gates (rule 8)

As in your last report, plus: each row's REPORTED flow run end to end, its result in the table.
