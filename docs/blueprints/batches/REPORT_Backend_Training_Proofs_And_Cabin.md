<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Proofs_And_Cabin.md — the dispatch (scope frozen at 77ac662e16; started 4e9cd7f6d)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3v-C the cabin's shared view (P-4), AS BUILT
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §21 / §21.1 stance + steadiness (P-6), AS BUILT
  - ../../DESIGN_Scenario_Regression.md — §21 the deploy / stationLost rows and the deploy(n) cue; §3 the view cue
-->
# REPORT — backend: training proofs, the cabin, live-episode determinism

Built on `backend` (started `4e9cd7f6d`, coordinator `719991585` merged). Sonnet build workers built; Opus designed, measured P-5, reviewed.

## 1. Items

| # | ids | verdict | commits |
|---|---|---|---|
| P-1 | CE-4728, 4729, 4732, 4733 ✅ · CE-4730 ⏳ | 7 of 8 new scenarios PASS; `tr-checkin-unseen-replica` STOPPED — E-28 `ReplicaNotSeen` not built (`ReplicaInfo.Seen` hard-coded true, `trackerHub` unread) ⇒ **user decision** | `d993ee0c2`, `575e64341` |
| P-2 | CE-4734, 4735, 4736 ✅ · CE-4737 ⏳ | `tr-device-replica-input` PASS; `tr-device-linked-pair` STOPPED — no check-in links devices ⇒ **user decision** | same |
| P-5 | CE-3516 → coordinator | measured = CE-4794 ② (the check-in / deploy landing at a wall-chosen step); stopped as the handoff says | `5e50cf706`, [NOTE](NOTE_Backend_To_Coordinator_CE3516_Is_CE4794.md) |
| P-3 | CE-4748, 4749, 4750 ✅ | 14 / 14 re-run green; driver HUD frame rail PASS (xvfb); `dv-ltd-*` goldens SAME | `16d413c11` |
| P-4 | CE-4751 ⏳ | designed (§3v-C) and built; `tr-cabin-shared-view`, `-own-monitor` PASS; `tr-cabin-replay` red on the review RETURN = CE-4792 (coordinator); wired on every host; the toggle KEY → ui | `12981af21`, `db37b812e`, `5d1663073`, [NOTE ui](NOTE_Backend_To_Ui_Cabin_Shared_View_Key.md) |
| P-6 | CE-4813 ✅ | designed (§21) and built: `AimedShot.Stance`, `SteadinessBehavior`, `mk-positions` rows | `3f5f08d8f`, `2f45e63a6` |

## 2. New scenarios and their expect rows

| scenario | judges |
|---|---|
| `tr-checkin-two-sites` | two desks accepted, each man on his own lane's point, no `SpawnTaken` |
| `tr-checkin-point-taken` | B refused `SpawnTaken` naming A (`flow(2).refusal`); A unaffected |
| `tr-checkin-authored-role` | authored kit 1 ⇒ grenadier; kit on the implicit role ⇒ `NoSuchKit` |
| `tr-checkin-unauthenticated` | unknown check-in ⇒ `NoCheckIn`, no man |
| `tr-checkin-retry` | same `RequestId` twice ⇒ one man, not refused |
| `tr-game-leave-unchanged` | a game player's man survives his leave, no station holds him |
| `tr-station-lost` | man gone ≤ 4 s after `NodeDeparted`, replica freed, check-in `checkedOut` |
| `tr-device-replica-input` | RANGE by the fake replica ⇒ 447–450.5 m; binding `ReplicaId` RF-V01, source Replica |
| `tr-cabin-shared-view` | both stations `vehicleSeat:Commander/hatch`; shared yaw never > 1° off the hull through a slew and a turn |
| `tr-cabin-own-monitor` | own = `LASER DESIGNATOR`, follows the look, never on the hull once aimed off |
| `tr-cabin-replay` | ⚠ review leg `same`, run B rows pass; RETURN differs (CE-4792) |
| `mk-positions` (extended) | each block's stance on its shots; steadiness bands prone < 1.0 ≤ kneeling < 2.5 ≤ standing |

## 3. Gates (rule 8)

| gate | result |
|---|---|
| the 8 P-1/P-2 new scenarios, plain + `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | all PASS |
| keep-green check-in / device scenarios (12) | PASS |
| P-3: 14 cabin + `dv-ltd` scenarios, plain + parallel | 14 / 14 both |
| P-4 view scenarios, plain + parallel | 2 PASS · `tr-cabin-replay` FAIL (CE-4792) |
| `mk-positions` + 8 marksmanship regressions | PASS (parallel too); ⚠ cs-CZ: the VM has no cs_CZ locale — the unit rail sets the culture |
| `GameplayDeployServer*` / `GameplayDeployFlow*` (SimHost.Tests, `--no-build`) | 133 / 133 |
| `ScenarioChecksTests` | 82 / 82 |
| `PossessionStationTests` + cabin wiring rails + `DriverControlsHudFrameRail` (xvfb) | 103 / 103, 0 skipped |
| marksmanship rails · `AimedShot*` + `ComponentIdCatalogue` | 18 / 18 · 11 / 11 |
| `Hrot.Training.Tests` | 11 red = identical at base `4e9cd7f6d` (clean worktree: `SeedRails`, `*TrainingServiceContract`, `ServiceRails`, `HttpRails`) |
| red-proofs | `DeployRows_Parse`, `tr-station-lost`, `VehicleEyepointTests`, `EquipmentRails` display, `PossessionStationTests.CE4751_*`, the wiring rail, the stance rail, the stance filter — each red by a compiling mutation, restored + touched + rebuilt |
| `tracker-counts.py --check` · Mermaid | OK · all parse |

## 4. Waits for the USER

| | lean |
|---|---|
| ① E-28 — what tells a station's tracker hub it SEES a replica? (CE-4730) | a replica the station's input has not heard from within `DeviceInputMerge.SignalSeconds` is not seen — no new source |
| ② linking devices at check-in (CE-4737) | `linkTo` on the replica entry → `DeployDeviceWire.LinkTo`; the server writes `DeviceLinks.Peer0` in the same creation batch |

## 4a. Both decisions BUILT (`2026-12-03`, `65fe7bf68`)

E-28 (CE-4730) and links at check-in (CE-4737), stations §23 AS BUILT: `tr-checkin-unseen-replica`, `tr-device-linked-pair` PASS; every `tr-checkin-*`, `tr-device-*` + `dv-linked-target` 20/20 plain and parallel; `GameplayDeploy*` 137/137; `Hrot.Training.Tests` 11 red = identical at `ddabd1907`. ⚠ `TheTrainingFlowTests` alone: 15/15 then "Test Run Aborted" — the CE-3515 memory class, not proven at base.

## 5. Ids allocated

none new in this handoff (CE-3517 / CE-3518 came from the ui note, the same night — both DONE: CE-3517 `446b8de27`, CE-3518 `162624d38`, the logs forwarded into A, threaded §13.2a AS BUILT).
