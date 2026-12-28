<!--STATUS
state: LIVE
updated: 2026-12-28 (revised after an independent review — §7 lists every finding and how it was resolved) · 2026-12-28 (first version — coordinator)
build-state: DESIGN — decisions IR-1…IR-16 (§4) await the user; no tracker rows until approved
current-answer: §2 the picture (diagrams) · §3 the parts · §4 decisions with leans · §5 scenarios and their expect rows · §6 stages per lane · §7 the review
stale-below: nothing
known-rot: none
known-conflict: ① DESIGN_Operations_Behaviour_Catalogue.md §3a marks MED-2 (medic) ✅ — measured (§1) it only drags / carries, nothing treats; corrected when this is approved. ② DESIGN_Civilians_And_Crowd_Control.md CV-11 (§4) and FL-5 (§5j) rule "a proper cordon waits for CE-2124" — IR-4 asks the user to supersede that for a STATIC cordon only (CE-2124 still owns formation MOVEMENT)
related-designs:
  - ../../DESIGN_Operations_Behaviour_Catalogue.md — OWNS the decomposition of the user's 2026-10-11 "bomb in a city" request (§0, §2) and the MED / CIV / ASY taxonomy; this design builds its bomb-in-a-city scenario end to end
  - ../weapons/DESIGN_Water_Jets_And_Firefighting.md — OWNS water, fire spread, the firefighter crew and the FireService request (§6, F-5 still open); this design reuses its dispatch pattern
  - ../weapons/DESIGN_Flame_Weapons.md — OWNS the building-fire rule (BuildingFireEvent, §7c, §9) a burst's ignition publishes through
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS civilians' fear, panic, onlookers, police line, escalation (§5d–§5k) and CV-11 / FL-5; this design extends its panic and builds the static cordon
  - ../../DESIGN_Injury_States.md — OWNS wounds, bleed-out and the designed-not-built "stabilised" flag (§6 I3) the medic sets
  - ../vehicle-tactics/DESIGN_Road_Convoy.md — OWNS SUMO priority driving (S-1, the priority twin, C-1…C-3) the emergency vehicles use
  - ../vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md — OWNS ramming into a crowd (RM-1…RM-5) and the checkpoint roles
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS vehicle lights (§4, VA-3) and the light sockets the beacon is added to
  - ../../reference/NED_DDS_Protocol.md — OWNS the wire (topic 244 EntityVehicleLights, the DIS lights mapping) the beacon and siren ride
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS the SUMO node; §8 / §15: SUMO pedestrians and cars near a blast become our frightened civilians (TrafficPanic)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS road blockage (static roadblocks close BOTH nets) — why the cordon closes SUMO's net only (IR-5)
  - ../audio/DESIGN_Ambience.md — OWNS positional sound beds (alarm.emergency); the vehicle siren is a per-vehicle sound, not a bed (IR-10)
  - ../../DESIGN_Scenario_Regression.md — OWNS the checks.json grammar; §5 here lists the rows that need new grammar (stage G)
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

## 1. INVENTORY *(2026-12-28 — graph + grep + four read-only corpus sweeps; re-checked by an independent review, §7)*

Queries run (`scripts/cbm.sh search_graph`, `label: Class`): `.*(Medic|Casualty|Triage|Treat).*` · `.*(Police|Cordon|Checkpoint|HoldTheLine).*` ·
`.*(Siren|Beacon|VehicleLight|LightRule).*` · `.*(SupportCommand|SupportAsset|RequestKind|FireService).*` · `.*(Civilian|Fear|Panic|Crowd).*` ·
`.*(Ambulance|Emergency|Incident|Dispatch).*` · `.*Formation.*`; the review added `.*(Perimeter|Cordon|Sentry).*`, `.*(Zone|Area).*`, `.*(Treat|Medic|Stabil).*`;
then grep and `search_code` over `docs/` and `.dev/` for siren, beacon, bluelight, ambulance, triage, mass casualty, cordon, incident, emergency service.
⚠ `check_index_coverage` is not available through the CLI — every absence below is "not found", not proven.

| piece | ✅ exists (where) | ⛔ missing |
|---|---|---|
| the attack | vest `DetonateChargeBehavior.cs:48` · command-wire IED `TriggerIedBehavior.cs:65` · car / parked bomb `ParkedBombBehavior.cs:79` · a car hurts and kills people `VehicleImpactSystem.cs:28` · `RamTarget` into a crowd (`RamTargetBehaviorTests.IntoACrowd`) · blast through walls, breach, collapse, glass (`AreaEffectSystem.cs`, `BreachRule.cs`) · a destroyed vehicle's wreck burns (CE-4660) | a high-explosive burst never lights a building · no ram-then-detonate composition (the user's "explosive car ram") |
| fire | spread `FireSpreadSystem` · room by room · hose / monitor · `Firefight` crew · HQ `FireService` answer `SupportCommandBehavior.cs:201` · scenarios `fw-fire-engine-monitor`, `ff-one-fireman`, `ff-crew-puts-out-house`, `ff-callout` | nothing raises the call by itself (Water_Jets F-5) |
| civilians | fear (blast 0.8, shot 0.45, hit 1.0) `CivilianFearSystem` · TWO behaviours carry the fear edges — the `Civilian` HSM and `CivilianReact` (`CivilianBehavior.cs:287-305`, CE-2322; rail `CE2322_TheReaction_HasTheHsmsFearEdges`) · Alarmed (crouch) · Panic (20 m from the fright, then the nearest enterable building) · Shelter · Cower · Casualty (prone) · Gather (onlookers, 80 m) · Watch (50 m) · `StanceRequest` crouch / prone · `CivilianMode.Dispersing` read by `CrowdSystem.cs:94` · SUMO pedestrians and cars inside a blast's radius become frightened civilians (`Hrot.Traffic/TrafficPanic.cs`, `TrafficIncident`) | drop flat at a blast · freeze · a sustained run away from the source · shelter never near / in the burning place · a visible panic gesture · anything SETTING Dispersing from a police warning · SUMO walkers who arrive later walk into the scene |
| wounds | wounded / incapacitated / dead, bleed-out `BleedOutSystem` (on the `Health` owner — `HealthApplication`), body parts; civilians the same (`CivilianTkbCatalog.cs:186`) | "stabilised" (`DESIGN_Injury_States.md` §6 I3, designed, not built) |
| medic | `CasualtyCare` (cover, drag / carry to cover), `CarryCasualty`, `LoadCasualty`, `SquadRecover`; stretcher carry in the engine (`CarryMode.Stretcher`, CE-1104) | nothing treats · no search for the wounded · no triage · the AI never starts a stretcher carry (CE-2175 / CE-2178) · no hospital destination |
| dispatch | HQ answers by request kind with its first free asset (`SupportAsset`, `FireService = 8`); `KindOf` classifies assets (`SupportCommandBehavior.cs:462-475` — any unit ⇒ `GroundUnit`, an unarmed vehicle ⇒ `None`) · `RequestKind.Casevac = 1`, one per downed man (`StaffSystems.cs:563-581`) · **`ReportInjection`** publishes a squad report the BR-3 bridge carries across nodes (`FDP/Toolkits/Fdp.Toolkits/Squad/Command/ReportInjection.cs`) | no medical / police asset kind or classification · no Trigger action that raises a request · no ambulance type · a request carries no count |
| police | `HoldTheLine` (post = where he stood, 3 m, engages Hostiles within 40 m) · `EscalationLadder.Watch` warns identified-armed men only (`HoldTheLineBehavior.cs:90-92`) · checkpoint roles `CheckpointManeuver` · police car type 166 | no cordon · no warning to unarmed civilians · police never direct traffic |
| areas | **area entities**: `EditablePolyline` + `AreaLink`, containment `WeatherField.AreaEntityContains` ("the ONE area-entity containment", `WeatherField.cs:306`), authored with the editor's Edit Shape tool | — (the cordon reuses them, IR-4) |
| road closure | `BridgeClosureSystem` republishes the ONE road net without closed parts and re-plans every vehicle; static roadblocks close both nets (CE-4590); SUMO edges via `TrafficRuntime.SetClosedEdges` / `Engine.CloseEdge` | a SUMO-only closure (one that leaves our emergency vehicles' routes alone) |
| formations | `FormationTemplate` / `FormationSlot` / `FormationTemplateManager` (Column, Wedge, Line; vehicles) · `JoinFormationExecutor` | no ring template; infantry formation MOVEMENT is CE-2124 |
| beacons / sirens | SUMO priority twin: bluelight, cars pull aside, red lights ignored (`Engine.PriorityTwin`, `TrafficSession.cs:245`, `RoadUse.InTrafficPriority`, CE-9000) · `VehicleLights.OnMask` (bit per light GROUP of the type) + `LightRuleSystem` + topic 244 + DIS lights mapping · the `light_beacon` socket = `LightKind.AntiCollision` (aircraft, `VehicleSockets.cs:167`) · `SetVehicleLights` / `LightsRequestEvent` carry a DISCIPLINE only (`VehicleVerbs.cs:32-37`) · positional ambience sirens (`alarm.emergency`) | an emergency-beacon light kind and socket · a request that switches one light group · a siren flag · a per-vehicle siren sound · DIS flashing / siren bits · Unreal draws no vehicle lights |
| prior art, SUMO side | `FDP/ExtDeps/SumoSharp/src/Sim.Evac` — a panic-evacuation experiment in `HROT.sln` (an `Incident` point, radius-only fear; PANIC-EVAC.md) | referenced by no HROT runtime project |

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
  Att->>W: detonate (or ram, then detonate)
  W->>Civ: fright, wounds
  W->>W: a burst above its warhead's ignition threshold lights burnable rooms (IR-6)
  Civ->>Civ: drop flat, then freeze or flee away, later onlookers return
  Trg->>HQ: RaiseRequest publishes Police, Casevac x N, FireService (ReportInjection)
  HQ->>Pol: SecureScene, drives with beacon + siren
  HQ->>Amb: MedicalResponse, to the staging point first
  HQ->>Fire: Firefight (exists)
  Pol->>W: outer cordon area entity, SUMO edges inside closed (SUMO only)
  Pol->>Civ: warning spoken, the civilian hears it and disperses himself
  Pol->>HQ: scene secure (report)
  Amb->>Civ: search, triage, kneel, ask the casualty's owner to stabilise him
  Amb->>W: stretcher to the ambulance, drive to the hospital, free again
  Fire->>W: water on the burning rooms
```
*What the picture shows that prose hid: ONE dispatch HQ answers all three services through the request path the fire service already uses; every
cross-entity effect is a MESSAGE (a report to the HQ, a spoken warning a civilian hears, an interaction request to a casualty's Health owner) — no behaviour
writes another entity; and responders wait at a staging point until the police report the scene secure.*

```mermaid
classDiagram
  class SupportCommandBehavior { <<existing>> FireService() · Medical() NEW · Police() NEW · KindOf() + EmergencyService rule NEW }
  class EmergencyServiceDto { <<NEW TKB descriptor>> Service: Fire / Medical / Police }
  class SupportAsset { <<existing enum>> FireService=8 · Ambulance NEW · Police NEW }
  class RequestKind { <<existing enum>> Casevac=1 · FireService=8 · Police NEW }
  class Request { <<existing record>> Count NEW (appended) }
  class ReportInjection { <<existing>> Inject(report) — bridged across nodes }
  class RaiseRequestVerb { <<NEW trigger verb>> Kind · At · Count · To(@HQ) }
  class MedicalResponseBehavior { <<NEW>> staging · crew out · search · triage · Treat · stretcher · load · hospital }
  class TreatBehavior { <<NEW>> kneel · Gesture.Treating NEW · interaction request }
  class EntityInteractionRequest { <<existing message>> Stabilise kind NEW }
  class Stabilised { <<NEW unmanaged component, recorded, replicated>> Since }
  class BleedOutSystem { <<existing, Health owner>> applies Stabilise · skips a Stabilised man NEW }
  class SecureSceneBehavior { <<NEW>> staging · crew out · ring posts · cordon area · report secure }
  class HoldTheLineBehavior { <<existing>> Post + FaceAway params NEW · warns anyone entering the area NEW }
  class FormationTemplateManager { <<existing>> Ring NEW (static slots round an anchor) }
  class AreaEntity { <<existing>> EditablePolyline + AreaLink · AreaEntityContains }
  class CivilianHsm { <<existing>> DropFlat · Freeze · Flee NEW · hears a warning ⇒ Dispersing NEW }
  class CivilianReact { <<existing>> the same fear edges NEW }
  class SumoClosureSource { <<NEW, traffic node>> cordon area ⇒ SetClosedEdges (cars + walkers) }
  class AreaEffectSystem { <<existing>> a warhead with IgnitesAboveKg ⇒ BuildingFireEvent NEW }
  class VehicleLights { <<existing>> OnMask (per light group) · Siren NEW (appended) }
  class LightRuleSystem { <<existing>> beacon + siren while InTrafficPriority · siren off on arrival · group switch request NEW }
  SupportCommandBehavior ..> EmergencyServiceDto : classifies
  SupportCommandBehavior ..> RequestKind
  SupportCommandBehavior ..> SupportAsset
  RaiseRequestVerb ..> ReportInjection : publishes a Request report
  ReportInjection ..> Request
  SupportCommandBehavior ..> MedicalResponseBehavior : Casevac
  SupportCommandBehavior ..> SecureSceneBehavior : Police
  MedicalResponseBehavior ..> TreatBehavior
  TreatBehavior ..> EntityInteractionRequest : to the casualty's Health owner
  BleedOutSystem ..> Stabilised : writes (owner only)
  SecureSceneBehavior ..> FormationTemplateManager : ring slots
  SecureSceneBehavior ..> HoldTheLineBehavior : one man per post
  SecureSceneBehavior ..> AreaEntity : creates the cordon
  CivilianHsm ..> AreaEntity : onlookers stop outside
  SumoClosureSource ..> AreaEntity
  LightRuleSystem ..> VehicleLights
```
*What the picture shows: every NEW box hangs on an EXISTING one — the HQ and its classifier, the request record and its bridge, the interaction message, the
bleed-out owner, the area entity, the formation templates, both civilian behaviours, the burst system, the light rule. The only wholly new behaviours are the
two responders' plays and Treat.*

```mermaid
stateDiagram-v2
  [*] --> Routine
  Routine --> DropFlat : a blast within reach
  DropFlat --> Freeze : seeded share
  DropFlat --> Flee : the rest
  Freeze --> Flee : fear falls or time up
  Flee --> Shelter : clear of the source, a building away from the blast
  Flee --> Cower : no building
  Shelter --> Inside
  Cower --> Alarmed : fear below panic
  Alarmed --> Gather : calm, a hurt person near
  Gather --> Dispersing : hears a police warning, or reaches the cordon edge
  Routine --> Casualty : wounded
  DropFlat --> Casualty : wounded
```
*What the picture shows: the blast gets its OWN entry (drop flat) before today's Panic; Freeze is a branch of it; the onlookers who come back are where the
police meet the civilians. The shot path (Alarmed → Panic) is unchanged. ⚠ Both civilian behaviours (`Civilian`, `CivilianReact`) carry these edges — the
CE-2322 rail enforces it.*

```mermaid
graph TD
  BP[BrainPhase — per-entity parallel] --> Civ[Civilian HSM · CivilianReact]
  BP --> HQ[SupportCommandBehavior — dispatch HQ]
  BP --> Resp[MedicalResponse · SecureScene · Firefight]
  BP --> Trig[Trigger brains — RaiseRequest]
  Trig -->|SquadReportNotification| Bridge[BR-3 report bridge] --> HQ
  Resp -->|EntityInteractionRequest| HA[HealthApplication on the casualty's owner] --> BO[BleedOutSystem — sets Stabilised]
  DAM[SimHost DamageAssessmentModule — building record writer] --> AE[AreaEffectSystem burst ⇒ BuildingFireEvent]
  DAM --> SF[StructureFlame · FireSpread]
  Brain[vehicle's brain-group owner] --> LR[LightRuleSystem] --> T244[topic 244] --> GW[gateway DIS] --> UE[unreal-ig]
  TN[traffic node — where SUMO runs] --> SC[SumoClosureSource] --> SUMO[TrafficRuntime.SetClosedEdges]
```
*What the picture shows: who runs each piece and where. The medic never touches the casualty — his request goes to whichever node owns that casualty's
Health; the Trigger's call crosses nodes on the existing report bridge; the cordon closes only SUMO's net, on the node that runs SUMO, so our ambulances'
routes are never re-planned around their own scene.*

## 3. The parts — WHY each is shaped as it is *(the WHAT is in §2)*

1. **Civilians after a blast** — drop flat (seeded few seconds), a seeded share freezes, the rest run away until clear of the source, then shelter in a
   building AWAY from the blast and not burning. ⭐ WHY: today's 20 m then "nearest enterable building" can send a man into the bombed café. Wounded but
   mobile civilians walk to a casualty collection point when one is set (IR-14). New `GestureKind.PanicRun` (hands over the head) — the IG animates gestures
   from the replicated byte; stage E adds the animation.
2. **Medic** — `MedicalResponse`: drive with priority to the STAGING point, wait for "scene secure", crew out (the `Firefight` pattern), search the scene,
   triage (incapacitated first, nearest first, the walking wounded last, the dead skipped), run, kneel, `GestureKind.Treating`, and after a treatment time send
   a Stabilise interaction to the casualty's Health owner. Two medics stretcher the worst to the ambulance, `LoadCasualty`, drive to the hospital point, free
   again. Medics keep out of a burning building's danger radius. ⭐ WHY: parallel-safe (no cross-entity write), and "Stabilised" is I3's designed answer.
3. **Police cordon** — `SecureScene`: staging point, crew out, posts on a static RING round the scene (`FormationType.Ring`, anchored, radius authored), each
   `HoldTheLine` at his post facing out; the play creates an OUTER cordon AREA ENTITY with an access point for the responders (IR-13); policemen WARN anyone
   entering it (a spoken warning, as escalation already speaks); a civilian who hears it disperses himself. Then the police report "scene secure" to the HQ.
   ⭐ WHY: the user's *"a cordon is a formation"* — a STATIC ring needs none of CE-2124's movement edge cases, and its slots are the same `FormationSlot`s.
4. **Dispatch** — ONE HQ ("Emergency dispatch", a `SupportCommand`), assets classified by a TKB `EmergencyServiceDto` checked before `GroundUnit` (so a police
   unit is never taken by a Reinforce); `RaiseRequest` publishes a Request report through `ReportInjection`, with a COUNT, so "8 casualties" sends ambulances
   until the stretcher places cover them. ⭐ WHY: the existing answer loop and the existing cross-node report path; no second dispatcher.
5. **Beacons and sirens** — a NEW light kind `EmergencyBeacon` (blue / amber by type) with its own socket (`light_emergency`; `light_beacon` stays the aircraft
   anti-collision light); the bit already rides `OnMask` (per light group); a `Siren` flag appended to topic 244; the light request gains a per-group switch so
   a parked car keeps its beacon on. `LightRuleSystem` lights beacon + siren while driving with priority and turns the SIREN off on arrival. A per-vehicle
   siren sound. The DIS bits are checked against IEEE 1278.1 by backend (else a gateway extension field). unreal-ig renders the beacon and plays the siren.
6. **A burst lights fires** — extend `AreaEffectSystem`'s burst handling (no second burst-to-fire path beside napalm): a warhead whose TKB entry carries an
   ignition threshold, reaching a burnable room, publishes the ONE building-fire event; never in a replay. The car bomb's wreck burns (CE-4660).
7. **Types** — an ambulance (two stretcher places, a crew of medics, `EmergencyServiceDto Medical`, DIS civilian ambulance); the police car and fire engine
   get the descriptor too; the police car gets a traffic entry.
8. **SUMO** — the cordon closes SUMO's car AND walking edges inside it (a SUMO-only closure source on the traffic node), so later walkers route round.
9. **The explosive car ram** — compose `RamTarget` then `DetonateCharge` (a scenario first; a "detonate when stopped / on impact" param only if the
   composition cannot express it).

## 4. Decisions — leans for the user

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-1** | one dispatch HQ or one per service | ONE HQ, classified by a TKB `EmergencyServiceDto` | one per service — three copies of one answer loop |
| **IR-2** | how an ambulance is asked for | `Casevac` with an appended COUNT (one request for the scene) | one Casevac per casualty — one ambulance each; a new kind — two names for one request |
| **IR-3** | who raises the first call | a Trigger verb `RaiseRequest` (the "112 call"), published through `ReportInjection` | units only — nothing is there to see it before they arrive |
| **IR-4** | cordon shape — ⚠ supersedes CV-11 / FL-5 for a STATIC cordon only | a static Ring template round an authored point; the cordon itself is an AREA ENTITY (circle, or a polygon drawn with Edit Shape) | wait for CE-2124 — not started, and it is about moving formations |
| **IR-5** | how the cordon closes roads | a SUMO-only closure source (cars and walkers) on the traffic node; our vehicles' net untouched | `BridgeClosureSystem` — it re-plans every vehicle, the ambulances round their own scene |
| **IR-6** | which bursts ignite | a warhead with a TKB ignition threshold, reaching a burnable room | every burst — a grenade would set rooms alight; a new system — a second burst-to-fire path |
| **IR-7** | the request verb | `RaiseRequest { Kind, At, Count, To }` | `Order` the responders directly — skips the HQ's "first free asset" |
| **IR-8** | triage | incapacitated first, then wounded, nearest first; the dead skipped | START colour tags — no visible difference yet |
| **IR-9** | what treating changes | `Stabilised` via an interaction to the Health owner (bleed-out stops); health unchanged | heal — a medic at the scene does not cure; the medic writing it — breaks the parallel rule |
| **IR-10** | beacon and siren | a new `EmergencyBeacon` light kind + socket; a `Siren` flag appended to topic 244; a per-vehicle siren sound | reuse `AntiCollision` — red aircraft light; an ambience bed — does not move with the car |
| **IR-11** | freeze vs flee | authored per civilian type (default ~20 % freeze), seeded per entity | one fixed behaviour — reads as scripted |
| **IR-12** | the scene's terrain | a small town terrain with a square and a café — check `test-town` first, else make a small one | a big city — minimal data rule |
| **IR-13** | staging and access | responders wait at a staging point until the police report "scene secure"; the cordon has one access point for them | straight in — ignores the secondary-device practice |
| **IR-14** | walking wounded | they walk to a casualty collection point (an area) when one is set; medics treat there too | they flee like the unhurt — the medics never find them |
| **IR-15** | hospital | the ambulance drives to an authored hospital point, then is free again | it stays — one casualty each, the scene starves |
| **IR-16** | what is LATER, not now | triage tags, bystanders giving first aid, an incident command post, evacuating neighbouring buildings, police directing traffic | all now — the core chain first |

## 5. Scenarios — each with its expect rows *(R-4277; realism rows where a cue exists, R-3130; prefix `ir-`)*

⚠ Rows marked **(G)** need checks.json grammar that does not exist yet (DESIGN_Scenario_Regression §3 / §9 — no share-of-units-in-a-radius, no distance-change,
no "inside a building", no facing, no SUMO-edge state, no wire-bit row). Stage G adds them in the shared predicate model (R-4077) before the scenarios.

| scenario | what happens | expect rows |
|---|---|---|
| `ir-blast-civilians` | a vest goes off on a square | ≥ 60 % of the UNHURT civilians within 40 m are prone within 1 s **(G)** · a share stays crouched / prone and still at 5 s **(G)** · the rest are farther from the blast at 20 s than at 2 s **(G)** · **never** a civilian inside a building within 25 m of the blast **(G)** |
| `ir-blast-fire` | a car bomb beside a timber café | the café burns within 10 s · **never** the brick building beside it · the car's wreck burns |
| `ir-ram-then-blast` | a car rams a crowd, then detonates | people are hit by the car · then the blast · civilians react as above |
| `ir-medics-treat` | wounded on a square, an ambulance sent | the crew leaves the ambulance · each incapacitated casualty is Stabilised before any wounded one **(G — ordering)** · a medic crouched beside each treated man at the time · ≥ 1 casualty loaded · the ambulance reaches the hospital point · **never** a Stabilised man dies of bleed-out |
| `ir-police-cordon` | a police unit secures a point, onlookers gathering | ≥ N men at posts on the ring, facing out **(G — facing)** · **never** an unhurt civilian inside the cordon after 30 s · the SUMO edges inside are closed **(G)** · the ambulance passes in |
| `ir-dispatch` | a Trigger raises Police, Casevac × 4, FireService | the HQ answers each with a free asset of its kind · enough ambulances for 4 · a busy asset is never re-tasked **(G)** · each drives with beacon and siren · the siren off on arrival |
| `ir-beacon-wire` | a police car drives with priority, then parks with its beacon switched on | topic 244 carries the beacon group bit while driving and parked **(G)** |
| `ir-cafe-bomb` *(the showcase, last)* | the whole chain on one square | the rows above, in order, on one run |

## 6. Stages per lane

| stage | lane | parts | depends on |
|---|---|---|---|
| **G** | backend (the grammar owner) | the checks.json rows marked (G), in the shared predicate model | — |
| **A** | behaviors | civilians after a blast (§3.1) in BOTH behaviours; walking wounded to a collection point | — |
| **B** | backend | beacon + siren (§3.5) · ambulance type + `EmergencyServiceDto` on all three + police car traffic entry (§3.7) · burst ignition (§3.6) · the SUMO-only closure source (§3.8) | — |
| **C** | behaviors | dispatch (§3.4) incl. `RaiseRequest` and its Rules-gallery entry · medic (§3.2) incl. the Stabilise interaction · closes Water_Jets F-5 | B |
| **D** | behaviors | police cordon (§3.3) | A, B |
| **E** | unreal-ig | the beacon, the siren, the `Treating` and `PanicRun` gestures | B, C |
| **F** | behaviors | the ram-then-blast composition and the `ir-cafe-bomb` showcase; then a tutorial (ui / tutorial lanes, R-4439) | A–E, G |
| **H** | the lane closing each stage | `CAPABILITIES.md` + `capabilities.json` rows, a `smoke.json` canary, the Catalogue §3a correction; editor authoring of the dispatch HQ's assets checked (its roster, as any `SupportCommand` HQ) | each stage |

## 7. The independent review *(2026-12-28 — a fresh agent, adversarial, verified against code and corpus)*

| finding | resolution |
|---|---|
| ⛔ **B1** the medic wrote `Stabilised` on the casualty — a cross-entity write, and possibly the wrong node | ✅ an interaction request to the casualty's Health owner; `BleedOutSystem`'s owner writes it (§3.2, IR-9) |
| ⛔ **B2** `RaiseRequest` wrote the HQ's picture directly | ✅ it publishes a Request report through `ReportInjection` (bridged across nodes) (§3.4, IR-3) |
| ⛔ **B3** a closure in `BridgeClosureSystem` would re-plan the ambulances round their own scene | ✅ a SUMO-only closure source (IR-5) |
| **M1** `KeepOutArea` duplicated area entities; Edit Shape exists | ✅ the cordon is an area entity (IR-4) |
| **M2** `SetVehicleLights` carries a discipline only; `light_beacon` is the anti-collision light; `OnMask` already holds the bit | ✅ a new `EmergencyBeacon` kind + socket, a per-group switch request, only `Siren` appended (IR-10) |
| **M3** `KindOf` cannot tell an ambulance or a police unit | ✅ a TKB `EmergencyServiceDto`, checked before `GroundUnit` (IR-1) |
| **M4** one Casevac per man ⇒ one ambulance each | ✅ an appended Count (IR-2) |
| **M5** most expect rows need new grammar | ✅ marked (G), stage G added; once-rows turned into `never` rows where they meant "never" |
| **M6** `CivilianReact` carries the same fear edges (CE-2322 rail) | ✅ both behaviours (§2 state caption, stage A) |
| **M7** CV-11 / FL-5 ruled the cordon waits for CE-2124 | ✅ named as a known conflict; IR-4 asks the user to supersede it for a static cordon only |
| **M8** no warning to unarmed civilians; the policeman must not write the civilian | ✅ the policeman speaks a warning; the civilian hears it and disperses himself; `Dispersing` is already read by `CrowdSystem` (§1 corrected) |
| **M9** `Treating` and a panic gesture do not exist; stage E omitted them | ✅ both listed as NEW, animation in stage E |
| **M10** missing related designs | ✅ Road Blockage, Ambience, Scenario Regression added; reciprocal links in every neighbour |
| minor: a second burst-to-fire path; a TKB threshold | ✅ extend `AreaEffectSystem`; the threshold on the warhead (IR-6) |
| minor: the explosive car ram not composed | ✅ §3.9, `ir-ram-then-blast` |
| minor: later SUMO walkers enter the scene | ✅ the closure covers walking edges (§3.8) |
| minor: inventory omissions (TrafficIncident, ReportInjection, light_beacon, fire scenarios) | ✅ added to §1 |
| minor: stages omitted capabilities, smoke canary, §3a fix, F-5, HQ authoring | ✅ stage H, F-5 in stage C |
| minor: `ui-` prefix; casualties counted as prone; test-town unchecked; Sim.Evac is in the solution | ✅ prefix `ir-`; "unhurt" in the row; IR-12 checks test-town first; §1 corrected |
| realism gaps: secondary device, inner / outer cordon, staging, walking wounded, hospital, fire-crew distance, siren off on arrival, the wreck burning | ✅ in scope: IR-13, IR-14, IR-15, §3.2 danger radius, §3.5, §3.6 |
| realism gaps: triage tags, bystander first aid, command post, evacuating neighbours, police directing traffic, vehicle parking upwind | ⏳ IR-16 — later, after the core chain |
