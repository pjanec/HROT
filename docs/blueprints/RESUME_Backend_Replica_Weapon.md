<!--STATUS
state: LIVE
updated: 2026-12-01 (M-5 / M-6 measured, second session)
current-answer: §1 (where it stands) → §2 (the next steps, in order). §3–§5 are the reference you build with.
stale-below: nothing
related-designs:
  - designs/training/DESIGN_Training_Stations_And_Equipment.md — §22 OWNS this work: RW-1…RW-11 (approved, R-3122), §22.4 slices, §22.5 checks M-1…M-4, §22.6 the independent review (R-1…R-9, M-5, M-6)
  - designs/devices/DESIGN_Simulated_Devices.md — §3.13g-B1…B3 the rifle device AS BUILT (R-1/R-2/R-3), §3.13g-B4 the pointer to §22
  - ../DESIGN_Civilians_And_Crowd_Control.md — §7.13 carry stations Hands/Back/Hidden, the pick-up rifle 616 / pistol 617 (the pattern the replica weapon copies)
  - designs/weapons/DESIGN_Weapon_Systems.md — WS-3/WS-6: a separate weapon entity fired by its controller (32 + k)
  - ../DESIGN_Parallel_Simulation.md — §18.7: the weapon phase claims the weapons its unit controls (M-1)
-->
# RESUME — backend lane: the REPLICA WEAPON (training §22)

> **RELEARN** first (CLAUDE.md RULE ZERO): `RULINGS.md`, `python3 scripts/design-digest.py`, `python3 scripts/rulings-check.py`.
> Lane `backend`, branch **`backend`**. Never push to `coordinator`.

## 1. Where it stands *(`2026-12-01 12:10`, `backend@aaa4c2fb9` + this file)*

| | |
|---|---|
| ✅ **Rifle-device handoff DONE** | R-1/R-2/R-3 (CE-4783/4784/4785): one fire path, G7 point-mass flight, the MAG element. Report: [REPORT_Backend_Rifle_Device.md](batches/REPORT_Backend_Rifle_Device.md) |
| ✅ **Replica-weapon DESIGN approved** | [training §22](../designs/training/DESIGN_Training_Stations_And_Equipment.md) — R-3121 (direction), **R-3122 (RW-1…RW-11 approved)**. Checks M-1…M-4 done (§22.5); independent review folded (§22.6) |
| ✅ M-5 / M-6 measured (user `2026-12-01`, second session: "do M-5 and M-6") — checks only | |
| ⛔ **RW-S1…S4 NOT STARTED** | 🔒 user `2026-12-01`: *"Approved. Do the checks but do not start implementation. Run independent review."* ⇒ **wait for the user's explicit GO before writing code** |
| coordinator | merged at `62fabecec` (CE-4745); nothing addressed to backend |
| status file | [STATUS_Backend_Training.md](batches/STATUS_Backend_Training.md) — rewrite it at every push |
| ⚠ hourly self-wake-up | scheduled task `trig_01PNxFsnKdXyieT4k69w8KMv` fires into the OLD session. ⛔ never delete it (R-4292); it is the old session's, not yours |

**The idea in one paragraph** (user's words in §22): the trainee's kit is an UNARMED body; the replica's real weapon is a separate
weapon-system entity (its own TKB type: ballistics, ammo, magazine, fire modes) created with him and carried in his HANDS (seat 1);
ONE weapon device (649) serves every replica kind — TRIGGER (+force), MODE (safety/selector), CANT, MAG (magazine in / round in
launcher = the reload's only source) — and fires **whatever weapon is in his hands** (no device→weapon link, §22.6 R-1).
Fun-gameplay spawns keep device-less armed kits (RW-11).

## 2. Next steps, in order *(only after the user's GO)*

1. ✅ **M-5 DONE** (training §22.5; rail `RoleGroupOwnershipStrategyTests…_M5` PASS) — *was:* the deploy-made weapon's OWNER (so its weapon-phase job) = the man's brain node, on the split cluster too. Read the spawner path (`DeployProcessorSystem._spawner`, the creation path) and the ownership of a SeatPreset-made weapon.
2. ✅ **M-6 DONE** (training §22.5: yes, `IsEmbarkedTag` seat 1 + `PassengerBuffer`; ⚠ the host must become RW-S1's unarmed trainee body, not 2002 — edit `scripts/gen-devices-scenarios.py`) — *was:* an authored scenario can place a weapon embarked in a man's hands at load (needed to re-point `dv-rifle-crosshair` / `dv-rifle-window`, which are AUTHORED: Observer 2002 + device 649).
3. ~~Fold M-5/M-6 into §22.5~~ ✅ done; next, **only after the user's GO**: allocate tracker ids (backend `CE-` block — read the tracker header "ID blocks") and build **RW-S1 → RW-S4** (§22.4 + §22.6 amendments). Each slice: its scenarios + expect rows, as-built folded into §22, report.

| slice | the concrete work *(seams in §3)* |
|---|---|
| **RW-S1** | an M4A1 weapon-system type (616's numbers + `G7Bc` 0.151 via its 5.56 ammo) · an unarmed trainee person type (rifleman body/senses/brain tier, `PersonCarrier`, NO own mount) · `ReplicaDef.Weapon` + `replicas.json` `"weapon"` · `DeployDeviceWire.WeaponTkbType` (appended; DDS struct ⇒ all nodes ship together) · `EquipAtSpawn` generalised to item-at-spawn (device OR carried weapon) · the weapon's id joins the request's item ids (created, awaited **until boarded in hands**, answered, despawned with the man on check-out AND death) · rail: drawn in hands (M-2 frame rail) |
| **RW-S2** | the three brain changes (§22.6 R-2): ① `OperatedMount` resolves mount 0 via `WeaponSystems.PrimaryMount`; ② the rifle branch fires when the platform is his primary (drop `platform == self`); ③ `RifleDevices.ZeroAngle` takes the weapon's mount + the replica's `sightHeightM` (today sight = 0, M-4). Reload AND F ammo switch: monotonic `ReloadSeq`/`AmmoSeq` in the order, applied by `AimAndFireExecutor` against its own stored count (R-3; also fixes the latent gunner-path cross-write) |
| **RW-S3** | a pistol type (617's numbers) · `WeaponMountDto.FireModes` (appended: Safe/Semi/Burst/Auto) · the server writes the weapon's modes into the device's `DeviceParams` at creation; the device refuses a missing position, the brain clamps again (R-7) |
| **RW-S4** | `KitByWeapon` → the first kit with NO weapon of its own and free hands; else `NoMatchingKit: the role <name> has no unarmed kit to carry <weapon>`; retire `DeviceDefDto.WeaponMountType`; re-point `GameplayDeployServerTests.cs:1106-1133` |

## 3. The seams *(measured `2026-12-01`)*

| what | where |
|---|---|
| a kit = whole person type, 3 extra fixed fields | `Hrot/Engine/Hrot.Core/Components/Common/GameplayComponents.cs:11-34` |
| person seats: 1 HANDS (Carried) · 2 back · 3 hidden · 4–7 device kit | `FDP/Toolkits/Fdp.Toolkits/Tkb/Domain/CarrierDefDto.cs:49-62` |
| pick-up rifle 616 / pistol 617 (the weapon-type pattern) | `Hrot/Engine/Hrot.Core/MapDefinitions/Tkb/NedTkbCatalog.cs:871-884` |
| the man's primary: own mount 0, else first controlled un-stowed weapon | `FDP/Toolkits/Fdp.Toolkits/Combat/WeaponSystems/WeaponSystems.cs:243-258` (`PrimaryMount`), `:172-199` (`Controlled`) |
| executor: mount 0 → `PrimaryMount`; writes the weapon's `WeaponState`; human flag | `FDP/Toolkits/Fdp.Toolkits/Combat/Executors/AimAndFireExecutor.cs:358-370`, `:418-419` |
| brain: frame-less fallback mount 0 · `OperatedMount` · rifle branch `platform == self` · reload write · F ammo cycle | `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/OperatorControlBehavior.cs:244`, `:449-454`, `:328`, `:345-350`, `:382` |
| zero / bore / device lookup | `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/WeaponDeviceAim.cs:57-86` |
| point-mass | `FDP/Toolkits/Fdp.Toolkits/Combat/PointMass.cs` (`Fly`/`ZeroAngle` take a sight height) |
| deploy: kit match `KitByWeapon` · role/kit choice · device check + creation batch · resolve · despawn | `Hrot/Engine/Hrot.Gameplay/DeployProcessorSystem.cs:262-291`, `:564-583`, `:631-682`, `:686-700`, `:525-534` |
| item at spawn (device only today) | `Hrot/Engine/Hrot.Common/EntityCreation/DeviceEquip.cs:95-118` |
| deploy device wire | `Hrot/Engine/Hrot.Gameplay/GameplayTopics.cs:65` (`DeployDeviceWire`) |
| replica record | `Hrot/Subsystems/Training/Hrot.Training.Contracts/StationDefs.cs:17` (`ReplicaDef`); dev data `training/equipment/replicas.json` (R-V01 = 649) |
| the device's MODE / AUTO / SAFE | `Hrot/Subsystems/Hrot.AI.Behaviors/Devices/Rifle/RifleBehavior.cs:133, :140`; HUD `RifleHudGizmo.cs:62` |
| carried weapon drawn in hands; first-person body drawn | `Hrot/Engine/Hrot.Presentation/Map3D/EntityBodyLayer3D.cs:1737-1748`, `:359`, `:762` |
| weapon channel from brain tier (unarmed body can fire a carried weapon) | `FDP/Toolkits/Fdp.Toolkits/Behavior/Translators/BehaviorTkbTranslator.cs:171-180` |

## 4. Scenarios and gates the work must keep green

| | |
|---|---|
| `scripts/scenario-regression.sh dv-rifle-crosshair` (14 rows, 300 m face) · `dv-rifle-window` (windowed) · `tr-device-magazine` (10 rows; reads `WeaponState` on `trainee:ci` — needs the new `<unit>/weapon` target, ui-lane grammar, cross-lane, say so) | all three, also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| new: `tr-replica-weapon-spawn` · `tr-replica-pistol` · `tr-checkin-no-kit` (§22.4) | new grammar: `carried(unit, seat)` |
| unit rails | `RifleDeviceTests` (SimHost) · `RifleHudGizmoTests` (Player) · `RifleHudFrameRail`/`PossessionStationTests` (Presentation, `xvfb-run -a`) · `PointMass\|BallisticsSystemTests\|FireProcessingSystemTests\|DeviceOperatorTests` (Toolkits) · `GameplayDeployServerTests` (SimHost) |
| golden at 1/4/8 threads | `stepped-hash.py` cannot exercise the rifle (≥ 6 networked entities, no press rows) ⇒ the REPORT's G-3 recipe: `HROT_SIM_THREADS=1 … --verify-capture`, then 4 / 8 `--verify` |

## 5. Traps already paid for *(don't pay again)*

- ⛔ A red-proof mutation was once COMMITTED (`1aa5f4a3a`): exclude mutation targets from `git add` while a red-proof runs; after a mutation batch `touch` the changed files and rebuild the TEST project (stale-binary trap 4).
- ⛔⛔ **A FREE component id comes from `ComponentIdCatalogueTests` (`--logger "console;verbosity=detailed"`, the `FREE:` line), never a grep** — `2026-12-01` a scan of `= N;` missed `Minefield = 318, MinefieldStrikes = 319, …` (several constants on one line) ⇒ 23 reds by collision. Then exclude ids a `[ComponentId(N)]` fixture holds in a test project that loads the same code.
- ⛔ Component-id collisions by test order: production took 497 (RadarEmission), 293 (DriveControl), 280; test fixtures live in 500–511 / free low ids. `WeaponDeviceAim` = **108**. Any new component: check `GlobalComponentIds` first.
- ⛔ Parallel scenario shards crash on `assets/terrain/.Stechovice.import.lock` — run reruns SERIALLY; `stechovice-battle` and `cc-battalion-collapse` vary run to run on the base (CE-4794 class), not your change.
- ⛔ A shot cue's `by` resolves unit NAMES only (`trainee:<row>` matches nothing ⇒ a `never` row passes vacuously) — grammar gap, ui lane.
- ⚠ Background jobs only; never poll; one build at a time; `--no-build` after building the TEST project; restore after merging a lane that adds packages.
- Pre-existing reds (base `6add67bd2`): `EveryFixtureComponentId_IsUnique` (two fixtures at 501), `PersonHandsTests.CE3248`, `UrbanCombatCatalogRails…`, `VehicleBodyParityTests.CE3211`, the ClusterRunner classify rail, 8 editor reds (listed in the report §3).
- ℹ CE-4790 (the 497 collision) is fixed on backend at `650fb222b`; coordinator gets it on its next backend merge.

## 6. Open, outside this work
`tr-device-replica-input` ③ / `-linked-pair` (rangefinder range, linked pairs not judged) · CE-4751 / SD-S8 not dispatched · the MAG HUD chip needs a mockup first · W-5 auto-reload with magazine sensing.
