<!--STATUS
state: LIVE
updated: 2027-01-01
build-state: §6 APPROVED by the user `2027-01-01` (Q1–Q6 + everyday-life plays); §9 architecture APPROVED by the user `2027-01-01` ("Yes, approved."); ⛔ no build before CD-0 (CE-13432) and the stabilization (⛔ no build before the stabilization ends, R-4473)
current-answer: §9 the architecture across the city planners (brain, muscle, data, scale) · §3 the picture · §4 the rules · §6 the decisions for the user
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../../DESIGN_Scenario_Rules.md — SR-99 OWNS what a director IS (a macro; its escape hatch for choosing ONE of several plays is what this uses), SR-93 / SR-98 the action vocabulary and RunActions
  - ../../DESIGN_Scenario_Macros.md — §16 OWNS InsertMacro at run time (S3b); the instructor's live inject (CE-13428) is folded in there
  - DESIGN_Living_City_Everyday_Calls.md — §18 OWNS BackgroundCrimes, which this grows; §9–§20 OWN the incidents on the menu
  - DESIGN_City_Pattern_Of_Life.md — OWNS the calm town (who is in the street, and when) the incidents happen in
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the dispatch HQ and its ONE incident (§21.5): CD-0 here asks it for more
-->
# DESIGN — the city director: incidents that start on their own (CE-13427 / CE-13429)

🔒 User, `2027-01-01`: *"and we might think about some random planner (special HQ??) for these, creating a non-prescripted living city stuff"* · *"best if some incidents could be human player induced.. including planting bomb or driving suicide bomber car or something - also those stuff should be triggerable at runtime from UI (by instructor). first stabilize"*

## 1. INVENTORY *(`2027-01-01`; graph: `search_graph` Class `.*(DirectorBeh|BackgroundCrime|InsertMacro|MacroPicker|PopulationArea|IncidentPicture|SupportCommand|TriggerBeh|RunActions|Detonate…|ParkedBomb|RamTarget).*` → 45, no city director among them; grep for `IncidentPicture`, `Charges`, `UseVerbKind`; ⚠ `check_index_coverage` is not available through the CLI)*

| need | what exists |
|---|---|
| a director | ✅ designed: a macro of triggers; where ONE of several plays must be chosen, the same control entity runs a reusable behaviour in its task slot, each play a `RunActions` list (SR-99) |
| one in small | ✅ `BackgroundCrimes` (§18): a marker, a rate, a night factor, a seed; two plays hard-coded in C# |
| the plays | ✅ behaviours on people already there: `StreetRobbery`, `StealCar` (with `carjack`). ✅ inject macros: street-fight, traffic-accident, incident-bomb, -car-bomb, -ram-then-blast |
| starting a macro in a run | ✅ `MacroVerbs.InsertMacro` → `MacroInsertion.Request` (transient, its ids derived: a replay repeats them) |
| who is in the street | ✅ population areas (CE-13300), SUMO traffic |
| 🔴 **more than one answer** | ⛔ **the HQ answers ONE incident per RUN.** `IncidentPicture` is one component with states Called … Working; nothing ever closes or removes it (`IncidentPicture.cs:10, :189-207`; grep: no `RemoveComponent<IncidentPicture>`). A second call is counted into the first. Its design says so (Urban Incident Response §21.5): several incidents *"can come later"* |
| explosives in the player's hands | ✅ he can `Take` a charge (portable, `NedTkbCatalog` `WeaponSystem_ExplosiveCharge`) and `Drop` it; he can drive any car. ⛔ no verb sets one off, puts one into a boot, or starts its timer, though the brain's side exists for all three (`Charges.Ask`, the cargo station, `ChargeTimers.Arm`) |
| the record of a pick | ✅ behaviour state is recorded every frame; ✅ `BrainJournal`, with no kind for it |

## 2. The proven solution, and what we take

| open-world games and "AI directors" do | we |
|---|---|
| **pacing**: build-up, a peak, a rest; never two peaks at once | ✅ adopt: the services are finite here too, and an unanswered incident looks broken |
| spawn out of the player's sight, near him | 🔸 adapt: recruit people already there first; insert only where nobody looks. ⛔ not "near the player": a trainee's AAR must not find a town that happens only round him |
| despawn when he has gone | ⛔ reject: the world is recorded and seen by several nodes |
| a fixed script of events with random order | ⛔ reject: the user asks for *non-prescripted*; a seed gives the repeat we need |

## 3. The picture

```mermaid
classDiagram
  class CityDirectorBehavior { <<NEW: BackgroundCrimes grown>> a control marker's task }
  class CityPlay { <<NEW, authored row>> Name · Size · Weight · NightFactor · CooldownS · Needs · Do }
  class RunActions { <<exists>> }
  class InsertMacro { <<exists>> }
  class RecruitCrime { <<exists as BackgroundCrimes.Mug / TakeACar, becomes a shared action>> }
  class CityPlaces { <<NEW, pure>> where: a street point, a pavement, a parked car, out of sight }
  class CityLoad { <<NEW, pure>> reads the HQs: which district is busy, how many cars are free }
  class IncidentPicture { <<exists, ⚠ ONE per HQ: CD-0>> }
  class BrainJournal { <<exists>> + kind IncidentPicked }
  CityDirectorBehavior "1" o-- "1..16" CityPlay
  CityDirectorBehavior --> CityLoad : may a major one start here
  CityDirectorBehavior --> CityPlaces
  CityDirectorBehavior --> RunActions : the play's list
  RunActions --> InsertMacro
  RunActions --> RecruitCrime
  CityDirectorBehavior --> BrainJournal
  CityLoad ..> IncidentPicture : reads, last tick
```
*What it shows: no second planner and no second way to create anything; what is new is a table of plays and two pure questions, "where" and "can they cope".*

```mermaid
sequenceDiagram
  participant D as CityDirector
  participant L as CityLoad
  participant P as CityPlaces
  participant A as RunActions
  participant C as witnesses, HQ
  D->>D: the next draw is due (seed, hour)
  D->>L: this district: an incident open? crews free?
  alt a major one is open, or the rest after it is not over
    D->>D: only small plays stay in the draw
  end
  D->>D: draws ONE play by weight
  D->>P: a place that fits it
  alt none
    D->>D: that play is out of this draw, next one (at most 3)
  else
    D->>A: runs its list there (recruit, or InsertMacro)
    D->>D: journals: play, place, seed, what was ruled out and why
    Note over C: ⛔ the director tells nobody: a witness calls, or nobody does
  end
```
*What it shows: a refusal is part of the record, so an AAR can ask "why was it quiet for ten minutes".*

```mermaid
graph TD
  M["macros/directors/CityDirector (placed by the author)"] -->|expands to| K[one control marker]
  B[brain node: BrainTickSystem, every frame] --> K
  K -->|due only, every few minutes| PICK[the pick]
  PICK -->|EntityCreationRequest| CR[creation path]
  PICK -->|AssignTacticalIntentEvent, follow-up| MAN[a person already there]
  I[instructor's list, CE-13428] -->|the same InsertMacro| CR
  PL[the player's own act, §5] --> W[witness / blast]
  CR --> W
  MAN --> W
  W -->|call| HQ[SupportCommand]
  HQ -.->|⛔ today the 2nd incident is never answered: CD-0| X[dead edge]:::dead
  classDef dead fill:#f8d7da,stroke:#c00
```
*What it shows: three sources (director, instructor, player) meet at ONE place, the witness; and the edge that is dead today.*

## 4. The rules *(why)*

| | rule |
|---|---|
| CD-0 🔴 | **First the HQ must close an incident and hold several** (Urban Incident Response's own; not built here). The director is worth nothing before: after the first incident nobody would ever come again |
| CD-1 | the director is the existing behaviour grown and renamed; `macros/services/background-crimes` becomes a preset of it with two small plays, so its scenarios stay its regression tests |
| CD-2 | a play is a ROW (data), its `Do` the one action vocabulary: a new incident on the menu needs no code |
| CD-3 | two sizes. **Small** (argument, theft, robbery, fight, stray dog): any time. **Major** (accident with hurt people, fire, bomb): one open per district, then a rest |
| CD-4 | recruit before insert: a man with a place in the town beats one from thin air. An insert needs a place no person within 80 m has in view |
| CD-5 | all draws come from the seed and the count of picks, as §18 does; the order of calls never matters. ⚠ SUMO's own traffic does not repeat, so a run repeats its picks, not every car |
| CD-6 | it looks only when a draw is due: no cost per frame (R-2084) |
| CD-7 | no script of a trainee's fate: nothing in the draw reads the player. ⭐ The author may give a play `NearKey` to hold it to a street |

## 4a. The plays — what the director picks from, and where they are stored *(coordinator, `2027-01-01`; the user: "I meant the types of the plays. What kind of play the random generator, the director, picks from")*

⭐ **A play is a ROW in the director marker's settings** (the `CityDirector` macro's params ⇒ the marker's `Behavior.Params` ⇒ a fixed table of ≤ 16 on its blackboard). It NAMES something that already exists — ⛔ no code per play (CD-2). Two kinds of `Do`:

| kind | what it starts | exists today |
|---|---|---|
| **recruit** — an order to a person already in the circle | a behaviour he runs | `StreetRobbery`, `StealCar` (+ `carjack`) — today hard-coded as BackgroundCrimes' two flags |
| **insert** — `InsertMacro` of an inject macro, placed out of sight | a scenario fragment (its own people, cars, story) | `macros/inject/`: `street-fight`, `traffic-accident`, `incident-bomb`, `incident-car-bomb`, `incident-ram-then-blast`, `civilian-car` |
| ⏳ **everyday life** (the user's approval) | a taxi call, a quarrel, a stray dog | the taxi (CE-13444), talk / argue (CE-13405), animals |

```json
{ "name": "street robbery", "size": "small", "weight": 3, "hourly": [0.5,0.3,0.3,0.5,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1.5,2,2,2,1.5,1],
  "cooldownS": 600, "needs": ["PersonWithBag"], "do": [{ "recruit": "StreetRobbery" }] }
{ "name": "traffic accident", "size": "major", "weight": 1, "cooldownS": 1800, "needs": ["Road", "CrewsFree", "OutOfSight"],
  "do": [{ "insertMacro": "inject/traffic-accident" }] }
```
*`needs` is a small fixed vocabulary the director checks before it picks (a person with a bag, a parked car, a road, free crews at the HQ, a place out of sight, night) — a play whose needs fail is out of that draw. `hourly` is the 24-value curve (`CityPacing`); `NightFactor` in §3 is its simple form.*

⭐ **Presets:** the macro ships with a default menu (the small crimes, the accident, the fight; bombs OFF — Q3); `background-crimes` becomes the preset with its two small plays (CD-1). ⭐ **A new kind of incident** = build its inject macro once (with its scenarios); then any director — and the instructor's live list, which reads the SAME menu — can name it. ⚠ The exact `needs` words and the row's JSON are settled when it is built.

## 5. The player's and the instructor's incidents

| | today | to add |
|---|---|---|
| a planted bomb | take a charge, put it down | the use key on a charge he carries or stands at: **set the timer** (30 s · 2 min · 5 min) → `ChargeTimers.Arm`; and **set it off** for one he placed, with a phone in his hand → `Charges.Ask`. The act is marked on him as a crime (`CrimeActKind.PlantsBomb`), so a witness can see and phone it |
| a car bomb | drive any car | at an open boot with a charge in his hands: **put it in the boot** (the cargo station exists), then the timer, the phone, or himself at the wheel |
| a suicide driver | drive into a crowd | **set it off** while the charge is aboard his own car: the same verb |
| the response | ✅ a blast is heard, phoned and answered like the macros' | nothing |
| the instructor | ⛔ | CE-13428 (backend): the same `InsertMacro` from a list. ⭐ It should list the director's own plays too, so both read ONE menu |

⭐ Who may do it: a seat whose player is on the opposing or neutral side; the trainee on the police side is not offered the verbs (the menu's rules already read the actor's side, `StationClaims.ForceOf`).

## 6. Decisions for the user *(each can be answered "yes" to the lean)*

| | question | ⭐ lean | what would change it |
|---|---|---|---|
| Q1 | how often | small: about 6 an hour by day, double by night · major: about 1 an hour, 10 minutes' rest after one closes | a showcase wants it denser: a `Pace` factor on the macro |
| Q2 | a district | one circle per director marker; a big town gets several markers, each with its own HQ | one HQ for the whole town: then one major incident in the whole town |
| Q3 | bombs on the random menu | ⛔ off unless the author turns them on: a town with a bomb an hour is a war | an exercise about exactly that |
| Q4 | people from nowhere | recruit first; an insert only out of sight, else the play is dropped this time | the instructor's inject: always where he clicked |
| Q5 | the player's bomb verbs | the three above, offered by the use key, not to the police side | wanting it in the editor only: then the instructor's list is enough |
| Q6 | order | CD-0 → stage 1 → 3 → 2 | the player's incidents first: stage 3 needs neither CD-0 nor stage 1 |

## 7. What the leans rest on

| the lean rests on | code: how it IS | design: how it was MEANT |
|---|---|---|
| a director may be a behaviour on a control entity | ✅ `BackgroundCrimesBehavior` runs so today | ✅ Scenario Rules SR-99, the escape hatch |
| the HQ answers one incident | ✅ `IncidentPicture.cs:189-207` | ✅ Urban Incident Response §21.5: *one incident … can come later* |
| `InsertMacro` is callable from any behaviour and repeats in a replay | ✅ `MacroVerbs.cs:51-108` | ✅ Macros §16.1 ②, SR-93 |
| the player can carry and drop a charge | ✅ `NedTkbCatalog.cs` (Portable OneMan) · `UseVerbKind.Take / Drop` | ⛔ not run live yet: stage 3 starts with that |
| nobody tells the police | ✅ `BackgroundCrimesBehavior` ("It tells nobody") | ✅ §18. ⚠ The bomb macros raise their own "Emergency call" trigger: they need a `silent` arg for the director |

## 8. Scenarios and stages

| stage | what | proven by |
|---|---|---|
| 0 | CD-0: an incident closes; several at once (owner: the coordinator decides) | `ir-two-incidents`: a fight, then an accident elsewhere: both answered; the first one's car is free again |
| 1 | the director with the small plays, the accident, the journal kind | `cd-busy-hour` (the small living-town, 60 min at high pace): at least 4 incidents, never two major open in one district, each call answered or nobody saw it · `s6-background-crime`, `s6-unseen-crime` unchanged |
| 2 | the fires and bombs behind Q3's switch; several districts | `cd-two-districts` |
| 3 | the player's verbs | `cd-player-bomb`, `cd-player-car-bomb` (the operator's input IS the test) |

⛔ Not here: gangs (parked, R-4473) · a search for a stolen car · any UI of its own (the marker is edited in its Details form; the live list is CE-13428's).

## 9. Architecture across the city planners — brain, muscle, data, scale *(coordinator, `2027-01-01`; the user: "Who will be the brain of it? Where the data for that brain will be stored? … also for the taxi planner … separate the brain and muscle rows properly … how big area this can handle")*

⭐ **The rule applied** (R-3151, R-180, R-172): the BRAIN (the AI nodes' brain phase) holds decisions, coordination and behaviour state; the MUSCLE (the SimHost
that owns the terrain, and the traffic node that runs SUMO) answers every question ABOUT the terrain by an EQS ask and owns state that IS terrain (a lot's bays,
a garage's door). A request that must CHANGE muscle state crosses as a request component (brain group) answered by a status component (muscle group) — never a
brain writing terrain state, never the muscle deciding behaviour.

```mermaid
graph TD
  subgraph BRAIN["BRAIN - the brain phase on the AI nodes (parallel, per entity)"]
    DIR["CityDirector (control marker) - plays, pacing, cooldowns"]
    TRIPS["HouseholdPlanner (control marker) - when a household drives, where to"]
    TD["TaxiDispatch (taxi station) - fare queue, nearest free taxi"]
    HQ["SupportCommand (dispatch HQ) - IncidentBook, 8 slots"]
    ACT["the actors' brains - CarTrip, TaxiDriver, Civilian (RideState, crimes), responders"]
    CORE["CityPacing (SHARED, pure) - seed + count of picks, hourly curve, cooldowns, caps"]
    DIR --> CORE
    TRIPS --> CORE
  end
  subgraph MUSCLE["MUSCLE - the SimHost (terrain) and the traffic node (SUMO)"]
    EQS["EQS answers - spots (S-1), road / kerb points, garages, out-of-sight test"]
    BAYS["OpenLot bay tables - the only allocated place"]
    DOORS["doors (garage, vehicle), creation and removal"]
    SUMO["SUMO - road legs, background traffic, the hourly demand"]
  end
  DIR -->|ask| EQS
  TRIPS -->|ask| EQS
  TD -->|ask| EQS
  TRIPS -->|reserve request| BAYS
  BAYS -->|granted status| TRIPS
  ACT -->|door / move / board commands| DOORS
  ACT -->|hand-over| SUMO
  DIR -->|recruit order or InsertMacro| ACT
  ACT -->|witness call| HQ
  TRIPS -->|creation request in a hidden place| DOORS
```
*What the picture shows that prose hid: every planner is a BRAIN behaviour on an entity; the muscle never plans — it answers asks, grants bays and moves things;
and the one thing the three planners share is a pure pacing core, not a common owner.*

| planner | its brain (entity · behaviour) | its authored data | its runtime state (where, how stored) | what it asks / asks for from the muscle |
|---|---|---|---|---|
| **City Director** | a control marker placed by the author (`macros/directors/CityDirector`) · `CityDirectorBehavior` | the plays table (≤ 16 rows: name, size, weight, hourly curve, cooldown, needs, `Do`), the circle, the pace — macro params → the behaviour's blackboard | next due time, picks count, per-play cooldowns, the open-major rest — the marker's blackboard (unmanaged, recorded ⇒ replay / AAR); each pick or refusal in the brain journal | EQS: a place that fits the play, out of sight (no person within 80 m sees it) · reads the HQ's `IncidentBook` (brain, last tick) for "can they cope" · ⛔ `CityPlaces` in §3 becomes these EQS asks (R-3151), not a brain-side terrain read |
| **Taxi** ([design](DESIGN_Taxi_Service.md)) | the taxi station · `TaxiDispatch`; each taxi · `TaxiDriver`; each rider · `CivilianBehavior.RideState` | the station's fleet (TKB), cruising radius, idle time | the fare queue — an unmanaged buffer on the station (recorded); each taxi's fare (its blackboard); the rider's ride state (his blackboard) | EQS: the destination spot, the kerb road point · SUMO drives the road legs (hand-over) · the garage door and the birth / removal (S-2) |
| **Household trips** ([Pattern of Life §8](DESIGN_City_Pattern_Of_Life.md)) | ⭐ **proposed here:** a control marker · `HouseholdPlanner` decides WHEN a household drives and WHERE to; each car · `CarTrip` | households on `Home` (PL-18), the ONE hourly profile (shared with SUMO's demand) | the trip table by car id — the planner's entity (unmanaged, recorded) | EQS: the garage, its driveway road point, the destination spot, the nearest lot with a free bay · ⭐ a bay RESERVE request → the muscle's lot grants it (status) · creation in a hidden place |
| **Dispatch HQ** (exists) | the HQ · `SupportCommand` | the stations under it | `IncidentBook` — 8 incident slots × 8 units (CE-13432) | EQS for stands, cordons |

⭐ **The overlap the user asked about — director and household trips:** both are SEEDED, TIME-PACED planners over the town: a due time, a draw by weight and by
an hourly curve, a place asked of the muscle, a cap, a record of each pick. ⇒ ⭐ **one shared pure core, `CityPacing`** (seed + count of picks ⇒ the same draw at
any thread count and on replay, CD-5; the hourly curve — PL-5's profile generalises the play's `NightFactor`; cooldowns; caps), used by both; and ONE set of place
asks (S-1 spots, hidden places, out of sight). ⛔ **Not one planner:** the director draws a few incidents an hour per district and reads the HQ's load; the
household planner draws hundreds of trips an hour and owns a trip table and bay reservations — different state, different rates. Later the taxi's CALLS can be
paced by the same core (a trip whose mode is "taxi"), and everyday-life plays (a taxi call, a quarrel) can sit in the director's table.

| ⚠ correction this makes | |
|---|---|
| §3's `CityPlaces <<pure>>` | ⇒ EQS asks answered on the SimHost (R-3151): the terrain is the muscle's |
| Pattern of Life §8.2 C-1 put the WHOLE `TripGenerator` on the muscle | ⇒ split: the PLANNING (when, who, where to) is a brain behaviour; the muscle keeps what the user gave it on `2026-12-29` — *"the car allocation and query resolution should be handled by muscle who knows the terrain"*: the EQS answers and the bay table with its grants. ✅ approved `2027-01-01`: the planner is drone's CE-13446 (`HouseholdPlanner` + `CityPacing`), backend keeps the muscle half — steered |

**Scale and limits** *(measured where a number is given; the rest are design caps)*

| what | limit | where it comes from |
|---|---|---|
| full civilians at once (ours, with brains) | ~300 per node at ≤ 100 ms a frame | R-3029 (the perf gate); SUMO walkers beyond it are cheap |
| SUMO cars | ~1 000 in a town (the IG draws those within 800 m) | AQ93; the IG's U-18j measurement |
| incidents per HQ at once | 8, with 8 units each | CE-13432's `IncidentBook` |
| plays per director | ≤ 16 rows | §3 (a fixed table on the blackboard — no allocation, recorded) |
| area | one director marker = one district circle with its own HQ; a big town gets several markers — no limit on markers; cost only when a draw is due (CD-6) | Q2 |
| taxis | tens per station; a call costs one pass over the station's taxis | greedy dispatch (Taxi §2) |
| household cars ours at once | a cap (off-road legs only); SUMO carries the rest on the road | §8.2 |
