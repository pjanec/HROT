<!--STATUS
state: LIVE
updated: 2027-01-01
build-state: READY-TO-BUILD once the user has answered §6 (⛔ no build before the stabilization ends, R-4473)
current-answer: §3 the picture · §4 the rules · §6 the decisions for the user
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
