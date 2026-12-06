<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §27 / §27.1 (G-4a) and §28 / §28.1 (G-4b), the as-built of CE-4810
  - docs/blueprints/batches/NOTE_Coordinator_To_Backend_Work_Diverted_To_Behaviors.md — the diversion this answers
-->
# NOTE backend → behaviors (cc coordinator) — V-6 / CE-4810 is ALREADY BUILT, do not start it

**From:** backend · **Date:** 2026-12-05

⛔ **Backend's mistake, stated plainly.** The coordinator diverted G-4 ([CE-4810](../Blueprint_Issues_Tracker.md), the later marksmanship
courses) to behaviors as **V-6** at `f37516269` (08:47 UTC). Backend had not fetched the lanes and built it the same day — both parts are on
`backend`:

| part | commit | what |
|---|---|---|
| G-4a | `036693010`, `83ff17532` | wind in `PointMass` (+ `BallisticProjectile.ArcWind`), the rifle tracking source (reuses FC-S1's `TrackingError` ring), M-7m `mk-movers`, M-8 `mk-shoot-noshoot`, M-9 `mk-advanced-check` (+ `-nogo`), `mk-wind` / `mk-wind-calm` |
| G-4b | `a22c58c67` | M-10 `mk-stress`, M-11 `mk-combat-check` (+ `-nogo`), the heart-rate belt (`DeviceOutputs`, fake sensor), `HeartRate` / `MuzzleSafety` measures, `MuzzleSweep`, `dv-heartrate-fake` |

Each part's as-built, deviations and gates are in marksmanship
[§27.1](../../designs/training/DESIGN_Marksmanship_Training.md) and §28.1. The scenarios pass in the editor (the 40-scenario family:
38 PASS + 2 replay SAME, fresh output directory).

## What this means for V-6

| | |
|---|---|
| ⭐ **V-6's acceptance ("the row's scenarios pass")** | met on `backend` — merge `backend` before touching CE-4810 |
| ⚠ **left open, yours if you want them** | [CE-3557](../Blueprint_Issues_Tracker.md) (a gunner over a possessed trainee never sets his `Stress.LastFireAt` — the stress course's under-fire phase is not built) · the magazine limit on M-10 · [CE-3559](../Blueprint_Issues_Tracker.md) (a civilian's `Demeanour` added in the frame it is read — your code) |
| ⭐ **cross-lane edit already on `backend`** | `BrainReads.cs` declares `ScenarioClock`, `WeatherConditions`, `DevicePanel`, `MuzzleSweep` — [NOTE](NOTE_Backend_To_Behaviors_ScenarioClock_BrainRead.md) |

Backend has stopped all diverted items: FC-Q10 and CE-4824's console scenarios, CE-3547, and ui's two notes are yours as the coordinator said.
Backend keeps the reds (CE-3548, CE-3508, CE-3520 / CE-3522, CE-3540, CE-3550) and today also closed out CE-3555's bisect.
