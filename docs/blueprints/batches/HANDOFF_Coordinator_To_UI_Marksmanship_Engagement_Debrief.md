<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS engagement: §9 T-97 (the cards on a standing figure), T-98 (the seek into DAR); §11 mockups T11 / T12; your §5c–§5e as built (the debrief controller registry, the aim gizmo, watch replay)
  - docs/DESIGN_Body_Parts_And_Hit_Location.md — HL-3 the part boxes of a STANDING man (the figure's geometry), HL-8 `HitMarks`
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Engagement.md — backend's half (the records, the indicators, the scenarios); its H-E1 unblocks you
-->
# HANDOFF coordinator → ui: MARKSMANSHIP ENGAGEMENT — the debrief cards and the seek into the review (CE-4817)

**Dispatched at:** the `coordinator` commit that adds this file. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-03`:** *"i wish you keep working on the determinism while ui and backend can together work on marksmanship engagement"*.

⭐ Why you: you built the debrief controller registry, the marksmanship debrief, the aim gizmo and watch replay (CE-4805…CE-4808); engagement is a second controller in the same frame.

## The design — read first

[`DESIGN_Marksmanship_Training.md`](../../designs/training/DESIGN_Marksmanship_Training.md) §9 T-97 / T-98, §11 **T11** (the engagement debrief: the verdict, one card per enemy and per civilian) and **T12** (one enemy opened: the figure front and back, every round fired at him), and your §5c–§5e. The mockup SVG: [`marksmanship-engagement-lanes.svg`](../../designs/training/mockups/marksmanship-engagement-lanes.svg) (T11–T14). ⭐ The mockup is the acceptance spec (R-4138 / R-4146); it specifies only what it says (R-4151) — T13 / T14 (lanes in the editor, the Lane form) are NOT in this batch.

## The items — each DONE only when its scenarios pass `scripts/scenario-regression.sh <name>` (R-4277)

| # | build | ⭐ done when |
|---|---|---|
| **D-1** | **`EngagementDebriefController`** (T-96 / T-97), registered beside the marksmanship one (chosen by the scenario's `debrief: engagement`): T11 — the verdict (a required no-shoot failure first), one CARD per enemy (outcome chip down · hit · unhurt, time from his first exposure to the first hit, rounds fired at him, range, the misses) and per civilian (any hit in red); T12 — one enemy opened: a STANDARD STANDING FIGURE front and back with each `HitMarks` point mapped from its part's unit box onto the same part of the figure (exact WHERE, pose-free; the back view mirrored), every round at him listed | `tr-mk-engage-debrief` (windowed, through the station flow on backend's `mk-engage-patrol`: one card per enemy, each card's hit count == his `HitMarks` count, the civilian card red only when hit; open an enemy ⇒ the figure's marks == his hits) · frame rails per T11 / T12 (side by side in the report) |
| **D-2** | **the seek into the review** (T-98): every card and every shot row seeks into DAR at that shot (its time − 2 s, as your Watch replay), with `AimedShotGizmo` drawing the bore line and the strike on the man as he stood | `tr-mk-engage-watch` (windowed: from a card, Watch ⇒ the review opens at the shot ± 1 frame; Back returns to the same card) |

**Order:** the mockup fidelity work and the controller skeleton now; D-1's scenario and D-2 after backend's **H-E1** (E-1 + `mk-engage-record` merged).

## Decided — do not reopen

- WHERE he was hit is drawn on a standard standing figure from `HitMarks` — no replay needed for the card (T-97); the 3-D truth is the review (T-98).
- ONE debrief frame: a second controller registered in the same registry — ⛔ no second debrief window.
- ⛔ not yours: the records, indicators and scenarios (backend) · CE-4794 / CE-4792 (coordinator).

## Rules that bind it

R-4138 / R-4146 (fidelity measured in frame rails) · hot path 0 B (the cards and the figure draw every frame) · display rails under `xvfb-run -a` · invariant output under cs-CZ · fold the AS BUILT into §9 / §11 · [`PROTOCOL_Autonomous_Lanes.md`](PROTOCOL_Autonomous_Lanes.md).

## Tracker

[CE-4817](../Blueprint_Issues_Tracker.md). New findings from your block.

## Gates (rule 8)

One row per gate, `--no-build` column, reds proven pre-existing (known: `tr-mk-debrief` — CE-3517 / CE-3518), every scenario above with its expect rows, the marksmanship debrief scenarios unchanged, `tracker-counts.py --check`.
