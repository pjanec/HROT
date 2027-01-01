<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-89 (boarding from the wire)
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-dog-attack` live — all three are HROT's (`2027-01-02` 00:10)

| # | the user (verbatim) | measured on the wire | ask |
|---|---|---|---|
| 1 | *"when the dog was chasing the civilian they both went into a house through a window (big and with very low parapet - likely walkable) but with glass, instead of going through the door; then the civilian (still chased by the dog) escaped through the room wall out of the building"* | the IG draws HROT's positions (no path-finding of its own) | ❓ a glazed window is not a doorway (the navmesh / the building's openings), and a person never walks through a wall |
| 2 | *"officer got out (animation ok), but he started getting out likely before the car stopped … Same on leaving, policemen started entering the car and the car started moving with the policemen still getting in"* | the crossings (PersonState Link, the IG's log): officer **1553** `kind 9` (enter) at 91.71 s from y 400.84, officer **1554** `kind 9` at 96.78 s from y 456.14, 1553 again `kind 9` at 101.83 s from y 516.76 — **the car drove ~116 m in those 10 s (~12 m/s) while enter crossings kept coming**; then 1553 **`kind 10` (exit) at 102.19 s from y 521.02 — 4.3 m on from 0.36 s earlier: ~12 m/s when he started getting out** (the IG found HROT's seat point 2.45 m off the drawn car). Leaving: `kind 9` at 114.53 s (car standing, 0.00 m off) and the car moved off inside his 5.47 s crossing | ❓ a crossing (in or out) starts only with the vehicle STOPPED, and the vehicle holds still until every crossing has ended (no repeated enter crossings for a man already seated) |
| 3 | *"the police really went prone after stepping out of the car - unrealistic, when shooting a dog"* | officer **1553**: PersonState stance **2 (prone)** — the IG played Crouch-to-Prone, then the prone idle, as sent | ❓ an officer facing a dog (no firearm threat) shoots standing or kneeling; going prone is for being under fire |
