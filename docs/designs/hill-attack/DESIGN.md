<!--STATUS
state: LIVE
updated: 2026-12-29 (R-4457 PEEK, NEVER CREST — §0.6 as built: CE-13337 the hull never moves forward after first sight, CE-13338 lanes never cross, CE-13339 a bump never smokes, CE-13340 compartments, CE-13342 the ridge; ⛔ CE-2619's creep SUPERSEDED) · 2026-12-29 (CE-2619: a gun out of arc sends the hull on — HA-2, ⛔ SUPERSEDED same day) · 2026-12-28 (R-2180 vision only: the crest cap removed — HA-2, CE-2619) · 2026-12-15 (CE-2579 a dry crest is left at once — HA-3; CE-2575 the run holds the crew's smoke, CE-2576 the creep never passes the crest — HA-2) · 2026-10-16 (CE-2230 built)
current-answer: ⭐ §0 (CE-2230, BUILT 2026-10-16 — the tank run IS the vehicle exposure cycle's lane mode; one round then back, pairs crest together and alternate, R-2022; §0.5 the slices as built). §1, §2, §4–§6 still describe the commander, the area query and the contracts; §4.1/§4.2 carry the CE-459 end-of-attack return to baseline.
stale-below: ⛔ HISTORY at the bottom (the pre-CE-2230 tank run, §3.1–§3.2).
known-rot: ⛔ 2026-10-27 (CE-1410, R-1042): the shipped trees named here as `*.btree.json` (Library/Sop · Library/Tactics · Demos/HillAttack) are C#-built since — `Hrot.AI.Behaviors/Brains/{BasicInfantrySop,BasicSquadSop,BasicPlatoonSop,BasicVehicleSop,CivilianInertPilotSops,LibraryTactics,DangerCrossing,HillAttackTrees}.cs`, same names, ids and AssetIds (blueprints/DESIGN_Behavior_Self_Registration.md §10d); `.btree.json` is what the EDITOR saves. Read the file paths below as history. · ⛔ `PlatoonHillAttackBp` and its scenario `hill-attack-close-bp` are RETIRED (R-2006, 2026-10-13: "we prefer csharp hardcoded version"); the C# `PlatoonHillAttack` is the hill attack. Its node usages live on in `SubordinateForEachDemo` (DESIGN_Orders_Params_Entity_Classes.md §13.5) (the `PlatoonHillAttackBpAuthoring` mention near §4 is history) · ⚠ CE-466 (2026-09-30) replaced every combat-death IsAlive with CombatLife.IsAlive — see the note in the
  destruction paragraph; any older text saying "IsAlive detects destruction" is superseded. ⚠ §2.3 / §4.4 baseline-slot selection ("closest unreserved") cannot give distinct slots when the baseline has
  fewer slots than the platoon has tanks, and the staging reservation fills the mask — every attacker then retreats to the
  same slot mid-run (CE-460 — WON'T FIX 2026-09-30; SUPERSEDED 2026-10-07: the user reopened it and CE-2118 fixed the
  C# commander — staging reserves nothing, see §2.3. The blueprint twin keeps the old behaviour by user ruling).
known-conflict: none.
related-designs:
  - docs/OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — BUILD design of the repeatable vehicle exposure — owns the cycle the hill attack's run now IS (lane mode, CE-2230 §0); the reverse is V5's
  - docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — §9 S2: the vehicle zones and stages; CE-13340 (§0.6) made the HULL the crew compartment
  - docs/designs/devices/DESIGN_Simulated_Devices.md — D-199 / R-2: the round flight; CE-13341 (R-4458) gives AI tank guns the point-mass flight
  - docs/DESIGN_Terrain_Height.md — §5d basic-desert's ridge; the hill-attack-ridge terrain (CE-13342, §0.6) is the same script with parameters
  - docs/designs/vehicle-tactics/DESIGN_Urban_Armour_Tactics.md — generalises HullDownAttackRun's one exposure into a repeatable urban hide / expose / reverse cycle (V4)
  - ../brain-split/BS-1-DESIGN.md — §5.1a: the generic AimAndFireExecutor's no-fire guards (CE-321), which reuse CombatLife.
  - ../../blueprints/DESIGN_Entity_Reference.md — §6.1's `TargetAreaNetworkId` is an `EntityRef` (2026-10-03), no longer `long` + attributes.
  - docs/designs/brain-death/BD1-DESIGN.md — §1.0b: a finished behaviour is terminal and is cleared (CE-449); why the
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — the infantry platoon commander (defend / attack a position); reuses this design's intent dispatch and R-2023
    return to baseline must be an explicit step here.
  - docs/blueprints/Architect_Question_8_Wave_Core.md — the wave core rulings this doctrine's blueprint twin follows.
  - docs/blueprints/Architect_Question_78_Hill_Attack_The_Blueprint_Node_Way.md — owns the blueprint rebuild of this
    doctrine (CE-464); this document stays its spec, CE-460 quirk included.
-->
# Hill Attack Group Behavior — Design

## Overview

This workstream implements a platoon-level hill attack tactical doctrine.
A platoon commander directs a group of subordinate tanks through a sequenced attack
procedure: deploying to a baseline, executing alternating attack waves that crest a hill,
engaging enemies in a designated target area, and cycling until the area is cleared.

The design adheres strictly to the FDP engine's CQRS boundaries, Data-Oriented Design
(DOD) constraints, occurrence-scoped storage, and the 256 component-type limit.

---

## §0 — CE-2230: the tank run rebuilt on the vehicle exposure cycle *(BUILT `2026-10-16` — H-1, H-2, H-3, H-5; HA-3 ruled by the user, R-2022)*

> 🔒 **User, `2026-10-16`:** *"Hill attack needs Complete ground-up rework … the tanks that are creeping forward, they should stop as
> soon as they see the targets that are supposed to be under the hill, so the tanks are not exposed in full to enemy fire. They go just
> as far as they can start firing at the targets. They could also use the full reverse capability now. And they should use the usual
> behaviors when seeing enemy entities, so picking the targets and picking the correct weapon and firing until the enemy is
> eliminated. using standard behaviors."*

`build-state: DESIGN` — the phases below (§3–§4) are the build being replaced; this section is the replacement.

### §0.1 INVENTORY *(codebase-memory, `2026-10-16`)*

| query | total | what it found |
|---|---|---|
| `search_graph .*(HullDown\|HillAttack\|HillCrest\|Crest).*` (Class) | 21 | `HillAttackCommanderNodes`, `HillAttackTankNodes`, `HillAttackMutableState`, `HullDownAttackParams/Blackboard/IntentDto/Mapper`, `PlatoonHillAttackParams(+JsonDto)`, `HillAttackGizmo`, `HillCrestHullDownManeuver` (+ tests) |
| `search_graph .*(HullDown\|HillCrest\|SightHeight\|TurretHeight\|FirstSight\|Crest).*` (Method) | 7 | the tank tree, its params parser, two terrain rails — ⛔ **no "first sight" query exists anywhere** |
| `grep HillCrestHullDownManeuver\.` (non-test) | 1 | `SquadDrillNames` only — a config stub with **no runner** (`DESIGN_Squad_Tactics`: "nothing runs them") |
| the engagement path the rework reuses | — | `VehicleFightFromCoverNodes` (hide / expose / engage / reverse, exposure budget, near-miss cut) · `PostureNodes.Fire` (the ONE aimed step, `MountAuto` ⇒ the weapon brain picks weapon and round, M8) · `PostureNodes.UntilTargetDown` + `DesignatedTarget` (a named target ranked first and entered in memory) · `SightNow.Sees` (seen THIS frame) · `LocomotionMoveTo.Issue(reverseAllowed)` (V5 reverse) |

### §0.2 What the build does today — measured

| claim | code — how it IS | design basis — how it was MEANT |
|---|---|---|
| the creep stops only for the ONE assigned target, and never looks during the approach | ✅ `HillAttackTankNodes.cs:220-222` (`!isFarPhase && …TargetNetworkId`) | ✅ §3.1 "until the assigned target enters line of sight"; `.dev/_DONE/hill-attack/initial-idea.md`: *"until it sees the target well"* |
| fire is a bespoke node at a fixed target, ONE round per run | ✅ `:328` `Action_AimAndFireSpecific`; `HillAttackCommanderNodes.cs:476` `MaxRounds = 1` | ⛔ R-261 *"the behaviour names the target; the weapon brain picks weapon and ammo"* — the bespoke node predates it |
| the reverse works now | ✅ V5 (`DESIGN_Vehicle_Exposure_Cycle` §5): `hill-attack-close` tank 1002 backed 115 m at −10 m/s | ✅ §3.1 phase 4 |
| the scenarios have NO hill | ✅ `berlin` has no height grid; live `2026-10-16`: `/perception/los` 1001→1006 clear from t = 0; memory stays empty until a tank is ~100 m off (t ≈ 24 s) | ✅ CE-174 ruling: `VisionRange` 100 stands in for the hill; ⛔ the user's `scenarios/tests/hill-attack/` is not to be changed |
| a real crest exists | ✅ `basic-desert` ridge: x 220–330, crest y = 210 at 10 m, foot y ≈ 160 / 260 (`basic-desert.height.asc`) | ✅ `DESIGN_Terrain_Height` H2 (a hill blocks sight and fire), H4 |
| stopping at first sight IS hull-down | ✅ sight runs from the TKB eye (`SensorMount`, tank 2.5 m — `/perception/los` `eyeHeight`) and is one segment both ways | ✅ R-246 *"if your eye sees out, your head shows"* — at the first sight only the turret top clears the crest |

### §0.3 The design — **one cycle, a second way to expose**

The hill run IS the exposure cycle (`R-256` L1(d): one implementation per concept), with the commander supplying what the cycle
otherwise searches for: the **hide** is the tank's baseline slot, and the **exposure** is a drive along a LANE (from the firing slot,
along the attack direction) that ends the moment the tank SEES a target — instead of a drive to an EQS firing point.

```mermaid
classDiagram
  class PlatoonHillAttack { <<existing BTree, commander>> waves · area query · slots }
  class HullDownAttackRun { <<existing BTree name, REBUILT>> ONE node: VehicleFightFromCover(lane) }
  class HullDownRunConfig { <<new block>> fight : VehicleFightFromCoverParams }
  class VehicleFightFromCoverParams { <<existing, + lane fields>> +GivenHide · +LaneStart · +LaneDir · +Approach/CreepSpeed · +MaxExposures · +DesignatePacked }
  class VehicleFightFromCoverNodes { <<existing>> Choose · MoveToHide · Hidden · Exposing · Engaging · Withdrawing }
  class LaneExposure { <<new private step>> approach → creep → stop on SightNow.Sees }
  class PostureNodes { <<existing>> Fire(target, MountAuto) · Designate (extracted from UntilTargetDown) }
  class DesignatedTarget { <<existing>> the commander's pick ranked first }
  class HullDownAttackParams { <<existing DTO, trimmed>> Slot · Baseline · AttackDir · Target · Speeds }
  class HillAttackTankNodes { <<existing — 5 nodes RETIRED>> ResolveHullDownAttackRun (curated resolver) only }
  PlatoonHillAttack ..> HullDownAttackParams : dispatches (intent HullDownAttack)
  HullDownAttackRun --> HullDownRunConfig : block
  HullDownAttackRun --> VehicleFightFromCoverNodes : lane mode
  VehicleFightFromCoverNodes --> PostureNodes : Designate(DesignatePacked)
  VehicleFightFromCoverNodes --> LaneExposure : when LaneDir ≠ 0
  VehicleFightFromCoverNodes --> PostureNodes : Fire
  PostureNodes --> DesignatedTarget
  HullDownAttackParams ..> HullDownRunConfig : ResolveHullDownAttackRun
```
*What the picture shows that prose hid: nothing new beside one private step — the commander, the cycle, the fire step and the
designation all exist; the tank's five bespoke nodes go.*

```mermaid
sequenceDiagram
  participant C as PlatoonHillAttack
  participant T as HullDownAttackRun (tank)
  participant N as VehicleFightFromCover (lane)
  participant L as LocomotionMoveTo
  participant F as PostureNodes.Fire / weapon brain
  C->>T: HullDownAttack {slot, baseline, dir, target, goAt} — one goAt for the whole wave (H-5)
  T->>N: ResolveHullDownAttackRun: payload → lane params (one round, one exposure, reverse)
  N->>N: Designate(DesignatePacked): ranked first, entered in memory
  N->>N: Choose: hide = the given baseline slot (no hide query)
  N->>L: drive to the hide · Hidden (gun tracking the reported target) until goAt — the pair leaves together
  N->>L: Exposing: approach the lane start, then creep along dir
  loop every tick of the creep
    N->>N: SightNow.Sees(locked target)? (any body point clear)
  end
  N->>L: seen → Stop (hull-down: only the turret clears the crest)
  N->>F: Fire(target, MountAuto) — the weapon brain picks gun and round (M8)
  F-->>N: ONE round left (RoundsPerExposure = 1, HA-3)
  N->>L: Withdraw: REVERSE to the hide (V5) — on a hit / near miss before the round, at once
  N-->>T: MaxExposures reached (or nothing left to fight) → back in the hide → Success
  T-->>C: run ended (BehaviorFinished) · wave completion as today (§4.5)
```
*What the picture shows: the stop is a sight test on EVERY creep tick (today: none during the approach), and the run ends through the
cycle's own withdraw — no separate retreat node.*

```mermaid
graph TD
  REG["curated registrar (Hrot.AI.Behaviors)"] -->|registers| HDA["HullDownAttackRun tree"]
  REG -->|registers| VFC["VehicleFightFromCover node (shared)"]
  BTS["BrainTickSystem — CGF brain, every frame"] -->|ticks| PHA["PlatoonHillAttack (commander)"]
  BTS -->|ticks| HDA
  PHA -->|AssignTacticalIntentEvent| TIR["TacticalIntentResolutionSystem (CGF)"]
  TIR -->|HullDownAttackMapper| HDA
  HDA --> VFC
  VFC -->|LocomotionChannel| LOC["locomotion executor (SimHost)"]
  VFC -->|WeaponChannel| AAF["AimAndFireExecutor + AmmoChoice (SimHost)"]
  SNS["perception → ActiveSensorTracks (brain)"] -->|SightNow.Sees| VFC
```
*Who calls it each frame: `BrainTickSystem` on the CGF brain ticks both trees; the SimHost executors act on the channels. No new
system, no new registration — the only edge that changes is HullDownAttackRun → VehicleFightFromCover.*

### §0.4 Decisions — lean per item *(the user approves or names the one to change)*

| # | question | ⭐ lean | blast radius | what would change it |
|---|---|---|---|---|
| **HA-1** | where the tank run lives | ⭐ **inside the exposure cycle**: `VehicleFightFromCover` gains a LANE exposure (given hide + lane start + direction) and `MaxExposures`; `HullDownAttackRun` becomes `Sequence{ Parallel(1){UntilTargetDown ‖ cycle(lane, 1 exposure)}, reverse home }` | the shared cycle gains 4 params, all zero = today's behaviour (every existing vehicle demo unchanged); the 5 tank nodes and their 2 deactivator test classes are deleted | if the cycle's urban rules (hide heat, scoot, relocate) fight the lane — then a sibling node reusing the cycle's steps |
| **HA-2** | when the creep stops | ⭐ **the first tick the tank SEES its locked target** (`SightNow.Sees` — any body point clear), checked through the WHOLE drive, approach included; the 50 m overshoot cap stays (CE-174) — ⭐⭐⭐ **R-2180 (`2026-12-28`, CE-2619): VISION ONLY — the tank goes on until it sees the target, then aims, fires its one round and backs; no crest cap, no wait at the top; with nothing to see the order's 50 m limit ends the drive** (📐 ua-hill-attack: the crest cap below stopped the hull before perception acquired the T-72s below the hill — no M1 ever fired). ⭐⭐ **CE-2619 (`2026-12-29`) — seen is not yet LAID: a gun that refuses the target OUT OF ARC before the first round sends the hull on.** 📐 ua-hill-attack: the M1 saw the T-72 from the climb, still pitched ~11° nose-up; its −10° gun could not depress onto a target 9 m below at 180 m, the aimed fire failed `OutOfArc` and the run read it as done and backed off unfired. Now that refusal re-issues the lane creep (`ArcHeld` / `ArcPast`) and sight may stop the hull again only `ArcCreepStepMetres` (3 m) further on, where the hull has levelled; the order's 50 m limit still ends it (rail `CE2619_AGunThatCannotBearYet_CreepsOnUntilItDoes_ThenFiresOnce`). ⇒ **ua-hill-attack PASSES 4/4** (the first M1 round at 31.1 s, both T-72s dead). ⛔ HISTORY, SUPERSEDED by R-2180 (the survey + `CrestCap` are removed): **CE-2576 (`2026-12-15`, R-2174): and never past the CREST** — the cap is the smaller of the 50 m and the lane's highest ground less 4 m (`VehicleFightFromCoverNodes.CrestCap`), so a tank that does not see backs off behind the crest; ⭐ the lane's ground is ASKED of the muscle (R-2037 — a `WorldSurvey` point survey of 16 points along the lane, site `CrestSite`, asked at the drive-out), a crest counting only when it rises ≥ 0.5 m above the lane start, and until it answers the creep is held at the lane start — never the open cap (⛔ the first cut read the brain's terrain copy: 🔒 user, *"only the muscle knows the terrain"*); 📐 hill-attack (stechovice): the firing line 30 m short of the crest let Tanks 2 / 4 creep 20 m over it and down the slope | lane mode only | if "first sight" proves too early (one pixel of the target) — then require ≥ 2 body points, a one-line change |
| **HA-3** | how long it stays up | ✅ **USER, `2026-10-16` — ONE ROUND, THEN BACK INTO COVER** (shoot and duck): ⭐⭐ **CE-2579 (`2026-12-15`, R-2175): and a DRY crest is left at once** — a lane run that loses sight of its target (the drive-out's own sight test, `SightNow.Sees` of the locked target) for `LaneLostSightSeconds` (1 s) while it aims burns the point and reverses, instead of waiting out the 8 s `ExposeSeconds` with no shot (📐 hill-attack: an M1 lost its T-72 2 s into its 3.5 s aim (R-2086) and sat 8 s on the crest — the one tank the defenders laid on); 🔒 user: *"only for as long as to aim and fire one shot at the target, then they need to back immediately"*; the cycle's `RoundsPerExposure = 1` at its target, then the reverse; a hit or near miss before the round sends it back at once, and the cycle's exposure budget stays ON (the standard rule). The PAIRS alternate — one pair comes up, fires, goes back; the next pair comes up — until every target is dead. 🔒 *"the tank doesn't stay up until there is anything to fire at. The tank is firing just one round and then moving back to cover. Because if it would stay, it would be exposed to enemy fire, which is the goal not to be. So the tanks go in pairs, usually. They reach the crest of the hill, they fire at their target and they go back. And another pair comes up the hill and does the same procedure. And they alternate like that until all targets are dead."* ⛔ SUPERSEDED lean: *"until nothing it SEES is alive"* | lane mode only | — |
| **HA-4** | target and weapon | ⭐ **the commander's pick is a DESIGNATION** (ranked first, entered in memory so the tank tracks it from behind the crest); the weapon brain picks the gun and the round (`MountAuto`, M8); the ONE round is the cycle's `RoundsPerExposure = 1` (HA-3), counted by the executor | the commander's dispatch DTO drops `MaxRounds`/`RoundsFired`/`LastObservedAmmo` (the bespoke ammo-diff counter) | none expected — R-261 |
| **HA-5** | the commander | ⭐ **kept as it is** — its waves ARE the alternating pairs (HA-3): `Entity.Index` parity splits a platoon of four into two pairs (§4.4), each wave one exposure per tank, the loop runs until the area query finds no live target; area query, slots, burned slots, return to baseline unchanged — only its dispatch payload changes | `HillAttackCommanderNodes` dispatch only | if you want the squad-manoeuvre runner instead — it does not exist (`HillCrestHullDownManeuver` is a stub); that is its own programme |
| **HA-6** | the demo | ⭐ **a new `ua-hill-attack` on `basic-desert`'s ridge** (platoon south of it, two enemy tanks north, beyond the crest), with a live check: no tank's hull above the crest when it fires, every tank reverses, both enemies die; `hill-attack` / `hill-attack-close` stay untouched (CE-174) and keep running | a new scenario + checker entry | if you would rather the existing scenarios move to the ridge |

**Rejected:** a new hill-only fire node — duplicates `PostureNodes.Fire` (R-256 L1(d)) · the squad-manoeuvre `HillCrestHullDown` —
no runner exists · an EQS "hull-down point" query — the lane already gives the line, and the sight test is exact where a sampled
query is not · moving `hill-attack` to a real hill — CE-174 keeps the user's scenario as it is.

**Design docs checked:** `DESIGN_Vehicle_Exposure_Cycle` — applies: owns the cycle, already says the hill attack is re-pointed at it,
and asks for "the nearest point that sees the target" to be designed once (§6 open point) — the LANE is that answer on open ground,
the town keeps its EQS ring · `DESIGN_Urban_Armour_Tactics` — applies: D-I (the behaviour never names a round), D-J (a tank reverses) ·
`DESIGN_Missiles_And_Ammo` §2a — applies: M8 round choice inside the executor · `DESIGN_Peek_And_Fire` G8 — does not: infantry only,
"hull-down is its own manoeuvre" · `Squad_Coordination_Design_v1_1` §8.4 — does not: a manoeuvre table with no runner ·
`REVIEW_Behaviour_Library_Genericity` L5/§6 — superseded in part: it kept the hill fire and reverse demo-local; this retires them into
the library cycle.

### §0.6 R-4457 — PEEK, NEVER CREST *(behaviors, `2026-12-29`; CE-13337 / 13338 / 13339 / 13340 / 13342; build-state: BUILT — CE-13341 the ballistics BUILDING)*

🔒 User, `2026-12-29`, watching `ua-hill-attack`: *"go only as far as the tank starts seeing the targets … peek only his tower only a little and not be seen in
full. Then before they fire, the targets have enough time to turn slowly the turrets, aim and fire back."* ⇒ ⛔ **CE-2619's out-of-arc creep is SUPERSEDED** (HA-2's
last paragraph above is history from here).

```mermaid
stateDiagram-v2
    [*] --> Hidden
    Hidden --> Exposing: go time (gun already tracking the target — the hide's T4 track runs on)
    Exposing --> CreepToHullDown: SEES an enemy, the muscle says the bore is masked — TURRET DOWN: the lay STARTS here (CE-2635)
    CreepToHullDown --> Engaging: the bore clears (the muscle's answer) — HULL DOWN: stop; the round goes when the lay completes
    Exposing --> Engaging: SEES with the bore already clear — stop, lay, fire
    Exposing --> Withdrawing: nothing seen within the order's limit
    Engaging --> HullDownStep: fallback — still masked (the creep's 9 m spent): the muscle holds the round Masked
    HullDownStep --> Engaging: 3 m on (at most 3 steps) — HULL DOWN: the turret alone shows
    Engaging --> Withdrawing: fired its one round
    Engaging --> BackDown: gun refuses OUT OF ARC, first time (SlotStepped 0)
    BackDown --> Exposing: lane start one slot to the side (NextSlotMetres 15, away from the nearest friend) — sight ignored on the way down
    Engaging --> Withdrawing: refuses again ⇒ ReportProgress TaskFailed
    Withdrawing --> Hidden
```
*What the picture shows that prose hid: the only forward edge after first sight is the bounded hull-down step, taken only while the muscle says the crest masks the bore; a spot the gun cannot bear from (or still masked after the steps) is left backwards and sideways, once.*

| piece | as built | why — measured |
|---|---|---|
| ⭐ **the ridge** (CE-13342) | `ua-hill-attack` stands on **`hill-attack-ridge`**: basic-desert's 10 m ridge with a **30 m flat top** and **80 m shoulders** (`scripts/basic-desert-height.py --name hill-attack-ridge --size 500 --ridge-top 30 --ridge-fall 80 --no-wadi`; basic-desert itself byte-identical) | 📐 a profile model (M1 eye 2.5 m, trunnion 2.2 m, hull 7.9 m, T-72s at y 380): first sight at **y 186.6**, hull **+3.6°**, the gun must depress **−6.9°** (M1 −10°), a T-72 sees **0.1 m** of it. Sharp crest (basic-desert): y 196.5, +13.1°, −16.1° — no spot works; 20 m / 80 m: −8.5° (too tight) |
| ⭐ **stop on first sight** (CE-13337) | the hull stops the first tick it sees **any** enemy it may fire at — `SeenTarget`: the locked target, else the first remembered enemy in sight (stop, shot and the lost-sight check share it) | 📐 live: Tank 2 saw one T-72 while its top threat was the unseen other and drove on 12 m over the crest |
| ⭐⭐ **turret down → hull down** | the commander SEES ~5 m before the gun CLEARS the crest (eye 2.5 m, bore 2.2 m): the muscle refuses an AI tank gun's / autocannon's round whose line meets the GROUND short of the target (`LineOfFire.CrestMasked`, the flight's own `GroundEntry`; Masked — a gunner does not fire into the ridge in his sight), and the lane run steps on `HullDownStepMetres` (3 m) per hold, at most `HullDownSteps` (3), then the slot / back-off fallback. ⭐⭐ **The hold is the TURRET TASK's**: `WeaponTaskDispatcherSystem.Engage` (the muscle) does not fire a round the crest masks — the task fails `WeaponTaskFailure.Masked` (APPENDED) and the executor says `Masked`; `FireProcessingSystem` refuses the same for a per-shot round. 📐 Measured why: a turret's rounds carry muscle-minted ids, so FireProcessingSystem's refusal never reached the brain's ledger — the run read the exposure as fired and left (four probe runs to find) | 📐 live: every round from the sight point went into the crest — the T-72s were NEVER hurt (4 rounds per tank). The model: the bore clears at y ≈ 192.5–193, where a T-72 sees only the top 0.6 m (the hull top is 1.6 m) — that IS hull down, the user's *"peek only his tower"*. ⛔ The first cut stopped at the commander's sight and called it the peek |
| ⭐⭐ **the lay starts at TURRET DOWN** (CE-2635, 🔒 user: *"aim and fire in less than 4 seconds, otherwise it's meaningless"*) | the turret task reports the bore masked EVERY tick (`WeaponTaskStatus.Reason = Masked` beside a live State — tracking or engaging); at first sight with the bore masked the run STARTS the aimed fire (the 3.5 s lock runs) and the hull creeps on (`Creeping` 4) until the muscle says the bore clears — hull down — and stops there; the round goes when the lock completes. The T4 track is ticked on the climb (the real executor needs the call; ⛔ an earlier cut trusted the test fake) so the answer is live at first sight. A crest-masked turret round HOLDS the action Running with its lay (executor), never a fresh lay per step. **Shift fire**: a target that dies before the first round ⇒ the lay moves to another enemy in sight (once) | 📐 live: Tank 1 sees at 22.0 s, hull down after 2.9 m, the round at 25.48 s = **3.5 s after first sight, 1.5 s after a T-72 first sees it** (24.0 s); Enemy Tank 2 dies to that one hull hit at 25.75 s. ⛔ Before: stop, 3.5 s lay, refused, 3 m step, fresh lay … — 10–15 s |
| ⭐ **the creep** | `LaneCreepSpeed` and the commander's `CreepSpeed` **2.5 m/s** (were 5) | 📐 live: at 5 m/s the hull braked ~4 m past its first sight |
| ⭐ **the gun is laid on the climb** | nothing new: the hide's T4 track keeps running on the drive until `StartFire` takes the gun | 📐 a rail red-proved by stopping the track at the drive-out; an extra track call was built, found to duplicate it, and removed |
| ⭐ **a gun that cannot bear** | burn the spot, back down to a lane start `NextSlotMetres` (15 m) to the side (`LaneShift`, away from the nearest friend), climb again — **once**; a second refusal backs off and `ReportProgress(TaskFailed)` | the handoff's fallback; ⛔ CE-2619's `ArcHeld` / `ArcPast` deleted |
| ⏳ **the firing-point query** (HA §6 open point, R-2037) | NOT built: on this ridge the sight point already bears; the muscle query for a hull-down spot WITH the gun bearing stays the follow-up for ridges that have none | the fallback above keeps the hull off the crest meanwhile |
| ⭐ **lanes never cross** (CE-13338, worker `f1bfe5df82`) | the wave's drawn points (unchanged: which, the scatter, MinApart) go to its tanks in their order along the firing line | ⚠ assumes the baseline runs roughly parallel to the line |
| ⭐ **a bump never smokes** (CE-13339, worker `7c3455f253`) | `SmokeByThreat` answers a sensed Hit only when `UnderFire` was stamped within 1 s of it (a round hit / near miss stamps it, a contact never does); `AreaEffectSystem` now stamps a HULL a burst hurt (it stamped only men) | 📐 live: the first cloud came from Tank 1/3 at 31 s, nowhere near a T-72 |
| ⭐ **compartments** (CE-13340) | `bodies.json` Tank / Afv: **Hull** Firepower at 60, **Catastrophic at 110** (the crew compartment, R-263); **Turret** Firepower at **90** (was 160), Catastrophic 200. ⇒ one M1 APFSDS (1200 of 2500 ⇒ level 123) through a T-72's hull destroys it — Catastrophic, its carousel is hull stowage (NedTkbCatalog); through its turret it cannot fire, still drives; an M1 hull hit by a T-72 (94) is a crew hit, a second knocks it out | 📐 live, before: every M1 round hit a T-72's HULL, which had no effect — they died by Health alone at 115 s / 235 s; after: both die |

📌 Proof: `ua-hill-attack` (realism rows: no further than hull down — 10 m past first sight; no forward move after its round; the round within **4 s** of first sight (judged when it fires); no two M1s within 8 m; no M1 smoke; outcome rows: an M1 fires, both T-72s die — 📐 Enemy Tank 2 to ONE hull hit at 32 s).

### §0.5 Slices *(after approval)*

| slice | what | rails |
|---|---|---|
| **H-1** ✅ BUILT `2026-10-16` | the cycle's lane mode: `UseGivenHide`/`GivenHide`, `LaneStart`/`LaneDir`, `ApproachSpeed`/`CreepSpeed`/`MaxOvershootMetres`, `MaxExposures`; the lane step `LaneStatus`; a lane attempt with no sight still counts as the run; with a given hide "nothing left to fight" backs into the hide first; a given hide asks no hide query, a lane no firing-point query; `LocomotionMoveTo.Issue(onSurface)` for 2-D slots | `VehicleFightFromCoverNodesTests`: the creep stops on first sight (approach included) · one round, then the reverse to the given hide · a near miss sends it back · one exposure then Success · lane off = every existing rail green |
| **H-2** ✅ BUILT `2026-10-16` | `HullDownAttackRun` (C#-built since CE-1410: `Brains/HillAttackTrees.cs`; was `HullDownAttackRun.btree.json`) is ONE node — `VehicleFightFromCover` bound to `Params.fight` of the new block `HullDownRunConfig`; the curated resolver `HillAttackTankNodes.ResolveHullDownAttackRun` turns the commander's `HullDownAttackParams` into the lane run (baseline = given hide, slot + attack dir = lane, network id → `DesignatePacked`, one round, one exposure, reverse); `HullDownAttackParams` trimmed to 40 bytes; the 5 tank nodes, their deactivators, parser, constants and code tree deleted. ⚠ **Deviation from HA-1's sketch** *(`Sequence{Parallel(1){UntilTargetDown ‖ cycle}, reverse home}`)*: the cycle carries the designation (`DesignatePacked`, through the extracted `PostureNodes.Designate`) and backs into the given hide itself when nothing is left — so the tree needs no decorator, no Parallel and no second reverse node | `HillAttackNodeTests.CE304_TheCommandersPayload_LandsInTheRootSlot_AsTheLaneRun` (the real chain: event → ingress → resolver → root slot) · `SC_HA013_4` (the cycle node is resource-owning) · `HillAttackIntegrationTests` (the feature's own suite) · `CE472` / `BTreeCallShapeTests` / `HillAttackDtosTests` re-homed |
| **H-3** ✅ BUILT `2026-10-16` | `scenarios/demos/platoons-and-vehicles/ua-hill-attack` (basic-desert: four M1s south of the ridge, baseline y 140, firing line y 180; two idle T-72s north at y 380–395 inside the target area) + `run_hill_attack` in `scripts/utility-demo-check.py`; the runbook row | 📐 live, first run: PASS — 6 rounds, every one from y≈205 (crest 210: hull-down); 6 exposures, ONE round each; every finished exposure backed home nose-north (reverse); both T-72s dead at 136 s, no tank hit |
| **H-5** ✅ BUILT `2026-10-16` | ⚠ **found live in H-3: the pair did not crest TOGETHER** (12–20 s apart). 📐 Two causes, measured with a per-second probe: ① the wave members left their hides at different times; ② each first drove up to 80 m ALONG the baseline to the slot nearest its random firing slot (`Action_DispatchWaveWithTargets`, CE-202 scatter), arrived facing the wrong way and spent 10–15 s turning. ⭐ Built: ① ONE go time per wave — the commander holds the wave's orders until all are known and stamps `HullDownAttackParams.GoAt` = now + the slowest member's drive to its hide + 2 s settle; the resolver passes it as `VehicleFightFromCoverParams.HoldUntil`; `Hidden` does not drive out before it · ② the HIDE is where the tank already stands on the baseline (within 25 m of it; off it, the slot as before) — out diagonally to its lane, a straight reverse back. The firing-slot scatter and the slot masks are unchanged. Rejected: a two-step wave (send to hides, wait, release) — more commander tree surgery for what one shared time does; a per-tank "ready" handshake — cross-entity state the cycle does not hold | `HillAttackNodeTests.CE2230_H5_AWavesOrders_ShareOneGoTime_PastTheSlowestDriveToItsHide` (one go time; own spot; off-baseline ⇒ slot) · `VehicleFightFromCoverNodesTests.CE2230_H5_TheHullWaitsInItsHide_UntilTheWavesGoTime` — both red-proved · live `ua-hill-attack` ③b: 6 of 6 exposures crest with their mate within 6 s; both T-72s dead at 73 s (was 136 s) |
| **H-6** ✅ BUILT `2026-10-16` | 🔒 **User, `2026-10-16` (R-2023):** *"It is also important that for the next turn, the new tank pair appears at a different location than the previous one, so the enemy cannot aim and wait for the tank to reappear at the same place."* 📐 Before: the firing slot was random among the free ones, and a slot leaves the pool only when a tank DIES there, so the next pair could come up where the last one fired. ⭐ **Built — four parts, each forced by a measurement:** ① the commander remembers where the last TWO waves came up (`HillAttackMutableState.LastFireAlong` / `PrevFireAlong`, metres along the firing line; the state 120 → 192 bytes) — 📐 live, a pair once came back to its own spot two waves later, the wave between having fired nothing; ② `PickFiringPoint` scans candidates across every non-burned slot, shifted ± 0.4 of the slot pitch, in two tiers: only those ≥ 12 m (or the best the line allows) from the last pair and the mate survive, then the wave before (weight 1.5) decides, drawn at random among the near-best — unpredictable, never close (📐 a best-of-12 random draw landed 7.2 m off; one weighted score for both waves let the last pair slip to 8.8 m); ③ a pair needs distinct POINTS, not slots — the mate's slot is no longer blocked (📐 after a wave at both ends of a 3-slot line, the second tank was left 5.3 m from an end); ④ the lane creep starts AT the lane start and runs ON the lane line (`VehicleFightFromCoverNodes.LaneStatus`) — 📐 started 15 m short, on the diagonal from the hide, a tank crested up to ~10 m beside its commanded point. The demo's firing line is the full-height crest (x 232–318, 86 m; was 70 m — four earlier points plus the mate do not fit 12 m apart on 70) | `HillAttackNodeTests.CE2230_H6_ANewPair_NeverComesUpWhereTheLastPairDid` (40 waves on the demo's 86 m line: ≥ 10 m from the last pair, ≥ 6 m from the one before; ⚠ on a 70 m 3-slot line only the last-pair rule can be held — four earlier points plus the mate do not fit) · `CE2230_H6_AfterAPairAtBothEnds_TheNextPairStillFindsNewGround` (40 sim times, through the dispatcher) · `VehicleFightFromCoverNodesTests.CE2230_H6_FromAHideBesideTheLane_TheHullCrestsOnTheLane_NotBesideIt` — each red-proved (history ignored / mate's slot blocked / the old creep start) · live `ua-hill-attack` ⑥, three runs: PASS — nearest to the last pair 12.5–25.1 m, to the pair before 7.7–11.0 m; every other check green |
| **H-4** ✅ `2026-10-16` | the as-built folded into §0 and §2.2; the old tank run (§3.1–§3.2) moved to ⛔ HISTORY — §4 (the commander) stays live | — |

---

## Architectural Context

### Existing Engine Mechanisms Used

| Mechanism | Purpose in This Feature |
|---|---|
| `FastBTree` (`BrainTierBTree = 2`) | Sequential multi-phase logic for both commander and tank behaviors |
| `UnitRoster` / `UnitSubordinate` (Fdp.Core) | Native commander-subordinate relationships; no custom roster components |
| Node working-state occurrence slot (`BlueprintBlackboard{256,1024,4096,16384}` tier ladder) | Commander mutable working memory, allocated as an occurrence slot and projected at the slot's `PayloadOffset` |
| `AssignTacticalIntentEvent` | Top-down order dispatch from commander to subordinates |
| `TacticalIntentResolutionSystem` (Hrot.CGF) | Bridges intent strings to `AssignBehaviorEvent` via `ITacticalOrderMapper` |
| `BehaviorIngressSystem` (Fdp.Toolkits) | Atomically updates `BehaviorState`, resets BTree execution pointer, parses JSON params |
| `BehaviorFinishedEvent` | Native terminal-state notification from `BrainTickSystem` to mission layer |
| `LocomotionChannel` / `WeaponChannel` | CQRS actuator channels; behaviors write intents, muscle tier executes |
| `[WritesChannel]` attribute | Roslyn source generator emits failure-reset wrappers preventing zombie actions |
| `PathfindingBatchData` / `RaycastBatchData` | Pattern reference for the new EQS batch singleton |
| `SpatialGridData` singleton | Spatial hash grid on Muscle node, queried by the EQS solver |

### Invariants

- Behavior nodes never mutate physics transforms or ECS structure directly.
- All working state that does not fit in the root params occurrence slot is held in a node working-state occurrence slot in the Blueprint tier ladder.
- No custom channel types beyond the three standard CQRS actuator channels.
- No phantom/satellite entities. Spatial awareness is provided by the EQS infrastructure.
- No managed heap allocations in hot-path behavior nodes.

---

## Phase 1: EQS Infrastructure (Area Query System)

**Goal:** Provide a generic, reusable capability for Brain-tier AI to query which entities
of a given force affiliation are located inside a polygon area entity.

The organic `TargetMemory` component (capped at 4 entries, `PerceptionConstants.MaxTrackedTargets`)
cannot serve area-wide reconnaissance. Spawning dummy observer entities is an anti-pattern.
Instead, the engine's established batch-singleton pattern (`PathfindingBatchData`,
`RaycastBatchData`) is extended with a new `AreaQueryBatchData` singleton.

### 1.1 Batch Singleton Types

Three unmanaged types are defined in `Fdp.Toolkits` (in a new `Spatial/Eqs` sub-folder)
and registered in `GlobalComponentIds` at ID 202:

**`AreaQueryRequest`** — submitted by a Brain BTree node:
- `long RequestId` — uniquely identifies this request, constructed from entity index + batch slot.
- `Entity TargetAreaEntity` — the area polygon entity whose `EditablePolyline` bounds the query.
- `ForceId TargetForce` — filters results to entities with this force affiliation.
- `int SourceNodeId` — network source node, used by translators for routing.

**`AreaQueryResult`** — written by the EQS solver:
- `long RequestId` — matches the corresponding request.
- `bool IsReady` — set to true when the solver has written results.
- `int TargetCount` — number of enemies found.
- `int TargetGroupHandle` — integer handle into an unmanaged `EqsTargetPool`, analogous to
  the `RouteHandle` in pathfinding.
- `int SourceNodeId` — for network routing on ingress.

**`AreaQueryBatchData`** (component ID 202, singleton) — holds pre-allocated
`NativeArray<AreaQueryRequest>` and `NativeArray<AreaQueryResult>` buffers at a fixed
capacity (initially 64 requests). Identical layout pattern to `PathfindingBatchData`.

**`EqsTargetPool`** (companion unmanaged singleton) — a fixed-capacity inline pool
that holds packed `Entity` values for resolved targets, addressed by `TargetGroupHandle`.
This avoids managed `List<Entity>` and keeps the entire pipeline allocation-free.

### 1.2 AreaQueryBatchHelper

A static helper class in `Fdp.Toolkits`, identical in style to `PathfindingBatchHelper`:
- `RequestAreaQuery(EntityRepository, entity, targetAreaEntity, ForceId)` — appends to
  `AreaQueryBatchData.Requests` and returns the `RequestId` (or -1 if batch full).
  The `RequestId` is packed as `((long)entityIndex << 32) | (uint)batchSlot`. The
  explicit cast to `long` before the shift is mandatory — a 20-bit shift on a 32-bit
  `int` silently truncates any entity index above 4095.
- `GetAreaQueryResult(EntityRepository, requestId)` — polls `AreaQueryBatchData.Results`
  and returns the matching `AreaQueryResult` (or `default` if not ready).
- `GetTargetFromPool(EntityRepository, targetGroupHandle, index)` — retrieves the packed
  `Entity` at the given index from `EqsTargetPool`.

Pool chunk lifetime is managed globally by `AreaQueryInitializationSystem` (see 1.4),
which resets the entire pool at the start of each Brain frame. Behavior nodes never
call a manual free function.

### 1.3 AreaQuerySolverSystem (Muscle Tier, SoD Module)

An `IEcsModule` named `EqsModule` runs on the Muscle node using
`ExecutionPolicy.SlowBackground(10)`. It processes pending `AreaQueryRequest` entries
against a background snapshot.

The solver:
1. Iterates the `AreaQueryBatchData.Requests` array up to `Count`.
2. Resolves the polygon from `EditablePolyline` on the `TargetAreaEntity`.
3. Queries `SpatialGridData` with a bounding circle broadphase, then does a precise
   2D point-in-polygon test for each candidate.
4. Filters by `EntityInfo.ForceId` matching the requested `TargetForce`.
5. Allocates a chunk in `EqsTargetPool`, writes packed entity handles.
6. Writes the `AreaQueryResult` into `AreaQueryBatchData.Results` with `IsReady = true`.

The solver runs against a read-only snapshot; all writes go through the
`IEntityCommandBuffer` harvested on the main thread by `ModuleHostKernel`.

In a networkless single-process environment (Editor), the solver runs in the same process
and the result is available within a few frames (no network latency).

### 1.4 AreaQueryInitializationSystem (Brain Tier, CGF)

An `IEcsModuleSystem` registered in `Hrot.CGF` at `SystemPhase.PreInput`. It runs at
the start of each simulation frame to reset the EQS batch state, mirroring how
`RaycastBatchData.Count` is zeroed globally each frame.

Responsibilities:
- Resets `AreaQueryBatchData.Count = 0` to accept new requests for the upcoming frame.
- Resets the `EqsTargetPool` free list so all pool chunks are available for the solver.

Because `Condition_IsAreaQueryResolved` and `Action_DispatchWaveWithTargets` execute in
the same BTree tick once a result becomes ready, all target handles are consumed before
the next frame's reset. Behavior nodes therefore require no manual pool-free calls;
the initialization system provides automatic lifetime management without risk of leaking
unmanaged memory under BTree branch preemption.

The singleton lives on whichever node hosts the ECS world being queried. In a distributed
deployment the Brain node has its own `AreaQueryBatchData` replica maintained by the
network translator pair (see 1.5).

### 1.5 EQS Network Translators

Four translator classes in `Hrot.Network.NED`, mirroring the pathfinding translator pattern:

- `AreaQueryBrainEgressTranslator` — drains `AreaQueryBatchData.Requests` on the Brain
  node, converts entity handles to network IDs via `NetworkEntityMap`, publishes DDS
  topic `AreaQueryRequestBatch`, and clears the batch count.
- `AreaQueryMuscleIngressTranslator` — on the Muscle node, reads `AreaQueryRequestBatch`,
  maps network IDs to local entities, writes into the Muscle node's `AreaQueryBatchData`.
- `AreaQueryMuscleEgressTranslator` — after the solver runs, drains completed results on
  the Muscle node, packages target entity IDs as network IDs, publishes
  `AreaQueryResponseBatch`.
- `AreaQueryBrainIngressTranslator` — on the Brain node, reads `AreaQueryResponseBatch`,
  maps network IDs back to local entities, writes `TargetGroupHandle` entries into
  `EqsTargetPool`, writes `AreaQueryResult` into `AreaQueryBatchData.Results`.

---

## Phase 2: Hill Attack Data Contracts

**Goal:** Define the unmanaged DTOs that govern both behaviors' memory layouts, fitting
all static configuration within the behaviour's root params occurrence slot
and all mutable working state into a node working-state occurrence slot in the Blueprint tier ladder.

### 2.1 Commander DTOs

**`PlatoonHillAttackParams`** (52 bytes):
- Firing line segment: `StartX`, `StartY`, `EndX`, `EndY` (16 bytes).
- Baseline segment: `BaselineStartX`, `BaselineStartY`, `BaselineEndX`, `BaselineEndY`
  (16 bytes).
- Attack trajectory: `AttackDirX`, `AttackDirY`, `TankSpacing` (12 bytes).
- Target area: `TargetAreaEntity` (`Entity`, 8 bytes).

**`PlatoonHillAttackBlackboard`** — single-field wrapper used as `TBlackboard` type in
the `BTreeBuilder` expression-binding overloads. Contains one field: `Params`.

**`HillAttackMutableState`** (a node working-state occurrence slot, keyed `{fqn}@{offset}@{slotKey}` in the Blueprint tier ladder):
- `int TotalSlots` — computed from segment length / `TankSpacing`.
- `byte CurrentWave` — 0 or 1.
- `long CachedEqsRequestId` — stores the request ID between `Action_RequestAreaQuery`
  and `Condition_IsAreaQueryResolved`.
- `int CachedTargetGroupHandle` — stores the `TargetGroupHandle` from the EQS result
  between `Condition_IsAreaQueryResolved` and `Action_DispatchWaveWithTargets`;
  initialized to -1.
- `ushort BurnedSlotsMask` — permanently blocked firing-line slot indices (wrecks).
- `ushort WaveUsedSlotsMask` — firing-line slots occupied in the current wave.
- `ushort BaselineReservedMask` — baseline slots currently reserved by live tanks.
- `int ActiveAttackerCount` — number of tanks currently executing the attack run.
- `fixed long ActiveEntityPacked[8]` — packed entity handles (SoA, decoupled from `UnitRoster`).
- `fixed byte ActiveSlotIndex[8]` — firing-line slot index per attacker.
- `fixed byte ReturnBaselineSlotIndex[8]` — baseline slot index per attacker.
- `fixed byte HasStartedRun[8]` — per-attacker flag initialized to 0 at dispatch time;
  set to 1 by `Condition_IsWaveCompleted` the first tick it observes the attacker's
  `BehaviorState.ActiveBehaviorHash` matching `HullDownAttackRun`. Only after this flag
  is 1 does a subsequent hash mismatch indicate a completed retreat. Prevents false
  completion detection during the one-frame window while `TacticalIntentResolutionSystem`
  and `BehaviorIngressSystem` process the `AssignTacticalIntentEvent`.

The SoA arrays use 8 entries because the maximum wave size is
`UnitRoster.MaxSubordinates / 2 = 8` (odd-indexed or even-indexed roster entries from
a 16-subordinate platoon).

### 2.2 Subordinate Tank DTOs

**`HullDownAttackParams`** (48 bytes since `CE-2230` H-5 — `GoAt` (double, the wave's go time) at offset 40; `MaxRounds` / `RoundsFired` / `LastObservedAmmo` removed in H-2):
- Firing slot: `SlotX`, `SlotY` (8 bytes).
- Baseline slot: `BaselineX`, `BaselineY` (8 bytes).
- Attack direction: `AttackDirX`, `AttackDirY` (8 bytes).
- Kinematic limits: `ApproachSpeed`, `CreepSpeed` (8 bytes).
- Assigned target: `TargetNetworkId` (`long`, 8 bytes) — the network-stable replication
  ID of the assigned target. Resolved to a local ECS `Entity` via `NetworkEntityMap`
  inside behavior nodes at runtime; the unmanaged params struct never stores a local
  generational entity pointer.

⛔ **`HullDownAttackBlackboard`** — removed (`CE-2230` H-2); the run's block is `HullDownRunConfig { fight }` (§0). ⚠ The baseline coordinates are the tank's HIDE: since H-5 the spot it already stands on when within 25 m of the baseline, else the slot (§0.5).

### 2.3 Architectural Notes on 1D Slot Parameterization

Firing-line and baseline slots are never pre-computed as Cartesian coordinates. They are
stored as 1D indices into the segment. Absolute coordinates are computed just-in-time
during dispatch using linear interpolation:

    t = slotIndex / (float)(TotalSlots - 1)
    X = Lerp(SegmentStartX, SegmentEndX, t)
    Y = Lerp(SegmentStartY, SegmentEndY, t)

This eliminates the need for `fixed float` arrays in the working state, dramatically
reducing the memory footprint and simplifying randomization to a bitmask operation.

Randomization of firing-line slot assignment: a random available bit index is selected
from `~(BurnedSlotsMask | WaveUsedSlotsMask)` (constrained to `TotalSlots`).

Baseline slot assignment per attacker: the commander iterates all baseline indices and
picks the one closest (by Euclidean distance-squared) to the assigned firing slot, from
those not already reserved in `BaselineReservedMask`.

⭐ **As built (`CE-2118`, `2026-10-07`, C# commander):** `BaselineReservedMask` is in the FIRING-LINE slot
space (`TotalSlots` bits). The staging dispatch (`DispatchAllToBaseline`) spaces tanks by ROSTER count and
therefore **reserves nothing** — only a returning attacker reserves the slot it was given. ⛔ HISTORY: staging
used to set one bit per roster index, which filled the mask whenever the platoon outnumbered the slots and made
every attacker of a wave return to the same slot (`CE-460`). ⚠ The blueprint twin
(`PlatoonHillAttackBpAuthoring.BuildOrderAll`) still does that, by user ruling.

---

## Phase 3: HullDownAttackRun Behavior (Subordinate Tank)

**Goal:** Implement the subordinate tank behavior and its tactical intent mapper.

⭐ **`CE-2230` — the run is §0's: ONE node, the vehicle exposure cycle in its lane mode** (`HullDownAttackRun.btree.json` → `VehicleFightFromCover` bound to `HullDownRunConfig.fight`, filled by `HillAttackTankNodes.ResolveHullDownAttackRun`). ⛔ The four-phase topology and its five bespoke nodes are in **⛔ HISTORY** at the bottom.

### 3.3 ITacticalOrderMapper: HullDownAttackMapper

Registered in `TacticalIntentMapperRegistry` in `Hrot.CGF`. Maps the intent string
`"HullDownAttack"` to an `AssignBehaviorEvent` targeting the `HullDownAttackRun` behavior
name, passing `JsonParams` through unchanged.

The mapper checks that the entity has `TkbIdentity` with a tank entity type before
mapping. Non-tank entities silently return `false`, leaving the intent unhandled.

---

## Phase 4: PlatoonHillAttack Behavior (Commander)

**Goal:** Implement the platoon commander behavior that orchestrates the full hill attack.

### 4.1 Behavior Summary

The commander receives static geometry parameters (firing line, baseline, attack direction,
tank spacing, target area) and drives the platoon through:

1. **Preparation** — compute slot counts; dispatch all subordinates to baseline staging
   positions; wait until all are staged.
2. **Attack loop (infinite until area cleared)** — alternating waves:
   a. Request EQS area query.
   b. Poll for EQS result; terminate the loop if 0 targets remain.
   c. Distribute targets (round-robin) and randomized firing/baseline slots to the active
      wave; dispatch `AssignTacticalIntentEvent` ("HullDownAttack") for each tank.
   d. Monitor the wave until all dispatched tanks have finished their run or died.
   e. Toggle the wave index.

If a tank is knocked out mid-wave, its firing slot is permanently burned
(`BurnedSlotsMask`) and its baseline slot is freed (`BaselineReservedMask`).
The SoA tracker detects it via `CombatLife.IsAlive` (`Fdp.Toolkit.Combat`) with O(1)
swap-remove.

> ⭐ **`CE-466` (`2026-09-30`) — "alive" means `Health.Current > 0`, not ECS existence.** Since the `CE-267`
> revert (`2026-09-13`) a knocked-out unit keeps its body in the world, so `EntityRepository.IsAlive` stays true
> for it. `CombatLife.IsAlive(view, e)` is both halves: the entity exists **and**, if it has `Health`, HP is
> above zero. Used at every doctrine site that means combat death — dispatch to baseline, the arrived check
> (a knocked-out tank counts as arrived), wave candidates, the target and the attacker tracker — and by the tank's
> `Action_AimAndFireSpecific` (a knocked-out target ends the engagement). The target AREA stays a plain existence
> check: an area is not a unit. ⛔ HISTORY: every one of these used `IsAlive`, which after the revert could no
> longer see a knocked-out tank — the "burn the slot" branch was unreachable. Rails: `CE466_*` in
> `HillAttackNodeTests`.

When no targets remain, the Repeater propagates `NodeStatus.Failure`; a `ForceSuccess` around it turns that normal exit
into Success, the commander sends every subordinate back to its baseline staging slot (`Action_DispatchAllToBaseline`
again) and waits for arrival (`Condition_AreAllAtBaseline`), then the tree ends with Success and `BrainTickSystem`
publishes `BehaviorFinishedEvent`.

> ⭐ **`CE-459` (`2026-09-30`) — why the return is explicit.** Measured live (`hill-attack-close`, `--mode all`): before
> `CE-449` the platoon ended "on the baseline" only because a finished tree RE-RAN from its root, and the re-run's
> `DispatchAllToBaseline` re-staged every tank. `CE-449` made finishing terminal (user ruling), so nothing re-staged the
> platoon and it stopped wherever the last retreat left it. The return is now a step of the doctrine, not a side effect.

### 4.2 BTree Topology

```
Sequence
  Action_CalculateSegments          // computes TotalSlots, inits masks
  Action_DispatchAllToBaseline      // sends MoveToLocation intent to all subordinates
  Condition_AreAllAtBaseline        // blocks until all tanks report NavigationStatus.Result == Arrived
  ForceSuccess                      // CE-459: area clear (the loop's Failure) is the normal exit
    Repeater(-1)
      Sequence
        Action_RequestAreaQuery       // submits EQS request; caches RequestId in mutable state
        Condition_IsAreaQueryResolved // polls batch; Running->Success (targets found) / Failure (0 targets)
        Action_DispatchWaveWithTargets // distributes targets + slots, dispatches HullDownAttack intents
        Condition_IsWaveCompleted     // blocks until all active attackers done/dead
  Action_DispatchAllToBaseline      // CE-459: return every subordinate to its baseline staging slot
  Condition_AreAllAtBaseline        // CE-459: wait until all are back, then the behaviour finishes
```

### 4.3 Node Attribute Requirements

| Node | Attribute |
|---|---|
| `Action_CalculateSegments` | `[SharedAiAction]` (4-arg: `ref PlatoonHillAttackParams`, `ref HillAttackMutableState` from its own occurrence slot, `ref BehaviorTreeState`, `ref BTreeContext`) |
| `Action_DispatchAllToBaseline` | `[SharedAiHeavyAction]` |
| `Condition_AreAllAtBaseline` | `[SharedAiCondition]` (reads UnitRoster + NavigationStatus via repo) |
| `Action_RequestAreaQuery` | `[SharedAiHeavyAction]` (writes CachedEqsRequestId) |
| `Condition_IsAreaQueryResolved` | `[SharedAiHeavyCondition]` |
| `Action_DispatchWaveWithTargets` | `[SharedAiHeavyAction]` |
| `Condition_IsWaveCompleted` | `[SharedAiHeavyCondition]` |

### 4.4 Wave Dispatch Algorithm

For wave dispatch, the commander iterates `UnitRoster.Count`. Wave assignment is derived
from the stable `Entity.Index % 2` of each subordinate entity — NOT from the volatile
roster position `i`. When `UnitHierarchySystem` compacts the roster on entity destruction,
survivors shift left and their roster indices change, but their `Entity.Index` values
are immutable for the entity's lifetime. Using roster index parity would corrupt the
wave doctrine after any tank death.

⭐⭐ **CE-3891 (`2026-12-27`, user-approved) — the wave is the tank's RANK among the LIVE tanks, not its index parity.**
`LiveRank` = the count of live subordinates with a smaller `Entity.Index` (still stable across roster compaction);
rank % 2 picks the wave. If `roster.Count <= 3` or fewer than 2 tanks live, all live tanks go in every wave.
No live tank left ⇒ the dispatch FAILS ⇒ the wave loop breaks and the platoon returns to its baseline.
📐 Why: `tests/hill-attack-close`'s tanks (that scenario RETIRED `2026-12-27` by the user, with `tests/hill-attack` kept only as a test fixture — flat Berlin had no hill; `ua-hill-attack` is the hill attack's scenario) were entities 1, 13, 19 (+1) — all ODD ⇒ wave 0 was always empty, an empty
wave "completed" at once and the Repeater re-dispatched every tick (1 755 of 1 758 dispatches had `attackers=0`).

⛔ *SUPERSEDED:* ~~A tank with `subordinate.Index % 2 == 0` belongs to wave 0; `% 2 == 1` belongs to
wave 1. If `roster.Count <= 3` all tanks are dispatched in a single wave (no alternation).~~

For each dispatched tank:
- Select a random firing slot from `~(BurnedSlotsMask | WaveUsedSlotsMask)`.
- Find the closest unreserved baseline slot using distance-squared comparison.
- Update `WaveUsedSlotsMask` and `BaselineReservedMask`.
- Record the tank and its slots in the SoA tracker.
- Compute JIT coordinates via linear interpolation.
- Query `NetworkIdentity.NetworkId` for each assigned target entity to obtain the
  network-stable ID; serialize it as `TargetNetworkId` in the JSON payload (never
  use the local packed entity handle, which is invalid across the network boundary).
- Publish `AssignTacticalIntentEvent { IntentId = "HullDownAttack", JsonParams = ... }`.
- Reset `state.CachedTargetGroupHandle = -1`. Pool chunk cleanup is automatic via
  `AreaQueryInitializationSystem` at the start of the next frame.

After dispatch, toggle `CurrentWave`.

### 4.5 Wave Completion Check

`Condition_IsWaveCompleted` iterates the SoA tracker backwards:
- If `!CombatLife.IsAlive(attacker)` (knocked out or gone — `CE-466`): permanently set `BurnedSlotsMask` bit; clear
  `BaselineReservedMask` bit; swap-remove the entry from the SoA arrays.
- If alive and `HasStartedRun[i] == 0`: check if
  `BehaviorState.ActiveBehaviorHash == HullDownAttackRun` hash. If so, set
  `HasStartedRun[i] = 1`. Do NOT remove the entry yet — the tank has just started.
  If the hash still doesn't match this tick, do nothing (intent is still in flight
  through `TacticalIntentResolutionSystem` / `BehaviorIngressSystem`).
- If alive and `HasStartedRun[i] == 1`: check `BehaviorState.ActiveBehaviorHash` — if
  it no longer matches the `HullDownAttackRun` hash, the run has finished (tank
  completed the retreat or aborted via overshoot). Swap-remove the entry; clear
  `BaselineReservedMask` bit.

Returns `NodeStatus.Success` when `ActiveAttackerCount == 0`.
Returns `NodeStatus.Running` otherwise.

---

## Phase 5: TKB Blueprint and Integration Validation

**Goal:** Ensure the commander entity carries the required ECS components and validate
end-to-end behavior correctness through scenario-based integration tests.

### 5.1 TKB Blueprint Requirements

The commander entity blueprint (TKB definition) must include:
- `BehaviorState` — carries `ActiveBehaviorHash`, which locates the root params occurrence slot (`RootParamsAccess.KeyFor`); already present on AI entities.
- A `BlueprintBlackboard{256,1024,4096,16384}` tier component (chosen by the partition allocator) — holds the `HillAttackMutableState` node working-state occurrence slot.
- `UnitRoster` — commander-subordinate hierarchy (already standard on platoon commanders).
- `TargetMemory` — required if the commander also has a perception role; not needed for
  hill attack commander logic itself.

Subordinate tank entities must include:
- `BehaviorState`, plus a `BlueprintBlackboard*` occurrence-store tier component (the root tree
  cursor and the behaviour's params are keyed slots inside it, not components of their own)
- `LocomotionChannel`, `WeaponChannel`
- `NavState` (for `ReverseAllowed` support in reverse locomotion)
- `NavigationStatus` (CQRS feedback component read by `Condition_AreAllAtBaseline`;
  replicated to the Brain node from the Muscle tier)
- `TargetMemory` (for `Condition_HasTarget` evaluation)
- `UnitSubordinate` (linking back to the commander)

### 5.2 Integration Validation

A scenario-based integration test in `Hrot.SimHost.Tests` or `Hrot.CGF` tests should:
1. Spawn a 4-tank platoon with 1 commander in a test zone.
2. Assign the `PlatoonHillAttack` behavior to the commander with valid geometry params.
3. Spawn 2 enemy entities inside the target polygon area.
4. Run the simulation for N frames and verify:
   - All subordinates receive and execute `HullDownAttackRun` with distinct firing slots.
   - Both enemies are engaged (weapon channel events observed).
   - After all enemies are eliminated, `BehaviorFinishedEvent` is published for the commander.
   - No duplicate slot assignments (bitmask invariant).
5. Test the destruction case: kill one tank mid-wave and verify the slot is burned and
   the wave still completes with the surviving tanks.

---

## Architectural Decisions

| Decision | Rationale |
|---|---|
| EQS uses `NativeArray` batch singleton, not managed components | Consistent with `PathfindingBatchData`/`RaycastBatchData`; zero GC pressure; no structural ECS mutations |
| 1D slot indices stored, not 2D coordinates | Eliminates `fixed float` arrays; bitmask suffices for 16 slots; JIT interpolation at dispatch |
| SoA tracker decoupled from `UnitRoster` | `UnitHierarchySystem` compacts `UnitRoster` on entity destruction; SoA tracker remains stable |
| Node working-state occurrence slot reused (not a new component) | Preserves the 256 component-type budget |
| Wave assignment by the rank among LIVE tanks by `Entity.Index` (CE-3891; was `Entity.Index % 2`), not roster index | `UnitHierarchySystem` compacts `UnitRoster` on death, shifting indices; `Entity.Index` is immutable for the entity lifetime |
| `HasStartedRun` flag guards wave completion | `AssignTacticalIntentEvent` takes one frame to propagate through ingress pipeline; a premature hash check would falsely signal completion before the behavior starts |
| `Action_AbortEngagement` no-op in BTree | Guarantees `Action_ReverseToBaseline` runs even when `Action_CreepToAndBeyondSlot` fails on overshoot; avoids stranded tanks |
| `Repeater(-1)` terminates on child Failure | Standard FastBTree semantics; zero custom termination logic |
| `ReverseAllowed` flag on locomotion params | Delegated to muscle tier kinematics; cognitive tier writes intent only |
| `NavigationStatus` for baseline arrival check | `NavState` is Muscle-tier-only; Brain reads the CQRS feedback replica `NavigationStatus` |
| `TargetNetworkId` in `HullDownAttackParams` | Local ECS entity handles are node-local and invalid across network boundary; network ID is resolved at runtime via `NetworkEntityMap` |
| `AreaQueryInitializationSystem` owns pool lifetime | Prevents unmanaged pool leaks on BTree branch preemption; no manual free calls in behavior nodes |

---

## Phase 6: JSON Authoring DTO and ParseParams Delegate

**Goal:** Bridge the mission authoring tier (WGS-84 geodetic coordinates, network entity
IDs) to the simulation tier (`PlatoonHillAttackParams`, ENU Cartesian floats, local ECS
handles) without leaking managed or network-aware types into the behavior hot path.

### 6.1 Managed JSON DTO

`PlatoonHillAttackParamsJsonDto` lives in `Hrot.Map.Definitions.Behavior`. It exposes
five geographic parameters authored via the mission editor:
- `FiringLineStart`, `FiringLineEnd` — `PickableGeoPoint` values (map-pickable clicks).
- `BaselineStart`, `BaselineEnd` — `PickableGeoPoint` values.
- `TankSpacing` — float, default 30f.
- `TargetAreaNetworkId` — ⭐ an `EntityRef` *(`2026-10-03`, [DESIGN_Entity_Reference](../../blueprints/DESIGN_Entity_Reference.md))*:
  the TYPE makes it pickable and remapped at scenario load; `[MapPickableEntity("tactical_graphics")]` only narrows the
  picker to area overlay entities. ⛔ SUPERSEDED: *"long, decorated with `[RemapNetworkId]`"* — that attribute is deleted.

The attack direction is NOT a user-authored field. It is computed at parse time as the
left-hand perpendicular of the normalized firing line vector so the facing is always
consistently derived from line geometry.

### 6.2 ParseParams Delegate

`ParsePlatoonHillAttackParams(string json, byte* ptr, IGeographicTransform, NetworkEntityMap)`
is a static unsafe method placed alongside the BTree node definitions. It runs on the
cold ingress path only (never in the BTree tick hot path).

Responsibilities:
1. Deserialize `PlatoonHillAttackParamsJsonDto` from JSON.
2. Convert all four `PickableGeoPoint` values to ENU Cartesian via `geoTransform.ToCartesian`.
3. Compute `AttackDir` as the left-hand perpendicular of the normalized firing line vector.
4. Resolve `TargetAreaNetworkId` to a local ECS entity via `NetworkEntityMap`
   (writes `Entity.Null` on failure; does not throw).
5. Write the fully populated `PlatoonHillAttackParams` directly to the root params slot
   memory region via `Unsafe.Write(ptr, p)`.

### 6.3 Registry Binding

In `AiBehaviorFactory`, the `PlatoonHillAttack` `BehaviorDefinition` binds the delegate
as a closure capturing DI-injected `geoTransform` and `entityMap`:

```
ParseParams = (json, ptr) => ParsePlatoonHillAttackParams(json, ptr, geoTransform, entityMap)
```

`geoTransform` and `entityMap` are injected into `AiBehaviorFactory` at construction
time from the DI container.

## ⛔ HISTORY

### ⛔ §3.1–§3.2 — the pre-`CE-2230` tank run *(SUPERSEDED `2026-10-16` by §0; the nodes are deleted — do not quote as current)*

#### 3.1 Behavior Summary

The `HullDownAttackRun` behavior drives a single tank through a four-phase attack run:

1. **Approach** — navigate at `ApproachSpeed` toward the rough firing slot.
2. **Creep and Scan** — slow tactical creep along the attack direction vector, continuing
   past the rough slot until the assigned target enters line of sight. If the tank
   overshoots the slot by more than a defined tactical limit (default 50 m) without
   acquiring the target, `Action_CreepToAndBeyondSlot` returns `NodeStatus.Failure`,
   aborting the engagement attempt. The BTree topology guarantees `Action_ReverseToBaseline`
   still executes via an overshoot fallback node (see 3.2).
3. **Engagement** — halt forward movement, aim, and fire at the specific assigned target.
4. **Retreat** — reverse to the assigned baseline slot using `ReverseAllowed`.

Phases 1 and 2 are handled by a single action (`Action_CreepToAndBeyondSlot`) with an
internal distance check, interrupted by a `Selector` the moment `Condition_HasTarget`
succeeds. The tank never scans opportunistically. `Condition_HasTarget` resolves
`p.TargetNetworkId` to a local ECS entity via `NetworkEntityMap`, then scans
`TargetMemory` for that entity.

#### 3.2 BTree Topology

```
Sequence
  Selector
    // Engagement path: creep until target visible, then fire
    Sequence
      Selector
        Condition_HasTarget          // succeeds when assigned target is in TargetMemory
        Action_CreepToAndBeyondSlot  // Running while creeping; Failure when overshoot limit exceeded
      Action_AimAndFireSpecific      // [WritesChannel(Weapon)]
    // Overshoot fallback: engagement path failed; proceed unconditionally to reverse
    Action_AbortEngagement           // always returns NodeStatus.Success immediately
  Action_ReverseToBaseline           // [WritesChannel(Locomotion)] — guaranteed to run
```

The outer `Selector` has two children. The first (the engagement `Sequence`) succeeds
when a target was found and fired upon. If it fails for any reason — including
`Action_CreepToAndBeyondSlot` returning `Failure` on overshoot — the second child
`Action_AbortEngagement` succeeds immediately, ensuring the outer `Selector` always
succeeds and `Action_ReverseToBaseline` always executes.

The Roslyn-generated failure-reset wrapper on `Action_CreepToAndBeyondSlot` (via
`[WritesChannel(Locomotion)]`) clears the `LocomotionChannel` automatically whenever the
action is preempted or returns `Failure`.

`Action_AbortEngagement` is a trivial one-line node with no channel writes:
`return NodeStatus.Success;`

`Action_AimAndFireSpecific` resolves `p.TargetNetworkId` via `NetworkEntityMap` to a
local `Entity`, writes it to `WeaponChannel`, then returns `NodeStatus.Running` while
the weapon channel reports the engagement in progress. It returns `NodeStatus.Success`
when either the weapon channel confirms the engagement concluded OR
the target is knocked out (`!CombatLife.IsAlive`, `CE-466`) — because standard executors do not natively detect target
destruction and would leave the node stuck in `Running` indefinitely.

`Action_ReverseToBaseline` writes the reverse locomotion intent to `LocomotionChannel`.
It returns `NodeStatus.Running` while `LocomotionChannel.Status == NodeStatus.Running`
and `NodeStatus.Success` when `LocomotionChannel.Status == NodeStatus.Success`.

