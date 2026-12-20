<!--STATUS
state: LIVE
updated: 2026-12-20
build-state: DESIGN — DW-1…DW-8 APPROVED (R-4408, user `2026-12-17`: "Agreed."); §12.1 the drone team post — DW-9…DW-12 APPROVED as ONE entity (R-4409, user: "The one block drone team post is approved. It should be one entity."); dispatched: backend CE-13023…CE-13027, behaviors CE-13028…CE-13034, unreal-ig CE-13035; not dispatched
current-answer: §6.4 the one gate for every shot at an aircraft + the quadcopter reach (R-4420) · §6.3 a drone and a ground fight at once (R-4416) · §12 the drone team's position (targets for the drones) · §1 goal · §2 module diagram · §3 classes · §4 the behaviour catalogue · §5 the drones' state machines · §6 the soldier's · §7 the kill chain · §8 decisions · §9 perception and type data · §10 scenarios · §11 build order
stale-below: nothing
supersedes: IDEA_Drones_Hide_Spot_Fire.md (the idea, its independent review §8 and the user's revisions are folded in here)
known-rot: §6 assumed every shot at a drone goes through EngageAircraft / ShelterFromAir — measured `2026-12-20` (CE-13075) the firefight target lock fires at drones too, with no drone gate; §6.4 records it
known-conflict: none
related-designs:
  - DESIGN_Combat_Ugv.md — combat ground robots: a robot is one more target of THIS kill chain (§7 there, UG-10), its control link an emitter (UG-11); its cell is this design's drone team post (R-4409)
  - DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding; §13 OWNS the trench's default (Hold) and the drone-vs-ground-fight priority (R-4416) this file's §6.3 points to
  - DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-3 the netted road (CE-13021): a net is a 0.6-transmittance surface, one of §9.1's "leaves" inputs
  - PLAN_Modern_Front.md — the programme: this design is MF-2a (the kill chain) + MF-3a (soldiers vs drones) + MF-3b (stillness, camouflage, the cloak)
  - IDEA_Drones_Hide_Spot_Fire.md — SUPERSEDED by this file; keeps the independent review against the research (§8 there)
  - EARTHWORKS_Layout.svg / PLAN §11.1 — the roofed hole the soldier hides in (CE-13020)
  - ../../RESEARCH_Modern_Battlefield.md — the evidence ("report, do not shoot", ~25 % small-arms success, baiting, bombers at night)
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone airframe, the Dive (§5e) and HoverDrop (§5d), DroneRecon (§5c), DroneOperator (§5b), jamming (§5a), DroneTargets
  - ../air-attack/DESIGN_Air_Operations.md — OWNS AirAttack's profiles and AirArmedSearch (manned aircraft keep them unchanged)
  - ../group-maneuvers/DESIGN_Command_Chain_Example.md — §8d OWNS SupportCommand and the FireSupport request this design routes drone strikes through
  - ../group-maneuvers/DESIGN_Assault_Under_Fire.md — §9.6 OWNS DroneTeam (AU-5) and the drone gunner rule (AU-7)
  - ../../DESIGN_Sensors_And_Doctrine.md — §5.7 OWNS the acquisition delay the concealment factor extends
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS thermal contrast (ContrastOf); the skin and the cloak change it
  - ../sensor-view/DESIGN_Sensor_View.md — §5g left "skin in the AI's contrast" open; DW-7 closes it
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-28 draws the drones at its own sizes; DW-6 makes the TKB the one source
  - ../../OVERVIEW_Behaviour_Building_Blocks.md — the "hide from a drone" row is updated when this is built
-->
# The drone war — named behaviours for the drones, the soldiers and the command

## 1. Goal

A player — on the ground or flying a drone — watches drones and soldiers behave **as on the Ukrainian front**: a recon drone circles high and
lingers over what looks wrong; an FPV hunts low and fast and dives; a bomber works holes and parked vehicles at night; a drone team strikes what
the recon drone reports, minutes later. Soldiers **hide, keep still and report**, and fire at a drone only when it attacks them. Every one of these
is a NAMED behaviour a scenario can give, a player can see, and a machine check can judge.

⚠ **Drones only.** Air defence against manned AIRCRAFT (an AA gun or a SAM against a plane or helicopter, `EngageAircraft` / `RadarSamEngage`)
is unchanged. "A drone" = a small unmanned flyer (`DroneBattery.IsUnmannedAir`, `DroneBattery.cs:33`).

## INVENTORY — the queries run (`2026-12-17`)

| query | total | what it found |
|---|---|---|
| `search_graph` `.*(DroneRecon\|DroneOperator\|DroneTeam\|AirArmedSearch\|ShelterFromAir\|SquadShelterFromAir\|EngageAircraft\|AirAttack).*` Class | 28 | the existing behaviours of §4 (each with Params / State / Blackboard) — nothing drone-specific beyond DroneRecon / DroneOperator / DroneTeam |
| `search_graph` `.*Drone.*` · `.*(Fpv\|Loiter\|Kamikaze\|Bomb\|Dropper\|Munition).*` · `.*(AirThreat\|ShelterFromAir\|Overhead).*` Class | 29 + 13 + 8 | `DroneBattery` (`IsUnmannedAir`), `DroneJamming`, `DroneLink`, `DroneImpactSystem`, `DroneTargets`, `OverheadCoverTest`; ⛔ no `AirThreat` |
| `search_graph` `.*Thermal.*` Class | 15 | `ThermalPerception` (`ContrastOf`), `ThermalScene` (`Unit`, `SkinC`), `ThermalSensorDto`; ⛔ no cloak |
| grep `BehaviorNames.cs` air / drone names | 12 | `DroneTeam`, `ShelterFromAir`, `EngageAircraft`, `AirArmedSearch`, `SquadShelterFromAir`, `DroneOperator`, `DroneRecon`, `AirPlatformStrike/Attack` |
| grep `ComposeSupport` / `SupportCommand` | 2 sites | the staff composes FireSupport (`StaffSystems.cs:329`); the HQ answers it with plane / helicopter / battery (`SupportCommandBehavior.cs:50-55`) — the kill chain's path |
| grep the three drone types in `NedTkbCatalog.cs:2279-2400` | 3 | one airframe (0.35 m), one speed, one daylight camera, one sound for all three; no thermal sensor |
| `docs/DESIGN_Node_Roles_And_Policies.md` §2 | — | Brain = behaviours · MuscleGround = flight · Perception = sensors (SimHost) |

⚠ `check_index_coverage` is not available through the CLI — the class counts are best-effort, corroborated by grep.

## 2. Who runs what, each frame (module diagram)

```mermaid
graph TD
  subgraph BRAIN["Brain node - BrainPhase, per-entity parallel"]
    SOP["soldier SOP rows (BasicInfantrySop)"] --> SFA["ShelterFromAir (revised)"]
    SOP --> EA["EngageAircraft - drone branch gated (revised)"]
    SW["SkyWatch (NEW)"]
    SQ["SquadShelterFromAir (revised)"]
    DR["DroneRecon (extended)"]
    FH["DroneFpvHunt (NEW)"]
    BR["DroneBomberRaid (NEW)"]
    DO["DroneOperator (extended)"]
    DT["DroneTeam (extended)"]
    HQ["SupportCommand (extended: a drone team is an asset)"]
    STAFF["StaffComposerSystem - SPOT and FireSupport requests (unchanged)"]
  end
  subgraph PERC["Perception node (SimHost) - EQS solver"]
    VIS["VisualPerception - body-point sight lines"]
    TH["ThermalPerception - ContrastOf (+ skin, + cloak)"]
    ACQ["Acquisition delay (+ concealment factor)"]
    MEM["memory stage - TargetMemory"]
  end
  subgraph MUSCLE["MuscleGround node"]
    AIR["AirMotionModule - RotorcraftModel"]
    IMP["DroneImpactSystem"]
    JAM["DroneJamming index (brain pre-pass reads it)"]
  end
  VIS --> ACQ --> MEM
  TH --> ACQ
  MEM -->|"replicated contacts"| BRAIN
  DR -->|"its memory merges into the team pool"| STAFF
  STAFF -->|"FireSupport request"| HQ
  HQ -->|"order"| DT --> DO -->|"launch order"| FH
  DO -->|"launch order"| BR
  FH -->|"NavigationIntent"| AIR
  BR -->|"NavigationIntent"| AIR
  DR -->|"NavigationIntent"| AIR
  AIR --> IMP
```
*What the picture shows that prose hid: the drones' and soldiers' BRAINS never see — every "seen" arrives as a replicated contact computed on the
Perception node (R-4405: the brain reads no terrain); and the kill chain is the EXISTING staff → FireSupport → SupportCommand path, with the drone
team as one more asset — nothing new is wired between the recon drone and the FPV.*

## 3. Classes

```mermaid
classDiagram
  class AirArmedSearchNodes { <<existing - shared>> FlyTo · Pick · Attack loop }
  class AirAttackNodes { <<existing - shared>> Dive (operator delay 0.4 s, commit 0.7 s) · HoverDrop }
  class DroneTargets { <<existing, extended>> Pick: freshness x damage x kind weight · +priority by role (DW-4) }
  class DroneRecon { <<existing behaviour, extended>> Transit · Orbit · Follow · Linger · Evade · ReturnHome }
  class DroneFpvHunt { <<NEW behaviour>> Transit · Search · Bait · Pursue · Dive · Loiter }
  class DroneBomberRaid { <<NEW behaviour>> Transit · Search · HoverOver · Drop · ReturnToRearm }
  class DroneOperator { <<existing, extended>> launches one at a time · +re-tasks one in flight }
  class DroneTeam { <<existing, extended>> recon over the area · +answers strike requests after the delay }
  class SupportCommand { <<existing, extended>> FireSupport answered by plane / helicopter / battery · +drone team }
  class ShelterFromAir { <<existing, revised>> Classify · MoveToCover · GoToGround · Freeze · LastResortFire }
  class SkyWatch { <<NEW behaviour>> Watch · Report · Handover }
  class SquadShelterFromAir { <<existing, revised>> posts sky-watchers · names the drone gunner }
  class AirThreat { <<NEW static rule>> Kind(contact) · AttackingMe(self, contact) }
  class Acquisition { <<existing, extended>> delay x Concealment(still, camouflage, hole, leaves, fired) }
  class ThermalCloak { <<NEW unmanaged component, replicated>> Leak }
  class ThermalScene { <<existing, extended>> Unit: a cloaked body and face read the air + a leak }
  class ThermalPerception { <<existing, extended>> ContrastOf: + skin when the head point is in sight }
  DroneFpvHunt ..> AirArmedSearchNodes : Pick loop
  DroneFpvHunt ..> AirAttackNodes : Dive
  DroneBomberRaid ..> AirArmedSearchNodes : Pick loop
  DroneBomberRaid ..> AirAttackNodes : HoverDrop
  AirArmedSearchNodes ..> DroneTargets
  DroneTeam ..> DroneRecon : orders
  DroneTeam ..> DroneOperator : orders
  DroneOperator ..> DroneFpvHunt : launch order
  DroneOperator ..> DroneBomberRaid : launch order
  SupportCommand ..> DroneTeam : strike order
  ShelterFromAir ..> AirThreat
  SkyWatch ..> AirThreat
  ThermalPerception ..> ThermalScene
  ThermalScene ..> ThermalCloak
```
*What the picture shows: the two new drone behaviours own only their STATE MACHINES — the pick loop, the dive and the hover drop stay the one
shared implementation (`AirArmedSearchNodes`, `AirAttackNodes`), so a manned helicopter's search and an FPV's hunt cannot drift apart.*

## 4. The behaviour catalogue

| behaviour | who runs it | status | what a player sees |
|---|---|---|---|
| **DroneRecon** | a recon drone | ✅ exists (orbit), ⭐ extended | climbs high, circles the area, swings over to FOLLOW a moving man, LINGERS over a spot that looked wrong, goes home before its battery ends; its sightings become the company's targets |
| **DroneFpvHunt** | an FPV | ⭐ NEW | races in low and fast, sweeps the area, sometimes makes a low BAIT pass, picks a target, closes and dives; a target that vanished is not forgotten — it circles the last known spot |
| **DroneBomberRaid** | a bomber | ⭐ NEW | comes at night, slow and loud, hunts holes and parked vehicles with its thermal camera, hovers over one and drops into it, goes home to re-arm |
| **DroneOperator** | the operator (a man) | ✅ exists, ⭐ extended | launches his drones one at a time; re-tasks one in the air onto a fresh report |
| **DroneTeam** | the team leader | ✅ exists, ⭐ extended | keeps a recon drone over the area; answers the HQ's strike orders with the right drone after the delay |
| **SupportCommand** | the HQ | ✅ exists, ⭐ extended | answers a fire-support request with a free drone team too (today: plane, helicopter, battery) |
| **ShelterFromAir** | a soldier | ✅ exists, ⭐ revised | at a drone: to a roof or hole a few metres away, else DOWN where he is; then still; fires only when it attacks him |
| **SkyWatch** | one man per fireteam / one awake in a hole | ⭐ NEW | scans the sky, reports a drone (to the squad and the drone cell), hands the watch over |
| **SquadShelterFromAir** | the squad leader | ✅ exists, ⭐ revised | everyone down and still; posts the sky-watchers; names the drone gunner |
| **EngageAircraft** (drone branch) | the drone gunner | ✅ exists, ⭐ gated | fires only at a drone ATTACKING his group, inside his weapon's reach (a shotgun's, an MG's) |

## 5. The drones — state machines

### 5.1 DroneRecon

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Orbit : over the area, at cruise height (high - out of rifle reach)
  Orbit --> Follow : a man or vehicle moving
  Follow --> Orbit : lost him
  Orbit --> Linger : a contact not yet recognised (heard, or seen too briefly)
  Linger --> Orbit : recognised, or the linger budget spent
  Orbit --> Evade : a known jammer bubble or drone gunner ahead
  Evade --> Orbit
  Orbit --> ReturnHome : battery at its reserve
  Follow --> ReturnHome : battery at its reserve
  ReturnHome --> [*] : landed by the operator
  Orbit --> Down : jammed
  Down --> [*]
```
*What it shows: LINGER is the state that makes hiding a contest, not a certainty — the concealment factor (§9) lengthens the time to recognise a
still man, and the linger budget decides whether the drone waits long enough (the review's RV-3).*

### 5.2 DroneFpvHunt

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Search : over the area, low and fast
  Search --> Bait : a suspected position, no target yet
  Bait --> Search : nobody fired
  Bait --> Pursue : someone fired - recognised
  Search --> Pursue : a target picked (priority: drone crews, antennas, EW, then vehicles, then men)
  Pursue --> Dive : in reach - operator delay 0.4 s, commit 0.7 s
  Dive --> [*] : impact
  Pursue --> Loiter : the target vanished
  Loiter --> Pursue : seen again
  Loiter --> Search : the loiter budget spent - reports the spot
  Search --> Spent : battery out - down where it is
  Spent --> [*]
```
*What it shows: a man who dives into a hole is NOT forgotten — LOITER circles his last spot, and its report hands the hole to a bomber.*

### 5.3 DroneBomberRaid

```mermaid
stateDiagram-v2
  [*] --> Transit
  Transit --> Search : over the area (30 to 100 m), thermal camera at night
  Search --> HoverOver : a static target picked (a hole, a parked vehicle, a dugout entrance)
  HoverOver --> Drop : steady over it
  Drop --> Search : rounds left
  Drop --> ReturnToRearm : rack empty
  ReturnToRearm --> [*] : the operator re-arms and re-launches
  Search --> ReturnToRearm : battery at its reserve
```

## 6. The soldier — state machines

### 6.1 ShelterFromAir (revised)

```mermaid
stateDiagram-v2
  [*] --> Classify
  Classify --> MoveToCover : a roof or hole within a few metres
  Classify --> GoToGround : none near
  MoveToCover --> Freeze
  GoToGround --> Freeze
  Freeze --> LastResortFire : the drone ATTACKS him and (he is the drone gunner or nothing better)
  LastResortFire --> Freeze : it is down or gone
  Freeze --> [*] : nothing sensed for 10 s
```
*What it shows: firing is the END of two conditions — and `Classify` treats a drone only HEARD as an attacker (hide), while one SEEN and identified
as a recon drone high up never reaches `LastResortFire`.*

| state | rule | basis |
|---|---|---|
| Classify | `AirThreat.Kind`: heard only ⇒ unknown, hide; identified ⇒ its type (recon / FPV / bomber) | the memory's identification (`TargetMemory.IsAnonymous`) |
| MoveToCover | overhead cover (`FindShelter` = `OverheadCoverTest`) or a free fighting position within a few metres — ⚠ backend measured that the EQS's XY-only placement (`InsideSolid`) treats a roof's footprint as solid, so `FindShelter` never proposes the dugout's shelter floor until it reads the Z band ([§4c-2](../../DESIGN_Ground_Patches_And_Road_Blockage.md), asked of backend) | research L149, L191 |
| GoToGround | prone where he is — no "keep moving" (today's behaviour, RV-1) | "daylight movement forbidden by default" L149 |
| Freeze | still, weapon down, no fire — the concealment factor (§9) works only while he is still | L92, L171 |
| LastResortFire | `AirThreat.AttackingMe`: a drone closing on him, diving, or hovering over his position, inside his weapon's reach (`AirDefenceWeapons.MayFireAtDrone`) | ~25 % success, it reveals him (L92) |

⭐ **As built `2026-12-20` (behaviors, CE-13028) — `AirThreat` (DW-5)** in `Fdp.Toolkits/Combat/AirThreat.cs`, beside the fire gate:

| | rule (measured on the catalogue types) |
|---|---|
| `Kind(drone)` | from the TYPE's data, never a list of ids: `FlightParamsDto.DetonatesOnImpact` ⇒ **Fpv** · a `Bomb` mount ⇒ **Bomber** · radio-flown (`RemoteLinkDto`) and unarmed ⇒ **Recon** · any other aircraft ⇒ **Manned** · heard only (anonymous) ⇒ **Unknown** |
| `AttackingMe(self, drone)` | motion as this node knows it (`ReplicatedMotion.Of`): an **FPV** within `FpvAttackMetres` 150 m, closing ≥ `ClosingMps` 3 m/s, its line of flight passing within `FpvMissMetres` 10 m of him (a dive at HIM — a bait pass beside him is not); a **bomber** within `BomberOverMetres` 20 m horizontally, moving < `HoverMps` 3 m/s (hovering over him); Recon / Unknown / Manned ⇒ never |
| rails | `AirDefenceNodesTests.CE13028_AirThreatKind_FromTheTypesData`, `…CE13028_AttackingMe_TheDiveAtHim_NotTheBaitPass_NotTheRecon` (each red-proved alone) |

⚠ Not yet read by anyone — `ShelterFromAir`, the drone gunner and the fire gate take it in CE-13029.

### 6.2 SkyWatch (NEW)

```mermaid
stateDiagram-v2
  [*] --> Watch
  Watch --> Report : an air contact
  Report --> Watch : reported to the squad and the drone cell
  Watch --> Handover : his watch is over
  Handover --> [*] : the next man takes it - he rests
```
One man per fireteam on the move; in a 2–3-man hole one watches while one sleeps (research L90, L92). His sensor faces up; he raises the
`AirThreat` sense for his group before anyone else hears it.

### 6.3 A drone and a ground fight at once *(R-4416, user `2026-12-18`)*

⭐ **The priority is owned by [DESIGN_Trench_Fighting §13.2](DESIGN_Trench_Fighting.md)** — ⛔ not restated here. What it changes in THIS file's behaviours:

| behaviour | change |
|---|---|
| `SquadShelterFromAir` (§6, revised) | ⛔ no longer sent to every man while a GROUND FIGHT is on (the squad fired, was fired on, or the enemy assaults) — the SOP's drone row is guarded off (CE-13057) |
| `ShelterFromAir` (§6.1) | ⭐ a man a drone is ATTACKING (`AirThreat.AttackingMe`, DW-5) still runs it — a fight never suppresses it; ⭐ it ends by returning him to the fighting position he left (CE-13057) |
| `SkyWatch` (§6.2) | ⭐ stays posted through the fight — he and the drone gunner are the squad's answer to the drone while the rest fight |

### 6.4 The firefight branch obeys the same rule *(CE-13075, measured `2026-12-20`)*

📐 `cc-battalion`, 150 s: 102 rounds at the three Blue drones, 1 hit — PKM gunners at the recon drone from 275–301 m, a shotgun man's carbine and an
insurgent's rifle at 150–200 m. Three men fired while `CombatPosture` ran, BEFORE `EngageAircraft` started: the firefight's target lock
(`PeekAndFireNodes.LockTarget`) takes the top threat whenever the weapon can hurt it and never asks the drone rule.

| ⭐ the rule | |
|---|---|
| ⭐⭐ **ONE gate for every shot at an aircraft**: `AirDefenceWeapons.MayFireAtAircraft` (DW-3's `AttackingMe` + weapon reach once CE-13028/13029 land) | the firefight's target lock and its fallback (`EqsTacticsNodes.FirstAllowedRemembered`) skip an aircraft the man may not fire at, exactly as the executor's `MayNotRechooseAtAircraft` already does ⛔ no second rule |
| ⭐⭐ **the reach against a quadcopter (R-4420)**: a machine gun **100 m** (`AirDefenceWeapons` — a drone reach, NOT the mount's ground `Range`), a shotgun its own range, any small arm inside 20 m | 📐 the PKM's ground range is 1000 m: that is how gunners fired at the recon drone from 300 m |
| ⭐⭐ **only a drone ATTACKING his group** (DW-3 `AttackingMe`, CE-13028) — a recon drone is never shot at | 🔒 user `2026-12-20`: *"Those drones are quadrocopters, pretty small and almost impossible to hit at larger distances"* · approved: *"Yes, both."* |
| ⭐ a drone he may not fire at is still a THREAT | it stays in his memory and drives `ShelterFromAir` / `SkyWatch`; only the trigger is withheld |

⭐ **As built `2026-12-20` (behaviors, CE-13075 + CE-13029 gate):**

| | as built |
|---|---|
| the ONE gate | `AirDefenceWeapons.MayNotFireAtAircraft(unit, target[, minElevation, range])` — a real air-defence weapon (`CanEngageAir`) keeps its rule; a DRONE (`AirThreat.Kind`: FPV / bomber / recon) only while `AirThreat.AttackingMe` AND inside the drone reach (`MayFireAtDrone`); a manned aircraft only inside the drone reach. A brain passes the range to where it SENSED the aircraft; the executor (`MayNotRechooseAtAircraft`) delegates to the same call |
| the reach (R-4420) | a machine gun **100 m** (`MachineGunDroneMetres`, not the mount's ground range); a shotgun its own range; an autocannon its own range; any small arm 20 m |
| the ONE brain question | `PostureNodes.MayShoot(self, target)` = can hurt it (CE-8317) and not an aircraft he may not fire at — asked by the posture fire step (`PostureNodes.Fire`, every posture's and the move's fire), the firefight lock (`PeekAndFireNodes`) and the fallback (`EqsTacticsNodes.FirstAllowedRemembered`). 📐 the posture fire step was the path left after CE-13075: the squad leader fired at the recon drone ~95 m out at 1.1 s |
| the drone gunner and the shelter's fire | `EngageAircraft` and `ShelterFromAir`'s drone fire ask the gate by the aircraft itself |
| rails | `AirDefenceNodesTests.CE13029_TheMgManFiresOnlyAtADroneAttackingHim_InsideAHundredMetres` (red-proved: each half, and `MayShoot`), `CE13075_…` (the near drone now diving at him); ⛔ SUPERSEDED in `CE2436_AU7_CanEngageADrone…`: "the M249 at 200 m" ⇒ 80 m yes, 200 m no |
| scenarios | `front-trench-assault-under-drone` row (5) ✅ (nobody fires at the recon drone); `cc-battalion`, `ua-air-defence`, `ua-drone-shelter`, `front-foxhole-vs-fpv`, `front-foxhole-vs-rifle`, `front-open-fire` ✅. ⚠ `front-hold-fire` has no `checks.json` yet |

⭐ **As built `2026-12-20` (CE-13029's rest) — `ShelterFromAir` for a MAN on foot** (`ShelterFromAirNodes.OnFoot`: not a vehicle — `Locomotions.IsVehicle`, the one rule — nor a flyer; a vehicle keeps the V8 drill unchanged):

| §6.1 state | as built |
|---|---|
| Classify → GoToGround | down PRONE at once where he stands while the shelter is sought (the stance asked once) |
| MoveToCover | only a roof within `ManShelterMetres` 15 m, crouched (never in reverse) |
| Freeze | no roof near after `FindSeconds` ⇒ he stays down (Holding) — ⛔ never the vehicle's evade legs; a failed move to a roof ⇒ down, not away |
| LastResortFire | the gate above — a drone ATTACKING him, in reach |
| in a hole | unchanged — CE-13009 (down in it, never out) |

Rails `ShelterFromAirNodesTests.CE13029_AManUnderADrone_GetsDown_FreezesWithNoRoofNear_TakesOneWithinAFewMetres` (red-proved), `CE13009_…` (its out-of-the-hole end now the man's drill: a roof 22 m off is not taken, he lies down). Scenarios: `front-dugout-vs-bomber`, `front-foxhole-vs-fpv`, `ug-fpv-into-dugout`, `city-battle`, `cc-battalion`, `ac-guns-drone`, `ua-drone-shelter` ✅. ⏳ Not built: back to the bay he LEFT (CE-13057 ③) — a man in a hole never leaves it (CE-13009), so it is moot until a man leaves a bay for a roof; ⏳ "his group" (§6.4) — `AttackingMe` is per man.

## 7. The kill chain — a recon sighting becomes a strike (MF-2a)

```mermaid
sequenceDiagram
  participant R as DroneRecon (recon drone)
  participant P as Perception node
  participant S as StaffComposerSystem (team, company)
  participant H as SupportCommand (HQ)
  participant T as DroneTeam
  participant O as DroneOperator
  participant F as DroneFpvHunt / DroneBomberRaid
  R->>P: its camera looks (sensor interval)
  P-->>R: contact recognised (after the delay x concealment)
  R->>S: its memory merges into the team pool (existing)
  S->>H: SPOT, then a FireSupport request (existing)
  H->>T: strike order on the point (NEW: a drone team is an asset)
  Note over T: waits the scenario's strike delay (D-5: 3 to 5 min default)
  T->>O: launch on the point
  O->>F: launch order (one drone at a time)
  F->>F: Transit, Search, Pursue, Dive or HoverDrop
```
*What it shows: the only new link is H→T — the drone team answering a request it already sits beside in the HQ's roster. The delay sits in the
TEAM, so a target that moves or hides in those minutes is really lost (LOITER and LINGER exist for exactly that).*

## 8. Decisions — ✅ DW-1…DW-8 approved (R-4408; 🔒 user `2026-12-17`: *"Agreed."*)

| # | decision | lean | rejected |
|---|---|---|---|
| **DW-1** | named drone behaviours per kind | `DroneRecon` (extended), `DroneFpvHunt`, `DroneBomberRaid` — state machines over the SHARED `AirArmedSearchNodes` / `AirAttackNodes` | one generic `AirArmedSearch` with flags — a player and an author cannot see what a drone is doing · separate hunt code per drone — a second implementation |
| **DW-2** | the kill chain | the existing staff → FireSupport → `SupportCommand` path; `DroneTeam` is one more asset; the delay is the team's | a direct recon→FPV link — bypasses the HQ the research says authorises strikes (L80) |
| **DW-3** | the soldier | revise `ShelterFromAir` (no new behaviour); new `SkyWatch`; the drone gunner through `EngageAircraft`'s drone branch, gated by `AttackingMe` | a second "hide from drone" behaviour beside `ShelterFromAir` |
| **DW-4** | what an FPV picks | drone crews, antennas, EW first; then vehicles; then men (research L167) — a role weight in `DroneTargets` | today's vehicle 1 / person 0.3 only (most strikes now hit troops, L74) |
| **DW-5** | AirThreat | ONE static rule (kind of a contact; "attacking me") read by `ShelterFromAir`, `SkyWatch`, `EngageAircraft` | each behaviour deciding it its own way |
| **DW-6** | drone characteristics | per-kind TKB values (§9.3); the IG reads the size from the TKB body | the IG's own `SpanM` constants (two sources) |
| **DW-7** | thermal | the AI's contrast reads the face (when the head point is in sight); a `ThermalCloak` kit flag sets body and face to the air + a leak; the barrel still betrays | contrast from clothing only (the face IS the hottest part) |
| **DW-8** | concealment | one factor in the one acquisition delay: still × camouflage × in a hole × leaves; moving or firing cancels it; firing leaves a kept contact; capped | a random "maybe seen" (not deterministic) · a drone-only rule |

## 9. Perception and type data (backend)

### 9.1 The concealment factor (DW-8)

| his state | how hard to recognise (× the delay — design values to tune) |
|---|---|
| moving | × 1 — camouflage barely helps |
| still, in the open | a little longer |
| still, camouflaged | much longer |
| still, camouflaged, in a hole or behind leaves | very long — **capped**, so a drone that lingers still finds him |
| has fired | the observer KEEPS the contact (the position is known, L171) |

Inputs: camouflage = his type's kit · in a hole = `FightingPositionOccupant` (replicated, no terrain read) · leaves = the trace's transmittance ·
still = no movement for a few seconds · fired = his weapon's last shot. Camouflage counts for DAYLIGHT cameras only. ⛔ Not measured: which
component gives perception a target's speed.

### 9.2 Thermal (DW-7)

| change | where |
|---|---|
| contrast = max(body, **skin when his head point is clear**, hot end, barrel) − background | `ThermalPerception.ContrastOf` (`ThermalPerception.cs:56-70`) — §5g of Sensor View left it open |
| `ThermalCloak` (unmanaged, replicated kit) ⇒ body AND face = the air + a leak (small when still, more when running, rising over a long stay) | `ThermalScene.Unit` (`ThermalScene.cs:244-276`) — the AI and the map's thermal view read the same function |
| the barrel is NOT cloaked | firing betrays him for minutes |

### 9.3 The drone types (DW-6) — ⚠ design values from general knowledge, to tune

| | FPV 403 | recon 407 | bomber 408 |
|---|---|---|---|
| today (measured) | all three: body 0.35 m, 30 m/s, daylight camera 1 500 m, heard 300 m — the IG draws 0.35 / 0.5 / 1.2 m | | |
| size | ~0.25 m | ~0.35 m | ~1.2 m |
| speed | ~40 m/s | slow, hovers | ~15 m/s, hovers |
| height | low, then dives | 100–300 m | 30–100 m over its target |
| heard to | ~300–500 m, high whine | ~100 m at height | ~500 m, low hum |
| camera | forward, daylight | zoom, ~3 km (research L22) | **thermal**, ~1 000 m, 2 K |
| works | any time | any time | mostly at night (L78) |

## 10. Scenarios (each behaviour's own; machine-checked rows)

| scenario | proves | rows |
|---|---|---|
| `front-recon-orbit` | DroneRecon | it circles above rifle reach · it follows a man who starts walking · it lingers over a hidden man before moving on · it is home before its battery ends |
| `front-seen-then-struck` | the kill chain (MF-2a) | a man recognised in the open is struck within the delay band · a man who hides within the delay is not struck |
| `front-fpv-hunt` | DroneFpvHunt | it picks the drone crew before the riflemen · a man who drops into a hole is circled, not forgotten · it dives (commit) |
| `front-fpv-bait` | DroneFpvHunt Bait + soldier Freeze | a low pass over a hole: nobody fires · variant: a man fires ⇒ the hole is recognised and kept |
| `front-dugout-vs-bomber` | DroneBomberRaid + the dugout | the bomber drops into the open foxhole, not onto the man under the roof · a lone man runs under the roof when it comes |
| `front-still-vs-recon` | the concealment factor | camouflaged men at one range: the walker is recognised first, the still man not before the linger budget, the mover soon after he moves |
| `front-cloak-vs-bomber` (night) | thermal + cloak | the uncloaked still man is found, the cloaked one not · variant: the cloaked man fires ⇒ found |
| `front-hold-fire` | ShelterFromAir + drone gunner | a recon drone circles: nobody fires · an FPV dives at the hole: the drone gunner fires, the others stay down |
| `front-sky-watch` | SkyWatch | the watcher reports the drone before it is overhead · the watch is handed over |

## 11. Build order and owners

1. **backend** — the kill chain link (DW-2: `SupportCommand` → `DroneTeam`, the delay) · drone characteristics + IG size from the TKB (DW-6) ·
   the concealment factor (DW-8) · skin + cloak (DW-7) · the bomber's thermal camera.
2. **behaviors** — `AirThreat` (DW-5) · `ShelterFromAir` revised + `SkyWatch` + the drone gunner gate (DW-3) · `DroneRecon` extended ·
   `DroneFpvHunt` · `DroneBomberRaid` · `DroneTargets` priority (DW-4).
3. **unreal-ig** — draw each drone at its TKB size.

Each lane's handoff names its scenarios from §10 upfront (R-4277); the realism rows are strict, the outcome rows never block (R-3130).

## 12. The drone team's position — what the drones hunt *(user `2026-12-17`: "Do we have drone operators as a model? … antennas and jammers … Without these, the behaviors find no target.")*

📐 **Measured — what exists:**

| thing | exists? | where |
|---|---|---|
| a drone OPERATOR | ⚠ **no type** — any soldier given `DroneOperator` (city-battle: an `InfantrySoldier` 2002), his drones landed beside him | `scenarios/showcases/city-battle/city-battle`, `DroneOperatorBehavior` |
| the drone's LINK | ✅ `DroneLink`: quality 1 inside its type's range from its **station device**, falling over the last 20 %; jammed; lost ⇒ failsafe (hover, return, land) | `DroneLink.cs:44-60` |
| a ground station | ✅ `Device_DroneStation` 642 — the trainee's hand-held kit | `TkbEntityTypes.cs:146` |
| an ANTENNA / relay mast | ⛔ none | grep of `TkbEntityTypes.cs` |
| a JAMMER | ⚠ one: `Ew_DroneJammer` 113 — an HMMWV with a 400 m bubble (`JammerDto`); ⛔ no man-portable or trench jammer | `TkbEntityTypes.cs:44`, `NedTkbCatalog.cs:1632` |
| a placeable SET | ✅ a TKB composition: a parent unit with child types and counts (a platoon of 4 tanks) | `TkbCompositionDef.cs` |
| a target ROLE for drones | ⛔ — `DroneTargets` knows vehicle / person only | `AirAttackBehaviors.cs:1660-1690` |

**How it is in reality** (⚠ general knowledge of the war, NOT from the research report — the report only ranks *"enemy drone crews, antennas, EW
and radar first"*, L167): a crew of 2–3 (pilot, navigator, technician) works from a covered spot — a dugout, a basement, a tree-line shelter —
a few km behind the line; its **antennas are set apart from it** (on a mast, a tree, a roof, a cable run of tens of metres) so the radiating
antenna, not the crew, draws the strike; trench jammers guard the position; the enemy finds a crew by its antennas, by **following a drone home**,
and by radio direction finding.

```mermaid
graph TD
  POST["Drone team post (NEW, ONE entity): a covered bunker, antennas on it, the crew inside"]
  POST -->|"runs DroneTeam + DroneOperator"| DR["its drones - launch and land at the post"]
  POST -->|"DroneLink range measured from the post"| DR
  POST -->|"optional jammer bubble (JammerDto)"| ED["enemy drones near it"]
  ED -->|"see the antennas, or follow a drone home"| POST
```
*What the picture shows: the post is found by what SHOWS — its antennas to a camera, and its own drones flying home — never by a radio
detector on a drone; and everything the team needs (crew, link, launch point, jammer) is the one entity a strike can hit.*

### 12.1 ✅ APPROVED `2026-12-17` (R-4409) — ONE block *(user: "Drone operator team is usually somewhere hidden in a bunker. So doesn't it make sense to make it one single block, like the operator place with antennas?")*

| # | decision | lean |
|---|---|---|
| **DW-9** | the drone team | ONE new static type **"Drone team post"**: a covered bunker with antennas on it and its crew inside (role `DroneCrew` for DW-4). It runs `DroneTeam` / `DroneOperator`; its drones launch and land beside it; the drone link range is measured from it; it may carry a jammer bubble (`JammerDto`) that guards it |
| **DW-10** | when it is hit | damaged ⇒ it launches nothing until repaired (a set delay); destroyed ⇒ the team is gone and its drones in the air lose the link (the existing failsafe: hover, fly home, land) |
| **DW-11** | how it is found | ONLY by what shows: its antennas to a camera (a recognisable shape, the concealment rule as for anything else) and `DroneRecon` **following an enemy drone home**. ⛔ No "spotted faster while it transmits" — a drone carries no radio direction finder |
| **DW-12** | jammers | the existing HMMWV jammer (113) stays; a post may carry a jammer; ⏭ a separate trench jammer only if a scenario needs it |
| ⏭ later | radio direction finding | a ground EW unit with a direction-finding sensor (bearings from two or more sets ⇒ a position), feeding the staff → strike chain like a sighting — the research's "an active jammer raises its own detectability, so it attracts direction-finding and strikes" (L167) belongs THERE, not on a drone |

⛔ **SUPERSEDED by §12.1 (user, same day):** a separate operator soldier type, an antenna mast 30–80 m away carrying the link, a trench jammer
"recognised faster while on", and a five-part composition — more parts than the gameplay needs, and the "faster while on" rule put a radio
detector on a camera.

**Its scenarios:** `front-hunt-the-team` — a recon drone follows an enemy FPV home and the post is recognised; an FPV strikes the post first
(before the riflemen); once it is destroyed its drones in the air go to failsafe · `front-team-post` — the post launches its drones, they fly
inside its range, a drone sent beyond it loses the link.
