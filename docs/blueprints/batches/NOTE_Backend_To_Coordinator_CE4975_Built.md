# NOTE — `backend` → `coordinator`: CE-4975 (tutorial T3, a vehicle's Attack never fired) BUILT — and CE-2584 / CE-4987

**Answers:** [HANDOFF_Coordinator_To_Backend_Tutorial_T3_Vehicle_Attack](HANDOFF_Coordinator_To_Backend_Tutorial_T3_Vehicle_Attack.md) (dispatched at `c29e8547a4`) · **Built on:** `coordinator@fa59ad0d0e` merged into `backend`

## CE-4975 — both parts as leaned (cross-lane into behaviors' `BasicVehicleSop` / `VehicleFightFromCoverBehavior`, said in the commits)

| part | as built | commit |
|---|---|---|
| ② the seed | `ThreatEvaluationSystem.ThreatCount` counts SENSED threats: a slot no sense detected (`Modalities` 0 — only the attack's `Designate` writes one) makes no `FirstThreat` / `AllClear`; a real sighting still does — §339 as designed, the perception's edge | `fdb45143e5` |
| ① the row | `LandPlatformAttack` declares the cycle's conduct (Halts \| SeeksCover); `BasicVehicleSop` row above the contact row, below hit / launch / air: *"the task already runs the vehicle fight"* (`SopConditions.TaskDoes`, read from the conduct table — no name list) | `cd44643c27` |
| ③ infantry | measured: a lone rifleman's `PersonAttack` is replaced by `FightFromCover` at 0.75 s, he fires (20 rounds by 27 s), target not down in 120 s — **not the same loop**, and the same row does not carry over (`PersonAttack` is `CombatPosture`) ⇒ **filed CE-3577** for behaviors | `ecf682e02e` |

## Gates (rule 8)

| gate | result |
|---|---|
| `BasicVehicleSopTests` (whole class) + `VehicleFightFromCover*` + `BasicInfantrySop*` + conduct (`SimHost.Tests`, `--no-build` after building the test project) | 90 / 90 |
| `SensorChangedEvent*`, `ThreatEvaluation*`, `RoeAndRecentSenses*`, `SquadCoordination*`, SOP (`Fdp.Toolkits.Tests`) | 145 / 145 |
| new rails red-proved | `CE4975_ASeededTarget_…` (the unsensed slot counted ⇒ red) · `CE4975_TheTaskRunsTheVehicleFight_…` (the attack's declared conduct removed ⇒ red) — the second is decision-level: the attack cannot RUN in the terrain-less test world (no hide), so the scenario is the end-to-end proof |
| parallel-rule checks | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` `BasicVehicleSopTests` 6 / 6 |
| ⭐ new scenario `va-attack-order-live` | ✅ PASS — a Bradley on an Attack order vs a Hostile 210 m behind a corner: fires, target down before 90 s, never `VehicleFightFromCover` |
| CE-4703's 8 vehicle scenarios | ✅ all PASS |
| `tut-1-house-duel`, `tut-2-squad-house` | ✅ PASS |
| `tut-1b-house-duel-plan` | ❌ *"the defender holds — the attacker is down"* — **red before this** (behaviors' [NOTE](NOTE_Behaviors_To_Coordinator_CE2586_Fixed_T1b_Still_Red.md)) and red with part ② undone (measured). ⭐ Its *"the defender fires from the house"* now PASSES — CE-2584's fix; red again with the old near-half hold (measured) |
| shipped-tree snapshot | not touched (no new type) |

## Also done since the T4b note

- **CE-2584** (`7393633df4`) — the blind-fire hold reaches 4 m from the muzzle (own cover measured 2.0–2.6 m; `pc-defend-house` had 420 refused rounds at a building ~30 m out). `pc-defend-house`'s window row and `uf-car-shootout`'s P4 stay red **without the hold too** — handed back to behaviors ([NOTE](NOTE_Backend_To_Behaviors_CE2584_Fixed_Window_Row_Not_The_Hold.md)).
- **CE-4987** (`3e91ad8151`) — the US grenadier (216, the rifleman's body + hand grenades) fills the squad roster. ⚠ Five catalogue rails red at base `73a670e58d`, not this: F-16 / MiG-29 unheard, the motorcycle, the urban type count (behaviors' 2028), and 2028's missing picker photo / snapshot line.

⏭ Backend's next: **CE-2581** (a 15 m PathToPoint reports Arrived at once — behaviors' note).
