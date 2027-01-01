<!--STATUS
state: LIVE
updated: 2026-10-28 (C-3′ / R-4096 — a station never takes a unit or a seat another live station holds; same side shares a vehicle in free seats) · 2026-10-21 (§8p CE-1201 — an optional over-the-shoulder view; leans OS-1…OS-6 taken overnight) · 2026-10-21 (§8o CE-1200 — first person in a vehicle draws it, from a crew eye; BUILT) · 2026-10-20 (§8n CE-1210 designed, leans with the user; §8m CE-1207 + CE-1205 BUILT — as-built §8m.5; §8l CE-1204 BUILT — as-built §8l.5)
build-state: BUILDING — S1 built 2026-10-11 (§9); S2 built — attack (CE-3170, §10) and menu orders (CE-3169, §11); S3 built (CE-3171, §8a design, §12 as-built); S4 built (§8b/§8c design, §13 as-built); S5 built (§8d design, §13.3 as-built, (V) screenshot §13.3); S6 operator weapons BUILT (§8e design, §13.7 as-built); S7 the pilot station BUILT (§8f); S8 SIGHT / LOCK and the part-box crosshair BUILT 2026-10-16 (§8g); S9 the FPS use key BUILDING — engine half (§8h.7, backend), the brain half (§8h.8+, behaviors) and the station (§8h.9, ui) built 2026-10-16
current-answer: ⭐ §8h.10 (CE-11041 — the drive hand-over for every station, remote seats included; BUILT 2026-11-23, as-built at the end of §8h.10, R-11019) · §8r (CE-4143 — a fast gun on a turret fires where you look, the L switch; APPROVED 2026-10-31, BUILT — as-built at the end of §8r) · §8q (R-4096 / C-3′ — a player never takes another live player's unit or seat; BUILT) · §8l (a person's switchable mouse look — CE-1204, leans for the user) · §2 decisions · §2.3 messaging (FDP events; the networkless editor) · §3 classes · §4 sequences · §5 modules · §6 manual motion · §7 slices · §9 as-built (S1) · §10 as-built (S2 attack) · §11 as-built (S2 menu orders) · §8a + §12 (S3 RTS tool) · §8b + §13 (S4 possession, manual drive) · §8d + §13.3 (S5 FPS station) · §13.4 (M-5 navmesh check) · §13.5 (the operator's stance, the RTS tool live, first-person input) · §13.6 (the menu's keys on the map, the RTS right button) · §8e + §13.7 (the operator's weapons: click = one shot, weapon/ammo keys, HUD) · §8f (the pilot station) · §8g (SIGHT or LOCK; the crosshair on the body parts — CE-1126 / CE-1127) · §8j (zoom, lean, wheel, team switch, hit feedback — §8j.5 as built) · §8k (spread ring, compass and friends, the map key, binoculars, when he falls — approved, R-1010) · §8h (the FPS use key — CE-1144; as built: §8h.7 the engine half, §8h.8+ the brain half (behaviors), §8h.9 the station)
stale-below: nothing
known-rot: ⛔ 2026-11-28 (devices S1d-3, D-75 — the user dropped CE-1219) — §8k B-1 and its §8k.5 row are SUPERSEDED: the B hold, the frame's Binoculars byte, the 10° branch and the eyepiece overlay are GONE; the trainee's binoculars are a DEVICE (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 S1d-3 AS BUILT), B cycles the view's source, LMB-designate moved to the middle button through a device; LetGoOfManual still puts the held binoculars away and CE-1224 (leaders) stands. · ⛔ 2026-10-20 (live, user) — §8k.5 the map key: M in first person flashes the map and returns to 3-D (CE-2316, candidates there); and M should switch 2-D ↔ 3-D from the plain map too. · ⭐ CE-2143 (2026-10-12) — the SENDER-side mapping in §3.1 / §10 / §11 / §12 (Move → MoveToLocation, Engage/Attack → CombatPosture, Stop → Idle; the fixed Move Here · Engage · Stop menu ids 1-3) is SUPERSEDED by docs/DESIGN_Orders_Params_Entity_Classes.md §9: EntityOrders sends ORDERS (Order.<name>), the menu lists the orders the unit's class fulfils (ids 400+), RTS gestures come from [Order(Gesture)], HTTP kind = any order; the unit resolves its own behaviour (PersonMove / InfantrySquadMove …). The one-service shape, picks, possession and the rest here stand. · the station side of §3.2, §4.3, §5 and the §7 S5 row (PossessionController + PossessionTool + PossessionHudLayer) is SUPERSEDED by §8d / §13.3 — one PossessionStation layer plus FpsCameraDriver; the camera's own input pass is the exclusive focus · §3.1 and §10 map an order to a soldier behaviour inside EntityOrders (the SENDER) — OVERRULED 2026-10-12 by R-273 (behaviors): the receiver picks; how is AQ90 A1–A6, awaiting the user
known-conflict: docs/UX/UX_Feature_Entity_Commanding.md §1 maps Engage → FireAtTarget; this design maps it to the attack order (CombatPosture with a designated target, C-5). That doc's §1 is marked accordingly.
related-designs:
  - DESIGN_Capability_Components.md — keeps `PossessedBy` as CONTROL and makes the station's BODY one helper over its mode (`StationBody.Of`, CC-10 … CC-13)
  - designs/devices/DESIGN_Simulated_Devices.md — SIMULATED DEVICES: a trainee's equipment as entities (carried in this station / scope / view), a generic I/O model with adapters, the logic as a behaviour on the brain with its state in [UnitMemory], its HUD drawn by one view-HUD mechanism (§3v, §3w)
  - docs/designs/llm-commander/DESIGN_LLM_Commander.md — a PRELIMINARY idea: a local LLM as a side's commander, built on the AI-player seam (C-9 / C-10 / C-11) over a commander bridge
  - docs/blueprints/Architect_Question_114_Seats_On_One_Node.md — OWNS the proposed amendment of C-8 (a station = node + seat, `StationId`; several players on one editor, R-11010) — awaiting the user
  - designs/air-attack/DESIGN_Air_Combat.md — air combat: the fighter HUD and possessing an F-16 / MiG (§4d); mode 8 is AI only
  - UX/DESIGN_Editing_UX.md — §1.8 / E15: lying weapons and stones as authored start state (PK-1 / PK-2 are the runtime half)
  - docs/UX/DESIGN_Input_And_Commands.md — MenuShortcuts and the FPS keys move into the one keymap (map scope, the Embodied hat scope)
  - docs/UX/DESIGN_Seats_And_Hats.md — RTS command, menu orders and possession become HATS (one at a time, one camera owner) inside a SEAT that bounds them (side scope; a Player gets no RTS / Add Entity — CE-4279)
  - docs/UX/DESIGN_Mission_Plan_Editor.md — an immediate map order says it replaces the plan; "Add to the plan" appends instead (Q7)
  - docs/DESIGN_Player_Join.md — J-4/J-6 give §8q the player FACTION it lacks (the side chosen at join) and the ReservedFor StationClaims honours
  - docs/DESIGN_Unit_Camera.md — OWNS the camera continuum (CE-1293): §8p's fixed shoulder / chase offsets become points on one zoom, the shoulder view as the person's default, driver and gunner cameras, Follow on any unit
  - docs/DESIGN_Building_Interiors.md — OWNS the door verbs and DoorActionExecutor that §8h's use key starts (§3j)
  - docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS PersonBody / VehicleBody, the parts a round meets; §8g's crosshair meets the same parts through one function (BodyPartRay)
  - docs/DESIGN_Visual_Effects.md — §10 OWNS the impacts (entry, exit, stop; wall marks) asked in the same exchange as §8g
  - docs/designs/audio/DESIGN_FPS_Audio.md — sound exists only while PossessionStation holds a unit; the ear is the FPS camera (AU-3)
  - docs/blueprints/Architect_Question_91_Player_Nodes.md — §4-F: PossessionSystem also releases a unit when its station's node DEPARTS (today only Esc or death).
  - docs/designs/weapons/DESIGN_Weapon_Systems.md — OWNS the gunner seat a player may later possess to fire a host's station weapon (R-2016); its W-H is amended by §8n MS-2 (R-1018)
  - docs/designs/air-attack/DESIGN_Air_Operations.md — OWNS the simple pilot models that answer M-4 (mouse-aim plane, helicopter hover hold) and ControlScheme.FixedWing (R-2015)
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — makes manual drive per locomotion class (a Vertical axis, a control scheme per class at the station) so every motion model is possessable (MD-D)
  - docs/DESIGN_Orders_Params_Entity_Classes.md — D4 (CE-2143): EntityOrders / HTTP / menu / RTS become generic over the params-DTO registry
  - docs/blueprints/Architect_Question_90_Unit_Orders_Carry_Capacity.md — OWNS R-273 (behaviors): EntityOrders must publish order kinds, not behaviour names (A1); §3.1/§10 sender-side mapping is overruled
  - docs/UX/UX_Feature_Entity_Commanding.md — OWNS the right-click order vocabulary, the args channel, TKB command sets and ClearsPriorIntent/IntentClearRegistry (§2.5b-d); S1-S2 here build its §2.5b-d and §2.6 and bind its three ids
  - docs/blueprints/Architect_Question_83_Doctrine_And_Order_Origin.md — OWNS the origin rank (Operator > Superior > SOP) and "no SOP = brain-dead"; possession is an origin, never an autonomy switch
  - docs/DESIGN_Decision_Layer.md §4 — OWNS task / SOP / reaction and the paused task (R-199, R-203) that possession pauses and resumes
  - docs/DESIGN_Entity_Interactions.md — OWNS the one interaction topic (R-221); possession adds three union cases
  - docs/designs/tactical-intent/DESIGN.md — OWNS the intent pipeline (any node publishes, the owner resolves) every order here rides
  - docs/DESIGN_Weapon_Layers.md — OWNS the three weapon layers (R-261); operator fire enters at the behaviour layer
  - docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md — OWNS where a person's eyes point (LookState.HeadYaw, LookFollowSystem, the 70° neck); §8l's free look rides it
  - docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS the ammo loadout, AmmoChoice and the one-reload switch (D-I) that the operator's F key cycles (§8e)
  - docs/DESIGN_Map_3D_Mode.md — OWNS MapCamera3D, Picker3D and the scenario camera entity (R-260) the FPS view drives and must not overwrite
  - docs/UX/UX_Feature_Tool_Model.md — OWNS ToolController / exclusive focus (R-144) the RTS and FPS tools register through
  - docs/designs/ai-debug-api/DESIGN.md + docs/MCP_Integration.md — OWN the HTTP debug API the order routes extend
  - FDP/Docs/projects/toolkits/FDP.Toolkit.CarKinem.md — OWNS ground kinematics (HumanGait R-247, BicycleModel) that manual drive extends
  - docs/DESIGN_Ownership_Groups_And_Grants.md — OWNS the Brain / MuscleGround groups the new components join
  - docs/designs/gizmos-1/gizmo-input-focus-design.md §6.2d — OWNS the raw-input route to backend gizmos (the key queue's one reader, CE-3175)
  - docs/DESIGN_Peek_And_Fire.md §10.9 G4 — OWNS SquadAssignment.TargetOf, the ONE reader of "the target this unit was told to fight"; the attack order's DesignatedTarget (CE-3170) answers first there
  - docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md — R-4023 hands a vehicle to SUMO by a follow mode (KinematicsMode.Traffic), following M-6's rejection of an ownership move and M-1's Manual-mode shape.
  - docs/DESIGN_Agent_Shared_View.md — OWNS GET /view, which reports the possessed unit, the FPS eye and the zoom FOV this design owns (AV-1)
-->

# DESIGN — **entity control** *(orders over HTTP, RTS clicks, the menu, and FPS possession — one path)*

> 🔒 **User, `2026-10-11`** (the request, an attached proposal + audio transcript): *"enable control of these entities … by
> taking control over a single chosen entity … possession … First-Person Shooter … Real-Time Strategy … an entity can be
> possessed from exactly one operator station … without losing our current capabilities."* → *"make the entity control
> available via http debug api … replace the human operator with ai debug http api allowing you to play the game"* →
> *"Your leans accepted. … Shouldnt we control the motion channel directly … Vehicles cant strafe so they should turn their
> steering wheel … Fps view should run on our 3d map view. The generic entity command http way should be fixed … menu items …
> need some entity/point picker followup operation. Write design please."* → *"Approved. All the messaging needs to work in the
> networkless editor so ig needs using fdp bus events translated to network and back, accepting the latency."*

**The idea in one line:** taking control of a unit is **giving it an order of a high enough origin** — never an "AI off" switch
(AQ83 rejected *"a separate autonomy on/off mode"*). HTTP, RTS clicks and the menu send **high-level orders** through **one
order service**; FPS sends a **stream of control frames** to a behaviour of the highest origin. Every path ends on the node
that owns the unit's brain.

## 1. INVENTORY — measured `2026-10-11`

| query | result |
|---|---|
| `search_graph` `.*(Possess\|Manual\|Operator\|PlayerInput\|Teleop\|Joystick\|Hud\|Crosshair\|Reticle).*` Class | 7 — none about control; `Stride/…/Player/PlayerInput` is the Stride template, **removed at boot** (`StrideHrotGame.cs:1493`) |
| `search_graph` `.*Camera.*` Class | 23 — `MapCamera3D` (**sealed**, `MapCamera3D.cs:28`), `MapCamera`, `MapCameraLayer`, Stride `BasicCameraController`/`ThirdPersonCamera`; no follow/attach camera |
| `search_graph` `.*DebugApi.*` | 194 — `DebugApiHost` routes incl. `POST /entities/command`, `/missions/{id}/task`, `/behaviors`, `/entities/{id}/state\|memory\|trace\|weapons` |
| grep handlers for `GlobalActionIds.MoveHere\|Engage\|Stop` | **0** — on every unit's menu (`ContextMenuProjectorGizmo.cs:54-62`), handled nowhere |
| grep `DisableCursor\|HideCursor\|SetMousePosition` | 0 — no cursor lock |
| grep `AimYaw\|DesiredHeading\|YawRate`(field)`\|LocomotionClass\|Flying`(consumer) | 0 — no body-independent aim, no commandable yaw, no aircraft motion model |
| grep `StationId\|OperatorId\|ControlledBy\|possess` (code + docs) | 0 — no station identity, no possession design anywhere in `docs/` or `.dev/` |

⚠ The codebase-memory MCP server dropped mid-session; later inventory ran through its CLI and grep. `check_index_coverage` was
not run (not available via the CLI) — the zero rows are grep-and-graph zeros, coverage not checked.

## 2. Decisions

### 2.1 ✅ Accepted — user, `2026-10-11` (*"Your leans accepted."*) → `R-270`

| # | decision |
|---|---|
| **C-1** | **FPS runs in our 3-D map view** (the shared `MapCanvas` 3-D mode on every map host), the camera behind a driver hook so a final engine can take it over (R-250) |
| **C-2** | **The operator overrides the ROE** — a possessed unit fires when told, even under `HoldFire`; it is not held by its own seen-now gate either (the operator is the eyes) |
| **C-3** | **One station per unit, FPS only.** ⛔ ~~A second station's possess request takes the unit over~~ — SUPERSEDED `2026-10-28` by **C-3′** (R-4096); RTS / menu / HTTP orders to a unit another station holds in FPS are refused |
| **C-3′** | ⭐ **MULTIPLAYER (R-4096, `2026-10-28`): a station NEVER takes a unit or a seat another LIVE station holds** — not on the same side, not on another. Same side (`EntityInfo.ForceId`): a second player may board the same vehicle and take a FREE seat (O-4, MW-1 seat switching into free seats only). Another side: may not possess or board a unit/vehicle another side's player holds. A killed holder frees the unit and the seat (already: death releases, `Possession.cs:212`). 🔒 User, `2026-10-28`: *"taking someone elses tank should not be allowed if those players do not belong to the same faction (blue/red...) if they are on same side,  they should be allowed to occupy different seats of the same vehicle but never push the other player from the seat he is occupying (uless the plaer has been killed, which should free the seat)."* ✅ BUILT `2026-10-28` — **§8q**: a station's side is the side of the unit it holds (its Riding soldier first); a station holding nothing has no side, so only the held-by-another test applies to it. ⏸ Still open for the user: a separate player-faction concept (none exists yet) |
| **C-4** | **FPS release resumes the unit's earlier task** (the paused-task slot); an RTS / menu / HTTP order **replaces** it and clears the mission plan (Entity Commanding ruling 50) |
| **C-5** | **"Attack" = close in and fight** — one behaviour for RTS, menu and HTTP: CombatPosture with a designated target and `assault` (AQ89) — the unit picks route, cover and weapon |
| **C-6** | Network lag on FPS movement is accepted for v1 and **measured on the cluster**; looking around is local |
| **C-7** | **Ammo state crosses the network** (a new per-mount descriptor) so a HUD on any station can show it |
| **C-8** | **One operator per node** — the station id is the node id |
| **C-9** | The AI player sees **only what its side knows** (the sitrep is built from its units' target memory); `truth=true` for debugging |
| **C-10** | The AI player may be **locked to one side** per session; orders to the other side's units are then refused |
| **C-11** | HTTP orders carry origin **Operator**; build order = **HTTP orders first**, then menu/RTS, then FPS |
| **C-12** | *(this message)* FPS motion is a **direct manual-drive command**, not direct-to-point; vehicles steer instead of strafing, with free look and an optional view locked to the hull where the mouse steers; the generic `/entities/command` route is fixed; the menu orders get a follow-up point / entity pick |

### 2.2 ✅ Approved — the motion and plumbing decisions (user, `2026-10-11`: *"Approved."* → `R-271 (backend)`)

| # | question | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **M-1** | how manual motion reaches the muscle | a NEW Brain-group component **`ManualDrive`** + its own descriptor, consumed under a NEW **`KinematicsMode.Manual`** (entered once via `NavigationMode.Manual`) | a manual mode inside `NavigationIntent` — its egress sends and the bridge applies **only when `IntentId` changes** (`NavigationIntentEgressTranslator.cs:138`, bridge `:127`), and every change resets nav status · reusing `KinematicsMode.None` — "manual control" in its comment but treated as Direct (`CarKinematicsSystem.cs:226`, CE-3176) |
| **M-2** | person axes | **forward/back + strafe in the body frame; body yaw = the camera's yaw**, turned at `HumanGait.TurnRate` (turn on the spot = mouse only). Back and strafe at **60 %** of the gait speed; sprint forward only; stance from the existing `StanceIntent` | a yaw-RATE axis — drifts under lag; an absolute yaw is latency-tolerant |
| **M-3** | vehicle axes | **throttle (− = brake, then reverse) + steer**; default **free look**, A/D steer; **`V` toggles hull-locked view where mouse X steers**. Reverse needs the integrators' `speed ≥ 0` clamp lifted (`BicycleModel.cs:34` — ⚠ an earlier draft said `:179`) | strafe for vehicles — not physical |
| **M-4** | aircraft / pilot stick | **deferred** — no aircraft motion model exists (`DESIGN_Body_Geometry_And_Ground_Contact.md:154`); the stick axes join `ManualDrive` with that model (PLAN_3D_World_And_Realism D1) | reserving pitch/roll fields now — speculative wire |
| **M-5** | walls | a manual **person's step is refused where the navmesh is not walkable** (`INavmeshProvider.IsWalkable` / `ProjectToNavmesh`, slide along the projection); vehicles keep today's grounding + avoidance (known limit: they can drive into a building) | free movement — walks through walls |
| **M-6** | how control frames reach the brain | three **interaction union cases** on the one topic (R-221): `Possess{mode}`, `Release`, `ControlFrame{seq,…}`; the brain keeps the newest by `seq` | a new topic per message · moving the unit's ownership to the station (moves its brain and muscle) · frames straight to the muscle (two writers of motion; R-180 keeps the request on the brain) |
| **M-7** | possession's place in the decision layer | a NEW **`BehaviorOrigin.Possession`**, ranked above Operator: it **pauses** whatever runs (as a reaction does), no reaction may interrupt it, and clearing it **resumes** the paused task in all tiers (R-203) | Operator origin — an Operator order **drops** the paused task (`BehaviorIngressSystem.cs:388`), so C-4 could not hold |
| **M-8** | operator fire | the **existing** `AimAndFireExecutor` gains a point target and an **operator mode** (no seen-now gate, no aim time, ROE bypass): a turret mount gets `WeaponTask{Track, Point}` + granted rounds (the muscle already aims at `Point`, `WeaponTaskDispatcherSystem.cs:54`); a per-shot mount spends through the per-shot path | a new operator weapon executor — a second weapon brain (R-174) |
| **M-9** | the FPS camera | `MapCamera3D` gains an optional **`ICameraDriver`** (not unsealed — gizmos and labels draw only for `MapCamera3D`, `DebugGizmoLayer.cs:140,169`); while a driver is set `MapCameraLayer` **does not save the pose** into the scenario camera (R-260, `MapCameraLayer.cs:149`). `IInputProvider` gains **`SetCursorLocked`** | a second camera class — loses every 3-D gizmo, label and picker |
| **M-10** | the menu orders | handlers for the existing `MoveHere / Engage / Stop` ids, registered **once in `MapInteractionPack`** (every map host): Move → **location follow-up pick**, Engage → **entity follow-up pick**, Stop → immediate. The args channel and TKB command sets (Entity Commanding §2.2-2.4) stay later work there | an editor-only registration — the IG and CGF menus stay dead |

### 2.3 ✅ Messaging — FDP bus events first; the network is only a translator *(user, `2026-10-11` → `R-271 (backend)`; R-134)*

🔒 *"All the messaging needs to work in the networkless editor so ig needs using fdp bus events translated to network and back,
accepting the latency."* ⇒ **every message in this design is a typed FDP event or a component on the local world.** A sender
publishes on its own bus and never knows whether the receiver is local; the **owner's handler reads its own bus**, whichever
way the event arrived; an **egress translator forwards only what this node does not own**, and an ingress translator
republishes it on the owner's bus (the door pattern, `DoorCommands.cs:138-142`). ⇒ in the **editor** — which composes the
station, the brain (`CgfLogicPack`) and the muscle (`SimHostCoreLogicPack`) in ONE world (`EditorSubsystem.cs:1602-1632`) —
nothing is translated and everything works with no network; on an **IG / cluster** the same events cross by translator, and
the extra hops are accepted latency (C-6).

| message | FDP form *(what the sender publishes / the reader reads)* | owner-side reader | across nodes *(translator only)* |
|---|---|---|---|
| an order (HTTP · menu · RTS) | `AssignTacticalIntentEvent` *(existing; + `ClearsPriorIntent`)* | `TacticalIntentResolutionSystem` | `TacticalIntentRequest` *(existing)* |
| possess / release | **NEW** `PossessRequestEvent{Entity, Mode, StationNodeId, IsRemote}` · `ReleasePossessionEvent{…}` | `PossessionSystem` | interaction union cases `Possess` · `Release` |
| a control frame | **NEW** `OperatorControlFrameEvent{Entity, Seq, Forward, Lateral, Steer, Yaw, AimPoint, AimTarget, Trigger, Mount, Gait, Stance, IsRemote}` | `PossessionSystem` ⇒ `OperatorInput` | interaction union case `ControlFrame` |
| who holds a unit | **NEW** component `PossessedBy` *(Brain group)* | every station reads it | its descriptor |
| the manual drive demand | **NEW** component `ManualDrive` *(Brain group)* | `ManualDriveSystem` | its descriptor |
| ammo for the HUD | **NEW** component per mount `WeaponAmmo` *(Brain group)* | `PossessionHudLayer` | its descriptor |

| ⭐ rule | why |
|---|---|
| ⛔ **no sender or reader touches a DDS type** | R-134; and it is what makes the editor path the SAME code, not a second one |
| ⭐ **every slice's FIRST rail runs in the networkless editor world**; the cluster rail comes second | the editor is the path a broken translator cannot hide |
| ⭐ **`StationNodeId` is the local node id**, also in the editor | C-8; a second station is simulated in rails by a second id |

### 2.3a ✅ BUILT — a DIRECTIVE rides the order's road *(`CE-3251`, behaviors' BR-13, `2026-10-18`)*

📐 **Measured:** an order crossed nodes, an ROE change did not — `SetRoeEvent` was applied by `RoeSystem` on the node that RAISED
it, so whenever a superior's brain and a subordinate's brain ran on different nodes the ROE (and, by the same copy, Command Chain
CC-2's reporting requirements and CC-11's initiative) did nothing on the owner and only changed the raiser's copy. ⛔ No rule keeps a
hierarchy's brains on one node (searched `DESIGN_Ownership_Groups_And_Grants.md`: the brain group is placed per unit).

```mermaid
sequenceDiagram
  participant A as node A (raises it: HTTP, a superior's play, the editor panel)
  participant EA as TacticalIntentEgressTranslator (A)
  participant B as node B (owns the unit's brain)
  participant R as RoeSystem (B)
  A->>A: SetRoeEvent {Entity, Fire, Reactions, Window, Force, Origin}
  Note over A: RoeSystem on A: a networked unit whose brain is not here ⇒ left to the owner (ForwardedCount)
  EA->>EA: brain not here ⇒ TacticalIntentRequest Kind 2 (SetRoe), fields as JSON, Origin beside them — AFTER this frame's orders
  EA-->>B: DDS "TacticalIntentRequest"
  B->>B: TacticalIntentIngressTranslator: Kind ≥ 2 ⇒ raise SetRoeEvent again (unknown kind ⇒ counted, never an order)
  B->>R: SetRoeEvent
  R->>R: the origin gate (a lower origin than SetBy is refused) ⇒ Roe written by its ONE writer
```
*What the picture shows that prose hid:* the directive takes **the same writer** as the order, so an order and its ROE sent in one
frame arrive in that order, and **only the owner writes `Roe`** — the raiser's copy is never touched, so there is no second writer to
correct later.

| as built | where |
|---|---|
| `TacticalIntentWireKind` — 0 Assign, 1 Clear, ⭐ 2 SetRoe, ⭐ 3 SetReporting (behaviors' `CE-2291` CC-2), ⭐ 4 SetEngagementArea (behaviors' `CE-2282` sector — backend `CE-3261`, 2026-10-19) | `Hrot.Network.NED/TacticalIntentMessages.cs` |
| ⭐ `EngagementAreaDirectiveJson` — `{"Arc","O":[x,y,z],"L","R","Min","Max","Allow","Watch","W","NoFire":[ids]}`; all empty withdraws (the owner's `EngagementAreaSystem` gate decides) · ⭐ and the sector itself is REPLICATED (`dtEngagementArea` 151, Brain group) so a commander's NoFire reaches the brain nodes of the men under him | `Hrot.Network.NED/SimHost/EngagementAreaDirectiveJson.cs`, `EntityEngagementAreaTranslators.cs` |
| `RoeDirectiveJson` — `{"Fire","Reactions","Window","Force"}`; an unset field stays unset | `Hrot.Network.NED/SimHost/RoeDirectiveJson.cs` |
| `ReportingDirectiveJson` — `{"Pir","Ffir","Sitrep","Area"}`; all zero withdraws (the owner's gate decides) | `Hrot.Network.NED/SimHost/ReportingDirectiveJson.cs` |
| egress forwards `SetRoeEvent`, then `SetReportingEvent`, when the brain is not here (the order's gate), after the orders | `TacticalIntentEgressTranslator.ForwardRoe` / `ForwardReporting` |
| ingress: kind ≥ 2 is a directive; SetRoe ⇒ `SetRoeEvent`, SetReporting ⇒ `SetReportingEvent`, with its origin; else `UnhandledDirectiveCount` | `TacticalIntentIngressTranslator.ProcessSample` |
| `RoeSystem` leaves a NETWORKED unit whose brain is elsewhere to the owner (`ForwardedCount`) — ⚠ "networked" = has `NetworkIdentity`: a world with no network sets no authority bits, so authority alone cannot mean "replica" (two snapshot rails caught that) | `RoeSystem.Execute`, ⭐ and the same skip in behaviors' `ReportingRequirementsSystem.Execute` |
| rails: `TacticalIntentEgressTranslatorTests.CE3251_*` (2), `TacticalIntentIngressTranslatorTests.CE3251_*` (2), `RoeAndRecentSensesTests.CE3251_AReplicasRoe_IsLeftToTheBrainsOwner`, cluster `EntityOrdersAcrossNodesTests.CE3251_AnRoeSetOnAnotherNode_ReachesTheBrainsOwner_AndItsGate` (SimHost raises, CGF applies; a lower origin is refused on CGF) | — |

⭐ **The owner's ROE comes back to every other brain node** (BR-13's *"A's replica follows"*, and what `CE-2289`'s chain walk reads for
a subordinate whose brain is on another node than its commander's): `BrainIntentIngressTranslator` writes the unit's `Roe` from the
owner's `EntityBrainIntent` (it already carried the ROE, for a hand-over). With `RoeSystem` leaving the replica alone, that ingress is
the replica's one writer. Rail: `BrainIntentTranslatorTests.CE3251_TheOwnersRoe_BecomesThisNodesCopy`. ⚠ A node with no brain (SimHost,
IG) holds no `EntityBrainIntent` ingress and no `Roe` — no reader there needs one.

⭐ **`SetReportingEvent` (CC-2) — built on the same road at the merge of behaviors' `CE-2291`:** Kind 3, the two places above, plus
the replica skip in `ReportingRequirementsSystem`. Rails `TacticalIntentEgressTranslatorTests.CE3251_ReportingRequirementsForARemoteBrain_*`,
`TacticalIntentIngressTranslatorTests.CE3251_ForwardedReportingRequirements_*`, `CommandComponentsTests.CE3251_AReplicasReportingRequirements_*`.
⚠ Unlike `Roe`, `ReportingRequirements` is brain-local — no replica copy comes back, and none is needed (only the owner's staff reads it).
⭐ Behaviors built the same twin in parallel (`CE-2299`, `2026-10-19`); at the merge backend's was kept and behaviors' duplicate
rails dropped, except the cluster rail `EntityOrdersAcrossNodesTests.CE2299_ReportingSetOnAnotherNode_ReachesTheBrainsOwner_AndItsGate`
(SimHost raises the requirements, the CGF brain applies them, a lower origin is refused there).

## 3. CLASSES

### 3.1 The order path *(HTTP · menu · RTS — one service)*

```mermaid
classDiagram
    direction LR
    class EntityOrders { <<NEW, Hrot.Common>> Move(netId, point, speed) · Attack(netId, targetNetId) · Stop(netId) · Hold(netId) · Behavior(netId, name, json) · Clear(netId) }
    class OrderRefusal { <<NEW>> Unknown · PossessedElsewhere · WrongSide · Dead }
    class AssignTacticalIntentEvent { <<existing>> Entity · IntentId · JsonParams · Origin · + Kind (Assign/Clear) · + ClearsPriorIntent }
    class OperatorOrderOutcome { <<NEW component, brain node>> BehaviorHash · Outcome · FaultCode · FinishedAt }
    class TacticalIntentEgressTranslator { <<existing>> non-owner ⇒ TacticalIntentRequest }
    class TacticalIntentResolutionSystem { <<existing, owner>> mapper or pass-through ⇒ AssignBehaviorEvent }
    class IntentClearRegistry { <<NEW, Entity Commanding §2.5d>> Register(IIntentClearProvider) }
    class MissionControlExecutionSystem { <<existing, + IIntentClearProvider>> ClearFor = CMD_ABORT_ALL's plan clear, no behaviour clear }
    class CombatPosture { <<existing C# BTree>> + designated target (C-5) }
    class OrderRoutes { <<NEW, DebugApiHost>> POST GET DELETE entities/ID/order · POST orders · POST orders/side-lock · GET sitrep }
    class MenuOrderHandlers { <<NEW, MapInteractionPack>> MoveHere · Engage · Stop }
    class RtsCommandTool { <<NEW, ToolController tool>> LMB select · RMB ground = Move · RMB hostile = Attack }
    class IMapPickService { <<existing>> PickLocationAsync · PickEntityAsync }
    OrderRoutes --> EntityOrders
    MenuOrderHandlers --> EntityOrders
    MenuOrderHandlers --> IMapPickService : follow-up pick
    RtsCommandTool --> EntityOrders
    EntityOrders --> AssignTacticalIntentEvent : publishes, Origin=Operator
    EntityOrders ..> OrderRefusal
    AssignTacticalIntentEvent --> TacticalIntentEgressTranslator
    AssignTacticalIntentEvent --> TacticalIntentResolutionSystem
    TacticalIntentResolutionSystem --> IntentClearRegistry : ClearsPriorIntent
    IntentClearRegistry o-- MissionControlExecutionSystem : provider
    TacticalIntentResolutionSystem ..> CombatPosture : Attack
    OrderRoutes ..> OperatorOrderOutcome : GET order reads it
```

*What the picture shows that prose hid:* three front-ends, **one** publish — the RTS tool, the menu and the AI player cannot
drift apart, and every rail written for the HTTP route covers the human paths too.

### 3.2 FPS possession and manual drive

```mermaid
classDiagram
    direction LR
    class PossessionController { <<NEW, station>> Request(netId) · Release() · State: Idle/Requesting/Possessed }
    class PossessionTool { <<NEW, exclusive-focus gizmo>> swallows clicks + menus · Esc = Release }
    class FpsInputSampler { <<NEW, station>> IsKeyDown W/A/S/D · MouseDelta · buttons · wheel ⇒ ControlFrame }
    class FpsCameraDriver { <<NEW>> ICameraDriver: eye / turret pose · free or hull-locked view }
    class ICameraDriver { <<NEW, Vis3D>> Drive(MapCamera3D, input, dt) }
    class MapCamera3D { <<existing, sealed>> + Driver }
    class PossessionHudLayer { <<NEW, IMapLayer.DrawOverlay>> crosshair · health · ammo per mount · selected weapon }
    class PossessRequestEvent { <<NEW FDP event>> Entity · Mode · StationNodeId · IsRemote }
    class OperatorControlFrameEvent { <<NEW FDP event>> Entity · Seq · axes · AimPoint · Trigger · Mount · IsRemote }
    class InteractionTransport { <<existing, R-221>> + Possess · Release · ControlFrame cases — only between nodes }
    class PossessionSystem { <<NEW, brain owner>> arbitrates (C-3) · death ⇒ release }
    class PossessedBy { <<NEW component, Brain group, replicated>> StationNodeId · Mode · Epoch }
    class OperatorInput { <<NEW component, brain-local>> newest ControlFrame }
    class OperatorControl { <<NEW behaviour>> origin Possession (M-7) }
    class ManualDriveExecutor { <<NEW, locomotion>> writes ManualDrive · Nav Mode=Manual once }
    class AimAndFireExecutor { <<existing>> + point target · operator mode (M-8) }
    class ManualDrive { <<NEW component, Brain group>> Forward · Lateral · Steer · Yaw · Gait · Seq }
    class ManualDriveSystem { <<NEW, muscle, GroundKinematicsModule>> person: strafe + yaw · vehicle: throttle + steer }
    class WeaponAmmo { <<NEW descriptor, C-7>> per mount: Ammo · MaxAmmo }
    PossessionController --> PossessRequestEvent : publishes on the local bus
    FpsInputSampler --> OperatorControlFrameEvent : publishes on the local bus
    PossessRequestEvent --> PossessionSystem : owner reads its bus
    OperatorControlFrameEvent --> PossessionSystem
    InteractionTransport ..> PossessRequestEvent : carries when not owned here
    InteractionTransport ..> OperatorControlFrameEvent
    PossessionController --> PossessionTool
    PossessionController --> FpsCameraDriver
    FpsCameraDriver ..|> ICameraDriver
    MapCamera3D o-- ICameraDriver
    PossessionSystem --> PossessedBy : writes
    PossessionSystem --> OperatorInput : writes
    PossessionSystem ..> OperatorControl : assigns / clears
    OperatorControl --> ManualDriveExecutor
    OperatorControl --> AimAndFireExecutor
    ManualDriveExecutor --> ManualDrive
    ManualDrive --> ManualDriveSystem : DDS
    PossessionController ..> PossessedBy : reads (replicated)
    PossessionHudLayer ..> WeaponAmmo
```

*What the picture shows that prose hid:* the station **never writes a unit component** — it publishes FDP events (§2.3), and reads back
`PossessedBy`, health and ammo. Exactly-one-station is enforced by **one writer** (the brain owner), and "station A lost it"
is A reading `PossessedBy` — no revoke message exists to get lost.

## 4. SEQUENCES

### 4.1 An AI player orders an attack over HTTP *(the same path a menu Engage takes after its pick)*

```mermaid
sequenceDiagram
    participant A as AI agent
    participant H as DebugApiHost (any node)
    participant O as EntityOrders
    participant E as TacticalIntentEgress
    participant R as TacticalIntentResolution (brain owner)
    participant C as IntentClearRegistry
    participant I as BehaviorIngressSystem
    A->>H: POST /entities/1000/order {attack:{targetId:2000}}
    H->>O: Attack(1000, 2000)
    O->>O: refuse if PossessedBy other station / wrong side / dead
    O->>E: AssignTacticalIntentEvent(Origin=Operator, ClearsPriorIntent)
    alt this node owns the brain
        O->>R: same event, resolved locally
    else
        E->>R: TacticalIntentRequest over DDS
    end
    R->>C: ClearFor(unit) — mission plan cleared, synchronously
    R->>I: AssignBehaviorEvent(CombatPosture, target=2000, assault)
    A->>H: GET /entities/1000/order
    H-->>A: {behavior, origin, state: running | finished | failed | paused}
```

### 4.2 Menu *Engage* with its follow-up pick

```mermaid
sequenceDiagram
    participant U as User
    participant M as Context menu
    participant G as MenuOrderHandlers
    participant P as IMapPickService
    participant O as EntityOrders
    U->>M: right-click unit → Engage
    M->>G: GlobalActionRequestedEvent(Engage, unit)
    G->>P: PickEntityAsync()
    U->>P: click the enemy (Esc / right-click cancels)
    P-->>G: target network id
    G->>O: Attack(unit, target)
```

### 4.3 FPS — possess, drive, fire, release

```mermaid
sequenceDiagram
    participant S as Station (map host)
    participant B as Brain owner (CGF)
    participant K as Muscle (SimHost)
    S->>B: PossessRequestEvent{FPS} on the bus, translated only if B is another node
    B->>B: PossessionSystem: PossessedBy = S · assign OperatorControl (origin Possession) — task paused
    B-->>S: PossessedBy replicates
    S->>S: PossessionTool + FpsCameraDriver + HUD on · cursor locked
    loop every frame
        S->>B: OperatorControlFrameEvent{seq, forward, lateral, yaw | steer, aim point, trigger, mount}
        B->>B: OperatorControl ⇒ ManualDrive · fire via AimAndFireExecutor (operator mode)
        B->>K: ManualDrive / WeaponTask (DDS)
        K->>K: ManualDriveSystem moves the body · turret slews
        K-->>S: SimTransform, TurretPose, Health, WeaponAmmo
    end
    alt Esc
        S->>B: ReleasePossessionEvent
    else unit killed (Health ≤ 0)
        B->>B: PossessionSystem releases on its own
    else the station's node departs (Q91 §4-F, CE-2231)
        B->>B: NodeDeparted{S} ⇒ PossessionSystem releases every unit S holds (no timer, R-4001)
    end
    B->>B: clear OperatorControl ⇒ the paused task resumes (R-203)
    B-->>S: PossessedBy cleared ⇒ station leaves FPS, camera stays where it was
```

## 5. MODULES — who registers what, and who calls it each frame

```mermaid
graph TD
    subgraph Station["Every map host — MapInteractionPack.Build / AttachMapLayers"]
        MH[MenuOrderHandlers]:::new
        RT[RtsCommandTool]:::new
        PC[PossessionController + PossessionTool]:::new
        CD[FpsCameraDriver via MapCamera3D.Driver]:::new
        HUD[PossessionHudLayer]:::new
    end
    subgraph Api["DebugApiHost — editor, and each cluster perspective"]
        OR[OrderRoutes + /sitrep]:::new
    end
    subgraph Brain["Brain node — CgfLogicPack (CGF; the editor composes it solo)"]
        TIR[TacticalIntentResolutionSystem]
        PS[PossessionSystem]:::new
        BTS[BrainTickSystem ⇒ OperatorControl / CombatPosture]
    end
    subgraph Muscle["Muscle node — SimHost GroundKinematicsModule"]
        MDS[ManualDriveSystem]:::new
    end
    RB[ReplayBrowser map host]:::dead
    ST[Stride motors]:::dead
    MH --> EO[EntityOrders]:::new
    RT --> EO
    OR --> EO
    EO --> TIR
    PC --> PS
    PS --> BTS
    BTS --> MDS
    RB -. no live brain .-> EO
    ST -. not wired in v1 .-> MDS
    classDef new fill:#dff5e1,stroke:#2e7d32
    classDef dead fill:#fde2e2,stroke:#c62828,stroke-dasharray:4 3
```

*In the **editor** the three subgraphs are ONE world* — the station, the brain and the muscle exchange the §2.3 events and
components on one bus, with no translator. *On a cluster* each arrow that crosses a subgraph is an egress → DDS → ingress pair.
*The red edges are the ones nothing reaches:* the **ReplayBrowser** also builds `MapInteractionPack`, but a replay has no live
brain — orders, RTS and possession are **absent** there (not greyed). The **Stride** motors take `VehicleState`/`CrowdMotorIntent`
as their inputs (`KinematicVehicleMotor.cs:184`, `BulletCharacterMotor.cs:211`) and will need their own `ManualDrive`
consumer — not v1. *Who calls each frame:* the canvas' `Update` drives the station items; `BrainTickSystem` ticks
`OperatorControl`; `GroundKinematicsModule` (PostSimulation, before `CarKinematicsSystem`) runs `ManualDriveSystem`.

## 6. Manual motion *(M-1 … M-5)*

| | person | ground vehicle |
|---|---|---|
| **keys** | W/S forward/back · A/D strafe · Shift sprint · C crouch · Z prone | W throttle · S brake → reverse · A/D steer (free look) |
| **mouse X** | turns the body (camera yaw = body yaw) — on the spot when no key is held | looks around (free) · **steers when `V` locks the view to the hull** |
| **mouse Y** | aim pitch (camera only) | look / turret elevation |
| **`ManualDrive` fields** | `Forward`, `Lateral` ∈ [−1,1] · `Yaw` (absolute) · `Gait` | `Forward` = throttle ∈ [−1,1] · `Steer` ∈ [−1,1] |
| **muscle rule** | velocity = R(yaw)·(Forward, Lateral·0.6, back ·0.6) × gait speed × stance cap (`CarKinematicsSystem.cs:146`) — ✅ *(as built, backend `CE-1208`)* the gait speed: Gait 0 RUNS at the type's top (R-265: a sprint, 6 m/s for every soldier), Gait 1 WALKS at the type's `WalkSpeed` (TKB `Gen.VehicleParameters`; 0 ⇒ `HumanGait.WalkSpeed` 1.5 m/s), slowed by the same stance / carry / wound factor, never above the run; facing turns toward `Yaw` at `HumanGait.TurnRate`; a step onto unwalkable navmesh slides or stops (M-5) | accel / brake from `VehicleParams`, steer angle slews to `Steer·MaxSteerAngle` at `MaxSteerRate` (set by the TKB, never enforced today); `BicycleModel` integrates — with reverse allowed |
| **leaves** | the crowd agent (`CrowdAgentUpdateSystem` would fight it) | Pure Pursuit (not run in `Manual`) |
| **turret** | — | mouse aim point ⇒ `WeaponTask{Track, Point}`; the muscle slews at the TKB traverse rate |

⚠ **Today's person model cannot strafe** (`vel.Linear = fwd * Speed`, `CarKinematicsSystem.cs:410`) and **nothing can
reverse** (`speed ≥ 0` clamps, `BicycleModel.cs:179`, `HumanGait.cs:66`) — M-2/M-3 add both inside the `Manual` branch only;
autonomous motion is unchanged.

## 7. SLICES

| slice | builds | acceptance (headless unless marked; ⭐ each slice railed FIRST in the networkless editor world, then on the cluster — §2.3) |
|---|---|---|
| **S1** `CE-3167` + `CE-3168` | `EntityOrders`; `ClearsPriorIntent` + `IntentClearRegistry` + `MissionPlanClearProvider` (Entity Commanding §2.5b-d); `POST/GET/DELETE /entities/{id}/order`, `POST /orders`, `GET /sitrep?side=&truth=`; the side lock; **`/entities/command` fixed** — field-aware options (the CE-225 shape, `DebugApiService.cs:1546`) + an `Entity` given as a network id | an HTTP move reaches the brain from a non-owner node · an order clears the mission plan and never leaves the unit brain-dead · `GET …/order` reports running → finished · the sitrep lists only contacts the side knows · a `/entities/command` payload's fields arrive (the rail that was missing, `DebugApiBatch04Tests.cs:168`) |
| **S2** `CE-3169` + `CE-3170` | the three menu handlers + follow-up picks on every map host; the location picker's **cancel completes the task** (today it never does, `FdpLocationPickerGizmo`); Attack = CombatPosture with a designated target | Engage → pick → the unit closes and fires on THAT target, ignoring a nearer threat · Esc cancels the pick · Stop idles it · IG and CGF menus work, the replay menu has no orders |
| **S3** `CE-3171` | `RtsCommandTool` (2-D and 3-D picks) | RMB ground moves the selection · RMB hostile attacks · menus suppressed while active · ~~Esc leaves~~ ⛔ SUPERSEDED `2026-11-07` (R-4163): a checked mode, only the menu item leaves it; its gestures become an input scope ([Input §6b](UX/DESIGN_Input_And_Commands.md)) |
| **S4** `CE-3172` + `CE-3173` | possession interactions, `PossessionSystem`, `PossessedBy`, `BehaviorOrigin.Possession`, `OperatorControl`, operator fire (M-8), `ManualDrive` + `KinematicsMode.Manual` + `ManualDriveSystem`; **HTTP `POST /entities/{id}/possess` + control frames** so it is railable before any camera exists | a person strafes and turns on the spot · a vehicle steers and reverses · a second station takes over · death releases · release resumes the paused task · ROE `HoldFire` does not stop operator fire |
| **S5** `CE-3174` | `ICameraDriver` + `FpsCameraDriver`, cursor lock, `PossessionTool`, `PossessionHudLayer`, `WeaponAmmo` descriptor; "Possess ▸ FPS / RTS" on the unit menu | the scenario camera is unchanged after an FPS session · the HUD shows the unit's ammo from a non-brain station · **(V)** an Xvfb screenshot of the FPS view + HUD |

## 8a. S3 DETAIL — the RTS command tool (`CE-3171`, designed `2026-10-11` after the prior-art sweep)

📐 **What the sweep measured, and what it decides:**

| fact | where | so |
|---|---|---|
| an EXCLUSIVE-focus gizmo already suppresses every map context menu (entity and canvas) | `GizmoMap…/DebugGizmoLayer.cs` :160 / :265 / :576 | "menus suppressed while active" needs **no new code** — the tool is exclusive |
| …and it suppresses the map's own LMB selection and the rubber band too | `DebugGizmoLayer.cs` :207 / :244; `SelectionInteractionSystem.cs:84` | the tool does its own click-select — **through `SelectionChangeRequest`**, the one write path (UX_Feature_Selection §2.7.3 rule 1), ⛔ never a second store |
| in 3-D the gizmo's `worldPos` is `MapCamera3D.Pick` (entity box → terrain → ground) and an entity hit lands ON the entity | `Vis2D/Layers/DebugGizmoLayer.cs:230`; `MapCamera3D.cs:257` | one hit test serves both views: `MapCanvas.PickTopmostEntity(xy)` |
| the canvas hit test lives in the station's `CanvasMapPickAdapter` | `CanvasMapPickAdapter.cs:101` | ⭐ `IMapPickService.EntityAt(xy)` (a default-`-1` interface member) — the tool reaches it through the pick the hosts already hand `MenuOrders` (§11): **no new per-host wiring** |
| tools register on the pack's `ToolController`; `ToolDescriptor` + an activation delegate | `ToolController.cs:78`; `ScenarioToolRegistrations.cs:107` (Measure — the analogue) | the pack registers `ScenarioToolIds.RtsCommand` on every live host |
| no toolbar exists outside the Editor; the every-host menu is the map's **View** main menu | `LayerControlGizmo.cs:154` | "View ▸ RTS command mode" (`GlobalActionIds.ToggleRtsCommand` = 254), only where `OrdersOffered` is set |

```mermaid
classDiagram
    direction LR
    class MapInteractionPack { <<existing>> registers RtsCommand on Tools + action 254 }
    class ToolController { <<existing>> Activate(RtsCommand) · Esc ends }
    class RtsCommandGizmo { <<NEW, exclusive + raw>> LMB-up · RMB-down · Shift · Esc }
    class RtsCommands { <<NEW, Hrot.Presentation>> Select(xy, additive) · Command(xy) }
    class IMapPickService { <<existing>> + EntityAt(xy) : netId (default -1) }
    class CanvasMapPickAdapter { <<existing>> EntityAt = canvas.PickTopmostEntity }
    class SelectionChangeRequest { <<existing, the one write>> Replace · Add · Clear }
    class EcsSelectionState { <<existing>> SelectedEntities }
    class EntityOrders { <<existing>> Move · Attack }
    MapInteractionPack --> ToolController
    ToolController ..> RtsCommandGizmo : arms
    RtsCommandGizmo --> RtsCommands
    RtsCommands --> IMapPickService : hit test
    CanvasMapPickAdapter ..|> IMapPickService
    RtsCommands --> SelectionChangeRequest : LMB
    RtsCommands ..> EcsSelectionState : reads the selection
    RtsCommands --> EntityOrders : RMB, one order per selected unit
```

```mermaid
sequenceDiagram
    participant U as User
    participant G as RtsCommandGizmo
    participant R as RtsCommands
    participant P as IMapPickService
    participant O as EntityOrders
    U->>G: View ▸ RTS command mode (tool armed, menus off)
    U->>G: LMB on a unit (Shift = add)
    G->>R: Select(xy, additive)
    R->>P: EntityAt(xy)
    R-->>R: publish SelectionChangeRequest
    U->>G: RMB on the ground
    G->>R: Command(xy)
    R->>P: EntityAt(xy) = none
    R->>O: Move(unit, point) for every selected unit
    U->>G: RMB on a hostile
    R->>O: Attack(unit, hostile) for every selected unit
    U->>G: Esc
    G-->>U: tool ends, menus back
```

*What the pictures show that prose hid:* the tool owns **no** state of its own — selection is the map's, orders are
`EntityOrders`', the hit test is the station's pick. It is a router from three mouse gestures to three existing writes.

| ⭐ rule | |
|---|---|
| **hostile** = the clicked unit's `ForceId` differs from the ordering unit's and is not `Neutral` | a friendly or neutral under the cursor is a MOVE to its position (v1) |
| each selected unit gets its own order; a refused one (dead, other side under the side lock) is skipped | the same `EntityOrders` checks the HTTP route makes |
| ⚠ v1 has **no box select** inside the tool | the rubber band is suppressed with the menus; click / Shift-click select only. A box would be a second marquee — deferred, not duplicated |

## 8b. S4 DETAIL — possession and manual drive (`CE-3172` + `CE-3173`, designed `2026-10-11` after the inventory sweep)

📐 **What the inventory measured, and what it decides** *(file:line in the sweep's report, summarised)*:

| fact | where | so |
|---|---|---|
| rank is `Sop 1 · Superior 2 · everything else 3`; a Reaction PAUSES a non-SOP task into `PausedTask`; an order of any other origin DROPS the paused task | `BehaviorOrigin.cs:52`; `BehaviorIngressSystem.cs:238-260`, `:388-401` | `Possession` = rank **4**, and it behaves like a reaction toward the running task (**pause**), never an order (**no drop**); a Reaction over a running Possession is **refused** |
| a reaction resumes the paused task by clearing itself with `Self`, or by finishing (`BrainTickSystem.cs:445-453`) | `BehaviorIngressSystem.cs:131`, `:442` | releasing possession = a **clear with origin Possession that resumes** (the same `ResumePausedTask`) |
| the motion request crosses as `NavigationIntent` (Brain), applied by the bridge only on an `IntentId` change; `KinematicsMode.None` is driven as Direct | `NavigationIntentBridgeSystem.cs:127`, `CarKinematicsSystem.cs:226` | M-1 holds: `NavigationMode.Manual` entered ONCE, and a separate `ManualDrive` component carries the per-frame axes |
| a person's velocity is `fwd × speed` (no lateral); `HumanGait` and `BicycleModel` clamp speed ≥ 0 | `CarKinematicsSystem.cs:410`; `HumanGait.cs:66`; `BicycleModel.cs:34` *(the design's `:179` was wrong)* | the Manual branch is its OWN integrator — autonomous motion is untouched |
| `AimAndFireParams` has no point; `RoePermitsFire` knows no origin; the turret task already aims at `Point` | `AimAndFireExecutor.cs:35`, `:330`; `WeaponTaskDispatcherSystem.cs:53` | M-8 (S4d): a point target + an operator flag in the SAME executor |
| a descriptor joins a group in 11 steps (`dtWeaponTask`, `ed3434b4a`) | `HrotOwnershipGroups`, `NedOwnershipGroupBinding`, `AllDescriptors`, `SharedTranslatorPack` | S4e: `ManualDrive` (Brain) and `PossessedBy` (Brain) descriptors |

```mermaid
classDiagram
    direction LR
    class BehaviorOrigin { <<existing enum>> + Possession = 5, rank 4 }
    class BehaviorIngressSystem { <<existing>> Possession pauses · reactions refused under it · its clear resumes }
    class PossessionSystem { <<NEW, brain owner>> Possess · Release · frames · death releases }
    class PossessedBy { <<NEW component, Brain>> StationNodeId · Mode · Epoch }
    class OperatorInput { <<NEW component, brain-local>> the newest frame by Seq }
    class OperatorControl { <<NEW C# BTree>> ManualControl node }
    class ManualDrive { <<NEW component, Brain>> Forward · Lateral · Steer · Yaw · Gait · Seq }
    class NavigationIntent { <<existing>> Mode = Manual, once }
    class CarKinematicsSystem { <<existing>> + the Manual branch }
    class EntityOrders { <<existing>> refuses a unit another station possesses }
    class PossessRoutes { <<NEW, DebugApiHost>> POST/DELETE entities/ID/possess · POST entities/ID/control }
    PossessRoutes --> PossessionSystem : FDP events
    PossessionSystem --> PossessedBy : the one writer
    PossessionSystem --> OperatorInput
    PossessionSystem ..> BehaviorIngressSystem : AssignBehaviorEvent(OperatorControl, Possession)
    OperatorControl --> ManualDrive : copies the axes
    OperatorControl --> NavigationIntent : Manual, once
    ManualDrive --> CarKinematicsSystem : the muscle reads it
    EntityOrders ..> PossessedBy : C-3
```

```mermaid
sequenceDiagram
    participant S as Station (HTTP / FPS)
    participant P as PossessionSystem (brain owner)
    participant I as BehaviorIngressSystem
    participant C as OperatorControl
    participant K as CarKinematicsSystem (muscle)
    S->>P: PossessRequestEvent{unit, station}
    P->>P: PossessedBy = station (R-4096: refused when ANOTHER live station holds the unit, §8q)
    P->>I: AssignBehaviorEvent(OperatorControl, origin Possession)
    I->>I: the running task → PausedTask
    loop each frame
        S->>P: OperatorControlFrameEvent{seq, forward, lateral, yaw | steer}
        P->>P: OperatorInput = newest seq
        C->>C: ManualDrive ← OperatorInput · NavigationIntent.Mode = Manual (once)
        K->>K: person: R(yaw)·(fwd, lat) · vehicle: throttle + steer, reverse
    end
    S->>P: ReleasePossessionEvent (or the unit dies)
    P->>I: ClearBehaviorEvent(origin Possession)
    I->>I: ResumePausedTask — the earlier task runs again
```

*What the pictures show that prose hid:* **one writer per thing** — `PossessedBy` only `PossessionSystem`, `ManualDrive` only the
`OperatorControl` behaviour (on the brain), the body only `CarKinematicsSystem` (on the muscle). Possession is a behaviour of a
new origin, ⛔ not a switch that turns the brain off (R-270).

| step | builds | its rails |
|---|---|---|
| **S4a** | `BehaviorOrigin.Possession` (5, rank 4): pauses like a reaction, never drops the paused task, refuses reactions over it, its own clear resumes | the ingress suite |
| **S4b** | `ManualDrive` (Brain) + `NavigationMode.Manual` → `KinematicsMode.Manual` + the Manual branch: person body-frame forward/strafe (back and strafe at 60 %), body yaw turned toward `Yaw` at `HumanGait.TurnRate`; vehicle throttle (− brakes, then reverses) + steer at `MaxSteerRate` | the kinematics suite |
| **S4c** | `PossessionSystem`, `PossessedBy`, `OperatorInput`, `OperatorControl`, the three FDP events, HTTP `possess` / `control` / release, `EntityOrders` refuses a unit held by another station | the networkless editor, end to end |
| **S4d** | operator fire: `AimAndFireParams` point + operator flag (no seen-now, no aim time, ROE bypass, C-2) | the combat suite |
| **S4e** | `ManualDrive` + `PossessedBy` descriptors; `Possess` · `Release` · `ControlFrame` interaction cases | the cluster |

⚠ ~~**Deferred, stated:** the navmesh wall check (M-5) lands with S4b only if the muscle's `INavmeshProvider` is reachable there;
otherwise it is its own row.~~ SUPERSEDED — it was reachable (a world singleton); built as `CE-3181`, §13.4. Aircraft (M-4) stay deferred.

## 8c. S4e DETAIL — possession on a cluster (`CE-3172` / `CE-3173`, designed `2026-10-11` from the measured templates)

📐 **Templates measured, both reused unchanged:** a hull component in the Brain group replicated to every node =
`dtWeaponPosture` (ui's WL-6: `AllDescriptors` · `SimDescriptors` · `HrotOwnershipGroups` · `NedOwnershipGroupBinding` · an egress +
ingress translator pair in `SharedTranslatorPack`, the ingress also in `EntityStatesIngressPack` for the pure IG); a request to an
entity this node does not own = the R-221 interaction topic (`InteractionCodecs`: one codec per FDP event, the transport and the
topic do not change).

```mermaid
sequenceDiagram
    participant St as Station node (editor / IG)
    participant Br as Brain node (CGF)
    participant Mu as Muscle node (SimHost)
    St->>St: EntityOrders.Possess → PossessRequestEvent (local bus)
    St->>Br: EntityInteractionRequest{Possess, StationNodeId} (InteractionCodecs.Possess)
    Br->>Br: PossessRequestEvent{IsRemote} → PossessionSystem → PossessedBy, OperatorControl
    Br-->>St: dtPossessedBy (every node — the station learns it holds the unit)
    loop each frame
        St->>Br: EntityInteractionRequest{ControlFrame, seq, axes, aim, trigger}
        Br->>Br: OperatorInput (newest seq) → OperatorControl → ManualDrive, weapon action
        Br-->>Mu: dtManualDrive · dtNavigationIntent (Manual) · dtWeaponTask (a turret)
        Mu->>Mu: CarKinematicsSystem Manual branch · the turret muscle
    end
    St->>Br: EntityInteractionRequest{Release}
    Br-->>St: dtPossessedBy disposed — the task resumes
```

*What the picture shows that the prose hid:* the station never writes the unit — every arrow INTO the brain is a request, every
arrow OUT is replicated state, so the same code runs in the editor (one node) and on a cluster (three).

| new | id | group / case | why |
|---|---|---|---|
| `dtManualDrive` → `EntityManualDrive` | descriptor **128** | Brain (written by `OperatorControl`, read by the muscle) | M-1: per-frame axes cross to the muscle |
| `dtPossessedBy` → `EntityPossessedBy` | descriptor **129** | Brain (`PossessionSystem` the one writer), ingress on the pure IG too | C-3: every station sees who holds a unit; no revoke message |
| `Possess` · `ReleasePossession` · `ControlFrame` | interaction kinds **5 · 6 · 7** | the R-221 topic | after the reserved 2-4; the station's node id rides the payload |
| ⚠ `OperatorInput` | — | never sent | brain-local, filled from the frames |

⚠ **Stated, not hidden:** control frames ride a Reliable/KeepAll topic. M-6's *newest seq wins* makes a late or doubled frame harmless; a
lossy KeepLast topic per station would cut latency under load and is a later tuning, not a correctness change.

## 8d. S5 DETAIL — the FPS station: camera, controls, HUD (`CE-3174`, designed `2026-10-11` after the inventory)

📐 **INVENTORY** — what exists, and what it decides *(queries: `search_graph` `.*(InputProvider|CameraDriver|Hud).*` Class → 5
hits, no camera driver and no HUD exists; grep of `: IInputProvider` → 1 production + 3 test implementers; `AttachMapLayers(` → 5
hosts)*:

| fact | where | so |
|---|---|---|
| the canvas hands the WHOLE input provider to the camera BEFORE any layer, and a consumed input skips every click and context menu | `MapCanvas.cs:253`, `:256-270` | ⭐ **a camera driver that consumes input IS the exclusive focus** — §3.2's separate `PossessionTool` is not needed (rejected below) |
| every map host attaches its 3-D view through ONE function | `MapInteractionPack.AttachMapLayers` (5 callers) | the station layer is attached THERE — no per-host wiring (CE-1033's rule) |
| `MapCameraLayer` writes the scenario camera once the view is still | `MapCameraLayer.cs:149-178` | it must not save while a driver drives (M-9, acceptance "the scenario camera is unchanged") |
| one production input provider; `IInputProvider` has no cursor control | `RaylibInputProvider` | `SetCursorLocked` as a DEFAULT interface member — the test fakes need no change |
| the eye height of a person by posture | `TerrainWorldLosStrategy.EyeHeightFor` + `LogicalStance.Of` | the FPS eye is the same eye perception uses |
| a person vs a vehicle | `VehicleParams.Class == Pedestrian` (`CarKinematicsSystem.cs:327`) | the driver's axes: strafe + yaw, or throttle + steer |
| ammunition lives only on the brain (`WeaponState`, mount children) | no ammo on the wire (`SimDescriptors.cs`) | C-7: a NEW `WeaponAmmo` (Brain group) mirrored from `WeaponState` |
| health already crosses (`dtEntityDamage` → `Health`) | `SimDescriptors.cs:51` | the HUD reads `Health` as is |
| free action ids 255–259 on every lane | `GlobalActionIds.cs` (census) | `Possess` = 255 |

```mermaid
classDiagram
    direction LR
    class ICameraDriver { <<NEW, Vis3D>> Update(cam, dt) · HandleInput(cam, input) bool }
    class MapCamera3D { <<existing>> + Driver }
    class IInputProvider { <<existing>> + SetCursorLocked(bool) default no-op }
    class MapCameraLayer { <<existing>> no save while a driver drives }
    class PossessionStation { <<NEW IMapLayer, every map host>> watches PossessedBy · Enter / Leave FPS · HUD overlay }
    class FpsCameraDriver { <<NEW>> eye on the unit · mouse look · samples WASD, wheel, LMB, V, Esc }
    class EntityOrders { <<existing>> Possess · Unpossess · Control · StationFor }
    class PossessedBy { <<existing, replicated>> }
    class WeaponAmmo { <<NEW component, Brain group>> per mount Ammo · Max }
    class WeaponAmmoMirrorSystem { <<NEW, brain>> WeaponState ⇒ WeaponAmmo on change }
    class MenuOrders { <<existing>> + Possess (255) }
    FpsCameraDriver ..|> ICameraDriver
    MapCamera3D o-- ICameraDriver
    PossessionStation --> FpsCameraDriver : creates on Enter
    PossessionStation ..> PossessedBy : reads
    PossessionStation --> EntityOrders
    FpsCameraDriver --> PossessionStation : frames, release
    PossessionStation ..> WeaponAmmo : HUD reads
    WeaponAmmoMirrorSystem --> WeaponAmmo : the one writer
    MenuOrders --> EntityOrders : Possess
```

*What the picture shows that the prose hid:* the station never decides it is in FPS — it **follows the replicated `PossessedBy`**, so a
possess from the menu or from HTTP lands the same way, and a lost unit leaves FPS by itself. *(⛔ SUPERSEDED `2026-10-28` — R-4096 / C-3′: a take-over by another station no longer exists; the unit stays with its holder, §8q.)*

```mermaid
sequenceDiagram
    participant U as Operator
    participant M as MenuOrders
    participant B as Brain (PossessionSystem)
    participant P as PossessionStation (layer)
    participant D as FpsCameraDriver
    U->>M: unit menu › Possess (FPS)
    M->>B: EntityOrders.Possess (the bus, the interaction topic off-node)
    B-->>P: PossessedBy = this station (replicated)
    P->>P: remember the view (pose, 2-D/3-D) · switch to 3-D · Camera3D.Driver = D
    loop each frame
        D->>D: HandleInput: mouse look · WASD / wheel / LMB · cursor locked
        D->>B: EntityOrders.Control(frame)
        D->>D: Update: eye = unit + eye height, the look
        P->>P: DrawOverlay: crosshair · health · ammo per mount
    end
    U->>D: Esc
    D->>B: EntityOrders.Unpossess
    B-->>P: PossessedBy removed
    P->>P: Driver = null · cursor unlocked · the remembered view restored (never saved)
```

```mermaid
graph TD
    AML[MapInteractionPack.AttachMapLayers — every map host] --> PS[PossessionStation layer]
    AML --> MCL[MapCameraLayer]
    CAN[MapCanvas — every frame] -->|Camera.Update / HandleInput| CAM[MapCamera3D]
    CAM -->|when Driver set| FPS[FpsCameraDriver]
    CAN -->|layer Update / DrawOverlay| PS
    MIP[MapInteractionPack.Build] --> MO[MenuOrders + Possess 255]
    CGF[CgfLogicPack — brain hosts] --> WAM[WeaponAmmoMirrorSystem]
    WAM -->|dtWeaponAmmo| PS
```

*Caption:* every arrow into the station comes from code that already runs on every map host each frame — the canvas and the shared
attach — so there is no host on which FPS could be silently missing.

| new | id | why |
|---|---|---|
| `WeaponAmmo` component | **365** | per mount (up to 4) ammo + max, Brain group |
| `dtWeaponAmmo` → `EntityWeaponAmmo` | descriptor **130** | C-7 |
| `GlobalActionIds.Possess` | **255** | the unit menu item |

**Rejected — one line each:**
- *A separate `PossessionTool` (exclusive gizmo)* — the camera already takes input before every layer (`MapCanvas.cs:253`); a second
  focus owner would duplicate what consuming in the driver does.
- *The station entering FPS from the menu click* — then HTTP possession and take-overs would not show; following `PossessedBy` covers all.

⭐ **As built `2026-11-14` (CE-1464, backend):** following stays, but a unit possessed over HTTP (`POST /entities/{id}/possess`) is marked (`HttpControlledUnits`) and the station SENDS NO frames for it — both senders count their own `seq` and the brain keeps the newest (M-6), so a station sending a frame per rendered frame outran every HTTP frame. The mark clears on `DELETE …/possess` and when the station leaves the unit. Rail `PossessionStationTests.CE1464_…`.
- *A second camera class* — M-9: gizmos, labels and pickers draw only for `MapCamera3D`.
- *Ammo read from the brain's `WeaponState` over HTTP* — a station on another node has no `WeaponState` (C-7).

⚠ **Deferred, stated:** a vehicle's turret-mounted eye (the view from the turret pose) — v1 puts the eye on the hull; the hull-locked
`V` view steers with the mouse as M-3 says. The `(V)` screenshot acceptance needs a windowed run.

## 8e. S6 DETAIL — the operator's weapons: a click is one shot, weapon and ammo keys, the HUD (`CE-1078` · `CE-1079` · `CE-1080`, designed `2026-10-14`, ui)

🔒 **User, `2026-10-14`:** *"when possessing the tank i would expect the turret to try to follow the FPS camera aiming direction and when
i press fire trigger the tank tries aiming to the clicked target and fire once the barrel is aimed … When possessing the soldier having
grenades and rifle, i need to switch the weapon/ammo to use when firing, defaulting to the main weapon; same for tanks - switching between
MG/cannon weapon and for each weapon selecting ammo and see in the HUD what is selected, cycling weapon/ammo using dedicated keys."* —
the leans below: *"approved"*.

📐 **INVENTORY** *(queries: `search_graph .*(Ammo|Round)(Choice|Select|Loadout|Request).*` → 0 production hits; `.*(Weapon|Mount)(Select|Choice|Cycle).*` →
`WeaponChoice`, `WeaponSelectionDecision` — the AI's mount choice only; grep `PickFilter.Terrain` in the station → 1)*:

| fact | where | so |
|---|---|---|
| trigger up ⇒ the turret task is `Track` at the crosshair point — the turret already follows the look | `AimAndFireExecutor.TurretPath` (operator `atPoint`), rail `CE3172` | ⭐ CE-1078 builds on it; no new turret code |
| rounds are granted only WHILE the trigger is held, and the muscle fires only `OnTarget` ⇒ a click shorter than the slew fires nothing | `AimAndFireExecutor.cs:421-433`, `WeaponTaskDispatcherSystem.cs:84` | ⛔ the defect CE-1078 fixes |
| the brain keeps only the NEWEST frame | `PossessionSystem` (`f.Seq <= …Seq ⇒ skip`) | ⛔ a press and release inside one brain tick vanish ⇒ presses travel as COUNTERS |
| the crosshair picks terrain only | `FpsCameraDriver.AimPoint` | ⛔ aiming at a tank aims at the ground behind it (CE-1080) |
| the wheel cycles mounts; mount 0 is the default | `FpsCameraDriver.Mount`, `NextMount` | ✅ kept |
| a mount's rounds: `AmmoLoadout` (≤ 4 types, `Loaded`, `SwitchRemaining` = one reload); only the AI's `AmmoChoice.Choose` switches | `AmmoChoice.cs:108-123` | ⭐ CE-1079 adds the operator's switch beside it (same reload cost — D-I) |
| the HUD mirror carries totals and magazines, no round type | `WeaponAmmo` (`dtWeaponAmmo`) | ⭐ grows (Missiles & Ammo §1 already said it would) |
| `AimAndFireParams` is full (32 bytes) and the operator mode leaves `Target` and `Rounds` unused | `AimAndFireParams.cs` | ⭐ they keep their meaning: the shot's target, and a round cap |

```mermaid
classDiagram
    direction LR
    class FpsCameraDriver { <<existing, grows>> keys 1-4 · F ammo · LMB press = ShotSeq++ and ShotTarget · RMB = CancelSeq++ · pick All, not the own body }
    class OperatorControlFrameEvent { <<existing, grows>> + ShotSeq · CancelSeq · AmmoSeq (bytes, wrap) · ShotTarget (network id) }
    class ControlFrameInteractionPayload { <<wire, appended>> + the same four }
    class OperatorInput { <<existing, grows>> + the same four }
    class OperatorControlBehavior { <<existing, grows>> the LATCH: a new ShotSeq locks target or point, caps the rounds at fired + 1 · AmmoSeq cycles the round · single-shot weapons ignore a held trigger }
    class ManualControlState { <<existing, grows>> seen counters · Pending · PendingTarget · PendingPoint · Cap · ActionId }
    class AimAndFireExecutor { <<existing, grows>> operator: aim at Target when set · Rounds = a cap, never Success · a round switch holds }
    class AmmoChoice { <<existing, grows>> + Cycle(world, mountEntity, steps, reloadS) · Switching(world, mountEntity) }
    class WeaponBrainProfiles { <<existing, grows>> + FiresPerPress(category) }
    class WeaponAmmo { <<existing, grows>> + Load0..3 (the loaded round) · LoadRounds0..3 · Busy (reload / switch bits) }
    class EntityBoxPicker { <<existing>> skips the first-person unit }
    class PossessionStation_Hud { <<existing, grows>> names · loaded round · state · the locked target · the barrel marker }
    FpsCameraDriver --> OperatorControlFrameEvent
    OperatorControlFrameEvent ..> ControlFrameInteractionPayload : off-node
    OperatorControlFrameEvent --> OperatorInput : PossessionSystem
    OperatorControlBehavior ..> OperatorInput : reads
    OperatorControlBehavior *-- ManualControlState
    OperatorControlBehavior --> AimAndFireExecutor : AimAndFireParams
    OperatorControlBehavior ..> AmmoChoice : Cycle
    OperatorControlBehavior ..> WeaponBrainProfiles : FiresPerPress
    AimAndFireExecutor ..> AmmoChoice : Switching, LoadedAmmo
    WeaponAmmo <.. PossessionStation_Hud : reads
```

*What the picture shows that prose hid:* nothing new crosses the brain/muscle line — the latch lives in the OPERATOR BEHAVIOUR (brain), the
executor only learns two meanings it already had room for (a target, a round cap), and the turret muscle is untouched.

```mermaid
sequenceDiagram
    participant D as FpsCameraDriver (station)
    participant P as PossessionSystem (brain)
    participant O as OperatorControl (brain)
    participant X as AimAndFireExecutor (brain)
    participant M as WeaponTaskDispatcher (muscle)
    D->>D: LMB press, pick under the crosshair (a unit or the ground)
    D->>P: frame ShotSeq+1, ShotTarget, Trigger, AimPoint
    P->>O: OperatorInput (newest frame, counters inside)
    O->>O: ShotSeq moved, so Pending, target or point locked, Cap = fired + 1
    loop until the round leaves
        O->>X: Operator, Target = locked, Trigger 1, Rounds = Cap
        X->>M: WeaponTask Engage at the target, grant 1
        M->>M: slew, fire when OnTarget
        M-->>X: WeaponTaskStatus RoundsFired
    end
    X-->>O: RoundsFired reaches Cap
    O->>O: Pending cleared
    O->>X: Target none, Point = crosshair, Trigger = held and automatic
    X->>M: WeaponTask Track at the crosshair (the turret follows the look again)
```

```mermaid
graph TD
    CAN[MapCanvas each frame] -->|Camera.HandleInput| FPS[FpsCameraDriver]
    FPS -->|EntityOrders.Control| BUS[the bus / the interaction topic off-node]
    BUS --> PS[PossessionSystem, Input phase, every brain host]
    PS --> OC[OperatorControl BTree, the possessed unit's root behaviour]
    OC -->|WeaponChannel params| WD[WeaponDispatcherSystem, brain]
    WD --> X[AimAndFireExecutor]
    X -->|EntityWeaponTask| MU[WeaponTaskDispatcherSystem, muscle]
    WAM[WeaponAmmoMirrorSystem, brain] -->|dtWeaponAmmo| HUD[PossessionStation HUD]
```

*Caption:* every box already runs each frame on the hosts that run possession today (§8c) — the change adds no system, so there is no host
on which the latch or the ammo switch could silently not tick.

| decision (✅ user, `2026-10-14`) | rule |
|---|---|
| **D-1 click semantics** | a PRESS locks one shot on what is under the crosshair (a unit is followed as it moves; else the ground point) and fires once the weapon bears; then the turret follows the look again. A new press replaces it; RMB cancels it. Held trigger: automatic weapons (small arms, MG, autocannon, untagged) keep firing at the crosshair; single-shot weapons (tank gun, ATGM, mortar, grenade) fire once per press |
| **D-2 keys** | wheel or `1`–`4` = weapon (mount 0 = the main one, the default) · `F` = the next round of the selected weapon · RMB = cancel the locked shot |
| **D-3 switch cost** | one reload — the AI's rule (D-I); the HUD says `LOADING` |
| ⭐ **barrel heat** *(`CE-1358`, [Weapon Layers §5k](DESIGN_Weapon_Layers.md))* | the weapon line adds `HEAT n%` from 25 %, `OVERHEATED n%` while the gun is held cooling to half |
| **D-4 crosshair** | picks units too (never the own body); the aim point is where the ray meets the unit's box |
| ⭐ **D-8 a takeover loads the general-purpose round** *(`CE-11097`, ✅ user, `2026-12-11`: *"yes, build B, this is what players would expect"*; B = "Load the general-purpose round when a person takes over a tank: AI behaviour and every scenario stay exactly as they are; only a person in the gunner's seat starts on HE-FRAG, and switches to APFSDS himself for a tank." — measured: the M1's loadout is APFSDS 20 / HEAT-MP 10 / HE-FRAG 12 and `AmmoLoadout` loads the FIRST, a dart has no warhead ⇒ no burst ⇒ no breach of a wall)* | when a PERSON takes over the operation of a weapon, its loaded round becomes the loadout's high-explosive blast round (`WarheadKind.HighExplosive`: HE, HE-FRAG, HEI — ⛔ not a shaped charge, not a dart, not a grenade's `Fragmentation`) when it carries one with rounds left; else the loaded round stays. **Once per takeover**, **no reload delay** (a takeover is not a combat switch; `ChosenFor` cleared so an AI that takes the gun back chooses afresh). The player's own `F` (D-2/D-3) is unchanged and counts from there. AI-run weapons are untouched (no `PossessedBy` ⇒ no order). *As built, below.* |
| ⭐ **D-9 a pick by index** *(`CE-11100`, DD-040 D-4 of the gateway, `2026-12-11`; 🔒 user: *"yes, build all three"*)* | a client that lists a weapon's rounds (the gateway's DPS `AmmoEntry.RoundList`) picks one by NUMBER: the control frame appends `RoundPickSeq` (press counter), `RoundPickSlot` (the weapon — the frame's `Mount` numbering, 0 = the main one) and `RoundPickIndex` (the loadout entry). `OperatorControlBehavior` orders it on himself (`OperatorWeaponOrders.PickSeq / PickSlot / PickIndex`, the newest wins); the weapon task applies it with `AmmoChoice.Pick` to the weapon it fires when that is the slot named — ONE reload, as a switch; an out-of-range index, a spent round and the round already loaded are ignored; a pick for another weapon is dropped, never carried to a weapon selected later. HROT's own station keeps `F`/`R` (no key needed). `AmmoSeq` (F) is unchanged; a pick is applied before it in the same frame |

**Rejected — one line each:**
- *A separate operator turret system* — the turret task already slews then fires (WL-3).
- *Fire at once wherever the barrel points* — what the user asked to avoid.
- *The trigger as a level the brain edge-detects* — the brain keeps only the newest frame; a short click is lost (counters survive coalescing and the wire).
- *The latch in the station* — the station cannot see when the round left; the brain can, by the executor's own round count.
- *The AI's `AmmoChoice.Choose` for the operator* — the user chooses the round; `Cycle` shares the switch and its cost.
- *A new params field* — 32 bytes are full; `Target` and `Rounds` already mean "who" and "how many".

**D-8 as built (`CE-11097`, `2026-12-11`, unreal-ig)** — one brain order, one weapon-task application; no new system:

| piece | where | why |
|---|---|---|
| ⭐ THE ONE HOOK — `OperatorControlBehavior.OperateWeaponWith`, on the first frame of every possession (and again whenever `PossessedBy.Epoch` moves): `ws.TakeoverEpoch != PossessedBy.Epoch` ⇒ `OrderWeapon(…, takeovers: 1)` | `OperatorControlBehavior.cs` (`ManualControlState.TakeoverEpoch`, appended) | `PossessionSystem.Possess` is the one place a possession starts for a unit — HROT's own station and the gateway's DPS seats both reach it as a `PossessRequestEvent` — and it stamps `PossessedBy.Epoch` (+1 on a take-over by another station, 1 on a fresh possession; the operator behaviour's state starts fresh with a new assignment). The brain reads its own unit's epoch: nothing cross-entity, no per-station code |
| the ORDER: `OperatorWeaponOrders.Takeovers` (brain) / `AppliedTakeovers` (weapon task), appended to the CE-3511 component | `CombatComponents.cs` | the parallel rule: the brain never writes the weapon; a count, never a one-frame flag; one writer per field |
| the APPLICATION: `AimAndFireExecutor.ApplyOrders` runs it BEFORE his own `AmmoSteps`, so his first `F` counts from the blast round | `AimAndFireExecutor.cs` | the weapon task claims the weapons he controls (Parallel Simulation §18.7) |
| the LOAD: `AmmoChoice.LoadGeneralPurpose(world, mountEntity)` — `IndexOfKind(HighExplosive)`, `Loaded`, `ChosenFor = Null`, `SwitchRemaining = 0` | `AmmoChoice.cs` | an initial-load path (no delay) did not exist — `LoadIndex` / `Cycle` cost a reload; this is the takeover's own |
| scope: the weapon the first frame's `Mount` names (the main gun by default); a later `F` / mount change is the player's | | a gunner who switches weapons is switching, not taking over |
| not covered: an UNCREWED remote-operated weapon (`RemoteOperated`: its controller is the weapon itself, no `PossessedBy`) and the rifle device's man with no loadout | | no person possesses it; unchanged |
| ⚠ the scenario grammar cannot script a gunner's shot (`do: body` frames carry walk / run / use only, no trigger, aim or `F`) nor read the loaded round, so no feature scenario proves this; rails: `TakeoverGeneralPurposeRoundTests` (SimHost), `AmmoChoiceTests.CE11097_*` (Fdp.Toolkits) | | R-4277's "scenario" is not expressible; extending the grammar is a separate piece |

**D-9 as built (`CE-11100`, `2026-12-11`)** — `OperatorControlFrameEvent` / `OperatorInput` / the NED `ControlFrameInteractionPayload` carry the three bytes (appended; `InteractionTransport` both ways; `PossessionSystem.ApplyFrame` copies them); `ManualControlState.RoundPickSeq` is the press counter acted on (zeroed with the others when a new station's frames restart); `AimAndFireExecutor.ApplyOrders` takes the weapon's mount index (`p.Mount`; 0 and auto are the primary) and applies the order after the takeover and before the F steps; `AmmoChoice.Pick` = the guards + `LoadIndex`. ⭐ The control frame's recorded layout hash moved (`0x5F11007E565C7600` → `0x99F1525D5584FEB7`, `PossessionReplicationTests.CE11027_*` updated — R-4301: no recording compatibility). Rails: `TakeoverGeneralPurposeRoundTests.ARoundPick_*` / `TwoPicksInOneTick_*`, `AmmoChoiceTests.CE11100_*`, `InteractionTransportTests` (the pick crosses).

## 8f. S7 DETAIL — the pilot station: fly a plane by looking, the view banks, a flyer's HUD (`CE-1095`, air hand-off U3, designed `2026-10-14`, ui)

🔒 **User, `2026-10-14`:** the air-operations plan *"Approved"* (R-2015) — its U3: *"the pilot station — `ControlScheme.FixedWing`; the camera
follows the body's attitude (bank and pitch) for both flyers (today yaw only); the HUD per scheme (speed, height, heading; later the bomb
cue)"* (HANDOFF_Behaviors_To_Ui_Air_Operations.md U3) → the ui plan → *"Ok go"*.

📐 **INVENTORY** *(read end to end: `PossessionStation.cs`, `FpsCameraDriver`, `MapCamera3D.cs`, `FixedWingModel.Manual`, `RotorcraftModel.Manual`;
Air Operations §6, §6b)*:

| fact | where | so |
|---|---|---|
| the scheme comes from the body's locomotion: Rotorcraft · Wheeled/Tracked ⇒ Vehicle · the rest ⇒ Person — a **FixedWing** body falls to Person (walks, C cycles a stance) | `PossessionStation.cs:354-360` | a fourth scheme |
| the plane's manual model reads the EXISTING frame axes: `Yaw` = the heading looked along, `Vertical` ∈ [−1, 1] = the climb angle asked (× 25°), `Forward` = the throttle, held | `FixedWingModel.Manual` (E5), Air Ops §6b | no wire change: the station only fills the fields |
| the camera has yaw and pitch only; its up vector is derived from them — no roll | `MapCamera3D.cs:86-87, 114-118` | a `Roll` the up vector turns by (FDP `Fdp.Presentation`, cross-lane) |
| the body's attitude is in `SimTransform.Rotation`; `RotorcraftModel.TiltOf(q)` reads its pitch and roll | Air Ops §6 rule, `RotorcraftModel` | the view's bank is read where the model writes it |
| the HUD lists health, weapons, the keys for a person or a vehicle | `PossessionStation.Hud.Lines` | a flyer's lines: speed, height above the ground, heading |

```mermaid
classDiagram
    direction LR
    class FpsCameraDriver { <<existing, grows>> Scheme + FixedWing · HandleInput: a flyer's axes · Place: + camera.Roll }
    class ControlScheme { <<existing enum, grows>> Person · Vehicle · Rotorcraft · + FixedWing }
    class MapCamera3D { <<existing, FDP, grows>> Yaw · Pitch · + Roll · Up turned by Roll }
    class Hud { <<existing, grows>> Lines + FlightLine(speed, height AGL, heading) }
    class OperatorControlFrameEvent { <<existing, unchanged>> Forward · Yaw · Vertical }
    class FixedWingModel { <<existing, backend>> Manual(Yaw, Vertical, Forward) }
    class RotorcraftModel { <<existing, backend>> TiltOf(q) }
    FpsCameraDriver --> ControlScheme
    FpsCameraDriver ..> MapCamera3D : yaw, pitch, roll
    FpsCameraDriver ..> RotorcraftModel : the body's bank
    FpsCameraDriver --> OperatorControlFrameEvent : one a frame
    OperatorControlFrameEvent ..> FixedWingModel : on the muscle
    FpsCameraDriver ..> Hud
```

```mermaid
sequenceDiagram
    participant O as operator (mouse, W / S)
    participant D as FpsCameraDriver (the station)
    participant C as MapCamera3D
    participant M as FixedWingModel.Manual (the muscle)
    O->>D: the mouse moves the LOOK (yaw, pitch), W / S held
    D->>M: frame: Yaw = look yaw, Vertical = look pitch / 25 deg, Forward = W - S
    M->>M: banks toward the look, levels as it comes on, climbs to the angle, holds the throttle
    D->>C: eye on the body, the look's yaw and pitch, Roll = the body's bank
    C-->>O: the horizon tilts as the plane banks into the turn
```

```mermaid
graph TD
    SW[MapViewSwitch / MapCanvas, every map host] --> ST[PossessionStation layer, every map host]
    ST -->|owns while possessed| DRV[FpsCameraDriver]
    DRV -->|OperatorControlFrameEvent, bus to NED| OP[OperatorControlBehavior, the brain]
    OP -->|ManualDrive| AIR[AirMotionModule: FixedWingModel / RotorcraftModel, MuscleGround]
    AIR -->|SimTransform with pitch and roll| DRV
```

*Caption:* the station adds no new message and no new system: the plane's model already reads the frame's axes, so the whole slice is how the
station FILLS them and how its camera SHOWS the body's attitude. ⚠ On a node that only receives the plane, the bank shows only once backend
replicates pitch and roll (`GeoSpatialIngressTranslator` restores the heading only — reported, §6n of the 3-D map design).

| decision (✅ user, `2026-10-14`) | rule |
|---|---|
| **P-1 scheme** | `ControlScheme.FixedWing` for a `FixedWing` body; Person no longer catches it |
| **P-2 controls** | the mouse moves the LOOK, as for everyone; the frame carries `Yaw` = the look's heading, `Vertical` = the look's pitch ÷ 25° (clamped), `Forward` = W − S (the model holds the throttle); no strafe, no stance, no climb keys (the look climbs) |
| **P-3 the view** | the eye on the body (1.5 m above its reference point); the camera looks along the operator's look; its **roll is the body's bank** — for both flyers. ⚠ **Deviation from U3's "bank and pitch":** the camera's PITCH stays the look's, because in mouse-aim the look IS the stick — pitching the view with the nose would chase the aim |
| **P-4 the HUD** | a flyer (plane or helicopter): `SPD 152 m/s  ALT 312 m  HDG 045` (ground speed, height above the ground under it, heading) and its own keys line; the weapons as before |

**Rejected — one line each:** *a stick on the keyboard (pitch / roll keys)* — U3 and B3 chose mouse-aim for a non-expert; *a new frame field
for pitch* — `Vertical` already means it to the model; *the camera locked to the nose* — the aim would be locked too.

**AS-BUILT (`CE-1095`, `2026-10-14`, ui)** — built as the three diagrams above draw it; no box moved. Details they do not carry:

| as-built detail | why |
|---|---|
| `MapCamera3D.Roll` (FDP `Fdp.Presentation`, cross-lane): `Up` is rotated about `Forward`; `Detached` resets it to 0 | the camera had no roll; one property, every map host gets it |
| the bank is `RotorcraftModel.TiltOf(rotation).Roll` for BOTH flyers | the existing decomposition of a body's attitude — no second one |
| `Hud.Lines(…, scheme)`: a flyer's `FlightLine` and its own keys line; the person / vehicle lines unchanged | the scheme picks the lines, so a person's HUD cannot grow flight fields |
| P-3's deviation (the view's PITCH stays the look's) is as argued above | — |

📐 **Rail** `PossessionStationTests.CE1095_*` (the scheme, the frame's axes, the camera's roll, the HUD line) — red-proved twice (the view does
not bank; the plane is a Person).

## 8g. S8 DETAIL — SIGHT or LOCK, the crosshair on the body parts (`CE-1126` · `CE-1127`, designed `2026-10-16`, ui)

🔒 **User, `2026-10-16`:** *"yes, let's use the body part boxes for the crosshair"* · *"for FPS shooter with hand weapons like rifle … it is
natural to shoot in the direction of aim … and letting the ballistics fly the bullet. The locking mode is good for grenade throwing and grenade
launcher and mortar and howitzer and similar. the locking mode should work for buildings and terrain points as well"* · *"locking mode for slow
turrets as well"* · *"Mounted fast weapons: OK"* (a pintle / tripod MG with no turret is SIGHT) · *"RPG-type unguided rockets: SIGHT for
simplicity of the FPS mode"*. The impacts the user asked for in the same exchange are `DESIGN_Visual_Effects.md` §10.

📐 **INVENTORY** *(graph `search_graph` Class `.*BodyPart.*` → `BodyPartHit`, `BodyPartHitResult`; `.*BodyRay.*`, `.*FireMode.*`, `.*AimMode.*` → 0;
`.*Picker.*` → one 3-D entity picker, `EntityBoxPicker`; `IPicker3D` implementations by grep → `TerrainPicker`, `EntityBoxPicker`)*:

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the crosshair meets ONE coarse box per entity (`MinPickHalf` 0.4 m), not the parts a round meets | `EntityBoxPicker.cs:47` → `EntityBodyLayer3D.TryGetBox` | §8e D-4 *"where the ray meets the unit's box"*; Map 3D §3.8 (M17) — the box for SELECTION |
| a round meets a person by `PersonBody` boxes and a vehicle by `VehicleBody` boxes, both generated from the drawing with parity rails | `RaycastSolverSystem.cs:219-262` | hit location HL-1, HL-9, §9 S2 (`CE-3209`, `CE-3211`) |
| that per-entity part test is inline in the solver's parallel loop — no function another caller can use | `RaycastSolverSystem.cs:187-263` | ⛔ searched `docs/` + `.dev/`, none found |
| the 1.5 m `AimPoint.Operator` fallback exists only because the coarse box and the parts disagree | `AimPoint.cs` (`CE-1125`) | §13.7a |
| a press ALWAYS latches (locks the point or unit, waits for the round) | `OperatorControlBehavior.cs:142-150` | §8e D-1 |
| direct-fire rounds fly straight; arc rounds fall and get an arc solve | `BallisticAim.cs:15`, `BallisticsSystem.cs:138`, `FireProcessingSystem.ArcLaunch` | Indirect Fire IF-1 |
| the turret path already slews to a unit or a ground point | `AimAndFireExecutor.TurretPath` | §8e |

```mermaid
classDiagram
    direction LR
    class BodyPartRay { <<new, Fdp.Toolkits Physics>> +TryHit(world, entity, a, b, turretPart, out BodyPartHitResult) bool +HasParts(world, entity) bool }
    class RaycastSolverSystem { <<existing, routed>> narrow phase calls BodyPartRay for persons and vehicles }
    class BodyPartHit { <<existing>> Segment · SegmentTouchesSphere }
    class PersonBody { <<existing>> Boxes(pose) · PoseOf · ScaleOf }
    class VehicleBody { <<existing>> Of · Pose · PartOf }
    class EntityPartPicker { <<new, ui Map3D>> Kind = EntityParts · parts first, the coarse box for a body with no parts · hit point = where the ray meets the part }
    class EntityBoxPicker { <<existing>> Kind = Entities · RTS selection, unchanged }
    class PickFilter { <<existing, grows>> + EntityParts · + Aim = Terrain or EntityParts }
    class MapCamera3D { <<existing>> Pick(pixel, filter) · the cache keys on the filter }
    class FpsCameraDriver { <<existing>> Aim picks PickFilter.Aim · HUD LOCKED ring only in LOCK }
    class OperatorFireModes { <<new, Fdp.Toolkits Combat>> +Of(world, unit, mount, loadedAmmo) Sight or Lock }
    class OperatorControlBehavior { <<existing, grows>> Pending 1 = LOCK (held point or unit) · 2 = SIGHT (the crosshair of each tick) }
    class AimPoint { <<existing, shrinks>> ToUnitFrame · FromUnitFrame · Middle · ⛔ Operator and OnUnitMetres removed }
    RaycastSolverSystem ..> BodyPartRay
    EntityPartPicker ..> BodyPartRay
    BodyPartRay ..> BodyPartHit
    BodyPartRay ..> PersonBody
    BodyPartRay ..> VehicleBody
    MapCamera3D o-- EntityPartPicker
    MapCamera3D o-- EntityBoxPicker
    FpsCameraDriver ..> MapCamera3D : Pick(Aim)
    FpsCameraDriver ..> OperatorFireModes : HUD
    OperatorControlBehavior ..> OperatorFireModes
    OperatorControlBehavior ..> AimPoint
```

*What the picture shows that prose hid:* the crosshair and the bullets reach the SAME parts through ONE function (`BodyPartRay`), so "the
crosshair is on his head" and "the round strikes his head" cannot drift — and the selection box is a separate picker, so RTS clicks keep their
generous box.

```mermaid
sequenceDiagram
    participant D as FpsCameraDriver (station)
    participant C as MapCamera3D
    participant K as EntityPartPicker
    participant O as OperatorControl (brain)
    participant X as AimAndFireExecutor (brain)
    D->>C: Pick(centre, Aim)
    C->>K: TryPick(eye, look)
    K->>K: BodyPartRay per entity, nearest part entered
    K-->>D: the point on the part + network id
    D->>O: frame ShotSeq+1, ShotTarget, AimPoint
    alt LOCK (turret, arc or thrown, guided)
        O->>O: Pending 1, point held in the unit's frame (CE-1125)
        O->>X: Target, Point = FromUnitFrame each tick, Rounds = Cap
    else SIGHT (hand weapon, mount with no turret, unguided rocket)
        O->>O: Pending 2, no target
        O->>X: Point = this tick's AimPoint, Rounds = Cap
    end
    X-->>O: RoundsFired reaches Cap, Pending 0
```

```mermaid
graph TD
    PACK[MapInteractionPack.AttachMapLayers, every map host] -->|Pickers.Add| EBP[EntityBoxPicker, selection]
    PACK -->|Pickers.Add, NEW| EPP[EntityPartPicker, the crosshair]
    CAN[MapCanvas each frame] -->|Camera.HandleInput| FPS[FpsCameraDriver]
    FPS -->|Pick Aim| EPP
    CAN -->|Pick All| EBP
    FPS --> BUS[frame to PossessionSystem, brain]
    BUS --> OC[OperatorControl]
    OC -->|WeaponChannel params| X[AimAndFireExecutor]
    MOD[Physics module, muscle] --> RS[RaycastSolverSystem]
    RS --> BPR[BodyPartRay]
    EPP --> BPR
```

*Caption:* the new picker is added by the SAME attach that adds `EntityBoxPicker`, so no map host can have one without the other; the only
caller that asks `PickFilter.Aim` is the FPS station — every other click still asks `All` and gets the selection box.

| # | decision (✅ user, `2026-10-16`) | rule |
|---|---|---|
| **F-1** | which mode | ⭐ **LOCK** when the weapon is fought through a turret (`UsesTurretTask`'s test: a mount naming a turret the unit has), or is a thrown / arc weapon (category Grenade, Mortar, Howitzer, Bomb, or an `Indirect` warhead), or guided (Atgm, Sam, or `NeedsLock`). **SIGHT** for everything else: hand weapons, a mount with no turret (pintle, tripod MG), an unguided rocket |
| **F-2** | SIGHT | each round goes to the point under the crosshair WHEN IT LEAVES (the frame's `AimPoint`): a press fires one round at once (cooldown permitting), a held trigger on an automatic weapon follows the look. No target, no LOCKED ring |
| **F-3** | LOCK | unchanged from §8e D-1 / `CE-1125`: the press holds the point on a unit (in his frame), a building or the ground, and fires when the weapon bears; RMB drops it |
| **F-4** | the crosshair | the nearest of the terrain and every entity's PARTS (`BodyPartRay` — the round's own test); a body with no parts (an icon unit, an unknown type) keeps its coarse box. The point is where the ray meets the part |
| **F-5** | the fallback | ⛔ `AimPoint.Operator` / `OnUnitMetres` go: the point IS on a part. The middle is used only when a shot names a unit and no point |
| **F-6** | the sight zero | ⏭ not now — direct rounds have no gravity, so a round flown muzzle → crosshair point is a sight zeroed at that range. Filed `CE-1130` |

**Rejected — one line each:**
- *The part test inside `EntityBoxPicker` behind a flag* — one picker would then answer two questions and RTS selection would lose its generous box.
- *A copy of the solver's part test in the ui* — two answers that drift (the reason `PersonBody` is generated from the drawing).
- *SIGHT as "lock with a point only"* — a latched point fires late at where the crosshair WAS; a rifleman expects the round where he looks now.
- *The mode in the station* — the brain owns the latch (§8e); the station only mirrors the mode for its HUD.

**AS-BUILT (`CE-1126`, `CE-1127`, `2026-10-16`, ui)** — the three diagrams hold; the details they do not carry, and one deviation:

| as-built | why |
|---|---|
| ⚠ DEVIATION from F-5: `AimPoint.Operator` STAYS, as *"the point, else the middle"*; only the 1.5 m test and `OnUnitMetres` went | the executor and the station's ring both call it — one rule, now trivial, instead of two inline copies |
| `BodyPartRay.Person` / `.Vehicle` (the solver's narrow phase, its counters kept) and `.TryHit` (one entity, its main turret found by `TurretParts.Find`) | the solver keeps its per-tick turret map; a picker asks per entity |
| `EntityPartPicker`: a body the node does not mark a pedestrian (no `VehicleParams` replicated) but DRAWS as a person is still met by `PersonBody` | what you aim at is what is drawn; the sim's pedestrian test needs a component a viewer may lack |
| `MapCamera3D.Pick`'s cache keys on the FILTER (was "is it a drag") | `Aim` and `All` asked for the same pixel in one frame would have shared an answer |
| SIGHT is `ManualControlState.Pending = 2` (no new field) | the blackboard keeps its size |
| the station's `FireMode` property mirrors the rule; a SIGHT press sets no `ShotPending` | the HUD shows LOCKED only for a held shot |
| ⭐ **`2026-10-28`, `CE-4080` (backend) — the picker tests EVERY drawn entity, so `BodyPartRay` must take a degenerate pose** | live: a Player node died seconds after possessing a tank — the OTHER Player's tank, a replica promoted before its first `WorldPos`, held rotation `(0,0,0,0)` ⇒ `Quaternion.Inverse` = NaN ⇒ `MathF.Sign(NaN)` threw in the slab test. Fixed at the source (the stamp is identity) and in the test (zero / non-finite rotation = identity; non-finite input = a miss). 📄 `designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md` §14 |

## 8h. S9 DESIGN — the FPS "use" key: act on what the crosshair rests on (`CE-1144`, designed `2026-10-16`, ui) — 🔨 BUILDING (`CE-1151`…`CE-1158`: backend §8h.7, behaviors §8h.8+, the station §8h.9 built)

🔒 **User, `2026-10-16`:** *"There should be a key (or keys) that allows acting on stuff aimed at - opening/closing doors, dragging a body,
possessing a vehicle (becoming a driver there) or weapon operator if the standalone or vehicle mounted weapon is clicked - this needs bigger
discussion."* → on the leans U-1…U-7 below: *"approved, but just preliminarily so you write the design where you suggest how to wire it all,
then i will need to think about that , i.e. not ready to built"*. → on the explanation, `2026-10-16`: *"sound good! … pls records into items
and write handoff to the backend node and behavior node to implement"*. ⇒ **build-state of this section: READY-TO-BUILD.** The items and lanes
are §8h.4; the brain → HUD verdict the user asked about is §8h.6.

### 8h.1 INVENTORY — what already exists (measured `2026-10-16`; graph `search_graph` Class `.*Interaction.*`, `.*Executor.*`; grep)

| the design rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| every action the user named is BUILT, as an interaction-channel executor with its own reach, time and networked command | `DoorActionExecutor` (ids 4–8, reach 2 m / 1.5 m, `DoorCommands.cs:82-85`), `PickUpExecutor` / `PutDownExecutor` (9 / 10, 1.5 m), `EmbarkExecutor` / `DisembarkExecutor` (1 / 2) — `BehaviorConstants.cs:111-141`, run by `ActionDispatchModule` (`:50`) | Entity Interactions §1–§7 (R-221, R-224, R-274); Building Interiors §3j |
| the possessed unit's behaviour drives ONLY the weapon channel; nothing writes its `InteractionChannel` | `OperatorControlBehavior.OperateWeapon`; `InteractionChannel` (`ChannelComponents.cs:41`) | §8e — the latch lives in the operator behaviour (brain) |
| the frame has no "use" field; `E` is unused; the crosshair's target id is computed every frame but sent only with a shot | `OperatorControlFrameEvent` (`Possession.cs:60-89`), `ControlFrameInteractionPayload` (`InteractionMessages.cs:57-79`); `FpsCameraDriver.AimTarget` | §8e D-1: presses travel as COUNTERS (a coalesced frame never loses one) |
| a casualty can be picked up only when incapacitated; the carrier cannot shoot while carrying; a stretcher needs a named assistant | `Embarkation.TryEmbark` (`Embarkation.cs:111-134`) | §7.4.8–§7.4.10 C3, C7; §7.5 T4 (R-2017) |
| a driver seat means nothing — the vehicle's brain drives | nothing reads `SeatRole.Driver` | §7.4.4 B5: *"the vehicle's brain drives (crew stay abstract)"* |
| possessing a VEHICLE already works (drive scheme by locomotion; its station gun fires as the vehicle's) | `FpsCameraDriver.Scheme`; `WeaponSystems.ControllerOf` (`WeaponSystems.cs:41-56`) | §8f; Weapon Systems W-H |
| a man in a standalone weapon's Gunner seat controls it; the operator's fire path already accepts its mount index (32+k) — but the station counts only the man's own weapons | `ManWeapon` behaviour; `AimAndFireExecutor.OperatorFire`; `FpsCameraDriver.MountCount` (`PossessionStation.cs:565`) | Weapon Systems §6, §9 WS-6; *"possession of the gunner seat — a later item"* |
| possession is never handed over: one station holds one unit, `Possess` does not release the held one, the station takes the FIRST unit it holds | `PossessionSystem` (`Possession.cs:138-256`) never reads `IsEmbarkedTag`; `EntityOrders.Possess` (`:180`); `PossessionStation.HeldHere` (`:68-81`) | ⛔ searched `docs/` + `.dev/`, no design of a hand-over |

### 8h.2 Diagrams

```mermaid
classDiagram
    direction LR
    class FpsCameraDriver { <<existing, grows>> E press: UseSeq++ · UseTarget = AimTarget · UseVerb (0 = the primary) · hold E: the verb list }
    class OperatorUseActions { <<new, Fdp.Toolkits Behavior>> +For(world, actor, target) UseAction[] · the ONE rule for the HUD prompt and the brain }
    class UseAction { <<new record>> Verb · Label · ActionId · Available · Reason }
    class OperatorControlFrameEvent { <<existing, appended>> + UseSeq · UseVerb · UseTarget }
    class ControlFrameInteractionPayload { <<wire, appended>> + the same three }
    class OperatorInput { <<existing, appended>> + the same three }
    class OperatorControlBehavior { <<existing, grows>> + OperateUse: a new UseSeq starts the chosen action on the InteractionChannel }
    class InteractionChannel { <<existing>> ActiveAction · Params · Status }
    class ActionDispatchModule { <<existing>> runs the interaction executors }
    class DoorActionExecutor { <<existing>> }
    class PickUpExecutor { <<existing>> PutDownExecutor beside it }
    class EmbarkExecutor { <<existing>> DisembarkExecutor beside it }
    class PossessionStation { <<existing, grows>> + the hand-over: Drive / Get out switch the held unit · HUD prompt line · verdict line }
    class EntityOrders { <<existing, grows>> Possess(unit, mode) · a new Fps possession releases this station's other Fps unit }
    class PossessionMode { <<existing enum, grows>> Fps · + Riding: held, task paused, frames ignored }
    class OperatorUseStatus { <<new component, Brain group, dtOperatorUseStatus 141>> UseSeq · ActionId · Outcome · Reason }
    class Embarkation { <<existing, grows>> + CanEmbark: TryEmbark's checks without seating, one rule for both }
    FpsCameraDriver ..> OperatorUseActions : HUD prompt
    FpsCameraDriver --> OperatorControlFrameEvent
    OperatorControlFrameEvent ..> ControlFrameInteractionPayload : off-node
    OperatorControlFrameEvent --> OperatorInput : PossessionSystem
    OperatorControlBehavior ..> OperatorInput : reads
    OperatorControlBehavior ..> OperatorUseActions : decides
    OperatorControlBehavior --> InteractionChannel : writes the action
    ActionDispatchModule ..> InteractionChannel
    ActionDispatchModule --> DoorActionExecutor
    ActionDispatchModule --> PickUpExecutor
    ActionDispatchModule --> EmbarkExecutor
    PossessionStation ..> EntityOrders : Riding then Possess
    OperatorControlBehavior --> OperatorUseStatus : writes the verdict
    PossessionStation ..> OperatorUseStatus : reads, replicated
    OperatorUseActions ..> Embarkation : CanEmbark
    EntityOrders ..> PossessionMode
```

*What the picture shows that prose hid:* nothing new acts on the world — the use key only CHOOSES one of five executors that already have reach,
time and a networked command; the new code is a rule (`OperatorUseActions`), three appended frame fields, and the hand-over in the station.

```mermaid
sequenceDiagram
    participant D as FpsCameraDriver (station)
    participant O as OperatorControl (soldier's brain)
    participant X as interaction executor (brain)
    participant T as target's owner (door / casualty / vehicle)
    D->>D: crosshair on a door, HUD "E Open door"
    D->>O: frame UseSeq+1, UseVerb 0, UseTarget = the door
    O->>O: OperatorUseActions.For(soldier, door), primary = Open
    O->>X: InteractionChannel = Open door, new instance
    O-->>D: OperatorUseStatus UseSeq, Running (replicated, §8h.6)
    X->>X: in reach? (2 m) else Failure
    X->>T: DoorCommandEvent (routed by the interaction topic)
    T-->>D: replicated DoorState, the leaf swings
    O-->>D: OperatorUseStatus UseSeq, Success or Refused + Reason
```

```mermaid
sequenceDiagram
    participant D as PossessionStation (station)
    participant S as soldier's brain
    participant V as vehicle's brain
    D->>S: frame UseSeq+1, target = the BMP, primary = Drive
    S->>V: EmbarkEntityCommand, Role Driver (EmbarkExecutor)
    V-->>D: replicated passenger list, the soldier aboard
    D->>S: Possess mode Riding (his task stays paused - O-2)
    D->>V: Possess mode Fps, remember Rider = the soldier
    Note over D,V: the human now drives and shoots the BMP (crew abstract, B5)
    D->>V: E pressed: Get out
    D->>S: Possess mode Fps (a take-over, the operator behaviour keeps running)
    D->>V: Release (the vehicle's own task resumes)
    D->>S: frame UseSeq+1, verb Get out
    S->>V: DisembarkEntityCommand
```

⭐ **AS-BUILT (`CE-1158`, `2026-10-16`) — the same sequence with the waits the station really makes** (§8h.9). ⛔ The diagram above is
the design; keep it for the intent, build from this one.

```mermaid
sequenceDiagram
    participant D as PossessionStation (station)
    participant O as EntityOrders
    participant S as soldier's brain
    participant V as vehicle's brain
    D->>S: frame UseSeq+1 (sent when E is let go), target = the BMP, verb 0 = Drive
    D->>D: ArmDrive: step AwaitBoard
    S->>V: EmbarkEntityCommand, Role Driver
    V-->>D: replicated IsEmbarkedTag, the soldier in the Driver seat
    D->>O: Possess(soldier, Riding)
    S-->>D: replicated PossessedBy, Riding (step AwaitRiding)
    D->>O: Possess(vehicle, Fps)
    O->>O: release this station's other Fps units (none: he rides)
    V-->>D: PossessedBy on the vehicle, HeldHere = the vehicle
    Note over D: the view stayed in first person throughout (soft leave)
    D->>O: E in the vehicle: Possess(rider, Fps)
    O->>V: Release (the vehicle was this station's other Fps unit)
    S-->>D: PossessedBy Fps, HeldHere = the soldier
    D->>S: his first frame: UseSeq+1, verb 0 = Get out
    S->>V: DisembarkEntityCommand
```

*What the picture shows that the design's hid:* possessing the vehicle as Fps releases the station's other Fps unit (GAP2's fix) — so the
station must WAIT until the soldier's possession replicates as Riding, or it would release him. And Get out needs no explicit release: the
rider's Fps possession lets the vehicle go.

*Caption:* the hand-over is ORCHESTRATED BY THE STATION, after the boarding shows in replicated state, because the soldier and the vehicle can
be owned by different brain nodes — no single brain could move possession between them atomically.

```mermaid
graph TD
    CAN[MapCanvas each frame] -->|Camera.HandleInput| FPS[FpsCameraDriver]
    FPS -->|EntityOrders.Control| BUS[interaction topic off-node]
    BUS --> PS[PossessionSystem, brain host]
    PS --> OC[OperatorControl, the possessed unit's root behaviour]
    OC -->|weapon channel, today| WD[weapon dispatch]
    OC -.->|NEW: interaction channel| AD[ActionDispatchModule, brain host]
    AD --> EX[door / pick-up / embark executors]
    EX --> IT[interaction topic to the target's owner]
    ST[PossessionStation] -.->|NEW: Riding then Possess| EO[EntityOrders]
    OC -.->|NEW: OperatorUseStatus, Brain group| ST
    classDef dead fill:#fdd,stroke:#c00
    GAP1[station weapon list counts only the man's own mounts]:::dead
    GAP2[EntityOrders.Possess does not release the held unit]:::dead
```

*Caption:* the dashed edges are the new wiring; ⚠ the red boxes are measured gaps the slices must close — today a manned ZU-23 never
reaches the operator's weapon keys, and a second `Possess` leaves the station holding two units. ✅ **Both closed by `CE-1158`** (§8h.9):
`PossessionStation.Hud.Slots` lists the controlled weapons after the man's own, and `EntityOrders.Possess(unit, Fps)` releases the station's
other Fps unit.

### 8h.3 Decisions — ✅ PRELIMINARY (user, `2026-10-16`), each open to change

| # | decision | lean |
|---|---|---|
| **U-1** | keys | ⭐ ONE key, `E`, acts on what the crosshair rests on; the HUD names it (*E Open door · E Drag · E Drive BMP · E Man ZU-23*). Holding `E` lists the other verbs (lock / unlock / breach; carry instead of drag). `E` again undoes: put the body down, get out |
| **U-2** | wire | ⭐ three fields appended to the frame / `OperatorInput` / payload: `UseSeq` (a counter, §8e), `UseVerb` (0 = the primary), `UseTarget` (network id). The BRAIN decides with `OperatorUseActions` and writes the action into the `InteractionChannel` — exactly how `OperateWeapon` writes the weapon channel. The station calls the same rule only for its HUD |
| **U-3** | reach | ⭐ out of reach ⇒ the executor refuses; no walk-to. The prompt is greyed past reach — the STATION predicts it from replicated state; the brain's own refusal comes back as `OperatorUseStatus` (§8h.6) |
| **U-4** | driving | ⭐ `E` on a vehicle boards the soldier in its Driver seat; the STATION then releases the soldier and possesses the vehicle, remembering him as the rider; `E` in the vehicle reverses it (possess him, he disembarks). Flyers alike (*Pilot*) |
| **U-5** | weapons | ⭐ a STANDALONE weapon: `E` = take its Gunner seat; possession stays on the soldier and the weapon joins his keys 1–4 (`WeaponSystems.Controlled`, index 32+k — the fire path already takes it). A VEHICLE's weapon: as U-4 (the vehicle fires its station gun; one human drives and shoots, crew abstract). ✅ *(as built, backend `CE-1206`)* `WeaponSystems.CanFire` skips the NeedsGunner gate while the host carries `PossessedBy`; the AI keeps it |
| **U-6** | bodies | ⭐ `E` on an incapacitated man = drag (`PickUp`, Dragged); hold-`E` = carry; `E` again = put down; the HUD says the rifle is slung (C7). Stretchers (two men, T4) not in v1 |
| **U-7** | doors | ⭐ `E` toggles open / closed by the door's replicated state; lock, unlock, breach on hold-`E` |

**Rejected — one line each:** *a key per action* — five keys to remember when the target already says what is possible · *the station
raising the door / embark commands itself* — it would skip the executors' reach and time and the counters' loss-proofing · *walk to the
target* — takes the body away from the operator · *a driver / gunner split now* — crew is abstract by design (B5) · *the brain moving
possession on boarding* — the soldier and the vehicle may live on two brain nodes.

### 8h.4 Items — one per lane-sized piece (`2026-10-16`; handoffs backend · behaviors · ui)

| id | slice | builds | lane | needs |
|---|---|---|---|---|
| `CE-1151` | S9a | the three frame fields end to end: `OperatorControlFrameEvent`, `OperatorInput`, `ControlFrameInteractionPayload`, `InteractionTransport` both ways, `PossessionSystem`'s copy, the Debug API body | backend | — |
| `CE-1152` | S9a | `OperatorUseActions.For` + `UseAction` + `UseReason`; `Embarkation.CanEmbark` (TryEmbark's checks without seating — `TryEmbark` calls it); reads ONLY replicated components | backend | — |
| `CE-1153` | S9a | `OperatorUseStatus` (Brain group) + `dtOperatorUseStatus` = 141 + both translators + ownership mapping + registration on every host | backend | — |
| `CE-1154` | S9a | `OperatorControlBehavior.OperateUse`: a new `UseSeq` ⇒ the rule ⇒ the action on the `InteractionChannel` (doors 4–8, pick up 9 / put down 10); writes `OperatorUseStatus` | behaviors | 1151–1153 |
| `CE-1155` | S9b | standalone weapon: `E` = embark into its Gunner seat; the possessed man fires it through the controlled index (32+k) | behaviors | 1154 |
| `CE-1156` | S9c | `PossessionMode.Riding`: `PossessionSystem` holds the unit, keeps its task paused, ignores frames; a mode change is a take-over | backend | — |
| `CE-1157` | S9c | the operator brain while Riding holds still and stays aboard; `E` on a vehicle = embark Driver / Pilot; Get out = disembark | behaviors | 1154, 1156 |
| `CE-1158` | S9a–c | the station: `E` counter + verb + target, hold-`E` list (O-1), the HUD prompt (local prediction) and the verdict line; the weapon list counts controlled mounts; the hand-over (`EntityOrders.Possess(unit, mode)`, `HeldHere` skips Riding) | ui | 1151–1153, 1156 |

### 8h.5 Open points — ✅ ALL SIX ACCEPTED as leaned (user, `2026-10-16`: *"O-1,2,3,4,5,6 accepted."*)

✅ `2026-10-16`: the user asked for items and handoffs — the section is **READY-TO-BUILD** (§8h.4).

| | the question | lean, if asked |
|---|---|---|
| **O-1** | hold-`E`: a small list near the crosshair, or a radial? | a short list — fewer pixels over the view |
| **O-2** | while the human drives, the soldier's own task resumes aboard — could it order him out (a squad move)? | ✅ pause it — the mark is `PossessionMode.Riding` (`CE-1156`): the station keeps holding the soldier, so his task stays paused by the possession that already pauses it (origin Possession), and frames are not sent to him |
| **O-3** | the vehicle already has an AI driving it: does the human simply take over (its task pauses, as for any possession)? | yes — possession outranks it (origin rank, Q83) |
| **O-4** | two humans board the same vehicle | one station per unit (C-3): the second becomes a passenger, not its driver. ✅ **R-4096 (`2026-10-28`, §8q) makes it a rule for PLAYERS:** the second boards a FREE seat only — never the driver seat a station holds, even when no man sits in it (the vehicle is held) — and only when no player of ANOTHER side holds or sits in the vehicle (`UseReason.OtherSide`) |
| **O-5** | a gunner and a driver as different humans | waits for crew to stop being abstract |
| **O-6** | stretchers / two-man weapons for a human | later: naming the assistant is its own design (T4) |

### 8h.6 The verdict back to the station — the brain runs on CGF, the HUD on the player's node

🔒 User, `2026-10-16`: *"brain is on CGF, HUD is on whatever player node. How can brain action communication with its player node to show
anything on HUD?"*

| the answer rests on | code — how it IS | design basis |
|---|---|---|
| everything the rule reads is already on every node: positions, doors, health, seats, passengers, weapon systems | `HrotSharedComponentRegistry.cs:51` `SimTransform`, `:94` `DoorState`, `:116-129` `PassengerBuffer` / `CarrierSeats` / `CarrierStations` / `WeaponSystemParams` / `IsEmbarkedTag`, `:159` `Health`; the IG calls the same `RegisterAll` (`IgNodeBootstrapper.cs:206`) | Entity Interactions §7.4 (state replicated, commands routed) |
| the reach test is a pure function of two replicated transforms | `OpenDoorExecutor.InReach` (`OpenDoorExecutor.cs:102-108`), static | Building Interiors §3j |
| the executor's verdict stays on the brain: `InteractionChannel` is brain-local and says only `Failure`, never why | `ChannelComponents.cs:41-50` (`Status` only), registered by the cognitive registry, not the shared one; `OpenDoorExecutor.cs:66,76,83,85` | ⛔ searched `docs/` + `.dev/`, no design returns an interaction verdict to a station |
| the precedent for "brain state the HUD needs" is a mirrored Brain-group descriptor | `WeaponAmmoMirrorSystem` → `dtWeaponAmmo` 130 (`WeaponAmmo.cs:10`, `NedOwnershipGroupBinding.cs:116`); `dtPossessedBy` 129 | §8e module diagram (`WAM -->|dtWeaponAmmo| HUD`) |

**Decision — two layers, no new channel:**

1. **Before the press, the station predicts.** It calls the same `OperatorUseActions.For` on its own replicated copy: the prompt, the
   greyed *too far*, *locked*, *seat taken*, *he is not down* are all drawn without asking the brain. The rule may read only replicated
   components; that is the condition that makes the prediction match the brain (`CE-1152`).
2. **After the press, the brain answers in state, not in a message.** The operator behaviour writes `OperatorUseStatus { UseSeq, ActionId,
   Outcome (Running / Done / Refused), Reason }` on the possessed unit (Brain group, `dtOperatorUseStatus` = 141, `CE-1153`), exactly as the
   ammo reaches the HUD. The station shows it when `UseSeq` is its own last press. The effect itself (the leaf swings, the man is aboard)
   arrives through the state that is already replicated.

```mermaid
sequenceDiagram
    participant P as player node (station + HUD)
    participant C as CGF (the soldier's brain)
    P->>P: OperatorUseActions.For on replicated state, prompt "E Open door" or greyed "too far"
    P->>C: control frame UseSeq 7, verb 0, target door (interaction topic)
    C->>C: same rule, then InteractionChannel = Open door
    C-->>P: OperatorUseStatus 7 Running (dtOperatorUseStatus)
    C->>C: executor ends Success or Failure
    C-->>P: OperatorUseStatus 7 Done, or Refused + Reason
    P->>P: HUD line "door opened" / "too far" for 2 s
```

*What the picture shows that prose hid:* the HUD never waits on the brain to draw the prompt — only the verdict line waits, and it waits on
replicated state the station already receives for the ammo.

**Rejected — one line each:** *a reply event from brain to station* — a lost or late event leaves the HUD stale, a counter in state does not ·
*replicate the `InteractionChannel`* — its params and state blobs for every unit, to say one word to one station · *station-only
verdict* — it cannot see the brain's refusals (a door locked a tick earlier, a seat just taken) · *reasons from the executors* — they return
only `Failure`; the rule already knows why an action is unavailable, so `Reason` comes from it (an executor failure after a start is
`Reason = Failed`).

⚠ **Every map host must receive it** — the IG included. 📌 CE-1139 (`2026-10-16`) measured a shared component that never reached the IG;
`CE-1153` checks the new descriptor live on the IG the same way, and CE-1147 / CE-1148 (stance unification, retire "pure IG") remove the cause.

### 8h.7 AS-BUILT — the backend half (`CE-1151`, `CE-1152`, `CE-1153`, `CE-1156`, `2026-10-16`, backend)

Built against §8h.2's diagrams; the class names are the diagram's. Where it differs:

| item | as built | deviation, and why |
|---|---|---|
| `CE-1151` | `UseSeq`, `UseVerb`, `UseTarget` appended to `OperatorControlFrameEvent` (after `IsRemote`), `OperatorInput`, `ControlFrameInteractionPayload` (after `ShotTarget`); both codec directions; `PossessionSystem`'s copy; the Debug API body (`use`, `useVerb`, `useTarget`, documented on `control_entity`) | — |
| `CE-1152` | `OperatorUseActions.For(world, actor, target)` (array, and a `Span<UseAction>` overload for the per-frame HUD) + `UseAction` + `UseVerbKind` + `UseReason`, in `Fdp.Toolkits/Behavior/Possession/OperatorUse.cs`. **Params are carried by a WRITER**: `OperatorUseActions.WriteParams(in UseAction, Span<byte>)` packs `OpenDoorParams` / `PickUpParams` / `EmbarkParams` / `DisembarkParams` exactly as each executor reads them. `Embarkation.CanEmbark` is `TryEmbark`'s check (one private `Check`), and `TryEmbark` now only seats what `Check` allowed | ⚠ **a vehicle's reach is a CONSTANT** (`OperatorUseActions.VehicleReach` = default hull 2 + dismount gap 1.5 + slack 1 = 4.5 m), carried in `EmbarkParams.MaxBoardingRange`: `PhysicsCollider` (the hull radius `Embarkation.BoardingRange` reads) is not registered on the CGF brain, so a radius-based reach would differ between station and brain. A large aircraft may need a reach per type — a later item. ⭐ **O-4 as a rule**: a vehicle offers Drive / Pilot (by `Locomotions.IsAircraft`) AND Board; the free one goes first. Carrying a man ⇒ `Put down` is the primary whatever the crosshair rests on (U-6); aboard ⇒ `Get out` is the only action (U-4) |
| `CE-1153` | `OperatorUseStatus { UseSeq, ActionId, Outcome, Reason }` (component 396, Brain group), `dtOperatorUseStatus` = 141, `EntityOperatorUseStatusEgress/IngressTranslator` (the `dtWeaponAmmo` shape, plus CE-4007's delete-on-wipe), the ownership mapping, `HrotSharedComponentRegistry`, and the pure-IG ingress pack | ⚠ the IG check is by registration and the ingress pack only — not yet seen LIVE on an IG (the cluster run is still owed) |
| `CE-1152` (Drive) | `Drive`/`Pilot` is available only while **the driver seat itself** is free | 📐 measured by its rail: `Embarkation.FreeSeat(Driver)` falls back to a free passenger seat, so `CanEmbark(Driver)` stays `Applied` after the driver sits — the rule checks the seat's role and reports `SeatTaken` |
| `CE-1156` | `PossessionMode.Riding = 2`; `PossessionSystem` drops a frame for a unit held in Riding; Fps ↔ Riding on the same station is the existing take-over (the operator behaviour keeps running) | — |

Rails: `InteractionTransportTests.CE3172_PossessControlRelease…` (the three fields cross unchanged), `PossessionReplicationTests.CE1156_…`
and `.CE1153_…`, `OperatorUseActionsTests` (door, body, vehicle, weapon, params, `CanEmbark` ≡ `TryEmbark`).

### 8h.8 AS-BUILT — the behaviors half, S9a–c (`CE-1154`, `CE-1155`, `CE-1157`, `2026-10-16`, behaviors)

Built against §8h.2's class diagram and the door sequence: `OperatorControlBehavior.OperateUse` runs inside the one `ManualControl` node,
after `OperateWeapon`, in the same shape — a new `UseSeq` ⇒ `OperatorUseActions.For(world, soldier, target)` ⇒ the verb `UseVerb` names ⇒
the action on the `InteractionChannel` with `OperatorUseActions.WriteParams` ⇒ `OperatorUseStatus`. No new executor, no new channel.

| point | as built | deviation, and why |
|---|---|---|
| channel use | the action starts and hands back through the SAME helpers the AI's carry / embark nodes use (`EmbarkNodes.Start` stamps the run's `BehaviorInstanceId`, `OwnsInteraction` reads only OUR action instance, `Release` hands the channel back once the answer is forwarded) | — the DoorNodes rule: a finished action left on the channel would read as the next press's answer |
| verdict | `Running` when the action starts; `Done` (executor Success) or `Refused` + `Failed` (executor Failure after the start); `Refused` + the RULE's reason when the chosen action is unavailable (out of reach, locked, not down, seat taken) — then nothing starts and nothing walks (U-3) | ⭐ a `UseVerb` past the target's list ⇒ `Refused` + `NothingToDo` (the rule offers nothing at that index) |
| target | `UseTarget` resolved through the brain's `NetworkEntityMap`; 0 or unknown ⇒ no target — the rule still offers Put down (carrying) and Get out (aboard), so "E again" works wherever the crosshair rests (U-6) | — |
| repeat press | a press while an earlier use action runs REPLACES it (a new action instance ⇒ the executor starts over) | ⭐ not in §8h.2; the alternative (ignore the press) would swallow the human's intent with no verdict |
| new station | a frame whose `Seq` goes back resets the use counter to 0, as the trigger's does | — |
| buffer | the rule's answer goes to a `[ThreadStatic]` `UseAction[MaxActions]` | `UseAction` carries its label (a string), so it cannot be `stackalloc`ed; a press must not allocate |
| `CE-1155` man a weapon | `E` on a standalone weapon = the rule's *Man* (embark, Role Gunner) through the same `OperateUse`; he is its `ControllerOf`, possession stays on him | 📐 **measured gap, fixed**: the station's controlled index (32+k) reached `AimAndFireExecutor`, which already fires the weapon through it (WS-3), but `OperateWeapon` read the index ON THE MAN (`CombatTkb.MountOf`, `WeaponMountQuery.MountEntity`) ⇒ the weapon's type was lost — an ATGM fired by SIGHT with a held trigger REPEATING, `F` cycled the man's rifle. ⭐ `OperatedMount` resolves a controlled index to the weapon and its mount 0, the executor's own rule |
| `CE-1157` drive, ride, get out | `E` on a vehicle = the rule's *Drive* / *Pilot* (embark, Role Driver); while `Riding` the possession takes his frames, and the operator brain then holds him still, starts nothing, he stays aboard; back in Fps `E` is *Get out* | ⭐ **found writing the rail**: frameless ticks zeroed the last frame number, so a station RESTARTING its frames after the ride (Seq 1, counters from 0) was not seen as new and its first press — `UseSeq` 1, equal to the Drive press — was swallowed. ⭐ `ManualControl` keeps the last frame number when no frame arrives |

Rails (each red-proved by a compiling mutant): `EmbarkNodesTests.CE1154_OneUseOpensAClosedDoor_ASecondClosesIt_…`, `.CE1154_OutOfReach_IsRefusedWithItsReason_…`,
`.CE1154_UseOnAManDown_DragsHim_AndUseAgain_PutsHimDown`, `.CE1154_ANewStationsFirstPress_IsActedOn_…`,
`.CE1155_UseOnAStandaloneWeapon_MansItsGunnerSeat_AndItsControlledMountFiresAsThatWeapon`,
`.CE1157_UseOnAVehicle_DrivesIt_ARiderHoldsStillAboard_AndUseAgain_GetsOut`, `.CE1157_AStationThatRestartsItsFramesAfterTheRide_IsStillHeard`; across nodes
`EntityOrdersAcrossNodesTests.CE1154_AUsePressOnTheStation_TogglesADoorThroughTheBrain_…` (SimHost station → CGF brain → the door's
owner; the verdict on SimHost and on the pure IG — the live IG check `CE-1153` left owed).

### 8h.9 AS-BUILT — the station (`CE-1158`, `2026-10-16`, ui)

Built against §8h.2's diagrams and the ui handoff; the driving sequence as built is the
second sequence diagram in §8h.2. All in `Hrot/Engine/Hrot.Presentation/Map3D/PossessionStation.cs` plus `EntityOrders.Possess(unit, mode)`.

| part | as built | deviation, and why |
|---|---|---|
| ① the press | `FpsCameraDriver` counts `UseSeq`; the frame carries `UseSeq` / `UseVerb` / `UseTarget` | ⚠ **counted when `E` is LET GO**, not pressed: a tap and a hold start the same, so the verb is known only at release. The target is fixed at the press |
| ② hold-`E` | held ≥ `HoldSeconds` (0.3 s) opens the list; the wheel and 1-4 pick a verb (not a weapon) while it is open; `UseVerb` = the picked index in `OperatorUseActions.For`'s list | — |
| ③ the prompt | `Hud.Prompt` — `E  Open door` · `E  Drive BMP-2` (the target's TKB name for Drive / Pilot / Board / Man) · greyed `E  Open door (too far)` with `Hud.ReasonText` | ⚠ **drawn UNDER THE CROSSHAIR, not in `Hud.Lines`** — with the list (O-1: "by the crosshair") and the verdict, it is about what the operator looks at; the bottom-left block (CE-1140) keeps the status |
| ④ the verdict | `OperatorUseStatus` on the held unit, shown when its `UseSeq` is our last press **in this possession**, Done or Refused, for `VerdictSeconds` (2 s) | — |
| ⑤ controlled mounts | `Hud.Slots` — own mounts 0…n-1, then `WeaponSystems.Controlled` as 32+k; keys 1-4 and the wheel walk it; `Hud.Resolve` gives the holder for the ammo, the fire mode and the barrel ring | — |
| ⑥ the hand-over | `ArmDrive` after a Drive / Pilot press; steps `AwaitBoard` (the replicated `IsEmbarkedTag` in a Driver seat) → `Possess(soldier, Riding)` → `AwaitRiding` → `Possess(vehicle, Fps)` → `AwaitVehicle`; `TryGetOut` on `E` or Esc with a rider → `Possess(rider, Fps)` and his first frame carries the Get-out press (`QueueUse`); the view stays in first person between the two units (a soft leave); `HandOverTimeout` 15 s | ⚠ **one wait the design did not draw**: the vehicle is possessed only once the soldier's possession REPLICATES as Riding — possessing it earlier releases him (GAP2's rule). ⚠ **Get out sends no release**: the rider's Fps possession lets the vehicle go. ⭐ **added**: a rider whose vehicle this station no longer drives is released (checked once a second) — possessing someone else from the menu while driving would otherwise strand him held |
| ⑦ orders | `EntityOrders.Possess(unit, mode)`; `Possess(unit)` = Fps (the menu and HTTP call sites unchanged); Fps releases this station's other Fps units, Riding releases nothing; `HeldHere` skips Riding and takes the newest `Epoch` | — |
| ⑧ help | the keys line ends `E use (hold E: more)` | — |

✅ **Joined with `CE-1154` (§8h.8):** every new possession starts the station's counters at 0 (a new `FpsCameraDriver`), exactly as for
`ShotSeq`; the brain resets its use counter when the frame `Seq` goes back (§8h.8 "new station"), so the first press after a hand-over
is acted on.

⭐ **Screenshots** (`Map3DFrameRail.CE1158_V_…`, Xvfb): [prompt](assets/map-3d/fps-use-1-prompt.png) ·
[greyed, too far](assets/map-3d/fps-use-2-greyed.png) · [hold-E list](assets/map-3d/fps-use-3-list.png) ·
[verdict](assets/map-3d/fps-use-4-verdict.png).

⭐ **The cluster run — `2026-10-21` (ui, overnight #33):** `EntityOrdersAcrossNodesTests.CE1158_DriveAndGetOut_FromAnIgStation_AcrossTheCluster`
— a four-node cluster in process (SimHost, IG, ExCon, CGF), ⭐ **a pure IG as the station** (the user's "CGF + IG"), `ua-tank-ammo`: the IG
possesses Rifleman 1 (brained on CGF) · ONE use press (`UseVerb` 0 = the primary, Drive) seats him in the Technical's DRIVER seat on all three
nodes (verdict `Done/Ok` on CGF) · the IG follows ⑥'s hand-over exactly — `Possess(soldier, Riding)`, then, once Riding is back on the IG,
`Possess(vehicle, Fps)` — and keeps its rider · the IG's frames drive the Technical ~3 m on SimHost · Get out: the rider back as Fps (the
vehicle is let go) and ONE press takes him out on SimHost and the IG. ✅ Passes (12 s). ✅ Red-proved in production code: `EntityOrders`
releasing a Riding unit too ⇒ the rider is dropped and the rail fails. With behaviors' `CE1154_…` (a door through the CGF brain, the verdict
on SimHost and the IG) this closes the owed run; ⏳ dragging and manning a ZU-23 across nodes are not in a cluster rail (each is rail-covered
on one node, `CE-1155`).

⚠ **Found on the way — a ruling meeting a verb, NOT a defect:** an **abstract-crew** vehicle has no Driver seat at all — the Bradley
(`NedTkbCatalog.cs:713`, *"six dismounts; the crew stay abstract (R-2009 B5)"*), and the same for any `PassengerSeats(n)` carrier — so
`OperatorUseActions.Vehicle` offers no Drive there and **`E` boards him as a PASSENGER** (measured: seat 0, all six seats Passenger, on every
node). ⭐ **Lean, not built (the user decides):** keep it — the rule is honest about the data — but make the prompt say it (`E  Board M2
Bradley IFV`, which it already does by the verb's label) and let the operator drive such a vehicle by possessing it from the menu, as today.
⚠ What would change the lean: the user wanting `E` on an abstract-crew vehicle to mean "drive it" — then `Drive` there = board as a passenger
+ the same hand-over (Riding, possess the vehicle), a change to `OperatorUseActions.Vehicle` (backend) and no new data.
⚠ **And a rail-writing trap, measured:** `UseVerb` is an INDEX into `OperatorUseActions.For`'s list (`OperatorControlBehavior.cs:164-169`),
not a `UseVerbKind` — sending `(byte)UseVerbKind.Drive` (9) is refused `NothingToDo`.

Rails (`PossessionStationTests`, `CE1158_…`): the tap counts one press with the primary verb and the target · hold-E, 1-4 pick a verb
not a weapon · the prompt for a door (open, closed, locked, far), a man down and standing, a vehicle (near, far) and a weapon, drawn in its
colour · the verdict only for our press, once done or refused, for 2 s · a manned weapon joins the keys as mount 32 · Drive rides the
soldier then drives the vehicle, Get out hands back and his first frame gets out · a second Fps possess leaves one held, a rider is kept.

#### 8h.9a ⭐ `CE-1168` (`2026-10-17`, ui) — a person's HANDS in the weapon list

Backend's B-8 (`CE-3230`, [Civilians §7.9](DESIGN_Civilians_And_Crowd_Control.md)) appends a HANDS mount LAST to every person type
(`PersonHands.Mount()`: `Hands = true`, category `Grenade`, empty until he picks something up — a throw is `FireAtPoint` on it). The
station's weapon list (`Hud.Slots`, §8e) already lists every own mount, so a possessed man now has one more slot; `Hud.WeaponLine` names it
`HANDS` (`Hud.HandsKind`) instead of its category's `GRENADE`. The civilian look's armed rule (`VisualFamilies.IsSoldier`, Civilians §8.6)
skips a hands mount explicitly — it was already unarmed by its category. Rail `PossessionStationTests.CE1168_…`, red-proved.

### 8h.10 ⭐ The hand-over for EVERY station — local and remote (`CE-11041`, `2026-11-23`, ui; build-state: BUILT — as-built below the rails)

🔒 User (via `unreal-ig`, [NOTE_UnrealIg_To_Ui_Remote_Drive_Handover.md](blueprints/batches/NOTE_UnrealIg_To_Ui_Remote_Drive_Handover.md)):
*"Every piece of logic needs to be handled by HROT, so the client just sent what action was selected and the rest must happen from the HROT."*
— then to `ui`: *"yes go ahead with 1 and 3, whatever needed for the unreal lane"* (R-11019).

**Measured (`unreal-ig` live run, `ui` `a36176252`):** a remote player (the gateway's DPS seat) who taps Drive on an empty HMMWV is seated as
its driver (`UseOutcome` Done, role Driver) — and never drives: the three steps of §8h.9 (seat → `Possess(soldier, Riding)` →
`Possess(vehicle, Fps)`) run in `PossessionStation` (`Hrot.Presentation`, `PossessionStation.cs:305-395`), which a remote seat does not have.
The gateway's seat is its own station (`SimNetGateway.HrotHost.HrotPlayerStation` + `PossessionFlow`) and already copies other station rules
(`HudMounts.cs`). **U-4's reason stands:** the station orchestrates from REPLICATED state because the soldier and the vehicle may be owned by
different brain nodes — so the fix is not to move it into a brain, but to make it ONE station-side class every station uses.

**INVENTORY** (`search_graph` Class `.*(Possess|Seat|Station).*` → `PossessionStation`, `PossessionSystem`, `PossessedBy`, `SeatSwitch`,
`CarrierSeats`, `StationClaims` …; grep `ArmDrive`/`StepHandOver`/`HeldByThis`): the hand-over exists ONCE, inside `PossessionStation`
(`ArmDrive`, `TryGetOut`, `StepHandOver`, `ReleaseOrphanRiders`, `HeldByThis`, statics `HeldHere`, `RiderOf`, `InDriverSeat`); it needs only
`EntityRepository`, `NetworkEntityMap`, `EntityOrders` (`Hrot.Common/Orders`) and a clock — nothing of the presentation.

```mermaid
classDiagram
  class DriveHandOver { <<new, Hrot.Common/Orders>> +Arm(soldier, vehicle) +TryGetOut(vehicle) bool +Step(world, dt) +Step HandOverStep +static HeldHere(world, station) +static RiderOf(world, vehicle) +static InDriverSeat(world, soldier, vehicle) }
  class EntityOrders { <<existing, Hrot.Common>> +Possess(id, mode) +Unpossess(id) +StationFor(unit) }
  class PossessionStation { <<existing, Hrot.Presentation>> local screen }
  class HrotPlayerStation { <<existing, gateway>> a DPS seat }
  class PossessionFlow { <<existing, gateway>> +UnitId }
  PossessionStation *-- DriveHandOver : one per station
  HrotPlayerStation *-- DriveHandOver : one per seat
  DriveHandOver ..> EntityOrders
  HrotPlayerStation --> PossessionFlow
  PossessionFlow ..> DriveHandOver : UnitId = HeldHere
```
*Caption: the same class sits in both stations — a remote seat gets the hand-over (and get-out, and the orphan-rider release) by construction;
the gateway's seat must follow `HeldHere` so its `PlayerSlot` reports the VEHICLE after the hand-over.*

```mermaid
sequenceDiagram
  participant C as client (Unreal)
  participant G as HrotPlayerStation (gateway seat)
  participant H as DriveHandOver
  participant O as EntityOrders
  C->>G: ControlFrame UseSeq+1, Verb Drive, target HMMWV
  G->>O: Control(soldier, frame) (as today)
  G->>H: Arm(soldier, HMMWV) (the verb is Drive or Pilot)
  Note over H: AwaitBoard: the soldier shows in the driver seat (replicated)
  H->>O: Possess(soldier, Riding)
  Note over H: AwaitRiding: his PossessedBy reads Riding
  H->>O: Possess(HMMWV, Fps)
  Note over H: AwaitVehicle: HeldHere is the HMMWV
  G-->>C: PlayerSlot.UnitId = HMMWV, OwnUnit of the HMMWV (its M2 fires from the driver, U-5 / CE-1206)
  C->>G: Use in the vehicle (Verb GetOut)
  G->>H: TryGetOut(HMMWV): Possess(rider, Fps), then his Get-out press
```

```mermaid
graph TD
  F1[editor / player frame] -->|PossessionStation.Update, every frame| H1[DriveHandOver.Step, the local station's]
  F2[gateway's HrotHost tick, per seat] -->|HrotPlayerStation step, every gather| H2[DriveHandOver.Step, the seat's]
  H1 --> O[EntityOrders.Possess / Unpossess]
  H2 --> O
  O --> P[PossessionSystem on the brain host]
```
*Caption: who STEPS it each frame — each station steps its own; nothing in a brain does. A seat that never steps it is the bug measured above.*

| # | decision | rejected (one line) |
|---|---|---|
| HO-1 | move the hand-over, unchanged in behaviour, into `DriveHandOver` (`Hrot.Common/Orders`); `PossessionStation` owns one and forwards its existing API | moving it into a brain — breaks U-4 (two owner nodes); a copy in the gateway or the client — two copies drift (`HudMounts` already shows it) |
| HO-2 | the gateway's seat owns one too: it arms it on a Drive / Pilot press and calls `TryGetOut` on a get-out in a vehicle; its `PossessionFlow.UnitId` follows `HeldHere` | a new DPS message for "drive" — the press already says it |
| HO-3 | the lone driver works the vehicle's weapon: **already built** (U-5, `CE-1206` `WeaponSystems.CanFire` skips NeedsGunner while `PossessedBy`); the remote seat gets it from HO-2 | — |

**Rails:** the station's existing hand-over rails (`PossessionStationTests` CE-1158) stay green against the moved class; a `DriveHandOver` rail
drives the three steps from replicated state alone (no presentation); the gateway's seat rail: a Drive press → `PlayerSlot` reports the vehicle,
W moves it, get-out returns the soldier. The `unreal-ig` check script (`scripts/unreal/hrot_drive_check.py`) re-runs the live measurement.

#### 8h.10 AS-BUILT (`CE-11041`, `2026-11-23`, ui)

Built as designed (HO-1); the classes and sequences above are true. The gateway half is `DD-029` in the SimNetGateway repository.

| part | as built | deviation, and why |
|---|---|---|
| `DriveHandOver` | `Hrot/Engine/Hrot.Common/Orders/DriveHandOver.cs`: `Arm`, `TryGetOut`, `Step(dt)` (steps the hand-over, releases orphan riders, once a second), `HeldHere`, `Handing`, `GetOutRider` + `GetOutSent()` (the owner sends the rider's first-frame Get-out press), `Reset()` (a world boundary), `Current` (the step); statics `HeldHere` / `RiderOf` / `InDriverSeat` / `VehicleOf` | ⚠ **`Reset()` added** (not drawn): a seat that outlives a world must forget a hand-over that names entities of the old one. ⚠ the step is `Current` (a property cannot share the name `Step` with the method). ⚠ `SeatSwitch.VehicleOf` (Presentation) is now a one-line forward to `DriveHandOver.VehicleOf`: the orphan-rider rule needs it and Common cannot reference Presentation |
| station identity | every instance method passes the owner's `EntityOrders` to the statics, so `PossessedBy.StationNodeId` is compared with THAT orders' `StationFor` — a seat with its own station number (the gateway's `EntityOrders { Station = … }`) works unchanged; the statics without an orders argument use this node's, as before | — |
| `PossessionStation` | owns one (`_handOver`, over its `_world` and `Orders()`), `Update` calls `Step(dt)`; `ArmDrive` / `TryGetOut` / `Step` (now `DriveHandOver.HandOverStep`) / the statics `HeldHere` / `RiderOf` / `InDriverSeat` are thin forwards, so no caller changed | the rails' enum reference is now `DriveHandOver.HandOverStep` (the nested enum moved with the class — one definition) |
| clock | `DriveHandOver` keeps its own `Clock` (the sum of the `dt` it is stepped with); the 15 s timeout and the 1 s orphan check run against it | — |

Rails: `PossessionStationTests.DriveHandOver.cs` (`CE11041_…`, no station and no presentation: the three steps from replicated state alone, Get out, no-rider Get out, the timeout (not before 15 s), released meanwhile, the orphan rider released / kept, `HeldHere` is this station's unit only) and the station's own `CE1158_…` rails unchanged in meaning.

## 8i. S10 DECISIONS — the look modes, picking up, a vehicle with several weapons (`CE-1204` · `CE-1207` · `CE-1210`, `2026-10-19`, ui) — ✅ all three decided, not yet designed in detail

Filed from the user's live tests (`2026-10-19`). Each item still gets its INVENTORY and UML here before it is built.

| # | decision | basis |
|---|---|---|
| **LK-1** *(`CE-1204`)* | ✅ A PERSON gets the second view mode vehicles already have (§2.2 M-3, `V`): **mouse look** — W/S move him and A/D turn his body; the mouse looks freely within his body twist plus a neck limit; past that limit the body turns with the look, so the view never jams. The locked mode (today's — the mouse IS his heading, M-2) stays, switchable. The drawn upper body twists toward the look (`HumanGait.MaxAimTwist`, CE-3195) and the head turns; a neck limit joins the TKB; a vehicle's look is clamped to its turret / station arc (`TurretSuiteDto`, `CarrierDefDto.TraverseMinDeg`…) | 🔒 User, `2026-10-19`: *"Accepted lean for the person's mouse-look mode."* · ⭐ designed in **§8l** (`2026-10-20`) — ⚠ its LK-2 narrows the reach to the sim's 70° neck, with the user |
| **PK-1** *(`CE-1207`)* | ✅ The operator may PICK UP a lying stone or round (`RoundPickUp`, Civilians §7.10) and TAKE a lying weapon into his Hands station — new verbs in the use list (§8h), the target the nearest lying item within reach of the crosshair (a round has no pick box today). ⭐ A lying pick-up weapon is not offered for possession (`CE-1205`): it cannot fire by itself (Weapon Systems W-D) | 🔒 User, `2026-10-19`: *"Agreed with stone pickup and weapon pickup."* |
| **MW-1** *(`CE-1210`)* | ✅ **SEAT SWITCHING:** a vehicle with several crewed weapons (the UH-60's two door guns) is played by **switching seats**, as in most crew-vehicle games: the driver / pilot seat drives and fires what can be aimed from it (the vehicle's own mounts, a station whose arc holds the crosshair); a **gunner seat** puts the camera at that gun, the look clamped to its arc, keys 1–4 its weapons, while the vehicle's own brain keeps flying / driving its order. ⛔ Rejected: every weapon from the pilot's eye (today) — a side door gun's arc rarely holds the pilot's crosshair | the user's question, `2026-10-19`: *"what to do if we possess a vehicle that has multiple weapon systems, like the UH-60 has the gunner on both sides"* — 🔒 then: *"Seat switching approved, record it."* |

## 8j. S11 DESIGN — zoom, lean keys, the command wheel, team switch, hit feedback (`CE-1211` … `CE-1215`, `2026-10-19`, ui) — build-state: READY-TO-BUILD (the leans and keys approved, `R-1009`)

The first five of [PLAN_Ui_FPS_And_Quick_Wins](blueprints/PLAN_Ui_FPS_And_Quick_Wins.md) §1. ⭐ Almost nothing is new: each item joins the
station to data the sim already has.

### 8j.1 INVENTORY *(2026-10-19 — `search_graph` name `.*(Zoom|Fov|Optic|Magnif|HitMarker|Crosshair|Radial|Wheel.*Menu|PieMenu|TeamSwitch|NextUnit).*` total 337, read: the C# hits; `.*(GroupMember|SquadMember|MemberOf|Subordinat|Hierarchy|Commanded|LeaderOf).*` Class total 36; `.*(OrderCatalog|OrdersFor|OrderMenu|AvailableOrders|OrderOffer).*` total 9; grep for the rest)*

| exists | what it gives | file |
|---|---|---|
| `MapCamera3D.FovyDegrees` (45°) | the zoom is one property | `FDP/Engine/Fdp.Presentation/Vis3D/MapCamera3D.cs:39` |
| `WeaponMountDto.ScopeMagnification` / `ScopeFovDegrees` (CE-3254) | a mount's scope; ⭐ `HeldItems.ScopeUp` — AIMED with it ⇒ the sim sees and identifies × magnification | `WeaponSuiteDto.cs:155`, `HeldItems.cs:84` |
| `WeaponPostureOf.For(reason)` | an executor reporting `Aiming` makes the posture Aimed — the ONE write path (WL-6) | `WeaponPostureOf.cs` |
| `Leans.Set` / `Lean` (CE-3257) | the replicated lean; the drawing follows (CE-1193) | `FDP/Toolkits/Fdp.Toolkits/Combat/Lean.cs` |
| `OperatorControlFrameEvent` → `OperatorInput` → `OperatorControlBehavior` | the frame path; no lean, no aiming bit today | `Possession.cs:65`, `OperatorControlBehavior.cs:85` |
| `OrderMenu.OfferedFor(dis)` · `OrderMenu.Draft(order, units, context)` · `OrderDraft.Send` (CE-2143, CE-2148) | the order vocabulary a unit fulfils, its pick (None / Point / Entity / Several), the send through `EntityOrders` (R-270) | `Hrot.Common/Orders/OrderMenu.cs` |
| `UnitSubordinate { Commander, Designation }` (replicated, `UnitSubordinateTranslator`) | a man's leader; a leader's men are those naming him | `FDP/Engine/Fdp.Core/CommandHierarchy/UnitSubordinate.cs` |
| `EntityOrders.Possess` / `Unpossess`; the station's `Release` | the switch is release + possess | `EntityOrders.cs:180`, `PossessionStation.cs:290` |
| `DetonationNotification { Shooter, Target, HitX…, Damage, Travel }` (on every node, the DIS detonation) | who hit whom, where from | `FDP/Toolkits/Fdp.Toolkits/Combat/DetonationNotification.cs` |
| `RecentShots` (a world singleton a presentation system fills, the bodies read) | the pattern for a per-frame event record | `Hrot.Presentation/Effects/RecentShots.cs` |
| ⛔ none | a radial menu, a hit marker, a damage arc, an FPS zoom | searched as above |

### 8j.2 Claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| aiming through a scope already changes what the sim sees | ✅ `HeldItems.ScopeUp` reads `WeaponPosture.Aimed` + the mount's magnification | ✅ [Defend & Attack §12b](designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md) BR-9 / DA-13 |
| the operator's posture is Aimed only while a weapon action reports aiming | ✅ `WeaponPostureOf` (executor reports); operator fire runs `AimAndFireExecutor.OperatorFire` — ⚠ *(as built, §8j.5)* and it reports Aiming whenever the trigger is up, so a possessed man is ALWAYS Aimed | ✅ WL-6 W-13b (one write path) |
| a lean is one replicated byte the brain owner writes | ✅ `Leans.Set` (owner of `dtLean`) | ✅ Hit Location §13 LN-2 |
| a squad leader's men name him as `Commander` | ✅ `scenarios/demos/platoons-and-vehicles/cc-platoon-bound`: wingmen → their leader, leaders → the platoon leader | ✅ Command Chain (the platoon programme) |
| an order with one Point / Entity / no pick completes from a gesture | ✅ `OrderMenu.Draft` fills the missing field from `OrderContext` | ✅ CE-2148 F6 |
| a hit by a small-arms round raises a `DetonationNotification` with its `Target` on the station's node | ✅ *(measured at build, §8j.5)* `HitResolutionSystem.cs:158` publishes it on the muscle; every other node gets it through `MunitionDetonationIngressTranslator` (`SharedTranslatorPack`) — without travel or damage | ✅ R-1002 (the fire event carries the shot, as DIS) |
| the possessed leader's own command brain does not order his men while he is possessed | ⛔ **assumed** — he runs `OperatorControlBehavior`; ⇒ the wheel orders his MEN directly (no lean depends on his brain) | ⛔ searched §8b / §8h: not stated |

### 8j.3 Diagrams

```mermaid
classDiagram
  direction LR
  class FpsCameraDriver { <<EXISTING, grows>> Zooming · LeanSide · WheelOpen · Tab ⇒ NextUnit }
  class FpsZoom { <<NEW pure>> FovFor(mount) · SensitivityFor(fov) }
  class CommandWheel { <<NEW model>> Items(world, leader) · Pick(angle) · Send(choice, context) }
  class SquadRoster { <<NEW pure>> Next(world, unit, step) }
  class HitFeedback { <<NEW world singleton>> Markers · Arcs · Record(det, me) }
  class HitFeedbackSystem { <<NEW presentation system>> reads DetonationNotification }
  class PossessionStation { <<EXISTING, grows>> DrawOverlay: wheel · marker · arcs · Switch(next) }
  class OperatorControlFrameEvent { <<EXISTING, grows>> + Lean byte · + Aiming byte }
  class OperatorInput { <<EXISTING, grows>> + Lean · + Aiming }
  class OperatorControlBehavior { <<EXISTING, behaviors>> + Leans.Set · + aiming to the weapon action }
  class AimAndFireExecutor { <<EXISTING, backend>> OperatorFire reports Aiming while Aiming }
  class MapCamera3D { <<EXISTING>> FovyDegrees }
  class WeaponMountDto { <<EXISTING>> ScopeMagnification · ScopeFovDegrees }
  class Leans { <<EXISTING>> Set }
  class OrderMenu { <<EXISTING>> OfferedFor · Draft }
  class UnitSubordinate { <<EXISTING, replicated>> Commander }
  class EntityOrders { <<EXISTING>> Possess · Unpossess }
  FpsCameraDriver ..> FpsZoom
  FpsZoom ..> WeaponMountDto
  FpsCameraDriver --> MapCamera3D : FovyDegrees
  FpsCameraDriver ..> OperatorControlFrameEvent : sends
  OperatorControlFrameEvent ..> OperatorInput : Possession ingress
  OperatorInput ..> OperatorControlBehavior
  OperatorControlBehavior ..> Leans
  OperatorControlBehavior ..> AimAndFireExecutor
  FpsCameraDriver --> CommandWheel
  CommandWheel ..> OrderMenu
  CommandWheel ..> UnitSubordinate : his men
  FpsCameraDriver ..> SquadRoster
  SquadRoster ..> UnitSubordinate
  PossessionStation ..> EntityOrders : switch
  HitFeedbackSystem --> HitFeedback
  PossessionStation ..> HitFeedback : draws
```
*What the picture shows that prose hid:* four of the five items add NO sim concept — zoom is a camera property fed by the TKB's scope,
the wheel is the existing order vocabulary at the crosshair, the switch is release + possess, the hit feedback reads an event every
node has. ⭐ Only the LEAN and the AIMING bit cross the wire, and both land on writers that exist (`Leans.Set`, the posture's one path).

```mermaid
sequenceDiagram
  participant K as keys / mouse
  participant D as FpsCameraDriver
  participant C as MapCamera3D
  participant B as brain node: OperatorControlBehavior
  participant X as AimAndFireExecutor
  participant H as HitFeedbackSystem
  participant S as PossessionStation
  K->>D: RMB held · Q / E held
  D->>C: FovyDegrees = FpsZoom.FovFor(mount)
  D->>B: frame { Aiming = 1, Lean = Left }
  B->>B: Leans.Set(unit, LeanLeft)
  B->>X: operator action, Aiming
  X->>X: report Aiming ⇒ posture Aimed ⇒ ScopeUp (the sim sees × magnification)
  Note over H: every frame, on the station's node
  H->>H: DetonationNotification: Shooter = me ⇒ marker · Target = me ⇒ arc toward −Travel
  S->>S: DrawOverlay: marker at the crosshair, arcs at the edge
  K->>D: hold T
  D->>S: wheel open: CommandWheel.Items(leader)
  K->>D: release on "Move here"
  D->>D: OrderMenu.Draft(Move, his men, crosshair point).Send
  K->>D: Tab
  D->>S: Switch(SquadRoster.Next(unit))
  S->>S: EntityOrders.Unpossess(me) · Possess(next)
```
*What the picture shows that prose hid:* the zoom and the lean change the camera AT ONCE on the station's node but reach the sim
through the frame — the drawn lean (CE-1193) and the sim's eye move together because both read the replicated `Lean`, never the key.

```mermaid
graph TD
  MAP[MapCanvas: every map host with 3-D] -->|ICameraDriver each frame| DRV[FpsCameraDriver: zoom · keys · wheel input]
  MAP -->|IMapLayer.DrawOverlay| ST[PossessionStation: HUD · wheel · marker · arcs]
  PRES[presentation module: EffectSpawnSystem's module, PostSimulation] --> HFS[HitFeedbackSystem]
  DRV -->|OperatorControlFrameEvent| POS[Possession ingress on the BRAIN node]
  POS --> OCB[OperatorControlBehavior: behavior tick]
  OCB --> WD[WeaponDispatcherSystem] --> AAF[AimAndFireExecutor.OperatorFire]
  OCB --> LN[(Lean · dtLean)]
  DRV -->|EntityOrders| ORD[AssignTacticalIntentEvent → the men's brains]
```
*Caption:* who runs it each frame. The station side runs wherever the operator sits (the drivers and layers every 3-D map host already
calls); the lean and the aiming run on the BRAIN node through the existing possession path. `HitFeedbackSystem` must be registered
where `EffectSpawnSystem` is — ⚠ the build checks that this is every host with a station, not just the editor.

### 8j.4 Decisions — ✅ approved

🔒 User, `2026-10-19`, on the key layout below (zoom on the right button, the lock cancel on X, lean on Q / E, use on F, the next round on R, the wheel on T, the switch on Tab): *"Keys approved"*.


| # | item | lean | rejected |
|---|---|---|---|
| **Z-1** | zoom (`CE-1211`) | hold RMB: a scoped mount ⇒ its `ScopeFovDegrees` (6° fallback); no scope ⇒ 30° (iron sights, ≈ 1.5×); mouse sensitivity × fov / 45; ⭐ the frame's `Aiming` bit makes the operator AIMED, so the sim's own scope rule (BR-9) sees what he sees | ⛔ a camera-only zoom — the sim would not identify through the scope he is looking through |
| **Z-2** | the LOCK cancel, today on RMB | moves to **X** | ⛔ keeping RMB — it is the zoom in every shooter |
| **L-1** | lean (`CE-1212`) | hold **Q** / **E** (as in nearly every shooter): `Lean` = left / right while held; prone ignores it (the sim's rule) | ⛔ toggle — a lean held by mistake exposes him |
| **L-2** | the keys that move for it | **use: E → F** · **next round: F → R** | ⛔ lean on Alt+A / Alt+D — two hands on one side of the keyboard while moving |
| **W-1** | command wheel (`CE-1213`) | hold **T**: a ring of the orders his men fulfil whose pick is None, a Point or an Entity (`OrderMenu.OfferedFor` ∩ pick); the mouse picks a sector, release sends `OrderMenu.Draft(order, his men, crosshair point / unit).Send`; an order needing the form is not on the ring; Hold and Move first | ⛔ ordering the leader — he is possessed, his brain is the operator |
| **W-2** | "follow me" | ⏳ not on the ring until an order for it exists (none in the vocabulary today); the stand-in is Move to his own position | ⛔ inventing a behaviour in the ui |
| **T-1** | team switch (`CE-1214`) | **J** / **Shift+J** (🔒 R-3076, `2026-11-05`; ⛔ was Tab — Tab is now the scoreboard only): the next / previous of his squad — his leader, the men naming the same leader, his own men — in network-id order; the one left goes back to his brain (release) | ⛔ any unit of the side — that is the map's job |
| **H-1** | hit marker (`CE-1215`) | a `DetonationNotification` with `Shooter` = the possessed unit and a `Target` ⇒ a white cross at the crosshair for 0.3 s (red when the target is destroyed after it) | ⛔ a marker from the impact puff — it cannot tell a body from a wall |
| **H-2** | damage direction | `Target` = the possessed unit ⇒ a red arc at the screen's edge toward the shot's origin (−`Travel`, else the shooter), fading over 2 s, the thicker the more damage | ⛔ a full-screen flash — it hides where it came from |

### 8j.5 As built — `CE-1211` zoom (Z-1, Z-2) · `CE-1212` lean (L-1, L-2) · `CE-1213` command wheel (W-1) · `CE-1214` team switch (T-1) · `CE-1215` hit feedback (H-1, H-2) *(`2026-10-19`, ui; the brain line cross-lane — behaviors' `OperatorControlBehavior`, said)*

| what | built | ⭐ deviation / why |
|---|---|---|
| **Z-1 the zoom** | `FpsCameraDriver.Zooming` = RMB held; `Place` sets `MapCamera3D.FovyDegrees` = `FpsZoom.FovFor(world, unit, selected slot)` — a scoped mount's `ScopeFovDegrees` (else `HeldItems.ScopeFallbackFovDegrees` 6°), an unscoped one 30°, a controlled weapon system its mount 0; 45° otherwise and on `Detached`. The look's sensitivity × fov / 45 (`FpsZoom.SensitivityFor`) | ⛔ **no `Aiming` bit on the frame** — 📐 its premise was false: a possessed man is ALREADY Aimed the whole time, because `OperatorFire` reports `Aiming` whenever the trigger is up and `Firing` when it is down (`AimAndFireExecutor.cs:390`, `WeaponPostureOf.For` ⇒ Aimed), so `HeldItems.ScopeUp` (BR-9) already sees through his scope, zoomed or not. ⇒ the zoom is camera-only and the wire is untouched. ⚠ Found with it: the operator path never writes `WeaponPosture.ActiveMount` (only the AI path, `:102`, after the operator return at `:73`), so the sim's scope rule reads the last AI-chosen mount, not the one keys 1–4 picked — a backend gap. ✅ *(closed, backend `CE-1222`)* `OperatorFire` now calls `WeaponPostureOf.SetActiveMount` once it resolves the mount |
| **Z-2 the cancel** | the LOCKED shot's cancel (`CancelSeq`) is **X**; RMB no longer cancels; the HUD says so | — |

| **L-1 the lean** | the station: `FpsCameraDriver.Leaning` = Q held ⇒ left, E ⇒ right, both or neither ⇒ none, a person only; the frame carries it as a LEVEL (`OperatorControlFrameEvent.Lean`, appended — and on `OperatorInput`, `ControlFrameInteractionPayload`, the transport both ways, the debug API's `"lean"`). The brain: `OperatorControlBehavior.ManualControl` calls `Leans.Set` (the one writer of `dtLean`) only when it differs. On release `PossessionSystem.LetGoOfManual` — the invariant site that already stops the body — sets the lean to none | ⭐ a level, not a counter (unlike the presses): a lost frame is healed by the next one. ⭐ The drawn lean (CE-1193) and the sim's eye / profile / boxes all read the replicated `Lean`, so the operator's view and what others see move together. ⭐ Prone: sent anyway, the sim's own rule ignores it (`Leans.SignOf`) |
| **W-1 the wheel** | `CommandWheel` (pure, as §8j.3 drew it): `MenOf` = the living units whose `UnitSubordinate.Commander` is the possessed unit; `Items` = the orders EVERY man fulfils (`OrderMenu.OfferedFor` per man, intersected) that `OneGesture` completes (pick None / Point / Entity, no other `[Required]` field), Hold and Move first, then by name, at most 8; `Pick` = the sector under the cursor (0 up, clockwise; nothing inside 30 px); `Send` = ONE DRAFT PER MAN through the RTS tool's path (`OrderMenu.Draft` with his designations, `EntityOrders.Order`), the crosshair's unit for an Entity pick, its point (`RtsCommands.OrderPoint`, now public — the one conversion) for a Point pick; an incomplete draft is not sent. The driver: T pressed opens it (the ring fixed then), held the mouse moves its cursor (≤ 160 px) and NOT the look, let go sends; `WheelVerdict` (`Move: 2 of 2 men`) under the crosshair for 2.5 s. The station draws a dark disc, the labels on a 130 px ring (the one under the cursor lit), the cursor | ⭐ the order path is the RTS tool's, not a new one (`RtsCommands.Gesture` is the same three lines). ⭐ The ring is fixed when it opens — a man dying mid-hold does not reshuffle the sectors under the cursor. ⚠ W-2 unchanged: no "follow me" until an order exists |
| **T-1 the team switch** | `SquadRoster` (pure): his squad = himself, his leader (`UnitSubordinate.Commander`), the men naming that leader and his own men — alive, with a network id, not held by ANOTHER station (`PossessedBy.StationNodeId` vs `EntityOrders.StationFor`, as `HeldHere`) — in network-id order; `Next(unit, ±1)` wraps, null when alone. J / Shift+J (R-3076; was Tab) ⇒ `PossessionStation.SwitchTo(next)` = ONE `EntityOrders.Possess(id, Fps)` | ⭐ no separate release: `Possess` already releases the station's other Fps unit (C-8, `ReleaseOtherFps`), so the man he leaves goes back to his brain by the existing path. The view follows `PossessedBy` |
| **H-1 / H-2 hit feedback** | `HitFeedback` (beside the world, as `RecentShots`): every `DetonationNotification` naming a target (shooter, target, point, travel, damage, sim time) and every `StrikeNotification` (a blow, at the one struck), kept 3 s. The station: a cross round the crosshair for 0.3 s after the possessed unit hit someone (red when the one hit is down — `CombatLife.IsDestroyed`); a red ring segment (44°) at 38 % of the view's short side toward where each hit on him came from — back along the travel, else toward the shooter (`HitFeedback.FromWhere`), as a bearing relative to the camera (`HitFeedback.ScreenAngle`, raylib's ring degrees) — fading over 2 s, 6–18 px thick with the damage (`HitArcThickness`) | ⭐ **deviation from §8j.3: no `HitFeedbackSystem`** — the effects spawner already reads both events every frame on every map host, so it records them (no second registration that could miss a host — the §8j.3 module-diagram warning). ⭐ **The claim-table row, measured:** a hit on a remote node arrives through `MunitionDetonationIngressTranslator` (in `SharedTranslatorPack`, every node) with Shooter, Target, point and Ammo but **no travel and no damage** (`:111-120`) ⇒ the arc falls back to the shooter's position and a 6 px default. ⭐ A blow is a hit too (rounded out from H-1/H-2): the user's *"a person hit by melee simply goes down"* |
| **L-2 the keys that moved** | **use: E → F** (`UseKeyCode`; the prompt reads `F  Open door`), **next round: F → R** (`NextRoundKey`); the HUD's key line `LMB fire  RMB zoom  X cancel  1-4 / wheel weapon  R ammo  F use (hold F: more)  Q/E lean` | ⚠ §8h's text says *E* for use throughout — historical; the key is `UseKeyCode` |

Rails `PossessionStationTests.CE1211_HoldingRmb_ZoomsToTheScopeOrTheIronSights_AndSlowsTheLook` (red-proved), `CE1078_…_XCancels_…` (the cancel moved), `CE1212_HoldingQOrE_LeansThePerson_AndTheFrameCarriesIt` (red-proved); `EmbarkNodesTests.CE1212_TheOperatorsLean_IsSetByHisBrain_AndGoesWithTheKey_AndWithThePossession` (red-proved); `InteractionTransportTests` (the lean crosses the wire unchanged); `PossessionStationTests.CE1213_HoldingT_OpensTheWheelOnHisMensOrders_AndLettingGoSendsTheSectorToThem` (red-proved); `CE1214_Tab_JumpsToTheNextManOfHisSquad_ShiftTabBack_AndTheManHeLeavesIsReleased` (red-proved); `EffectTests.CE1215_AHitOnSomeone_IsKeptForTheHud_AndItsArcPointsWhereItCameFrom` (red-proved); frame `fps-hit-feedback.png` (`Map3DFrameRail`); the use-key rails and frames (`PossessionStationTests.UseKey`, `Map3DFrameRail` fps-use) press F.

## 8k. S12 DESIGN — spread you can see, compass and friends, the map key, binoculars, when he falls (`CE-1216` … `CE-1220`, `2026-10-19`, ui) — build-state: BUILT `2026-10-19` (§8k.5; the leans and keys approved, `R-1010`)

Plan items #16–#20 of [PLAN_Ui_FPS_And_Quick_Wins](blueprints/PLAN_Ui_FPS_And_Quick_Wins.md). ⭐ As in §8j, almost nothing is new:
each joins the station to data the sim already has.

### 8k.1 INVENTORY *(2026-10-19 — codebase-memory CLI `search_graph` + grep, one read-only sweep over code and `docs/` + `.dev/`; `check_index_coverage` not available on the CLI)*

| exists | what it gives | file |
|---|---|---|
| `HitModel.Sigma(repo, shooter, mount, now)` (public) | THE shot spread, radians: the mount's `DispersionMils` × 2 moving × 2 under fire (5 s) × stance (prone 0.7, crouched 0.85 — CE-2566; and a vertical half of the pattern) × a wounded arm × proficiency — and the OPERATOR's shots use it too (`AimAndFire` → `FireProcessingSystem.cs:175`) | `FDP/Toolkits/Fdp.Toolkits/Combat/HitModel.cs:46` |
| `UnderFire { LastTime }`, stamped on a near miss / a hit | the "under fire" term — ⚠ muscle-local, NOT replicated (`StandardInputs.cs:433`) — ✅ *(closed `2026-10-19`, backend `CE-1223`)* replicated as `dtUnderFire` 156 (Muscle group → every node), a newer stamp sent at most every 0.5 s | `Combat/Components/HitChanceComponents.cs:22` |
| the audio CRACK: a round within 5 m of the ear, once per round (`SoundSources.Round`, `Cracks`) | the station node's own near-miss detection | `Hrot.Presentation/Audio/SoundSources.cs:255` |
| `RecentShots` | the possessed unit's own shots, per mount, on every node | `Hrot.Presentation/Effects/RecentShots.cs` |
| `Hud.FlightLine` (`HDG 045`) | a heading — flyers only | `PossessionStation.cs` `Hud` |
| `EntityInfo { Name, ForceId }` (replicated) · `EntityBodyLayer3D.TopAbove` · `OnScreen` | a name, a side, the top of the drawn body, a projection | `Fdp.Core/Components/EntityInfo.cs` |
| `MapViewSwitch.Set` / `ShowPose`; `MapCamera.FocusOn`; the station's `Enter` / `Leave` keep FPS while `PossessedBy` names the node | the 2-D view, centring, and why a plain `Set(false)` is undone next frame | `MapViewSwitch.cs`, `PossessionStation.cs` |
| `MenuShortcutKeyLayer` is silent while a camera driver is set | the map's M / A / H… shortcuts never fire while possessed | `MenuShortcuts.cs:136` |
| `HeldItems.Set(world, man, Binoculars)` — the one writer, on the brain owner; refused unless `PocketItemsDto.Binoculars`; `BinocularsUp` makes `VisualPerception` see ×2 range | binoculars in the sim — ⚠ only ONE template carries them (`UrbanCombatTkbCatalog.cs:269`), and nothing raises them | `Combat/HeldItems.cs:16` |
| `OrderDesignations` (per station; Target / MapPoint / Route / Area) — filled today by the unit menu's Designate…, read by every order draft (the RTS tool, the command wheel) | designating = one `Set` | `Hrot.Common/Orders/OrderDesignations.cs` |
| `PossessionSystem` releases a dead possessed unit; the station `Leave`s and restores the pre-possession view | today's death: an abrupt cut back to the map | `Possession.cs:206`, `PossessionStation.cs` |
| `HitFeedback` (`CE-1215`) — the last hits on him with their shooter; `SquadRoster` (`CE-1214`) | who killed him; who is left | `Effects/HitFeedback.cs`, `Map3D/SquadRoster.cs` |
| ⛔ none | a sway / recoil / suppression view effect, a compass bar, a name-above-head filter for friends, a map key, a rangefinder, a kill cam, a fade | searched as above |

### 8k.2 Claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the sim already spreads the operator's shots by σ | ✅ `HitModel.Sigma`, `FireProcessingSystem.cs:175` | ✅ Hit model (DA-2, HL-7) |
| a VISUAL sway the sim does not apply would lie | ✅ the sim's deflection is its own low-discrepancy draw (`FireProcessingSystem.cs:175-186`), not the crosshair | ✅ §8g F-4 (the crosshair is where the round goes) |
| `UnderFire` is not on a remote station's node | ⛔ *(SUPERSEDED `2026-10-19`, `CE-1223`: `EntityUnderFireTranslators.cs` replicates it)* ✅ no translator under `Hrot/Network`; `[DataPolicy(NoScenario)]` | ⛔ searched: not stated |
| the map's shortcuts stay silent in the map peek | ✅ `MenuShortcuts.cs:136` keys on `Driver != null`; the peek keeps the driver | — |
| a soldier usually has NO binoculars in the TKB | ✅ one template (`UrbanCombatTkbCatalog.cs:269`) | ⛔ searched: no design names who carries them |

### 8k.3 Diagrams

```mermaid
classDiagram
  direction LR
  class PossessionStation { <<EXISTING, grows>> DrawOverlay: spread ring · edge darkening · compass · friend names · range · fall screen }
  class FpsCameraDriver { <<EXISTING, grows>> recoil kick · M peek · B binoculars · designate }
  class FpsSpread { <<NEW pure>> RingRadiusPx(sigma, fov, viewport) · KickRadians(mount) }
  class Compass { <<NEW pure>> Heading(yaw) · Ticks(heading, width) }
  class FriendMarks { <<NEW pure>> Of(world, me, eye, reach) }
  class FallScreen { <<NEW model>> Killer · Phase fade, choice, killcam }
  class KillCamDriver { <<NEW ICameraDriver>> the shooter's eye toward the body, 3 s }
  class HitModel { <<EXISTING>> Sigma }
  class RecentShots { <<EXISTING>> own shots }
  class SoundSources { <<EXISTING>> Cracks }
  class EntityInfo { <<EXISTING, replicated>> Name ForceId }
  class HeldItems { <<EXISTING>> Set Binoculars }
  class OperatorControlBehavior { <<EXISTING, behaviors>> + HeldItems.Set from the frame }
  class OrderDesignations { <<EXISTING>> Set }
  class HitFeedback { <<EXISTING>> hits on him, the shooter }
  class SquadRoster { <<EXISTING>> Next }
  PossessionStation ..> FpsSpread
  FpsSpread ..> HitModel
  FpsCameraDriver ..> RecentShots : kick
  PossessionStation ..> SoundSources : darkening
  PossessionStation ..> Compass
  PossessionStation ..> FriendMarks
  FriendMarks ..> EntityInfo
  FpsCameraDriver ..> OperatorControlBehavior : frame HeldItem
  OperatorControlBehavior ..> HeldItems
  FpsCameraDriver ..> OrderDesignations : designate
  PossessionStation --> FallScreen
  FallScreen ..> HitFeedback
  FallScreen ..> SquadRoster
  FallScreen ..> KillCamDriver
```
*What the picture shows that prose hid:* only ONE line crosses to the brain — the binoculars request (a frame byte, like the lean);
everything else reads what the station's node already has. The spread ring draws the sim's OWN σ, so the screen never promises an aim
the round will not keep.

```mermaid
sequenceDiagram
  participant S as PossessionStation (station node)
  participant D as FpsCameraDriver
  participant B as brain node
  participant F as FallScreen
  Note over S: every frame
  S->>S: ring = σ(HitModel.Sigma, his mount) at the view's scale
  S->>S: a crack this frame ⇒ darken the edges 0.4 s
  D->>D: his own shot (RecentShots) ⇒ pitch kick, back in 0.15 s
  D->>B: frame { HeldItem = Binoculars } (B held)
  B->>B: HeldItems.Set (refused without binoculars)
  D->>D: LMB with binoculars up ⇒ OrderDesignations.Set(his men, Target or MapPoint)
  Note over S,F: PossessedBy gone and he is destroyed
  S->>F: begin(killer = the last HitFeedback shooter on him)
  F->>F: 1 s fade · "KILLED — by <name>"
  F->>F: J ⇒ a squad mate (SquadRoster from his leader) · K ⇒ kill cam 3 s · Esc ⇒ the map
```
*What the picture shows that prose hid:* today the death RELEASE and the view RESTORE happen in the same frame; the fall screen sits
between them, so it must hold the 3-D view one beat after `PossessedBy` goes — the station's `Leave` is the one place that changes.

```mermaid
graph TD
  MAP[MapCanvas: every map host with 3-D] -->|IMapLayer.DrawOverlay| ST[PossessionStation: ring · darkening · compass · friends · range · fall screen]
  MAP -->|ICameraDriver each frame| DRV[FpsCameraDriver / KillCamDriver]
  AUD[AudioLayer: SoundSources] -.->|Cracks counter| ST
  FX[EffectSpawnSystem] -.->|RecentShots · HitFeedback| ST
  DRV -->|OperatorControlFrameEvent + HeldItem| POS[Possession ingress, BRAIN node] --> OCB[OperatorControlBehavior]
```
*Caption:* ~~the darkening reads the AUDIO's crack detection~~ — ⛔ SUPERSEDED at build (§8k.5): the pass rule is extracted (`RoundPasses`)
and the station keeps its own instance, so the darkening does not depend on the audio being on.

### 8k.4 Decisions — ✅ approved

🔒 User, `2026-10-19`, on the leans S-1…K-1 and the keys M, B, K below: *"Approved"*.

| # | item | lean | rejected |
|---|---|---|---|
| **S-1** | spread (`CE-1216`) | a thin RING round the crosshair, radius = the sim's σ (`HitModel.Sigma` on this node) at the view's scale — it grows when he runs, shrinks crouched / prone / zoomed; ⭐ visual only, because the sim ALREADY spreads his shots by exactly this σ | ⛔ a swaying crosshair — the sim's deflection is its own draw, so a sway would show an aim the round does not keep |
| **S-2** | under fire (`CE-1216`) | a crack (the audio's 5 m pass detection) darkens the screen's edges for 0.4 s, stacking a little; ⚠ the ring's ×2 under-fire term is missing on a remote station (`UnderFire` is muscle-local) — ask backend to replicate it (a timestamp) | ⛔ a blur — hides the target; ⛔ computing "under fire" in the ui — a second rule beside the sim's |
| **S-3** | recoil (`CE-1216`) | his own shot (`RecentShots`) kicks the view's pitch by a weapon-class amount (pistol / rifle / MG / cannon) and returns in 0.15 s — visual only (the spread already models accuracy) | ⛔ a kick that stays — the operator would fight the camera, and the sim does not climb |
| **C-1** | compass (`CE-1217`) | a heading strip at the top (±60°, a tick every 15°, N / NE / E… and the number), every scheme; the flyer's `HDG` line stays | — |
| **C-2** | friend names (`CE-1217`) | the names (`EntityInfo.Name`) of units of HIS side within 50 m, on screen, over their heads (`TopAbove`), small, green; his men brighter | ⛔ the gizmo cards — they show `#net` ids and follow the layer toggles, a debugging view |
| **M-1** | map key (`CE-1218`) | **M** (free in first person; the map's M = Move shortcut is silent while possessed — `MenuShortcuts.cs:136`): the 2-D map centred on him, possession kept, his axes zero (he stops), the map free to pan; **M** again returns to his eyes | ⛔ releasing him — the user's *"and back"* |
| **B-1** | binoculars (`CE-1219`) | hold **B**: the frame asks his brain to raise them (`HeldItems.Set`, a byte like the lean — refused without binoculars, the HUD says so); while up: 10° view (`HeldItems` FOV), the range to the crosshair's point, and **LMB designates** — the unit under it as his men's Target, else the point as their MapPoint (`OrderDesignations`), so the wheel's Attack / Move then go without a pick; ⚠ only one TKB template carries binoculars — ask backend to give them to leaders | ⛔ a free zoom with no item — the sim would not see what he sees (BR-9 again) |
| **K-1** | when he falls (`CE-1220`) | killed: hold the 3-D view, fade 1 s, "KILLED — by <name>" (the last `HitFeedback` shooter on him), then **J** (R-3076; was Tab) a squad mate (`SquadRoster` from his leader), **K** a 3-s kill cam from the shooter's eye, **Esc** the map; knocked DOWN (alive, `EffectState`): the view dims with "DOWN" until he is up | ⛔ the abrupt cut back to the map (today) |

### 8k.5 As built *(`2026-10-19`, ui)*

| what | built | ⭐ deviation / why |
|---|---|---|
| **S-1 the spread ring** (`CE-1216`) | `PossessionStation.SpreadOf` = `HitModel.Sigma(platform, the selected mount, sim now)` on this node (`FpsZoom.PlatformOf` — his own mount or a controlled weapon system's — now shared with the zoom); `SpreadRadiusPx` = tan σ / tan(fov/2) · half the view's height; a thin white circle when ≥ 4 px | — |
| **S-2 the edges darken** (`CE-1216`) | `RoundPasses` — the pass rule EXTRACTED from `SoundSources` (A2: a round within 5 m, once, not his own, not born beside him); the audio plays its crack through it, the station keeps its own instance: each pass adds 0.5 to `Shock` (≤ 1), which fades in 0.4 s; four edge gradients, 18 % of the short side, alpha 170 · `Shock` | ⭐ **deviation from §8k.3:** not the audio's `Cracks` counter — that counts only where a sound plays (audio on, the clip known); one shared rule with two listeners instead, so the darkening needs no audio. ⚠ The ring's ×2 under-fire term stays missing on a remote station until `UnderFire` replicates (`CE-1223`, backend) |
| **S-3 the recoil kick** (`CE-1216`) | `FpsCameraDriver.Kick`: a new own shot in `RecentShots` adds `KickRadians(category)` (small arms 0.012, MG 0.007, autocannon 0.015, tank gun / howitzer 0.04, launchers / mortar 0.025, else 0); it decays e^(−3t/0.15 s); only the CAMERA pitch carries it — his look (`_pitch`, the frame's aim) never moves | ⭐ the first shot seen after he is held does not kick (it predates him) |

| **C-1 the compass** (`CE-1217`) | `FpsCompass.Heading(camera.Forward)` (0 north, clockwise — the flyer HDG's convention) and `Ticks` (±60°, every 15°, N…NW at the 45s); the station draws the strip at the top (≤ 720 px wide) and the heading's 3 digits under it, every scheme | — |
| **C-2 friend names** (`CE-1217`) | `FriendMarks.Of(world, me, eye)` = units of HIS `ForceId` (never Neutral — a civilian marks nobody), alive, named (`EntityInfo.Name`), within 50 m of the eye, nearest first, his own men (`UnitSubordinate.Commander` = him) marked; drawn over the head (`EntityBodyLayer3D.TopAbove` — keyed by `NetworkIdentity`, which every replicated unit has — else a man's 1.9 m) — his men brighter green; ⚠ a PRONE man's name anchors over his origin (his feet), so a close prone friend's name can sit below the view | ⭐ the body layer is the station's own (`MapInteractionPack` passes it) — no new dependency |

| **M-1 the map key** (`CE-1218`) | **M** in first person: ONE still frame (axes 0, trigger up, no lean, the press counters unchanged — the brain keeps the newest frame, so he stops), then `PossessionStation.BeginMapPeek`: `MapViewSwitch.ShowPose` an overhead pose 400 m over him (the 2-D map, centred on him), the cursor freed; the driver STAYS (so the map's M / A / H shortcuts stay silent, `MenuShortcuts.cs:136`, and nothing re-enters first person); the overlay shows only *"M - back to first person"*. The station watches M through the driver's own input while the map is up; **M** ⇒ a non-overhead pose (the 3-D view, placed by the driver), the cursor locked; that frame's M does not reopen the map. Leaving first person, or the menu bringing 3-D back, ends the peek 
 ⭐ **AS-BUILT `2026-10-27` (`CE-1295`, `CE-2316`'s first cause):** the canvas runs the 3-D camera driver's input (M opens the peek) BEFORE its layers' `Update` (the station), and `IsKeyPressed` still reads true there — so the SAME press ended the peek it had begun (a one-frame flash back to 3-D). `BeginMapPeek` now arms `_peekJustBegun`; the station's end check skips the opening frame. One press = one toggle; a held key never repeats (`IsKeyPressed` is an edge). Rail `PossessionStationTests.CE1295_*` in the production frame order. 🔒 Ctrl+M (`CE-1342`) is the 2-D ↔ 3-D key everywhere else; plain M stays Move. ⭐ **`CE-1297` (`2026-10-27`):** Z (prone) is wired and reaches the frame (`CE1143_*`; the user's own `CE-1348` report used Z). What was missing: a unit that cannot change stance (`StanceTransitionSystem` acknowledges the order silently — one declared stance, or the capability lost) showed `STANCE PRONE` and did nothing; the HUD now adds `- PRONE: not for this unit` (`LogicalStance.Refuses`; sim-side capabilities, so silent on a node without them). Rail `CE1297_*` | ⭐ no new view mode: the existing `ShowPose` (an overhead pose IS the 2-D map) |

| **B-1 binoculars** (`CE-1219`) — ⛔ **SUPERSEDED `2026-11-28` (devices S1d-3, D-75): see the STATUS known-rot; the row below is HISTORY** | **B** held (a person) ⇒ the frame's `Binoculars` = 1 (a LEVEL, appended like the lean through `OperatorInput`, the payload, the transport both ways and the debug API's `"binoculars"`); his brain (`OperatorControlBehavior`, cross-lane — said) raises them through `HeldItems.Set` (refused without `PocketItemsDto.Binoculars`) and lowers ONLY its own binoculars when let go; `LetGoOfManual` puts them away with the body. The station: the view narrows to `HeldItems.BinocularsFovDegrees` (10°) only when the sim has them UP (the replicated posture) — never on the key alone; two eyepiece rims, `RANGE <m>` (the eye to the crosshair's point); LMB DESIGNATES instead of firing (trigger up, no shot counted): the unit under the crosshair as his men's `Target`, else the point as their `MapPoint` (`OrderDesignations`, the same values the unit menu stores), the verdict under the crosshair; *"no binoculars"* when he carries none | ⭐ the spread ring is not drawn through the binoculars (no weapon up). ✅ *(backend `CE-1224`)* every LEADER carries them — `HeldItems.Has` grants binoculars to a man whose `UnitSubordinate.Designation` is Commander / SquadLeader / TeamLeader, whatever his type; the pocket flag still grants anyone else |

| **K-1 when he falls** (`CE-1220`) | `PossessionStation.Update`: the held unit gone AND destroyed (`CombatLife.IsDestroyed`) ⇒ `BeginFall`: the first-person driver leaves WITHOUT restoring the view, and `FallScreen` (an `ICameraDriver`) holds the 3-D view where his eyes were; the killer = the last `HitFeedback` shooter on him; the overlay fades dark red over 1 s, *"KILLED - by <name>"* (`EntityInfo.Name`, else "an unseen shooter"), and the choices: **Tab** the first living man of the fallen man's squad (`SquadRoster` — one possession), **K** a 3 s kill cam from the shooter's eye (1.7 m) toward the body, **Esc** the map as it was (`RestoreView`). A release that arrives within 1 s of a hit on him, before his death, waits up to 0.5 s for it (either may replicate first); a plain release leaves at once, as before. Knocked DOWN while held (alive, `Effects.IsKnockedDown`): the view dims, *"DOWN"* | ⭐ no new system: the death is read from what the station already sees (the release, the health, `HitFeedback`) |

Rails `PossessionStationTests.CE1216_TheSpreadRingIsTheSimsSigma_ANearMissShocks_HisShotKicksTheViewAndItSettles`, `CE1220_KilledWhileHeld_TheViewStays_NamesTheShooter_KShowsHim_TabTakesASquadMate_EscTheMap` (red-proved), `CE1220_APlainRelease_LeavesAtOnce_NoFallScreen`, `CE1219_BHeldAsksForTheBinoculars_TheViewNarrowsWhenUp_AndLmbDesignatesForHisMen`, `EmbarkNodesTests.CE1219_BHeld_RaisesHisBinoculars_LettingGoLowersThem_AManWithNoneIsRefused` (both red-proved), `InteractionTransportTests` (the byte crosses the wire), `CE1218_M_OpensTheMapCentredOnHim_HeHoldsStill_AndMBringsTheOperatorBack` (red-proved), `CE1217_TheCompassReadsTheHeading_AndTheNamesAreHisSidesWithin50m` (red-proved), frame `fps-hit-feedback.png` (now with the compass and two names), `AudioTests.CE1216_ARoundPassingTheEar_CountsOnce_NotHisOwn_NotFarOff_NotBornBesideHim` (both red-proved), and the audio's own crack rail `CE1120_…CracksOnce…` through the extraction.

## 8l. S13 DESIGN — a person's switchable mouse look (`CE-1204`, `2026-10-20`, ui) — build-state: BUILT (LK-1 R-1006; ✅ LK-2…LK-7 APPROVED `2026-10-20`, R-1017 — LK-2 narrows LK-1's wording; as-built §8l.5)

🔒 User, `2026-10-20`: *"leans accepted. please keep working on the open points autonomously overnight"*

🔒 User, `2026-10-19`: *"lock view to forward vs. mouse look and WSAD keys steer … switchable. in mouse look the aim/turret following the
mouse, which means the character twisting the body and turning his head into the viewing direction. Mouse look limited by physical limits
(neck/turret — from tkb)"* · *"Accepted lean for the person's mouse-look mode."* (§8i LK-1) · `2026-10-20`: *"yes do CE-1204 design."*

### 8l.1 INVENTORY *(`2026-10-20`; codebase-memory CLI `search_graph` name `.*(ControlFrame|ManualDrive|FreeLook|HullLock|LookLock|MouseLook|AimTwist|HeadYaw|Neck|LookYaw|ViewMode).*`
total 78 — mostly UI view-models matching `ViewMode`, read for the C# hits; then grep `HullLocked|MaxAimTwist|HeadYaw|MaxHeadYaw|TryAimPoint`; the look
design `docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md` read (§1.3, §3.2b); `check_index_coverage` is not reachable through the CLI)*

| piece | where | what it already does |
|---|---|---|
| the station's look | `FpsCameraDriver` (`PossessionStation.cs` — `_yaw`, `_pitch`, `HullLocked`, `V` at :1287) | a VEHICLE: free look by default, `V` locks the view to the hull (the mouse steers). A PERSON: the mouse yaw IS his heading (frame `Yaw`, :1377), A/D strafe |
| the control frame | `OperatorControlFrameEvent` (FDP `Possession.cs`) | carries `Yaw` (the body's heading) and `AimPoint` (the crosshair) SEPARATELY — no new field is needed |
| the brain | behaviors' `OperatorControlBehavior` (:90 `ManualDrive.Yaw = input.Yaw`; :292 a weapon task every tick: `Operator = 1, Point = AimPoint`) | the body follows the frame's yaw; the weapon task aims at the crosshair |
| the posture | `AimAndFireExecutor.OperatorFire` → `SayAt` → `WeaponPostureOf.Report(Aiming, point)` (:346–410) | a possessed man is AIMED at the crosshair every tick, trigger or not |
| the body's turn | `CarKinematicsSystem` Manual branch (:177) → `ManualMotion.Person(…, yawTo = ManualDrive.Yaw)` | in Manual only the frame's yaw turns him — W-14's turn-to-the-aim does not run, so a free look never pulls the body |
| ⭐ the head | backend's `LookFollowSystem` (CE-3252, LD-1/LD-2) | aiming ⇒ `LookState.HeadYaw` = toward the aim off the BODY, clamped ±`LookOf.MaxHeadYaw` (**70°**, a code constant); replicated (`dtLookState`); vision's cone and the map read `LookOf.EyeForward` = body + head |
| the drawn torso | `EntityBodyLayer3D.TryAim` (:478) | an aimed figure twists its upper body toward the posture's aim point, ±`MaxAimTwist` (**75°**, `HumanGait`, the same value as the fire arc W-14a) — on every node |
| ⛔ the drawn head | grep `HeadYaw` in `Hrot.Presentation`: none | the replicated head yaw is NOT drawn — the head turns only as part of the torso twist |
| the fire arc | `BodyAim.HoldsFire` | an AI's aimed round waits while the aim is > 75° off his body; ⭐ the operator's fire never asks (`obeyArc: false` — "he turns the body himself", M-2) |

### 8l.2 Claim table

| the leans rest on | code — how it IS | design — how it was MEANT |
|---|---|---|
| the frame already separates the heading from the aim | ✅ `OperatorControlFrameEvent.Yaw` / `.AimPoint`; `PossessionStation.cs:1377`, :1385 | ✅ §3.2, M-2 |
| a possessed man's posture is aimed at the crosshair each tick | ✅ `OperatorControlBehavior.cs:292` → `AimAndFireExecutor.cs:394` `SayAt(Aiming, point)` | ✅ Weapon Layers W-13b (the weapon brain writes the posture) |
| the head follows the aim, clamped to a 70° neck, on every node | ✅ `LookFollowSystem.cs` (`TryAimPoint` ⇒ `Toward`, `LookOf.MaxHeadYaw`); `dtLookState` | ✅ look design §3.2b (LD-1/LD-2) |
| in Manual nothing but the frame's yaw turns the body | ✅ `CarKinematicsSystem.cs:177–193` | ✅ §6 M-2 |
| the drawn torso twists to the aim within 75° | ✅ `EntityBodyLayer3D.cs:490` | ✅ W-14a (CE-3195) |
| the drawn head does not turn on its own | ✅ no reader of `HeadYaw` in `Hrot.Presentation` | ⛔ searched the look design and §8: no plan to draw it (only an unplayed animation `LookAt*` channel, CE-3010) |
| the neck limit is in the TKB | ⛔ **not**: `LookOf.MaxHeadYaw` is a code constant | ✅ R-1006 / LK-1 ask for it |

### 8l.3 Diagrams

```mermaid
classDiagram
  class FpsCameraDriver {
    <<exists, changed>>
    LookFree : new, toggled by V for a person
    BodyYaw : new, the heading sent while the look is free
    HandleInput() : free look clamps the look to body ± neck, drags the body past it
  }
  class OperatorControlFrameEvent { <<exists, FDP>> Yaw : the heading; AimPoint : the crosshair }
  class OperatorControlBehavior { <<exists, behaviors>> ManualDrive.Yaw = Yaw; AimAndFire Operator at AimPoint }
  class AimAndFireExecutor { <<exists, FDP>> OperatorFire : posture Aimed at the point }
  class WeaponPosture { <<exists, replicated>> Aimed, Point }
  class LookFollowSystem { <<exists, FDP backend>> HeadYaw toward the aim, clamped to the neck }
  class LookOf { <<exists, FDP backend, changed>> HeadLimit(view, e) : new — the TKB neck or 70° }
  class LookState { <<exists, replicated>> HeadYaw }
  class ManualMotion { <<exists>> Person : the body turns to ManualDrive.Yaw }
  class EntityBodyLayer3D { <<exists, changed>> the head part turns by HeadYaw minus the drawn twist }
  class Hud { <<exists, changed>> LOOK FREE (V) }
  FpsCameraDriver ..> OperatorControlFrameEvent : sends
  FpsCameraDriver ..> LookOf : the neck
  OperatorControlBehavior ..> ManualMotion : via ManualDrive
  OperatorControlBehavior ..> AimAndFireExecutor
  AimAndFireExecutor ..> WeaponPosture
  LookFollowSystem ..> WeaponPosture : reads the aim
  LookFollowSystem ..> LookState : writes
  LookFollowSystem ..> LookOf
  EntityBodyLayer3D ..> LookState
  EntityBodyLayer3D ..> WeaponPosture
  FpsCameraDriver ..> Hud
```
*What the picture shows that prose hid:* only the station, the drawn head and one reader of the neck change — the brain, the wire, the
posture and the head are already there, because a possessed man is aimed at his crosshair every tick.

```mermaid
sequenceDiagram
  participant O as operator
  participant S as FpsCameraDriver (his node)
  participant B as OperatorControlBehavior (brain node)
  participant M as muscle (body node)
  participant L as LookFollowSystem (body node)
  participant D as EntityBodyLayer3D (every map host)
  O->>S: V (look free)
  S->>S: BodyYaw = the look's yaw
  O->>S: mouse X
  S->>S: look += dx, clamped to BodyYaw ± neck, past it BodyYaw follows
  O->>S: A or D
  S->>S: BodyYaw turns at the key rate
  S->>B: frame (Yaw = BodyYaw, Lateral 0, AimPoint = crosshair)
  B->>M: ManualDrive.Yaw = BodyYaw (the body turns to it)
  B->>M: AimAndFire(Operator, Point = crosshair)
  M->>M: posture Aimed at the point
  L->>L: HeadYaw = toward the aim off the body, within the neck
  L-->>D: LookState + WeaponPosture replicated
  D->>D: torso twist toward the aim, head by HeadYaw minus the twist
```
*What the picture shows that prose hid:* the look never travels as a look — it travels as the AIM, which every node already turns into a
twist and a head.

```mermaid
graph TD
  AML["AttachMapLayers (the possessing host)"] -->|each frame, while possessing| PS[PossessionStation / FpsCameraDriver]
  BR["brain node (CGF / SimHost)"] -->|each tick| OCB[OperatorControlBehavior]
  GK["GroundKinematicsModule (body node)"] -->|each tick| CKS[CarKinematicsSystem Manual]
  GK -->|each tick, after it| LFS[LookFollowSystem]
  AML2["AttachMapLayers (every map host)"] -->|each 3-D frame| EBL[EntityBodyLayer3D]
```
*What the picture shows that prose hid:* nothing new is registered anywhere — every system that runs is one that runs today.

### 8l.4 Decisions — leans for the user

| id | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **LK-2** *(⚠ narrows LK-1)* | how far the free look reaches | ⭐ **±70° off his body — the sim's own neck (`LookOf.MaxHeadYaw`)**; past it the body follows the look. ⭐ It is inside the 75° torso twist, so his rifle always reaches the crosshair (no new fire rule), and the camera never shows what his eyes cannot (vision's cone = body + head) | the twist PLUS the neck (≈145°, LK-1's wording) — the camera would see 75° past his eyes and past his rifle: it needs a turn-before-the-shot rule and backend's head model widened |
| **LK-3** | the neck limit from the TKB (R-1006) | ⭐ one reader `LookOf.HeadLimit(view, e)` — the type's `Gen.VehicleParameters.HeadYawLimitDeg` (new, 0 = not authored ⇒ 70°), read by `LookFollowSystem` (vision) AND the station, so the two can never disagree. Cross-lane, additive, in backend's FDP file — said in the commit | a ui-side TKB read — two neck values, one for the camera and one for the eyes |
| **LK-4** | the keys | ⭐ **V** toggles a person's look free / locked — the key a vehicle already uses for the same question ("does the mouse turn the body?"). Default: **locked** (today's). In free look: W/S along the body, **A/D turn the body** (120°/s), no strafe; the HUD reads `LOOK FREE (V)`. The choice is kept by the station for the session (across possessions and Tab) | a new key — one more to learn for the same question · free by default — changes what every operator does today |
| **LK-5** | the drawn head | ⭐ the head part turns by `HeadYaw` − the drawn torso twist, so every node shows where his eyes point — also for the AI's ordered looks and glances (LD-3), which today turn nothing visible | a head turn only for possessed men — the AI's looks would stay invisible |
| **LK-6** | a vehicle's look and its weapon's arc | ⭐ not in this item: clamping a look to a turret or station arc IS the gunner seat (`CE-1210`, MW-1) — designed there, one clamp | clamp the driver's free look now — a driver looks round regardless of the gun |
| **LK-7** | the fire rule in free look | ⭐ none new: the look stays within the twist (LK-2), and the operator's fire keeps `obeyArc: false` | a hold while the body turns — needed only if LK-2 were 145° |

⇒ ✅ **Ruled `2026-10-20` (R-1017)** — LK-2…LK-7 as leaned. Build size once ruled: the station (~60 lines) + the
head drawing + `HeadLimit` and its TKB field; rails in the station's suite (`PossessionStationTests`), the figure suite and backend's look suite.

### 8l.5 AS-BUILT (`2026-10-20`, ui) — build-state: BUILT

| design said | built | why / note |
|---|---|---|
| `LookFree` / `BodyYaw` on the driver | ✅ `FpsCameraDriver.LookFree` (a person only) reads ⭐ **`PossessionStation.PersonLookFree`** — the choice lives on the STATION, so a new driver (a possession, Tab, Get out) keeps it; `BodyYaw` = `_bodyYaw` while free, else the look | LK-4 "kept by the station" |
| the mouse clamps the look, dragging the body | ✅ `FpsCameraDriver.DragBody(body, look, neck)` — the look moves freely, the body follows only past the neck; the neck is `LookOf.HeadLimit(world, unit)` | ⚠ the look is never clamped — the body is dragged instead, so the mouse never "hits a wall" |
| A/D turn the body at 120°/s | ✅ `FreeLookTurnRate`; ⭐ **the view turns WITH him** (body and look both turn, the head's offset kept) | as a shooter's free look does — a world-fixed look would swing out of the neck and drag him back at once. Not stated in LK-4; chosen here |
| V locks it back | ✅ the body turns to the look (`_bodyYaw = _yaw`) — the frame's heading becomes the look's | not stated in LK-4 |
| the HUD | ✅ `Hud.LookFreeLine` "LOOK FREE (V)" (amber) + the keys line "W/S move  A/D turn … V lock look"; locked: "… V free look" | |
| `LookOf.HeadLimit` + `HeadYawLimitDeg` | ✅ `VehicleParametersDto.HeadYawLimitDeg` (0 ⇒ 70°); `LookOf.HeadLimit(view, e)` (the type via `CombatTkb.TryGetTemplate`); `LookFollowSystem` clamps with it (`Toward(…, neck)`, the 3-arg overload kept at 70°) | ⚠ **cross-lane: backend's FDP files** `LookState.cs`, `LookFollowSystem.cs`, `VehicleParametersDto.cs` — additive. No authored type sets it yet |
| `MotionPose.HeadTurn` | ✅ the `FaceOn.Front` part turns about its own vertical axis (through its centre) before the torso's twist; the face details and the eye ride on it | |
| head = `HeadYaw` − drawn twist | ✅ `EntityBodyLayer3D.HeadTurnOf(world, e, drawnTwist)` (clamped to the neck), ⭐ **eased** by `PostureBlend.Head` (0.15 s) — a glance's on/off would otherwise snap the head; a civilian's head too (twist 0); prone and dead: 0 | the easing is not in LK-5; added for the glances |

📐 **Rails:** `PossessionStationTests.CE1204_VFreesAPersonsLook_…` and `CE1204_DragBody_…` (`PossessionStationTests.MouseLook.cs`),
`Map3DTests.CE1204_TheDrawnHead_…`, `LookFollowSystemTests.CE1204_HisTypesNeck_StopsTheHead`.

## 8m. S14 DESIGN — the operator picks up stones and rounds, takes lying weapons; a lying weapon is not possessed (`CE-1207` · `CE-1205`, `2026-10-20`, ui) — build-state: BUILT (PK-1 R-1007; the leans below are the build's — overturn any; as-built §8m.5)

🔒 User, `2026-10-19`: *"Agreed with stone pickup and weapon pickup."* (§8i PK-1, `R-1007`) · `2026-10-20`: *"please keep working on the open points autonomously overnight"*

### 8m.1 INVENTORY *(`2026-10-20`; codebase-memory CLI `search_graph` `.*PickUp.*`, `.*OperatorUse.*`, `.*UseAction.*`, `.*Hands.*`, `.*Possess.*`; `search_code` `RoundPickUp` (limit 100); then grep and the code read; `check_index_coverage` is not reachable through the CLI)*

| piece | where | what it already does |
|---|---|---|
| the use rule | `OperatorUse.For` (FDP `Behavior/Possession/OperatorUse.cs:123`) | aboard ⇒ Get out; carrying ⇒ Put down first; a door ⇒ its verbs; a WEAPON SYSTEM with seats ⇒ **only "Man"** (its Gunner seat, :222); a vehicle ⇒ Drive/Board; a man who is down ⇒ Drag/Carry |
| the carried load | `Embarkation.LoadOf` (`Embarkation.cs:374`) | the FIRST passenger in ANY seat — ⚠ a weapon in his Hands station counts, so `For` would offer "Put down" first and refuse Drag/Carry |
| taking a portable weapon | `Embarkation.Check` (:137–149) | a portable weapon boards a PERSON into his first open station (Hands, then Back), Carried — ⭐ the path the AI's `CarryWeapon` already drives through `PickUpExecutor` (`CarryExecutors.cs:58`, Casualty = the weapon) |
| the pick-up of a round | `RoundPickUp` (`Combat/RoundPickUp.cs`) — `CanAsk` / `Ask` / `TryGrant` / `Receive`; `RoundPickUpSystem` on every node | the asker's check (lies, a hand item, within 1.5 m, room in `PersonHands`), one winner granted by the round's owner (Civilians §7.10 PU-1…PU-7) — ⚠ not an interaction executor, so the use path has nothing to start |
| the crosshair | `FpsCameraDriver.Aim` → `EntityPartPicker` | ⛔ a lying round has no pick box (`EntityBodyLayer3D.TryGetBox`, LR-3) — it can never be the target; a lying weapon has one |
| the action ids | `BehaviorConstants` | 1–11 taken (11 = Eject); the executors are registered in `CgfLogicPack.cs:176` (behaviors / CGF) |
| possession | the map menu `ContextMenuProjectorGizmo.cs:99` · `EntityOrders.Possess` · `PossessionSystem` | offered for every unit with a body — a lying rifle too; ⛔ it never fires (`OperatorControlBehavior.cs:73` returns before `OperateWeapon` without a `NavigationIntent`; `WeaponSystems.ControllerOf` is null for an unmanned weapon that needs an operator) |

### 8m.2 Claim table

| the leans rest on | code — how it IS | design — how it was MEANT |
|---|---|---|
| a portable weapon boards a man into Hands/Back, Carried | ✅ `Embarkation.cs:137–149` | ✅ Civilians §7.13 ST-1…ST-3 (Hands is seat 1; Hidden only on request) |
| `PickUpExecutor` boards whatever it is given | ✅ `CarryExecutors.cs:70–84` (`EmbarkEntityCommand{Passenger, Vehicle = self}`) | ✅ Entity Interactions §7.4.10 C6 |
| a lying round can be asked for from the man's brain node | ✅ `RoundPickUp.CanAsk/Ask`, kinds 9/10 across nodes | ✅ Civilians §7.10 PU-5 (the asker checks room; the owner grants one) |
| a lying round is never a crosshair target | ✅ `EntityBodyLayer3D.cs:1434` | ✅ Visual Effects LR-3 (viewers draw rounds; the body layer ignores them) |
| the rule may read only what replicates | `WeaponSystemParams` from the TKB translator on every node that spawns the type (`WeaponSystemComponents.cs:85`); rounds' `LightweightRound` replica | ✅ §8h.6 |
| a weapon that needs an operator never fires by itself | ✅ `WeaponSystems.cs:53–55` | ✅ Weapon Systems W-D (one controller; its own brain only when automatic and unmanned) |
| nobody needs `LoadOf` to count a weapon in his hands as "the man he carries" | ⚠ 6 callers (`OperatorUse`, `PutDownExecutor`, `FitAssistant`, `SquadManeuverRunner:660`, `CarryNodes:163/201`) — all read as "the man he carries" | ⛔ searched Entity Interactions §7.4 and Civilians §7.13: no statement either way ⇒ **PK-5 narrows the change to the two use-path callers** |

### 8m.3 Diagrams

```mermaid
classDiagram
  class OperatorUse {
    <<exists FDP, changed>>
    For(world, actor, target) : + Take for a PORTABLE weapon, + Pick up for a lying round, + Drop for a weapon in his hands
    CarriedBody(world, actor) : new — the load is a body, never a weapon in a station
  }
  class UseVerbKind { <<exists, appended>> Take · PickUpRound · Drop }
  class PickUpExecutor { <<exists>> action 9 — Casualty = the weapon, Carried }
  class PutDownExecutor { <<exists, changed>> action 10 — PutDownParams.Load, else the body }
  class PickUpRoundExecutor { <<new FDP>> action 12 — RoundPickUp.Ask once, Success when his hands hold it }
  class RoundPickUp { <<exists>> CanAsk · Ask · TryGrant · Receive }
  class FpsCameraDriver { <<exists ui, changed>> UseTarget : the crosshair's unit, else the lying round nearest the crosshair point (RoundUnder) }
  class Possessability { <<new FDP>> Refusal(view, e) : a weapon system is manned, never possessed }
  class ContextMenuProjectorGizmo { <<exists ui, changed>> Possess greyed with the reason }
  class EntityOrders { <<exists, changed>> Possess refuses with the reason }
  OperatorUse ..> UseVerbKind
  OperatorUse ..> PickUpExecutor : Take
  OperatorUse ..> PutDownExecutor : Drop
  OperatorUse ..> PickUpRoundExecutor : Pick up
  PickUpRoundExecutor ..> RoundPickUp
  FpsCameraDriver ..> OperatorUse
  ContextMenuProjectorGizmo ..> Possessability
  EntityOrders ..> Possessability
```
*What the picture shows that prose hid:* one new executor and one new rule; Take and Drop ride the carry executors that already exist,
and a round reaches the use path by the station choosing it, not by giving rounds a pick box.

```mermaid
sequenceDiagram
  participant O as operator
  participant S as FpsCameraDriver (his node)
  participant B as OperatorControlBehavior (brain node)
  participant X as PickUpRoundExecutor
  participant R as RoundPickUpSystem (the round's owner)
  O->>S: F, the crosshair near a stone at his feet
  S->>S: no unit under it - the lying round nearest the crosshair point, in his reach
  S->>B: frame (UseSeq+1, UseVerb 0, UseTarget = the round's id)
  B->>B: OperatorUse.For(him, the round) - Pick up stone
  B->>X: start action 12 (Round)
  X->>R: RoundPickUp.Ask - PickUpRoundEvent
  R-->>B: PickUpGrantEvent - PersonHands.Give
  X-->>B: Success (his hands hold one more)
  B-->>S: OperatorUseStatus Done - the HUD verdict
```
*What the picture shows that prose hid:* the round's owner may be another node, so the executor waits for the grant to land in his hands
rather than finishing on the ask.

```mermaid
graph TD
  AML["AttachMapLayers (possessing host)"] -->|each frame| FPS[FpsCameraDriver - use target]
  BR["brain node (CGF)"] -->|each tick| OCB[OperatorControlBehavior.OperateUse]
  CGF["CgfLogicPack - interaction dispatcher"] -->|registers 9, 10, 12| EX[PickUp / PutDown / PickUpRound executors]
  INT["Interactions capability, every node"] -->|each tick| RPS[RoundPickUpSystem - grant / receive]
  MENU["map menu, every host"] -->|on right-click| CM[ContextMenuProjectorGizmo]
```
*What the picture shows that prose hid:* the new executor is registered in the ONE place the others are (CGF's pack) — a brain on a host
that registers none would refuse the action, as it already would for a door.

### 8m.4 Decisions — the build's leans (PK-1 decided the behaviour; these decide the shape)

| id | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **PK-2** | a lying PORTABLE weapon (one-man or two-man, not Static) | ⭐ **"Take"** — `PickUpExecutor`, Mode Carried, into his first open station (Hands, then Back); refused *"Hands full"* (`SeatTaken`) when none is open; a STATIC weapon (a tripod HMG, a ZU-23) keeps **"Man"** | Man on a lying rifle — a rifle on the ground has no gunner seat to sit in |
| **PK-3** | the stone / round under the crosshair | ⭐ when the crosshair rests on no unit that offers a verb, the STATION picks the lying hand-item round nearest the crosshair's point, within 1 m of it and within his reach (`RoundPickUp.InReach`); `UseTarget` = its network id | a pick box for every lying round — a box on every stone in the world for one key |
| **PK-4** | what picks it up | ⭐ a new **`PickUpRoundExecutor`** (action **12**): `RoundPickUp.Ask` once, Success when his hands hold one more of it, Failure on a refused ask or after 2 s (another man was faster) — so the verdict line works as for every verb | `OperateUse` calling `Ask` itself — the only verb with no executor, no Running, no verdict |
| **PK-5** | a weapon in his hands is not "a load" | ⭐ `OperatorUse.CarriedBody` — the first passenger in a seat that is not a station; `For` and `PutDownExecutor` use it; ⚠ the other four `LoadOf` callers (AI) are left as they are — said to behaviors, not changed under them | changing `LoadOf` for everyone — six callers' meaning in two lanes for one verb |
| **PK-6** | putting a taken weapon down | ⭐ **"Drop <weapon>"** on the hold list (never the primary), whatever the crosshair rests on, while a weapon sits in his Hands or Back — `PutDownExecutor` with `PutDownParams.Load` = the weapon (an empty param keeps today's body) | no drop — the second weapon would be refused forever; a new key |
| **PK-7** | `CE-1205` — possessing a weapon | ⭐ a **weapon system is manned, never possessed**: one rule `Possessability.Refusal` — the map menu shows *Possess (FPS)* greyed with *"a weapon is manned — possess a man and use F"*, and `EntityOrders.Possess` refuses with the same words (HTTP / MCP too) | hide the item — the operator would not learn why; refuse only `NeedsOperator` — an automatic one still never fires (`ManualControl` returns before the weapon) |

### 8m.5 AS-BUILT (`2026-10-20`, ui) — build-state: BUILT

| design said | built | why / note |
|---|---|---|
| PK-2 Take | ✅ `OperatorUseActions.Weapon` → `Take` for a weapon whose `WeaponSystemParams.Portable` is not Static, `PickUpExecutor` (9) Carried; *"hands full"* = `UseReason.Carrying`; a static gun keeps Man. ⭐ The weapon test no longer needs the target to have seats — a portable weapon with health would otherwise have fallen to Drag / Carry | |
| PK-3 the round under the crosshair | ✅ `FpsCameraDriver.UseTargetFor` / `RoundNear` → `UseAim` (the frame's target): the unit under the crosshair when the rule offers a verb ON it, else the lying hand round ≤ 1 m from the crosshair point and in his reach; `OperatorUseActions.Round` offers "Pick up" (`OutOfReach` / `Carrying` / `Unfit`) | the property is `UseAim` — `UseTarget` was already the last pressed target |
| PK-4 the executor | ✅ `PickUpRoundExecutor` (action **12**, `BehaviorConstants.ActionIdPickUpRound`), registered in `CgfLogicPack` beside 9 / 10 (cross-lane, CGF) | |
| PK-5 a weapon is no load | ✅ `OperatorUseActions.CarriedBody`; `For` and `PutDownExecutor` read it | the AI's other `LoadOf` callers unchanged |
| PK-6 Drop | ✅ one `Drop` per weapon in an open station, `UseAction.HoldOnly` — the station's tap sends nothing when only hold-only verbs are on offer, and the prompt reads *"hold F  Drop …"*; `PutDownParams.Load` names the weapon (empty = the body, as before) | `HoldOnly` is a new `UseAction` field (default false) |
| PK-7 | ✅ `Possessability.Refusal` (FDP); the menu's Possess (FPS) greyed with the reason (`ContextMenuProjectorGizmo`, a 16 flag in the menu cache); `EntityOrders.Possess` → `OrderRefusal.NotPossessable` (HTTP 409) | refuses EVERY weapon system (§8m.4 PK-7) |

📐 **Rails:** `OperatorUseActionsTests.CE1207_*`, `RoundPickUpTests.CE1207_*`, `PossessionStationTests.CE1207_*` (×2,
`PossessionStationTests.PickUp.cs`), `MenuOrdersTests.CE1205_*`.

## 8n. S15 DESIGN — seat switching in a vehicle with several crewed weapons (`CE-1210`, `2026-10-20`, ui) — build-state: BUILT (MW-1 R-1008; ✅ MS-1…MS-7 APPROVED `2026-10-21`, R-1018 — ⚠ MS-2 amends Weapon Systems W-H; as-built §8n.5)

🔒 User, `2026-10-19`: *"what to do if we possess a vehicle that has multiple weapon systems, like the UH-60 has the gunner on both sides"* —
*"Seat switching approved, record it."* (§8i MW-1)

🔒 User, `2026-10-21`: *"Approved"* (MS-1…MS-7, R-1018)

### 8n.1 INVENTORY *(`2026-10-20`; codebase-memory CLI `search_graph` `.*Seat.*`, `.*Station.*`, `.*Possess.*`, `.*Controlled.*`, `.*Arc.*`, `.*Rider.*`, `search_code` `ControlledMountBase` (limit 100); grep and the code read; `check_index_coverage` not reachable through the CLI)*

| piece | where | what it does today |
|---|---|---|
| possession | `PossessionSystem.Possess` (`Possession.cs:252–273`) | ONE unit per station is Fps; possessing it pauses its task (`OperatorControl` origin Possession); `Riding` = held, paused, no frames |
| the Drive hand-over | `PossessionStation.StepHandOver` (:162–224), `TryGetOut` (:187), `ReleaseOrphanRiders` (:238) | the soldier boards the Driver seat, is held Riding, the VEHICLE becomes Fps; Get out reverses it |
| the possessed brain | `OperatorControlBehavior.ManualControl` (`OperatorControlBehavior.cs:71–119`) | Manual navigation from the frames, then `OperateWeapon` (32+k ⇒ that weapon's mount 0) and `OperateUse` |
| a station weapon | `CarrierStations` / `StationSeat` (`InteractionComponents.cs:203–287`): Accepts, OperatedBy, NeedsGunner, the arc, the seat's X/Y/Z/Facing | its controller is ALWAYS the host vehicle (`WeaponSystems.ControllerOf`, W-H); NeedsGunner gates on the OperatedBy seat being taken — skipped while the host is possessed (`CE-1206`) |
| a man in a gunner seat | `WeaponSystems.Controlled` (:134–155); `Embarkation` CanShoot (:465) | ⛔ controls NOTHING (his tag points at the vehicle, not a weapon) and loses CanShoot aboard |
| the arc | `SeatDto.Traverse*/Elevation*Deg` (`CarrierDefDto.cs:127`); `WeaponSystems.InStationArc` (:114) | a yes/no test used by the AI's fire paths; ⛔ nothing clamps a LOOK |
| the eye | `FpsCameraDriver.EyeOf` (`PossessionStation.cs:1106`) | a vehicle's eye 2.5 m over its origin (§8d deferred the turret eye); seats have places only the 3-D map reads (riders drawn there) |
| the vehicles | `NedTkbCatalog.cs` | UH-60 doors-off: per side a Gunner seat with a rifleman + a Door station (M134, NeedsGunner, arc 20…160°) — ⚠ **no Driver seat** (Pilot falls to SeatTaken); technicals: Driver 0, Gunner 1, Station 2 (OperatedBy 1); HMMWV: Gunner 3, Station 4 |

### 8n.2 Claim table

| the leans rest on | code — how it IS | design — how it was MEANT |
|---|---|---|
| possessing the vehicle pauses its brain | ✅ `Possession.cs:252–266` | ✅ §8d M-2 — ⚠ MW-1 wants the vehicle's brain to KEEP its order while a gun is manned ⇒ the gunner seat cannot be "possess the vehicle" |
| a gunner seat's man is a real entity on most crewed types | ✅ the UH-60's door riflemen, the technical's rifleman (`NedTkbCatalog.cs:1321`, :697) | ✅ Weapon Systems W-I (crew presets; killing the gunner silences the gun) |
| the station gun's controller is the host | ✅ `WeaponSystems.cs:41–56` | ✅ W-H *"the HOST's gunner seat operates its station weapon"* — ⭐ it already names the SEAT; MS-2 makes that literal while the seat's man is possessed |
| the arc is TKB data per station | ✅ `SeatDto` traverse / elevation | ✅ R-1006 / LK-1, LK-6 (the clamp is the gunner seat's) |
| a seat has a place on the vehicle | ✅ `SeatDto` X/Y/Z/Facing (drawn by the 3-D map) | ⛔ searched §8d, Map 3-D §6m: the eye was deferred, no seat-eye design |

### 8n.3 Diagrams

```mermaid
classDiagram
  class PossessionStation { <<exists ui, changed>> G : next seat (driver, gunner seats in order) }
  class FpsCameraDriver { <<exists ui, changed>> SeatEye(vehicle, seat) : eye at the seat · look clamped to the station arc }
  class SeatSwitch { <<new ui>> Next(vehicle, current) : the next crewed seat this operator may take }
  class WeaponSystems { <<exists FDP, changed>> ControllerOf : the POSSESSED man in the OperatedBy seat, else the host · Controlled(man) : + the station his seat operates }
  class Embarkation { <<exists FDP, changed>> a possessed gunner keeps CanShoot aboard }
  class PossessionSystem { <<exists FDP>> one Fps unit, its task paused }
  class OperatorControlBehavior { <<exists behaviors>> OperateWeapon 32+k — unchanged }
  PossessionStation ..> SeatSwitch
  PossessionStation ..> PossessionSystem : possess the seat's man (Fps), the vehicle released
  FpsCameraDriver ..> WeaponSystems : the arc
  OperatorControlBehavior ..> WeaponSystems : Controlled / ControllerOf
```
*What the picture shows that prose hid:* a gunner seat is played by possessing the MAN in it — so the vehicle is not possessed and its
brain keeps flying, which is MW-1's promise, with no new possession mode.

```mermaid
sequenceDiagram
  participant O as operator
  participant S as PossessionStation
  participant P as PossessionSystem (brain node)
  participant B as OperatorControlBehavior (the gunner's brain)
  participant V as the vehicle's brain
  O->>S: G (in the pilot seat)
  S->>P: possess the left door gunner (Fps) - the vehicle is released
  P-->>V: the vehicle's task resumes (it flies its order)
  S->>S: the eye at his seat, the look clamped to the door arc
  O->>S: LMB on key 1 (the M134, 32+0)
  S->>B: frame (Mount 32, AimPoint)
  B->>B: OperateWeapon - ControllerOf(M134) = him while possessed
  O->>S: G again
  S->>P: possess the right door gunner, or back to the pilot seat (the vehicle Fps)
```
*What the picture shows that prose hid:* the brain that fires the door gun is the GUNNER's, not the aircraft's — the gun follows the
possession, and nothing on the wire changes.

```mermaid
graph TD
  AML["AttachMapLayers (possessing host)"] -->|each frame| PS[PossessionStation - G, seat eye, arc clamp]
  BR["brain node of the gunner"] -->|each tick| OCB[OperatorControlBehavior.OperateWeapon]
  BRV["brain node of the vehicle"] -->|each tick, task resumed| VB[the vehicle's order]
  FDP["Combat - every node"] -->|on demand| WS[WeaponSystems.ControllerOf / Controlled]
```
*What the picture shows that prose hid:* the gunner and the vehicle may live on two brain nodes — the seat switch is a possession move,
which already crosses nodes (`EntityOrders.Possess`).

### 8n.4 Decisions — ⏸ leans for the user

| id | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **MS-1** | who is possessed in a gunner seat | ⭐ **the man in that seat** (Fps); the vehicle is released, so its brain resumes its order (MW-1); aboard, his W/A/S/D move nothing (the seat holds him) | a new possession mode on the vehicle ("gunner view") — its brain would stay paused, contradicting MW-1 |
| **MS-2** *(⚠ amends W-H)* | whose gun it is | ⭐ `WeaponSystems.ControllerOf` = the man in the station's OperatedBy seat **while he is possessed**, else the host as today; `Controlled(man)` lists that station (key 1–4 ⇒ 32+k); a possessed gunner keeps CanShoot aboard. The AI keeps today's rule | the host fires for him (its brain is busy flying); a copy of the gun on the man |
| **MS-3** | the key | ⭐ **G** cycles his seats: driver / pilot → each crewed gunner seat in seat order → back; the HUD names the seat (`SEAT: Left door gun (G)`) | the hold-F list — F aboard is Get out (U-4); number keys — they pick weapons |
| **MS-4** | an EMPTY gunner seat | ⭐ skipped — G goes only to seats with a man (crew are entities on these types); a pilot-only possession of a seatless vehicle has no G | moving the operator's own soldier into it — a seat change mid-flight is a boarding the sim does not model |
| **MS-5** | the eye | ⭐ at the seat (`SeatDto` X/Y/Z on the vehicle's pose) + the seat pose's eye height; the look **clamped to the station arc** (relative to the hull; elevation too) — LK-6's clamp | the man's own drawn head — a rider's sim position is the hull's origin, so it needs the seat anyway |
| **MS-6** | the UH-60 with no Driver seat | ⭐ possessing the aircraft is its pilot seat (as today); G from there goes to the door gunners | adding a pilot seat to the type — a TKB change for one key |
| **MS-7** | leaving the gun | ⭐ G back to the pilot / driver seat possesses the vehicle again (its task pauses, as when driving); Esc releases as everywhere | a release to the map from a gunner seat — the operator would lose the aircraft |

⇒ ⚠ **Blast radius:** MS-2 changes the controller rule behaviors' and backend's fire paths read (`ControllerOf` is the W-D single controller) —
⭐ narrowed to *possessed* gunners, so every AI path is unchanged. ✅ Ruled `2026-10-21` (R-1018).

### 8n.5 AS-BUILT (`2026-10-21`, ui) — build-state: BUILT

> ⭐ **`CE-11099` (`2026-12-11`) — `SeatSwitch` lives in `Hrot.Common.Orders` now** (beside `DriveHandOver`, which already forwarded `VehicleOf` to it): ONE seat rule — `Seats`, `SeatsFor` (the seats ANOTHER live station holds are skipped), `Next`, `StationOf`, `TryEye`, `Clamp` — for HROT's own station (**G**) and the gateway's DPS seat switch (DD-040). Only the drawn-pose eye (`SeatEyes.TryEye`, it reads `EntityBodyLayer3D.SwayOf`) stayed in `Hrot.Presentation`. No behaviour change: `PossessionStationTests.Seats` (the G rails) are green.

> ⭐ **`2026-10-23` (CE-1307) — a man who takes a seat that works a weapon starts ON that weapon** (the first controlled index `32+k`, once per
> seat; 1 still picks his own). 📌 Measured live on the MilitaryAPC's gunner: his frames said `Mount 0`, his rifle, so the roof M2 never got an order
> and "the turret doesn't follow". `FpsCameraDriver` `_seatedGun`; rail `CE1158_AMannedWeapon_JoinsTheKeys_AfterHisOwn_AsMount32`.

| design said | built | why / note |
|---|---|---|
| MS-1 possess the man | ✅ `SeatSwitch.Seats` (the vehicle, then the man at each station's operating seat, in seat order) / `Next`; G → `PossessionStation.SwitchTo` (the one Tab path) | `FpsCameraDriver.Aboard`: W/A/S/D send 0 |
| MS-2 his gun | ✅ `WeaponSystems.ControllerOf`: the occupant of the station's `OperatedBy` seat when HE carries `PossessedBy` and the host does NOT (the driver seat keeps today's rule); `Controlled(man)` lists it (`StationsOperatedBy`); ⭐ `WeaponSystems.OperatesAStation` lets the dispatcher run his channel though boarding took his CanShoot (`WeaponDispatcherSystem`) | cross-lane FDP (backend's Combat, behaviors' dispatcher), additive |
| MS-3 the key / HUD | ✅ `FpsCameraDriver.SeatKey` = G; `Hud.SeatLine` *"SEAT DRIVER  (G: next seat)"* / *"SEAT M2 …"* | |
| MS-5 the eye and the arc | ✅ `SeatSwitch.TryEye` — the seat's place on the vehicle's pose + `EyeAboveHips` 0.72 m (the seat's Z is the hips); `SeatSwitch.Clamp` — yaw off the hull in Traverse min…max, pitch in Elevation min…max, after every mouse move; a gunner starts looking down the arc's middle | |
| MS-7 back | ✅ G from the gun returns to the vehicle; ⭐ `ReleaseOrphanRiders` keeps the operator's own RIDER held while the station plays a seat of his vehicle (else switching to a gun released the man in the driver seat and lost the way back) | not stated in MS-7; needed for it |

📐 **Rails:** `AimAndFireExecutorTests.CE1210_*` (FDP), `PossessionStationTests.CE1210_*` (`PossessionStationTests.Seats.cs`).

> ⭐ **`2026-10-28` (R-4096, §8q) — MW-1 switches only into a seat NO OTHER player holds.** `SeatSwitch.Next` / `SeatsFor` drop the vehicle itself while another station drives it and a gun seat another station plays; a free seat (an AI gunner's, an empty driver's) switches as before. Rail `PossessionStationTests.R4096_G_NeverGoesToASeatAnotherPlayerHolds_…`.


**MS-8 — *Man an empty crew weapon from the ground* (`CE-11103`, `2026-12-12`, unreal-ig; 🔒 user: *"yes, build both"* on the lean)** — found live by the DPS client: after *Get out* from a crewed RWS HMMWV, F on the vehicle offered only Drive / Board, so the empty gunner seat could never be reached again and `SeatCount` read 0.

**MS-8 as-built update (`CE-11106`, `2026-12-12`)** — ⚠ the first build offered one `Man` per STATION whose gunner seat is empty, so the RWS HMMWV (gun in 4, console in 6, both operated by seat 3) listed two. Now: only a station holding a WEAPON SYSTEM counts, one `Man` per gunner seat, labelled with the GUN's name (`UseAction.Gun`). Rail `RwsGunnerSeatTests.CE11106_*` (real type 121).

| rule (as built) | where |
|---|---|
| a man ON FOOT who uses a vehicle with a STATION that holds a weapon whose operating GUNNER seat is EMPTY is also offered `Man` — one entry per such station, after Drive / Board (O-4's order untouched), inside the 8-entry list | `OperatorUse.cs` `Vehicle` → `ManStations` (FDP possession — a cross-lane edit) |
| it boards him into the gunner seat through the one embark path (`EmbarkExecutor`, role Gunner): he is then that seat's occupant as the template's gunner is — the vehicle controls the station gun and it fires while a gunner sits in the operating seat (`WeaponSystems.CanFire`), the RWS console is his seat's device (D-150), `SeatSwitch.Seats` lists the vehicle then him | rails `OperatorUseActionsTests.CE11103_*`, `PossessionStationTests.CE11103_*` |
| reach, `OtherSideAboard` (an enemy player aboard ⇒ refused with `OtherSide`) and `CanEmbark` are the other verbs'; a seat that is not a Gunner seat (the passenger fallback), a station with no weapon, an occupied gunner seat, and a man already aboard offer nothing | same |
| ⛔ **MS-4 unchanged**: the seat switch (G) still skips an EMPTY gunner seat - this is a boarding from the ground, not a mid-flight move; ⚠ one boarding by ROLE: with two empty stations the entries are identical (the executor takes the first free Gunner seat); the label is `Man` + the vehicle's type name (HudWords), not the gun's | — |
| no per-station code: HROT's own station and the gateway (`OwnUnit.Actions` / `ControlFrame.Verb`) read the same offer list | gateway rail `PlayerStationDeployTests.A_man_who_got_out_can_man_the_empty_station_again_...` |

## 8o. First person in a vehicle — the vehicle drawn, from a crew eye (`CE-1200`, `2026-10-21`, ui) — build-state: BUILT

🔒 User, live, `2026-10-19`: *"in FPS mode the vehicle model should not be turned off — once the camera looks from proper cockpit place,
seeing vehicle parts is not so much distracting"*. ⛔ SUPERSEDES the §7.x row *"in first person in a vehicle the own vehicle's body is not
drawn"* (`CE-1131`, *"flyer cockpit view cluttered"*): the clutter came from the EYE — a fixed height above the reference point, inside the
hull — not from drawing the vehicle.

```mermaid
sequenceDiagram
  participant L as EntityBodyLayer3D.Draw (each frame)
  participant K as ShapeKits (the kind's kit)
  participant S as PossessionStation.FpsCameraDriver
  L->>L: e == FirstPerson, not a person
  L->>K: CrewEye(family, size): the first Glass part, else the Turret
  K-->>L: the eye in kit metres (null: the vehicle is not drawn, as before)
  L->>L: draw the vehicle, _eyes[e] = CrewEye through kitToBody (a flyer's CG offset)
  S->>L: TryGetEyeLocal(unit)
  L-->>S: the crew eye in the body frame
  S->>S: camera at position + rotation x eye (else the old heights)
```
*Caption:* what the picture shows that prose hid — the eye is learned from the SAME frame the vehicle is drawn in (the one `_eyes` table a
person's head already fills), so a flyer's CG offset and the kit's proportions place it; nothing new crosses to the station.

| id | decision | ⭐ lean (taken overnight, `R-106`; the user to confirm) | rejected — one line each |
|---|---|---|---|
| **CR-1** | draw the own vehicle | ✅ DRAW it whenever it has a crew eye; the box the eye is in (the cab, the canopy) is seen from inside and back-face culling drops it, so the bonnet, the barrel, the wings stay in view | keep CE-1131's skip — the user overruled it · cut the cab open — more geometry for what culling already does |
| **CR-2** | where the eye is | ✅ from the KIT: inside its first Glass part (a fifth forward, a seventh up from its middle; on the left where two sit side by side — car, utility, helicopter, transport); no glass ⇒ a commander's eye 0.55 m above the turret's roof, a quarter of its width left (tank, AFV, SP gun) | a TKB eye per seat — no type carries one (a crew seat's place is used when a man SITS in it, MS-5) · a fixed height per scheme — what put the eye inside the hull |
| **CR-3** | a seated crewman | unchanged — his seat's eye (MS-5); the vehicle was never his body, so it was always drawn | — |

**As built:** `EntityBodyLayer3D.CrewEye(family, size)` (pure), the FirstPerson vehicle drawn and its eye stored through `kitToBody`;
`PossessionStation.EyeOf` takes it first for every non-person scheme (the old heights remain the fallback). Pickers still skip the own
body (CE-1080). Rails `Map3DTests.CE1200_*` (every kind: inside its glass or above its turret), frame `Map3DFrameRail.CE1200_V_*`
(`docs/assets/map-3d/ce1200-crew-eye-{hmmwv,tank,uh60}.png`); `PossessionStationTests` 0 red. ⚠ Windows check owed: a flyer's cockpit
view in motion.

## 8p. An optional over-the-shoulder view (`CE-1201`, `2026-10-21`, ui) — build-state: BUILT (leans taken overnight, the user to confirm)

🔒 User, live, `2026-10-19`: *"just no idea how to solve the aiming and looking around and steering — your knowledge of games would help"*;
the item asks for a MENU switch.

### 8p.1 INVENTORY *(grep + the code read; codebase-memory CLI not re-run for this section — the surface is the station's own file)*

| what exists | where | used as |
|---|---|---|
| the aim: a ray from the CAMERA's screen centre, the nearest terrain or unit PART; nothing within reach ⇒ along the look | `FpsCameraDriver.Aim(camera)` (`PossessionStation.cs`) | ⭐ unchanged — the third-person shooter's convergence is ALREADY how it works: the frame carries `AimAt`, the round flies from the muzzle to it |
| the own body is never picked | `EntityBoxPicker` / `EntityPartPicker` skip `FirstPerson` (CE-1080) | ⭐ unchanged — a ray from behind his shoulder cannot stop on him |
| the eye: his drawn head (a person), a crew eye (§8o) or his seat's (MS-5) | `FpsCameraDriver.EyeOf` / `Place` | the camera is placed FROM the eye, back and to the right |
| his head is not drawn (the camera was inside it) | `EntityBodyLayer3D` part loop, `who == FirstPerson` | drawn again while the view is over the shoulder |
| the View menu, gizmo-contributed, its actions on every map host | `LayerControlGizmo.MainMenuJson`, `MapInteractionPack` `actions.Register`, `MapViewModeLayer` drains its event | ⭐ one more item and one more event — the `ToggleMap3D` shape |
| the turret follows the look in a vehicle; steering is W/A/S/D | the station's vehicle scheme | unchanged |

### 8p.2 Claim table

| the lean rests on | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| the shot already converges on the camera's crosshair point | ✅ `Aim(camera)` from the viewport centre → `AimAt`; the brain fires the muzzle at it | ✅ §8e D-1, D-4 (the crosshair point is the target) |
| a camera behind him cannot pick him | ✅ both pickers skip `FirstPerson` | ✅ §8e D-4 / CE-1080 |
| the menu path reaches every map host | ✅ `GlobalActionIds` + `MapInteractionPack` registers once for all | ✅ Map 3-D M12 (the 2-D/3-D switch, the same path) |

### 8p.3 Diagrams

```mermaid
sequenceDiagram
  participant M as View menu (LayerControlGizmo)
  participant A as MapInteractionPack actions
  participant V as MapViewModeLayer
  participant P as PossessionStation
  participant D as FpsCameraDriver.Place
  participant B as EntityBodyLayer3D
  M->>A: ToggleShoulderView (256)
  A->>V: ToggleShoulderViewEvent
  V->>P: OverShoulder = !OverShoulder
  Note over P: O in first person toggles it too
  D->>D: camera = eye - forward x back + right x side + up x lift
  D->>B: ShowFirstPersonHead = OverShoulder
  D->>D: Aim from the camera's centre (unchanged), AimAt to the frame
```
*Caption:* what the picture shows that prose hid — the switch changes WHERE the camera stands and whether his head is drawn; the aim,
the frame, the brain and the round are untouched, because the crosshair ray already starts at the camera.

### 8p.4 Decisions *(⏸ taken overnight under `R-106`; the user confirms or names the one to change)*

| id | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **OS-1** | the switch | **View › First Person: Over the Shoulder** (a toggle on every map host) **and O** while in first person; it stays as set for the next possession; the HUD says it | a per-possession prompt — a setting, not a question each time |
| **OS-2** | a person's camera | 2.2 m behind his eye, 0.55 m to his right, 0.2 m up, kept above the ground | centred behind him — his head covers the crosshair · a fixed orbit — the mouse already turns him |
| **OS-3** | aim and fire | unchanged: the crosshair ray from the CAMERA; the round from the muzzle to where it hits (convergence) | a ray from his eye — what is under the crosshair would not be what is hit |
| **OS-4** | a vehicle | a chase camera: 9 m behind its crew eye (§8o) along the level look and 2.5 m up (a flyer 18 m and 4.5 m); the turret follows the look as now; steering unchanged | an orbit camera with a free mouse — the look IS the turret's order · lengths from the type — a constant reads the same for every vehicle and needs no lookup |
| **OS-5** | his own body | drawn whole (the head too); the pickers still skip it | hidden — the point of the view is to see him |
| **OS-6** | the seated crewman's view (a gun's seat) | the same: behind his eye, his gun in view | — |

> ⭐ **`2026-10-23` — OS-2's fixed offset and OS-4's fixed chase camera are now points on [Unit Camera](DESIGN_Unit_Camera.md) §4's
> distance continuum (CE-1293, `UnitCameraRig`), and the shoulder view is ON by default (UC-3).** The wheel moves the camera and 1–4 pick the weapon (R-1034), Q / E swap
> the shoulder, a man in a seat rides the vehicle's chase camera, a car's look re-centres (not an armed turret's). ⇒ Unit Camera §8 is the
> current as-built; the table below is the CE-1201 state it grew from.

### 8p.5 AS-BUILT

| design said | built |
|---|---|
| OS-1 the switch | `GlobalActionIds.ToggleShoulderView` (256) in the View menu JSON (both variants) → `ToggleShoulderViewEvent` (8065) → `MapViewModeLayer.ToggleShoulder` → `PossessionStation.OverShoulder`; O in first person (`FpsCameraDriver.ShoulderKey`); the HUD line `Hud.ShoulderLine` |
| OS-2 / OS-4 the camera | `FpsCameraDriver.ShoulderCamera(eye, forward, scheme, ground)` — pure; `ShoulderBack` 2.2 / `ShoulderSide` 0.55 / `ShoulderLift` 0.2 m; `ChaseBack` 9 / `ChaseLift` 2.5, `FlyerChaseBack` 18 / `FlyerChaseLift` 4.5; at least `CameraAboveGround` 0.4 m over the ground |
| OS-3 aim | unchanged (`Aim(camera)` from the viewport centre) |
| OS-5 his body | `EntityBodyLayer3D.ShowFirstPersonHead`, set by `Place` every frame |

⚠ Not built: the camera does not stop at a wall (it can stand inside a building behind him); a Windows check is owed. Rails
`Map3DTests.CE1201_*` (red-proved: the right offset flipped), frame `Map3DFrameRail.CE1201_V_*` (`docs/assets/map-3d/ce1201-over-the-shoulder.png`).

## 8q. AS-BUILT — a player never takes another live player's unit or seat (`R-4096`, C-3′, `2026-10-28`, backend) — build-state: BUILT

🔒 User, `2026-10-28`: *"taking someone elses tank should not be allowed if those players do not belong to the same faction (blue/red...) if they are on same side, they should be allowed to occupy different seats of the same vehicle but never push the other player from the seat he is occupying (uless the plaer has been killed, which should free the seat)."* — C-3′ replaces C-3's *"a second station's possess request takes the unit over"*.

### 8q.1 INVENTORY *(`2026-10-28`; codebase-memory CLI `list_projects` only — the index was up, the reads below are `grep` + the code read; `check_index_coverage` is not reachable through the CLI)*

| the place a player could take what another holds | where | before | now |
|---|---|---|---|
| a possess request, on the BRAIN | `PossessionSystem.Execute` | any station's request took the unit (epoch + 1) | `StationClaims.ForPossess` ≠ None ⇒ ignored, `Refused++` |
| a possess order, on the STATION (menu, RTS, HTTP `POST /entities/{id}/possess` → 409) | `EntityOrders.Possess` | published at once | refused before anything is published or released: `Possessed` (names the holder) / `WrongSide` |
| the use key: Drive / Pilot / Board / Man | `OperatorUseActions.Vehicle` / `Weapon` → `Seat` | free seat by `Embarkation.FreeSeat` only | + the driver seat of a vehicle a station HOLDS is `SeatTaken`; a vehicle an enemy PLAYER holds or sits in is `UseReason.OtherSide` |
| seat switching (G, MW-1) | `SeatSwitch.Next` | every manned seat | `SeatSwitch.SeatsFor` drops a seat another station holds |
| a killed player's seat | `PossessionSystem` death sweep + `Embarkation` | the body stayed in the buffer ⇒ the seat stayed taken | the sweep also sends `DisembarkEntityCommand` for a killed man that is aboard |
| NOT touched (scope fence) | `Embarkation.CanEmbark` / `TryEmbark` / `FreeSeat`, the AI's embark nodes, `EmbarkOrders` (map menu) | — | AI crews, a dead AI man's seat, a free unit of ANY side behave exactly as before |

### 8q.2 Diagrams

```mermaid
classDiagram
  class StationClaims { <<new, Fdp.Toolkits>> TryHeldByOther(unit, station) · TrySideOf(station) · OtherSideAboard(vehicle, side, station) · ForPossess(unit, station) }
  class PossessionSystem { <<exists, changed>> Refused · the killed and departed sweeps run BEFORE the requests · FreeSeatOf }
  class EntityOrders { <<exists, changed>> Possess answers Possessed or WrongSide at once }
  class OperatorUseActions { <<exists, changed>> Vehicle · Weapon · Seat answer SeatTaken or OtherSide }
  class SeatSwitch { <<exists ui, changed>> SeatsFor drops the seats another station holds }
  class EmbarkationSystem { <<exists>> applies DisembarkEntityCommand on the vehicles owner }
  class Embarkation { <<exists, untouched>> FreeSeat · CanEmbark · TryEmbark }
  EntityOrders ..> StationClaims
  PossessionSystem ..> StationClaims
  OperatorUseActions ..> StationClaims
  SeatSwitch ..> StationClaims
  OperatorUseActions ..> Embarkation
  PossessionSystem ..> EmbarkationSystem : DisembarkEntityCommand for a killed player aboard
```
*What the picture shows that prose hid:* ONE rule (`StationClaims`) read by four callers — the station's answer, the brain's arbiter, the use key and the seat switch — so they cannot disagree; `Embarkation` (which the AI shares) is deliberately NOT in the rule.

```mermaid
sequenceDiagram
  participant B as station B (second player)
  participant A as station A (holds the tank)
  participant P as PossessionSystem (brain node)
  B->>B: EntityOrders.Possess(tank): StationClaims says held by A
  B--xB: refused at once, 409 Possessed (nothing published)
  B->>P: a request that arrives anyway (race of two stations)
  P->>P: ReleaseKilled and ReleaseDeparted first, then ForPossess is still HeldByAnotherStation
  P--xB: ignored (Refused + 1), A keeps the unit, its epoch and its frames
  Note over A,P: A is killed: the sweep releases the tank (and A's soldier leaves his seat)
  B->>P: Possess(tank) in the same tick, the sweeps ran before the requests
  P->>B: B holds it
```
*What the picture shows that prose hid:* the order inside `PossessionSystem.Execute` matters — the killed and departed sweeps now come BEFORE the request loop, or a request in the tick the holder died would be refused for nothing.

### 8q.3 As built — C-3′'s four questions answered

| question | built | note |
|---|---|---|
| what is a station's SIDE | `StationClaims.TrySideOf`: the `EntityInfo.ForceId` of a unit it holds — its **Riding** soldier first (the human's own body), else the first held unit. A station holding nothing has **no side** and is not refused for it | ⏸ the lean recorded in C-3′, built as leaned; a separate player-faction concept does not exist yet |
| possess a unit/vehicle | refused when **another LIVE station holds it** (`Possessed`, whatever the side), or when it **carries a player of another side** than the station's (`WrongSide`: a vehicle whose driver or any passenger is held by a station of another side) | "live" = the held unit is not killed (`PossessionSystem.Alive`, one definition) |
| boarding (E) | a free seat only (O-4 unchanged); the driver seat of a vehicle ANOTHER station holds is `SeatTaken` even with no man in it; a vehicle an enemy player holds or sits in is `OtherSide` for Drive, Pilot, Board and Man alike | the rule `OperatorUseActions.For` is shared by the HUD (greyed, `enemy aboard`) and the brain |
| seat switching (G) | a seat another station holds is not offered; a free seat switches as before | `SeatSwitch.SeatsFor`; the HUD's seat line follows it |
| killed player | his hold is released (unchanged); ⭐ **new:** a killed man that is aboard is asked out (`DisembarkEntityCommand` ⇒ the vehicle's owner's `EmbarkationSystem`), so the seat is free for the next player | ⚠ only a man a STATION held: a dead AI crewman stays in his seat as ever (scope fence) |

⚠ **Not built, said:** (1) the executor race — two stations pressing Drive at the same tick on an EMPTY driver seat nobody holds yet: `EmbarkExecutor`/`Embarkation` still decide by free seat (first to run wins, nobody is pushed); the held-vehicle test is made when the press is read. (2) `EmbarkOrders` (the map menu's Embark…) is an editor order on AI units and was left alone. (3) Not yet measured live with two real Player PROCESSES (UC-18 in [`DESIGN_Cluster_Membership_Use_Cases.md`](DESIGN_Cluster_Membership_Use_Cases.md)): the in-process cluster rail below is the proof so far.

📐 **Rails** *(each red-proved by a compiling mutant)*: `PossessionReplicationTests.R4096_*` (SimHost: the brain refuses a second station and keeps the holder's epoch and frames · a killed or departed holder's unit is taken in the same tick · a vehicle carrying an enemy player is refused, a friend's is not, a station with no unit has no side · a killed player's seat is freed, a dead AI man's is not) · `OperatorUseActionsTests.R4096_*` (FDP: same-side Board into a free seat and never the held driver seat · a held empty vehicle's driver seat is taken · an enemy player aboard ⇒ `OtherSide`, an AI-driven enemy vehicle is boardable as before · a left seat is free) · `PossessionStationTests.R4096_*` (the station's synchronous 409 / `WrongSide` · G never offers a held seat) · `EntityOrdersAcrossNodesTests.R4096_ASecondStationOnAnotherNode_IsRefused_TheFirstKeepsTheMan_UntilHeLetsGo` (SimHost holds the man, the IG asks: told at once, a request that reaches the CGF brain anyway is ignored, taken after the release) · `DebugApiOrdersTests.CE3172_AnotherStation_CannotDriveOrRelease_AndR4096_CannotTakeOver` (the old C-3 take-over test, now asserting the refusal on the HTTP-facing `EntityOrders`, then the brain ignoring a raw request, then a take once the holder releases).

## 8r. A fast gun fires where you look — SIGHT on a turret, and the L switch (`CE-4143`, designed `2026-10-31`, coordinator) — build-state: BUILT `2026-10-31` — ✅ APPROVED `2026-10-31`

✅ **User, `2026-10-31`:** *"approved, build it … 25mm autocannon also straight mode (with optional switch to locked if the player wishes)"* — R-1…R-6 as leaned, the autocannon confirmed in R-1.

🔒 **User, `2026-10-31`:** *"the machine gun works in target lock mode like a big gun, trying to aim at the target under aiming cross
automatically. As this is a rapid fire gun i need it to fire as a rifle, with no auto aiming, straight to where aiming cross … so we can aim
in front of a moving vehicle (now impossible - the gun tries to lock to some ground point seen through the aiming cross far at the background
terrain). this is basically same for miniguns and rapid fire weapons if operated manually. Only a remotely or AI controlled weapons could use
target locking … the player controlled rapid fire should fire straight as a rifle or have some switch for aiming mode which defaults to
'straight in the direction of aim' for player controlled one."*

⚠ **This amends §8g F-1 and F-2** (`R-` none; the ruling was the user's of `2026-10-16`: *"locking mode for slow turrets as well"* ·
*"Mounted fast weapons: OK"* — a fast gun WITHOUT a turret). ⇒ the gap: a fast gun ON a turret (a coax, an RWS M2, a turreted minigun) took
the slow-turret rule.

### INVENTORY *(graph `search_graph` Class `.*(TargetLock|Lase|Ballistic|FireControl|Reticle|AimPoint|Gunnery).*` → 13: `AimPoint`,
`BallisticAim`, `BallisticsSystem`, `BallisticProjectile`, `AmmoWeaponBallisticsDto`, tests and examples — no fire-control or lead class; grep
`OperatorFireMode` → one rule, `OperatorFireModes.Of`; a docs sweep of `docs/` + `.dev/` → §8e, §8g, Weapon_Layers W-8/W-8b/W-8c,
Weapon_Systems W-E/W-H; nothing on lead, superelevation or a fire-mode switch besides §8g F-6 → `CE-1130`)*

| the design rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a turret mount is LOCK whatever its category | `WeaponBrainProfiles.cs` `OperatorFireModes.Of` — the `TurretIndex >= 0` test returns `Lock` before the category is read | §8g F-1 *"LOCK when the weapon is fought through a turret"* |
| a LOCK press holds the UNIT under the crosshair and the muscle follows it (its middle) | `OperatorControlBehavior.OperateWeapon` (`Pending = 1`, `PendingTarget`) → `WeaponTaskDispatcherSystem` `aim = AimPoint.Middle(task.Target)` | §8e D-1, §8g F-3 |
| even SIGHT on a turret aims at the crosshair's HIT POINT — leading a vehicle puts it on the background terrain | `OperatorControlBehavior` `Point = input.AimPoint` (`Pending = 2`) → `TurretPath` `Point = OperatorPoint(p.Point)` → `BallisticAim.Solve(aim)` | §8g F-2 (written for hand weapons: *"the round goes where the crosshair is when it leaves"*) |
| a turret fires only within 0.5° of its aim | `WeaponTaskDispatcherSystem.Engage` returns unless `OnTarget` (`TurretSlew.OnTargetTolerance = 0.5°`) | Weapon_Layers W-7 — the AI's gate |
| the turret round flies to `task.Point`, not along the barrel | `Engage` → `WeaponFireIntent{ AtPoint, TargetPoint = task.Point }` | — |
| direct rounds have no gravity — the only elevation is the geometry to the point | `BallisticAim.cs` header; `FireProcessingSystem.ArcLaunch` only for indirect | §8g F-6 (*"not now"*, `CE-1130`) |
| `WeaponTask` reaches the muscle on the wire | `EntityWeaponTask{Ingress,Egress}Translators` (Hrot.Network.NED) | Weapon_Layers W-3 |
| `L` is free on the station | `PossessionStation.cs` key constants (O, Q, E, F, R, T, Tab, M, G, I, B, V, X, C, Z) | — |
| where the gunner's eye sits against the barrel (parallax) | ⛔ not measured | Unit_Camera — gunner cameras. ⭐ Not load-bearing: D-3 converges on the crosshair RAY, whatever the eye |

```mermaid
classDiagram
    direction LR
    class FpsCameraDriver { <<existing, grows>> +L toggles the selected weapon's preference · FirePreference per mount · frame carries the look ray }
    class OperatorControlFrameEvent { <<existing, grows>> AimPoint · +LookFrom Vector3 · +LookDir Vector3 · +FirePref byte 0 default 1 sight 2 lock }
    class OperatorInput { <<existing, grows>> mirrors the three new fields }
    class OperatorFireModes { <<existing, grows>> +Of(world, unit, mount, ammo, pref) · +CanChoose(mount) bool · +Default(mount) }
    class OperatorControlBehavior { <<existing, grows>> Pending 2 on a turret: Point = LookFrom + LookDir x ZeroRange, AlongBarrel = 1 }
    class AimAndFireParams { <<existing, grows>> +AlongBarrel byte }
    class AimAndFireExecutor { <<existing>> TurretPath copies AlongBarrel into the task }
    class WeaponTask { <<existing, grows>> +AlongBarrel byte · rides EntityWeaponTask }
    class EntityWeaponTaskTranslators { <<existing, grows>> carry AlongBarrel both ways }
    class WeaponTaskDispatcherSystem { <<existing, grows>> AlongBarrel: no OnTarget gate, round at Muzzle + barrel x range }
    class Muzzle { <<existing>> the muzzle point of a mount }
    class TurretSlew { <<existing>> Step · InArc · OnTarget }
    class BallisticAim { <<existing>> Solve · BeyondTraverse }
    FpsCameraDriver ..> OperatorControlFrameEvent : sends
    OperatorControlFrameEvent ..> OperatorInput : ingress
    OperatorControlBehavior ..> OperatorFireModes : Of(pref)
    OperatorControlBehavior ..> AimAndFireParams : writes
    AimAndFireExecutor ..> WeaponTask : writes
    WeaponTask ..> EntityWeaponTaskTranslators
    WeaponTaskDispatcherSystem ..> WeaponTask : reads
    WeaponTaskDispatcherSystem ..> TurretSlew
    WeaponTaskDispatcherSystem ..> BallisticAim
    WeaponTaskDispatcherSystem ..> Muzzle
    FpsCameraDriver ..> OperatorFireModes : HUD mirror
```

*What the picture shows that prose hid:* no new class and no second fire path — SIGHT on a turret is ONE flag that crosses the wire with the task
it already belongs to; and the mode is still decided in ONE place (`OperatorFireModes.Of`), which the brain asks and the station only mirrors.

```mermaid
sequenceDiagram
    participant P as Player (station)
    participant B as Brain - OperatorControlBehavior
    participant X as AimAndFireExecutor.TurretPath
    participant M as Muscle - WeaponTaskDispatcherSystem
    P->>B: frame{ Trigger 1, LookFrom, LookDir, FirePref 0 } every frame
    B->>B: OperatorFireModes.Of(mount, pref 0) = SIGHT (turret MG default)
    B->>X: AimAndFireParams{ Point = LookFrom + LookDir x ZeroRange, Target none, AlongBarrel 1, Trigger 1 }
    X->>M: WeaponTask{ Engage, Point, AlongBarrel 1, rounds granted }
    loop each muscle tick
        M->>M: TurretSlew.Step toward Point (the slew rate - the gun lags a fast sweep)
        M->>M: cooldown run down? then WeaponFireIntent{ AtPoint, TargetPoint = Muzzle + barrel x range }
    end
    Note over M: no OnTarget gate - the round goes where the barrel points now. W-8c beyond-arc hold stays.
    P->>B: L pressed - FirePref 2
    B->>B: Of = LOCK - today's latch (point or unit, fires when it bears)
```

```mermaid
graph TD
    subgraph viewer["the player's node"]
        ST["PossessionStation / FpsCameraDriver<br/>(the map host's frame)"]
    end
    subgraph brain["the unit's Brain node"]
        OCB["OperatorControlBehavior<br/>(the unit's behaviour tick)"]
        AF["AimAndFireExecutor<br/>(WeaponTaskDispatcher's channel tick)"]
    end
    subgraph muscle["the unit's MuscleGround node"]
        WTD["WeaponTaskDispatcherSystem<br/>(each muscle frame)"]
        FPS2["FireProcessingSystem"]
    end
    ST -- "OperatorControlFrameEvent<br/>(interaction topic)" --> OCB
    OCB --> AF
    AF -- "WeaponTask + AlongBarrel<br/>(EntityWeaponTask translators)" --> WTD
    WTD -- "WeaponFireIntent" --> FPS2
    style AF fill:#eef
```

*Caption:* every box already runs every frame on its node today (the operator path is live); nothing new is registered, so nothing can be
unreached. ⚠ The one edge that can go silently dead is the wire: `AlongBarrel` must be added to BOTH `EntityWeaponTask` translators — a
muscle on another node would otherwise read `0` and keep the 0.5° gate (the silent-default pattern). Its rail runs the brain and the
muscle on two nodes.

| # | decision | ⭐ lean |
|---|---|---|
| **R-1** | which turret weapons default to SIGHT for a PLAYER | ⭐ `MachineGun`, `SmallArms` and `Autocannon` on a turret (rapid fire: a coax, an RWS M2, a minigun, the Bradley's 25 mm). `TankGun`, guided and arc weapons stay LOCK. ⚠ Autocannon is the one to confirm |
| **R-2** | the switch | ⭐ `L` toggles the selected weapon between SIGHT and LOCK, only where both make sense (a direct-fire turret weapon); a hand weapon is SIGHT only, an arc or guided one LOCK only (the key says *"LOCK only"*). The choice is per weapon, kept by the station for the possession, sent on every frame; the HUD shows `SIGHT` / `LOCK` beside the weapon |
| **R-3** | where SIGHT on a turret aims | ⭐ along the crosshair RAY at a fixed zero range — `LookFrom + LookDir × ZeroRange` — never at what the ray hits. Leading a vehicle aims at the air in front of it. ZeroRange: the mount's sight zero (`CE-1130`'s field), default 300 m. No lead, no superelevation (direct rounds have no gravity; if gravity comes, SIGHT stays un-corrected: the player holds over, as with a rifle) |
| **R-4** | when it fires | ⭐ every cooldown while the trigger is held, along the barrel as it points NOW — no 0.5° gate. A fast sweep shows the gun lagging (tracers); W-8c's out-of-arc hold stays |
| **R-5** | the AI, a remote or automatic weapon | ⭐ unchanged: they never read `AlongBarrel` (0) and keep the lock, `AimPoint.Middle`, the solve and the 0.5° gate. The player may still LOCK with `L` |
| **R-6** | hand weapons | ⭐ unchanged (§8g F-2: muzzle → the crosshair's point). ⚠ The same "background terrain" point exists there, but the eye is at the muzzle, so the error is the parallax of a shoulder — not worth a change now |

**Rejected — one line each:**
- *A third mode (`Free`) next to SIGHT and LOCK* — SIGHT already means "where I look now"; a third name for it splits one rule in two.
- *SIGHT on a turret aimed at the ray's hit point (today)* — leading puts that point on the terrain behind the target: the reported bug.
- *Keeping the 0.5° gate in SIGHT* — a sweeping gun holds fire until it stops; an MG must hose.
- *The station decides the mode* — §8g rejected it: the brain owns the latch; the station sends a PREFERENCE and mirrors the answer.
- *Lead computation for the player* — the user asked for none; it belongs to the AI's solution (R-5).

**Gates when built:** the operator rails of `OperatorControlBehavior` and `AimAndFireExecutor` (their feature suites), a two-node rail for
`AlongBarrel` on the wire, and a live check on `ua-weapon-systems` / a Bradley: lead a moving car with the coax — rounds pass in front of it.

### 8r.1 AS-BUILT (`CE-4143`, `2026-10-31`) — the diagrams above are TRUE except as marked

| design said | built | why |
|---|---|---|
| `AimAndFireParams` `+AlongBarrel byte` | ⚠ **no new field: the flag rides the `Operator` byte** — `Operator = 2` (`AimAndFireParams.OperatorAlongBarrel`), read through a computed `AlongBarrel` property | the struct is exactly its 32 bytes (`ActionParamsByteSize`) and every reader asks `Operator != 0`; `WeaponTask.AlongBarrel` and the `EntityWeaponTask` wire byte ARE real fields |
| the mode is decided when the press arrives | the brain asks `OperatorFireModes.Of(.., input.FirePref)` **every tick** | a held MG trigger keeps firing after the first round's `Pending` clears; that held path must also go along the barrel |
| R-1: `SmallArms` on a turret defaults to SIGHT | defaults to SIGHT, but `SmallArms` is the **PerShot** profile (`UsesTurretTask` false), so it keeps the per-shot SIGHT path — `AlongBarrel` never applies to it | W-12b: small arms never use the turret task |
| ZeroRange = the mount's sight zero | `OperatorFireModes.SightZeroMetres = 300` | ⛔ searched `FDP/Toolkits` for `SightZero\|ZeroRange\|ZeroMetres`, none: `CE-1130` has no DTO field yet |
| a turret pose → direction helper (maybe move to combat) | reused `Muzzle.TryOf(.., out muzzle, out forward)` — already in combat; round point = `muzzle + forward × max(50 m, distance to the task point)` | no second helper; a mount with no muzzle data keeps the on-target gate |
| a frame from an older station | `LookDir` zero ⇒ the old SIGHT (the crosshair's point, the gate) | silent-default guard: no point at the zero range of nothing |
| HUD `SIGHT` / `LOCK` | `AIM SIGHT  (L: switch)` / `AIM LOCK`; `LOCK only` / `SIGHT only` for 1.5 s after L on a weapon that cannot switch | `Hud.Lines(.., fireMode)` |

📐 **Rails:** `AimAndFireExecutorTests.CE4143_ARapidFireTurretGun_DefaultsToSight_…` (a) · `EmbarkNodesTests.CE4143_SightOnATurretMachineGun_…` + `CE4143_AFrameWithNoLookRay_…` (b) · `WeaponTaskDispatcherTests.CE4143_AlongBarrel_FiresWhileSlewing_…` (c) · `EntityTurretPoseTranslatorTests.WL2b_…` (AlongBarrel 1 and 0 over DDS) and `InteractionTransportTests` (look ray + `FirePref` on the wire) (d) · `PossessionStationTests.CE4143_L_SwitchesSightAndLock_…` (e).

### 8r.2 AS-BUILT — the zero is the crosshair's own distance (`CE-1299`), and a held weapon says why (`CE-2317`) *(ui, `2026-11-06`)*

```mermaid
graph LR
  EYE["camera eye (LookFrom)"] -- "look ray" --> HIT["what the crosshair is on (AimPoint)"]
  MUZ["muzzle, below the eye"] -- "barrel to SightPoint" --> HIT
  MUZ -. "⛔ was: barrel to the ray at 300 m — passes under HIT" .-> FAR["LookFrom + LookDir × 300"]
```
*What the picture shows that prose hid: the eye and the muzzle are two points, so a barrel aimed at a point on the eye's ray crosses that ray
only AT the point. A fixed 300 m point leaves the round (eye − muzzle) × (1 − r / 300) under the crosshair at range r — ~1.8 m at 30 m with
the eye 2 m up: "always to the feet" (CE-1299). A rifle hides it because its sight sits on its barrel.*

| §8r said | built | why |
|---|---|---|
| SIGHT on a turret aims at `LookFrom + LookDir × SightZeroMetres` | ⭐ `OperatorFireModes.SightPoint(lookFrom, lookDir, aimPoint)`: on the look ray, at the crosshair hit's distance when it is nearer than 300 m (and ≥ 3 m), else 300 m | the round meets the crosshair where the crosshair is; still a point ON the ray, re-read every tick — no lock, so CE-4143's "lead a car against far terrain" keeps the 300 m zero |
| — | ⭐ CE-2317: the HUD's `WEAPON HOLD: …` line — the unit's `ActionStatus` weapon row when it is a hold (`ActionStatusOf.IsHold` / `Label`, the gizmo's amber set, amber here too) | 🔒 *"i can aim but no way to shoot, something is blocking it"* — the executor already names the gate (`SystemHold`: not controlled · no gunner · not deployed · out of arc …); ⚠ `ActionStatus` is brain-local, so a remote Player client does not see it (the editor and a brain node do) |

📐 **Rails:** `EmbarkNodesTests.CE1299_SightOnATurretGun_ConvergesWhereTheCrosshairIs_SoTheRoundIsNotAtHisFeet` · `PossessionStationTests.CE2317_TheHud_SaysWhyTheWeaponHolds` (both red-proven).
⏭ CE-2317's blocking gate itself is not yet named: a live possessed `Technical_Zu23` with the HUD line on is the next measurement.

## 8s. AS-BUILT — empty hands strike (`CE-1298`, ui, `2026-11-18`) — build-state: BUILT

🔒 User: *"in FPS mode when I select the hand as the weapon … press fire, it will do some melee attack. Now, only a range box is shown, like if a weapon is locking, nothing happens."*

```mermaid
sequenceDiagram
    participant St as PossessionStation (HUD)
    participant Br as OperatorControlBehavior.OperateWeapon
    participant PH as PersonHands.EmptyHanded
    participant Me as Melee.Strike (the one blow)
    St->>PH: FireMode — hands mount, nothing held?
    PH-->>St: yes ⇒ SIGHT (no lock box)
    St->>Br: frame: ShotSeq+1, ShotTarget = the man under the crosshair
    Br->>PH: the selected mount is the empty hands?
    Br->>Me: Strike(self, target) — in reach, standing, not down, cooldown spent
    Me-->>Br: StrikeNotification + DamageAssessedEvent{Blunt}
```

*What the picture shows that prose hid:* the operator adds NO melee rule of its own — the hands mount (backend's H-1, a `Grenade` thrown-item mount) used to
put every press through the LOCK path (`OperatorFireModes.Of` ⇒ Lock for `Grenade`), and an empty hand had nothing to throw. Both sides now ask the ONE
predicate `PersonHands.EmptyHanded`: the HUD shows SIGHT, the brain strikes with the fist every brain uses (`Melee`: 5 damage, 3 s knock-down, 1.5 m
reach, 2 s cooldown — `ManualControlState.NextStrikeAt`). Out of reach / on nothing / inside the cooldown ⇒ no blow. A non-combatant's blow is his
hostile act (`HostileActs.Commit`, as a civilian brain's — CIV-4); a soldier's is not (AW-16's rule: combatants commit nothing).
⚠ Not designed, left as built: the target is the crosshair's unit only (no "nearest in front" search); no swing is drawn for a miss. Rail:
`EmbarkNodesTests.CE1298_EmptyHands_APressStrikesTheManInReach_OncePerCooldown_AndNeverLocks`.

## 8t. The use key boards by the door he stands at (`CE-13420`, `2027-01-01`, terrain) — build-state: BUILDING

🔒 User: *"a human player's avatar taking a vehicle using 'use' key can enter vehicle via its door."* · *"oh just normal enter/exit, no bail out"* (R-4476).
Neighbours: [Vehicle Appearance §6h](designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md) (the door data and the crossing, CE-13409 / CE-13418 — unchanged here) · §8h (the one use rule) · §8q (R-4096, another side's player).

### 8t.1 INVENTORY *(codebase-memory CLI `search_graph` `.*(BoardingDoor|OperatorUse|Embark|SeatDoor).*` (60, mostly design sections); grep `BoardingDoors.TryEnter|TryExit|SeatFor|FreeSeat`; `check_index_coverage` is not reachable through the CLI)*

| piece | where | role here |
|---|---|---|
| `OperatorUseActions.Vehicle` | `Possession/OperatorUse.cs:289` | the menu: Drive / Board by ROLE today |
| `Embarkation.SeatFor` | `Embarkation.cs:872` | ⭐ THE seat choice — read by the walk, the applier and the crossing |
| `BoardingDoors.TryPointFor` / `TryEnter` / `TryExit` | `BoardingDoors.cs` | the door of a seat; the crossing in and out |
| `EmbarkNodes` Embark | `EmbarkNodes.cs:202` | walks him to `TryPointFor(role)` — round the car when the role's first seat is on the far side |
| `PossessedBy` | `Possession.cs:434` | replicated: the owner node knows he is a player |
| `VehicleCabins.NearestFreeSeat` (CE-3759) | `Embarkation.cs:238` | ⭐ the precedent: a seat chosen by where he stands |

### 8t.2 Diagrams

```mermaid
classDiagram
  class OperatorUseActions { +For(actor, vehicle) UseAction[]
    -DoorEntry() "the door's entry, labelled by its name" }
  class BoardingDoors { +DoorAt(man, vehicle) OpeningDto "NEW: the door point nearest him"
    +SeatAtDoor(man, vehicle, role) int "NEW: a free seat of the role it serves"
    +TryPointFor() +TryEnter() +TryExit() }
  class Embarkation { +SeatFor(man, vehicle, role) int "a PLAYER: SeatAtDoor first" }
  class EmbarkNodes { Embark: walk to TryPointFor }
  class OpeningDto { Name; Seats; PointX; PointY }
  OperatorUseActions ..> BoardingDoors : DoorAt, SeatAtDoor
  Embarkation ..> BoardingDoors : SeatAtDoor
  BoardingDoors ..> Embarkation : SeatFor (TryPointFor)
  EmbarkNodes ..> BoardingDoors : TryPointFor
  BoardingDoors ..> OpeningDto
```
*What the picture shows that prose hid: the menu, the walk and the owner's seat all reach the door through ONE function (`SeatAtDoor`), so they cannot pick different seats.*

```mermaid
sequenceDiagram
  participant St as Station HUD
  participant Br as Operator brain (EmbarkNodes)
  participant Ow as Vehicle owner (Embarkation)
  participant Ca as Carry (BoardingDoors)
  St->>St: For() = DoorAt + SeatAtDoor ⇒ "Get in (front right)"
  St->>Br: use press (verb 0), role Passenger
  Br->>Br: TryPointFor(role) ⇒ SeatFor ⇒ HIS door ⇒ a step, never round the car
  Br->>Ow: EmbarkEntityCommand (role only — no seat on the wire)
  Ow->>Ow: SeatFor(role) ⇒ SeatAtDoor ⇒ the same seat (replicated positions)
  Ow->>Ca: tag.Seat
  Ca->>Ca: TryEnter(seat) ⇒ crossing through THAT door (the IG's clip)
```
*What the picture shows: no seat index crosses a node — every node recomputes it from the same replicated position, as the use rule already does (§8h.6).*

```mermaid
graph TD
  HUD["PossessionStation (player's node): OperatorUseActions.For each frame"] --> R["THE use rule"]
  B["OperatorControlBehavior → EmbarkNodes (brain node, per-entity phase)"] --> R
  B --> SF["Embarkation.SeatFor"]
  O["EmbarkationSystem (vehicle owner)"] --> SF
  SF --> SAD["BoardingDoors.SeatAtDoor — a possessed man only"]
  R --> SAD
  C["CarrySystem (position owner)"] --> TE["BoardingDoors.TryEnter(tag.Seat)"]
  AI["an AI man"] -.->|"never reaches SeatAtDoor: unchanged"| SF
```
*The dashed edge is deliberate: an AI man walks to his seat's door already; only a player picks the seat by where he stands.*

### 8t.3 Decisions

| | decision | why |
|---|---|---|
| D-1 | the door is the one whose point is NEAREST him (vehicle frame → world) | the door he stands at; a press from 4.5 m (`VehicleReach`) still names one |
| D-2 | its entry: the first free seat it serves; Driver ⇒ **Drive (…)** / **Pilot (…)**, Passenger ⇒ **Get in (…)**; all taken ⇒ refused, `SeatTaken` | the reason he can act on (go to another door) |
| D-3 | a type with no door points, or a door serving neither role ⇒ today's Drive / Board | "no doors ⇒ unchanged" |
| D-4 | `SeatFor` asks `SeatAtDoor` for a POSSESSED man only | ⛔ AI seating untouched while drone adds doors to many types (CE-13418) |
| D-4a *(CE-13466, `2027-01-01`)* | the verb follows the SEAT's role, so a type's data must say it: the door that serves the Driver leads to a Driver seat | ⛔ not "he keeps the role he asked for" (the handoff's reading): the menu already takes the door's seat role; the civilian car's seat said Passenger |
| D-5 | getting out: unchanged (`TryExit` by his seat's door, any man) | measured: `EmbarkedStateSystem.cs:96`, `Embarkation.cs:428` |
| D-6 | labels are built once (a table by verb × `DoorName`) | ⛔ the HUD calls the rule every frame (R-2084) |

## 9. AS-BUILT — S1 (`CE-3167` + `CE-3168`, `2026-10-11`)

| design said | built | why |
|---|---|---|
| a `MissionPlanClearProvider` class (Entity Commanding §2.5d) | ⭐ **`MissionControlExecutionSystem` IS the provider** (`IIntentClearProvider.ClearFor`), sharing one `EmptyPlan` with `CMD_ABORT_ALL` | it owns the plan's per-unit task order and version (`_taskOrder`, `_missionVersions`); a separate class would clear the components and leave those stale |
| `DELETE …/order` releases the unit | ⭐ **`AssignTacticalIntentEvent.Kind` (`Assign` / `Clear`)**, a `Kind` byte + `Flags` byte on `TacticalIntentRequest` | `DESIGN_Sensors_And_Doctrine.md` §7.7 already named the intent topic as THE one wire path *"which gains a `Kind`"*; `ClearBehaviorEvent` has no translator, so a release from a non-owner node would have gone nowhere |
| `GET …/order` reports finished / failed | ⭐ **`OperatorOrderOutcome`** (component 358, NoScenario, never sent), written by `BrainTickSystem.Finish` for an Operator run | the run's state is cleared on finish (CE-449); its outcome had nowhere to live. Read on the brain node; elsewhere the route says so |
| the service reads the geo transform | ⭐ `EntityOrders(world, map, IGeographicTransform?)` — handed in | the user's `2026-09-08` ruling: one transform, read through the interface the host resolved, never looked up by each consumer |
| `attack` in S1 | ⏳ refused with *"arrives with CE-3170"* — ⛔ SUPERSEDED by §10 (built) | the designated-target CombatPosture is S2; ordering a combat behaviour by name works meanwhile |
| — | the flags constant lives in `TacticalIntentFlags`, outside the DDS struct | the DDS generator serialises every member of a `[DdsStruct]`, constants included |
| "any node publishes, the owner resolves" (tactical-intent design) | 🔴→⭐ **`TacticalIntentEgressTranslator` on EVERY node** (`SimHostAuxiliaryTranslatorPack`), the ingress still Brain-only | 📐 found writing the cross-node rail: the egress sat inside the `NodeRole.Brain` branch, so an order published on a SimHost / map node reached nobody. ⚠ **The IG builds no auxiliary pack** (`NedIgTranslators`) — an IG station's order still needs its own egress: **S2 owns it** (the menu is the first IG-issued order) |
| — | `EditorHarness(productionBehaviors: true)` + the harness passes its `BehaviorRegistry` to the debug API | the networkless-editor rail needs real behaviours; the API names and checks them (silent-default rule) |

📐 **Rails:** `TacticalIntentResolutionSystemTests` (+3), `TacticalIntent{Egress,Ingress}TranslatorTests` (+1 each),
`MissionControlExecutionSystemTests` (+1), `CgfLogicPackTests` (+1 forwarding rail), `SimHostAuxiliaryTranslatorPackTests` (+4 cases), `DebugApiOrdersTests` (7, networkless editor), `EntityOrdersAcrossNodesTests` (1, SimHost → CGF over DDS).

## 10. AS-BUILT — S2 attack (`CE-3170`, `2026-10-11`)

```mermaid
classDiagram
    direction LR
    class EntityOrders { <<Hrot.Common>> + Attack(unit, targetNetId) }
    class CombatPostureParamsJsonDto { <<existing>> advance · assault · + target : EntityRef }
    class CombatPosture { <<C# BTree>> decide Parallel(1) + UntilTargetDown }
    class UntilTargetDown { <<NEW node, PostureNodes>> designates · tells memory once · Success when target down }
    class DesignatedTarget { <<NEW component 360, brain-local>> TargetPacked · InstanceId (the run) }
    class SquadAssignment { <<existing, the ONE reader>> TargetOf: designation FIRST, then the squad's }
    class TopThreat { <<EqsTacticsNodes>> designated + remembered + alive wins }
    class AdvanceAndAttack { <<PostureNodes>> hunting: goes to the last-known point, arrival does not end it }
    class IsAssignedTarget { <<utility input>> ranking bias }
    class LockTarget { <<PeekAndFireNodes>> fire-from-cover lock }
    EntityOrders ..> CombatPostureParamsJsonDto : target + assault
    CombatPosture *-- UntilTargetDown
    UntilTargetDown --> DesignatedTarget : writes
    SquadAssignment --> DesignatedTarget : reads first
    IsAssignedTarget --> SquadAssignment
    LockTarget --> SquadAssignment
    TopThreat --> DesignatedTarget
    AdvanceAndAttack --> DesignatedTarget
```

*What the picture shows that prose hid:* no branch of the posture was taught about orders. The designation joins the reader every
targeting step **already** asks (`SquadAssignment.TargetOf`, G4's one reader), plus `TopThreat`, which every fire, sensor and
close-to-throw step goes through. So Suppress, TakeCover's peek, Flank and the grenade close all follow the named enemy, with no
per-branch code.

| design said | built | why |
|---|---|---|
| "CombatPosture with a designated target" | ⭐ `DesignatedTarget` (component **360** — 359 at commit, moved at the ui merge, NoScenario, brain-local) keyed to the run's `BehaviorState.InstanceId`; nothing removes it | a later run carries a new instance id, so it never inherits the designation; no deactivator ordering to get wrong |
| — | ⭐ read through **`SquadAssignment.TargetOf`** (designation first, then the squad's) and **`EqsTacticsNodes.TopThreat`** (hard override while remembered + alive) | the seam law: the "target I was told to fight" reader already existed (CE-3158 G4). ⛔ No second reader. The squad's assignment stays a ranking **bias** |
| the order succeeds when the target is down | ⭐ `PostureNodes.UntilTargetDown` in the decide `Parallel(1)` — Success ⇒ the posture, so the order, **succeeds** (`OperatorOrderOutcome`) | RequireOne ends on the first Success (`Interpreter.cs` ExecuteParallel); "down" = `CombatLife.IsAlive` false (Health ≤ 0 keeps the body) |
| — | ⭐ the order **tells** the unit where the target is: once, as a memory contact with **no modality** (not "in sight") at the score of a contact just seen | an attack on a target the unit has not seen would otherwise rank nothing; with no modality `HasLineOfSight` stays 0, and fog of war applies again after that (it is forgotten ≈ 70 s unconfirmed) |
| — | 🔴→⭐ **`AdvanceAndAttack` hunts**: with a live designation its objective is the target's last-known point (re-issued when it moves more than the arrival radius), and **arriving does not end the posture** | 📐 found wiring it: the advance's arrival is a Success that ends the Parallel, so an attack would have reported "succeeded" on reaching the target's start point with the target alive |
| the HTTP `attack` kind | ⭐ `{kind:'attack', targetId}` → `EntityOrders.Attack` → `CombatPosture {"target":id,"assault":true}`; refuses self, unknown and killed targets (400) | `assault` per AQ89 D: obedience decides closing in, not bravery |

⚠ **Known limits:** 📐 **a HIDDEN named target is SUPPRESSED, not closed on** (`CE-3177`): the posture's utility decision has no "ordered to attack" input, so an unseen enemy scores Suppress (AQ89 A). The fire still goes to the named enemy, and a grenadier closes to throw under `assault`. A seen one is advanced on and hunted. Raising Advance under a live designation is a decision-scoring change for the behaviors lane. ROE `HoldFire` still holds the fire (the unit closes in without shooting), which is C-5's stated design. A target the unit
**forgets** drops out of `TopThreat`: the posture then fights whatever it ranks, and the order keeps running until the target is
down or the operator re-orders. An order from an IG station needs the IG egress (S2 `CE-3169`).

📐 **Rails:** `TacticsTreesTests` +3 (the named enemy is fought over a nearer one and the order succeeds when it is down · the designation dies with its run · an unknown target leaves the posture as authored) · `DebugApiOrdersTests` +1 (HTTP attack in the networkless editor: Operator origin, designation, `succeeded`, the three refusals).

## 11. AS-BUILT — S2 menu orders (`CE-3169`, `2026-10-11`)

```mermaid
graph TD
    subgraph Station["Every LIVE map host — MapInteractionPack.Build"]
        LAYER[map layer / ExCon menu click]
        ING[ContextActionIngressSystem]
        DISP[GlobalActionDispatchSystem]
        MO[MenuOrders — Move Here · Engage · Stop]:::new
        PICK[host's CanvasMapPickAdapter]
        EO[EntityOrders]
    end
    LAYER -->|GizmoMenuActionEvent| ING
    ING -->|GlobalActionRequestedEvent| DISP
    DISP --> MO
    MO -->|follow-up pick| PICK
    MO -->|polled each frame| EO
    EO -->|AssignTacticalIntentEvent| EGR[TacticalIntentEgress — every node, + the IG]
    IGX[IG ExCon menu: HandleContextMenuActionById] -->|registered id| DISP
    RB[ReplayBrowser]:::dead -. OrdersOffered unset: no items, no handlers .-> MO
    classDef new fill:#dff5e1,stroke:#2e7d32
    classDef dead fill:#fde2e2,stroke:#c62828,stroke-dasharray:4 3
```

*What the picture shows that prose hid:* the click → ingress → dispatcher edge. 📐 **CGF and IG scheduled the dispatcher but ran
NO ingress** (`contextIngress: null`), so on those two hosts no map-menu click ever reached an action: not the orders, and not the
pins, AI trace or layer control the pack already registered "on every map host". The ingress is the fix, not the orders.

| design said | built | why |
|---|---|---|
| `MenuOrderHandlers` in `MapInteractionPack` | ⭐ `MenuOrders` (`Hrot.Presentation`, the pack builds it, scheduled in `InteractionSystems`, a `RequiredSystem`); the host sets `MenuOrders.PickService` (Editor, CGF, SimHost window, IG — a resolver, each builds its pick after the map) | the silent-default rule: every host that has a pick passes it |
| follow-up picks | ⭐ the pick task is **polled each frame**, never awaited | `PickerToolHost` makes continuations asynchronous: an `await` would publish on a pool thread |
| — | 🔴→⭐ **`ContextActionIngressSystem` on CGF and IG** | 📐 found by the agent sweep: `contextIngress: null` on both (`CgfSubsystem`, `IgApplication`) — every map-menu action dead there |
| IG's menu | 🔴→⭐ `HandleContextMenuActionById` runs a **registered** id through the map's registry | it forwarded every non-IG id as a `ContextActionTriggered` that nothing on the IG reads and no translator sends |
| the IG station's egress (§9) | ⭐ `TacticalIntentEgressTranslator` in `NedIgTranslators`; the IG also publishes its `NetworkEntityMap` world singleton | no host builds both packs (IG / auxiliary), so it is never doubled; IG was the one map host without the singleton |
| an order on a non-Brain node | 🔴→⭐ **`EntityOrders` registers `AssignTacticalIntentEvent` on its own node** (its constructor) — `2026-10-16` (ui, a cross-lane fix) | 📐 found LIVE (`ua-air-strike`, `--mode all`): `POST /entities/{id}/order` on the SimHost perspective answered **500** — *"Managed event type 'AssignTacticalIntentEvent' was published without being explicitly registered"*. Only `CognitiveComponentRegistry` (CGF) registers it, so with production's explicit registration (`Program.cs`) the first order on a SimHost or IG node — HTTP, the unit menu, the RTS tool — threw, although the egress there was ready to forward it. `CE3167_AnOrderIssuedOnTheMuscleNode_RunsOnTheBrainNode` was BLIND: the harness leaves strict registration off; it now turns it on for its order |
| the picker's cancel | ⭐ `FdpLocationPickerGizmo(onCancelled)` → the adapter cancels the task | Esc / right-click only removed the gizmo: `PickLocationAsync` never completed |
| the replay menu has no orders | ⭐ `OrdersOffered` world singleton, set by the pack on live hosts; the unit menu offers the three items only there; a replay registers no handler | the replay records `BehaviorState`, so "has a brain" could not tell them apart |
| — | ⚠ orders are issued only where `PickService` answers (a station) — Stop too | a menu action relayed from a station to a headless node must not be ordered twice |

⚠ **Known limits:** ~~a WINDOWED node that also receives a station's relayed menu action would run it too (`CE-3178`).~~ ✅ FIXED `2026-10-11` —
measured by reading: the relay ingress accepts a batch on EVERY node whose world holds the anchor (`GizmoInteractionIngressTranslator`,
"is this id in my world"), not only the owner, so each windowed node with the unit would issue the order and open a pick. The relay
marks its `ContextActionTriggered` `Relayed`; the mark rides `GlobalActionRequestedEvent.Relayed` through the one ingress; the four
station actions register with `GlobalActionRegistry.RegisterLocal` and do not run for a relayed click (an ordinary action — Rotate —
still does). ⚠ So the external gizmo viewer's Move/Engage/Stop/Possess do nothing on the node it mirrors: it has no pick of its own
and an order needs one. The ReplayBrowser
~~runs no context ingress, so its own map-menu actions (Center View…) never fire either (`CE-3179`, pre-existing).~~ ✅ FIXED
`2026-10-11`: it runs the shared `ContextActionIngressSystem` in its world-following form (its world changes when a recording is
rebound), ticked before the dispatcher.

📐 **Rails:** `MenuOrdersTests` (7: move/engage picks → the order, cancel → nothing, Stop, headless → nothing, live vs replay menu,
the picker's cancel) · `SimHostAuxiliaryTranslatorPackTests` +2 (the IG pack carries the egress).

## 12. AS-BUILT — S3 RTS command tool (`CE-3171`, `2026-10-11`)

⭐ **Built as §8a draws it**, with no deviation in the classes or the sequence. `RtsCommands` and `RtsCommandGizmo` live in
`Hrot.Presentation/ScenarioEditor/Map/RtsCommands.cs`. The pack registers `ScenarioToolIds.RtsCommand` ("orders.rtsCommand",
Global arbiter, toggles on reactivate) and action `ToggleRtsCommand` (254) on live hosts only. `IMapPickService.EntityAt` is a
default-`-1` member; `CanvasMapPickAdapter` implements it.

| as-built detail | why |
|---|---|
| the tool arms only where `MenuOrders.PickService` answers | a headless host has no one to click; the tool reports Unserviceable (`ToolController` tells the operator) |
| the View menu item appears only with `OrdersOffered` (two `LayerControlGizmo` menu strings) | the same gate as the unit menu (§11): never in a replay |
| RMB on the clicked unit itself is skipped for that unit | a unit is never ordered to attack or walk onto itself |
| 🔴→⭐ found: `FdpPanelWindowsDumpTheirModelsTests`'s fixture used `[ComponentId(350)]` = `CoverClaim` | an order-dependent collision red; fixed with a test-only id. Two more fixtures in that suite reuse production ids (220, 221): `CE-3180` |

📐 **Rails:** `RtsCommandToolTests` (5: click / Shift / empty-ground select · RMB hostile attacks with every selected unit ·
RMB ground / friend / neutral moves · the gizmo is exclusive, routes its gestures, Esc leaves · offered and armed on a live map with
a pick, absent in a replay).
MCP tools: `order_entity` · `get_entity_order` · `release_entity` · `order_entities` · `lock_side` · `get_sitrep` (group Z).

## 13. AS-BUILT — S4a-S4c possession and manual drive (`CE-3172` part, `CE-3173` part, `2026-10-11`)

⭐ **Built as §8b's class and sequence diagrams draw them, with one moved responsibility:** the let-go after a possession ends is `PossessionSystem`'s, not `OperatorControl`'s (row below). The other deviations are additions:

| as-built detail | why |
|---|---|
| ⭐ **the possess / release / control calls live on `EntityOrders`** (`Possess` · `Unpossess` · `Control` · `HolderOf`), and the HTTP routes call them | §3.1's rule — ONE operator service (R-270): the FPS tool (S5) will call the same three, so HTTP and FPS cannot drift. §8b's `PossessRoutes` box is that service's HTTP face |
| ⭐ **`OperatorControl`'s node RE-ENTERS Manual whenever anything cleared it** (not strictly "once") | the paused task's MoveTo `OnExit` writes `Mode = None` when the possession pre-empts it; a strictly-once write could be overwritten in the same frames. Re-entering is idempotent (`IntentId++` only on a change) |
| a station is a NODE id: `EntityOrders.Station`, else the unit's `NetworkAuthority.LocalNodeId` (C-8) | every replicated unit carries this node's id, so no new singleton |
| `OrderRefusal.Possessed` (409): any order to a possessed unit, and control / release from a station that does not hold it | the ingress would refuse an Operator order under a Possession anyway — this says WHY instead of a silent drop |
| `PossessionSystem` is the first Input system of `CgfLogicPack` | its `AssignBehaviorEvent` is on the bus before the behaviour ingress reads |
| a unit with no frame yet holds still (axes 0, facing kept); once no possession runs, `PossessionSystem` zeroes `ManualDrive` and lets `NavigationIntent` go (the invariant *Manual lives only under a running possession*) | the resumed task starts from idle, never from the operator's last stick position. 🔴→⭐ **found by the rail:** the first build did it in an `OperatorControl` BTree deactivator, which never ran — a ROOT behaviour's deactivators do not fire on clear, by design (`DESIGN_Behaviour_Fault_And_Teardown.md`, rejected *"fire BTree deactivators on clear"*). The invariant also covers death and faults |
| ⚠ component ids: `DesignatedTarget` **360**, `OrdersOffered` **361**, `ManualDrive` **362**, `PossessedBy` **363**, `OperatorInput` **364** | 359 was allocated twice the same evening (ui's `WeaponPosture`); backend's three moved up one at the ui merge |
| event ids 5200-5202 (`PossessRequest` · `ReleasePossession` · `ControlFrame`) | a census of every event id on all lanes |

📐 **Rails:** `SopSlotTests` CE3172 ×3 (a possession pauses / refuses reactions / its release resumes; over a reaction; over the
idle choice, an Operator clear refused) · `CarKinematicsSystemTests` CE3173 ×4 (strafe at 60 %; turn on the spot, back at 60 %,
signed speed; a vehicle steers, brakes, reverses; no drive = hold still) · `DebugApiOrdersTests` CE3172 ×2 in the NETWORKLESS
editor world (possess pauses a hold, refuses an order, control frames walk the body east, an older frame is ignored, release stops
the body and resumes the hold; another station cannot drive or release — ⛔ and since `2026-10-28` (R-4096, §8q) cannot take over either: its possess is refused, `409 Possessed`, and the test is `CE3172_AnotherStation_CannotDriveOrRelease_AndR4096_CannotTakeOver`).
MCP tools: `possess_entity` · `release_possession` · `control_entity` (group Z).

### 13.1 AS-BUILT — S4d operator fire (`CE-3172` part, `2026-10-11`)

⭐ **Built as M-8 decided it:** the existing `AimAndFireExecutor` gained an OPERATOR mode — `AimAndFireParams.Operator`, `Trigger` (in
its padding) and `Point` (fills the 32 bytes). No second weapon executor.

| as-built detail | why |
|---|---|
| ⭐ the per-shot round at a point is ONE function, `FireAtPointExecutor.ShootAtPoint`, now used by `FireAtPoint` and by operator fire | measured before building: `FireAtPointExecutor` already WAS the point-target, no-sight, no-aim-time path; operator fire differs only in skipping the ROE (C-2), so it reuses the round instead of copying it |
| a turreted mount goes through the existing turret path with `WeaponTask.Point` (Target null) | the muscle already aims and fires at `Point` when there is no target entity (`WeaponTaskDispatcherSystem.cs:55`, `:98`); a moved point re-aims WITHOUT a new epoch, so rounds in flight keep counting |
| kept for the operator: ammunition, magazine, cooldown; skipped: seen-now, aim time, ROE, ⭐ **and the friend on the line** (R-11024, `2026-12-02`) — ~~no DIRECT round through a friend~~ SUPERSEDED | 🔒 user: *"Player's shot should ignore friends in the line"* — the guard held a possessed soldier's press while a friend stood on or under his crosshair (late, or never); the operator decides, as for the ROE and neutrals; the AI keeps it (`ShootAtPoint`: `obeyRoe &&`). A turreted mount's operator fire (`WeaponTask.Point`, Target null) never had the friend check. Was: *"the friendly line is a rule, not a decision"* |
| `OperatorControl` starts the weapon action once and steers its params in place each frame; stamped with the run's id | ⭐ `ChannelArbitrationSystem` cancels a channel action whose run ended — so a release (or death, or fault) stops the weapon by construction, no extra teardown |
| ⭐ `CE-1358` (supersedes the 0.25 s constant): the operator asks the mount's own cyclic rate (`OperatorCooldownFor` → 0 ⇒ `CooldownFor` = 60 / `RateOfFire`); `OperatorCooldownSeconds` = 0.25 s is kept only for a mount stating no rate | ⛔ before: always 0.25 s — an M134 fired 9 rounds in 2 s. The bursts are now stopped by the barrel heat ([Weapon Layers §5k](DESIGN_Weapon_Layers.md)) |
| 🔴→⭐ found by the rail: a unit with no `ActorCapabilityState{CanShoot}` is never dispatched | the dispatcher's existing gate; production soldiers carry it — the rail's fixture did not |

📐 **Rails:** `AimAndFireExecutorTests` CE3172 ×3 (per-shot fires at the point under HoldFire only while held, 3 rounds in 0.5 s at a
0.2 s cooldown; the AI's aimed fire still obeys HoldFire; a turret tracks the point, engages while held, re-aims with no new epoch,
every round spent once) · `DebugApiOrdersTests` CE3172 ×1 (a possessed HoldFire rifleman fires at the aim point while the trigger is
held, holds when released, stops for good on release of the possession).

### 13.2 AS-BUILT — S4e possession on a cluster (`CE-3172` + `CE-3173`, `2026-10-11`)

⭐ **Built as §8c draws it** — `dtManualDrive` (128) and `dtPossessedBy` (129) in the Brain group, the `Possess` (5) ·
`ReleasePossession` (6) · `ControlFrame` (7) interaction cases, codecs keyed on `PossessionSystem.OwnsBrain`.

| as-built detail | why |
|---|---|
| `EntityPossessedBy.Held`: the egress sends ONE `Held = 0` when the component leaves the brain; the ingress removes it | a release must reach every station, and a TransientLocal topic keeps the last sample per key — a disposal alone would not tell a late joiner |
| ⚠ the `ManualDrive` ingress takes the latest sample, with NO `Seq` check | the one writer is the brain (samples in order); its let-go and a new station both restart the sequence, so a seq check would DROP the stop — M-6's newest-seq rule stays the brain's, on the frames it receives. (Found while writing the translator, before any test ran) |
| `PossessedBy` ingress also in `EntityStatesIngressPack` | a pure IG skips the shared pack's ingress (the WL-6 lesson): without it no IG station would see who holds a unit |
| the three possession events and both components registered in `HrotSharedComponentRegistry` | the R-221 rule: each kind's event on every host |

📐 **Rails:** `InteractionTransportTests` CE3172 (possess, frame and release cross as their cases and arrive as the same events, marked
remote, every axis intact) · `PossessionReplicationTests` ×2 (axes applied on the muscle, the let-go lands; `PossessedBy` set, taken
over, removed by one release sample) · ⭐ `EntityOrdersAcrossNodesTests` CE3172 — **a live 4-node cluster**: SimHost possesses the
Rifleman, CGF runs `OperatorControl` at origin Possession, the body walks 1.5 m on SimHost, the IG sees the hold, release resumes the
task and every node forgets it.

⏭ **S4 is complete.** M-5 (the navmesh refusal) is `CE-3181` — built, §13.4. S5 (`CE-3174`) — §13.3.

### 13.4 AS-BUILT — M-5 the navmesh wall check (`CE-3181`, `2026-10-11`)

⭐ **Built as M-5 states, people only.** The muscle reaches the navmesh after all: `INavmeshProvider` is a managed world singleton
on every host that has one (`EngineBackedNavigationModule`), so §8b's deferral ("only if the muscle's provider is reachable") is
SUPERSEDED. `ManualMotion.KeepOnNavmesh` runs after `ManualMotion.Person` in the `Manual` walker branch.

| as-built detail | why |
|---|---|
| the step's END is PROJECTED onto the mesh: within 5 cm it stands; further, it slides to the projection when that is no further from the start than the step; no projection ⇒ refused | ⛔ `IsWalkable` is not the test — Recast's answer is "a polygon lies within the query extent", so a point just inside a wall passes it. The nearest mesh point IS the slide along the wall |
| a body whose START is already off the mesh moves freely | refusing it every step would trap a unit spawned (or pushed) off the mesh |
| the layer is `NavLayerSelection.For` (a pedestrian ⇒ Infantry) | the mesh the person would be planned on |
| a host with no navmesh singleton walks freely, as before | no regression where there is no terrain mesh |

📐 Rails: `CarKinematicsSystemTests.CE3181_*` ×2 (slides along a Recast-like wall and never passes it; a step with no mesh under it is
refused, and a body already off the mesh is not trapped).

### 13.3 AS-BUILT — S5 the FPS station (`CE-3174`, `2026-10-11`)

⭐ **Built as §8d draws it** — the classes, the sequence and the module edges are the ones in §8d's three diagrams; no box moved.

| as-built detail | why |
|---|---|
| `MapCamera3D.Driver` setter: detaches the old driver, cancels any animation, clears look/pan; `Update` and `HandleInput` delegate wholly while it is set | a half-finished fly-to or a held pan from before the possess would otherwise fight the driver's eye on the first frame |
| `MapCameraLayer.Update` returns early (and forgets its last pose) while a driver drives | M-9 / R-260: the FPS eye is never saved into the scenario camera, and the first still frame after release is not mistaken for an operator's move |
| `PossessionStation.HeldHere` keys on `PossessedBy.StationNodeId == EntityOrders.StationFor(unit)` — the same node id the possess was sent with | one definition of "this station" for both sending and following; a networkless editor is node 0 on both sides |
| `WeaponAmmo` carries the magazine too (`Mag0..3`, −1 when the weapon has none); the HUD shows `[rounds in magazine]` | the HUD would otherwise show a total the operator cannot fire without a reload |
| `WeaponAmmoMirrorSystem` (CGF simulation phase, after `NearMissSensingSystem`) mirrors mount 0 + mount children for units with `BehaviorState` this node has authority over, writing only on change | one writer on the brain; replicas never write it; a write per change, not per frame, keeps the Reliable topic quiet |
| `Possess (FPS)` (action 255) is offered only on hosts that pass a `PickService` | the same rule as Move/Engage (§11): a headless node has no operator to put in first person |

📐 **Rails:** `PossessionStationTests` ×4 (the driver seam replaces update + input and is told when removed; the station follows
`PossessedBy` into FPS and back to the 2-D pose it had, saving nothing; WASD/mouse/LMB become ONE control frame, the cursor locks,
Esc releases, detaching unlocks; the HUD text) · `MenuOrdersTests` CE3174 (the menu item possesses for this station) ·
`WeaponAmmoMirrorSystemTests` (mount + children mirrored, spend updates it, replicas untouched) · `PossessionReplicationTests`
CE3174 (the brain's count reaches the station over `dtWeaponAmmo`).

✅ **(V) acceptance — `2026-10-11`**, a real frame under Xvfb (`Map3DFrameRail.CE3174_V_TheFpsStation_DrawsTheFirstPersonView_AndTheHud`):
the production canvas + switch + `PossessionStation` follow `PossessedBy` into first person on a rifleman on test-town's street — eye
at standing height, an M1 across the street under the crosshair, the HUD with health and ammo per mount (the selected one marked).

![FPS station, first frame](assets/entity-control/fps-1-station.png)

⚠ The turret-mounted eye stays deferred (§8d).

⏭ ~~**Still open in S4:** ~~S4d operator fire~~ (built, §13.1); S4e the `ManualDrive` + `PossessedBy` descriptors and the `Possess` / `Release` / `ControlFrame` interaction
cases (until then possession works where the station, brain and muscle share a world — the editor). M-5 (the navmesh wall check)
did not land: the muscle's manual branch has no navmesh reach today — it stays its own row.

### 13.5 AS-BUILT — the operator's stance, the RTS tool live, first-person input (`CE-1074`, `CE-1075`, `2026-10-14`, ui)

> 🔒 **User, `2026-10-14`:** *"I will need to be able to switch the possessed character to crouched as well as lying pose (cycling using a key
> press). In RTS mode the key shortcut do not work, not even mouse click do anything."*

```mermaid
sequenceDiagram
    participant D as FpsCameraDriver (station)
    participant O as EntityOrders.Control
    participant P as PossessionSystem (brain)
    participant C as OperatorControl (behaviour)
    participant S as StanceRequest
    D->>D: C pressed ⇒ wanted stance = next(standing → crouched → prone → standing)
    D->>O: OperatorControlFrameEvent { …, Stance = StanceId + 1 } every frame
    O->>P: the bus (the R-221 interaction case ControlFrame off-node, Stance in its payload)
    P->>P: OperatorInput.Stance (newest seq)
    C->>S: Set(unit, stance, 0.4 s) — a version bump only on a change
```

*What the picture shows that prose hid:* the stance rides the SAME frame as the stick — no new event, no new route — and reaches the body
through the brain's one stance writer (`StanceRequest`, CE-2121), so the hit model, the fire chain and perception read it the tick it
is asked for (Buildings §3f).

⭐ **AS-BUILT `2026-10-25` (ui, `CE-1348`) — the DRAWN body follows smoothly.** The logical stance changes the tick it is asked for, but the
muscle reports its blend (`StanceStatus`) a tick later — first Idle in the OLD stance, then Transitioning from 0 — and the figure drew the
new stance for that tick, then snapped back to the old one: the head, and the first-person camera at its eyes, jumped down and up.
`StanceBlend` (beside `PostureBlend`) now owns the drawn stance: it moves to the logical stance over 0.35 s (crouch) / 0.8 s (prone) of sim
time, follows the muscle's progress when the muscle runs the same change and is ahead, never steps back, and turns round from where the
figure is on a change of mind. The hips (`MotionPose.HipZ`) follow the same blend. Rail `Map3DTests.CE1348_*` (red-proved).

⭐ **AS-BUILT `2026-10-25` (ui, `CE-1351`) — V locks the VIEW, never the steering; flyers fly on the keys.** A ground vehicle steers on A/D
whether hull-locked or not (⛔ SUPERSEDED: hull-locked, the mouse X steered); V turns the view with the hull, looking forward, and the
mouse looks off it from there. A helicopter or plane turns on A/D (the heading sent is the nose led `FlyerTurnLead` 0.8 rad to that side —
the helicopter turns at its rate, the plane banks into it; released, it holds its heading), never strafes, climbs on Q (or Space) and
descends on Z (or C), and its mouse is a free look (⛔ SUPERSEDED: it flew where the camera looked, a plane climbing on the look's pitch);
V locks its view forward too. 🔒 User, 2026-10-25. Rail `PossessionStationTests.CE1351_*` (red-proved); `CE1095_*` updated.
⭐ **`CE-1354` — the released heading is HELD, never re-read from the airframe.** 🔴 A frame reaches the motion two ticks after it is sent
(`OperatorInput`, then `ManualDrive`), and a helicopter closes a small heading gap in one tick: re-reading "the heading you have now"
each frame made H(n+1) = H(n−1), a one-turn-step swing every frame after the first turn (measured live). Captured once on release, the
loop has nothing to chase. Rail `PossessionStationTests.CE1354_*` (the closed loop, red-proved).

| as-built detail | why |
|---|---|
| `Stance` = `StanceId + 1`, 0 = no request — on the event, `OperatorInput` and the wire payload (`ControlFrameInteractionPayload.Stance`) | an HTTP or older frame that does not mention it keeps the stance the unit has |
| the station starts the cycle from the stance the unit HAS when first driven (`LogicalStance.Of`) and sends the wanted one every frame | a frame lost or a late joiner cannot leave it half-way; `StanceRequest.Set` is idempotent |
| HTTP `POST /entities/{id}/control` takes `"stance": "standing" | "crouched" | "prone"` | the AI player gets the same control |
| the HUD shows `STANCE …` and `C stance` | |
| 🔴→⭐ **the RTS tool received NO input in the editor** — its `InputCaptureBinding` was dropped from a FULL frame, so the terminal never routed a click or key to it (and the View menu lost its entries the same way) | fixed at the buffer, `CE-1071` (📄 [gizmos-1 §11.11](designs/gizmos-1/DESIGN.md)); ⭐ measured live: an XTest click on empty ground now publishes the tool's `SelectionChangeRequest` |
| 🔴→⭐ a Shift-click reached the tool as `Left \| ShiftMask` and matched no branch (`CE-1075`) | the gizmo masks the modifiers, as `SelectionInteractionSystem` and `EntityPlacementGizmo` already did; the mask IS the Shift |
| ⭐ a camera DRIVER holds the map's input: the gizmo terminal no longer polls the mouse under it, and the editor's hover card is off | every FPS shot was also a map click (a rubber band on the selection), and the card at the locked cursor was the possessed man's own |
| ~~⚠ the RTS tool's RMB is also the 3-D camera's look button~~ | ✅ answered by the user and built — §13.6 (`CE-1077`) |

📐 Rails: `DebugApiOrdersTests.CE1074_*` (networkless editor: crouched, kept, prone, standing — one version bump per change) ·
`PossessionStationTests.CE1074_*` (C cycles, every frame carries it, the HUD says it) · `RtsCommandToolTests.CE1075_*` (the armed tool
keeps its binding in a full frame and a bus click reaches it; Shift-click adds).

### 13.6 AS-BUILT — the menu's keys work on the map, and the RTS right button (`CE-1076`, `CE-1077`, `2026-10-14`, ui)

> 🔒 **User, `2026-10-14`:** *"in RTS mode a right click commands and a right drag only looks"* · *"i meant the keys shown next to the order
> name in the entity context menu (M = move, A = attack, ESC = cancel command), i supposed they would work plainly for the currently
> selected entity."*

```mermaid
sequenceDiagram
    participant K as MapCanvas (typed key)
    participant L as MenuShortcutKeyLayer
    participant S as MenuShortcuts (pack system)
    participant M as ContextMenuProjectorGizmo.MenuJsonFor
    participant I as ContextActionIngressSystem → dispatcher
    participant O as MenuOrders
    K->>L: HandleKeyInput(M) — only keys no panel took
    L->>S: MapShortcutKeyEvent{M, Ctrl/Alt?} — none in first person
    S->>S: a tool other than RTS armed? stop
    S->>M: the PRIMARY selected unit's menu
    M-->>S: the enabled item showing "M" = Move
    S->>I: GizmoMenuActionEvent{unit, Move} — what a click sends
    I->>O: Begin(Move, unit) → the location pick (Esc cancels it)
```

*What the picture shows that prose hid:* the key never names an action — it is looked up in the SAME menu the right click shows, and sent as
the SAME event a click sends, so the key, the menu and its follow-up pick cannot disagree (a disabled item stays disabled, a unit whose
class has no Attack has no A).

| as-built detail | why |
|---|---|
| ⭐ every item that shows a key works: M Move, A Attack, H Hold, P Possess, C Center View, Space Select, R Rotate (an area's E Edit Shape, a zone's L Load) | the shortcut text was a display hint only (gizmos-1 §10, Orders D4-D) — now it is what it says |
| ⭐ the target is the PRIMARY selected unit, else the only selected one | a menu click on that unit does the same; plain orders stay one unit (Orders §13.12 **O6** — "every menu order on the selection" was rejected there) |
| ⭐ Esc is not a menu item: it already cancels the pick a key opened (`CE-3175`), and leaves RTS mode | |
| not while a tool holds the map (a pick, a placement — `ToolController.ActiveModal`) — except the RTS command tool; not with Ctrl / Alt; not in first person | a tool owns its keys; Ctrl+C is the application's; in FPS W/A/S/D/C drive the unit |
| ⭐ **RTS: a right CLICK commands, a right DRAG only looks** (`CE-1077`) — the order goes on the release, at the PRESS point, when the mouse moved in at most `RtsCommandGizmo.ClickMaxMoves` (3) frames | it commanded on the press, so every 3-D look ordered a move too |
| `MapShortcutKeyEvent` = event id **8064** (after the gizmo interaction events 8061-8063; free on every lane) | |

📐 Rails: `MenuOrdersTests.CE1076_*` ×3 (the selected unit's M / A / H / P / C through the same menu action, nothing with no selection,
Ctrl, an unknown key or a busy tool, yes in RTS mode; the key layer forwards and is silent in first person; the shortcut text and a
disabled item) · `RtsCommandToolTests.CE1077_*` (a drag orders nothing, a jittery click orders at the press point) ·
`MapSelfCheckTests` (the new system is declared and scheduled).

### 13.7 AS-BUILT — the operator's weapons: a click is one shot, weapon and ammo keys, the HUD (`CE-1078`, `CE-1079`, `CE-1080`, `2026-10-14`, ui)

⭐ **Built as §8e draws it** — the class, sequence and module diagrams there are the as-built; no box moved. The details the diagrams do not
carry:

| as-built detail | why |
|---|---|
| the latch lives in `OperatorControlBehavior.ManualControlState` (`ShotSeq`/`CancelSeq`/`AmmoSeq` seen, `Pending`, `PendingTarget`, `PendingPoint`, `Cap`) | the behaviour sees the executor's round count (`AimAndFireExecutor.RoundsFiredOf`), so it knows when the locked round LEFT — the station only guesses (the mount's count dropping) for its HUD |
| a weapon action restarted while a shot waits (an out-of-arc failure, a new possession) re-arms the cap at 1 | the new action counts its rounds from 0 (`OnEnter`); keeping the old cap would let several rounds go |
| a frame `Seq` that goes BACKWARDS (a new station took the unit) zeroes the seen counters | each station's counters start at 0; without it a take-over would read as presses |
| operator `Rounds` = a CAP: `TurretPath` caps the grant (its existing `p.Rounds` line) and skips the `Success` end; the per-shot path refuses a round past it | the field already meant "how many rounds" (32 bytes are full — §8e rejected a new field) |
| operator `Target` set ⇒ `WeaponTask.Target` = the unit (the muscle aims at `AimPoint.Middle`, follows it as it moves); the epoch moves when the locked unit changes | the AI's own path — `fresh` now compares `p.Target` for both |
| the operator has no aim time / lock (`lockSeconds` only for `!op`) | C-2, unchanged |
| `FireAtPointExecutor.ShootAtPoint(…, ammo)` now stamps `WeaponFireIntent.AmmoGuid`; operator per-shot rounds also `SpendLoaded` | ⚠ §2a of Missiles & Ammo said operator fire "carries the loaded round" — true only on the turret path; the per-shot path now does too |
| `WeaponMountQuery.MountEntity` is public; `FireAtPointExecutor`'s private copy routes to it | one lookup for "the entity holding mount N's WeaponState" |
| `WeaponAmmo` + wire `EntityWeaponAmmo` grew `Load0..3`, `LoadRounds0..3`, `Busy` (appended) | the HUD on another node has no `AmmoLoadout` (Missiles & Ammo §1 — the mirror was always meant to carry the loaded round) |
| the crosshair: `FpsCameraDriver.Aim` picks `PickFilter.All`; `EntityBoxPicker` skips `EntityBodyLayer3D.FirstPerson` | measured: a ray from inside the own hull meets it on the way OUT (`RayBox` returns the exit distance), nearer than anything — the rail proves the own tank would win |
| HUD: `> 1 CANNON  120mm APFSDS 19  41/42  F: 120mm HEAT-MP  LOADING` — numbered as its key; names from the TKB (a trailing " round" dropped; no `/max` when the weapon states none); an orange box on the locked target; a yellow ring where the selected turret's gun points | ⚠ the ring follows the pose, which carries the ballistic elevation, so at long range it sits a little above a laid gun |
| 🔴→⭐ the HUD moved from the window's bottom-left corner to UNDER THE CROSSHAIR (`PossessionStation.HudOrigin`: 0.07 of the height below it, ending 0.05 of the width right of it), on a dark backing; the keys on two lines | measured live (a 2200×1200 window): the editor draws the map FIRST and ImGui after (`Program.cs`), so its docked left column and bottom log covered the corner HUD — it was never visible in the editor (the §13.3 (V) frame was a bare canvas); the crosshair sits right of the open map's centre, so a block centred on it was cut by the right panels |
| keys: `1`–`4` only select a weapon that exists; `F`, LMB press, RMB press are counters on the frame (`OperatorControlFrameEvent`, `ControlFrameInteractionPayload` appended, the HTTP control route's `shot` / `cancel` / `ammo` / `shotTarget`) | |

✅ **Seen live `2026-10-14`** (editor under Xvfb, a 2200×1200 window, XTest input; `tt-nav-los`, possessing the M1 "Hostile B"): the gun ring
settles on the crosshair after a 167° turn of the look (the turret follows); a click right after a 90° turn fires ONE round about 1.4 s later
(42 → 41, APFSDS 20 → 19) and nothing more; `F` cycles APFSDS → HEAT-MP → HE-FRAG → APFSDS with LOADING during each switch; `2` selects the
coax. ⚠ Two of eleven injected `F` presses were not seen (each was the first key after XTest pointer moves); 5 of 5 in a row were.

![FPS HUD on the M1](assets/entity-control/fps-2-tank-hud.png)

📐 **Rails** *(each in its feature's suite)*: `AimAndFireExecutorTests.CE1078_*` ×2 + `CE1079_*` (a locked shot turns the turret to the unit and
fires one round once it bears; per-shot one round at the unit; a round switch holds, then the loaded round leaves) · `AmmoChoiceTests.CE1079_*`
(next type with rounds, skip empty, wrap, one reload, the AI's choice forgotten) · `WeaponAmmoMirrorSystemTests.CE1079_*` (the breech, its rounds,
LOADING) · `PossessionStationTests.CE1078_*` + `CE1079_*` ×2 (counters, lock, RMB, F, 1-4; the HUD line; the HUD's place) ·
`Map3DPickingTests.CE1080_*` (the crosshair sees the unit, never the own hull, aims at the box hit) · `InteractionTransportTests.CE3172_*` and
`PossessionReplicationTests.CE3174_*` extended (the new frame and ammo fields cross) · `DebugApiOrdersTests.CE1078_*` ×2 (through the real
possession: one press one round, ~~a press during a reload waits, RMB drops it~~ ⭐ a press during a reload is DROPPED (CE-4344, user `2026-11-08`: *"a shot that cannot fire NOW must be dropped"*; the rail re-pointed by CE-3447 `2026-11-14`) and only a press once ready fires; a grenade ignores a held trigger).

#### 13.7a CORRECTION — a locked shot goes to the crosshair point ON the unit, not his middle (`CE-1125`, `2026-10-16`, ui)

🔒 User: *"in FPS mode when i aim at character and fire i always hit the belly of a standing figure like if the aiming raycast ignore the
point where i am aiming."* 📐 Measured: the station sent the box hit (D-4) and the unit's id; the brain passed both on; but the per-shot
path of `AimAndFireExecutor.OperatorFire` aimed a locked shot at `AimPoint.Middle(unit)` and dropped the point — a standing man's middle
is his belly. The rail `CE1078_PerShot…` even pinned "at the unit, not at the point" (it still holds: its point is 40 m off the unit).

| ⭐ rule (supersedes D-1's "aims at its unit" for the per-shot path) | |
|---|---|
| the brain holds a locked point IN THE UNIT'S FRAME (`AimPoint.ToUnitFrame` at the press, `FromUnitFrame` each tick) | the shot still follows him as he moves and turns (D-1), now to the same spot on him |
| `AimPoint.Operator(unit, point)` — the point while it is within `OnUnitMetres` (1.5 m) + his hull height of his middle, else the middle | one rule for the shot (executor) and the HUD ring (`PossessionStation.LockedWorldPoint`) |
| ⛔ unchanged: the turret path | a turreted or guided weapon's lock keeps naming the UNIT (the muscle follows it; a missile locks on him) — fired at his middle |
| a bullet then strikes the part its ray meets | `HitResolutionSystem` (CE-3209) — so the head point is a head hit |

Rails: `AimAndFireExecutorTests.CE1125_ALockedShot_GoesToTheCrosshairPointOnTheUnit_NotHisMiddle`, `CE1125_APointOnAUnit_FollowsHim_AsHeMovesAndTurns`.

### 13.8 AS-BUILT — the manual test's fixes: the HUD, stance keys, the attack modifier, the cockpit (`CE-1131`, `CE-1132`, `CE-1139`, `CE-1140`, `CE-1143`, `2026-10-16`, ui)

🔒 User, manual test `2026-10-16` ([tracker](blueprints/Blueprint_Issues_Tracker.md) CE-1131 … CE-1145). No box in §8a/§8e moved; the details:

| as-built | why |
|---|---|
| ⛔ **§13.7's HUD placement SUPERSEDED:** the HUD sits at the **bottom-left of the map's visible area** (`OpenMapArea` — the dockspace's central node, so a docked panel never covers it), 16 px in; Roboto (`HudText`, the entity cards' font) at 20 px, 24 px lines; each kind of line its own colour (`Hud.ColourOf`: the unit, the weapon, the stance, the keys) | 🔒 *"HUD font ugly, use the entity labels/card font, bottom-left, coloured texts"* |
| stance keys: **C** toggles crouch, **Z** toggles prone, **Ctrl held** crouches (not from prone), **Shift** runs (`Gait` 0 = full speed — unchanged); the frame sends the EFFECTIVE stance; the HUD's stance line says `RUN` | 🔒 *"Shift+W run, Ctrl hold crouch, prone toggle key"* — supersedes §13.5's one cycle key |
| 🔴 **CE-1139 root cause:** the IG world carried no `StanceIntent`, so `LogicalStance.Of` answered Standing — the brain's crouch reached the brain and the muscle but never the IG's figure, and the eye rides the drawn head. ⭐ The IG now takes both stance topics in (`AnimationReplicationModule.RegisterStanceViewerOn`; [Decision Layer §3.3g](DESIGN_Decision_Layer.md)) | 🔒 *"switching FPS posture does not seem to move the camera"* |
| the RTS tool: **Ctrl + RMB attacks whatever is under the cursor** (any side); a legend (`RtsModeState.Legend`) top-left while armed, a red reticle at the cursor while Ctrl is held | 🔒 *"how to switch to attack mode … would not matter if ctrl or shift-click activated the attack"* |
| ⛔ SUPERSEDED by §8o (`CE-1200`, `2026-10-21`): ~~in first person in a vehicle the own vehicle's body is not drawn~~ — it is drawn, from a crew eye | 🔒 *"flyer cockpit view cluttered"* — the eye was the cause |
| ⚠ **CE-1133 not reproduced:** select A+B, click C, right-click the ground orders only C through the real pack (`RtsCommandToolTests.CE1133_*`) | the order loop reads the selection the map shows; the reported case needs a repro (which view, how the units were deselected) |

Rails: `PossessionStationTests.CE1143_*`, `CE1140_*` ×2, `RtsCommandToolTests.CE1133_*`, `StanceWireTests.CE1139_*`, `IgRoleComponentRegistryTests.CE1139_*`.

## 8. Known limits and defects found while designing

| | |
|---|---|
| ⚠ mission timers keep running during possession | a phase change while possessed is refused by rank (Possession outranks Superior); on release the unit resumes its OLD task while the plan has moved on — accepted for v1 |
| ⚠ a vehicle under manual drive can enter a building | M-5 checks walkability for people only (built, §13.4) |
| ⚠ `EntityBoxPicker` returns the entity's **position**, not the hit point | the operator's aim at an entity aims at its origin; fine for v1 |
| ✅ `CE-3175` | ~~the map canvas and the gizmo layer **both drain** Raylib's typed-key queue~~ — FIXED `2026-10-11`: the canvas is the one drain and hands the keys to the gizmo layer for its terminal. ⚠ Wider than first read: no key PRESS reached any backend gizmo, so Escape cancelled none of them. 📄 `docs/designs/gizmos-1/gizmo-input-focus-design.md` §6.2d |
| ✅ `CE-3176` | ~~`KinematicsMode.None` is driven as Direct and the PathToPoint bridge writes None with a speed~~ — FIXED `2026-10-11`: the pending state holds at speed 0 and the path response restores the intent's speed. 📄 `docs/designs/navig-2/Navigation_Design_v2_0.md` §3.1 |
