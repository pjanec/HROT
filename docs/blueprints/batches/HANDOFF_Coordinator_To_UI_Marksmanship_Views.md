<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS the design: §4 the gizmo, §5 the debrief body and the targets' real faces, §5a the debrief controller, §7 the review (T-74…T-85 WIN where they differ), §11 mockups
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a the station screens you built (CE-4754); the debrief FRAME (T6) this body goes into
  - docs/designs/training/PLAN_Training_Build.md — stage 10: every item's success conditions (the scenarios)
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md — backend's half; its H-1 gives you the face and the `AimedShot` record
-->
# HANDOFF coordinator → ui: MARKSMANSHIP, what the trainee SEES — the debrief, the 3-D targets, the shot gizmo, watch replay

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-02`:** *"i am lifting the block, we can implement it now"* · *"don't forget to specify scenarios that are proving that the stuff in the tracked items is working. It needs to be the success condition"* · *"now please write handoffs to different lanes"*.

⭐ Why you: you built the station screens and the debrief frame (CE-4754 / CE-4755); everything here is drawn inside them or in the 3-D view.

## The design — read it first, end to end

[`DESIGN_Marksmanship_Training.md`](../../designs/training/DESIGN_Marksmanship_Training.md): §4 (the gizmo), §5 and §5a (the debrief body, the real faces, the controller's states), §7 (T-75 the holes from `AimedShot` x / y; T-78 strings), §11 (mockups). Mockups: [`marksmanship-debrief.svg`](../../designs/training/mockups/marksmanship-debrief.svg) and the self-training sequence [`training-self-training.svg`](../../designs/training/mockups/training-self-training.svg). Then the plan's stage 10: [`PLAN_Training_Build.md`](../../designs/training/PLAN_Training_Build.md).

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277)

| # | id | build | ⭐ done when (scenarios first; frame rails support them) |
|---|---|---|---|
| **U-1** | [CE-4806](../Blueprint_Issues_Tracker.md) | the TARGETS in 3-D — the paper targets' looks with the printed face texture (ONE picture for the 3-D target and the debrief, T-42, Q-34), the Targets group in Add Entity (T-22), their thumbnails (T-43) | `mk-targets-placed` (windowed ui rows: each target type placed from Add Entity ▸ Targets ⇒ one entity per type, its face texture loaded) · frame rails per mockup (side by side in the report, R-4146) |
| **U-2** | [CE-4805](../Blueprint_Issues_Tracker.md) | the MARKSMANSHIP DEBRIEF — its controller (`IDebriefController`, the §5a states) and body inside your T6 frame: per target hits and points, the group, the misses, the indicators; `Summary()` for the attempt | `tr-mk-debrief` (station flow, windowed: run M-2 ⇒ the debrief's elements: per target points == the attempt's score, holes == rounds fired, group size shown == the indicator; NEXT / PREVIOUS step through the targets) · `tr-mk-debrief-holes` (after M-1 the numbered holes element lists one hole per round at its shot's face x / y, ± 2 px — this is also U-1's proof of the real face) · frame rails per mockup |
| **U-3** | [CE-4807](../Blueprint_Issues_Tracker.md) | the `AimedShotGizmo` — aim traces and holes in 3-D, hidden from the trainee during a live run, shown in replay and the debrief (T-37, T-38) | `mk-gizmo-visibility` (a live run with a trainee station, then a `review` run: live ⇒ the trainee's view draws no trace or hole; review ⇒ one trace per shot) |
| **U-4** | [CE-4808](../Blueprint_Issues_Tracker.md) | WATCH REPLAY from the debrief — opens the cluster's During Action Review at the shot (T-45; you left it for later in CE-4754) | `tr-mk-watch-replay` (windowed: from M-2's debrief, Watch replay on shot 3 ⇒ the review opens at shot 3's fire time ± 1 frame; closing it returns to the debrief) |

**Order:** U-1 (needs only backend's B-2, the face) → U-3 and U-2 (need H-1, the `AimedShot` record; U-2 also needs H-3) → U-4.

## Hand-over points

| | from → to | what | how |
|---|---|---|---|
| **H-1** | backend → you | the scoring face and the `AimedShot` record merged (B-2, B-3) | backend's NOTE naming the commit |
| **H-3** | coordinator → you | the measures (CE-4800) and the M-1 / M-2 scenarios through the station flow (CE-4804) | a NOTE naming the commit — `tr-mk-debrief`, `tr-mk-debrief-holes` and `tr-mk-watch-replay` run on them |

⭐ While you wait: the mockups' fidelity work, U-1's looks and textures, and authoring the scenarios (they pass once H-1 / H-3 land). If a wait stalls you, say so in your status and take the next item.

## Decided — do not reopen

| | |
|---|---|
| ⭐ the holes come from `AimedShot` face x / y (T-75) | ⛔ never from hit marks on the prop (there are none) |
| ⭐ ONE face picture | the 3-D target prints it and the debrief draws it — the same asset (T-42) |
| ⭐ the debrief BODY goes into YOUR T6 frame | ⛔ no second debrief window; the controller is per training type (T-50), the frame is shared |
| ⭐ the gizmo is hidden from a live trainee | it would coach him (T-38) |
| ⛔ not yours | the face, the shot record, pop-ups, the sight view (backend) · the measures, courses, the M-1…M-6 scenarios, the plan (coordinator) · engagement (CE-4809, not dispatched) |

## Rules that bind it

- **A mockup is an acceptance spec** (R-4138 / R-4146): measured layout and named icons / colours in frame rails; the side by side in your report, never a pause for the user. A mockup specifies only what it says (R-4151).
- **Hot path**: the debrief and the gizmo draw every frame — no LINQ, no steady-state allocation; a 0 B rail.
- **Display rails** under `xvfb-run -a` (they skip silently otherwise); a numbers rail under `cs-CZ`.
- **Ids**: from your block; the tracker rows above are yours for the batch (rule 6).
- **Fold the AS BUILT** into marksmanship §4 / §5 / §5a before you report.
- **Autonomous running**: [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md) — your status file first, the self-wake-up (§1a).

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven pre-existing at a named base sha. Golden movement as a diff SHAPE. The working tree clean after each suite. ⭐ **Every scenario named above, with its expect rows listed.** ⭐ The station-screen suites you built (`TrainingStationScreensFrameRail`, `TheTrainingFlowTests.Station_*`, `tr-station-screens`) still green. `tracker-counts.py --check`.
