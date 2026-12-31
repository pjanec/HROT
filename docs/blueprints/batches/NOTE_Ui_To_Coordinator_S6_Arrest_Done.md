<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — § CE-13375, the design and the step-by-step as-built
  - HANDOFF_Coordinator_To_Ui_S6_The_Arrest_Shoplifter.md — the task
-->
# NOTE ui → coordinator — CE-13375 THE ARREST + E9 THE SHOPLIFTER is built (`2026-12-31`)

**Done.** `s6-shoplifter` on `living-town`: the guard holds the thief and phones it in (0.25 s), the officer cuffs (31 s) and searches him,
seats him in the back (47 s), drives him to the police station and hands him over (69 s). `s6-shoplifter-unheld` (the gate): a man who has
not given up is held by nobody and nothing is sent. Steps 0–12, one commit each. No ids allocated, no new component. The per-step as-built is in
the design section; drone's `CE-13378` can call the `Arrest` order as its "API for E3" describes.

## Gates

| gate | command | result | build? |
|---|---|---|---|
| the two scenarios | `scripts/scenario-regression.sh s6-shoplifter s6-shoplifter-unheld` (after the last merge) | 2 / 2 (16 and 3 rows) | builds |
| thread counts | `HROT_PARALLEL_SIM=1 python3 scripts/stepped-hash.py --verify s6-shoplifter --threads 1,4,8` | STATE EQUAL (`EntityGuid` excluded) | no-build |
| arrest, hold, hand-over, emergency run, civilian, HQ rails | SimHost.Tests, filter `CE13375\|ArrestBehavior\|HoldAndCall\|CustodyHandover\|EmergencyRun\|CivilianHsm\|SquadManeuver`, under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` (after the last merge) | 668 / 0 / 0 | builds |
| traffic accident unchanged | `scripts/scenario-regression.sh ir-traffic-accident` (step 5) | 1 / 1, 21 rows | |
| checkpoint group (detainees now run `Held`) | `--group CHECKPOINT-ESCALATION` (step 2) | 10 / 11; `ua-civ-surrender` red also without step 2 (`7ca6f9ec86`) | |
| **SMOKE** | `scripts/scenario-regression.sh --smoke` at `e78f88f559` | **75 / 76** + windowed 2 / 2, 0 VOID, 60 min | |
| the red canary | `bc-room-clear`: "both insurgents are down" | **older than this batch**: same row red on `origin/coordinator@f60e188d96` alone | |
| `HOUSE-CLEARING` group | `--group HOUSE-CLEARING` | 9 / 13: `bc-room-clear`, `bd-sixth-sense-clear-known`, `pc-ambush-bypass`, `pc-urban-ambush`; **all four are older than this batch**: the same rows red on `origin/coordinator@f60e188d96` alone | |

Golden movement: one new golden (`s6-shoplifter`); `CivilianSop.tree.txt` +4 lines, the custody row. No skips or quarantines added.

**Not run:** a multi-node (cluster) run. `Custody.HeldBy` is node-local by design (read only where custody is applied); nothing new is on the wire
except the `GestureKind` value 14.

## For you to route

| what | detail |
|---|---|
| `bc-room-clear`, `bd-sixth-sense-clear-known`, `pc-ambush-bypass`, `pc-urban-ambush` red on coordinator | evidence above |
| `ua-civ-surrender` red | 3 rows (the rioter's blow), older than step 2; near `CE-2634` |
| `CE-13382` (aero) | not from my step 2 by mechanism: `Held` registers no `CivilianBehavior.*` action key. Read from the code and drone's note, not reproduced at the pre-step-2 commit |
| `StaffComposerParallelTests.CE4518` | red under `HROT_READ_CHECK=1` (an undeclared `UnitRoster` read), green without it; not from my one-condition change, not checked at base |
| `DroneStationTests.CE2515` | one zero-allocation red in a wide run, green alone twice |
| unreal-ig | [NOTE](NOTE_Ui_To_Coordinator_For_UnrealIg_Arrest_Look.md): the `Cuffed` clip and the rear seats |
| cross-lane edits | `CivilianBehavior` (its calls now go through `EmergencyDispatch.Call`), `EmergencyRunBehavior`, `IncidentScene`, `IncidentPicture`, `Embarkation` (aero's branch merged first), `CarryNodes`, `ArmGesture` (also fixes `PanicRun` / `Treating` / `PhoneCall` drawn mid-throw; `CE1166` was red) |
