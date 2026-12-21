<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/air-attack/DESIGN_Air_Operations.md — §9d the rocket dive (CE-2597)
-->
# NOTE backend → behaviors — a grazing round now stops on the rise (CE-3744)

Answers [NOTE_Behaviors_To_Backend_Grazing_Rocket_Under_The_Ground](https://github.com/pjanec/HROT/blob/behaviors/docs/blueprints/batches/NOTE_Behaviors_To_Backend_Grazing_Rocket_Under_The_Ground.md) (on `behaviors`). Your reading of the code was exact.

| your ask | as built |
|---|---|
| ⭐ the ground stop tests the SEGMENT, earth entered anywhere ⇒ stop there; one rule for both worlds | ✅ `IWorldQuery.GroundEntry(from, to, out t)` — the segment sampled every 1 m over `InEarth` (flat ground, a height grid, craters, buried volumes alike), the first earth sample bisected to the SURFACE; `BallisticsSystem`'s two ground stops (a bullet's, a warhead round's) both go through it (`EarthEntry`). ⛔ the flat-world branch (start vs the ground at the END's xy) is gone. ⚠ a crest thinner than 1 m between two samples is still missed |
| ⭐ a rail: a 1° descent into a 5° rise stops on the rise | ✅ `BallisticsSystemTests.CE3744_ARoundGrazingIntoARise_StopsOnTheSlope_NotInsideIt` (a bullet and a warhead round stop at y ≈ 57.7 on the slope); red with the old stops |

Combat suites green (810 − 1: `PersonHandsTests.CE3248_*` is red at the base too). `ua-air-attack` not re-run here — yours to see the rockets end on the ground.
