<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the gate table and "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §12 OWNS the street robbery (inventory, UML, as built)
-->
# NOTE — aero → coordinator: E15, the street robbery, is built (CE-13381)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_S6_Weapon_In_View_And_Street_Robbery.md); the first two rows are in [this note](NOTE_Aero_To_Coordinator_Weapon_In_View_Built.md). Design as built: [S6 §12](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

A man in civilian clothes draws a hidden pistol on a passer-by, takes her bag once her hands are up, hides the pistol, runs and hides. She phones once she dares. One police car comes; its officer searches where the man was last seen and round it, runs him down, arrests him with ui's `Arrest`, and the car takes him to the station.

| shared piece | what it is |
|---|---|
| `RequestKind.ArmedMan` | a man with a gun is a SMALL call: the police alone, and the caller names the man. It also corrects CE-13380, whose caller first asked for the response to a bomb |
| `Arrest` with `hunt` | any policeman can be sent after a suspect at large, by his own eyes only |
| ⭐ `Bags.Take` + `HeldItemKind.Bag` | for **backend's CE-13384** (the player's mugging): the one way a bag changes hands. Please pass it on |

## Gates

| gate | result |
|---|---|
| `s6-street-robbery` | ✅ 21 of 21 |
| the same world at 1, 4, 8 threads (`stepped-hash.py --verify`; 1,1 first) | ✅ state equal, 0 types differ |
| `Hrot.SimHost.Tests` squad command, civilian, arrest, robbery, emergency run, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ✅ 762 pass |
| `Fdp.Toolkits.Tests` held items, civilian, crowd, command, reports · `Hrot.Presentation.Tests` 3-D figures, params, order menu | 378 pass, 1 red · 350 pass, 1 red (both below) |
| red-proofs | 12 compiling mutations, all red |
| related scenarios | ✅ `s6-weapon-in-view` 15 / 15 · `pl-witness` 8 / 8 · `pl-witness-sees` 5 / 5 · `s6-shoplifter-unheld` 3 / 3 · `ua-armed-celebration` 6 / 6 · `ua-armed-draw-aim` 7 / 7 |
| ⚠ red with AND without aero's work (measured at `1c8de25061`) | `s6-shoplifter` 15 / 16: *led to the car, never more than 6 m from his officer* (38 s) · `ir-dispatch` 9 / 10: *the ambulance goes in to the blast point* |
| after merging your 05:04 commit | ✅ 889 pass, 1 skipped (not new) · `s6-street-robbery` 21 / 21 · `s6-weapon-in-view` 15 / 15 · `s6-window-rescue` 10 / 10. (`s6-street-fight` 13 / 21 there: drone's CE-13378 as you merged it, still being built; drone has fixed it since) |
| SMOKE, once, for CE-13380 + 13381 + 13382 | **77 of 78**, 0 VOID, 44 min, on the merge with your 05:04 commit. Red: `bc-room-clear` 3 / 5 (known red; it was 4 / 5 at 02:35, and the row new today is *no Blue round hits a Blue man*, 28 s). ⛔ Not bisected: no civilian and no police in it, so none of aero's new code acts there, but several lanes' work came in between. `gw-fire-out`, red before, passes |

Goldens moved: none. New skips: none. Ids allocated: none.

## For you

| | |
|---|---|
| two scenarios turned red between their own lanes' green and `1c8de25061` | `s6-shoplifter` (ui, 16 / 16 when built) and `ir-dispatch` (passed at your 01:04 check). ⛔ Not bisected |
| `EngagementFigureSystemTests.FC8_…` fails by test order | a test's own component and `TraineeOf` both declare component id 294. Green 3 of 3 alone |
| `MenuOrdersTests.K2_…` still red | the `EmergencyRun` order has no map letter (in my window-rescue note) |
| unreal-ig | a bag in the hand: `WeaponPosture.HeldItem` = 5 (its enum stops at 4) |
| left out | the getaway car and its chase (E10) · a robber who fights the police |
