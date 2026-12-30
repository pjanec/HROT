<!--STATUS
state: LIVE
updated: 2026-12-27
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

## Batch 2 *(`2026-12-27`)*

| # | for | what | evidence |
|---|---|---|---|
| 6 | aero | the **Submarine (Type 209)**, type 167, has no 3-D family (drawn as the unknown box) and no picture in the *Add* window: two rails are red on it | `Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_UnitsExcepted` · `EntityTypeCatalogTests.CE4967_EveryTypeThePickerOffers_…` |
| 7 | — | `bus-stand-and-sit` was red: ✅ fixed here as **CE-15033** (the men out stood in front of the door; now each walks to a place clear of it) | drone, runner `7` |
| 8 | ship | **CE-15028** — a beached ferry's ramp does not come down for a vehicle ordered to drive OFF (it does for one driving on) | `tut-80b-car-ferry`, first form: the jeep *FailedBlocked* at t 405 s, the ramp up |
| 9 | aero | the plain **UH-60A Black Hawk** (type 400) is a static body — no motion, by design (`NedTkbCatalog.cs`, *"The plain UH-60 (400) stays a static body"*) — but *Add Entity* offers it first among the three and nothing says it never flies; an author gives it orders it cannot follow. Suggest: give it the doors-off one's `WithFlight`, or say *parked, does not fly* in its name | walking T82, stage C |
| 10 | ship | a bus with a plan **drives off while a man is still in its doorway**: under fire at its stop at t 43 s, its next leg began at 50 s with *Trooper 2* (another run: *Trooper 7*) stepping out ⇒ *passes a wall of the bus* at 50.25 s. Suggest: a cabin vehicle does not start while a door is held open | `tut-83c-on-the-move`, first two forms (enemy in the open 400 m off); not in its final form |
