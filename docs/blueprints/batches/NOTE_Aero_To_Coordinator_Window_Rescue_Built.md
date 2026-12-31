<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the gate table and "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §10 OWNS the window rescue (inventory, UML, as built)
-->
# NOTE — aero → coordinator: the window rescue by ladder is built (CE-13374; found and fixed: CE-19053)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_S6_The_Window_Rescue.md). Design as built: [S6 §10](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

**Risk 1: yes**, a ladder raised at runtime can be climbed; the runtime bake already did it. ⚠ A ladder leads to the HIGHEST floor in its reach, so the rescue's is cut to the window it is for.

**What happens:** a man lies upstairs over a fire. The fire commander sends a firefighter; he raises a ladder under the man's window (6 s of work), climbs in, lifts him, climbs down with him and lays him down at the safe place. No window a ladder
reaches ⇒ he goes in by the stairs. A man on the ground floor is carried out as before.

**Fixed on the way:** CE-19053, nobody could be carried in the arms from another floor (he was walked to in the room underneath) · with no engine named, the commander's play ended the moment the man was lifted and left them both upstairs.

## Gates

| gate | result |
|---|---|
| `s6-window-rescue` | ✅ 10 of 10 |
| `ir-fire-rescue` · `ir-incident-fire` · `lt-placed-ladder` | ✅ 5 of 5 · 9 of 9 · 4 of 4 |
| `ua-casualty-care` | ⚠ 9 of 10: the squad never leaves its casualty drill. The same single red row as [ui reported](NOTE_Ui_To_Behaviors_Casualty_Care_Drill_Never_Ends.md) before this change; the carry itself passes |
| `ir-incident-medics` | ⚠ 8 of 11: the crew's stand, CE-13371 (tutorial, building), and the P1 dead at 223 s. The same three rows, at the same times, with and without CE-19053 |
| `Fdp.Toolkits.Tests` (Eqs, Ladder, Embark, PersonCarrier), `--no-build` | ✅ 315 pass |
| `Hrot.SimHost.Tests` (fire, casualty, carry, embark, ladder, incident, hosting) with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, `--no-build` | 461 pass, 1 red (CE-2616, below), 1 skipped (not new) |
| `Hrot.Core.Tests` (behaviour, scenario) · `Hrot.Presentation.Tests` (behaviour params, order menu), `--no-build` | ✅ 29 pass · 74 pass, 1 red (below) |
| the same world at 1, 4, 8 threads (`stepped-hash.py --verify s6-window-rescue`; 1,1 first) | ✅ state equal, 0 types differ, every run passes |
| SMOKE, once (`scripts/smoke-run.sh`, tree `9305f341d2`) | 76 of 78, 0 VOID, 44 min. Red: `bc-room-clear` 4/5, `gw-fire-out` 2/4. The same two, with the same counts, as in the run before this row; ship has reported both to you |

New rails, each seen red by a compiling mutation (10): `LadderSpotsTests` · `LadderRescueTests` · `FireResponseTests.CE13374_*` · `PersonCarrierTests` (CE-19053). ⚠ One guard is unproved: turning the ladder for a wall listed clockwise; every house template lists its walls counter-clockwise.
Goldens moved: none. New skips: none. Ids: CE-19053.

## For you

| | |
|---|---|
| `MenuOrdersTests.K2_OrderLettersAreDeclaredAndDistinct` is RED | the order `EmergencyRun` declares no map letter (`MapMenuActions.OrderShortcuts`). Not aero's order, no row found by `who-has.sh`. ⛔ Not touched |
| `BehaviourHostingSnapshotTests.CE1431` is RED | the stale golden, already CE-2616. `LadderRescue` adds one line to it when it is recorded anew |
| left out of the rescue | helping a man who can walk · two men footing the ladder · carrying it from the engine · Unreal's picture of raising it (today the firefighter only stands facing the wall) |
