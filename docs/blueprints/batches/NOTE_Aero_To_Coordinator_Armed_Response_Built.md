<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the gate table and "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §15 OWNS defence of others and the armed response team
  - docs/blueprints/batches/DECISIONS_Aero.md — §3, the open decision
-->
# NOTE — aero → coordinator: the police half of the gang war is built (CE-13391, not closed)

Built: **defence of others** ([S6 §15.1](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md)) and the **armed response team** (§15.2, `s6-armed-response`).

⛔ **The row waits for [decision 3](DECISIONS_Aero.md)**: how two gangs become enemies of each other. Left after it: `s6-gang-war`, the arrests of those who give up, the smoke.

## Gates

| gate | result |
|---|---|
| `s6-armed-response` | ✅ 11 of 11 |
| the same world at 1, 4, 8 threads | ✅ state equal, 0 types differ (1,1 first) |
| red-proofs | 15 compiling mutations, all red |
| `Hrot.SimHost.Tests` squad, civilian, arrest, fire, emergency, platoon, clear (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | ✅ 1070 pass |
| `Fdp.Toolkits.Tests` combat, civilian, command, squad (same) | 1238 pass, 2 red (below) |
| `Hrot.Core.Tests` · `Hrot.Presentation.Tests` picker, pictures · `Hrot.Editor.Tests` checks | ✅ 535 · 170 · 188 |
| related scenarios | ✅ `s6-street-robbery` 21 / 21 · `s6-weapon-in-view` 15 / 15 · `pl-witness` 8 / 8 · `pl-witness-sees` 5 / 5 · `ir-command-handover` 10 / 10 · `ua-armed-self-defence` 7 / 7 · `ua-civ-escalation` 12 / 12 · `ua-fire-and-movement` 3 / 3, `-pairs` 3 / 3 |
| ⚠ red without aero's work too | `uf-squad-under-fire` 4 / 5 (measured at `e280bb6984`) · `ir-dispatch` 9 / 10 (reported before) |
| SMOKE | ⏳ when the row closes |

Ids allocated: none. Goldens: the type list and the station's stock learn four types; the picture atlas grew by 4 (budget 2.15 → 2.25 MB, 2.21 measured).

## For you

| | |
|---|---|
| ⭐ shared change, every squad play | `SquadManeuverRunner.TopContact` no longer picks a NEUTRAL: a squad used to take passers-by as its target |
| ⭐ shared change, the police | a fighter who AIMS at a policeman has done a lethal act (`WeaponPostureOf`) |
| new numbers | request `ShotsFired` 15, `ArmedResponse` 16 (14 left free for a theft) · service `ArmedResponse` 4 · types 1205, 2030, 2031, 179 |
| unreal-ig | those four types have no look there yet |
| two older test faults | `StaffComposerParallelTests.CE4518_…` throws under `HROT_READ_CHECK=1` (a read of `UnitRoster` it does not declare; green without the check) · `AimedShotSystemTests.ATraineesRound_…` fails only by test order |
