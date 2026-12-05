<!--STATUS
state: LIVE
updated: 2026-12-04 (C-1 / C-2 done: courses on the split, CE-3533 training logic on the brain)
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

## 0. Latest *(`2026-12-04`, evening)* — the [split-tier handoff](batches/HANDOFF_Coordinator_To_Backend_Split_Tier_Anchors_Pause_Weather.md) is DONE ([report](batches/REPORT_Backend_Split_Tier_Anchors_Pause_Weather.md))

| | |
|---|---|
| E-1 (CE-3537) | ✅ `InjectEntity` gives a weather-only header the default clock |
| E-2 (CE-3536) | ✅ `LiveVerifyDriver` pauses the cluster for a `do: pause`; dv-drone-paused 9/9 split, loaded and unloaded |
| E-3 | ✅ `scripts/scenario_anchoring.py` (+ `until=` for a world schedule), 48 scenarios, 43 goldens |
| open, this lane | CE-3538 (laser `LaserPointing` / `LaserSpot` have no wire) · CE-3539–CE-3543 (five split reds) · CE-3544 (load-timing rows) · the OSD ATTI chip |

## 0-prev. *(`2026-12-04`, later)* — the [drone split-load + flight-model handoff](batches/HANDOFF_Coordinator_To_Backend_Drone_Split_Load_And_Flight_Model.md) is DONE ([report](batches/REPORT_Backend_Drone_Split_Load_And_Flight_Model.md))

| | |
|---|---|
| D-1 (CE-2516) | ✅ the HARNESS: the drone scenarios' presses wait on the station's state (anchors); dv-drone-fly 5 / 5 loaded on the split |
| D-2 (CE-2508) | ✅ POS / ATTI + wind in `RotorcraftModel`; `dt-pos-wind` / `dt-atti-wind` pass in the editor; the `AirframeCondition` seam left for CE-2509 |
| open, this lane | CE-3536 (a `do: pause` holds nothing on a live split) · CE-3537 (header weather with no clock is ignored) · the OSD ATTI chip · 48 scenarios still on fixed press times (report) |

## 0a. Earlier *(`2026-12-04`)* — the [courses-on-the-split handoff](batches/HANDOFF_Coordinator_To_Backend_Courses_On_The_Split.md) is DONE

| | |
|---|---|
| C-1 (CE-3526) | ✅ the four courses pass on the CGF + SimHost split and in the editor, at `9333b6e792` — via CE-3533 (training logic moved to the brain, marksmanship §26) and CE-3529 (reliable-init status) |
| C-2 (CE-5050) | ✅ the debug-API read race fixed (`e74e4057ae`, `7094aa5561`, `64a9785703`) |
| open, this lane | CE-3534 (the marksmanship scenario generator is behind its output) · CE-3535 (`UrbanCombatCatalogRails` 6 red, pre-existing) · §26 ⚠ unmeasured: the Player node's readers of `AimedShot` / `EngagementFigure` |

## 1. Where it stands *(`2026-12-01`, third session — user: "ok go to the RW-*", then "use the warm sonnet agent where suitable")*

| | |
|---|---|
| ✅ **RW-S1** [CE-3510](Blueprint_Issues_Tracker.md) | the M4A1 (625) made in the unarmed trainee body's (2017) hands; `fdee1f035` |
| ✅ **RW-S2** [CE-3511](Blueprint_Issues_Tracker.md) | the device fires his primary; zero + sight height; reload / F as orders (`OperatorWeaponOrders`, id 176) applied by his weapon task; dv-rifle-* + tr-device-magazine re-pointed; `986b5be07`…`ba1ac81e0` |
| ✅ **RW-S4** [CE-3513](Blueprint_Issues_Tracker.md) | the kit is the body (`NoMatchingKit`); built by the Sonnet worker, reviewed; `39495e4dc` |
| ✅ **RW-S3** [CE-3512](Blueprint_Issues_Tracker.md) | the Glock 17 (626) + the weapon's `FireModes` (a position it lacks reads SAFE; the brain clamps again); built by the Sonnet worker, reviewed; `88580fa3e` |
| as built | [training §22.7](../designs/training/DESIGN_Training_Stations_And_Equipment.md) — every slice's row, its deviations, its rails |
| status file | [STATUS_Backend_Training.md](batches/STATUS_Backend_Training.md) — rewrite it at every push |
| ⚠ hourly self-wake-up | scheduled task `trig_01PNxFsnKdXyieT4k69w8KMv` fires into the OLD session. ⛔ never delete it (R-4292) |

## 2. Next steps, in order

1. ✅ All four slices built. §22 is BUILT; what remains is the open ends below and the later items.
2. The open ends §22.7 names: the 9 mm round has no G7 (§22.4's pistol-drop row unjudged) · the dev-equipment writer is stale for stations.json · `calibration.sightHeightM` read by nothing (the device's params carry it) · a shot cue's `by` naming the MAN misses his carried weapon's shots (ui grammar) · `dv-rifle-window`'s unjudged shot `Expired → StoppedByTerrain` (cause not established).
3. Later (§22.4): RW-9's CANT / TRIGGER_FORCE elements; malfunctions (their own design).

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
