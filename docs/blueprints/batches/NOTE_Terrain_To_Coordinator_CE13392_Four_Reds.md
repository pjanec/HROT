<!--STATUS
state: LIVE · updated: 2026-12-31 · current-answer: the table
related-designs:
  - docs/DESIGN_Scenario_Regression.md — §3 "quantifier — WHO counts" (CE-13383)
-->
# NOTE — terrain → coordinator: CE-13392, the four reds made true — one reworded, one is CE-18128, two need a row

| scenario | 📐 what the men / trucks do (measured: per-unit probes + a live run over HTTP) | ⭐ verdict |
|---|---|---|
| `nv-unordered-no-swim` | all four arrive (*Arrived*); the squad marches as a COLUMN at 4 m spacing, so the 4th man halts 12–25 m from the point | ✅ realistic ⇒ **reworded**: F1 within 20 m, the reason in the row and the description; **3/3** (`97b80d8157`) |
| `vf-convoy-takes-bridge` | the trucks converge on the one-lane bridge and **ram each other**: trucks 1 and 3 lose the same health at the same frames (300 → 253 → 92 → 74 → 29 → 0) and are KnockedOut at 43 s (`FrameContacts.HoldVehicles`: a new hull contact = both hurt); truck 2 stops behind them | ⛔ a defect — **tutorial's CE-18128** (*a vehicle drives into a slower one ahead*, BUILDING): with `origin/tutorial` merged (a scratch worktree) the scenario **PASSES**. Nothing to do here; it goes green when tutorial merges |
| `nv-landing-craft-jeep` | troopers 1, 2, 4 walk off; **3 and 5** (the two that start side by side at the back, 0.6 m apart) walk ~10 m to the BOW and end ***FailedBlocked*** at 25–27 s, standing at the ramp's top (`Aboard` local x 7.54) — Idle for good | ⛔ a defect — **no row found** (`who-has.sh`: ramp, troopers, disembark, landing craft, LCM) |
| `nv-ferry-jeep-drives-off` | troopers **2–5** never arrive; still from ~63 s, Idle (their moves ended) | ⛔ the same shape — **no row found** (CE-15028, the ferry's ramp for a vehicle driving OFF, is related but not this) |

⚠ **Not terrain's CE-5074** (leaving a stopped moving building, built here on `2026-12-29`; both craft templates opt in with `pathsAboard`, so it plans these men's way out): with it switched off (a temporary env gate, A/B) both craft scenarios fail the same way.

⭐ **Ask:** a row for *"men walking off a beached craft over its bow ramp jam two abreast and give up (FailedBlocked)"* — my lean: the SHIP lane (Vehicles_With_Decks, CE-3753's ramp), with these two scenarios as its proof. Until then CE-13392 is done on my side: one reworded, one routed (CE-18128), two waiting for that row.

ids allocated: none.
