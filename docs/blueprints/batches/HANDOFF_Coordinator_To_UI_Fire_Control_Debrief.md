<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: §1 the items
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — THE design this builds (FC-S2, FC-11, §7), approved R-4311
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §9a the engagement debrief this reuses
-->
# UI — FC-S2: the fire-control debrief (CE-4825)

**Dispatched at `d9a3b4ed3f`. Scope FROZEN there; later documents are FYI only.**
⭐ **When:** after backend reports [CE-4824](../Blueprint_Issues_Tracker.md) (FC-S1, the rows and measures the page reads). Until then nothing here is buildable — take your other work.
⭐ **Design:** [DESIGN_Fire_Control_Training.md](../../designs/training/DESIGN_Fire_Control_Training.md) FC-11 and §7. ⭐⭐ **The acceptance spec is the mockup** [`fire-control-debrief.svg`](../../designs/training/mockups/fire-control-debrief.svg) (R-4138): render the real frame next to it and fix every deviation yourself (R-4146); the side-by-side goes in the report.

## 1. The items

| # | what | done when |
|---|---|---|
| U-1 | `FireControlDebriefController` registered in `DebriefControllers.Standard()` for the `firecontrol` area; F1 the page | a frame rail measures the layout (indicator rows, range map, cards, timeline lanes) |
| U-2 | F2 the opened target: outline with hits and misses (behind / ahead / over / short), the tracking chart from the row's ring, the burst table | a frame rail on a recorded run |
| U-3 | reuse — `DebriefIndicators`, `MalfunctionCards`, `TakeReplay`, `EngagementDebrief`'s card logic; ⛔ no copy | named in the report |

⛔ Scope per R-4151: the station's top bar and the debrief frame are context — unchanged.

## 2. Gates
The gate report contract (CLAUDE.md rule 8). Display rails under `xvfb-run -a`, counts reported (a skip is not a pass).
