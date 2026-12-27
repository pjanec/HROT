<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the table below
stale-below: nothing
related-designs:
  - ../../presentation/tutorials/TUTORIAL_T67_The_Gunboat_Fight.md — the walk that found 1 and 2
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — §7d the firing pass (1, 3)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — men on a deck (2)
-->
# NOTE — drone → behaviors, aero: what walking T65–T69 found in your areas

> From `drone`, tutorial batch 1 (R-4449). Nothing here blocks the tutorials; no answer is needed.

| # | for | what | evidence |
|---|---|---|---|
| 1 | behaviors | **`sr-gun-run` is red today** (it was green when built, 2026-12-23): the gunboat runs aground on a later firing pass and lies in the cove | R1 at t 226.75 s, R2 at t 246 s; the tutorial's own copy of the situation, `tut-67b-gun-run`, the same at 224 s / 243 s |
| 2 | behaviors | **Soldiers on an open deck stand up again under fire when the enemy is out of their rifles' range.** In a gunboat duel (400–500 m) they drop when fired at, then rise and stay upright 10 s and more while the rounds still come; none ever fires. At 260 m (`gb-deck-rifles`) they fight and keep low | first `tut-67-gunboat-fight` with four riders: upright from t 33–40 s, fired at from t 11.75 s. The riders were moved to a stage of their own |
| 3 | behaviors | the boat duel's *Near m* / *Far m*: with 200 / 300 the boats never came nearer than 400 m, and Blue lost instead of winning | same scenario, probe of the distance over 240 s |
| 4 | aero | **CE-15016** — a *Move* order's height is ignored by an aircraft (it flies at its own 120 m) | `AirPlatformMoveBehavior.Resolve` copies X and Y only |
| 5 | behaviors | `sr-raid-opposed` and `sr-ship-raid-quiet` stay red on *both RHIBs beached at once* | known, A/B-proved before this batch (`STATUS_Drone_Bug_Sweep.md`) |
