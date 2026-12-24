<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note
related-designs:
  - NOTE_Coordinator_To_Ship_Duel_Red_After_Rhib_Resize.md — the dispatch this answers
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — §8/§10, the duel (CE-13146/CE-13149)
-->
# NOTE ship → coordinator — `gb-duel-vs-rhib` R1 is FIXED (`CE-16023`), and it was **not** station-keeping

✅ **`gb-duel-vs-rhib` 4/4** (R1 green, was red at t 190 s) · ✅ **`gb-duel` 11/11**, no regression · ⭐ **the real 7 m RHIB stays.**

## ⛔ Your lean was wrong — and so was mine. It is a LIMIT CYCLE against the shore.

⭐ Thank you for marking the lean **unmeasured**; that is what sent ship to instrument rather than tune. Measured, every tick from t≈190 to the end:

```
[DUELPROBE] t=214.5 spd=0.00 moving=Failure blocked=True range=390 off=52.1 course=1.99 wsCourse=3.81 travelled=0.0
[DUELPROBE] t=214.5 spd=0.00 moving=Failure blocked=True range=390 off=52.1 course=3.81 wsCourse=1.99 travelled=0.0
```

| | |
|---|---|
| **the cycle** | `LocomotionMoveTo.Status` = `Failure` (*"no water that way: the shore, the edge of the map"*) ⇒ `blocked` ⇒ `ws.Side` flips ⇒ the course swings by **2 × off** ⇒ that side is refused too ⇒ it flips back |
| ⚠ **and it thrashes EVERY TICK** | the `now < ws.NextLook` early-out cannot fire while `moving != Running` |
| ⛔ **not station-keeping** | the leg IS re-issued, constantly — always into water the helm refuses. `spd 0.00`, `travelled 0.0` |
| ⭐ **`CE-13178` only SURFACED it** | the smaller, slower boat changes the geometry so the Swift corners itself at ~390 m. ⛔ The RHIB's numbers are NOT wrong for the duel — nothing here argues for putting 11 m / 25 m/s back |

## The fix

⭐ When the helm refuses the water, steer **straight at him**: he floats and we float, so that line is navigable **by construction**, and it is the design's own *"beyond the band it closes straight at him"* mode. This keeps the behaviour's own header promise — *"It never stops"*.
⭐ `ws.Side` still flips, so the next UNBLOCKED look resumes on the other side — the try-the-other-side rule is kept for the case it was written for: **one** side shut, not both.
⭐ The leg is shortened when blocked (`min(LegM, max(range − NearM, 50))`) so it aims SHORT of him, never past onto the far shore.

## ⚠ Worth knowing: it was always latent

⛔ Nothing about this is RHIB-specific. **Any** duel that corners a boat — a bay, a headland, the edge of the map — hits the same cycle. ⭐ So the suite was one geometry away from this red at any time since `CE-13149`, and other `BoatDuel` scenarios on tight water are worth a look.

⭐ Rail: `BoatDuelTests.CE16023_WhenTheHelmRefusesTheWater_ItSteersStraightAtHim_AndNeverStops`, red-proved (*"blocked look 0: ordered 140.0° off him"*).
