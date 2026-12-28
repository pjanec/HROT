<!--STATUS
state: LIVE
updated: 2026-12-24 (CE-6605 R-4437 — a march to an objective in the works stays in and files) · 2026-11-21 (§7.9 after a broken contact, CE-2466, R-2140 — DESIGN) · 2026-10-21 (§5b.2 amended: a carrier that cannot move stands for its squad, CE-2347/CE-2348) · 2026-10-13 (§7.8 the three demos and their HTTP checks; §7.5–§7.7 approved, not built)
build-state: S1 BUILT 2026-10-11 (as-built §3.6) · S2 BUILT 2026-10-11 (as-built §4.7) · S3 §6.1 SquadMarch BUILT 2026-10-12 (as-built §6.1a) · embark §5 and formations §6 are MEASUREMENTS
current-answer: §5a the squad Dismount drill (I-2d, BUILT 2026-10-12, as built §5a.1) · §3.6 S1 as built · §2a the squad's shared contacts (where, who writes, who reads) · §3 S1 (the generic squad manoeuvre runner + suppress-and-manoeuvre) · §4 S2 (react to contact — §4.0 claims, §4.1–§4.3 diagrams, §4.4 the alert hop by hop, §4.5 decisions, §4.6 acceptance) · §5 embark/disembark as measured · §6 formations as measured + §6.1 the simple squad formation (SquadMarch) + §6.1a as built · §7 the unit commander (R-272 (behaviors)): §7.1 the build, §7.2 leader down (approved), §7.3 as built, §7.4 L4 casualty care (K1–K6 ruled, R-2012) · §7.5 casualty care coordination + the rescue decision (DESIGN, approved R-2013, not built) · §7.6 fire and movement (DESIGN, approved, not built) · §7.7 danger-area crossing (DESIGN, approved R-2014, not built) · §7.8 the three demos and their HTTP success checks (DESIGN, not built)
stale-below: nothing
known-rot: ⛔ 2026-10-27 (CE-1410, R-1042): the shipped trees named here as `*.btree.json` (Library/Sop · Library/Tactics · Demos/HillAttack) are C#-built since — `Hrot.AI.Behaviors/Brains/{BasicInfantrySop,BasicSquadSop,BasicPlatoonSop,BasicVehicleSop,CivilianInertPilotSops,LibraryTactics,DangerCrossing,HillAttackTrees}.cs`, same names, ids and AssetIds (blueprints/DESIGN_Behavior_Self_Registration.md §10d); `.btree.json` is what the EDITOR saves. Read the file paths below as history. · S1-C was a geometric flank point in the first draft (same day) — measured unsafe (off-mesh moves fail forever) and replaced by an EQS query — first on the lead assault member, then on the LEADER with slot 0 = that member (a leader may own EQS queries like any unit). DESIGN_Operations_Behaviour_Catalogue.md §4/§7 say the embark/eject executors are "not registered on CGF" — eject IS registered there (CgfLogicPack.cs:184); embark is registered nowhere (§5 here)
known-conflict: none
related-designs:
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — §14 (R-4423): the DroneStrike play — a drone HQ coordinating its drones on this runner (DW-20)
  - DESIGN_Open_Field_Suite.md — OF1 / OF5 judge react to contact (S2-D, R4) on open ground; its C-1 claim is about this design's hold
  - ../minefields/DESIGN_Minefields.md §9b — OWNS the "under fire" place-knowledge kind (R-2140) that §7.9's rules R1, R3 and R4 write and read: one store with the shelled area
  - DESIGN_Urban_Fight_Suite.md — OWNS the urban fight suite: squad v squad scenarios in a town that judge these plays for realism
  - docs/blueprints/Architect_Question_102_Responsive_Fighting_Reflexes.md — (behaviors) G: every squad type gets BasicSquadSop; a lasting contact escalates to SuppressAndManeuver; F scores the flank routes
  - docs/DESIGN_Entity_Brain_View.md — the Brain tab reads SquadDrillTrace; the play writers also write the per-unit brain journal (BV-14)
  - docs/blueprints/Architect_Question_96_Movement_Under_Fire.md — ASKED 2026-10-20: how one soldier moves under fire (rush speed, gait mid-move, the drop) — §7.6's rush and its missing prone
  - docs/designs/group-maneuvers/DESIGN_Platoon_Attack_Defend_Clear.md — four new squad plays (SupportByFire, IsolateBuilding, FollowAndSupport, SquadDefend) beside the built drills, and the per-role jobs in each
  - docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md — a platoon ordering squads via SquadManeuverRunner.Order's helper; the squad pool feeds the staff's SPOT
  - docs/OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — OWNS SquadFastRope, SquadAirborneExit (the jumpmaster) and AssembleAfterDrop, started by new SOP rows on the carrier's Roping / Dropping phase
  - docs/designs/indirect-fire/DESIGN_Indirect_Fire.md — OWNS mortars and artillery: BatteryFireMissionPlay — one more ISquadPlay, with MemberOrderKind.FireAtPoint
  - docs/DESIGN_Entity_Interactions.md §7.5 — OWNS the team carry (R-2017): two men stretcher a casualty; the squad's casualty care (§7.4) may choose it instead of a drag
  - docs/designs/air-attack/DESIGN_Air_Operations.md — OWNS SquadEmbark, the squad SOP's Ride / dismount-on-Unloading rows and the rescue mission tree (R-2015) — beside §5a's SquadDismount
  - docs/DESIGN_Utility_AI_Demo_Scenarios.md — OWNS the ua-* demo programme and scripts/utility-demo-check.py; its §10.3 ua-danger-crossing is the single-soldier demo whose route §7.8.4's squad demo reuses
  - ../../DESIGN_Injury_States.md — OWNS the injury states (CE-2155) that L4 casualty care waits for
  - docs/DESIGN_Orders_Params_Entity_Classes.md — D2 (CE-2141, §7): the order behaviours InfantrySquadMove / Hold / Attack are front doors to this file's plays; every drill's orders to its members are RELEASED when the commander's run ends (not at a pause); a unit member gets Order.* (A4)
  - docs/blueprints/Architect_Question_90_Unit_Orders_Carry_Capacity.md — OWNS R-273 (behaviors) — an order to a squad is resolved by the squad (A2), drills order member UNITS by kind (A4), an ended drill clears its members (A5)
  - docs/DESIGN_Operations_Behaviour_Catalogue.md — OWNS which operations need squads (§3 taxonomy, §11 the review and S1–S3 order this file builds)
  - docs/designs/group-maneuvers/Squad_Coordination_Design_v1_1.md — OWNS what the squad layer is (5 primitives, the 6 manoeuvre tables, the perception merge); this file only RUNS them
  - docs/designs/group-maneuvers/DESIGN_Squad_Wiring.md — OWNS where the squad layer runs on CGF and the first runner (§6 BoundingOverwatch, CE-3162) this file generalises
  - docs/DESIGN_Decision_Layer.md — OWNS the task / SOP slots, the reaction gate and ROE that S2 plugs into (§4)
  - docs/DESIGN_Sensors_And_Doctrine.md — OWNS SensorChange and the SOP wake (§7.3) S2 extends with squad-level edges
  - docs/DESIGN_Entity_Interactions.md — OWNS embarkation (§7, R-224, CE-3110); §5 here is its measured state; §7.4.10 OWNS the carrier's PickUp / PutDown and the library CarryCasualty that §7.4 L4 casualty care orders
  - docs/designs/navig-2/Navigation_Design_v2_0.md — names a "formations" design that was never written (:1040, :1666); §6 here is the measured state
  - docs/DESIGN_Ownership_Groups_And_Grants.md — OWNS who owns a composite unit's position (R-175, §4 D-8) and CE-514 (derive it from the members), which §7 builds
  - docs/designs/commander-subordinates/DESIGN.md — OWNS UnitRoster / UnitSubordinate and the FormationController/Follower refactor (Phase 2) §6 measures
  - docs/designs/eqs-2/EQS_Design_v1.3_final.md — OWNS the cover query and its publish policies; §17.6.1 is what the squad plays' one-shot cover queries measured (§7.6.2)
  - docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md — the programme for later (CE-2162) that gives the Watch / overwatch / march orders a facing (LD-3) — §7.7.6's "no facing control exists"
  - ../../DESIGN_Civilians_And_Crowd_Control.md — CV-5 keeps crowds out of the squad layer (no UnitRoster); CV-11's police line uses SquadMarch's Line formation.
  - docs/designs/group-maneuvers/DESIGN_Building_Clearing.md — OWNS the building-clearing drill (Battle Drill 6: stack, breach, points of domination, sectors, controlling and searching civilians, room order) — a play on this runner (kind 5, the StackAndRoomEntryManeuver stub)
  - docs/DESIGN_Temperament_And_Stress.md — OWNS combatants' temperament (Nerve, Aggression, Resolve, Discipline) and live stress; the squad leader nearby calms; the break is the one reaction StayOnTask does not refuse (lean TS-6)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — the platoon defence and attack whose squads run this design's drills
-->

# Squad tactics — the runner, react to contact, and what embark / formations can carry

🔒 *User, `2026-10-11`: "Ok to both questions. Before you start building a design with diagrams is required. And measurement of what
you do not know. And pls explain how s2 will work. And measure the embark/disembark and whether it works and whether it can be used and
how it works. Also how formations work and if they can be used for squad marching and whether they work at all. No handoffs to backend."*
⇒ the behaviors lane builds all of it, cross-lane edits named in each commit.

## 1. INVENTORY *(2026-10-11 — codebase-memory graph (MCP, then its CLI when the server dropped) + grep + three read-only sweeps)*

| query | total | result |
|---|---|---|
| `search_graph name_pattern=".*Maneuver$" label=Class` | 6 | BoundingOverwatch, DangerAreaCrossing, HillCrestHullDown, StackAndRoomEntry, SuppressAndManeuver, TravellingOverwatch — all static tables in `Fdp.Toolkits/Squad/Maneuvers/` |
| `search_graph name_pattern=".*Maneuver.*" label=Interface` | **0** | the six share no interface |
| `search_graph name_pattern=".*(Maneuver\|Squad\|Formation\|Bounding\|Overwatch).*" label=Class` | 81 | squad state, 6 systems (4 with no production caller — §3.1), primitives, formation types |
| `search_graph name_pattern="^(Flank\|TakeCover\|FallBack\|Suppress\|AdvanceAndAttack\|CloseToThrow)$" label=Method` | 6 | the member-level nodes (`EqsTacticsNodes`, `PostureNodes`) |
| `search_graph name_pattern=".*Formation.*(System\|Executor\|Controller\|Follower)$"` | 4 | `FormationController`, `FormationFollower`, `FormationTargetSystem`, `JoinFormationExecutor` |
| `search_graph name_pattern=".*(Embark\|Disembark\|Eject\|Passenger).*"` + grep | 2 executors, 2 commands, 2 components | `EmbarkExecutor`, `EjectPassengersExecutor`, `Embark/DisembarkEntityCommand`, `PassengerBuffer`, `IsEmbarkedTag` |
| C#-built library behaviours (`[BTreeDefinition` grep) + `Assets/BTrees/Library/` | 11 + 7 | the only squad one is `BoundingOverwatch`; members' tool is `CombatPosture` |
| ⚠ `check_index_coverage` | — | ⛔ not run — not available through the CLI; the exhaustive claims above are graph + grep agreeing |

## 2. Claims the design rests on

| claim | code — how it is | design — how it was meant |
|---|---|---|
| one manoeuvre runs; it is hard-wired to its table | `BoundingOverwatchBehavior.cs:62,104-145` | Squad_Coordination §2 "they differ only in configuration"; Squad_Wiring §6 "each is the same node shape over its own table" |
| a commander order lands in the member's TASK slot at Superior | `BoundingOverwatchBehavior.cs:154-166` → `TacticalIntentResolutionSystem.cs:129` (registered `CgfLogicPack.cs:163`) | Decision Layer §4 (origins `Sop < Superior < Operator`) |
| a member's own SOP reaction pauses a Superior order; a NEW Superior order ends that reaction | `BehaviorIngressSystem.cs:248-257` | Decision Layer :1233; TUTORIAL_Behaviour_Composition advises ROE `StayOnTask` for smart tasks like CombatPosture |
| the merge records WHO reported each contact | `SquadPerceptionMergeSystem.cs:161,183,211` (`SourceMembersMask`) | Squad_Coordination §4 |
| members do NOT get squadmates' contacts in their memory — only a utility input | merge writes the commander only; `ThreatRankingDecision.cs:24` ranks the member's OWN memory (assigned target is a bias) | Squad_Coordination §4: "surfaced as a Utility consideration input (`SquadKnowsContact`)" |
| ⇒ the member `Flank` node cannot flank a threat it has not itself seen | `EqsTacticsNodes.cs:144-152` (NeedsEntity: own top threat) | Eqs_Consuming_Behaviours §9 |
| a commander may be a body-less entity (no position) | `SquadManeuverTests.cs:53-66`; `hill-attack-close` "Tank Platoon" | — ⇒ the runner never reads the commander's position |
| the covering element "holds and fights" through CombatPosture at its own position | `BoundingOverwatchBehavior.cs:139-150` | Squad_Wiring §6 |
| ✅ a soldier ordered `CombatPosture` at its OWN position, with the enemy in SIGHT, holds and fires: it picks Suppress (healthy) or HoldProne (half health), never moves, the order never ends; with no enemy it ends at once (nothing to do) | 📐 measured `2026-10-11`: a throwaway rail on the `TacticsTreesTests` harness (winner 3 / 6, weapon channel AimAndFire, locomotion idle, no `BehaviorFinished`), then removed | Decision Layer §3.3b (CE-2105) |
| ⛔ a move to a point more than 2 m off the walkable area FAILS: the end point is snapped only within ±2 m (±4 m vertically), else `FailedUnreachable` — and `AdvanceAndAttack` then re-issues the same failing move forever | `DotRecastNavmeshProvider.cs:43,428-431`; `MoveToExecutor.cs:120`; `PostureNodes.cs:242-247` | — |
| ⛔ the navmesh lives on SimHost; the squad leader's logic runs on CGF, which cannot snap or test a point | `SimHostNodeBootstrapper.cs:60` (the node's `INavmeshProvider`); no provider on CGF | Terrain_World §4.1 |
| ✅ an EQS query is solved on SimHost for a sensor parented to ANY networked unit — a body-less leader included — measuring from slot 0 when set, aimed at an entity (slot 1) the owner need not have seen | `EqsChildSensor.Ensure(view, parent, site, config)` (`EqsChildSensor.cs:57`); `EqsContext.Self` slot 0 first (`EqsContext.cs:20-30`); slot-1 aim `EqsTacticsNodes.cs:362-364` | EQS v1.3 |
| ⛔ a BODY-LESS leader (e.g. `hill-attack-close`'s platoon) has a network id SimHost resolves | not measured — the S1 live rail uses a soldier-leader; a body-less one is checked before a scenario relies on it | — |
| ✅ the merge runs in the SAME frame a member's memory changes (any member's `ChangeEpoch` differs ⇒ merge now; else every 6 ticks); threat evaluation is registered before it | `SquadPerceptionMergeSystem.cs:44-61`; `CgfLogicPack.cs:222,225` | Squad_Coordination §4 (S-2) |
| ⛔ a paused task RESUMES with its working state kept, and does not re-send what it already sent | Decision Layer §4.9 (CE-2081): only a channel leaf re-activates | ⇒ the runner must re-issue its members' orders after a pause (S1-G) |

### 2a. The squad's shared contacts — where they live, who writes, who reads *(measured)*

```mermaid
graph LR
  TE["ThreatEvaluationSystem (CGF) — each member's own TargetMemory"] --> MEM["member TargetMemory ×N (ChangeEpoch)"]
  MEM --> MRG["SquadPerceptionMergeSystem.Run — called by SquadCoordinationSystem (CgfLogicPack.cs:225)"]
  MRG -->|"writes"| POOL["SquadCognitiveState.Contacts on the COMMANDER: 16 × {entity, position, threat, last seen, flags, SourceMembersMask}"]
  POOL --> FIRE["ThreatMatrixAssignmentSystem — who fires at whom (writes .Assignment)"]
  POOL --> DBG["debug API + squad gizmo (editor)"]
  POOL -.->|"registered, read by NO decision"| IN["utility inputs SquadKnowsContact · SquadContactThreatLevel · SquadPoolThreatAggregate"]
  POOL -.->|"S1 (new reader)"| RUN["SquadManeuverRunner — the threat, and who already sees it"]
  POOL -.->|"S2 (new reader)"| EDGE["squad-level sensor edges"]
```

*What the picture shows that prose hid: the pool is a plain component on the commander (`SquadCognitiveState`, own `[ComponentId]`,
`DataPolicy.NoScenario` — not saved, not replicated), written by ONE system on CGF, and today read only for fire distribution and
debugging. Members never see it except through utility inputs no decision uses ⇒ a soldier knows only what IT has seen.*

## 3. S1 — one generic manoeuvre runner, and suppress-and-manoeuvre on it *(build-state: BUILT — as-built §3.6)*

### 3.1 Who runs what, each frame (CGF)

```mermaid
graph TD
  ORD["order: AssignBehavior to the commander (mission, operator, or later its SOP)"] --> ING["BehaviorIngressSystem"]
  ING --> BTS["BrainTickSystem — ticks the commander's task"]
  BTS --> RUN["SquadManeuverRunner (NEW) inside SuppressAndManeuver / BoundingOverwatch trees"]
  SCS["SquadCoordinationSystem ✅ (CgfLogicPack.cs:225)"] -->|"merge: pooled contacts + reporters"| POOL["SquadCognitiveState (commander)"]
  RUN -->|"reads threat, writes phase, elements, roles"| POOL
  RUN -->|"AssignTacticalIntentEvent per member (Superior)"| TIR["TacticalIntentResolutionSystem ✅"]
  TIR --> ING2["BehaviorIngressSystem (member task slot)"]
  ING2 --> BTS2["BrainTickSystem — members run CombatPosture (hold) or AdvanceTo (move)"]
  BTS2 -->|"locomotion / weapon channels → DDS"| SIM["SimHost moves and fires the bodies"]
  SEI["SquadEventIngressSystem"]:::dead
  SVD["SquadVetoDetectionSystem"]:::dead
  CUT["CommanderUtilityTickSystem"]:::dead
  MMB["SquadMovementModeBroadcastSystem"]:::dead
  classDef dead fill:#fdd,stroke:#c00,color:#600
```

*What the picture shows that prose hid: everything S1 needs already ticks on CGF — the merge, the order rail, the member runners.
The four red systems have no production caller and S1 does not revive them: arrival is polled by the runner (Squad_Wiring §6
measured the ingress keys on intent ids the per-entity counter breaks).*

### 3.2 Classes

```mermaid
classDiagram
  class ISquadPlay { <<NEW interface, Hrot.AI.Behaviors/Brains/Squad>> ManeuverKind · Table · AbortPhase · ElementCount · IsSuccess(phase) · Start(ctx) PlayStart Go/Wait/Fail · OrderFor(ctx, member) MemberOrder · Completed(ctx) PhaseEvent? }
  class SquadManeuverRunner { <<NEW static>> +Tick(play, ref SquadPlayState, ctx) NodeStatus }
  class SquadPlayContext { <<NEW ref struct>> world · commander · roster · squad · now · Threat }
  class SquadPlayState { <<NEW — generalises BoundingOverwatchState>> Started · IssuedPhase · PhaseStartedAt · per-member target XYZ · Threat id + point }
  class MemberOrder { <<NEW struct>> Hold | AdvanceTo · Point · Speed · ArrivalRadius · RoleId }
  class AdvanceToBehavior { <<NEW library behaviour, Library/Infantry>> AdvanceTo: one StatefulAction over PostureNodes.AdvanceAndAttack }
  class CombatPosture { <<existing library behaviour>> }
  class BoundingOverwatchPlay { <<NEW adapter>> over BoundingOverwatchManeuver }
  class SuppressAndManeuverPlay { <<NEW adapter>> over SuppressAndManeuverManeuver }
  class BoundingOverwatchBehavior { <<existing, REWIRED>> tree + params unchanged; Run → runner }
  class SuppressAndManeuverBehavior { <<NEW>> [BTreeDefinition SuppressAndManeuver, Library/Squad] }
  class SuppressAndManeuverParamsJsonDto { <<NEW, Hrot.Core>> named by [Behavior(Params) Commander] (CE-2134) FlankSearchRadius 40 · Speed 3 · ArrivalRadius 8 · PhaseTimeoutSeconds 90 }
  class SquadHsmShell { <<existing>> Tick(ref state, events, tick) }
  class BoundingOverwatchManeuver { <<existing table>> }
  class SuppressAndManeuverManeuver { <<existing table, EXTENDED>> + PhaseAssaulting }
  class ElementPartitionPrimitive { <<existing>> }
  class SquadCognitiveState { <<existing>> Contacts (+ SourceMembersMask) · PhaseId · Elements · Roles }
  class AssignTacticalIntentEvent { <<existing>> → member CombatPosture (Superior) }
  ISquadPlay <|.. BoundingOverwatchPlay
  ISquadPlay <|.. SuppressAndManeuverPlay
  BoundingOverwatchPlay ..> BoundingOverwatchManeuver
  SuppressAndManeuverPlay ..> SuppressAndManeuverManeuver
  BoundingOverwatchBehavior ..> SquadManeuverRunner
  SuppressAndManeuverBehavior ..> SquadManeuverRunner
  SuppressAndManeuverBehavior ..> SuppressAndManeuverParamsJsonDto
  SquadManeuverRunner ..> ISquadPlay
  SquadManeuverRunner *-- SquadPlayState
  SquadManeuverRunner ..> SquadHsmShell : phase on Completed()
  SquadManeuverRunner ..> ElementPartitionPrimitive : on Start
  SquadManeuverRunner ..> SquadCognitiveState
  SquadManeuverRunner ..> AssignTacticalIntentEvent : MemberOrder → member order JSON
  AssignTacticalIntentEvent ..> CombatPosture : Hold
  AssignTacticalIntentEvent ..> AdvanceToBehavior : AdvanceTo
```

*What the picture shows that prose hid: the existing tables stay the source of phases and roles; the NEW code is one runner and
one small adapter per table — a sixth manoeuvre is an adapter, not a copy of a 216-line node. `BoundingOverwatch` keeps its name,
params and two rails (R-137: unifying may not cost a feature).*

### 3.3 Suppress-and-manoeuvre, one run

```mermaid
sequenceDiagram
  participant O as order
  participant C as commander: SuppressAndManeuver (runner)
  participant P as SquadCognitiveState (pool)
  participant B as base-of-fire members
  participant A as assault members
  O->>C: AssignBehavior("SuppressAndManeuver", {FlankSearchRadius, PhaseTimeoutSeconds}) — before contact the leader waits
  C->>P: threat = the top IDENTIFIED pooled contact (none yet ⇒ wait, no orders)
  C->>C: partition: members in the threat's SourceMembersMask ⇒ base, the rest ⇒ assault (one side empty ⇒ halves)
  C->>B: CombatPosture at own position (they see the threat, they hold and fire)
  C->>C: the LEADER's own FindFlankingPosition sensor: slot 0 = a base-of-fire member (measured from there), slot 1 = the threat (solved on SimHost)
  C-->>C: the best flank point (walkable, sees the threat)
  C->>A: AdvanceTo the answer (all to the answer, firing on the way)
  loop each tick
    C->>C: the assault's centre within 5 m of the answer, or PhaseTimeout, or no flank found ⇒ FarSideReached
  end
  C->>A: phase Assaulting: AdvanceTo the threat's last pooled point
  C->>B: keep holding (re-issued only if the threat moved > 10 m)
  C->>C: threat dead or gone from the pool, or the assault within ArrivalRadius ⇒ Success
```

### 3.4 Decisions *(leans)*


| # | decision | ⭐ lean | why |
|---|---|---|---|
| **S1-A** | where the play logic lives | one runner + an `ISquadPlay` adapter per existing table, in `Hrot.AI.Behaviors` | orders are `CombatPosture` JSON (a `Hrot.Core` DTO), which `Fdp.Toolkits` must not see; the tables stay in the toolkit |
| **S1-B** | how the base of fire is chosen | the members that REPORTED the threat (`SourceMembersMask`) | they already see it, so "hold and fire" means firing; the rest have no line of sight to waste |
| **S1-C** | how the flank point is found | ⭐ **the LEADER queries the terrain**, as any unit can: its own child sensor with the existing `FindFlankingPosition` template, slot 0 (the unit it measures from) = a base-of-fire member (as built, §3.6), slot 1 = the threat entity; until it answers, the assault holds | 📐 measured: a point computed on CGF can land off the walkable area and the move then fails forever, and CGF has no navmesh (§2). The query is solved on SimHost and returns only walkable points that SEE the threat. `EqsContext.Self` takes slot 0 before the owner (`EqsContext.cs:22`), so a leader with no body still measures from a member; the sensor reaches SimHost when its owner and its slots are networked entities (`EqsSensorConfigEgressTranslator.cs:113-130`, `…IngressTranslator.cs:140,438`) |
| **S1-D** | does the drill end at the flank or assault through | ⭐ **assault through** — the doctrinal end of the drill: from the flank the assault element moves ONTO and THROUGH the enemy's position, firing, while the base of fire shifts or stops its fire, so the position is cleared, not just shot at. Add `PhaseAssaulting` to `SuppressAndManeuverManeuver` (Suppressing → FarSideReached → Assaulting → BoundComplete → AssaultComplete) | a flank alone is half the drill; ⚠ changes a library table, so its unit tests are updated in the same commit |
| **S1-E** | a mover that never arrives | the phase advances on `PhaseTimeoutSeconds`, as bounding's timeout does | a member pinned by its own SOP reaction must not freeze the squad |
| **S1-G** | after a pause (S2's reaction, an operator order) | the runner notices a gap in its own ticks and re-issues every member's current order | 📐 measured (§2): resume keeps the runner's state but sends nothing again |
| **S1-F** | members' own SOP reactions | the runner leaves ROE alone; the acceptance scenario gives members ROE `StayOnTask` (CombatPosture takes cover by itself) | the gate already lets a fresh Superior order end a reaction; squad-level control of member reactions is S2's job |

Rejected: **one node per manoeuvre** — six copies of one shape; **ordering the member `Flank` behaviour** — it fails on a threat the
member never saw (§2); **a flank point computed on CGF** — it can land off the walkable area and the move then fails forever (§2);
**the query on the lead member** — it works, but it would make a member own the squad's state; the leader can own it (`EqsContext.cs:20-30`).

### 3.5 Acceptance

| rail | where | asserts |
|---|---|---|
| the two existing `BoundingOverwatch` rails | `SquadManeuverTests` (the feature's suite) | unchanged and green after the rewire |
| `SuppressAndManeuver` partition / flank side / assault phase / success / no-threat Failure | `SquadManeuverTests` | per §3.3, on the same fake squad |
| `SuppressAndManeuverManeuverTests` | `Fdp.Toolkits.Tests` | the extended table |
| live: `tt-suppress-flank` on `test-town` | new `SquadTacticsScenarioTests` (cluster) | base members fire (ammo drops) and stay within 5 m; the assault ends ≥ 60° round the threat from the base's bearing; then the threat dies or the assault reaches it |

### 3.6 As built *(behaviors, `2026-10-11`; 🔒 user: "yes go to S1 please")*

| file | what |
|---|---|
| `Brains/SquadManeuverRunner.cs` | `ISquadPlay<TParams>`, `SquadPlayContext`, `SquadPlayState`, `MemberOrder`, `PlayStart`, `SquadManeuverRunner.Tick` |
| `Brains/BoundingOverwatchBehavior.cs` | REWIRED: same name, params, tree; `BoundingOverwatchPlay` over the runner (its state type is now `SquadPlayState`) |
| `Brains/SuppressAndManeuverBehavior.cs` | NEW behaviour `SuppressAndManeuver` (Library/Squad) + `SuppressAndManeuverPlay` + a deactivator that drops the flank query |

> ⭐ **As built `2026-12-13` — a squad no longer combat-effective ends its forward manoeuvre ([R-2160](../../blueprints/RULINGS.md), CE-3464):** `SquadManeuverRunner.Spent` — bounding overwatch, fire and movement, suppress and manoeuvre end (Failure) when fewer of the squad's men are in the fight than `CombatEffective.MinEffective` of its roster (half, at most 4); the SOP and each man's own reflexes take over. ⛔ Never defend, hold, break contact, casualty care or the building drills; a one-man squad stays effective while he lives (🔒 user: the duel's lone man guards his house). 📐 rf-pinned-in-open: the lone live man of a four-man squad kept bounding toward the house, a short drop under each burst, never pinned — now he crawls to the wreck (25 s) and returns fire; the scenario passes. Rail `SquadManeuverTests.CE3464_*`.

> ⭐ **As built `2026-12-13` — a resumed hold holds him where he is ([R-2161](../../blueprints/RULINGS.md), CE-2549):** a member's HOLD (`SquadManeuverRunner.Hold`, the point = where he stands) carries `Here`; CombatPosture's `PostureNodes.HoldWhereHeIs` moves the hold's objective to his position when the task's `BehaviorState.RunSince` changes under it — a resume after one of his own reactions (`ResumePausedTask` restamps it). ⛔ Was: the resumed hold pointed at the spot where it was given and its advance walked him back there. The posture's own moves (a flank, a firing position) keep the same run, so he still comes back to his hold after them; a WATCH (go there and watch) and a posted man keep their point. 📐 rf-pinned-in-open: after his break to the wreck Pinned walked back into the open in front of the gunman (37 → 46 s). Rail `TacticsTreesTests.CE2549_*`.

> ⭐ **As built `2026-12-13` — a man holding at cover fights from it ([R-2162](../../blueprints/RULINGS.md), CE-2550):** CombatPosture's branch `PostureNodes.HoldingAtCover` → `PeekAndFireNodes.PeekAndFire`, before the advance: a hold where he stands (`Here`, no post), within 2 m of it, in cover (`StressModel.InCover`) facing an enemy he knows of (`TopAim`) ⇒ the peek cycle, whatever the decision says; once it runs it holds within 6 m of the hold (its hide, its step-out). ⛔ Was: the decision's AdvanceAndAttack (the enemy unseen) "advanced" onto his own spot — arrived, never peeked, never fired. 📐 rf-pinned-in-open: Pinned now fires from behind the wreck (65 s). Rail `TacticsTreesTests.CE2550_*`.
| `Brains/AdvanceToBehavior.cs` + `Hrot.Core/…/AdvanceToParamsJsonDto.cs` | NEW library behaviour `AdvanceTo` (Library/Infantry; Infantry · Insurgent): move to `Objective` at `Speed`, firing at what it sees on the way (`PostureNodes.AdvanceAndAttack`), Success on arrival — every runner MOVE order uses it |
| `Hrot.Core/…/SuppressAndManeuverParamsJsonDto.cs` | NEW contract (Commander): `FlankSearchRadius` 40 · `Speed` 3 · `ArrivalRadius` 8 · `PhaseTimeoutSeconds` 90 |
| `Fdp.Toolkits/Squad/Maneuvers/SuppressAndManeuverManeuver.cs` | `PhaseAssaulting = 3` added (no id renumbered); FarSideReached → Assaulting → BoundComplete → AssaultComplete |
| `Brains/AdvanceToBehavior.cs` rail: `TacticsTreesTests.CE2123_AdvanceTo_MovesToItsObjective_UnderContact_FiringOnTheWay` | a soldier ordered `AdvanceTo` with an enemy in sight moves AND fires |
| `Recipes/Scenarios/tt-suppress-flank` | a leader (rifleman) ordered `SuppressAndManeuver`, four riflemen, an armed idle hostile with 100 000 health on `test-town` |

**Deviations from §3.2–§3.4 — each measured, none silent:**

| planned | built | why |
|---|---|---|
| flank query slot 0 = the assault's lead member | slot 0 = the first live **base-of-fire** member | `FindFlankingPosition` scores side-on to the slot1→slot0 line (`StarterTemplates.cs:61`), so measuring from the base makes the answer a flank of the base→enemy axis — the doctrinal flank; and its threat-exposure test reads slot 0's memory, which the base has (it reported the enemy) and the assault may not |
| optional `Target` param | none — the squad's top identified pooled contact | no shipped commander contract carries an entity reference yet; added when a scenario needs a named target |
| no contact ⇒ Failure | no contact ⇒ **Wait** (`PlayStart.Wait`): Running, no orders, until the squad pools an identified enemy | a leader ordered at scenario load has no contact yet; "on contact, execute" is what an author means |
| moves are `CombatPosture` with an objective (`Assault=true`) | HOLD orders stay `CombatPosture` at the member's own position; MOVE orders (assault, bounding movers) are the NEW library `AdvanceTo`; `MemberOrder.Assault` removed | 📐 measured live (first cluster run): under contact `CombatPosture` picks Suppress (winner 3) and fires IN PLACE — the assault never left the base line (flank 2°) and the phase only advanced on its timeout. Its options choose WHAT to do about a threat; an order to GO somewhere needs a tree whose only job is to go (Decision Layer §3.3b) |
| each assault member at its own point | the flank is reached when the assault's CENTRE is within 5 m of the answer; every assault member is sent to the answer itself | offsets added to a walkable answer can land off the walkable area (§2: such moves fail forever); the answer and the enemy's own position are both walkable |

| rail | proves | red-proof |
|---|---|---|
| `SquadManeuverTests.CE507_BoundingOverwatch_*` (2, unchanged) | bounding kept every behaviour through the rewire (R-137) | — |
| `…CE2123_SuppressAndManeuver_TheSeersHold_TheRestFlankWhereTheLeaderAsks_ThenAssaultThrough` | reporters (members 2, 3 — not the first half) hold; the leader's query (slot 0 a seer, slot 1 the enemy); the assault goes to the answer, then through; Success | partition forced to halves ⇒ red |
| `…CE2123_SuppressAndManeuver_NoFlankPoint_TheAssaultGoesStraightThrough` | an empty answer skips the flank | — |
| `…CE2123_SuppressAndManeuver_EndsWhenTheEnemyIsDown_AndWaitsForContact` | enemy down ⇒ Success; ordered before contact ⇒ waits, then starts | — |
| `…CE2123_AfterAPause_TheRunnerReSendsEveryOrder` | S1-G | gap detection off ⇒ red |
| `SuppressAndManeuverManeuverTests.…TransitionsToAssaulting_ThenBoundComplete_ToAssaultComplete` | the extended table | — |
| `SquadTacticsScenarioTests` (cluster, `tt-suppress-flank`) | live: contact ⇒ start, the flank ≥ 45° round the enemy from the base, the base fires and holds (horizontally — a standing member's height followed the ground, z 0 → 9), the assault goes through | ✅ green `2026-10-11` (33 s): the flank came out **75°** round the enemy, the assault covered ~60 m, the base fired 150 → 113 rounds and held. The run before `AdvanceTo` failed at **2°**: the assault fired in place under `CombatPosture` |
| `CuratedBehaviorRegistrarTests` (CE3164 group, SR_R2 names) | `AdvanceTo` and `SuppressAndManeuver` are registered and sit in their picker folders | — |

## 4. S2 — react to contact *(build-state: BUILT `2026-10-11` — as-built §4.7; 🔒 user: "go to S2")*

⭐ **What S2 is, in one line:** when the squad meets the enemy, its LEADER notices (a squad-level sensing edge), its own
standing orders react (a squad SOP), it holds and returns fire for a moment, decides once — assault, break contact or hold —
runs that drill on the S1 runner, and when the drill ends the leader's interrupted task carries on.

### 4.0 Claims the design rests on *(measured `2026-10-11`; both columns)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a `SensorChangedEvent` lives one frame; published in frame N it is READ in N+1 | `FdpEventBus.cs:30` ("visible in the next frame (after SwapBuffers)") | Decision Layer §4.3 (R-195: the SOP wakes the next frame) |
| the SOP wake, `RecentSenses` and the HSM reserved events key on `evt.Unit` only — a commander's SOP works unchanged | `RecentSensesSystem.cs:21-26`; `BrainTickSystem.cs:227` | Sensors & Doctrine §7.3 |
| ⛔ `RecentSenses` records kinds 1–7 only, in a BYTE mask — a kind ≥ 8 is dropped (`default: return`), so the danger-area kinds 8–10 are never recorded today | `RecentSenses.cs:31-42` | Decision Layer §4.3 — "when each kind last happened": ALL kinds ⇒ the record is incomplete, not intended |
| adding a kind touches: the enum, the HSM name table (pinned by `BrainTickSystemHsmArmTests.CE3040_TheBuiltInNames_MatchTheRuntimeEnum`), `RecentSenses` | `SensorChangedEvent.cs:12`; `BuiltInHsmEvents.cs:19-23` | Sensors & Doctrine §7.3b ("the ids are ABI: 0xFF00 + SensorChange") |
| `SensorChangedEvent` is NOT replicated (no translator; its IDL is only generated) ⇒ new kinds change no wire contract in use | grep `Hrot/Network`: no `SensorChangedEvent` | R-134 (network kept apart from internal events) |
| producers publish through the command buffer | `ThreatEvaluationSystem.cs:178-188`, `NearMissSensingSystem.cs:24` | — |
| `SquadCoordinationSystem` is the one squad driver on CGF; the pool changes only on a merge (≈ 10 Hz, or at once on a member epoch change) | `SquadCoordinationSystem.cs:63-70`; `SquadPerceptionMergeSystem.cs:56-61` | Squad_Wiring §3; Squad_Coordination v1.1 |
| `SopActions.React` already running the same behaviour as a reaction ⇒ Success, nothing published ⇒ two rows naming one behaviour never restart it | `SopActions.cs:52-55` | Decision Layer §4.6 |
| a reaction pauses the task (unless ROE `StayOnTask`); when it ends the task RESUMES with its storage | `BehaviorIngressSystem.cs:246-252`, `PauseRecord` | Decision Layer §4.9a (CE-2081) |
| ⛔ **a resumed squad drill reads the squad state ANOTHER drill wrote**: `ManeuverKind`, `PhaseId`, `Elements` live on the commander, shared; a suppress drill that ended `Aborted` (2) leaves `PhaseId = 2` = bounding's `PhaseAborted` ⇒ the resumed bounding FAILS; any other end leaves the wrong partition | `SquadManeuverRunner.cs:174-190`; `SuppressAndManeuverManeuver.cs:34-38`; `BoundingOverwatchManeuver.cs:31-33` | ⛔ searched `docs/` + `.dev/`: no design covers two drills sharing one squad — new in S2 (S2-G) |
| `ChooseOption` re-scores EVERY tick | `UtilityNodes.cs:64-68` | Decision Layer §3 (hysteresis, no latch) |
| the existing squad decision `ManeuverSelectStarterDecision` answers "how to cross a danger area", reads only the active danger area (no producer) and is driven only by the dead `CommanderUtilityTickSystem` | `ManeuverSelectStarterDecision.cs:18-90` | Squad_Wiring §5 D3 (not wired) |
| `SquadStrengthRatio` (squad health) exists; the enemy side exists only per unit (`EnemyStrengthRatio` over the unit's own memory) | `SquadInputs.cs:130-148`; `StandardInputs.cs:271-284` | Decision Layer §3.3 (CE-3054 C) |
| the leader may own a `FindSafeRetreatPoint` query as it owns the flank query: grid around slot 0 that slot 1 cannot see, unreachable dropped | `StarterTemplates.cs:90-108`; §2 (EQS on any networked unit) | EQS v1.3 §19.6 |
| `BoundingOverwatchManeuver` alternates the two elements until the play reports an outcome | `BoundingOverwatchManeuver.cs:47-54` | Squad_Coordination v1.1 |
| no shipped TKB type sets a `DefaultSop`; a scenario sets the SOP per entity (`"Sop": {"Name": …}`) | grep `DefaultSop` in data: none; `tt-take-cover/scenario.json:43` | Decision Layer §4.5 (CE-2077) |
| nothing named ReactToContact / BreakContact / squad SOP exists | `search_graph` `.*React.*Contact.*` · `.*BreakContact.*` · `.*SquadSop.*` · `.*SquadHold.*`: 0 code nodes | Decision Layer §4 sequence names `ReactToContact` as the drill |

### 4.1 Who runs what, each frame (CGF)

```mermaid
graph TD
  TE["ThreatEvaluationSystem / NearMissSensingSystem ✅"] -->|"member Hit / NearMiss (frame N)"| BUS["event bus"]
  SCS["SquadCoordinationSystem ✅ (CgfLogicPack.cs:225)"] -->|"merge ✅"| POOL["SquadCognitiveState.Contacts"]
  BUS -->|"read frame N+1"| SCS
  SCS -->|"NEW: SquadContact / SquadAllClear (pool count edge) · SquadUnderFire (member or leader hit)"| BUS
  BUS --> RSS["RecentSensesSystem ✅ (Input) — EXTENDED: every kind"]
  BUS --> BTS["BrainTickSystem ✅ — wakes the commander's SOP"]
  BTS --> SOP["commander SOP: BasicSquadSop (NEW asset)"]
  SOP -->|"React ReactToContact"| ING["BehaviorIngressSystem ✅ — pauses the commander's task"]
  ING --> RTC["ReactToContact (NEW C# tree) on the commander"]
  RTC --> RUN["SquadManeuverRunner ✅ — Hold · SuppressAndManeuver · BreakContact plays"]
  RUN -->|"AssignTacticalIntentEvent per member"| TIR["TacticalIntentResolutionSystem ✅"]
  CUT["CommanderUtilityTickSystem — ManeuverSelect"]:::dead
  classDef dead fill:#fdd,stroke:#c00,color:#600
```

*What the picture shows that prose hid: the only NEW system code is the producer inside the driver that already merges the
pool; everything downstream of the event is the per-unit machinery, reached because the event's `Unit` is the commander. The
red box is the existing squad chooser — not revived (S2-D).*

### 4.2 Classes

```mermaid
classDiagram
  class SensorChange { <<existing enum, EXTENDED>> + SquadContact 11 · SquadUnderFire 12 · SquadAllClear 13 }
  class RecentSenses { <<existing, EXTENDED>> + AreaAhead..AreaCleared · SquadContact · SquadUnderFire · SquadAllClear · SeenMask ushort }
  class BuiltInHsmEvents { <<existing, EXTENDED>> + Sensor.SquadContact · Sensor.SquadUnderFire · Sensor.SquadAllClear }
  class SquadCoordinationSystem { <<existing, EXTENDED>> + squad edges after the merge }
  class SquadSensing { <<NEW static, Fdp.Toolkits/Squad>> Edges(repo, commander, countBefore) · UnderFire(repo, gate) }
  class SquadInputs { <<existing, EXTENDED>> + SquadEnemyStrengthRatio }
  class SquadContactResponseDecision { <<NEW [UtilityDecision], PostureSelect>> Assault 1 · BreakContact 2 · Hold 3 }
  class UtilityNodes { <<existing, EXTENDED>> + ChooseOptionOnce }
  class SquadManeuverRunner { <<existing, FIXED>> re-takes the squad when another drill used it (S2-G) }
  class SquadHoldPlay { <<NEW play>> all Hold · ends on time or no contact }
  class BreakContactPlay { <<NEW play over BoundingOverwatchManeuver>> leader's FindSafeRetreatPoint · bounds cover to cover toward the answer (CE-2460) }
  class SuppressAndManeuverPlay { <<existing S1 play>> }
  class ReactToContactBehavior { <<NEW [BTreeDefinition ReactToContact, Library/Squad]>> one stateful action: hold · decide once · drill · hold until clear }
  class BreakContactBehavior { <<NEW [BTreeDefinition BreakContact, Library/Squad]>> }
  class SquadHoldBehavior { <<NEW [BTreeDefinition SquadHold, Library/Squad]>> }
  class BasicSquadSop { <<NEW asset Library/Sop>> UnderFire → React · Contact → React }
  class ParamsDtos { <<NEW, Hrot.Core>> ReactToContact · BreakContact · SquadHold }
  SquadCoordinationSystem ..> SquadSensing
  SquadSensing ..> SensorChange : publishes, Unit = commander
  RecentSenses ..> SensorChange
  BuiltInHsmEvents ..> SensorChange
  BasicSquadSop ..> RecentSenses : SensedFresh
  BasicSquadSop ..> ReactToContactBehavior : React
  ReactToContactBehavior ..> UtilityNodes : ChooseOptionOnce
  UtilityNodes ..> SquadContactResponseDecision
  SquadContactResponseDecision ..> SquadInputs
  ReactToContactBehavior ..> SquadHoldPlay
  ReactToContactBehavior ..> SuppressAndManeuverPlay
  ReactToContactBehavior ..> BreakContactPlay
  BreakContactBehavior ..> BreakContactPlay
  SquadHoldBehavior ..> SquadHoldPlay
  SquadHoldPlay ..> SquadManeuverRunner
  BreakContactPlay ..> SquadManeuverRunner
  SuppressAndManeuverPlay ..> SquadManeuverRunner
```

*What the picture shows that prose hid: S2 is three new plays-or-trees on the S1 runner plus one choice; the trigger is three
enum values and one producer. The runner FIX is load-bearing — without it a drill run as a reaction breaks the task it paused.*

### 4.3 One contact, end to end

```mermaid
sequenceDiagram
  participant M as members
  participant SC as SquadCoordinationSystem
  participant S as commander SOP (BasicSquadSop)
  participant G as gate (BehaviorIngressSystem)
  participant T as commander task (e.g. BoundingOverwatch)
  participant R as ReactToContact
  M->>SC: frame N: a member's memory gains a contact ⇒ merge ⇒ pool 0 → 1
  SC->>S: SensorChangedEvent{Unit = commander, SquadContact} (read N+1, SOP woken)
  S->>G: React(ReactToContact, Contact)
  G->>T: PAUSE (storage kept)
  G->>R: start
  R->>M: phase 1 — SquadHold for DecideAfterSeconds: every member CombatPosture at its position (return fire)
  R->>R: ChooseOptionOnce(SquadContactResponse): our strength vs the pool's
  alt Assault (we are stronger)
    R->>M: SuppressAndManeuver play (S1)
  else BreakContact (they are stronger)
    R->>M: BreakContact play: leader's retreat query, then the elements bound to it
  else Hold (or the chosen drill failed)
    R->>M: SquadHold until the pool is empty
  end
  R-->>G: Success / Failure ⇒ the reaction ends
  G->>T: RESUME — the runner sees another drill used the squad, re-takes it (S2-G) and re-sends orders (S1-G)
```

### 4.4 The alert, hop by hop *(each hop measured)*

| edge | produced when | the leader reads it |
|---|---|---|
| `SquadContact` | after a merge, the pool count went 0 → >0 | frame N+1 (merge runs in N, the bus delivers in N+1) |
| `SquadAllClear` | after a merge, the pool count went >0 → 0 | frame N+1 |
| `SquadUnderFire` | a `Hit` / `NearMiss` edge whose `Unit` is a roster member OR the commander itself (a soldier-leader is in the fight) | frame N+2 — the member's edge is published in N, read by the driver in N+1, re-published, read in N+2 |

⭐ One `SquadUnderFire` per member edge (no throttle) — the same grain as the per-unit `Hit`; `RecentSenses` only keeps the time.
⚠ Published only for a commander this node owns (the driver's `WithOwnedWhen` gate).

### 4.5 Decisions *(leans)*

| # | decision | ⭐ lean | why |
|---|---|---|---|
| **S2-A** | the trigger | three NEW kinds `SquadContact` 11 · `SquadUnderFire` 12 · `SquadAllClear` 13, `Unit` = commander, from `SquadCoordinationSystem` after its merge | a soldier-leader's OWN `FirstThreat` and its squad's must stay distinguishable; the driver already knows the pool changed |
| **S2-B** | `RecentSenses` | record EVERY kind (8–13 too) in a `ushort` mask | the byte mask cannot hold ≥ 8; the area kinds were silently dropped — round-out, same fix |
| **S2-C** | the leader's standing orders | `BasicSquadSop`, a JSON SOP asset (the twin of `BasicInfantrySop`): UnderFire fresh → React `ReactToContact` (UnderFire); Contact fresh → React `ReactToContact` (Contact); no idle row | SOPs are recipes an author copies and edits in the editor, as `BasicInfantrySop` is. ⚠ ONE SOP slot per entity ⇒ a soldier-leader given the squad SOP no longer runs its own soldier reactions — it is the squad's brain; splitting body and command is out of S2's scope |
| **S2-D** | the choice | NEW `SquadContactResponseDecision` (the option kind `PostureSelect` — as built, §4.7): Assault = our strength high × their share low; BreakContact = their share high; Hold = a floor | the existing `ManeuverSelectStarterDecision` answers another question, reads a dead provider and cannot be named by a tree |
| **S2-E** | when to decide | ONCE, after `DecideAfterSeconds` (3 s) of holding and returning fire — NEW shared node `ChooseOptionOnce` (keeps the first winner) | `ChooseOption` re-scores every tick; a flip mid-drill would restart the drill (new partition, new query) |
| **S2-F** | breaking contact | `BreakContactPlay` over `BoundingOverwatchManeuver`: the leader's own `FindSafeRetreatPoint` query (slot 0 = a live member, slot 1 = the top threat); ⭐⭐ **`CE-2460` (user `2026-11-20`, "go ahead with your lean"): each bound goes COVER TO COVER toward the answer** — the moving element's men each to fire and movement's own cover pick (`SquadCover`, ≤ `BoundMetres` 15 m nearer the answer, one query per bound, the movers holding while it answers), a man with no cover ahead ONE RUSH of `BoundMetres` toward the answer (`SquadCover.OneRush` — fire and movement's own no-cover rush, now the one implementation both share), straight to the answer only when there is no threat (an ordered `To`, E-3a); 📐 `uf-car-shootout`: one ~50 m bound across the open in the enemy's sight — and, measured live after the first build, the first element's query found no pick within reach and the fallback made the same ~55 m run ⇒ the rush. ⚠ A rush point is geometric (it may land off the walkable area — this row's original reason for going straight); the same risk fire and movement's rush has carried since S2 (not measured here); the bound ends on `BoundTimeoutSeconds` at worst and the next bound picks again. ⛔ SUPERSEDED: "each bound goes STRAIGHT to the answer"; ends when both elements are within `ArrivalRadius`; no answer ⇒ Failure (the tree falls back to Hold) — ⛔ SUPERSEDED for open ground `2026-10-14` (R-3004, CE-2164): the retreat query no longer answers nothing when no point is hidden — it ranks the whole set (least exposed, farthest, reachable), so the squad bounds away instead of holding in the open ([EQS §19.6a](../eqs-2/EQS_Design_v1.3_final.md)); "no answer" now means only "no grid point at all" | bounding's geometric steps can land off the walkable area (S1 measured: such moves fail forever); the answer is walkable and hidden from the threat |
| **S2-F′** *(`CE-2351`, `2026-10-22`, user: "Option 1 accepted")* | a squad **ordered to hold** does not break contact on its own | when the task `ReactToContact` paused is `SquadDefend` or `SquadHold`, a BreakContact winner is taken as **Hold** (`ReactToContactBehavior.HoldsFirm` / `Firm`, at both choice points); withdrawing from a held position is the superior's call (the platoon's `FallBack`, CE-2276). The utility record still shows the scored winner. 📐 `ua-casualty-care-heavy`: three hostiles in the pool ⇒ BreakContact 0.63 over Assault 0.37, and the break dragged the wounded away inside the demo's 30 s under fire. Rail `SquadManeuverTests.CE2351_ReactToContact_ASquadOrderedToHold_*` (held: holds · on a bound: breaks), red with `Firm` removed. ⛔ Rejected: a new `NoBreak` flag on the order DTO — a hold order already says it |
| **S2-G** | two drills on one squad | the runner remembers its own manoeuvre kind; on a tick where the squad's `ManeuverKind` is NOT its own (another drill ran while it was paused) it RE-TAKES the squad: re-partitions, restores its own kind and its last phase, re-issues | measured defect (§4.0): the resumed drill otherwise reads the other drill's phase — `Aborted` collides with its own abort id |
| **S2-H** | round-out | `BreakContact` and `SquadHold` are also Library/Squad behaviours an operator or mission can order | the reaction's options are drills a commander is ordered to do anyway; each is one attribute + one params contract |

Rejected: **reuse `FirstThreat`/`Hit` with `Unit` = commander** — a soldier-leader's own edges would read as the squad's;
**re-score the choice every tick** — drills restart on a flip; **bounding with geometric steps to break contact** — off-mesh
points fail forever (S1); **revive `CommanderUtilityTickSystem`** — every consideration it carries reads a provider nobody
writes (Squad_Wiring §5 D3); **a second SOP slot for the squad** — the gate, the wake and `RecentSenses` all key on one unit;
a body-less commander is the clean model and needs nothing new.

### 4.6 Acceptance

| rail | where | asserts |
|---|---|---|
| the edges | `SquadCoordinationSystemTests` (the driver's suite) | pool 0→1 ⇒ one `SquadContact` on the commander; 1→0 ⇒ `SquadAllClear`; a member `Hit` ⇒ `SquadUnderFire`; a commander this node does not own ⇒ nothing; still allocation-free |
| the record | `RoeAndRecentSensesTests` | every kind 1–13 is recorded and read back |
| the HSM names | `BrainTickSystemHsmArmTests.CE3040_TheBuiltInNames_MatchTheRuntimeEnum` (iterates the enum — covers the new kinds unchanged) | the three names, ids `0xFF0B`–`0xFF0D` |
| the input | `SquadInputs` rail | 1 armed enemy vs 4 healthy armed members = 0.2; empty pool = 0 |
| the choice | `SquadContactResponseDecision` rail | strong ⇒ Assault; outmatched ⇒ BreakContact |
| `ChooseOptionOnce` | `UtilityNodes` rail | keeps its first winner when the scores change |
| S2-G | `SquadManeuverTests` | bounding paused, a suppress drill runs and ends `Aborted`, bounding resumes ⇒ it keeps going with its own kind and partition |
| the reaction | `SquadManeuverTests` | `ReactToContact`: holds for `DecideAfterSeconds`, then a strong squad assaults, an outmatched one breaks contact to the leader's retreat answer; `BreakContact` with no answer falls back to hold |
| the SOP | `BasicSquadSop` rail | a fresh `SquadContact` on the commander ⇒ React `ReactToContact` pausing its task |
| live: `tt-react-contact` on `test-town` | `SquadTacticsScenarioTests` (cluster) | a squad bounding toward an objective meets an enemy ⇒ the leader's SOP pauses the bound, the squad holds, then runs a drill; when it ends, bounding resumes (`ManeuverKind` 2 → 3 → 2) |

### 4.7 As built *(behaviors, `2026-10-11`)*

| file | what |
|---|---|
| `Fdp.Toolkits/Perception/Events/SensorChangedEvent.cs` | `SquadContact` 11 · `SquadUnderFire` 12 · `SquadAllClear` 13 |
| `Fdp.Toolkits/Behavior/Shared/BuiltInHsmEvents.cs` | `Sensor.SquadContact` … — ids `0xFF0B`–`0xFF0D` |
| `Fdp.Toolkits/Behavior/Components/RecentSenses.cs` | records EVERY kind (8–13 added), `SeenMask` is a `ushort` |
| `Fdp.Toolkits/Squad/Systems/SquadSensing.cs` (NEW) + `SquadCoordinationSystem.cs` | the three edges on the commander, after the merge |
| `Fdp.Toolkits/Utility/Inputs/SquadInputs.cs` | `SquadEnemyStrengthRatio` |
| `Fdp.Toolkits/Utility/StarterPack/SquadContactResponseDecision.cs` (NEW) | Assault · BreakContact · Hold |
| `Fdp.Toolkits/Utility/Integration/UtilityNodes.cs` | `ChooseOptionOnce` |
| `Fdp.Toolkits/Squad/Maneuvers/SquadHoldManeuver.cs` (NEW) | `SquadHoldManeuver` (kind 7) · `BreakContactManeuver` (kind 8, the bounding phases) |
| `Brains/SquadManeuverRunner.cs` | S2-G re-take; `StartedAt`; the shared `AskTerrain` / `TopContact` / `FirstLive` (the S1 flank play now uses them) |
| `Brains/SquadContactBehaviors.cs` (NEW) | `SquadHold`, `BreakContact`, `ReactToContact` (Library/Squad) and their plays |
| `Hrot.Core/…/{SquadHold,BreakContact,ReactToContact}ParamsJsonDto.cs` (NEW) | the three Commander contracts |
| `Assets/BTrees/Library/Sop/BasicSquadSop.btree.json` (NEW) — ⭐ C#-built since CE-1410 (R-1042): `Brains/BasicSquadSop.cs` | the leader's standing orders |
| `Recipes/Scenarios/tt-react-contact` (NEW) | a leader bounding its four riflemen toward an armed enemy, with `BasicSquadSop` |

**Deviations from §4.2–§4.5 — each measured, none silent:**

| planned | built | why |
|---|---|---|
| decision kind `ManeuverSelect` | `PostureSelect` | 📐 `UtilityScorer.ChooseOption` scores ONLY `PostureSelect` (the option-decision kind) and returns 0 for anything else — the first rail read winner 0 |
| `ReactToContact` as a tree of composites (hold → `ChooseOptionOnce` → selector of drills) | ONE stateful action stepping through its stages, calling `ChooseOptionOnce` and the runner | the interpreter keeps one running-node index and one Parallel register (`Interpreter.cs:84-131`, `:349`); a Sequence → Parallel → Selector nest is exactly where that bites. One action is one play at a time — one play state |
| the drill's own `Wait` (an assault ordered on a heard-only contact) | the reaction treats a drill that has not started as failed and holds until clear | a reaction must not wait for ever on a contact it cannot aim at |
| — | the flank query code moved into the runner (`AskTerrain`) and is shared by the flank and retreat plays | one implementation (ruling 9) |

📐 **Measured on the live runs — durable facts, not S2 defects:**

| fact | evidence | consequence |
|---|---|---|
| `BoundingOverwatch`'s GEOMETRIC bound steps can lead a squad onto a spot no move works from | the first `tt-react-contact` layout (squad 145 m south-west of the enemy): after its bounds all four riflemen stood at z = 9 near (274, 251) and NONE moved for 27 sim-seconds, although the leader's flank query had answered | the S2-F choice (break contact moves only to walkable EQS answers) is right; bounding's own steps share the S1 off-mesh hazard — its fix belongs with the formations/march work (`CE-2124`, §6.1), not here. The scenario now uses the S1 layout, proven walkable live |
| the cluster harness runs ~150 frames per sim-second | live probe: 500 frames ≈ 3.3 sim-s | a frame budget for a sim-time limit (a 90 s phase timeout) needs ~150 frames per second of it |


| rail | proves | red-proof |
|---|---|---|
| `SquadCoordinationSystemTests.CE2123_ThePoolCrossingZero_…` · `…_AMemberHitOrShotAt_…` · `…_WithTheGate_…` | the three edges, on the commander, gated | `PoolEdges` call removed ⇒ red |
| `RoeAndRecentSensesTests.CE2123_EveryKind_IsRecorded_AndReadBack` | kinds 1–13 recorded | — |
| `BrainTickSystemHsmArmTests.CE3040_TheBuiltInNames_MatchTheRuntimeEnum` (unchanged) | the HSM names follow the enum | — |
| `SquadInputsTests.CE2123_SquadEnemyStrengthRatio_…` · `…_SquadContactResponse_…` · `…_ChooseOptionOnce_…` | the input, the choice, deciding once | `ChooseOptionOnce` re-scoring ⇒ red |
| `SquadManeuverTests.CE2123_S2G_…` | a resumed drill re-takes the squad | re-take skipped ⇒ red |
| `SquadManeuverTests.CE2123_ReactToContact_…` (3) | hold → assault; outmatched → break contact element by element; no retreat point → hold until clear | — |
| `SquadManeuverTests.CE2123_ABoundingSquadReactsToContact_ThenResumesItsBound` | pause → react → drill → resume, on the commander | — |
| `SquadManeuverTests.CE2123_BasicSquadSop_…` | the shipped SOP reacts on a squad edge and is not restarted by the next one | — |
| `SquadTacticsScenarioTests.CE2123_ABoundingSquadMeetsTheEnemy_…` (cluster, `tt-react-contact`) | live: bound → hold → assault → bound resumes | ✅ green `2026-10-11` (38 s): drill kinds on the leader went 2 → 7 → 3 → 2, the bound paused under the reaction and resumed after it |

## 7. The unit commander — a body-less entity at the unit's centre; the leader is a member *(R-272 (behaviors), `2026-10-11`; build-state: BUILT — as-built §7.3)*

🔒 *User, `2026-10-11`: "each military unit in this engine needs its virtual commander entity intended to run the leader's logic like
coordination etc; while the leader soldier can still exist as the member of the squad and fighting as usual … The virtual commander has
no body and places himself into geomtric average of his unit members"* — and, on the two sub-questions (excluded from sight and
targeting; the centre over every live member, the leader included): *"yes to both"*.

```mermaid
graph TD
  CMD["unit commander (body-less, TKB composite e.g. Unit_InfantrySquad 302)<br/>UnitRoster · SquadCognitiveState · squad SOP · drills<br/>SimTransform = centroid of LIVE members"]
  LDR["leader soldier (Infantry_Officer, Designation SquadLeader)<br/>own soldier SOP · fights"]
  M1["rifleman"]
  M2["rifleman"]
  CMD -->|"roster"| LDR
  CMD -->|"roster"| M1
  CMD -->|"roster"| M2
  PHY["one predicate: is this a PHYSICAL actor?<br/>false for a body-less commander and for a hidden passenger (R-271)"]
  PHY -.->|"honoured by"| CH["sight broadphase · EQS EntitiesInRadius / InArea · hit and damage · near-miss"]
```

*What the picture shows that prose hid: command and body are two entities, so the one-SOP-per-entity conflict (S2-C) disappears; and the
commander's position is real (map symbol, editor overlay, danger-area route) yet it is never seen, hit or shot at — by the SAME check
that hides a passenger.*

| measured, `2026-10-11` | where |
|---|---|
| the TKB already models it: `Unit_InfantrySquad` is a composite of one `Infantry_Officer` (`SquadLeader`) + nine riflemen | `NedTkbCatalog.cs:244-247` |
| a body-less commander already runs on the cluster (hill-attack "Tank Platoon", TKB 303: no Health, collider or weapon); it needs `NetworkIdentity` + `TkbIdentity` | `EntityMasterEgressTranslator.cs:62-67`, `GhostPromotionSystem.cs:196` |
| nothing writes a commander's position today | searched centroid / average writers: none |
| a positioned commander would be SEEN (`EntityInfo` is the only sight filter), found by EQS area searches (`SimTransform`), near-missed (`EntityInfo`), and never die (no Health) | `VisionBroadphase.cs:182`, `EntitiesInAreaGenerator.cs:66`, `BallisticsSystem.cs:256`, `CombatLife.cs:21-24` |

### 7.1 The build *(CE-2125 + CE-514; build-state: READY-TO-BUILD `2026-10-11`; 🔒 user: "approved, build them together with CE-2125")*

| measured, `2026-10-11` (both columns) | code — how it IS | design — how it was MEANT |
|---|---|---|
| a composite unit's position is the CREATOR's (CGF on a scenario load) and a CGF write replicates to SimHost / IG | no kinematics ⇒ no MuscleGround grant (`HrotOwnershipGroups.cs:68-73,113`); `GeoSpatialEgressTranslator.cs:136,174-182`; ingress skips an owned `SimTransform` (`GeoSpatialIngressTranslator.cs:90-94`) | ✅ R-175; ✅ CE-514 (user): *"the platoon position needs to be derived from the position of their members (averaging …), likely the platoon entity owner would be doing that"* |
| nothing writes a composite's position today | searched writers: none (CE-514) | CE-514 DEFERRED — built here |
| the composite description reaches NO component today; a TKB translator runs on the creator AND on every ghost promotion (all nodes) | `TkbTranslatorSet.cs:90-106`; `NetworkSpawningSystem.cs:141`; `GhostPromotionSystem.cs:271` | tkb-1 §6.6a (translators derive components per node) |
| who can be SEEN or found by an area search enters through the perception grid (visual, thermal, acoustic) and `EntitiesInAreaGenerator`; hit, near-miss and `EntitiesInRadius` read the COLLIDER hash, which a body-less unit is never in | `LocalGridBuilderSystem.cs:106`, `EqsModule.cs:56-80`; `EntitiesInAreaGenerator.cs:66`; `SpatialHashSystem.cs:73`, `BallisticsSystem.cs:64` | R-271 §7.2 names the same choke points for the passenger |
| a member's `Designation` written on CGF stays CGF-local unless marked dirty; a re-sent `CmdAssignSubordinate` appends a duplicate roster entry | `UnitSubordinate.cs:21,24`; `EntityInfoEgressTranslator.cs:116-121`; `UnitHierarchySystem.cs:117-149` | ⛔ searched: no design for succession ⇒ new here |
| `Unit_InfantrySquad` (302) has no `.WithBehavior` ⇒ no brain on it; `Infantry_Officer` (201) has no template | `NedTkbCatalog.cs:234-251` | the TKB composite's own slot list (officer = `SquadLeader`) |

```mermaid
classDiagram
  class UnitEntity { <<NEW component, Fdp.Core.CommandHierarchy, NoScenario>> CommandDisruptionSeconds — "a unit, not a body" }
  class TkbCompositionDef { <<existing TKB descriptor, EXTENDED>> + CommandDisruptionSeconds = 6 }
  class CompositeUnitTkbTranslator { <<NEW, Hrot.Core>> TkbCompositionDef ⇒ UnitEntity (every node) }
  class PhysicalPresence { <<NEW static, Fdp.Toolkits>> IsHidden(view, e) — a UnitEntity (R-272 (behaviors)); I-2c adds the enclosed passenger (R-271) }
  class LocalGridBuilderSystem { <<existing, FILTERED>> skips IsHidden }
  class EntitiesInAreaGenerator { <<existing, FILTERED>> skips IsHidden }
  class UnitCentroidSystem { <<NEW, Fdp.Toolkits/Squad>> owned SimTransform of a UnitEntity = mean of LIVE members }
  class SquadLeadership { <<NEW component, CGF-only>> Leader · SilentUntil }
  class SquadSensing { <<existing, EXTENDED>> + Succession: leader dead ⇒ next by precedence, SquadLeaderDown edge, lull }
  class TacticalDesignation { <<existing enum, EXTENDED>> + TeamLeader 5 }
  class SensorChange { <<existing, EXTENDED>> + SquadLeaderDown 14 }
  class SquadManeuverRunner { <<existing, EXTENDED>> issues nothing while SilentUntil > now, re-sends after }
  class ReactToContactBehavior { <<existing, EXTENDED>> SquadLeaderDown during the drill ⇒ back to return fire + decide again }
  class BasicSquadSop { <<existing asset, EXTENDED>> + leader down ⇒ React ReactToContact }
  TkbCompositionDef <.. CompositeUnitTkbTranslator
  CompositeUnitTkbTranslator ..> UnitEntity
  PhysicalPresence ..> UnitEntity
  LocalGridBuilderSystem ..> PhysicalPresence
  EntitiesInAreaGenerator ..> PhysicalPresence
  UnitCentroidSystem ..> UnitEntity
  SquadSensing ..> SquadLeadership
  SquadSensing ..> TacticalDesignation
  SquadSensing ..> SensorChange
  SquadManeuverRunner ..> SquadLeadership
```

```mermaid
graph TD
  TKB["TKB composite type"] --> TR["CompositeUnitTkbTranslator — creator + every ghost promotion"]
  TR --> UE["UnitEntity on the commander (all nodes)"]
  UE --> SH["SimHost: LocalGridBuilderSystem / EntitiesInAreaGenerator skip it ⇒ never seen, heard, area-found"]
  UE --> CGF["CGF (owner): UnitCentroidSystem writes its SimTransform each frame"]
  CGF -->|"GeoSpatialEgress"| REP["SimHost / IG / editor: the unit symbol at the centre"]
  SCS["CGF: SquadCoordinationSystem → SquadSensing"] --> SUC["leader dead ⇒ successor · SquadLeaderDown · SilentUntil"]
  SUC --> RUN["SquadManeuverRunner: silent until then, then re-sends"]
```

*What the pictures show that prose hid: ONE TKB fact (a composite) reaches every node as one component, and the two
consequences — "never sensed" on SimHost, "positioned at the centre" by the owner — key on it; succession and the lull live
entirely on CGF, next to the merge that already watches the members.*

```mermaid
sequenceDiagram
  participant M as leader soldier (member)
  participant SCS as SquadCoordinationSystem (CGF)
  participant C as commander (SquadLeadership)
  participant R as SquadManeuverRunner (any drill)
  M->>M: Health 0 (stays in the world, CE-272)
  SCS->>SCS: the remembered leader is dead ⇒ successor = first live TeamLeader, else first live member (roster order)
  SCS->>C: Designation SquadLeader → successor (CGF-local) · SilentUntil = now + CommandDisruptionSeconds
  SCS->>C: SensorChangedEvent{Unit = commander, SquadLeaderDown}
  R->>R: each tick while silent: no orders (members keep theirs and their own SOP), Reissue = 1
  R->>R: after the lull: every order re-sent (S1-G path)
  C->>C: SOP: leader down fresh ⇒ React ReactToContact · a running ReactToContact goes back to return fire and decides again
```

| # | decision | ⭐ lean |
|---|---|---|
| **C-1** | the marker | ONE component `UnitEntity` from the TKB composite description, carrying the per-type tunable — not a tag beside a profile |
| **C-2** | the predicate's home | `PhysicalPresence.IsHidden` (Fdp.Toolkits); the two entry points call it; R-271's I-2c adds the passenger case in the same method |
| **C-3** | the centroid | owner-side `UnitCentroidSystem` (CE-514's direction): live members only, X/Y/Z mean; none alive ⇒ unchanged; registered in the CGF pack (the creator of scenario units) |
| **C-4** | succession precedence | `SquadLeader` → the first live `TeamLeader` (NEW designation 5) → the first live member, in roster order; CGF-local (no replication — avoids the duplicate-roster path; only CGF reads it) |
| **C-5** | the lull | `SquadLeadership.SilentUntil` on the commander; the RUNNER honours it (every squad drill goes through it) |
| **C-6** | the squad type | `Unit_InfantrySquad` (302) gains `.WithBehavior`; scenarios use it for the commander and a rifleman with `Designation SquadLeader` for the leader (the officer template stays a gap) |

Rejected: **a tag derived from `UnitRoster`** — the roster is CGF-built and not replicated, SimHost may not have it; **filtering at
every consumer (vision, thermal, acoustic, EQS)** — the grid is their one door; **replicating the new designation** — the re-sent
EntityInfo path appends duplicate roster entries (measured), and nothing off CGF reads it yet.

| rail | asserts |
|---|---|
| `CompositeUnitTkbTranslator` rail | a composite type ⇒ `UnitEntity` with its seconds; a soldier type ⇒ none |
| `PhysicalPresence` + grid / area rails | a `UnitEntity` with a position is not in the perception grid nor in an area search; a soldier is |
| `UnitCentroidSystem` rail | the owned commander sits at the live members' mean; a dead member does not count; a non-owned one is untouched |
| succession rails (`SquadCoordinationSystemTests`) | leader dies ⇒ TeamLeader promoted (else first live), one `SquadLeaderDown`, `SilentUntil` set |
| runner rail (`SquadManeuverTests`) | no orders while silent, all re-sent after |
| `ReactToContact` rail | leader down during the drill ⇒ holds, decides again |
| live (`tt-react-contact`, migrated) | the commander's position on SimHost is the members' centre; no member's memory holds it; the S2 chain still runs |

### 7.2 When the leader soldier is killed *(✅ APPROVED `2026-10-11` — 🔒 user: "approved, build them together with CE-2125")*

📖 **Doctrine (infantry squad drills, general knowledge — no source in the corpus):** the succession is fixed in advance (squad
leader → senior team leader → the other team leader → senior rifleman) and taking over is IMMEDIATE; the fight goes on — return fire
and fire superiority first, the casualty is treated only when the situation allows; the new leader moves where he can control, checks
his men, ammunition and casualties, reports, and reorganises (a new team leader for the team he left, key kit such as the radio
cross-loaded). **What an observer would see:** a short lull in COORDINATED movement (men keep firing from where they are), one man
crawling to the casualty, the new leader moving and shouting, and afterwards a more cautious squad.

| # | lean | why |
|---|---|---|
| **L1** | **succession**: the `SquadLeader` designation passes at once to the next live member by an authored precedence (fallback: roster order) | cheap; the march's lead member, a future radio and the leader's place in a drill read it |
| **L2** | **command disruption**: for `CommandDisruptionSeconds` (≈ 5–10 s, TKB-tunable) the COMMANDER issues no new orders; members keep their current orders and their own SOP; then every order is re-sent (the S1-G resume path) | ⭐ the visible part — the lull; the brain survives (it is the commander) but the voice that carries it was lost |
| **L3** | a squad edge **`SquadLeaderDown`** on the commander, so its SOP / HSM can react — e.g. re-decide the running reaction with the weaker squad | the same machinery as S2's edges; an author decides what a squad does, not the engine |
| **L4** | casualty care (buddy aid, moving the casualty) waits for R-263's injury states (wounded / incapacitated) | a dead man needs no aid; the states that make it matter are decided but not built |

Rejected: **the commander dies with its leader** (the brain is the unit, not the man — and R-272 (behaviors) separated them); **re-forming the
whole squad on a leader loss** (doctrine keeps the teams and fills the gap; formation shape is `CE-2124`'s).

### 7.3 As built *(behaviors, `2026-10-11`)*

| file | what |
|---|---|
| `Fdp.Core/CommandHierarchy/UnitEntity.cs` (NEW, id 274) · `TacticalDesignation.TeamLeader = 5` | the unit marker + its command lull; the second in line |
| `Hrot.Core/…/Tkb/CompositeUnitTkbTranslator.cs` (NEW, in `TkbTranslatorSet.Base`) · `TkbCompositionDef.CommandDisruptionSeconds` (6) | a composite type ⇒ `UnitEntity` on every node |
| `Fdp.Toolkits/Perception/PhysicalPresence.cs` (NEW) · `LocalGridBuilderSystem` · `EntitiesInAreaGenerator` | the one hidden check, at the two doors |
| `Fdp.Toolkits/Squad/Systems/UnitCentroidSystem.cs` (NEW, in `CgfLogicPack`) | CE-514: the owned unit at its live members' mean |
| `Fdp.Toolkits/Squad/SquadLeadership.cs` (NEW, id 275) · `SquadSensing.Succession` (called by `SquadCoordinationSystem` each frame) | L1 successor (⭐ `2026-10-13`, R-e: the roster-order fallback passes over a `Medic` while anyone else can lead — §7.5.7) · L2 `SilentUntil` · L3 `SquadLeaderDown` (14, HSM `Sensor.SquadLeaderDown`) |
| `SquadManeuverRunner` · `ReactToContactBehavior` · `BasicSquadSop` (third row) | silent ⇒ no orders, re-sent after · the leader lost mid-drill ⇒ hold and decide again · leader down ⇒ React |
| `SquadSensing.UnderFire` | the commander's own Hit / NearMiss no longer counts (it is body-less) |
| `NedTkbCatalog` 302 `.WithBehavior` | the squad commander can run the squad SOP and drills |
| scenarios `tt-suppress-flank`, `tt-react-contact`, `ua-fire-distribution` | a body-less "Squad" (302) holds the task and SOP; "Leader" is a member designated `SquadLeader` (in `ua-fire-distribution` it keeps fighting with its own `CombatPosture`) |

**Deviations from §7.1 — none in structure.** Two things measured while building: near-miss reads the COLLIDER hash
(`BallisticsSystem.cs:64`), so a body-less unit is never near-missed without any filter (an earlier sweep had said otherwise);
and ids 356–364 are the backend lane's — ours come from the squad block (274, 275).

| rail | proves | red-proof |
|---|---|---|
| `UnitCommanderTests.CE2125_ACompositeType_IsAUnit_ASoldierIsNot` | the translator, and that it is in the base set | — |
| `UnitCommanderTests.CE2125_AnAreaSearch_NeverFindsAUnitsCommander` · `LocalGridBuilderSystemTests.CE2125_AUnitsCommander_IsNeverInThePerceptionGrid` | the two doors | ✅ each filter removed ⇒ its rail red |
| `SquadCoordinationSystemTests.CE2125_TheLeaderFalls_…` · `…_NoTeamLeader_…` | succession, lull, one edge | ✅ `Succession` call removed ⇒ both red |
| `SquadCoordinationSystemTests.CE2125_AUnitStandsAtItsLiveMembersCentre_OnItsOwner` | CE-514 | ✅ liveness check removed ⇒ red |
| `SquadManeuverTests.CE2125_TheSilentCommander_…` · `…_TheLeaderFallsDuringTheDrill_…` · `…_BasicSquadSop_TheLeaderDown_…` | L2, L3, the SOP row | ✅ silence check removed ⇒ the silence rail red |
| `CgfLogicPackTests` (count 20 + contains `UnitCentroidSystem`) | the pack really runs it | — |
| live `SquadTacticsScenarioTests` ×2 + `FireDistributionScenarioTests` | the migrated scenarios; on SimHost the commander stands at its men's centre and the enemy never remembers it | ✅ live green `2026-10-11`: fire distribution 9 s (five members, the leader among them), S2 45 s, S1 41 s |

### 7.4 L4 — casualty care *(behaviors, `2026-10-13`, `CE-2152` C-b; build-state: DESIGN — K1–K6 ruled 2026-10-13 (R-2012: medic, cover point, covering fire); the coordination is open (§7.5); the carry actions it uses are [`DESIGN_Entity_Interactions.md`](../../DESIGN_Entity_Interactions.md) §7.4.10)*

📖 **Doctrine (§7.2's, general knowledge):** fire superiority first; the casualty is treated when the situation allows; one man goes to
him and moves him; the leader keeps control. **Now possible:** a man can be *down* (CE-2155) and a soldier can drag him (CE-2152 C-a, C-b).

```mermaid
sequenceDiagram
  participant SS as SquadSensing (commander's node)
  participant SOP as commander SOP (BasicSquadSop)
  participant C as SquadCasualtyCare (on the commander)
  participant R as SquadManeuverRunner
  participant M as the chosen member (CarryCasualty)
  SS->>SOP: SquadMemberDown (a member just became incapacitated)
  SOP->>SOP: wait until quiet (no SquadUnderFire for QuietSeconds)
  SOP->>C: run SquadCasualtyCare
  C->>R: one member: CarryCasualty(casualty, to = beside the leader, Dragged) · the rest: Hold
  R->>M: the library CarryCasualty
  M-->>C: Success (he is down beside the leader) ⇒ care ends, the previous orders are re-sent
```

*What the picture shows: the squad decides (who, when, where); the member only runs the carry. Nothing new reaches the member but one
more order kind.*

| # | question | ⭐ lean | blast radius | what would change it |
|---|---|---|---|---|
| **K1** | how the squad learns a man is down | ⭐ a squad edge `SquadMemberDown` on the commander, the `SquadLeaderDown` way (`SquadSensing`, a per-commander "already down" mask so it fires once per man) | one `SensorChange` value, one HSM reserved event, one mask component | — |
| **K2** | when care starts | ⭐ only when QUIET: no `SquadUnderFire` for `QuietSeconds` (default 10 s); under fire the casualty waits and bleeds (120 s) | the SOP row's guard | a doctrine that drags under covering fire — a later "covered" variant |
| **K3** | who goes | ⭐ the nearest member still in the fight who is not the squad leader and carries nobody | one pick in `SquadCasualtyCare` | a designated medic / buddy pair (MED-2) |
| **K4** | to where | ⭐ beside the squad leader (his position, 2 m to his rear), dragged | none beyond the order | a casualty collection point from EQS (MED-3, "covered, reachable by vehicle") |
| **K5** | what the others do | ⭐ hold where they are (the existing `Hold` order), then every order is re-sent when care ends (the S1-G resume path, like L2) | the runner's existing resume | — |
| **K6** | a DOWN leader (found while measuring) | ⭐ counts as lost: `Succession` hands over when the leader is out of the fight, not only dead — today an incapacitated leader keeps the squad | `SquadSensing.Succession` + its `Designated` / `FirstLive` picks (`CombatLife.IsAlive` → `Injury.IsInTheFight`) | — |

⭐ **Ruled `2026-10-13` (R-2012)** — 🔒 user: *"I want a medic waiting in cover to come for the wounded and carry him to cover point, and
others giving covering fire. Otherwise approved."* ⇒ K1, K2, K5, K6 approved as leaned; **K3 → a MEDIC** (a designated member, waiting
in cover); **K4 → a COVER POINT** (not "beside the leader"); **K5 → the others give COVERING FIRE** (not merely hold). How the medic is
told, and how covering fire starts and ends, is designed in §7.5 (approved R-2013).

Rejected (one line each): **each soldier decides alone to help the nearest man down** — two men would go for one casualty, and nobody
weighs the fire; **care at once, under fire** — doctrine says fire first, and a dragger cannot shoot (C7); **a vehicle evacuation** — MED-3,
needs a collection point and a carrier that seats a casualty.

### 7.5 Casualty care — the coordination and the rescue decision *(behaviors, `2026-10-13`; build-state: DESIGN — ✅ approved 2026-10-13 (R-2013), NOT built; `CE-2152` C-c)*

⭐ **Status for whoever returns:** everything below was MEASURED on `2026-10-13` (file:line in §7.5.1), discussed and approved. Nothing in
§7.5 / §7.6 is built. Start the build at §7.5.6 slice R-a; the design needs no re-measurement unless a cited file changed since `abc5c4863`.

#### 7.5.1 What exists — measured `2026-10-13` (graph CLI + MCP `search_graph`, + reads)

| fact | code | so |
|---|---|---|
| squad edges are published ONLY on the commander (`Unit = commander`) and recorded only on `evt.Unit` | `Fdp.Toolkits/Squad/Systems/SquadSensing.cs:141` · `Behavior/Systems/RecentSensesSystem.cs:23-27` | a member never hears "man down"; the commander must order him |
| a soldier's SOP reacts to his OWN edges only (`Hit`, `FirstThreat`) | `Assets/BTrees/Library/Sop/BasicInfantrySop.btree.json:258,268` | no member-side trigger exists, and none is wanted (§7.4 rejected) |
| member orders: `MemberOrderKind { Hold, AdvanceTo, Disembark }`; `Hold` = the library CombatPosture at the member's own position | `Hrot.AI.Behaviors/Brains/SquadManeuverRunner.cs:34-44, :392-402` | ⛔ **no "suppress" order**: a holder fires only if HIS utility picks Suppress and he sees / remembers a target |
| a covering element with no enemy in sight does not fight | measured, this file §2 (line ~56) | "cover" today does not mean "fire" |
| the member picks his own target; the squad only BIASES it (`ThreatMatrixAssignmentSystem` → `IsAssignedTarget`, weight 0.9) | `Utility/Group/ThreatMatrixAssignmentSystem.cs` · `ThreatRankingDecision.cs:24` | the suppress order can name the squad's assigned contact |
| `PostureNodes.Suppress`: aimed fire when the target is seen, blind fire at its remembered place otherwise | `Brains/PostureNodes.cs:220` | the suppress order's body exists — only the forcing is missing |
| the runner's live test is `CombatLife.IsAlive` ⇒ a DOWN member still gets orders | `SquadManeuverRunner.cs:224` | ⛔ gap, fixed with K6 (§7.5.6 R-a) |
| no `Medic` value; designations are read in behaviour code only by succession | `Fdp.Core/CommandHierarchy/TacticalDesignation.cs:8-17` (Undefined, Commander, SquadLeader, Wingman, Support, TeamLeader); `SquadSensing.cs:93-128` | add `Medic = 6`; assigned like `SquadLeader` (scenario `"Designation"`, TKB child slot) |
| the commander can ask a terrain/EQS question | `SquadManeuverRunner.AskTerrain` (`:484`) | the cover point for the casualty |
| `FindCoverFromTarget`: cover points around query slot 0's entity, LoS-filtered against slot 1, scored by distance + `ThreatExposureTest` + path cost | `Spatial/Eqs/FindCoverFromTarget.cs:29-43` · `CoverPointsGenerator.cs:29-34` · `EqsContext.cs:20-23` | slot 0 = the CASUALTY, slot 1 = the top threat ⇒ "nearest cover to him, hidden from it" · ⭐ **CE-6595 (user-approved `2026-12-24`)**: the exposure is scored PER THREAT (`ThreatExposureTest.PerThreatPenalty` = 3, above distance + path cost): hidden from every known enemy still in the fight (`Injury.IsInTheFight`) wins, then the point seen by the fewest; the target stays the filter. ⛔ was `3 × (1 − exposed / threats)` — with nine known, one more seeing enemy cost 0.33, less than nearness buys (📐 `front-trench-occupy`: a man hid 24 m behind the trench in a squad's sight 250 m off) |
| the squad's contact decision: Assault (strength × ammo × inverse enemy strength) · BreakContact (enemy strength) · Hold (constant 0.25); decided ONCE per reaction | `Utility/StarterPack/SquadContactResponseDecision.cs:17, :34-41` | Rescue becomes its 4th option; the re-decide is new |
| squad inputs today: `SquadKnowsContact`, `SquadContactThreatLevel`, `SquadStrengthRatio`, `SquadEnemyStrengthRatio`, `SquadAmmoRollup`, `SquadPoolThreatAggregate`, `AssignedRole`, `AssignedSlot`, … | `Utility/Inputs/SquadInputs.cs:73-331` | three new inputs (§7.5.4) |
| `RecentSenses` holds the LAST time of each edge (`SquadUnderFire`, `SquadContact`, …), not a rate | `Behavior/Components/RecentSenses.cs:21-29` | "quiet seconds" = now − `SquadUnderFire` |
| bleed-out: `InjuryThresholds.BleedPerSecond` (fraction of Max per second) | `Combat/Components/InjuryThresholds.cs:22` | seconds left = (Current / Max) / BleedPerSecond |
| phase events `ShotFired`, `DefiladeReached` exist in the sequencer and are FED BY NOTHING | `Squad/Primitives/PhaseSequencer.cs:8-16` | the gates of §7.5.3 / §7.6 feed them |
| the carry is built: library `CarryCasualty` (pick up → move → put down), only a man down, the carrier cannot fire | `Brains/EmbarkBehaviors.cs` (`CarryCasualtyBehavior`) · `Brains/CarryNodes.cs` · `DESIGN_Entity_Interactions.md` §7.4.10 | the medic's order IS this behaviour |
| doctrine (casualty care under fire, fire and movement, "Moving!/Covering!") | — | ⛔ NOT in the corpus (searched `docs/` + `.dev/`); general military knowledge, used as such |

#### 7.5.2 Classes

```mermaid
classDiagram
  class SquadSensing { existing +MemberDown(repo, commander) NEW: SquadMemberDown once per man (mask) }
  class SquadCasualtyMask { NEW component on the commander: roster bits already reported down }
  class SensorChange { existing +SquadMemberDown NEW value }
  class TacticalDesignation { existing +Medic = 6 NEW }
  class SquadContactResponseDecision { existing Assault BreakContact Hold +Rescue NEW option }
  class SquadInputs { existing +CasualtyUrgency NEW +CasualtyExposure NEW +SquadQuietSeconds NEW }
  class ReactToContactBehavior { existing: re-decides every RedecideSeconds while a casualty is down NEW }
  class SquadCasualtyCarePlay { NEW ISquadPlay: Suppress, Go, Carry, Done }
  class MemberOrderKind { existing Hold AdvanceTo Disembark +Suppress NEW +CarryCasualty NEW }
  class SuppressBehavior { NEW library: PostureNodes.Suppress on a named contact, forced }
  class CarryCasualtyBehavior { existing library (CE-2152 C-b) }
  class SquadManeuverRunner { existing: Live uses Injury.IsInTheFight NEW · issues the two new kinds }
  class FindCoverFromTarget { existing EQS template: slot 0 casualty, slot 1 threat }
  SquadSensing ..> SquadCasualtyMask
  SquadSensing ..> SensorChange : publishes on the commander
  ReactToContactBehavior ..> SquadContactResponseDecision
  SquadContactResponseDecision ..> SquadInputs
  ReactToContactBehavior ..> SquadCasualtyCarePlay : Rescue wins
  SquadCasualtyCarePlay ..> SquadManeuverRunner : runs inside
  SquadCasualtyCarePlay ..> FindCoverFromTarget : AskTerrain
  SquadCasualtyCarePlay ..> TacticalDesignation : picks the Medic
  SquadManeuverRunner ..> MemberOrderKind
  MemberOrderKind ..> SuppressBehavior : Suppress
  MemberOrderKind ..> CarryCasualtyBehavior : CarryCasualty
```

*What the picture shows: one new play and two new order kinds on the EXISTING runner; the decision is the existing squad decision with one
more option. Nothing reaches a member except an order.*

#### 7.5.3 Sequence — a man goes down, the squad decides, the medic goes

⭐⭐ **`2026-12-26` (CE-13206) — a coverer POSTED by the squad's defence is not sent Suppress: he gets `Stay` and keeps fighting from his post**
(his last order from the commander a CombatPosture with a post, `SquadCasualtyCarePlay.PostedDefender`, read from the commander's own order record).
📐 `front-trench-assault-under-drone`: the coverers' "hold where you stand and suppress" stopped a man 4 m short of his trench bay, and its firing
spot put him upright on the bank above it in an enemy's sight. Doctrine: the squad fights from its positions while the casualty is cared for. ⭐ The
covering gate is unchanged — it reads his rounds, not his order. An unposted coverer (an attack, an open move) still gets Suppress, as drawn below.

```mermaid
sequenceDiagram
  participant SS as SquadSensing (commander's node)
  participant R as ReactToContact on the commander
  participant D as SquadContactResponseDecision
  participant P as SquadCasualtyCarePlay
  participant C as coverers (Suppress)
  participant M as medic (CarryCasualty)
  SS->>R: SquadMemberDown
  loop every RedecideSeconds (5 s) while a man is down and not yet cared for
    R->>D: score Rescue / Assault / BreakContact / Hold
    D-->>R: under heavy fire Hold or Assault wins, the casualty waits
  end
  D-->>R: Rescue wins
  R->>P: run the play
  P->>P: AskTerrain FindCoverFromTarget (slot 0 casualty, slot 1 top threat) gives the cover point
  P->>C: phase Suppress - every member but the medic: Suppress(the assigned contact)
  P->>M: Hold in cover
  C-->>P: every coverer fired within 2 s (ShotFired), or 3 s passed
  P->>M: phase Go - CarryCasualty(casualty, the cover point, dragged)
  Note over P,M: fire picks up while he is still on the way - he returns to cover, the squad re-decides
  M-->>P: Success - the casualty lies at the cover point
  P->>C: phase Done - every member's previous order re-sent (S1-G resume)
```

*What the picture shows: the "Covering!" → "Moving!" handshake is a phase GATE the commander reads (every coverer has fired), not a
message between members; "finished" is the commander re-issuing the previous orders.*

```mermaid
graph TD
  CGF[CgfLogicPack] --> SCS[SquadCoordinationSystem - every frame, commander's node]
  SCS --> SS[SquadSensing.MemberDown NEW]
  BT[BrainTickSystem - every frame] --> SOP[BasicSquadSop on the commander]
  SOP --> RTC[ReactToContact - re-decides while a casualty is down]
  RTC --> PLAY[SquadCasualtyCarePlay via SquadManeuverRunner]
  PLAY --> ORD[AssignTacticalIntentEvent to each member]
  ORD --> MEM[member brains: SuppressBehavior / CarryCasualty]
```

*Module point: everything runs where the squad already runs (CGF, the commander's node); a host without `CgfLogicPack` has no squad
and no care — as today for every play.*

#### 7.5.4 The rescue decision (approved, R-2013)

🔒 **User, `2026-10-13`:** *"Leans approved."* (medic carries to cover under covering fire, (a)–(c)) · *"Approved, write it into the design, do not start imolementing"* (the scored Rescue option, the re-decide, mid-rescue return).

`Rescue` = **WeightedProduct** of four considerations ⇒ any one near zero kills it, and Hold / Assault win as today:

| input (NEW) | what it reads | curve, lean | its job |
|---|---|---|---|
| `CasualtyUrgency` | the worst casualty's seconds left to bleed out, from `Health` and `InjuryThresholds.BleedPerSecond`, normalised by `BleedOutSeconds` (120) | rising as time runs out (inverse linear) | a man about to die under LIGHT fire is worth some risk |
| `CasualtyExposure` | how many pooled contacts (`SquadCognitiveState.Contacts`) have line of sight to the casualty and to the cover point (the `ThreatExposureTest` test, one sample each) | inverse: 0 seen ⇒ 1, all seen ⇒ 0 | heavy, aimed fire on the casualty's spot ⇒ no rescue |
| `SquadQuietSeconds` | now − `RecentSenses.SquadUnderFire` on the commander | rising, ~1 at ≥ 10 s (K2's quiet becomes this factor) | under fire now ⇒ no rescue |
| fire superiority | `SquadStrengthRatio` × inverse `SquadEnemyStrengthRatio` (existing) | as Assault's | we are winning the firefight |

- ⭐ **Re-decide**: `ChooseOptionOnce` decides once per reaction (`SquadContactResponseDecision.cs:17`) ⇒ while a casualty is down and
  uncared for, the reaction re-scores every `RedecideSeconds` (5 s) and on each `SquadMemberDown`.
- ⭐ **Mid-rescue**: a `SquadUnderFire` edge while the medic is still WALKING to him ⇒ the medic is ordered back to cover and the squad
  re-decides; once he is CARRYING ⇒ he keeps going (stopping in the open is worse).
- ⭐ **Fog**: exposure counts the squad's POOLED contacts, never the truth — an unseen sniper can still hit the medic.

#### 7.5.5 Decisions (all ✅ approved 2026-10-13)

| # | decision | why | rejected (one line) |
|---|---|---|---|
| K1 | `SquadMemberDown` on the commander, once per man | the `SquadLeaderDown` precedent; members never hear squad edges | — |
| K2′ | care starts when the scored `Rescue` option wins (§7.5.4); K2's "quiet ≥ 10 s" is one of its factors | a gate cannot weigh a dying man against light fire, nor exposure | the binary gate alone |
| K3′ | a designated **Medic** (`TacticalDesignation.Medic`); none in the squad ⇒ the nearest member in the fight who is not the leader | user R-2012; doctrine | the medic's own SOP hearing the edge (members never hear it; two would go) |
| K4′ | to the nearest **cover point** around the casualty hidden from the top threat (`FindCoverFromTarget`, slot 0 casualty) | user R-2012 | beside the leader (the K4 lean, replaced) |
| K5′ | the others **suppress** the squad's assigned contact (new `Suppress` order), then get their previous orders back | user R-2012; `Hold` does not make anyone fire (§7.5.1) | a timer-only switch; member-to-member messages |
| K6 | a DOWN leader hands over like a dead one; the runner's live test becomes "in the fight" | `SquadSensing.Succession` / `SquadManeuverRunner.cs:224` test `IsAlive` | — |
| (a) | a medic later also STOPS the bleeding (the drain stops once treated) — its own small slice | doctrine; `DESIGN_Injury_States.md` I3 already reserves "stabilised" | — |
| (c) | the suppress order names the squad's top / assigned contact; none ⇒ nothing to suppress (and Rescue is quiet anyway) | the existing assignment | waiting until the casualty's shooter is known |

#### 7.5.6 Slices *(R-a … R-d BUILT `2026-10-13` — §7.5.7; R-e live, passing — §7.5.7)*

| slice | what | rails |
|---|---|---|
| **R-a** | K6: `Succession` and the runner's `Live` on `Injury.IsInTheFight`; `TacticalDesignation.Medic`; `SquadMemberDown` + mask | a down leader hands over · a down member gets no order · one edge per man |
| **R-b** | `MemberOrderKind.Suppress` + library `SuppressBehavior` (forced `PostureNodes.Suppress` on a named contact) | a suppressor fires at a remembered contact it cannot see |
| **R-c** | `SquadCasualtyCarePlay` (Suppress → Go → Carry → Done) + `MemberOrderKind.CarryCasualty` | the medic waits until the coverers fired · he brings the man to the cover point · the orders return |
| **R-d** | the three inputs + `Rescue` option + the re-decide | heavy fire ⇒ Hold, the man waits · quiet + exposed-free ⇒ Rescue · a man about to bleed out under light fire ⇒ Rescue |
| **R-e** | a live scenario (`ua-casualty-care` + `-heavy` + `-leader`): a squad in contact, a man down, the medic drags him to cover under covering fire | §7.8.2, over HTTP |

#### 7.5.7 As built — R-a … R-d *(behaviors, `2026-10-13`, `CE-2152` C-c)*

| slice | as built | deviation from §7.5.2–§7.5.6 |
|---|---|---|
| **R-a** | `TacticalDesignation.Medic = 6` (CGF-local; ⚠ neither it nor `TeamLeader` is in the NED wire enum) · `SensorChange.SquadMemberDown = 15`, `Target` = the man, once per man, from `SquadSensing.MemberDown` (called beside `Succession`); recorded in `RecentSenses`; HSM event `Sensor.SquadMemberDown` (0xFF0F) · `Succession` and the runner's `Live` read `Injury.IsInTheFight` | ⚠ the "reported" mask is `SquadLeadership.DownReported`, not a new `SquadCasualtyMask` component — the leadership record is already the squad's CGF-local memory of its members' fate |
| **R-b** | library `Suppress` (`SuppressNodes.SuppressContact`): hold; aimed at the named contact when seen, blind at your own memory of him when hidden (`PostureNodes.Fire`, blind), at the squad's reported point (`FireAtPoint` action) when you never saw him; stops when he is down · `MemberOrderKind.Suppress` + `MemberOrder.Target` | the "never saw him" point fire is new: without it a coverer who never saw the contact would hold silently (the blind-fire executor needs a memory slot) |
| **R-c** | `SquadCasualtyCarePlay` (`CasualtyCareManeuver`, kind 11: Suppress → Go → Done; Go → Recall → Aborted) · the **covering gate** `SquadGates.Covering` (every coverer's rounds went down within 2 s; `FireGateMemory` in `SquadPlayState`) — ⭐ `CE-2227` (`2026-10-16`): the play's own fallback `CoveringSeconds` (the medic goes when the covering never comes) is **5 s**, was 3 — live the slowest coverer's first round comes 2–3.8 s after the order — ⭐ F-a's first half, built here · cover point by the commander's `FindCoverFromTarget` query (slot 0 casualty, slot 1 threat; no threat ⇒ where the medic waited) · `MemberOrderKind.CarryCasualty` · the man lying at the point ⇒ Done ⇒ `SquadLeadership.CaredFor` · fire while the medic WALKS ⇒ Recall to where he waited ⇒ Failure (re-decide) · library `CasualtyCare` runs the play alone | the cover query reads the casualty and threat only (not "the cover point is also hidden" — the query's own threat test scores that) · `CoveringSeconds` (3 s) sends the medic when nobody fires, traced as `Timeout` |
| **R-d** | inputs `CasualtyUrgency` (0 none · 0.8 fresh → 1 bleeding out), `CasualtyExposure` (share of identified pooled contacts with sight of the worst casualty — terrain LoS where this node holds terrain, else within 150 m), `SquadQuietSeconds` (0.2 under fire → 1 after 10 s; a casualty within 60 s of bleeding out lifts it, fully at 30 s) · `SquadContactResponse.Rescue = 4` · `ReactToContact`: re-decides every 5 s and on each `SquadMemberDown` while a casualty waits (a changed winner starts its drill; the same winner keeps running), runs the care play on Rescue, decides again when it ends; a man down with an EMPTY pool ⇒ Rescue without a decision · `BasicSquadSop` row: `SquadMemberDown` → `ReactToContact` | ⚠ **calibration**, measured against the existing options (`Assault` reaches ≈ 0.93 for a strong squad, `Hold` is 0.25): Rescue = product(urgency^0.5 · (1 − exposure) · quiet · (1 − enemy share)^0.5) — the floors and the dying-man lift exist because without them a fresh casualty in a quiet squad never beat Assault. ⚠ Exposure samples the casualty only, not the cover point (the cover query handles that) · ⚠ the no-terrain fallback (150 m) is a stand-in: on a node without terrain a close contact counts as seeing him |

**Calibration, as scored** (the rails in `SquadManeuverTests`): quiet + nobody sees him ⇒ Rescue (≈ 0.85) over Assault and Hold ·
under fire now with a contact close enough to see him ⇒ Rescue 0 ⇒ the man waits · same man, fire moved off, 10 s quiet ⇒ the
5-s re-decide picks Rescue · a man ~20 s from bleeding out, shot at 3 s ago, unseen ⇒ Rescue · a fresh man in the same light fire ⇒
the squad fights first · empty pool ⇒ Rescue at once.

**R-e, live (`2026-10-13`, `CE-2152`) — what the cluster taught, folded back:**

| measured | change |
|---|---|
| a killed enemy stays in the squad's pool until the members' memories fade (the pool is rebuilt from them), so "the pool is empty" came long after the last enemy fell (`ua-casualty-care-heavy`: the hostiles killed, no rescue in 20 s) | ⭐ "nothing to fight" = no pooled contact still alive (`CombatLife.IsAlive`; a heard contact counts as alive) — the re-decide and the empty-pool shortcut read it |
| ⭐ *(`CE-2353`, `2026-10-22`)* civilians and a covert (Neutral) man in view stay in the pool for as long as they are seen: on `uc-urban-battle` the hold-until-clear ("the pool is empty") held Squad A for 30 min, and the halted-carrier dismount row put every remounting squad out — while the platoon's SPOT already skipped them | ⭐⭐ ONE squad "enemy": `SquadContacts.IsEnemy` — heard = enemy; identified = alive, in the fight (`ThreatDanger.IsOutOfTheFight`), not Neutral (CV-8). Read by the SPOT, the flank sensor (SC-3), the halted dismount row, "nothing to fight" and the hold's end ("clear" = no enemy, not an empty pool) |
| a drill that is WON (`Assault` → Success when its enemy falls) ended the reaction with the man still down | ⭐ a won drill with a casualty waiting hands over to `Rescue` instead of ending |
| authoring the hostile's `"Roe"` crashed the whole cluster natively — pre-existing, `ua-universal-soldier` too, at base (`CE-2160`) | the demos' "holding fire" hostile has an empty weapon (`WeaponState.Ammo = 0`) instead |
| the winning drill under heavy fire (`Assault`) moves the whole squad, the Medic too | the `-heavy` check is "nobody is sent for him" (no `CarryCasualty`), not "the Medic stays put" |
| ⭐⭐ a bleeding man's every health drop is a `Hit` edge (`ThreatEvaluationSystem` reads any drop as a hit), and `SquadSensing.UnderFire` made each one `SquadUnderFire` — 📐 second-by-second probe: Rescue stuck at 0.29–0.38 (never quiet), and every care drill recalled the medic ~2 s after sending him, until the man bled out | ⭐ `UnderFire` ignores `Hit` edges from a member out of the fight; near misses, and hits on men still fighting, count (`CE2152_ADownMansBleeding_…`) |
| the leader down in `-leader`: the Medic, second in the roster, took command — and a leader is never sent, so a rifleman went | ⭐ succession passes over a `Medic` while anyone else can lead (§7.2 L1 deviation; `CE2152_SuccessionPassesOverTheMedic_…`) |
| the medic stopped 1.7 m from the man (his body nudged as he came) and `PickUp` failed on the first walk that ended out of reach; the drill then waited in `Go` for 60 s while the man bled out | ⭐ `PickUp` walks to him again (≤ 3 walks, within 6 m); the care play re-sends the carry every 2 s while the medic neither carries him nor still runs `CarryCasualty` |
| the casualty lay on the coverers' lines to the hostile, so the medic walking to him took their rounds | the scenario puts him out of every firing lane — ⚠ a squad with no friendly-fire awareness in its route choice is left open (the medic's walk does not avoid the base of fire's lanes) |

⭐ **Result `2026-10-13`:** `ua-casualty-care`, `-heavy` and `-leader` all PASS every check over HTTP (the `-heavy` "drill ended" read
needed a checker fix: the route keeps the last drill, inactive, when none runs).

Rails: `SquadManeuverTests.CE2152_Rescue_TheEnemyKilledButStillRemembered_TheSquadGoesForHim` (red only with BOTH fixes removed —
either one closes the case it pins).

⚠ **Measured calibration step** *(probe, `2026-10-13`)*: in the "quiet, hidden casualty" rail the inputs read urgency 0.6 · exposure 0 ·
quiet 1 · strength 0.81 · enemy share 0.09 · ammo 1 ⇒ Assault **0.888** vs Rescue **0.883** — a coin toss. The urgency floor went to
**0.8** (Rescue ≈ 0.95); under light fire a fresh casualty then scores ≈ 0.55 against Assault's 0.89, so the squad still fights first.

⚠ **§7.8.2 check ⑧ changed with the build**: "each member runs what he ran before ①" cannot hold — after the care the reaction DECIDES
AGAIN (the fight may have moved on). ⑧ is now *"the drill is no longer `CasualtyCare` and every member in the fight has an order of it"*.

### 7.6 Fire and movement — the same pattern *(behaviors, `2026-10-13`; build-state: F-a … F-d BUILT (§7.6.1, §7.6.2, §7.6.4), the Assault route BUILT (§7.6.3); F-e live — ✅ approved (R-2013, leans (b)))*

📖 **Doctrine (general knowledge, ⛔ not in the corpus):** two drills, not one. **Bounding overwatch** is used BEFORE contact: one element
watches, ready to fire, while the other bounds 20–50 m to the next cover; then they swap. **Fire and movement** is used IN contact: the
base of fire SUPPRESSES while the other element rushes 3–5 s (≈10–15 m: "I'm up, he sees me, I'm down") to cover, then fires so the first
can move; a mover goes only after "Covering!", and calls "Set!" when down in cover.

**Measured `2026-10-13`:** `BoundingOverwatchPlay` (`Brains/BoundingOverwatchBehavior.cs:88-150`) — half the squad `AdvanceTo` the
moving element's centre + `min(BoundMetres 30, distance)` toward the objective (`:126-147`), the other half `Hold`; the swap is the movers
within 3 m (`SquadManeuverRunner.ElementArrived`, XY) or `BoundTimeoutSeconds` 60 (`:119-124`); no cover query for the bound point. ⇒ the
coverers do not necessarily FIRE, the bound is geometric, the swap is distance-only. The other four tables (`DangerAreaCrossing`,
`HillCrestHullDown`, `StackAndRoomEntry`, `TravellingOverwatch`) have no play (graph: 10 `*Maneuver` classes, 6 `*Play` structs).

**The pattern (approved): the commander coordinates; a phase changes on a GATE it can read; it speaks only through orders.**

| gate | read as | feeds |
|---|---|---|
| **covering** | every coverer fired within the last 2 s (its `WeaponState.Ammo` dropped / its weapon channel ran a fire) | `PhaseEventKind.ShotFired` |
| **set** | every mover stopped (arrived) AND at a cover point (hidden from the top threat) or prone | `PhaseEventKind.DefiladeReached` |
| fallback | a timeout per phase | as today |

- ⭐ Order kinds: `Hold` (watch) · `Suppress` (§7.5) · **`RushTo(cover point)`** NEW — an `AdvanceTo` to an EQS cover point at most
  `RushMetres` (15 m) ahead, done when *set*.
- ⭐ **`FireAndMovementPlay`** NEW: two halves (lean (b): halves first, pairs later); phase A: half 1 suppresses, half 2 rushes; *set* and
  *covering* ⇒ swap. **`BoundingOverwatchPlay`** keeps `Hold` for its coverers until contact, then gives them `Suppress`; its bound point
  becomes a cover point.
- Casualty care (§7.5) is the same pattern with one mover (the medic) and one gate pair.

Rejected (one line each): **each pair coordinating peer-to-peer** — a new member-to-member channel, when the commander already reads
every member each frame on the same node · **time-only rushes** — they cannot tell whether the mover reached cover · **one drill for both** —
watching and suppressing are different jobs, and before contact there is nothing to suppress.

| slice | what |
|---|---|
| **F-a** | the *covering* and *set* gates feeding `ShotFired` / `DefiladeReached` |
| **F-b** | `RushTo` + `FireAndMovementPlay` (halves) |
| **F-c** | `BoundingOverwatchPlay`: suppress on contact, cover-point bounds |
| **F-d** | pairs (buddy teams) |
| **F-e** | the live scenarios `ua-bounding-overwatch` (after F-c) and `ua-fire-and-movement` (after F-b) — §7.8.3, over HTTP |

#### 7.6.1 F-a / F-b in detail *(behaviors, `2026-10-13`, `CE-2158`; build-state: BUILT — within the approved §7.6 pattern; as-built at the end of this section)*

**Measured `2026-10-13`** (graph CLI + reads): the *covering* gate is BUILT (`SquadGates.Covering`, R-c); there is no *set* gate;
`SquadManeuverRunner.AskTerrain` keeps only the TOP answer of the commander's query, while `EqsCognitiveBuffer` holds up to 16 ranked
answers; `FindCoverFromTarget` generates terrain cover points near slot 0, keeps those hidden from slot 1, and scores nearness and
how hidden each one is — it knows nothing about "ahead". ⇒ "ahead, and at most `RushMetres`" is the play's pick over the whole buffer.

```mermaid
stateDiagram-v2
    [*] --> Cover0
    Cover0 --> Rush0: ShotFired (covering + picks ready, or CoveringSeconds)
    Rush0 --> Cover1: DefiladeReached (set, or RushTimeoutSeconds)
    Cover1 --> Rush1: ShotFired
    Rush1 --> Cover0: DefiladeReached
    Cover0 --> Aborted: Abort
    Rush0 --> Aborted: Abort
    Cover1 --> Aborted: Abort
    Rush1 --> Aborted: Abort
```
*What the picture shows that prose hid: a bound is TWO phases. The mover waits in `Cover_e` until the other half is firing AND its own
cover points are picked; only `Rush_e` moves anyone — so at no moment are both halves up.*

```mermaid
classDiagram
    class ISquadPlay~TParams~ { <<interface, exists>> }
    class SquadManeuverRunner { <<exists>> +AskTerrain() +AskTerrainAll() NEW }
    class SquadGates { <<exists>> +Covering() +Set() NEW }
    class FireAndMovementManeuver { <<new, kind 12>> Cover0 Rush0 Cover1 Rush1 Aborted +MovingElement(phase) }
    class FireAndMovementParams { <<new>> Objective RushMetres Speed ArrivalRadius CoverSearchRadius CoveringSeconds RushTimeoutSeconds PickX/Y/Z[16] CoverMask PickedPhase }
    class FireAndMovementPlay { <<new>> }
    class FireAndMovementBehavior { <<new, library "FireAndMovement">> }
    class FireAndMovementParamsJsonDto { <<new>> }
    class SquadDrillTrace { <<exists, O-a>> }
    ISquadPlay <|.. FireAndMovementPlay
    FireAndMovementPlay ..> FireAndMovementManeuver : table
    FireAndMovementPlay ..> SquadGates : covering / set
    FireAndMovementPlay ..> SquadManeuverRunner : AskTerrainAll(FindCoverFromTarget)
    FireAndMovementBehavior ..> FireAndMovementPlay : Tick
    FireAndMovementBehavior ..> FireAndMovementParamsJsonDto : resolves
    SquadManeuverRunner ..> SquadDrillTrace
```

```mermaid
sequenceDiagram
    participant C as commander (FireAndMovementPlay)
    participant Q as its EQS child sensor
    participant B as base of fire (half 1−e)
    participant M as movers (half e)
    C->>B: Suppress(top contact)
    C->>M: Hold
    C->>Q: FindCoverFromTarget(slot0 = lead mover, slot1 = threat)
    Q-->>C: up to 16 cover points
    C->>C: pick per mover — ahead ≥ 3 m, ≤ RushMetres from him, 2 m apart · none ⇒ a geometric point, cover false
    Note over C: covering — every live armed coverer fired in the last 2 s
    C->>M: AdvanceTo(pick, 1 m) — RushTo
    Note over C: set — every live mover within 1.5 m of his pick
    C->>M: Suppress(top contact)  [they are the base now]
    C->>B: Hold, then RushTo
```

| decision | lean, as built | why |
|---|---|---|
| where "ahead" lives | the play's pick over the whole buffer (`AskTerrainAll`); `AskTerrain` becomes its one-answer wrapper | one query implementation; the template stays a plain cover query |
| a mover with no cover point ahead | a geometric point `min(RushMetres, distance)` toward the objective, `cover = false` | the drill must not stall in the open; the trace shows the point was not cover |
| *set* at a non-cover point | arrival counts | ⚠ deviation from §7.6's "or prone": no prone order exists for a play yet — the next phase's `Suppress` is the posture |
| no contact at all | the base of fire HOLDS (watches); *covering* then waits out `CoveringSeconds` | nothing to suppress (§7.6: before contact is bounding overwatch's job) |
| the end | both halves' centres within `ArrivalRadius` (20 m) of the objective ⇒ Success | as `BoundingOverwatchPlay`; the assault is the next drill |

Rejected: one query per mover — up to 8 sensors per phase for a pick the whole buffer already answers · the movers' own positions as
the cover-query centre each tick — a moving centre re-solves every frame and the pick flickers.

**As built `2026-10-13` (F-a second half + F-b, `CE-2158`):** `FireAndMovementManeuver` (kind 12, Cover0/Rush0/Cover1/Rush1/Aborted) ·
`FireAndMovementPlay` + library `FireAndMovement` (commander) · `SquadGates.Set` (every live mover within `SetMetres` 1.5 m of his order
point) · `SquadManeuverRunner.AskTerrainAll` (the whole buffer; `AskTerrain` is now its one-answer wrapper) · defaults `RushMetres` 15,
`Speed` 4, `ArrivalRadius` 20, `CoveringSeconds` 3, `RushTimeoutSeconds` 12, pick timeout 5 s · the movers' picks live in the play's
params — ⛔ SUPERSEDED by F-c: they moved to the shared `SquadCoverPicks` / `SquadCover` (§7.6.2), so `PickX/Y/Z` and `PickedPhase` are gone. Rails `SquadManeuverTests.CE2158_FireAndMovement_*` (4). ⚠ Not yet: the live
`ua-fire-and-movement` (F-e) and the SOP route into it (the contact reaction's `Assault` still runs `SuppressAndManeuver`) — ⛔ SUPERSEDED: both built (§7.8.3, §7.6.3).

**As built `2026-12-12` (CE-2535, R-2155 ①, user: "1 approved"):** ⭐ a RUSH ends when MOST of the moving half is set — `SquadGates.SetMost`,
a strict majority (2 of 2, 2 of 3, 3 of 4); ⛔ SUPERSEDED for the rush: `SquadGates.Set` (every mover; still the gate of the other plays). ⭐ the
order may carry `SuppressAt` — the REPORTED enemy position; a squad that pools no contact of its own suppresses it with its covering half
(`Suppress`, no target, the point) instead of holding; `PlatoonAttack`'s rush order sets it to the objective. 📐 of-platoon-attack: a 4 s rush's
phase lasted 5–13 s (one slow man or the 12 s timeout); the covering half held and fired 0 rounds in 25 s, so "covering" never came. Rails
`CE2535_FireAndMovement_ThreeMovers_TwoSet_TheHalvesSwap`, `…_NoContactOfItsOwn_TheCoveringHalfSuppressesTheReportedPosition` (red-proved).
⭐ `2026-12-16`: the platoon's re-read of contact (A-7) is ON — at `EnterApproach`, once backend's CE-2581 (a late path answer installed on a newer move) was fixed; tracker CE-2535.

**As built `2026-12-12` (CE-2537; user: "promenading in the middle of the street … seek cover behind cars and building edges and shoot from
those"):** ⭐ every squad play — a member SENT MOVING whose move ended (navigation no longer `InProgress`, ≥ `MoverSettleSeconds` after the
order) and who is THREATENED is told to HOLD at his point, a `CombatPosture` post of `SetMetres` (an open point ⇒ prone, D-13), once per issue
(`SquadManeuverRunner.HoldTheArrived`); ⛔ was: his `AdvanceTo` ended on arrival and he had no task until the phase changed (📐 uf-car-shootout:
25 s, five enemies known, walking the street). Rail `CE2537_InContact_AMoverWhoArrived_HoldsThere_WhileHisElementStillMoves` (red-proved).

**As built `2026-12-13` (CE-2544):** the suppressor's stay-in-cover rule (CE-2537 ②, `ReachesFromCover`) is for the ordinary soldier only — a man `TemperamentOf.Willing` to take the exposure still seeks a better firing position (📐 ts-aggression's bold man never advanced).

**As built `2026-12-12` (CE-2538, [R-2156](../../blueprints/RULINGS.md); user: "short fast runs … now he moves way too slowly despite he is being exposed"):** ⭐ a rush under fire is NOT aimed — a THREATENED man moving on his feet (any play's move, any library move) is marked `UnderFireMove.Rushing` by the under-fire reflex; his rounds are held (`RushFire.HoldsFire` → `HoldMoving` in `AimAndFireExecutor` and `FireAtPointExecutor`) and a held weapon reads Ready (HoldMoving), so the gait never turns or slows him to an aim (📐 measured: ~2.1 m/s crouched, 0.75 m/s while blind-firing, ×0.6 aiming across his path). He fires once there. Two exceptions fire on the move (`FiresOnTheRush`) — ⚠ AIMED as built, so they turn to fire: Ready kept the gait from turning him and his aim never completed (bc-room-clear); R-2156's unaimed hip fire needs the executor to fire without facing, not built: ALONE (no live friend within 30 m to cover him) and CLOSING (an enemy within 40 m inside 45° of his way — the assault through the position). Supersedes "fire on the way" for a threatened rush (Eqs Consuming Behaviours §9.6a, now narrowed). ⭐ "Covered" (as rebuilt the same day, user: "covered = a stationary friend nearby"): a living friend in the fight within 30 m who runs no move and SEES an enemy (`UnderFire.FriendCovering`) — any friend near made a squad in contact on the move hold its fire entirely. ⭐ Amended the same day: an enemy within 15 m in ANY direction (close quarters, `CloseQuartersMetres`) is fought on the move too — a building clear is not a rush between covers (📐 bc-house-clear). Rail `CE2538_ARushBetweenCovers_HoldsFire_AloneOrAssaulting_FiresUnaimed` (red-proved).

**As built `2026-12-12` (CE-2540, found by the realism pack's P3):** a suppressor goes UP at once when only a higher stance reaches, but DOWN only once
the lower stance has kept reaching for `PostureNodes.SuppressLowerSeconds` (3 s) — ⛔ was: the lowest reaching stance re-picked every second, so a target's
remembered spot shifting flipped him standing ↔ prone each second. Rail `CE2540_ASuppressor_GoesUpAtOnce_DownOnlyAfterItKeepsReaching` (red-proved).

#### 7.6.2 F-c — bounding overwatch on the same gates *(behaviors, `2026-10-13`, `CE-2158`; build-state: BUILT)*

**Measured before the build:** `BoundingOverwatchPlay` gave its coverers `Hold` whatever the contact, bounded to the formation shifted
`BoundMetres`, and swapped on `ElementArrived` (3 m) or the timeout; F-b's cover pick lived inside `FireAndMovementPlay`.

```mermaid
classDiagram
    class SquadCover { <<new, static>> +Make() +Pick() +Has() +Spend() +IsReady() MinProgress 3 m · spacing 2 m · timeout 5 s }
    class SquadCoverPicks { <<new>> X/Y/Z[16] CoverMask Ready(bit per element) }
    class SquadManeuverRunner { <<exists>> +AskTerrainAll(threat) +AskTerrainAll(point) NEW +TopContact(liveOnly) NEW }
    class FireAndMovementPlay { <<exists, F-b>> }
    class BoundingOverwatchPlay { <<exists, CHANGED>> }
    class BoundingOverwatchManeuver { <<exists, CHANGED>> +DefiladeReached swaps }
    FireAndMovementPlay ..> SquadCover
    BoundingOverwatchPlay ..> SquadCover
    SquadCover ..> SquadCoverPicks : in the play's params
    SquadCover ..> SquadManeuverRunner : AskTerrainAll(FindCoverFromTarget)
    BoundingOverwatchPlay ..> BoundingOverwatchManeuver : table
```
*What the picture shows that prose hid: there is ONE cover pick, used by both drills, so the "ahead, within one move, 2 m apart" rule
cannot drift between them.*

```mermaid
sequenceDiagram
    participant C as commander (BoundingOverwatchPlay)
    participant Q as its EQS child sensor
    participant W as watchers (element 1−e)
    participant M as movers (element e)
    C->>M: AdvanceTo(cover pick, else formation + BoundMetres)
    C->>W: Hold (watch) · on a LIVE pooled contact ⇒ Suppress(it)
    C->>Q: FindCoverFromTarget(slot0 = the WATCHERS' lead, slot1 = threat · before contact the objective as a point)
    Q-->>C: up to 16 points ⇒ SquadCover.Pick for the next bound
    Note over C: set — every mover within 1.5 m of his point ⇒ DefiladeReached · every mover STOPPED short (CE-2461) ⇒ BoundComplete · else BoundTimeoutSeconds ⇒ BoundComplete (Timeout)
    C->>W: AdvanceTo(their picks) — they bound next
```

| decision | as built | why |
|---|---|---|
| when the next bound's cover is asked | while the current element bounds, around the WATCHERS' lead | the picks are ready when the swap comes; no stop between bounds |
| what the cover hides from before contact | the objective, as a context POINT (`EqsSensor.ContextPoint1`, `Point1Bit`) | the enemy is expected there; there is no entity to aim at |
| the swap event | *set* ⇒ `DefiladeReached` (new rows in the table), the clock ⇒ `BoundComplete` | the trace says which; `BoundComplete` on a timeout is O-a's "Timeout" |
| ⭐ a bound whose movers all STOPPED short *(`CE-2461`, `2026-11-20`, Urban Fight Suite U2)* | over now (`BoundComplete`, not Timeout): `SquadGates.MoversStopped` — every live mover's `NavigationStatus.Result` is no longer `InProgress` (arrived short, blocked, unreachable), ≥ `MoverSettleSeconds` 3 s after the order; the CE-2284 stall test still counts it | 📐 `uf-corner-fight` live: a bound waited its whole 40 s for a man whose move had ended 6 m short — the element advanced ~10 m per 40 s. The hill attack's baseline wait (CE-2439) reads the same status the same way; it is a declared brain-phase read (`AiBrainReads`) |
| ⭐ a bound never takes a man past the overwatch's support *(`CE-8321`, `2026-11-24`, exp/agg-behaviors)* | `BoundingOverwatchPlay.BoundPoint`: a mover's point (his cover pick or the formation's bound) is pulled back to `MaxLeadMetres` (50 m — the top of doctrine's 20–50 m bound) from the COVERING element's centre, and a man already that far holds where he stands; `MoversSet` judges each man against what he was told (a cover gate only when his order IS his pick) | 📐 live village-street-mg-flank: his teammate's move stalled, the element's centre lagged, and each bound sent the front man 30 m past where he stood — 75 m ahead of his overwatch, alone in the open. Rail `SquadManeuverTests.CE8321_*` |
| ⭐ a man more than `MaxLeadMetres` BEHIND the overwatch closes up *(`CE-2535`, `2026-12-16`, behaviors)* | `BoundingOverwatchPlay.BoundPoint`: "lead" is measured ALONG the bound's direction; a straggler more than 50 m behind the covering element's centre is sent at least up to its line (his cover pick if it is ahead of the overwatch, else a bound of `max(bound, behind)` straight on). ⚠ Only beyond 50 m — the leapfrog's mover is one bound behind its overwatch normally | 📐 of-platoon-attack (live): Squad 1's Leader, 108 m behind after a stress break, was given his own spot as his bound (the clamp read plain distance as 'ahead'), so his element was never Set and the platoon waited on `AssaultSet`. Rail `SquadManeuverTests.CE2535_AManBehindTheOverwatch_ClosesUp_NeverHoldsWhereHeIs` |
| ⭐ a squad in contact moves by RUSHES — every member *(`CE-8328`, `2026-11-25`, exp/agg-behaviors)* | `TacticalGait.Threatened` (the ONE "threatened", AQ96 / R-265) is also true when his commander's squad pool holds an enemy (`SquadContacts.IsEnemy`: alive, in the fight, not neutral) within `SquadContactMetres` 300 m (small-arms area-fire reach) — so the rush pace and the crouched gait apply to the man whose own memory is empty | 📐 live village-street-fight: a bounding man's own memory was empty, he had not been fired at for 10 s, and his move fell from the rush to a 1.9 m/s upright walk across the open while his squad was in contact. Rail `TacticsTreesTests.CE8328_*` |
| ⭐ the covering element, before contact, holds PRONE from an open post *(`CE-8329`, `2026-11-25`, exp/agg-behaviors)* | `BoundingOverwatchPlay.OrderFor`'s pre-contact Hold carries D-13's OPEN post at the man's own spot (`MemberPost { Set, Radius = SquadDefendPlay.PostRadius, Open }`) — CombatPosture's `AtOpenPost` lays him prone; on contact the Suppress branch (D-15) is unchanged | 📐 live village-street-fight: the covering pair, ordered a bare Hold, chose Advance in place and stood crouched in the open > 5 s while the bounders moved. Doctrine: overwatch uses cover, prone where there is none (ATP 3-21.8). Rail `SquadManeuverTests.CE8329_*` |
| ⭐ the same for BREAK CONTACT *(`CE-2461`)* | `BreakContactPlay.PhaseComplete` ends a bound on `MoversStopped` too (S2-F) | 📐 deterministic U2: the element stood 60 s with no task |
| ⭐ BREAK CONTACT ENDS WHEN THE CONTACT IS BROKEN *(`CE-2465`, `2026-11-21`, Urban Fight Suite U2-4)* | `BreakContactPlay.Outcome` succeeds once each element has ended a bound (`BoundsDone`) and the squad is in a lull (`SquadSopConditions.InALull`: no fire at it, no new contact for `LullSeconds` 10 s), as well as when both elements reach the point; ⛔ an ordered `To` with no threat still goes all the way. ⛔ SUPERSEDED: "until both are there" was the only end | 📐 deterministic U2 held to 420 s: a mover whose cover picks (≥ 3 m nearer on paper) never moved him kept his element 30 m from the answer, the squad standing upright and still for 280 s |
| ⭐⭐ …AND NOBODY IS LEFT IN THE ENEMY'S SIGHT *(`CE-2472`, `2026-11-21`, found by CE-2470's regression)* | the lull end also needs every live man out of an identified enemy's sight — by HIS OWN perception (`AfterContact.InAnEnemysSight` → `LookAt.InSightNow`: he saw the enemy with his eyes within 0.5 s; sight goes both ways); and a man in sight whose cover pick is within `CreepMetres` 1.5 m of him (the creep — the pick that does not move him) gets ONE rush toward the EQS retreat answer instead. ⛔ Never the terrain or the UnderFire sight grid from the brain (R-2037 *the brain never reads world geometry*; 🔒 user, restated: *"brain needs to ask about the environment using sensors and EQS and never directly - those might run on different nodes"*) | 📐 U2 probed: Rifleman 1 sat 30 m in front of Red's corner from 105 s to 164 s, through the whole break; before CE-2470 he likely broke and ran on his own, which hid it |
| ⭐ a cover point on another storey or a ledge *(`CE-2461`)* | never picked: `SquadCover.Pick` skips a point more than `MaxClimbMetres` 1.5 m above or below the mover (fire and movement and break contact share it) | 📐 live: picks at Z = 3 beside a house left the movers standing under them |
| a pooled contact that is DEAD | skipped (`TopContact(…, liveOnly: true)`); when the threat goes, the watchers go back to `Hold` | the pool remembers the dead until they age out — 📌 measured: the resumed bound suppressed a body (`CE2123` red) |

Rejected: a cover pick per play — two copies of one rule · asking at swap time — the movers would stand while the query runs ·
`TopContact` live-only for every caller — `SuppressAndManeuver` and casualty care end on their own target's death; changing them is out of
F-c's scope.

Rails `SquadManeuverTests.CE2158_BoundingOverwatch_*` (2) and `CE2123_ABoundingSquadReactsToContact_ThenResumesItsBound` (the dead
contact). F-b rails unchanged after the move onto `SquadCover`.

**What the live runs taught (`2026-10-13`, folded in):**

| measured | so |
|---|---|
| on the open north-south street (the first `ua-bounding-overwatch` / `ua-fire-and-movement`) no bound and no rush ever ended in cover: the walls stand ~30 m to the side and give < 3 m of progress | ✅ correct refusal — the scenario, not the pick, was wrong. `ua-bounding-overwatch` now bounds north at x≈140 to Block B's 20 m south face |
| the 0.5 m Low Wall is NO cover for the query: a point candidate is judged at the CROUCHED eye (`CheapLineOfSightTest`, Viewer = Slot), and the movers are not ordered prone | rail `TerrainEqsTests.CE2158_FindCoverFromTarget_HiddenFromAPointOrAnEntity_FindsBlockBsSouthFace` pins both (a point and an entity agree) |
| 3 of 5 cover queries never answered: dropped after each answer and re-made on the same part id and epoch, `ScoreDelta` suppressed an unchanged (empty) answer | ⇒ `AskTerrainAll` asks with `AlwaysPush` (EQS §17.6.1) |
| the last bound started 34 m short of the face; the pick allowed one bound + 2 m | ⇒ a bound may stretch to `BoundMetres × 1.25` to end in cover (`CoverStretch`; "bound 20–50 m to the next cover"); fire and movement keeps rush + 2 m (`SquadCover.Make` takes the reach) |
| a pick could land where a man of the other element already stands | ⇒ `SquadCover.Pick` keeps 2 m from every other live member too |
| the hostile is seen ~150 m up the open street; a scripted move through `/attribute` answered ok and never moved him | the demo starts in sight of him; "watchers hold before contact" stays a rail (`CE2158_BoundingOverwatch_TheWatchersSuppressOnContact`) |
| the swap came while the cover movers were 2.6–3.9 m short (one 3 m gate), and the drill could end mid-bound once both centres were near the objective | ⇒ a man sent to cover is ordered to 1 m of it and is set within 1.5 m (`MoversSet`); the drill waits for a cover bound to finish. Live: the cover bounds now end 0.1–0.5 m from the point |
| ~~⚠ OPEN: both halves read as moving for 1.1–3.6 s right after a swap~~ ✅ **SOLVED `2026-10-14` — a CHECKER bug, not the drill:** check ① grouped the men into halves by the order their NAMES are listed (first three, last three), while the drill's elements come from the roster partition. Grouped by the drill's own element (the member's `role` in `/squad`), the longest overlap is **0.0 s** | `ua-bounding-overwatch` 9 of 9; the checker logs every overlap with who moved and how far from his point |

#### 7.6.3 The contact reaction's Assault closes by fire and movement first *(behaviors, `2026-10-14`, `CE-2158` F-e; build-state: BUILT)*

**Measured:** `ReactToContactBehavior.Run` ran `SuppressAndManeuverPlay` for `Assault` at any range (`SquadContactBehaviors.cs`, the drill
switch); its flank query is a `FlankSearchRadius` (40 m) circle around a base-of-fire member, so from 150 m the "flank" is 40 m out of
the base and the assault then walks the rest in the open. Fire and movement (§7.6.1) is the drill for closing IN contact.
**Design basis:** §7.6 ("fire and movement is used IN contact") and §3 (S&M = flank, then assault through); ⛔ searched `docs/` + `.dev/`
for a ruling on WHEN to close vs flank — none found; the lean below is mine.

```mermaid
stateDiagram-v2
    [*] --> Undecided
    Undecided --> Closing: top live contact farther than CloseMetres + one rush
    Undecided --> Flanking: nearer
    Closing --> Flanking: most of the squad within CloseMetres, or FireAndMovement ends
    Flanking --> [*]: SuppressAndManeuver Success or Failure
```

*What the picture shows that the prose hid:* the closing stage cannot END the reaction — every way out of it goes to the flank, because
the assault is what was decided; only the flank's own outcome reaches the reaction's success / hold-on handling.

| decision | as built | why |
|---|---|---|
| the threshold | `CloseMetres` 50 m; closing starts only beyond 50 + `RushMetres` 15 | the band stops a squad at 51 m from closing for one rush and flanking at once |
| when it is closed | **more than half of the live men within 50 m of the objective** (`MostWithin`), or fire and movement ends (its own "both halves' centres within 50 m", a half gone, could not start) | 📐 live (`tt-react-contact`, the cluster rail): the leader soldier stands on the z 9 spot no move works from (§6.1a); his half's centre stayed 60 m out, fire and movement never succeeded and the flank never came. ⛔ First build used fire and movement's own Success only — SUPERSEDED |
| the objective | where the top LIVE contact stood when the Assault began | fire and movement takes a point; the flank re-reads the contact |
| where it lives | `ReactToContactParams.Close` + `ReactToContactState.AssaultStage`, one play state (the play is reset between the two) | one play at a time on the S1 runner (§4.3); no new behaviour |

Rejected: **a new decision option ("Close")** — the decision picks WHAT (assault / break / hold), range picks HOW · **S&M with a bigger
flank radius** — a 150 m flank is still a walk in the open · **re-checking the range during the flank** — a squad pushed back would
oscillate between drills.

**⭐ `CE-2454` (behaviors, `2026-11-20`; build-state: BUILT) — a LONE man's assault presses on with his attacking order.** 📐 Live
`ia-area-defend`: the one-man squad clearing House A was fired on from a window 20 m out; the decision chose `Assault`, the flank cannot start
with one live man (`SuppressAndManeuverBehavior.cs` Start, `live < 2` — Aggregate Squad §5), so the reaction fell to the hold-on and he
STOOD in the open for **46 s** until the squad forgot the contact. ⭐ Now: an `Assault` that could not start, in a squad with ONE man in the
fight, whose paused order ATTACKS (`Attack`, `ClearBuilding`, `Bound`, `FireAndMovement` — `CurrentOrders.Of`) ENDS the reaction
(`ReactToContactBehavior.PressesOn`) after the return-fire hold: the order resumes, its member posture fights, and a contact in the house
is the room drill's (`CE-2453`). A squad of two or more, a lone man on any other order, and a chosen `Hold` are unchanged.

```mermaid
stateDiagram-v2
    [*] --> ReturnFire
    ReturnFire --> Drill: DecideAfterSeconds (3 s)
    Drill --> Flank: Assault, two or more live
    Drill --> PressOn: Assault, one man in the fight, the paused order attacks (CE-2454)
    Drill --> HoldOn: Assault, one man, any other order / Hold / a drill that could not start
    PressOn --> [*]: Success, the paused order resumes
    HoldOn --> [*]: the contact is clear
```

*What the picture shows that the prose hid:* before `CE-2454` every arrow from a lone man's `Drill` went to `HoldOn`, whose only exit is
the contact being FORGOTTEN — a timer nobody chose. Rejected: **"an assault that cannot start becomes Hold at choice time"** (Aggregate
Squad §5's note) — for a real lone man that IS the measured 46 s stall · **build D-5's one-man fire and movement first** — at 20 m the
assault goes straight to the flank, which still fails · **end every lone man's reaction** — a lone man on a march would walk on under fire.
Rail `SquadManeuverTests.CE2454_ALoneClearer_PressesOn_WhenHeCannotAssault` (three cases).

**⭐ `CE-2457` (behaviors, `2026-11-20`; build-state: BUILT) — the squad SOP's LAST row: no task, an enemy still known ⇒ HOLD.** 📐 Live
`uf-car-shootout` ([Urban Fight Suite](DESIGN_Urban_Fight_Suite.md) U1): both squads broke contact at ~120 s; with no order to resume, the
reaction ended into nothing — a man under command never reacts for himself (`BasicInfantrySop` "Under command → his unit reacts for him"), so every
survivor fell to his "Idle" row and STOOD in the street 60–120 s, a wounded man among them. ⭐ Now `BasicSquadSop` ends with
`SquadSopConditions.KnowsAnEnemy` (the pool holds an enemy — `SquadContacts.AnyEnemy`, the rule the reaction's "nothing to fight" reads) →
**do-when-idle `SquadHold`**: every man `CombatPosture` where he is (cover, eyes out); the lull row above still brings a casualty in. Do-when-idle
(origin Sop), so any order or contact row replaces it at once (`BehaviorIngressSystem` admits an order over it). Rejected: **a reaction at
`Alert`** — it would pause an order that arrives meanwhile · **in each man's SOP** — the man under command never reacts for himself; the squad is
the one that decides (CE-2123 S2). Rail `SquadManeuverTests.CE2457_ASquadWithNoTask_HoldsWhileItKnowsAnEnemy` (3 cases), red-proved.

**⭐ `CE-2617` (behaviors, `2026-12-28`; build-state: BUILT) — the same hold for a squad UNDER A PLATOON, between the platoon's orders.** ⛔ The
CE-2457 row above sits BELOW the `UnderCommand` row ("Under a platoon → the platoon reacts for the squad", R-2072), which wins first ⇒ a platoon's
squad never reached it. 📐 `of-platoon-flank-contact` (journal + walker probes): Blue Squad 2's bound (`InfantrySquadMove`) ended with Success,
`PlatoonBound` gave it no order for 5–20 s, the squad and its men had NO behaviour, and Grenadier 4 stood crouched in the open, seen by a known enemy,
under three near misses (the L1 realism red). ⭐ Now a row ABOVE `UnderCommand`: under a platoon · an enemy known · **do-when-idle `SquadHold`** — the
lowest rank, so the platoon's next order replaces it at once, and no contact reaction is taken from the platoon (the `UnderCommand` row still stands
the squad's contact rows aside: `CE2358_*` green). Rail `SquadManeuverTests.CE2617_ASquadUnderAPlatoon_WithNoTask_HoldsWhileItKnowsAnEnemy`.
Rejected: **fixing `PlatoonBound` alone** — every platoon play would need the same gap filled; the squad's own idle fallback covers all of them by
construction · **moving the CE-2457 row above `UnderCommand`** — it would sit above a lone squad's contact rows and pre-empt `ReactToContact`.

Rail `SquadManeuverTests.CE2158_ReactToContact_AFarContact_IsClosedByFireAndMovement_ThenFlanked` (one man left behind); the cluster rail
`SquadTacticsScenarioTests.CE2123_ABoundingSquadMeetsTheEnemy_…` now expects kinds 2 → 7 → 12 → 3 → 2; the near case stays
`CE2123_ReactToContact_HoldsAndReturnsFire_ThenAStrongSquadAssaults` (60 m ⇒ the flank at once).

#### 7.6.4 F-d — fire and movement in pairs *(behaviors, `2026-10-14`, `CE-2158`; build-state: BUILT `2026-10-14` — the approved slice F-d, lean (b) "halves first, pairs later"; as-built at the end)*

📖 **Doctrine (general knowledge):** inside a fire team the rush is by BUDDY PAIRS — one man up while his buddy fires, then the buddy.
**Measured:** `FireAndMovementPlay` moves a whole half per `Rush_e` (`SquadGates.Set` over `SquadGates.Element(e)`); the halves come from
`BoundingOverwatchManeuver.ComputePartitionInputs` (first half, second half of the roster).

```mermaid
stateDiagram-v2
    [*] --> Cover_e
    Cover_e --> RushA_e: covering
    state "Rush_e (one phase of the table)" as R {
        RushA_e --> RushB_e: the A buddies set
    }
    RushB_e --> Cover_1minus_e: the B buddies set - the halves swap
```

*What the picture shows that the prose hid:* the buddy step is INSIDE one table phase — the phase table, its events and the trace are
unchanged; only who moves inside `Rush_e` changes.

| decision | ⭐ as designed | why |
|---|---|---|
| the switch | `FireAndMovementParams.Pairs` (authored `Pairs`, default false) | the halves drill stays the default; a demo or an order turns pairs on |
| who is A, who is B | the moving half's members by rank: even = A, odd = B | rank order is the roster order the author controls; a casualty re-pairs the rest |
| who covers a moving buddy | the other half suppresses as before, AND the waiting buddies of the moving half suppress | "one man up while his buddy fires" |
| the gates | *covering* before A (as before); A *set* ⇒ B goes (a re-issue, not a phase change); B *set* ⇒ the halves swap | no new table rows; the trace shows `DefiladeReached` once per swap as today |
| runtime memory | `FireAndMovementParams.Buddy` (0 = A moving, 1 = B moving) | the play's own memory lives in its params (the cover picks do too) |

Rejected: **pairs as four elements** — the table and both gates are written for two elements · **a new phase table** — the A/B step is
not a squad phase, nobody outside the half needs to see it.

**As built `2026-10-14`:** `FireAndMovementParams.Pairs` / `.Buddy` · authored `Pairs` (bool) · `FireAndMovementPlay.Buddies(ctx, element,
buddy)` (the live men of the half by rank parity) · in `Rush_e` the set gate is over the up buddies only; A set (or the rush timeout)
⇒ `Buddy = 1` and a re-issue; B set ⇒ the swap (`DefiladeReached`, as before). The waiting buddy gets the covering order (`Suppress`, or
`Hold` with no threat). The diagram above is TRUE as built. ⚠ The contact reaction's closing stage (§7.6.3) keeps halves (`Pairs` 0) —
pairs are an authored choice for now. Rail `SquadManeuverTests.CE2158_FireAndMovement_InPairs_OneBuddyUpWhileTheOtherFires_ThenTheOther`
(red-proved: pairs ignored ⇒ red); the four halves rails unchanged.

#### 7.6.5 The individual's bound — "I'm up, he sees me, I'm down" for ONE man *(behaviors, `2026-12-22`, `CE-13015` row (3); build-state: BUILT `2026-12-22` (as drawn — see the as-built line below) — ✅ DECIDED by the user `2026-12-22` (D-16): A, refined)*

📐 **Measured** (`front-trench-occupy`, probe `2026-12-22` 03:40): a man given a post 30 m off walks there crouched at ~3 m/s, 10 s in the enemy's sight. The
reflex (`UnderFireMoveSystem`, AQ96) makes a threatened move a RUSH and drops him only REACTIVELY — a fresh near miss or hit. §7.6's bounds are the
SQUAD's (an element rushes while the other fires); nothing bounds ONE man moving alone.

```mermaid
classDiagram
  class UnderFireMoveSystem { <<existing, serial, CGF pack>> Execute(): UnderFire.Step per stamped move }
  class UnderFire { <<existing>> Step() · GoDown() · Rise() · +Exposed() NEW · +BoundUp(self, upSince) NEW · +BoundDown(self, downSince) NEW }
  class UnderFireMove { <<existing component, not replicated>> Phase · UpSince · DownSince · +Bounding NEW · +ExposureAskedAt NEW }
  class MoverExposure { <<NEW EQS template, FDP StarterTemplates>> OffsetFromContextGenerator (0,0) on slot 0 · ThreatExposureTest }
  class ThreatExposureTest { <<existing>> flag IsExposedFromKnownThreat · IsInCover · reads EqsKnownThreats }
  class EqsChildSensor { <<existing>> Ensure · Find }
  class StressModel { <<existing>> InCover(self, at) }
  UnderFireMoveSystem --> UnderFire
  UnderFire --> UnderFireMove
  UnderFire ..> EqsChildSensor : asks MoverExposure ~1 s while threatened and moving
  EqsChildSensor ..> MoverExposure
  MoverExposure ..> ThreatExposureTest
  UnderFire ..> StressModel : no known threat ⇒ open ground = no cover at hand
```
*What the picture shows: no new system and no geometry in the brain — the exposure is ONE more EQS ask on the man's own spot (the SimHost answers it,
R-2037 / R-4405), and the bound is two more states of the reflex that already owns his move.*

```mermaid
sequenceDiagram
  participant P as his play (a post, a move)
  participant R as UnderFire.Step (Moving)
  participant Q as MoverExposure (EQS, SimHost)
  participant M as the mover
  P->>R: a threatened move (Rushing)
  loop every ~1 s while Moving and threatened
    R->>Q: is my spot seen by a threat I know of?
    Q-->>R: exposed / hidden (flags) · or no known threat
  end
  Note over R: exposed = flagged exposed, else (no known threat) = no cover at hand (StressModel.InCover false)
  R->>M: up ≥ BoundUp (seeded 3-5 s) and exposed and not arriving ⇒ GoDown (Bounding = 1)
  Note over R: Down: prone, the move halted
  R->>M: down ≥ BoundDown (seeded 2-3 s) ⇒ Rise: rush on (UpSince = now) — even under fire
  R->>M: hidden (behind a wall, dead ground) ⇒ no bound, he keeps moving
```
*What the picture shows: the bound runs BESIDE the reactive drop — a near miss still drops him at once; the bound drops him on a timer only where his
own knowledge says he is seen.*

| rule | value | why |
|---|---|---|
| when | a THREATENED move (`TacticalGait.Threatened`), on his feet, outdoors (`GrenadeRules.Indoors` false), not within `ArrivingMetres` of its end | the decision (D-16); indoors the crouched rush stays (CE-2366) |
| exposed | the EQS `ThreatExposureTest` on his own spot: flagged exposed ⇒ yes, flagged hidden ⇒ no; no known threat (only heard, a near miss) ⇒ open ground (no cover at hand) · ⭐⭐ **`CE-2614` (`2026-12-28`, R-2179): FIRED ON within the bound's window (5 s — a near miss or a hit, `UnderFire.FiredOnSeenSeconds`), out of cover ⇒ SEEN, whatever the ask answered** | 🔒 user: *"How does he know he is in enemy sight?"* — by his own knowledge, never the check's ground truth, never a terrain ask from the brain · 🔒 user, `2026-12-28`: *"yes man who has been fired on recently counts as seen, so he moves in short rushes"* — being shot at IS his own knowledge: someone sees him. 📌 `village-street-mg-flank` (T94): the clearing stack walked 6 s+ to the gun house upright in the gunner's real sight while their ask said hidden — the row now passes |
| up | seeded per man 3–5 s from `UpSince` — ⭐ the drop is issued its blend (`DropBlendSeconds` 0.3 s) EARLY, so he is DOWN within it (CE-13206, `2026-12-26`: 📐 `front-trench-assault-under-drone`, a 5 s bound stood the B Rifleman 5.4 s in an enemy's sight) | Squad Tactics §7.6: the rush 3–5 s |
| down | seeded per man 2–3 s, then up and on — even under fire | a man who waits for the fire to lapse never arrives (the reactive drop keeps its own lapse rule) |
| the ask | one `MoverExposure` child sensor per moving threatened man, re-asked every ~1 s; dropped when the move ends | the answer is a tick stale at most — a bound timer, not an instant |

⛔ Rejected: his own eyes only (CE-2472's `InAnEnemysSight` — he walks upright toward an unseen sniper) · contact alone (he would bound behind a wall).
⚠ Row (3) may still catch a man seen by an enemy nobody knew of — a fair red (R-3130).

⭐ **As built `2026-12-22`** (behaviors): as drawn. `UnderFire.AskExposure` (serial, first in `Step`, before the component ref — `EqsChildSensor.Ensure`
creates an entity) keeps a ONE-SHOT ask on site `ExposureSite`: read once (`ExposureTick`), the sensor dropped, re-asked after 1 s while the man is on a
threatened move; `UnderFireMove` gains `Bounding`, `Exposure`, `ExposureAskedAt`, `ExposureTick` (not replicated). The template is FDP's
`MoverExposure` (asset `c1301502-…`, id `0x5CEEF63A`). Rails `TacticsTreesTests.CE13015_AManMovingUnderThreat_BoundsWhereHeIsSeen_NotWhereHeIsHidden`,
`CE13015_TheExposureAsk_ReadsTheEqsFlags_OnceAndDropsTheSensor` (three compiling mutants red).
⭐ **As built `2026-12-28` (CE-2614, R-2179):** `UnderFire.Exposed` — seen, or fired on within `FiredOnSeenSeconds` (= `BoundUpMaxSeconds`) out of cover
(`StressModel.InCover`), or no known threat out of cover. The drop for a round is still spent once (`ReactedFireAt`); the new rule makes the NEXT bound
come due while the fire is that recent. Rail: the CE13015 test's fired-on + stale cases (red-proved: the rule removed ⇒ he walks on).

⚠ **Measured gap `2026-12-23` (behaviors, CE-6595 — `tut-m1-ground` row 3, the ui lane's M1 tutorial):** the bound times ONE move, and a man's
up-time in sight runs ACROSS moves. Probe of *Squad 1 B Automatic Rifleman*: his squad's first step is a 13 m `AdvanceTo` to its formation post
(threatened, `Exposure` = seen from t 2 s, crouched at ~2.7 m/s); he is inside `ArrivingMetres` (3 m) at ~5 s — before his seeded bound (3–5 s,
timed from `UpSince` = 0) comes due — so no bound; the move ends and the reflex lets go (`UpSince` is not reset: the phase was `Moving`); he stands
at the post in the open 5.3 → 6.65 s until `CombatPosture`'s cover search; dropped at 6.65 s (a drop with no fire on him — `lapsed` at once) he is
side-stepping crouched again at 6.67 s. ⇒ non-prone in an enemy's sight 2 → 7 s. ⭐ Lean (not built): a threatened man whose move ENDS in the open,
exposed, after more than a rush up goes DOWN on arrival (the bound's drop, `Bounding` = 1, so he rises after `BoundDown`, not at once) — one more
state of the same reflex, no new system. ✅ **BUILT `2026-12-23`** (user: *"Approved both"* — and *"I hope we do not duplicate the same code"*: it is THIS bound, extended — `UnderFire.BoundsOnArrival`, run where the reflex lets go of an ended move, calls the bound's own `GoDown` + `Bounding = 1`; no second rule). Not on arrival into cover: a dug fighting position (`FightingPositionOccupant`) or cover at hand (`StressModel.InCover`), nor indoors. Rail `TacticsTreesTests.CE6595_AMoveThatEndsSeenUnderThreat_EndsDown_AsTheBoundsDrop`. ⭐ **And the bound now STAYS down its 2–3 s** — 📐 the same probe: down on arrival at 6.35 s, side-stepping crouched at 6.67 s: in the Down phase the lapse rule (*no fire on him ⇒ up*) ran right after the bound's own test, so every bound with no round near him (the bound's whole point — he drops where he is SEEN, not where he is shot at) lasted ONE tick; the CE-13015 rail stepped only at 10.5 s and 14 s and never saw it. A bound's drop now returns before the lapse rule (rail: still down at 11.5 s). ⚠ **Measured after both (`2026-12-23`):** `front-trench-move` PASS; `tut-m1-ground` row 3 first broken later (14.25 s, the B Grenadier; was 7 s), row 1 at 120 s; `front-trench-occupy` row 3 newly red at 34 s — a man standing still at a cover point (`CoverSearch`, 10.35 s) that his own exposure answer calls hidden while an enemy sees him. No move ⇒ no bound: that is the cover posture / the cover choice, open on CE-6595.

### 7.7 Danger-area crossing — the squad drill *(behaviors, `2026-10-13`; build-state: BUILT (§7.7.6; X-a … X-d, `-contact` §7.8.4) — ✅ approved 2026-10-13 (R-2014))*

⭐ **Status for whoever returns:** measured `2026-10-13` (§7.7.1), approved; nothing built. It reuses §7.6's pattern (the commander reads
gates and speaks only through orders) and §7.5's `Suppress` order; build after F-a (the gates). No re-measurement needed unless a cited file
changed since this commit.

📖 **Doctrine (general knowledge, ⛔ not in the corpus):** halt short of the area; near-side security watches left and right along it; a small
team crosses first, clears the far side and takes overwatch there; the rest cross fast, in pairs, spaced, at the narrowest point; near-side
security crosses last, covered from the far side; reform beyond. Everyone covering WATCHES (ready to fire), nobody fires before contact.
Contact mid-crossing ⇒ a fight with the squad split across the area.

#### 7.7.1 What exists — measured `2026-10-13`

| fact | code | so |
|---|---|---|
| the phase table: `SetSecurity` (0) →`DefiladeReached`→ `CrossElement` (1) →`FarSideReached`→ `FarSideCover` (2) →`ShotFired`→ `CollapseSecurity` (3) →`FarSideReached`→ `Reform` (4); roles Crossing = 1, Security = 2; elements 0 crossing / 1 security; partition = front half / back half | `Fdp.Toolkits/Squad/Maneuvers/DangerAreaCrossingManeuver.cs` (kind 1) | the drill exists as data; ⛔ phase 2's `ShotFired` gate is wrong for overwatch (D2) |
| the intent: phases as above; overwatch positions from an EQS cover query; elements cross one / a pair at a time with exposed-slot rotation across lanes; first-across is reassigned to cover; last element crosses last | `Squad_Coordination_Design_v1_1.md` §8.1 (:314-321) | the design this builds |
| no play runs the table; nothing feeds `DefiladeReached` / `FarSideReached` / `ShotFired` | graph: 10 `*Maneuver` classes, 6 `*Play` structs (none for crossing); `Squad/Primitives/PhaseSequencer.cs:8-16` | X-b is the play |
| lane rotation: `SlotRotation.AcquireSlot / ReleaseSlot / BurnSlot` | `Squad/Primitives/SlotRotation.cs:27-52` | the crossing lanes (D1) |
| the area: `DangerAreaDescriptor { FeatureId, ThreatRating, Kind (OpenGround, StreetCrossing, Intersection, ChokePoint, CrestLine), Center, ExtentsXY, AngleRad, ZFloor, ZCeiling, NearSideHandle, FarSideHandle, DistanceAlongRoute }` in `DangerAreaCognitiveBuffer` | `Squad/DangerArea/DangerAreaDescriptor.cs:10-91`, `DangerAreaCognitiveBuffer.cs` | near / far points are given; lanes are offsets across `ExtentsXY` |
| the sensor is BUILT: areas along a route (route sources: own move · a handle · to a point), rated every tick from the unit's memory (or the squad's pool), edges `AreaAhead` / `AreaThreatened` / `AreaCleared` | `Squad/Systems/DangerAreaSensorSystem.cs` (CE-3072); `DESIGN_Utility_AI_Demo_Scenarios.md` §10.2–§10.7 (R-213) | the trigger (D4) |
| `RecentSenses` records the area edges (`AreaAhead`, `AreaThreatened`, `AreaCleared`) | `Behavior/Components/RecentSenses.cs:25` | ⭐ the earlier "kinds ≥ 8 dropped" row (§3, line ~247) is superseded by this field |
| the single-unit `DangerCrossing` tree: hold while threatened, cross, walk on | `Hrot.AI.Behaviors/Brains/DangerCrossing.cs` (C#-built since CE-1410, R-1042; was `…/Library/Tactics/DangerCrossing.btree.json`) | stays for a lone soldier / vehicle |
| the squad "how to cross" decision: options `DangerAreaCross` (0), `BoundOverwatch` (1), `Hold` (2) over strength, feature kind, threat rating, ammo — driven by nothing | `Squad/StarterPack/ManeuverSelectStarterDecision.cs:6-90`; this file §3 (line ~256) | D3: wired later |
| doctrine | — | ⛔ none in the corpus (searched `docs/` + `.dev/`) |

#### 7.7.2 Classes

```mermaid
classDiagram
  class DangerAreaCrossingManeuver { existing table; phase 2 gate ShotFired becomes DefiladeReached CHANGED }
  class DangerCrossingPlay { NEW ISquadPlay over the table: positions, lanes, gates, orders }
  class SlotRotation { existing AcquireSlot ReleaseSlot BurnSlot - the crossing lanes }
  class DangerAreaCognitiveBuffer { existing - the area, NearSideHandle, FarSideHandle }
  class DangerAreaSensorSystem { existing - AreaAhead on the squad's route }
  class MemberOrderKind { existing Hold AdvanceTo Disembark +Watch NEW +RushTo (F-b) +Suppress (R-b) }
  class WatchBehavior { NEW library: hold a point, face a sector, fire only at a seen enemy }
  class FindCoverFromTarget { existing EQS: overwatch spots near each edge }
  class SquadManeuverRunner { existing }
  class ReactToContactBehavior { existing - takes over on contact }
  class BasicSquadSop { existing + a row: AreaAhead starts SquadDangerCrossing NEW }
  DangerCrossingPlay ..> DangerAreaCrossingManeuver
  DangerCrossingPlay ..> DangerAreaCognitiveBuffer : near and far handles
  DangerCrossingPlay ..> SlotRotation : lanes
  DangerCrossingPlay ..> FindCoverFromTarget : AskTerrain
  DangerCrossingPlay ..> SquadManeuverRunner : runs inside
  SquadManeuverRunner ..> MemberOrderKind
  MemberOrderKind ..> WatchBehavior : Watch
  BasicSquadSop ..> DangerAreaSensorSystem : AreaAhead edge
  BasicSquadSop ..> DangerCrossingPlay
  DangerCrossingPlay ..> ReactToContactBehavior : Abort on SquadContact
```

*What the picture shows: one new play over the EXISTING table and two existing primitives; the only new member order is `Watch` (`RushTo`
and `Suppress` come from §7.6 / §7.5).*

#### 7.7.3 Sequence

```mermaid
sequenceDiagram
  participant SN as DangerAreaSensorSystem
  participant SOP as BasicSquadSop on the commander
  participant P as DangerCrossingPlay
  participant S as security element
  participant X as crossing pairs
  SN->>SOP: AreaAhead on the squad's route
  SOP->>P: run SquadDangerCrossing (the area's FeatureId)
  P->>S: phase SetSecurity - RushTo overwatch spots near the near edge, then Watch along the area
  S-->>P: every security member set (DefiladeReached)
  P->>X: phase CrossElement - one pair at a time on a rotating lane: RushTo the far edge
  X-->>P: the element past the far handle (FarSideReached)
  P->>X: phase FarSideCover - RushTo far-side overwatch spots, then Watch
  X-->>P: every far-side member set (DefiladeReached - was ShotFired)
  P->>S: phase CollapseSecurity - security crosses by pairs, covered from the far side
  S-->>P: all past the far handle (FarSideReached)
  P->>P: Reform - the previous orders re-sent
  Note over P: SquadContact at any phase - Abort, ReactToContact fights with the squad split across the area
```

*What the picture shows: every phase change is a fact the commander reads (set, across); nobody fires unless an enemy is seen.*

```mermaid
graph TD
  CGF[CgfLogicPack] --> SCS[SquadCoordinationSystem - commander's node]
  CGF --> DAS[DangerAreaSensorSystem - the commander's route sensor]
  BT[BrainTickSystem] --> SOP[BasicSquadSop on the commander]
  SOP --> PLAY[DangerCrossingPlay via SquadManeuverRunner]
  PLAY --> ORD[AssignTacticalIntentEvent per member]
  ORD --> MEM[members: RushTo / Watch]
```

*Module point: the commander needs a danger-area sensor of its own on the squad's route (route source "to a point" = the squad's
objective, rated from the squad's pool). ⛔ SUPERSEDED (measured, §7.7.6): "adds it to the commander's type, as the soldier types carry
theirs" — no path spawns a danger sensor from a type (the soldier's `DangerCrossing` ensures its own); the MARCH owns it.*

#### 7.7.4 Decisions (✅ approved 2026-10-13, R-2014)

| # | decision | why | rejected (one line) |
|---|---|---|---|
| D1 | cross **one pair at a time** on a rotating lane (`SlotRotation`; lanes = offsets across the area's width) | doctrine; the design's exposed-slot rotation (§8.1) | one whole element at a time — a bigger target, one line of crossing |
| D2 | the `FarSideCover` → `CollapseSecurity` gate is **set** (`DefiladeReached`), not `ShotFired` | overwatch watches; before contact nobody fires | keep `ShotFired` — the drill would stall until someone shot |
| D3 | the careful drill only, first; wiring `ManeuverSelectStarterDecision` (cross / bound / hold) comes later | it exists but is driven by nothing, and its inputs read only the active area | wire the choice now — two unknowns at once |
| D4 | trigger: the commander's own route sensor raises `AreaAhead`; a `BasicSquadSop` row starts the drill | the squad decides; members get orders; the single-unit tree stays for lone units | each member running `DangerCrossing` alone — no security, all cross at once |
| D5 | covering members get **`Watch`** (a sector, fire only at a seen enemy), not `Suppress` | before contact there is nothing to suppress, and fire gives the squad away | `Suppress` while crossing |
| D6 | contact at any phase ⇒ `Abort` ⇒ `ReactToContact` (with §7.6: fire and movement across the split squad) | the existing reaction; each side keeps its element | a special in-crossing fight |
| D7 | plain bounding overwatch is NOT used over the area | it leapfrogs 30 m geometric steps with no near / far security and no edges | — |

🔒 **User, `2026-10-13`:** *"Leans approved, write the danger crossing into the design"*.

#### 7.7.5 Slices *(not started; after §7.6 F-a)*

| slice | what | rails |
|---|---|---|
| **X-a** | the commander's route sensor (type data + route "to the objective", pool rating); `Watch` order + library `WatchBehavior` | `AreaAhead` reaches the commander · a watcher fires only at a seen enemy |
| **X-b** | `DangerCrossingPlay` + the D2 table change; lanes by `SlotRotation`; overwatch spots by `FindCoverFromTarget` | security sets before anyone crosses · pairs cross one at a time on different lanes · far side sets before security collapses · all across ⇒ reform |
| **X-c** | the `BasicSquadSop` row; contact ⇒ abort ⇒ `ReactToContact` | a contact mid-crossing hands over to the reaction |
| **X-d** | a live scenario (`ua-squad-danger-crossing` + `-contact`): a squad crosses a street; a variant with a hostile on the far side. ⚠ NOT `ua-danger-crossing` — that name is the BUILT single-soldier demo (`DESIGN_Utility_AI_Demo_Scenarios.md` §10.3) | §7.8.4, over HTTP |
| later | wire `ManeuverSelectStarterDecision` (cross / bound / hold) | D3 |

**⭐ `CE-2462` — BOUNDING OVERWATCH WATCHES ITS ROUTE TOO** *(behaviors, `2026-11-20`; user: "Together with danger area sensor, it might create more realistic
movement of the squad in the urban areas"; build-state: BUILT)*

```mermaid
classDiagram
  class DangerRouteWatch { <<NEW static, was SquadMarchPlay.WatchRoute>> +Site +Watch(ctx, objective, openGround, repoint) +Drop(world, commander) }
  class SquadMarchPlay { <<exists>> DangerAreas opt-in ⇒ Watch }
  class BoundingOverwatchPlay { <<exists, CHANGED>> Update ⇒ Watch (always) · Outcome ended ⇒ Drop }
  class DangerAreaChildSensor { <<exists, toolkit>> }
  class BasicSquadSop { <<exists>> row X-c: DangerAreaAhead ⇒ React SquadDangerCrossing (Alert) }
  SquadMarchPlay ..> DangerRouteWatch
  BoundingOverwatchPlay ..> DangerRouteWatch
  DangerRouteWatch ..> DangerAreaChildSensor : Ensure / Configure / Destroy
  BasicSquadSop ..> DangerAreaChildSensor : reads the commander's buffer (UnitSensors)
```
*What the picture shows that prose hid:* nothing new reacts — the crossing row reads the commander's danger-area BUFFER whoever made the sensor, so
the bound only has to own the sensor; the one route watch now serves both tasks.

| decision | as built | why |
|---|---|---|
| when the bound watches | ALWAYS (no opt-in, unlike the march's `DangerAreas`) | a bound is a contact movement: doctrine treats every junction and street crossing on it as a danger area; the kinds asked find nothing outside a town (open ground is NOT asked — D3 owns that) |
| the reaction | the existing X-c row pauses the bound for `SquadDangerCrossing`; back from the pause the runner's re-issue re-points the sensor (as the march) | 📐 `uf-corner-fight`: the front element bounded into a junction's field of fire 26 m out with no halt, its overwatch 60 m back behind the houses — the point man died in 5 s |
| when the sensor goes | the bound ENDED (`Outcome` not Running) ⇒ `DangerRouteWatch.Drop`; a pause keeps it (the crossing reads it) | an idle squad must not run a crossing drill for a route it no longer walks (CE-2457's hold) |

Rejected: a crossing check inside the bound (a second crossing drill — ruling 9) · opt-in like the march (every existing bound would keep walking into junctions).
Rails `SquadManeuverTests.CE2462_*` (2): the sensor rail is red-proved (no watch ⇒ red); the SOP rail feeds the buffer directly, so it proves the X-c row fires under a bound, not the sensor.

#### 7.7.6 X-a … X-c in detail *(behaviors, `2026-10-13`, `CE-2159`; build-state: BUILT — within R-2014; the deviations are named; as-built at the end)*

**Measured `2026-10-13`** (graph CLI + reads), with the design cell for each:

| the build rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| a danger-area sensor is spawned by a behaviour RUN, never by type data | ✅ `SensorKindBaker`: "a TKB perception kind is read, not spawned" (`SpawnSensorTests.cs:59`); the one production `Ensure` caller is `DangerAreaNodes.EnsureSensor` | ⛔ §7.7.3's caption says "add it to the commander's type, as the soldier types carry theirs" — **wrong**: the soldier's `DangerCrossing` ensures its own |
| a reaction that PAUSES a task keeps the task's owned parts (its sensors) | ✅ `BehaviorIngressSystem.cs:563-572` (`keepsTask`) | ✅ CE-2081 (§4.9a resume) |
| a play can read a sensor another run owns | ✅ `UnitSensors.Of` / `Read<T>` — the unit's sensor of a kind, whoever owns it (`UnitSensors.cs`) | ✅ CE-2071 ("for READING a sensor someone else already runs") |
| a body-less commander can carry a route sensor | ✅ the route starts at the carrier's self (`DangerAlongRouteSolve.cs:35`), the commander stands at the centroid (`UnitCentroidSystem`); no plan ⇒ a straight leg | ⛔ searched, none found |
| a contact reaction replaces a running crossing reaction | ✅ a reaction replaces a reaction only when MORE urgent (`AdmitsWithReactions` ③): crossing at `Alert` (1) < `Contact` (2) / `UnderFire` (3) | ✅ D6 |
| `AreaAhead` fires once, when an area first appears on the route — often 100 m+ out | ✅ `DangerAreaSensorSystem.Rate` (edge on a new `FeatureId`) | ⛔ D4 named the edge as the trigger; the drill needs the area NEAR ⇒ the row reads STATE (below) |
| a standing soldier cannot be told where to face | ✅ graph + grep: no writer of a stationary soldier's heading in any behaviour | ⛔ D5 "face a sector" — **not built**: `Watch` = hold at a point, fire only at a seen enemy |
| the crossing table has no abort phase; the runner needs one | ✅ `DangerAreaCrossingManeuver.cs:47-55` | — |
| overwatch spots: a cover query hides FROM a point; overwatch must SEE along the area | ✅ `CheapLineOfSightTest` Require = Hidden | ⛔ §7.7.4 named `FindCoverFromTarget` — **deviation**: the spots are geometric (beside the crossing point, back from the edge) |

```mermaid
classDiagram
  class SquadMarchPlay { <<exists, CHANGED>> +DangerAreas: ensures the commander's route sensor (ToPoint objective) · re-points it on resume }
  class DangerAreaSensorSystem { <<exists, CHANGED>> +rates from the squad pool when the unit has one }
  class SquadDangerCrossingBehavior { <<new, library "SquadDangerCrossing">> }
  class DangerCrossingPlay { <<new ISquadPlay>> lanes · spots · pairs }
  class DangerCrossingParams { <<new>> Near Far Feature · Lanes SlotRotationState · Crossed Pair masks }
  class DangerAreaCrossingManeuver { <<exists, CHANGED>> FarSideCover gate DefiladeReached · +Aborted }
  class MemberOrderKind { <<exists>> +Watch NEW }
  class SquadSopConditions { <<exists>> +DangerAreaAhead NEW }
  class SopAreaParams { <<new>> WithinMetres }
  class BasicSquadSop { <<exists>> +row: area ahead → React SquadDangerCrossing (Alert) }
  class UnitSensors { <<exists>> +Read~DangerAreaCognitiveBuffer~ }
  class SlotRotation { <<exists>> }
  SquadDangerCrossingBehavior ..> DangerCrossingPlay : Tick
  DangerCrossingPlay ..> DangerAreaCrossingManeuver : table
  DangerCrossingPlay ..> UnitSensors : the area, at Start
  DangerCrossingPlay ..> SlotRotation : lanes
  DangerCrossingPlay ..> MemberOrderKind : Watch / AdvanceTo
  BasicSquadSop ..> SquadSopConditions
  SquadSopConditions ..> UnitSensors
  SquadSopConditions ..> SopAreaParams
  SquadMarchPlay ..> UnitSensors : owns the sensor it reads
```
*What the picture shows that prose hid: nothing new holds the area — the paused march's own sensor is read by both the SOP row and the
crossing play, so there is one route, one answer, and no second query.*

```mermaid
sequenceDiagram
  participant M as SquadMarch (paused)
  participant SOP as BasicSquadSop
  participant P as DangerCrossingPlay
  participant S as security (element 1)
  participant X as crossers (element 0)
  M->>M: route sensor to the objective, on the commander
  SOP->>SOP: DangerAreaAhead — next area ≤ WithinMetres along the route, squad not past its far side
  SOP->>P: React SquadDangerCrossing (Alert) — the march pauses, keeps its sensor
  P->>P: Start — copy the area's near / far handles · lanes across the crossing line
  P->>S: Watch at spots beside the near side · X Watch short of it
  S-->>P: set ⇒ DefiladeReached (SetSecurity → CrossElement)
  loop one pair at a time, next lane each
    P->>X: AdvanceTo the far side on lane k
    X-->>P: the pair past the far handle ⇒ the next pair
  end
  P->>X: all across ⇒ FarSideReached · Watch at far-side spots
  X-->>P: set ⇒ DefiladeReached (FarSideCover → CollapseSecurity, D2)
  P->>S: pairs cross the same way · all across ⇒ FarSideReached
  P->>P: Reform beyond the far side · set or 15 s ⇒ Success
  P-->>M: the reaction ends · the march resumes and re-points its sensor
  Note over SOP,P: SquadContact / UnderFire at any phase — a more urgent reaction replaces the crossing (D6)
```

| decision | lean, as it will be built | why · rejected (one line) |
|---|---|---|
| who owns the route sensor | **the march**, opt-in (`SquadMarch.DangerAreas`) | the only place that knows the objective · ⛔ type data: no path spawns a danger sensor from a type |
| the trigger | **state**: an area ≤ `WithinMetres` (30) along the route AND the commander not past its far handle | stops a stale buffer re-starting the drill on the far side · ⛔ the `AreaAhead` edge: fires once, far out |
| the area | copied at Start (near / far handles, feature) | the buffer moves with the centroid while the squad crosses |
| lanes | `Lanes` (4) offsets `LaneSpacing` (4 m) across the crossing line, the next lane each pair (`SlotRotation`, reset when all used) | consecutive pairs ≥ 4 m apart (D1) |
| spots | security beside the near handle, alternating left / right 5 m + 3 m per pair, `BackMetres` (3) short of the edge; far side the same `BeyondMetres` (4) past it; reform 8 m further | overwatch must see along the area · ⛔ `FindCoverFromTarget`: hides from it |
| a pair "across" | its two members past the far handle along the crossing line | the line, not a radius: a wide road is crossed straight |
| `Watch` | `CombatPosture` holding at the point (fights what it sees) | ⛔ facing a sector: no facing control exists |
| timeouts | each phase `PhaseTimeoutSeconds` (40) ⇒ its event with `Timeout` in the trace | the drill must not stall on one man |

**As built `2026-10-13` (`CE-2159`):** `SquadMarch.DangerAreas` (opt-in) · `DangerAreaSensorSystem.ThreatOnFromPool` · `MemberOrderKind.Watch` (5) ·
`DangerCrossingPlay` + library `SquadDangerCrossing` (`SquadDangerCrossingParamsJsonDto`: `Lanes` 4, `LaneSpacing` 4, `BackMetres` 3,
`BeyondMetres` 4, `Speed` 2, `CrossSpeed` 4, `PhaseTimeoutSeconds` 40) · `DangerAreaCrossingManeuver`: D2 + `PhaseAborted` (5) ·
`SopAreaParams` + `SquadSopConditions.DangerAreaAhead` · the `BasicSquadSop` row (React, `Alert`). The diagrams above are TRUE as built.
Rails `SquadManeuverTests.CE2159_*` (7: security first · pairs on new lanes · far side set before security · reform ⇒ Success · no area ⇒
Failure · the condition · the march's sensor · the SOP row and a contact replacing it) + `DangerAreaSensorSystemTests.CE2159_*`, each
red-proved. ⚠ **Measured live:** the march from a diagonal line crawled (~0.3 m/s, the lead holding for stragglers) — the demo starts in
file ~40 m short of the road; the march's pace is not this slice's to fix.

#### 7.7.7 D3 — the squad chooses HOW to cross *(behaviors, `2026-10-14`, `CE-2159`; build-state: BUILT `2026-10-14` — the open decision of R-2014 D3; as-built at the end)*

**Measured `2026-10-14`** (graph CLI `search_graph name_pattern=.*(ManeuverSelect|CrossingDecision|ActiveFeature).*` → 35 rows,
+ reads): `ManeuverSelectStarterDecision` (`Squad/StarterPack/…:18-90`, Cross 0 / Bound 1 / Hold 2) is a `UtilityDecisionDef` of
kind `ManeuverSelect`, which `UtilityScorer.ChooseOption` does NOT score (it scores `PostureSelect`; `SquadContactResponseDecision.cs`
says so) — its only drivers are the dead `CommanderUtilityTickSystem` and `Phase3IntegrationTests`. Its two area inputs
(`SquadInputs.ActiveFeatureThreatRating` / `ActiveFeatureKindIs`, `SquadInputs.cs:313-350`) read a `DangerAreaCognitiveBuffer` ON THE
COMMANDER and `SquadCognitiveState.ActiveFeatureId` — both empty in production: the buffer lives on the commander's danger SENSOR
(§7.7.6, read through `UnitSensors`) and nothing writes `ActiveFeatureId` — its primitive `TacticalFeatureHandles.Acquire` exists, with a test, and no production caller.
`SquadInputsP3Tests.ActiveFeatureThreatRating_NoActiveFeature_Returns0` pins "no active area ⇒ 0".
**Design basis:** R-2014 D3 (*"wiring `ManeuverSelectStarterDecision` (cross / bound / hold) comes later"*); doctrine §7.6 (bounding
overwatch for OPEN ground before contact); [`Hrot.SquadCoordination.md`](../../projects/Hrot/Subsystems/Hrot.SquadCoordination.md) §8.0
(*"which maneuver the squad runs is a commander-tier utility decision … the same scoring core recursed one level"* — applies: this is
that decision; its kind `ManeuverSelect` does not, for the scoring reason above).

```mermaid
classDiagram
    class SquadDangerCrossingBehavior { Run() }
    class CrossingChoiceState { <<NEW>> Stage · Choice · Play · HeldSince }
    class SquadCrossingDecision { <<NEW, PostureSelect>> Cross 1 · Bound 2 · Hold 3 }
    class ManeuverSelectStarterDecision { <<RETIRED 2026-10-14>> }
    class SquadInputs { ActiveFeatureKindIs · ActiveFeatureThreatRating }
    class UnitSensors { TryGetResults~DangerAreaCognitiveBuffer~ }
    class TacticalFeatureHandles { <<existing, no caller>> Acquire() }
    class DangerCrossingPlay { <<existing>> }
    class BoundingOverwatchPlay { <<existing>> }
    class SquadHoldPlay { <<existing>> }
    SquadDangerCrossingBehavior --> CrossingChoiceState
    SquadDangerCrossingBehavior ..> SquadCrossingDecision : ChooseOptionOnce
    SquadCrossingDecision ..> SquadInputs : the starter's considerations
    SquadInputs ..> UnitSensors : the buffer - its own, else its danger sensor's (CHANGED)
    SquadDangerCrossingBehavior ..> TacticalFeatureHandles : Acquire the next area first
    SquadDangerCrossingBehavior --> DangerCrossingPlay : Cross
    SquadDangerCrossingBehavior --> BoundingOverwatchPlay : Bound - to beyond the far side
    SquadDangerCrossingBehavior --> SquadHoldPlay : Hold - then decide again
    ManeuverSelectStarterDecision ..> SquadCrossingDecision : superseded by - removed
```

*What the picture shows that the prose hid:* the three options are three EXISTING plays — the choice adds no drill, only a decision and
two corrected inputs. ⛔ SUPERSEDED: *"the starter decision is not deleted"* — retired `2026-10-14` (🔒 user: "Retiring the old starter
decision is ok if it is superseded by something else (better)" → approved): its only user was `Phase3IntegrationTests`, whose behaviour
cases the `CE2159_*` rails cover on the live path and whose tick-system cases `CommanderUtilityTickSystemTests` covers. ⚠ Kept:
`CommanderUtilityTickSystem` and the `ManeuverSelect` kind (`Hrot.SquadCoordination.md` §8.0 names it the intended mechanism;
`ForceManeuverMapper` and the authoring analyzer use it) — whether that path is dead is its owner's question.

```mermaid
sequenceDiagram
    participant SOP as BasicSquadSop
    participant B as SquadDangerCrossing
    participant D as SquadCrossingDecision
    participant P as the chosen play
    SOP->>B: React (Alert) - a danger area ahead
    B->>D: ChooseOptionOnce (area kind · area threat · strength · ammo)
    alt Cross
        B->>P: DangerCrossingPlay (security · pairs · far side · reform)
    else Bound
        B->>P: BoundingOverwatchPlay to the far side + BeyondMetres
    else Hold
        B->>P: SquadHoldPlay HoldSeconds 10
        P-->>B: done
        B->>D: decide again
    end
    P-->>B: Success / Failure ends the reaction
```

| decision | ⭐ as built | why |
|---|---|---|
| the decision | a NEW attributed `SquadCrossingDecision` (kind `PostureSelect`, options from 1), the starter's considerations, ONE change below | `ChooseOptionOnce` scores only `PostureSelect`; option 0 is "nothing scored" |
| ⚠ the one change | Cross weighs **NOT open ground** (`ActiveFeatureKindIs(OpenGround)`, InverseLinear) instead of **is a street** | the starter's Cross scored 0 on an Intersection, ChokePoint or CrestLine — and so did Bound ⇒ nothing won |
| the inputs' area | unchanged: the `ActiveFeatureId` one — the behaviour `Acquire`s the next area's id before it decides (the existing primitive); the BUFFER is the commander's own, else its danger sensor's (`UnitSensors`) | the buffer lives on the sensor (§7.7.6); "no active area ⇒ 0" stays true and tested |
| Bound's objective | the far handle + `BeyondMetres` along the crossing line | bounding overwatch takes a point; the same place the crossing reforms |
| Hold | `SquadHold` for `HoldSeconds` (10), then decide again | the area may quieten; the SOP row would only start the reaction again |

Rejected: **scoring `ManeuverSelect` in `ChooseOption`** — it changes what every other decision kind means · **editing the starter
in place** — its `UtilityDecisionDef` API is the dead tick system's, and its test pins the option ids 0/1/2 · **a new drill for open
ground** — bounding overwatch is the drill (§7.6).

**As built `2026-10-14`:** `Fdp.Toolkits/Utility/StarterPack/SquadCrossingDecision.cs` (`SquadCrossingChoice` Cross 1 / Bound 2 / Hold 3) ·
`SquadInputs.AreaBuffer` (own buffer, else the danger sensor's) · `SquadDangerCrossingBehavior`: the blackboard is now
`SquadDangerCrossingOrder { Cross, Choose, Bound, Hold }` + `SquadDangerCrossingState { Choice, Play }` (was the crossing params + one
play state); `Run` acquires the next area, decides once, ticks the chosen play; a Hold that ends clears the choice (decide again);
a deactivator drops the chosen play's query (bounding overwatch owns one). Bound's defaults: 20 m bounds at the crossing speed, arrival
6 m, timeout = the crossing's phase timeout. The class and sequence diagrams above are TRUE as built. Rails
`SquadManeuverTests.CE2159_D3_OpenGround_IsCrossedByBoundingOverwatch_ToBeyondTheFarSide` and
`…_AThreatenedArea_LowOnAmmo_Holds_ThenDecidesAgain` (red-proved: always-cross ⇒ both red; the inputs reading only the own buffer ⇒ the
open-ground rail red); the street case is every `CE2159_DangerCrossing_*` rail, unchanged. ⚠ Live: the road in `ua-squad-danger-crossing`
is a `StreetCrossing` (measured), so the demo's path is unchanged; open ground is a rail only (no scenario yet produces an `OpenGround`
area).

⭐ **`CE-2161` — the live Bound demo, BUILT `2026-10-14` (by backend, at the user's ask; CE-3081 OpenGround).** The march's
`OpenGround` flag (with `DangerAreas`) asks the commander's route sensor for OpenGround as well as the crossings
(`DangerAreaSettings.Kinds`, Utility demos §10.7b A5) — off by default, because D3 picks Bound on open ground even with NO threat
(Cross weighs NOT open ground ⇒ 0; Hold needs a threat; Bound's logistic threat factor is small, never 0), so a march with it on
bounds across every field ≥ 20 m. Scenario `ua-squad-bound-open-ground`: the squad in Shed Row's south cover (y 104), marching to
(175, 60) across test-town's open field. **Live PASS** (`utility-demo-check.py ua-squad-bound-open-ground --launch`, sim 95 s): the
field listed as OpenGround 18 m ahead (near (81, 100), far (175, 60)), D3 → `BoundingOverwatch`, 17 bounds with both halves never
moving together, the last bound's element 1–6 m past the far side, the march then gathers every man within 10 m of it, no rounds
fired. Rail `SquadManeuverTests.CE2161_TheMarch_AsksForOpenGround_OnlyWhenTheOrderSaysSo`. ⚠ The field's far side is the march's
objective here (no cover on test-town's south-west to end the field earlier).

⭐ **`CE-4583` — the SHELLED area, BUILT `2026-11-14` (showcase-brains; AQ101 §R D, R-2071 E-4, R-4227).** A new kind `DangerAreaKind.Shelled = 7`
(`DangerAreaKinds.Shelled` on bit 0 — the wire carries the kinds as a SIGNED byte, so `1 << 7` does not fit; `DangerAreaKindsOf.BitOf` is the one mapping; the `Wants` bound takes it). `ShelledAreaSystem` (beside `AreaEffectSystem`, the Muscle) notes every burst with an
area effect into `ShelledAreas` (per world): a burst merges with a point within 15 m; 3 bursts within 60 s make it shelled; 2 min with no
burst and it is forgotten. A shelled point is a 25 m circle handed to the classifier through the GAS seam (`GasFootprint.Kind`, one run
detection for both — no copy), rated threat 1 as gas is, so D3 holds or crosses. The march's route sensor now always asks for it (with the
crossings; open ground still only when ordered). ⚠ **Deviation from AQ101 §R D ("the squad pool keeps burst heat")**: the heat is on the node
that SOLVES the danger areas — the solve runs on the Muscle with the navmesh, the squad pool lives on the brain (a new wire would carry it),
the bursts are local on the Muscle, and the gas precedent is node-level the same way. Per world beside `DetonationLog`, not a component (no id
left in the lane blocks) ⇒ a checkpoint restore forgets at most 2 min of shelling. ⏭ No navigation area cost (routing round it: backend).
Rail `DangerAlongRouteClassifierTests.CE4583_ThreeBurstsInAMinute_MakeOneShelledArea_TwoDoNot_AndItCoolsAfterTwoMinutes`.

### 7.8 The demos — one per drill, each checked over HTTP *(behaviors, `2026-10-13`; build-state: DESIGN — not built; the scenario slices R-e, F-e, X-d)*

⭐ **The rule for all three:** a demo is DONE when its checker in `scripts/utility-demo-check.py` passes against a fresh
`ClusterRunner --mode all` *(RUNBOOK_Cluster_Debugging_Over_Http §1, `localhost` not `127.0.0.1`, boots paused)*. Each check below is
one HTTP read and one pass condition. ⚠ The runs are NOT deterministic (RUNBOOK §8): the checks assert the ORDER of events and their
bounds, never exact positions or kill counts. Scenarios live in `scenarios/<name>/scenario.json` on test-town (the existing `ua-*` home);
the exact coordinates are picked when each scenario is authored and recorded in its as-built row.

#### 7.8.1 What the checks read — and the one thing that does not exist yet (slice **O-a**)

```mermaid
graph TD
  CHK["utility-demo-check.py — one run_* per demo"]
  CHK --> SQ["GET /entities/{cmdr}/squad — members, assignment, contact pool (CE-3087)"]
  CHK --> MV["NEW maneuver block on /squad — kind, phase, history, member orders, care (O-a)"]
  CHK --> UT["GET /entities/{cmdr}/utility — winner + per-consideration scores (CE-3069)"]
  CHK --> WP["GET /entities/{id}/weapons — ammo per mount (CE-3089)"]
  CHK --> SE["GET /entities/{id}/sensors + /memory — danger areas, what a unit sees (CE-3072, CE-3144)"]
  CHK --> EN["GET /entities/{id} — SimTransform, Health, IsEmbarkedTag, BehaviorState"]
  CHK --> HP["POST health / spawn — the scripted trigger (casualty, late hostile)"]
  MV -. reads .-> PS["SquadCognitiveState.ManeuverKind / PhaseId / Roles + SquadPlayState"]
  style MV fill:#fde2e2,stroke:#c0392b
```

*What the picture shows that prose hid: every check rides a route that exists today EXCEPT the red box. Without it a checker cannot
see the phase, the history or the orders, and would have to infer them from positions.*

| O-a — the `maneuver` block on `GET /entities/{commander}/squad` | why |
|---|---|
| `kind`, `kindName`, `phase`, `phaseName`, `phaseSince` | read straight from `SquadCognitiveState` (today's route ignores them, `DebugApiService.Squad.cs:48`) |
| `members[]`: `slot`, `networkId`, `role`, `order {kind, point, cover}`, `inTheFight` | the order the runner last issued; `cover` = the point came from a cover query |
| `history[]` (last 16): `{t, phase, event}` with `event` ∈ the `PhaseEventKind` that moved it, or `Timeout` / `Abort` | a fast phase (one pair crossing) is missed by polling; the history makes the order checkable. Lean: recorded by the observe switch, like the utility record (`observe_trace`), so it costs nothing unobserved — ⛔ where that recorder lives is not measured; measure it in O-a |
| `care {casualty, medic, coverPoint, stage}` while the care play runs | the rescue checks name the medic and the cover point |
| `gates {covering, set}` | the two F-a gates, as the commander reads them |

⭐ O-a goes first, with whichever demo is built first. Its own rail: the block lists a running `BoundingOverwatch` play's phase and orders.

**O-a as built** *(`2026-10-13`, `CE-2157`)*: the block reads `SquadDrillTrace` — a managed, transient component on the commander
(id 372, registered on first use like `SubordinateOrders`), immutable, written by `SquadManeuverRunner` at the play's start, each phase
change (the event that caused it; `Timeout` when the play set `SquadPlayState.CompletedByTimeout`), each issue (one order per roster slot,
`MemberOrder.Cover` new) and the end; `Gates(...)` and `CareChanged(...)` for the plays that have them. Names come from
`SquadDrillNames` (each manoeuvre's own constants). ⚠ **Deviation from the lean above**: always on, not armed by `observe_trace` —
it changes per phase and per issue (not per frame), and the plays' own rails read it, so a debug-only recorder would have been a second
source. ⚠ A drill CLEARED from outside (the commander's task replaced) leaves `active: true` until the next drill starts; its history
still ends at the last phase. Rails: `SquadManeuverTests.CE2157_TheDrillTrace_ShowsThePhase_TheHistoryWithItsCause_AndEachMembersOrder`,
`TheSquadRouteShowsTheDrillTests` (2).

#### 7.8.2 `ua-casualty-care` — the medic brings a man to cover (R-e; needs R-a … R-d)

**Cast:** a leader, a `Medic` (designation), four riflemen, in cover at a building edge; one hostile seen earlier, now with no sight of
the casualty's spot and holding fire. **Trigger:** once the squad's pool holds the contact, the checker sets rifleman 3's health to 25
(incapacitated, bleeding; he is 15 m out in the open). Why scripted: a hit is not deterministic; the health write is what the hit would do.

| # | check | read | pass |
|---|---|---|---|
| ① | the man is down, and the squad knows once | `/squad` history | one `SquadMemberDown` for his slot within 1 s of the write; none later |
| ② | Rescue wins | `/utility` "Squad contact response" | winner `Rescue` within 15 s; each of its four considerations > 0 |
| ③ | the Medic goes, nobody else | `/squad` care | `care.medic` = the Medic; no other member gets a `CarryCasualty` order |
| ④ | covering fire BEFORE the medic moves | `/weapons` per coverer + Medic's position | every coverer's ammo dropped before the Medic is 1 m from where he stood |
| ⑤ | he takes the man | `/entities/{casualty}` | `IsEmbarkedTag.VehicleEntity` = the Medic within 40 s |
| ⑥ | to a hidden cover point | `/squad` care + positions + `/entities/{hostile}/memory` (CE-3144) | both end within 2 m of `care.coverPoint`; the hostile's memory slot for the casualty is not refreshed after he arrives there |
| ⑦ | he puts him down, alive | `/entities/{casualty}` | the tag is gone; `Health.Current > 0` |
| ⑧ | everyone goes back to the fight | `/squad` maneuver | within 10 s of ⑦ the drill is no longer `CasualtyCare` (⚠ as built: the reaction decides again, so "what he ran before" is not the test — §7.5.7) |
| ⑨ | a down man gets no orders (R-a) | `/squad` members | the casualty's `order` never changes after ①; `inTheFight` false |

**Variant `-heavy` (the scoring):** three hostiles with sight of the casualty, firing at the squad.
① as above · ② for 30 s `Rescue` never wins, `lastPass` shows `CasualtyExposure` or `SquadQuietSeconds` near 0, the Medic stays
within 2 m of his start and the casualty is not carried · ③ the checker sets the three hostiles' health to 0 · ④ within 15 s (quiet
10 s + one 5 s re-decide) `Rescue` wins, then ④–⑦ as above.

**Variant `-leader` (succession, R-a):** the casualty is the LEADER. ① `/squad` on the next leader shows `role: commander` within 2 s,
on the old one `role: none` · ② then ②–⑦ as above, run by the new commander.

⛔ Not a demo, a rail only: the Medic called back mid-walk when fire starts (R-d) — the fire cannot be started at a chosen moment
without scripting the hostile's weapon, which would test the script.

#### 7.8.3 `ua-bounding-overwatch` and `ua-fire-and-movement` (F-e; need F-a, F-b, F-c)

**`ua-bounding-overwatch` (F-c):** a leader and five riflemen ordered `BoundingOverwatch` to an objective ~150 m away across
open ground and trees; one hostile at the objective, out of sight until the squad is ~70 m from it.

| # | check | read | pass |
|---|---|---|---|
| ① | one half moves, the other watches | positions every 0.5 s | never both halves moving (> 0.5 m/s) for more than 1 s at a time |
| ② | a bound ends in cover | `/squad` members' `order.cover` + positions | at each swap every mover is within 1.5 m of its point and `cover` is true |
| ③ | the swap is "set", not the clock | `/squad` history | ≥ 80 % of swaps carry `DefiladeReached`, the rest `Timeout` |
| ④ | nobody fires before contact | `/weapons` all members | ammo unchanged until the pool's `contactCount` ≥ 1 |
| ⑤ | on contact the watchers suppress | `/squad` orders + `/weapons` | within 3 s the watching half has `Suppress` orders; within 5 s their ammo drops |
| ⑥ | the movers do not stop in the open | positions | the bounding half ends its bound at its cover point |

**`ua-fire-and-movement` (F-b):** the same squad starts in contact, 120 m from two hostiles at a building edge, ordered
`FireAndMovement` toward them. The hostiles are tough and inaccurate (high health, low hit chance), so the drill runs long enough to watch.

| # | check | read | pass |
|---|---|---|---|
| ① | the halves split | `/squad` orders | half A `Suppress`, half B `RushTo` |
| ② | "Covering!" before "Moving!" | `/weapons` + positions | a mover starts only when every coverer fired within the last 2 s |
| ③ | short rushes into cover | orders + positions | each rush ≤ 17 m (15 + tolerance) and ends at a `cover` point or prone |
| ④ | the swap waits for "set" | `/squad` history + `gates` | ≥ 3 swaps in 90 s, each with `set` and `covering` true at the moment of the swap |
| ⑤ | it closes the distance | positions | after 4 rushes the squad's centre is ≥ 30 m nearer the hostiles |
| ⑥ | never both halves up | positions every 0.5 s | as ① above |

⛔ ~~Pairs (F-d) get no demo of their own~~ — SUPERSEDED `2026-10-14`: `ua-fire-and-movement-pairs` (F-d, `Pairs` on) has its own checks (rushes · ≤ 2 up · the other buddy fires · A→B hand-over · closes the distance) and PASSES 5/5, the centre 67 m nearer in 120 s, after **CE-2163** (a man's own rounds sat in the collider hash 1 m before his muzzle and pushed him back on every shot — [DESIGN_Entity_Interactions.md §7.2a](../../DESIGN_Entity_Interactions.md)). ⚠ ⑥ as built: halves are the drill's ELEMENTS and the measure is the longest overlap ≤ 1.5 s — as `ua-bounding-overwatch`'s ① (it grouped by name order and summed every overlap — 2.4 s live; by the drill's elements the overlap is 0.0 s, `ua-fire-and-movement` PASS 6/6 twice, 84–88 m nearer in 90 s).

#### 7.8.4 `ua-squad-danger-crossing` (X-d; needs X-a … X-c)

**Cast:** a leader and six riflemen on the route that `ua-danger-crossing` uses (south-west → objective `(285, 220)`, crossing the
vertical road `x 190–210`); no hostile. The road strip is read from the commander's danger sensor (`/sensors`: centre, extents, angle).

| # | check | read | pass |
|---|---|---|---|
| ① | the area is seen, the drill starts | `/sensors` + `/squad` maneuver | the road crossing listed; `kind` = DangerAreaCrossing within 5 s; nobody in the strip yet |
| ② | security first | positions + orders | the security half is stopped (< 0.3 m/s) within 3 m of its spots BEFORE the first crosser enters the strip |
| ③ | one pair at a time, on new lanes | positions + orders | never more than 2 members inside the strip; consecutive pairs enter ≥ 3 m apart along the road |
| ④ | far side set before security leaves | `/squad` history + positions | `FarSideCover` → `CollapseSecurity` by `DefiladeReached`; no security member enters the strip before that |
| ⑤ | security crosses last | positions | the last members to leave the strip are the security half |
| ⑥ | reform, then go on | `/squad` phase + positions | phase `Reform` reached; all within 10 m of each other on the far side; then the squad reaches the objective |
| ⑦ | watching, not shooting (D5) | `/weapons` all members | ammo unchanged for the whole run |
| ⑧ | it finishes | sim time | the crossing (① to `Reform`) takes ≤ 120 s |

**As built (`2026-10-13`):** ⚠ the route is NOT `ua-danger-crossing`'s — its objective `(285, 220)` also crosses the east-west road;
the squad marches east from `(150, 65)` to `(300, 100)` and meets the north-south road once (near handle ≈ `(186.6, 71.3)`, far ≈
`(214.3, 77.8)`). Measured: the drill ran SetSecurity → CrossElement → FarSideCover → CollapseSecurity → Reform in **70 s**, the pairs
crossed at 94 / 105 s (the third man alone) and security at 121 / 131 s, never more than 2 men in the strip, nobody fired, and the march
resumed (`Retake`).

**Variant `-contact` (D6)** — ⛔ SUPERSEDED plan: *"the checker spawns a hostile on the far side while the second pair is in the
strip"* (a scripted move or spawn does not reach a live soldier — §7.6.2's live table). **As built `2026-10-14`
(`ua-squad-danger-crossing-contact`):** the same march; a hostile stands at (345, 128), north-east beyond the road, **out of the
soldiers' 150 m vision from the near side and in it from the far side** (the line of sight passes south of the L-Block and north of the
High Wall's end), so the contact comes DURING the crossing, from the far side. Checks: ① the crossing starts · ② it is replaced before
it ends · ③ by `ReactToContact` · ④ the squad is split across the road when it is · ⑤ the far side fires · ⑥ the near side fires too
(each side keeps its element) · ⑦ the assault closes on the far contact by fire and movement (§7.6.3). The hostile has no task of its
own, as in every squad demo. 📐 First run: the first pair (Leader, Rifleman 1) was across when the hostile was seen; both sides
fired; the reaction's assault ran `FireAndMovement`. The D6 hand-over stays a rail too
(`CE2159_BasicSquadSop_ADangerAreaAhead_CrossesIt_AndAContactReplacesTheCrossing`).

#### 7.8.5 Order

O-a (with the first demo) → `ua-casualty-care` after R-d → `ua-fire-and-movement` after F-b → `ua-bounding-overwatch` after F-c →
`ua-squad-danger-crossing` after X-c. Each demo's checker is added to `SCENARIOS` in the same commit as its scenario.

### 7.9 After a broken contact — rally, report, remember, do not walk back in *(behaviors, `2026-11-21`, `CE-2466` + `CE-2467`; build-state: BUILT `2026-11-21` (R3 for a bound on backend's CE-2469) — as built §7.9.8)*

🔒 User, `2026-11-21`: *"The four rules approved. Remembering the place which is covered by fire is also a good idea. Just it resembles the place where explosions are
happening … I hope that knowledge is of the same kind, or that we unify these two somehow using the same storage mechanism to avoid duplication."* ·
*"Approved, go ahead with the design, Measure whatever you need."*

**Why** (📐 measured, `uf-corner-fight` held to 420 s, `DESIGN_Urban_Fight_Suite.md` U2-4): once break contact ended (`CE-2465`) the paused bound resumed up the SAME
street; a second contact; a frontal assault into Red's corner — four dead by 291 s; the lone leader resumed the bound and died at 388 s. Red unhurt.

**The proven solution** (battle drill *break contact* → *consolidate and reorganise*): rally out of sight, account for men / ammunition / casualties (LACE),
report up (SITREP), then bypass, wait for support, or come back with a deliberate attack — never the same route into the same position. ⭐ Adopted whole;
the "deliberate attack" is the existing assault with rule 4's gate, its urban flank is `CE-2467`.

#### 7.9.1 INVENTORY *(`2026-11-21`)*

*Graph (`scripts/cbm.sh search_graph`, Class + Method): `.*(Rally|Reorgani|Consolidat).*` → `PlatoonAttackBehavior.EnterConsolidate` (platoon only) ·
`.*(SpotRep|ContactReport|ReportContact|Salute|ReportUp).*` → `SquadSenseChanges.ReportUp` · `.*(ThreatCost|ThreatPric|AvoidThreat|DangerCost|ThreatAware|EnemyCost|KnownThreat).*`
→ `EqsKnownThreats` (EQS scoring, not routing) · `.*Bypass.*` → the platoon's CE-2284 bypass rails. Grep: `ReportKind`, `ShelledAreas`, `PlaceKnowledge`, `NavDoorways.GetCost`,
`FiringPositionMemory`. ⚠ index coverage cannot be checked through the CLI.*

| need | exists | where | used as |
|---|---|---|---|
| the reports | ✅ `ReportKind.Contact / Spot / Sitrep / Lace` + `ReportQueue.Enqueue` (staff delay) | `Squad/Command/CommandReports.cs:15-27`, `SquadSenseChanges.cs:239-247` | rule 2 — reused as is |
| a timed hold | ✅ `SquadHoldPlay` (`DurationSeconds`, `EndWhenClear`) | `SquadContactBehaviors.cs:85-89` | rule 2's rally |
| the choice override after the utility pick | ✅ `ReactToContact`'s `Firm()` (break contact → hold when the squad holds firm) | `SquadContactBehaviors.cs:440-446` | rule 4's gate |
| per-side, saved, replicated knowledge of a PLACE + its route cost | ✅ `PlaceKnowledge` (R-4273) — header + kind payload, one writer, one table, one per-side cost | `Terrain/Minefields/PlaceKnowledge.cs`, `MinePattern.cs:233`, `NavDoorways.cs:563` | rules 1 + 3 — the second kind (`DESIGN_Minefields.md` §9b) |
| where bursts keep landing | ✅ `ShelledAreas` — node-level, no side, 8 points, 120 s, not saved | `Squad/DangerArea/ShelledAreas.cs` | becomes the INDIRECT detector of the same kind (§9b) |
| a unit's own used firing spots | `FiringPositionMemory` — its OWN windows, not the enemy's | `Combat/FiringPositionMemory.cs` | ⛔ not this |
| the enemy itself | `SquadContacts`, `CommandPicture` | Squad/State, Squad/Command | ⛔ stays there (KG-5) — the knowledge is the GROUND he covers |

#### 7.9.2 The rules — ⭐ AS REVIEWED `2026-11-21` (§7.9.7; R1–R4 approved, R5–R6 and every amendment are lane decisions for the user's review)

| # | rule | built on |
|---|---|---|
| **R1** | ⭐ **remember** — when the `ReactToContact` reaction ENDS with an enemy still alive, whatever drill ran (a won or failed break contact, a hold, a failed assault — review S4), it learns one `UnderFire` record (`Direct`) **per identified pooled contact** (separate keys — U2's two corners are two records, S5), captured BEFORE `Next()` wipes the play; `EnemyStrength` = the MAXIMUM pool danger sum seen over the whole reaction (not at the end, after the lull let contacts fade — S6). An ordered break contact (`HasTo`, no threat) learns nothing. ⏳ It ages (§9b) | Minefields §9b |
| **R2** | ⭐ **rally and report** — a new last stage `StageRally`: both elements to `ws.Answer` (the hidden retreat point — not "where it stands", which CE-2465 may leave split and in the open, S9), `SquadHold` `RallySeconds` 30 in cover; on entry `Lace` + a `Spot` of the remembered positions (the SITREP is the staff's own, `StaffSystems.ComposeSitrep` — S15). A wounded man left inside a fresh `UnderFire` record counts as FULLY exposed: rescued only under suppression, never in the lull alone (S8) | `SquadHoldPlay`, `ReportQueue`, `CasualtyExposure` |
| **R3** | ⭐ **never resume blindly** — a march: its lead's path to the objective is priced by the side's `UnderFire` cost (§9b), so it goes round when it can (`SquadMarchBehavior.cs:240` — a path query). ⭐ A bound has NO route (`BoundingOverwatchBehavior.cs:235-238`: a straight line to the objective, S1) ⇒ **a bound takes its direction from the next waypoint of a priced path** to the objective (`BoundAlongRoute`), never the straight line. No way round ⇒ the route sensor reports `CoveredByFire` and the SOP row `CoveredByFireAhead` holds the squad short (⛔ never the crossing drill: `DangerAreaAhead` excludes it like `Minefield`, S14) | §9b, `DangerRouteWatch` |
| **R4** | ⭐ **no frontal assault on a force it broke contact from** — in `Firm()`, an `Assault` winner whose contact stands within `RangeM` of a fresh `Direct` record's point (the point test, no sight grid in the brain — S16) becomes **`BreakContact`** (⛔ not `Hold`: a hold leaves the squad standing where the corner's fire caught it — S7; `Hold` only when `HoldsFirm`), unless the squad's strength against the record's `EnemyStrength` gives the enemy a share ≤ `AssaultShare` 0.25 (3 : 1). ⚠ `PressesOn` (CE-2454, a lone man on an attacking order) keeps its own branch, railed | `Firm()`, `SquadEnemyStrengthRatio`'s formula |
| **R5** | ⭐ **fit to fight** (new, S10) — after the rally, a squad whose `SquadStrengthRatio` is under `FitShare` 0.5 does not resume: it holds, sends `Lace` and a `Request` (`Reinforce`), and reports `Progress TaskFailed` | `ReportQueue` |
| **R6** | ⭐ **a hold short ends** (new, S2) — `CoveredByFireAhead` holding `HoldShortSeconds` 120 s sends a `Request` (`FireSupport`) and `Progress TaskFailed` up; a squad UNDER A PLATOON is then the platoon's (it re-tasks, or orders the deliberate attack — CE-2467); a LONE squad ends its task (⛔ never "waits forever", ⛔ never walks back in when the record cools) | `ReportQueue` |

⭐ **Under a platoon** (S3): the SOP's *"Under a platoon → the platoon reacts for the squad"* row (`BasicSquadSop.cs:135`) sits above `ReactToContact`, so R1, R2 and R4 do not run for a platoon's squad — ⇒ the PLATOON's contact reaction learns R1 the same way (its own pooled contacts), and `CoveredByFireAhead` sits ABOVE that row (a squad of a platoon still never walks into known covered ground; it holds and reports, and R6 hands it to the platoon). The platoon's own plays read the same table (their routes are path queries — priced the same).

⛔ **SUPERSEDED by the review** (kept so nobody quotes it): *R1 "break contact succeeding writes … the threat point"* (one point, success only) · *R2 "`SquadHold` 30 where the squad stands … `Lace` + `Sitrep`"* · *R3 "the resumed task re-plans"* (a bound never planned) · *R4 "… becomes `Hold`"*.

#### 7.9.3 Classes

```mermaid
classDiagram
  class ReactToContactBehavior {
    <<existing - stages ReturnFire, Drill, HoldOn>>
    +StageRally (new)
    Firm()
  }
  class BreakContactPlay {
    <<existing - CE-2465 ends in a lull>>
  }
  class SquadHoldPlay {
    <<existing>>
    DurationSeconds
  }
  class ReportQueue {
    <<existing>>
    Enqueue(Lace, Sitrep)
  }
  class UnderFireEvents {
    <<new - Learn(side, cause, point, range) through the batch buffer>>
  }
  class PlaceKnowledgeSystem {
    <<existing - serial, the one writer>>
  }
  class UnderFireKnowledge {
    <<new kind - Minefields 9b>>
    Header
    Cause
    Point
    RangeM
  }
  class PlaceKnowledgeTable {
    <<existing - per side, Knows()>>
    UnderFireAt(side, point, now) (new)
  }
  class UnderFireSight {
    <<new - derived seen-cell grid per record, cached per node>>
  }
  class NavDoorways {
    <<existing - GetCost per side>>
  }
  class DangerAlongRouteSolve {
    <<existing - adds CoveredByFire areas>>
  }
  class BasicSquadSop {
    <<existing - new row CoveredByFireAhead>>
  }
  ReactToContactBehavior --> BreakContactPlay : drill
  ReactToContactBehavior --> SquadHoldPlay : rally R2
  ReactToContactBehavior ..> ReportQueue : LACE, SITREP R2
  ReactToContactBehavior ..> UnderFireEvents : learn R1
  UnderFireEvents ..> PlaceKnowledgeSystem
  PlaceKnowledgeSystem --> UnderFireKnowledge : writes
  PlaceKnowledgeTable ..> UnderFireKnowledge : union
  ReactToContactBehavior ..> PlaceKnowledgeTable : Firm R4
  NavDoorways ..> UnderFireSight : cost R3
  DangerAlongRouteSolve ..> UnderFireSight : CoveredByFire R3
  UnderFireSight ..> UnderFireKnowledge
  BasicSquadSop ..> DangerAlongRouteSolve : the march sensor
```
*What it shows that prose hid: R1–R4 add ONE stage, ONE event, ONE SOP row and ONE `Firm()` clause to existing classes; everything about the remembered ground
lives in the place-knowledge kind the shelled area shares (§9b) — the squad keeps no second memory of it, and R4 reads the same table the route reads.*

#### 7.9.4 The sequence — U2 as it should run

```mermaid
sequenceDiagram
  participant S as Blue squad (ReactToContact)
  participant B as BreakContactPlay
  participant K as PlaceKnowledgeSystem
  participant Q as ReportQueue
  participant T as the paused bound
  participant N as route planner + sensor
  S->>B: outmatched, break contact
  B-->>S: Success (CE-2465 - out of sight, a lull)
  S->>K: Learn Blue, Direct - one record per Red corner, the max strength seen
  S->>S: StageRally - both elements to the hidden point, SquadHold 30 s
  S->>Q: LACE, SPOT of the corners
  S->>S: fit to fight? (R5) - else Request Reinforce, TaskFailed
  S-->>T: the reaction ends, the bound resumes
  T->>N: BoundAlongRoute - a priced path to the objective
  N->>N: the corners see the street - its cells priced
  alt a way round
    N-->>T: the route by the next street
  else no way round
    N-->>T: CoveredByFire area 30 m ahead
    T->>S: SOP row CoveredByFireAhead - hold short
    S->>Q: after 120 s - Request FireSupport, TaskFailed (R6)
  end
  Note over S: a new contact from the corner - Firm() turns Assault into BreakContact (R4)
```
*What it shows that prose hid: a priced path is the ONLY change to the resumed task (for a bound: its direction from that path's next waypoint) — no new "bypass" behaviour; whether the squad bypasses or holds is decided
by the per-side cost and the existing sensor, the KG-7 split (avoid vs cross with care) unchanged.*

#### 7.9.5 Claims

| the design rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| a won break contact returns to `ReactToContact`, which ends the reaction with no casualty to care for | ✅ `SquadContactBehaviors.cs:533-536` — ⚠ a WOUNDED man sends it to `Rescue` first (S8, R2) | ✅ §4 S2 |
| a resumed march re-plans; a resumed bound does not | ✅ march: the lead's `AdvanceTo` objective is a path query (`SquadMarchBehavior.cs:240`) · ⛔ bound: a straight line (`BoundingOverwatchBehavior.cs:235-238`) ⇒ R3's `BoundAlongRoute` | ✅ §6.1 / §7.6.2 |
| a platoon's squad never runs `ReactToContact` | ✅ `BasicSquadSop.cs:135` above it | ✅ Platoon Attack / Defend |
| a dead man is no casualty (no recovery walk into the kill zone) | ✅ `SquadCasualties.ToCareFor` → `Injury.IsIncapacitated` (alive only) | ✅ §7.5 R-d |
| `Lace` / `Sitrep` reports exist and queue with the staff delay | ✅ `CommandReports.cs:15-27` | ✅ Command Chain |
| the per-side route cost has one home | ✅ `NavDoorways.cs:563` | ✅ KG-8 |
| the superiority read R4 needs exists | ✅ `SquadEnemyStrengthRatio` (`SquadInputs.cs:251-275`): enemy danger ÷ (enemy + own live strength per man) — scored by the Assault and BreakContact options (`SquadContactResponseDecision.cs:36-41`). ⚠ 📐 it counts only the contacts the pool holds NOW — U2 at 200 s: 2 contacts in the pool, 6 Red men at the corner ⇒ after a break it UNDER-rates the force ⇒ R1 records the strength seen at the break (`EnemyStrength`) and R4 compares against that | ✅ §4.5 S2-D |
| a seen-cell grid is cheap enough once per record | ✅ 📐 demo-city, `TerrainWorld.SegmentBlocked`: **~2 µs a ray; 150 m on a 5 m grid = 2 821 rays, 4–5 ms** (2 m grid: 30–40 ms); Red's corners see 32 % / 48 % of the circle | — |
| the proven solution is consolidate / reorganise / report, then bypass, wait or attack deliberately | — | ✅ adopted (above) |

**Rejected:** a rally pause alone — the squad still walks the same street · always waiting for the platoon's order — a lone squad never moves again · a
squad-local "broke contact from" memory beside the knowledge — two stores of one fact (R-2140) · a new threat-aware planner — KG-8's table.

#### 7.9.6 Scenarios and their expect rows *(R-4277, stated upfront; ⭐ as reviewed — S12, S13)*

| scenario | expect rows |
|---|---|
| `uf-corner-fight` (U2) — `runFor` 240 → **780** (past `DirectCoolSeconds` 600 + a margin: the "walks back in when it cools" failure must show) | `never` a Blue man within 15 m of Red's corners (627–633, 384) / (666–671, 386) after `Red fires+30` (`close`) · a `field` row on the commander's report outbox: a `Lace` report after the break (the rally is an inner play — the `task` cue sees only `ReactToContact`) · `never` Blue `still` 60 s in a Red man's sight · Blue's task ENDS (R6 lone squad: `Progress TaskFailed` in the outbox) before 780 s · the existing rows unchanged |
| a new `uf-shelled-street` | Blue marches to a point beyond a block Red's mortar shells (3 bursts / 60 s, a scheduled `do`): its route goes ROUND… ⚠ ⛔ NOT for shelling — §9b keeps the shelled area cross-or-hold (AQ101 R-4227) ⇒ the row is: the squad HOLDS short of the shelled block (`SquadHold` reason `Shelled`) while it is shelled, crosses after it cools · a Green squad 2 km off (beyond `WitnessMetres`) learns nothing (`knowledge` row: no record of its side) |
| a new `uf-corner-bypass` | the corner fight with a parallel street open: after the break Blue's bound takes the parallel street (`never` within 15 m of the corners, a man reaches the objective) — R3's go-round |

**Rails** (`SquadManeuverTests` + the place-knowledge suite): R1 the record after a won break contact (side, cause, point) · R2 the rally stage and its two
reports · R3 the priced cell (a planner rail on a two-street navmesh) and the SOP row · R4 `Firm()` (Assault → Hold in a fresh record, unchanged outside it) —
each red-proved; the parallel checks (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) on every one (R1's event goes through the batch buffer, R-4212).

#### 7.9.8 As built — `2026-11-21` *(behaviors, CE-2466; against backend's CE-2468 contract, `NOTE_Backend_To_Behaviors_UnderFire_Contract.md`)*

| rule | as built | where |
|---|---|---|
| R1 | ✅ learned at the decision to break contact or hold, and again when the reaction ends with an identified enemy still in the fight (`SquadContacts.IsEnemy` — a neutral is none); one `LearnDirect` per pooled enemy; strength = the max over the reaction (`PeakEnemy`) | `AfterContact.Learn`, `ReactToContactBehavior.Run` |
| R2 | ✅ `StageRally` — ONLY after a BROKEN contact (a defender's or holder's reaction goes straight back to its task): `SquadHold` `RallySeconds` 30 s; LACE + a SPOT per enemy on entry. ⭐ **The squad rallies WHERE IT STANDS** — the break contact's last bound already ended in cover out of sight; ⛔ SUPERSEDED the move to the hidden point (§7.9.2 R2 / S9): 📐 `ua-squad-danger-crossing-hold` — the move walked the Leader across the enemy-held road (knock-out of the move alone turned it green). ⭐ A LONE man (one live member) reports and goes on with no rally (`LoneRallySeconds` 0 — nobody to account for). 📐 Measured `2026-11-21`: the full rally after a lone attacker's break contact reddened `ia-area-defend` (his second approach slid into the next attacker's window — a knock-out of the rally alone turned it green; 5 s still red, 0 s green). ⛔ SUPERSEDED: "rally whenever the reaction ends with an enemy alive" (built first; not the design) | `ReactToContactBehavior.Run`, `.Rally`, `AfterContact.ReportRally` |
| R3 | ✅ march: priced automatically (backend UF-5). ✅ bound: `BeginIssue` and both elements' cover picks aim along `Aim` — from the element's centre toward the route's steer point (`DangerRouteSteer.Of`, backend CE-2469: 20 m along the priced route, fresh within 4 s), `BoundMetres` long; no fresh steer ⇒ the straight line at the objective as before | `BoundingOverwatchPlay.Aim`, `DangerRouteSteer` |
| R4 | ✅ in `Firm()`: Assault → BreakContact (→ Hold when `HoldsFirm`) when an enemy stands within `RecordNearMetres` 25 m of a fresh Direct record and the squad lacks 3 : 1 against the record's strength; skipped for a lone man pressing on (`PressesOn`); `UnderFireKnowledge` declared for the brain phase (`AiBrainReads`; found by the read check) | `AfterContact.FacesRemembered`, `.Superior`; the share is `SquadInputs.EnemyShare` (one formula, extracted) |
| R5 | ✅ after the rally, a health share < 0.5 ⇒ a Reinforce request + TaskFailed and `StageUnfit` (holds until re-tasked) | `ReactToContactBehavior.Rally` |
| R6 | ✅ `CoveredByFireAhead` SOP row ABOVE "Under a platoon"; the reaction holds every man; a way round before it reports ends it; after 120 s a FireSupport request + TaskFailed, then held until a new order (never back in when the record cools); ⭐ the area must lie ≥ `CoveredMinAheadMetres` 5 m AHEAD (📐 U2: inside it, the hold froze two men at the corner and they died — a squad already in the field of fire is the contact drill's, not this row's); `DangerAreaAhead` excludes the kind; `DangerRouteWatch` asks for it | `CoveredByFireAheadBehavior`, `SquadSopConditions.CoveredByFireAhead` |

📐 **Scenarios `2026-11-21`:** `ia-area-defend`, `ia-area-clear`, `ia-house-hunt`, `agg-break-contact`, `pc-defend-house`, `uf-car-shootout` PASS; `uf-corner-fight` (U2, 780 s): ⭐ both never-back-in rows PASS (no Blue man within 15 m of Red's corners) — but L1 knot (309 s) and L3 exposure (377 s) FAIL: the resumed bound walks the same street again because R6 never fires — the Direct record exists (`/entities?component=UnderFireKnowledge`: Friend, Direct, (639, 383), 150 m) yet the route danger answer carries no `CoveredByFire` area (📄 `NOTE_Behaviors_To_Backend_UnderFire_Not_Reported.md`, backend UF-6), and a bound has no priced path (CE-2469).

⚠ **Deviations from §7.9.2, argued:** ① R3 for a bound waited on CE-2469 (a premise failed, R-106) — ✅ built once backend delivered. ⓪ R2 rallies in place (above). ② R2's casualty rule (a wounded man inside a fresh record is fully exposed) is not built — ⏭ with `CasualtyExposure`, filed in CE-2466. ③ The platoon learning R1 itself (S3) is not built — ⏭ CE-2466. ④ U2's LACE row is not expressible: the checks grammar reads component fields, and a report is a queued item ⇒ the rails assert it (`CE2466_R1_R2_…`).

**Rails** (`SquadManeuverTests.AfterContact.cs`, all under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, each red-proved by a compiling mutation): `CE2466_R1_R2_…` (per-position learn, rally, LACE + SPOTs) · `CE2466_R4_…` (assault → break contact at a remembered force; control without the record) · `CE2466_R6_CoveredGround…` (not a crossing, its own condition) · `CE2466_R6_TheSop…` (held short, FireSupport + TaskFailed at 120 s, still held after the record cools). Updated for the rally: `CE2123_ReactToContact_…BreaksContact…`, `CE2465_BreakContact_EndsInALull…`; `CE2161_…` for the new kind. Squad gates 442/442.

### 7.10 An ordered attack presses on while it is superior *(behaviors, `2026-11-21`, `CE-2467`; build-state: BUILT)*

🔒 User, `2026-11-21`: *"ok follow your lean"* — on: *"recast CE-2467 as 'the ordered attack is abandoned under fire'"*.

📐 **Measured** (`uf-corner-assault`, U2b: a 6-man squad on an ATTACK order v 2 men at a corner, live probes to 300 s): the assault's ROUTE went round the houses
(B4 west round the house (628,343)→(625,377); B2/B5 behind the east row (676,353)→(679,375)) — ⛔ CE-2467's first premise, "it walks up the street", was
WRONG. ⭐ What failed: at the first hit the squad's contact reaction paused the attack — break contact, casualty care, break contact, hold — four times;
6 v 2 broke contact, three men bled out, and from 146 s three healthy men sat in `SquadHold` 40 m from one standing enemy.

**The proven solution** (doctrine): an attack, once launched, is carried through while the attacker keeps superiority; casualties are treated on the objective
(buddy aid only where it does not stop the assault); the attack is broken off only when superiority is lost.

```mermaid
graph TD
  SOP[BasicSquadSop rows: under fire / leader down / member down / contact] -->|guard| ND[SquadDefendBehavior.NotDefending]
  ND --> D[not defending]
  ND --> SBF[not supporting by fire - CE-2436]
  ND --> CP[not manning a checkpoint - CE-4622]
  ND --> PA[NOT PressesTheAttack - CE-2467]
  CARE[care-in-a-lull row] -->|guard| NPA[NotPressingTheAttack - CE-2467]
  PA --> CO[CurrentOrders.Of: Attack, running]
  PA --> SUP[AfterContact.Superior - R4's 3 : 1]
```
*What the picture shows that the prose hid:* the guard is ONE more clause of the existing composite "the squad's own task fights its contact" — no fourth
copy per row; and superiority is the SAME test R4 uses, so "press on" and "never assault a force you broke from" can never disagree.

| | as built | where |
|---|---|---|
| the guard | `ReactToContactBehavior.PressesTheAttack`: the order is `OrderKind.Attack` and RUNNING (not paused), ≥ 2 men in the fight, `AfterContact.Superior` (enemy share ≤ ⭐ `PressShare` 0.4 — 1.5 : 1, CE-2481; ⛔ SUPERSEDED: ≤ 0.25, the 3 : 1 that starts an assault) | `SquadContactBehaviors.cs` |
| ⭐ heard, then seen (CE-2482, `2026-11-22`; user: "Yes, do that please") | the strength count (`SquadInputs.EnemyDangerOf` — the ONE reader behind every superiority test) counts a heard contact within `ExplainedMetres` 20 m of an identified enemy as 0: he is the man heard. 📐 uf-corner-assault 23 s: both Red seen, older footsteps near them pooled ⇒ 4 (then 3) for 2. Rail `SquadInputsTests.CE2482_*` | `SquadInputs.ExplainedBySeen` |
| ⭐ hysteresis (CE-2481, `2026-11-22`) | a RUNNING ordered attack is broken off only at the culminating point (1.5 : 1), while R4 still needs 3 : 1 to START an assault. 📐 uf-corner-assault: 6 v 2 is exactly 0.25 — one man grazed (100 → 87.5) at 16.1 s made it 0.254 and the whole squad stopped to react; the pool's count was right (2 contacts, CE-2474). Rail `CE2481_ARunningAttack_PressesUntilOneAndAHalfToOne_NotStoppedByOneGraze` | `AfterContact.PressShare` |
| the contact rows | `NotDefending` gains `!PressesTheAttack` — the four contact rows already carry it | `SquadDefendBehavior.NotDefending` |
| the care row | a new guard `NotPressingTheAttack` | `BasicSquadSop` (id c2467…a3) |
| superiority lost | the guard opens: the reaction decides again (break contact / hold — R4, R5, §7.9) | — |
| the lone man | unchanged — `PressesOn` (CE-2454) | — |
| ⭐ carried through the POSITION (CE-2534, `2026-12-12`) | the drill's threat down (a named target or the top contact), the top identified contact still in the fight within `PositionMetres` 30 m of where he was becomes the threat and the orders go again — Success only when the position is down. 📐 uf-corner-assault (verifier): the named Red leader fell first, the attack read Success and the SOP held the squad while his rifleman fired on | `SuppressAndManeuverPlay.Update` |

⭐⭐ **The route half** *(user `2026-11-21`: "Yes.")* — 📐 the deterministic U2 run (`ddfbd8c65`) REVERSES the "routes went round" finding above for U2:
the reaction's assault took the flank point (651, 392) — the junction mouth — straight up the enemy's street, a man stood there in Red's sight 98–108 s.
⚠ **The U2b probe that said "routes go round" was one live run in a different layout — too broad a conclusion.** ⭐ Built: `SuppressAndManeuverPlay.Start`
LEARNS the ground the enemy covers (`AfterContact.Learn` — the SAME `Direct` record a break contact writes, R1) and asks its flank only once the side
`Remembers` it (`FlankWaitSeconds` 2 s at most) ⇒ the flank query's EQS path cost and every mover's route are priced round that ground ON THE NAVMESH NODE
(Minefields §9b UF-5) — the brain asks; it never reads terrain (R-2037). The last leg, through the enemy's position, crosses it as it must. ⚠ To measure:
a priced detour beyond the flank search's reach (farthest × 1.5 + 25 m) reads as no path ⇒ no flank ⇒ the assault goes straight through.
Rail: `CE2467_TheAssault_LearnsTheGroundTheEnemyCovers_AndAsksItsFlankOnceThatIsKnown`.

Rejected: **the order-conduct table** (CE-4621) — static per order kind, but pressing on depends on superiority NOW · **a separate guard on each row** — four
copies of one rule (ruling 9) · ~~price the flank route with UnderFire — the routes already went round~~ ⛔ SUPERSEDED the same day: U2 showed they do not (above).
Rail: `SquadManeuverTests.CE2467_AnAttackOrder_WithSuperiority_IsNotPausedByTheContactReaction_OutnumberedItReacts`. Scenario: `uf-corner-assault` (U2b).

#### 7.10.1 An attack on a PLACE bounds to it first *(behaviors, `2026-11-22`, `CE-2473`; R-8316; build-state: BUILT)*

```mermaid
sequenceDiagram
    participant O as AttackOrder {Position, no Target}
    participant A as InfantrySquadAttack (Sequence)
    participant B as BoundingOverwatchPlay
    participant D as SuppressAndManeuverPlay
    O->>A: Resolve → Bound.Objective = the place (BoundMetres 30)
    A->>B: BoundToPlace — bound by elements toward the place, contacts met fought by the members' own reactions (§7.10 press-on)
    B-->>A: Success (both elements within ArrivalRadius = the order's SearchRadius, else 10 m)
    A->>D: the drill on the squad's top identified enemy — none: it waits (the squad holds the place)
```
*What the picture shows that prose hid:* no new play — the attack on a place is the SAME bound a platoon gives its assault squad for an objective
(`PlatoonAttackBehavior.Bound`), sequenced before the drill. An order naming a TARGET skips the bound (`BoundMetres` 0) and runs exactly as before (D2-G).

| | |
|---|---|
| 📐 why | U2b's first checked run, `InfantrySquadAttack {Position}`: the drill waits for a pooled enemy (`SuppressAndManeuverPlay.Start` → Wait) and the resolver read only `Target` — six men idle 120 s, ~50 m from an enemy behind cars |
| ⭐ the design basis | `AttackOrder.Position` (R-8316): *"the place to attack … the objective is then the place itself"* · D2-G (Orders design): the designation is the knowledge |
| ⚠ rejected | a "move then attack" play of its own — a second copy of bounding (ruling 9) · aiming the drill at the place — its flank query and its end both need an enemy ENTITY |

Rail `SquadManeuverTests.CE2473_InfantrySquadAttack_APlaceWithNobodyInSight_TheSquadBoundsToIt` (red without the bound).

#### 7.9.7 The independent review — `2026-11-21` *(two read-only reviewers, one per half; findings verified where marked ✅; resolutions folded above and in Minefields §9b)*

🔒 User, `2026-11-21`: *"We should not leave anything for the build to check. We need to check first, could you please start a review, independent review of that design with the goal of finding gaps and flaws."*

| # | finding (squad half) | sev | resolution |
|---|---|---|---|
| S1 | a resumed bound has no route to re-plan — ✅ verified `BoundingOverwatchBehavior.cs:235-238` | BLOCKER | R3: `BoundAlongRoute` |
| S2 | the hold short has no exit but ageing; a lone squad's reports go unanswered | BLOCKER | R6 |
| S3 | a platoon's squads never run R1/R2/R4 — ✅ verified `BasicSquadSop.cs:135` | MAJOR | the platoon learns R1; `CoveredByFireAhead` above the platoon row |
| S4 | R1 only on a WON break contact | MAJOR | R1 on any reaction end with the enemy alive |
| S5 | one threat point; U2 has two corners | MAJOR | one record per identified pooled contact |
| S6 | `EnemyStrength` read from the faded pool | MAJOR | the max over the reaction |
| S7 | R4's `Hold` leaves the squad in the kill zone; `PressesOn` changed silently | MAJOR | `BreakContact`; `PressesOn` kept and railed |
| S8 | a wounded man rescued from inside covered ground | MAJOR | fully exposed inside a fresh record |
| S9 | the rally "where it stands" may be split, upright, under fire | MAJOR | both elements to `ws.Answer` |
| S10 | nothing stops a broken squad (U2-4: the lone leader) | MAJOR | R5 |
| S11 | the sight grid's thread / cache | MAJOR | §9b K5 (serial pre-pass) |
| S12 | the rally row uncheckable; a frozen squad passes | MAJOR | §7.9.6 rows (outbox, `still`, task end, 780 s) |
| S13 | `uf-shelled-street` contradicted the witness rule | MAJOR | re-specified (far squad beyond `WitnessMetres`; shelling stays cross-or-hold) |
| S14 | `DangerAreaAhead` excludes only minefields | MINOR | excludes `CoveredByFire` too; the kind in `DangerRouteWatch` |
| S15 | SITREP is the staff's; the enemy goes in a SPOT | MINOR | R2 sends `Lace` + `Spot` |
| S16 | R4's "contact stands in a record" ambiguous | MINOR | the point test (within `RangeM`) |
| S17 | §7.9 sits before "## 5" | MINOR | ⚠ kept — the file's §7 subsections already precede §5 (its history); not moved |

⚠ **Not verified by either reviewer, stated so nobody assumes it:** whether the brain node holds `TerrainWorld` (R4 uses the point test so it does not need it) · whether a scenario `do` can schedule mortar bursts for `uf-shelled-street` (⏭ checked when the scenario is written; a squad with `IndirectFire` firing on a point is the fallback).

## 5. Embark / disembark — as measured *(2026-10-11)*

```mermaid
graph LR
  AI["an AI decides to dismount"] -.->|"no BTree node, no library behaviour"| CH["InteractionChannel ActiveAction 3"]
  APC["APC HSM on MobilityLost (example only) / Blueprint EjectPassengers"] --> CH
  CH --> EJ["EjectPassengersExecutor ✅ — CGF + Editor only (CgfLogicPack.cs:184)"]
  EJ --> CGF["CGF world: passengers beside the hull, CanMove/CanShoot back, roster cleared"]
  CGF -.->|"no translator for PassengerBuffer / IsEmbarkedTag / capabilities"| SH["SimHost / viewers"]
  EMB["EmbarkExecutor"]:::dead
  CMD["Embark/DisembarkEntityCommand → EditorCargoSystem (Editor only)"]
  classDef dead fill:#fdd,stroke:#c00,color:#600
```

*What the picture shows that prose hid: the only live path ends in the CGF world — nothing tells SimHost the soldiers left the
vehicle — and boarding (`EmbarkExecutor`, red) is constructed only by its unit test.*

| fact | evidence |
|---|---|
| "inside" means only CanMove/CanShoot stripped: the passenger is not hidden, not carried with the vehicle, still targetable | no reader of `IsEmbarkedTag` outside its writers |
| capacity is a fixed 8; no seats or crew | `InteractionComponents.cs:14` |
| the planned fix exists and is approved: one `Embarkation` rules class applied on the vehicle's owner, `PassengerBuffer` replicated, passenger side derived (R-224, `CE-3110`) | Entity Interactions §7 |
| no test shows a dismount on SimHost; the cluster test that boots the APC demo never asserts an eject | `UrbanCombatFileLifecycleTests.cs:62` |

⭐ **Verdict:** usable today only as "the vehicle ejects everyone, on CGF". A squad that dismounts under fire (S3) needs R-224's
slice I-2a first (rules class + owner-applied commands + embark registered) and I-2b (replicate `PassengerBuffer`, derive the rest),
plus a library node to request it. The behaviors lane builds that as S3's first step, against Entity Interactions §7.

## 5a. Dismount — the squad gets out under fire *(build-state: BUILT `2026-10-12` — as built §5a.1, ui lane; HANDOFF_Embark_I2d_And_Unit_Orders.md §2 items 1–2 + its STEER; catalogue §11 S3 / P1 / D8)*

⭐ Built on Entity Interactions §7.3 (I-2d): a member leaves through the library `Disembark` (per passenger, the vehicle's owner
applies it). The squad half is one more play on the S1 runner and one more row in the squad SOP.

| claim the design rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| a play may give a member any library behaviour at Superior, released when the commander's run ends | ✅ `SquadManeuverRunner.Publish` / `SubordinateOrders` (CE-2141) | ✅ orders design §7 (A5) |
| the runner knows only Hold / Move | ✅ `MemberOrderKind` (`SquadManeuverRunner.cs:34-41`) | ⛔ searched: nothing plans a third kind ⇒ NEW `Disembark` |
| "squad under fire" = a MEMBER's Hit / NearMiss edge | ✅ `SquadSensing.UnderFire` (`SquadSensing.cs:36-50`) | ✅ §4 S2 |
| an enclosed passenger cannot be hit (the collider hash skips it) ⇒ an embarked squad never feels under fire | ✅ `PhysicalPresence.IsHidden` (I-2c) | ⛔ nothing says what an ambush on a carrier means to its passengers ⇒ NEW rule below |
| a Hit edge needs the unit's own `Health` drop on its brain node (`ThreatEvaluationSystem.cs:183-189`) | ✅ | — ⚠ a vehicle whose armour stops a rifle gets no Hit edge; the NearMiss edge is the backstop (measured live) |
| the squad SOP reacts to `SquadUnderFire` with `ReactToContact` | ✅ `BasicSquadSop.btree.json` | ✅ §4 S2 |
| units board nothing (R-272) — a platoon's squads are units, their soldiers board | ✅ `Embarkation.TryEmbark` | ✅ §7 |

```mermaid
classDiagram
  direction LR
  class SquadDismountBehavior { <<NEW library, Library/Squad>> resolver SquadDismountParamsJsonDto → SquadDismountPlay }
  class SquadDismountPlay { <<NEW, ISquadPlay>> one phase: Out · Outcome Success when nobody aboard · Failure on TimeoutSeconds }
  class SquadDismountManeuver { <<NEW, Fdp.Toolkits Squad>> ManeuverKind 10 · PhaseOut · PhaseAborted }
  class MemberOrderKind { <<existing + NEW value>> Hold · Move · Disembark }
  class SquadManeuverRunner { <<existing>> Issue: Disembark ⇒ Publish Disembark (a soldier) / SquadDismount (a unit member) }
  class SquadSensing { <<existing>> UnderFire: + a carrier's Hit / NearMiss ⇒ SquadUnderFire on each carried member's commander }
  class SquadNodes { <<NEW SharedAiAction condition>> AnyMemberAboard(commander) }
  class BasicSquadSop { <<existing recipe + a FIRST row>> under fire AND aboard → React SquadDismount }
  class DisembarkBehavior { <<NEW, §7.3 of Entity Interactions>> }
  SquadDismountBehavior ..> SquadDismountPlay
  SquadDismountPlay ..> SquadDismountManeuver
  SquadDismountPlay ..> SquadManeuverRunner : Tick
  SquadManeuverRunner ..> DisembarkBehavior : member order
  BasicSquadSop ..> SquadNodes
  BasicSquadSop ..> SquadDismountBehavior : React
  SquadSensing ..> BasicSquadSop : SquadUnderFire
```
*What the picture shows that prose hid: the dismount is NOT a new fight — it ends the moment everyone is out, and the SAME squad SOP
then picks `ReactToContact` (the members are now hittable and seeing). One drill, no copy of the battle drill inside it.*

```mermaid
sequenceDiagram
  participant E as insurgent fire
  participant V as the carrier (brain node)
  participant S as SquadSensing (CGF)
  participant SOP as BasicSquadSop (commander)
  participant D as SquadDismount play
  participant M as member (Disembark → DisembarkExecutor)
  participant O as EmbarkationSystem (vehicle's owner)
  E->>V: hit / near miss ⇒ Hit or NearMiss edge on the VEHICLE
  V->>S: the edge (next frame)
  S->>SOP: SquadUnderFire on each carried member's commander
  SOP->>SOP: row 1: under fire AND AnyMemberAboard ⇒ React SquadDismount
  SOP->>D: start (pauses the commander's task)
  D->>M: Disembark (Superior) to every member aboard
  M->>O: DisembarkEntityCommand ⇒ beside the hull, CanMove / CanShoot back
  D-->>SOP: nobody aboard ⇒ Success (its orders released)
  SOP->>SOP: next tick: under fire / contact ⇒ ReactToContact (the S2 drill)
```

```mermaid
graph TD
  CLP["CgfLogicPack (CGF + editor)"] -->|"interaction executors"| DX["DisembarkExecutor (action 2) NEW"]
  CLP -->|"Simulation"| SC["SquadCoordinationSystem → SquadSensing.UnderFire (+ carriers) CHANGED"]
  BT["BrainTickSystem (CGF, per brain)"] --> SOP["commander SOP: BasicSquadSop + row 1 NEW"]
  BT --> PLAY["SquadDismount → SquadManeuverRunner.Tick"]
  PLAY -->|"AssignTacticalIntentEvent, Superior"| TIR["TacticalIntentResolutionSystem → member Disembark"]
  INF["cap:infra:interactions (every host)"] --> ES["EmbarkationSystem — applies on the vehicle's owner"]
```
*What the module picture shows: every new piece runs where the brains run (CGF and the editor's `CgfLogicPack`); the only applier is
the existing cross-role `EmbarkationSystem`, so nothing is registered per host (trap ⑫).*

| decision | ⭐ chosen | rejected (one line each) |
|---|---|---|
| the drill's length | ONE phase: everyone out ⇒ Success; the SOP then runs the battle drill | a "take cover" phase inside: a second `ReactToContact`; `CombatPosture` already takes cover from the vehicle sides (CE-3142) |
| who triggers it | the squad SOP's FIRST row (under fire AND a member aboard) | the vehicle's brain ejecting: empties a mixed load and the vehicle cannot know the squad's state; inside `ReactToContact`: hides one drill in another |
| what "under fire" means aboard | a Hit / NearMiss edge on the CARRIER of a member ⇒ `SquadUnderFire` on that member's commander | passengers sensing through the hull: hidden passengers are not hit by design (R-271) |
| a unit member (a platoon's squad) | it gets `SquadDismount` itself (its soldiers board, not it) | `Order.Dismount`: no such order kind, and the orders design forbids new order DTOs outside Track D |
| timeout | `TimeoutSeconds` (default 10 s) ⇒ Failure (someone could not get out) | waiting forever: a refused disembark (the owner gone) would hang the SOP |

**Acceptance (catalogue P1, D8):** the shipped `tt-convoy-ambush` scenario on `test-town`: a squad aboard an APC, insurgents
fire on the APC ⇒ the squad dismounts (nobody aboard), then reacts to contact (its members fire back). Live rail in
`SquadTacticsScenarioTests` (the squad scenarios' suite, T-1).

### 5a.1 As built *(`2026-10-12`, ui lane, `CE-1056`)*

| file | what |
|---|---|
| `Hrot.AI.Behaviors/Brains/SquadDismountBehavior.cs` | `SquadDismount` (Library/Squad) + `SquadDismountPlay` + `SquadSopConditions.SensedFreshAboard`; `Aboard` recurses into a unit member's roster (depth ≤ 4) |
| `Fdp.Toolkits/Squad/Maneuvers/SquadDismountManeuver.cs` | ManeuverKind 10, one phase |
| `SquadManeuverRunner` | `MemberOrderKind.Disembark` → `Dismount` (a soldier: `Disembark`; a unit member: `SquadDismount`) |
| `SquadSensing.UnderFire` | a carrier's Hit / NearMiss ⇒ `SquadUnderFire` once per carried member's commander (a carrier may also be a member: its own rule still runs) |
| `BasicSquadSop.btree.json` | row 1 (before "under fire"): `SensedFreshAboard(underFire)` → React `SquadDismount` |
| `Recipes/Scenarios/tt-convoy-ambush` | APC 2001 at (300, 276) heading east with an authored empty `TargetMemory` (a Hit edge needs one); squad 302 + five soldiers aboard (`IsEmbarkedTag`); an RPG insurgent and a rifleman to the north-east, `CombatPosture` with the convoy as objective |

| rail | result |
|---|---|
| `SquadManeuverTests.CE1056_*` (3) | the drill orders and its end · a stuck passenger ⇒ Failure on the timeout · the SOP: mounted ⇒ `SquadDismount`, out ⇒ `ReactToContact` |
| `SquadCoordinationSystemTests.CE1056_*` | a carrier's near miss ⇒ ONE `SquadUnderFire`; an empty carrier ⇒ none — red-proved (rule removed ⇒ red) |
| ⭐ live `SquadTacticsScenarioTests.CE1056_AConvoyIsAmbushed_…` (`tt-convoy-ambush`) | ✅ green `2026-10-12`: hit at t = 2.6 s (APC 500 → 475; the RPG fired), everyone out by t = 2.8 s on CGF AND SimHost (`SquadDismount`, kind 10), a contact reaction paused the task by t = 5.2 s (kinds 7 → 10 → 7) |

**Deviations from §5a:** none in the classes, the sequence or the modules. Found while making the live rail pass (scenario
authoring, not the drill):

| found | done |
|---|---|
| a `CombatPosture` whose objective is where the unit stands ENDS at once when nothing is seen yet (it "advances", arrives, succeeds — R-208); the hostiles then ran nothing and never fired | their objective is the convoy; ⚠ a static ambusher has no library form today (`Sentry` never shoots) |
| a hostile given `FireAtTarget {targetNetworkId}` from the scenario also ran nothing (`run = 0`) although it saw the APC with its round loaded | not used. ⭐ **Cause found and fixed (`CE-1057`, 2026-10-12):** the load re-allocates network ids and the saved AI's params JSON was not remapped — [`DESIGN_Entity_Reference.md`](../../blueprints/DESIGN_Entity_Reference.md) §5 "CE-1057" |
| a unit Hit edge needs a `TargetMemory` on the hit unit (`ThreatEvaluationSystem.cs:76`); the APC type gets none by default | authored in the scenario; a vehicle type with no sensors never feels hits |

## 5b. The convoy halt — push through, or get out of a halted carrier *(`CE-2307`, behaviors, 2026-10-19 — Urban Battle §4 ⑤, §5 step 5; build-state: BUILT — §5b.1; leans CH-1…CH-4, built under the user's "go ahead autonomously")*

📐 **Measured first (INVENTORY, 2026-10-19 — grep `PushThrough|ConvoyHalt|Convoy` over `Hrot/Subsystems/Hrot.AI.Behaviors` ⇒ only the
`ConvoyEscort` NAME (`ExampleBehaviorDeclarations.cs`, `NoParams`, no body); reads of `BasicVehicleSop.btree.json`, `BasicSquadSop.btree.json`,
`SquadDismountBehavior.cs` (`SquadSopConditions`), `Embarkation.Disembark`, `VehicleCover.IsStanding`, `CombatLife` (`MobilityKill`),
`LocomotionMoveTo`; the corpus: §5a, the catalogue's VEH-2 "convoy react to ambush / IED"):** a carrier hit while it DRIVES does two things
today — its SOP's "Hit → fight from cover" row stops it and sends it to a hide, and the squad's first row ("under fire while mounted")
puts every passenger out at once, ⛔ **from a moving vehicle**: `Embarkation.Disembark` has no speed gate, only an airborne one. ⇒ a
convoy hit in the kill zone stops IN it, which is the one thing the drill forbids.

```mermaid
classDiagram
  direction LR
  class PushThroughBehavior { <<NEW, Hrot.AI.Behaviors/Brains>> PushThrough(Metres, Speed, TimeoutSeconds) · Drive(p, ws, self, world) }
  class PushThroughParamsJsonDto { <<NEW>> Metres · Speed · TimeoutSeconds }
  class ConvoyConditions { <<NEW SharedAiCondition>> CanPushThrough(self) — carries a live passenger, moving, can move }
  class BasicVehicleSop { <<EXTENDED recipe>> + row: Hit AND CanPushThrough → React PushThrough, before "Hit → fight from cover" }
  class SquadSopConditions { <<EXTENDED>> SensedFreshAboard: the carrier on the ground AND STANDING · ContactWhileHalted (CE-4032) }
  class LocomotionMoveTo { <<existing>> Issue · Status · Stop }
  class VehicleCover { <<existing>> IsStanding }
  class ReplicatedMotion { <<existing>> the velocity this node knows }
  BasicVehicleSop ..> ConvoyConditions
  BasicVehicleSop ..> PushThroughBehavior : React
  PushThroughBehavior ..> ReplicatedMotion : heading
  PushThroughBehavior ..> LocomotionMoveTo
  ConvoyConditions ..> VehicleCover
  SquadSopConditions ..> VehicleCover : standing
```
*What the picture shows that prose hid:* the drill is split by WHO decides — the vehicle decides to keep moving (its own SOP), the squad
decides to get out (its own SOP) — and the only link between them is whether the carrier stands; no convoy entity is needed.

```mermaid
sequenceDiagram
  participant E as the ambush
  participant V as a carrier (its SOP)
  participant S as the squad aboard (its SOP)
  E->>V: hit while it drives
  V->>V: row: Hit AND CanPushThrough ⇒ React PushThrough
  S->>S: under fire while mounted — the carrier moves ⇒ ride on
  V->>V: drives Metres on along its heading, then Success
  V->>V: the reaction ends ⇒ its task (the route) resumes
  E->>V: a second carrier: mobility kill (CanMove gone) ⇒ it stops
  V->>V: CanPushThrough false ⇒ "Hit → fight from cover" (it cannot move: it fights where it stands)
  S->>S: under fire AND the carrier standing ⇒ SquadDismount ⇒ then the battle drill
  S->>S: CE-4032 — not fired at, the carrier stopped, an enemy known within 300 m ⇒ SquadDismount
```
*What the picture shows that prose hid:* the same squad row both rides on and gets out — the carrier's speed picks which — so a
carrier that is stopped by the hit, or was already stopped, unloads as before.

```mermaid
graph TD
  BT[BrainTickSystem — CGF] --> VS[the vehicle's SOP: BasicVehicleSop + the PushThrough row]
  VS --> PT[PushThrough — LocomotionMoveTo to a point ahead]
  BT --> SS[the squad's SOP: BasicSquadSop row 'under fire while mounted' — standing carriers only]
  SS --> SD[SquadDismount — existing]
```
*Caption:* nothing new is scheduled; both changes are SOP rows on the brains that already run.

| id | decision (⭐ lean) | rejected — one line each |
|---|---|---|
| **CH-1** | **a carrier with a live passenger, hit while it DRIVES and still able to move, pushes through**: the vehicle SOP gains a row before "Hit → fight from cover" — `CanPushThrough` (a live passenger aboard, not standing, `CanMove`) ⇒ React `PushThrough {Metres 150, Speed 0 = as fast as it goes, TimeoutSeconds 30}` | stop and fight (today): it stops IN the kill zone · a convoy entity ordering every vehicle: no convoy entity exists, and each vehicle knows its own state |
| **CH-2** | **PushThrough drives on along its heading** (its velocity as this node knows it) to the point `Metres` ahead, then Success; the reaction ends and its task (the route) resumes — the convoy carries on out of the kill zone | "the next point of its route": the reaction cannot read the paused task's route · halt after pushing through: the convoy would stop just outside the kill zone, inside the ambush's reach |
| **CH-3** | **the squad gets out only of a STANDING carrier**: `SensedFreshAboard` adds "the carrier stands" (`VehicleCover.IsStanding`) — a carrier stopped by the hit, or already stopped, unloads as before; a pushing one carries them out | a speed gate in `Embarkation.Disembark`: the engine rule would then also refuse a deliberate hot drop |
| **CH-4** | **an empty carrier, or one that cannot move, keeps today's row** (fight from cover) | push through every vehicle: an empty gun truck's job in an ambush is to fight |

**Slice.** CH-1…CH-4; rails: `PushThrough` drives to the point ahead along its velocity and succeeds; `CanPushThrough` is true only with
a live passenger, moving, mobile; the squad row holds while the carrier moves and dismounts once it stands; the vehicle SOP golden
regenerated (one row). ⛔ Not in it: vehicles not yet in the kill zone halting short and supporting (a convoy commander — later), the
crew's own dismount, a blocked road.

### 5b.1 As built *(2026-10-19 — the diagrams above hold)*

| piece | where | as built |
|---|---|---|
| the drive | `Brains/PushThroughBehavior.cs` · `PushThroughParamsJsonDto` · `BehaviorNames.PushThrough` | a StatefulAction: on its first tick the point `Metres` ahead (`Ahead`: along `ReplicatedMotion` velocity when it moves, else its facing) and one `LocomotionMoveTo.Issue` (gait `Keep`, on the surface); Success within 8 m or when the move succeeds; Failure on the timeout or with no `CanMove` |
| the test | `ConvoyConditions.CanPushThrough` (same file) | `CanMove` (alive, not destroyed, `CanMove` capability) AND not `VehicleCover.IsStanding` AND `CarriesPassenger` — a live, in-the-fight rider in a PASSENGER seat (`CarrierSeats.Roles`; a seat beyond the declared ones counts as a passenger seat) |
| the row | `BasicVehicleSop.btree.json` row `…050` (SensedFresh hit · CanPushThrough · React PushThrough, urgency Hit), before "Hit → fight from cover" | goldens regenerated: `BasicVehicleSop.g.cs` / `.Registrar.g.cs` (+23 lines, additive) and its persistence hash; the call-shape table gained its two bindings |
| the squad's gate | `SquadSopConditions` `AboardWhere.OnTheGround` (`SquadDismountBehavior.cs`) | + `VehicleCover.IsStanding(carrier)` — so the squad's "under fire while mounted" row waits, and a moving carrier's squad keeps riding (`SquadRide`) |

⚠ **Choices the leans did not settle:** the gunner of BR-16's armed APC (seat 8, a Gunner seat) is crew, so an APC with only its gunner
fights from cover like an empty one; an aircraft is also gated by "standing" — a landed one stands, so the air rows are unchanged.

Rails `BasicVehicleSopTests.CE2307_*` (the vehicle's own suite) and a CE-2307 assertion folded into
`SquadManeuverTests.CE1056_BasicSquadSop_UnderFireWhileMounted_*` (the dismount row's rail) — mutants 6/6 killed.

📐 **Live, `uc-convoy-hit` (Urban Battle §6 L2, demo-city, 2026-10-20):** the trigger man's 8 kg charge hit the moving `MilitaryApc` (2001) 3.7 m off (500 → 457); the APC sensed the Hit — but ⚠ **this APC loses `CanMove` on ANY hit** (`MobilityKillBelowFraction = 1`, `CE-3092`, user-approved, PACK-M002), so `CanPushThrough` is false, the carrier stands, and the squad's gated row dismounts it — the CH-3 branch, as designed. ⇒ the push-through branch needs a carrier that survives a hit mobile (the Bradley, 0.6) — ⛔ not this APC; changing its data is backend's and the user's call. ⭐⭐ **And `CE-2313`, found on the Bradley variant (`uc-convoy-hit-ifv`):** on the brain node `VehicleCover.IsStanding` read the vehicle's stale `VehicleState` (Speed 0) before its replicated velocity (8 m/s), so EVERY moving carrier read as standing there — no push-through ever, and the squad's gated row let it out at speed. Fixed in `IsStanding` (a replica reads its replicated motion first; [Peek & Fire §9.7](../../DESIGN_Peek_And_Fire.md)); rail `BasicVehicleSopTests.CE2313_*`. ⭐ And the squad's gate: a carrier running `PushThrough` is not "on the ground" even in the moment it slows near a stop to issue its move (measured ~0.6 m/s; the squad got out in that dip) — `SquadSopConditions` `OnTheGround` + `!PushingThrough`; the CE1056 rail holds the case. ✅ `uc-convoy-hit-ifv` live 9/9.

### 5b.2 ⭐ A halted carrier near the enemy — the squad gets out *(`CE-4032`, behaviors, `2026-10-21`; user: *"Find out why a squad sitting in a stuck vehicle under nearby contact never gets out"*)*

📐 **Measured:** Squad A sat in a wedged APC for ten minutes 50 m from the ambush on `uc-urban-battle` (Urban Battle §6a). Its APC was never
hit, so the only dismount row (under fire while mounted) never fired, and the riding row (`SquadRide`, above the contact rows so a squad
shot at in the AIR rides on) kept it aboard. A passenger sees nothing from a closed cabin (`PhysicalPresence.IsHidden`), so its own pool
may be empty while the crew sees the enemy.

| decision | as built |
|---|---|
| a squad whose carrier STANDS on the ground (the dismount row's own test — not pushing through, not the stop that picks it up) and that knows — or whose carrier's crew knows — a live enemy within **300 m** gets out (React `SquadDismount`, urgency Contact) | `SquadSopConditions.ContactWhileHalted` · `BasicSquadSop` row "Enemy near a halted carrier → dismount", after "under fire while mounted", before "riding" |
| a carrier that DRIVES carries its squad on (CH-3 unchanged) | the standing test |

Rail `SquadManeuverTests.CE4032_BasicSquadSop_AnEnemyNearAHaltedCarrier_TheSquadGetsOut` (drives ⇒ rides · stopped, enemy 400 m ⇒ rides ·
stopped, 50 m ⇒ dismounts), red under its mutant.

⭐ **Amended `2026-10-21` (`CE-2347` / `CE-2348`) — a carrier that CANNOT move stands.** 📐 Measured live: the Convoy APC lost `CanMove` at
~21 s and was destroyed at ~31 s, but its replicated velocity froze at its last sample (0.33 m/s) for ~140 s, so the standing test read the
wreck as driving and Squad A sat in it, 55 m from the enemy, stalling the convoy. ⇒ the dismount rows' "on the ground" test is now
*standing* **or** `!ConvoyConditions.CanMove` (destroyed or a mobility kill) — still not pushing through, still not a pickup stop. Rail
`CE2347_BasicSquadSop_ACarrierThatCannotMove_StandsForItsSquad_WhateverItsVelocity`, red under its mutant. ⚠ The frozen velocity and the
passengers surviving the wreck (R-2011 C9) are backend's (`CE-2348`).
⭐ **And the enemy must be near NOW** (`CE-2347`): a contact counts only when perceived within `HaltedContactFreshTicks` (600 ticks,
10 s). 📐 Measured live: the convoy's squads, remounting after 30 s of quiet, were put out again every ~70 s by contacts minutes old —
heard ones with no entity id, placed at the convoy's own guns and the mortar bursts. Rail
`CE2347_BasicSquadSop_AnOldContactNearAHaltedCarrier_DoesNotPutTheSquadOut`, red under its mutant.
⭐ **And the dead left aboard do not keep the squad "aboard"** (`CE-2347`): the dismount drill and every carrier row (fast rope, jump,
unload, under fire, halted carrier) skip a man dead or down — he cannot get out, so a dismount waiting for him never ended. 📐 Measured live:
Squad B's dead, still seated in the wrecked IFV, started a dismount every ~9 s for 25 minutes and kept the convoy in contact. Rail
`CE2347_TheDeadLeftInAHaltedCarrier_DoNotKeepTheSquadAboard`, red under its mutant.

## 6. Formations — as measured *(2026-10-11)*

```mermaid
graph LR
  JF["BTree JoinFormation (CgfNodes.cs:592)"] -->|"params DTO EMPTY ⇒ leader id 0"| JFE["JoinFormationExecutor (CGF) ⇒ Failure"]
  JFE -.->|"vehicleApi = null in production"| CMD["CmdJoinFormation / CmdCreateFormation"]
  CMD -.->|"no CGF→SimHost transport; NAV_JOIN_FORMATION falls to Direct"| VCS["VehicleCommandSystem (SimHost) ✅"]
  VCS --> FTS["FormationTargetSystem ✅ — slot from leader pose / leader's path"]
  FTS --> CKS["CarKinematicsSystem ✅ FDP SimHost: steer straight at the slot, no navmesh"]
  FTS -.->|"no reader on Stride; infantry there have no VehicleState"| CROWD["crowd agent (Stride infantry)"]
```

*What the picture shows that prose hid: the engine half works (proven only in the standalone CarKinem example); every hop from an
AI decision to it is broken, and on Stride infantry nothing reads a slot at all.*

| fact | evidence |
|---|---|
| shapes: column / wedge / line, hard-coded 16 slots, 4–5 m spacing; `Spacing` and most params unused | `FormationTemplateManager.cs:20-65` |
| followers steer straight at their slot — no path round obstacles | `CarKinematicsSystem.cs:209-223` |
| no test moves a formation on any HROT host; no scenario uses `JoinFormation` | unit tests only |
| no formations design doc exists (Navigation v2 defers it to a doc never written) | `Navigation_Design_v2_0.md:1040,1666` |

⭐ **Verdict:** proper formation movement (vehicles and infantry, station keeping, wheeling, reforming, road and terrain shaping)
is its own programme — filed as `CE-2124`, not started. ⛔ Repairing `JoinFormation` for infantry is rejected: seven broken hops, a new
DDS command, and followers that still steer straight at a slot with no path finding.

### 6.1 A simple squad formation for now — `SquadMarch`, one more play on the S1 runner *(build-state: BUILT `2026-10-12` — as-built §6.1a; 🔒 user: "Pls pull and follow the handoff" — HANDOFF_Squad_Tactics_S3 item 1; infantry only)*

```mermaid
classDiagram
  class SquadMarchPlay { <<NEW, ISquadPlay>> one phase · Update re-orders ONE member at a time }
  class SquadMarchBehavior { <<NEW, Library/Squad>> resolver + tree + Run }
  class SquadMarchParamsJsonDto { <<NEW, Hrot.Core, Commander>> Objective · Shape 0 File 1 Wedge 2 Line · Spacing 5 · Speed 1.5 · ArrivalRadius 5 · MaxLagMetres 10 }
  class SquadMarchManeuver { <<NEW, Fdp.Toolkits Squad>> ManeuverKind 9 · Marching / Aborted · roles Lead / Follower }
  class MarchMemory { <<NEW, inside SquadPlayState>> Trail · Lead · halt state · per member progress, best distance, file-until }
  class SquadTrail { <<NEW>> 40 crumbs, one per 2 m (80 m) · Record · PointBehind · Heading }
  class SquadPlayState { <<S1, gains March>> }
  class FormationTemplate { <<existing CarKinem, reused read-only>> GetSlotPosition }
  class SquadManeuverRunner { <<S1>> Tick · Move · Hold }
  class AdvanceTo { <<S1>> every MOVE order }
  class CombatPosture { <<existing>> every HOLD order }
  SquadPlayState *-- MarchMemory
  MarchMemory *-- SquadTrail
  SquadMarchBehavior ..> SquadManeuverRunner : Tick of SquadMarchPlay
  SquadMarchPlay ..> SquadMarchManeuver : table, kind, roles
  SquadMarchPlay ..> FormationTemplate : Wedge / Line offsets x Spacing/5
  SquadMarchPlay ..> SquadManeuverRunner : Move / Hold one member
  SquadManeuverRunner ..> AdvanceTo
  SquadManeuverRunner ..> CombatPosture
```

```mermaid
sequenceDiagram
  participant R as runner + SquadMarchPlay
  participant L as lead (first live member)
  participant M as each follower
  R->>L: AdvanceTo the objective (Speed, ArrivalRadius)
  R->>M: AdvanceTo its slot, or Hold where it stands (File, trail not yet long enough)
  loop every tick (Update)
    R->>R: Trail.Record(lead) every 2 m · heading = the lead's last 5 m (before that: lead to objective)
    R->>R: slot k = lead + rotated template offset x Spacing/5 (File, or a member on file: Trail.PointBehind((k+1) x Spacing))
    R->>M: a slot that moved 3 m or more since that member's order ⇒ re-order THAT member only
    R->>R: no progress (0.5 m closer) for 3 s ⇒ that member walks on file for 10 s (its breadcrumb: the lead walked it)
    R->>L: a follower more than MaxLagMetres from its slot ⇒ the lead Holds (at most 15 s, then 15 s without halting)
  end
  R->>R: lead within ArrivalRadius and every follower within 3 m of its slot (or 20 s after the lead arrived) ⇒ Success
```

*What the pictures show that prose hid: every point a member is sent to is either a breadcrumb the lead actually walked (always
reachable) or a shape slot that is DROPPED for the breadcrumb the moment it does not work — so the walls, doorways and narrow streets
that make real formations hard collapse into "walk in file behind the lead", which is what a squad in a street does anyway. And the
re-orders go from `Update` to one member at a time — the runner's issue-all is used only at start, after a pause and when the lead
changes — so the path-request cost scales with how much each slot moves, not with squad size × ticks.*

| decision | ⭐ lean | why |
|---|---|---|
| where the march memory lives | `MarchMemory` inside `SquadPlayState` (≈ 680 bytes more for every play) | `ISquadPlay` hands a play only `ref SquadPlayState`; a second state parameter changes all five plays. Commander blocks are few and the 16 KB tier holds it |
| who is the lead | the first live member in roster order; it changes when the lead dies (the trail is kept — it is still walkable) | doctrine puts a point man in front, not the leader; roster order is what the author controls |
| slot index | the follower's RANK among live followers | a casualty closes the gap instead of leaving a hole |
| shapes | Wedge / Line from `FormationTemplate.GetSlotPosition` (reused), File from the trail | ⛔ no new shape table; Column is File done properly (on the walked path, not a straight line behind) |
| re-order threshold | 3 m | ≈ one order per member per 2 s at 1.5 m/s — the handoff's ≈ 4/s per 8-man squad estimate |

| simplified now | left to the formations programme (`CE-2124`) |
|---|---|
| slots re-issued as ordinary moves, members path-find on their own | station keeping (speed matching, catch-up gain per member) |
| heading from the lead's last 5 m; slots jump when it turns | wheeling / pivoting through a turn |
| stuck or unreachable ⇒ file slot | reshaping to fit the terrain, choosing the shape by terrain or danger |
| the lead waits for stragglers | per-member gaits and spacing by visibility |
| infantry only | vehicles, convoys, mounted ↔ dismounted transitions |

✅ **Measured** (live, `tt-squad-march`, `2026-10-12`): a re-order is one `AdvanceTo` → one `MoveTo` → one new PathToPoint intent,
which SimHost's `NavigationIntentBridgeSystem` turns into one `RequestPath` (an infantry move is a crowd path; it never appears as
a `PathRequestBatch`). **52 move orders while 5 men marched ~50 m in ~40 sim-seconds ≈ 1.3 a second, then none at rest** — under the
handoff's 4/s-per-8-men estimate. ⛔ ~~not measured: the path-request cost~~

#### 6.1a As built *(behaviors, `2026-10-12`; build-state: BUILT — live rail result below)*

| file | what |
|---|---|
| `Fdp.Toolkits/Squad/Maneuvers/SquadMarchManeuver.cs` | kind 9 · Marching / Aborted · roles Lead / Follower · shapes File 0 / Wedge 1 / Line 2 |
| `Hrot.Core/…/SquadMarchParamsJsonDto.cs` | the Commander contract (defaults Spacing 5 · Speed 1.5 · ArrivalRadius 5 · MaxLagMetres 10) |
| `Brains/SquadManeuverRunner.cs` | `SquadTrail` (40 crumbs, 2 m) and `MarchMemory` inside `SquadPlayState` |
| `Brains/SquadMarchBehavior.cs` | `SquadMarch` (Library/Squad) + `SquadMarchPlay` |
| `Recipes/Scenarios/tt-squad-march` | the S1 layout, no enemy, a Wedge march to (340, 300) |

**Deviations from §6.1's lean — each measured on the first live run, none silent:**

| planned | built | why (📐 live) |
|---|---|---|
| the lead = the first live member in roster order | the lead = the live member **nearest the objective** (a point man, not the leader), handed on after **5 s without 0.5 m of progress** | run 1: the first roster member (the leader soldier) stood at z 9 at (285, 268) — a spot no move works from (S2 found the same) — and the whole squad waited behind it for 349 sim-seconds |
| a shape slot at the lead's height | a shape slot at the **member's own** height; a file slot at the trail's | run 1: the lead's z 9 put every slot 9 m above the ground the others stood on — off the walkable area |
| the lead waits for stragglers from the start | only after it has walked `MaxLagMetres` | at the start every follower is "far from its slot" (they have not formed up yet) — the lead halted before anyone moved |
| *(added `2026-11-26`, `CE-5051`)* the lead is handed on forever | ⭐ **an objective with NO WAY to it ends the march in FAILURE**: `NoWayLeadsToFail` (3) leads in a row handed on without having walked at all (`MarchMemory.NoWayLeads`, read off `LeadWalked`) ⇒ `Outcome` Failure, and the commander's order reports TaskFailed. A lead that walked resets the count, so the z 9 case above (one bad START) still hands on | 📐 live `stechovice-battle` (instrumented): the attack position lay on ground no path reaches — every lead's move failed `FailedUnreachable` within a frame (re-issued every tick by `AdvanceAndAttack`), each hand-over re-sent the followers to slots BEHIND the next lead (the objective was west, they walked east) and the squad ratcheted 130 m AWAY in 150 s. ⛔ A first reading ("the route is still being planned") was an artefact of that per-tick re-issue and was withdrawn the same day. Rail `CE5051_SquadMarch_AnObjectiveWithNoWayToIt_FailsAfterThreeLeadsThatNeverWalked` |
| *(added `2026-12-22`, `CE-13017`)* the lead is stuck NEAR the objective, on a point no plain move enters (a trench's floor) | ⭐ **`SquadMarchParams.NearEnoughMetres`** (> 0): a lead that stops making progress within it of the objective HAS ARRIVED — `LeadArrivedAt` is set and the march settles (`SettleSeconds`) instead of handing the lead on. `SquadDefend`'s march sets it to its own area, `max(SearchRadius, ArrivedMetres)` (the area is what it defends — DA-108's rule from the march's side). 0 ⇒ the old rule. ⛔ The CE-5051 guard cannot see this case: the lead DID walk (to the lip) | 📐 `front-trench-exit` (editor + a temporary probe): the defended point (620,100) is a vertex of the V; the lead stuck at the lip, each hand-over re-slotted the wedge behind the next lead, and the squad crept 100 m SOUTH of its trench in 85 s — no man ever reached a bay. Rail `CE13017_AMarchLeadStuckInsideTheDefendedArea_HasArrived_NotHandedOn` (a lead stuck 25 m out, beyond the area, is still handed on) |
| *(added `2026-12-23`, `CE-13017`)* the march begins with men IN fighting positions (a trench's bays) | ⭐ **OUT FIRST, TOGETHER** (`SquadMarchPlay.SendOut` / `OutPoint`): every man in a fighting position is ordered over the lip that faces the objective, `OutMetres` (2.5 m) onto the ground beside it — through `OrderFor`, the runner's one issue path (the runner issues every member's order right after `Start`, so an order sent from `Start` itself is overwritten); the others hold; the lead is taken once none is still in one, or after `OutSeconds` (12 s). 📐 `front-trench-exit`: the wedge, oriented by the lead's first steps EAST along the trench, gave the men in their bays slots on the floor and behind it, their paths blocked by their mates — four still in their bays 35 s after the order. ⛔ Not a climb on a BLOCKED move (tried `2026-12-22`, dropped: it sent a man over the lip under fire) — only at the order. Rail `SquadManeuverTests.CE13017_AMarchFromATrench_SendsItsMenOutOverTheLipFirst_ThenMarches` |
| *(added `2026-12-24`, `CE-6605`, R-4437 — narrows the row above)* the march begins with men IN fighting positions and the OBJECTIVE IS IN THE WORKS (a trench / tunnel reached without climbing) | ⭐ **STAY IN AND FILE** (`SquadMarchPlay.StepWorks`, `MarchMemory.Works` 1→2→3/4): ① the EQS ask **`FindFightingPositionAtPoint`** (new: `CoverPointsGenerator.AroundPoint1` — the bays round the ask's POINT, `PathCostScoreTest { MayClimb = false }` — reached from the asker WITHOUT a climb, unreachable dropped; site `WorksSite`, `WorksBaysMetres` 12 m) aimed at the objective — a bay within `WorksReachMetres` (4 m) of it ⇒ in the works (the SimHost answers: R-4405, the brain never reads the terrain); none / no answer in `WorksAskSeconds` ⇒ over the top as the row above. ⛔ SUPERSEDED first build: `FindFightingPosition` searches round the ASKER, so it answered the squad's own bays and every march out of a trench read as in the works (📐 front-trench-exit: nobody climbed out); ② the lead walks there **kept to the works** (`MemberOrder.KeepToWorks` → `AdvanceToParamsJsonDto.KeepToWorks` → `MayClimb = 0`: no climb links in his path) while the others hold in their bays; the mover failing it unreachable ⇒ over the top; standing `WorksProbeSeconds` (2 s) ⇒ ③ everyone in FILE on his trail, every move kept to the works; ④ once the lead is there each follower TAKES A BAY of the far trench (the answer's bays, `MarchMemory.BayX/Y/Z`) — 📐 T9 live, without it 5 of 9 ended strung back in the tunnel on the trail. 📐 tutorial T9 (`tut-9-underground`): sent through a tunnel to the far trench, the squad climbed out, the river between, 2 of 9 through. Rails `SquadManeuverTests.CE6605_…` (red-proved ×2), `CE13017_…` (still: no bay at the objective ⇒ out over the lip). |
| scenario: the S1 layout as is | the leader soldier moved into the riflemen's line (293, 277) | its S1/S2 spawn is the unmovable z 9 spot — ⚠ **a finding for `tt-react-contact` / `tt-suppress-flank` too**: their leader soldier never moves; those rails pass because they assert on the riflemen |

| rail | proves | red-proof |
|---|---|---|
| `SquadManeuverTests.CE2123_SquadMarch_Wedge_…` | wedge slots turned to the heading; a follower re-ordered once per 3 m its slot moved, never the whole squad | re-order through issue-all ⇒ red |
| `…_File_FollowersWalkOnTheLeadsTrail_RoundItsCorner` | a file slot lies ON the walked path, round its corner | — |
| `…_AStuckFollowerFallsBackToFile_AndTheLeadWaitsForStragglers` | stuck 3 s ⇒ trail point; the lead holds, then goes on | no stuck fallback ⇒ red |
| `…_TheLeadFalls_TheNextMemberLeads_ThenEveryoneArrives` | lead hand-off on death; Success | — |
| `SquadTacticsScenarioTests.CE2123_ASquadMarchesInAWedge_…` (live) | everyone within 15 m of the objective, no two closer than 2.5 m, ≤ 5 move orders a sim-second | ✅ **run 3 green** (leader soldier moved into the line): all five arrived in **30 sim-seconds**, closest pair 4.4 m, **50 move orders = 1.65/s for 5 men**. Run 2 (lead hand-off + own height): the four riflemen arrived in a wedge (6–11 m round the point man) and stopped re-ordering; only the leader soldier on the z 9 spot stayed |

#### 6.1b Followers catch up *(behaviors, `2026-10-14`, `CE-2159`; build-state: BUILT — one item moved out of the `CE-2124` column above)*

**Measured live (`ua-squad-march-loose`, a 7-man file strung out on a 36 m diagonal, marching 91 m east):** a follower's file slot
is on the lead's trail and moves at the march speed, so a man sent to it AT the march speed never closes the gap — only the lead's
halts close it (15 s, then 15 s without), and the march went at **0.85 m/s of the asked 1.5** (earlier, from a worse start, ~0.3).
**As built:** a follower more than `CatchUpLagMetres` (4 m) behind his slot is sent at `CatchUpFactor` (1.6) × the speed
(`SquadMarchPlay.FollowerSpeed`, on both the re-order and the issue path); within 4 m, the march speed. ⇒ **1.00 m/s**, every man within
35 m of the objective at the end (one run each — run-to-run spread not measured). The halts stay as the brake. "Catch-up gain per
member" is now the simplest form of it; station keeping (speed MATCHING) stays `CE-2124`'s.

Rejected: **no halts at all** — a man stuck behind a wall would be left behind · **a faster march** — the lead's pace is the order's ·
**the speed per follower kept in `MarchMemory`** — the order is re-sent every 3 m of slot movement anyway, which re-reads the lag.
