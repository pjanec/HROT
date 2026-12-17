<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — the programme (CE-13000); §3 the probes, §6 the decisions (R-4403), §8 this dispatch
  - docs/designs/modern-front/PROBES_Trench_Slope.md — the measurements and the code lines behind every row here
  - docs/DESIGN_Terrain_Height.md — OWNS the height grid and the navmesh slope limits (B-1, B-2 extend it)
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS how earthworks carve the ground (B-1's at-ditch banks, G-38)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-8 / DA-J: the FightingPosition (B-3)
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — the behaviors half of MF-1 (it reads B-3's object)
-->
# HANDOFF coordinator → backend — the modern front, MF-1: ground that matters (3 items + B-2a)

**Dispatched at `276ee9bc13` + the commit that adds this file** (coordinator). ⭐ **RE-DISPATCHED `2026-12-17` at `36f1018cd4` + the commit that adds B-2a** (rule 1a: measured unstarted — `origin/backend` at `ffce57d377` does not contain the first dispatch `86b36f50c0`); the only change is the new row **B-2a** (CE-13011, R-4404). Scope is frozen at the re-dispatch; later documents are FYI only.
A later document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-16`: *"the navigation doesn't take into account the steepness of the hill … every soldier and every vehicle can go upwards an
extremely steep hill, including the sides of the trenches."* · *"first create a feature scenario for every feature"* (R-4402) · *"Decisions
approved."* (R-4403 — D-1, D-2, D-4 below are rulings, not leans).

⭐ **The feature scenarios already exist and are red** (`scenarios/demos/modern-front/`, written from the probes). An item is DONE when its
scenario rows pass: `scripts/scenario-regression.sh <name>`. ⭐ Step 1 of each item: the design with UML in the owning doc (CLAUDE.md), then build.

| # | item | ruling | done when |
|---|---|---|---|
| **B-1** | **People on slopes** — CE-13003 (speed ignores grade: `HumanGait.cs:74` integrates 2-D), CE-13002 (the at-ditch's banks are 63° by formula, `GroundPatches.cs:494-498`, against G-38's "~45° walkable"), the people half of CE-13006. ⭐ A man WALKS up to 35° at a speed that falls with the grade, SCRAMBLES 35–45° at ~0.3 m/s, never above 45°: the navmesh's people limit (60°, `RecastNavmeshBaker.cs:71`) and the gait agree. ⭐ Lean for CE-13002: the bank G-38 calls walkable is built ≤ 45° (a man scrambles it, a vehicle cannot); your call, said in the design | D-1 | `front-slope-walk` 6/6 |
| **B-2** | **Vehicles on slopes** — CE-13004 (full speed on 19°), CE-13005 (one 20° layer for every vehicle, `RecastNavmeshBaker.cs:82`), CE-13006 (the movement model's only limit is a 0.5 m-per-tick wall, `CarKinematicsSystem.cs:1027`, `:1303` — so manual drive, formation, avoidance and evade climb anything; inferred from code: **measure it first**), CE-13007 (sent off the mesh it stands silently). ⭐ A climb grade per vehicle TYPE in its TKB (tank ~30°, IFV ~30°, wheeled ~25°, pickup ~20°), speed falling with the grade, the same limit off the navmesh. ⭐ Lean for CE-13007: it drives to the nearest point it can reach (what a driver does); a refusal with a reason is the alternative — your call, and if you pick it, re-word rows (2) of `front-vehicle-unreachable` as report rows. ⭐ **Add a ground-grade cue to the checks grammar** (the grade under a unit / along its track, `DESIGN_Scenario_Regression.md` §3) and the grade rows `front-slope-vehicles` describes as ⏳; add a row for one off-navmesh drive (CE-13006) once you have measured which path climbs | D-2 | `front-slope-vehicles` (with the grade rows) + `front-vehicle-unreachable` all green |
| **B-2a** | **The hull follows the ground** — CE-13011: the movement model writes a heading-only rotation (`CarKinematicsSystem.cs:1100`) and the height of the one point under the centre, so every vehicle is level on any slope. ⭐ Sample the ground at the hull's FOUR corners (length × width): pitch from the front pair vs the rear pair, roll from the left pair vs the right pair; rest the hull on that plane at its centre (a hull bridges a ditch); limit the tilt's rate like a suspension (the 1 m grid must not shake it); people stay upright. ⭐ **One implementation with B-2**: the same samples are the grade the speed fall and the per-type limit read, and what your ground-grade cue reports. ⚠ Audit the readers of a unit's heading (~55 sites) for pitch / roll safety — the ones measured extract it correctly (`LookState.cs:61`, `RotorcraftModel.cs:517`, `StaticObstacles.cs:79`); `BallisticAim.cs:12` already aims in the hull frame. ⭐ **Turret aiming on a tilted hull** (user, `2026-12-17`: *"What about aiming the tank turret to a target if the tank is not sitting horizontally?"*): the AI's gun already re-solves its angles every tick IN THE HULL FRAME (`WeaponTaskDispatcherSystem.cs:81` → `BallisticAim.AnglesOf`, the hull's rotation undone, rate-limited by `TurretSlew.Step`), and the round leaves along the pose turned by the hull (`Muzzle.cs:50`) — so a pitched or rolled hull keeps its gun on the target, and a nose-down hull on a reverse slope runs out of depression (`OutOfArc`) as a real one does. ⚠ What does NOT follow the tilt: a person's station arc (`SeatSwitch.Clamp`, `SeatSwitch.cs:142-149`) measures traverse off the hull's HEADING and elevation off the HORIZON, and the possession view keeps a heading-only hull (`PossessionStation.cs:1855`, `HullYaw`) — on a tilted hull a gunner's limits are off by the tilt. Route both through the hull frame (`BallisticAim.AnglesOf`), one implementation. Rail: a tank pitched 15° and rolled 10° puts its round on a target 500 m off its bow, and a gunner's arc limit is reached at the hull-frame angle. ⚠ The 3-D view draws the full rotation already (`EntityBodyLayer3D.cs:235`) — nothing to add there; check the DIS orientation and the Unreal image generator receive it. Basis: `DESIGN_World_Query_Seam.md:236` | R-4404 (+ D-2) | `front-slope-vehicles` gains a row: on the hill drive the tank's hull pitches with the ground (within a few degrees of the slope under it), and on the flat it stays level — add it with the grade cue |
| **B-3** | **The FightingPosition** (DA-8 phase 2 / DA-J) — a world object placed WITH a foxhole / ditch earthwork (one pick in the editor places both), holding occupant points; it lowers its occupant and gives his brain a readable "I am in a hole, its lip faces X" (behaviors' H-2 / H-3 read it). ⚠ Today the earthworks carve the ground and add cover points, and the lip already stops 64 % of aimed rounds (`TerrainWorld.cs:1284`) — build on that, do not duplicate it (CLAUDE.md shared-and-unified). ⚠ If the editor pick needs a UI change, send ui a NOTE with the step | D-4 | your rails + `front-foxhole-vs-rifle` row (3) once behaviors' H-2 lands (shared row) |

⭐ Order: **B-1 → B-2 + B-2a (one piece of work) → B-3**; B-3 may start beside B-1 if behaviors is waiting on it (check their status).
⚠ Parallel rules (CLAUDE.md): the gait and kinematics run in per-entity phases — run the rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, and
`python3 scripts/stepped-hash.py --threads 1,4,8` on `front-slope-walk`.
⚠ **Regression to name in the report**: every scenario that moves men or vehicles over relief will move differently — run the navigation and
convoy feature scenarios (`scenarios/demos/navigation-and-terrain/`, `convoy/`) and the tutorials (`scenarios/tutorials/`); judge reds by R-3130
(realism, not old timings).
⚠ Report per the gate contract (rule 8): one row per gate, each red named against its base sha; the ids you allocate (your block).
⏭ Not in this batch: MF-1c (dugout, netting) and MF-1d / CE-13001 (earthworks on a coarse grid) — the next MF-1 handoff.
