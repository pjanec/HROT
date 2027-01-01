<!--STATUS
state: LIVE
build-state: BUILT (§9.6 the wire out of the engine, CE-3943, 2026-12-31) · BUILT (§12 seats on one node, Q114 — S12-1…S12-4 built 2026-11-21; as-built §12.4) · BUILT (S1, §9.4/§9.5 — run live) · BUILT (S2, §10.4/§10.5 — run live) — the architecture APPROVED by the user 2026-10-31 (§2 R-4101…R-4103; §5 D-1…D-16 "Accepted")
updated: 2026-11-21 (§12 seats on one node — the build design of Q114 rev 2) · 2026-11-05 (§9 S1 technical design, §7 answered there) · 2026-10-31 (rev 2 — gameplay as PACKS composed by choice, never in the orchestrator; the name DEPLOY; a Player with no gameplay server observes) · 2026-10-31 (rev 1 — superseded, see HISTORY)
current-answer: ⭐ §12 seats on one node (Q114, R-11011; BUILT — the as-built is §12.4) · §10 S2 design (roles, spawn areas, death, respawn) · §9 S1 technical design (classes, sequence, who ticks what; §7's three answers) · §2 the rulings · §4 the diagrams · §5 decisions D-1…D-16 · §6 slices · §7a the AUDIT of hard-wired gameplay (G1…G7, B1/B2; candidates await the user)
stale-below: §8 HISTORY (rev 1: the join on the master's ClusterOpRequest, a ReservedFor component — superseded)
known-rot: docs/blueprints/Architect_Question_91_Player_Nodes.md §0 "a Player is an ordinary IG node (NodeRole.Map2D), no Player role" — the NAME is superseded by R-4101 (IG is the obsolete name of the Player); being a player stays a composition choice
known-conflict: none
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md CE-4208 — OWNS the rule this section applies (every DDS type on the network side, built from no engine type)
  - designs/training/DESIGN_Training_Stations_And_Equipment.md — §6 / §19: the training check-in goes through THIS deploy server (DeployRequest APPENDS Trainee, CheckIn, Devices[] and the cabin fields — the [DdsManaged] house pattern); SpawnArea gains Mode (Area · Point), Role and Site; the server outfits the man (EquipAtSpawn, pre-allocated ids) and stamps TraineeOf; a training Leave despawns
  - designs/training/DESIGN_Training_Data_And_Rules.md — §10: a training TRAINEE ROLE spawned at a trainee start (a point spawn area) through S2, and a binder that starts the attempt when his station possesses him
  - designs/training/DESIGN_Trainee_Training_And_Assessment.md — §20 adds a SECOND station flow beside the deploy flow: the self-training TrainingFlowSystem (one flow per station, a shared IStationFlow seam)
  - designs/devices/DESIGN_Simulated_Devices.md — simulated devices: the devices a playable slot is issued, operated from its station
  - docs/blueprints/Architect_Question_114_Seats_On_One_Node.md — proposes the deploy server in the editor, a local gameplay wire beside the DDS one, one DeployFlowSystem per gateway seat (R-11010) — awaiting the user
  - docs/UX/DESIGN_Seats_And_Hats.md — the Player and the Observer as SEATS (what they may do), possession as the Embodied hat
  - docs/PLAN_Training_And_Gameplay_Engine.md — the ranked engine items (scenario rules, skill amplifier, performance evaluation, fun features) the deploy's S2/S3 feed
  - docs/DESIGN_Node_Features.md — OWNS the feature switches: the deploy server is the feature gameplay.deploy-server (D-3), and §7a's G1…G6 become hud.* features
  - docs/blueprints/Architect_Question_91_Player_Nodes.md — OWNS what a Player node is in the CLUSTER (admitted, caught up, acts by REQUESTS to the owner); this design adds what it does as a GAME client once admitted
  - docs/DESIGN_Node_Roles_And_Policies.md — §3.2–§3.4 OWN composition by role (R-4000 one code path; R-4005 a role is what a host does); the gameplay packs are composed through that same mechanism
  - docs/DESIGN_Cluster_Membership_Use_Cases.md — OWNS UC-17…24 (the multiplayer acceptance, CE-4080); §6 here adds UC-25…28
  - docs/blueprints/Architect_Question_110_Readiness_Protocol.md — OWNS admission (AdmissionPolicy, the Lobby); a deploy starts only once a Player is admitted and caught up
  - docs/DESIGN_Cluster_Load_Phase.md — §11.8 OWNS the Player's waiting screen (LoadingScreen, HostGatePolicy.Player); the deploy screen follows it
  - docs/DESIGN_Entity_Control.md — §8q OWNS R-4096 (StationClaims); D-8 gives it a player's side and reservation from the player slot when a gameplay server exists
  - docs/DESIGN_Unit_Camera.md — OWNS the Observer camera every observer uses
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §6 OWNS the pilot models and "a hand-over keeps the pose" (a plane deployed into in flight)
  - docs/DESIGN_Entity_Creation_Unification.md — OWNS EntityCreationRequest (the one creation path) and AllocateNetworkId (how the deploy server knows the man it asked for — CE-4266)
  - docs/DESIGN_Decision_Layer.md — §4 OWNS the paused task a possession leaves and resumes
  - Hrot/Engine/Hrot.Traffic/TrafficPack.cs — the PRECEDENT for an optional feature as packs (Serving on one node, Mirroring on the others)
-->

> ⛔ **HISTORY note (R-4223, CE-4528, `2026-11-14`)** — the Node MCP server (`tools/ai-debug-mcp`: its tool catalog, generated `SKILL.md`, skill parts and generators) named in this document is **removed**. The debug API is plain HTTP and describes itself: `GET /help` (or `Hrot.ClusterRunner --help-api` before anything is started) and `GET /capabilities` — [`DESIGN_Debug_Api_Http_Only.md`](DESIGN_Debug_Api_Http_Only.md). Every mention of the server, its tools or its generated files below is HISTORY; tool names map to routes in `GET /help`.


# DESIGN — **a player deploys into the game** *(side → placed unit or role → spawn → possess, or observe)*

> 🔒 **User, `2026-10-31`:** *"a player that is joining a game will somehow need to choose the side. And once that is done, you will also need
> to choose the character to be played … spawn locations for red team, spawn location for blue team … the game should possess that entity … And I
> would like also some observer mode"* · *"The naming should be distinct from generic node joining"* · *"Deploy name is accepted."*

## 1. The idea in one line

A **gameplay server** — a pack an ECS node composes only when the exercise is a game — owns every player decision; a **Player** host
composes a **gameplay client** pack (the deploy screens); the two talk on their **own** gameplay topics. The orchestrator, the master and
the CGF / SimHost roles are **untouched**: a military simulation composes none of it and runs exactly as before.

## 2. Rulings (✅ user, `2026-10-31`)

| id | ruling | the user's words |
|---|---|---|
| **R-4101** | **"IG" is the obsolete name of the PLAYER.** New work says *Player*; where code or docs say IG, the Player is meant | 🔒 *"the IG is just an obsolete name for something we now call player"* · *"IG is no longer used, this is a relict"* |
| **R-4102** | **Gameplay is an EXTRA, composed as packs — never in the orchestrator, never degrading the military simulator.** CGF, SimHost and the orchestrator stay usable with no gameplay; a node becomes a gameplay server, and a host becomes a player, by the COMPONENTS it composes into the shared bootstrap | 🔒 *"the gameplay logic is just an extra which shouldn't reduce or degrade the general military simulation use of the simulator"* · *"The system should stay something like a toolkit where we can assemble the desired functionality from components"* · *"being a player is a composition choice"* |
| **R-4103** | **A Player with no gameplay server in the cluster is an OBSERVER** | 🔒 *"An ES player without a gameplay server capabilities in the system becomes an observer."* |
| **R-4104** | **A gameplay feature MAY live in the core when it is SWITCHABLE** — on or off, the off state leaving the military simulation exactly as without it (nothing recorded, nothing drawn). A pack is still the answer for gameplay that adds DECISIONS or WIRE (the deploy server, AW-23) | 🔒 *"It's usually not a big problem if some feature is hard-coded as part of the core, but it needs to be switchable on or off in such a case."* |

## 3. INVENTORY *(`2026-10-31`)*

Queries run: `scripts/cbm.sh search_graph` Class `.*(Player|Spawn|Respawn|Lobby|Join|Observer|Spectat|Loadout|Kit|Role|Side|Force|Team).*`
→ 14 (none a join / deploy / spawn-point / loadout class) · grep `class .*(Player|Possess|Spawn|Zone|Observer|Spectator|Loadout|Seat)` → 80 ·
grep `class .*(Pack|Plugin|Feature|Composer)` → 19 packs · a docs sweep of `docs/` + `.dev/` (player nodes, membership, admission, possession,
observer, spawn, loadout, score).

| what exists | where | used here as |
|---|---|---|
| composition by role: a host's plan declares `.Capability(role, INodeCapability)`; the shared base registers their systems and modules | `NodeCompositionPlan.Capability`, `INodeCapability` (`Hrot.Common/Infrastructure/NodeCapability.cs:142, :276`) | how BOTH gameplay packs are plugged in |
| an optional feature as packs | `TrafficPack.Serving()` / `.Mirroring()` (`IgNodeBootstrapper.cs:249`, `CgfNodeBootstrapper.cs:139`, `SimHostNodeBootstrapper.cs:312`) | the precedent |
| a node advertises capability TOKENS to the cluster | `NodeCapabilitiesTopic` (durable), `CapabilityTokens`, `NodeRoster.Supports(node, token)` | `hrot.gameplay.server` — how a Player learns a server exists |
| the orchestrator has NO ECS world | `OrchestratorSubsystem.cs:44-48` (*"this subsystem has no ECS kernel"*) | why the server is NOT there |
| the master's request pair is read only by the master | `ClusterOpMasterTranslator` reads; `ClusterOpEgressTranslator` only writes | why the deploy does NOT ride it |
| a Player's waiting screen, composed once per process | `LoadingScreen` (Player policy), `LocalWindowController.ComposeRunControls`; gate `ClusterView.GateOpen(Player)` = `IsLocalPlayReady ∧ CanOperate` | the deploy screen's pattern and its "may I start?" |
| possession by request, decided on the brain; R-4096 claims; a station's side from the held unit | `PossessionSystem`, `EntityOrders.Possess`, `StationClaims` (Entity Control §8c, §8q) | unchanged; D-8 adds the slot as a first source |
| ⛔ SUPERSEDED `2026-11-05` (CE-4266): ~~a new unit carries its request's GUID on every node — `CreationRequestId`~~ — removed; the deploy server pre-allocates the man's network id (`EntityCreation.AllocateNetworkId`) and finds him by it | `GameplayServerPack.SpawnerOf`, `DeployProcessorSystem.ResolveSpawns` | the server's "the man exists" |
| who possesses what, on every node | `PossessedBy { StationNodeId, Mode, Epoch }` + translators | the Player's "I have it" |
| drawn areas with their own TKB type | `WeatherRegion`, `StoneSource` (`PlacementToolRegistry.Graphics`) | the spawn area (S2) |
| a plane possessed in flight keeps flying | `FixedWingModel.cs:56-72` (*"possessed already flying"*); the look starts on the hull's heading (`PossessionStation.cs:1286`) | D-12 — no new code |

## 4. Diagrams

```mermaid
graph TD
    subgraph milsim["military simulation — unchanged, composes NO gameplay"]
        ORCH["Orchestrator node<br/>OrchestratorCore (no ECS)"]
        CGF["CGF node (Brain)"]
        SIM["SimHost node (Muscle)"]
    end
    subgraph server["a gameplay SERVER = an ECS node that composes the pack"]
        BRAIN["Brain node bootstrap<br/>(shared)"]
        GSP["GameplayServerPack<br/>.Capability(Brain, ...) by default (R-4115)"]
    end
    subgraph player["a PLAYER host"]
        PB["Player bootstrap (shared)"]
        GCP["GameplayClientPack<br/>DeployFlow + DeployScreen"]
    end
    BRAIN --> GSP
    PB --> GCP
    GSP -- "advertises token hrot.gameplay.server (NodeCapabilitiesTopic)" --> GCP
    GCP -- "DeployRequest (gameplay topic)" --> GSP
    GSP -- "DeployStatus + PlayerSlot (gameplay topics)" --> GCP
    GCP -- "possess (existing interaction)" --> BRAIN
    ORCH -. "ClusterView: state, gate (read only)" .-> GCP
    ORCH -. "ClusterView (read only)" .-> GSP
    style GSP fill:#efe
    style GCP fill:#efe
```

*What the picture shows that prose hid:* every gameplay box is GREEN and hangs off a shared bootstrap through `.Capability` — remove the
two packs and the graph is exactly today's military simulation; the orchestrator never points at gameplay, it is only READ.

```mermaid
classDiagram
    direction LR
    class INodeCapability { <<existing>> Key · Needs · contributes systems and modules }
    class GameplayServerPack { <<new, Hrot.Gameplay>> DeployProcessor · PlayerSlots · advertises hrot.gameplay.server · stands down if another server is present }
    class GameplayClientPack { <<new, Hrot.Gameplay>> DeployFlow · DeployScreen · composed by the Player host only }
    class GameplayWirePack { <<new, Hrot.Gameplay>> DeployRequest · DeployStatus · PlayerSlotTopic translators }
    class DeployProcessor { <<new>> validates a request · reserves a placed unit · orders a new one (S2) · writes the slot }
    class PlayerSlot { <<new, keyed by StationNodeId>> Name · Side · State · UnitNetId · ReservedUntil · Kills · Deaths (S3) }
    class DeployFlow { <<new, per Player, private>> Waiting · Observing · Choosing · Requesting · Spawning · TakingControl · Playing · Dead }
    class DeployScreen { <<new>> the overlay, the LoadingScreen pattern }
    class StationClaims { <<existing, grows>> side and reservation: the player slot first, then the held unit }
    class ClusterView { <<existing>> GateOpen(Player) · State (read only) }
    class EntityCreationRequest { <<existing>> S2 roles }
    INodeCapability <|.. GameplayServerPack
    INodeCapability <|.. GameplayClientPack
    GameplayServerPack *-- DeployProcessor
    GameplayServerPack ..> GameplayWirePack
    GameplayClientPack ..> GameplayWirePack
    GameplayClientPack *-- DeployFlow
    GameplayClientPack *-- DeployScreen
    DeployProcessor ..> PlayerSlot : writes
    DeployProcessor ..> EntityCreationRequest
    DeployFlow ..> ClusterView
    StationClaims ..> PlayerSlot : when present
```

*What the picture shows that prose hid:* the only arrow from shared code INTO gameplay is `StationClaims ..> PlayerSlot` — optional, "when
present"; with no slots it is today's rule.

```mermaid
sequenceDiagram
    participant P as Player (DeployFlow)
    participant S as Gameplay server (DeployProcessor, on the Brain node)
    participant B as Brain (PossessionSystem)
    Note over P: Waiting — the existing waiting screen until ClusterView.GateOpen(Player) and a Live run is loaded
    alt no node advertises hrot.gameplay.server
        P->>P: Observing (R-4103) — the Observer camera, "this exercise has no player server"
    else a server exists
        P->>P: Choosing — side, then a placed unit (or a role, S2), or Observer
        P->>S: DeployRequest{ RequestId, station, Blue, PlacedUnit "A-10 1" }
        S->>S: side exists? unit Playable for Blue, free, not reserved?
        S-->>P: DeployStatus{ Accepted, UnitNetId } + PlayerSlot{ Blue, TakingControl, unit, ReservedUntil +30 s }
        P->>B: the EXISTING possess request
        B->>B: StationClaims: reserved for this station (from the slot) ⇒ granted
        B-->>P: PossessedBy{ StationNodeId = P }
        P->>P: Playing — first person (a plane keeps its speed and heading)
    end
    Note over P,S: Refused ⇒ back to Choosing with the reason. No answer in 10 s ⇒ "server did not answer", retry. Server gone ⇒ Observing
```

## 5. Decisions (✅ "Accepted", `2026-10-31`)

| # | decision | rule |
|---|---|---|
| **D-1** | the name | ⭐ **Deploy** — distinct from a node joining the cluster: `DeployRequest`, `DeployStatus`, `DeployProcessor`, `DeployFlow`, `DeployScreen` |
| **D-2** | where the server logic lives | ⭐ the **gameplay server pack**, composed by an ECS node that owns the units (the Brain node) **only when gameplay is switched on** (`--gameplay`; `-m server` = orchestrator + CGF + SimHost in one process with it). Never in the orchestrator (R-4102) |
| **D-3** | how the Player knows | ⭐ **revised `2026-10-31` by DESIGN_Node_Features:** the server is the FEATURE `gameplay.deploy-server`, declared by the gameplay server pack; "a server exists" = a node advertises it (`hrot.feature.gameplay.deploy-server`) AND reports it ON. None ⇒ the Player observes (R-4103). One server per cluster: a second one stands down (the roster's duplicate-name pattern) · ⛔ was: its own token `hrot.gameplay.server` |
| **D-4** | the Player side | ⭐ the **gameplay client pack** (`DeployFlow` + `DeployScreen`), composed by the Player host only: `-m player` composes it (R-4101: Player is the host's name; `-m ig` is the obsolete alias). The screen is an overlay composed once per process beside `LoadingScreen` |
| **D-5** | the wire | ⭐ a **gameplay wire pack**: `DeployRequest` (Volatile, KeepAll — a queue), `DeployStatus` (TransientLocal, readers filter by id), `PlayerSlotTopic` (keyed by station, TransientLocal, KeepLast 1). Composed only with the gameplay packs — the military-sim wire is untouched |
| **D-6** | when a Player may deploy | ⭐ only once its gate is open (`ClusterView.GateOpen(Player)`) **and** the cluster is in a Live run (paused at its start or running). No scenario ⇒ the waiting screen (*"Waiting for the server to load a scenario"*, AQ108 D16 — to be added); Edit / Preview ⇒ waiting; back to Idle ⇒ waiting again |
| **D-7** | the Player's states | ⭐ `DeployFlow`: Waiting → (Observing) / Choosing → Requesting → Spawning → TakingControl → Playing → Dead (S2), each with a 10 s timeout and retry; success read from the Player's OWN world (`CreationRequestId`, `PossessedBy`), refusal from `DeployStatus` |
| **D-8** | the player's side and the reservation | ⭐ held in the **player slot** (the server never writes a unit it does not own); `StationClaims` asks the slot first, then the held unit (today's rule, the whole rule with no gameplay) |
| **D-9** | placed units | ⭐ `Playable { Side, SlotName }` on a scenario unit (the editor's Details); a taken one greyed with its holder; a free one runs as AI until taken · ⭐ **also at RUNTIME** (`2026-12-02`): a SUMO car given up to HROT and its driver are created `Playable` on the **Neutral** side (creation attributes `Playable.Side` / `SlotName`, applied on the creating brain — AQ93 §8.7 G4); a Player who asks for Neutral may take them  · ⭐ **also from the editor's ADD NEW** (`CE-11098`, `2026-12-11`; 🔒 user: *"yes, build all three"* on *"HROT's Add new marks soldiers, ground vehicles and aircraft playable, with their own side and name as the slot name. It's the same set you ruled for the scenarios (earlier ruling: make all vehicles and aircraft playable, and all soldiers), and there's no wire change. The playable section in the editor's Details panel still lets you switch it off."*): a unit placed with Add new (or the spawner panels — one `ScenarioSpawnAdapter.ArmPlacement` tail) whose TKB type is a **person** (`StochasticUnitFill.IsPerson`), a **ground vehicle** (locomotion Wheeled, Tracked, Amphibious) or an **aircraft** (Rotorcraft, FixedWing) is BORN `Playable { Side = its force, SlotName = its name }` in the creation request's own component list (`PlayableBirth.BornWith`, sibling of `GameplayBirth`) — recorded and saved as an authored one, untickable in Details. Not for rounds, effects, devices, buildings, rules, weapon systems, animals, birds, vessels, groups. **As built below (§D-9a).** |
| **D-10** | roles (S2) | ⭐ the scenario's per-side list (TKB person type + name + max count); the kit is that type's weapon suite; none declared ⇒ the person types present on that side |
| **D-11** | spawn areas (S2) | ⭐ a map graphic (Area tool, its own TKB type) with `Side` + facing; a random area, a random free point (ground, navmesh, ≥ 3 m from anyone) — searched by the server, which has the world |
| **D-12** | an aircraft in flight | ⭐ a placed unit; it keeps speed, heading and pose; a crew seat is a seat slot |
| **D-13** | observer | ⭐ the Observer camera; sees everything in v1; may deploy later |
| **D-14** | death (S2) | ⭐ the kill cam, then the deploy screen after the scenario's respawn delay (default 10 s; 0 ⇒ observer) |
| **D-15** | score (S3) | ⭐ kills / deaths / team kills in the player slot, counted by the server from the kill cam's killer and the shooter's `PossessedBy` |
| **D-16** | scoreboard (S3) | ⭐ hold `Tab` — and Tab does nothing else. 🔒 R-3076 (user, `2026-11-05`): *"i do not like a single key used for 2 completely different purposes; rather put the 'next man' to something else."* ⇒ the next man is **J** (Shift+J the previous; also the fall screen's squad mate). ⛔ Was: *a tap keeps the squad switch*; and ui's CE-4231 had built hold **K** |

**Rejected — one line each:**
- *The server logic in the orchestrator* — it has no ECS world; it would query units, sides and free spots across nodes, and gameplay would sit in the military-sim core (R-4102).
- *The deploy on the master's `ClusterOpRequest`* — only the master reads it; the orchestrator would have to forward gameplay.
- *A gameplay flag inside the shared bootstrap* — a switch read everywhere instead of a component composed where wanted (R-4102: a toolkit).
- *The Player creates its own unit* — two Players race for one spot; the server decides.
- *The server possesses for the Player* — possession stays "the station asks, the brain decides".
- *A loadout system first* · *spawn POINTS* — as rev 1 (§8).

## 6. Slices

| slice | builds | done when |
|---|---|---|
| **S1** | D-1…D-9, D-12, D-13: the three packs (`Hrot.Gameplay`), the server token, `DeployProcessor` for placed units, `PlayerSlotTopic`, `StationClaims` reading the slot, `Playable` + its editor checkbox, `DeployFlow` + `DeployScreen` (waiting, observer, side, unit) | a military-sim cluster boots and runs with **no** gameplay topic on the wire (a rail); with a server, a Player deploys into a placed rifleman and an A-10 in flight; a second Player is refused the same unit with its holder named; a Player with no server observes. New use cases **UC-25** deploy into a placed unit · **UC-26** refused (taken) · **UC-27** no server ⇒ observer · **UC-28** a plane in flight |
| **S2** | D-10, D-11, D-14: roles, spawn areas, respawn | a role spawns at a free point of its side's area and is possessed; a full role is refused; death returns to the deploy screen after the delay |
| **S3** | D-15, D-16: score + scoreboard; kit variants; choosing the area on the map | ✅ D-15/D-16: the scoreboard is ui's CE-4231 over S7's per-man `Points` roots, on hold Tab (R-3076). ✅ kit variants (user `2026-11-05`, *"Kit variants lean accepted"*): a role offers up to four alternative person TKB types as its kits, each with its own label — the kit is that type's weapon suite, no loadout system (§5 rejected one). Area choice: the Player may name one of its side's spawn areas, else a random one |

⚠ **Before S1 runs live:** CE-4080's possession crash is FIXED (`f752491af`; ⚠ the use cases' UC-17 row still reads 🔴, stale); still open
from that run: **CE-4086** (a Player promotes a replica before its first pose), which every deploy ends in.

## 7. Open — measure at the start of the slice

| question | when |
|---|---|
| does `ClusterView` (or the Player) already read `NodeCapabilitiesTopic`, or does the token need a reader on the Player? | S1 step 1 |
| `-m server` — the exact subsystem set and whether the Brain and the orchestrator share a process cleanly today (`-m all` does) | S1 |
| how `StationClaims` reaches the slots on the Brain (the client pack's reader, or a tiny shared reader in the wire pack) | S1 |

## 7a. AUDIT — gameplay that is hard-wired today *(`2026-10-31`, R-4102; verified by grep at the sites named)*

🔒 **User, `2026-10-31`:** *"if you find the gameplay logic too much hard-coded into the system now, not respecting the role-based plugin and
composition mechanism, please mark it and we need to refactor"* · *"taking different seats in a vehicle, embarking, disembarking. This is all
classic military stuff"* · *"The border between what is classical military training and what is a gameplay is a bit fuzzy, so we might need to
choose on individual case basis."*

⛔ **SUPERSEDED `2026-10-31` (user: *"game feedback should be unified to node features, Nothing separate."*, R-4114): there is NO separate run setting — each G item is its own `hud.*` Node Feature (DESIGN_Node_Features), declared by the gameplay client pack.** ⛔ WAS: ⭐ **R-4104 (below in §2) answers G1–G4 with a SWITCH, not a move:** a cluster run setting **Game feedback** (the `SetRunSettings` path that carries AQ108 D15 *Ask to keep recordings* — the master broadcasts, every host reads `ClusterView`); OFF by default; the gameplay server pack turns it ON when present; an instructor may toggle it. G7 and the deploy stay in packs (they add decisions and wire).

**How it is wired:** `PossessionStation` (the FPS station) is built on EVERY map host — `ScenarioEditor/Map/MapInteractionPack.cs:572`; its hit
memory is fed from the shared `EffectSpawnSystem` (`Effects/EffectSystems.cs:70, :151`, `HitFeedback.In(world).Record`). No `.Capability(...)` seam.

| # | what | where | verdict | moves to |
|---|---|---|---|---|
| **G1** | the hit marker round the crosshair (red when he is down) | `PossessionStation.cs:447-480` (`DrawHitFeedback`) | ✅ **gameplay** — no real sight says "you hit him" | the gameplay CLIENT pack: an overlay the station hosts |
| **G1b** | the damage arc pointing at who hit you | same | ✅ **gameplay** (R-4113, user `2026-10-31`: *"everything which is used when the player possesses an entity … through the first person or over the shoulder view"*) — a `hud.*` feature | — |
| **G2** | the hit memory behind G1/G3 | `Effects/HitFeedback.cs`, recorded in `EffectSystems.cs:70, :151` | ✅ **gameplay** (its only readers are G1/G3) | ⭐ behind the same switch: nothing recorded while it is off |
| **G3** | "KILLED by X" + the 3 s kill cam from the shooter's eye | `FallScreen.cs:15-75`, `PossessionStation.cs:493-562` | ✅ **gameplay** — R-4102 names the kill cam | ⭐ behind the same switch; off ⇒ a killed unit is released to the map (the operator's view) |
| **G4** | after death, **J** takes a living squad mate *(R-3076; was Tab)* | `PossessionStation.cs:574-579` | ✅ **gameplay** (R-4113, user `2026-10-31`: *"everything which is used when the player possesses an entity … through the first person or over the shoulder view"*) — a `hud.*` feature | — |
| **G5** | the spread ring (the weapon's real spread) | `PossessionStation.cs:679-693` | ✅ **gameplay** (R-4113, user `2026-10-31`: *"everything which is used when the player possesses an entity … through the first person or over the shoulder view"*) — a `hud.*` feature | — |
| **G6** | near misses darken the screen edges | `PossessionStation.cs:126-128, 657-662` | ✅ **gameplay** (R-4113, user `2026-10-31`: *"everything which is used when the player possesses an entity … through the first person or over the shoulder view"*) — a `hud.*` feature | — |
| **G7** | AW-23: a possessed unit that kills friends turns Hostile | designed, NOT built (`DESIGN_Civilians_And_Crowd_Control.md` §5h; only the generic `SourceEntityId` exists) | ✅ **gameplay** when built — its trigger is "held by a station" | the gameplay SERVER pack — never in `ForceLevels` / `KnownCombatants` |
| **B1** | the gate policy chosen by HOST KIND | `RunMode/HostGatePolicies.cs:34` (`hostKind == RunHostKind.Ig ? Player : Operator`) | ✅ **composition defect** (not gameplay): a kind test in shared code | the Player host COMPOSES its policy (a capability on its plan) |
| **B2** | `IsPlayer` branches | `RunMode/NodeRunControls.cs:29, 56` · `Panels/LoadingScreen.cs:55-74` · `Hrot.ClusterRunner/Presentation/LocalWindowController.cs:148` | ✅ composition defect — follows B1 (they read the policy; fine once the policy is composed) | re-read from the composed policy |
| — | NOT findings: seats, switching seats, embark / disembark, the use key, operator possession, the alive Tab squad switch, the command wheel, the compass and friend markers, `StationClaims` (R-4096: one station per unit — multi-operator concurrency; its `OtherSide` refusal is "you cannot board an enemy-crewed vehicle"), the civilians' laws-of-war rules (AW-22) | | military training | — |


⭐ **AS BUILT `2026-11-02` (ui):** G1–G6 are the `hud.*` Node Features — `DESIGN_Node_Features.md` §9 (CE-4148 `69303ae00`). B1/B2 — the Player COMPOSES its gate policy: `NodeRunProfile.Policy` (optional; `GatePolicy = Policy ?? table`), `IgApplication.RunProfile` sets `HostGatePolicy.Player`, `IgSubsystem` returns it; `HostGatePolicies.For` answers `Operator` for every kind; grep rail `NoProductionCodeUnderHrotEngine_TestsRunHostKindIg` (CE-4149 `c24577f57`). The waiting screen is unchanged (`LoadingScreen` / `NodeRunControls` / `LocalWindowController` already read the policy).

## 8. ⛔ HISTORY — rev 1 (`2026-10-31`, superseded the same day)

Rev 1 carried the request on the master's `ClusterOpRequest` (a new `ClusterOpType.Join`), put a `JoinProcessManager` into `OrchestratorCore`,
and reserved a unit with a `ReservedFor` component written by the master. ⛔ Superseded: the orchestrator has no ECS world and must stay free
of gameplay (R-4102); the master does not own units, so it may not write their components; "Join" collided with a node joining the cluster.

### 7b. ✅ The user's rulings, `2026-10-31` *(R-4113, R-4114)*

> 🔒 *"I consider everything which is used when the player possesses an entity in the virtual world through the first person or over the shoulder
> view as gameplay features. The server mode should instantiate brain, muscle with movement, perception and navigation, orchestrator, traffic.
> Waiting for the server screen is okay, should be added. D15 lean approved. D14 is a scenario parameter with a default value. game feedback
> should be unified to node features, Nothing separate."*

| item | ruling |
|---|---|
| G1b · G4 · G5 · G6 | ✅ gameplay (R-4113) — each a `hud.*` Node Feature of the gameplay client pack |
| ~~⚠ open~~ ✅ answered | R-4113 is NARROWED to the HUD aids: seats, seat switching, embark / disembark, the use key, operator possession and the alive Tab stay military — the earlier ruling stands (user, `2026-10-31`) |
| `-m server` (S1) | ✅ composes: Brain · Muscle (movement) · Perception · Navigation · orchestrator · traffic |
| the waiting screen | ✅ add *"Waiting for the server to load a scenario"* (AQ108 D16) — tracker **CE-4156** |
| D-15 score | ✅ the score IS a set of evaluation measures whose subject is the player's unit (`DESIGN_Scenario_Rules.md` §10.3, SR-82 attribution) — one counter, not two |
| D-14 respawn delay | ✅ a SCENARIO PARAMETER (`DESIGN_Scenario_Rules.md` SR-41 / SR-68) with a default (10 s) |
| "Game feedback" | ✅ no separate run setting — Node Features only (R-4114) |

### 7c. ✅ Gameplay is ON by default where its pack is installed *(R-4115, user `2026-10-31`)*

> 🔒 *"I would like to have the whole gameplay features and fun factors switched on by default when the packs and modules that are bringing those
> features are installed. And I want that packs and features installed now as part of the unified and shared bootstrap … I just wanted to make the
> system cleaner by moving those stuff to related packs and not to be scattered across the whole system. making every feature switchable on or off
> relax the need to strictly categorize everything into military and gameplay. The possibility to switch a feature on and off is much more important than in what pack it is implemented."*

| what changes | |
|---|---|
| D-2 | ⛔ SUPERSEDED: the gameplay server pack is NOT gated by `--gameplay` — the shared bootstrap composes it on the Brain-role node by default; `gameplay.deploy-server` is ON by default and switchable off (a pure military exercise turns it off) |
| D-4 | the gameplay client pack is composed on every Player host by the shared bootstrap; its `hud.*` features (G1, G1b, G3, G4, G5, G6) default ON |
| R-4103 (no server ⇒ observer) | still true — but now only when the deploy server feature is switched OFF |
| the packs | exist for CLEANLINESS (gameplay code in one place, not scattered). ⭐ PRECISELY (`2026-10-31`, checked against `DESIGN_Node_Features.md` tiers ①–③): a pack is ALWAYS composed by the shared bootstrap — composition is fixed at boot (tier ①) and its availability tokens are static (tier ②) — and "runs when a feature is on" means its SYSTEMS are idle while all its features are off and work as soon as one is on (tier ③, `NodeFeatures.On`, per system). ⇒ a cluster operation flips it at runtime: a Live feature at once, an AtLoad feature at the next load (F-9). ⛔ a pack is never loaded or unloaded at runtime; the one thing a cluster op cannot do is turn on a feature on a node that never composed its pack (the override is validated against the advertised tokens) |

## 9. S1 — the technical design *(backend, `2026-11-05`, from the Deploy handoff; `build-state: READY-TO-BUILD`)*

### 9.1 INVENTORY *(measured `2026-11-05`)* and §7's three answers

Queries: `scripts/cbm.sh search_graph` Class `.*(Deploy|PlayerSlot|Gameplay|Playable).*` → 7, none of D-1…D-16 · Class `.*Pack$` → 15
(`TrafficPack` the precedent) · `scripts/find.sh NodeCapabilitiesTopic` → 40 files · reads below.

| §7 question | ✅ measured answer |
|---|---|
| does the Player read `NodeCapabilitiesTopic`? | ✅ **yes** — every ECS node's `NedReplicationModule` builds `ClusterCapabilityIngestSystem` (`Routing/ClusterCapabilityIngestSystem.cs`) over the factory's `SimpleClusterStateCache` (`NedNetworkFactory.cs:57-59`), so `cache.Supports(node, "hrot.feature.gameplay.deploy-server")` works on the Player. ⛔ **But `NodeHeartbeat.FeaturesOn` reaches only the master's roster** — S1 adds it to the same ingest (`cache.FeatureOn(node, id)`) |
| `-m server` | ✅ `orchestrator, simhost, cgf, traffic` in one process (`HrotRunnerConfiguration.cs:290`); SimHost = `MuscleGround│Perception│NavigationSolver` (`SimHostApp.cs:186`), CGF = `Brain` — exactly §7b's set. Live: `-m server` ran `bc-house-defended` with a Player joining late (`DESIGN_Cluster_Load_Phase.md` §11.10c) |
| how `StationClaims` reaches the slots | ✅ `StationClaims` (`Fdp.Toolkits/Behavior/Possession/StationClaims.cs`) is a static rule over REPLICATED world state, read by the station, the brain's arbiter, the use key and seat switching ⇒ the slots must be in EVERY such node's world. ⭐ A tiny per-world seam in the toolkit (`StationReservations.Of(world)`, the `AttributeInterpreterProvider.GetDescriptorMap(world)` shape), FILLED by the wire pack's slot reader on the Brain and on the Player |

### 9.2 Diagrams

```mermaid
graph TD
    subgraph cgf["CGF node (Brain) — CgfNodeBootstrapper"]
        GSP["GameplayServerPack<br/>.Capability(Brain)<br/>declares gameplay.deploy-server (ON)"]
        DPS["DeployProcessorSystem (Input)"]
        SLR1["PlayerSlotReaderSystem (Input)"]
        GSP --> DPS
        GSP --> SLR1
    end
    subgraph ig["Player node (Map2D) — IgNodeBootstrapper"]
        GCP["GameplayClientPack<br/>.Capability(Map2D)"]
        DF["DeployFlowSystem (Input)"]
        SLR2["PlayerSlotReaderSystem (Input)"]
        DS["DeployScreen (status-bar section, LoadingScreen pattern)"]
        GCP --> DF
        GCP --> SLR2
        DF -. "read" .-> DS
    end
    SLR1 -- "fills" --> SR1["StationReservations.Of(world)"]
    SLR2 -- "fills" --> SR2["StationReservations.Of(world)"]
    SR1 -. "read by" .-> SC["StationClaims (PossessionSystem, EntityOrders.Possess)"]
    DF -- "DeployRequestTopic" --> DPS
    DPS -- "DeployStatusTopic + PlayerSlotTopic + DeployOfferTopic" --> DF
    DF -- "EntityOrders.Possess (existing)" --> PS["PossessionSystem on the Brain"]
    style GSP fill:#efe
    style GCP fill:#efe
```

*What the picture shows that prose hid:* who CALLS each system per frame — every gameplay system is in its pack's Input list, ticked by the
node's kernel like `TrafficMirrorSystem`; no system is reached through the orchestrator; with the feature OFF the server systems return at
their first line and create no DDS reader or writer (the "no gameplay topic on the wire" rail).

```mermaid
classDiagram
    direction LR
    class TrafficPack { <<existing — the precedent>> PopulateSystems(context, input, sim, post) · owns its DDS readers/writers }
    class INodeCapability { <<existing>> Key · Needs · Features }
    class GameplayServerPack { <<new, Hrot.Gameplay>> Features: gameplay.deploy-server }
    class GameplayClientPack { <<new, Hrot.Gameplay>> }
    class GameplayWire { <<new, Hrot.Gameplay>> lazy Reader/Writer per topic · created on first use only }
    class DeployRequestTopic { <<new DDS>> RequestId · StationNodeId · Side · UnitNetId · Observe }
    class DeployStatusTopic { <<new DDS, key StationNodeId>> RequestId · Accepted · Reason · UnitNetId · HolderStation }
    class PlayerSlotTopic { <<new DDS, key StationNodeId>> Name · Side · State · UnitNetId · ReservedUntilSim }
    class DeployOfferTopic { <<new DDS, key UnitNetId>> Side · SlotName · Kind · HolderStation }
    class Playable { <<new unmanaged component, recorded + saved>> Side · SlotName }
    class DeployProcessorSystem { <<new>> validates · reserves · writes slot + status · publishes offers · stands down to a lower-id server }
    class PlayerSlotReaderSystem { <<new>> PlayerSlotTopic → StationReservations }
    class StationReservations { <<new, Fdp.Toolkits, per world>> TryOf(station, out side, out unitNetId) · ReservedFor(unitNetId, out station) }
    class StationClaims { <<existing, grows>> slot first, then the held unit }
    class DeployFlowSystem { <<new>> Waiting · Observing · Choosing · Requesting · TakingControl · Playing }
    class DeployScreen { <<new>> ImGui overlay }
    class SimpleClusterStateCache { <<existing, grows>> Supports(node, token) · FeatureOn(node, id) NEW }
    INodeCapability <|.. TrafficPack
    INodeCapability <|.. GameplayServerPack
    INodeCapability <|.. GameplayClientPack
    GameplayServerPack *-- DeployProcessorSystem
    GameplayServerPack *-- PlayerSlotReaderSystem
    GameplayClientPack *-- DeployFlowSystem
    GameplayClientPack *-- PlayerSlotReaderSystem
    DeployProcessorSystem ..> GameplayWire
    DeployFlowSystem ..> GameplayWire
    GameplayWire ..> DeployRequestTopic
    GameplayWire ..> DeployStatusTopic
    GameplayWire ..> PlayerSlotTopic
    GameplayWire ..> DeployOfferTopic
    DeployProcessorSystem ..> Playable : reads
    PlayerSlotReaderSystem ..> StationReservations : fills
    StationClaims ..> StationReservations : when filled
    DeployFlowSystem ..> SimpleClusterStateCache : is there a server?
    DeployFlowSystem ..> DeployScreen : drives
```

*What the picture shows that prose hid:* the only shared-code arrow INTO gameplay data is `StationClaims ..> StationReservations` — a
toolkit type with no gameplay vocabulary, empty unless a slot reader fills it; and the Player learns which units it may take from
`DeployOfferTopic`, so `Playable` never needs a NED descriptor (the military-sim wire stays untouched).

```mermaid
sequenceDiagram
    participant F as DeployFlowSystem (Player)
    participant D as DeployProcessorSystem (CGF)
    participant R as PlayerSlotReaderSystem (CGF + Player)
    participant B as PossessionSystem (CGF)
    Note over F: Waiting until ClusterView gate open ∧ OperatingLive (else "Waiting for the server to load a scenario", CE-4156)
    alt no node advertises the feature with it ON
        F->>F: Observing (R-4103)
    else a server
        D-->>F: DeployOfferTopic (per Playable unit: side, slot name, holder)
        F->>D: DeployRequestTopic{ RequestId, station, Blue, unit }
        D->>D: Playable for Blue? alive? not held (StationClaims)? not reserved?
        D-->>R: PlayerSlotTopic{ station, Blue, TakingControl, unit, until +30 s }
        D-->>F: DeployStatusTopic{ RequestId, Accepted, unit }
        R->>R: StationReservations: station → (Blue, unit)
        F->>B: EntityOrders.Possess(unit) (existing)
        B->>B: StationClaims: reserved for this station ⇒ granted
        B-->>F: PossessedBy{ StationNodeId = F }
        D-->>R: PlayerSlotTopic{ State Playing }
        F->>F: Playing
    end
```

### 9.3 Decisions this adds *(within D-1…D-13; none is a new user decision)*

| # | decision | why |
|---|---|---|
| S1-a | the gameplay wire is OWNED BY THE PACK (lazy `DdsReader`/`DdsWriter`, the `TrafficMirrorSystem` shape) — not NED translators | a translator pack is composed into every node's replication module; the pack's own readers exist only where the pack is composed and only once the feature is ON — which is what makes the "no gameplay topic on the wire" rail true by construction |
| S1-b | `DeployOfferTopic` carries the playable units to the Player | the Player must list "a placed unit" (D-7) without `Playable` becoming a NED descriptor; the server owns the units and knows who holds them |
| S1-c | `StationReservations` in `Fdp.Toolkits` beside `StationClaims` | `StationClaims` is in the toolkit; the reservation is generic (a station may hold a claim on a unit) and carries no gameplay word |
| S1-d | a reservation that is not taken in 30 s lapses; a slot whose station leaves the roster is disposed | D-8's `ReservedUntil`; the departure is the ingest's `NodeDeparted` |
| S1-e | one server: the lowest node id that advertises the feature ON serves; the others stand down | D-3's "a second one stands down" — deterministic with no extra wire |

Rejected — one line each: *Playable as a NED descriptor* — puts gameplay on the military-sim wire (R-4102). *The slots as a replicated
component on the unit* — the server would write a unit it may not own (D-8). *Possession by the server* — rejected in §5 already.

### 9.4 AS BUILT — S1 part A, the server side *(backend, `2026-11-05`; `build-state` for part A: BUILT)*

| part | where | as built |
|---|---|---|
| topics | `Hrot/Engine/Hrot.Gameplay/GameplayTopics.cs` | the four of §9.2, QoS as D-5 |
| wire | `GameplayWire.cs` | lazy reader/writer per topic over the node's participant; `CreatedCount` — nothing exists until a gated system first touches it |
| feature | `GameplayFeatures.cs` | `gameplay.deploy-server`, Live, ON by default, declared by `GameplayServerPack.Features` |
| server | `DeployProcessorSystem.cs` (Input, `[NodeFeature]`) | validates (exists · `Playable` · side · alive · `StationClaims.ForPossess`) → slot `TakingControl` until sim `now + 30 s` + status; → `Playing` when `PossessedBy` that station; lapse / `NodeDeparted` ⇒ slot disposed; offers ~1 Hz and on change |
| election | `DeployServerElection.cs` | delegates over the cluster cache (`AllNodeIds`, `Supports`, `FeatureOn`), built by `CgfNodeBootstrapper` from `NedReplicationModule.ClusterCache` — `Hrot.Gameplay` references no NED layer; the lowest id with the feature ON serves, re-read ~1 s; a server that loses stands down and retracts its slots and offers |
| reader | `PlayerSlotReaderSystem.cs` | `PlayerSlotTopic` → `StationReservations.Of(world)`; the server composes a `[NodeFeature]` subclass, the Player the plain class (a `[NodeFeature]` naming an id the Player does not declare throws at registration) |
| `Playable` | `Hrot.Core/Components/Common/Playable.cs`, `GlobalComponentIds.Playable = 481` | unmanaged `{ Side, SlotName }`, recorded + saved, in `HrotSharedComponentRegistry` |
| composition | `CgfNodeBootstrapper.cs` | `.Capability(Brain, GameplayServerPack)` after `TrafficPack.Mirroring()` |

**Deviations from §9.2 / §9.3, each argued:**
1. ⭐ The processor ALSO writes `StationReservations` when it accepts or disposes a slot — two requests for one unit in the SAME frame would otherwise both pass (the reader learns of the slot a DDS round trip later).
2. An Observe request is acknowledged on `DeployStatusTopic` (Accepted, unit 0), so the Player's flow has one answer path.
3. `PlayerSlotTopic.Name` is the unit's `Playable.SlotName` (the request carries no player name); an observer's is empty.

**Rails** — `Hrot.SimHost.Tests/GameplayDeployServerTests` (10, real DDS, each red-proved by a compiling mutation): accept · refusals by name (wrong side, not playable, missing, dead, held, reserved) · Playing · the 30 s lapse · departure · observe · reader fills / clears · the election · ⭐ the WIRE rail: feature OFF ⇒ `CreatedCount == 0` and a peer holding the opposite ends matches nothing; ON ⇒ they match.
✅ **Decided and built `2026-11-06` (handoff item ④, CE-4270 batch) — Esc from `Playing` returns the Player to the deploy screen and frees the unit.**
The S2 transition already does it: Esc releases the possession (`PossessionStation.Release` → `EntityOrders.Unpossess`); the server sees the holder change
(`DeployProcessorSystem.Progress`, `Playing` and `HolderOf(unit) != station`) and sets the slot `Choosing` with unit 0, which clears the station's
reservation (`SetSlot` → `StationReservations.Set(station, side, 0)`); the flow follows the slot (`Playing → Choosing`). Rails:
`GameplayDeployServerTests.AReleasedUnit_SendsThePlayingSlotBackToChoosing_AndFreesTheUnit`, `GameplayDeployFlowTests.AReleasedUnit_SendsThePlayerBackToChoosing`;
proved live by the full-cycle script's "P1 leaves by Esc" step (UC-17…32). ⛔ was: *"⚠ Open: a `Playing` slot whose unit is released (Esc) keeps the
reservation until the station leaves."*

### 9.5 AS BUILT — S1 part B, the Player side, and S1 LIVE *(backend, `2026-11-05`; S1 `build-state`: BUILT)*

| part | where | as built |
|---|---|---|
| client pack | `Hrot.Gameplay/GameplayClientPack.cs` | `.Capability(Map2D, …)` in `IgNodeBootstrapper`; composes the slot reader (gated on "a server exists") and `DeployFlowSystem` |
| flow | `DeployFlowSystem.cs` | D-7's states; Waiting text *"Waiting for the server to load a scenario"* (CE-4156); "a server exists" = `DeployServerElection.AnyServer()` (the ONE election, asked a second question); Possess through the node's own `EntityOrders`; Playing read from the Player's own `PossessedBy`; 10 s timeouts; server gone ⇒ Observing |
| screen | `Hrot.Presentation/Panels/DeployScreen.cs` | a status-bar section beside `LoadingScreen`, composed only for the Player gate policy; the logic is in the flow |
| HTTP | `GET` / `POST /deploy` (`DebugApiHost`, `DeployFlowApi`) | the flow's state, offers and slot; a request or an observe |
| editor (D-9) | `Hrot.Editor.AiShared/Shell/EntityPlayableView.cs` | a Details section (Playable · side · slot name) on the scenario workspace |

**Deviations, each argued:** the request writer and status reader are made on ENTERING Choosing, not on the click (`DeployRequestTopic` is Volatile — a writer made at the click loses the first request to discovery); a Player with no server still makes nothing ·
the slot reader on the Player is gated on "a server exists" (else it would make a `PlayerSlotTopic` reader with no server) · the flow is found per world (`DeployFlowSystem.Of(world)`, the `StationReservations.Of` shape) ·
the editor toggle writes the editor world directly, as the Brain tab does — no edit-command path for authored components exists.

**Rails:** `GameplayDeployFlowTests` (9, real DDS, injected clocks — every D-7 transition, the CE-4156 text, a refusal clears the unit) · `TheDeployRoutesTests` (4) · `ThePlayableViewTests` (3) · `DeployScreenRulesTests` (2) ·
`GameplayPacksAreComposedOnTheRightHostsTests` + `IgNodeBootstrapperTests` (CGF serves, the Player is a client, SimHost and the editor neither); 20 mutations each reddened its rail.

**📐 LIVE `2026-11-05`** — UC-25…28 all ✅ (`DESIGN_Cluster_Membership_Use_Cases.md` §2.1): two Players on `-m server` deploy, the second is refused with the holder named, a wrong side is refused,
an A-10 deployed into in flight keeps 150 m/s and its altitude, and with the feature off the Player observes. One defect found and fixed on the way: a refused request kept reporting the refused unit (`f6261a148`).
⚠ **Not yet:** the ImGui drawing of `DeployScreen` (no display here) and the Observer camera call — the Player's free camera is the observer view today.

**🧪 The test scenario for a player station (ui, `2026-11-20`)** — `scenarios/showcases/player-station` (demo-city; generated by
`scripts/gen-showcase-player-station.py`, checked by `scripts/scenario-regression.sh player-station`): the first shipped scenario with placed
`Playable` units — Blue "Rifleman 1" / "Rifleman 2" (AI on their post until taken) — plus a firefight, free vehicle / motorcycle / horse seats,
a flamethrower, a breaching charge, civilians, animals, traffic, an objective, tickets, a score and a welcome message to Blue.
📐 Measured in the hidden-window editor: both units on offer, `POST /entities/1001/possess` → order `OperatorControl` (Possession), control
frames move it, `DELETE` → its `CombatPosture` post again. ⚠ In a one-process `--mode all` run the same possess and `POST /deploy` stayed at
"taking control timed out", and a scenario flamer's `FireAtPoint` never fired — both work in the editor; not root-caused — [CE-1992](blueprints/Blueprint_Issues_Tracker.md).

### 9.6 The wire out of the engine — CE-3943 *(backend, `2026-12-31`; `build-state: BUILT` — as-built below the diagrams)*

⭐ R-134 (user, `2026-11-02`: *"the engine should be agnostic to the network, so even if we need to duplicate the structures, we are taking this cost"*)
applied the way CE-4208 did it. §9's ownership stays: the PACK still decides where the gameplay wire exists; only the DDS half moves to a network assembly.

**INVENTORY** (`2026-12-31`): `search_graph` Interface `.*(Deploy|PlayerSlot|Gameplay).*` → 4 (`IDeployFlow`, `IGameplayIn`, `IGameplayOut`, `IGameplayWire`) ·
Class `.*Gameplay.*` → 23 · Class `.*NetworkFactory.*` → 5 (`NedNetworkFactory`, `OfflineNetworkFactory`, three test fakes) · grep: the five DDS types are
used in 15 files (8 in `Hrot.Gameplay`, `Training.Station/TrainingFlow.cs`, tests); `Fdp.Toolkits/Gameplay/Playable.cs` only names one in a comment.

```mermaid
classDiagram
    direction LR
    namespace HrotCore_ns_HrotGameplay {
        class IGameplayWire { <<interface>> Requests / Status / Offers / SlotWriter · RequestWriter / StatusReader / OfferReader / SlotReader }
        class IGameplayIn~T~ { <<interface>> TakeInto(list) }
        class IGameplayOut~T~ { <<interface>> Write(in T) · DisposeInstance(in T) }
        class DeployRequestMessage { engine struct, NEW }
        class DeployDeviceMessage { engine struct, NEW }
        class DeployStatusMessage { engine struct, NEW }
        class DeployOfferMessage { engine struct, NEW }
        class PlayerSlotMessage { engine struct, NEW }
    }
    namespace HrotCore_Network {
        class INetworkFactory { <<interface>> +CreateGameplayWire(participant) IGameplayWire? NEW (default null) }
        class HrotNodeContext { +NetworkFactory NEW }
    }
    namespace HrotNetworkGameplay_NEW {
        class GameplayWire { MOVED · DDS readers / writers · converts }
        class GameplayWireConvert { NEW · message ⇄ topic }
        class DeployRequestTopic { MOVED · DDS, namespace Hrot.Gameplay kept }
        class DeployStatusTopic { MOVED }
        class DeployOfferTopic { MOVED }
        class PlayerSlotTopic { MOVED }
        class DeployDeviceWire { MOVED }
    }
    namespace HrotGameplay {
        class GameplayServerPack
        class GameplayClientPack
        class LocalGameplayHub { local wire, messages only }
        class JoinedGameplayWire { DDS + local }
        class DeployProcessorSystem
        class DeployFlowSystem
    }
    GameplayWire ..|> IGameplayWire
    LocalGameplayHub ..|> IGameplayWire
    JoinedGameplayWire ..|> IGameplayWire
    GameplayWire --> GameplayWireConvert
    GameplayWireConvert --> DeployRequestTopic
    GameplayWireConvert --> DeployRequestMessage
    NedNetworkFactory ..|> INetworkFactory
    OfflineNetworkFactory ..|> INetworkFactory
    NedNetworkFactory --> GameplayWire : creates
    OfflineNetworkFactory --> GameplayWire : creates (no participant)
    GameplayServerPack --> HrotNodeContext : NetworkFactory.CreateGameplayWire
    GameplayClientPack --> HrotNodeContext : NetworkFactory.CreateGameplayWire
    DeployProcessorSystem --> IGameplayWire : messages only
    DeployFlowSystem --> IGameplayWire : messages only
```
*What the picture shows that prose hid: the engine side never names a DDS type any more — every engine box talks to `IGameplayWire` in MESSAGES; the
topics exist only inside `Hrot.Network.Gameplay`, reached through the node's ONE network factory (the seam `INetworkFactory` already is for every other
network piece), so a host gets the wire by construction, never by remembering to wire it.*

```mermaid
sequenceDiagram
    participant Pack as GameplayServerPack (engine)
    participant Ctx as HrotNodeContext
    participant NF as NedNetworkFactory (network)
    participant W as GameplayWire (network)
    participant P as DeployProcessorSystem (engine)
    Pack->>Ctx: NetworkFactory.CreateGameplayWire(Participant)
    Ctx->>NF: CreateGameplayWire(participant)
    NF-->>Pack: new GameplayWire(participant) as IGameplayWire
    Note over Pack: joined (editor): JoinedGameplayWire(that, LocalGameplayHub.ServerEnd())
    P->>W: Requests.TakeInto(List of GameplaySample of DeployRequestMessage)
    W->>W: DdsReader of DeployRequestTopic Take, then GameplayWireConvert.ToMessage
    P->>W: Status.Write(in DeployStatusMessage)
    W->>W: GameplayWireConvert.ToTopic, then DdsWriter Write
```
*What the sequence shows: the conversion happens in the two adapters that already sat between the systems and DDS (`DdsIn` / `DdsOut`) — no new layer,
and the systems' calls are unchanged except for the struct names.*

```mermaid
graph TD
    Core["Hrot.Core — IGameplayWire, IGameplayIn/Out, NoGameplayWire, the five messages (namespace Hrot.Gameplay) · INetworkFactory.CreateGameplayWire · HrotNodeContext.NetworkFactory"]
    Builder["Hrot.Common — HrotNodeBuilder hands its factory to the context"]
    Gameplay["Hrot.Gameplay — packs, systems, LocalGameplayHub, JoinedGameplayWire"]
    NetGameplay["Hrot.Network.Gameplay (NEW) — the five DDS types, GameplayWire, GameplayWireConvert"]
    NED["Hrot.Network.NED — NedNetworkFactory.CreateGameplayWire"]
    Editor["Hrot.Editor — OfflineNetworkFactory.CreateGameplayWire"]
    Builder --> Core
    Gameplay --> Core
    NetGameplay --> Core
    NED --> NetGameplay
    Editor --> NetGameplay
    CGF["CGF / Player / Editor node bootstrappers — compose the packs; the builder hands its factory to the context"] --> Gameplay
```
*Who calls it each frame: the packs' systems (`DeployProcessorSystem`, `DeployFlowSystem`, the slot readers), every frame, through `IGameplayWire` — the
DDS ends are created lazily on first use, as before. ⛔ `Hrot.Gameplay` does NOT reference `Hrot.Network.Gameplay`.*

| decision | why |
|---|---|
| the messages and contracts go to `Hrot.Core` (`Hrot.Core/Gameplay/`, namespace `Hrot.Gameplay` kept) | `INetworkFactory` (in `Hrot.Core`) must name `IGameplayWire`; `Hrot.Core` sees neither `Hrot.Gameplay` nor `Hrot.Common` (Common references Core). ⛔ SUPERSEDED: the first draft put them in `Hrot.Common` — measured impossible |
| a NEW assembly `Hrot.Network.Gameplay`, ⛔ not `Hrot.Network.NED` | §9 / R-4102: the gameplay wire is never part of the military-sim wire |
| topics keep their names and namespace | DDS topic names unchanged (CE-4208's rule) — older nodes and captures still match |
| messages are named `…Message` | `DeployOffer` is already a record in `DeployFlowSystem.cs` |

**AS BUILT** *(backend, `2026-12-31`)* — matches the diagrams; ⭐ what they do not say:

| | |
|---|---|
| the rename | Roslyn over stdio (`roslyn_preview_rename` → read → `roslyn_apply_rename`), five symbols, 58 file writes; ⛔ no text rename |
| the wire is unchanged | the generated `hrot-gameplay.idl` of `Hrot.Network.Gameplay` is byte-identical to the one `Hrot.Gameplay` generated before the move (only the timestamp line differs): same module, struct names, keys, field order |
| `GameplayWireConvert` | generated field for field from the two structs; strings / lists handed over (no copy, no per-frame allocation); only a request's device list is rebuilt (a user action) |
| the drift guard | `GameplayDeployServerOverDdsTests.EveryGameplayMessage_MatchesItsTopic_FieldForField_AndSurvivesTheWireCopy` — same field names, order and types (device list mapped), the topics' assembly and full names, and a round trip with every field set |
| `NoGameplayWire` | the empty wire (every end null) — what `new GameplayWire(null)` was; a node whose factory has no gameplay wire (the offline editor factory, a test without a factory) composes over it |
| ⛔ `GameplayServerPack.Compose(DdsParticipant, …)` | removed (it was the engine's only `new GameplayWire`); a rail that wants DDS passes `new GameplayWire(participant)` to `Compose(IGameplayWire, …)` |
| `GameplayServerPack.Wire` / `GameplayClientPack.Wire` | now `IGameplayWire` (the network end; null on a hub-only pack) |
| `Hrot.Gameplay` | no `CycloneDDS.NET` package, no DDS attribute, no DDS type named; the enums `PlayerSlotState` / `DeployOfferKind` stay there (`GameplayEnums.cs`) |

## 10. S2 — roles, spawn areas, death and respawn *(backend, `2026-11-05`; `build-state: BUILT` — the as-built is §10.4)*

### 10.1 INVENTORY *(measured `2026-11-05`)*

Queries: `scripts/cbm.sh search_graph` Class `.*(SpawnArea|SpawnPoint|Respawn|Region|PlacementTool).*` (no spawn class; `PlacementToolRegistry`) ·
`.*(ScenarioParam|ScenarioParameter|ParamBinding).*` · `.*(Navmesh|NavMesh).*(Sample|Query|Point|Nearest).*` (`NavmeshSamplesGenerator`) ·
`.*(KillCam|FallScreen|Death|Killed).*` (`FallScreen`) · Interface `.*(Ground|Height|Elevation|Terrain).*(Query|…)` (`ITerrainProvider`) · grep below.

| what exists | where | used here as |
|---|---|---|
| a drawn AREA with its own TKB type | `StoneSource` / `WeatherRegion` (`NedTkbCatalog.cs:1126-1136`, `MapGraphicDef`; `PlacementToolKind.Area`, `PlacementToolRegistry.cs:52`); its outline `WeatherField.TryOutline`, the point test `ItemSources.Inside` (`Combat/ItemSources.cs:28-60`) | the spawn area = one more area type |
| a bare scenario-settings entity | the "Traffic" template (`NedTkbCatalog.cs:1139`) — no position | the shape of a role entity |
| scenario parameters bound into entity fields at load | `ScenarioParams.Prepare` (`ScenarioLoadStep.cs:183-195`, SR-41) | the respawn delay (D-14, §7b) |
| ground height on any host with terrain | `WorldQuery.Of(world).GroundHeightAt` (`World/WorldQuery.cs`; used by `DroneImpactSystem.cs:82`) | the spawn point's Z on CGF |
| ⚠ the navmesh is NOT on CGF | `INavmeshProvider` is set by `EngineBackedNavigationModule` (SimHost, editor) and the fakes only | ⛔ the server cannot project to the navmesh; ⭐ SimHost's crowd snaps a new unit's start (`DotRecastDtCrowdProvider.cs:266`) |
| the one creation path | `EntityCreation.Publish(EntityCreationRequest)` (`EntityCreation.cs:125`), on the bootstrapper (`SharedApplicationBootstrapper.cs:557`); the new unit carries `CreationRequestId` everywhere (`NetworkSpawningSystem.cs:203`) | the server spawns a role's man and finds him again |
| the kill cam | the `hud.kill-cam` feature (`HudFeatures`, `PossessionStation`, `FallScreen`) | the death screen — nothing new |

### 10.2 Diagrams

```mermaid
classDiagram
    direction LR
    class DeployRole { <<new, unmanaged, recorded + saved>> Side · PersonTkbType · Name · MaxCount }
    class SpawnArea { <<new, unmanaged, recorded + saved>> Side · FacingDeg }
    class GameplaySettings { <<new, unmanaged, on the World Environment>> RespawnDelaySeconds = 10 }
    class StoneSource { <<existing>> an Area TKB type + MapGraphicDef }
    class ScenarioParams { <<existing>> binds a header param into a field at load }
    class SpawnPoints { <<new, static>> Pick(world, side, out pos, out yaw) }
    class WorldQuery { <<existing>> GroundHeightAt }
    class EntityCreation { <<existing>> Publish(request) }
    class DeployProcessorSystem { <<existing, grows>> role request ⇒ spawn · pending spawns · death ⇒ Dead · release ⇒ Choosing · respawn timer }
    class DeployOfferTopic { <<existing, grows>> + Kind (Placed, Role) · Count · Max }
    class PlayerSlotTopic { <<existing, grows>> + State Dead · RespawnAtSim }
    class DeployFlowSystem { <<existing, grows>> Playing → Dead → Choosing }
    SpawnArea ..> StoneSource : same shape
    GameplaySettings ..> ScenarioParams : respawnDelay bound
    DeployProcessorSystem ..> DeployRole : reads
    DeployProcessorSystem ..> SpawnPoints
    SpawnPoints ..> SpawnArea
    SpawnPoints ..> WorldQuery
    DeployProcessorSystem ..> EntityCreation
    DeployProcessorSystem ..> GameplaySettings
    DeployProcessorSystem ..> DeployOfferTopic
    DeployProcessorSystem ..> PlayerSlotTopic
    DeployFlowSystem ..> PlayerSlotTopic : its own slot
```

*What the picture shows that prose hid:* every new piece of data is an authored, unmanaged component on an ENTITY the editor already knows how to
place and save (an area, a bare settings entity, the World Environment) — no new storage, no new wire for the military simulation; the only wire that
grows is the gameplay pack's own two topics.

```mermaid
sequenceDiagram
    participant F as DeployFlowSystem (Player)
    participant D as DeployProcessorSystem (CGF)
    participant E as EntityCreation (CGF)
    participant B as PossessionSystem (CGF)
    D-->>F: DeployOfferTopic{ role "Rifleman", Kind Role, Count 1 / Max 4 }
    F->>D: DeployRequestTopic{ unit = the role entity's id }
    D->>D: side matches? Count < Max? SpawnPoints.Pick (a random area of the side, a random inside point, ground Z, ≥ 3 m from anyone)
    D->>E: Publish(EntityCreationRequest{ RequestId, PersonTkbType, SimTransform(point, facing), EntityInfo(side) })
    Note over D: pending spawn — not answered yet
    E-->>D: the man exists, carries CreationRequestId and a NetworkIdentity
    D-->>F: PlayerSlot{ TakingControl, unit } + DeployStatus{ Accepted, unit }
    F->>B: EntityOrders.Possess (as S1)
    Note over F,D: … Playing …
    D->>D: the unit is dead ⇒ slot Dead, RespawnAtSim = now + GameplaySettings.RespawnDelaySeconds
    D-->>F: PlayerSlot{ Dead, RespawnAtSim }
    F->>F: Dead — the kill cam (hud.kill-cam) and a countdown
    D-->>F: at RespawnAtSim: PlayerSlot{ Choosing } (delay 0 ⇒ stays Dead ⇒ the flow Observes)
    F->>F: Choosing — the deploy screen again
```

```mermaid
stateDiagram-v2
    [*] --> Choosing
    Choosing --> TakingControl : accepted (placed unit, or a role's man spawned)
    TakingControl --> Playing : PossessedBy this station
    TakingControl --> [*] : 30 s lapse / station left
    Playing --> Dead : the unit died
    Playing --> Choosing : the station released it
    Dead --> Choosing : RespawnAtSim reached (delay > 0)
    Dead --> Dead : delay 0 — observer for good
```

*What the picture shows that prose hid:* the slot life on the SERVER is the whole rule — the Player only mirrors it; and S1's open gap (a released
unit kept its reservation) is the `Playing → Choosing` edge.

### 10.3 Decisions *(within D-10, D-11, D-14; no new user decision)*

| # | decision | why |
|---|---|---|
| S2-a | a ROLE is a bare authored entity (TKB "Deploy Role", no position) carrying `DeployRole` — one entity per role | D-10's "per-side list" with no variable-length component (an unmanaged component cannot hold a list; a managed list would be recorded every change); the editor already places, edits and saves entities. ⭐ None declared ⇒ the server offers one role per person TKB type present on that side, unlimited |
| S2-b | a SPAWN AREA is one more Area TKB type (`StoneSource` shape) carrying `SpawnArea { Side, FacingDeg }` | D-11; the outline and the inside test exist (`WeatherField.TryOutline`, the `ItemSources` even-odd test — moved to one shared helper, not copied) |
| S2-c | the free point: up to 20 random inside points; Z = `GroundHeightAt`; refused when any entity with a position is within 3 m (a direct scan — a spawn is a user action, not per frame); no area of the side ⇒ refused "no spawn area" | ⛔ no navmesh on CGF (measured); SimHost's crowd snaps the start onto the navmesh, as for any created man |
| S2-d | the respawn delay is `GameplaySettings.RespawnDelaySeconds` on the World Environment, default 10, bindable by a scenario parameter (`respawnDelay`) ⭐ **CE-6677 *(ui, `2026-12-28`)*:** authored on the Scenario form (*Gameplay ▸ Respawn delay (s)*, attribute 519 `World.RespawnDelaySeconds`, adds the component when absent; 0..3600); crosses nodes as `dtGameplaySettings`; `GameplaySettings` now lives in `Fdp.Toolkits/Gameplay` (same namespace) | §7b: a scenario parameter with a default; 0 ⇒ observer (D-14) |
| S2-e | a role's request is answered only once the man EXISTS (pending spawn, found by `CreationRequestId`); 10 s ⇒ refused "spawn timed out" | the Player possesses a unit by its network id |

Rejected — one line each: *project to the navmesh on the server* — CGF has no `INavmeshProvider`. *Roles as a list on the World Environment* — a
variable-length component is managed and recorded per change. *Roles defined per spawn area* — D-10 is per side; an area only says where.
*The Player spawns its own man* — rejected in §5 (two Players race for one spot).

*Module diagram:* unchanged from §9.2 — S2 adds no system; it grows `DeployProcessorSystem` (CGF, Input, `[NodeFeature]`) and `DeployFlowSystem` (Player, Input), each ticked by its node's kernel as there.

### 10.4 AS BUILT — S2, roles · spawn areas · death and respawn *(backend, `2026-11-05`; `build-state`: BUILT)*

| part | where | as built |
|---|---|---|
| components | `Hrot.Core/Components/Common/GameplayComponents.cs`; ids `GlobalComponentIds` **482** `DeployRole` · **483** `SpawnArea` · **484** `GameplaySettings` (free on all four lanes `2026-11-05`) | unmanaged, `[DataPolicy(Default)]` (recorded + saved), registered in `HrotSharedComponentRegistry` |
| TKB | `TkbEntityTypes` **8814** `SpawnArea`, **8815** `DeployRole`; `NedTkbCatalog` ("Spawn Area" = a `MapGraphicDef` area like "Stone Source"; "Deploy Role" = a bare template like "Traffic") | `PlacementToolRegistry.Graphics`: Spawn Area = `Area` tool; Deploy Role = `Point` tool (see deviation 4) |
| born with | `AreaAuthoringArm.BornWith` adds `SpawnArea{Friend, 0°}`; `GameplayBirth.BornWith` (beside `MacroBirth`, called from `ScenarioSpawnAdapter.ArmPlacement`) adds `DeployRole` | fields edit in Details through the generic Components view (see "not verified") |
| containment | `WeatherField.AreaEntityContains` — the one area-entity containment | `ItemSources`' private `Inside` is **deleted**, it calls the shared one (deviation 1) |
| the free point | `Hrot.Gameplay/SpawnPoints.cs` — `Pick(world, side, rng, out pos, out yawDeg, out reason)` | a random area of the side → ≤ 20 random points of its bounding box that pass the containment → Z = `WorldQuery.GroundHeightAt` (the area's own Z with no terrain) → refused within 3 m XY of any alive positioned entity that is not itself an area; refusals "no spawn area for <side>" / "no free point" |
| wire | `DeployOfferTopic` + `Kind` (`DeployOfferKind`: Placed 0 / Role 1) · `Count` · `Max`; `PlayerSlotTopic` + `RespawnAtSim`; `PlayerSlotState.Dead = 3` | a Role offer's `UnitNetId` is its Deploy Role entity's network id; an IMPLICIT role (no role declared on the side) is `-(person TKB type)` |
| server | `DeployProcessorSystem` (+ `RoleSpawner` delegate; the pack builds it from `EntityCreation.RequestEntityCreation`) | role request ⇒ side · `RoleFull` · `SpawnPoints.Pick` ⇒ ONE man through the creation path, owner = this node ⇒ a **pending spawn** answered only once the man exists (`CreationRequestId` + `NetworkIdentity`) ⇒ slot TakingControl + status Accepted(his id); 10 s ⇒ "spawn timed out"; men named "<role> <n>" |
| slot life | `DeployProcessorSystem.Progress` | Playing + unit dead/gone ⇒ **Dead**, `RespawnAtSim = now + delay` (`GameplaySettings` on the World Environment, 10 when absent); Playing + `HolderOf != station` ⇒ **Choosing** (closes §9.4's gap); Dead + `now ≥ RespawnAtSim` ⇒ Choosing; delay 0 ⇒ `RespawnAtSim = 0` = Dead for good. Dead/Choosing slots hold a side only in `StationReservations` |
| client | `PlayerSlotReaderSystem` keeps the latest slot per station (`TryGetSlot`); `DeployFlowSystem.Slots` reads it; `DeployFlowState.Dead` | Playing → Dead (`Reason` "killed — respawn in N s" from `RespawnAtSim` and the Player's sim clock, "killed — observing" when 0) → Choosing; Playing → Choosing when released. `GET /deploy` reports `respawnAt` and each offer's `kind/count/max` |
| screen | `DeployScreen` | the Dead line; role rows "name  n / max" (greyed "full"); "Keep observing" for a delay of 0 |
| delay | scenario parameter `respawnDelay` | `header.params` + `header.world.{GameplaySettings, ParamBindings}` — the World section becomes the World Environment entity BEFORE `ScenarioParams.Prepare` (`ScenarioLoadStep`), so the existing `ParamBindings` path reaches it; nothing new built |

**Deviations from §10.2 / the brief, each argued:**
1. ⭐ **The shared inside helper already existed.** `WeatherField.AreaEntityContains` (+ `Contains`) is the one even-odd containment; `ItemSources.Inside` was the DUPLICATE. It was deleted and `ItemSources.At` calls the shared one — rather than "moving" it to a second shared place (which would have made two).
2. `SpawnPoints.Pick` has an extra `out string reason` (the refusal text has to travel).
3. The server spawns through **`EntityCreation.RequestEntityCreation`** (the AUTHOR affordance — a new intent), not `Publish(new EntityCreationRequest)`, which `EntityCreation.cs` reserves for TRANSLATORS. Owner = the creation pack's own node, as `SimHostScenarioManager` does.
4. **Deploy Role is placed with the Point tool** (so it has a position that means nothing). "Like Traffic" could not be followed literally: Traffic has no editor creation path to copy (measured: no editor/presentation code creates a `TrafficDemand` entity — scenario files author it). The Point tool + `GameplayBirth` is the existing born-with pattern (`MacroBirth`).
5. The respawn state is carried as `RespawnAtSim = 0` for "never" (delay 0), not infinity.
6. `SimClock.Of(view)` returns the INTERFACE, boxing a struct per call (24 B/frame): both systems keep one boxed clock (`_clock ??=`) — found by the hot-path rail.

**Rails** — `Hrot.SimHost.Tests`: `GameplayDeployServerTests` (S2: role spawn + point + answer-after-man · full / wrong side / no area · timeout · implicit + declared offers · death ⇒ Dead ⇒ Choosing · settings delay and 0 · release · **0 B per steady frame**), `GameplayDeployFlowTests` (S2: Playing → Dead → Choosing with the countdown · delay 0 observing · release), `GameplaySpawnPointsTests` (inside a concave outline · terrain Z · clearance and the area's own anchor · refusals · the shared containment), `GameplaySettingsScenarioTests` (the `respawnDelay` binding; save/load in the World section); `Hrot.Presentation.Tests`: catalogue golden (8814, 8815), arming, born-with, the row text. Each red-proved by a compiling mutation (report).
⚠ **Not verified live:** a Deploy Role / Spawn Area / `GameplaySettings` is edited in Details only through the generic Components view (not exercised); a Deploy Role or Spawn Area entity must exist on the CGF node's world to be read — placed units are Brain-owned, and these bare / area entities follow the same creating-Brain rule as the World Environment and the Weather Region, but **no NED descriptor carries `DeployRole`/`SpawnArea` to a node that does not own them** (S1's `Playable` has the same property).

### 10.5 S2 LIVE *(backend, `2026-11-05`)*

📐 `-m server` + two `-m player`, scenario `s2-respawn` (a blue Spawn Area, a "Rifleman" role max 1, `GameplaySettings.RespawnDelaySeconds` 5): UC-29…31 ✅
(`DESIGN_Cluster_Membership_Use_Cases.md` §2.1) — the role's man spawned inside the area facing 90°, the Player Playing; the second Player refused `RoleFull`;
killed ⇒ `Dead` *"killed — respawn in 5 s"* ⇒ `Choosing` 5.2 s later, the role free again.
⭐ **Two flow defects found live and fixed (`615bd99ea`)**, both on the role path the S2 rails did not drive end to end: ① the flow possessed the id it ASKED for
(the role entity) instead of the unit the server NAMED (the man); ② a local Possess refusal returned to Choosing at once — but a man just spawned is not on the
Player yet (his replica waits for its first pose, CE-4086), so it is now retried every 500 ms until the 10 s deadline. Rails in `GameplayDeployFlowTests`.
⚠ The `-m server` HTTP API edits one subsystem's world at a time: kill a unit through the perspective whose node owns `Health` (here `Scenario`).

## 11. S3 — kits, the spawn area, the scoreboard key *(backend, `2026-11-05`; `build-state: BUILT` — the as-built is §11.1; the map click S3-d is ui's)*

✅ User `2026-11-05`: *"Kit variants lean accepted"* · R-3076 (Tab = the scoreboard only, next man = J — BUILT, see D-16).
⭐ The scoreboard itself is ui's CE-4231 (`Scoreboard.Build` over S7's per-man `Points` roots, `PlayerHudLayer.DrawBoard`) — nothing to build for D-15/D-16 beyond R-3076.

```mermaid
classDiagram
    direction LR
    class DeployRole { <<existing, grows>> Side · PersonTkbType · Name · MaxCount + Kit1Tkb · Kit1Name · Kit2Tkb · Kit2Name · Kit3Tkb · Kit3Name }
    class DeployOfferTopic { <<existing, grows>> Kind (Placed · Role · Area) · Count · Max + Kits (labels, kit 0 = the role's own type) }
    class DeployRequestTopic { <<existing, grows>> + Kit (0…3) · AreaNetId (0 = any) }
    class DeployProcessorSystem { <<existing, grows>> spawns the KIT's person type · Pick in the named area }
    class SpawnPoints { <<existing, grows>> Pick(…, area: Entity? = null) }
    class DeployFlowSystem { <<existing, grows>> Request(side, role, kit, area) }
    class DeployScreen { <<existing, grows>> role → kit row · the side's areas (Any first) }
    DeployProcessorSystem ..> DeployRole
    DeployProcessorSystem ..> SpawnPoints
    DeployFlowSystem ..> DeployRequestTopic
    DeployProcessorSystem ..> DeployOfferTopic : roles WITH kits · one offer per spawn area (Kind Area)
```

*What the picture shows that prose hid:* a kit is only another person TKB type on the SAME role (count and max are the role's, shared by its kits); an
area is offered exactly like a unit, so the Player's screen lists both from one topic and the request names them by the same kind of id.

```mermaid
sequenceDiagram
    participant F as DeployFlowSystem (Player)
    participant D as DeployProcessorSystem (CGF)
    D-->>F: Offer{ Role "Rifleman" 1/4, Kits [Rifleman, Grenadier, MG] } · Offer{ Area "North gate" } · Offer{ Area "Church" }
    F->>D: Request{ unit = role, Kit 1, AreaNetId = "Church" }
    D->>D: kit 1 ⇒ Kit1Tkb (unset ⇒ refused "no such kit") · Pick inside "Church" only (not of my side ⇒ refused)
    D-->>F: … as §10 (spawn, Accepted with the man)
```

| # | decision | why |
|---|---|---|
| S3-a | up to THREE extra kits per role (four with the role's own type) as fixed fields — unmanaged, no list | the accepted lean; an unmanaged component cannot hold a list (§10.3 S2-a's reason) |
| S3-b | a kit shares the role's count and max | a kit is a variant of ONE role, not a second role |
| S3-c | `AreaNetId` 0 ⇒ a random area of the side (S2's rule); a named area of another side ⇒ refused `WrongSide` | the Player may choose, never must |
| S3-d | the area on the MAP (click to choose) is ui's — ⭐ **BUILT `2026-11-05` (ui, CE-3370; as-built §11.2)**: `DeployAreaMapLayer` outlines the chosen side's areas while Choosing and a click inside one selects it, through the SAME `DeployAreaChoice` the screen's list holds | the deploy flow's API is the one seam |

Rejected — one line each: *a kit as AmmoLoadout overrides* — a loadout system, rejected in §5. *One role entity per kit* — splits the role's count and max.
*Area as a separate request* — two round trips for one decision.

### 11.2 AS BUILT — S3-d, the area on the Player's map *(ui, `2026-11-05`, CE-3370)*

```mermaid
classDiagram
    direction LR
    class DeployAreaChoice { <<new, one per DeployFlowSystem>> Side · AreaNetId · Select · EffectiveSide · Normalise }
    class DeployScreen { <<existing>> Choice · Deploy(flow, side, offer, kit) }
    class DeployAreaMapLayer { <<new IMapLayer, 2-D>> Draw outlines while Choosing · HandleInput click inside an area selects it }
    class DeployFlowSystem { <<existing, untouched>> Offers · State · Request(side, unit, kit, area) }
    class MapInteractionPack { <<existing>> AttachMapLayers adds the layer on every host }
    DeployScreen --> DeployAreaChoice : the list reads and writes
    DeployAreaMapLayer --> DeployAreaChoice : the click writes, the outline reads
    DeployAreaChoice ..> DeployFlowSystem : Of(flow)
    DeployAreaMapLayer ..> DeployFlowSystem : Offers · State (only the Player's node has one)
    MapInteractionPack --> DeployAreaMapLayer
```
*What the picture shows:* the choice has ONE owner (`DeployAreaChoice`), so list and map cannot disagree; `DeployScreen.Deploy` is the only place it becomes a `Request`. No backend change. The layer is attached by the shared pack (no host can lack it), is 2-D only, is not an `ISceneLayer` (never filmed), and acts only where a `DeployFlowSystem` exists — the Player.
Rails: `DeployAreaMapLayerTests` (`Hrot.Presentation.Tests/Map2D`) — the click rules, list = click, the request's `RequestedAreaNetId`, and a frame rail for the outline.

### 11.1 AS BUILT — S3, kits and the spawn-area choice *(backend, `2026-11-05`; `build-state`: BUILT)*

| part | where | as built |
|---|---|---|
| kits | `DeployRole` (`GameplayComponents.cs`) | `Kit1Tkb…Kit3Tkb` (long, 0 = none) + `Kit1Name…Kit3Name` (`FixedString32`); kit 0 = the role's own `PersonTkbType`/`Name`; `KitTkb(n)`; still `[DataPolicy(Default)]` — saves and loads (rail) |
| wire | `GameplayTopics.cs` | `DeployRequestTopic` + `Kit` (byte) · `AreaNetId` (int); `DeployOfferTopic` + `Kits` (`[DdsManaged] List<string>`), all APPENDED LAST (R-42); `DeployOfferKind.Area = 2` |
| offers | `DeployProcessorSystem.PublishAreaOffers` / `RefreshKits` | every `SpawnArea` entity of EVERY side with a network id ⇒ Kind Area (id, side, `EntityInfo.Name` or "Spawn area"); a role with ≥ 1 extra kit carries `Kits` = labels BY KIT NUMBER (0 = the role's name, "" = unset, unset name ⇒ "Kit n"); an implicit role carries ONE (its type); the label list is rebuilt only when a name changed |
| server | `HandleRole` | `Kit` ⇒ `role.KitTkb(kit)`; kit > 3 or a set-less kit ⇒ refused `NoSuchKit` (an implicit role has only kit 0); kits share the role's `AliveOf`/`Max` (S3-b); the man is still "<role name> <n>"; `AreaNetId ≠ 0` ⇒ `Pick(…, only: area)` |
| the free point | `SpawnPoints.Pick(…, out reason, Entity? only = null)` | with `only`: not an alive spawn area with an outline ⇒ `NoSuchArea`; another side's ⇒ `WrongSide`; else the same ≤ 20 tries in THAT area; an id the map does not know ⇒ `NoSuchArea` |
| flow | `DeployFlowSystem.Request(side, unit, kit = 0, areaNetId = 0)` | both ride the request; `RequestedKit`/`RequestedAreaNetId` read back; `DeployOffer` gains `Kits` and `IsArea` |
| HTTP | `DeployFlowApi` | `GET /deploy` offers carry `kind` (Placed/Role/Area), `count`, `max`, `kits[]`; `POST /deploy` takes optional `kit` (0…3) and `areaNetId` — a wrong type or range is a 400 and sends nothing; route doc + `tool-catalog.mjs` regenerated |
| screen | `DeployScreen` | a role row expands to its kits ("Rifleman — Grenadier", one `KitRows` button each, unset ones hidden); the chosen side's areas ("Any area" first, selected by default) whose choice rides a ROLE request; units and areas are listed apart (`OffersOf` / `AreasOf`); a side is listed for its units, never for an area alone |

**Deviations / notes, argued:**
1. `SpawnPoints.Pick`'s named-area parameter is called `only` (the local is `area`) and, as in S2, the signature has `out string reason`.
2. A role WITHOUT extra kits sends `Kits` as an empty list, so the Player's offer carries `null` (not an empty list): `DeployOffer` equality stays value-like for the existing rails.
3. The area choice rides role requests only; a placed unit ignores it (it never spawns).
4. The Deploy Role's kit fields edit in Details through whatever edits `DeployRole` today — the generic Components view; ⚠ not exercised live (same caveat as §10.4). No Details section was added.
5. The area offers' names are cached at first sight (an area renamed later keeps its first label until the server restarts) — areas are authored and rarely renamed; a role's labels DO refresh (they are compared each pass).

**Rails** — `Hrot.SimHost.Tests`: `GameplayDeployServerTests` (kit spawns its type / `NoSuchKit` / the shared Max · a named area is the only one used, with `WrongSide` / `NoSuchArea` · every area offered, kit labels · the `DeployRole` scenario round-trip), `GameplayDeployFlowTests` (the request carries kit and area · the flow reads area offers and kit labels, `GET` reports them), `GameplaySpawnPointsTests` (a named area); `Hrot.Presentation.Tests` `DeployScreenRulesTests` (kit rows, areas apart); `Hrot.Editor.Tests` `TheDeployRoutesTests` (`POST` kit/area and the 400s). The S2 0-allocation steady-frame rail stays green. Each red-proofed by a compiling mutation.

### 11.2 S3 LIVE *(backend, `2026-11-05`)*

📐 UC-32 ✅ (`DESIGN_Cluster_Membership_Use_Cases.md` §2.1): offers carry the kit labels and one Area offer per spawn area; kit 1 in a named area spawns the kit's
type inside that area; an unset kit is refused `NoSuchKit`. ✅ **Facing settled `2026-11-05`** (yaw sampled every 0.5 s on owner and Player): born at 180°, held 180°; the −11.8° was a one-sample heading transient at the
possession HANDOVER (re-run: −32.2° for one sample, both nodes, then 180°) — not the spawn. Filed **CE-3368**. ⚠ Known (§11.1 deviation 4): an area renamed while the server runs keeps its first label until the server restarts.

## 12. Seats on one node — the editor as the all-in-one server *(ui, `2026-11-21`; Q114 rev 2 APPROVED R-11011; `build-state: BUILT` — the as-built is §12.4)*

⭐ The decisions are [Q114](blueprints/Architect_Question_114_Seats_On_One_Node.md) §2 + §2a (its INVENTORY and claim table are the measurement);
the gateway half is SimNetGateway DD-023 (built there as T-047: seats, partitions, one `HrotPlayerStation` per seat as station `node | n<<16`).
This section is the BUILD design: what each node composes, the new types, the flows.

### 12.1 Who composes and ticks what

```mermaid
graph TD
    subgraph Editor["Editor node (networkless)"]
        EB[EditorNodeBootstrapper] -->|composes, no election| SP[GameplayServerPack]
        SP --> DPS[DeployProcessorSystem]
        SP --> SR[ServerPlayerSlotReaderSystem]
        EB -->|composes| HUB[LocalGameplayHub]
        DPS -->|IGameplayWire: local| HUB
        SR -->|local| HUB
        GW[Gateway extension, DisGatewaySystem] -->|ticks each frame| F1[DeployFlowSystem seat 1..N]
        F1 -->|IGameplayWire: local end per seat| HUB
        F1 -->|Possess via the seat's EntityOrders| PS[PossessionSystem]
    end
    subgraph Brain["Brain node (cluster)"]
        CB[CgfNodeBootstrapper] --> SP2[GameplayServerPack] -->|IGameplayWire: DDS| DDS[(DDS gameplay topics)]
    end
    subgraph Player["Player node (cluster)"]
        PB[PlayerNodeBootstrapper] --> CP[GameplayClientPack] --> F0[DeployFlowSystem seat 0] -->|DDS| DDS
    end
    EB -. today: composes NO server .-> NONE[no deploy server in the editor today]
    style NONE stroke:#c33,stroke-dasharray:4
```

Caption — what the picture shows that prose hid: in the editor nothing TICKS a seat's flow except the gateway (seats come and go at run time, so
they are not ECS systems composed at start); the server and every flow meet through ONE in-process hub, while the cluster keeps its DDS wire unchanged.
The dashed red box was the state before S12-4 (the editor composed no server); S12-4 built the editor's server (§12.4). The gateway extension in the picture is SimNetGateway DD-023's.

### 12.2 Classes

```mermaid
classDiagram
    class NodeId { <<existing Fdp.Core>> +int Value }
    class StationId {
        <<new Fdp.Core, LayoutHashAs NodeId>>
        +int Value
        +NodeId Node
        +int Index
        +Of(NodeId node, int index)$ StationId
    }
    class LayoutHashAsAttribute { <<new Fdp.Core>> +Type As }
    class ComponentLayoutHasher { <<existing>> hashes a field's type name, honours LayoutHashAs }
    class IGameplayWire {
        <<new Hrot.Gameplay>>
        +Requests : IGameplayIn~DeployRequestTopic~
        +RequestWriter : IGameplayOut~DeployRequestTopic~
        +Status : IGameplayOut~DeployStatusTopic~
        +StatusReader : IGameplayIn~DeployStatusTopic~
        +Offers : IGameplayOut~DeployOfferTopic~
        +OfferReader : IGameplayIn~DeployOfferTopic~
        +SlotWriter : IGameplayOut~PlayerSlotTopic~
        +SlotReader : IGameplayIn~PlayerSlotTopic~
    }
    class IGameplayIn~T~ { +TakeInto(List~GameplaySample~T~~ into) int }
    class IGameplayOut~T~ { +Write(in T) +DisposeInstance(in T key) }
    class GameplaySample~T~ { +T Data +bool Alive }
    class GameplayWire { <<existing, becomes the DDS IGameplayWire>> }
    class LocalGameplayHub { <<new>> +ServerEnd() IGameplayWire +ClientEnd() IGameplayWire }
    class DeployFlowSystem { <<existing>> +ctor(wire, world, map, station, env, register) +Of(world, station)$ +Side }
    class DeployProcessorSystem { <<existing>> +Leave handling +forgets at WorldEpoch.Moved +replay-gated +RoleFull counts pending }
    class PossessionSystem { <<existing>> +ReleaseStation(repo, StationId)$ }
    class ReleaseStationEvent { <<new event>> +StationId StationNodeId }
    IGameplayWire <|.. GameplayWire
    IGameplayWire <|.. LocalGameplayHub : its ends
    StationId ..> NodeId
    StationId ..> LayoutHashAsAttribute
    ComponentLayoutHasher ..> LayoutHashAsAttribute
    DeployFlowSystem --> IGameplayWire
    DeployProcessorSystem --> IGameplayWire
    DeployProcessorSystem ..> ReleaseStationEvent : publishes on Leave
    PossessionSystem ..> ReleaseStationEvent : handles
```

Caption: one wire interface, two transports — the server and the flow code do not know which (no second implementation of either); `StationId`
hashes as `NodeId` and the possession fields KEEP THEIR NAMES (`StationNodeId`) — the recording hash folds in the field NAME too
(`ComponentLayoutHasher.cs:57`), so a rename would break old recordings exactly as a retype would.

| rule | why (measured) |
|---|---|
| ⭐ the four possession fields (`Possession.cs:44, 57, 73, 130`) retype `NodeId` → `StationId`, names unchanged; the DDS / NED topics keep their plain `int` | same 4 bytes; `LayoutHashAs` keeps the event hash (`SchemaValidator.cs:141-147` refuses a changed one) |
| ⭐ `GameplaySample<T>.Alive == false` carries the KEY in `Data` | the DDS end decodes it with `DdsTypeSupport.FromNative` (`PlayerSlotReaderSystem.cs:50-54`) so the four read loops become one shape: `if Alive … else remove(key)` |
| ⭐ the local hub = last value per key per topic; offers / status / slots BROADCAST to every client end (each end its own queue); requests to the server end; a client end created late receives the current last values; closing the server end delivers every slot not-alive ("writer gone", `PlayerSlotReaderSystem.cs:12`) | the semantics the readers rely on (Q114-C) |
| ⭐ `TakeInto` with nothing pending allocates 0 bytes; buffers are reused | they run every frame (R-2084) |

### 12.3 Flows

```mermaid
sequenceDiagram
    participant G as Gateway seat n (ticks the flow)
    participant F as DeployFlowSystem (station node/n, local end)
    participant H as LocalGameplayHub
    participant D as DeployProcessorSystem (server end)
    participant P as PossessionSystem
    D->>H: Offers.Write (placed, roles, areas)
    H-->>F: a copy per client end
    G->>F: Request(side, role, kit, area)
    F->>H: RequestWriter.Write(station node/n)
    H-->>D: Requests.TakeInto
    D->>D: rules, spawn (EntityCreationRequest), SetSlot
    D->>H: Status.Write + SlotWriter.Write
    H-->>F: status accepted, slot TakingControl
    F->>P: Possess via the seat's EntityOrders
    P-->>F: PossessedBy = node/n, Playing
    G->>F: the client left (Leave / liveliness)
    F->>H: RequestWriter.Write(Leave, node/n)
    H-->>D: Leave
    D->>D: free the slot and the answer
    D->>P: ReleaseStationEvent(node/n)
    P->>P: release EVERY unit PossessedBy node/n (a ridden vehicle too)
```

```mermaid
sequenceDiagram
    participant W as World (load or replay)
    participant D as DeployProcessorSystem
    participant P as PossessionSystem
    W->>D: WorldEpoch.Moved (a load)
    D->>D: forget slots, answers, pending spawns, dispose them on the wire
    W->>D: ReplayState restoring
    D->>D: gated off (no offers, no slots against the recording)
    W->>P: a Riding man is killed
    P->>P: ReleaseKilled, then ReleaseStation(his station)
    W->>P: NodeDeparted(node)
    P->>P: release every station whose Node == node
```

### 12.4 Slices *(each its own rails; red-proved; the gates of CLAUDE.md T-1 … T2)*

| slice | builds | acceptance (rails) |
|---|---|---|
| **S12-1** (Q114 A, A′) — ✅ built `2026-11-21` (as-built below) | `StationId` + converters (JSON, type) + `LayoutHashAs`; the four fields retyped (Roslyn, never text); `ReleaseDeparted` and `ReadDepartures` compare `.Node`; `Index` ≤ 1024 | ⭐ a recording made BEFORE the retype plays (a committed tiny recording or one made by the rail at the old type); the event hashes equal before/after; two stations on one node possess two units and each frame reaches only its own unit; a departed node frees every station on it |
| **S12-2** (C, D) — ✅ built `2026-11-21` (as-built above) | `IGameplayWire`, the DDS end (today's code), `LocalGameplayHub`; the four read loops on `TakeInto`; `register` flag + `Of(world, station)`; the flow's `Side` | ⭐ every existing deploy rail passes over BOTH transports (one parameterised fixture); broadcast: two client ends each see every offer and their own status; late end gets the last values; server end closed ⇒ slots not-alive; 0 bytes per empty `TakeInto` |
| **S12-3** (E, G, H) — ✅ built `2026-11-21` (as-built above) | `Leave` (appended on `DeployRequestTopic`), `ReleaseStationEvent` + `ReleaseStation`, the killed-rider release; `RoleFull` counts pending; forget at `WorldEpoch.Moved`; replay gate | ⭐ a station riding and driving leaves ⇒ both units free; two stations request one full-minus-one role in one frame ⇒ one spawn; a load clears the tables; a replay publishes no offer |
| **S12-4** (B, I, J, K) — ✅ built `2026-11-21` (as-built below) | the editor composes `GameplayServerPack` + the hub (role table row + the composition rail updated); `PlayerMessages.Addressed` moved below Presentation; spawns seeded from the scenario; measure K (the edit gate on seat orders) | ⭐ in the editor a role's man spawns and a local flow takes him; the same scenario seed ⇒ the same spawn point; HTTP `/deploy?station=` reads a seat; the scenarios of DD-023 D-16 then follow on the gateway |

**S12-1 as built (`2026-11-21`, CE-11027)** — `StationId` (`FDP/Engine/Fdp.Core/World/StationId.cs`: node low 16, index high 16, `Of`/`Node`/`Index`, int/NodeId conversions, `==` against a raw int, JSON + type converters, `ToString` "station 3" / "station 3/2", index 0..1024) and `LayoutHashAsAttribute` (`FlightRecorder/`), honoured by `ComponentLayoutHasher`; the four `PossessedBy` / event fields retyped, names kept; `ReleaseDeparted` and `DeployProcessorSystem.ReadDepartures` compare `.Node` (slots AND the durable answers of every station on the node). Rails: hashes hard-coded from the base (`EDB181D40B5C0FA7` request, `6A8A8992039E9D2F` release, `353FF5AEC55DF7B8` frame, `32AEB11D78EBE82B` `PossessedBy`) in `PossessionReplicationTests`. Findings:
- ⚠ **a `(NodeId)station` cast silently drops the seat** (`NodeId → StationId` is index 0 by design). Found by reading every `StationNodeId` writer: `PossessionSystem.Possess`, `EntityOrders` (Possess / Unpossess / control frame), `InteractionTransport` (possess, release, frame) and `EntityPossessionIngressTranslators` all cast the wire's plain `int` through `NodeId`; they now cast `(StationId)` (explicit, keeps the packed value). The DDS / NED topics keep their plain `int`, as designed.
- no committed recording asset holds possession events, so "a recording made before the retype plays" is proved in the manifest form: a `SchemaValidator` manifest built from the base hashes validates (no changed component, no event throw); the hashes themselves are the rail above.
- `StationId.Of` also throws for a node id above 16 bits (it cannot be packed); a Player node id is far below. No other deviation from §12.2.

**S12-1 follow-up (`2026-11-21`)** — `implicit operator StationId(NodeId)` is now **explicit**: a node becomes a station only by `StationId.Of(node)` (index 0) or `(StationId)value` for a station that arrived as a plain int, so the silent seat-drop above cannot be written by accident (the compiler named every remaining site; the test sites that wrote `(NodeId)7` as a station int now cast `(StationId)`). Rail: `InteractionTransportTests.CE11027_ASeatIndexInAPlainIntStation_SurvivesTheInteractionTransport_AndThePossessedByIngress` (possess, frame, release and the `PossessedBy` descriptor keep index 2); red-proved by re-introducing a `(NodeId)` hop in `InteractionTransport`'s possess decode.

**S12-2 as built (`2026-11-21`, CE-11027)** — `IGameplayWire` / `IGameplayIn<T>.TakeInto(List<GameplaySample<T>>)` / `IGameplayOut<T>` (`Write`, `DisposeInstance`) in `Hrot.Gameplay/GameplayWireContracts.cs`; `GameplayWire` is the DDS implementation (explicit interface members over cached `DdsIn<T>` / `DdsOut<T>` adapters, its own lazy accessors and created-flags unchanged; a not-alive sample's `Data` is the key decoded with `DdsTypeSupport.FromNative`); `LocalGameplayHub` + `LocalGameplayEnd` (`LocalGameplayHub.cs`): `ServerEnd()` (one open at a time) and `ClientEnd()` (one per flow), last value per key per topic, offers / status / slots broadcast to every client end (and the slots to the server end's own slot reader, as on DDS), requests to the server end only, a late end first receives the last values, closing the server end ends every slot, `TakeInto` empty = 0 bytes. `DeployProcessorSystem`, `DeployFlowSystem` and `PlayerSlotReaderSystem` take `IGameplayWire`; their four read loops are one shape (`TakeInto` into a reused buffer, `if (Alive) … else remove(key)`). `DeployFlowSystem` gets `register` (default true; false = a further station of the node, never the world's own `Of(world)`), `Of(world, station)` over a per-world list, `Unregister()` and `Side` (the side of its last request). Rails: the deploy server and flow suites are now ONE abstract fixture each, run by a `…OverDdsTests` and a `…OverLocalHubTests` subclass (the few DDS-only rails, the wire-endpoint counts, stay in the DDS subclass); `LocalGameplayHubTests` pins each hub rule. Findings:
- the hub shares a sample, not a deep copy, except an offer's kit list (cloned on write: the server may rebuild it); a client end's `Requests` is null and a server end's readers for status / offers are null — the other role's members;
- `Unregister()` is an addition (not in §12.2): seats come and go at run time and the per-world list must not keep a departed flow alive;
- a request whose writer left (a not-alive request sample) is ignored by the processor, as before; the hub never produces one.

**S12-3 as built (`2026-11-21`, CE-11027)** — `DeployRequestTopic.Leave` (bool, appended last); the server on a Leave frees the station's slot, durable answer and pending spawn at once and publishes `ReleaseStationEvent { StationId StationNodeId }` (new, unmanaged, `PossessionEventIds.ReleaseStation = 5203`, free by a census of every `[EventId]`); `DeployFlowSystem.Leave()` writes it (false from Waiting) and returns the flow to Choosing / Observing. `PossessionSystem.ReleaseStation(repo, StationId)` releases every unit whose `PossessedBy` names the station (`OwnsBrain`-filtered, by `Release`, so the paused task resumes); the system handles the event through it, before the requests like the other sweeps; `ReleaseKilled` also calls it when the killed unit was held in `Riding` (the vehicle his station drove). `RoleFull` counts pending spawns of the role (a station's own earlier pending request is replaced, so it does not count against itself). The server forgets slots, answers, offers, pending spawns and its made-men list at `WorldEpoch.Moved` and disposes them on the wire (`ForgetWorld`, over `StandDown`); it is `IReplayRestoreGated` — while the node restores a replay it reads and DISCARDS requests, publishes no offer and no slot, and offers again when the replay ends. Rails (both transports through the abstract fixtures; possession rails in `PossessionReplicationTests`): leave, last-place-in-one-frame, load, replay gate, ride-and-drive leave + no-op, killed rider, the new event records and plays back. Findings:
- `ReleaseStationEvent` is published on the SERVER'S world bus. A unit held by that station whose brain runs on ANOTHER node is not reached by it (the possession system acts on the brains it owns, as for `NodeDeparted`, which every node raises itself); carrying the event across nodes is not built here — the editor (S12-4) runs the server and the brains on one node, the cluster has `NodeDeparted` for a node that is gone;
- while gated the processor DISCARDS the requests it reads rather than keeping them for after the replay (a live Player's click must not be applied to a world that was restored from a recording);
- `ReleaseKilled` re-checks `HasComponent<PossessedBy>` per unit, since the killed-rider release can take a unit the same sweep has not reached yet.

**S12-4 as built (`2026-11-21`, CE-11027)** — **the editor is the all-in-one server.** `EditorNodeBootstrapper` puts `GameplayServer = new GameplayServerPack(creation: () => EntityCreation, local: true)` in the role-table inputs (no election: networkless, so no second server can exist; the role-table row and the doc of `RoleTableInputs.GameplayServer` say so). `GameplayServerPack.Compose` is ONE body with two entry points — `Compose(DdsParticipant?, …)` wraps the DDS wire and calls `Compose(IGameplayWire, …)`; the pack's `local` flag makes `PopulateSystems` pass `LocalGameplayHub.Of(context.World).ServerEnd()`. `WireEnd` (`IGameplayWire`) is what the pack serves over; `Wire` stays the DDS end for the DDS rails (null on a local pack). The feature `gameplay.deploy-server` gates it as on the Brain (unchanged). `LocalGameplayEnd.Hub` is a new read-only member (a rail asks it).
- ⭐ **the hub registry — measured, as the lean said.** `LocalGameplayHub.Of(EntityRepository world)` over a `ConditionalWeakTable`, exactly `DeployFlowSystem.Of(world)`'s precedent. The question was whether the editor's world repository survives a scenario load (SimNetGateway `DisGatewaySystem` re-checks `ReferenceEquals(world, _world)` in case it changes). 📐 **It does:** `HrotNodeContext.World` is `required … init` (one repository per node, never reassigned), `WorldBoundaryReset.Clear` and `WorldEpoch.Advance` clear it IN PLACE, and a checkpoint / replay restore also acts on the same repository in place (`WorldEpoch.Restored`); the replay browser opens a separate repository of its own, never swapping the live one. Rail `CE11027_ARealLoadAndTheGoLive_KeepTheNodesWorldAndHub_AndTheSameSeatDeploysInEditAndInLive`: a REAL load of `test-move` (epoch 1 → 2) and the real go-live (→ 4) leave `node.World`, `LocalGameplayHub.Of(world)` and the server's end the same objects. ⇒ keyed by the world, not by `HrotNodeContext`; ⛔ never a second hub (rail: the hub the server uses is the one `Of` returns).
- ⭐ **I — one addressing rule.** `MessageViewer` and `PlayerMessageAddressing.Addressed(kind, value, viewer)` moved to `Hrot.Common` (`Hrot/Engine/Hrot.Common/Messages/PlayerMessageAddressing.cs`, namespace `Hrot.Common.Messages`) — Q114's "Hrot.Core" is read as the layer the gateway references, `Hrot.Common`. `PlayerMessages` (Map3D) carries no rule of its own and calls it. `MessageViewer.StationId` is now a `StationId` (was `int`): a `Station` address is the WHOLE station id, so seat 0 of node 7 (`7`) and seat 2 (`7 | 2<<16`) each reach only their own seat; `PossessionStation.ViewerOf` builds it from `EntityOrders.StationFor`. Rails in `PlayerMessagesTests`: every kind × index 0 and index 2, and a source scan that `PlayerMessages.cs` holds no copy.
- ⭐ **J — seeded spawns.** `DeployProcessorSystem`'s spawn `Random` is injected (tests) or, when the pack passes none, seeded per world by `DeployProcessorSystem.SeededFromRun(world)`: the world's recorded `RunSeed` singleton, else `SimRng.RunSeed` (the way `StochasticCombat` reads it), mixed through `SimRng.FromSim(0, SpawnSalt, 0, seed)`; `SimRng.Deterministic = false` restores an unseeded one. It is re-seeded at the FIRST spawn after every world load (`ForgetWorld` sets the flag), so one scenario replays its spawn points load after load (rails `GameplayDeploySeedingTests`). ⚠ deviation from the brief's "the pack passes it": the seed lives in the WORLD (set by the scenario / a recording), which the pack does not have when it composes, so the processor reads it lazily; the pack passes `rng: null`.
- ⭐ **K — measured: NOT refused.** `Edits.Submit` calls the node's `IEditGate`; the editor's is `HrotEditGate`, whose `Refuse` lets an `Interact` / `Command` through in every mode but Review (`HrotEditGate.cs:47-48`), and it never reads the station — so a seat at index 1 is judged exactly as the editor user. Measured on the real editor, in Edit mode (a node with nothing loaded; then `OperatingEdit` after a real load) and in Live (`OperatingLive`, `StationMode = Live`): the seat's `Take control` journal entries are `Applied`/`Pending` with Mode `Edit` / `Live`, never `Refused`, and the seat holds the man (`PossessedBy.StationNodeId.Index == 1`). No routing past the gate was needed. 📐 What DOES matter: ⚠ **a seat's possess is processed only while sim time advances** — `PossessionSystem` is `TickPolicy.WhenTimeAdvances`, and a loaded editor is paused, so the possess stays Pending and the flow ends `taking control timed out` after 10 s, exactly as the editor user's own possess does; the gateway (or the user) must run the clock. In Review (a replay) the gate refuses, as for every edit.
- ⭐ **the first editor run (rail `CE11027_ASeatAtIndex1_DeploysIntoARoleInTheEditor_…`)**: a `register: false` flow on a client end of the node's hub, station `StationId.Of(editorNode, 1)`, ticked by the test with its own `EntityOrders { Station = … }`: Choosing → Requesting → TakingControl → Playing in that order, the man spawned through the editor's `EntityCreation`, held by index 1 (the node's index 0 is not the holder); `Leave()` frees him and the flow returns to Choosing; `DeployFlowSystem.Of(world)` stays null (the seat never registers as the world's own).
- ⭐ **HTTP `GET /deploy?station=` and `POST /deploy` with a body `station`** (the debug API's rule: a POST reads its body, never the query — `EveryRouteReadsItsParamsWhereDerivedTests`) read / drive ONE seat: `DeployFlowApi.TryParseStation` (the whole id, or `node/seat`, e.g. `7/2`), `DebugApiService.Deploy(body, post, station)` looks the flow up with `DeployFlowSystem.Of(world, station)`; no `station` ⇒ the world's own flow as before (404 on the editor, whose seats are all `register: false`); a bad value is 400, an unknown seat 404. Documented in `DebugApiRouteDocs`.
- Rails: `TheEditorServesSeatsTests` (Hrot.Editor.Tests: composition over the hub, the real load + go-live, the seat at index 1 in Edit and Live, HTTP), `GameplayDeploySeedingTests` (SimHost.Tests), `PlayerMessagesTests` (Presentation.Tests), the composition rail `GameplayPacksAreComposedOnTheRightHostsTests` (the editor now composes the LOCAL server pack with no election and no client pack). Red-proofs: the editor composes no server (3 editor rails red) · `Of` returns a new hub per call (3 red) · `PlayerMessages` with a private copy of the switch (2 red) · spawns unseeded (2 red).
- Housekeeping found on the way: `DeployProcessorSystem._departing` / `_answered` (S12-3) carried no state classification and reddened `EverySystemStateFieldIsClassifiedTests` — now `[FrameScratch]` / `[SessionState]`; the editor seat rails run in their own non-parallel xunit collection (in parallel they made `AiHotReloadCoordinatorTests.CE3468` red: it picks the process's last loaded `Hrot.AI.Behaviors` copy).
- Not built here (the gateway's, DD-023): the per-seat client ends and ticking; the `Leave` on a seat's liveliness; ⚠ the seat's flow must be given a running clock (K above).

⚠ Cross-lane: `Fdp.Core` / `Fdp.Toolkits` possession and the load-phase-adjacent world boundary are backend's — said in each commit.

### D-9a — AS BUILT: Add new births Playable (`CE-11098`, `2026-12-11`, unreal-ig)

| piece | where / why |
|---|---|
| THE ONE PLACE | `ScenarioSpawnAdapter.ArmPlacement`'s `onEntityCreated`, right after `NameNew` (so the unit's side from the picked affiliation and its numbered name are on its `EntityInfo`) and before `Request(cmd)` — the same hook line as `MacroBirth` / `GameplayBirth` / `TerrainBirth`. Every host's Add new and the spawner panels end here. An obstacle row, an area, a route and a zone have their own tails and get none |
| the value | `Playable { Side = EntityInfo.ForceId, SlotName = EntityInfo.Name }` — what `PlayableOps.SetPlayable(true)` writes by default; added WITH its value to `cmd.InitialComponents` (one structural add at creation, the parallel rule; a `Playable` already there is never overwritten) |
| the classifier | `PlayableBirth.IsPlayableType`: a person is the existing `StochasticUnitFill.IsPerson`; ground / air is the split `Locomotions.IsVehicle` / `IsAircraft` make at runtime, read from the type's `LocomotionDto.Class` (the value the body's `Locomotion` is stamped from) because no entity exists yet at placement |
| not playable | weapon systems on tripods, animals (Quadruped), birds, rounds, effects, devices, buildings, rules, areas, groups (no locomotion class), vessels (Surface). A weapon-system's gunner seat is reached through a vehicle or a man, as before |
| unticking / saved | unchanged: `PlayableOps.SetPlayable(false)` removes it (`ThePlayableViewTests`); `DataPolicy.Default` ⇒ recorded and saved with the scenario |
| the scenario generators | `scripts/stechovice_battle_scenario.py` (~l. 196-233, 450-456) decides the same set for the generated Štěchovice scenario: every soldier, and TKB ids 100-199 (ground vehicles) and 400-499 (aircraft); `scripts/gen-showcase-player-station.py` marks two named riflemen. No change there |
| ⚠ a host with no JSON compiler | the picked side is applied by the creation request's attribute JSON; the adapter of every production host (`EntityAuthoring`) has the compiler, so the side is on `EntityInfo` when the unit is named. A bare adapter without one would birth `Neutral` |

### D-9b — AS BUILT: the deploy server FOLLOWS the station's possession within one deployment (`CE-11102`, `2026-12-11`, unreal-ig)

Found live by the DPS client after `CE-11099` / `CE-11101`: deployed crewed HMMWV (driver) -> G -> gunner (Playing) -> **F on his own vehicle = HROT's primary verb *Get out*** -> the man dismounts and the slot dropped to Choosing, unit 0, the man on foot not offered. Measured cause: `DeployProcessorSystem.Progress`, the `Playing` case, held the slot to the unit the Player DEPLOYED (the vehicle) plus "the station holds a seat of its vehicle" (`SeatSwitch.HoldsASeatOf`); a man who got out is no longer a seat of it, though the station still holds HIM, so it read "released". HROT's own deploy-flow player takes the same server, so it dropped the same way.

| rule | where |
|---|---|
| a Playing slot remembers the unit the station held as its body at the last tick (`Slot.LastHeldNet`); when the deployed unit is no longer held, no seat of its vehicle is held, but the station STILL holds that same unit (the man who got out) the slot re-targets to him (`SetSlot(..., Playing, him)`), reservation and offers follow | `DeployProcessorSystem.Progress` |
| it is released (Choosing, no unit) when the station holds NOTHING of the deployment, or holds a unit it did NOT hold at the last tick (a menu possess: not a get-out; a new deploy goes through a request) | same |
| a death ends it as today: the slot now names the man, so his death is a death (Dead, respawn) | same |
| the client flow follows the slot's unit while Playing (`_pendingUnit`), so the Dead slot that names him counts as this life's | `DeployFlowSystem.ReadOwnSlot` |
| the gateway's slot needs nothing new: it already follows the held unit (`SeatDrives.UnitOf`); the HUD then reads seat None and the man's own weapons | - |

Rails: HROT `GameplayDeployServerTests.ThePlayingSlot_IsReleased_WhenTheStationHoldsNothingOrAUnitItDidNotHold`; gateway `PlayerStationDeployTests.A_deploy_flow_seat_stays_playing_as_the_man_who_gets_out_and_still_ends_on_leave_new_deploy_and_death` (the real deploy server and possession system, a crewed pickup).

### D-9c — AS BUILT: the crew of a PLAYABLE vehicle is playable (`CE-11104`, `2026-12-12`, unreal-ig; 🔒 user: *"yes, build both"*)

The man HROT creates for a vehicle's seat (a seat preset of its TKB type — the RWS HMMWV's gunner) is not in the scenario file, so a scenario could never mark him `Playable`, and a crewman who got out and was let go could not be possessed again. `CreateEntityRequestSystem` step 4c (the seat presets) now creates a PERSON preset of a host that carries `Playable` WITH `Playable { Side = the host's Playable.Side, SlotName = "<vehicle name> — <seat role>" }` (the parallel rule: created with the value, in the spawn command's own component list); a device or a weapon in a seat (the RWS console, the ring gun) is no crewman; a vehicle without `Playable` has an unplayable crew. Rail: `CreateEntityRequestSystemTests.CE11104_*`; gateway: the crewman is offered again after he got out and was let go (`PlayerStationDeployTests.A_man_who_got_out_can_man_...`).

