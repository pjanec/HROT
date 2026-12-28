<!--STATUS
state: LIVE
updated: 2026-12-28 (first version — coordinator; user: "write the design and run an independent review on it")
build-state: DESIGN — decisions IR-1…IR-12 (§4) await the user; no tracker rows until approved
current-answer: §2 the picture (diagrams) · §3 the parts · §4 decisions with leans · §5 scenarios and their expect rows · §6 stages per lane
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Operations_Behaviour_Catalogue.md §3a marks MED-2 (medic) ✅ — measured here (§1) it only drags / carries, nothing treats; §3a is to be corrected when this is approved
related-designs:
  - ../../DESIGN_Operations_Behaviour_Catalogue.md — OWNS the decomposition of the user's 2026-10-11 "bomb in a city" request (§0, §2) and the MED / CIV / ASY taxonomy; this design builds its bomb-in-a-city scenario end to end
  - ../weapons/DESIGN_Water_Jets_And_Firefighting.md — OWNS water, fire spread, the firefighter crew and the FireService request (§6); this design reuses its dispatch pattern and adds blast ignition
  - ../weapons/DESIGN_Flame_Weapons.md — OWNS the building-fire rule (BuildingFireEvent, §7c, §9) a blast ignition publishes through
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS civilians' fear, panic, onlookers, police line, escalation (§5d–§5k); this design extends its panic (§3.1) and builds the cordon it deferred (§1, §4)
  - ../../DESIGN_Injury_States.md — OWNS wounds, bleed-out and the designed-not-built "stabilised" flag (§6 I3) the medic sets
  - ../vehicle-tactics/DESIGN_Road_Convoy.md — OWNS SUMO priority driving (S-1, the priority twin, C-1…C-3) the emergency vehicles use
  - ../vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md — OWNS ramming into a crowd (RM-1…RM-5) and the checkpoint roles
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS vehicle lights (§4, VA-3) the beacon is added to
  - ../../reference/NED_DDS_Protocol.md — OWNS the wire (topic 244 EntityVehicleLights, the DIS lights mapping) the beacon and siren ride
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS the SUMO node; §8: SUMO pedestrians that panic become our civilians
-->
# DESIGN — urban incident response: a bomb or a car ram, and the emergency services answering

> 🔒 **User, `2026-12-28`, verbatim:** *"simulate some incidents in the urban area. For example, a terrorist bombing attack in some cafe, or some square, or the
> explosive car ram attack, which results in lots of civil casualties and wounded people, and building damage and fire, and could show how the emergency
> vehicles like police cars and ambulances and fire truck cars are coming to the incident scene and taking actions, like firefighters start spraying with water,
> and medics go from ambulances to the wounded people and start treating them, and police securing the area. Preventing the bystanders from coming there."*
> · *"Police cordon is a formation, basically. Also, the people after some explosion should be panicking and running away … they should be shown panicking and
> either laying on the ground or crouched. Paralyzed or running away. And we might be also missing the medic behavior, looking for wounded guys and crouching to
> them and treating them somehow visually."* · on beacons: *"Sumo supports them, and we likely do not handle them or control the beacons in HROT. We do not render
> it in Unreal."*

## 1. INVENTORY *(2026-12-28 — graph + grep + four read-only corpus sweeps)*

Queries run (`scripts/cbm.sh search_graph`, `label: Class`): `.*(Medic|Casualty|Triage|Treat).*` · `.*(Police|Cordon|Checkpoint|HoldTheLine).*` ·
`.*(Siren|Beacon|VehicleLight|LightRule).*` · `.*(SupportCommand|SupportAsset|RequestKind|FireService).*` · `.*(Civilian|Fear|Panic|Crowd).*` ·
`.*(Ambulance|Emergency|Incident|Dispatch).*` · `.*Formation.*`; then grep and `search_code` over `docs/` and `.dev/` for siren, beacon, bluelight, ambulance,
triage, mass casualty, cordon, incident, emergency service. ⚠ `check_index_coverage` is not available through the CLI, so absences below are "not found", not proven.

| piece | ✅ exists (where) | ⛔ missing |
|---|---|---|
| the attack | suicide vest `DetonateChargeBehavior.cs:48` · command-wire IED `TriggerIedBehavior.cs:65` · car bomb / parked bomb `ParkedBombBehavior.cs:79` · a car hurts and kills people `VehicleImpactSystem.cs:28` · `RamTarget` into a crowd (`RamTargetBehaviorTests.IntoACrowd`) · blast through walls, breaches, collapse, glass (`AreaEffectSystem.cs`, `BreachRule.cs`) | a high-explosive blast never lights a fire (only flame / napalm publish `BuildingFireEvent` / `GroundFireEvent`) |
| fire | spread through woods and burnable houses `FireSpreadSystem` · room by room · hose / monitor · `Firefight` crew · HQ `FireService` answer `SupportCommandBehavior.cs:201` | nothing raises the request by itself (CE-2615 F-5) |
| civilians | fear (blast 0.8, shot 0.45, hit 1.0) `CivilianFearSystem` · states Alarmed (crouch) · **Panic** (20 m from the fright, then the nearest enterable building) · Shelter · Cower (crouch, only with no building) · Casualty (prone) · Gather (onlookers ring a hurt person, 80 m) · Watch (bold ones 50 m) — `CivilianBehavior.cs:30-551`, `StanceRequest` crouch / prone already used | drop flat at a blast · freeze · a SUSTAINED run away from the source · shelter never chosen near / in the burning place · a visible panic gesture · obeying a police "disperse" (`UtteranceKind.Order` and `CivilianMode.Dispersing` exist, nothing uses them) |
| wounds | wounded / incapacitated / dead, bleed-out `BleedOutSystem`, body parts; civilians use the same (`CivilianTkbCatalog.cs:186`) | "stabilised" — designed `DESIGN_Injury_States.md` §6 I3, not built |
| medic | `CasualtyCare` (cover, then drag / carry to cover), `CarryCasualty`, `LoadCasualty` into a vehicle, `SquadRecover`; stretcher carry in the engine (`CarryMode.Stretcher`, CE-1104) | **nothing treats**; no search for the wounded; no triage; the AI never starts a stretcher carry (CE-2175 / CE-2178) |
| dispatch | HQ answers by request kind with its first free asset (`SupportAsset` …, `FireService = 8`); `RequestKind.Casevac = 1` raised per downed man by a squad (CE-2305), answered by a platoon reserve | no medical or police HQ asset · no Trigger action that raises a request · no ambulance type |
| police | `HoldTheLine` (post = where he stood, 3 m, 40 m reach) · checkpoint roles `CheckpointManeuver` · police car type 166 · force levels / escalation | no cordon (deferred to CE-2124, not started) · no keep-out area anyone honours · a cordon never closes SUMO roads |
| formations | `FormationTemplate` / `FormationSlot` / `FormationTemplateManager` (Column, Wedge, Line; vehicles) · `JoinFormationExecutor` | no ring template; infantry formation MOVEMENT is CE-2124 |
| beacons / sirens | SUMO priority twin: bluelight, cars pull aside, red lights ignored (`Engine.PriorityTwin`, `TrafficSession.cs:245`, `RoadUse.InTrafficPriority`, CE-9000) · `VehicleLights` + `LightRuleSystem` + topic 244 + DIS lights mapping (head / tail / brake / …) · Trigger verb `SetVehicleLights` · positional ambience sirens (`alarm.emergency`) | no beacon `LightKind`, no siren flag; priority never switches a light; no DIS flashing / siren bits; no siren sound on a vehicle; Unreal draws no vehicle lights |
| prior art, SUMO side | `FDP/ExtDeps/SumoSharp/src/Sim.Evac` — a standalone panic-evacuation experiment (an `Incident` point, radius-only fear, PANIC-EVAC.md); HROT already turns SUMO pedestrians and cars near a blast into frightened civilians (CAPABILITIES §2, AQ93 §8) | `Sim.Evac` is not referenced by any HROT project |

## 2. The picture

```mermaid
sequenceDiagram
  participant Att as attacker (vest / car)
  participant W as world (blast, fire)
  participant Civ as civilians
  participant Trg as scenario Trigger
  participant HQ as dispatch HQ (SupportCommand)
  participant Pol as police unit
  participant Amb as ambulance + crew
  participant Fire as fire engine + crew
  Att->>W: detonate / ram
  W->>Civ: fright (blast), wounds
  W->>W: blast ignites burnable rooms (NEW IR-6)
  Civ->>Civ: drop flat · freeze or flee away · later onlookers return
  Trg->>HQ: Request Police · Casevac · FireService at the point (NEW verb IR-7)
  HQ->>Pol: SecureScene (NEW) — drives with beacon + siren
  HQ->>Amb: MedicalResponse (NEW) — drives with beacon + siren
  HQ->>Fire: Firefight (exists)
  Pol->>W: cordon ring + keep-out area, SUMO roads inside closed
  Pol->>Civ: Warning / disperse at the edge
  Amb->>Civ: search · triage · kneel and treat (stabilised) · stretcher to the ambulance
  Fire->>W: water on the burning rooms
```
*What the picture shows that prose hid: ONE dispatch HQ answers all three services through the request path the fire service already uses — no second
dispatcher; and the Trigger only raises the calls, every unit then acts on its own brain (no scripted test inputs, CE-2618).*

```mermaid
classDiagram
  class SupportCommandBehavior { <<existing>> FireService() · Medical() NEW · Police() NEW }
  class SupportAsset { <<existing enum>> FireService=8 · Ambulance=9 NEW · Police=10 NEW }
  class RequestKind { <<existing enum>> Casevac=1 · FireService=8 · Police=9 NEW }
  class RaiseRequestVerb { <<NEW trigger verb>> Kind · At · To(@HQ) }
  class FirefightBehavior { <<existing>> drive · crew out · monitor · hose }
  class MedicalResponseBehavior { <<NEW>> drive · crew out · Triage · Treat · Stretcher · Load }
  class TreatBehavior { <<NEW>> kneel · Gesture.Treating · sets Stabilised }
  class Stabilised { <<NEW unmanaged component, recorded>> By · Since }
  class BleedOutSystem { <<existing>> skips a Stabilised man NEW }
  class SecureSceneBehavior { <<NEW>> drive · crew out · ring posts · KeepOutArea }
  class HoldTheLineBehavior { <<existing>> Post param NEW (was: where he stood) · FaceAway NEW }
  class FormationTemplateManager { <<existing>> Ring NEW (static slots round an anchor) }
  class KeepOutArea { <<NEW unmanaged component, replicated>> Centre · Radius · Owner }
  class CivilianBehavior { <<existing HSM>> DropFlat NEW · Freeze NEW · Flee away NEW · Dispersing NEW }
  class BridgeClosureSystem { <<existing>> KeepOutArea as a closure source NEW }
  class BlastIgnitionSystem { <<NEW>> publishes BuildingFireEvent }
  class VehicleLights { <<existing>> Beacon light kind NEW · Siren bit NEW }
  class LightRuleSystem { <<existing>> beacon + siren while InTrafficPriority or ordered NEW }
  SupportCommandBehavior ..> RequestKind
  SupportCommandBehavior ..> SupportAsset
  RaiseRequestVerb ..> RequestKind : writes the HQ's CommandPicture
  SupportCommandBehavior ..> FirefightBehavior : FireService
  SupportCommandBehavior ..> MedicalResponseBehavior : Casevac
  SupportCommandBehavior ..> SecureSceneBehavior : Police
  MedicalResponseBehavior ..> TreatBehavior
  TreatBehavior ..> Stabilised
  BleedOutSystem ..> Stabilised
  SecureSceneBehavior ..> FormationTemplateManager : ring slots
  SecureSceneBehavior ..> HoldTheLineBehavior : one man per post
  SecureSceneBehavior ..> KeepOutArea
  CivilianBehavior ..> KeepOutArea : onlookers stop at the edge
  BridgeClosureSystem ..> KeepOutArea : SUMO edges inside closed
  LightRuleSystem ..> VehicleLights
```
*What the picture shows: every NEW box hangs on an EXISTING one — the HQ, the request enum, the light rule, the formation templates, the closure system, the
civilian HSM, the bleed-out system. The only wholly new behaviours are the two responders' plays (medical, secure scene) and Treat.*

```mermaid
stateDiagram-v2
  [*] --> Routine
  Routine --> DropFlat : blast within reach (NEW)
  DropFlat --> Freeze : seeded share (NEW)
  DropFlat --> Flee : the rest (NEW)
  Freeze --> Flee : fear falls or time up
  Flee --> Shelter : clear of the source, a building not near the blast
  Flee --> Cower : no building
  Shelter --> Inside
  Cower --> Alarmed : fear below panic
  Alarmed --> Gather : calm, a hurt person near (onlooker)
  Gather --> Dispersing : a policeman's warning or the keep-out edge (NEW)
  Routine --> Casualty : wounded
  DropFlat --> Casualty : wounded
```
*What the picture shows: the blast gets its OWN entry (drop flat), before today's Panic; Freeze is a branch of it, not a new mood; and the onlookers who come
back are where the police cordon meets the civilians. The existing shot / fright path (Alarmed → Panic) is unchanged.*

```mermaid
graph TD
  BP[BrainPhase — per-entity parallel, every node with brains] --> Civ[CivilianBehavior HSM]
  BP --> HQ[SupportCommandBehavior on the dispatch HQ]
  BP --> Resp[MedicalResponse · SecureScene · Firefight]
  Trig[Trigger runner — rules] --> Verb[RaiseRequest verb]
  DAM[SimHost DamageAssessmentModule — the building record's writer] --> BI[BlastIgnitionSystem NEW]
  DAM --> SF[StructureFlameSystem · FireSpreadSystem]
  HA[HealthApplication] --> BO[BleedOutSystem]
  Brain[Brain group owner] --> LR[LightRuleSystem]
  TP[TrafficPack — every node with roads] --> BC[BridgeClosureSystem]
  BC -->|where SUMO runs| SUMO[TrafficRuntime.SetClosedEdges]
  LR --> T244[topic 244 EntityVehicleLights] --> GW[SimNetGateway DIS appearance] --> UE[unreal-ig]
```
*What the picture shows: who calls each piece every frame. BlastIgnition must sit where the building record is WRITTEN (as StructureFlame does), so its event
never crosses a node; the light rule runs on the vehicle's brain-group owner; the closure system already runs on every road-holding node.*

## 3. The parts — what each does, and WHY that way *(the WHAT is in §2)*

1. **Civilians after a blast** — a blast within reach drops most people flat for a few seconds (seeded per entity), then a seeded share freezes (crouched or
   prone, paralysed) and the rest run AWAY from the source until clear of it (a distance or out of its sight), only then looking for shelter — never a
   building near the blast or burning. ⭐ WHY: today's 20 m run then "nearest enterable building" can send a man into the bombed café. A visible panic run
   (`GestureKind` — hands over the head) because the IG already animates gestures from the replicated byte.
2. **Medic** — `MedicalResponse` on an ambulance: drive with priority, crew out (the `Firefight` crew-out pattern), each medic picks the next casualty by a
   simple triage (incapacitated first, nearest first; the walking wounded last; the dead skipped), runs to him, kneels (`StanceRequest`), shows
   `Gesture.Treating`, and after a treatment time sets `Stabilised` (stops the bleed-out — I3). Two medics then stretcher the worst to the ambulance
   (`CarryMode.Stretcher`, closing CE-2175's gap for this play) and `LoadCasualty`. ⭐ WHY: reuses every carry and load piece; "Stabilised" is the
   designed answer, not a new health model.
3. **Police cordon** — `SecureScene` on a police unit: drive with priority, crew out, take posts on a RING round the scene (a static `FormationType.Ring`
   template, anchored at the incident point, radius authored), each man `HoldTheLine` at his post facing out, warning (`Gesture.Warning` exists) anyone
   approaching; the play publishes a `KeepOutArea`. Onlookers stop outside it and turn `Dispersing` when warned; SUMO roads inside it close (a new closure
   source in `BridgeClosureSystem`); emergency vehicles are exempt. ⭐ WHY: the user — *"a cordon is a formation"*; a STATIC ring needs none of the movement
   edge cases CE-2124 exists for, and its slots are the same `FormationSlot`s CE-2124 will later move.
4. **Dispatch** — ONE HQ (a `SupportCommand` entity, e.g. "Emergency dispatch") holding fire engines, ambulances and police cars as assets; two new asset
   kinds and one new request kind; the HQ's existing loop answers them as it answers `FireService`. A new Trigger verb `RaiseRequest` writes a request into
   a named HQ's picture — so a rule "when the bomb goes off, call 112" starts everything with no scripted test input (CE-2618).
5. **Beacons and sirens** — a `Beacon` light kind and a siren bit on `VehicleLights`; `LightRuleSystem` lights them while the vehicle drives with
   `InTrafficPriority`, or when ordered (`SetVehicleLights` exists) — so a car parked at the scene keeps its beacon on. They ride topic 244 to the gateway
   (DIS appearance — the exact bits to be checked against IEEE 1278.1, §4 IR-10) and a siren sound per vehicle. unreal-ig renders the beacon.
6. **Blast lights fires** — `BlastIgnitionSystem`, beside `StructureFlameSystem` in the damage module: a high-explosive detonation whose blast reaches a
   burnable room publishes the ONE building-fire rule's event; above a charge threshold. ⭐ WHY: the café that burns after the bomb.
7. **Ambulance type** — a TKB vehicle with two stretcher places and a crew of medics (DIS civilian ambulance); a police car traffic entry so SUMO can carry
   it in background traffic.

## 4. Decisions — leans for the user

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-1** | one dispatch HQ or one per service | ONE HQ, three asset kinds | one per service — three copies of the same answer loop |
| **IR-2** | ambulance request: reuse `Casevac` or a new `Medical` kind | reuse `Casevac` (one concept; the HQ answers it with an ambulance, a platoon with its reserve) | a new kind — two names for one request |
| **IR-3** | who raises the first call | a Trigger verb `RaiseRequest` (the "112 call"); ⏳ later, the first police on scene reporting what it sees | units only — nothing is there to see it before they arrive |
| **IR-4** | cordon shape | a static Ring template round an authored point and radius; posts biased onto the roads that cross the ring | wait for CE-2124 — not started; a polygon cordon — no authoring tool for it yet |
| **IR-5** | keep-out: a civilian rule or a navmesh cut | a civilian rule (onlookers and walkers stop at the edge; a goal inside is refused) + SUMO edge closure | a navmesh area flag — touches every navigator for one feature |
| **IR-6** | which blasts ignite | high explosive above a charge threshold, reaching a burnable room; never in a replay | every blast — a grenade would set rooms alight |
| **IR-7** | a request verb in Triggers | `RaiseRequest { Kind, At, To }` | `Order` the responders directly — skips the HQ and its "first free asset" |
| **IR-8** | triage | incapacitated first, then wounded, nearest first; the dead skipped | full START triage colours — no visible difference in the scene yet |
| **IR-9** | what "treating" changes | sets `Stabilised` (bleed-out stops); health unchanged | heal — a medic at the scene does not cure |
| **IR-10** | beacon on the wire | a `Beacon` light kind + siren bit in topic 244; the DIS appearance bits checked against IEEE 1278.1 by backend, else a gateway extension field | a new topic — the lights topic already exists |
| **IR-11** | civilians: share who freeze vs flee | authored per civilian type (default ~20 % freeze), seeded per entity | one fixed behaviour — reads as a scripted crowd |
| **IR-12** | the scene's terrain | a small town terrain with a square and a café (`test-town` if it has one, else a small new one) | a big city terrain — minimal data rule |

## 5. Scenarios — each with its expect rows *(R-4277; realism rows where a cue exists, R-3130)*

| scenario | what happens | expect rows (machine-checked) |
|---|---|---|
| `ui-blast-civilians` | a vest goes off on a square | ≥ 60 % of civilians within 40 m are prone within 1 s · a share is crouched / prone and still at 5 s (freeze) · the rest are farther from the blast at 20 s than at 2 s · no civilian enters a building within 25 m of the blast |
| `ui-blast-fire` | a car bomb beside a timber café | the café is burning within 10 s · a brick building beside it is not |
| `ui-medics-treat` | wounded on a square, an ambulance ordered there | the crew leaves the ambulance · each incapacitated casualty is `Stabilised` before any wounded one · a medic is crouched beside each treated man · ≥ 1 casualty is loaded into the ambulance · no stabilised man bleeds out |
| `ui-police-cordon` | a police unit secures a point, onlookers gathering | ≥ N posts held on the ring, facing out · no civilian inside the ring after 30 s · the SUMO edges inside are closed · the ambulance passes in |
| `ui-dispatch` | a Trigger raises Police, Casevac, FireService | the HQ answers each with the free asset of its kind · each drives with beacon and siren on · a busy asset is not taken |
| `ui-beacon-wire` | a police car drives with priority, then parks with its beacon ordered on | topic 244 carries the beacon bit while driving and while parked |
| `ui-cafe-bomb` *(the showcase, last)* | the whole chain on one square | the rows above, in order, on one run |

## 6. Stages per lane

| stage | lane | parts | depends on |
|---|---|---|---|
| **A** | behaviors | civilians after a blast (§3.1) | — |
| **B** | backend | beacon + siren (§3.5) · ambulance type + police car traffic entry (§3.7) · blast ignition (§3.6) | — |
| **C** | behaviors | dispatch (§3.4) · medic (§3.2) | B (ambulance type) |
| **D** | behaviors (+ backend for the SUMO closure source) | police cordon (§3.3) | A (Dispersing) |
| **E** | unreal-ig | beacon rendering, siren | B |
| **F** | behaviors | `ui-cafe-bomb` showcase; then a tutorial (ui / tutorial lanes, R-4439) | A–E |
