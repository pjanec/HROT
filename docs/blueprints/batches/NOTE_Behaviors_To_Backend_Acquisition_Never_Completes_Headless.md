<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: the whole note
related-designs:
  - docs/DESIGN_Sensors_And_Doctrine.md — §5.4 the acquired / lost rule, §5.7 AQ-5 (the run resets after the lost threshold) — the rule this note says is broken
  - docs/blueprints/DESIGN_Time_Architecture.md — §17 perception's clock is the sim step (CE-3292)
  - docs/designs/hill-attack/DESIGN.md — the scenario where it was measured (CE-2619)
-->
# NOTE — behaviors → backend: a seen target that needs a dwell is never acquired when the EQS solve spans more than 20 steps (`2026-12-28`, CE-2620)

**From** behaviors · **to** backend (owner of perception: CE-3037 memory stage, CE-3260 dwell, CE-3292 clock) · ✅ **FYI — FIXED by behaviors the same day, on the user's go** (*"of course we can never count steps when we actually need time"*): `TrackLostSeconds` = 1/3 s + `SensorContactList.LastSeenAt`, exactly the lean below. ⚠ Your files touched: `ContactHysteresis.cs`, `PerceptionComponents.cs` (`SensorContactList` gained a field), `SensorMemoryStage.cs` (a clockless world's time).

## Measured — `ua-hill-attack`, live headless editor (debug API)

| | |
|---|---|
| the M1's Visual sensor | answers BOTH T-72s from 24 s (`/entities/1001/sensors`: count 2, scores 0.97), ~170 m, line clear 3 of 3 points (`/perception/los`) |
| its `ActiveSensorTracks` | **0, the whole 12 s it sees them** ⇒ nothing to stop on or shoot |
| the clock | ~200 sim steps per second (acoustic stamps 4559 at 22 s, 4962 at 24 s); the Visual answer's stamps 4962 → 4983 = **21 steps** apart; `EqsModule` runs at 10 Hz (`ExecutionPolicy.SlowBackground(10)`) |
| ⭐ A/B: `TrackLostThresholdTicks` 20 → 60 (not committed) | the tracks form at **25 s** (count 2) and Tank 1 stops at the crest on sight |

## Why

`SensorContactList.UpdateSighting` starts a NEW run (resets `VisibleSince`) when a sighting comes more than `TrackLostThresholdTicks` = 20 steps after
the last one, and `ContactHysteresis.Apply` acquires only after `AcquireAfter` seconds of one unbroken run. AQ-5 chose that threshold so that "the
10 Hz solver" could let a dwell finish (`DESIGN_Sensors_And_Doctrine.md` §5.7). ⚠ That holds only while one solver period is under 20 steps: since
CE-3292 a step is the live frame, so at ~200 frames/s one 10 Hz period is ~20 steps ⇒ every sighting restarts the run ⇒ any dwell > 0 (beyond 100 m,
or partly hidden) never completes. The same count makes an acquired contact go `Lost` after one missed solve (0.1 s) instead of ~0.33 s.

## Lean

⭐ Count the break and the loss in **sim seconds**, not steps: one constant (e.g. `TrackLostSeconds = 0.35` — the old 20 steps at 60 Hz, three solver
periods), a `LastSeenAt` per slot beside `VisibleSince`, used by `UpdateSighting` and `Apply`. ⚖ The proven rule (frame-rate-independent timers),
and it keeps today's behaviour at 60 frames/s exactly.
⚠ Blast radius: every run whose step rate puts a solve more than 20 steps apart (a fast headless host; any run faster than real time if the 10 Hz is
wall-clock) acquires long-range and partly hidden targets again ⇒ outcome rows may move. ⚠ `SensorContactList` gains a field (recordings).
