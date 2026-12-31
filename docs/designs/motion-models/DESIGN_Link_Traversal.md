<!--STATUS
state: LIVE
updated: 2026-12-27 (CE-13206 A: a stuck man begins the climb from where he stands, §5 the step) · 2026-12-24 (CE-3734: a big step still begins the climb at the link, §5 the step) · 2026-12-20
build-state: READY-TO-BUILD — LT-1…LT-12 APPROVED (user 2026-12-20: "approve all leans" · "approve template ladders and placed ladders"); tasks CE-3720…CE-3726 (§5)
current-answer: §1 the concept · §2 classes · §3 the sequence · §3a modules · §4 decisions (approved; LT-7 decided UNIFY) · §4a how a ladder is defined (LT-12, approved A + B) · §5 tasks and success conditions · §5a–§5e as built (CE-3720…CE-3724)
stale-below: nothing
known-conflict: the V-trench design §9 VT-11 names the traversal `EarthworkClimb` (trench-only); this design generalises it — VT-11's behaviour is kept, its name is not
related-designs:
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h OWNS getting in and out of a vehicle through its door: the kinds EnterVehicle / ExitVehicle on this component, their timing and the door's (CE-13409)
  - ../city-life/DESIGN_Living_City_Everyday_Calls.md — §10 USES the placed ladder at runtime: a firefighter raises one to a window (CE-13374); ⚠ a ladder leads to the HIGHEST floor in its reach
  - ../city-life/DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS a ladder crossing kept in a moving hull's own coordinates (DESIGN, 2026-12-24)
  - ../naval/DESIGN_Water_And_Boats.md — a swimmer leaves the water by a climb or a ship's side LADDER (LT-4) and a landing craft's bow ramp is a link (NV-2, NV-11)
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §4, §9 VT-11…VT-17: the trench climb (low, the brain's stance at the end) — the FIRST kind built on this
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6 lift links and the ride step: a later kind (Lift) on the same entry
  - ../animals/DESIGN_Animals.md — AB-6 jump links (JumpLinks, JumpModifier): the low-wall jump; today crossed inline by the barrier rule, no traversal time
  - ../navig-2/Navigation_Design_v2_0.md — the live navigation design; its §11 points here for the traversal as built (reciprocal, CE-3724)
  - ../../../.dev/_DONE/navig-2/Navigation_Design_v2_0.md — §11 "discrete traversal": the off-mesh link kind on the waypoint, a clip per kind, Started / Ended events (the implemented intent this follows)
  - ../../blueprints/batches/NOTE_Behaviors_To_Backend_The_AI_Climb.md — behaviors' A1–A6: what the AI needs from the first kind
-->

# Link traversal — climbing, ladders, jumps, lifts: one concept

🔒 User, `2026-12-20`: *"If you need some new component for climbing, then let's please design the climbing in general, because there could be
climbing some ladders as well. So do not hurry, and let's design it first and reuse the same concept then."*

> ⭐ **`2026-12-21` (backend, CE-3741; unreal-ig's NOTE_UnrealIg_To_Backend_Climb_Out_Low):** the crossing's stance hand-off re-applies ONLY a request the brain made
> (`StanceIntent.Version > 0`). 📐 Measured on `lt-trench-climb-out`: with no request (Version 0) the un-ack wrapped to uint.Max and the stance system applied the
> DEFAULT intent (Standing) — the man climbed out low and stood up on the lip. Now he keeps the crossing's posture (crouched) until the brain asks (VT-17; CE-13040).
> Rail `LinkTraversalTests.VT17_NoStanceRequested_TheClimbDoesNotStandHimUp`.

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
| ⭐ **CE-12036** *(unreal-ig, user `2026-12-22`: "developing the whole movement in unreal and then simply tell HROT how to move the character" → "implement the HROT backend change yourself")* | the climb OUT (`Kind` Climb, up) takes **2.87 s** (`LinkTraversals.ClimbOutSeconds`) and follows the clip tuned in the IG's trench lab on HROT's V: 11 timed points (`ClimbOutT` / `ClimbOutBackM` / `ClimbOutRise`: his hips before the far end, his share of the rise) — leans back to the wall, half up at ~33 %, over the lip by half time, fully up at 70 %, a crouch at the far end; ⛔ SUPERSEDES the hand-made "rise over 70 % a quarter of the way across" for a trench climb (a boat's side up, CE-3737, keeps it) | rail `LinkTraversalTests.CE12036_TheClimbOut_FollowsTheTunedClip`; 📄 [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Trench_Climb_Out_Path.md) |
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
| **LT-5** | interruption | ⭐ only his going down ends it (he stays where he is and falls by the ground rule); a new order waits for the end — ⭐ **a LIFT (`2026-12-23`, behaviors' review ②): a new order ends a WAIT at the landing at once (`Success = 0`, he stays there, the order plans from there); once he has entered, it waits for the end.** ⭐ And inside the cabin (Enter / Ride / Exit) his hands are not free (`LinkTraversals.InTheCabin` → `HandsFree` false, review ④) | an order aborting mid-climb (left hanging on a wall) |
| **LT-6** | brain-visible events | ⭐ the walker publishes the existing `OffMeshTraversalStarted/Ended` — the dormant events get their live producer | new events (two of one) |
| **LT-7** | the old crowd detector | ⭐ leave it, file a row to unify or retire it (it serves the crowd-agent path only) | delete now (unreferenced is not unintentional — navig-2 §11 designed it) |
| | ✅ **DECIDED `2026-12-21` (user: *"decide whether to merge … or retire, prefer unified solution"*): UNIFY** — R-1070 keeps the crowd provider as a seam, so its crossing joins the ONE crossing (§5e) | | ⛔ retire: would remove the link handling of a kept seam |
| **LT-8** | across nodes / replay | ⭐ the component is recorded and REPLICATED (Muscle group): the IG / map draw the crossing from its kind and progress | presentation guessing from the position alone (a climb looks like a teleporting z) |
| **LT-9** | the player | ⭐ the same traversal: Space within reach of a link's start (any family whose far end is higher, or a ladder) begins it (V-trench VT-12); walking over a trench edge begins the down one (VT-13) | a player-only climb |
| **LT-10** | lifts | ⭐ same entry and component, a `Phase` (wait / enter / ride / exit) instead of a timed path — built with stage D | a separate lift-ride mechanism |
| **LT-11** | the animals' jump | ⏳ stays the inline barrier rule for now; moves onto the Vault profile when a man vaults | moving it now (no behaviour gained, a horse rail suite at risk) |

## 4a. How a ladder is DEFINED — LT-12 ✅ APPROVED: template ladders (A) and placed ladders (B) *(user `2026-12-20`)*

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

✅ **APPROVED (user `2026-12-20`: "Approve template ladders and placed ladders"): A and B, one link builder.** A for ladders that belong to a structure (a house's roof access, the tunnel's shaft — both
generated or authored with it); B for ladders a scenario or a soldier PUTS somewhere (and that can be removed in play). Both feed `LadderLinks`
(one builder, one flag, one traversal). ⛔ C rejected. ⚠ B's top is FOUND, not authored: the highest walkable surface (a roof, a floor through
a window) within reach above the ladder's height over its foot — so the same ladder works against any wall.

| sub-question | ⭐ lean |
|---|---|
| a link's ends | bottom: 0.6 m out from the wall's face on the floor in front; top: 0.6 m in over the roof edge (or the floor beyond a sill) — on the walkable mesh |
| a shaft | the tunnel feature's end option `"shaft"`: a vertical buried volume from the tunnel's floor up THROUGH the ground (the ground cut opens it, stage A's rule) with a template ladder on its wall from the floor to the ground beside the opening |
| looks | A: a thin piece of the building (`DrawnByEntity` none — the building draws it); B: the entity's own model (the bridge's rule) |
| who may use it | every man (LT-4); ⛔ vehicles and animals never. ⭐ HOW (measured `2026-12-20`): animals share the infantry navmesh, and the filter closes only links flagged Jump / Climb (`NavDoorways.cs:620`) — so a ladder link is CLOSED by default like them and opened by a NEW `LadderModifier`, which `NavLayerSelection.For` adds for every PERSON (a pedestrian) whatever mask his move asks for; an animal (Quadruped) and a vehicle never carry it |

## 5. Tasks and success conditions *(user `2026-12-20`: "define the tracked items … define success conditions, and only then start building")*

⭐ Every task ships machine-checked feature scenarios (R-4277) under `scenarios/demos/traversal/`; realism rows strict, timing rows outcomes (R-3130).
⚠ The trench scenarios open the climb with the man's own `NavAgentProfile.PreferredLayerMask = Infantry | ClimbModifier` — a TEST SET-UP: in
play the brain opens it per move (behaviors' CE-13040; ⛔ never a per-man default in production). Ladders need no permission (LT-4).
⭐ CE-3733 — the profile rides the MOVE: `MoveToExecutor.WriteIntent` (the one brain-side intent write) puts the man's own `PreferredLayerMask` on `NavigationIntent.LayerMask` when the move names none, because the profile lives where the scenario lives (the brain) and is not replicated — 📐 on a split cluster the SimHost planned without the climb (`lt-trench-climb-out`: FailedUnreachable at 2.5 s). The per-move mask CE-13040 will set uses the same field and wins.

| task | what | ✅ success conditions (rails — each red-proved by a compiling mutation) | 🎬 scenarios (rows) |
|---|---|---|---|
| **CE-3720** LT core + Climb | `LinkTraversal` (id 13, recorded) + profiles; the step inside the walker (begin at a mark, step, end on the mesh, resume the move); the planner's kind FROM the link's flag; the requested stance after (un-acked at the start, held low while on it); `OffMeshTraversalStarted/Ended` published; the move's own mask in every walker check (A2) | ① with the climb opened, a man on the ground 5 m off a V trench ordered to a board point is on the boards within 5 s, never standing while crossing, and ② back out the same; ③ without the permission he never leaves the ground; ④ a prone request before the move ⇒ prone at the far end, crouched ⇒ crouched; ⑤ a man shot down on the climb stays where he fell, the crossing ends; ⑥ a new order mid-climb waits for the end; ⑦ one Started and one Ended event per crossing; ⑧ `stepped-hash.py` equal at 1 / 4 / 8 threads | `lt-trench-climb-out` (F: on the ground beyond the trench ⚠ before 20 s · R: never standing while between the boards' and the ground's height) · `lt-trench-jump-in` (F: on the boards before 15 s · R: never under the boards) |
| **CE-3721** template ladders (A) | the template field `ladders: [{ at, facing, from, to }]` (`to`: a storey or `"roof"`); `LadderLinks` (ONE builder, flag `Ladder` = 8, open to every man, priced slow; never vehicles / animals); the ladder drawn as a thin piece of the building; the Ladder profile (mount ~1 s, ~0.5 m/s, dismount ~1 s; upright facing the rungs; no fire — `LinkTraversals.HandsFree` gates the shot) | ① a template with an outer ladder bakes ONE bidirectional link from the ground 0.6 m in front to the roof 0.6 m in; ② a path from the ground to the roof (a building with no stair to it) takes it; ③ the man arrives upright, faces the rungs while on it, never fires on it; ④ a vehicle / an animal never paths over it; ⑤ down the same | NEW building templates: `ladder-house` (two storeys, flat roof, outer ladder, no inner stair to the roof) and `ladder-tower` (a 6 m watch tower, ladder inside) · `lt-ladder-roof` (F: a man on the roof ⚠ before 40 s · R: never firing while on the ladder · R: upright on it) · `lt-tower-lookout` (F: on the tower's platform; R: the same) |
| **CE-3722** the tunnel's shaft | the tunnel feature's end option `"shaft"`: a vertical buried volume from the floor up THROUGH the ground (the ground cut opens it) with a template ladder from the floor to the ground beside the opening | ① the shaft's volume and the ground opening exist; ② a path from inside the tunnel to the ground beyond climbs the shaft's ladder; ③ the earth rules hold around it (sight blocked by the earth, through the opening only) | `lt-tunnel-shaft-exit` (F: a man walking the tunnel comes out on the ground beside the shaft ⚠ before 60 s · R: never above the ground inside the tunnel's line before the shaft) |
| **CE-3723** placed ladders (B) | a TKB type `Ladder` (height, model) → `StaticObstacle` kind `Ladder`, through the static-obstacle bake (the bridge's path): its top FOUND (the highest walkable surface within its height over its foot); gone at once when removed or destroyed; drawn by its entity | ① a placed ladder against `house-2f`'s wall bakes the link to its roof; ② removed in play ⇒ the link is gone at once (no path), placed again ⇒ back; ③ the same against a wall too tall for it ⇒ no link; ④ survives save / load | `lt-placed-ladder` (an entity ladder against a house; F: a man reaches the roof ⚠ · R: upright, no fire on it) · `lt-ladder-removed` (the ladder is removed at 10 s; F: a man ordered up afterwards reports the move FAILED (unreachable) · R: never on the roof) |
| **CE-3724** LT-7 | the crowd-path detector (`OffMeshLinkDetectionSystem`): unify with the walker's step or retire — a decision row (navig-2 §11 designed it) | the row decided by the user | — |
| **CE-3725** LT-8 | `LinkTraversal` replicated (Muscle group) and drawn: a note to unreal-ig / ui (the climb and ladder clips from kind + progress) | split cluster: the climb seen on the other node within a frame of its end | — |
| **CE-3726** LT-9 | the player: Space within reach of a link's start (a climb whose far end is higher, a ladder) begins it; walking over a trench edge drops in (V-trench VT-12 / VT-13; ui's CE-13063 sends Space for a man on foot) | a possessed man climbs out with Space and down a ladder | `front-player-trench` (the V-trench design's) |

### 5a. AS BUILT — CE-3720, the core and the trench climb (backend `2026-12-20`)

| | as built |
|---|---|
| `LinkTraversal` | `FDP/Toolkits/Fdp.Toolkits/Navigation/LinkTraversal.cs` — component id **13** (measured production-free on six lanes), registered in `HrotSharedComponentRegistry`; `LinkTraversals` holds the profiles (Climb, Ladder, Vault), the path `At`, the facing, `HandsFree` (LT-4's gate, used by CE-3721) |
| `TraversalKind` | + `Ladder` 5, `Vault` 6, `Lift` 7; `NavPolyFlags.Ladder` = 8 |
| the planner | `DotRecastNavmeshProvider`: an off-mesh corner whose link carries `NavPolyFlags.Climb` is marked `Climb` (`IsClimbLink`), every other link `Jump` as before — ⛔ SUPERSEDED by CE-3721: `LinkKindOf` (§5b) |
| the step (LT-2) | `CarKinematicsSystem`: a man in the fight whose path's `Climb` / `Ladder` mark is within 0.6 m — ⭐ **CE-3734 `2026-12-24`: or within what THIS step can carry him (top speed × dt), the crossing then begun AT the mark at his own level** (📐 the split cluster's SimHost steps at ~5 Hz with 1 s hitches: the step that took the order moved him 2.5 m past the mark and the next walked him up the V's 45° side STANDING for ~3 s — `lt-trench-climb-out` R1; at 60 Hz a step is ~0.03 m: the editor is unchanged; a lift waits for its car, never extended) — ⭐⭐ **CE-13206 (A) `2026-12-27` (behaviors, user-approved): or a man STUCK short of it — no progress for `StuckBeginSeconds` (0.5 s, the watchdog's own `FrustrationTicks.SlowSeconds`) with a mark still ahead, at his level, within `StuckReachM` (1 m) — the crossing then begun from where he stands** (📐 `front-trench-exit`, a walker probe: three men in their bays held the climb-out move with the mark 0.63–0.78 m ahead and the walker never covered the last 0.1–0.2 m — no climb, the watchdog failed the move "blocked" again and again; with it, row (4) *it leaves together* passes) — ADDS the crossing with its value (the batch's command buffer) and waits that tick; a man carrying one is moved by `StepClimb` alone (the profile's path, facing; ends ON the far end; the same trajectory's progress jumps to the link's far end); `OffMeshTraversalStarted` / `Ended` published (LT-6; `Ended.Success` = the former padding byte). ⛔ A man DOWN never begins one (📐 found by the rail: a dead man at the mark began a new climb every tick) |
| posture (LT-3) | the first step sets `StanceStatus.CurrentStance` to the profile's posture and UN-ACKS his request; `StanceTransitionSystem` skips a man carrying a crossing ⇒ his requested stance applies after |
| A2 | the walker's three navmesh checks use the move's own mask (`NavigationIntent.LayerMask`, `MoveMask`) |
| rails | `LinkTraversalTests` ×6 (in / out low and in time with one Started and one Ended · no permission ⇒ never leaves the ground · the request un-acked · shot down ⇒ stays, `Success = 0` · a new order waits) + `Phase3SystemTests.CE3720_StanceHoldsWhileCrossing_AndTheRequestAppliesAfter`; red-proved by 7 compiling mutations (begin, posture, un-ack, down check, new order, the planner's mark, the stance hold). ③ is the planner filter's (CE-13037's own red-proof). ⑧ `stepped-hash.py --threads 1,4,8 --chunk 120` on `lt-trench-climb-out` (12 s, past the climb): STATE EQUAL |
| scenarios | `scenarios/demos/traversal/lt-trench-climb-out` ✅ (on the ground at 6 s), `lt-trench-jump-in` ✅ (on the boards at 4.75 s) — the climb opened by the man's authored `NavAgentProfile` (a test set-up; ⭐ `NavAgentProfile` registered in `HrotSharedComponentRegistry` for it — nothing produces it in production) |

⭐ **CE-3914 (backend `2026-12-28`) — a start ON a link's foot keeps the mark.** 📌 behaviors' note (front-trench-exit, CE-13206 B): two men whose bay
sat level with a climb link got a plain Walk step up the wall. 📐 The bake was right (the step is the off-mesh Climb link); the mark was lost in ASSEMBLY:
① Detour's straight path merges a link point that coincides with the start and keeps only START ⇒ `DotRecastNavmeshProvider` now marks the start with the
corridor's first link when Detour did not emit the link point itself; ② `RoutePlanner.AppendNavmesh` dropped the mark of a point merged (< 10 cm) into the
last one ⇒ the mark now carries onto the merged point (a Walk point never clears one). Rail `TrenchClimbMarkTests.CE3914_*` (red with ① off).

### 5b. AS BUILT — CE-3721, template ladders (backend `2026-12-20`)

| | as built |
|---|---|
| the template | `ladders: [{ at, facing, from, to }]` read by `TerrainBuildingExpander` into `TerrainBuilding.Ladders` (`TerrainLadder(Bottom, Top)`): the foot `StandOffM` (0.6 m) out along −facing at storey `from`'s floor, the top 0.6 m in at storey `to`'s (`"roof"` = the roof); a bad storey range is a named load error |
| the bake | `LadderLinks.For` (ONE builder, user ids from 2 000 000) → one bidirectional off-mesh link per ladder, flag `Ladder`; `RecastNavmeshFactory` adds them beside `JumpLinks` |
| the permission | `NavLayerSelection.LadderModifier` (1u≪20) — every Pedestrian on the infantry mesh gets it in `For` (LT-12: every man may take a ladder; an explicit vehicle-layer order on a person stays as it is); `LinkFlagsOf` maps a mask to its link flags; `NavDoorways` closes `Ladder` with `Jump` / `Climb` for a mask without it; the provider builds one filter per COMBINATION of link flags (`WithLinks`, `_byLinks`) |
| the planner's mark | `LinkKindOf`: a link's flags → `Climb` / `Ladder` / `Jump` (replaces `IsClimbLink`) |
| no fire (LT-4) | `WeaponSystems.CanFire`: a CARRIED weapon of a man on a crossing that is not hands-free holds `WeaponHold.HandsBusy` (5) |
| ⭐ the watchdog | 📌 **found by `lt-ladder-roof`, missed by every rail:** the move watchdog (`NavigationExecutionSystem`, CE-2304's "4 s without 0.25 m of path progress") failed the move Blocked mid-ladder (12 s on a 6 m ladder); the walker carried him to the roof anyway, and his brain — Idle where the move failed — walked him back DOWN 20 s later. ⭐ A man carrying a crossing is exempt (`OnACrossing`), as a man holding at a door already was. Rail: `S8_FrustrationWatchdogTests.CE2304_…` third case |
| templates | `assets/buildings/ladder-house` (8 × 6 m, two storeys, flat roof at 6 m, the ladder on the east wall, no stair to the roof) · `ladder-tower` (a 3 × 3 m platform 6 m up on open legs, a railing with a gap where the ladder arrives; its railing storey 2.5 m — CE-3700's headroom rule over every shipped template) |
| rails | `LadderTests` ×4 (① one link from the foot to the top · ②④ a person's path takes it, an animal's / a vehicle's never · ③⑤ upright facing the rungs, hands busy, up AND down, and he stays on the roof and walks on to its middle) · `PersonCarrierTests.CE3721_AManOnALadder_CannotFire_HisHandsAreBusy` · the watchdog case above; red-proved by 7 compiling mutations (rows not read, links not closed, no permission given, crouched posture, hands gate dropped, ladders marked Jump, the watchdog exemption). ⑧ `stepped-hash.py --threads 1,4,8 --chunk 240` on `lt-ladder-roof` (24 s, past the climb): STATE EQUAL |
| scenarios | `scenarios/demos/traversal/lt-ladder-roof`, `lt-tower-lookout` — F: on the roof / platform within 1 m before 40 s and above 7.5 m at the end · R: upright on the rungs' line · R: never below the ground. ⚠ The "never fires on the ladder" row is the rail's (no enemy in these scenarios to fire at) |
| ⚠ deviation | the ladder is **not drawn yet** (§5's "a thin piece of the building") — a solid would join the navmesh bake at the very link it serves; moved to **CE-3725** with the IG note, where the renderers are |

### 5c. AS BUILT — CE-3722, the tunnel's ladder shaft (backend `2026-12-20`)

| | as built |
|---|---|
| the option | the tunnel template's end suffix `-shaft` (= `-shaft-b`, the last point) / `-shaft-a` (the first), after an `-open-*` suffix for the other end: `tunnel-infantry-shaft`, `tunnel-infantry-open-a-shaft`. Refused by name: a shaft on a VEHICLE tunnel; one end both open and a shaft |
| the shaft | `UndergroundFeatures.Shaft`: ONE more corridor box (`Corridor`, the tunnel's own builder) at that end, 1.5 m clear (`ShaftClear`), no wall toward the tunnel (whose end there has none either), its floor the tunnel's, its ceiling the HIGHEST ground under it and at the ladder's top ⇒ its buried volume reaches the ground and the ground there is no floor (stage A's rule, the volume test includes its ceiling): the hole is open to the sky. Its earth-cover rule waived by a mouth over it |
| the ladder | a template `ladders` row (§5b) on the shaft's far wall, the climber facing it: the foot 0.6 m in on the shaft's floor, the top 0.6 m out on the ground beyond ⇒ `LadderLinks` bakes it like any template ladder. ⚠ On a slope the top is the highest of the ground there |
| the editor's name | `TerrainBirth`: every `tunnel-infantry*` / `tunnel-vehicle*` template by PREFIX (the `-open*` names were listed one by one) |
| rails | `TunnelTests.CE3722_*` ×3: ① ③ the shaft's volume reaches the ground, air in it and earth beside it, no wall into it, its far wall, ONE ladder at the asked points, a line up the shaft sees the sky and one up from the tunnel the earth · ② a person's path out of a closed tunnel climbs the ladder; without the permission no way out · the two refusals |
| gates | red-proved by 4 compiling mutations (the shaft not added · 1 m short of the ground · the tunnel walled into it · no ladder); the Terrain suite 859 / 0; the picker's catalogue / name rails 21 / 0 (including CE-3721's two templates); `ug-tunnel-under-river` PASS |
| scenario | `lt-tunnel-shaft-exit` ✅ (out on the ground at 30 s) — a man inside a closed tunnel ordered onto the ground beyond its shaft. 📌 Its first draft (an entry PIT) let him walk out over the pit's 45° bank and along the surface — the R1 row caught it; the shaft is now the only way out |

### 5d. AS BUILT — CE-3723, placed ladders (backend `2026-12-20`)

```mermaid
graph TD
  E[a Ladder entity: TKB 8827, StaticObstacle kind Ladder] -->|CollectPrisms, a bake starts| L[TerrainPlacedLadder: at the wall, yaw, reach, entity]
  L -->|BakeObstacles ... ladders; LadderDirt marks its tiles| W[TerrainWorld.PlacedLadders]
  W --> LL[LadderLinks.For + TryPlaced: the top FOUND]
  T[TerrainBuilding.Ladders - templates, shafts] --> LL
  LL --> NAV[navmesh link, flag Ladder]
  W -->|PlacedLadderGone: its entity gone?| CK[CarKinematicsSystem.TryBeginClimb]
```
*What it shows: a placed ladder reaches the ONE link builder through the obstacle bake (the bridge's path), and the walker reads the same committed list to refuse a ladder already taken away.*

| | as built |
|---|---|
| the type | `ObstacleKind.Ladder` = 2; TKB `Ladder` (`TkbEntityTypes.Obstacle_Ladder` = **8827**, measured free on every branch; DIS `5.1.0.5.201`): Length 0.5, Width 0.6, **Height = its reach, 7 m**, timber, 100 hp (destructible by the obstacle blast law) — ⚠ design values. No movement collider (`ObstacleTkbTranslator`: only a SOLID obstacle gets one); never a road blocker (`RoadBlockage`: only a SOLID one) |
| the entity | on the WALL LINE at the ladder's foot; its heading the way the climber faces (toward the wall) |
| the bake | `StaticObstacleBakeSystem.CollectPrisms` gathers it into a `TerrainPlacedLadder` list (never a prism) → `TerrainResidency.BakeObstacles(…, ladders)` → `TerrainObstacles.With(…, ladders)` sets `TerrainWorld.PlacedLadders`; `LadderDirt` marks ±1.6 m round each ladder added / moved / gone, so the incremental bake rebuilds the tiles that hold its link |
| the top FOUND | `LadderLinks.TryPlaced`: the foot 0.6 m out on the surface there; the top 0.6 m beyond the wall on the highest surface within the reach (`SurfaceZ` with the reach as the hint), at least 1 m over the foot (`MinRiseM`), and stepped onto OVER the wall or through an opening (`StepOverM` 1.2 m: nothing in the way at that height). 📐 Found by the rail: without the over-the-wall test a 3 m ladder on a blank wall linked to the first floor BEHIND it |
| taken away | destroyed (Health 0 ⇒ the obstacle-removal path) or deleted ⇒ the next bake has no link; until it commits, `CarKinematicsSystem.PlacedLadderGone` (the committed list + the entity table) stops anyone STARTING up it — the move waits at the foot, the watchdog re-plans on the rebaked world. ⚠ A man already ON it finishes his climb (no fall) |
| rails | `LadderTests.CE3723_*` (the link and its found top; a short ladder reaches nothing; no ladder, no way up · a ladder taken away is not climbed, a standing one is) · `StaticObstacleBakeTests.CE3723_APlacedLadder_IsBakedIncrementally_AndClimbable_UntilItIsGone` · the catalogue snapshot (8827) |
| gates | Traffic 101 / 0; red-proved by 6 compiling mutations (placed ladders not read · the reach not checked · the over-the-wall test dropped · `LadderDirt` left out · the walker not asking · the bake not gathering); the Toolkits movement / navigation / terrain / behaviour / combat suites under the parallel checks 3248 / 3250 (the two reds: `PersonHandsTests.CE3248_AThrow` = CE-3485, pre-existing; `PathfindingSolverSystemTests.CE11076` a time budget, green alone); SimHost obstacle / bridge / embark / overlay 117 / 0; catalogue + picker 77 / 0; `bl-assault-crossing`, `bl-placed-bridge`, `bl-blow-the-bridge`, the ladder and shaft scenarios PASS |
| scenarios | `lt-placed-ladder` ✅ (on the roof at 21 s) · `lt-ladder-removed` ✅ (Order.Move from 34 m; the ladder destroyed at 10 s on his way: the move ends, never on the roof, never climbs) — red-proved: without the destroy he climbs at 23 s and is on the roof at 32 s. 📌 Its first draft ordered `MoveToLocation` (the blueprint MoveTo node's deliberately 2-D contract, `CgfNodes.cs:85`): he walked to the ground under the roof and every row passed vacuously — the red-proof caught it |
| ui | ✅ **AS BUILT `2026-12-22` (ui, CE-3723 ui half; [NOTE](../../blueprints/batches/NOTE_Backend_To_Ui_Placed_Ladders.md))** — ① **the picker:** a side-less *Ladder* entry in the map-graphics group (`PlacementToolRegistry.Graphics`, the point tool, glyph `graphic/ladder`). **The wall snap:** at the point commit every host passes (`ScenarioSpawnAdapter.ArmPlacement` → `LadderBirth.BornAt`) the ladder moves to the closest point of the nearest house wall within 3 m (`TerrainSnap`'s wall index: template footprints and building prisms) and turns to face the wall from the side the click was on (on the line itself: from outside — footprints are counter-clockwise, the interior is left of a wall's direction); a click near no wall leaves it where it was. ⭐ **CE-6565 `2026-12-22`:** the cursor's ghost now snaps LIVE by the same rule (`LadderBirth.Ghost`, given to the point gizmo by `ArmPlacement` for the ladder type only), says *"snapped: a house wall · Ctrl: free"*, and Ctrl (held, or Ctrl+click) leaves the ladder free at the cursor (rails `PlacedLadderRail.CE6565_*`). ⛔ SUPERSEDED: *"applied at the click, not shown on the ghost"*. ② **the drawing:** family `PlacedLadder` (class `PlacedLadder` = `5.1.*.5.201`, a row added to `EntityClassTable`): two rails and 24 rungs standing against the wall (`LadderKits`), as tall as the FOUND top + 0.9 m over the edge — read from `LadderLinks.TryPlaced`, the link builder's own rule, once per pose / reach / terrain change (a per-entity cache: 0 B steady, `LadderKits.FitOf`); a ladder that finds NO top is drawn its full reach tall in a warning red, so the author sees why nobody climbs it. ⚠ **DEVIATION:** drawn upright against the wall face (0.2 m out), not leaning from the 0.6 m foot (a kit's fractions cannot lean with a height that varies). 2-D: a ladder icon (two rails, four rungs, long axis = the way the climber faces; `EntityClassShapeLibrary.PlacedLadder`). ⛔ CE-3725's TEMPLATE ladders (a house's own `ladders:` rows) are not drawn by this — backend's row stays the anchor. | `PlacedLadderRail` (the snap and its facing — red-proved by a heading turned round —, the command, the picker entry / glyph / family / map icon, the drawn height against `house-2f`'s roof, the real frame under `xvfb-run -a`) |
| ui | ✅ **AS BUILT `2026-12-23` (ui, CE-6596 — found walking tutorial T9)** — the snap reads the **LIVE** terrain (`LadderBirth.WallsOf`: the presentation world's `TerrainWorld`, the base merged with the scenario's own houses; the base only when none is resident) — ⛔ before, `TerrainContext.Base` alone, so a ladder found no wall on a house PLACED in the editor (the tutorial's and `lt-placed-ladder`'s case). And a snapped ladder is born **on the ground** (`SpawnHeight.OnGround`): the 3-D click that finds the wall often hits the roof, whose level it carried — 📐 measured live: the ladder stood ON the roof at z 8. And a pick **above the ground** (> 1.5 m over the bare ground: the roof, an upper floor) stands the ladder **outside** the wall it found (`LadderBirth.FromAbove`) — the roof hit lies inside the footprint, and the side rule ("from the side the click was on") then put it INSIDE the house (measured); the ghost takes the same 3-D point, so it shows the click's result. Rail `PlacedLadderRail.CE6596_*` |

### 5e. AS BUILT — CE-3724, the crowd path on the one crossing (backend `2026-12-21`)

```mermaid
sequenceDiagram
  participant D as OffMeshLinkDetectionSystem
  participant L as LinkTraversals
  participant C as IDtCrowdProvider
  participant B as NavigationIntentBridgeSystem.JoinCrowd
  Note over D: a crowd agent within StartReachM of a climb / ladder link
  D->>L: IsMansCrossing(kind), Begin(kind, here, far end)
  D->>C: UnregisterAgent, remove CrowdAgent, phase AwaitingTraversal, Started
  loop every tick (phase AwaitingTraversal + LinkTraversal)
    D->>L: Advance(ref crossing, dt) - the walker's own step
  end
  D->>B: at the far end - remove the crossing, Ended(success), phase Following, rejoin
  B->>C: RegisterAgent at the far end, SetAgentTarget(destination)
```
*What it shows: the crowd path and the walker now share the begin test, the step and the profile; the only crowd-specific parts are letting go of the agent and taking it back.*

| | as built |
|---|---|
| the decision | LT-7 ⇒ **UNIFY** (user `2026-12-21`). 📐 Measured first: the crowd path is composed by no production host today (`SimHostCoreLogicPack.cs:138` builds the bridge without a crowd ⇒ `JoinCrowd` returns at once; its host was the Stride editor, retired), but R-1070 KEEPS the crowd provider as a general seam ⇒ its crossing must be the real one. ⚠ And the old detector's resume was an EMPTY handler (`HandleMontageEndedEvents`): a crowd agent reaching any link froze for good |
| shared now | `LinkTraversals.IsMansCrossing` (climb, ladder — a Jump is the animals') · `LinkTraversals.Advance` (one tick: time, position, facing; `CarKinematicsSystem.StepClimb` uses it) · `NavigationIntentBridgeSystem.JoinCrowd(crowd, repo, entity, intent)` (the bridge's join, now static: the crowd agent rejoins at the far end the same way it joined) |
| the detector | begins at `StartReachM` (the walker's 0.6 m), not 3 m ahead; only a man's crossing; steps every crowd crossing (phase `AwaitingTraversal` + a `LinkTraversal` — the walker never sets that phase); a man down on it stays where he is, `Ended.Success = 0` (LT-5) |
| rails | `OffMeshLinkDetectionSystemTests` rewritten ×7 (no link · short of it · begins and the crowd lets go · stepped by the walker's rule to the far end and rejoins · a Jump is not a man's · a man down · two at once) · `S4_OffMeshJumpAcrossTests` on a ladder; red-proved by 5 compiling mutations |
| gates | the Toolkits movement / navigation / terrain suites under the parallel checks 1760 / 0; `lt-trench-climb-out`, `lt-ladder-roof`, `lt-placed-ladder` PASS (the walker's step now `Advance`) |
| ⛔ superseded | the pause 3 m before ANY non-walk waypoint and the montage wait (DD-Tests-Nav §4.1's rows) |

### 5f. AS BUILT — CE-3725, the crossing on the wire and the data to draw it (backend `2026-12-21`)

```mermaid
sequenceDiagram
  participant M as Muscle node (moves the body)
  participant E as EntityLinkTraversalEgressTranslator
  participant W as DDS EntityLinkTraversal (271)
  participant I as EntityLinkTraversalIngressTranslator
  participant O as every other node, the IG
  M->>E: LinkTraversal added (CarKinematicsSystem)
  E->>W: Active 1, kind, from, to, Start = now - Elapsed, Duration (ONCE)
  W->>I: (a late joiner too - TransientLocal)
  I->>O: LinkTraversal set, Elapsed = now - Start
  M->>E: LinkTraversal removed
  E->>W: Active 0 (ONCE)
  W->>I: 
  I->>O: LinkTraversal removed
```
*What it shows: two samples per crossing, never one per tick — every reader derives the time on it from the start, the walker's own path rule gives the pose.*

| | as built |
|---|---|
| the wire | `dtLinkTraversal` = **271** (measured free on every branch); DDS `EntityLinkTraversal` (Reliable, TransientLocal, KeepLast 1, keyed by entity): `Active`, `Kind`, `From`, `To`, `Start`, `Duration`; the Muscle group owns `LinkTraversal` (`HrotOwnershipGroups`), `NedOwnershipGroupBinding` maps it; both translators in the shared pack |
| the sender | publishes the START and the END only (a reused list of the men on a crossing — no allocation in the steady state); the same crossing a tick later is the same sample (`SameCrossing`) |
| the receiver | `Active` 1 ⇒ the component set (`Elapsed` = now − `Start`, within `Duration`); `Active` 0 ⇒ removed; the recorded owner never takes its own sample back |
| drawing data | ⭐ a building's ladders are in `BuildingRecord.Ladders` (`LadderRecord`: at the wall, `TopZ`, `Facing`) and in the IG export (`BuildingPanelDump`: `"ladders"`) — the ONE record a client builds the house from; a placed ladder's top from `LadderLinks.TryPlaced`. The drawing itself: [NOTE_Backend_To_UnrealIg_Ui_Climbs_And_Ladders_To_Draw](../../blueprints/batches/NOTE_Backend_To_UnrealIg_Ui_Climbs_And_Ladders_To_Draw.md) |
| rails | `EntityLinkTraversalTranslatorTests` ×3 (the ordinal; a late joiner gets the crossing at its time on it, its end removes it, the owner keeps its own; the sender writes the start once and the end once) — red-proved by 5 compiling mutations · `BuildingPanelDumpTests.CE3725_*` (record + export; red-proved) |
| ⭐ found by the cluster tier | 📐 two cluster-only defects, both fixed in this item: ① **CE-3728** — every `--mode all` cluster failed at boot (CE-3719's carry, a post-simulation system in the shared Interactions capability, on a CGF node with no post-simulation tier); ② **CE-3729** — the solver's path reply dropped each waypoint's crossing kind, so on a split cluster a man walked to a ladder's (or trench edge's) foot and never climbed. ⚠ Neither was visible to the editor tier or the in-process rails |
| ⏳ cluster acceptance OPEN | 📐 `lt-ladder-roof` in the cluster tier now boots (CE-3728) and a trench climb crosses (CE-3729: `lt-trench-climb-out` PASS in the cluster tier), but the ladder is never on the man's route: **CE-3731** — his `Order.Move` reaches the muscle as a 2-D point (z 2.0, on the surface), so he walks in at the door. R3 below stays the acceptance; it waits on CE-3731 |
| cluster acceptance | `lt-ladder-roof` / `lt-tower-lookout` row **R3** — *he is SEEN on the ladder* (`LinkTraversal.Kind == Ladder` on the node the verifier reads): in the cluster tier (`TIER=cluster`) that node is not the one moving him ⇒ the row passes only when the crossing crossed the wire |

⛔ HISTORY — the first build order (before the tasks): ① core + Climb · ② Ladder · ③ the player's Space · ④ replication · ⑤ Lift and Vault — folded into the table above.
### 5g. AS BUILT — CE-3726 / CE-13062, the player's climb (backend `2026-12-22`)

| | |
|---|---|
| ⭐ UP = Space (VT-12) | an OPERATOR's man on foot holding UP (`ManualDrive.Vertical` > 0.5, ui's Space — CE-13063) asks **`ClimbReach.TryFindUp`** (ui's — the hint's rule, never a second one) and begins the ONE climb (`LinkTraversals.Begin`, Climb) from where he stands to the link's far end; `StepClimb` carries him (low, VT-17) and hands him back to his operator at the top (no trajectory). `CarKinematicsSystem.TryBeginOperatorClimb`, in the manual walker before `ManualMotion.Person`; the climb links built in the serial pre-pass |
| proof | rail `LinkTraversalTests.CE13062_TheOperatorsMan_HoldsSpaceAtALink_AndClimbsOut` (Space at a link facing it ⇒ out; no Space / facing along ⇒ stays; red-proved) · scenario **`front-player-trench`** PASS (out at 6.25 s, never upright on the lip) — the grammar's `body` step gained `climb: true/false` (the frame's `Vertical`) |
| 📐 finding → ui | the links stand every 2.5 m and `ClimbReach.ReachM` is 1 m ⇒ 0.5 m of every 2.5 m has none in reach (no hint, no climb): [NOTE](../../blueprints/batches/NOTE_Backend_To_Ui_Player_Climb_Built.md), lean `ReachM` ≥ 1.3 |
| ⭐ DOWN = walking (VT-13) | his step goes TOWARD a downward climb link in reach ⇒ he goes down it by the one climb, no key: **`ClimbReach.TryFindDown`** (added beside ui's `TryFindUp` — the mirror, the same constants and links: one rule; cross-lane, named), checked on the step before the mesh rule (the link's foot is the lip, the mesh's edge). Rail `CE13062_TheOperatorsMan_WalksOverTheLip_AndDropsIn` (toward ⇒ on the boards; along ⇒ stays; red-proved); `front-player-trench` F2 (down at 17.5 s) |
| 📐 a trap, measured | `scripts/scenario-regression.sh` with `NO_BUILD=1` runs the HOST as last built — building the `Hrot.Editor` library does not refresh it; the first walk-in run tested the old walker and failed |
| ⭐ ui `2026-12-22` — the finding FIXED (CE-6570) | the reach is read in the LINK's frame: `AlongReachM` = `ClimbLinks.SpacingM`/2 + 0.1 (1.35 m) along the trench, `ReachM` (1 m) back from the foot, 0.6 m past it, facing / walking the way the link crosses (± 60°). ⛔ SUPERSEDES the 1 m circle and "toward the far end". No dead zone on the boards or at the lip; walking ALONG the lip no longer takes him down (the old facing test did, 0.6 … 1 m short of a link). Rail `FightingPositionTests.CE6570_…` (red-proved) · [NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Climb_Reach_Widened.md) |
| ⭐ ui — the map draws him LOW | `EntityBodyLayer3D.DrawnStanceOf`: a muscle settled in Crouched while the order says Standing is drawn crouched (from the replicated `StanceStatus`). ⚠ `LogicalStance` (hit boxes, eye, fire) still reads the order — backend's |

