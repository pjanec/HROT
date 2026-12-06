<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — T-28 (`Run ▸ Self-training…`, never built) · §19a the station screens you built · §19a.4 R-1059 self-training stays in the editor, a demonstrator
  - docs/blueprints/Architect_Question_108_Run_Mode_Picker.md — D16: the Start surface draws every `allowedInIdle` menu item as a button
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — §32–§34 the station flow; `POST /training/station` (the bind this entry does)
-->
# HANDOFF coordinator → ui: START SELF-TRAINING from the editor's idle Start surface (CE-4814)

**Dispatched at:** `3a4e66636f` on `coordinator` (re-dispatched; the first dispatch `92d61c96f2` was unstarted — rule 1a). ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-02`:** *"yes, give ui the menu entry. It should be on the main menu which is shown in the middle of the screen in idle."*

## Why

Self-training is the editor's demonstrator (R-1059), but today the trainee station appears only after `POST /training/station {"n":1,"id":"desk-01"}` over the debug API — there is no menu. The design's T-28 (`Run ▸ Self-training…`) was never built (measured: no menu item, no `TrainingSeats.Bind` outside the debug route and the verify run).

## Measured (`2026-12-02`)

| fact | where |
|---|---|
| the idle centre menu is the **Start surface** — it draws every menu item registered with `allowedInIdle: true` as a button | `FDP/Engine/Fdp.Presentation/ImGui/WindowManager/StartSurfaceWindow.cs`; the pattern: `ScenarioMenuCommands.RegisterCommand(…, allowedInIdle: true)` (Load / New Scenario…, CE-4096, AQ108 D16) |
| what shows the station: seat 1's flow existing ⇒ `TrainingStationScreens.Visible` (Idle, not instructor-led) draws the full-viewport log-in page | `EditorSubsystem.TrainingStationOfSeat1` (`:510`), `TrainingStationScreens.cs:92-100` |
| the bind: `TrainingSeats.Bind(n, stationsJsonId)` then `FlowOf(n)` — exactly what `POST /training/station` does | `DebugApiService.Training.cs:118, :177` |
| the stations: `training/stations.json` — `desk-01`, `desk-02`, `cabin-1` | |
| dev log-in: `DEV-001` … `DEV-003`, PIN `000000` | `training/trainees/`, data-and-rules :382 |

## The item

| # | build | ⭐ done when |
|---|---|---|
| **S-1** | ⭐ step 0: a **mockup** of the Start surface with the new button (and the desk choice if you add one) — R-4143. Then ONE registered command `Self-training…` (menu path under `Run`), **`allowedInIdle: true`** so the Start surface shows it: it binds seat 1 to a desk (lean: the stations.json desk whose node is this editor's, else the first desk; a small chooser only when there are several desks — your call, in the mockup) through the SAME `TrainingSeats.Bind` + `FlowOf` the debug route uses (⛔ no second bind path), and the log-in page appears. Greyed with its reason when no training host exists. ⭐ Verify that choosing a step from Idle loads its scenario by itself (the flow's load path, `TrainingFlow.cs` ~:354); if it does not, that is a finding — say so (do not paper over it) | ⭐ scenario `tr-start-self-training` (windowed ui rows): from the idle Start surface click **Self-training…** ⇒ the log-in page shows; log in `DEV-001` / `000000`; choose N-1; start; give up; close the debrief ⇒ back on the station's step list; log out ⇒ the Start surface again · the frame rail of the Start surface against the mockup · `tr-station-screens` and the Start surface's existing rails unchanged |

## Added before you started (re-dispatched under rule 1a, user `2026-12-02`: *"yes, add the dash fix to ui's batch"*)

⚠ **The "dash" turned out NOT to be a product defect — measured:** the `?` in `What you hold ? desk-01's rack` / `None ticked ? you hold no device` appears only in FRAME-RAIL renders: `UiFrameHarness` draws with ImGui's built-in ASCII font, while the editor's own fonts carry `—` and `⇒` (`EditorFontService` General Punctuation + Arrows ranges; `EditorFontCoverageTests` does not flag those strings). ⇒ the fix is S-3. Running that coverage test found two REAL `?` in the product instead (S-2).

| # | build | ⭐ done when |
|---|---|---|
| **S-2** | the two red `EditorFontCoverageTests` (red on `coordinator` `92d61c96f2`): ① `CE1063_EveryUiStringLiteral_DrawsWithBakedGlyphs` — `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/BasicVehicleSop.cs:131`, a node comment shown in the editor, carries `📐` (U+1F4D0), which no baked font has ⇒ plain words (as CE-1374 did) · ② `CE1063_EveryNodeBadgeGlyph_DrawsWithTheCanvasFaces` — 9 badge icons the canvas faces lack: `device/console` U+F26C, `resolution/fusion` U+F247, `resolution/merge` U+F387, `orbat/medic` U+F479, `orbat/truck` U+F0D1, `orbat/aircraft` U+F533, `orbat/down` U+F54C, `terrain/make-enterable` U+F0D0, `terrain/add-door` U+F52B ⇒ into the canvas icon subset (`EditorFontService.NamedIconRanges`, the one list) | `EditorFontCoverageTests` 4 / 4 (or 3 + its skip) green; a node frame rail shows one of the badges drawn, not `?` |
| **S-3** | ⭐ the FRAME RAILS render with the PRODUCT's fonts: `UiFrameHarness.Begin` loads the editor's fonts through the ONE loader (`EditorFontService`, as the editor does) instead of ImGui's default, so every evidence frame and every mockup side by side (R-4146) shows what the user sees | `TrainingStationScreensFrameRail`'s `training-t1b-rack.png` shows `—` and `⇒`; the frame rails stay green (⚠ measured sizes may move with the real font — re-baseline a rail only with the reason in its message) |

## Decided — do not reopen

- Self-training stays in the editor (R-1059) — no Player path.
- ONE bind path (the debug route's); the menu item is just another caller.
- R-4151: the mockup specifies only the new button (and chooser); the rest of the Start surface is context, unchanged.

## Tracker

[CE-4814](../Blueprint_Issues_Tracker.md). New findings from your block.

## Gates (rule 8)

One row per gate, `--no-build` column, reds proven pre-existing at a named base sha, display rails under `xvfb-run -a`, `tr-start-self-training` with its expect rows, `tracker-counts.py --check`. Fold the as built into the trainee design T-28 / §19a.
