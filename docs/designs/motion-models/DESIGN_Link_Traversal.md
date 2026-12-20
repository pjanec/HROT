<!--STATUS
state: LIVE
updated: 2026-12-20
build-state: DESIGN — LT-1…LT-11 APPROVED (user 2026-12-20: "approve all leans"); ⏳ LT-12 (how a ladder is DEFINED) open — the user: "we need to design first"
current-answer: §1 the concept · §2 classes · §3 the sequence · §3a modules · §4 decisions (approved) · §4a how a ladder is defined (OPEN, LT-12) · §5 build order
stale-below: nothing
known-conflict: the V-trench design §9 VT-11 names the traversal `EarthworkClimb` (trench-only); this design generalises it — VT-11's behaviour is kept, its name is not
related-designs:
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §4, §9 VT-11…VT-17: the trench climb (low, the brain's stance at the end) — the FIRST kind built on this
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6 lift links and the ride step: a later kind (Lift) on the same entry
  - ../animals/DESIGN_Animals.md — AB-6 jump links (JumpLinks, JumpModifier): the low-wall jump; today crossed inline by the barrier rule, no traversal time
  - ../../../.dev/_DONE/navig-2/Navigation_Design_v2_0.md — §11 "discrete traversal": the off-mesh link kind on the waypoint, a clip per kind, Started / Ended events (the implemented intent this follows)
  - ../../blueprints/batches/NOTE_Behaviors_To_Backend_The_AI_Climb.md — behaviors' A1–A6: what the AI needs from the first kind
-->

# Link traversal — climbing, ladders, jumps, lifts: one concept

🔒 User, `2026-12-20`: *"If you need some new component for climbing, then let's please design the climbing in general, because there could be
climbing some ladders as well. So do not hurry, and let's design it first and reuse the same concept then."*

## INVENTORY *(queries run `2026-12-20`: graph `.*OffMesh.*`, `.*Traversal.*`, `.*Climb.*`, `.*JumpLink.*` (Class); grep `TraversalKind.`, `JumpModifier`, `ladder|vault` over `docs/`, `.dev/`, `assets/buildings/`)*

| exists | where | state |
|---|---|---|
| `TraversalKind` {Walk, Jump, Climb, Door, Fly} on every path waypoint | `NavigationComponents.cs:136`, `NavWaypoint`, `TrajectoryWaypoint.Traversal` | ✅ carried planner → route → trajectory (`RoutePlanner.cs:224`) |
| the planner marks an off-mesh corner | `DotRecastNavmeshProvider.cs:743` | ⚠ every link marked `Jump` (a climb link too) |
| baked links, flag per family, opened per mover by a modifier | `JumpLinks` (flag Jump, `JumpModifier`, animals that jump), `ClimbLinks` (flag Climb, `ClimbModifier`, earthworks) | ✅ |
| `OffMeshTraversalStartedEvent` / `…EndedEvent` (brain-visible per navig-2 §12) | `PathfindingEvents.cs` | ⛔ dormant — only `OffMeshLinkDetectionSystem` publishes, and it is composed nowhere (the crowd-agent path) |
| a body CROSSING a link over time | — | ⛔ none: a path over a climb link stops at the lip (behaviors measured); an animal's jump is the barrier rule passing it inline (`AnimalFear.JumpsOver`) |
| ladders | — | ⛔ none in any template or code |
| the door-mark precedent: a waypoint kind acted on by the node that moves the body | `DoorPassageSystem` (Door marks) | ✅ the shape this follows |

## 1. The concept

⭐ **A link is a short piece of path the navmesh cannot walk; crossing it TAKES TIME and has a MANNER.** A trench edge, a ladder, a low wall,
a lift: each is a baked off-mesh link with a flag; the path marks it; the body that reaches it runs ONE traversal over it, whose kind picks a
PROFILE (how long, what path in the air, what posture, what he can do meanwhile). One component, one step, one table of profiles.

## 2. Classes

```mermaid
classDiagram
  class TraversalKind { <<existing enum, extended>> Walk Jump Climb Door Fly +Ladder +Vault +Lift }
  class LinkFamily { <<NEW, data>> flag · modifier · kind · how links are made }
  class JumpLinks { <<existing>> low free walls · flag Jump }
  class ClimbLinks { <<existing>> earthwork edges · flag Climb }
  class LadderLinks { <<NEW>> a template's ladders · flag Ladder }
  class DotRecastNavmeshProvider { <<existing>> marks the waypoint's kind FROM the link's flag }
  class LinkTraversal { <<NEW component, unmanaged, recorded, replicated>> Kind · From · To · Elapsed · Duration · TrajectoryId · ProgressAtEnd · Phase }
  class TraversalProfile { <<NEW, data per kind>> duration rule · path shape · posture · can fire · exposed }
  class TraversalStep { <<NEW, in the walker's step>> begin at a mark · step · end on the mesh }
  class StanceTransitionSystem { <<existing>> holds the posture while it runs; the requested stance after }
  class OffMeshTraversalEvents { <<existing, dormant>> Started · Ended — given a live producer }
  LinkFamily --> JumpLinks
  LinkFamily --> ClimbLinks
  LinkFamily --> LadderLinks
  DotRecastNavmeshProvider ..> LinkFamily : flag -> kind
  TraversalStep --> LinkTraversal : adds with its value, steps, removes
  TraversalStep ..> TraversalProfile : by kind
  StanceTransitionSystem ..> LinkTraversal
  TraversalStep --> OffMeshTraversalEvents
```
*What the picture shows that prose hid: the three link families already differ only in a flag and a modifier; the crossing is the one missing
piece, and it is the same for all of them — a kind picks a profile, nothing else branches.*

| kind | links made from | open to | profile |
|---|---|---|---|
| **Climb** (trench edge) | `ClimbLinks` (V / foxhole edges) | a move carrying `ClimbModifier` (behaviors sets it) | up ~2.5 s, down ~1 s; LOW (crouch); exposed; no fire; ends in the requested stance (VT-17) |
| **Ladder** | NEW `LadderLinks` from a template's `ladders` (bottom, top) | ⭐ every man (a ladder is meant to be used), priced as slow | ~0.5 m/s vertical + mount / dismount; UPRIGHT facing the rungs; no fire (hands on the rungs); exposed; ends in the requested stance |
| **Vault / Jump** | `JumpLinks` (low free walls) | `JumpModifier` (a jumper animal today; a man later) | ~0.8 s arc over the wall top; posture kept; ⏳ the animal's inline jump moves onto it later |
| **Lift** | the shaft's links (underground §7.6, stage D) | men and vehicles that fit | NOT a timed crossing: wait, enter, ride, exit — its own phases on the same component (`Phase`) |

## 3. The sequence (the AI's path; the player's Space enters at "begin")

```mermaid
sequenceDiagram
  participant B as brain (a move with the family's modifier)
  participant P as planner (Detour, per-mover filter)
  participant W as walker's step (CarKinematicsSystem)
  participant T as LinkTraversal (his own component)
  participant S as StanceTransitionSystem
  B->>P: MoveTo, LayerMask = Infantry | ClimbModifier
  P-->>W: trajectory - the link's corner marked with its KIND (from the link's flag)
  W->>T: within reach of the mark: ADD the traversal WITH its value (kind, from, to, duration)
  W-->>B: OffMeshTraversalStartedEvent (the move stays Running)
  loop each tick, while T is on him
    W->>T: step along the profile's path - posture held
    S->>S: holds the profile's posture (his stance request un-acknowledged)
  end
  W->>T: at the far end ON the mesh: remove - the move's progress resumes there
  W-->>B: OffMeshTraversalEndedEvent
  S->>S: applies his REQUESTED stance (the brain's - the body reads no threat)
```
*What it shows: nothing in the brain changes — it opens a family with a modifier and reads two events; the body owns the crossing.*

### 3a. Who registers what, and who calls it each frame

```mermaid
graph TD
  SP[SimHostCoreLogicPack - the muscle tier] --> GK[GroundKinematicsModule: CarKinematicsSystem - the traversal step inside the walker's step]
  AM[AnimationMuscleModule] --> ST[StanceTransitionSystem - the posture while it runs]
  NAV[navmesh bake: JumpLinks, ClimbLinks, LadderLinks] --> P[DotRecastNavmeshProvider: the kind on the waypoint]
  GK --> EV[OffMeshTraversalStarted / Ended on the bus]
  OLD[OffMeshLinkDetectionSystem - crowd path] -. composed by NOBODY .-> EV
```
*What it shows: the step lives where the walker's step lives (the muscle, on the body's position owner); the old crowd detector (dashed) is
composed nowhere — it is not this design's producer.*

## 4. Decisions — ⭐ leans, for the user

| # | question | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| **LT-1** | one component for every crossing? | ⭐ **one `LinkTraversal` {Kind, From, To, Elapsed, Duration, TrajectoryId, ProgressAtEnd, Phase}**, one component id; the kind picks a data profile | a component per kind (`EarthworkClimb`, `LadderClimb` …) — N copies of one mechanism |
| **LT-2** | where does the crossing run? | ⭐ **inside the walker's step** (`CarKinematicsSystem`): a body on a traversal is moved by it and nothing else; it begins when his path's mark is within reach | a separate system before the walker (two writers of one transform in one phase) · the dormant crowd detector (composed nowhere, crowd-only) |
| **LT-3** | posture | ⭐ the profile's posture is held by `StanceTransitionSystem` while the component is on him; at the start his stance request is un-acknowledged, so the brain's requested stance applies after (VT-17) | the traversal writing the end stance (the body judging the threat — the user ruled it the brain's) |
| **LT-4** | ladders | ⭐ a template lists `ladders: [{ bottom, top }]`; `LadderLinks` bakes them as links with a NEW flag `Ladder`, OPEN to every man (priced slow); profile upright, no fire | a ladder as a steep ramp walkable (a man would walk up it like a stair and fire from it) · closed by default (an order would have to open every ladder) |
| **LT-5** | interruption | ⭐ only his going down ends it (he stays where he is and falls by the ground rule); a new order waits for the end | an order aborting mid-climb (left hanging on a wall) |
| **LT-6** | brain-visible events | ⭐ the walker publishes the existing `OffMeshTraversalStarted/Ended` — the dormant events get their live producer | new events (two of one) |
| **LT-7** | the old crowd detector | ⭐ leave it, file a row to unify or retire it (it serves the crowd-agent path only) | delete now (unreferenced is not unintentional — navig-2 §11 designed it) |
| **LT-8** | across nodes / replay | ⭐ the component is recorded and REPLICATED (Muscle group): the IG / map draw the crossing from its kind and progress | presentation guessing from the position alone (a climb looks like a teleporting z) |
| **LT-9** | the player | ⭐ the same traversal: Space within reach of a link's start (any family whose far end is higher, or a ladder) begins it (V-trench VT-12); walking over a trench edge begins the down one (VT-13) | a player-only climb |
| **LT-10** | lifts | ⭐ same entry and component, a `Phase` (wait / enter / ride / exit) instead of a timed path — built with stage D | a separate lift-ride mechanism |
| **LT-11** | the animals' jump | ⏳ stays the inline barrier rule for now; moves onto the Vault profile when a man vaults | moving it now (no behaviour gained, a horse rail suite at risk) |

## 4a. How a ladder is DEFINED — ⏳ LT-12, open *(user `2026-12-20`)*

> 🔒 *"We need to define first how the ladder will be defined. Is it an entity or is it a place on the building which is marked somehow on the
> terrain etc."* · where ladders are: *"usually on the outer walls of a building allowing to get to the roof, or inside a shaft instead of the
> ramps or staircases … getting out of a tunnel at the end, when the tunnel simply ends with a shaft up to the ground."*

📐 **The three ways a thing becomes walkable geometry today** (measured `2026-12-20`):

| precedent | how it is defined | how the navmesh gets it | can it change in play? |
|---|---|---|---|
| a **stair** | a row in a building TEMPLATE (`storeys[].stairs`, `TerrainBuildingExpander.cs:151`) → a ramp walkable | baked with the building | no (only the building's destruction) |
| an **earthwork** (trench, side dugout, tunnel) | a **terrain feature** placed in terrain authoring (`TerrainFeature.Ground`, a pick in Earthworks) → parts by `FeatureExpander` | baked with the terrain's overlay | no |
| a **laid bridge** | a scenario **ENTITY** (`StaticObstacle`, kind `WalkableDeck`) with its box; drawn by the entity (`DrawnByEntity`) | the static-obstacle bake (the live overlay); gone at once when it falls (`DeckTable`) | ✅ placed, removed, destroyed |

```mermaid
graph TD
  T[building template: ladders rows] --> LL[LadderLinks - ONE link builder]
  F[terrain feature: a tunnel ending in a shaft] --> T2[the shaft's generated template carries its ladder] --> LL
  E[scenario entity: a placed ladder - StaticObstacle kind Ladder] --> SO[static-obstacle bake] --> LL
  LL --> NAV[navmesh: an off-mesh link, flag Ladder]
  NAV --> TR[LinkTraversal kind Ladder - the one crossing]
```
*What it shows: however a ladder is DEFINED, it ends as one link built by one builder and crossed by one traversal — the choice below is only
about where it is authored and whether it can change in play.*

| option | a ladder is … | for | against |
|---|---|---|---|
| **A** | a row in a building TEMPLATE, like a stair: `"ladders": [{ "at": [x, y], "facing": deg, "from": storey, "to": storey or "roof" }]`, on an outer or inner wall | ⭐ a building designed with roof access; ⭐ the tunnel's shaft (the feature generates its template — the underground post's pattern); identical on every node; no entity | an existing building gets one only by editing its template |
| **B** | a scenario ENTITY — a placed ladder (`StaticObstacle` kind `Ladder`: position, heading, height) against any wall, through the static-obstacle bake | ⭐ put against ANY building in a scenario (an assault ladder), removed or knocked down in play (a pulled-up ladder); the bridge's proven path; drawn by the entity | an entity per ladder; a rebake when placed or removed |
| **C** | a terrain FEATURE (an Earthworks-style pick: point + heading) | authored with the terrain | ⛔ no gain over A for buildings and over B for scenarios — a third place for one thing |

⭐ **Lean: A and B, one link builder.** A for ladders that belong to a structure (a house's roof access, the tunnel's shaft — both
generated or authored with it); B for ladders a scenario or a soldier PUTS somewhere (and that can be removed in play). Both feed `LadderLinks`
(one builder, one flag, one traversal). ⛔ C rejected. ⚠ B's top is FOUND, not authored: the highest walkable surface (a roof, a floor through
a window) within reach above the ladder's height over its foot — so the same ladder works against any wall.

| sub-question | ⭐ lean |
|---|---|
| a link's ends | bottom: 0.6 m out from the wall's face on the floor in front; top: 0.6 m in over the roof edge (or the floor beyond a sill) — on the walkable mesh |
| a shaft | the tunnel feature's end option `"shaft"`: a vertical buried volume from the tunnel's floor up THROUGH the ground (the ground cut opens it, stage A's rule) with a template ladder on its wall from the floor to the ground beside the opening |
| looks | A: a thin piece of the building (`DrawnByEntity` none — the building draws it); B: the entity's own model (the bridge's rule) |
| who may use it | every man (LT-4); ⛔ vehicles and animals never |

## 5. Build order

| step | task | proof |
|---|---|---|
| ① | `LinkTraversal` + profiles + the step in the walker + the planner's kind from the flag + the events; the **Climb** kind (behaviors' A1–A6) | the V-trench rails (in / out / without the modifier / the requested stance / interrupted by a hit), 1 / 4 / 8 threads |
| ② | **Ladder**: the template field, `LadderLinks`, the profile | a ladder to a roof: the path takes it, he arrives upright, cannot fire on it |
| ③ | the player's Space (VT-12 / VT-13) on the same step | `front-player-trench` |
| ④ | replication / the IG draws it (LT-8) | split cluster: the climb seen on the other node |
| ⑤ | Lift (stage D) and Vault (when a man vaults) | their stages |
