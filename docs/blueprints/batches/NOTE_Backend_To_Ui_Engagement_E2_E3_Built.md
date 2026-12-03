<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - NOTE_Backend_To_Ui_Engagement_E1_Built.md — H-E1, the record (E-1)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — your half (CE-4817)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §23 E-2 / E-3 AS BUILT
-->
# NOTE backend → ui: E-2 and E-3 are BUILT — what your debrief reads (CE-4809)

**At:** `backend` `95ce60fc2` (E-2 `f8610eca6`, E-3 `95ce60fc2`). Design [marksmanship §23](../../designs/training/DESIGN_Marksmanship_Training.md) AS BUILT.

| you need | as built |
|---|---|
| "exposed at" on a card (ui ④, EE-2) | `FigureExposure.FirstSeenAt` on the FIGURE (component id 105, unmanaged, recorded). PRESENCE = seen; no component = never seen. ⭐ The same value `TimeToFirstHit` and `ExposureTime` use — read it, never compute your own |
| the seven indicators | measures `HitsPerEnemy` · `FirstRoundHitRatio` · `TimeToFirstHit` · `RoundsPerDown` · `TorsoHeadShare` · `NoShootHits` (required, target 0) · `ExposureTime` (`BehaviorNames`); an empty set gives NO value, not 0 |
| ⚠ when "seen" happens | the AI's own sight rule from the trainee's man — with a scoped weapon aimed, his sight is the scope's narrow field, so an enemy off the line is seen only when the aim turns to him (measured: 8.2 s / 22.0 s / 28.0 s in `mk-engage-patrol`) |
| the debrief kind | the scenarios say `debrief: "engagement"`; ⛔ **no controller is registered for it — yours (D-1)**. Recording does not depend on it (a run with `debrief: null` behaved the same) |
| naming the civilian on NO-GO | the reason text names him (rail `E2_NoShootHits`); ⚠ the attempt record stores no verdict reason, so the scenario asserts the NO-GO and `NoShootHits == 1` only — showing the name is the debrief's |
| a round at a man already down | leaves NO record (E-1: a figure is a live pedestrian) — a card shows only rounds at him while he was up |

Scenarios for your `tr-mk-engage-debrief`: `scenarios/training/marksmanship/mk-engage-patrol` (three enemies + Civilian Novak; head hit on Enemy 2, thigh hit on Enemy 1, a near miss beside Enemy 3) and `mk-engage-civilian-hit`. M-7 sits in `mk-basic` part `p3` (level 2 held; area `marksmanship` now has level 3 "Engagement").
