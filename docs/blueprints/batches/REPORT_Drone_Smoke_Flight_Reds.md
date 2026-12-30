<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the two items
related-designs:
  - ../../designs/air-attack/DESIGN_Air_Combat.md — §6 S1 (GCAS)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — the take-off
-->
# REPORT — drone → coordinator: **the flight reds smoke found** *(D-1 GCAS, D-2 the take-off heading)*

Handoff: [HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds](HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md), dispatched `3c7cc4e8aa`. ⭐ **Both items are green; NEITHER was an engine defect.**

## 1. The two items

| # | verdict | |
|---|---|---|
| **D-1** `ac-gcas-inverted` | ⭐⭐ **the SCENARIO was wrong, GCAS was right** — fixed, `c98354d2dc` | The jet started inverted, 60° nose-down at 400 m/s, from **3 000 m**. 📐 Measured through the recovery predictor itself (new rail, `d1cb5c9ec1`): that dive costs **~1 085 m** to pull out of ⇒ from 3 000 m it clears the 150 m floor **by 1 860 m**. GCAS must NOT fire, and the Viper survives on the pilot's own pull — **exactly what the red reported** (`GcasCount` never 1, Viper alive). ⇒ the row asked for something no correct GCAS could do |
| **D-2** `af-takeoff` | ✅ **already green; the golden was stale for a known reason** | All **12/12** rows pass, the flagged *"the heading holds the runway's until 150 m"* included. ⚠ Its golden read `different`: captured `12-26` (`8ddeb80049`), while the SCENARIO was rewritten `12-28` by the CE-2618 sweep (`do` orders → Triggers) — so the trace legitimately moved. Re-captured and re-verified: **GOLDEN same** |

## 2. D-1, the fix — ⭐ the height IS the test

⭐ `ac-gcas-inverted` now starts at **1 200 m AGL**, inside the narrow band where the recovery does **not** clear the floor (GCAS must take the stick) but the machine can still be saved.
📐 **Both edges measured, not guessed:** at **1 000 m** GCAS fires at t 0.25 s and the jet is **lost at t 4 s** (below ~1 085 m even GCAS cannot save it); at **1 200 m** it fires at t 0.25 s and the Viper is never lost. Golden re-captured, re-verified GOLDEN same.
⭐ **The rail that stops this recurring:** `FixedWingModelTests.CE15036_AnInvertedDive_CostsAboutElevenHundredMetresToRecover` — the recovery's cost at three heights, plus the rule it implies: *GCAS takes the stick exactly when the recovery would not clear the floor*.

⛔ **A hypothesis that measured FALSE** — recorded so nobody re-derives it: the prediction does **not** "forget it is inverted". `FixedWingModel.BodyOf:393` passes the real `f.Transform.Rotation`, and `Steer3D.Step` models the roll-then-pull, so the inverted roll penalty was always in the figure.

## 3. Gates

| row | result |
|---|---|
| the items' scenarios | `ac-gcas-inverted` **2/2** · `ac-gcas-ridge` **6/6** · `ac-gcas-steep-ridge` **2/2** · `af-takeoff` **12/12** — all GOLDEN same |
| ⚠ not mine | `ac-gcas-ridge` was **5/6** in the handoff (*"GCAS saves Viper Dive"*) and passes now **without my touching it** — another lane's merge fixed it in between. Not claimed |
| the rails | `CE15036_*` 3/3, a `[Theory]`; the touched suite `Fdp.Toolkits.Tests` builds clean |
| ⭐ row 9 — SMOKE | **74 / 76, 0 VOID, 58 min** (14:24 → 15:22) |
| the two smoke reds | `ua-armed-celebration`, `ua-armed-gas-throwback` — escalation of force, on the OPEN **behaviors** row `CE-2239`; their scenarios unchanged since `12-22` and nothing in this batch touches them. ⚠ **NOT yet proved older than today at a base sha** — stated as outstanding, not assumed |
| tracker / rulings | `tracker-counts --check` OK (5419 rows) · `rulings-check` 903/903 |
