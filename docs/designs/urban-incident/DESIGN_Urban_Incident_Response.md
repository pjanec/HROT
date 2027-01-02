<!--STATUS
state: LIVE
updated: 2026-12-29 (§20.4 S3 row 4, CE-13311) · 2026-12-29 (§20.1 S3 row 1, CE-13308) · 2026-12-28 (§19 the station = terrain building + linked station entity — IR-31 revised by the user; the HQ as a macro, scene commanders as roles, IR-39…IR-41) · 2026-12-28 (§18.4 doors are a gap to fix — IR-32 / IR-35 revised) · 2026-12-28 (§18 the second review: the incident on the dispatch HQ, stations as roster members, SUMO legs on the open side, the bay spike, marker entities) · 2026-12-28 (§17 station buildings from the catalogue, the garage bay, door kinds Single / Double / Garage) · 2026-12-28 (§16 stations and vehicles on demand — the drone stock generalised; SUMO priority legs) · 2026-12-28 (PART 2 the detailed design §8–§15 — user approved IR-1…IR-16 with notes; IR-4/14/15/16 partly superseded) · 2026-12-28 (revised after an independent review — §7 lists every finding and how it was resolved) · 2026-12-28 (first version — coordinator)
build-state: DESIGN — IR-1…IR-16 APPROVED by the user 2026-12-28 "with notes" (R-4452); Part 2's IR-17…IR-24 (§13) and §16's IR-25…IR-30 and §17's IR-31…IR-36 await the user; no tracker rows until approved
current-answer: ⭐ PART 2 — §8 the proven solution · §9 the scene plan (found automatically) · §10 hospitals · §11 coordination rules · §12 each role · §13 decisions IR-17…IR-24 · §14 scenarios · §15 stages · §16 stations and vehicles on demand (IR-25…IR-30) · §17 station buildings, the garage bay, door kinds (IR-31…IR-36) · ⭐ §18 the second review — its §18.1 and §18.2 OVERRIDE earlier sections where they differ · ⭐ §19 the station as a terrain building + station entity, the HQ macro, scene commanders; Part 1 §1–§5 stand except where Part 2 says SUPERSEDED; §6 stages are replaced by §15
stale-below: §16's TRIP sequence diagram (no RVP, priority both ways — SUPERSEDED by §16a, ship 2026-12-29, R-4456); §6 (stages — replaced by §15); §17's "the station's TYPE wears its building" (superseded by §19); everything §18.1 / §18.2 marks SUPERSEDED (§9 / §11 "on the police commander", §16's HQ-calls-StationLaunch and its no-RVP sequence, IR-28's priority home, Part 1's static Ring); IR-4's authored radius, IR-14's authored collection point, IR-15's authored hospital point and IR-16's "command post later" (superseded by Part 2)
known-rot: none
known-conflict: ① DESIGN_Operations_Behaviour_Catalogue.md §3a marks MED-2 (medic) ✅ — measured (§1) it only drags / carries, nothing treats; corrected when this is approved. ② DESIGN_Civilians_And_Crowd_Control.md CV-11 (§4) and FL-5 (§5j) rule "a proper cordon waits for CE-2124" — IR-4 asks the user to supersede that for a STATIC cordon only (CE-2124 still owns formation MOVEMENT)
related-designs:
  - ../city-life/DESIGN_Dispatch_Radio.md — VOICES the incident book's changes on the radio (called, sent, arrived, clear); owns nothing here
  - ../city-life/DESIGN_Taxi_Service.md — OWNS the taxi service; it reuses this design's stations, launch, HQ lookup and the patrol's cruising legs (a fare is not an incident)
  - ../city-life/DESIGN_City_Director.md — needs an incident that CLOSES and an HQ that holds several (its CD-0): today one per run (§21.5)
  - ../vehicle-tactics/DESIGN_Vehicle_Collisions.md — §7 OWNS a vehicle against a vehicle, and the 425 m jump (CE-18118)
  - ../city-life/DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches)
  - ../../DESIGN_Add_Entity_Picker.md §2l — OWNS how the editor places a station (building + station entity, one undo step) and a population area (CE-13305, ui)
  - ../../DESIGN_Scenario_Macros.md — §19.3: the emergency-services macro (LC-1), the incident injects (LC-2) and the incident-response evaluation (LC-5)
  - ../city-life/PLAN_Living_City.md — OWNS the staged build plan (S0…S6) of the Living City programme this design is part of
  - ../city-life/DESIGN_City_Pattern_Of_Life.md — the living city around an incident: witnesses who call it in (PL-8), patrols, onlookers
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
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS the STOCK and the on-demand group (§14.10, DW-27…DW-29, R-4424) the stations generalise (§16)
  - ../naval/DESIGN_Water_And_Boats.md — OWNS boats created per wave with their squads aboard (§10 NV-15, A3) — the one-request vehicle-with-crew precedent
  - ../../DESIGN_Building_Interiors.md — OWNS building templates, doors and the vehicle layer's door rule (§3a, §3g, §3j N2, §5c); §17 adds door kinds and station templates
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS vehicles on a framed building's floor, drive-on / drive-off and doors bound to openings (§3b, §5g, §5n) the station bay reuses
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS framed buildings; TR-1 is the static entity wearing a template that a station follows
  - ../naval/DESIGN_Shipboard_Aviation.md — OWNS a helicopter landing on a framed deck (nv-carrier-heli-land); the rooftop helipad follows it
  - ../air-attack/DESIGN_Airfields_And_Runways.md — OWNS ReturnToBase and its framed homes; the helicopters' return follows it
  - ../../DESIGN_Macro_Authoring_Editor.md — OWNS macros and Add Entity ▸ Macros (MA-7); §19's emergency-services macro is one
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

---

# PART 2 — the detailed design *(2026-12-28; 🔒 user approved IR-1…IR-16 "with notes", and asked for this before any further step)*

> 🔒 **User, `2026-12-28`, verbatim:** *"how do we mark where a hospital - a special named/tagged waypoint entity? who defines the shape of a cordon and what
> roads to block - i do not want this scripted, incident can happen anywhere. how to autmatically find and mark collection point? how we will find the spot where
> police cars and ambulance and firetruck stop to be close but not going over any wounded lying civilians? what the behavior of the firefighters and mediscs and
> policemen will look like - needs more detailed design before any further steps. For realism we might need to add some police/journalist and tv station
> helisocpters surveying the area, and medic helicopter taking most serious cases to hospital (with helipad on the roof) and some behavior to carry the wounded
> to helicopters and ambulances. and how to coordinate police and firefighters and ambulance - there needs to be some logic, not a trivial automation case"*

⛔ **SUPERSEDED by Part 2** (the user: *"i do not want this scripted, incident can happen anywhere"*): IR-4's AUTHORED ring radius, IR-14's AUTHORED collection
point, IR-15's AUTHORED hospital point, and IR-16's "incident command post later". Each is replaced below by a rule that FINDS the place from the incident
point and the ground around it. Everything else in Part 1 stands.

## 8. The proven solution, and what we take from it *(CLAUDE.md "start from the proven solution")*

The problem class is a **multi-agency major incident**. Real services solve it with one doctrine family: the US **Incident Command System**, the UK **JESIP**
(joint working) and **MIMMS** (major-incident medical management). We take their SHAPE because each piece removes a failure the trivial automation has.

| doctrine piece | what it is | ⭐ we… | why (the failure it removes here) |
|---|---|---|---|
| **METHANE** | the first officer's report: Major incident? · Exact location · Type · Hazards · Access · Number of casualties · Emergency services there / needed | ✅ adopt, as a new report kind | the dispatch needs ONE structured picture to size the response; our `CommandPicture` reports are exactly this shape |
| **one commander per service, co-located** (police overall + scene safety; fire = hazards and rescue from danger; ambulance = casualty care and transport) | three commanders who agree, not one boss | ✅ adopt | no single rule can be "the" priority: who may enter, who goes first and what to send depends on the service — three owners, explicit rules between them (§11) |
| **cordons** — inner (hazard; responders only) and outer (public kept out) | two rings | ✅ adopt | onlookers and press stay out; responders work inside |
| **RVP and marshalling** (rendezvous point outside the outer cordon; vehicles wait there and are called forward) | a staging place | ✅ adopt (it is IR-13's staging point) | the secondary-device risk; vehicles not jamming the scene |
| **casualty clearing station (CCS)** + **ambulance loading point** + **one-way ambulance circuit** | where the wounded are brought, sorted and loaded | ✅ adopt | medics work in one place; ambulances never block each other |
| **helicopter landing site (HLS)** | an open, cleared spot near the scene | ✅ adopt | the air ambulance |
| **triage sieve, then sort** — P1 immediate · P2 urgent · P3 delayed · dead | priorities | ✅ adapt: sieve at the casualty, sort at the CCS, from our injury states (incapacitated → P1, wounded and immobile → P2, walking wounded → P3) | there is no pulse or breathing model — our states map to the priorities, nothing finer |
| gold / silver / bronze (strategic / tactical / operational) | command levels | ⛔ reject the strategic level | nothing above the scene acts in a training run; the dispatch HQ is the only off-scene level |
| a written JESIP joint decision model | a decision procedure | ⛔ reject as a procedure | its result is the rule set in §11, written as code like every HQ rule here |

## 9. The scene plan — every place found automatically from the incident point

**Who computes it:** the **police on-scene commander** (the first police unit to arrive), once, from the METHANE picture; the **dispatch HQ** computes only the
RVP before anyone arrives, from the reported location (the same query). Recomputed only when a hazard changes (fire spreads, a new device reported).

```mermaid
classDiagram
  class ScenePlan { <<NEW unmanaged component on the police commander, replicated, recorded>> Incident WorldPoint · HazardRadius · InnerRadius · OuterRadius · Rvp · Ccs · LoadingPoint · Hls · Access WorldPoint · Exit WorldPoint · Posts FixedArray~WorldPoint,16~ · Version }
  class ScenePlanner { <<NEW, pure, on the police commander>> plans from METHANE + SOP + the queries }
  class EqsTemplates { <<existing registry>> FindRendezvous NEW · FindVehicleStand NEW · FindCasualtyClearingStation NEW · FindLandingZone (existing + people test NEW) · FindHoseStand (existing) · FindEngineStand NEW }
  class RoadPointsGenerator { <<NEW EQS generator>> points on road segments in a radius (RoadNetworkBlob grid) }
  class RoadCrossings { <<NEW, pure>> segments crossing a circle (RoadSegment curve x circle) }
  class PeopleClearTest { <<NEW EQS test>> no person, standing or lying, within r — SpotClearTest's people half for any point }
  class OffLaneTest { <<NEW EQS test>> not within w of the access-to-CCS lane }
  class HazardTest { <<NEW EQS test>> outside the hazard radius and every fire (fire is already filtered, CE-4870) }
  class CoveragePosts { <<existing>> posts whose views cover the gaps }
  class SecondaryStandOff { <<NEW SOP params on the police TKB>> standoff by device: person-borne · vehicle-borne · unknown }
  ScenePlanner ..> RoadCrossings : outer-cordon posts on every road crossing
  ScenePlanner ..> CoveragePosts : fill the gaps between buildings
  ScenePlanner ..> EqsTemplates
  EqsTemplates ..> RoadPointsGenerator
  EqsTemplates ..> PeopleClearTest
  EqsTemplates ..> OffLaneTest
  EqsTemplates ..> HazardTest
  ScenePlanner ..> SecondaryStandOff
  ScenePlanner ..> ScenePlan : writes its OWN entity
```
*What the picture shows: the scene plan is ONE component on ONE entity (the police commander's) — every responder READS it (a declared stable read, written
rarely by its owner's own brain); every place in it comes from an EQS template, so the AI node never computes geometry itself (R-2037).*

| place | the rule that finds it (an EQS template = generator → filters → scores) |
|---|---|
| **hazard radius** | the charge's size (the warhead's TKB entry) for the blast; the secondary-device standoff from the police SOP (person-borne / vehicle-borne / unknown — authored per police type, never per scenario); every burning building's fire + margin |
| **inner cordon** | the hazard radius, grown to include every casualty seen + a margin |
| **outer cordon** | the inner + an SOP margin; its **posts** = one on every road segment crossing the circle (`RoadCrossings`), then `CoveragePosts` fills the gaps between buildings until every approach is watched (police strength permitting — §11 rule P2) |
| **RVP** | `FindRendezvous`: road points outside the outer cordon, on the side the responders come from (scored toward the dispatch HQ / the nearest station), upwind of smoke, room for vehicles (`HullFitsTest`) |
| **access / exit** | the outer-cordon crossing nearest the RVP = access; the next crossing round the ring = exit (the one-way ambulance circuit); one crossing only ⇒ the same, in and out |
| **CCS** | `FindCasualtyClearingStation`: open ground (`OpenGroundTest`) inside the outer cordon and outside the hazard, a road point within 30 m (`RoadPointsGenerator`), `PeopleClearTest` (not on casualties), scored near the casualties' centre, upwind |
| **loading point** | the road point next to the CCS |
| **HLS** | `FindLandingZone` + `PeopleClearTest` (closes CE-7016's "no people check"), within 1 km, outside the outer cordon if possible |
| **vehicle stands** | `FindVehicleStand(role)`: road points inside the outer cordon, outside the hazard, `HullFitsTest`, `PeopleClearTest` (⭐ never over a lying man), `OffLaneTest` (never blocking access → CCS → exit); scored by role — fire engine: `FindEngineStand` adds `StreamLandsInsideTest` with the MONITOR's reach (the hose test already exists); ambulance: nearest the loading point; police car: AT its cordon crossing, across the road (it IS the roadblock) |

⭐ The incident can happen anywhere because no row above names a place — each needs only the incident point, the road net, the buildings, the people and the
fires, all of which every terrain has. ⚠ A road net with no crossing of the outer circle (a pedestrian zone) ⇒ posts from `CoveragePosts` alone.

### 9.1 S4 — the queries, built ahead of the planner *(backend, `2026-12-29`; CE-13321 / CE-13322; build-state: BUILT (R-4456) `2026-12-29`; PLAN_Living_City §9 SP-1…SP-6)*

```mermaid
classDiagram
  class EqsSensor { <<existing>> SearchRadius (= outer ring) · ContextSlot0 asker · ContextSlot1 / ContextPoint1 scene (or the burning room) · ContextSlot2 preferred place · KeepOutRadius NEW float (the hazard) }
  class EqsContextPoints { <<existing, Spatial/Eqs/EqsContextPoints.cs>> reused as the access → CCS → exit LANE }
  class RoadCrossingsGenerator { <<existing, Spatial/Eqs/RoadCrossings.cs>> posts, unchanged }
  class OpenGroundTest { <<existing, OpenGroundTest.cs>> ClearMetres set 5 for the CCS }
  class SpotClearTest { <<existing, Runways.cs>> body loop moves to BodiesNear }
  class BodiesNear { <<NEW shared static>> grid bodies within r; peopleOnly = People.IsPersonBody (Behavior/People.cs) }
  class PeopleClearTest { <<NEW EQS test>> no person, standing or lying, within r (or half the asker's hull + 1) }
  class RoadWalk { <<NEW shared static>> sample road segments every N m (RoadNetworkHolder lease) }
  class RoadPointsGenerator { <<NEW generator>> points every 10 m in a band round the scene; optionally only where the asker's hull fits ALONG the road }
  class VehicleFootprint { <<existing, VehicleFootprint.cs>> FitsArriving: the one hull check, also HullFitsTest's }
  class RoadNearTest { <<NEW EQS test>> a road within m }
  class OffLaneTest { <<NEW EQS test>> not within 4 m of the lane polyline }
  class HazardTest { <<NEW EQS test>> outside KeepOutRadius of the scene and 15 m clear of every fire }
  class FireZones { <<existing, Combat/FireZones.cs>> Collect / Inside }
  class UpwindScoreTest { <<NEW EQS score>> the side the wind comes FROM; no wind = 0 }
  class NearCasualtiesScoreTest { <<NEW EQS score>> near the centre of the people down inside the ring }
  class WeatherField { <<existing>> WindAt }
  class DotProductTest { <<existing>> toward the preferred place (slot 2) from the scene }
  class DistanceScoreTest { <<existing>> gains ScaleMetres (an absolute falloff) }
  class StreamLandsInsideTest { <<existing, HoseStand.cs>> the roof monitor's speed and height }
  class SecondaryStandOffDto { <<NEW TKB descriptor on police types>> person-borne 100 · vehicle-borne 200 · unknown 400 · fire margin 15 }
  class SceneHazard { <<NEW pure>> RadiusM(charge warhead, device kind, standoff) = max(blast, standoff) — the planner's, S4 }

  SpotClearTest ..> BodiesNear
  PeopleClearTest ..> BodiesNear
  RoadPointsGenerator ..> RoadWalk
  RoadNearTest ..> RoadWalk
  RoadPointsGenerator ..> VehicleFootprint
  HazardTest ..> FireZones
  HazardTest ..> EqsSensor
  OffLaneTest ..> EqsContextPoints
  UpwindScoreTest ..> WeatherField
  SceneHazard ..> SecondaryStandOffDto
```
*What the picture shows: every filter that already exists stays the one copy — the new pieces call it (the body loop, the hull check, the fire circles); only the
road walk, the lane, the hazard ring and two scores are new code.*

```mermaid
sequenceDiagram
  participant P as planner (S4, or the verify probe)
  participant S as EqsSensor carrier (slot0 asker · point1 scene · slot2 preferred · KeepOut · lane points)
  participant E as EqsSolverSystem (SimHost)
  P->>S: template id + context
  E->>E: generate (road points / donut)
  E->>E: filter (hazard+fire · people · lane · open ground · road near · stream lands)
  E->>E: score (toward slot 2 · upwind · near casualties / the fire)
  E-->>P: ranked points (the planner turns them into marker entities, IR-37)
```

| template | radius / context | generator | filters | scores |
|---|---|---|---|---|
| `FindRendezvous` | R = outer ring · slot 2 = the responders' station | road points in [R+50, R+200], hull × 3 vehicles | hazard | toward slot 2 · upwind · near the ring |
| `FindCasualtyClearingStation` | R = outer ring · KeepOut = hazard | donut inside R | open ground 5 m · hazard + fire · people · road ≤ 30 m | near casualties · upwind |
| `FindVehicleStand(role)` | R = outer ring · KeepOut · slot 2 = the role's place (loading point; the crossing for a police car) · lane points | road points inside R, hull fits along the road | hazard + fire · people (hull-sized) · off lane | near slot 2 |
| `FindEngineStand` | point 1 = the burning room · R = the monitor's reach · KeepOut | road points inside R, hull fits | as a vehicle stand, plus the monitor's stream lands inside the room | near the fire |
| `FindLandingZone` (existing) | unchanged | unchanged | + people (25 m, the open-ground radius) | unchanged |

⭐ Why a second radius on the sensor: the CCS and the stands need the outer ring (the generator) AND the hazard (the filter); §18.2 M1's "one radius" cannot
carry both. `KeepOutRadius` is replicated with the sensor (`EqsDdsTopics`). The role of a vehicle stand is WHICH PLACE is in slot 2 — one template, not three.

**As built** *(where it differs from the diagrams above, this wins)*:
- ⛔ SUPERSEDED premise "the road graph is there for the solver": the solver's background snapshot did NOT carry `RoadNetworkHolder`, so every road query —
  aero's `FindRoadCrossings` (CE-13319) included — answered NOTHING on a live node. Fixed in ONE place: `EntityRepository.SyncFrom` borrows it (read under a lease), CE-3927.
- the road generator judges the hull itself (`HullLengths`, `VehicleFootprint.FitsArriving` ALONG the road — the direction only the generator knows), so `HullFitsTest`
  is not in these templates; the hull check is still the one function.
- `FindRendezvous`'s "near the ring" score is `DistanceScoreTest { ScaleMetres = 500 }`; `FindLandingZone`'s people radius is 25 m (the open-ground radius), not 3 m.
- `SecondaryStandOffDto` sits on the police station, the police car and the cruiser (no police officer type exists, §19.1); `SceneHazard.RadiusM` is the planner's to call.
- ⚠ `FindEngineStand` is built as specified (15 m clear of every fire, plus the fire spot's radius) and on living-town it answers NOTHING: a burning room's spot is
  ~7 m, so the engine must stand ≥ 22 m off, while the monitor's flat arc (32 m/s) enters a ground-floor window only from closer. Open: [DECISIONS_Backend](../../blueprints/batches/DECISIONS_Backend.md).
- proof: `scenarios/tests/ir-scene-queries` — `checks.json`'s new `ask` do-row puts each query's answers on named markers (what the planner will do, IR-37); rails
  `SceneQueryTests`; goldens in `EqsFlatTerrainGoldenTests`.

## 10. Hospitals and helipads

| ⭐ lean | why |
|---|---|
| a **hospital is a TKB type with a `HospitalDto`** (beds by priority, has a helipad, the helipad's point relative to the building) — placed as an entity on the map, ⭐ found at runtime by type (the `ItemSources.At` precedent), never by a scenario key | "anywhere": the ambulance commander picks the nearest hospital WITH CAPACITY for that priority, by road time; P1 by air to one with a helipad |
| ⭐ **one generic finder**: `NearestWithDescriptor<T>(world, from, filter)` — replaces the ad-hoc "nearest X" loops for new code (the existing `NearestBridge`, `NearestForces` stay until touched) | the review's finding: there is no runtime "nearest of kind" search; one helper, not a fourth loop |
| **OSM import later**: `amenity=hospital` and `aeroway=helipad` become hospital entities with helipads at import (terrain lane) | a real town gets its real hospitals; today the use of a building is dropped at import |
| **the rooftop helipad** = a `Ground` route stop on the roof's surface; a rail proves a helicopter lands on a roof (the motion model supports it by construction, no test shows it) | the user's "helipad on the roof" |
| **admission**: a casualty unloaded at a hospital is admitted (leaves the scene, counted per priority, a bed taken) | the debrief counts lives saved; the next ambulance sees the beds left |


### 10.1 S1 — a helicopter lands on a roof *(backend, `2026-12-29`; CE-13299; build-state: BUILT — R-4453, PLAN_Living_City §6.5 D-23)*

⭐ Measured first (D-23): the rotorcraft's landing, resting and take-off paths already ask `MotionFrame.Surface(x, y, zHint)` (`IMotionModel.cs:42`, CE-14004)
— the highest surface at or below the hint, a roof slab included (`TerrainBuildingExpander.cs:194-205` makes the roof walkable) — while cruise keeps
`Ground`. ⇒ nothing new in the motion model; S1 adds the PAD convention and the rail no one had.

```mermaid
sequenceDiagram
  participant P as mission plan (Ground stop at @hospital-pad)
  participant R as RotorcraftModel
  participant W as TerrainWorldQuery.SurfaceZ
  P->>R: next stop is Ground, a Point marker on the flat roof
  R->>W: Surface(pad x, y, z hint = the marker's z)
  W-->>R: the roof slab's height
  R->>R: descends at LandingMps, TouchDown, Landed on the roof
  P->>R: next stop (in the air)
  R->>W: Surface(here) — climbs from the roof, not from the street
```
*What the picture shows: the roof is reached by the same Ground stop as any field; the one thing that must be right is the pad marker's height, which is
the hint that picks the roof over the street below.*

| | rule |
|---|---|
| the pad | a Point marker (8816) on a flat roof ≥ 15 × 15 m, its z on the roof (the template's roof height); a station's `StationDto.Pad` names the same point |
| proof | a rail: a helicopter with a Ground stop at a roof pad ends within 0.5 m of the roof's height, `Landed`, then lifts off to its next point · `lc-roof-landing` on `living-town` |
| ⚠ if the rail is red | the premise is false ⇒ DECISIONS_Backend.md, row skipped (R-106) — never patched by a special case in the motion model |

⭐ **As-built (`2026-12-29`):** the premise held — no motion-model change. Rail `RotorcraftModelTests.CE13299_AHelicopterLandsOnAFlatRoof_AndLiftsOffAgain`
(a 20 × 20 m roof 8 m up: a Ground + Unload stop on it, down on its gear at roof + 1.75 m, released, climbs and flies on). Red with `RestOn` asking the bare
terrain (it lands in the street). `lc-roof-landing` is built with the other S1 scenarios.

## 11. Coordination — the rules between the three services

```mermaid
stateDiagram-v2
  [*] --> Called
  Called --> Dispatched : dispatch sizes the first response from the call
  Dispatched --> Assessing : first police on scene sends METHANE
  Assessing --> Securing : police commander plans the scene (section 9)
  Securing --> Working : outer cordon up and the standoff time passed, or a sweep found nothing
  Working --> Evacuating : every casualty triaged
  Evacuating --> Clear : no casualty left on scene, fire under control
  Clear --> [*]
```
*What the picture shows: the incident's state is ONE machine on the police commander, advanced by REPORTS (METHANE, "cordon up", "triage done", "fire under
control") — every service reads it; nothing in it is scenario-timed.*

| # | rule | owner | ⭐ why it is not trivial |
|---|---|---|---|
| **C1** | nobody but police enters the inner cordon before **Working** — vehicles hold at the RVP | police | the secondary device: real services stage, they do not drive in |
| **C2** | **except** a life-risk rescue: the fire commander may send a crew into a BURNING building with casualties inside before Working | fire | the one exception every doctrine makes — saving life outweighs the standoff, and only fire may judge a fire |
| **C3** | medics work only outside every fire's danger radius; a casualty inside one is carried OUT to the CCS by firefighters (or police) | fire → ambulance | who enters a hazard is decided by the service that owns it |
| **C4** | triage drives transport: P1 first, by ambulance, or by **air** when the nearest suitable hospital's road time > an SOP threshold or P1s outnumber the ambulances; P2 next; P3 walk to the CCS; the dead stay for police | ambulance | the scarce resource (stretcher places, the helicopter) goes to the worst first |
| **C5** | the ambulance commander asks the dispatch for more when (P1 + P2) > the stretcher places on scene and on the way; asks for the air ambulance by C4 | ambulance → dispatch | the response grows with what is found, not with what was guessed at the call |
| **C6** | police order: posts on the outer cordon first (stop more people coming), then SUMO diversion, then the inner cordon; spare officers help the walking wounded to the CCS | police | the doctrine's order, and what makes the scene not refill with onlookers |
| **C7** | fire order: rescue (C2) → water on the room nearest a casualty or a spread path → the rest | fire | fire spreads toward people; water where it saves most |
| **C8** | every vehicle parks only on its `FindVehicleStand` spot; ambulances follow access → loading point → exit | all | the stand rules of §9 make this checkable |

⭐ **How the rules are written:** as the existing HQ rules are — C# ordering in each commander's tick over its picture (`CommandPictureOps` guards; the
air-defence-first rule `SupportCommandBehavior.cs:121-131` is the precedent), with every number an SOP param on the service's TKB type (standoffs, thresholds,
margins) — ⛔ never a scenario value. The three commanders share ONE `IncidentPicture` (a new unmanaged component beside `CommandPicture`, which holds only 6
subordinates and 4 requests — too few for a scene) on the police commander, fed by the same report path (`ReportInjection` / the BR-3 bridge).

```mermaid
sequenceDiagram
  participant D as dispatch HQ
  participant PC as police commander
  participant FC as fire commander
  participant AC as ambulance commander
  participant H as hospital
  D->>PC: police to the incident (RVP from FindRendezvous)
  PC->>D: METHANE (casualties, hazards, access)
  D->>FC: fire engines to the RVP
  D->>AC: ambulances to the RVP
  PC->>PC: scene plan (cordons, CCS, HLS, stands)
  FC->>PC: life-risk rescue in the burning cafe (C2)
  PC->>FC: Working
  PC->>AC: Working
  AC->>AC: triage census P1, P2, P3
  AC->>D: more ambulances, air ambulance (C5)
  AC->>H: P1 by air to the helipad, P2 by road
  FC->>PC: fire under control
  AC->>PC: no casualty left
  PC->>D: scene clear, stand down
```
*What the picture shows: each arrow is a REPORT or a REQUEST on the existing path; the commanders agree through one picture, and the dispatch only ever answers
requests — exactly the shape the HQ already has.*

## 12. What each role does — step by step, and what you SEE

| role | steps | seen on screen (stance · gesture · lights) |
|---|---|---|
| **police patrol, first on scene** | drive with beacon + siren → stop at the RVP-side cordon crossing, car across the road → METHANE → become the police commander (plans §9) → take the first post; later officers take the next posts in C6 order | siren off on arrival, beacon on · `Warning` / `Waving` at anyone approaching · standing, facing out |
| **police on the cordon** | walk to his post (§9) → `HoldTheLine` at it, facing out → warn anyone entering (spoken; the civilian disperses himself) → spare: guide walking wounded to the CCS | standing · `Warning` · hand signals |
| **police commander** | plan, advance the incident machine on reports, request more police from dispatch when posts exceed officers | by his car at the access point |
| **fire engine** | to the RVP → called in → to its `FindEngineStand` spot (monitor reach, never over people) → crew out → monitor on the room C7 picks | beacon on · the water arc |
| **firefighter** | `Extinguish` (exists, finds his own hose stand) · on C2 / C3: go in, `CarryCasualty` the casualty out to the CCS edge | crouched in smoke near fire (⏳) · carrying |
| **fire commander** | rescue first (C2), then C7; reports "fire under control" | by the engine |
| **ambulance** | to the RVP → called in → to the loading point by the access lane → crew out → when loaded, to the chosen hospital (C4), then back to the RVP, free | beacon on, siren only while driving to hospital with a P1 |
| **paramedic — triage (sieve)** | walk the scene in a sweep, nearest first: walking wounded → told to go to the CCS (spoken); immobile → kneel, `Treating` for the sieve time, Stabilise if incapacitated (P1), tag the priority; dead → skip | kneeling · `Treating` (NEW) · ⏳ a coloured tag later (IR-16) |
| **paramedic — move** | two medics stretcher a P1 / P2 to the CCS (`CarryMode.Stretcher`, first AI use) or firefighters carry from danger (C3) | the stretcher carry (drawn, CE-1104) |
| **paramedic — CCS (sort)** | re-check each casualty, treat, load into the ambulance at the loading point (P1 first, C4) or carry to the HLS for the air ambulance | kneeling · `Treating` · carrying |
| **ambulance commander** | census, C4 / C5 decisions, hospital choice | at the CCS |
| **air ambulance** | requested (C5) → flies to the HLS → lands → the stretcher team carries the P1 to it (`LoadCasualty`) → flies to the hospital's helipad (rooftop `Ground` stop) → unloads (admission) → free | rotor; landing light on near the ground (light rule) |
| **police helicopter** | requested by the police commander → **watch orbit** over the scene (the drone-recon orbit, generalised to rotorcraft — ONE orbit implementation, IR-21) → searchlight on the scene at night | searchlight |
| **news helicopter, news crew** | arrive after a delay (authored per news type, not per scenario), orbit OUTSIDE the police's airspace radius and higher; a news van parks at the outer cordon, its crew film (the civilian `Watch` + film exists) | camera held |
| **civilians** | Part 1 §3.1 — drop flat, freeze or flee, onlookers return and are kept out; walking wounded walk to the CCS when told | prone · crouched · `PanicRun` (NEW) |

## 13. New decisions — leans for the user

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-17** | who plans the scene | the first police unit becomes the police commander and plans it from the METHANE picture; the dispatch plans only the RVP | the dispatch plans everything — it cannot see the scene |
| **IR-18** | cordon shape and roads | computed: inner from the hazards and casualties, outer = inner + SOP margin, posts on every road crossing + `CoveragePosts` for gaps; SUMO closure inside the outer | authored — the user: "incident can happen anywhere" |
| **IR-19** | hospitals | a TKB type with `HospitalDto`, placed on the map; found by type and capacity; OSM `amenity=hospital` / `aeroway=helipad` later make them at import | a keyed waypoint — a scenario fact, not a place |
| **IR-20** | the shared picture | a new unmanaged `IncidentPicture` beside `CommandPicture`, fed by the report path | widen `CommandPicture` — 6 / 4 slots are sized for squads, every command would pay |
| **IR-21** | helicopter orbit | generalise `DroneRecon`'s orbit into one watch-orbit for any aircraft; police and news use it with different radius / height / standoff | a second orbit behaviour — duplicate (CLAUDE.md "shared, never duplicated") |
| **IR-22** | new types | police helicopter, news helicopter, air ambulance (helicopter with stretcher places), news van; unreal-ig models | reuse military types — wrong look and DIS |
| **IR-23** | how much the rules are SOP-tunable | every threshold and distance in §9 / §11 is an SOP param on the service's TKB type | constants — one town's practice for every town |
| **IR-24** | the incident's state | one machine on the police commander, advanced only by reports | scenario phases — scripted |

## 14. Scenarios added *(prefix `ir-`; rows marked (G) need stage G's grammar)*

| scenario | what happens | expect rows |
|---|---|---|
| `ir-scene-plan` | a blast in an unscripted spot of the small town | the cordon posts stand on every road crossing of the outer circle **(G)** · **never** a responder vehicle inside the hazard · the CCS is outside the hazard and within 30 m of a road |
| `ir-no-run-over` | casualties lying on the road near the scene, vehicles arrive | **never** a vehicle within 2 m of a lying man **(G)** · every vehicle stops on a stand |
| `ir-staging` | responders arrive before the standoff time | every vehicle waits at the RVP until Working · a fire crew enters a burning building with a casualty before Working (C2) |
| `ir-triage-transport` | 2 P1, 3 P2, 4 P3, one ambulance | the P1s leave first · a second ambulance is requested · the walking wounded reach the CCS |
| `ir-air-ambulance` | a P1 far from a hospital | the air ambulance lands at the HLS · the P1 is carried to it · it lands on the hospital roof · the casualty is admitted |
| `ir-helicopters` | the police and a news helicopter arrive | the police orbits over the scene · the news one stays outside the police radius **(G)** |

## 15. Stages — revised

| stage | lane | parts | depends on |
|---|---|---|---|
| **G** | backend | the (G) grammar | — |
| **A** | behaviors | civilians after a blast (Part 1 §3.1) | — |
| **B** | backend | beacon + siren · the new types (ambulance, police / news / medical helicopters, news van, `EmergencyServiceDto`, `HospitalDto`) · burst ignition · the SUMO-only closure · the EQS pieces of §9 (`RoadPointsGenerator`, `RoadCrossings`, `PeopleClearTest`, `OffLaneTest`, `HazardTest`, the templates) · `NearestWithDescriptor` · the rooftop-landing rail | — |
| **C** | behaviors | dispatch + `RaiseRequest` · METHANE + `IncidentPicture` + the incident machine · the scene planner (§9) | B |
| **D** | behaviors | police roles + cordon (§12) | A, C |
| **E** | behaviors | ambulance + paramedic roles, triage, stretcher, hospitals, air ambulance (§12) | C |
| **F** | behaviors | fire roles with C2 / C3 / C7, `FindEngineStand` | C |
| **H** | behaviors | the watch orbit; police and news helicopters | B |
| **I** | unreal-ig | beacon, siren, `Treating` / `PanicRun` gestures, the new vehicle and helicopter models | B |
| **J** | terrain | OSM hospitals and helipads at import | B |
| **K** | behaviors, then ui / tutorial | `ir-cafe-bomb` showcase; a tutorial | all |

## 16. Stations and vehicles on demand — like the drone stock *(2026-12-28, user's model; measured against what is built)*

> 🔒 **User, `2026-12-28`, verbatim:** *"the ambulances and police cars and firetrucks might be treated as a resource something like a drones, that is created on
> demand near the hospital, while the police cars they would either exist already, patrolling the streets, which might be a new behavior we could create - sumo
> vehicle whose target places are calculated by city patrol behavior, and the fire truck is something that might be created on demand on firefighter station …
> Each such a building will define how many of these vehicles are available, the same way as we define how many drones are available on a drone station. The
> police helicopter might need to be parked close to the police station or maybe on its roof. Or created somewhere randomly … the medical helicopter … creating
> it on the heliport of the hospital makes most sense to me … Firetruck and ambulances might need to be as sumo priority vehicles when coming to the incident
> place … removed from sumo to our vehicle, and back to priority sumo vehicle on the way back to hospital."* · *"Always go over the designs and check previous
> art. A lot of stuff have been done already."*

⛔ **SUPERSEDES Part 1's "the HQ sends its first free PRE-PLACED asset" for the emergency services** (IR-1 stands: one dispatch HQ — but its assets are STATIONS
and patrolling police cars, not authored vehicles).

**Prior art — every piece below already exists:**

| piece | ✅ built (where) | design basis |
|---|---|---|
| a STOCK on a type, "any TKB type ⇒ count", live and recorded | `DroneStockDto` / `DroneStock` (`FDP/Toolkits/Fdp.Toolkits/Motion/DroneStock.cs:16-71`); drone post, ships and the Type 209 carry it (`NedTkbCatalog.cs:2609, 3133, 3648`) | Drone War §14.10 DW-27 (R-4424) |
| a request CREATES a group + its items at the holder | `DroneStrikeGroups.Request` → `TryTake` → `Launch` → `EntityCreationRequest`s (`DroneStrikeGroups.cs:39-129`) at `DroneHqs.LaunchPointOf` (`DroneHq.cs:68`); boats per wave use the same `Launch` (`ShipToShore.cs:95-139`) | DW-28 · Water & Boats §10 NV-15 |
| give-up, dissolve, return to stock | `DroneStrikeGroupSystem` on CGF (`:279-337`): not created in 20 s ⇒ count back; unused and home ⇒ +1 and destroyed (`TryRecover`, ⚠ drone-only: needs `DroneBattery` / `FlightState`); empty group dissolves | DW-29 |
| vehicles created WITH their crew aboard | ship-to-shore boats created with their stowed squads in ONE request (Water & Boats §10 A3 — runtime creation returns no ids, so never two requests) | NV-15 |
| a parallel-safe stock change | a follow-up after the phase (`ParallelReadCheck.CurrentBatch.Later`, `DroneStrikeBehavior.cs:339`) | R-4212 |
| driving in SUMO with priority, out of SUMO near the goal, back in | `MoveTo` with `RoadUse.InTrafficPriority` ⇒ handover (`TrafficHandover.cs:46-103`), the priority twin (`Engine.cs:2877`), the same entity follows its shadow; at the route's end `MoveToExecutor.TryDriveOn` drives the rest off-road (`:225-238`); any new intent despawns the shadow — scenarios `cv-red-lights`, `cv-mode-1-to-2` | Road Convoy C-1, C-2, S-1; AQ93 §3.3, R-4023 |
| a vehicle given successive destinations SUMO drives | composable: a behaviour issuing `MoveTo(InTraffic)` legs (each respawns the shadow) | AQ93 §9 |

```mermaid
classDiagram
  class StationStockDto { <<existing DroneStockDto, generalised>> type to count }
  class StationStock { <<existing DroneStock, generalised>> live counts, recorded }
  class StationDto { <<NEW TKB descriptor>> Service · LaunchBay offset · Helipad offset (optional, on the roof) }
  class HospitalDto { <<section 10>> beds by priority · helipad }
  class StationLaunch { <<existing DroneStrikeGroups.Launch>> one request: vehicle + its crew aboard }
  class StockRecovery { <<existing DroneStrikeGroupSystem.TryRecover, generalised>> drone: landed near the launch · vehicle: parked at the bay, idle }
  class SupportCommandBehavior { <<existing>> asks the nearest station with stock, or sends a free patrol car }
  class CityPatrolBehavior { <<NEW>> picks the next road target in its district, MoveTo InTraffic }
  class EmergencyRun { <<NEW, shared by the responder plays>> InTrafficPriority to the scene road, off-road to the stand, back to the road, InTrafficPriority home }
  class MapEdgeEntry { <<NEW fallback>> a service with no station on the terrain enters from the map edge }
  StationStockDto --> StationStock : translated
  SupportCommandBehavior ..> StationLaunch : station has stock
  SupportCommandBehavior ..> CityPatrolBehavior : a free patrol car is near
  SupportCommandBehavior ..> MapEdgeEntry : no station, no patrol
  StationLaunch ..> StationDto : where (bay or helipad)
  StockRecovery ..> StationStock : +1, entity removed
  EmergencyRun ..> StockRecovery : home and idle
```
*What the picture shows: a hospital, a fire station and a police station are the drone post's twin — the same stock, the same one-request launch, the same
return; only WHERE it launches (a vehicle bay, or a rooftop helipad) and how a vehicle counts as "home" are new. ⚠ Generalising the drone names is a Roslyn
rename (CLAUDE.md ②), never text.*

```mermaid
sequenceDiagram
  participant D as dispatch HQ
  participant H as hospital (station)
  participant A as ambulance
  participant S as SUMO
  participant SC as scene
  D->>H: Casevac request (count)
  H->>A: created at the bay with 2 paramedics aboard (stock - 1)
  A->>S: MoveTo InTrafficPriority to the cordon's access point
  S->>S: drives with bluelight, cars pull aside, reds run
  S->>A: route ends at the access road point
  A->>SC: our own path to its stand (inside the cordon SUMO is closed)
  SC->>A: loaded (P1 first)
  A->>A: our own path back to the road (within 10 m of a lane)
  A->>S: MoveTo InTrafficPriority to the hospital
  S->>A: route ends at the hospital road point
  A->>H: our own path to the bay, unload, admit
  H->>H: back at the bay and idle: stock + 1, entity removed
```
⛔⛔ **SUPERSEDED for the TRIP by [§16a](#16a-emergencyrun--the-trip-as-182-revised-it-ship-2026-12-29-r-4456)** *(ship, `2026-12-29`)* — this sequence has **no RVP wait** and runs **priority
BOTH ways**; §18.2's revised `IR-28` has the vehicle **wait at the RVP until called in** and take priority home **only with a P1 / P2 aboard**. ⭐ What stays
true here: the stock, the one-request launch with the crew aboard, and the return to stock.

*What the picture shows: the SUMO legs and the HROT legs meet at the cordon's ACCESS POINT — the cordon closes SUMO inside it (IR-5), so a vehicle's SUMO
route naturally ends there and our own driving takes over exactly where the scene begins. The missing piece "an HROT vehicle gets no bluelight right of way"
never bites: its only HROT legs are inside the closed cordon, or the last metres to a bay.*

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-25** | where emergency vehicles come from | **stations with a stock**: hospital (ambulances, the medical helicopter on its helipad), fire station (engines), police station (cars, the police helicopter on its roof or pad) — the drone stock generalised (one stock, one launch, one recovery) | pre-placed vehicles — the user: "created on demand"; a second stock for vehicles — a duplicate of `DroneStock` |
| **IR-26** | police cars | patrolling cars exist on the streets (`CityPatrol`: road targets chosen in its district, SUMO drives each leg); the dispatch sends the nearest FREE patrol car if within an SOP time, else the police station creates one | only on demand — real police are already out; patrol cars only — a quiet town may have none near |
| **IR-27** | helicopters | from their station's helipad (hospital roof, police station roof or pad); **news helicopters and vans from a news station** if the terrain has one; **any service with no station on the map enters from the map edge** (the nearest edge to its real base) | created at a random spot — teleporting looks wrong when watched; required stations — "incident can happen anywhere" |
| **IR-28** | the trip | ONE shared `EmergencyRun`: `InTrafficPriority` to the cordon access point, our own path to the stand, **along the street** (`StronglyPrefer`, CE-18116; ⛔ was `Never`: it drove along the shop fronts and caught on a corner), our own path back to a road (≤ 10 m from a lane — else SUMO refuses, measured), `InTrafficPriority` home, our own path to the bay | right of way for a vehicle outside SUMO — an upstream SumoSharp change (a bluelight flag on `ExternalBody`), and not needed while the cordon closes SUMO inside |
| **IR-29** | returning to stock | home at its bay (or landed on its helipad) and idle ⇒ the entity removed, stock + 1 (the drone recovery, generalised to "home" per kind) | keep them — the town fills with parked vehicles |
| **IR-30** | traffic look | the police car, fire engine and ambulance get SUMO traffic entries (their vType), so the priority twin drives the right body | SUMO's default car — the wrong size in SUMO's lanes |

**Stages added to §15:** **B** (backend) — generalise the stock, launch and recovery (Roslyn rename); `StationDto` with bay and helipad; the station, hospital,
fire station, police station and news station types; the traffic entries; the map-edge entry. **C** (behaviors) — the dispatch asks stations and patrol cars;
`EmergencyRun`. **D** (behaviors) — `CityPatrol`. **Scenarios:** `ir-station-launch` (an ambulance created at the hospital bay with its crew, the stock falls,
it returns and the stock rises) · `ir-patrol-answers` (the nearest patrol car is sent, not a new one) · `ir-priority-run` (the ambulance runs a red light on
the way and leaves SUMO at the access point) · `ir-heli-from-roof` (the medical helicopter takes off from the hospital roof and lands there again).

## 16a. `EmergencyRun` — the trip, as §18.2 revised it *(ship, `2026-12-29`, `R-4456`; `CE-13324` / `CE-13325`)*

<!-- build-state: READY-TO-BUILD (R-4456) -->

⛔⛔ **§16's own sequence diagram above is SUPERSEDED for the trip** — it has **no RVP** and runs **priority both ways**. ⭐ §18.2's revised `IR-28` is the live
lean: *"SUMO legs to the RVP / from the exit crossing, on the open side; **priority only while carrying a P1 / P2**"*. ⭐ This section draws THAT.

### INVENTORY — the queries actually run *(`2026-12-29`)*

| query | what it settled |
|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*(Emergency\|Rendezvous\|Dispatch\|Hospital).*","label":"Class"}'` | ⛔ **no `EmergencyRun` exists** — it is genuinely new (`search_code` coverage could not be checked: `check_index_coverage` is not in the CLI) |
| `scripts/find.sh InTrafficPriority --glob '*.cs'` — **graph 10 files / grep 11** | ✅ `RoadUse.InTrafficPriority = 6` (`NavigationComponents.cs:239`): SUMO drives it **with beacon and siren**, cars give way, reds ignored at the front |
| `grep -rln "RoadUse\." Brains/` | ✅ **3** brains drive in traffic; `PlatformConvoyBehavior` is the model — a params struct + a state struct + `LocomotionMoveTo.Issue` + `LocomotionChannel.Status`, one leg at a time |
| `grep "\[Behavior(" PlatformConvoyBehavior.cs` | ✅ registration is the **`[Behavior]` attribute** (`BehaviorNames.*`, `Params =`, `Fulfils =`, `Categories =`) — ⛔ no registration list to edit |
| `grep CE-13297 / CE-13309 / CE-13295` | ✅ the beacon + speed-gated siren (`VehicleLights`, `LightRuleSystem`), the road net (`TerrainWorld.RoadNet`), the station's building (`StationSites`) are **all built** |

### The legs

```mermaid
stateDiagram-v2
  [*] --> OutOfBay
  OutOfBay: our own short path, bay to its road point
  OutOfBay --> ToRvp: on the road
  ToRvp: MoveTo InTrafficPriority (beacon + siren)
  ToRvp --> AtRvp: SUMO route ends
  AtRvp: WAIT - staged, engine running, not called in
  AtRvp --> ToStand: called in
  ToStand: our own path (SUMO is closed inside the cordon)
  ToStand --> Working: on its stand
  Working: the crew works (another row)
  Working --> ToExitRoad: released
  ToExitRoad: our own path back, within 10 m of a lane
  ToExitRoad --> HomePriority: a P1 or P2 aboard
  ToExitRoad --> HomeInTraffic: nobody, or walking wounded
  HomePriority: MoveTo InTrafficPriority to its HOSPITAL
  HomeInTraffic: MoveTo InTraffic, beacon OFF
  HomePriority --> IntoBay
  HomeInTraffic --> IntoBay
  IntoBay: our own path behind its own bay door
  IntoBay --> [*]: idle - stock + 1, entity removed (IR-29)
```
*What the picture shows that the prose hid: the run is **not symmetric**. Out is always priority; home has **two** legs and the choice is made at ONE place —
leaving the scene — from what is aboard. ⭐ And `AtRvp` is a WAIT state, not a waypoint: the vehicle is staged and idle there, which is exactly what
`ir-staging` asserts and what §16's diagram could not express.*

### What is new, beside what already exists

```mermaid
classDiagram
  class EmergencyRun { <<NEW - this row>> Leg · Rvp · Stand · ExitRoad · Home · Priority }
  class LocomotionMoveTo { <<existing, Brains/LocomotionMoveTo.cs>> Issue(RoadUse) · Status · Stop }
  class RoadUse { <<existing, NavigationComponents.cs:239>> InTraffic=5 · InTrafficPriority=6 }
  class VehicleLights { <<existing, CE-13297>> BeaconBit · SirenBit }
  class LightRuleSystem { <<existing, CE-13297>> siren only above a speed }
  class InjuryState { <<existing, IR-8>> Incapacitated=P1 · Wounded=P2 }
  class PassengerBuffer { <<existing>> who is aboard }
  class StationSites { <<existing, CE-13295>> which building is the station }
  class StockRecovery { <<existing, IR-29>> home + idle -> stock+1, removed }
  EmergencyRun ..> LocomotionMoveTo : one leg at a time
  LocomotionMoveTo ..> RoadUse : InTrafficPriority out, chosen home
  EmergencyRun ..> VehicleLights : beacon off on an ordinary drive home
  LightRuleSystem ..> VehicleLights : siren gated on speed
  EmergencyRun ..> PassengerBuffer : who is aboard
  PassengerBuffer ..> InjuryState : P1 / P2 decides the home leg
  EmergencyRun ..> StationSites : its own bay
  EmergencyRun ..> StockRecovery : parked and idle
```
*What the picture shows: **one new box.** Everything the run needs — the priority drive, the beacon, the speed-gated siren, who is aboard, how hurt they are,
which building is home, and the return to stock — already exists. ⛔ The row is a LEG MACHINE over built parts, not new machinery.*

### Who calls it each frame

```mermaid
graph TD
  A["[Behavior] attribute<br/>BehaviorNames.EmergencyRun"] --> B[the behaviour catalogue]
  B --> C[the brain's decision slot]
  C --> D["EmergencyRun.Tick<br/>per entity, parallel phase"]
  D --> E["LocomotionMoveTo.Issue<br/>writes THIS entity only"]
  E --> F["MoveToExecutor<br/>NavigationMode.Traffic"]
  F --> G["TrafficHandover<br/>the shadow car"]
  G --> H[SUMO]
  D -.->|reads, never writes| I["PassengerBuffer + InjuryState<br/>of its own passengers"]
  style I stroke-dasharray: 5 5
```
*What the picture shows that neither other diagram could: there is **no new system and no registration list** — the `[Behavior]` attribute is the whole wiring,
so the run cannot be "built but never ticked" (the failure mode `①a` exists for). ⚠ The **dashed** edge is the parallel-rule risk: reading a PASSENGER's
`InjuryState` is a cross-entity read, so it is **declared** and served from the tick-start view — ⛔ never a live read, and ⛔ nothing of the passenger's is
written (`R-4212`).*

### Why, where the pictures cannot say it

| | |
|---|---|
| **the home choice is made ONCE, on leaving** | ⛔ not re-evaluated per frame: a casualty who dies on the way does not cancel the priority run mid-street — real crews do not stand down in traffic, and a flapping beacon is the realism defect `R-3130` would catch |
| **the beacon is OFF on the ordinary drive home**, not merely "not priority" | ⭐ `IR-28` revised says priority only with a P1/P2; an empty ambulance with its beacon lit is the thing a viewer notices first |
| **`AtRvp` waits on being CALLED IN, not on a timer** | ⭐ a Trigger supplies the call now; behaviors' dispatch HQ (`CE-13315`) will order it through the same entry — ⛔ so the wait must not be a sleep that the HQ would have to race |
| **the exit leg must end within 10 m of a lane** | 📐 measured in `IR-28`: SUMO refuses a handover farther out, and the vehicle would strand |

| row | scenarios | the realism rows they turn on |
|---|---|---|
| `CE-13324` | `ir-priority-run` (out), `ir-staging` | it waits at `@RVP` until called in · none drives into the cordon before its call · each goes in on its own call |
| `CE-13325` | `ir-priority-run` (home) | with a P1 aboard it runs to the hospital with priority; empty, it drives home **in traffic, beacon off** · it ends behind its own bay door |

⭐ **As-built, the priority leg stuck in traffic** *(CE-2633, backend `2026-12-29`)* — the cars abandoned at the burst block SUMO's one lane each way and everything queues behind them. A priority vehicle whose shadow stands 10 s leaves the traffic and drives on by its own planner, beacon and siren on ([Q93 §14](../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md), `TrafficShadowFollowSystem.PriorityStallSeconds`). Applies to `ToRvp` and `HomePriority` alike; `ToStand` is already our own path.

### ✅ `CE-13315` slice C AS BUILT — **a leg already reached is PASSED** *(behaviors, cross-lane; ship's answer `2026-12-29`)*

⛔ **The defect was mine.** `EmergencyRunBehavior.Resolve` starts `block = default`, so the dispatch HQ calling a STAGED vehicle in — a second order
raising `CalledIn` — put it back on `Leg.OutOfBay`, whose goal is the RVP it already stands on. 📐 Measured on `ir-command-handover`: the traffic move to
its own position **failed**, and the retry ran for ever; the ambulance never went in.

⭐ **As built (behaviors):** before a leg's move is issued, a vehicle within `ArriveM` of that leg's goal **advances to the next leg** (and at `Done`,
succeeds with the beacon out). ⭐ **Why this and not "keep the leg across a re-order"** (ship's decision): passing a reached leg is right for EVERY cause —
a late order, a vehicle spawned at its RVP, a reload — and it makes the legs **positional rather than historical**. ⛔ Keeping the leg in `Resolve` would
make the run's state depend on how the order arrived, judged by comparing an RVP "within a few metres": a second mechanism for one outcome.

## 16c. `HospitalAdmission` — **the ONE admission every carrier ends with** *(ship, `2026-12-29`, `R-4456`; `CE-13348`)*

<!-- build-state: BUILT -->

🔒 §21.8: *"a hospital is `Home` with an unload"* — ⛔ never a second unload per vehicle kind, never a second hospital concept. ⭐ The ambulance's
`EmergencyRun` Home leg and the air ambulance on the roof call the **same** `HospitalAdmission.AdmitFrom`.

### ⭐⭐ A hospital counts its beds the way every other station counts its vehicles

🔒 **User, `2026-12-29`:** *"Can't we do it the same way like the drone station counts its drone and how police station counts its police cars?"* ·
*"we do not need new component. The TKB is fine, you can do as many DTOs as you want, but we need to save component IDs."*

⛔ **A first build added a `HospitalBeds` component and spent component id 242 on it. That was wrong and is reverted; the id is given back.**
📐 `StationDto`'s own doc already said it: *"What it holds is its `Gen.DroneStock`"* — a police station and a fire station count their cars with that
component today (`StationLaunchBehavior:71`).

| ⭐ as built | |
|---|---|
| **capacity** — type data | `HospitalDto` (`CE-13294`), already existed: `BedsP1 / P2 / P3` |
| **free beds** — live state | an ordinary **`DroneStock`** on the hospital entity, keyed by **priority** |
| **the keys** | `BedKeyP1 = −1`, `P2 = −2`, `P3 = −3` — ⛔ **negative on purpose**: a TKB type is positive, so a bed key can never collide with a vehicle's in the same stock |
| **admitting** | `DroneStocks.TryTake(key, 1)` — the same call a station makes for a car |
| ⭐ **components touched** | `DroneStock`, `PassengerBuffer`, `SimTransform` — ⛔ **no new component, no new id** |

| ⚠ the case the handoff asked to be named | |
|---|---|
| **a FULL hospital** | `TryTake` fails ⇒ the casualty **stays aboard**, nobody is admitted, and the run drives on to the next hospital. ⛔ He is never admitted into a bed that does not exist, and never dropped in the car park |
| **the DEAD** | never admitted and take no bed — a body stays aboard, for the mortuary rather than a ward |

🔒 **The generalisable rule this cost me a revert to learn:** ⭐ **a DTO is free; a component id is not.** ⚠ I had the TYPE half right (`HospitalDto`) and
added the LIVE half as a new component, when an existing component already modelled *"how many of resource X are left"*.

📐 **And it corrected a census of mine:** `ComponentIdCatalogueTests` **prints** the free ids — **17 free in 0–495** (8, 18, 19, 242–255, 280), with
**496–511 held back as the test-only range**. ⛔ `CE-16028` had claimed *"5 free: 18, 19, 506, 507, 508"*; 506–508 were never usable production ids.

## 16b. `FireResponse` — the fire service at the scene *(ship, `2026-12-29`, `R-4456`; `CE-13331` / `CE-13332`, `CE-13350`)*

⭐ **`CE-13374` (aero, `2026-12-31`)** — a man down on an UPPER storey (more than 2 m over the crewman) is ordered out over a ladder (`LadderRescue`), and with no engine named the play is not over while one of its men still carries somebody. 📄 [S6 §10](../city-life/DESIGN_Living_City_Everyday_Calls.md).

⭐ **`CE-13381`** — a fourth SIZE of incident, `ArmedMan`: the police alone, whose officer looks for the man the caller named. 📄 [S6 §12](../city-life/DESIGN_Living_City_Everyday_Calls.md).

<!-- build-state: BUILT (R-4456; CE-13350 R-4459/R-4460 folded in 2026-12-30) -->

### ⭐⭐ AS BUILT — what `CE-13350` changed in this play *(`2026-12-30`, ship, `45ed4f53ec`)*

| | |
|---|---|
| ⭐ **where the monitor plays** | `FirefightBehavior.OutsideFace` — the face of the burning room NEAREST the engine, not the spot's centre. 🔒 R-4460: the stream must visibly hit the house. ⭐ It only douses because `FireDousing.ExteriorShare` (0.5) replaced the same-side BLOCK — ⛔ the two are one change (📄 Flame §9.8a) |
| ⭐ **the water order keeps the RADIUS** | `ExtinguishBehavior.PrioritySpot` (the `Vector4` form) — `CollectSpots` always carried it and `PriorityFire` threw it away. ⛔ Named, not overloaded: two overloads differing only in `out` type made every `out var` ambiguous |
| ⭐ **how far off it stops** *(CE-18115, tutorial, `2026-12-30`)* | `FirefightBehavior.ClearOfFires`: the 15 m count from the EDGE of every burning room of the house (a spot's radius, half its room's diagonal), on the line the engine comes by. ⛔ SUPERSEDED: 15 m from the house point, which is inside a big hall · ② it stops the moment it is 15 m off such an edge, wherever its road brought it (`TooNearAFire`): it used to miss its 3 m point and circle back through the fire. · ③ the monitor follows its fire: a new order when its aim moves by more than 1 m. ⛔ It held the first point for good |
| ⭐ **where the engine stands** | `FindEngineStand` keeps its 15 m hazard and DROPS the stream-lands-inside filter (📄 PLAN SP-3's as-built, incl. the reach constraint deliberately NOT built and why) |

⛔⛔ **OPEN, and it is NOT this play's dousing:** `ir-blast-fire`'s *"the house GOES OUT"* row is RED. 📐 Measured: the water path WORKS
(`fw-fire-engine-monitor` puts a house out **within seconds**), and full strength changes nothing — so the engine is ORDERED and never gets into a
dousing position. 📄 [DECISIONS_Ship §4](../../blueprints/batches/DECISIONS_Ship.md) carries the measurements, the superseded lean and the one run that
would settle it.

🔒 **`FR-5` is the whole shape of this row:** *"⛔ never a second firefight or extinguish behaviour — this play ORDERS the existing ones."*

### INVENTORY — the queries actually run *(`2026-12-29`)*

| query | what it settled |
|---|---|
| `search_graph '.*(Firefight\|Extinguish\|FireResponse\|EngineStand).*'` + grep | ⛔ **no `FireResponse` exists**; ✅ `FirefightBehavior` and `ExtinguishBehavior` do (coverage uncheckable — `check_index_coverage` is not in the CLI) |
| `grep "\[Behavior(" FirefightBehavior.cs ExtinguishBehavior.cs` | ✅ `BehaviorNames.Firefight` (engine up, crews out, monitor) · `BehaviorNames.Extinguish` (room by room) — **the two this play orders** |
| `grep "CommandOrders.Assign"` → `CommandNodes.cs:146` | ✅ **the order seam**: `Assign(world, commander, member, behaviour, json, newOrder)` and `Gave(…)` for idempotency — ⭐ exactly how `FirefightBehavior:113` already orders `Disembark` |
| `scripts/find.sh HazardTest` | ✅ **BUILT and already wired** into `SceneTemplates`' `FilterCheap` for `FindEngineStand` — *"outside the hazard radius and 15 m clear of every burning building"* |
| `grep BehaviorNames.CarryCasualty` | ✅ the carry exists (`:172`) |
| `grep FireZones` | ✅ `FireZones.KeepOutM = 2 m`, and `FireZones.Collect` is the ONE fire-spot formula the `fire` scenario cue already reads |

⚠ **ON `CE-15035`, AND I OVERSTATED THIS FIRST TIME.** The handoff says *"the carry, now trigger-orderable — CE-15035 fixed by behaviors"*, and I wrote that
the premise *"measures false"* because the tracker row reads **REFUTED AND CLOSED** (drone): *"there is no defect: the casualty had bled out."*
⭐ **Both sources agree on the operative fact, which is the only one this row needs: a Trigger-ordered `CarryCasualty` WORKS** — behaviors built the minimal
repro that shows it ([their NOTE](../../blueprints/batches/NOTE_Behaviors_To_Drone_Trigger_Ordered_Carry_Works.md)), and the coordinator's status summarises
that as *"FIXED"*. ⇒ ⛔ **the handoff is not wrong about anything that matters here**; the difference is whether the work was a repair or a refutation, and
nothing in this row turns on it. ⭐ What stands: **the carry is orderable and needs nothing from me.**

### ⭐⭐ `CE-2633` — **this design sidesteps the open stall BY CONSTRUCTION, and must keep doing so**

🔴 Open on **backend** (not this lane, ⛔ never rebuilt here): *"a priority drive to an OFF-ROAD point stalls at the road's end"* — the coordinator marks it
**critical path for the emergency run**. 📐 It did not bite `ir-priority-run`, and the reason is a design choice, not luck: **§16a gives every leg inside the
cordon `RoadUse.Never`** — our own path — so a SUMO route is never asked to end at an off-road point. ⇒ ⚠ **a later change that lets a traffic leg target the
stand would walk straight into `CE-2633`.** The stand, the exit road and the bay stay our own path.

### What the play does, and what it never does

```mermaid
sequenceDiagram
  participant T as Trigger (the HQ later)
  participant FC as fire commander
  participant E as engine
  participant C as fire crew
  participant F as the fire
  T->>FC: FireResponse (the scene)
  FC->>FC: FindEngineStand (its EQS, HazardTest already in the filter)
  FC->>E: EmergencyRun to the stand
  Note over FC,C: FR-2 RESCUE FIRST - the one exception to C1
  FC->>C: CarryCasualty, for a casualty INSIDE the burning building
  C->>F: in before the scene is Working
  C-->>FC: he is out, at the CCS
  FC->>E: Firefight (crews out, the monitor)
  FC->>C: Extinguish, room by room in the FR-4 order
  Note over FC,F: FR-4 nearest a casualty, then a spread path toward people, then the rest
```
*What the picture shows that prose hid: **every arrow out of the commander is an ORDER of a behaviour that already exists.** The play owns the CHOOSING —
which casualty, which room, in what order — and owns no firefighting of its own (`FR-5`).*

```mermaid
classDiagram
  class FireResponse { <<NEW - this row>> Phase · Scene · chooses who and which room }
  class CommandOrders { <<existing, CommandNodes.cs:146>> Assign · Gave }
  class FirefightBehavior { <<existing, CE-2615>> engine up, crews out, monitor }
  class ExtinguishBehavior { <<existing, CE-2615>> room by room }
  class CarryCasualty { <<existing>> the carry }
  class EmergencyRun { <<existing, section 16a, CE-13324>> gets the engine there }
  class FindEngineStand { <<existing, backend CE-13322>> where the engine stands }
  class HazardTest { <<existing, SP-2>> 15 m clear of every burning building }
  class FireZones { <<existing>> the ONE fire-spot formula }
  FireResponse ..> CommandOrders : every order goes through this
  CommandOrders ..> FirefightBehavior
  CommandOrders ..> ExtinguishBehavior
  CommandOrders ..> CarryCasualty
  FireResponse ..> EmergencyRun : the engine's trip
  FireResponse ..> FindEngineStand : the stand
  FindEngineStand ..> HazardTest : already in its FilterCheap
  FireResponse ..> FireZones : which room is burning, who is in danger
```
*What the picture shows: **one new box again.** ⛔ No new firefighting, no second carry, no second stand chooser, and no second fire formula — the row is a
CHOOSER that drives built parts through one order seam.*

| # | the decision | ⭐ why, where the diagram cannot say it |
|---|---|---|
| **FR-2** | a crew goes in **before** the scene is `Working` | ⭐ the ONE exception to `C1`, and it is a realism rule: real crews do not wait for a scene declaration while someone is inside |
| **FR-3** | a casualty within a fire's danger radius is carried out **by firefighters** | ⚠ *"medics never enter"* is **already MD-2's**, through SP-2's `HazardTest` — ⛔ this row does not re-implement it, and must not |
| **FR-4** | water: nearest a casualty → a spread path toward people → the rest | ⭐ the order is the realism; an engine that soaks the easiest room first is what a viewer calls wrong |
| **FR-5** | every action is an ORDER through `CommandOrders` | ⛔ a second firefight behaviour would be the duplicate ruling 9 forbids |
| **FR-2a / FR-3a** *(as built, `2027-01-01`, tutorial, CE-13436; the user, watching `lc-showcase-square`: "no firefighters on scene, only the fire truck")* | a STATION's engine brings its OWN crew: its type's seats start with a driver and three firefighters, as the ambulance's and the police car's do. Its group is the engine alone, so the rescuers are read from the engine (`FireResponseState.Crew*`, the driver left out): with a man lying in the fire the engine goes AT ONCE, the first man out fetches him, and a man back from a rescue takes up his hose (`Extinguish`). The driver stays at the pump. On the way it drives through the traffic with right of way, beacon and siren on; the last 80 m are its own careful drive. The fire out, the crew climbs back in (`SquadManeuverRunner.Board`, at most 60 s; a man still carrying a casualty is not called) before the engine leaves | 📐 before: no seat had a starting occupant ⇒ every station's engine drove out EMPTY, at 8 m/s, dark and silent, and with a casualty in the fire it was HELD at its station until somebody else had carried him out. An engine whose commander has his own men keeps FR-2 as it was: they go in first, the engine waits |

### ✅ `FR-4` AS BUILT — **the water order lives in the ROOM PICK, not in the play** *(ship, `2026-12-29`)*

⛔ **This DEVIATES from the section above**, which put *"which room"* among the things the play chooses. 📐 The measurement that moved it:
`FirefightBehavior:126` gives **every crewman the SAME order json** (the house), and each man then picks his own room in `ExtinguishBehavior` stage 0.
⇒ ⭐ a rule placed in that pick is followed by **every firefighter whoever ordered him — and by the engine's monitor, which calls the same chooser** —
⛔ whereas a play ordering each man a different room would be a **second order source for one man**, flapping against `Firefight`'s own loop each tick.

| ⭐ as built | |
|---|---|
| `ExtinguishBehavior.PriorityFire(world, now, house, radius, from, out fire)` | the rank: ① a spot within `CasualtyReachM` (**15 m**, SP-2's danger radius) of a **casualty**, nearest first · ② else nearest any live **person** · ③ else nearest the man — ⭐ which is exactly the old `NearestFire`, so a house with nobody near behaves as before |
| both callers moved to it | `ExtinguishBehavior` stage 0 **and** `FirefightBehavior`'s monitor — ⭐ one rule, both places, by construction |
| ⭐ hot path (`R-2084`) | the people are collected **once** into a `[ThreadStatic]` buffer. ⚠ A first draft re-ran the ECS query **inside** the spot loop — O(spots × people) queries per man per tick — and was fixed before any rail was written |
| ⚠ a passenger's injury is a **read** | `Injury.StateOf` (derived from `Health`), never a write (`R-4212`) |

🔴 **And the rail for it was VACUOUS until a guard was added.** The staged casualty had `Health 5` but **no `InjuryThresholds`**, so `Injury.StateOf` read him
**`Ok`** — an ordinary person — and rank ② picked the same spot: the row passed whether or not rank ① worked at all. ⭐ The guard
(`Assert.True(Injury.StateOf(…) is Incapacitated or Wounded)`) **failed loudly**, the fixture now stages real thresholds, and a hale person stands by the
rival spot so only rank ① can move the water. ⚠ **Third time today this shape appeared; first time it was caught before the commit.**

| row | scenario | the realism rows |
|---|---|---|
| `CE-13331` | `ir-blast-fire` (response half) | the engine stops on its stand, never over a lying man or on the ambulance lane · water goes first on the room nearest a casualty · the fire is out room by room |
| `CE-13332` | `ir-fire-rescue` | a crew goes in **before** Working and carries him to the CCS · no medic enters the danger radius · a casualty within 15 m of a fire is carried out by firefighters |

## 17. Station buildings from the catalogue, the garage bay, and door kinds *(2026-12-28)*

> 🔒 **User, `2026-12-28`, verbatim:** *"the police station as well as hospital. I think this should be a building which has an internal bay, maybe on the ground
> floor, where are the garages, and the cars can go from there, so they can be created inside the garage unnoticed, so it will be non-distracting. And maybe we
> might need to develop a new type of doors, a wide ones, for the garage doors that are opening up. So the hospital and police station and news station, these
> all, and fighter station, these all look like buildings from the catalog, that they should have some template which fulfills the requirements and already
> carries the special type or whatever identifies them as having special role."* · *"We anyway want to have multiple types of doors, because the ones we have
> now, the narrow one for one single person, they are not enough. Different buildings have different doors with different needs. So we probably need the garage
> door and the 2 segment doors. They differ in the width, basically. Otherwise they work the same. They can be opened and closed. That's it."*

**Prior art (measured):**

| piece | ✅ built (where) | design basis |
|---|---|---|
| building templates: `assets/buildings/*.building.json`, the terrain's folder first, then the shared library; a placement is one line (point, template, rotation, base height, doors) | `TerrainBuildingExpander`; Add Entity ▸ Buildings (`TerrainPicks.cs:71`) | DESIGN_Building_Interiors §3a, §3g |
| ⚠ a placed TERRAIN building is the generic type 8818 `TerrainFeature`, compiled into geometry — it cannot carry a role | `TkbEntityTypes.cs:434` | — |
| ⭐ **any TKB type can WEAR a building template** (`DeckLayoutDto { Template }`, `Gen.DeckLayout`) — a translator adds `FramedBuilding` on every node; ships and aircraft use it (the ferry's vehicle garage `cinderella-garage.building.json`), and a **placed, static** lift car wears its cabin the same way | `FDP/Toolkits/Fdp.Toolkits/Terrain/DeckLayout.cs:13-35` | Buried_Buildings_And_Moving_Rooms TR-1 |
| vehicles drive on a framed building's floor, off down a ramp and onto a deck | CE-3753, CE-5123 (`DeckNodes.DriveOn`) | Vehicles_With_Decks §5g, §5n |
| a template door can be bound to the carrier's opening (`"opening": id`) — its state, open time and replication come from `VehicleOpenings` (`CargoDoor`, `OpenSeconds`, component 243) | CE-3757 | Vehicles_With_Decks §3b |
| doors: Closed · Open · Locked · Destroyed; each opening has its OWN width, no maximum; every door is drawn as ONE hinged leaf swinging 90° in ~0.6 s, replicated and drawn in Unreal | `TerrainBuildings.cs:18`, `TerrainBuildingExpander.cs:294-319` | Building_Interiors; NOTE_UnrealIg_To_UiIntegration_Doors_Live |
| ⚠ the vehicle layer never passes a door polygon, and a doorway narrower than ~3.6 m erodes away (vehicle radius 1.8 m) | `NavDoorways.cs:721` | Building_Interiors §3j N2, §5c |

```mermaid
classDiagram
  class StationType { <<NEW TKB types>> Hospital · Police station · Fire station · News station }
  class DeckLayoutDto { <<existing>> Template = the station's building file }
  class StationTemplate { <<NEW building files>> hospital · police-station · fire-station · news-station .building.json }
  class GarageBay { <<in the template>> a ground-floor room, vehicle floor, garage doors to the street }
  class StationDto { <<section 16>> Service · Bays · Helipad (roof) }
  class StationStock { <<section 16, the drone stock generalised>> type to count }
  class HospitalDto { <<section 10>> beds · helipad }
  class DoorKind { <<NEW on a template door>> Single · Double · Garage }
  class VehicleOpenings { <<existing>> CargoDoor · OpenSeconds · replicated }
  StationType --> DeckLayoutDto
  DeckLayoutDto --> StationTemplate
  StationTemplate *-- GarageBay
  StationType --> StationDto
  StationType --> StationStock
  StationType --> HospitalDto : the hospital only
  GarageBay *-- DoorKind : Garage doors
  DoorKind ..> VehicleOpenings : a station's garage door is bound to its opening
```
*What the picture shows: a station is ONE catalogue entity — its TYPE carries the building (through the existing `DeckLayoutDto`, as a ferry carries its garage)
AND its role and stock; placing it from the picker places both. No new "building with a role" mechanism: the lift car already is a placed, static entity
wearing a template.*

**How a vehicle leaves and returns, unseen:** the station creates the vehicle (and its crew aboard, one request) ON THE BAY FLOOR, behind closed garage doors
→ the door's opening opens (`OpenSeconds`) → the vehicle drives out onto the street (the framed-floor drive-off of the ferry garage) → the door closes →
`EmergencyRun` (§16). Back home: the door opens, the vehicle drives in, the door closes, and only then is it removed and the stock rises (IR-29) — the viewer
never sees a vehicle appear or vanish.

**Door kinds:** a template door gains `kind` — **Single** (today's door, the default), **Double** (two leaves), **Garage** (one wide panel that rolls or tilts
up). ⭐ They differ in WIDTH and in HOW THEY ARE DRAWN only; the state machine (open · closed · locked · destroyed), the opening and closing, the breaching and
the replication are the one door model for all three. They are available to EVERY building template, not just stations (shops, warehouses, garages, villas).

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-31** | what a station is | a TKB catalogue type wearing its building through `DeckLayoutDto` + `StationDto` + stock (+ `HospitalDto`); placed from Add Entity like any entity | a terrain building + a separate marker — two things to keep together, and 8818 cannot carry a role |
| **IR-32** | the bay | a ground-floor garage room on the template's vehicle floor; vehicles created there, door shut, and removed there | created on the street — seen appearing; at the map edge — only for services with no station (IR-27) |
| **IR-33** | door kinds | `kind: Single / Double / Garage` on a template door; one door model, width and drawing differ; Unreal draws all three (unreal-ig) | a separate garage-door mechanism — a second door model |
| **IR-34** | the station's garage door | bound to the station's `CargoDoor` opening (CE-3757), so its open time and replication come with it | a plain terrain door — no open time, and terrain doors do not pass vehicles |
| **IR-35** | ⚠ a vehicle passing a garage door of a TERRAIN building (not a station) | ⏳ later: today the vehicle layer never passes a door; a station avoids it by being a framed building | now — touches every navmesh bake for a feature only stations need |
| **IR-36** | OSM hospitals and stations (stage J) | the imported building keeps its own shape; a station entity is placed at its entrance with the role and stock, its vehicles entering from a hidden spot behind it | replacing the real building with the template — the real town changes shape |

**Stages:** **B** (backend) — `DoorKind` in the template format and the expander; the four station templates (bay, garage doors bound to openings, the hospital
and police station with a roof helipad); the four station TKB types; a rail: a vehicle created in the bay drives out through the opened garage door and back in.
**I** (unreal-ig) — draw Double and Garage doors (the Garage panel rolling up), and the station buildings. ⚠ **Risk to measure first (backend):** the framed-floor
drive-off is built for MOVING carriers (the ferry); a STATIC framed station's bay → street exit must be proved by that rail before the stations are built on it.

## 18. The second independent review — and how the design changes *(2026-12-28; a fresh agent, adversarial, verified against code)*

⭐ Spot-verified by the coordinator before folding: `NetworkRouter.Route` returns null when its start or end edge is closed (`:151`); `ReportInjection.Inject`
sends only to `UnitSubordinate.Commander` (`ReportInjection.cs:122-126`); `DeckNodes.DriveOn` works only through a serving RAMP (`DeckNodes.cs:33-43`,
`VehicleOpeningsCatalog.RampServing`); `TrafficRuntime.SetClosedEdges` REPLACES the whole set (`TrafficRuntime.cs:91`). All four hold.

INVENTORY for Part 2 / §16 / §17 (queries run by the review and the coordinator): `search_graph label: Class` `.*(Orbit|Loiter|Holding|Racetrack).*` ·
`.*(Patrol|Wander|Cruise|Roam).*` · `.*(Nearest|Closest).*` · `.*(Helipad|Heliport|LandingSpot|LandingSite|Hospital|Incident|Scene).*` ·
`.*(Stock|Station|Depot|Spawn|Garrison|Pool|DroneHq|ItemSource).*` · `.*(BuildingTemplate|Template|Door|Garage|Gate|Hangar|Bay|Prefab).*` ·
`.*(Handover|Traffic|Sumo|Patrol|Wander).*` · `.*(CommandPicture|Staff|Report|Commander|Phase).*` · `.*Road(Network|Graph|Segment).*` · `.*Eqs.*`;
`search_code "Orbit"`; grep. ⚠ coverage not checkable through the CLI.

### 18.1 The ONE structural change — the incident lives on the DISPATCH HQ, not on a police car

⛔ **SUPERSEDES** §9 "who computes it: the police on-scene commander", §11 "ONE machine on the police commander" and "one `IncidentPicture` on the police
commander", IR-17, IR-20 and IR-24 as written.

```mermaid
graph TD
  subgraph CGF[CGF node — brains, parallel phase]
    HQ[dispatch HQ: IncidentPicture · incident machine · scene plan · station orders]
    ST[stations: launch from own stock · recover]
    PC[police scene commander]
    FC[fire scene commander]
    AC[ambulance scene commander]
  end
  subgraph SH[SimHost — navmesh]
    EQS[EQS solver: scene-plan queries · stands · CCS · HLS · cordon posts]
  end
  subgraph TN[traffic node — SUMO]
    BC[BridgeClosureSystem: ONE closed set = blockages + cordons]
    HO[TrafficHandover · TrafficPanic]
  end
  PC -->|reports| HQ
  FC -->|reports| HQ
  AC -->|reports| HQ
  HQ -->|orders| PC
  HQ -->|orders| FC
  HQ -->|orders| AC
  HQ -->|order: launch| ST
  ST -->|creates group, subordinated to HQ| HQ
  HQ -->|EqsChildSensor| EQS
  HQ -->|cordon area| BC
```
*What the picture shows (the module diagram the review found missing): the three services report to their COMMON superior, the dispatch HQ — the only path
`ReportInjection` has — and the HQ holds the incident picture, the incident machine and the scene plan. A scene commander being killed loses nothing: the HQ
names the next one. The HQ asks EQS (solved on SimHost) through its own sensors (`EqsChildSensor.Ensure` works for a unit with no body), and the cordon reaches
SUMO through the ONE closure composition.*

| finding | resolution |
|---|---|
| ⛔ **B3** reports reach only the direct superior; three services that do not command each other cannot feed one picture | ✅ every service's scene commander is subordinated to the dispatch HQ; reports go up, orders come down; the `IncidentPicture` is on the HQ (§18.1) |
| **M2** one police entity holds the state — killed or absent, the scene stalls | ✅ the state is on the HQ; the HQ names the next scene commander of a service when one is lost; the FIRST service on scene sends METHANE and leads until police arrive; C1 times out: with no police after an SOP time, the scene is declared Working once the standoff time has passed; "no fire" counts as fire under control; `Evacuating` is merged into Working (transport starts there); "cordon up" = every road-crossing post manned (gap posts as strength allows — C6); the stray "§11 rule P2" read as C6 |
| ⛔ **B1** the launched group has no superior and is never in the HQ's roster; `Request` writes the holder's stock; recovery destroys the vehicle and orphans the crew; recovery needs drone components and a 25 m radius | ✅ a station is a ROSTER MEMBER of the dispatch HQ; the HQ ORDERS it (as it orders the drone post today, `SupportCommandBehavior.cs:222-233`) and the station launches from ITS OWN stock; on settle the new group is subordinated to the HQ; recovery removes the vehicle AND its crew, and counts "home" by kind — a vehicle only behind its SHUT bay door, a helicopter only landed on its pad (the drone rule stays for drones) |
| ⛔ **B2** a SUMO route cannot start or end on a closed edge; the destination snap ignores closures; the return leg starts inside the closed set | ✅ the SUMO legs end at the RVP / the access crossing and start at the exit crossing — always on the OPEN side; `TrafficRoadPoint.Near` skips closed edges; inside the cordon every leg is our own path |
| **M1** brain-side geometry (`RoadCrossings`, road times) breaks R-2037; an `EqsSensor` holds 3 entities, 1 point, 1 radius — no room for radii or a lane | ✅ road crossings become an EQS generator on SimHost; ⭐ the scene plan's PLACES become lightweight MARKER ENTITIES (incident point, RVP, access, exit, CCS, loading point, HLS) — a later query names them in its entity slots (the lane = access + CCS markers), they replicate and draw on every map, and a radius rides the sensor's one radius; the queries run in a fixed order (hazard → posts → RVP → CCS → stands → HLS), each awaited, on the HQ; the `ScenePlan` read is a DECLARED phase read |
| **M3** the bay risk is larger: drive-on / off need a serving RAMP; the only drive-off is bow-and-water; the planner never sees a frame's walls; TR-1's lift moves on a track; the CCS / HLS search ignores framed footprints | ✅ **a measured spike FIRST, two candidates, the cheaper that works wins**: (A) a static framed station whose bay door is a LEVEL ramp opening (length > 0, no slope) that `RampServing` accepts; (B) a terrain building whose garage is a wide GAP the vehicle layer bakes through, the Garage door drawn over it. ⛔ No station is built before the spike's rail passes. `OpenGroundTest` / `SpotClearTest` exclude framed footprints |
| **M4** a second closure writer would overwrite `BridgeClosureSystem`'s set; pedestrian navigation has no closures | ✅ the cordon is one more SOURCE folded into `BridgeClosureSystem`'s single composition (blockages ∪ cordons); SUMO walkers reaching the outer cordon are converted into our civilians (the `TrafficPanic` conversion), who then obey the keep-out — no SumoSharp change |
| **M5** orbits already exist (`FixedWingModel` orbit via `AirFollower.OrbitCenter`, the door-gun orbit, `DroneRecon`) | ✅ IR-21 revised: the watch orbit is a thin behaviour over the EXISTING `AirFollower` orbit — no new orbit code |
| **M6** missing prior art and links: Shipboard_Aviation (a helicopter lands on a framed deck), Airfields_And_Runways (`ReturnToBase` handles framed homes), the EQS, Defend (`CoveragePosts`) and City Battle §11 (`FindLandingZone`) designs | ✅ added to `related-designs`, reciprocal; the rooftop helipad follows Shipboard_Aviation's deck landing, the helicopter's return follows `ReturnToBase` |
| **M7** no module diagram, no INVENTORY for the new parts | ✅ §18.1's diagram; the INVENTORY above |
| **M8** unmarked (G) rows; §16 scenarios without rows; no door-kind scenario | ✅ §18.3 |
| **M9** §16 skipped the RVP; the empty trip home ran beacon + siren; Part 1's Ring still drawn as NEW; `stale-below` missed §16; §15 dropped stage H; missing dependencies | ✅ the run goes to the RVP first and is called in; ⭐ priority (beacon + siren) only while carrying a P1 / P2 — the empty return is ordinary traffic; Part 1's static Ring is superseded by §9's computed posts; `stale-below` and §15 corrected in §18.2 |
| minor: the template opening already has a `"kind"` key | ✅ the new key is `doorKind` |
| minor: `StationDto`'s bay offset duplicates `DroneHqDto.LaunchForwardM / LaunchSideM`; no height for a roof pad | ✅ reuse `DroneHqDto`'s launch offsets, add a height |
| minor: no `FixedArray<T,N>`; 16 posts too few | ✅ the posts are marker entities too (no fixed array) |
| minor: nothing owns the live bed count; admission writes another entity | ✅ the hospital owns its beds; admission is a MESSAGE to the hospital (a follow-up), never a write |
| minor: `NearestWithDescriptor` overlaps `EntitiesInRadiusGenerator` | ✅ dropped — an EQS descriptor filter on the existing generator |
| realism: several incidents at once, mutual aid, busy stations, night, a crew refusing, the secondary device itself, do the dead count | ✅ the HQ's picture carries an incident id (several incidents, one HQ; stations answer whichever is ordered); mutual aid = the HQ ordering a farther station; a station with no free stock is skipped; the dead do not count toward "no casualty left"; ⏳ later: a crew refusing, a modelled secondary device, night beyond searchlights |

### 18.2 Decisions — revised

| # | revised lean | was |
|---|---|---|
| **IR-17** | the dispatch HQ plans the scene (its EQS sensors), from the first METHANE; the first service on scene leads until police arrive | the first police unit plans it |
| **IR-20** | the `IncidentPicture` is on the dispatch HQ, fed by the ordinary report path; it carries an incident id | on the police commander |
| **IR-21** | the watch orbit reuses `AirFollower`'s orbit | generalise `DroneRecon` |
| **IR-24** | the incident machine is on the dispatch HQ, advanced by reports, with timeouts; no `Evacuating` state | on the police commander |
| **IR-25** | stations are roster members of the HQ, ordered by it, launching from their own stock; groups subordinated to the HQ | the HQ launching the station |
| **IR-28** | SUMO legs to the RVP / from the exit crossing, on the open side; priority only while carrying a P1 / P2 | priority both ways |
| **IR-29** | home = behind a shut bay door / landed on the pad; recovery removes the vehicle and its crew | the drone recovery generalised |
| **IR-32** | the bay waits on the measured spike (A level ramp in a framed station / B a garage gap in a terrain building) | a framed bay assumed |
| **IR-33** | the door key is `doorKind` | `kind` |
| **IR-37** *(new)* | the scene plan's places are marker entities | a fixed array on one component |
| **IR-38** *(new)* | the cordon is one more source in `BridgeClosureSystem`'s single closed set; SUMO walkers at the cordon become civilians | a second closure source |

⛔ `stale-below` adds: §16's "the HQ calls `StationLaunch`", §16's sequence (no RVP), IR-28's priority home; Part 1's static Ring (§2 class diagram,
§3.3); §9 and §11's "on the police commander". ✅ §15 regains §6's stage **H** (capabilities rows, a smoke canary, the Catalogue §3a correction, Water_Jets
F-5). Dependencies: the §17 SPIKE before C (dispatch to stations) and E (ambulances); stations before H (helicopters).

### 18.3 Scenario rows — corrected

⚠ Rows needing the grammar stage G (beyond those already marked): `ir-scene-plan` "posts on every road crossing" and "within 30 m of a road" (distances to
places known only at run time — markers make them `near @Marker` rows) · `ir-no-run-over` "on a stand" · `ir-staging` "at the RVP until Working" ·
`ir-triage-transport` "P1s first" (ordering) · `ir-priority-run` "runs a red light". Rows the grammar already has: `exists`, `aboard … of`, `report`, `field …
also`, `type:`.

| scenario | expect rows |
|---|---|
| `ir-station-launch` | an ambulance `exists` near the hospital's bay marker after the order · its crew is `aboard` it · the hospital's stock `field` falls by 1 · after its return the ambulance no longer exists and the stock is back |
| `ir-patrol-answers` | the nearest patrol car is ordered (`report`) · **never** a new police car created while a free patrol car is within the SOP time |
| `ir-priority-run` | the ambulance `field` priority is set while carrying a P1 · it passes a red light **(G)** · its SUMO leg ends at the RVP |
| `ir-heli-from-roof` | the medical helicopter `exists` on the hospital's pad marker · it lands at the HLS marker · it lands on the pad again · it is removed and the stock is back |
| `ir-door-kinds` *(new, R-4277)* | a Double and a Garage door open and close like a Single one (`field` door state) · a Garage door bound to an opening opens in its `OpenSeconds` |
| `ir-command-handover` *(new)* | the police scene commander is killed · the HQ names another police unit · the incident machine does not go back |

### 18.4 Doors are a gap to FIX, not a blocker *(user, `2026-12-28`: "the door is a problem that we want to solve anyway, there should be no principial blocker in it, just fixing some not yet handled cases")*

⛔ **SUPERSEDES** IR-32's spike between two workarounds and IR-35's "later". ✅ **IR-32 / IR-35 revised:** the vehicle layer passes an OPEN Garage-kind door — the door-aware query filter people already use, given to the vehicle layer for Garage-kind doors wide enough for it (today the layer never uses a door polygon and a doorway under ~3.6 m erodes away, `NavDoorways.cs:721`). ⭐ ONE fix (stage B′, backend) serves station bays here, house garages and car-park entrances in [DESIGN_City_Pattern_Of_Life §8](../city-life/DESIGN_City_Pattern_Of_Life.md) (PL-17). A station may also put its bay underground or in a car-park deck (no door at all) where its template suits it.

## 19. The station as a terrain building + a linked station entity; where the HQ and the scene commanders come from *(2026-12-28)*

> 🔒 **User, `2026-12-28`, verbatim:** *"yes, go with the terrain building and linked station entity. pls explaiin also where the different service sommander
> entities will coome from (ambulance commander, police commander, ..) and HQ entity in case of an incident - do we need to create all these as part of the city
> scenario? they look like some kind of "macro" that might be inserted to any city scenario to avoid duplicating the same stuff over and over in multiple
> scenarios"*

⛔ **SUPERSEDES IR-31 and §17's "the station's TYPE wears its building through `DeckLayoutDto`"** (the S0/S1 review, B1: on a framed building only people get
paths — vehicle routing on frames is Buried_Buildings §7.4b stage E5, not built — so the garage-door fix of §18.4, which works on the terrain navmesh, would
never reach a framed bay; and Unreal draws terrain buildings, not framed ones).

✅ **IR-31 revised (user, `2026-12-28`):** a station's BUILDING is an ordinary terrain building placed from the station template (its garage bay behind a
Garage door, so it gets the vehicle door passage and Unreal draws it); its ROLE and STOCK sit on a small **station entity** at the bay (`StationDto`, the stock,
`HospitalDto` for a hospital), linked to the building by the building's label. The editor's picker places BOTH in one action, one undo step.

| who | ⭐ where it comes from | why |
|---|---|---|
| **stations** (hospital, fire, police, news) | part of the TERRAIN or the scenario: placed with the picker, or made at OSM import from real hospitals / stations (stage J) | they belong to a place, not to an incident |
| ⭐ **the dispatch HQ** | ONE **macro**, `services/emergency-services`, placed once in any city scenario from Add Entity ▸ Macros (built: DESIGN_Macro_Authoring_Editor MA-7; a macro instance is TKB 8813 and expands into its entities) — the HQ entity (a `SupportCommand` unit with the emergency SOP: standoffs, thresholds, margins) and its parameters (how many patrol cars to send out at start, the service area) | the user: "a macro that might be inserted to any city scenario to avoid duplicating the same stuff" — no scenario authors an HQ by hand |
| **the HQ's roster** | ⭐ NOT authored: at run start every station entity inside the HQ's service area places itself under that HQ (a command-hierarchy event, as a follow-up after the phase — never a cross-entity write) | the macro then works on ANY city: it never names a station |
| **police patrols** | the police stations send out the macro's number of patrol cars at start, from their stock (S2 `CityPatrol`) | no authored patrol cars |
| ⭐ **the scene commanders** (police, fire, ambulance) | ⛔ **NOT separate entities.** The leader of the FIRST group of each service to reach the scene is NAMED its scene commander by the HQ (a role held in the HQ's `IncidentPicture`); killed or gone ⇒ the HQ names the next group's leader of that service (§18.1) | real services work this way (the first officer on scene takes command); it needs no entity and survives losses |
| **the responders** | created by the stations from their stock when the HQ orders them (§16, §18) | on demand |

```mermaid
graph TD
  subgraph SCENARIO[a city scenario]
    T[terrain: station buildings with garage bays]
    S[station entities at the bays: role and stock]
    M[macro services/emergency-services]
  end
  M -->|expands into| HQ[dispatch HQ entity + emergency SOP]
  S -->|run start: places itself under the HQ of its area| HQ
  HQ -->|orders| S
  S -->|creates from stock| G[responder groups: vehicle + crew]
  G -->|first of each service on scene| SC[its leader named scene commander, in the IncidentPicture]
  S -->|run start: patrol cars from stock| P[police patrols]
```
*What the picture shows: a city scenario needs ONE macro and whatever stations its terrain has — the HQ finds its stations itself, the responders come from
stock, and the scene commanders are roles given to whoever arrives first, never authored entities.*

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **IR-39** | the HQ | a macro `services/emergency-services` placed once per city scenario | an HQ authored in every scenario — the duplication the user names |
| **IR-40** | the HQ's roster | stations place themselves under the HQ of their area at run start | an authored roster — ties the macro to one map |
| **IR-41** | scene commanders | a role the HQ gives to the first arriving group's leader of each service | separate commander entities — nothing for them to be before anyone arrives |

### 19.1 S1 — the station types, the new vehicles and the launch, measured *(behaviors lane on backend's handoff, `2026-12-28`; R-4453; CE-13294…CE-13296; build-state: READY-TO-BUILD citing R-4453)*

⭐ **Reuse, measured:** the stock is ALREADY any-type (`DroneStock`, 8 slots — a ship's boats, CE-13109); the launch path is ONE (`DroneStrikeGroups.Launch`: the carrier's
stock, the group unit, its play — the ship's boat waves already use it, `ShipToShore.cs:125-150`); a vehicle created with SEAT PRESETS gets its crew in the same request
(WS-4, `CreateEntityRequestSystem.cs:466`). ⇒ a station launch = `Launch` with one vehicle type whose seats carry presets; ⛔ nothing new for the crew.

| # | decision |
|---|---|
| ids (D-18, measured free on every lane `2026-12-28`) | **176** ambulance · **177** news van (beside the cars 150–175; 176–199 free) · **427** air ambulance · **428** police helicopter · **429** news helicopter (helicopters are the 400s; 427+ free) · **660** hospital station · **661** fire station · **662** police station · **663** news station (653–699 free, after the devices) |
| station types (D-2) | a small static entity type per service carrying `StationDto` {Service, Bay (local point), Pad? (local point + height)} + `DroneStockDto` (what it holds) + `DroneHqDto` (launch offsets) + for 660 `HospitalDto` {beds by priority}; `StationDto` and `HospitalDto` are new DESCRIPTORS, ⛔ no new component (D-17) |
| the link (D-3) | the station entity's `@Key` = the building placement's `label` — resolved by the terrain building index (`TerrainBuilding.Label`) |
| crews | ambulance: driver + paramedic (2 × `Civilian_AdultMale` 1101 until a paramedic type exists — say so in the type's comment) · fire engine 170 keeps its carrier · police car 166 / helicopters: their existing seats; a preset per crew seat |
| ↳ **crews, as built `2026-12-30` (CE-13351)** | ⭐ a POLICE car (the cruiser 178, the Defender 166 — and so the police station, whose stock they are) is crewed by **`Security_Patrol` 1204**, the patrol policeman: the `Security(...)` template (non-lethal ROE, self-defence lifts it, holds the line when given nothing) with the infantry `Pistol()` and the police uniform without the riot kit (DIS 3.1.0.50.13 law enforcement · handgun). 📐 Before: the civil `Crew` (`Civilian_AdultMale`) — two civilians fled the blast instead of ringing it (CE-3928, `ir-dispatch`). ⛔ The police helicopter keeps its crew; the ambulance its paramedic (CE-3924) |
| `EmergencyServiceDto` (D-15) | a descriptor {Service: Police / Fire / Ambulance / News} on 166, 170, 176, 177, 427, 428, 429 — what the HQ (S3) and the beacon (CE-13297) read |
| SUMO (IR-22, IR-30) | `TrafficVehicleDto { Weight: 0, VClass: "emergency" }` on 166, 170, 176 — in SUMO's type list, never in its random demand |
| DIS | each new type a `BuiltInDisTypes` row beside the fire engine's (country 0, kind 1 / 4 domain, HROT category) |

⭐ **As built (rows 5 + 7, backend `2026-12-29`; CE-13294 / CE-13296):**

| decision | as built |
|---|---|
| ids | as above — `TkbEntityTypes.cs` (`Truck_Ambulance` 176, `Car_NewsVan` 177, `Heli_AirAmbulance` / `Heli_Police` / `Heli_News` 427–429, `Station_*` 660–663), re-measured free on every origin branch |
| descriptors | `Tkb/Domain/EmergencyServiceDtos.cs`: `Gen.Station` {Service, BayForwardM, BayLeftM, Pad {ForwardM, LeftM, HeightM}?}, `Gen.Hospital` {BedsP1..P3}, `Gen.EmergencyService` {Service}. ONE enum `EmergencyService` {Police, Fire, Ambulance, News} for both — a hospital station's service is `Ambulance` |
| station types | `NedTkbCatalog.EmergencyServices`: a static 0.6 x 0.6 x 1.2 m post, faction 3, a brain. Bay 3.5 m ahead of the post = `Gen.DroneHq` launch offsets; pad (hospital, police) local (0, -10), 10 m high. Starter stocks: hospital 4 x 176 + 1 x 427 (beds 4 / 8 / 20) · fire 3 x 170 · police 4 x 166 + 1 x 428 · news 2 x 177 + 1 x 429. ⚠ all starter figures |
| the link | `StationSites.TryBuildingOf` / `BuildingByLabel` (`Fdp.Toolkits/Terrain/StationSites.cs`); rail `StationSitesTests` |
| crews | presets `Civilian_AdultMale` 1101 on 176 (driver, paramedic), 177 (driver, partner), 166 (driver, partner), 427–429 (pilot = Driver, crewman = Commander); 170 keeps its carrier, no preset |
| DIS | vehicles `1.1.0.81.211/212`, helicopters `1.2.0.21.210/211/212`, stations `5.1.0.30.210–213` (`BuiltInDisTypes.cs`) |
| SUMO | `VClass "emergency", Weight 0` on 166, 170, 176 |
| ⭐ **as built `CE-3924`** *(supersedes the crews row for 176 and the SUMO row's list)* | 176's driver and partner are the **Paramedic 1118**; 176 is 5.90 × 2.20 × 2.62 with rear-leaf openings 0 / 1 (driver's door = 4); **178** police cruiser joins the emergency types (SUMO `emergency`, weight 0; not in any station's stock) |
| look | stations: the class `StationPost` (`5.1.*.30.210-214`) and `VisualFamily.StationPost` (a sign on a pole); vehicles and helicopters take the car (van body) and helicopter families; nine picker photos in the atlas (size cap 2.05 -> 2.15 MB) |
| rails | `NedTkbBuilderCombatTests.CE13294_CE13296_...` |

✅ **Closed `2026-12-29` (backend, cross-lane edit in behaviors files):** a station is never a drone post — `DroneHqs.IsDronePost` (`Gen.DroneHq` and not `Gen.Station`) is the one rule,
read by `DroneTargets.IsDroneCell` and `SupportCommandBehavior.KindOf`. ⛔ The launch / return readers of `DroneHqDto` (offsets, repair, hatch) are unchanged and include stations.
The pad (aircraft) is data only until the launch reads it.

### 19.2 S1 — the launch and the return, drawn *(backend, `2026-12-29`; the diagrams for §19.1 (behaviors' measured decisions, which win where the two differ); CE-13294 / CE-13295 / CE-13296; build-state: READY-TO-BUILD — R-4453, PLAN_Living_City §6.1 / §6.4 D-1…D-3, D-15…D-18, D-25)*

⭐ The station is the drone post's twin. Every box below except `StationDto` and `StationLaunch` exists; the stock and the launch are generalised IN PLACE (D-16: no persisted name changes).

```mermaid
classDiagram
  class StationType { <<TKB 660 hospital · 661 fire · 662 police · 663 news>> }
  class StationDto { <<NEW TKB descriptor>> Service · Bay (local point) · Pad? (local point + height) }
  class DroneHqDto { <<existing>> LaunchForwardM · LaunchSideM = the BAY point }
  class DroneStockDto { <<existing>> type to count }
  class DroneStock { <<existing component, recorded>> Count0..n · Launched }
  class HospitalDto { <<section 10>> beds by priority }
  class StationLaunch { <<NEW behaviour on the station>> order: type, count, crew, play + params }
  class DroneStrikeGroups { <<existing>> Request · Launch: ONE creation for group + items }
  class DroneStrikeGroupSystem { <<existing>> Settle · TryRecover generalised per kind · TryDissolve }
  class DoorPassageSystem { <<existing, CE-13292>> opens the Garage door on the vehicle's path }
  StationType --> StationDto
  StationType --> DroneHqDto
  StationType --> DroneStockDto
  StationType --> HospitalDto : hospital only
  DroneStockDto --> DroneStock : translated
  StationLaunch ..> DroneStrikeGroups : Request (a follow-up after the phase)
  DroneStrikeGroups ..> StationDto : an aircraft launches at the pad, a vehicle at the bay
  DroneStrikeGroupSystem ..> DroneStock : +1 and vehicle + crew removed
  DoorPassageSystem ..> StationLaunch : the bay door opens for the leaving vehicle
```
*What the picture shows: a station adds one descriptor (where its roof pad is) and one order behaviour; the stock, the one-request launch and the return are
the drone post's, with "home" decided per kind.*

| | ⭐ rule |
|---|---|
| the link | the station entity's scenario `@Key` = the building placement's `label` (D-3); a rail resolves the building from the station |
| launch | the operator orders the station (`do` row with `$doOrdersAreOperatorInputs`, D-25); `StationLaunch` asks `DroneStrikeGroups.Request` for the type × count; the vehicle is created WITH its crew aboard in ONE request — its seats carry presets (WS-4, `CreateEntityRequestSystem.cs:466`; runtime creation returns no ids); a vehicle at the bay point, an aircraft at the pad (`PadHeightM` above the station's ground); the group is subordinated to the STATION and runs the order's play (S1: the scenario's authored mission plan) |
| the bay door | nothing new: the vehicle's path leaves through the bay's closed Garage door, which `DoorPassageSystem` opens (CE-13292) |
| home | a DRONE: unchanged (landed, unflown, near the launch point) · a GROUND VEHICLE: idle within the recovery radius of the bay point AND the bay's Garage door shut · an AIRCRAFT: landed within the radius of the pad; then the stock +1 and the vehicle AND every man aboard removed |
| parallel | the request and every stock change run as a follow-up after the phase (`ParallelReadCheck.CurrentBatch.Later`, R-4212) |

```mermaid
sequenceDiagram
  participant O as operator (do row)
  participant S as station entity
  participant G as DroneStrikeGroups
  participant V as ambulance + 2 crew
  participant D as DoorPassageSystem
  participant R as DroneStrikeGroupSystem
  O->>S: StationLaunch(type ambulance, 1, crew 2, play = mission plan)
  S->>G: Request (follow-up): stock - 1, ONE creation request
  G-->>V: created at the bay, crew aboard, group under the station
  V->>D: path through the bay's closed Garage door
  D-->>V: door opens, it drives its plan out and back
  V->>R: idle at the bay, door shut again
  R->>S: stock + 1, vehicle and crew removed
```
*What the picture shows: one operator order to one removal; the only new decision is when a vehicle counts as home.*

⭐ **As built, the pad (CE-3921, backend `2026-12-29`).** `DroneStrikeGroups.TryPadOf` = the pad's local point from `DroneHqs.LaunchPointOf`, at the roof's height (CE-3922, below);
 `DroneStrikeGroups.Launch` starts each AIRCRAFT item there (a group of aircraft only starts there too), `ShipToShore.TryRecover` takes it as home.
| detail | ⭐ as built |
|---|---|
| "idle at the pad" | landed (`FlightState.Airborne` 0), at rest, its order's destination and itself within 6 m of the pad on the ground plane (the height is not tested: it sets down on whatever roof is there) |
| the pad's height (CE-3922, `2026-12-29`) | resolved on the MUSCLE (R-2037), read by the brain from `StationPadSurface` (below); the type's `HeightM` only where that is absent or nothing stands more than 1 m over the station. On `living-town` the helicopter stands on the 7 m roof. ⛔ Superseded: "`TryPadOf` asks `TerrainWorld.SurfaceZ`" (ran on the brain) and before it "`HeightM` above the station's ground" |
| more than one aircraft | spaced 1.5 m like drones (the stocks hold one helicopter each) — ⚠ two would overlap |

Proof `scenarios/demos/living-city/lc-station-heli-launch`, rails `DroneStrikeGroupsTests.CE3921_*`, `ShipToShoreTests.CE3921_*`.


#### CE-3922 revised: the brain ASKS the EQS for the pad's surface *(backend, `2026-12-29`; user: "yes, replace it with the EQS query"; build-state: BUILT)*

🔒 User, `2026-12-29`: *"information about a terrain are usually retrieved by brain using an EQS query. components are used for stuff that change at runtime per entity."*
⇒ the pad's height is a static terrain fact: the brain asks the EQS (solved on the SimHost, `EqsModule.ForTerrainHost`, `SimHostCapabilities.cs:79`) — the R-4405 / R-4431
pattern (R-4431 superseded a replicated runway entity the same way). ⛔ SUPERSEDES the as-built below (`StationPadSurface`, component 29, `dtStationPad` 286, `StationPadSystem` — removed).

```mermaid
sequenceDiagram
  participant L as StationLaunch (brain, the station)
  participant C as EqsChildSensor (the AirfieldUse.Ask shape)
  participant S as EqsSolverSystem (SimHost)
  participant G as PadSurfaceGenerator (NEW, one point)
  L->>C: Ensure(station, FindPadSurface, context = the station)
  C->>S: the query (the station's pose)
  S->>G: Generate: the pad's local point, height FROM ABOVE (TerrainWorld.SurfaceZ, the rotorcraft landing rule)
  G-->>S: one EqsResult (PositionX/Y/Z = the roof)
  S-->>C: EqsCognitiveBuffer IsReady
  C-->>L: the pad point, the sensor destroyed, kept on the station's blackboard
  L->>L: launch the aircraft at it (DroneStrikeGroups.Launch), the recovery reads the same kept point
```
*What the picture shows: one round trip (ask → wait → decide, R-2037) per launch; the only new piece is a one-point generator that places its point from above — every
standard generator places at the anchor's height, which for a station on the ground is the street, not the roof (`PointPatternGenerators.cs:54`).*

| | ⭐ rule |
|---|---|
| the query | `FindPadSurface`: `PadSurfaceGenerator` (the station's `StationDto.Pad` local point → world, height = `SurfaceZ(x, y, ground + 1000)`) — no tests, one candidate |
| the wait | the launch waits for the answer (≈ one 10 Hz solve); no answer within a few seconds ⇒ the type's `HeightM` (logged once) |
| the recovery | ⭐ as built: keeps nothing and asks nothing — "home" is judged on the ground plane only, so `TryPadOf`'s point (station pose + the type's pad offset) is enough. ⛔ Superseded: "reads the point kept with the launch" |
| parallel | the sensor is made and destroyed from the `StationLaunch` node through `EqsChildSensor` (deferred inside the parallel phase); the request after the answer is the existing follow-up, which carries the height |
| removed | `StationPadSurface`, `StationPadSystem`, `dtStationPad` 286 and their translator / rails (nothing persists them) |

| ⭐ as built (`2026-12-29`) | |
|---|---|
| the generator | `PadSurfaceGenerator` / `FindPadSurface` (`Spatial/Eqs/PadSurface.cs`); it reads the TKB, so `BeyondThreatRangeTest.InjectTkb` now also injects a generator that asks; the point is `DroneHqs.LaunchPointOf(in SimTransform, …)`, the same one `TryPadOf` uses |
| roof or ground | the generator answers the surface; `DroneStrikeGroups.Launch` takes it only when it stands more than 1 m over the station, else the type's `HeightM` |
| the wait | `StationLaunch` returns Running; 5 s (`PadWaitSeconds`) then the fallback, a warning |
| rails | `DroneStrikeGroupsTests.CE3922_*` — the generator run directly on a world with terrain (7 m roof / bare ground); the launch with a hand-written answer in the sensor's buffer and no `TerrainWorld` (and the timeout). Golden `FindPadSurface.flat` |

#### ⛔ HISTORY

CE-3922 was first built (`d7180f016b`) as a muscle-written component `StationPadSurface` (id 29, `dtStationPad` 286, `StationPadSystem`). Removed the same day by R-3151; id 29 is free again.

### 19.3 S1 row 6 — the three details §19.2 leaves open, decided *(behaviors, `2026-12-29`; CE-13295; build-state: READY-TO-BUILD — R-4453, D-25)*

| detail | ⭐ decision | rejected — one line |
|---|---|---|
| the recovery's home | ⭐ the BOAT rule, generalised in place: `ShipToShore.TryRecover` (already walks every `DroneHqLink` holder, already removes the seat-preset crew) also takes a GROUND vehicle whose HQ carries `StationDto` — home = the bay point (`DroneHqs.LaunchPointOf`), radius `StationRecoverMetres` = 6 m, its order's destination at home, at rest, undamaged | `DroneStrikeGroupSystem.TryRecover` (§19.2's box): drone-shaped (airborne, battery) and removes no crew — a second crew-removal would be the duplicate |
| the shut door | the recovery CLOSES the bay's Garage door after the vehicle is removed (a `DoorCommandEvent` Close to the door of the station's building nearest the bay) | §19.2's "home = idle AND the door shut": nothing shuts it — circular |
| the group under the station (D-25) | ✅ as built `2026-12-29` (CE-2622): where the group settles, a station's group is put under the station by the same `CmdAssignSubordinate` its vehicles get (Designation Support) | a second subordination path |
| the play | S1: the launch carries NO play; the scenario's operator `do` rows order the vehicle out and back (D-25: nothing orders a station until the S3 HQ) | a mission plan authored for the vehicle: it does not exist at load — its name is made at launch (`DroneNameOf`) |

⭐ **As built `66b8e9f8cb` (row 6, `2026-12-29`; CE-13295).** `StationLaunch` (`Brains/StationLaunchBehavior.cs`, params {Type, Count}) asks `DroneStrikeGroups.Request` with no play;
`ShipToShore.TryRecover` takes a station's vehicle (`StationRecoverMetres` 6, rest < 0.5 m/s, landed) and ~~`CloseBayDoor` shuts the Garage door nearest the bay~~ asks the EQS which door shuts the bay (CE-2624, below).
Proof `scenarios/tests/lc-station-launch`, rails `DroneStrikeGroupsTests.CE13295_*` / `ShipToShoreTests.CE13295_*`. Deviations and findings:

| | ⭐ as built / measured |
|---|---|
| crew on board | the recovery is blocked by a live rider in a seat with NO preset (a patient), not by every passenger seat — the ambulance's paramedic sits in a passenger seat |
| the pad (CE-3921, backend `2026-12-29`) | ✅ built: an AIRCRAFT (its type's locomotion moves in the air) starts at, and is recovered LANDED within `StationRecoverMetres` of, the pad — `DroneStrikeGroups.TryPadOf` is the one rule for both; vehicles keep the bay; drones and boats unchanged; no door is shut after an aircraft. ⛔ Superseded: "launched at, and recovered to, the BAY point" |
| D-25 "the group under the station" | ⛔ NOT done: `DroneStrikeGroupSystem.Settle` subordinates the vehicles to their GROUP only; the group has no superior |
| ⭐ the shut door ASKED, not looked up (CE-2624, behaviors `2026-12-29`; R-2037 / R-3151) | ⛔ SUPERSEDED: `CloseBayDoor` walked the BRAIN's `TerrainWorld` (`Doors`, `Panels[..].Building`, `DoorKindOf`). ⭐ Now the recovery asks `FindBayDoor` (`BayDoorGenerator`, FDP `Spatial/Eqs/BayDoor.cs`: the Garage door of the station's building nearest `DroneHqs.BayPointOf`, one ENTITY result — the door itself) through a child sensor on the station (`ShipToShore.AskBayDoor`, site `BayDoorSite`); `ShipToShoreSystem` shuts the named door on the answer (`ShutBayDoorWhenAnswered`, a `DoorCommandEvent` Close) and removes the sensor — the pending sensor IS the state, no component. `DroneHqs.BayPointOf` is the one bay rule (`TryRecover` and the generator) |
| ⚠ the door's reach | a vehicle stopped farther than half its length + 1 m from a closed door never gets it opened (`DoorPassageSystem.ReachOf`; the car brakes short of it). The station template's bay point must lie within that of the door; the scenario's post stands 3.5 m behind a bay point 3.5 m inside |
| ✅ the post (CE-3920, backend `2026-12-29`) | a station is a MARKER: its types have no `WithPhysics` (no `VehicleParams` / locomotion ⇒ no hull, no avoidance) and no `WithCombat` (the combat translator gives every combat platform a collider, 2.5 m by default) ⇒ no body, no health, a round passes it; `Gen.Body.Geometry` keeps its 0.6 × 0.6 × 1.2 m size. ⛔ Superseded: "a physical body — the scenario orders the ambulance 1.5 m short"; it now goes to the bay point itself |

```mermaid
sequenceDiagram
  participant R as ShipToShore.TryRecover (brain)
  participant C as child sensor on the station (BayDoorSite)
  participant S as EqsSolverSystem (where the terrain is)
  participant G as BayDoorGenerator (FindBayDoor)
  participant Y as ShipToShoreSystem (brain, serial)
  participant D as DoorCommandSystem (the door's owner)
  R->>R: vehicle home: stock +1, vehicle and crew removed
  R->>C: AskBayDoor — EqsChildSensor.Ensure(ContextSlot0 = station)
  S->>G: Generate — the station's building (StationSites) · Garage doors · nearest DroneHqs.BayPointOf
  G-->>S: ONE entity result: the door entity
  S-->>C: EqsCognitiveBuffer IsReady (network id → local entity across nodes)
  Y->>C: ShutBayDoorWhenAnswered — read, Destroy
  Y->>D: DoorCommandEvent Close (Door = the answer)
```
*What the picture shows that the prose hid: the brain never names a door from terrain — it names the station, the solver names the door, and the one round trip (≈ one 10 Hz EQS cycle) is why the door shuts a moment after the vehicle is taken back.*


## 20. S3 / S4 measured against §3 — what the civilians and the medics already do *(coordinator, `2026-12-29`; R-4456; graph + grep)*

> 🔒 **User, `2026-12-29`:** *"approved. measure civilians behaviors. unreal is preparing lots of animations for wounded man laying on the ground, also animation
> for kneeling medic treating them, it has a strecher and ambulance with openable rear doors"*

**Queries run:** `search_graph name_pattern ".*(Civilian|Blast|Flee|Panic|Shelter|Cower|Wounded|Casualty|Triage|Stretcher|Treat|Collection).*" label Class` (239,
paged) · grep of `CivilianBehavior.cs`, `CivilianFearSystem.cs`, `EnterableShelter.cs`, `Injury.cs`, `Gestures.cs`, `CarryLoad.cs`, `CasualtyCareBehavior.cs`.
⚠ `check_index_coverage` is not available through the CLI, so "missing" below is "not found by these queries and greps".

| §3.1 / §3.2 piece | today | where | S3 / S4 work |
|---|---|---|---|
| fear from a blast | ✅ an explosion raises fear by its impulse (0.8), less with distance; the source is kept (`Fear.FrightFrom`) | `CivilianFearSystem.cs:12-38` | — |
| freeze (IR-11) | ⚠ `Alarmed` stops and crouches until fear fades — but EVERY man past the panic level runs; no seeded share freezes | `CivilianBehavior.cs:30, :276` | a seeded per-type freeze share (`CivilianParams`), held in `Alarmed`/`Cower` |
| drop flat on the blast | ⛔ no prone drop; `Alarmed` is a crouch | `StanceId` has `Prone` | a few seeded seconds `Prone` on an Explosion-class fright, then the freeze / flee choice |
| run away from the source | ✅ `Flee` moves `FleeMetres` straight away from `FrightFrom`, then the shelter query | `CivilianBehavior.cs:848-858, :450` | "until clear of the source" — a distance from the blast, not a fixed step |
| shelter AWAY from the blast, not burning | ⛔ `FindEnterableShelter` scores no threat term — the nearest enterable building can be the bombed café (§3.1's WHY) | `Spatial/Eqs/EnterableShelter.cs` | a threat-distance and a burning test on the query (solved on the SimHost, R-3151) |
| walking wounded (IR-14) | ⛔ `Casualty` = "he lies where he fell and does nothing else" for ANY wound; `InjuryState` already separates `Wounded` (can walk) from `Incapacitated` | `CivilianBehavior.cs:417-423`; `Combat/Injury.cs:8` | `Wounded` ⇒ walk to the collection point (S4's CCS marker, IR-37) or away from the blast when none is set; only `Incapacitated` lies |
| `GestureKind.PanicRun` / `Treating` | ⛔ neither exists (`None … IdleLookAbout = 10`) | `Combat/Gestures.cs` | append both (unreal-ig asked for `Treating` — its note to backend) |
| medic: carry, stretcher, load, stabilise | ✅ the military pieces: `CarryCasualty`, two-man `CarryMode.Stretcher` (`StretcherSpeedFactor`), `LoadCasualty`, the squad medic play `CasualtyCare`, revive (`ReviveEdits`, Injury §9) | `EmbarkBehaviors.cs:95-139`; `CarryLoad.cs:25-35`; `CasualtyCareBehavior.cs` | the civil `MedicalResponse` (§3.2) composes them — ⛔ never a second carry or stretcher |
| ambulance rear doors | ✅ unreal-ig U-68: openings 0 / 1 on the ambulance kit | NOTE to backend (unreal-ig) | the type declares the two openings; loading opens them (the station bay door's opening path) |

**Unreal is ahead (U-68 / U-69, `2026-12-29`):** an `Incapacitated` man falls, then lies in one of six variants (`Wounded.Lying.<id % 6>`, plus Seizure / Dying /
Unconscious); `CarryMode.Stretcher` shows `Wounded.Stretcher`; `Medic.Treat` waits for HROT's `Treating` gesture; the police car's and ambulance's beacon flashes
on HROT's `LightKind`. ⇒ HROT owes: the `Treating` gesture, the stretcher's position for a carried man, the ambulance openings, and triage kinds if the
look should differ by category (IR-8 says no colour tags yet).

### 20.1 The treating posture — ONE shared step *(coordinator, `2026-12-29`; DESIGNED by aero `2026-12-29` for CE-13328; build-state: READY-TO-BUILD — R-4456)*

> 🔒 **User, `2026-12-29`:** *"unreal added another medic-kneeling-trating-wounded-laying-man animation, do you plan HROT sending the treatment animations?"* ·
> *"no need for rush now … i just wanted to be sure you count with tha treating posture and plan behaviors that use it"*

| | |
|---|---|
| ⛔ measured | NOTHING in HROT treats today: the squad medic (`CasualtyCareBehavior.cs`) covers, runs and carries — no kneel, no treatment phase |
| ⭐ the step (S4) | `TreatCasualty`, ONE node: to the casualty's side, facing him · `Crouched` + `GestureKind.Treating` (CE-13308) for the treatment time (an SOP param, IR-23) · then the Stabilise interaction to his Health owner (the revive path, Injury §9) · gesture cleared |
| ⭐ its users | the civil medic `MedicalResponse` (S4, §3.2) AND the squad medic `CasualtyCare` (treat before the carry) — ⛔ never two treatment steps |
| ⭐ the look | HROT sends ONE `Treating` byte; Unreal picks among its kneel-and-treat clips per medic (seeded by id, as `Wounded.Lying.<id % 6>`), so each clip unreal-ig adds works with no HROT change. Treatment-specific clips (CPR / bandage) later = appended gesture values, only if wanted |

#### 20.1a `TreatCasualty` — designed, and what STABILISED has to mean *(aero, `2026-12-29`; CE-13328)*

**INVENTORY** *(graph + grep; ⚠ `check_index_coverage` is not available through the CLI, so "missing" is "not found by these")*:
`GestureKind.Treating = 12` ✅ exists (`Combat/Gestures.cs:37`, backend's CE-13308) · `CombatLife.Revive` ✅ one body (`CombatLife.cs:136`), reached from a
non-owner by the `$revive` patch (`ReviveEdits`, Injury §9 RV-4) · `CasualtyCareBehavior` ✅ the squad medic — covers, runs, carries, ⛔ **no treatment phase**
· `BleedOutSystem` ✅ the one bleed model · `search_graph ".*(Treat|Triage|Stabilis|Revive|Medic).*" label Class` → **nothing that treats or stabilises**.

⛔⛔ **"Stabilised" has NO representation today, and the obvious two candidates are both wrong:**

| candidate | measured | verdict |
|---|---|---|
| an `InjuryState` value | ⛔ `InjuryState` is **DERIVED from Health and never stored** (`Injury.cs:17`) — *"never sent, so every node reads the same state"* | ⛔ impossible by construction |
| removing `BleedOut` | ⛔ `BleedOut` is only the ACCUMULATOR: `BleedOutSystem.cs:42-46` re-adds it next frame, because bleeding is `InjuryState == Incapacitated` and the type's `BleedPerSecond` | ⛔ removing it stops nothing |
| ⭐ **calling `Revive`** | it sets **Health = Max** (RV-1) | ⛔ **it heals, it does not stabilise** — and it would empty row 3: a fully-healed man walks away, so nobody is left to stretcher to the ambulance. ⚠ The three rows only cohere if treatment STOPS HIM DYING and leaves him needing evacuation |

⭐⭐ **The decision: `EffectState.Stabilised`, an APPENDED byte** — the exact precedent of `BurningUntil` (CE-4635, *"appended; the layout and the wire grow at
the end"*), so no new component, no new id, and it reaches every node on `dtEffectState` as the body's other effects already do. `BleedOutSystem` honours it in
its existing `bleeding &=` chain: a stabilised man is still Incapacitated, still needs a stretcher, and **no longer bleeds toward death**.

⭐ **It is written through the HEALTH OWNER**, like a revive: a `$stabilise` patch beside `$revive` in `ReviveEdits`' shape, one body
`CombatLife.Stabilise`. ⛔ Never a medic writing another man's component (the parallel rule), and ⛔ never a second verb vocabulary.

```mermaid
sequenceDiagram
  participant M as the medic (TreatCasualty)
  participant C as the casualty
  participant O as his Health owner
  M->>M: walk to his side, face him
  M->>M: Crouched + GestureKind.Treating (Unreal picks a kneel-and-treat clip)
  Note over M: the treatment time, an SOP param (IR-23)
  M->>O: $stabilise (the $revive path, RV-4)
  O->>C: EffectState.Stabilised = 1
  Note over C: still Incapacitated, still needs a stretcher — but no longer bleeding out
  M->>M: gesture cleared
```
*What the picture shows that the prose hid: the medic never touches the casualty's components — the owner does, on the verb the medic sends. And the casualty
is NOT healed, which is what leaves row 3 (the stretcher to the ambulance) something to do.*

```mermaid
graph TD
  TC[TreatCasualty: ONE node] --> MR["MedicalResponse (CE-13329, the civil medic)"]
  TC --> CC["CasualtyCare (the squad medic: treat BEFORE the carry)"]
  BO[BleedOutSystem] -->|reads| ES["EffectState.Stabilised (appended byte)"]
  TC -->|$stabilise, via the owner| ES
  style TC fill:#cfc
```
*What the picture shows that the prose hid: ⛔ there is ONE treatment step with TWO users — the civil medic and the squad medic — never two treatment steps
(§20.1's own rule), and the only thing the bleed model learns is one flag.*

| ⚠ to settle in the build | |
|---|---|
| the treatment time | an SOP param with a PLAN §11 default (MD-1); the scenario's realism row is the CROUCH + `Treating` for that time, not the number |
| does a stabilised man ever bleed again? | ⭐ lean: no, until something wounds him afresh — `Revive` already clears `EffectState` wholesale, so a later revive resets it for free |

#### 20.1b As built *(aero, `2026-12-29`; CE-13328 — the TREATMENT STEP built, the squad-medic wiring still open)*

| built | where |
|---|---|
| ⭐ `EffectState.Stabilised`, the appended byte | `Combat/Effects.cs`; the wire grew at the end too (`EntityEffectState.Stabilised`, both translators) — the `BurningUntil` precedent exactly |
| ⭐ the bleed model honours it | `BleedOutSystem` — one clause in its existing `bleeding &=` chain |
| ⭐ the ONE body `CombatLife.Stabilise` | beside `Revive`; refuses the dead and says why; ⛔ adds `EffectState` WITH its final value (the parallel rule) |
| ⭐ the `$stabilise` patch | `StabiliseEdits`, intercepted beside `$revive` in `UpdateEntityAttributeRequestSystem` — no new wire type, no new verb vocabulary |
| ⭐ `TreatCasualtyNodes.Treat` | walks to his side · `LookRequest.AtEntity` to face him · `Crouched` + `Treating` for the treatment time · stabilises · clears the gesture. ⛔ The dead are passed by |
| ⭐ the write is a FOLLOW-UP | the casualty is ANOTHER entity, so inside the parallel phase it is queued on the batch (`BatchContext.Later`) and played serially — the `ReturnToBase` rearm precedent |

⭐ **Rails `TreatCasualtyTests` 6/6**, four of them red-proved by their own compiling mutation: the treatment time removed · `Revive` in place of `Stabilise`
(⭐ which reddens the *"still needs a stretcher"* row — the proof that heal ≠ stabilise is not a matter of opinion) · the `Stabilised` clause dropped from the
bleed model · the dead no longer passed by.

⭐⭐ **MD-3 BUILT — the squad medic treats BEFORE he carries, and ⛔ NOT by adding a phase.** 📐 The first reading was that it needed a `PhaseTreat` before
`PhaseGo` in `CasualtyCareManeuver`'s transition table. ⭐ Measuring `CarryCasualtyBehavior` showed a better home: it is a curated
`Sequence(PickUp → Bring → PutDown)`, so **the treatment is simply the FIRST step of that sequence** — the man who carries is the man who treats, the play
needs no new phase and no new `PhaseEventKind`, and ⭐ every future carrier (the civil medic of CE-13329 included) gets it by construction.

| | |
|---|---|
| ⭐ the step | `TreatCasualtyNodes.TreatStep`, bound by `CarryCasualty`'s tree before `PickUp` |
| ⭐⭐ **off by DEFAULT** | `CarryCasualtyParamsJsonDto.TreatSeconds` = 0 ⇒ Success at once. ⛔ A soldier dragging a man out of fire must NOT kneel for ten seconds in the open; only a play that means it asks |
| ⭐ who asks | `MemberOrder.TreatSeconds`, set by the squad medic's own order (`SquadCasualtyCarePlay.OrderFor` at `PhaseGo`) and threaded through `SquadManeuverRunner.Carry` |
| ⭐ a body is still brought in | `TreatStep` turns the step's Failure (nobody to treat, or he is dead) into Success — the carry goes on, the medic simply does not kneel |



#### 20.1c The civil medic on a secured scene — as built *(behaviors, `2027-01-01`; CE-13435, unreal-ig's live `lc-showcase-square`)*

| 📐 measured (ir-incident-medics) | ⭐ as built | rail |
|---|---|---|
| the medics ran the soldiers' BOUND (crouched → prone → crouched every 1.5 s): `TacticalGait.Threatened` counted the police they saw and the crowd's footsteps they heard | a NEUTRAL man is threatened only by FIRE — a hit, a near miss, a heard shot / blast / flame (`IsFire`); the men he knows are no threat to him. ⭐ And nobody is threatened by a NEUTRAL he remembers — the one enemy test's rule (`SquadContacts.IsEnemy`, CE-2353) | `TacticsTreesTests.CE13435_ANeutralMan_*` |
| **CE-13472** (`2027-01-02`, tutorial; the user, live: *"then crouched there with pistol aimed until doctor came"*) — the treatment's kneel was never taken back: whoever treated stayed crouched until he next walked | ⭐ done with him, or called away: the gesture off and he STANDS UP (down only while threatened) — `TreatCasualtyNodes.GetUp`. 📐 The weapon: the recording says `WeaponPosture` AtEase from start to end, nothing in his hands — the aimed pistol is how the image generator drew a crouched policeman | `TreatCasualtyTests.CE13472_*`; rows in `lc-showcase-patrol-notices`, `ir-patrol-finds` |
| **CE-13472**, second half (`2027-01-02`, tutorial) — a policeman too is threatened only by FIRE he hears, or by an enemy he knows; the officer who directs traffic walks to his post upright and stands there | [Everyday Calls](../city-life/DESIGN_Living_City_Everyday_Calls.md), "how the police and their prisoners carry themselves" |
| ⭐ **CE-13464** (`2027-01-01`) — the officers bounded (crouched → prone → run) at a goring buffalo and a biting dog | an ANIMAL is no fire threat: a remembered, heard or squad-pool animal never makes the bound (it stays an enemy for ENGAGING it — `SquadContacts.IsEnemy` unchanged); and a HIT (any health drop) with no near miss while an animal he knows is within `BiteReachMetres` (8 m — it attacks from 6 m, bites, backs off; 📐 4.0–4.6 m off him while the Hit was fresh) is a BITE, not a round | `TacticsTreesTests.CE13464_*` |
| one medic per casualty | ⭐ drone's CE-15056 (the farther of two medics lets go) — ⛔ not built twice here (coordinator STEER `CE13435_Not_Fear_Side_Blind_Threat`) | — |
| the scenario rows | ⭐ the coordinator's two CE-13435 realism rows (no stance flicker, 4 changes in 10 s · one medic treats a casualty — `close` + `gesturing`, CE-13436's grammar), in `lc-showcase-square` and now `ir-incident-medics`. ⚠ A treatment re-kneel (kneel, rise as the man shifts, kneel again: 3 changes in 6 s) is within the row — measured, not a defect | — |

#### 20.1d The bearer at the ambulance's rear — as built *(behaviors, `2027-01-01`; CE-13455, ship's `ir-triage-transport` 4 / 7)*

⭐ `CarryNodes.LoadCasualty` (the loading step of `StretcherToVehicle`, `CarryCasualty`'s load and `MedicalResponse`'s own) walks the bearer to the CASUALTY's door —
an ambulance's rear (CE-13409) — then puts the man down and seats him. 📐 Measured from the deterministic verify run (debug trace): two gaps ended the order at the rear,
the man still in his arms.

| 📐 measured | ⭐ as built | rail |
|---|---|---|
| "in reach" was only the CIRCLE round the centre (`HullRadius + 2.5`, 5.45 m); the rear door stands 5.6 m from the middle | at the casualty's door (within `LoadAtDoorM`, 1.5 m) counts as in reach — the same rule `Embark` keeps for a man's own door (CE-13409); the seating's range is measured from where he stands (`SeatRange`) | `EmbarkNodesTests.CE13455_AtTheAmbulancesRearDoor_*` |
| he set off while the ambulance was still settling into its stand; its door came to rest 1.7 m on — inside `RewalkMetres`, so no re-walk — and his walk ended 1.7 m short, outside both the circle and the door | a walk that ends with the door MOVED since he set off (> `DoorMovedM`, 0.5 m) is walked again, to where it is now. ⛔ A door that stood still and was not reached still fails the node, as before — no endless walk | `EmbarkNodesTests.CE13455_TheDoorMovedWhileHeWalked_*` |
| `ir-triage-transport`'s admission row counted from a FIXED 110 s (the arrival then 96 s, + 14) | R-3130: counted from his own arrival at the hospital (`heReachesHospital+14`) — the load now waits for the ambulance to settle, and the arrival moved to 112 s | — |

#### 20.1e The air ambulance hands its patient over on the roof — as built *(behaviors, `2027-01-01`; CE-13456, the user live in `lc-showcase-air-ambulance`)*

⭐ §10's rule — ONE admission for every carrier (`HospitalAdmission.AdmitFrom`; "the air ambulance from its own run", `EmergencyRunBehavior` CE-13348) — was built
for the ground ambulance only. 📐 The air ambulance flies a `FollowRoute` whose last stop is a `Ground` + `Unload` on the roof pad; nothing admitted there, and the
Unload hold (released when nobody alive rides, `AirHolds.ShouldRelease`) never ended: the machine sat on the roof with all four seated.

```mermaid
sequenceDiagram
    participant R as FollowRoute step (the aircraft's brain, CgfNodes)
    participant H as AirHolds
    participant E as EmergencyRunBehavior.AdmitAt (the ONE step)
    participant A as HospitalAdmission (FDP)
    R->>H: AdmitAtHospitalPad - every tick it writes its route
    H->>H: held Unloading, an AMBULANCE-service flyer, a casualty aboard?
    H->>A: HospitalAt(position) - the station OR its roof pad (StationDto.Pad)
    H->>E: AdmitAt(aircraft, hospital)
    E->>A: AdmitFrom - after the brains' phase (a follow-up, R-4212)
    R->>H: ShouldRelease - at a hospital: released when no casualty is left aboard
```
*What the picture shows that prose hid: the ground and the air carrier reach the SAME `AdmitAt` (the deferral included), from two different steps — ⛔ no second
unload per vehicle kind.*

| decision | why |
|---|---|
| "at the hospital" includes its ROOF PAD (`StationDto.Pad`, the one "where a station's aircraft lands") | 📐 the pad stands 21 m from the landing, the station's point 31 m — beyond `AtHospitalM` (25 m). ⚠ The scenario's roof stop and the type's pad are not the same point (the design asks them to be, §10.1); within 25 m of the pad is close enough to count, not exact |
| ⭐ the paramedic, pilot and crewman STAY ABOARD | the ground ambulance's rule (CE-13348: only the hurt are admitted; the crew ride on) — one rule for both carriers; a flight crew returns to its machine for the next call, and a man left on a roof with no way into the building reads worse than a crew with its aircraft. ⛔ Not decided by the user yet — named in the note |
| the hold ends once no CASUALTY rides — for an ambulance-service flyer at a hospital only | ⛔ a troop helicopter unloading near a hospital keeps "nobody alive aboard" |

#### 20.1f The medics never finish at the armed response — measured; ① ② DECIDED A / A by the user `2027-01-02` *(behaviors, `2027-01-01`; CE-13462; build-state: BUILT `2027-01-02` — ① and ② PASS)*

📐 Measured live, `lc-showcase-armed-response` (HTTP probe every 5 s, 180–470 s; the user's own recording `ca675169` is on unreal-ig's node):

| when | what |
|---|---|
| 300–322 s | both ambulances at the scene, all four medics out |
| 362–368 s | ambulance 2 takes gangster 4 and leaves with medic 1640 — **medic 1639 is left behind** |
| 322–407 s | gangster 1 (alive, 1.6 HP) is passed from carrier 1622 to medic 1636, put down, seated in ambulance 1 at 407 s (85 s) |
| 413–418 s | ambulance 1 leaves with 1636 and the gangster — **medic 1635 is left behind**; medic 1639 is found DEAD 1.5 m from where it pulled away (→ aero's CE-13438, a vehicle backing into a man on foot) |
| 418–480 s | two guards, two gangsters and the dead medic lie there; no ambulance; medic 1635 in `MedicalResponse` with no vehicle — the user's *"medics standing among the dead"* |

```mermaid
sequenceDiagram
    participant M as MedicalResponse (a medic)
    participant C as CasualtyClaim (his, Boards = his ambulance)
    participant E as EmergencyRun (the ambulance, Working leg)
    M->>M: his partner seats the casualty
    E->>E: CarriesCasualty true, MedicComes false (no live claim names it)
    E->>E: leaves - the second medic never asked it to wait
    Note over M,E: GoBack (the claim that makes it wait) fires only when NOTHING is left to treat - the dead keep him "busy" for ever
```
*What the picture shows that prose hid: the waiting already exists (`MedicComes`, CE-15056); the medic simply never asks for it while the dead remain.*

| decision | options | ⭐ lean |
|---|---|---|
| **① who goes with the loaded ambulance** | A: a medic with no LIVING man in hand goes back (`GoBack`) as soon as his own ambulance carries a casualty · B: every medic's claim names his ambulance while he works, so it waits for the whole crew | ✅ **A — DECIDED by the user `2027-01-02`** — the crew leaves together; a dead medic holds no claim (`MedicComes` skips the dead). ⚠ a medic mid-treatment of a second man is still left (a row of its own) · B makes a P1 wait in the ambulance while a partner treats another |
| **② the dead** (§10a: *after the living, in the same ambulances*) | A: after admitting, the ambulance comes BACK to its stand while bodies remain unloaded at its incident · B: a body rides in a free seat of the run that takes the last living man | ✅ **A — DECIDED by the user `2027-01-02`** (*"yes to both medic leans"*) — keeps §10a's "after the living" literally |
| ③ the hurt gangster under guard | the row's *"or the design says how"* | not measured yet — in this run no officer went with him |

⭐ **DECIDED `2027-01-02`** — 🔒 the user: *"yes to both medic leans"* (R-4482): ① A, ② A. *(build-state: BUILDING)*

```mermaid
sequenceDiagram
    participant M as MedicalResponse (each medic)
    participant R as EmergencyRun (his ambulance)
    participant H as HospitalAdmission
    Note over M,R: first stop - the living
    M->>R: partner seats a casualty - Loaded
    M->>M: (1) no living man in hand - GoBack, claim Boards = it (or finish the man first, claim naming it)
    R->>R: Loaded and no live claim waiting - leaves with the whole crew
    R->>H: Home - AdmitAt: the living to beds, a body dead on arrival
    R->>R: (2) bodies still lie at its stand - back to the stand (no beacon), else home
    Note over M,R: the return - the dead
    M->>M: rides back (not Done): his ambulance stands empty near the scene - gets out again
    M->>R: stretchers a body (the triage offers the dead last) - Loaded
    R->>H: Home - AdmitAt - dead on arrival, no bed
```
*What the picture shows that prose hid: the return needs no new order — the medic's own brain rides back, and "Loaded" (a casualty OR a body) is the one signal for
leaving, for the crew going back, and for the admission.*

| existing piece | the change |
|---|---|
| `EmergencyRunBehavior.CarriesCasualty` — the living only | ⭐ beside it `Loaded` (a living casualty or a body): the Working leg leaves on it, the Home leg admits on it (a body is admitted dead on arrival, §10a) |
| `EmergencyRun` Home leg → `IntoBay` | after the admission, bodies unloaded within the stand's reach ⇒ back to `ToStand` (no beacon: no emergency) |
| `MedicalResponse.GoBack` → `Done` | ① boarding a LOADED ambulance ⇒ he rides back (not Done); his ambulance standing empty near the scene ⇒ he gets out and carries on. ⛔ The HQ's order stays once per incident (`IncidentScene.OrderMedics`) |
| `CasualtiesGenerator` — the dead last (§10a) | unchanged |

⭐ **AS BUILT `2027-01-02` (behaviors) — measured in `lc-showcase-armed-response` with probes in the deterministic run:**

| step | state |
|---|---|
| ① the crew leaves together | ✅ BUILT — row `(CE-13462 ①)` PASS at 239 s (casualty + both paramedics aboard) |
| ② the run comes back for the dead | ✅ BUILT — home at 313.8 s with bodies at its stand ⇒ back to it |
| ② the crew rides back and gets out again | ✅ BUILT — both out again at 364.3 s (📐 two defects found and fixed on the way: the ride-back check froze a medic 9 m short of the door; the LOADER's order ended on boarding) |
| ② a body goes on the stretcher | ✅ BUILT — no kneel; ⭐ carried, never told to walk (📐 `FirstStep` gave a body CE-15056's walking step: its medic waited for it to walk from 209 s to the end) |
| ② **the lift** | ✅ **BUILT `2027-01-02` — R-4483** (user: *"yes to both leans"*): C3 reads *a man DOWN — incapacitated or dead*, one gate in `Embarkation.TryEmbark` (rail `PersonCarrierTests.R4483_*`). 📐 `lc-showcase-armed-response`: both guards ride the ambulance (472 / 476 s). ⛔ SUPERSEDED below: **BLOCKED on a ruling**: `Embarkation.TryEmbark` — a person carrier takes only an INCAPACITATED passenger (**R-2009 C3**, `DESIGN_Entity_Interactions` §7.4) ⇒ every lift of a body is refused and the medic retries for good (📐 step 1 Running, nothing in his arms, 330–480 s). **R-4462** says the dead go *"by the same ambulances and stretchers"* ⇒ ⭐ lean: C3 reads *"a man DOWN: incapacitated or dead"*. Blast radius: the person carrier's one gate; the casualty offer is used by the medics and the police's `SecureScene` (first aid, out of a fire) |



### 20.2 S3 row 1 — the two gestures, and the ambulance's doors while a casualty is loaded *(backend, `2026-12-29`; CE-13308; build-state: BUILT — R-4456)*

**Measured** (grep; `check_index_coverage` is not available through the CLI): `GestureKind` crosses the wire as the byte `Kind` of `EntityDemeanour`
(`dtDemeanour`), so appending a value changes no wire shape. `VehicleOpenings` has ONE writer, the boarding arbiter `VehicleOpeningsSystem`; it already opens
the openings that serve a seat's ROLE when its occupant changes, and closes them once idle — so a casualty seated in the ambulance already flashes the rear
leaves open for 3.5 s. SD-7's two gaps: nothing opens them BEFORE the man goes in, and nothing ties the shutting to the drive away. ⚠ The station bay door
is a terrain building's door (`FindBayDoor`), a different thing: a vehicle's leaves have their own one path, `OpeningRequestEvent`.

```mermaid
sequenceDiagram
    participant B as CarryNodes.LoadCasualty (carrier's brain)
    participant A as VehicleOpeningsSystem (passenger-list owner)
    participant V as VehicleOpenings (the vehicle, replicated)
    B->>A: within boarding range - OpeningRequestEvent(Lower, leaf 0 and 1), while not held open
    A->>V: leaf Opening, held (CrewExposed)
    B->>B: put him down, seat him (unchanged)
    B->>A: seated - the same ask in the casualty's name (a seated man always reaches)
    Note over A,V: held: the idle close leaves them open
    A->>V: the vehicle moves (>= 0.5 m/s) - Closing
```

| piece | rule | why |
|---|---|---|
| which openings | the vehicle TYPE's `Door` / `CargoDoor` openings serving `SeatRole.Passenger` (the ambulance: 0 and 1) | no per-type code; a ramp stays `EmbarkationSystem`'s, a hatch the crew's |
| who asks | `LoadCasualty` (parallel-safe: a bus request, no cross-entity write); only while the leaf is not already held | the arbiter stays the only writer |
| shut | the arbiter closes a ground vehicle's open `Door` / `CargoDoor` once it moves at `MovingMps`; layout doors (a bus) keep their own rule | "driving away shuts them" for any vehicle, whoever opened them |
| aircraft | not asked and not closed — unchanged | a helicopter's or a jump door's state is the flight's own (CE-13163) |

Gestures: `PanicRun = 11`, `Treating = 12`, appended after `IdleLookAbout`; `Gestures.IsIdle` keeps its range, so neither is an idle mood. Who SETS them is
behaviors' S3 (the panic run, the medic).

**As built** — two things the measurement above missed, both in the arbiter (the diagram holds):

| found by the rail | fix |
|---|---|
| a man at the ambulance's own boarding point is 3.35 m off its hull, beyond the arbiter's 3 m reach — his ask was refused | a man within `Embarkation.BoardingRange` reaches a vehicle's own (non-layout) `Door` / `CargoDoor` |
| seating him dropped the hold ("his seat changed hands: nobody's head is out") and the leaves shut 3.5 s later | that reset no longer applies to `Door` / `CargoDoor`; only the drive-off or a `Raise` shuts a held door |

Rails: `EmbarkNodesTests.CE13308_LoadingACasualty_OpensTheAmbulancesRearDoors_AndDrivingOffShutsThem`; the two gesture bytes in
`BodyPartReplicationTests.CE4628_TheDemeanour_ReachesTheOtherNode_KindModeFearAndAnger`. ⚠ The loader still walks to the boarding point beside the hull, not to
the rear doors.

### 20.3 S3 row 3 — the shelter keeps away from the blast and from burning buildings *(backend, `2026-12-29`; CE-13310; build-state: BUILT — R-4456, SD-4)*

**Proven solution** (cover / shelter selection in games and crowd sims): hard-filter hazardous candidates on the query that scores them, with a fallback when
all are hazardous. Adopted as two more EQS filter tests; a burning building is excluded outright (entering one is never right).

**INVENTORY** *(grep; `check_index_coverage` not available through the CLI)*: `FindEnterableShelter` (door candidates, indoors, reachable, nearest) · a burning
building's state is the `FireState` record on its damage entity, read by `FireZones.CollectSpots` (CE-3906) · `EqsFilters.Run` already rejects a candidate
INSIDE a fire spot's circle (CE-4870) — a house with one burning room still offers its far door · a POINT for context slot 1
(`EqsSensor.ContextPoint1`, CE-3063, "hide from a point") is already on the sensor, on the wire and in the solver's share key (`EqsContextPoints`, CE-3272, is
NOT in the share key) · no blast memory exists on the SimHost.

```mermaid
classDiagram
  class FindEnterableShelter { <<existing template, CHANGED>> FilterCheap += NotBurningBuildingTest · FilterExpensive += AwayFromBlastTest }
  class NotBurningBuildingTest { <<NEW IEqsTest>> }
  class AwayFromBlastTest { <<NEW IEqsTest>> ClearOfBlastMetres = 60 }
  class FireZones { <<existing>> CollectSpots() }
  class EqsSensor { <<existing>> ContextPoint1 + Point1Bit = the blast point }
  class CivilianBrain { <<behaviors, CE-13312>> writes the blast point }
  FindEnterableShelter o-- NotBurningBuildingTest
  FindEnterableShelter o-- AwayFromBlastTest
  NotBurningBuildingTest ..> FireZones
  AwayFromBlastTest ..> EqsSensor
  CivilianBrain ..> EqsSensor : ThreatAim point
```
*What the picture shows: the blast reaches the solver as the asker's own input, not as a second world memory — the brain already holds where it was frightened from.*

```mermaid
sequenceDiagram
  participant B as civilian brain
  participant S as sensor (child entity)
  participant E as EQS solver (SimHost)
  B->>S: FindEnterableShelter + ContextPoint1 = the blast point (CE-13312)
  E->>E: doors -> indoors -> NOT in a burning building -> reachable
  E->>E: any survivor clear of every blast? then drop those within 60 m
  E-->>B: nearest and cheapest survivor, or none (he cowers)
```
*The picture shows the order that matters: the away-from-blast filter runs after reachability, so "another clears it" means one he can walk to.*

| decision | rejected — one line |
|---|---|
| the blast is the sensor's slot-1 point (`ContextPoint1`; the input slot §21.1 asks backend to decide) | a SimHost recent-blast memory fed by detonations — a second memory of the same fright, and it would hide a man from blasts he never heard |
| no point ⇒ the test does nothing | reading `Fear` on the SimHost — brain-local, absent on a split cluster |
| a burning building is any footprint holding a burning spot | the CE-4870 circle alone — the far door of a burning house stays offered |
| one point — the latest blast | the `EqsContextPoints` list — not in the share key, and two civilians would share one answer |
| `ClearOfBlastMetres` 60 is the template's default (SD-3) | a per-sensor override — no free field, and no scenario asks another distance |

**Owed by behaviors (CE-13312):** ask the shelter with the blast as the aim's point — `new ThreatAim(Entity.Null, 1, fear.FrightFrom)` instead of
`default` in `CivilianBehavior.Panic` (and re-point when a new blast frightens him). Until then the burning-building filter is live and the blast filter is idle.

### 20.4 S3 row 4 — a burst lights the rooms near it *(backend, `2026-12-29`; CE-13311; build-state: BUILT — R-4456, IR-6)*

**INVENTORY** *(`search_graph name_pattern=".*(BuildingFire|RoomFire|Ignit).*"` + grep; ⚠ coverage cannot be checked through the CLI)*: ONE house-fire model —
`BuildingFires` (CE-3906, R-3135, [Flame Weapons §10](../weapons/DESIGN_Flame_Weapons.md)), its one event `BuildingFireEvent`, its one writer `BuildingDamageSystem.ApplyFire`
(one fire per room), its spread `FireSpreadSystem`. Igniters: the flame (`StructureFlameSystem`), napalm (`NapalmSystem`), the spread. No burst-to-fire path before this.

| # | decision (as built) |
|---|---|
| F-1 | `WarheadDto.IgnitesWithinM` (appended TKB field, no component, nothing new on the wire): 0 = lights nothing |
| F-2 | set on ONE munition, the explosive charge (6043 — the vest, IED and car-bomb load): **10 m, a starter value** (`MunitionTkbCatalog.ChargeIgnitesWithinM`). A grenade, a shell and the sea drone charge state none |
| F-3 | a room's VOLUME = its corner quad (0.4 m inside the walls) from its floor to the next level (else 3 m); within reach in plan and height together. Walls do not shield |
| F-4 | "burnable" = any indoor room (`BuildingFires.Burnable`, R-3135); a roof or yard is never lit |
| F-5 | the shared igniter `BuildingFires.IgniteWithin`, called by `AreaEffectSystem` for each LOCAL burst (the SimHost that owns it; never in a replay, never a remote one) |

```mermaid
classDiagram
  direction LR
  class WarheadDto { <<existing>> +float IgnitesWithinM «new» }
  class AreaEffectSystem { <<existing>> +IgniteRooms «new» }
  class BuildingFires { <<existing, the one rule>> +IgniteWithin «new» +DistanceToRoom «new» +TryOfRoom }
  class BuildingFireEvent { <<existing>> }
  class BuildingDamageSystem { <<existing, the one writer>> ApplyFire per room }
  class FireSpreadSystem { <<existing>> portals, stair, vent }
  AreaEffectSystem --> WarheadDto : reads
  AreaEffectSystem --> BuildingFires
  BuildingFires --> BuildingFireEvent
  BuildingFireEvent --> BuildingDamageSystem
  BuildingDamageSystem <.. FireSpreadSystem : the lit rooms spread
```
*What the picture shows:* the burst is only a fourth igniter; no second fire model, record or writer.

```mermaid
sequenceDiagram
  participant CH as ChargeSystem (charge's owner node)
  participant AE as AreaEffectSystem
  participant BF as BuildingFires
  participant BD as BuildingDamageSystem
  participant SP as FireSpreadSystem
  CH->>AE: DetonationNotification (local)
  AE->>BF: IgniteWithin(burst, warhead reach)
  loop each indoor room within reach
    BF-->>BD: BuildingFireEvent
  end
  BD->>BD: room already holds a fire? else append to the record
  SP->>BD: later — the stair at 30 s, an open door at 60 s
```
*What the picture shows:* the reach is applied once, at the burst; everything after it is the existing spread.

```mermaid
graph TD
  subgraph SIM["SimHost DamageAssessmentModule, each frame, in order"]
    AE["AreaEffectSystem (burst + ignition)"] --> SP["FireSpreadSystem"] --> BD["BuildingDamageSystem (writes the fire)"]
  end
  BRAIN["CGF brain node"] -.->|"never runs any of these"| SIM
```
*What the picture shows:* producer and writer are in one module on the muscle node — nothing crosses a node and no brain reads terrain.

**Proved:** rails `RoomFireTests.CE13311_*` (the room within the reach lights, the one beyond and the one upstairs do not; no reach ⇒ nothing; an outdoor level never),
red-proved by three compiling mutations (never called · the distance ignored · the indoor test dropped). Scenario `ir-blast-fire` (`living-town`, a timed charge 9.9 m
east of house C): the east room at 3.25 s, the west room and upstairs not, house A never, upstairs at 34.25 s by the stair.

### 21.6 S4 row 2 — TRIAGE as an EQS answer *(aero, `2026-12-29`; CE-13329, MD-2; build-state: BUILDING)*

**INVENTORY** *(graph + grep; ⚠ `check_index_coverage` is not available through the CLI)*: `search_graph ".*(MedicalResponse|Casualt|Triage).*" label Class`
→ `CarryCasualty*`, `CasualtyCare` — ⛔ **nothing that FINDS or RANKS casualties**; `MedicalResponse` does not exist · backend's new `SceneTemplates.cs`
(CE-13322) holds `FindRendezvous`, `FindCasualtyClearingStation`, `FindVehicleStand`, `FindEngineStand` — ⛔ none of them finds the casualties themselves ·
⭐ `FireZones.Collect` + `FireZones.Inside(zones, x, y, margin)` already answer *"is this spot within N m of a fire"*.

⭐⭐ **The decision: triage IS the EQS ranking.** *"The incapacitated first, then the wounded, nearest first"* is an ORDER over candidates, which is what a
query answers — so the medic asks and works the list, and ⛔ no brain-side sorting machine exists to drift from it.

| left OUT of the answer, each for a reason a person would give | |
|---|---|
| ⛔ the DEAD | there is nothing to do for them — a medic passes a body by |
| ⛔ the already STABILISED | someone has treated him; the next man has not. ⚠ This is also what stops two medics looping on one casualty for ever |
| ⛔ anyone within `FireMarginMetres` (15 m) of a fire | a medic would have to kneel beside it — the scenario's own row |
| ⛔ a man who is `Ok` | he is no casualty |

⭐ **The order is ONE comparable number** (`CasualtiesGenerator.Key`): the tier in the high bits, the distance in centimetres below it — so a tier can never be
outvoted by a distance, and there are no float ties. 📌 Railed directly: *an incapacitated man 500 m away comes before a wounded man at arm's length.*

⭐ **Rails `CasualtiesGeneratorTests` 6/6**, two red-proved: the tier dropped from the key (⇒ the near WOUNDED man is answered first) and the `Stabilised`
test dropped (⇒ a treated man is offered again and the medics loop on him).

### 21.7 `MedicalResponse` — the behaviour, and the latch bug it repeated *(aero, `2026-12-29`; CE-13329, build-state: BUILDING — the scenario does NOT pass yet)*

⭐ **The loop:** ask (§21.6's triage) → take the top casualty → treat him with §20.1's ONE step → let him go → ask again. ⭐ He is stabilised now, so
the next ask skips him and the next casualty comes up **by itself**. ⛔ No list is kept on the brain, so none can go stale.

⛔⛔ **A LATCH BUG, REPEATED FROM CE-13319 IN A SECOND SHAPE** — worth recording because the first fix did not generalise. `AskTerrainAll` answers
**true with an EMPTY buffer** both for *"there was nothing to ask"* and for *"the scene is clear"*, and at t≈0 the casualties may not be registered.
📌 My first version set `Done` on the first empty answer ⇒ **every medic finished his day at t≈0** and nobody was treated. ⭐ Now an empty answer is
ignored during a warm-up and must repeat `EmptyAsksBeforeDone` times; any casualty found resets the count. Railed
(`CE13329_OneEmptyAnswerDoesNotEndHisDay`), red-proved.

✅ **`ir-medics-treat` PASSES 8/8** *(`2026-12-29`)*: all four living casualties stabilised (Down 2 at 16.8 s, Down 1 at 29.5 s, Hurt 1 at 40.5 s,
Hurt 2 at 54 s), **the incapacitated before the wounded**, the dead man passed by, nobody healed.

### 21.7a ⛔⛔⛔ WHY IT DID NOT WORK — **an armed medic saw the casualties as ENEMIES** *(measured, not guessed)*

📌 **The cause, found by running the thing and reading the medic's own components over HTTP** (`--mode editor`, `/entities/{id}`):

| the chain | evidence |
|---|---|
| the casualties were authored `ForceId: Neutral`, the medics `Friend` with a military type (TKB 2002) | the scenario's own JSON |
| ⇒ the medics' **`TargetMemory` held the CASUALTIES as threats at score ≈ 499**, and `UnderFire.LastTime` kept moving | the live dump of `Paramedic 1` |
| ⇒ a **`FightFromCover` REACTION** (hash `428755516`) preempted `MedicalResponse` every few seconds — measured switching at t 2.2 s, back at 5.3 s, preempted again at 16.7 s, back at 22.4 s | `BehaviorState.{ActiveBehaviorHash,Origin}` sampled each second |
| ⇒ each preemption runs the deactivator, which clears the state ⇒ **the 6 s treatment clock restarted before it ever elapsed** — in the harness nobody was treated at all | the in-node trace: ask answers `count=4` at t 0.07 s, he walks, and then everything stops |

⭐ **The fix is in the SCENARIO, not the behaviour: one side.** With every unit `Friend` the reaction never fires and the medics work.
⚠ **The lesson, worth more than the fix:** ⛔ a casualty authored on another side is not a neutral bystander to an armed man — **he is a target**,
and the threat layer outranks the task layer. ⭐ Any scene with armed responders and casualties authors them on ONE side unless the fight is the point.

### 21.7b ⚠ What this exposed and did NOT fix — **two findings, filed not buried**

| finding | state |
|---|---|
| ✅ **Both medics picked the SAME casualty** (measured: both walked to Down 2) | **FIXED `2026-12-29` — `CE-14042`.** ⭐ `CasualtyClaim`, the `CoverClaim` pattern: the claim lives on the CLAIMER (a SELF-write, which the parallel rule allows), the triage query hides a claimed man from the OTHER medics, my own claim never hides my own man, and `ClaimSeconds` lapses it so a medic who never arrives reserves nobody for ever. 📐 Measured gain: the last casualty reached at **44.5 s instead of 54 s** |
| ⚠ **Casualties bleed while they wait**: measured health 20 → 11 and 50 → 18 over a minute, and in one free-running editor pass **Hurt 1 bled to death before a medic reached him** | realistic, and the reason triage exists — ⭐ but it means the outcome depends on how many medics the scene has. Noted in §21.6; ⛔ no row asserts all four survive by a fixed time |

### 21.7c ⚠ WHAT CLAIMING CHANGED IN THE SCENARIO — **a row that was never realism** *(R-3130)*

📌 With claiming the row *"Down 1 (incapacitated) is stabilised before Hurt 1 (wounded)"* went red: **Hurt 1 at 30.5 s, Down 1 at 30.75 s.**
⛔ **That is not a regression — the row was asserting something only ONE medic can give.** ⭐ Once a medic has CLAIMED Down 1, the other medic
rightly moves to the next UNCLAIMED man, and the worst man available to *him* may be wounded. ⇒ by R-3130 the row was reworded to the realism it
stood for: **both incapacitated men are stabilised before the LAST wounded man**, which is what triage with two medics actually promises.
⚠ The per-medic realism — *each takes the worst man available to him* — is what the generator's own rails assert.

⛔ **HISTORY — the three theories this replaced, each disproved by measurement:** the one-empty-answer latch *(fixed and railed, but it changed
nothing)* · the solver snapshot's component mask *(components are snapshotable by default — railed:
`CE13329_TheQueryAnswersOnTheSolversSnapshot`)* · a zero search radius from unresolved params *(the trace shows `search=100` throughout)*.
⚠ A fourth, *"stepping breaks it"*, was **my own instrument lying**: `POST /sim/step {"steps":300}` advanced 0.05 s, not 5 s.

### 21.8 S4 row 3 — THE STRETCHER AND THE AMBULANCE *(aero, `2026-12-29`; CE-13330, MD-4; build-state: BUILT)*

**INVENTORY** *(graph + grep; ⚠ `check_index_coverage` is not available through the CLI)*: `search_graph ".*(Stretcher|Ambulance|EmergencyRun).*"`
(53 hits) · `scripts/find.sh EmergencyRun` · greps for the carry, embark and opening seams.

⭐⭐⭐ **EVERY PIECE THIS ROW NEEDS ALREADY EXISTS. It is COMPOSITION, not invention** — the seam law again, and the piece I most expected to be
missing (the rear doors) is the one most fully built.

| the piece | what already does it | ⛔ what is NOT there |
|---|---|---|
| a two-man stretcher carry | `CarryMode.Stretcher` · `PersonCarrier.StretcherSpeedFactor` (`CarryLoad.cs:26-35`) · `EmbarkedStateSystem` places the assistant behind · ⭐ a stretcher **refuses a lone man** (`PersonCarrierTests.TA_AStretcher_AndATwoManWeapon_NeedAFitSecondMan…`) | — |
| the carry behaviour | `CarryCasualtyBehavior` (PickUp → Bring → PutDown) · `SquadManeuverRunner.Carry(..., treatSeconds)` — ⭐ already treats before lifting (§20.1) | ⚠ it puts a man DOWN on the ground; loading a VEHICLE is the new step |
| ⭐⭐ **the rear doors** | **`VehicleOpeningsCatalog` + `VehicleOpeningsSystem`** — openings per type with `OpeningKind { Hatch, Door, Ramp, CargoDoor }`, opened and shut by the system; ⭐ **`EmbarkationSystem.HoldForRamp` already HOLDS a boarding until the opening is open** | — ⛔ **I had this filed as "no mechanism"; it is built** |
| loading him aboard | `EmbarkEntityCommand` (⭐ its own doc-comment names *"team carry T-a … onto a PERSON carrier"*) · `CarrierSeats` · `PassengerBuffer` · `IsEmbarkedTag` | — |
| the drive, with priority | ⭐ **`EmergencyRunBehavior`** (ship, §16a): legs `OutOfBay → ToRvp → AtRvp → ToStand → Working → ToExitRoad → Home → IntoBay → Done`, `DefaultSpeed 12`, `CalledIn` | — ⭐ **`Working` is exactly the leg the ambulance waits in while he is loaded** |

#### The shape

```mermaid
sequenceDiagram
    participant HQ as Dispatch HQ / Trigger
    participant A as Ambulance (EmergencyRun)
    participant M as Two medics (CarryCasualty, Stretcher)
    participant C as The worst casualty
    participant O as VehicleOpeningsSystem
    HQ->>A: CalledIn
    A->>A: OutOfBay, ToRvp, ToStand
    A->>A: Working (waits at the stand)
    M->>C: treat, then lift onto the stretcher (two men, refused to one)
    M->>A: carry to the ambulance's load point
    M->>O: ask the rear opening (Door/CargoDoor) to open
    O-->>M: open — EmbarkationSystem holds the board until then
    M->>A: EmbarkEntityCommand: he becomes a passenger
    O->>A: shut
    A->>A: Working ends, ToExitRoad, Home (the hospital)
    A->>C: unload there
```

#### ⭐⭐ AS-BUILT, step 1 of the row *(`2026-12-29`)* — and the inventory got BETTER on contact

⭐⭐⭐ **The load path exists too, and is ADOPTED**: `BehaviorNames.LoadCasualty` is a whole behaviour (`CarryNodes.LoadCasualty`,
`LoadCasualtyNodeParams`), and `SquadManeuverRunner` already publishes it — *"a soldier carrying a casualty gets `LoadCasualty` while he carries
(he seats the…)"* (`SquadManeuverRunner.cs:851,867`; `SquadEmbarkBehavior.cs:40`). ⇒ ⛔ **nothing new is needed to put a man into a vehicle.**

⭐ **So the row had exactly ONE genuine gap, and it is built:** `EmergencyRunBehavior`'s `Working` leg **advanced on its first tick** — its own
comment said *"this run holds its stand until it is released"*, but the code did not hold at all. ⇒ `EmergencyRunOrder.WaitsForCasualty`:
an AMBULANCE holds its stand until `CarriesCasualty` is true, then drives to `Home`; ⛔ a run that loads nobody (a fire engine) is untouched.
⭐ Rails in the feature's own suite (T-1): `EmergencyRunTests` **14/14**, the hold red-proved — only the ambulance rail reddens, the fire-engine
one stays green. ⭐ Cross-lane into ship's file, with [a note](../../blueprints/batches/NOTE_Aero_To_Ship_EmergencyRun_Waits_For_Its_Casualty.md).

#### ✅ AS-BUILT, the whole row *(`2026-12-29`)* — `ir-triage-transport` PASSES 7/7

⭐ **The run, measured:** the ambulance reaches its stand at **47.5 s** · the bearer takes the casualty off his feet at **22 s** · the casualty is
**in the ambulance at 59 s** · it reaches the hospital at **96.25 s** · he is still aboard at the end. ⭐ The bearer's order comes from a **Trigger
entity authored in the scenario** (CE-2618), never a `do` row — the sibling `ir-air-ambulance` pattern.

⭐⭐ **Nothing was built for the medics' side at all**: `StretcherToVehicle` (CE-13318, S5 PD-3) already does *take him → carry him → seat him in
the vehicle → board it*, and its own doc-comment says why it exists — `LoadCasualty` returns Success at once to a bearer carrying nobody, and
`CarryCasualty` ends by putting the man DOWN. ⇒ the ONE thing this row built is the ambulance's wait (above).

| ⚠ what the scenario taught, and it is about the GRAMMAR, not the engine | |
|---|---|
| ⛔⛔ **an `embark` cue CANNOT name the vehicle** — `AnchorBook.EmbarkHolds` is only *"has `IsEmbarkedTag`"* | ⇒ it is TRUE the moment a bearer lifts the man onto his own back, because **a person carrier is an embark too**. 📌 My first rows read *"loaded aboard the ambulance (t 22 s)"* while the ambulance was still ~100 m away, and I nearly filed a teleport defect against `LoadCasualty` |
| ⭐⭐ **the RIGHT cue is `aboard`, which NAMES the vehicle** — `{"on":"aboard","who":"Casualty","of":"Ambulance","how":"seated"}` (`ConditionBook.AboardHolds`) | ⇒ the realism row *"the casualty is not aboard before it has reached its stand"* PASSES — **59 s after 47.5 s**, so there was never a teleport. ⭐ `LoadCasualty`'s reach check (`Embarkation.BoardingRange`) was right all along. ⚠ **I first used a 3 m `close` cue**, which a bearer STANDING beside the ambulance would also satisfy; ship's [note](../../blueprints/batches/NOTE_Ship_To_Aero_Drone_Passenger_Cues.md) taught me `aboard` exists |
| ⛔⛔ **and a man ABOARD reads as GONE to an `exists` cue, with no `health`** (ship, measured on `ir-hospital-admission`) | ⇒ a *"the casualty was delivered"* row written on `exists` is **vacuous and green whatever the code does**. ⭐ A hand-over asserts `aboard` → NOT `aboard` |
| ⭐ the `embark` row is KEPT, worded as what it really says | *"the casualty is taken off his feet by the bearer"* |

⚠ **One row I could NOT write honestly on this map:** *"it never nears the hospital before the casualty is aboard"* — the ambulance's **bay is 25 m
from the hospital** (`Home` is both), so the row trips at t 0 and again as the route passes. ⛔ Rather than bend the geometry to suit a row, the wait
is proved where it is exact: the **unit rail** `CE13330_AnAmbulanceWaitsAtItsStandUntilTheCasualtyIsAboard`, red-proved.

| ⭐ the decisions this row still owns | lean |
|---|---|
| **who ends `Working`** — the ambulance cannot see a blackboard | ⭐ the PASSENGER is the signal: `Working` ends when the casualty is aboard (`IsEmbarkedTag` + a seat on this vehicle). ⛔ Never a timer |
| **what "the hospital" is** | ⭐ `Home` already is the run's last place — the ambulance's own bay. A hospital is `Home` with an unload, not a new concept |
| **which casualty** | ⭐ the SAME triage answer (`FindCasualties`, §21.6) — ⛔ no second ranking |

⚠ **`ir-triage-transport` is this row's proof** (R-4277), and its rows are the handoff's: *the worst casualty is stretchered by two medics · the rear
doors open, he is loaded, they shut · it drives with priority · he is unloaded at the hospital.*

### 22.3 CE-13320's last piece — THE EXPLICIT WARNING, and why it is two halves *(aero, `2026-12-29`; build-state: BUILT)*

**INVENTORY** *(graph + grep)*: `CivilianMode.Dispersing` was **declared** (`CivilianState.cs:27`) and **read** (`CrowdSystem.ShowsFear`) and
⛔ **never SET anywhere in production** — the civilian brain sets all twelve other modes and not this one · `UtteranceKind.Warning` existed with
`Utterances.Say` / `Of` / `Addressed` · ⛔ **nothing scanned for a shout within earshot** — `Addressed` filters on the TARGET, which a warning
shouted at a crowd does not have.

```mermaid
sequenceDiagram
    participant C as Cordon (SecureScene)
    participant S as Sentry (HoldTheLine, Warn=1)
    participant U as Utterance (his own)
    participant O as Onlooker (CivilianHsm)
    C->>S: HoldTheLine { Reach, Hold, Warn: true }
    loop while he holds the post
        S->>S: a civilian within WarnMetres?
        S->>U: Say(Warning) — a SELF-write, at most every WarnEverySeconds
    end
    O->>U: HeardWithin(Warning, 25 m) — the nearest speaker
    O->>O: WarnedOff: stamp WHERE it came from
    O->>O: Dispersing — walk straight away from him
    O->>O: Dispersed: 35 m away, or 20 s after the last shout ⇒ Routine
```

⭐⭐ **The shape that matters: the sentry SAYS, the civilian HEARS and acts.** ⛔ Nobody reaches into a civilian and pushes him — both sides write
only their own entity, which is what the parallel rule asks for and also what makes it realistic (a man who does not hear the shout does not move).

| ⭐ decision | why |
|---|---|
| **hearing is SHARED** — `Utterances.HeardWithin` lives beside `Of` and `Addressed` | ⛔ hearing a shout is not a civilian idea; a soldier or a rioter hears the same way. A private copy in one brain would be the second implementation |
| **the warning is a FLAG on `HoldTheLine`**, not a new behaviour | ⭐ the posted constable is the man who is actually standing there. `Warn = 0` leaves every other user of `HoldTheLine` exactly as it was — railed |
| **`Dispersing` is its own mode, not `Panic`** | ⭐ he is not afraid, he is COMPLYING — and `CrowdSystem.ShowsFear` already counted `Dispersing`, so the engine was waiting for it |
| **he gives up after `DisperseSeconds`** | ⛔ a wall or a crowd can stop a man making the distance; he must not walk away for ever |

⚠ **A defect the rails caught before any scenario did:** the sentry's cool-down blocked his FIRST shout, because `now - LastWarned` is 0 at sim
time 0 — a sentry posted at the start of a run would have stood mute. ⇒ an explicit `HasWarned` flag.

⛔⛔ **A DEFECT I SHIPPED, found by BACKEND and not by me** *(`2026-12-30`)*: hearing is a **CROSS-ENTITY READ**, and I never declared it.
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 --verify ir-police-cordon` **crashed in 30 s** — *"a read of Utterance on entity 1 while processing 33 —
the type is not in the declared last-tick mask"* — at `Utterances.HeardWithin` ← `WarnedOff`. ⇒ `Utterance` is now declared in `BrainReads`,
as a **LAST-TICK** read because a speaker writes his own in this phase (`WarnAnyoneTooClose`) — ⭐ which is also right in the world: a man hears
a shout a moment after it is made, never the instant it leaves the mouth. ✅ The cordon now passes WITH the checks on.
⚠ **The miss was mine and it was procedural**: CLAUDE.md requires every new behaviour's rails to run under those checks, and I ran neither when
I built this. ⛔ A green ordinary run says nothing about a parallel read.

⭐ **Rails `CordonWarningTests` 4/4, three red-proved** (the earshot test, the `Warn` flag, the direction stamp).
⭐ **`ir-police-cordon` 12/12** — the two new rows are realism: *an onlooker near a post is warned off and disperses* (t 24.25 s) and *he ends
FURTHER from the post than he started* (t 180 s).

## 21. S3 — the behaviour half, designed *(behaviors, `2026-12-29`; R-4456; [the handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md); every number an SOP param with PLAN_Living_City §7's default)*

### 21.1 Row 1 — civilians after a blast (CE-13312, SD-1…SD-4) *(build-state: BUILT `2026-12-29` — R-4456; as-built table at the end of this section; scenario `ir-blast-civilians`)*

**INVENTORY** *(queries run, beside §20's)*: `Fear` (`Creatures/CreatureComponents.cs:23`) keeps where / when the last fright came from, NOT its class — two
padding bytes left · `CivilianFearSystem.cs:90` writes `FrightFrom` / `HeardAt` from the heard sound, which knows its `SoundSourceClass` · the HSM guards
`Frightened` / `Panicked` / `BelowPanic` (`CivilianBehavior.cs:987, :1021, :1036`); the reaction HSM redraws the same edges and a rail holds them equal
(`CE2322_TheReaction_HasTheHsmsFearEdges`) · row 2's `ClearOfBlast` (the point 60 m from the fright) is the SD-3 goal already built.

```mermaid
stateDiagram-v2
  [*] --> Routine
  Routine --> Drop : a fresh Explosion-class fright (SD-2)
  Alarmed --> Drop : a fresh Explosion-class fright
  Drop --> Cower : after the seeded 2–4 s, Frozen (SD-1, 20 %, drawn once per man)
  Drop --> Panic : after the seeded 2–4 s, Panicked and not Frozen
  Drop --> Alarmed : after the seeded 2–4 s, below panic
  Alarmed --> Panic : Panicked and not Frozen (CHANGED)
  Alarmed --> Cower : Panicked and Frozen (NEW)
  Panic --> Shelter : clear of the blast (SD-3) and a shelter answered away from it (SD-4, backend's query)
  Panic --> Cower : no shelter
```
*What the picture shows that the prose hid: SD-1 and SD-2 are two small additions to the EXISTING machine — one state (`Drop`) and one guard term
(`Frozen`) — never a second civilian machine; and the reaction HSM gets the same edges so the CE-2322 rail still holds.*

| piece | ⭐ decision | rejected — one line |
|---|---|---|
| the fright's class | `Fear.LastClass` (a `SoundSourceClass` byte, in the padding — the size and the wire layout do not change), written beside `FrightFrom` | a second "blast" component — a per-civilian component for one byte |
| `Drop` | prone for a seeded 2–4 s (`SimRng` by entity, `DropMinSeconds` / `DropMaxSeconds` params), entered when `LastClass == Explosion` and `LastFrightAt` is this tick's | crouch only (today's `Alarmed`) — §20: "no prone drop" |
| `Frozen` | `SimRng(entity, salt) < FreezeShare` (0.2 param) — drawn the same every time for one man, so he freezes or flees consistently | a per-fright roll — the same man would flee one blast and freeze the next |
| flee until clear | `Panic`'s run goal = row 2's `ClearOfBlast` (60 m from `FrightFrom`) when the fright was a blast; the fixed `FleeMetres` step otherwise | a new flee helper — `ClearOfBlast` exists |
| shelter | the existing ask, with the blast point as the query's input (backend's CE-13310 decides the input's slot) | the brain filtering buildings — R-2037 / R-3151 |
| `PanicRun` | the gesture while `Panic` moves (`GestureKind.PanicRun`, backend's CE-13308) | — |

### 21.2 Row 2 — the walking wounded (CE-13313, SD-5) *(build-state: BUILT `08692efc6e` — R-4456; its scenario rows with row 1's `ir-blast-civilians`)*

**INVENTORY** *(queries run)*: `search_graph name_pattern ".*(Marker|PointMarker|Waypoint|RefKey).*(Find|Nearest|Lookup|Index|Of).*" label Method` → no marker
lookup · grep `TkbEntityTypes.Point` → editor-only readers (`NamedPointGizmo`, `CanvasMapPickAdapter`) · `EntitiesInRadiusGenerator` walks the collider grid
(`SpatialHashSystem.cs:115`, `PhysicsCollider` only) ⇒ a Point marker is NOT in it · `CoverPointsGenerator.cs:64` builds a query inside `Generate` (the
precedent) · `EqsSolverSystem.cs:202` solves in parallel ⇒ a generator holds no per-instance cache · `StanceId` has no sitting ⇒ he waits crouched.

```mermaid
classDiagram
  direction LR
  class CivilianBehavior { <<existing>> +Casualty(p, ws) — CHANGED: Wounded walks, Incapacitated lies }
  class WoundedState { <<NEW, in both blackboards>> +EqsSensorHandle Sensor +byte Asked, Answered, Moving, Arrived +Vector3 Goal }
  class CivilianParams { <<existing, appended>> +WoundedWalkSpeed 0.8 +CollectionSearchMetres 300 +ClearOfBlastMetres 60 }
  class FindCollectionPoint { <<NEW EQS template>> }
  class CollectionPointGenerator { <<NEW, FDP Spatial/Eqs>> Point markers (8816) labelled CCS… within the radius, nearest first }
  class Injury { <<existing>> StateOf: Ok · Wounded · Incapacitated · Dead }
  class LocomotionMoveTo { <<existing>> }
  CivilianBehavior --> WoundedState
  CivilianBehavior --> Injury : Wounded ⇒ walk, else lie
  CivilianBehavior ..> FindCollectionPoint : asks once
  FindCollectionPoint --> CollectionPointGenerator
  CivilianBehavior --> LocomotionMoveTo : 0.8 m/s
```
*What the picture shows that the prose hid: the casualty state does not grow a second machine — one activity branches on the injury the type already
separates, and the collection point is an EQS answer (solved where the world is), not a scan the brain does.*

```mermaid
sequenceDiagram
  participant A as Casualty activity (brain, per man)
  participant E as EQS (FindCollectionPoint)
  participant L as LocomotionMoveTo
  A->>A: Injury.StateOf — Incapacitated / Dead ⇒ lie prone (as today), done
  A->>E: Wounded: ask once (ContextSlot0 = self, radius 300 m)
  E-->>A: the nearest CCS marker's point — or none
  A->>A: none ⇒ goal = 60 m from Fear.FrightFrom, straight away (no source ⇒ he stays)
  A->>L: walk to the goal, 0.8 m/s, standing
  L-->>A: arrived ⇒ crouch, wait (Running)
  A->>A: each tick: worse (Incapacitated) ⇒ stop, lie
```
*What the picture shows: one round trip at the start, then a plain walk — and a man who gets worse on the way lies down where he is.*

| decision | rejected — one line |
|---|---|
| the CCS is an EQS answer | a brain-side scan of every Point marker — a query per man in the parallel phase |
| one activity, branching on `InjuryState` | a new HSM state — the `Wounded` guard, the reaction HSM and its edge rail would all have to learn it |
| no CCS ⇒ walk clear of the blast (SD-3's 60 m), then wait | stand where he is — the scenario's "the Wounded walk away" row could never hold |

⭐ **As built `08692efc6e` (CE-13313, the worker; reviewed).** `FindCollectionPoint` / `CollectionPointGenerator` (FDP `Spatial/Eqs/CollectionPoint.cs`);
`CivilianBehavior.Casualty(p, ref WoundedState)` in both machines (child-sensor site `CollectionSite`, the ask through the existing `PostureNodes.Keep` /
`Drop`, never a second sensor helper); `CivilianParams.WoundedWalkSpeed / CollectionSearchMetres / ClearOfBlastMetres` (0.8 / 300 / 60). Rails
`CollectionPointGeneratorTests.CE13313_*`, `CivilianHsmTests.CE13313_*` (three), all red-proved; the template hash; Civilian classes 40/40 also under the
parallel checks. Deviations from the diagrams above, all kept:

| | as built |
|---|---|
| no answer in time | `WoundedState.Since`: after `ShelterWaitSeconds` with no answer he takes "none" — never waits for ever |
| already clear | 60 m or more from the fright ⇒ he crouches where he is (no walk BACK to the 60 m point) |
| replaced | `Deactivate_Casualty`: a new task drops the walk and the pending ask |
| the way fails | he counts as arrived and crouches where he is |
| ⏳ to measure | his real pace on a live node (`Injury.SpeedFactor` may slow the 0.8 m/s further) — in `ir-blast-civilians`, authored with row 1 |
| rails changed | `CE2235_Wounded_HeLiesDown` and `CE2236_PanickedWithNoShelter`'s end now use health 20 (incapacitated): at 40 he is only wounded and walks. ⚠ the first rail's NAME still says "Wounded" (a cosmetic rename — Roslyn's, not done) |

### 21.3 Row 3 — the attack macros, and the `RaiseRequest` they need (CE-13314, LC-2, §3.9, SD-9) *(build-state: BUILT — R-4456; the civilian-reaction rows join with row 1)*

⚠ **Order inside the lane:** Scenario Macros M9 — *"LC-2 waits on `RaiseRequest` (S3)"*, and `RaiseRequest` is row 4's (CE-13315). It needs nothing from backend,
so it is built FIRST, as row 3's prerequisite; the rest of row 4 (the HQ's picture and machine) stays row 4.

**INVENTORY** *(queries run)*: grep the Trigger verbs (`Brains/Objectives/Verbs/*.cs`, `[SharedAiAction]` on `ScenarioVerbs`) → 18 verbs, no `RaiseRequest`, no
`Detonate` · `ReportInjection.Inject` (`Squad/Command/ReportInjection.cs:121`) — the ONE "a report as if this unit sent it" path, but it needs the sender's
`UnitSubordinate` (a Trigger has none) · `StaffSystems.Fold` (`:757`) puts ANY `Request` into the addressee's `CommandPicture.Requests`, sender or not ·
`RequestKind` (`CommandReports.cs:59`) has `Casevac` and `FireService`, no `Police` · `CommandReport` carries `At`, `Count`, `Wia`, `Kia` ·
`DetonateCharge` runs on the CARRIER (Infantry / Civilian / USV, `DetonateChargeBehavior.cs:48`); `TriggerIed` and `RamTarget` exist (`cp-vbied`,
`ua-armed-bomber`, `cp-ram-barrier`) · the `when` grammar has `Lifecycle` and `TaskFinished` (`SearchPredicateDto.cs:40, :60`).

```mermaid
classDiagram
  direction LR
  class RaiseRequestParams { <<NEW verb params>> +EntityLink To (the HQ) +FixedString32 Kind (a RequestKind name) +EntityLink At (a marker) +int Count +byte Wia, Kia }
  class ScenarioVerbs { <<existing, partial>> +RaiseRequest(p, s) — NEW, Success once sent }
  class ReportInjection { <<existing>> +Inject(world, unit, report) +InjectTo(world, from, to, report) — NEW, Inject routes through it }
  class StaffSystems { <<existing>> Fold — the Request lands in the HQ's CommandPicture }
  class RequestKind { <<existing, APPENDED>> +Police = 9 }
  class RuleGallery { <<existing, presentation>> +"Raise an emergency call when …" — NEW entry }
  ScenarioVerbs --> RaiseRequestParams
  ScenarioVerbs ..> ReportInjection : InjectTo(trigger, HQ, Request)
  ReportInjection ..> StaffSystems : SquadReportNotification (bridged across nodes)
```
*What the picture shows that the prose hid: the call is ONE more verb over the ONE report path — `InjectTo` is the explicit-addressee form of `Inject`,
not a second publisher; and the HQ's existing inbox already takes a Request from a non-subordinate.*

| macro (`macros/inject/…`) | composition (each place a local `@Key` marker, never a literal point; the HQ an `EntityLink` parameter `@HQ`) |
|---|---|
| `incident-bomb` | a Civilian (1101) carrying a hidden 618 charge walks to `@Blast` and `DetonateCharge`s (the `ua-armed-bomber` composition) · a Trigger: when his task is finished ⇒ `RaiseRequest` Casevac (Count = `casualties` param, default 4) + Police to `@HQ` at `@Blast` |
| `incident-car-bomb` | a parked car (1002) with a 618 charge, and a hidden trigger man (`TriggerIed`, kill zone `killZone` m) out of sight · the same call Trigger when the charge is gone |
| `incident-ram-then-blast` | a car on `RamTarget` toward `@Target` with a driver on `TriggerIed` (the `cp-vbied` composition) — §3.9: compose first, a "detonate on impact" param only if this cannot express it · the same call Trigger |

```mermaid
sequenceDiagram
  participant A as attacker (macro entity)
  participant T as the call Trigger (macro entity)
  participant R as ReportInjection.InjectTo
  participant H as the HQ (StaffSystems.Fold)
  A->>A: walks / drives to @Blast · the charge goes off (existing behaviours)
  T->>T: when: the attacker's task finished / the charge gone
  T->>R: RaiseRequest Casevac ×N at @Blast, To = @HQ
  T->>R: RaiseRequest Police at @Blast, To = @HQ
  R->>H: SquadReportNotification (FromUnit = the Trigger, Synthetic)
  H->>H: CommandPicture.Requests += the two requests
```
*What the picture shows: the attack is entirely existing behaviours; the only new thing on the path is the call — and it rides the report wire, so a
cluster run carries it exactly as a unit's own request.*

| decision | rejected — one line |
|---|---|
| `InjectTo` beside `Inject` (Inject calls it) | a Trigger-only publisher — B2 rejected writing the picture directly, and a second report path would drift |
| `RaiseRequest` built before the macros | macros with a hand-made call (an `Order` to a station) — IR-7: it skips the HQ's "first free asset" |
| `Police` APPENDED to `RequestKind` | reuse `Reinforce` for police — `SupportCommandBehavior.KindOf` would hand a police call to infantry |
| the attack by existing carriers | a new self-detonating charge — §3.9 says compose first |

⭐ **As built (the first macro, `incident-ram-then-blast` + `scenarios/tests/ir-ram-then-blast` 6/6 on `living-town`).** Deviations from the table above, each
measured:

| | as built — and the measurement that forced it |
|---|---|
| the detonation | ⛔ `TriggerIed` never fires on civilians: `KillZone.Hostile` (`TriggerIedBehavior.cs:117`) is THE side rule — *"another force, not a neutral one"*. ⇒ composed (§3.9): the driver WEARS the charge (seat 3, the `ua-armed-bomber` vest) and a 'Detonate' Trigger `Order`s him to `DetonateCharge` when the ram ends |
| "when the ram ends" | ⛔ `TaskFinished` task 0 does not see a plain `Behavior` slot end ⇒ the car runs a ONE-task `MissionPlan` (`RamTarget`), watched as task 1 |
| the impact | ✅ `RamTarget` at a point drives THROUGH the people (gives way to no one): a civilian is hurt at 9.5 s, the car within 3 m of the point at 10 s, the burst at 10.75 s |
| the call | `TaskFinished` (the same event) + `delay` 15 s ⇒ `RaiseRequest` Casevac ×4, then Police — both reach the HQ at 25.03 s (`report` rows). ⛔ Keyed on the driver's death first: he SURVIVES his own charge inside the car (CE-2625, backend) |
| the HQ | ⛔ a `^hq` in a step is never bound (CE-2626, the macro engine) ⇒ the macro names `@Dispatch` (an outside key, the `control/counter-attack` precedent); ⚠ SD-9's `EntityLink` parameter returns with CE-2626 — a one-word switch |
| the picture row | the HQ's `SupportCommand` takes requests out of `CommandPicture.Requests` ⇒ the scenario checks the REPORTS (both calls), not a picture slot |

⭐ **As built (the other two macros, `incident-bomb` + `incident-car-bomb`; `scenarios/tests/ir-bomb-macros` 6/6).** `incident-bomb` is the table's row
as written (a three-task `MissionPlan`: pace, `MoveToLocation @Blast`, `DetonateCharge`; the call on `TaskFinished` task 3). `incident-car-bomb` deviates:

| | as built — and why |
|---|---|
| ⭐ NEW act `Detonate { charge }` (`Verbs/ServiceVerbs.cs`, its sentence in `ActionSentence`) | a parked car bomb has NO carrier: `DetonateCharge` needs a wearer and no trigger man fires on civilians (`KillZone.Hostile`) — §3.9's "compose first" has nothing to compose. The act is `Charges.Ask(charge, by: none)` — the ONE charge path, its "no one (a timer)" form — in the serial follow-up; usable by an instructor too |
| the fuse | a 'Fuse' Trigger: `ScenarioTime ≥ 0` + `fireIfTrueWhenArmed` (CE-4166 — "already true when armed is NOT an edge, unless opted in") + `delay` 20 s ⇒ 20 s after the macro starts, wherever it is inserted |
| the call | on the Fuse Trigger's `ObjectiveStatus.State == Achieved` (the phase-trigger pattern), `delay` 15 s |

⭐ **As built `c0c1dc3a9b` (the `RaiseRequest` prerequisite, the worker; reviewed).** `ReportInjection.InjectTo` (`Inject` now ends in it — one publisher);
`RequestKind.Police = 9` (appended; no `switch` over the enum anywhere, so no arm was needed); `Verbs/ServiceVerbs.cs` `RaiseRequest` (found by its
`[SharedAiAction]`, checked through `IActionArgsCheck`); its sentence (`ActionSentence`) and a "Services ▸ Raise an emergency call when …" gallery entry.
Rails `ScenarioRulesTests.CE13314_*` (three) + the sentence rail, red-proved; ScenarioRules / ReportInjection / ParallelBrainsDeterminism 235/235, the
Rules classes 222/222 under `xvfb-run -a`. Deviations, kept: the verb is `VerbNoState` (Success at once ⇒ fires once, as every one-shot verb); the publish
runs in the serial follow-up after the brains' phase (as `Malfunction`) — a failure found only there is the trigger's failure reason; a kind given as a
number is refused.

| ⚠ found for row 4 (CE-13315) | |
|---|---|
| the head count is not kept | `PendingRequest` has no count; `StaffSystems.Fold` keeps `Count` only for `FireSupport` (as `Rounds`) ⇒ "Casevac ×4" reaches the picture as ONE request. The number is on the report and in `SquadReportLog`. ⇒ row 4's `IncidentPicture` (SD-10) folds the count, or `PendingRequest` gains one |
| requests can be pushed out | `CommandPicture` holds 4 requests, oldest dropped first; nothing answers `Police` yet ⇒ row 4's HQ must consume them |

**As built `2026-12-29`** *(`8bf658ec7a`, `e35e348675`; the live run's fixes below)* — the table holds, plus what `ir-blast-civilians` found in a REAL run
(the unit rails had injected the fright, so none of these showed there):

| found live | root cause | fix |
|---|---|---|
| nobody heard the bomb | a charge's burst had no carry — its "shooter" is the carrier, a man with no burst | `CE-2628`: the munition states its own carry ([Sensing §8.2](../../DESIGN_Thermal_And_Acoustic_Sensing.md)) |
| the Neutral crowd still heard nothing | the hearing's own-side rule dropped the Neutral bomber's blast | `CE-2629`: a civilian hears his own side's LOUD sounds — one rule, `AcousticPerception.HisOwnSide` |
| far men sheltered beside the blast | crowd contagion copied the neighbour's fright POINT but zeroed its CLASS ⇒ "not a blast" ⇒ the SD-3 run-until-clear gate let go | `CrowdSystem` copies the class with the point (rail `CrowdSystemTests.CE13312_CaughtFear_KeepsTheFrightsClass_…`) |
| five of eight men 30–36 m off got up Alarmed and stayed | the 2–4 s drop faded the blast's 0.66 below panic 0.6 before the getting-up guards read it | `DropState.Peak` — he gets up with the highest fear he reached while down (rail `CE13312_HeGetsUp_WithTheFearTheBlastGaveHim_…`) |
| — | SD-4 | the shelter ask carries the blast as its point (`BlastAim`, context slot 1 — backend's CE-13310 NOTE); a new blast that moves it re-asks |

⭐ The scenario's "nobody far runs toward the blast" holds for the FLIGHT (burst +3 … +20 s) — the diagram's onlookers return afterwards, by design.

### 21.4 Row 4 — the dispatch HQ answers a call from its stations (CE-13315, LC-1, IR-25, IR-39/40) *(behaviors, `2026-12-29`; build-state: READY-TO-BUILD — slice A; slice B designed below, after A)*

**INVENTORY** *(graph `search_graph` `.*SupportCommand.*` · `.*Incident.*` · `.*Station.*` · `.*(Roster|Subordinat).*` (label Class) + grep; ⚠ coverage not checkable through the CLI)*:
`SupportCommandBehavior` (`Free` → `CommandOrders.Assign`, the `FireService` answer `:201` is the pattern) · `KindOf` / `SupportAsset` (`:462`; a drone post is already told apart
from an emergency station, CE-13294) · `StationLaunchBehavior` (a `StationPost` launches from its `DroneStock`, CE-13295) · `DroneStrikeGroups` settle (`:307`: the group is
subordinated to the STATION — its comment: *"until the dispatch HQ (S3) takes it"*) · `StationDto.Service` / `EmergencyServiceDto.Service` (`EmergencyServiceDtos.cs`) ·
`CmdAssignSubordinate` · `MoveToLocation` with `roadUse: InTrafficPriority` ⇒ beacon + siren by `LightRuleSystem` (proved by backend's `ir-station-run`, which orders the
VEHICLE, not its group) · `RaiseRequest` + `RequestKind.Casevac / Police / FireService` (§21.3). **No `IncidentPicture`, nothing named Incident exists** (aero's NOTE too).

```mermaid
sequenceDiagram
  participant A as attack macro (Trigger)
  participant HQ as dispatch HQ (SupportCommand)
  participant S as nearest station of the service
  participant V as launched vehicle (its group's member)
  A->>HQ: RaiseRequest Casevac / Police at the incident point
  HQ->>HQ: no FREE vehicle of that service in its roster
  HQ->>S: StationLaunch (the station's own stock) — once per request
  S->>HQ: settle: the group is subordinated to the station's COMMANDER (the HQ)
  HQ->>V: MoveToLocation(incident point, InTrafficPriority) — the FireService pattern
  V->>V: beacon + siren while it drives (LightRuleSystem)
```
*What the picture shows that prose hid: the HQ never launches anything itself and never reads a station's stock — it ORDERS the station (IR-25), and the vehicle
reaches it as an ordinary roster asset, so `Free` / `Busy` / `JustOrdered` work unchanged.*

```mermaid
classDiagram
  class SupportCommandBehavior { <<existing>> Command() FireService() +Emergency(service) +AdoptStations() }
  class SupportAsset { <<existing enum>> +Ambulance +Police +EmergencyStation }
  class StationLaunchBehavior { <<existing>> Launch() }
  class DroneStrikeGroups { <<existing>> settle: group → station's commander when it is an emergency HQ }
  class SupportCommandState { <<existing>> +LaunchedFor[service] +LaunchedAt[service] +EmergencyJobs }
  SupportCommandBehavior --> SupportAsset : KindOf
  SupportCommandBehavior ..> StationLaunchBehavior : orders a station
  DroneStrikeGroups ..> SupportCommandBehavior : group joins its roster
```

```mermaid
graph TD
  M[macro services/emergency-services] -->|expands into| HQ[dispatch HQ entity, key Dispatch]
  HQ -->|first tick: CmdAssignSubordinate, a follow-up| ST[station posts of its force within ServiceAreaM]
  HQ -->|CommandOrders.Assign StationLaunch| ST
  ST -->|DroneStrikeGroups settle| G[group + vehicle + crew]
  G -->|CmdAssignSubordinate to the station's commander| HQ
  HQ -->|CommandOrders.Assign MoveToLocation| V[the vehicle]
```
*What the picture shows: every arrow is an existing path — the command-hierarchy event, `CommandOrders.Assign`, the stock request; the ONE new edge is the settle's
"to the station's commander", which §18.1 B1 asked for.*

| piece (slice **A**) | ⭐ decision | rejected — one line |
|---|---|---|
| who answers | `SupportCommand` (the HQ type 305), one more request kind answered per tick: `Casevac` ⇒ Ambulance, `Police` ⇒ Police, `FireService` ⇒ the existing engine answer, then a Fire station | a new HQ behaviour — the HQ already answers requests by kind |
| the asset | a roster GROUP whose first member is a vehicle with `EmergencyServiceDto.Service` = S: the asset is THAT VEHICLE (what `ir-station-run` orders) | ordering the group — no group play drives a vehicle there |
| none free | the NEAREST station (`StationDto.Service` = S, in the roster) with a vehicle of S in stock is ordered `StationLaunch {Type, Count 1}`; remembered per service (`LaunchedFor`, `LaunchedAt`) so it is asked once; retried after `LaunchRetrySeconds` | the HQ calling `DroneStrikeGroups.Request` — the station owns its stock (IR-25) |
| the hand-over | at settle, a station's group goes to the station's COMMANDER when that is a `SupportCommand` HQ (else the station, as today) | the HQ re-subordinating the station's group later — a second hop and a cross-entity roster read |
| the drive | `MoveToLocation {target: the request's point, roadUse: InTrafficPriority, arrivalRadius 15}` ⇒ beacon + siren; the request is answered when the vehicle is ordered | a Respond behaviour — MoveToLocation + the road use already does it |
| the roster | on its first ticks the HQ subordinates every unsubordinated station post of its force within `ServiceAreaM` (param, default 3 000 m) — `CmdAssignSubordinate`, a follow-up in the parallel phase | stations adopting themselves (§19's wording) — N brains for one sweep; ⚠ deviation, same effect |
| the macro | `macros/services/emergency-services`: the HQ (305, key `Dispatch`, `SupportCommand {ServiceAreaM}`) — the attack macros' `@Dispatch` finds it | an HQ per scenario (IR-39) |

**Slice A's scenario `ir-dispatch`** (on `living-town`, the bomb macro + the services macro + the town's hospital and police station): the call reaches the HQ (`report`) ·
the hospital's stock falls by 1 · an ambulance and a police car `exist` · each drives with beacon and siren (`VehicleLights.Emergency == 3`) · each reaches within 30 m
of the blast point. ⏳ "the HQ picture counts the casualties" and the incident machine are **slice B**.

**Slice B (designed, after A):** the `IncidentPicture` (unmanaged, on the HQ: incident id, point, state, casualty counts from the requests' counts — ⚠ `PendingRequest`
has no count today, so `RaiseRequest`'s count rides the report), the incident machine of §18.2 IR-24 (Called → Dispatched → Assessing → Securing → Working → Clear,
advanced by reports, with timeouts), the scene commanders as roles (IR-41), a fire in the picture raising the fire request (SD-12), and aero's `SecureScene.Secure`
flag folded in (`NOTE_Aero_To_Behaviors_Scene_Secure_Wiring`). Scenario `ir-command-handover`.

### 21.5 Row 4 slice B — the incident picture and the incident machine (CE-13315, SD-10 / SD-11, IR-20 / IR-24 / IR-41) *(behaviors, `2026-12-29`; build-state: BUILT `8dc74f2ccc` — as-built at the end of this section)*

**INVENTORY** *(graph `.*Incident.*` → nothing; grep)*: `StaffSystems.Fold` (`:758`) — THE place a report lands in a commander's picture; a Request report already
carries `Count` / `Wia` / `Kia` (`CommandReport`), which the fold DROPS today · `SubordinateRow.Progress` (`CommandComponents.cs:49`) — the latest PROGRESS per roster
row, with `ProgressKind.ObjectiveSecure` (7) already in the vocabulary · `CommandNodes.ReportProgress` — the one way a unit reports it · slice A's roster: groups of
emergency vehicles under the HQ (`SupportCommandBehavior.VehicleOf`) · aero's `SecureSceneState.Secure` (on `aero`, brain-local) — no component.

```mermaid
stateDiagram-v2
  [*] --> Called : the first emergency request (Fold)
  Called --> Dispatched : the HQ has ordered a responder or a station
  Dispatched --> Assessing : a responder is on scene (within OnSceneM of the point) — its group leads
  Assessing --> Securing : police on scene — the police group leads (IR-41 hand-over)
  Assessing --> Working : no police after NoPoliceSeconds (M2), and StandoffSeconds since Assessing
  Securing --> Working : the police group reports ObjectiveSecure (the cordon is up), or StandoffSeconds since Securing
  Dispatched --> Working : no police in the roster or on the way, after max(NoPoliceSeconds, StandoffSeconds) (slice C)
```
*What the picture shows that prose hid: every arrow is either a report already on the path (the request, the police group's ObjectiveSecure) or the HQ's own
knowledge of where ITS vehicles are — never a scenario time; and the lead changes hands exactly once, to the police. ⏳ `Clear` needs the triage census (S4); the
fire request and the RVP are slice C.*

```mermaid
classDiagram
  class IncidentPicture { <<new, unmanaged, on the HQ>> Id State StateSince Point Casualties Wia Kia CalledAt LeadService LeadNetId PoliceLeadNetId FireLeadNetId AmbulanceLeadNetId Secure }
  class IncidentState { <<new enum>> None Called Dispatched Assessing Securing Working }
  class StaffSystems { <<existing>> Fold() +IncidentPictureOps.FoldRequest }
  class SupportCommandBehavior { <<existing>> Command() +IncidentMachine.Advance }
  class SubordinateRow { <<existing>> Progress }
  StaffSystems ..> IncidentPicture : a request report writes it
  SupportCommandBehavior ..> IncidentPicture : advances it (its own entity)
  SupportCommandBehavior ..> SubordinateRow : reads ObjectiveSecure
```

| piece | ⭐ decision | rejected — one line |
|---|---|---|
| where the picture lives | `IncidentPicture`, unmanaged, on the HQ — added WITH its first fold (a Casevac / Police / FireService request to a unit that commands support) | the police car (§18.1 superseded) · `CommandPicture` (4 requests, 6 rows — too small, and no incident) |
| who writes it | the FOLD (`StaffSystems.Fold`, request case) for the point and the counts; the HQ's brain for the state — both on the HQ's own entity | a second report path |
| the counts | per request kind, the HIGHEST `Count` / `Wia` / `Kia` reported (callers re-report the same casualties — a sum would count them twice) | the sum |
| one incident | `Id` 1 for slice B; a request more than `IncidentMergeM` (300 m) from the point is filed but does not move the point | several incidents now — the design keeps the id so they can come later |
| "on scene" | ⭐ the HQ's OWN knowledge of where its vehicles are — AVL: a dispatch centre tracks its fleet by GPS; a roster group's vehicle within `OnSceneM` (60 m) of the point | a PROGRESS from `MoveToLocation` — no move reports one, and the vehicle's superior is its group, not the HQ |
| the lead (IR-41) | the first group on scene leads; the first POLICE group takes over; per service the first group on scene is that service's scene commander (a net id in the picture); dead or gone ⇒ the next on scene of that service | separate commander entities (IR-41's rejected) |
| Working | the police lead's row reports `ObjectiveSecure` (aero: ONE `CommandNodes.ReportProgress(…, ObjectiveSecure, …)` when `Secure` rises — the shape their note offered), else the SOP timeouts | a component written by aero — a second writer of the picture |
| the numbers | SOP params on `SupportCommandParams`: `OnSceneM` 60, `StandoffSeconds` 120, `NoPoliceSeconds` 300, `IncidentMergeM` 300 | scenario values |

**Scenario `ir-command-handover`** (the `ir-dispatch` layout): the picture's state passes Called → Dispatched → Assessing → Securing → Working (`field
IncidentPicture.State`) · the first group on scene leads, then the police group (`field IncidentPicture.LeadService`) · the casualties are counted
(`IncidentPicture.Casualties` ≥ the call's 4) · the state never goes back. ⚠ CE-2633 (the stalled last stretch) holds the vehicles 45–80 m out, so `OnSceneM` is 60
and the police car reaches it; the ambulance's own arrival waits on CE-2633 or slice C's RVP.

**As built `2026-12-29`** (`8dc74f2ccc`; `ir-command-handover` 7/7 — Called 38.5 s, police lead 38.75 s, Working 158.75 s by the standoff, casualties 4) — deviations:

| as built | why |
|---|---|
| `IncidentPicture` id **387** (a freed id) | behaviors' block 418–433 is full; 393 is aero's `CordonState` |
| an extra `MergeMetres` on the picture | the fold (FDP toolkit) cannot read the HQ's params — the HQ's brain copies `incidentMergeM` there |
| a near request MOVES the point to its own | the latest caller's fix is the best; a far one still does not |
| any commander receiving a Casevac / Police / FireService request gets a picture | the toolkit cannot see `SupportCommand`; it is inert elsewhere (only the HQ advances it) |
| ⚠ **known limit**: `CommandPicture` holds 6 subordinate rows | a police group arriving with all 6 taken gets no row ⇒ its `ObjectiveSecure` is not seen and only the standoff applies |
| one state step per tick | Called → Dispatched → Assessing → Securing can pass in a few ticks when police are on scene at once (this scenario) — the rows check the states that last |

### 21.5a CD-0 — the HQ answers SEVERAL incidents and CLOSES each one (CE-13432, terrain, `2027-01-01`) — build-state: BUILT (S1–S3; as built below)

🔒 User: *"do CD-0 now with terrain"*. Asked by [City Director CD-0](../city-life/DESIGN_City_Director.md) (the director is worth nothing while the HQ answers one incident per run),
[Scenario Macros §1.1](../../DESIGN_Scenario_Macros.md) (the instructor's live incident) and drone's T119 walk (two incidents 300 m apart were folded into one; the ambulance
drove past the second hurt man). ⭐ Supersedes §21.5's *"one incident: `Id` 1 — several can come later"*; §21.5's machine is unchanged and now runs once per open incident.

**INVENTORY** *(`2027-01-01`; graph `search_graph` Class `.*(Incident|SupportCommand).*` → 7, `has_more: false`: `SupportCommandBehavior` / `…Params` / `…State` / `…Blackboard` / `…ParamsJsonDto` and three records that are NOT the HQ's incident — `TrafficIncident` (a panic ring for the traffic, `TrafficPanic.cs:17`), SumoSharp's evacuation `Incident`, the editor's inject catalogue `Incident` ⇒ no second incident owner; then a read-only map of SupportCommandBehavior /
IncidentScene / IncidentMachine / IncidentPicture / StaffSystems / CommandNodes / EmergencyRunBehavior / CordonClosureSource, file:line below; grep `IncidentPicture` → 8 production
files, 5 test files, 20 scenarios' checks (`IncidentPicture.Kind` ×17, `.State` ×4, `.Secure` ×3 …); ⚠ `check_index_coverage` is not reachable through the CLI)*

| what assumes ONE incident today | where |
|---|---|
| the record: one `IncidentPicture` component, `Id = 1`, created by the first call, never closed (`IncidentState` stops at `Working`) | `IncidentPicture.cs:10, :186-217` |
| a call anywhere is folded into it (a far one keeps its counts and kind, only the point stays) | `FoldRequest` |
| per-HQ clocks and latches that are really per incident: `Ambulance/Police/Fire/ArmedLaunchedAt`, `PoliceHeli/NewsHeliSent` + `…LaunchedAt`, and the LIFETIME counters `EmergencyJobs + StationLaunches + FireJobs` that move Called → Dispatched | `SupportCommandState` (SCB:54-90); `IncidentMachine.cs:26, :69` |
| no order names an incident: a unit is tied to it only by the place it holds (`Stands` / `Waiting` holders), freed only when shots are fired | `IncidentScene.cs:515-524`, `IncidentPicture.cs:110-173` |
| roster loops that pick units by KIND, not by incident: `RunAgain`, `CallIn`, `OrderArrest` / `OrderMedics` / `OrderArmedResponse`, `EnoughAmbulances`, `Leads`, `PoliceExpected` | IS:718-843, SCB:457-470, IM:66-165 |
| one scene-plan sensor per site per HQ; the CCS marker named from `Id` | IS:24, :185-191, :558-566 |
| nothing says "done": units come home when their own behaviour ends; a police car holding its stand (`HoldsStand`, Major / accident / man down) never leaves | `EmergencyRunBehavior.cs:218`; IS:536 |
| the cordon's road closure reads one ring per HQ | `CordonClosureSource.cs:100-106` |

**The proven solution** — a dispatch centre's CAD incident LIST: numbered incidents, each with a status, a location, a type and its ASSIGNED UNITS; a call is matched to an open
incident by location and type, else it opens a new one; a unit assigned to one is unavailable to the others until it clears; the incident CLOSES when its last unit clears;
priority decides who waits. ⭐ **Adopted**, inside the HQ's own data (the parallel rule: the HQ brain writes only its own entity, R-4212) — ⛔ not one entity per incident.

```mermaid
classDiagram
  class IncidentBook { <<component on the HQ, replaces IncidentPicture's>> Slots : IncidentSlots[8] ; NextId }
  class IncidentPicture { <<existing struct, now a SLOT>> Id State … Stands Waiting ; +Units : IncidentUnits[8] ; +LaunchedAt per service ; +HeliSent ; +Dispatches ; +ClosedAt }
  class IncidentState { None Called Dispatched Assessing Securing Working +Closing +Closed }
  class IncidentPictureOps { FoldRequest() → the slot the call JOINS or OPENS ; SlotFor(at, kind) ; Split() ; FirstShots() }
  class IncidentMachine { Advance(ref slot) — unchanged per slot ; +Close(ref slot) }
  class IncidentScene { every step takes ref slot ; roster loops filter to slot.Units }
  class SupportCommandBehavior { for each open slot: machine, scene, helicopters ; requests → their slot, majors first }
  IncidentBook "1" *-- "8" IncidentPicture
  StaffSystems ..> IncidentPictureOps : a call
  IncidentPictureOps ..> IncidentBook : join or open a slot
  SupportCommandBehavior ..> IncidentMachine
  SupportCommandBehavior ..> IncidentScene
  CordonClosureSource ..> IncidentBook : one ring per open MAJOR slot
```
*What the picture shows that the prose hid: nothing new owns an incident — the struct every function already takes by `ref` becomes one of eight slots, so the machine and the
scene code run unchanged per slot; the only new behaviour is WHICH slot a call and a unit belong to, and the Closing / Closed tail.*

```mermaid
stateDiagram-v2
  [*] --> Called : a call opens a free slot (no open slot of a compatible kind within its merge distance)
  Called --> Dispatched : THIS slot has ordered a unit or a station (its own count)
  Dispatched --> Assessing
  Assessing --> Securing
  Securing --> Working
  Assessing --> Working
  Working --> Closing : every unit of the slot that works has ended its job (no one busy with it), the casualties gone
  Closing --> Closed : the units that only hold a place (HoldsStand) are sent home
  Closed --> [*] : the slot is free again after HoldSeconds (an AAR still sees it)
```
*§21.5's states are unchanged; the new tail is the CAD's "clear": the HQ closes when its own units are done, never on a scenario time.*

```mermaid
sequenceDiagram
  participant C as a caller (Request report)
  participant S as StaffSystems.Fold (serial)
  participant B as IncidentBook (the HQ's own)
  participant H as SupportCommand tick (the HQ's brain)
  C->>S: Casevac / Police / … request at P, kind K
  S->>B: SlotFor(P, K): an open slot within its merge distance AND of a compatible kind?
  alt yes
    S->>B: fold into it (today's rules: counts, raise, shots)
  else no
    S->>B: open the first free slot, Id = NextId++
  end
  H->>B: for each open slot (majors first): machine, scene, requests of that slot
  H->>B: a unit ordered for a slot is written into slot.Units — busy for every other slot
  H->>B: Working and all its units done ⇒ Closing ⇒ send the stand-holders home ⇒ Closed
```

```mermaid
graph TD
  ST["StaffSystems.Fold (serial inbox, every node that runs the HQ brain)"] --> OPS["IncidentPictureOps.FoldRequest → IncidentBook"]
  SC["SupportCommandBehavior (the HQ's brain, per-entity phase)"] --> IM["IncidentMachine per slot"]
  SC --> IS["IncidentScene per slot"]
  TR["CordonClosureSource (traffic node)"] --> BK["IncidentBook: rings of open Major slots"]
  IM --> BK
  IS --> BK
```

| | ⭐ decision (lean) | rejected — one line |
|---|---|---|
| D-1 the record | `IncidentBook { IncidentSlots Slots (8 × IncidentPicture); NextId }` on the HQ, taking the component id 387; `IncidentPicture` becomes the slot struct (every `ref IncidentPicture` function unchanged) | one entity per incident — the HQ brain may write only its own entity (R-4212); a second "other incidents" component — two owners (ruling 9) |
| D-2 which slot a call joins | an OPEN slot within its merge distance whose kind is compatible — the same kind, or the call is a service request / an escalation (Casevac, FireService, Police, ShotsFired: "more help HERE", today's raise rules keep working); else the first free slot opens with `Id = NextId++` | join by place only — a fight 50 m from an accident would be one incident |
| D-3 which units are the slot's | `slot.Units` (8 net ids): every unit the HQ orders for the slot is written there; a unit on an open slot is busy for every other slot; the kind-only roster loops (`RunAgain`, `CallIn`, `OrderArrest` …) filter to `slot.Units` | an incident id in every order — a change to every order struct and the wire |
| D-4 the per-incident facts | `SupportCommandState`'s launch clocks, helicopter latches and dispatch counters move into the slot (⑦): Called → Dispatched on the slot's OWN dispatches | keep them on the HQ — the second incident would inherit "already sent" |
| D-5 closing | Working ⇒ Closing when no unit of the slot is busy with its job and no casualty is left waiting; Closing sends the stand-holders home (their `EmergencyRun` again with `HoldsStand = 0`); Closed once they are gone; the slot is reused `HoldSeconds` (60 s) later | close on a timer — a long job would be cut off; close per kind by bespoke signals — eight rules to drift |
| D-6 short of units | pending requests are served major slots first, then the rest in call order; a request nobody can take stays in the picture (as today) — ⛔ never dropped | first come first served — a fight would take the last car from a bombing |
| D-7 the per-HQ singletons | scene-plan sensor sites keyed by slot; the CCS marker named by the slot's unique `Id` (already); the cordon's road rings one per open Major slot | — |
| D-8 one incident as today | slot 0 is the first call's: every existing scenario's single incident runs in slot 0 with today's logic; their checks' `IncidentPicture.X` become `IncidentBook.Slots.0.X` (20 scenarios, mechanical); goldens re-captured | — |

**Found while building S1** *(the slice's own read, `2027-01-01`) — more places that assume one incident, all for S2:*

| | where | S2 answer |
|---|---|---|
| "once" guards test the unit's LAST ORDER, not the incident — a group that cordoned incident 1 never cordons incident 2 | `OrderCordon`, `OrderLaneClosure`, `OrderArrest`, `OrderMedics`, `OrderArmedResponse` (IncidentScene) | the guard asks "is this unit in THIS slot's `Units` with that order" (D-3) |
| a stale `ObjectiveSecure` row can secure a NEW incident at once; `ArmedTeamHasIt` accepts any armed team in the roster | `IncidentMachine.ArmedTeamHasIt` / `PoliceReportedSecure` | only a report made after the slot's `CalledAt`, by a unit of the slot |
| `Split` and `FirstShots` run BEFORE `FoldRequest` — all three (and `AreItsOwnShots`) must pick the SAME slot | `StaffSystems.cs:802-809` | one `IncidentPictureOps.SlotFor(book, at, kind)` the four call |
| `Emergency` takes only the oldest request of each kind and returns while its scene plan is not ready — it blocks later slots' requests | SupportCommandBehavior `Emergency` | per request, skip (not return) when ITS slot's plan is not ready; majors first (D-6) |
| `FireReported` per slot ⇒ two near slots could each report one fire | `IncidentScene.ReportFire` | a fire joins the slot whose point it is nearest (D-2's compatible kind) |
| as built S1: the sensors per slot use `EqsChildSensor`'s `key` argument (`key: slot`, slot 0 = today's key 0), not a site offset | `IncidentScene.Ask` | — |

**As built S2** *(`2027-01-01`, terrain)* — D-2, D-3, D-6 and the table above, with these differences:

| | as built |
|---|---|
| D-2 compatible | `IncidentPictureOps.SlotFor(book, at, RequestKind)`: the service calls are Casevac, FireService, Police, ShotsFired, ArmedResponse **and ManDown** (a casualty call: a second incident beside an accident would bring a second ambulance, CE-16044); a full book ⇒ the nearest open slot; a request of no slot within reach goes to the nearest |
| D-3 "the slot's units" | `IncidentPicture.Units` = vehicle network ids (**32** = twice the roster; ⛔ the 8 of D-3 dropped units: `lc-showcase-square`'s ambulance was never called in). `RunAgain` and `CallIn` take the slot's own; the leads, police-expected, ambulance count, reports and the order loops take the slot's own **or free ones** (not held by another open slot), so one incident behaves as in S1 |
| "once" guards | per unit and slot: `IncidentPicture.UnitOrders` (`IncidentOrders` flags) and the unit's last order |
| D-6 | majors first, then call order; a request that cannot be served blocks only the later requests of its OWN slot; one served a tick (also the fire calls) |
| CE-13451 | at a small incident a police car already among the slot's units answers every further police call |

**As built S3** *(`2027-01-01`, terrain)* — D-5:

| | as built |
|---|---|
| states | `Closing` (6), `Closed` (7) appended. Only a live slot (`Called`…`Working`, `IncidentPictureOps.IsLive`) is joined, asked for, dispatched or ordered |
| Working → Closing (`IncidentMachine.Close`, after the tick's orders) | no call of the slot unanswered · no order younger than `OrderGraceSeconds` (an order has to land; ⛔ no timer on the incident) · no job left: a group on `FireResponse` / `ArmedResponse`, a man the HQ sent out on `Arrest` / `MedicalResponse` / `BreakUpFight` / `AnimalControl`, a vehicle on `MoveToLocation` / `Firefight`, or a vehicle on `EmergencyRun` that is not just **holding** |
| holding (not a job) | standing within `HeldOnSceneM` of its place, no casualty aboard, and what it came for already ordered (ambulance: its medics; officer's job: the officer; armed team: the team). A cordon, a lane closure and a watching helicopter are no job either. "Still on an order" includes PAUSED under a reaction (`CommandOrders.Running`) |
| Closing (`IncidentScene.StandDown`) | a cordon is cleared (`CommandOrders.Clear`; `SecureScene`'s deactivator now resets `CordonState`, so its road ring goes) and the men it took out are told to `Embark` · a parked car gets `EmergencyRun` again with `Rvp = Stand = ExitRoad =` where it stands, `HoldsStand = 0` · a helicopter gets `WatchOrbit` with the new `GoHome` / `Home`. Closed once nothing is left to send |
| ⛔ not stood down | a **lane closure** and its car: the wrecks are still in the road and nothing tows them yet; the group stays on the traffic |
| who is free | `HeldElsewhere` ignores **Closed** only: while Closing the units are still being stood down. A car a closed incident sent home is free on its way (`IncidentBook.GoingHome`) — until the slot is reused, then it is busy until it is home |
| his own shots | `AreItsOwnShots` also asks the closing and closed animal incidents, and `Split` then asks for no police: 📐 `s6-dog-attack`, the officer's shots phoned in 34 s after his incident closed brought a second car |
| a man in custody aboard | the car is still delivering him — not "holding" (📐 `ir-two-incidents`: the incident closed between the prisoner sitting down and the car pulling away) |
| measured, D-6 gap | the picture's 4 pending requests drop the oldest: 10 drops in `ir-incident-medics` (repeated `Police` / `Casevac` calls of the one bomb), 0 in the six other gate scenarios. Not grown: `CommandPicture` is the command chain's, and every queued call of a major incident brings another ambulance |
| reuse | `HoldSeconds` (60 s) after `ClosedAt` the slot is zeroed and its scene sensors dropped; a full book takes the oldest Closed slot first |
| the slot's new facts | `LastOrderAt`, `ClosedAt`, `Crew[32]` + `CrewUnit[32]` (the men sent out of each unit's car) |

**Slices** (each its own commit, each incident `--group` green): **S1** the book, per-slot iteration and per-slot facts (D-1, D-4, D-7, D-8) — one incident identical ·
**S2** the slot a call joins and the units it owns, majors first (D-2, D-3, D-6) — `ir-two-incidents` answers both · **S3** closing (D-5) — the first one's car is free again;
drone's T119 case.

### 21.6 Row 4 slice C — the HQ orders the run: RVP and stand from the scene plan, then `EmergencyRun` (CE-13315, IR-28, §18.1 B2) *(behaviors, `2026-12-29`; build-state: BUILT `5509efed04` + `00e4c284d9` — as-built at the end of this section)*

**INVENTORY** *(grep + the merged lanes)*: backend's scene queries (`SceneTemplates.cs`): `FindRendezvous` (a road point beyond the ring, toward slot 2 — the station),
`FindVehicleStand` (a road point inside the ring, nearest slot 2 — the role's place), `FindCasualtyClearingStation`, `FindEngineStand`; the ring is the sensor's
`SearchRadius`, the scene its slot 1 / `ContextPoint1` · ship's `EmergencyRunBehavior` (§16a): out of the bay → InTrafficPriority to the RVP → staged until
`CalledIn` → our own path to the stand → home; its order `EmergencyRunOrder {Rvp, Stand, ExitRoad, Home, CalledIn, Speed}` · the async-ask shape
`StationLaunchBehavior.PadSurface` (`EqsChildSensor.Find` / buffer ready / destroy / a wait cap) · slice A's `Emergency` answer (`MoveToLocation` to the raw point —
**the CE-2633 stall**).

```mermaid
sequenceDiagram
  participant HQ as dispatch HQ
  participant EQS as EQS (SimHost)
  participant V as the vehicle
  HQ->>EQS: FindRendezvous (scene = the incident point, toward the station, ring OuterRingM) — once per incident
  HQ->>EQS: FindVehicleStand per service (scene = the point, the role's place = the point)
  EQS-->>HQ: the RVP · the stands (kept in the IncidentPicture)
  HQ->>V: EmergencyRun {Rvp, Stand, ExitRoad = Rvp, Home = its station, CalledIn = police or the incident Working}
  V->>V: InTrafficPriority to the RVP (a ROAD point: no stall) · staged · own path to the stand
  HQ->>V: on Working: the same order with CalledIn 1 (a staged ambulance goes in)
```
*What the picture shows that prose hid: the traffic leg now ends on a road point the EQS chose — CE-2633's stall cannot happen by construction (§18.1 B2) —
and the HQ never computes a place itself (R-3151).*

| piece | ⭐ decision | rejected — one line |
|---|---|---|
| the order | slice A's `MoveToLocation` becomes ship's `EmergencyRun` — the ONE run for every service (ship's FR-5 / §16a) | keeping the raw move — it stalls (CE-2633) and skips the staging |
| the places | asked ONCE per incident, on the HQ's own EQS child sensors (sites per query), answered into the `IncidentPicture` (`Rvp`, `PoliceStand`, `AmbulanceStand`) | per vehicle — the same answer N times |
| waiting | a vehicle free before the answer waits (the request stays); after `SceneWaitSeconds` (10) with no answer, the RVP = the incident point and the stand = the RVP — logged once | blocking the dispatch on the EQS forever |
| who goes straight in | **police** (`CalledIn` 1: they secure the scene) — the others are staged until **Working**, then re-ordered `CalledIn` 1 | everyone straight in — C1: nobody but police before Working |
| ExitRoad / Home | ExitRoad = the RVP (on the open side by construction); Home = the vehicle's station (its group's settle remembered the station — the roster's station of its service nearest the vehicle) | an ExitRoad query — later, when the cordon closes the RVP's road |
| ~~⚠ call-in resets the run~~ ⛔ SUPERSEDED — see the as-built row *"a leg already reached is passed"* | ~~ship's `Resolve` starts from default (NOTE sent): until ship keeps the leg, a re-ordered vehicle restarts at OutOfBay — it still ends at its stand~~ ⚠ **measured FALSE**: it never reached its stand | waiting on ship — nothing breaks, one leg is wasted |
| numbers | `OuterRingM` ~~150~~ **60** (as built), `SceneWaitSeconds` 10 — SOP params on `SupportCommandParams` | scenario values |

**Scenario rows** (extend `ir-dispatch` and `ir-command-handover`): the ambulance and the police car each reach their STAND (`near` the picture's stand — a field
row reads `IncidentPicture.AmbulanceStand`; or within 20 m of the point's road) · the police car goes in at once, the ambulance waits at the RVP until Working ·
neither stands still short of its goal with its move Running (CE-2633 by construction).

**As built `2026-12-29`** (`5509efed04`, `00e4c284d9`) — deviations:

| as built | why |
|---|---|
| the STANDS are asked with ring `OnSceneM` (60), not `OuterRingM`; the HQ takes the answer nearest the point | a stand is on scene by construction, so the AVL "on scene" test (§21.5) is met when it arrives |
| slot 2 of a stand query is EMPTY | measured: only slot 1 carries a point; slot 2 needs an entity — the solver orders by the scene point instead |
| the ambulance's stand is ≥ 8 m from the police's | the two queries are otherwise identical |
| ⭐ NEW EDGE `Dispatched → Working` with no police in the roster or on the way, after max(NoPoliceSeconds, StandoffSeconds) | without it a staged ambulance (outside `OnSceneM`) kept the incident Dispatched for ever — a deadlock (the worker's finding). ⚠ a police group in the roster but busy elsewhere still holds it |
| a call farther than the merge distance keeps slice A's `MoveToLocation` | it is not this incident's |
| ⭐ **a leg already reached is passed** (cross-lane edit in ship's `EmergencyRunBehavior.Tick`) | 📐 measured on `ir-command-handover`: the call-in re-order restarts the run at `OutOfBay` (goal = the RVP it stands on); a traffic move to where the vehicle already is FAILS and was retried every 2 s for good — the ambulance never went in. ⇒ before a leg's move is issued, a vehicle within `ArriveM` of its goal advances to the next leg. Rail `EmergencyRunTests.CE13315_ReorderedOnItsRvp_…` |
| ⭐ **`OuterRingM` 60, and an EMPTY rendezvous answer is asked again with a smaller ring** (×0.6, floor 25 m, at most 3 times — `IncidentPicture.RvpTries`) | 📐 measured: ring 150 answered NOTHING on living-town (backend's `ir-scene-queries` uses 60), so the SceneWait fallback put the RVP ON the incident point and nobody was staged outside. Rail `SquadManeuverTests.CE13315_AnEmptyRendezvousAnswer_…` |
| ⚠ the stand query's slot 0 is the HQ | the hull fit (`HullLengths`) is judged against the HQ, not the vehicle — probably not checked |

### 21.6a AS BUILT — CE-3928: the HQ orders the cordon, a small crew secures what it can hold *(backend, `2026-12-30`; coordinator-approved leans, [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Dispatch_Cordon.md))*

📐 Measured (`ir-dispatch`): nothing in production ordered `SecureScene`, so an incident left Securing only by the 120 s standoff and a staged ambulance waited at its RVP;
and §22's cordon was secure only when EVERY post was held — a patrol car's crew could never be.

```mermaid
sequenceDiagram
  participant HQ as SupportCommand (dispatch HQ)
  participant M as IncidentMachine
  participant S as IncidentScene
  participant G as police GROUP (SecureScene)
  participant C as its car's riders
  HQ->>M: Advance (police lead on scene, so Securing)
  HQ->>S: OrderCordon - lead's car within 10 m of its police stand
  S->>G: CommandOrders.Assign SecureScene scene = the incident point (once)
  G->>C: Disembark (a rider still aboard), then MoveToLocation to a post
  C-->>G: on his post, HoldTheLine - every post it CAN man held, so secure
  G-->>HQ: progress ObjectiveSecure, so Working, then CallIn the ambulances
```
*What the picture shows that prose hid: ONE new call on the HQ's tick (`OrderCordon`, beside `CallIn`) closes §3's loop — nothing else orders a cordon, and the
cordon's own report (unchanged) is what moves the incident on.*

| rule (as built) | where |
|---|---|
| the HQ orders the police LEAD's group `SecureScene` at the incident point, once, when its car is within `CordonStandM` 10 m of the police stand | `IncidentScene.OrderCordon` |
| the cordon's MEN are its roster's non-vehicles AND the riders of its roster vehicles (a station's car is the roster entry, its crew in its seats); a vehicle is its body class, ⛔ never "it has a `PassengerBuffer`" (a man carrying a casualty has one) | `SecureSceneBehavior.NextCandidate` |
| a rider still aboard is told `Disembark` first (stage `GettingOut`), then sent to his post | `SecureSceneBehavior.Man` |
| fewer men than posts ⇒ the posts NEAREST THE SCENE are manned, the rest wait for more men, and secure = every post it can man held (with men enough: unchanged — every post) | `SecureSceneBehavior.NearestPosts` |

⛔ **Not closed by this — the BLOCKER** (`ir-dispatch` still red): a police cruiser's crew are `Civilian_AdultMale` (`NedTkbCatalog.cs:2555` — the one `Crew` of every civil vehicle), so their
own civilian brain flees the blast instead of taking the cordon (📐 one walked 55 m away and stood, one stood idle by the car); and the DRIVER's seat is not a `PassengerBuffer`
rider (one man counted of two). ⇒ a police-officer person type (a crew that obeys its commander) is a content decision — reported, not built.

⭐ **A station's group has no infantry drill (CE-18114, tutorial, `2026-12-30`):** the group is created as TKB 302, whose type brings `BasicSquadSop`; at the hand-over it gets `InertSop` (`DroneStrikeGroupSystem`, the boat waves' rule). Its orders come from the HQ alone. Without it a drill replaced the vehicle's `EmergencyRun` mid-way (`lc-showcase-square`).

### 21.6b AS BUILT — CE-13355: the HQ starts the medics *(backend, `2026-12-30`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Incident_Missing_Links.md); build-state: BUILT, its scenario ⛔ KNOWN RED on two mechanics outside the HQ)*

```mermaid
sequenceDiagram
  participant HQ as Dispatch HQ
  participant Run as ambulance EmergencyRun
  participant M as each crew man
  participant C as casualty
  HQ->>Run: EmergencyRun, WaitsForCasualty 1 (ambulance only)
  Note over HQ: Working, and the ambulance within 10 m of its stand
  HQ->>M: MedicalResponse, scene = incident point, vehicle = HIS ambulance (once)
  M->>M: Disembark (seated in a vehicle), then search, triage, treat
  M->>C: treat, then take him, seat him in his ambulance, board
  Run->>Run: a casualty aboard, so it leaves for the hospital
```
*What the picture shows that the prose hid: the HQ only ever ORDERS — every rider of an ambulance standing on its stand gets one `MedicalResponse` naming his
OWN vehicle; getting out and the stretcher are the medic's own steps, and the run's departure is the passenger, never a timer.*

| ⭐ rule, as built | where |
|---|---|
| ⭐ the HQ's run sets `WaitsForCasualty = 1` for an ambulance, `0` for police | `IncidentScene.Run` |
| ⭐ **every SEAT is walked** — a `PassengerBuffer` slot is a seat and never compacts, so a loop to `Count` missed the DRIVER (seat 4). ⭐ One walker for the cordon and the medics. 📐 This was CE-3928's "the driver is not counted" | `VehicleRiders.Next` (+ `SecureSceneBehavior.NextCandidate`) |
| ⭐ `IncidentScene.OrderMedics` (beside `OrderCordon` / `CallIn`): Working + the ambulance on its stand ⇒ `MedicalResponse {scene, vehicle}` to each live, unhurt rider, once | `IncidentScene.cs`, called from `SupportCommandBehavior` |
| ⭐ `MedicalResponse` gains an optional `vehicle`: a crew man SEATED in a vehicle gets out first (`EmbarkNodes.Disembark`); the first man he treats while that vehicle carries no casualty he stretchers to it with `StretcherToVehicle`'s own three nodes (`PickUp` → `LoadCasualty` → `Embark`). ⛔ Unset ⇒ unchanged (`ir-medics-treat`) | `MedicalResponseBehavior.cs` |

⛔ **`ir-incident-medics` stays red on its last three rows** — measured: the crew are out at ~135 s and a paramedic is within 2 m of Casualty 1, then:

| ⛔ what stops the chain, outside the HQ | measured |
|---|---|
| a **wounded civilian keeps walking** (`CivilianState` Casualty, nav Following) ~2 m ahead of the medic, who follows and never gets within treating reach | Casualty 1's track vs Paramedic, 125–175 s; ⭐ a wounded SOLDIER stands still (`ir-medics-treat` treats Hurt 1/2) |
| an **incapacitated casualty bleeds out 120 s after the threshold** (`InjuryDefDto.BleedOutSeconds`), and secure-then-call-in reaches him at ~135 s | Health 20 / 25 at t 0 → 0 by ~100 s; ⚠ a scenario cannot override the bleed — `InjuryTkbTranslator` rewrites `InjuryThresholds` from the type at spawn |
| and this **IED kills within ~5 m and wounds nobody 12–26 m away** — no wounded band, so a scene's casualties must be authored | four bystanders at 12–26 m, Health 100 to the end |

### 21.6c AS BUILT — CE-13356: the fire service starts itself *(backend, `2026-12-30`; takes over CE-13315's SD-12 + the fire-station fallback; build-state: BUILT — `ir-incident-fire` 9 / 9)*

```mermaid
sequenceDiagram
  participant R as a responder on scene
  participant HQ as Dispatch HQ
  participant St as Fire station
  participant G as engine group
  participant E as fire engine
  Note over R: its vehicle within 60 m of the incident point
  R->>HQ: Request FireService at the burning room (SD-12, once per incident)
  HQ->>St: StationLaunch (no engine free)
  St->>G: the engine and its group join the HQ
  HQ->>G: FireResponse, scene, Ccs = the RVP, Engine = its engine
  G->>E: Firefight, stand off 15 m (after any rescue)
```
*What the picture shows that the prose hid: the HQ never SEES the fire — a responder of its own, on scene, reports it through the one report path
(Water_Jets F-5: no omniscient HQ); and a station's engine is answered as a GROUP whose commander runs the fire commander's play, while a bare engine
placed in the roster (no commander) still gets `Firefight` straight.*

| ⭐ rule, as built | where |
|---|---|
| ⭐ **SD-12** — a responder group whose vehicle stands within `FireSightM` (60 m) of the incident point and SEES a burning room near it (`ExtinguishBehavior.PriorityFire`) sends a `FireService` request to the HQ through `ReportInjection` (as `RaiseRequest` does), ONCE (`IncidentPicture.FireReported`); a refused report is an `ActionFailure` | `IncidentScene.ReportFire` |
| ⭐ **the station fallback** — no engine free ⇒ the nearest Fire station holding an engine launches one, once per `LaunchRetrySeconds` (`FireLaunchedAt`), the ambulance's and the police's pattern | `SupportCommandBehavior.FireService` |
| ⭐ a GROUP whose vehicle is of the Fire service IS the fire service (`KindOf`); it gets **`FireResponse`** {scene, Ccs = the incident's RVP, Engine}. ⚠ A bare placed engine keeps `Firefight` (`CE2615_…` unchanged): it has no commander to run the play | `SupportCommandBehavior.KindOf` / `FireService` |

📐 **Measured, `ir-incident-fire`** (ir-dispatch's bomb beside house C, no engine placed, nothing authored): the room alight at 24.75 s · the call at 39.7 s ·
the police car within 60 m and the fire reported at ~53 s · the station's engine out at 53 s, its group on `FireResponse`, `Firefight` at once (nobody in the
fire's danger) · at the incident by 99.25 s, ~12 m from the room, never inside 10 m · the room out before 540 s.

### 21.6d AS BUILT — CE-13357: the watching helicopters come by themselves *(backend, `2026-12-30`; build-state: BUILT for the police and news machines; ⏳ the air ambulance (C4) NOT built — below)*

```mermaid
sequenceDiagram
  participant HQ as Dispatch HQ
  participant PS as Police station
  participant NS as News station
  participant PH as police helicopter
  participant NH as news helicopter
  Note over HQ: an incident is open (from the call on)
  HQ->>PS: StationLaunch its HELICOPTER (never a car for this)
  HQ->>NS: StationLaunch its helicopter
  PS->>PH: joins the HQ as a group
  HQ->>PH: WatchOrbit, PD-1 police ring (400 m, 150 m)
  NS->>NH: joins the HQ as a group
  HQ->>NH: WatchOrbit, 600 m, 300 m up, centre stood off 300 m
  Note over HQ,PH: the road call still takes the police CAR, and a helicopter is never a scene lead
```
*What the picture shows that the prose hid: the helicopter and the car are the SAME service, so "which vehicle" is decided by what it is — a rotorcraft
watches, a car drives the road run — in both the roster pick and the station's stock pick; and the incident machine must not let an aircraft overhead
become the scene's commander.*

| ⭐ rule, as built | where |
|---|---|
| ⭐ from the call on, once per incident each: a free police / news helicopter of the roster is ordered `WatchOrbit` over the incident point; else the nearest station of the service holding one launches it (`LaunchRetrySeconds`) | `SupportCommandBehavior.Helicopters` / `Watch` |
| ⭐ the news ring is PD-1's (`NewsOrbitRadiusM` 600, `NewsOrbitHeightAgl` 300, `NewsOrbitStandoffM` 300); the police's is the play's defaults (400, 150) | same |
| ⭐ **a rotorcraft is never a road run's vehicle** (`FreeVehicle`), and **a station's stock pick matches air to air** (`NearestStation(air)`) | `IsAircraft` |
| ⭐ **an aircraft is never the scene's lead** — 📐 without it the police helicopter, overhead first, became the police lead, the cordon waited for it at the police stand and the scene fell back on the 120 s standoff | `IncidentMachine.Leads` |
| ⭐ a News group is no support asset (`KindOf` → None): never a reinforcement | `SupportCommandBehavior.KindOf` |
| ⭐ **ONE launch entry, and it never overwrites**: a station still on its last launch order (busy, or ordered within the 2 s grace) is asked again next tick. 📐 Two launches to one station in one tick — the road call's car, then the helicopter — and the second REPLACED the first: the car came 25 s late and stood in the jam | `SupportCommandBehavior.Launch` (road call, fire, helicopter) |

⏳ **NOT built — the air ambulance by C4.** Its run (`ir-air-ambulance`) needs a LANDING SITE and a ROUTE with a Pickup hold; both are AUTHORED there, and
nothing makes them at runtime yet (the scene plan's HLS is IR-37's). ⭐ Lean: its own row — the scene plan answers an HLS (as it answers the RVP and the
stands, §21.6), the HQ builds the route to it, and C4's trigger (a P1 with the hospital's road time over the threshold, or P1s outnumbering the
ambulances) sends it.

### 21.6e AS BUILT — CE-13360 / 61 / 62: police first aid, the walking wounded and the CCS hand-over *(backend, `2026-12-30`, R-4466; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Police_First_Aid.md); build-state: BUILT — `ir-incident-medics` green to the loading, ⛔ two rows KNOWN RED, below)*

```mermaid
sequenceDiagram
  participant HQ as Dispatch HQ
  participant Pol as police cordon (SecureScene)
  participant A as the first aider
  participant P1 as an incapacitated casualty
  participant W as a walking wounded
  participant M as a medic of the ambulance
  HQ->>HQ: the scene plan answers the CCS, published as a Point marker CCS id
  HQ->>Pol: SecureScene, firstAid, ccs (the incident's own order)
  Pol->>A: CarryCasualty P1 to the CCS, treat first (the nearest man, off his post)
  A->>P1: kneel, Stabilised (bleeding stops), carry, put down at the CCS
  A->>Pol: back to the post he left
  Note over HQ,M: secure, called in, at its stand, the crew get MedicalResponse with vehicle and ccs
  M->>W: CmdMove, go to the CCS (never followed)
  W->>W: asks its collection point again, walks to CCS id
  M->>P1: a stabilised man at the CCS goes straight to the stretcher, into his ambulance
```
*What the picture shows that the prose hid: every step starts from the INCIDENT's own objects — the HQ's cordon order carries `firstAid`, the medic's order
carries the CCS, and the walking wounded find the CCS only because the incident PUBLISHED it — so no policeman, civilian or medic does any of this anywhere
else (the handoff's SCOPE).*

| ⭐ rule, as built | where |
|---|---|
| ⭐ **the CCS**: `FindCasualtyClearingStation` asked beside the stands (not part of `Ready`); no answer in time ⇒ the RVP stands in. **Published** as a `CCS <id>` Point marker through the one creation path (transient), once | `IncidentScene.Ask` / `PublishCcs`; `IncidentPicture.Ccs / HasCcs / CcsPublished` |
| ⭐ **CE-13360 police first aid** — a step of the HQ's own cordon order only (`SecureSceneParamsJsonDto.firstAid` + `ccs`; ⛔ an authored cordon never asks for casualties). While a P1 lies inside the cordon — not carried, not at the CCS, not within a fire's danger (C3) — the cordon man NEAREST him (from its own post table: a man out of the car is no longer its rider) leaves his post and is ordered `CarryCasualty` with `treatSeconds` (the one treatment step, then the carry). One aider; he goes BACK to the post he left; the posts are manned by the rest and secure counts what they can man | `SecureSceneBehavior.FirstAid / Dispatch / AidJson` |
| ⭐ **CE-13361** — at an incident (a CCS in the medic's order) a WOUNDED man away from the CCS is told `CmdMove` (addressed, through `Utterances.Say` after the phase) and passed over — 📐 *why the medic used to follow him:* the triage offers the wounded in one tier whether he lies or walks, and the treatment step re-issues its walk to wherever he is. The civilian casualty who hears it asks his collection point again, once, and walks to the published CCS; he has arrived within 3 m (a CCS is crowded: 1 m made him shuffle round it for ever) | `MedicalResponseBehavior` (`Tell`); `CivilianBehavior.Casualty` (`Told`, `CollectionArriveMetres`) |
| ⭐ **CE-13362 the CCS hand-over** — `FindWaitingCasualties`, the SAME generator with `OfferStabilised` (the triage order, the stabilised included) round the CCS: a medic with room in his own vehicle takes the first living man waiting there; a man already stabilised goes straight to the stretcher (⛔ no second kneel — 📐 both medics of one ambulance took him in one frame and crowded each other out of reach) | `CasualtiesGenerator.OfferStabilised`, `FindWaitingCasualties`; `MedicalResponseBehavior.Waiting` |

📐 **Measured, `ir-incident-medics`**: the P1 (health 28, the type's bleed) is reached by a policeman at ~65 s, stabilised and carried to the CCS by 90 s, never
dies; the scene is secure with one man on a post; the medics come at ~125 s and the P1 is aboard the ambulance at 199 s; the walking man, told, reaches the
CCS at 235 s. ⛔ **KNOWN RED:** ① the ambulance with him aboard cannot LEAVE its scene-plan stand (152, 167) — its own-path exit move fails every ~3 s without
moving; the same stand held the empty ambulance for ever in `ir-dispatch` before any of this work, while the police car drives the identical exit from its
own stand ⇒ a defect of the stand / the run's exit, not of the hand-over · ② the walking man is not yet treated at the CCS.


### 21.6f AS BUILT — CE-13364: the SMALL incident, and three fixes to the run *(drone, `2026-12-30`; [Everyday Calls §9](../city-life/DESIGN_Living_City_Everyday_Calls.md) owns it)*

| | |
|---|---|
| a call of kind `TrafficAccident` | the picture's `Kind` sizes the answer: no cordon, no rendezvous, no staging, no helicopters; Assessing goes straight to Working; the police close ONE lane (`CloseLane`). Every other call: unchanged |
| ⭐ the run starts IN the traffic (§16a as meant) | `OutOfBay` had the rendezvous for its goal, so every vehicle drove its whole way out by itself, siren dark (CE-15046). Where SUMO runs the leg is passed at once; a vehicle SUMO refuses drives on by itself. ⭐ From the call on no road leads through a major incident's inner 50 m (`CordonClosureSource`, CE-15046) — never a traffic accident's |
| ⭐ a crew gets out only of an ambulance that STANDS | `OrderMedics` ordered them out of one that drove past its stand |
| ⭐ within 4 m of its stand a vehicle stops | its move could still fail there and be retried round the block |
| ⭐ the police car stays on its stand at EVERY incident (CE-15046, `HoldsStand`) | it drove home the tick it arrived, its officers aboard |

### 21.6g AS BUILT — CE-13370 / CE-18118: every vehicle its own place *(aero, `2026-12-30`; [plan](../../blueprints/batches/PLAN_Coordinator_Incident_Finish.md); build-state: BUILT)*

**INVENTORY** *(grep over the merged lanes; the graph gave no more)*: the only sender of a run is `IncidentScene.Run`; it read `Rvp`, `PoliceStand`, `AmbulanceStand` for every vehicle of a service. `EqsCognitiveBuffer` holds up to 16
answers and one was used. The fire engine takes its stand from `FindEngineStand` (15 m off the fire), not from here.

```mermaid
classDiagram
  class IncidentPicture { <<existing>> Rvp; PoliceStand; AmbulanceStand; Waiting; Stands }
  class IncidentPlaces { <<NEW table of 8>> At; Holder; For; Count; Add(); HeldBy(); Take() }
  class IncidentScene { <<existing>> Ask() fills both tables; Run() takes a place; StandOf() reads it; QueueAhead() NEW }
  class EmergencyRunBehavior { <<existing>> ToRvp stops behind a queue }
  IncidentPicture *-- "2" IncidentPlaces
  IncidentScene --> IncidentPicture
  EmergencyRunBehavior --> IncidentScene : QueueAhead
```
*What the picture shows: one table type, used twice; no service has a rule of its own.*

```mermaid
sequenceDiagram
  participant HQ as dispatch HQ
  participant T as IncidentPlaces
  participant A as ambulance 2
  HQ->>T: Add the first place, then every other answer at least 12 m from the rest
  HQ->>T: Take(ambulance 2)
  T-->>HQ: a free place kept for its service, else one kept for nobody
  HQ->>A: EmergencyRun, its own Rvp and Stand
  Note over HQ,A: called in: the same order again, so the same places. A second trip: Take answers the place it holds
```

| decision | why |
|---|---|
| the places are the query's OTHER answers | the HQ computes no place itself (R-3151); no new query |
| the first police and the first ambulance stand where they always did | nothing changes for a one-car call |
| an accident: the next car of a service stands 12 m behind the first, in the closed lane | there is no query there (CE-13364) |
| no free place ⇒ the shared point | then the vehicle queues: at the rendezvous a run stops behind one of ours that stands on its line, 2.5 m off (`QueueAhead`). Called in from the queue, within 30 m, it goes straight in |
| ⏳ not here | a second fire ENGINE's stand: the HQ sends one, and `FindEngineStand` does not know of another |

**The 425 m jump** was not here but in the vehicle contact: [DESIGN_Vehicle_Collisions](../vehicle-tactics/DESIGN_Vehicle_Collisions.md).

### 21.6h AS BUILT — CE-13371: a vehicle held for good near its stand is on its stand *(tutorial, `2026-12-31`; [plan](../../blueprints/batches/PLAN_Coordinator_Incident_Finish.md))*

**INVENTORY** *(grep, then `search_graph` for `OnItsStand|EmergencyRunState|LegOf|OnStand|Standing`; coverage cannot be checked through the CLI)*: a run ended short of its stand only for a WRECK (`WreckAhead`, `WreckOn`; CE-15046), and the HQ repeated the same test in `OnItsStand` before it ordered the crew out
(`OrderCordon`, `OrderMedics`). Nothing else ended it.

```mermaid
sequenceDiagram
  participant R as EmergencyRun (the vehicle)
  participant HQ as dispatch HQ (IncidentScene)
  participant C as crew
  R->>R: within 30 m of its stand, no nearer by 1 m for 20 s
  R->>R: stop, the leg is ended (Working)
  loop every tick
    HQ->>R: near its stand, standing, no move of its own?
  end
  Note over HQ: true for 4 s (IncidentPicture.StoppedSince)
  HQ->>C: SecureScene / MedicalResponse
```
*What the picture shows: one judge. The run decides that it is held; the HQ only sees that it has stopped driving, never why.*

⭐ **CE-16046 (`2027-01-01`, ship): and one that stands STILL for 20 s anywhere on scene (60 m, `HeldOnSceneM` = the HQ's own "on scene").** 📐 `ir-incident-medics`, with the scene planned again round the blast: the ambulance came
down the police cars' one-lane street and stood behind them 39 m from its stand, 31 m from the casualties, its crew aboard to the end. Within 30 m the two rules above are unchanged.
⭐ **And it stops short of a WOUNDED civilian who stands waiting, as it does of a man lying down** (CE-18122's rule, `ManDownAhead`): he holds his place for the medics (CE-18124), so neither gave way. 📐 `ir-incident-medics`: the called-in ambulance
drove over the walking wounded man at 160 s. Both are looked out for from 60 m off the stand (on scene): from 30 m on, he was already 2 m before its nose.

| decision | why |
|---|---|
| "no nearer", not "standing" | a hull looking for a way round backs up and comes on again: it never stands long |
| 20 s, not the 10 s first proposed | going round a parked vehicle (CE-13369) takes up to about 18 s, and it should get there when it can |
| ⭐ `CE-18123`: standing STILL 6 s is held too | one with a way round starts on it after 3 s; 📐 a police car stood beside the bleeding man 24 s with its crew aboard |
| ⭐ `CE-18123`: called in, and nearer to its stand than the rendezvous is ⇒ straight in | 📐 the police drove 110 m away to the rendezvous and back; the 25 s cost the casualty his life |
| ⭐ `CE-18123`: NOT called in and on its own way (the traffic has no open road to the rendezvous) ⇒ it waits 70 m from its stand, never through the scene | 📐 the hospital west of the square, every waiting place east of it (the query prefers the nearest station's side): the ambulance stood in the square before it was secure |
| ⭐ `CE-18124`: leaving, home nearer than the exit road ⇒ straight home | the exit road is the rendezvous, often beyond the scene |
| ⭐ `CE-18124`: a wounded man standing still does not step aside (`CarKinematicsSystem`, as a man down) | 📐 at the CCS he gave way to every medic who came to treat him |
| ⭐ `CE-18125`: the police fetch a P1 beside a fire; only one IN it (2 m of its edge) is the firefighters' (`FindCasualtiesToFetch`, the treatment ask with that margin) | C3's own words; 📐 with the water's 15 m, two men 8 m from a burning car bled out while the police stood 40 m off |
| ⭐ `CE-18126`: ground that burns is priced ×200 for every route on foot or wheels (`UnderFireSight.BurningOf`, built in the same serial pass as the places under fire) | 📐 a policeman and two walking wounded crossed the burning hall. Priced, never closed: a firefighter's way ends in it |
| ⭐ `CE-18129`: a paramedic who could not load the man he HOLDS tries again; the ambulance taken ⇒ he lays him down first | 📐 one failed walk at the crowded CCS and he kept him in his arms to the end |
| ⭐ `CE-18131`: a wounded man takes no idle step (`RestlessHolds.Hurt`; the scoot under fire stays his) | 📐 `ir-incident-medics`: at the collection point he stepped half a metre aside every few seconds, three paramedics after him for 150 s, and nobody treated him |
| ⭐⭐ `CE-18132`: a man busy with his hands (treating, on the phone, hands up) takes no idle step (`RestlessHold.Busy`) | 📐 `lc-showcase-square`: the first aider was sent out of reach every 6 s and his 12 s of treatment began anew; the man bled out under his hands |
| the HQ waits 4 s | a run between two tries (2 s), or one just called in and still at its rendezvous, also has no move |
| the wreck rules stay | they stop it at once, before it drives into one |
| ⭐ `CE-18122`: and so does a living man lying in its way (`IncidentScene.ManDownAhead`) | 📐 `ir-incident-medics`: the second ambulance rolled over the casualty waiting at the CCS. Here and not in the mover: a tank under fire keeps its own rule (CE-6014), a crew that has come for him gets out |
| ⭐ `CE-18121`: whoever holds a man keeps him until he sets him down (`Embarkation.HeldBy`) | both medics raised one casualty in the same tick |

### 21.6i AS BUILT — CE-13434: the vehicles of a big incident do not pile up *(aero, `2027-01-01`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Aero_Emergency_Vehicle_Pileup.md); build-state: BUILT)*

🔒 User, watching `lc-showcase-square`: the emergency vehicles *"crash into each other and never get free"* · *"recovery from mutual block mechanism might be missing?"* (it was).

**INVENTORY** *(grep over the run, the HQ and the mover; the codebase graph on this machine held only a scratch project, so it was not used: coverage is grep's)*: the HQ sends every run from `IncidentScene.Run`; the places are
`IncidentPlaces` (§21.6g); the run is `EmergencyRunBehavior.Tick`; braking and going round are `CarKinematicsSystem` (Motion Domains §5f.3). Nothing new owns a thing: each rule went where its neighbour is.

```mermaid
classDiagram
  class IncidentPlaces { <<existing>> Take() HeldBy() Release() ; HasFree() NEW }
  class IncidentPicture { <<existing>> Stands Waiting AmbulancesCalledIn ; AmbulancesWaiting NEW }
  class IncidentScene { <<existing>> Run() CallIn() ; FreePlaces() NEW }
  class EmergencyRunBehavior { <<existing>> Tick() ; LevelWith() NEW ; ExitDetourM NEW }
  class CarKinematicsSystem { <<existing>> AnimalYieldSpeed GoRound ; MeetSpeed MutualBlock LeavesItRoom NEW }
  IncidentPicture *-- "2" IncidentPlaces
  IncidentScene --> IncidentPicture
  IncidentScene ..> EmergencyRunBehavior : the order
  EmergencyRunBehavior ..> CarKinematicsSystem : the move
```
*What the picture shows: three owners, one rule each: who gets a place (the HQ), how it is stood on (the run), what two that meet do (the mover, every vehicle).*

```mermaid
sequenceDiagram
  participant HQ as dispatch HQ
  participant T as Stands
  participant A2 as ambulance 2
  participant A1 as ambulance 1
  HQ->>T: Take(ambulance 2)
  T-->>HQ: none free
  HQ->>A2: EmergencyRun to its own waiting place, NOT called in
  A1->>A1: casualty aboard, drives home
  HQ->>T: FreePlaces: its holder carries a casualty away (or is gone)
  HQ->>A2: called in, to the stand that came free
```
*What the picture shows: a stand is never shared; the wait ends by a place coming free, not by a timer.*

| what was wrong *(measured)* | the rule now |
|---|---|
| no stand left ⇒ the service's FIRST stand again: 📐 the user's run, (710, 400) to two ambulances, (720, 400) to two police cars | its own waiting place; an ambulance is called in when a stand is free, a police car's crew walks |
| a place was held for good, by vehicles long gone | `FreePlaces`: free once the holder is no living vehicle of the HQ, a stand also once its ambulance has left the scene with a casualty |
| 4 waiting places for 8 vehicles, the rest sent to the first one: 📐 five at (650, 510), the first contact there | waiting places up to 160 m from the rendezvous (was 80): 📐 each vehicle its own, in three streets |
| the stand is a point in the MIDDLE of the road: 📐 each drove up level with it, turned square across the street and stood so (31°, 47°, 54°) | level with it in its own lane, along the street, it stops there (`LevelWith`) |
| "arrived" is within 8 m of the stand, its hull drove on to the point itself: 📐 `lc-showcase-square`, 345 s: 38° across the street on it, held there by people for good | arrived ⇒ it stops there (not at an accident, where the place is in the closed lane) |
| the exit road is the rendezvous: 📐 the loaded ambulance drove 130 m north and back through the scene to a hospital in the west, bumping a parked one | straight home when the exit road makes the way more than 40 m longer |
| two that meet: nothing braked for one coming the other way, and two nose to nose each waited for the other | Motion Domains §5f.3 |
| a run on its own way stood still with its move on and nothing noticed: 📐 drone's `tut-119` | after 20 s still it asks for the move again, with fresh tries to get free |
| a loaded ambulance had its way out turning off before a hurt man 2.3 m ahead, and the 3 m it keeps when driving straight held it for good: 📐 `tut-119` | on a rehearsed way round it creeps past him at the passing crawl, as past a parked car; never nearer its nose than 0.8 m (`CarKinematicsSystem`) |
| an arriving ambulance at 10 m/s met the loaded one coming out head-on and the knock killed the man aboard: 📐 `ir-incident-medics`, 289 s | within 60 m of a big incident's stand every emergency run drives at `SceneSpeed`, in and out (`EmergencyRunBehavior.OnScene`) |
| a vehicle with all three tries used waited 20 s more before its move failed | 5 s (`GivesUpAfterSeconds`) |
| `CE-19058`: the CCS was planned 5.5 m from a bleeding man, so he counted as brought in and nobody treated him: 📐 `ir-incident-medics` | brought in = at the CCS AND his bleeding stopped (`SecureSceneBehavior.Delivered`) |
| `CE-19059`: two officers, one giving first aid, the other on his post: "men less one for the aider" came to none ⇒ the scene never secure: 📐 `lc-showcase-square`, 32 / 36 | the aider is left out of the count by name (`LiveMen`) |

⏳ Not here: an empty ambulance nobody needs stays on its stand until the incident closes (CE-13432, §21.5a slice S3). ⚠ The user's full jam was never reproduced headless; each cause above was.

## 22. S4 — the police cordon, designed *(aero, `2026-12-29`; R-4456; [the handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md))*

### 21.6i AS BUILT — CE-15056: the hurt man who can walk, and two medics at one scene *(drone, `2027-01-01`; found walking tutorial T119)*

```mermaid
sequenceDiagram
  participant M as MedicalResponse (medic)
  participant Cl as his CasualtyClaim
  participant W as the hurt man (CivilianBehavior.Casualty)
  participant A as his ambulance (EmergencyRun)
  M->>Cl: Casualty = him
  Note over M: another medic claimed him in the same tick: the one farther from him lets go, asks for the next man
  W->>Cl: reads it twice a second: claimed, so he stays where he is
  M->>W: walks up to him (they keep no 1.6 m between them), kneels, Stabilised
  alt he is down
    M->>W: PickUp, LoadCasualty
  else he can walk, and nobody lies down at the scene
    M->>Cl: Boards = ambulance
    W->>A: walks there himself, takes a seat
  else he can walk, somebody lies down
    M->>M: the place is not his: on to the next man
  end
  M->>A: gets in himself
  A->>Cl: a loaded ambulance stands while a claim Boards it (the claim lapses after 60 s)
  A->>A: drives to the hospital
  Note over M: nobody left to treat: he goes back to the ambulance and gets in
```
*What the picture shows that the prose hid: everything goes through the medic's own claim. The hurt man, the other medic and the ambulance only READ it, so nothing writes another entity.*

| what was wrong, measured live | what is built | where |
|---|---|---|
| a driver at 37 of 100 HP (*Wounded*) could not be lifted (`Embarkation.TryEmbark`: only a man DOWN is carried): both medics tried for 100 s, the ambulance stood empty | he walks; collapsing on the way he is carried after all | `MedicalResponseBehavior.FirstStep / WalkHim` |
| ordered to `Embark`, his SOP answered "hurt, on another task" with `CivilianReact` 0.1 s later, and he wandered off | a civilian reads the claim inside his own Casualty state; ⭐ anyone else (a soldier, a policeman) still gets the `Embark` order | `CivilianBehavior.InMedicsHands`, `CasualtyClaim.Boards` |
| a medic walked 60 m behind a hurt man | claimed, he stands and waits | the same |
| two medics took one man in one tick and pushed each other out of reach until he died | the tie-break `CasualtyClaim.Since` was made for; equal ⇒ the NEARER one keeps him (📐 by id, the driver of `lc-showcase-traffic-accident` bled out) | `MedicalResponseBehavior.AnotherHasHim` |
| a medic circled a CROUCHING man at 1.6–1.9 m for 80 s (two walkers keep 1.6 m, his reach is 1.6 m) | medic and his patient keep no distance, both ways | `CarKinematicsSystem.PatientOf` |
| the ambulance left the tick the hurt man was in and killed the medic walking to his door | it waits while a live claim boards it | `EmergencyRunBehavior.MedicComes` |
| the second medic was left standing in the street | `GoBack` | `MedicalResponseBehavior` |

⭐ C4 holds: a walking man never takes the place while a living man lies down within the medic's search radius (`SomebodyIsWorse`).
⭐ **CE-15057** *(same day)*: the admission at the hospital (`HospitalAdmission.AdmitFrom`: it unloads and deletes the patient and takes a bed) is a follow-up of the brains' phase (`EmergencyRunBehavior.AdmitAfterPhase`), as the handover of prisoners is.

### 21.6k AS BUILT — CE-13470: a hurt driver gets out of the wreck *(ship, `2027-01-02`)*

| rule | why |
|---|---|
| a WOUNDED civilian (he can walk) in a standing civilian car collects himself for 6 s, then gets out by his door (`CivilianBehavior.Casualty`, the panicking driver's own `GetsOutOfTheCar`); an incapacitated one waits in his seat for the medics | before, he sat in the wreck for good unless a medic called him into the ambulance |
| then he waits BESIDE THE ROAD at his car, straight out from the side he got out on (1.2 m clear of the lanes); after a real explosion he still goes clear of it | 📐 `ir-traffic-accident`: he walked 60 m down the street "from the fright" (the crash itself), in front of the police car, which stopped behind him |

### 22.1 Row 1 — `SecureScene` (CE-13319, PD-4) *(build-state: READY-TO-BUILD — R-4456)*

**INVENTORY** *(queries run; ⚠ `check_index_coverage` is not available through the CLI, so "missing" is "not found by these")*:
`search_graph name_pattern ".*HoldTheLine.*" label Class` → **6** (`HoldTheLineBehavior` + its `Params` / `Blackboard` / `State` / `JsonDto` + its test) ·
`".*CoveragePost.*"` → **4**, `CoveragePosts` a static class, **6 in-edges** · `".*RoadClosure.*"` → **0 in the graph**, but grep finds
`IRoadClosureSource` consumed by `BridgeClosureSystem.cs:72, :146` — ⚠ **the graph missed an interface the grep has**, so both were run ·
`".*(RoadNet|RoadGraph|SumoNet|RoadIndex).*" label Class` → `RoadGraphIndex` (`Navigation/RoadGraphIndex.cs:17-71`), `RoadGraphNavigator` (23 in-edges) ·
`".*(Cordon|Checkpoint|Picket).*"` → **527, all documentation sections — no code** ⇒ nothing to extend, this is new ·
`".*(RoadCrossing|RoadsIn|RoadEntry).*"` → **1, an unrelated test** ⇒ **no road-crossings query exists**.
📌 **And `BridgeClosureTests.cs:227` already writes `new IRoadClosureSource[] { cordon }`** — a cordon source was anticipated by the seam's own test.

⛔ **`FormationType.Ring` does NOT exist** (`FormationEnums.cs:6` — `Column, Wedge, Line, Custom`), and it is a **`CarKinem` VEHICLE** formation.
⇒ §3.3's assumption is **false and unnecessary**: the posts come from the query, so no formation is involved. *(The handoff asked for this measurement first.)*

```mermaid
classDiagram
  direction LR
  class SecureSceneBehavior { <<NEW>> plans the rings, claims a post per crossing, reports scene secure }
  class SecureSceneState { <<NEW blackboard>> +EqsSensorHandle Crossings +Vector3 Inner Outer +byte Asked Answered Posted Secure }
  class HoldTheLineBehavior { <<existing>> HoldTheLineBehavior.cs — a man holds a post FACING OUT }
  class CoveragePosts { <<existing, CE-2373>> CoveragePosts.cs — greedy posts whose views UNION to an area }
  class FindRoadCrossings { <<NEW EQS template>> }
  class RoadCrossingsGenerator { <<NEW, FDP Spatial/Eqs>> where the road graph crosses the outer ring }
  class RoadGraphIndex { <<existing>> Navigation/RoadGraphIndex.cs }
  class CoverPointsGenerator { <<existing>> the generator PATTERN copied }
  class IncidentPicture { <<NOT BUILT — behaviors S3 CE-13315>> the report path — scene secure }
  SecureSceneBehavior --> SecureSceneState
  SecureSceneBehavior ..> FindRoadCrossings : asks ONCE
  FindRoadCrossings --> RoadCrossingsGenerator
  RoadCrossingsGenerator --> RoadGraphIndex : reads the roads ON THE SIMHOST (R-3151)
  RoadCrossingsGenerator ..> CoverPointsGenerator : same shape
  SecureSceneBehavior --> CoveragePosts : gaps over 60 m
  SecureSceneBehavior --> HoldTheLineBehavior : one per post, facing OUT
  SecureSceneBehavior --> IncidentPicture : reports secure (PD-6)
```
*What the picture shows that the prose hid: **nothing about standing on a post is new.** `HoldTheLine` already holds one facing out and `CoveragePosts`
already chooses posts that cover an area — the only new code is **where the roads cross the ring**, and that is an EQS answer because a brain may not read
terrain (R-3151). ⛔ No formation appears anywhere.*

```mermaid
sequenceDiagram
  participant P as police commander (brain)
  participant E as EQS (FindRoadCrossings, SimHost)
  participant M as each policeman
  participant I as IncidentPicture
  P->>P: inner from hazards and casualties, outer = inner + SOP margin (IR-18)
  P->>E: ask ONCE for the crossings of the outer ring
  E-->>P: crossing points, nearest first
  P->>P: CoveragePosts fills any gap over 60 m
  loop one per post
    P->>M: take this post (HoldTheLine, facing OUT)
    M-->>P: held
  end
  P->>I: scene secure (PD-6) — only once EVERY post is held
```
*What the picture shows that the prose hid: the ask is **once**, not per frame, and `scene secure` is gated on **every** post being held — so a cordon with one
unmanned crossing never reports secure.*

```mermaid
graph TD
  subgraph "who runs it each frame"
    BP[BrainPhase, per entity, parallel] --> SB[SecureSceneBehavior]
    EQ[EqsSolverSystem on the SimHost] --> RG[RoadCrossingsGenerator]
  end
  SB -. "asks, does not read terrain (R-3151)" .-> EQ
  BC[BridgeClosureSystem] --> SRC["IRoadClosureSource[] — row 2 adds the cordon"]
  style SRC fill:#cfc
```
*What the picture shows that the prose hid: the generator runs in the **EQS solver on the SimHost**, never in the brain's phase — and the SUMO closure enters
through a seam `BridgeClosureSystem` **already consumes**, so row 2 adds a source and never a second writer.*

#### 22.1a As built — the ROAD-CROSSINGS half *(aero, `2026-12-29`; the EQS half of CE-13319; `SecureSceneBehavior` is still ⏳ NOT BUILT)*

⭐ **Built:** `RoadCrossingsGenerator` + the `FindRoadCrossings` template, both in `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/RoadCrossings.cs` — the one NEW mechanism
of row 1; everything else in §22.1's class diagram already existed. Rails: `RoadCrossingsGeneratorTests.CE13319_*` (9), plus the template's id in the shared
`StarterTemplate_BlueprintIdIsTheHashOfItsAssetId` theory.

| the diagram said | as built — unchanged unless the row says otherwise |
|---|---|
| `RoadCrossingsGenerator --> RoadGraphIndex : reads the roads ON THE SIMHOST` | ⚠ **deviation, kept:** it walks `Segments` directly. `RoadGraphIndex` is a per-node *adjacency* index (CSR of incident segments, junction radii) — it answers *"what meets at this node"*, and a ring crossing is a *segment* question. The SimHost half of the claim stands: the graph is read in the solver, never in the brain (R-3151). ⚠⚠ **CORRECTED `2026-12-29` after the first live run** — see §22.1e: the graph comes from the **`ZoneEnvironmentData` ECS singleton**, with `RoadNetworkHolder` only as a fallback. Reading the holder first answered ZERO crossings in the editor |
| `..> CoverPointsGenerator : same shape` | ✅ `IEqsGenerator` implemented directly, candidates written into the solver's span, zero allocation, no LINQ |
| the ask is ONCE | ✅ the template is anchored on **slot 1** (the scene — an entity or the ask's `ContextPoint1`), `SearchRadius` = the outer ring; no scene ⇒ **−1**, not 0, so the solver publishes nothing rather than "no roads" |

⭐ **Three facts the design did not carry, measured while building:**

| | |
|---|---|
| ⭐⭐ **a sample landing EXACTLY on the ring is ONE crossing** | 📌 counting "on the ring" as outside emitted the crossing **twice** (a 200 m arm sampled every 5 m is crossed at exactly 50 m) — **two posts on one road**, a realism defect. Inside is `gap <= 0` on both sides of the step. ⚠ It was HIDDEN by the separation dedupe and only a mutation found it, so `CE13319_ASampleLandingOnTheRing_IsOneCrossingNotTwo` pins it with the dedupe **off** |
| ⭐ **the cheap reject is the Bézier HULL box**, not the chord | a Hermite segment never leaves the box of `P0, P0 + T0/3, P1 − T1/3, P1`; a box wholly inside the cordon or wholly beyond it cannot cross ⇒ one clamp-and-compare per segment on a 19 000-segment graph. Measured independent of the sampling guard (a mutation making it always pass changes no answer) |
| ⭐ **two carriageways 10 m apart are ONE road in** | `MinSeparationMetres` (10 m) — otherwise a dual carriageway gets two posts facing the same way |

⛔ **`DefencePosts` / `DefencePlan.Step` were examined and NOT extended** (the seam law asks why): they are the squad DEFENCE's post table and planner — windows,
roofs, frames, set-back, hunters, shoot-and-move, a 900-line staged ask machine. The cordon's rule is "one post per road in, facing out", so `SecureScene` reuses
`HoldTheLineBehavior` and `CoveragePosts` as §22.1 draws it, and takes nothing from `DefencePosts`. ⚠ If the cordon ever needs men ASSIGNED to posts by coverage,
`DefencePlan.PickAll`'s nearest-free assignment is the piece to lift — not the table.

#### 22.2a Inside the cordon, as built — THREE existing mechanisms, no new ones *(aero, `2026-12-29`; CE-13320)*

**INVENTORY** *(graph + grep; ⚠ `check_index_coverage` is not available through the CLI, so "missing" is "not found by these")*:
`search_graph ".*(Warn|Disperse|Cordon).*" label Class` → nothing that warns a civilian · `scripts/find.sh Dispersing` → **2 hits, and the second is the
declaration**: `CivilianMode.Dispersing = 10` exists and `CrowdSystem.cs:94` READS it — ⛔ **nothing in production ever SETS it** (a mode designed in and
never driven, the `R-129` shape) · `CivilianState.SetMode` is a **self-write** seam, so a cordon may not push a civilian into it (the parallel rule) ·
⭐⭐ **`TrafficPanicSystem` (`TrafficPanic.cs`, AQ93 §15 K4/K5) already turns a SUMO pedestrian inside an incident's radius into OUR civilian KEEPING HIS
NETWORK ID**, born aware of the incident.

| row 2's piece | as built | why nothing new |
|---|---|---|
| ⭐ **SUMO closed inside the ring** | `CordonClosureSource` + `CordonRefreshSystem` (`Hrot.Traffic`), in `TrafficPack`'s source list — which was EMPTY before | `BridgeClosureSystem` stays the ONE writer (CE-13298); the source only ADDS edges |
| ⭐⭐ **a SUMO walker crossing the ring becomes our civilian, same id, and is warned** | a live cordon is now an **INCIDENT** for `TrafficPanicSystem`: its ring is added to the frame's incidents beside the shots and blasts | ⛔ no second converter and no second civilian machine — the existing path already keeps the id and gives him the scene as his fright |
| ⏳ **an explicit warning ⇒ `Dispersing`** | NOT built | the mode exists and has a reader; what it needs is a DRIVER on the civilian's own side (he decides — `SetMode` is a self-write), reading the cordon he stands in |

⭐ **The cordon's geometry is `CordonState.Scene` / `.Outer`, seeded when the behaviour starts**, so the roads close and the walkers are taken while the
constables are still walking to their posts — which is what a real cordon does.

#### 22.1a-bis ⚠ A PREMISE OF §22.1 MEASURES FALSE — `IncidentPicture` is NOT built *(aero, `2026-12-29`; R-106)*

📐 **Measured** (`scripts/find.sh IncidentPicture`): **zero code hits** — every hit is in `docs/`. §22.1's class diagram labels it `<<existing, IR-20>>`; that
label was **wrong** and is corrected above. It is **behaviors' S3 row CE-13315** (the dispatch HQ), dispatched `2026-12-28` and not yet landed — §18.1 moved the
picture onto the HQ, and the [S4 handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md) itself says the HQ "orders the cordon
later and reads its report".

⇒ **R-106: the item is not stopped, the blocked PART is.** Everything in §22.1 except the last arrow is unaffected — the rings, the ask, the gap fill, the posts,
the facing, and knowing that every post is held.

| the reporting half, as built now | why not the alternatives |
|---|---|
| ⭐ **`SecureScene` sets `Secure` in its OWN state** once every post is held, and that is what `ir-police-cordon` checks | — |
| ⛔ build a minimal `IncidentPicture` here | **a second producer of one piece of state** (ruling 9, R-132) — behaviors owns it, and two copies of a shared picture is exactly the disease |
| ⛔ wait for CE-13315 | the protocol forbids waiting; the rest of the row is buildable today |

✅ **ANSWERED and BUILT `2026-12-29`.** Behaviors' [reply](../../blueprints/batches/NOTE_Behaviors_To_Aero_Secure_As_A_Progress_Report.md): ⛔ no component on
their side either — the HQ reads the cordon through the **ordinary report path**. ⇒ the one line is `CommandNodes.ReportProgress(world, self,
ProgressKind.ObjectiveSecure, scene)` the moment `Secure` RISES (⛔ never every tick), and their incident machine moves to **Working** on that group's row.
⭐ Still ONE producer: `CordonState` for the scenario and the traffic closure, the progress report for the HQ — ⛔ and no `IncidentPicture` written here.

#### 22.1b How a post is GIVEN and FACED — the commander→member seam, measured *(aero, `2026-12-29`; build-state: READY-TO-BUILD — R-4456)*

⚠ **§22.1's class diagram draws `SecureSceneBehavior --> HoldTheLineBehavior : one per post, facing OUT` and says nothing about HOW.** Three things were
measured before writing any of it, and two of them change what gets built.

| the question | measured | consequence |
|---|---|---|
| how does a commander make a subordinate run a named behaviour? | **`AssignTacticalIntentEvent`** — `{ Entity = member, IntentId = "<BehaviorName>", JsonParams, Origin = BehaviorOrigin.Superior }`, published on the bus (`HillAttackCommanderNodes.cs:155` is the precedent: dispatch, then watch `BehaviorState.ActiveBehaviorHash` for the run to start) | ⭐ a **bus publish**, so the cross-entity effect is a command, never a direct write — the parallel rule is met by construction |
| does `HoldTheLine` carry a post, or a facing? | ⛔ **neither.** `HoldTheLineParamsJsonDto` is `Reach` + `Hold` only; the post is "where he stood when the behaviour started" (`HoldTheLineBehavior.cs:82`) | ⇒ the man is MOVED to his crossing first, and the behaviour is assigned on arrival; **the facing must come from somewhere else** |
| what makes a posted man FACE a direction? | **`SetEngagementAreaEvent`** with `Origin = Superior` — the one seam a commander already uses for a member's sector (`SquadManeuverRunner.Sector`, CE-2302 / DA-24) | ⭐ "facing out" = an arc centred on the OUTWARD bearing (scene → his post). ⛔ No new facing mechanism |

⛔⛔ **REJECTED: posting the men with a squad play's `MemberOrderKind.Watch`** *(it looked right — `MemberOrder` already carries `Point` + `Sector`, and `SquadDefend`
posts its men exactly so)*. 🔴 **The one fact that killed it: `EscalationLadder.Watch` has exactly ONE production caller — `HoldTheLineBehavior.cs:90`.** A
`Watch`-posted policeman therefore **never warns anybody**; the gate's own ladder (`AimAndFireExecutor.cs:791`) applies only when he is already FIRING. ⇒ a cordon
of `Watch` posts would stand silent, and *"a civilian walking in is warned and turns away"* is an expect row of `ir-police-cordon`. **§22.1's diagram was right.**

```mermaid
sequenceDiagram
  participant P as police commander (SecureScene)
  participant E as EQS (FindRoadCrossings, SimHost)
  participant B as the bus
  participant M as policeman i
  P->>E: ask ONCE — scene in slot 1, radius = the outer ring
  E-->>P: the crossings, nearest first
  P->>P: CoveragePosts fills any gap wider than the SOP's
  loop one per post, while he has no post
    P->>B: AssignTacticalIntent MoveToLocation(post i), Origin Superior
    B->>M: he walks to the crossing
    M-->>P: within PostRadius of it
    P->>B: AssignTacticalIntent HoldTheLine, Origin Superior
    P->>B: SetEngagementArea arc round the OUTWARD bearing, Origin Superior
    B->>M: he holds the post, facing out, warning what he sees
  end
  P->>P: every post held?
  P->>B: scene secure (PD-6)
```
*What the picture shows that the prose hid: **two assignments per man, not one** — the move must finish before `HoldTheLine` starts, because the behaviour takes
his post from where he is standing. And the facing is a THIRD message, on the sector seam, not a parameter of the behaviour.*

```mermaid
graph TD
  SS[SecureScene on the commander] -->|AssignTacticalIntentEvent| BUS[the bus]
  SS -->|SetEngagementAreaEvent| BUS
  BUS --> ING[the behaviour ingress] --> MAN[policeman: MoveToLocation, then HoldTheLine]
  MAN --> LAD["EscalationLadder.Watch — HoldTheLine's ONLY production caller"]
  SS -.->|"rejected: a Watch order never reaches the ladder"| LAD
  style LAD fill:#fdd
```
*What the picture shows that the prose hid: the warning ladder hangs off **one** behaviour. Any post route that does not end in `HoldTheLine` is a silent cordon,
whatever else it gets right.*

⭐ **Still to decide when built, and small:** the outward arc's half-width, and whether `Hold` (how far he may be drawn off, default 3 m) wants a cordon value.
Both are SOP params with a PLAN §7 default, per the handoff.

#### 22.1c The GAP FILL is geometric — ⛔ not `CoveragePosts` *(aero, `2026-12-29`; a measured deviation from §22.1's class diagram)*

📐 **Measured:** `CoveragePosts` (CE-2373) has ONE production driver — `DefencePlan.cs:827`, which builds a `WorldSurveyRequest.Fan` of 16 rays per candidate and
reads the answer back. Its question is *"which of these posts SEE the defended area"*, and it costs a **survey round trip** on top of the crossings ask.

⭐ **The cordon's cue is a different question.** `ir-police-cordon`'s row is *"no gap > 60 m without a post"* — about the RING, not about what can be seen. So the
fill is geometric: the posts' bearings round the scene are sorted, and any stretch longer than the SOP's `MaxGap` gets evenly spaced posts on the ring until none
is. With no road at all the whole ring is posted by the same rule, so a cordon in open ground is never empty.

| | |
|---|---|
| ⭐ kept | one ask, not two; the answer is deterministic and needs no visibility data; the expect row is satisfied by construction |
| ⚠ given up | a filled post may stand where it sees little. **If the scenario shows that, `CoveragePosts` is the right tool and this becomes a second pass over the FILLED posts only** — the roads' posts are never negotiable, they block the roads |
| ⛔ not done | a second copy of either mechanism. `CoveragePosts` is untouched |

#### 22.1d `CordonState` — the cordon as DATA, so the scene-secure row is machine-checkable *(aero, `2026-12-29`)*

⚠ §22.1a-bis leaves `Secure` in the commander's blackboard. ⛔ **A blackboard is not in the entity dump, so no `checks.json` row can read it** — and R-4277 says a
feature is done when the MACHINE judges it. ⛔ It is also unreadable from another node, and §18.1 puts the picture on the dispatch HQ.

⇒ ⭐ the cordon's result is a small **unmanaged** component on the commander (the NEW COMPONENTS rule: fixed-size fields, no managed members; written only by its
own entity's brain, so the parallel rule holds by construction), carrying how many posts the plan has, how many are held, and whether the scene is secure.
⭐ A scenario then reads `{"on": "field", "who": "<commander>", "path": "CordonState.Secure", "op": "==", "value": 1}`, and behaviors' HQ reads the same component
when CE-13315 lands — ⛔ **one producer, one piece of state**, which is exactly why no `IncidentPicture` is built here.

#### 22.1e What `ir-police-cordon` found that every unit rail missed *(aero, `2026-12-29`)*

🔴 **The defect: an EQS answer's span is the buffer's CAPACITY (16), never its `Count`.** `EqsCognitiveBuffer.GetSpanRO()` returns 16 results whatever the
solver wrote, so four crossings come back as **four results and twelve ZEROED ones**. `Plan` looped the span's `Length` ⇒ twelve posts at the ORIGIN, a plan of
16 for a unit of 8, "secure" that could never be reached, and constables walking to (0, 0).

| ⚠ why no rail saw it | ⭐ what now pins it |
|---|---|
| all eight unit rails built the plan DIRECTLY (a `Planned(...)` helper), so none ever passed a real `EqsCognitiveBuffer` through `Plan` — the one seam where the trap lives | `CE13319_ThePlan_ReadsTheAnswersCount_NotItsSpanCapacity` builds a buffer with `Count = 4` and asserts the plan is 8 and **no post is at the origin**; red-proved by restoring the `found.Length` loop |

⭐ **And one of my own expect rows was a FALSE PASS**: *"a constable stands on the south road crossing"* passed at **t 0 s** because the squad formed up 5 m from
that crossing — the once-row trap (`DESIGN_Scenario_Regression` §3a) this lane had already been bitten by. The form-up line moved to y 80, clear of every
crossing, so no row can pass before anyone moves.

🔴 **The SECOND defect the same run found, and it is the bigger one: the generator read the WRONG SOURCE for the road graph.** It asked the
`RoadNetworkHolder` managed singleton; in a live editor run that answered **zero crossings**, so the cordon fell back to ringing the circle geometrically —
**6 posts and not one road posted**, while every unit rail (which sets the holder itself) stayed green.

📐 **Measured:** the in-world readers of the graph — `CarKinematicsSystem.cs:68`, `PathfindingSolverSystem.cs:142`, `GroundSurfaces.cs:28` — all read the
**`ZoneEnvironmentData` ECS singleton**, and `TerrainResidency.cs:444-446` publishes BOTH from the same staged network. The holder's own header says what it is:
*"a thread-safe projection ... for consumers that cannot reach the `ZoneEnvironmentData` ECS singleton"* — ⇒ **the singleton is the source; the holder is for
background readers**, and the solver's view need not carry a managed singleton at all. ⭐ Fixed: the singleton first, the holder (leased) as the fallback;
railed on the singleton path with NO holder present, red-proved.

📌 **The lesson, in one line:** a feature whose rails all bypass one seam has no cover on that seam, and the scenario is what finds it — exactly what R-4277
exists for. ⚠ Here the rails did worse than bypass it: by providing the holder themselves they made the WRONG source look right.

✅ **`CE-14040` RESOLVED `2026-12-29` by coordinator's [STEER](../../blueprints/batches/STEER_Coordinator_To_Aero_CE14040_The_Snapshot_Allowlist.md), and aero's own inference about it was WRONG.** The EQS solver reads a **SoD SNAPSHOT that copies only an ALLOWLIST of singletons** (`FDP/Engine/Fdp.Core/EntityRepository.Sync.cs`, its own comment: *"Only the EQS solver reads singletons from a SoD snapshot … Syncing all singletons would expose live-world state"*). `ICoverProvider` is on that list — **which is the whole reason cover answered and the roads did not** — and the road graph was not. ⭐ The fix is ONE line, `SyncSingletonById(source, GlobalComponentIds.RoadNetworkHolder)`, taken by aero as a named cross-lane edit; railed on a real snapshot (`CE14040_TheRoadGraph_IsOnTheSolverSnapshotsSingletonAllowlist`), red-proved by deleting the line.

⚠⚠ **The correction aero owes:** §22.1e previously called *"the generator read the WRONG SOURCE"* a finding and moved the read to `ZoneEnvironmentData`. **The source was never the problem.** The holder is the right one — it is the background reader's, and its LEASE survives a terrain republish mid-solve (CE-3128) — and `ZoneEnvironmentData` must NOT be synced (it is the in-world readers' copy, `NodeLocal`). The read is back on the holder and the superseded rail is marked. 📌 **The lesson: "cover works from this view and my thing does not" pointed at a difference between the two READS; the real difference was a LIST neither read could see.** A difference between two callers is not evidence about the callers.

⛔ **HISTORY — the finding as aero first wrote it:** the EQS solver's view carries no road graph at all. With the source corrected, a live run still answers
*"no graph"* on every tick of 180 s, while COVER answers from the same view. The terrain log says the graph WAS published, `TerrainResidency` sets
`ZoneEnvironmentData` (`:445`), the holder (`:1052`) and `ICoverProvider` (`:432`) on the same world, and `MirrorTerrain` copies all three. The view IS an
`EntityRepository` — the generator's own flag travels back through the solver, which is how this was measured. ⇒ **the gap is where the solver's world comes
from, not the generator**, and it is backend's seam: [NOTE](../../blueprints/batches/NOTE_Aero_To_Backend_Eqs_View_Has_No_Road_Graph.md),
[DECISIONS_Aero §2](../../blueprints/batches/DECISIONS_Aero.md).

⭐ **What was built so the fix is visible the moment it lands:** the generator distinguishes *"this node has NO road graph"* (one answer at the anchor carrying
`FlagNoRoadGraph`) from *"no road crosses the ring"* (open ground, a real answer), and `SecureScene` treats the first as **ignorance** — it plans nothing and
asks again rather than ringing the circle. ⛔ Latching it was a defect of its own: the first ask ran before the terrain was committed, and the cordon held that
answer for the whole run. `ir-police-cordon` is committed **RED** on exactly the blocked rows; ⛔ they are not weakened, because they are the feature.

### 22.2 Row 2 — inside the cordon (CE-13320, PD-5) *(build-state: READY-TO-BUILD — R-4456)*

⭐ **The one writer**: the cordon implements **`IRoadClosureSource`** and is handed to `BridgeClosureSystem` through its existing `sources` list
(`BridgeClosureSystem.cs:146`) — 📌 the seam's own test already names a `cordon`. ⛔ **Never a second closure writer** (CE-13298, `Ground_Patches §10`).
⭐ A warned civilian disperses through the civilian machine S3 extends (§20) — ⛔ **never a second civilian machine**.

**Measured `2026-12-29` (aero), so the build starts from facts:**

| | |
|---|---|
| the seam | `IRoadClosureSource` is two members — `int Version` (compared each frame, allocation-free) and `void AddClosedEdges(repo, TrafficNetCache? net, List<string> into)`. It ADDS edge ids; the writer drops duplicates and owns removal |
| where it is composed | ⭐ **`TrafficPack.cs:103`** — `new BridgeClosureSystem(Runtime, () => TrajectoryPool, Array.Empty<IRoadClosureSource>())`. ⇒ there are **no sources today**, and row 2 is one entry in that array, not a new system |
| what the source reads | ⭐⭐ **`CordonState`** (§22.1d) — it already carries `Scene` and `Outer`, so "the edges inside the outer ring" is a pure function of the component, with no second copy of the cordon's geometry and no coupling to the behaviour. `Version` is a cheap hash of the live cordons' (scene, radius, secure) |
| the cue | `{"on": "edge", "edge": "<sumo edge id>", "is": "closed"}` (CE-13290) already exists ⇒ `ir-no-run-over`'s rows need no new grammar |

⭐ **Why this is small:** §22.1d's component was chosen for the scenario's sake, and it turns out to be what makes the closure a pure read as well — ⛔ the
closure source never talks to the behaviour, so neither can drift from the other.

| **where they come from (IR-27, PD-2)** | its pad (`DroneStrikeGroups` CE-3921's launch point) · a news station for 429 · else the nearest map edge |
| **the news helicopter keeps clear** | its orbit centre is offset ≥ 300 m from the police orbit's and it flies higher — a param, not a new rule |
| **neither lands** | the watch orbit never issues a Ground point; landing is row 2's and the station's |
| **scenario** | `ir-helicopters` on `living-town`, realism rows first |

## 23. S5 — the helicopters *(drone, `2026-12-29`; R-4456; [the handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Drone_Living_City_S5_Helicopters.md))*

### 23.1 INVENTORY — measured `2026-12-29` *(⚠ grep + call-site reads; the codebase-memory graph held only a stale scratchpad project and its query timed out, so **coverage could not be graph-confirmed**)*

| asked | found |
|---|---|
| what flies a helicopter | **`RotorcraftModel`** (`FDP/Toolkits/Fdp.Toolkits/Motion/RotorcraftModel.cs`) — a point mass that hovers, climbs, flies an `AirPath` route, and **lands on a point** (`LandOnPointM`, `NavigationPhase.Landed`, CE-3778) |
| the orbit IR-21 names | ⛔ **`AirFollower.OrbitCenter` is written ONLY by `FixedWingModel`** (`FixedWingModel.cs`, `.Display.cs` — the two producers). `RotorcraftModel` never reads or writes it |
| what the drones actually orbit with | ⭐⭐ **`AirAttackNodes.SearchCircle` — "the ONE search circle"**, used by `DroneReconBehavior:149`, `DroneFpvHuntBehavior:239`, `DroneBomberRaidBehavior:138`, each with `AirAttackNodes.CircleArrivalM(radius)` and a plain `LocomotionMoveTo` |
| where an aircraft starts / lands | **`DroneStrikeGroups`** CE-3921 — *"the ONE 'where does a STATION's AIRCRAFT start and land'"*, with `IsAircraft(type)` |
| the station's send | **`StationLaunchBehavior`** (CE-13295) — a station post sends vehicles out |
| the types | 427 air ambulance · 428 police helicopter · 429 news helicopter, each with an `EmergencyServiceDto` (§19.1, CE-13296) |

### 23.2 ⚠ IR-21's premise measured FALSE for a rotorcraft — and the intent survives

⛔ **§18 M5 revised IR-21 to *"a thin behaviour over the EXISTING `AirFollower` orbit — no new orbit code"*.** 📐 That is **not buildable for a helicopter**: `AirFollower.OrbitCenter` is a **`FixedWingModel`** construct (its post-route hold circle), and a helicopter runs `RotorcraftModel`, which never touches it. ⚠ The named precedent does not support it either — **`DroneRecon` does not use `AirFollower`'s orbit**; it flies `SearchCircle` points.

⭐ **The intent — "no new orbit code" — is met by the OTHER existing piece:** the watch orbit issues `LocomotionMoveTo` at `AirAttackNodes.SearchCircle(at, centre, radius)`, exactly as the three drone behaviours do. ⛔ No second orbit implementation (CLAUDE.md *shared, never duplicated*); ⭐ and it works for **any** locomotion, which `AirFollower`'s does not. 📄 Recorded as a premise correction in [`DECISIONS_Drone` §8](../../blueprints/batches/DECISIONS_Drone.md).

### 23.3 Row 1 — the watch orbit (CE-13317, PD-1, IR-21 / IR-27) *(build-state: BUILT — R-4456; `WatchOrbitBehavior` + `WatchOrbitBehaviorTests`, 6 rails, 3 mutations red-proved)*

```mermaid
classDiagram
    class WatchOrbitBehavior {
        <<new, CE-13317>>
        +Tick(world, self) NodeStatus
        -StageToScene / StageOrbit / StageHome
    }
    class WatchOrbitParams {
        <<new, unmanaged>>
        +Entity Scene
        +float RadiusM
        +float HeightAgl
        +float StandoffM
        +byte Stage
        +Vector3 Home
    }
    class AirAttackNodes {
        <<exists>>
        +SearchCircle(at, centre, radius) Vector2
        +CircleArrivalM(radius) float
    }
    class LocomotionMoveTo {
        <<exists>>
        +Issue(world, self, to, speed, arrive, source) bool
    }
    class DroneStrikeGroups {
        <<exists, CE-3921>>
        +IsAircraft(type) bool
        +LaunchPointOf(world, hq, forward) Vector3
    }
    class RotorcraftModel {
        <<exists>> flies the point it is given
    }
    WatchOrbitBehavior --> WatchOrbitParams : reads
    WatchOrbitBehavior --> AirAttackNodes : the ONE circle
    WatchOrbitBehavior --> LocomotionMoveTo : issues
    WatchOrbitBehavior --> DroneStrikeGroups : home / launch point
    LocomotionMoveTo --> RotorcraftModel : the model flies it
```
*What the picture shows that the prose hid: the new boxes are TWO (a behaviour and its params); every other box already exists, and no orbit maths is among the new ones.*

```mermaid
sequenceDiagram
    participant T as Trigger / mission plan
    participant B as WatchOrbitBehavior
    participant C as AirAttackNodes.SearchCircle
    participant M as LocomotionMoveTo → RotorcraftModel
    T->>B: start (Scene, Radius, Height, Standoff)
    B->>B: Stage = ToScene
    B->>M: Issue(scene + height)
    M-->>B: Arrived
    B->>B: Stage = Orbit
    loop every tick while orbiting
        B->>C: SearchCircle(at, scene, radius)
        C-->>B: the next point on the circle
        B->>M: Issue(point, CircleArrivalM(radius))
    end
    T->>B: released / scene cleared
    B->>B: Stage = Home
    B->>M: Issue(home = its pad, else the map edge it entered by)
```
*What the picture shows: the orbit is a per-tick re-issue of ONE move to a circle point — there is no orbit state to own, which is why no new orbit code is needed.*

```mermaid
graph TD
    P[living-town scenario · Trigger entity] -->|starts| B[WatchOrbitBehavior]
    B -->|per tick, BrainPhase| L[LocomotionMoveTo]
    L --> R[RotorcraftModel · AirMotionSystem]
    H[S3 dispatch HQ · CE-13315, behaviors] -.->|later, same entry| B
    style H stroke-dasharray: 5 5
```
*What the picture shows: the dashed edge is NOT built here — the HQ orders these later through the same entry (behaviors' S3), so this row must not grow its own dispatch.*

| | |
|---|---|
| ⛔ measured | NOTHING in HROT treats today: the squad medic (`CasualtyCareBehavior.cs`) covers, runs and carries — no kneel, no treatment phase |
| ⭐ the step (S4) | `TreatCasualty`, ONE node: to the casualty's side, facing him · `Crouched` + `GestureKind.Treating` (CE-13308) for the treatment time (an SOP param, IR-23) · then the Stabilise interaction to his Health owner (the revive path, Injury §9) · gesture cleared |
| ⭐ its users | the civil medic `MedicalResponse` (S4, §3.2) AND the squad medic `CasualtyCare` (treat before the carry) — ⛔ never two treatment steps |
| ⭐ the look | HROT sends ONE `Treating` byte; Unreal picks among its kneel-and-treat clips per medic (seeded by id, as `Wounded.Lying.<id % 6>`), so each clip unreal-ig adds works with no HROT change. Treatment-specific clips (CPR / bandage) later = appended gesture values, only if wanted |

#### 23.3a As-built *(drone, `2026-12-29`)*

| the design said | ⭐ as built |
|---|---|
| a behaviour + params over the ONE search circle | ⭐ exactly that: `WatchOrbitBehavior` (`Hrot.AI.Behaviors/Brains/`) + `WatchOrbitParams` + `WatchOrbitOrder`, registered as `BehaviorNames.WatchOrbit`, `Classes = { Helicopter, Uav }`. **No orbit maths of its own** — one `LocomotionMoveTo.Issue` per steer at an `AirAttackNodes.SearchCircle` point |
| the standoff keeps two watchers apart | ⭐ `CentreOf` pushes the orbit CENTRE off the scene along a bearing **fixed by the machine** (the golden angle on its entity index), so it is stable tick to tick and two machines differ. ⚠ Not in the design's words — the design said only "offset ≥ 300 m"; a per-machine STABLE bearing is what stops the centre wandering between ticks |
| it never lands | ⭐ a rail pins it (`ItNeverIssuesAGroundPoint_SoItNeverLands`) — no stage ever issues a ground point |
| the rails | 6, in `Hrot.SimHost.Tests/WatchOrbitBehaviorTests.cs` (the feature's own suite, newly created — T-1: no watch-orbit suite existed). Red-proved by 3 compiling mutations: orbit at the centre ⇒ the circle rail reds · ignore the standoff ⇒ the PD-1 rail reds · descend to the ground ⇒ the never-lands rail reds. Green under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| ✅ **the scenario** | `scenarios/demos/living-city/ir-helicopters` on `living-town` — **8/8 expect rows**, red-proved at the scenario level too (the police machine given a 3 m radius ⇒ the standoff row and BOTH circling rows red). ⚠ **Its radii are SMALLER than the design's defaults**: the built town measures only ~170 × 190 m (x 62→230, y 66.5→256.5 in its world geojson), so a 400 m orbit and a 300 m standoff would leave it entirely — the scenario flies 110 m / 80 m up (police) and 170 m / 130 m up with a 50 m standoff (news). ⭐ The DEFAULTS are unchanged; the scenario passes its own |
| ⭐ **how "it circles" is machine-checked** | the grammar has no orbit cue, and one was NOT invented: an annulus (`close` within the band `for` 60 s + `far` beyond the middle `for` 60 s) plus **two opposite-side rows** — east and west of the scene. A hovering machine holds one side only; 📐 measured, the real run holds east at t 106.75 s and west at t 123.5 s, ~17 s apart, which is one half-lap at 110 m |
| ⭐ **IR-27, as exercised** | both enter from the map edge (no station of theirs is on this terrain) and the behaviour takes its home from where it starts |

### 23.4 Row 2 — the air ambulance run (CE-13318, PD-3, IR-27) *(build-state: BUILT — R-4456; `ir-air-ambulance` 8/8, the stretcher load included)*

⭐⭐ **The finding that shaped this row: the run needs NO new flying code.** 📐 Measured `2026-12-29` — `AirHolds.ShouldRelease` already ends a
**Pickup** hold when the named unit is all aboard and an **Unload** hold when nobody live is left, and it is wired into the `FollowRoute` channel
write itself (`CgfNodes.cs:511`), so **every** entity flying a route gets it. ⇒ the whole run is a ROUTE with two holds.

```mermaid
sequenceDiagram
    participant R as the route (RoutePlan)
    participant H as the air ambulance (FollowRoute)
    participant A as AirHolds.ShouldRelease
    participant P as the party
    H->>R: leg 1 — the hospital roof pad → the HLS
    H->>H: Ground waypoint ⇒ it lands at the site
    loop while the Pickup hold stands
        A-->>H: AllAboard(party)? no ⇒ hold
    end
    P->>H: the party boards
    A-->>H: yes ⇒ ReleaseHold
    H->>R: leg 2 — back to the roof pad
    H->>H: Ground waypoint ⇒ it lands on the roof
    loop while the Unload hold stands
        A-->>H: anyone live aboard? yes ⇒ hold
    end
```
*What the picture shows that prose hid: there is no ambulance behaviour at all — the only authored things are a route and the party it names.*

| | |
|---|---|
| ✅ **the scenario** | `scenarios/demos/living-city/ir-air-ambulance` — **6/6**, red-proved (take the party's boarding order away ⇒ the machine never leaves the site and all three return rows red) |
| ⭐ **what it proves** | lands AT the HLS and on the ground, does NOT leave before the party is aboard, then home and down on the ROOF (7 m), not the street |
| ⭐ **`StretcherToVehicle`** (new, small) | a library behaviour sequencing THREE EXISTING nodes — `CarryNodes.PickUp` + `CarryNodes.LoadCasualty` + `EmbarkNodes.Embark`. ⚠ It exists because neither half could be ordered alone: `LoadCasualty`'s node returns *Success at once* to a bearer carrying nobody, and `CarryCasualty` ends by putting the man DOWN. 5 rails, red-proved |
| ✅ **the stretcher load, proved** | the bearer lifts the casualty (45.25 s), carries him aboard (55 s) and boards with him; the Pickup hold then releases and it flies home. ⛔ **`CE-15035` is REFUTED — there was no engine defect:** the casualty was authored at **8 of 100 HP** and BLED OUT before the trigger sent the bearer in, and `CarryNodes.PickUp` rightly refuses a dead man. At 20 HP it works. 📐 Unpicked against behaviors' minimal repro by varying ONE thing at a time — the `@key` form, the new behaviour, the roster and a LATE (t=45 s) order are each green on their own (`scenarios/tests/ce15035-*`). 📄 [the correction](../../blueprints/batches/NOTE_Drone_To_Behaviors_CE15035_Refuted.md) |
| ⚠ **three preconditions worth knowing** (each cost real time) | a casualty needs `Health.Max` **and** `InjuryThresholds` or `Injury.StateOf` reads him **Ok** — `Current` alone is not a casualty; the person-carrier profile is **declared only on soldier types**, so a civilian paramedic (1101) cannot lift anyone today; and a casualty must still be ALIVE when the carry is ordered — a wound survivable at t=0 may not be at t=45 |

| ⭐ **shown in the nice city** *(CE-13426, `2027-01-01`)* | `lc-showcase-air-ambulance` on `demo-city-green`, half past midnight: the open ground behind the shops (556, 340), the hospital's pad on a 6 m roof (275, 275), the police helicopter's searchlight on the site (`ir-searchlight`'s play). 📐 A man at 20 of 100 HP dies at 80 s, before he is aboard (83 s): `ir-air-ambulance` has no row for it, so the paramedic first TREATS him (`MedicalResponse` round the scene, stabilised at 12 s) and then carries him |
| ⚠ seats | the 427 has **two** PASSENGER seats (its pilot and crewman sit in Crew seats, which no hold counts). A casualty and his bearer fill it ⇒ a third man cannot board, and a Pickup hold naming a party of three never releases. 📌 That is why this scenario sends ONE bearer |

## 24. Police patrols — the cars that are already out *(drone, `2026-12-29`; R-4456; CE-13316, IR-26 / SD-13; [the handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Drone_Living_City_Patrols_And_Stretcher_Load.md))*

### 24.1 INVENTORY — measured `2026-12-29` *(grep + call-site reads; ⚠ the codebase-memory graph was not consulted, so coverage is not graph-confirmed)*

| the handoff's hint | what is actually there |
|---|---|
| ⛔ *"a generic patrol behaviour may already exist (`BehaviorRegistry` names one) — extend it, never a second"* | 📐 **It does not.** The three hits are a **doc-comment example** (`BehaviorRegistry.cs:149`, *"e.g. `FleeToSafety` or `Patrol`"*), an **FDP examples scenario** (`MissionCommandScenario`) and an **FBT visual demo**. ⛔ `BehaviorNames` has no patrol, and the curated registrar has none. ⇒ this builds the FIRST one, not a second |
| the road target | ⭐ **`RoadPointsGenerator`** exists (`Spatial/Eqs/SceneTemplates.cs`, CE-13321) with `BeyondMetres` / `DepthMetres` / `HullLengths`; `FindRendezvous` already uses it. ⇒ a patrol needs a TEMPLATE over it, not a new generator |
| driving in traffic | ⭐ `RoadUse.InTraffic` / `InTrafficPriority` (`RoutePlanner`, `LightRuleSystem`) — a move carries it, nothing new |
| asking EQS from a behaviour | ⭐ **`SquadManeuverRunner.AskTerrainAll`** — ONE ask, never per frame; returns false until it answers. 📌 `SecureSceneBehavior` (aero, CE-13319) is the model, including its lesson: *"no road graph yet" is NOT a plan — ask again* |
| the dispatch | ⭐ `SupportCommandBehavior` + `EmergencyDispatch.HqFor` (drone, CE-13333) — the HQ is recognised by its `SupportCommand` SOP |
| the fallback launch | ⭐ `StationLaunch` (CE-13295) |
| the beacon | ⭐ `LightRuleSystem` CE-13297 — beacon = the crew's switch OR a priority drive; the siren follows. ⇒ a patrol answering a call drives `InTrafficPriority` and the beacon comes on BY ITSELF |

### 24.2 The shape

```mermaid
stateDiagram-v2
    [*] --> Patrolling
    Patrolling --> Patrolling: arrived ⇒ ask EQS for the next road point in the district
    Patrolling --> Answering: the HQ sends him (nearest FREE car, within PatrolAnswerSeconds)
    Answering --> Patrolling: released at the scene
    note right of Answering
        InTrafficPriority ⇒ the beacon
        and siren come on by themselves
        (CE-13297) — nothing new here.
    end note
```
*What the picture shows that prose hid: there is no "go on patrol" and "answer a call" pair of behaviours — answering is the SAME car changing its target and its road use.*

| | |
|---|---|
| **the district** | `PatrolRadiusMetres` 400 m round HIS station (SD-13) — the whole of `living-town` |
| **each leg** | an EQS ask over `RoadPointsGenerator` centred on the station; ⛔ never the point he has just left |
| **who answers** | the HQ picks the nearest FREE patrol car that can reach the scene within `PatrolAnswerSeconds` 240 s; else the station launches one (`StationLaunch`) |
| **the scenario** | `ir-patrol`: two cars patrol in traffic and never leave their district · a call near one sends THAT car, the other keeps patrolling · with both too far the station launches |

### 24.3 As-built — the behaviour *(drone, `2026-12-29`; `build-state: BUILT` for the patrol itself; the dispatch half and `ir-patrol` still to come)*

| the design said | ⭐ as built |
|---|---|
| a patrol behaviour, extending the generic one | ⛔ **there is no generic one** (§24.1) ⇒ `CityPatrolBehavior` is the FIRST: `BehaviorNames.CityPatrol`, `Classes = { LandPlatform }`, curated |
| each leg from an EQS ask | ⭐ `FindPatrolRoadPoint` — a TEMPLATE over the existing `RoadPointsGenerator`, scored AWAY from the car (slot 0) so he works the district; ⚠ CE-13487: until `2027-01-02` it scored NEAR (`PreferFar` unset); asked ONCE per leg through `SquadManeuverRunner.AskTerrainAll`, and *"no road graph yet"* means ask again, never a plan |
| never the point he just left | ⭐ `SameSpotM` 40 m: a candidate within that of the last leg's end is skipped |
| never out of his district | ⭐ every candidate is checked against `PatrolRadiusMetres` round the station — which is **where he came on duty**, fixed on his first tick |
| driven in traffic | ⭐ `LocomotionMoveTo.Issue(…, roadUse: RoadUse.InTraffic)` |
| ⚠ **a defect caught in review** | the first draft reached the params through a **`static CityPatrolParams`**, because a shared-AI action is handed ONE blackboard slice — ⛔ every car in the parallel phase would have shared one district (R-4212). ⭐ Now ONE struct holds the params AND the working state, as `DroneReconParams` does; a rail asserts the class keeps **no mutable static**, red-proved |
| the rails | 5 in `CityPatrolTests`, two red-proved by compiling mutations (a static field · the default district dropped). ⚠ The DRIVING is the scenario's job — a patrol needs a road graph, which a unit fixture has not got |
| ⏭ **still to come** | the dispatch half (the HQ sending the nearest FREE car, else `StationLaunch`) and `ir-patrol` |

### 24.4 As-built — the dispatch half *(drone, `2026-12-29`; cross-lane into behaviors' `SupportCommandBehavior`)*

⭐⭐ **It was already nearly there, so nothing new was written:** the HQ's `Emergency` already tried a FREE vehicle first and fell back to `StationLaunch`. ⛔ What it
lacked was *which* free vehicle — it took the FIRST on the roster, at any distance.

| | |
|---|---|
| ⭐ **the nearest** | `FreeVehicle` now returns the free vehicle NEAREST the scene (any service — strictly better for an ambulance too) |
| ⭐ **within reach** | and, when the caller gives a bound, only one that could get there in time: `PatrolAnswerSeconds` 240 s judged at `AnswerSpeedMps` 8 m/s, a town car's average. ⚠ Straight-line, so it is generous — the road way is longer |
| ⛔ **the bound is the POLICE path's alone** | 📌 first written for every service, which **reddened `ir-dispatch`'s ambulance row**; an ambulance and an engine have no such rule in the design, so they are not given one. ⚠ The red turned out to be PRE-EXISTING as well (it fails identically without this change) — but the overreach was real and is removed |
| the rails | `CE13316_APatrolAnswersOnlyWithinItsReach` pins the two numbers, so a later edit cannot drop the bound to 0 (a car from anywhere) or below a car's own district |
| ⏭ still to come | **`ir-patrol`** — the row is NOT done until it passes (R-4277) |

⭐ **CE-13387 (ui, `2026-12-31`):** `ir-patrol`'s row *"Patrol 2 takes the run"* now asks for the cordon and the officers getting out. 📐 When the call comes, Patrol 2
already stands within 10 m of its police stand (33 m from the scene), so the run is replaced by `SecureScene` one tick later — it cordons, which is what a car
on the spot does. ⛔ SUPERSEDED: *the task seen after the call is `EmergencyRun`* (true only while an adopted car got no cordon).

⚠ **`ir-dispatch` is RED at this commit and it is not drone's**: *"the ambulance reaches the blast point (within 20 m) — it does not stand in the jam"* fails with
and without this change. Measured, not assumed.

### 24.5 As-built — `ir-patrol`, and the one thing it cannot yet show *(drone, `2026-12-29`; 5/5)*

| ⭐ proved | |
|---|---|
| **the beat** | two authored cars drive their district all run and NEITHER leaves it (`PatrolRadiusMetres` 400) |
| **the answer** | a call at 120 s is answered — a police car reaches the scene (within 40 m at 138 s) |
| **the A/B** | with the patrol behaviour taken off the cars, **three rows fail**: the scenario depends on the feature, it does not pass on the city's own traffic |

| ⚠ measured while building, and both are in the scenario's own words | |
|---|---|
| **two cars 12 m apart on ONE street block each other** and both sit still ⇒ the scenario starts them on DIFFERENT streets. ⭐ Traffic being realistic, not a defect | |
| ⛔ **a car the station LAUNCHED never takes an ordered behaviour** (`CE-15038`): ordered `CityPatrol` at 30 s — to the car AND to its unit — it does not move until the HQ dispatches it at 120 s. ⇒ **the HQ can only send cars it launched, and those cannot patrol**, so *"a call near one sends THAT patrolling car"* cannot be shown yet. The scenario proves the beat and the answer SEPARATELY and says so | |

| ⭐ a defect of my own, fixed | the first draft treated *"not the corner I have just left"* as a RULE: on a short street every candidate was within `SameSpotM` of the last leg, nothing was chosen, and the car **parked for good after one leg** (📐 measured). It is now a PREFERENCE — the best in-district candidate is taken anyway and the memory of the last leg cleared |


### 24.6 As-built — CE-15042: a call near a patrolling car sends THAT car *(backend, `2026-12-30`; drone's row, given to backend with the incident links)*

⭐ **The two reasons the HQ answered from stock, both measured:** ① the patrol cars were never the HQ's — it adopted only its STATIONS on its first tick, and
`FreeVehicle` walks the roster; ② a car on `CityPatrol` (an order from above) counted as BUSY — only moves were re-taskable, while the CE-5047 ruling (*"busy =
any running Superior order … a move (a patrol …) stays the HQ's to re-task"*) names a patrol as a move.

| ⭐ rule, as built | where |
|---|---|
| ⭐ the HQ ADOPTS, on its first tick, its force's emergency CARS in its service area that have no commander (a patrol car on its beat), beside its stations | `SupportCommandBehavior.AdoptStations` (`BareCar`) |
| ⭐ a bare police / ambulance car in the roster IS that service (`KindOf`), and is its own vehicle for a run (`FreeVehicle`) | `BareCar` |
| ⭐ `CityPatrol` is a MOVE (`MoveHashes`): the nearest free car within SD-13's reach leaves its beat for the call | `OnFireMission` |
| ⛔ SUPERSEDED `2026-12-31`: *"a patrol car's crew is not yet given a cordon"* — built by CE-13387, below | — |

⭐ **CE-13387 (ui, `2026-12-31`): an adopted car's riders are its officers.** The car stayed full at the scene because the cordon and officer orders asked
for `VehicleOf(group)`, and a bare car is in no group. **One lookup now serves both kinds of responder** (`SupportCommandBehavior`):

| lookup | a unit (group) | an adopted `BareCar` |
|---|---|---|
| `CarOf(world, responder)` (the one CE-13378 added; CE-13387 spread it to every caller) | `VehicleOf(group)` | the car itself |
| `TryResponderRoster(world, responder, out roster)` | its `UnitRoster` | a roster of one: the car — `SecureSceneBehavior` posts the riders of each roster vehicle |

⛔ SUPERSEDED (CE-13378, `OnTheJob`): *"a lone patrol car never counts for a big scene"* — a car now cordons with its own riders, so the machine counts it for every kind.
Every HQ-side caller uses them (`IncidentScene` orders, `IncidentMachine`, `CloseLaneBehavior`, `SecureSceneBehavior`). Proof: `SecureSceneBehaviorTests.CE13387_*`,
`SquadManeuverTests.CE13387_*` (cordon and arrest), scenario `ir-adopted-patrol-cordon` (a beat car with no police station). ⚠ `lc-showcase-square`
cannot show it: its police is a station post at the market, not a beat car.

**The call comes before the cordon** *(as built, `2026-12-31`)*: `OrderCordon` waits while a `Police` request is unanswered and the lead's car is free. 📐 Without
it the HQ cordoned the patrol car first, found it busy when it served the call, and launched a second car from the station (`ir-patrol-finds`).


## 10a. ⭐⭐ THE DEAD GO TO THE HOSPITAL TOO — **after the living, in the same ambulances** *(ship, `2026-12-30`, `R-4462`, `CE-13354`; `build-state: BUILT`)*

> 🔒 **User, `2026-12-30`:** *"explain casuality handling (already dead people), i think they should be taken to hospital for simplicity (no special
> coroner service with different car and body bags etc)"*

⛔ **SUPERSEDES C4** (*"the dead stay for police"*) and the *"the dead are never admitted"* half of §10.

### ⭐ INVENTORY — the queries that found the seams *(`2026-12-30`)*

| query | what it settled |
|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*(Casualt\|Triage\|Admission).*","label":"Class"}'` | ⭐ **18 results**; the offering seam is **`CasualtiesGenerator`** (`Spatial/Eqs/Casualties.cs`) — ⛔ there is no separate triage class to change |
| grep `InjuryState.Dead` across `FDP/` + `Hrot/` | ⭐ the dead are excluded in exactly **ONE** place for this purpose: `Casualties.cs:59` |
| the admission's own guard | `HospitalAdmission.cs:96` — `if (p != 1 && p != 2) continue;` (today's rule, `CE-13348`) |

### ⭐⭐ The change — **two lines of policy, no new mechanism**

```mermaid
graph LR
  M["a medic looking for work"] -->|"CasualtiesGenerator, Key(state, metres)"| T{"tier"}
  T -->|"0 — Incapacitated"| A["carried first"]
  T -->|"1 — Wounded"| B["then these"]
  T -->|"⭐ 2 — DEAD (new)"| C["only once no living casualty is left"]
  C --> H["the same ambulance → the hospital"]
  H -->|"⛔ NO BED — beds are for the living"| D["counted DEAD ON ARRIVAL, removed from the scene"]
```

| ⭐ | |
|---|---|
| **① the offering** | `Casualties.cs:59` admits `Dead` as well, and `Key`'s tier becomes **0 Incapacitated · 1 Wounded · 2 Dead** ⇒ ⭐ the ordering ALONE guarantees *"after the living"* — ⛔ no phase, no flag, no second generator |
| **② the admission** | `HospitalAdmission` admits `p == 0` (dead) **without taking a bed**, counted separately as dead on arrival ⇒ ⛔ `TryTake` is skipped for them, so a hospital full of living patients still receives bodies |
| ⛔ **not built** | a coroner, body bags, a second vehicle, a morgue capacity (the user: *"for simplicity"*) |
| ⚠ **the rail that must change** | `CasualtiesGeneratorTests.CE13329_TheDead_TheWell_AndTheAlreadyStabilised_AreNotOffered` — ⭐ the DEAD half is now wrong by design (`R-4462`); the well and the stabilised stay excluded. ⇒ split it rather than delete it |

### ✅ AS BUILT *(`2026-12-30`)* — and the one thing the design did not foresee

| | |
|---|---|
| ⭐ **the tally has a home** | the hospital counts bodies under **`HospitalAdmission.DeadOnArrivalKey` (−4)** in the SAME station `DroneStock` as the beds — ⛔ no new component id (🔒 the user's constraint). It is PUT, never taken ⇒ a hospital never refuses a body |
| ⛔⛔ **the write-back had to change too** | the stock was saved only `if (admitted > 0)`; `admitted` counts the LIVING ⇒ **a run carrying nothing but bodies lost its tally.** Now `admitted > 0 \|\| deadOnArrival > 0`, pinned by its own rail |
| ⚠ **a regression I caused and the rails caught in a minute** | adding the dead arm I DROPPED the `p != 1 && p != 2` guard ⇒ healthy CREW were admitted to P3 beds again — the very defect fixed hours earlier. ⭐ `CE13348_AHealthyCrewman_IsNotAdmitted` went red at once; the guard is now explicit (`if (p == 3) continue;`) |
| ⭐ **the invalidated rail was SPLIT, not deleted** (R-3130) | `CE13329_TheDead_..._AreNotOffered` → `..._AndTheDeadComeLAST`: the well and the stabilised are still never offered, and the living must still come FIRST |
| ⭐ **proof** | `ir-dead-to-hospital` **3 / 3** (two wounded + one body: all three taken in, the crew drive away) · rails `HospitalAdmission` 8/8 + `CasualtiesGenerator` 9/9, red-proved by a COMPILING mutation |
### 24.6 `OnLaunch` — what a station's launched vehicles DO *(drone, `2026-12-30`; CE-13316, `ir-shift` 4/4)*

⛔⛔ **SUPERSEDES §19.2/§19.3's *"with no play — the operator orders the vehicle"*** for a station that authors `OnLaunch`. ⭐ The old contract is the
DEFAULT and is unchanged: `OnLaunch` empty ⇒ no play, exactly as before.

| ⭐ why it had to exist | |
|---|---|
| 📐 **A trigger cannot order a launched vehicle AT ALL** (`CE-15041`, measured): an order's target is `"@Key"`, `"^param"` or an entity GUID, and a car created at run time has **none of the three** | ⇒ *"the station's cars are on the beat"* had no way to be authored |
| ⭐ **It rides the EXISTING seam, not a new one** | `DroneStrikeGroups.Launch` already carried a `play` for the GROUP (drone strikes) ⇒ `PlayEach` is its per-VEHICLE sibling, assigned in the same loop that already holds each member |
| ⚠ **GROUP and PER-VEHICLE are NOT interchangeable** | 📐 measured: giving the GROUP a per-vehicle behaviour (`CityPatrol`) **CRASHED the sim** — `InvalidOperationException: Entity … missing NavigationIntent` — a unit is not a thing that drives. ⇒ that is why `PlayEach` exists beside `Play` rather than reusing it |

```
StationLaunch { Type, Count, OnLaunch: "CityPatrol" }
   → StationLaunchPlan (component, id 507, NoScenario)      — the resolver writes it; a follow-up carries only (int, long)
   → DroneStrikeGroups.Request(..., playEach: "CityPatrol")
   → PendingStrikeGroup.PlayEach
   → AssignBehaviorEvent per VEHICLE, Origin Superior
```

⭐ **Proved:** `ir-shift` **4/4** — both cars leave the yard and keep to their 400 m district. **Red-proved:** drop `OnLaunch` and the two drive rows fail
(the cars sit in the yard). ⚠ **What this does NOT yet do:** the HQ still answers a call from STOCK, so a car already on the beat is not re-tasked —
*"the call sends THAT patrolling car"* (IR-26's last row) stays open; `ir-patrol` covers the call being answered, separately.


## ⭐⭐ §17 `CE-18117` — **a vehicle on its own path brakes for one standing ahead** *(ship, `2026-12-30`, R-4465; build-state **READY-TO-BUILD**)*

📌 **The defect:** on `lc-showcase-square`, *three police cars and an ambulance hit a standing car at 10 m/s*. ⭐ The rule wanted: **every** vehicle driving its
own path slows and stops behind a vehicle standing on it — ⛔ not only the emergency ones, and not only for wrecks.

### `INVENTORY` — **graph + grep, as `R-129` requires**

| query | answer |
|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*Ahead.*\|.*Brake.*\|.*Yield.*","label":"Class"}'` | **13 classes, NONE a vehicle-follow brake**: `MinefieldAheadBehavior`, `DangerAheadParams`, `CoveredByFireAheadBehavior` (all brain-level, other concerns), `BrakeLights` (cosmetic), `LocalAuthorityYieldSystem` (replication) |
| grep `WreckAhead` | `IncidentScene.cs:208` (`CE-13364`, drone) — ⭐ the right SHAPE, wrong scope: *"Only wrecks: a queue is the traffic's"*, and only on `Leg.ToStand` |
| grep the kinematics | ⭐⭐⭐ **the braking machinery already exists and is under-adopted** — `CarKinematicsSystem` caps speed with `StoppingSpeed(in @params, remaining, speedNow)`, the `v = √(2·MaxDecel·d)` envelope, to brake for the **END of the trajectory** (`CE-2059`) |
| ⛔ coverage | `check_index_coverage` is NOT available through the CLI, so completeness is not proved |

⇒ 🔒 **The design is one more cap on the SAME line**, with `remaining` = the gap to the vehicle ahead instead of the distance to the path's end. ⛔ Not a new
braking model, and ⛔ not a brain behaviour — a brain cannot give it to *every* vehicle.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (muscle, every vehicle, every frame)
    participant H as SpatialHashSystem
    participant V as the vehicle ahead
    K->>K: speed = trajectory speed
    K->>K: cap by nav.TargetSpeed (CE-2060)
    K->>H: neighbours within reach = Room + v²/(2·MaxDecel)
    H-->>K: candidates (no allocation: a reused buffer)
    K->>V: is it ON my line? along in (0, reach], |beside| <= BesideM
    V-->>K: gap
    K->>K: cap by StoppingSpeed(params, gap - Room, speedNow)  ⭐ CE-18117
    K->>K: cap by the trajectory-end envelope (CE-2059)
```

⭐ **Caption — what the picture shows that prose hid:** the new cap is **one `MathF.Min` among three**, in the muscle, after the intent's cap and beside the
existing end-of-path envelope. ⇒ it cannot be bypassed by a host or a behaviour, and a vehicle with `MaxDecel <= 0` (an unknown profile, `CE-103`) is capped by
nothing, exactly as `CE-2059` already decided.

| ⛔ the constraints this design is bound by | |
|---|---|
| ⭐⭐⭐ **HOT PATH** (CLAUDE.md): every vehicle, every frame ⇒ ⛔ **no LINQ, no allocation** — the neighbour scan uses the spatial hash and a reused buffer, never `Wrecks(world)`-style enumeration over the world | ⚠ `WreckAhead` scans a filtered set and runs only near a stand; this runs always, so it must be O(neighbours) |
| ⭐ **"standing"** = speed below a threshold; a vehicle moving off is not an obstacle | ⛔ a queue of MOVING traffic stays SUMO's, as `CE-13364` already says |
| ⭐ **drone's note (`2026-12-30`)** | once this brakes for every standing vehicle, **take `WreckAhead` out of the run** and keep `IncidentScene.WreckOn` + `OnItsStand` — those decide that a crew gets out where the stand is taken, which braking does not |
| ⭐ **"or goes round it when there is room"** (the handoff) | ⛔ **NOT in this section**: steering round is a path decision, not a speed cap. Braking first; the round-step already exists on the run (`p.RoundStep`) |

⭐ **Done when:** a rail red-proved by a compiling mutation (a vehicle approaching a standing one stops short of it; with the cap removed it does not); the
showcase's *"no vehicle of the services is lost"* row holds for this cause; `ir-dispatch` and `ir-traffic-accident` still pass.

### ⭐ §17a — **AS BUILT** *(ship, `2026-12-30`, `188d68ed67`; supersedes §17's "one more cap on the same line")*

⛔ **§17 above said the brake would be a NEW cap beside the trajectory-end envelope. That is SUPERSEDED — the truth is better and smaller.**

| ⭐ as built | |
|---|---|
| **the standing-vehicle arm rides inside `AnimalYieldSpeed` (`CE-3457`)** — the function that already yields to an ANIMAL ahead in the lane | ⇒ ⭐ **one `QueryNeighbors`, no second pass, no new cap at all**: the reach `min(40, len/2 + gap + cap²/(2·decel) + 2)`, the `stackalloc` span and the `√(2·decel·gap)` envelope are all `CE-3457`'s. *An obstacle ahead is an obstacle ahead, animal or hull.* |
| **its own constants** | `VehicleYieldGapM` 4 m · `VehicleYieldSideM` 1.4 m · `VehicleStandingMps` 0.6 — ⚠ an animal keeps its own 3 m / 1.2 m |
| **`IsStandingVehicle`** | carries `VehicleParams`; under `VehicleStandingMps`; **no `SimVelocity` ⇒ standing by definition**. 0 B, no LINQ — the hot path |
| ⛔⛔ **the gate had to WIDEN, and this is the part that would have been silent** | the call site was `if (_animals && …)` — *"a world without animals never looks"* ⇒ a brake added there **vanishes in every world without livestock**, `lc-showcase-square` included, the very scenario where three police cars and an ambulance hit a standing car. ⇒ now `(_animals \|\| _vehicleYield)`, the latter true wherever `VehicleParams` is registered |

| ✅ proof | |
|---|---|
| **rail** | `CE18117_ACar_StopsBehindOneStandingOnItsPath_AndIsNotSlowedByOneBeside`, beside `CE-3457`'s own — ⭐ **in a world with NO animals**, so it also pins the widened gate |
| **red-proof** | the vehicle arm disabled ⇒ **the rail FAILS and the cow rail still PASSES** (1 failed / 1 passed) ⇒ the mutation hit exactly this behaviour. Restored ⇒ **3 of 3** |

⚠ **Still true from §17, and it is why this row is not the whole fix:** *"goes round it"* is NOT here — it is **`CE-13369`, tutorial's**, on their
`HullRecovery.FindWayOn` seam (the coordinator's `PLAN_Coordinator_Incident_Finish` §2). 🔒 Drone measured why it matters: *"braking alone is not enough — the
ambulance would stop behind the police car, **short of its stand**."*
