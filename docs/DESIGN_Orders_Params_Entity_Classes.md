<!--STATUS
state: LIVE
updated: 2026-12-14 (§14.3 corrected, §14.4 a squad's own play — CE-4970, CE-4972) · 2026-11-24 (§16 the neutral Bound order, CE-4686 ④) · 2026-10-13 (§13 finishing the params story — measured, leans await the user)
build-state: BUILDING — §5a records each task as built (CE-2145 ✅, CE-2131 ✅, CE-2132 ✅, CE-2130, CE-2133, CE-2134, CE-2140, CE-2141, CE-2142, CE-2143, CE-2137, CE-2138, CE-2139 ✅); §6 is the build plan
current-answer: ⭐ §14 CE-4350 the behaviour filter by class (2026-11-08) · §1 the rules every behaviour follows · §2 classes · §3 sequences · §4 modules · §5 what changes, file by file · §5a AS BUILT · §6 THE TASK LIST (ids, order, dependencies, acceptance) · §7 D2 (CE-2141) the unit order behaviours and the member release · §8 D3 (CE-2142) the receiver resolves an order by its class · §9 D4 (CE-2143) one generic order path: menu, RTS, HTTP · ⭐ §13 FINISHING THE PARAMS STORY (2026-10-13): what is left, decisions F1–F8, work P1–P7 by lane · §13.12 P5b the order form (ui, CE-1059)
stale-below: nothing
known-rot: ⛔ 2026-10-27 (CE-1410, R-1042): the shipped trees named here as `*.btree.json` (Library/Sop · Library/Tactics · Demos/HillAttack) are C#-built since — `Hrot.AI.Behaviors/Brains/{BasicInfantrySop,BasicSquadSop,BasicPlatoonSop,BasicVehicleSop,CivilianInertPilotSops,LibraryTactics,DangerCrossing,HillAttackTrees}.cs`, same names, ids and AssetIds (blueprints/DESIGN_Behavior_Self_Registration.md §10d); `.btree.json` is what the EDITOR saves. Read those file paths as history. · none
known-conflict: (resolved by CE-2143) docs/DESIGN_Entity_Control.md §3.1/§10 is now marked superseded in its own STATUS. · docs/blueprints/DESIGN_Parameter_Model.md §P.7 (a resolver asset's authored shape = its Parameters) and §1 (Role Input/State) are superseded HERE by R-276/R-277 (one params DTO, no roles); that doc is updated when B3 builds, not before. docs/DESIGN_Entity_Control.md §3.1/§10 (EntityOrders names soldier behaviours) is superseded by R-273; updated when D4 builds.
related-designs:
  - docs/DESIGN_Unique_Dis_Entity_Types.md — owns R-1067: no two entity types share a DIS (Extra numbering), the ONE DisCodes file for every DIS value code branches on, and a TKB type's DIS comes from its template on load
  - designs/llm-commander/DESIGN_LLM_Commander.md — the LLM commander seat: its whole-unit Bound is the first sender of §16's BoundOrder
  - designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — OWNS the neutral-DTO rule R-8300 (§23.5); §16 adds the kind Bound on it
  - designs/air-attack/DESIGN_Air_Combat.md — air combat: the new class `TwinEngineFighter` (the MiG, DIS 1.2.*.1.<sub>)
  - docs/UX/DESIGN_Mission_Plan_Editor.md — puts ORDERS into mission plans (a task = an order kind, resolved by the receiver's class at task start)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — §13a: the first READER of a squad's sector area (R-2003): the platoon creates one per squad, the squad splits it into member arcs, NoFire areas looked up through the chain of command
  - docs/DESIGN_Civilians_And_Crowd_Control.md — OWNS the new civilian family and the security forces; CV-1 adds a Civilian and a SecurityForce class to EntityClassTable (R-280)
  - docs/designs/indirect-fire/DESIGN_Indirect_Fire.md — OWNS mortars and artillery: ArtilleryUnitStrike / SelfPropelledArtilleryStrike (<Class><Order>) and an operator's call for fire from the designations
  - docs/designs/weapons/DESIGN_Weapon_Systems.md — OWNS the WeaponSystem class (Kind 1, Domain 1, Category 50) and the Move refusal for a weapon system (R-2016)
  - docs/designs/air-attack/DESIGN_Air_Operations.md — OWNS the Strike order and the AirPlatform<Order> behaviours (Move, Hold, Attack, Strike) for every aircraft (R-2015)
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — §4: LandPlatformAttack — the attack order of every land vehicle (R-278 naming), so a tank stops running the infantry posture
  - docs/blueprints/Variables_Designer_Quickstart.md — the designer-facing account of params, node memory and shared memory (rewritten for CE-3193)
  - docs/blueprints/DESIGN_Behaviour_Fault_And_Teardown.md — OWNS the run-end release step (D4) that §7 hangs the members' release on (D4′)
  - docs/DESIGN_Decision_Layer.md — OWNS the gate (§4.1) the named clear of §7 is weighed by
  - docs/blueprints/Architect_Question_90_Unit_Orders_Carry_Capacity.md — the QUESTION and its rulings R-273..R-281 (behaviors); every decision here is argued there (§2.3a–§2.3p)
  - docs/blueprints/DESIGN_Parameter_Model.md — OWNS the behaviour start pipeline (bake → overlay → resolve, §P.2); this design changes what the overlay targets (Params) and who names the DTO
  - docs/blueprints/Behavior_Parameter_Resolver_Detailed_Design.md — foresaw a shared named param-type (§3.1), which the order DTO is
  - docs/blueprints/Architect_Question_76_One_Blackboard_Block_Per_Primitive.md — OWNS one block per running behaviour (B, approved); this removes the Input/State roles inside it
  - docs/blueprints/EXPLAINER_Where_Parameters_And_State_Live.md — the measurement record of where params and state live today
  - docs/designs/tactical-intent/DESIGN.md — OWNS receiver-side resolution (TacticalIntentResolutionSystem); D3 adds the class-chain lookup to it
  - docs/DESIGN_Entity_Control.md — OWNS EntityOrders, the HTTP order route, the menu and the RTS tool; D4 makes them generic
  - docs/DESIGN_Map_3D_Mode.md — OWNS VisualFamilies (§3.5), which C2 grows into the class table
  - docs/DESIGN_Add_Entity_Picker.md — its D2b (DisNames.json) is superseded by R-280; C2 rebuilds the folder path from classes
  - docs/blueprints/DESIGN_Details_Panel_View_Switching.md — the asset-level Details view a params DTO / class view would join
  - docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md — OWNS the squad drills D2 turns into order behaviours
  - docs/blueprints/HANDOFF_Orders_Track_B_Params_Internals.md — the dispatch for Track B
  - docs/blueprints/HANDOFF_Orders_Track_C_Classes_And_Dis.md — the dispatch for Track C
  - docs/blueprints/HANDOFF_Params_Panels_Ui.md — the dispatch for the §13.10 ⑦ editor panels (ui)
  - docs/designs/orbat-context-menu/OC1-DESIGN.md — its §2.1 (OC1-S001, the sender-side FollowRoute translation) is superseded by §10 (CE-2145)
  - docs/blueprints/DESIGN_Map_Picking_Unification.md — OWNS the one pick broker and IMapPickContext; §13.12 (P5b) adds the entity LIST pick to it and one preset filter for every host (CE-1060)
  - docs/DESIGN_Sensors_And_Doctrine.md — §7.6b OWNS the one params form (BehaviorParamsForm) the order form draws
  - docs/DESIGN_Map_3D_Mode.md — §3.8 OWNS picking in 3-D, which the order form's picks use unchanged
  - docs/designs/group-maneuvers/DESIGN_Building_Clearing.md — OWNS the building-clearing drill (Battle Drill 6: stack, breach, points of domination, sectors, controlling and searching civilians, room order) — its ClearBuilding order names a building and an entry door
-->

> ⛔ **HISTORY note (R-4223, CE-4528, `2026-11-14`)** — the Node MCP server (`tools/ai-debug-mcp`: its tool catalog, generated `SKILL.md`, skill parts and generators) named in this document is **removed**. The debug API is plain HTTP and describes itself: `GET /help` (or `Hrot.ClusterRunner --help-api` before anything is started) and `GET /capabilities` — [`DESIGN_Debug_Api_Http_Only.md`](DESIGN_Debug_Api_Http_Only.md). Every mention of the server, its tools or its generated files below is HISTORY; tool names map to routes in `GET /help`.


# Orders, params DTOs and entity classes

The rulings are R-273 … R-281 (behaviors), argued in
[Architect_Question_90](blueprints/Architect_Question_90_Unit_Orders_Carry_Capacity.md). This document is what gets built.

## 0. INVENTORY *(2026-10-12; graph CLI + grep + six read-only sweeps; details and file:line in AQ90 §1, §2.3e, §2.3m)*

| what exists | where | role here |
|---|---|---|
| `TacticalIntentResolutionSystem` + `TacticalIntentMapperRegistry` (4 mappers) | `Hrot.CGF/Systems`, `Fdp.Toolkits/Behavior/TacticalOrderMapper` | the receiver-side resolver D3 extends |
| `EntityOrders` (Move / Attack / Hold / Behavior / Release / Possess) | `Hrot.Common/Orders/EntityOrders.cs` | becomes generic (D4) |
| `MenuOrders`, `RtsCommands`, `ContextMenuProjectorGizmo` | `Hrot.Presentation/ScenarioEditor/Map` | become generic (D4) |
| `BehaviorRegistry` / `BehaviorDefinition.JsonParamsDtoType` | `Fdp.Toolkits/Behavior` | the params DTO the behaviour names (B1/B2) |
| `[BehaviorContract(name, BehaviorCategory)]` (25 DTOs), `BehaviorCatalog`, `BehaviorSchemaDiscovery`, `IntentContractPaletteEntries` | `Hrot.Core`, `Hrot.Presentation`, `Hrot.Blueprints.Editor` | replaced by the behaviour-side attribute and one registry (B2) |
| generators: `BTreeBridgeEmitCore`, `HsmBridgeEmitCore`, blueprint `CSharpEmitter` / `InstanceEmitter` | `Hrot.AiEditor.Persistence/Emit`, `Hrot.Blueprints.Compiler` | parse flat into one DTO; drop roles (B1/B3) |
| `VisualFamilies.Of` (the one "what kind of thing is this type") | `Hrot.Presentation/Map3D/VisualFamily.cs` | grown into the class table (C2) |
| `DisNameTable` + `DisNames.json` | `Hrot.Core/Tkb` | rebuilt from the class table; JSON deleted (C2) |
| `DISEntityType`, `QueryBuilder.WithDisType` (value + byte mask) | `Fdp.Core` | `DisTypeMask` generalises it (C1) |
| the "type makes it pickable" pick (`EntityRef`, `PickableGeoPoint`) + `MapPickBroker` | `BehaviorUiCompiler` (⛔ deleted by `CE-1023`, 2026-10-12 — the form is `ComponentEditDrawer` via `BehaviorParamsForm`), `Hrot.Presentation/Facades` | the generic order menu's picks (D4) |
| `SquadManeuverRunner` + the squad drills | `Hrot.AI.Behaviors/Brains` | become order behaviours (D2) |

## 1. The rules every behaviour follows *(R-276, R-277, R-278)*

| # | rule | checked by |
|---|---|---|
| **P1** | a behaviour names **exactly one params DTO**; one that takes nothing names the shared empty `NoParams` | conformance rail (R0) |
| **P2** | the params JSON is that DTO's fields, **flat** — never wrapped in a variable name | conformance rail + per-tier round-trip rails (B1) |
| **P3** | several behaviours may share one params DTO; a DTO may be a class, **unless** it is stored (no resolver), then an unmanaged struct | load check (B2) |
| **P4** | **no resolver:** the JSON lands in the reserved block variable `Params`. **A resolver:** it receives the DTO and writes any block variables; there is no `Params` | ingress (B3) |
| **P5** | nothing carries over between behaviours; only a paused task gets its own block back | B5 rail |
| **O1** | an order is a behaviour whose params DTO carries `[Order]`; it is otherwise an ordinary behaviour (the debug API / MCP may still assign any behaviour by name) | — |
| **O2** | the behaviour fulfilling order K for an entity is `<Class><K>` for the entity's most specific matching class, then broader matching classes; a tie is a load error | load check (D3) |
| **O3** | the receiving unit decides how its members act; there is no mandated way | — |
| **K1** | an entity's class = the most specific **named DIS mask** in ONE hard-coded table, shared by the 3-D model, the 2-D symbol, the picker and the behaviours | rails (C2) |
| **K2** | units have their own DIS Kind: Category = arm, Subcategory = echelon, Specific = variant | rails (C3) |

## 2. Classes

```mermaid
classDiagram
  direction LR
  class OrderAttribute { <<NEW, Hrot.Core>> +string Name · +OrderGesture Gesture }
  class OrderKind { <<NEW enum, Hrot.AI.Behaviors>> Move · Attack · Hold · … }
  class MoveOrder { <<NEW DTO, Hrot.AI.Behaviors>> Order attribute Move, gesture GroundClick · PickableGeoPoint Location · Speed · ArrivalRadius · RoadUse }
  class AttackOrder { <<NEW DTO>> Order attribute Attack, gesture EnemyClick · EntityRef Target }
  class HoldOrder { <<NEW empty DTO>> Order attribute Hold }
  class NoParams { <<NEW empty DTO, Hrot.Core>> }
  class BehaviorAttribute { <<NEW, Hrot.Core>> +Type Params · replaces BehaviorContract on the DTO }
  class ParamsDtoRegistry { <<NEW, Hrot.Core>> one scan of loaded assemblies · DTO type → order name (or none) · field schema }
  class BehaviorDefinition { <<existing, Fdp.Toolkits>> +JsonParamsDtoType · +ParseParams · +ResolveStage }
  class BehaviorBlock { <<existing block, AQ76 B>> +Params : TDto (reserved, no resolver only) · variables (one kind, no roles) }
  class DisTypeMask { <<BUILT CE-2137, Fdp.Core>> per segment a set of ranges: * · n · a-b · a,b,c · +Matches(DISEntityType) · +Overlaps · +Specificity · +DeepestPinned }
  class UnitDis { <<BUILT CE-2139, Hrot.Core>> Kind 11 · UnitArm · UnitEchelon · Land(arm, echelon, country, variant) · EchelonOf(string) }
  class EntityClassTable { <<BUILT CE-2138, Hrot.Core, hard-coded>> +Classes · +Find(name) · +MostSpecific(dis) · +Chain(dis) · +Ties() }
  class EntityClass { <<BUILT CE-2138>> +string Name · +string DisplayName · +DisTypeMask Mask · +NamesALevel }
  class CountryTable { <<BUILT CE-2138, Hrot.Core, hard-coded>> SISO-REF-010 code → name }
  class DisNameTable { <<existing API, rebuilt CE-2138>> level names = the classes that NamesALevel · Path(dis) · CountryName }
  class VisualFamilies { <<existing, rebuilt CE-2138, Hrot.Presentation>> Of(dis) = the family of the most specific class in FamilyOfClass }
  class EntityClassShapeLibrary { <<BUILT CE-2138, Hrot.Presentation>> the 2-D avatar: ProfileOfClass over the chain }
  class DefaultEntityShapeLibrary { <<existing, GizmoMap ext dep>> the outlines · its own DIS switch for non-HROT hosts (cannot see Hrot.Core) }
  class OrderResolver { <<NEW, inside TacticalIntentResolutionSystem>> order name → class chain → ClassName + OrderName }
  class EntityOrders { <<existing, made generic>> +Order(unit, name, json) · Release · Possess }
  OrderKind ..> OrderAttribute
  MoveOrder ..> OrderAttribute
  AttackOrder ..> OrderAttribute
  HoldOrder ..> OrderAttribute
  BehaviorAttribute ..> MoveOrder : Params =
  ParamsDtoRegistry ..> OrderAttribute : reads
  BehaviorDefinition ..> BehaviorBlock : provisions
  EntityClassTable *-- EntityClass
  EntityClassTable ..> UnitDis : unit classes under Kind 11
  EntityClass *-- DisTypeMask
  DisNameTable ..> EntityClassTable
  DisNameTable ..> CountryTable
  VisualFamilies ..> EntityClassTable
  EntityClassShapeLibrary ..> EntityClassTable
  EntityClassShapeLibrary ..> DefaultEntityShapeLibrary : outlines by name
  OrderResolver ..> EntityClassTable
  EntityOrders ..> ParamsDtoRegistry
```

*What the picture shows that prose hid: the order KIND is only an attribute on a DTO, and the CLASS is only a row in one table;
nothing new sits between a sender and a behaviour except the class lookup, and that same table answers every "what is this
entity" question in the UI.*

## 3. Sequences

### 3.1 An operator orders a squad to move

```mermaid
sequenceDiagram
  participant UI as Menu / RTS / HTTP (any node)
  participant REG as ParamsDtoRegistry
  participant EO as EntityOrders
  participant TIR as TacticalIntentResolutionSystem (brain owner, CGF pack)
  participant CT as EntityClassTable
  participant ING as BehaviorIngressSystem
  participant SM as SquadMove (the unit's behaviour)
  UI->>REG: orders whose DTO a behaviour of this unit's class fulfils
  UI->>UI: follow-up pick per pickable field type (PickableGeoPoint → point)
  UI->>EO: Order(unit, "Move", {"Location":[lat,lon]})
  EO->>TIR: AssignTacticalIntent "Order.Move" + JSON (Operator, over the wire if remote)
  TIR->>CT: Chain(unit DIS 11.1.225.1.2.1) → InfantrySquad, InfantryUnit, LandUnit, Unit
  TIR->>TIR: first registered: InfantrySquadMove, else InfantryUnitMove … UnitMove (a tie was a load error)
  TIR->>ING: AssignBehavior InfantrySquadMove + JSON
  ING->>ING: clear block · bake defaults · JSON → MoveOrder → Params (no resolver)
  ING->>SM: start
  SM->>SM: members that are units: Order "Move" (each resolves its own) · soldiers: behaviours (its drill)
```

*What the picture shows that prose hid: the behaviour name first appears on the receiver's own node (`TIR`), read from the
receiver's own class, so neither the UI nor `EntityOrders` ever knows it.*

### 3.2 A behaviour starts: where the params land

```mermaid
sequenceDiagram
  participant SRC as JSON (scenario, mission, order, bus, wire)
  participant P as start pipeline
  participant B as the behaviour's block
  participant R as resolver (optional, C# or blueprint)
  P->>B: clear, bake defaults
  SRC->>P: deserialize into the params DTO (flat)
  alt no resolver
    P->>B: Params = DTO (an unmanaged struct · NoParams stores nothing)
  else resolver
    P->>R: resolve(DTO, ref block)
    R->>B: writes any variables
  end
```

## 4. Modules — who registers what, who calls it each frame

```mermaid
graph TD
  CORE["Hrot.Core: OrderAttribute · BehaviorAttribute · NoParams · ParamsDtoRegistry · EntityClassTable · CountryTable · DisNameTable"]
  FCORE["Fdp.Core: DisTypeMask (beside DISEntityType)"]
  AIB["Hrot.AI.Behaviors: OrderKind · MoveOrder / AttackOrder / HoldOrder · the order behaviours (InfantrySquadMove …)"]
  TK["Fdp.Toolkits: BehaviorRegistry · BehaviorIngressSystem (Input phase, every brain node)"]
  CGF["Hrot.CGF: CgfLogicPack registers TacticalIntentResolutionSystem (Simulation phase) — the order lookup runs HERE, on the brain owner"]
  COM["Hrot.Common: EntityOrders (called by menu, RTS, HTTP)"]
  PRES["Hrot.Presentation: MenuOrders · RtsCommands · VisualFamilies · EntityClassShapeLibrary (2-D avatar) · Add-Entity picker"]
  GZ["GizmoMap.Presentation (ext dep): DefaultEntityShapeLibrary outlines"]
  GEN["generators (netstandard2.0): BTree · HSM · blueprint — emit JsonParamsDtoType + flat parse"]
  CORE --> FCORE
  AIB --> CORE
  TK --> FCORE
  CGF --> AIB
  CGF --> TK
  COM --> CORE
  PRES --> CORE
  PRES --> GZ
  GEN -.->|"see only JSON text: the DTO by FQN string"| AIB
```

*What the picture shows that prose hid: `Hrot.Common` and `Hrot.Presentation` cannot see `Hrot.AI.Behaviors` (measured,
their `.csproj`), so they reach orders ONLY through `ParamsDtoRegistry` in `Hrot.Core`, which scans the loaded assemblies at
run time; the order lookup itself runs only where `CgfLogicPack` is registered — the brain owner. `GizmoMap` (an external
dependency) cannot see `Hrot.Core` either, so the 2-D avatar is CHOSEN in `Hrot.Presentation` from the class table and only the
outlines are GizmoMap's (CE-2138).*

## 5. What changes, by area

| area | before (pre-`2026-10`) | after *(built: B1–B4, CE-3193, CE-3194)* |
|---|---|---|
| params contract | `[BehaviorContract]` on the DTO, one behaviour per DTO; a generated mirror of Input variables; nested JSON for one DTO-typed Input | `[Behavior(Params=…)]` on the behaviour (C#) or `ParamsDtoTypeId` on the asset; shared DTOs; flat JSON |
| blackboard | Input / State roles | one variable kind; reserved `Params` (no resolver only) |
| editor | Inputs / State sections; DTOs only in C# | one Variables section; a params DTO asset + generator + editor |
| behaviour filter per type | `BehaviorCategory` flags + a switch over 8 type ids | the class table (classes declared by the order behaviour's name, or by a class list on a non-order behaviour) |
| unit DIS type | `1.1.US` Category 0 — same as any land platform | Kind 11; arm / echelon / variant |
| display classification | `VisualFamilies` with a composite special case; picker names from `DisNames.json` | one hard-coded class table; picker path = class chain; no JSON |
| orders | `EntityOrders` maps Move / Attack / Hold to soldier behaviours; hard-coded menu entries | order DTOs in the AI assembly; generic `Order(name, json)`; menu from the registry; receiver resolves |

## 5a. As built *(updated per task)*

| task | as built | deviation from the design |
|---|---|---|
| **CE-2130** R0 ✅ 2026-10-12 | the rail lives in the params-contract feature suite, `Hrot.Editor.Tests/DebugApi/ABehaviourAdvertisesItsRealParametersTests` (T-1: the suite that already guards `GET /behaviors` publishing the authored DTO, CE-224/CE-235). It loads the PRODUCTION registry (`CgfBehaviorSetup.LoadFromAiAssembly`). Checks: **P1**, a behaviour names a params DTO (`JsonParamsDtoType != null`); **P2**, that DTO is not a generator's mirror of the behaviour's variables (a BTree asset's Inputs struct in `Hrot.AI.Behaviors.Trees`, or a blueprint behaviour's nested `*_Bp.Params`). `ParamsContractAllowList` holds the **48** violators measured at the first run; the rail fails on a NEW violator and on a STALE entry, so the list only shrinks. A second test registers a missing, a mirrored and a named DTO and proves the predicate catches the first two (a permanent red-proof). **Red-proved both ways:** `TakeCover` removed from the list ⇒ fails naming it as a new violator; a compliant `Idle` added ⇒ fails asking to remove it. Suite 10/10 | ⚠ the rule "a published contract ≠ the parsed type" (CE-2128 ①, `FollowRoute`) is **not** checkable by reflection: a curated resolver deserializes inside its body. It stays a manual item of CE-2131. CE-2128 ② (`PlatoonHillAttack`) IS caught: its generated mirror outranks its contract |
| **CE-2131** A1 ✅ 2026-10-12 | `FollowRouteParamsJsonDto` gained `Speed` and `Loop`, so the published contract now lists every key callers write (rail `CE2131_FollowRouteAdvertisesTheKeysItsCallersWrite`). ⭐ After CE-2134: `Idle`, `WanderMilitary` (curated) and the three FDP examples `Ambush`, `InfantryCombat`, `ConvoyEscort` (`Hrot.Editor/ExampleBehaviorDeclarations.cs`) declare `NoParams`; their five empty `*ParamsJsonDto` classes are deleted (rail `CE2131_ABehaviourThatTakesNothing_NamesNoParams`; `ParamsDtoRegistryTests` for the examples). `JoinFormation` was done by CE-2134 (it names `CgfNodes.JoinFormationParams`) | ⚠ three parts moved: the `NoParams` switch needed a SHARED DTO, i.e. the contract on the behaviour (CE-2134). `PlatoonHillAttack`'s contract is fixed by CE-2133/CE-2134 (a declaration outranks the generated contract). FollowRoute's route→trajectory conversion runs on the SENDING side (`MissionControlBehaviorParamsHelper`), filed as CE-2145 |
| **CE-2145** ✅ 2026-10-12 | per §10. `CgfNodes.ResolveFollowRoute` (typed: `in FollowRouteParamsJsonDto` → `ref FollowRouteParams`), `CgfNodes.TryFindRouteTrajectory` (through `NetworkIdResolver`, then `RouteTrajectoryCache`), `FollowRouteParams.RouteNetworkId`; `Action_WriteFollowRouteChannel` returns Running and leaves the channel untouched while the trajectory is 0. `MissionControlExecutionSystem` passes FollowRoute params through; both `MissionControlBehaviorParamsHelper` copies deleted, and `ThereIsOneNetworkIdResolverTests` loses their two exemptions. Rails (`MissionControlRequestSystemFollowRouteTests`, re-homed from OC1-S001): `CE2145_FollowRoute_TheMissionStoresTheAuthoredParams_Unchanged`, `CE2145_FollowRoute_ARouteNotReady_DoesNotHoldTheMission` ×2, `CE2145_TheResolver_FindsTheCompiledTrajectory_AndKeepsSpeedAndLoop`, `CE2145_TheAction_WaitsForTheRoute_ThenFollowsIt`, `CE2145_TheResolver_WithNoParams_ResolvesToNoRoute_WithoutThrowing` (an empty params string is a null DTO). 🔴 Red-proved: the action without its look-up and the resolver without its null guard each redden exactly their rail | ⚠ the lookup goes through `NetworkIdResolver` (the one sanctioned resolver, BP-508), not the helper's `WithLifecycle(All)` query: a route entity that is not Active is not found and the behaviour waits — measured, no caller relied on a non-Active route. `Speed` still does not reach the locomotion channel (the action never wrote it, before or after) |
| **CE-2141** D2 ✅ 2026-10-12 | per §7. `InfantrySquadMove` / `InfantrySquadHold` / `InfantrySquadAttack` (`Brains/SquadOrderBehaviors.cs`) over the existing plays; `SuppressAndManeuverParams.TargetId` (named target, D2-G); `OrderGeo` (lat/lon ↔ local); the runner's `Hold`/`Move` take the commander, record each order (`SubordinateOrders`, new, id 276) and send a UNIT member `Order.Hold` / `Order.Move` (`OrderAttribute.IntentPrefix`); `BehaviorOwnedParts.Release` releases a run's orders; `ClearBehaviorEvent.OnlyBehaviorHash` + the ingress's named clear (D2-C, folded into Decision Layer §4.1's table); TIR drops a superseded clear and names the hash (D2-D). Rails: `SquadManeuverTests.CE2141_*` (7), `SopSlotTests.CE2141_*` (3), `TacticalIntentResolutionSystemTests.CE2141_*` (2), the registrar names, the CE-2130 rail (the three comply). ✅ **Live** (`SquadTacticsScenarioTests`, cluster, on the merged ui + backend tree): `CE2141_AMoveOrder_…` green (42 s) — a lat/lon `InfantrySquadMove` ordered at run time marches all five men to the point, and when the drill ends no member still runs its AdvanceTo / CombatPosture; the march, react-to-contact and suppress-flank runs stay green with the release in place | ⚠ one gap the design did not see: a curated behaviour's params DTO reaches the registry ONLY through a `[BehaviorContract]` in `Hrot.Core` (`BehaviorSchemaDiscovery`), which a shared order DTO cannot carry — the CE-2130 rail caught all three. Bridged in `CuratedBehaviorGenerator`: a typed resolver whose DTO carries `[Order]` also emits `RegisterJsonParamsDtoType` (no other behaviour changes); CE-2134 (B2) generalises it. ⚠ Not built here: the mission editor's per-type list (`BehaviorCatalog`) still cannot list them (§7.0) |
| **CE-2142** D3 ✅ 2026-10-12 | per §8. `Hrot.Core/Tkb/OrderResolver.cs` (`Resolve` → Resolved / NoBehaviour / Tie); `TacticalIntentResolutionSystem` resolves an `Order.*` intent through it before any mapper, by the entity's header DIS type (`GetDisType`), and starts nothing when no class fulfils it (warning) or on a tie (error); optional `classes` ctor parameter (default `EntityClassTable.Default`). Rails, red-proved (the `Order.` branch and the tie check disabled ⇒ all 5 red): `TacticalIntentResolutionSystemTests.CE2142_*` (M1 and T-72 resolve the same · a squad its own, most specific first, a platoon falls back to `UnitMove` · no class ⇒ nothing · equal-specificity tie · the shipped squad's Move / Hold / Attack); `OrderVocabularyTests.CE2142_EveryClassOrderBehaviour_TakesItsOrdersDto` (production registry). ✅ **Live:** `SquadTacticsScenarioTests.CE2141_AMoveOrder_…` now sends `Order.Move`, not the behaviour name — the squad resolves it to `InfantrySquadMove` on CGF, marches, and releases its members (41 s) | none from §2 / §3.1 / §8 |
| **CE-2143** D4 ✅ 2026-10-12 | per §9. `Hrot.Common/Orders/OrderMenu.cs` (the vocabulary from `ParamsDtoRegistry`, action ids 400+, the pick from the DTO's field type, `OfferedFor(dis)` through `OrderResolver`); `EntityOrders.Order(unit, name, json)` → `Order.<name>`, refusing `NotFulfilled` (HTTP 409) when no class of the unit fulfils it; `Move` / `Attack` / `Hold` build `MoveOrder` / `AttackOrder` / `HoldOrder` JSON; `ContextMenuProjectorGizmo` lists the orders the unit's class fulfils (cached per DIS type), no Possess on a `UnitEntity`; `MenuOrders` one handler per order id; `RtsCommands` by `OrderGesture`; HTTP `kind` = any order + `params`. Parity behaviours `Brains/ClassOrderBehaviors.cs`: `PersonMove/Attack/Hold`, `PlatformMove/Attack/Hold` over `MoveToLocation` / `CombatPosture` (target, assault) / an `Idle`-shaped HSM. Rails, red-proved: `MenuOrdersTests.CE2143_TheMenu_ListsExactlyTheOrdersTheUnitsClassFulfils` (all orders offered / Possess always ⇒ red); `DebugApiOrdersTests.CE2143_AnyOrderByName_…` (no NotFulfilled check ⇒ red); the menu / RTS / HTTP / across-nodes rails moved from behaviour names to orders. ✅ **Live:** `EntityOrdersAcrossNodesTests` (an order issued on SimHost runs the Rifleman's `PersonHold` on CGF; possession across nodes) and the squad `Order.Move` run, green | ⚠ measured while building: a module diagram claim held — `ParamsDtoRegistry.Default` loads `Hrot.AI.Behaviors` by name, so every host whose process carries it (the cluster runner, editor, CGF, IG, ExCon) offers orders; a standalone SimHost process would offer none (§9.3). ⚠ `Hrot.Presentation.Tests` had a stale restore (2026-10-03) that left it uncompilable; `dotnet restore` fixed it — a green run before that was a STALE binary |
| **CE-2140** D1 ✅ 2026-10-12 | `OrderAttribute` (name string + `OrderGesture`) and `NoParams` in `Hrot.Core` (`MapDefinitions/Behavior/Orders`, `MapDefinitions/Behavior/NoParams.cs`); `OrderKind` + `MoveOrder` (`PickableGeoPoint Location`, `Speed`, `ArrivalRadius`, `RoadUse`; GroundClick) / `AttackOrder` (`EntityRef Target`; EnemyClick) / `HoldOrder` (empty) in `Hrot.AI.Behaviors/Orders`, each `[BlackboardDtoStruct]` so a variable can be typed with it before B3. Rail: `OrderVocabularyTests` (every `OrderKind` has exactly one `[Order]` DTO, every `[Order]` names a kind; order DTOs are structs) | the attribute takes `nameof(OrderKind.X)`, not the enum: `Hrot.Core` cannot see the AI assembly's enum |
| **CE-2137** C1 ✅ 2026-10-12 (ui) | `FDP/Engine/Fdp.Core/DisTypeMask.cs`: an immutable class; per segment `null` = `*` or sorted, MERGED ranges (`1,2,6,7` → `1-2,6-7`), so equal masks have one text and `Equals` compares it. Missing trailing segments are `*` (unlike `DISEntityType.TryParse`, where they are 0). `Specificity` = 2 bits per segment (Any 0 · Set 1 · Exact 2), Kind most significant, so an int compare is the §1 rule. Also `Overlaps` (some type matches both — the tie test) and `DeepestPinned`. Rail `DisTypeMaskTests` (Fdp.Core.Tests, 5 tests + theory rows) | none. `QueryBuilder.WithDisType` untouched |
| **CE-2138** C2 ✅ 2026-10-12 (ui) | `Hrot.Core/Tkb/EntityClassTable.cs`: `EntityClass(Name, DisplayName, Mask)`, the table (53 classes: kinds, domains, categories as DisNames.json held them, plus the grouping classes `Armor`, `WheeledUtility`, `Helicopter`, `Jet`, `CargoPlane` that were `VisualFamilies`' switches), `CountryTable` (the five codes). `DisNameTable` names exactly the classes that pin one level (`NamesALevel`); `VisualFamilies.Of(dis)` and the new `EntityClassShapeLibrary` (2-D avatar, wired in `MapInteractionPack.BuildRenderLayer`) walk the chain from the most specific class to the first one in their own small map (`FamilyOfClass`, `ProfileOfClass`). `DisNames.json` + `EmbeddedResource` deleted. **Golden:** `EntityTypeCatalogTests.CE2138_*` (25 built-in types: family, folder, icon; 52 names) taken on the pre-C2 code (commit `79a0f8bf8`) and unchanged after; sweeps over the DIS space for the family (`Map3DTests.CE2138_TheClassTable_KeepsEveryFamily_…`, vs the old switch) and the avatar (vs GizmoMap's fixed switch). Table rails: `EntityClassTableTests` (no ties, duplicate refused, every built-in type named, chain order). **CE-2127** fixed in the same commit | ⚠ **the picker path is NOT the whole chain**: it is the chain filtered to the classes that name ONE level (an exact Kind / Domain / Category), with the country between Domain and Category. The whole chain would insert grouping classes (`Armor`, `Helicopter`) as folders and move every built-in type's folder, which §3 of the handoff forbids. ⚠ the **class name ≠ the display name** (`Person` reads "Life Form", `Afv` reads "Armored Fighting Vehicle"): names are identifiers for `<Class><Order>`, display names are what the picker always showed. ⚠ `VisualFamilies.IsSoldier` (rifle on the figure) still reads Kind 3 / Category 1 directly — not a classification surface the table was asked to own. ⚠ GizmoMap keeps its own DIS switch for non-HROT hosts (it cannot see `Hrot.Core`); every HROT host passes `EntityClassShapeLibrary`. 🔴 Found: GizmoMap's `BuildRotaryWing` returned the fixed-wing outline under the fixed-wing name, so no helicopter could ever draw as one; it now has its own outline |
| **CE-2139** C3 ✅ 2026-10-12 (ui) | `Hrot.Core/Tkb/UnitDis.cs`: `Kind = 11`, `UnitArm` (Infantry 1 · Armor 2 · MechanizedInfantry 3 · Artillery 4 · Reconnaissance 5), `UnitEchelon` (the MIL-STD-2525 order: Team 1 · Squad 2 · Section 3 · Platoon 4 · Company 5 · Battalion 6 · Regiment 7 · Brigade 8 · Division 9), `Land(arm, echelon, country, variant)`, `EchelonOf(string)` (throws on an unknown name). `NedTkbBuilder.AsLandUnit(type, arm, country, variant)` reads the echelon from the template's `TkbCompositionDef.Echelon`, so the string stays the ONE source. Built-in units: Tank Platoon `11.1.225.2.4.1`, its auto-spawn variant `…2.4.2`, Infantry Squad `11.1.225.1.2.1`. Classes added: `Unit` ("Units") · `LandUnit` · five arm classes · `InfantrySquad` · `TankPlatoon`. Both composite special cases are gone (`VisualFamilies.Of` = `Of(dis)`, `FamilyOfClass["Unit"]`; `EntityTypeCatalog.CategoryOf` has no branch). Picker folder `Units/United States` → `Units/Land/United States/<arm>` (ExCon's ORBAT still keys on the `Units` prefix; railed). Map layers: a unit stays in `units_ground`, leaves `vehicles`; 2-D avatar: none. **The load rule** lives in `CreateEntityRequestSystem.UnitTakesItsTemplatesDisType`: a composite always spawns with its template's DIS type. Rails: `EntityClassTableTests.CE2139_*` (Hrot.Core.Tests), `NedTkbBuilderVisualTests.CE1017_*` (composite ⇔ unit Kind), `Map3DTests.CE2139_*`, `EntityTypeCatalogTests` (the golden moved on exactly the 3 unit lines + 7 Kind-11 names), `CreateEntityRequestSystemTests.CE2139_*` (SimHost.Tests) | ⚠ **the load rule is NOT in `DisEntityTypeTranslator` / `StagingEntityExtractor`** (the handoff's pointers): translators inject BEFORE the auto-serializer adds `TkbIdentity` (`ScenarioSerializer.cs:458-484`), so the translator cannot tell a composite, and the extractor holds no TKB. `CreateEntityRequestSystem` is the one funnel every creation path passes that holds the TKB, and it already special-cases composites (child spawn). ⚠ a composite whose TKB still carries a PLATFORM DIS type (a user TKB file written before C3) now draws as its DIS says (unknown box) — no such file is checked in. ⚠ arm and echelon codes are HROT's (no SISO aggregate table in the repo) |
| **CE-2133** B1 ✅ 2026-10-12 (backend) | a BTree/HSM with ONE struct Input parses flat; `ParamsDtoTypeId` on BTree/HSM/blueprint assets; details §5a.1 | ⚠ blueprints parse flat only when they NAME the DTO (§5a.1) |
| **CE-2134** B2 ✅ 2026-10-12 (backend) | `[Behavior(name, Params, Categories)]` + `ParamsDtoRegistry` in `Hrot.Core`; 25 declarations moved off the DTOs (placement and classes/sequences/modules in §5b); `[BehaviorContract]` and `BehaviorTestHelper` deleted; readers moved: `BehaviorSchemaDiscovery`, `BehaviorCatalog` (now per host), the blueprint palette (To/From JSON once per DTO type); a declaration OUTRANKS a generated contract (PlatoonHillAttack publishes `PlatoonHillAttackParamsJsonDto`, CE-2128 ②); curated generator BEH002/BEH003; `RootParamsAccess.InputBytes` reads the block's `In`. Rails: `ParamsDtoRegistryTests` ×5, `ABehaviourAdvertisesItsRealParametersTests.CE2134_*` ×2, `CuratedBehaviorGeneratorResolverShapeTests.CE2134_*` ×2, `CE472_IntentAndJsonNodeTests.Palette_ListsASharedDtosJsonRowsOnce` | ⚠ JoinFormation now declares `CgfNodes.JoinFormationParams` (what its identity parse fills; BEH003), and the empty `JoinFormationParamsJsonDto` is deleted. ⚠ The example behaviours (Ambush, InfantryCombat, ConvoyEscort) are declared in `Hrot.Editor` (`[assembly: Behavior]`), so CGF / ExCon no longer offer them. ⚠ ExCon gained a ProjectReference to `Hrot.AI.Behaviors` (catalogue only). ⚠ Found in the build: the editor loads the AI assembly twice (hot reload) — the scan takes the LAST instance of each assembly name. ⚠ Found at the behaviors merge (`CE2142_EveryClassOrderBehaviour_TakesItsOrdersDto` red 3/3 after the hot-reload rails, *"must take MoveOrder; it takes MoveOrder"*): a caller that registers definitions from ONE copy must bind contracts from that copy — `ParamsDtoRegistry.Pinning(assembly)`, passed by `CgfBehaviorSetup.LoadFromAiAssembly` to `BindJsonParamsDtoTypes(registry, declarations)` |
| **CE-2132** A2 ✅ 2026-10-12 | `"ParamsDtoTypeId": "Hrot.Map.Definitions.Behavior.NoParams"` on `BasicInfantrySop`, `BasicSquadSop`, `FiringPosition`, `Flank`; the CE-2130 allow-list loses them (rail `CE2132_ALibraryTreeNoCallerParameterises_NamesNoParams`, params-contract suite). ⭐ **DangerCrossing (after CE-3182):** the asset names `ParamsDtoTypeId = DangerCrossingConfig` (one field per node: `sensor`, `holdAhead`, `hold`, `crossAhead`, `cross`, `walk`; `ParamsDefaultJson` = the six former variables' defaults) and each node binds `Params.<field>`; `DangerAreaNodes.ResolveDangerCrossing` (typed, `[Behavior(DangerCrossing, Params = DangerCrossingParams)]`) takes the twin's flat `{Objective, WalkSpeed, RushSpeed, CrossWithin}` and writes only those fields into the baked block. `ua-danger-crossing` and `TacticsTreesTests` send `{"Objective":[x,y,0]}`; allow-list −1 (rails `CE2132_DangerCrossing_PublishesItsFlatContract_NotItsBlock`, `CE2132_TheDangerCrossingResolver_WritesTheContract_AndKeepsTheBakedTuning`, the H5 tree rail). Goldens: 4 files +26/−114, the bindings at the struct's CLR offsets. ✅ **Live:** `PostureScenarioTests.CE3079_DangerCrossing_…` 2/2 (`ua-danger-crossing` and its blueprint twin, 3 m 50 s); 🔴 red-proved (resolver without the walk lines → its rail red) | ⚠ **not "one Input of one C# DTO"** (AQ90 §2.3h blast radius, `FlankParams { tactics; engage }`): measured, no scenario, test, asset or C# caller sends these four any JSON, so a contract would publish knobs nobody sets — B3a's T31–T34 precedent applies. ⚠ **DangerCrossing cannot convert with what exists**: its callers send the destination twice (`{"sensor":{RouteTo},"walk":{X,Y}}`), a flat `{Objective,…}` needs a resolver writing a config struct into `Params` (exists: PlatoonHillAttack) AND nodes binding a FIELD of `Params` — not built (`HsmAsset.IsExpressionTargetOf` is an exact name match; every emitter looks up `offsetMap[name]`, ~10 copies), though AQ90 §2.3j rules it (*"an ACTION binds a field of any block variable, Params included"*). ⇒ a Track B item (field binding) before DangerCrossing, and so before B3b empties the allow-list. Rejected: DangerCrossing-specific node overloads (duplicates EnsureSensor / MoveTo); a resolver writing plain variables by name (a second write path + a per-asset offset table) |
| **CE-2129** B5 ✅ 2026-10-12 (backend) | `BehaviorIngressSystem`: the previous behaviour's stateful slots are detached on EVERY behaviour change (it ran only when the NEW behaviour declared slots), except when this start pauses that behaviour, and never a key a paused task holds (`DetachStatefulSlots(…, pausing)` → `IsHeldByPausedTask`). Rail `BehaviorIngressStatefulTests.CE2129_ASwitchToABehaviourWithNoSlots_…` (A writes its slot → B with no slots → A reads 0), red-proved: the old gate restored ⇒ red *"B takes no slots, yet A's slot must be detached"*. Feature suites green: ingress-stateful, SOP slot, brain hand-over, hosting, ghost slots, unit memory (97/0) | ⚠ **the salting half was already true — measured, nothing built:** every stateful slot key folds its owner — generated BTree/HSM the asset id (`BTreeBridgeEmitCore.ResolveStatefulSlotKey`, `SharedAiBindings.StatefulSlotKey`), curated hosted sites `AssetIdFromName(host)` (`BTreeHostedSites.cs:89,112`), blueprints the asset id (`InstanceEmitter.cs:797`); a curated stateful action's state is a field of the block (`SharedNodeBinder`), which lives in the root slot keyed by behaviour hash. The unsalted key the row cited (`OccurrenceSlotKey` P2) was deleted by S8; the stale comment at `BehaviorIngressSystem.cs:311` is corrected. ⚠ A re-assign of the SAME behaviour still keeps its slots (`previousBehaviorId != behaviorId`), as before |

### 5a.1 CE-2133 B1 in detail *(2026-10-12, backend lane)*

```mermaid
flowchart TD
  J["JSON params"] --> Q{"which contract?"}
  Q -->|"resolver asset bound"| R["resolver's Params (CE-443, unchanged)"]
  Q -->|"ParamsDtoTypeId = X, one Input of type X"| F["flat: BehaviorParams.OverlayFlat onto that Input"]
  Q -->|"ParamsDtoTypeId = X, no Input"| N["X published · nothing stored · fields in the JSON throw"]
  Q -->|"BTree/HSM: one Input, a struct (not in KnownTypeLayouts)"| F
  Q -->|"otherwise"| K["keyed by variable name, the generated mirror (A2 converts the five multi-Input assets)"]
  X["ParamsDtoTypeId = X and a different Input, or a resolver asset"] -.->|"#error CE-2133 (BTree/HSM) · BP1689 (blueprint)"| E["compile error"]
```

*What the picture shows that prose hid: there is still exactly one place the JSON lands per behaviour, and naming a DTO
never creates a second one; a name that cannot land is a compile error, and a DTO that is not stored refuses fields at run
time instead of dropping them.*

| piece | where |
|---|---|
| `ParamsDtoTypeId` (FQN string, written only when set) on `BehaviorTreeAssetDto`, `HsmAssetDto`, `BlueprintAsset` → `IrAsset`; the two editor models and mappers carry it | `Hrot.AiEditor.Persistence`, `Hrot.BTree.Editor`, `Hrot.Hsm.Editor`, `Hrot.Blueprints.Compiler` |
| flat-target rule `BTreeEmitCore.FlatParamsVariable`; `ParamsDtoTypeIdError`. A host binds a flat child with a variable of the child's DTO (what `TryGetHostedInputType` answers); ⛔ `InputsStructTypeId` stays the GENERATED mirror — it tells `GeneratedTypeCatalog` which struct an asset generates, and answering the DTO there made a host its own child's generator (a sizing cycle, caught by `HsmJsonGeneratorTests.S8c_*`) | `BTreeEmitCore.cs` |
| a flat behaviour's block types `In` as the DTO itself (`{Asset}_Block.In : ThreatCountParams`, same bytes as the one-field mirror), so CE-425's "block.In is the published contract" holds by construction (`AGeneratedBehaviourAdvertisesItsManifestTests`) | `BTreeEmitCore.EmitBlockStructs` |
| emitted parse: `BehaviorParams.OverlayFlat` (a sent key wins, an absent key keeps the baked default, unknown keys ignored, case-insensitive, malformed JSON throws); `BehaviorParams.RequireNoStoredFields` for a named DTO stored nowhere | `BehaviorParams.cs`, `BTreeBridgeEmitCore.cs` (BTree and HSM share it), `InstanceEmitter.cs` / `CSharpEmitter.cs` (blueprint) |
| `RootParamsAccess.InputBytes`: an EMPTY manifest means 0 Input bytes even when a contract type is published (the AQ90 §2.3m B trap, for a named DTO stored nowhere) | `RootParamsAccess.cs` |
| the two saved Sentry params strings rewritten flat | `scenarios/demos/navigation-and-terrain/ua-danger-crossing{,-bp}/scenario.json` |

⚠ **Deviation — blueprints opt in by naming.** A blueprint with one struct Parameter does NOT turn flat by itself: the
blueprint compiler sees only type ids and cannot tell a struct from an enum, and an enum Parameter must stay keyed. It
parses flat when `ParamsDtoTypeId` names its one Parameter's type. (No shipped blueprint behaviour has a single struct
Parameter; AQ90 §2.3m.) BTree / HSM variables are offered only as primitives or DTO structs, so the struct test there is
"not a known scalar/vector".
⚠ **Not closed here:** a curated resolver on a generated asset (`PlatoonHillAttack`, `HullDownAttackRun`) still publishes the
asset's Input type, not the resolver's source DTO; that is CE-2128 (A1) / B2's `[Behavior(Params=…)]`. A named DTO on an asset
with NO variables at all has no `ParseParams`, so fields sent to it are not refused (B3's reserved `Params` closes this).

## 5b. CE-2134 B2 — the contract on the behaviour *(2026-10-12, backend lane; BUILT — as-built row in §5a)*

**INVENTORY** *(graph CLI index + grep + one read-only sweep; file:line in the task row)*: 25 `[BehaviorContract]` DTOs, all in
`Hrot.Core`; 4 readers — `BehaviorSchemaDiscovery` (UI registry, scenario remapper, `RegisterJsonParamsDtoType`;
Hrot.Core-only scan), `BehaviorCatalog` (per-category picker lists; Hrot.Core-only scan; 3 callers incl. ExCon),
`ReflectionIntentContractProvider` (blueprint Send Intent / To / From JSON palette; AppDomain scan by attribute NAME),
`BehaviorTestHelper` (no callers). Where each behaviour is implemented: 18 curated topologies in `Hrot.AI.Behaviors`
(`[BTreeDefinition(Curated)]` / one `[HsmDefinition(Curated)]`), 15 of them with a TYPED resolver whose `TAuthored` IS the
DTO; `PlatoonHillAttack` = a JSON asset + a raw resolver; `DefendArea` / `HullDownAttack` = intent ids handled by mappers;
`ConvoyEscort` / `InfantryCombat` / `Ambush` = FDP examples the EDITOR registers (`EditorSubsystem.cs:1246`), nothing on CGF.
`Hrot.AI.Behaviors` → `Hrot.Core` (one way); standalone ExCon reaches neither the AI assembly nor CGF.

```mermaid
classDiagram
  direction LR
  class BehaviorAttribute { <<NEW Hrot.Core>> +Name string · +Params Type · +Categories BehaviorCategory }
  class ParamsDtoRegistry { <<NEW Hrot.Core>> +Default · +Pinning(assembly) · +Scan(assemblies) · +Behaviors · +Dtos · +TryGetBehavior(name) · +NamesWithCategory(cat) }
  class BehaviorDeclaration { +Name · +ParamsType · +Categories · +DeclaredOn }
  class ParamsDtoInfo { +Type · +OrderName or null · +BehaviorNames }
  class OrderAttribute { <<existing CE-2140>> +Name · +Gesture }
  class BehaviorSchemaDiscovery { <<existing Presentation>> AutoRegister · BindJsonParamsDtoTypes }
  class BehaviorCatalog { <<existing Hrot.Core>> GetValidBehaviors(tkbType) }
  class ReflectionIntentContractProvider { <<existing Blueprints.Editor>> Send Intent per behaviour · To/From JSON per DTO }
  class BehaviorRegistry { <<existing Fdp.Toolkits>> RegisterJsonParamsDtoType: a DECLARATION outranks a generated contract }
  class CuratedBehaviorGenerator { <<existing analyzer>> BEH002 Params != typed resolver TAuthored · BEH003 Params != identity-parsed ParamsType }
  class BehaviorContractAttribute { <<DELETED>> }
  ParamsDtoRegistry *-- BehaviorDeclaration
  ParamsDtoRegistry *-- ParamsDtoInfo
  ParamsDtoRegistry ..> BehaviorAttribute : scans
  ParamsDtoRegistry ..> OrderAttribute : order name
  BehaviorSchemaDiscovery ..> ParamsDtoRegistry
  BehaviorCatalog ..> ParamsDtoRegistry
  ReflectionIntentContractProvider ..> ParamsDtoRegistry
  BehaviorSchemaDiscovery ..> BehaviorRegistry : binds Params
  CuratedBehaviorGenerator ..> BehaviorAttribute : validates (compile time)
```

*What the picture shows that prose hid: the four readers stop owning a scan each — one registry is the only reflection over
the attribute, and the generator only CHECKS it; and the DTO no longer points anywhere, so one DTO can serve many behaviours.*

```mermaid
sequenceDiagram
  participant H as host start (CGF / editor / ExCon / blueprint editor)
  participant L as CgfBehaviorSetup.LoadFromAiAssembly
  participant BR as BehaviorRegistry
  participant PR as ParamsDtoRegistry.Default
  participant D as BehaviorSchemaDiscovery
  H->>L: load
  L->>BR: generated + curated registrars (topologies, resolvers, generated contracts)
  L->>D: BindJsonParamsDtoTypes(BR)
  D->>PR: Behaviors (first use: scan loaded assemblies + try-load Hrot.AI.Behaviors)
  D->>BR: RegisterJsonParamsDtoType(name, Params) — overrides a generated contract
  H->>PR: catalogue / palette / UI form read the same declarations
```

```mermaid
graph TD
  CORE["Hrot.Core: BehaviorAttribute · ParamsDtoRegistry · BehaviorCatalog"]
  AIB["Hrot.AI.Behaviors: [Behavior] on 18 curated topology methods, the PlatoonHillAttack resolver, the 2 intent mappers"]
  ED["Hrot.Editor: [assembly: Behavior] for the 3 example behaviours it registers"]
  CGF["Hrot.CGF CgfBehaviorSetup — binds at load (every CGF node, every test using the production loader)"]
  PRES["Hrot.Presentation: BehaviorSchemaDiscovery · ScenarioMissionService"]
  EXC["Hrot.ExCon MissionEditorService — gains a ProjectReference to Hrot.AI.Behaviors (catalogue only)"]
  BPE["Hrot.Blueprints.Editor palette — via AiShared → Hrot.Core (already transitive)"]
  GEN["Fdp.Toolkits.Analyzers CuratedBehaviorGenerator — compile-time BEH002/BEH003"]
  AIB --> CORE
  ED --> CORE
  CGF --> PRES --> CORE
  EXC --> CORE
  EXC -.->|"new"| AIB
  BPE --> CORE
  GEN -.->|"reads attributes by name"| AIB
```

*What the module picture shows: the registry sees a declaration only if its assembly is LOADED — `Hrot.Core` cannot reference
the AI assembly (it would be a cycle), so the registry tries to load it by name, and standalone ExCon must ship it (the new
reference). The editor's example behaviours are declared in the editor, so CGF and ExCon stop listing behaviours they cannot run.*

| where `[Behavior]` goes | behaviours |
|---|---|
| the curated topology method (`[BTreeDefinition(Curated)]` / `[HsmDefinition(Curated)]`) | AdvanceTo, BoundingOverwatch, BreakContact, CombatPosture, DoorLocksmith, FireAtPoint, FireAtTarget, FollowRoute, HoldStance, Idle, JoinFormation, MoveToLocation, ReactToContact, SquadHold, SquadMarch, SuppressAndManeuver, TrackTarget, WanderMilitary, WindowDuel |
| the curated resolver method (the asset owns the topology) | PlatoonHillAttack (`PlatoonHillAttackParamsJsonDto`) |
| the tactical-intent mapper class (an intent id is fulfilled by its mapper) | DefendArea (`DefendAreaMapper`), HullDownAttack (`HullDownAttackMapper`) |
| `[assembly: Behavior]` in `Hrot.Editor`, beside the registration of the FDP examples | ConvoyEscort, InfantryCombat, Ambush |

| decision | why · rejected |
|---|---|
| a declaration OUTRANKS a generated contract in `BehaviorRegistry` | R-132 (curated outranks generated); it is what fixes CE-2128 ② for PlatoonHillAttack (its generated contract is the Input struct, its resolver parses the JSON DTO). ⛔ rejected: B1's `ParamsDtoTypeId` on the asset for this — a NAMED DTO there must be the Input's type (B1 rule), and the resolver is the code that knows what it parses |
| BEH002 / BEH003 are compile ERRORS in the curated generator | CE-2128 "cannot recur": a typed resolver states `TAuthored`, and a resolver-less topology parses its `ParamsType` by identity; both are visible at compile time. ⚠ a RAW resolver (FollowRoute, PlatoonHillAttack) deserializes inside its body and stays unverifiable. ⛔ rejected: a runtime-only check (it would fire on every host, after the build) |
| JoinFormation declares `CgfNodes.JoinFormationParams` | it is what the identity parse fills (BEH003); the empty `JoinFormationParamsJsonDto` was an anchor only and is deleted |
| P3 (stored ⇒ unmanaged struct) is enforced at generate time | BEH003 makes a resolver-less curated behaviour's Params its `ParamsType` (a struct by construction); B1 makes a generated asset's stored params its Input (a struct). ⇒ no runtime P3 check is needed |
| the registry refuses two declarations of one name, and a declaration with no `Params` | the load check: one producer per behaviour (R-132), P1 (a behaviour that takes nothing names `NoParams`) |

## 5c. CE-2135 B3 — no Input / State roles *(design 2026-10-12, backend lane; build-state: B3a BUILT, B3b BUILT `2026-10-13` (CE-2135 P4, CE-3193 — `Role` AND `Scope` deleted, see §13.10 ⑦) — the split APPROVED, R-3000)*

> 🔒 **User, 2026-10-12** (with the behaviors lane's steering): *"So approved, B3a now; A2 (CE-2132) converts straight to the B3a form after it lands"* ⇒ the order is **B3a (backend) → A2 / CE-2132 (behaviors, converts once, to the final form) → B3b (backend)**.

**INVENTORY** *(two read-only sweeps, 2026-10-12; graph CLI index + grep)*:
- **Code:** ~200 production lines read Role/Scope or the `In`/`St` split: persistence (10), BTree/HSM emitters + generators (~43),
  blueprint compiler `Parameter`/`Variable` (~45 lines / 20 files), runtime (5 + 4 structural), editors (~60: the AiShared
  variables panel's Role column and its "Inputs" / "Working State" sections, the BTree / HSM models, the blueprint MyBlueprint
  "Inputs" section), validators (~9). 43 test files (234 hits). ⭐ **No runtime code reads `Role`** — only the block layout.
- **Assets** (52 behaviours): class A no Input 20 · **B one struct Input 11** (shipped: Sentry, TakeCover, FallBack,
  HullDownAttackRun, PlatoonHillAttack) · C one scalar Input 4 (tests + HsmVariableShowcase) · **D several Inputs 17**
  (shipped BTree: BasicInfantrySop, BasicSquadSop, DangerCrossing, FiringPosition, Flank = A2 CE-2132, behaviors lane;
  shipped blueprints with Parameters: PlatoonHillAttackBp, Demo_MissionPlan, Demo_TaskChain, DangerCrossingBp). Keyed (nested)
  JSON in data: `ua-danger-crossing`, `hsm-channel-e2e` (×2), `mission-demo-bp`, `T20` test.
- ⛔ **SUPERSEDED `2026-10-13` (CE-3193, §13.10 ⑦): `Scope` went too** — no variable carries `Role` or `Scope`; working state is DERIVED (a binding names the variable as its `WorkingStateTargetField`); `WorkingStateScope` survives only as the slot-key formula. *Was:* ⭐ **`Scope` is NOT the same question:** `Node`-scoped working state (an action's private memory, auto-managed) is separate
  storage keyed by node; it survives B3. Only `Role` goes.

```mermaid
classDiagram
  direction LR
  class Block_today { <<Asset_Block before B3>> In @0 = the Role=Input variables, or the flat DTO (B1) · St = Role=State + Scope=Behavior }
  class Block_B3 { <<Asset_Block after B3>> In @0 = Params, the NAMED DTO (ParamsDtoTypeId), absent with a resolver · St = EVERY authored variable }
  class Asset_B3 { <<asset JSON after B3>> ParamsDtoTypeId · ParamsDefaultJson NEW · Variables without Role }
  class NodeMemory { <<node-keyed slot>> an action's private memory, its own slot (no Scope field since CE-3193) }
  Asset_B3 ..> Block_B3 : generator
  Block_today ..> Block_B3 : same layout shape, In now always the named DTO
```

*What the picture shows that prose hid: the runtime layout does NOT change shape — `In` at 0, `St` after — so the runtime,
`RootParamsAccess` and the hosted-child copy stay as they are; only what the AUTHOR declares changes (a named DTO instead of
Input variables), which is why the cost is in the editors, the generators and the assets, not the engine.*

| claim the lean rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| the runtime reads only the block shape, never `Role` | ✅ sweep: `StatefulSlotInfo.Role` written, never read; `InputBytes` reads `In` (`RootParamsAccess.cs:319`) | ✅ AQ76 §12.3b: *"Role=Input becomes optional"* |
| a named DTO already lands in `In` flat | ✅ B1 (`BTreeEmitCore.cs:246`, `OverlayFlat`) | ✅ AQ90 §2.3j: *"the JSON lands in the reserved variable Params"* |
| a class-B asset's default lives on its Input variable (`DefaultValueJson`, e.g. Sentry `WithinMetres 90`) | ✅ `Sentry.btree.json:110` | ⛔ AQ90 is silent on where a named DTO's default lives ⇒ lean below |
| several shipped multi-Input assets are A2's (behaviors lane) | ✅ tracker CE-2132 | ✅ design §6 (A2 depends on B1 only) |
| removing `Role` outright breaks every class C/D asset not yet converted | ✅ their JSON is keyed by variable (sweep §3) | ⛔ the §6 graph shows B3 depending on B1 only — **it misses this dependency** |

**The decision (lean ⭐ B3a now, B3b later):**

| | what | when |
|---|---|---|
| ⭐ **B3a** | an asset that names its params DTO has NO Input variable: `In` = the DTO, called `Params`, its default `ParamsDefaultJson` on the asset (⭐ since R-3001/CE-3194: the asset's per-field OVERRIDES over the DTO's initialisers, §13.10a); every authored variable is what `State`+`Behavior` is today (`St`). Convert the 11 class-B assets (5 shipped, 6 tests) to it. Editor: one "Variables" section + a read-only "Params" row; new variables are plain (no Role column). A host binds a child with an ordinary variable (`St` offsets measured on the struct, like the blueprint emitter). The legacy Input path stays ONLY for unconverted assets, listed by the CE-2130 allow-list | now (backend) |
| **B3b** | delete `Role` (`BlackboardVariableRole`, the panel's legacy path, the mirror emission); blueprint behaviours' Parameters → a named DTO; resolver assets' Parameters → the DTO (supersedes §P.7) | when A2 (CE-2132) + the test / blueprint conversions empty the allow-list; blueprint Parameters ideally after B4 (an editor-made DTO) so no C# is needed |

⚠ **Refined while building B3a (measured 2026-10-12, before any code relied on the table above):** a "plain" variable is a
PACKED one (today's `Input` storage), not an `St` one. Action bindings bake each variable's OFFSET into their keys at generate
time (`HsmActionKey.CompoundKeyName(fqn, offset)`, both emitters) and resolve it from the packed fields only
(`BTreeBridgeEmitCore.cs:497`); `St` is CLR-laid-out (its types may be unsizable at generate time, e.g. fixed buffers), so an `St`
variable cannot be an action's params. ⇒ in B3a: the reserved `Params` is the FIRST packed variable (offset 0); the asset's other
packed variables are plain variables (bindable, baked, never JSON); `St` stays the working-state half. The persisted value
`Role = Input` therefore means "a plain (packed) variable" in an asset that names a DTO, and "the generated JSON mirror" only in a
legacy asset; B3b removes the name. The `Block_B3` box above reads: `In` = `Params` + the plain variables.

**B3b prep as built** *(2026-10-12, behaviors overnight)*: the 15 allow-listed assets that store nothing name `NoParams` —
`BTreeRenderShowcase`, `CombatShowcase`, `SampleScout`, `SampleGuard`, `HsmShowcase`, `HsmTwoChannelRegionsDemo`, `HsmOrthogonalRegions`
(its one variable is `State`), `T01`–`T08` (measured: no caller sends any of them params). ⚠ In a BTree the key sits where the serializer
writes it (before `Pills`) — `MigrationEquivalenceTests` pins the editor's byte-stable save; `HsmShowcase`'s frozen V1 snapshot carries it
too. Allow-list 33 → 18: the blueprints with Parameters, the two resolver assets (`HsmResolverDemo`, `T40`), and the multi-variable
fixtures (`T09`, `T10`, `T20`, `T35`, `T39`, `BTreeCuratedBindingDemo`) — B3b proper.

**B3b re-measured** *(2026-10-13, behaviors; codebase-memory `search_graph` / `search_code` after a fresh index, grep corroboration;
`check_index_coverage` is not reachable through the CLI, so the counts are best-effort)*:
- ⭐ **Only 4 of the 9 allow-listed blueprints declare Parameters**: `DangerCrossingBp` (4), `Demo_MissionPlan` (3), `Demo_TaskChain` (2),
  `PlatoonHillAttackBp` (6), counted from each `.bp.json` `Declarations` by `Kind` (AQ90's "four Parameter-declaring blueprints"). The other
  five, `BlueprintBehaviourDemo`, `Demo_Advance`, `Demo_Engage`, `Demo_Retreat` and `Demo_TakeCover`, declare none: they fail the rail only
  because the emitter's empty `*_Bp.Params` mirror is their DTO. ⇒ they can name `NoParams` like the 15 in the prep, with no editor.
  The blueprint compiler already reads `ParamsDtoTypeId` (`BlueprintAsset.cs`, `Stage2_Validate.cs`, `CSharpEmitter.cs`); no `.bp.json` sets it yet.
- `OperatorControl` is a curated C# BTree (`[BTreeDefinition(… ParamsType = typeof(OperatorControlBlackboard))]`,
  `OperatorControlBehavior.cs:116`): a C# change, no editor.
- ⇒ **only the 4 Parameter-declaring blueprints need B4b's params-asset editor** (or hand-written C# DTOs). The other 14 entries need neither.
- **The `Role` enum**: `BlackboardVariableRole` (in-degree 106) is named in 23 production files (persistence + emitters 10, the AiShared
  editor 11, the BTree / HSM models 2) and 33 test files.
- ⭐ **The runtime twin is write-only**: `StatefulSlotInfo.Role` (`BehaviorRegistry.cs:91`) is written by every generated registrar and by
  `HostedSubtree.cs:369`, and read by nothing (the inspector's `StatefulWorkingStateProjection` reads neither `Role` nor `Scope`).
  `Fdp.Toolkit.Blueprints.Partitioning.StatefulSlotRole` exists only to spell that byte. ⇒ B3b deletes both with `BlackboardVariableRole`,
  which this section's B3b row did not list.
- **Blueprint Parameters blast radius**: `ParameterDecl` is named in 24 production / 72 total files, `GetParameterNode` in 8 / 13,
  `GetAllParametersNode` in 7 / 10 (grep: 21 / 70, 7 / 13, 7 / 10). ⚠ This section does not say whether "Parameters → a named DTO"
  removes `ParameterDecl` and the two Get nodes, or keeps them as the graph's view of the DTO's fields. That is decided before B3b-2 is
  built. Lean: keep them as a view, which leaves the graphs untouched. ⛔ SUPERSEDED — F8 / R-2004: `ParameterDecl` authoring and Get Parameter retired (§13.10 ⑤, CE-1061 U2).

**B3a as built** *(2026-10-12)*: `ParamsDefaultJson` on the BTree / HSM asset; `BTreeEmitCore.WithParamsVariable` /
`HsmBridgeEmitCore.WithParamsVariable` inject `Params` at every generator entry (idempotent); `ParamsTarget` = `Params` (named)
or B1's single struct Input (legacy); `NoParams` stores nothing (no injection, `RequireNoStoredFields`, `InputBytes` 0, nothing
for a host to seed); `RootParamsAccess.InputBytes` = the DTO's size when the first packed variable is it. Editor: the mappers
show `Params` as a read-only entry (`ReservedParamsVariable`, `BlackboardVariableEntry.IsReservedParams`) and save it back as the
two asset fields; the panel has no Role column; the first section is "Variables". Converted: Sentry, TakeCover, FallBack,
HullDownAttackRun, PlatoonHillAttack → `Params`; the test assets T11, T31–T34, HsmStatefulBindingDemo → `NoParams` (their one
variable is a composed action's params or an aliasing fixture that no caller sets by JSON, so it stays a plain variable).

Rejected (one line each): **remove `Role` in one step now** — breaks the 17 class-D and 4 class-C assets and 5 keyed scenario strings
the behaviors lane is converting (A2) · **give the named DTO its default from C# initialisers** — `default(T)` ignores them
(measured for R-237) and B4's editor-made DTOs would need a second mechanism · **put `Params` in `St`** — moves every class-B
asset's bytes and the hosted-child copy for nothing.

Design docs checked: AQ90 §2.3i/§2.3j — *applies* (the target: one kind, reserved `Params`); AQ76 §12.3b — *applies* (Role
optional, block from the DTO); Parameter Model §P.2/§P.7 — *applies*, §P.7 is superseded only in B3b; §5.1 "sections are the
classification" — *applies*: one Variables section is that rule with one section.

## 5d. CE-3182 — a binding targets a FIELD of a block variable *(2026-10-12, backend lane; build-state: BUILT — as-built at the end of this section)*

> 🔒 *User, 2026-10-12: "A binding's target may be Variable.Field (at least Params.<field>), with the offset = the variable's offset
> + the field's offset from the build-time layout. Fold the ~10 duplicated offsetMap builds … into one target resolver. Make the
> editor's binding picker, IsExpressionTargetOf and rename understand the path."* Basis: AQ90 §2.3j, *"an ACTION binds a field of
> any block variable, `Params` included"*. Why now: A2 found DangerCrossing can take its flat contract only through a resolver that
> fills a config struct in its block, with nodes bound to `<var>.sensor`, `<var>.walk`; until then it stays on the CE-2130 list and
> B3b cannot empty it.

**INVENTORY** *(`search_graph` + grep + one read-only sweep, 2026-10-12)* — every place that turns a binding's
`ExpressionTargetField` into bytes or answers "does it target X":

| where | what | count |
|---|---|---|
| `BTreeBridgeEmitCore` | `offsetMap` name → `PackedField`: plain / condition / stateful / blueprint action / blueprint condition thunks, ParseParams, deactivators (`:483,541,634,1031,1115,1568,2019`) | 7 |
| `HsmBridgeEmitCore.EmitStateParamBindings:341` · `SharedAiBindings.Collect:164` | the same map, HSM | 2 |
| `BTreeEmitCore.BuildVariableOffsets:507` · `HsmEmitCore.HsmParamOffsets:1063` (→ `EffectiveActionName`, `SharedAiBindings.NameFor`) | name → offset, for the blob key | 2 |
| `BTreeMethodCompatibilityValidator:179-210,235-244,284` · `BTreeDeactivatorScanner:177` | exists + type check (BTREE0002); HSM has none (`SharedAiBindings:183` skips silently) | 2 |
| `ActionBindingCompatibility.CompatibleVariables` (`ActionBindingSources.cs:151`) | THE picker filter, BTree + HSM, `v.FieldType == parameterType` | 1 |
| `HsmAsset.IsExpressionTargetOf:414` + ~10 `==` sites (`BehaviorTreeAsset.CountNodesReferencingVariable:447`, `BTreeCommandSink:344`, `AutoManagedVariables:94`, `NodePropertiesDetailsView:260`, the two reference contributors, …) | "does this binding target variable X" | ~11 |
| `HsmAsset.RetargetBindings:343` (ETF only) · `BehaviorTreeAsset.RenameVariable:428` (**touches no binding**) · `VariablesPanelControl.CommitRename:744` (**no name validation**) | rename | 3 |

```mermaid
classDiagram
  class BindingPath {
    <<NEW, Hrot.AiEditor.Persistence, static>>
    +Root(path) string
    +Field(path) string
    +Targets(path, variable) bool
    +Retarget(path, from, to) string
    +Compose(variable, field) string
  }
  class FieldLayout {
    <<NEW struct>> Offset · Size · TypeId
  }
  class FieldLayoutResolver {
    <<NEW delegate>> (structTypeId, field) → FieldLayout?
  }
  class BindingTargets {
    <<NEW, Persistence/Emit>>
    +For(packed, fields) BindingTargets
    +TryResolve(path, out PackedField) bool
    +Offsets(boundPaths) IReadOnlyDictionary
    +Variables
  }
  class PackedField {
    <<existing, BTreeBlackboardPackHelper>> Name · TypeId · ByteOffset · ByteSize
  }
  class StructSizeResolver {
    <<existing, Generators>> +FieldResolver(compilation) NEW
  }
  class RoslynStructLayout {
    <<existing>> +FieldOffset(type, field, out fieldType)
  }
  class Emitters {
    <<existing>> BTreeBridgeEmitCore · BTreeEmitCore · HsmBridgeEmitCore · HsmEmitCore · SharedAiBindings
  }
  class ActionBindingCompatibility {
    <<existing, AiShared>> +CompatibleVariables(type, vars) adds Var.Field paths
  }
  class EditorModels {
    <<existing>> HsmAsset.IsExpressionTargetOf · RetargetBindings · BehaviorTreeAsset.RenameVariable · CountNodesReferencingVariable
  }
  BindingTargets o-- PackedField : one per packed variable
  BindingTargets ..> FieldLayoutResolver : walks the path
  BindingTargets ..> BindingPath : splits
  BindingTargets --> PackedField : resolves a path to (named by the path, leaf type)
  FieldLayoutResolver ..> FieldLayout
  StructSizeResolver ..> RoslynStructLayout : FieldOffset
  StructSizeResolver ..> FieldLayoutResolver : supplies
  Emitters ..> BindingTargets : one per asset, replaces 11 maps
  ActionBindingCompatibility ..> BindingPath : Compose
  EditorModels ..> BindingPath : Targets · Retarget
```

*What the picture shows that prose hid: the ONLY new layout knowledge is `FieldLayoutResolver`, and its one producer is the
Roslyn layout that already sizes struct variables (`RoslynStructLayout`, pinned to the CLR by the CE-2027 rails). Every emitter
and the validator read targets through ONE `BindingTargets`, and the editor never needs an offset: it reasons about names
(`BindingPath`) and CLR types (reflection), so nothing on the editor side can disagree with the bytes.*

```mermaid
sequenceDiagram
  participant G as BTreeJsonGenerator / HsmJsonGenerator
  participant S as StructSizeResolver
  participant E as emit core (bridge / topology)
  participant T as BindingTargets
  participant R as runtime thunk
  G->>S: SizeResolver(compilation), FieldResolver(compilation)
  G->>E: EmitBridge(dto, sizes, …, fields)
  E->>T: For(Pack(variables), fields)
  E->>T: TryResolve("Cfg.walk")
  T->>T: root "Cfg" → PackedField(offset 16, CrossingConfig)
  T->>S: fields("CrossingConfig", "walk")
  S-->>T: FieldLayout(offset 8, size 12, WalkParams)
  T-->>E: BindingTarget(offset 24, WalkParams)
  E->>E: key = CompoundKeyName(fqn, 24) — blob AND thunk
  Note over R: unchanged: projects TParams at block + 24
```

*What it shows: the key `fqn@24` is computed once, by the same call, for the blob and the thunk — so a field binding cannot
drift between them, exactly as a variable binding cannot today. The runtime is untouched.*

```mermaid
graph TD
  GEN["Hrot.AiEditor.Generators (Roslyn): StructSizeResolver.FieldResolver"] --> PER["Hrot.AiEditor.Persistence (netstandard2.0): BindingPath · BindingTargets · emit cores · validator"]
  PER --> OUT["generated registrar in Hrot.AI.Behaviors (baked keys)"]
  ED["Hrot.Editor.AiShared · BTree.Editor · Hsm.Editor: picker, rename, references"] --> BP["BindingPath (names only)"]
  BP --> PER
  RT["Fdp.Toolkits runtime"] -.->|"unchanged: reads baked keys"| OUT
```

*What it shows: the runtime has no edge to anything new — a field binding is a baked offset like any other. ⚠ A path into a type
Roslyn cannot see (a sibling's GENERATED Inputs struct — ⛔ retired with B3b, a behaviour's contract is its named DTO — a blueprint's generated `Params`) has no field layout and fails CLOSED with
a diagnostic, never a guessed offset.*

| decision | ⭐ chosen | rejected (one line each) |
|---|---|---|
| **D1 syntax** | dotted `Var.Field[.Sub…]`; a variable name is an identifier (`BlackboardNameValidator`), so the first `.` ends the root | a separate `TargetFieldPath` property — two fields to keep in step in every DTO, mapper and migrator |
| **D2 which variables** | any PACKED block variable of a struct type, `Params` included; nested fields to any depth | `Params` only — the user's "at least"; one resolver costs the same for every root |
| **D3 type rule** | the leaf field's type == the method's params type (as a variable's is today) | an assignable/convertible match — the thunk reinterprets bytes; only identity is safe |
| **D4 offset** | root `ByteOffset` + `RoslynStructLayout.FieldOffset` per segment, at build time | `Marshal.OffsetOf` at registration — the blob key is a compile-time string; a runtime offset cannot be baked into it |
| **D5 the fold** | `BindingTargets` built ONCE per asset in each entry point; the private helpers take it instead of `packedFields` | a shared static `BuildOffsetMap` helper — still 11 maps, and no place to hang the path walk |
| **D6 editor** | `CompatibleVariables` adds `Var.Field` candidates by reflection (public instance fields, `FieldType == parameterType`); every "targets X" test goes through `BindingPath.Targets` (root equality); rename rewrites the root of `ExpressionTargetField` AND `WorkingStateTargetField` in BOTH editors and is validated as an identifier | leave BTree rename as is — it already dangles plain bindings (`BehaviorTreeAsset.cs:428`); a path would only add to it |
| **D7 fail closed** | an unresolvable path (no such root, no field, no layout) emits NO key: BTREE0002 on BTree, a new generator warning on HSM (it skipped silently) | guess `offset = root` — binds the wrong bytes with no error |

**Not in scope:** the blueprint tier (no AI binding picker there); the stateful WORKING-STATE target (`WorkingStateTargetField` stays a
variable name); variable DELETE leaving bindings in place (pre-existing, unchanged). **Rails:** a generator rail binding
`Cfg.walk` (key = root + field offset, blob and registrar agree, the CLR's `Marshal.OffsetOf` the oracle); a fail-closed rail
(unknown field ⇒ diagnostic, no key); `BindingTargets` unit rails; editor rails: picker lists `Params.<field>`, rename rewrites a path
root (BTree and HSM), `IsExpressionTargetOf` matches by root. **Goldens:** must not move (no shipped asset binds a path yet).

**As built (2026-10-12).** ⚠ One deviation from the class diagram's first draft, now drawn: `TryResolve` returns the existing
`PackedField` (named by the path, typed by the leaf) rather than a new `BindingTarget` struct — so every emitter helper swapped
`offsetMap.TryGetValue(etf, out var field)` for `targets.TryResolve(etf, out var field)` and kept the rest of its body. The two
name → offset builders (`BTreeEmitCore.BuildVariableOffsets`, `HsmEmitCore.HsmParamOffsets`) now return
`BindingTargets.Offsets(boundPaths)`: every variable plus each path a binding names, so the blob-key sites downstream resolve a path
with no change. `fields` is an optional trailing parameter on the full entry overloads (`BTreeEmitCore.EmitTopologyCore`,
`BTreeBridgeEmitCore.EmitBridge`, `HsmEmitCore.EmitTopologyCore`, `HsmBridgeEmitCore.EmitBridge`, `SharedAiBindings.Collect` /
`UnbindableBindings`); the generators pass `GeneratedTypeCatalog.FieldResolver(compilation)` (over
`StructSizeResolver.ResolveFieldOf`, which stays project-free for its link into the blueprint generators). The BTree validator
(`BTreeMethodCompatibilityValidator.ResolveTarget`, used by BTREE0002's two checks and `BTreeDeactivatorScanner`) type-checks the LEAF
field. HSM: an unresolvable FIELD path is HSM0003 (a plain variable name that is not packed keeps its old silent skip — shipped
assets rely on it). Editor: the picker (`ActionBindingCompatibility.CompatibleVariables`, depth ≤ 3), `HsmAsset.IsExpressionTargetOf`,
both `RenameVariable`s (ETF + WSTF), `BehaviorTreeAsset.CountNodesReferencingVariable`, node-delete auto-variable cleanup
(`BTreeCommandSink`, `AutoManagedVariables.RemoveIfAutoManaged`), both reference contributors and the details view's default editor
go by `BindingPath`; `VariablesPanelControl.CommitRename` now validates the new name (`BlackboardNameValidator`, plus a duplicate check).
Rails: `BindingTargetsTests` ×4, `SharedAiBindingCompilesTests.CE3182_*` ×4 (BTree and HSM, oracle `Marshal.OffsetOf` on the compiled
probe; fail-closed on both hosts), `ActionBindingTests.CE3182_*`, `BlackboardRenameTests.CE3182_*`,
`ExpressionTargetFieldCountTests.CE3182_*`.

## 6. ⭐ THE TASK LIST — the build plan

Tracker ids are from the behaviors block. ⛔ Each task: extend the UML here first if it deviates, red-prove its rails, fold the
as-built back into this document. "Lane" is a lean; any session may take a task whose dependencies are met.

```mermaid
graph TD
  R0[CE-2130 R0 rules + conformance rail]
  A1[CE-2131 A1 NoParams + CE-2128]
  A2[CE-2132 A2 multi-Input assets → one DTO]
  FB[field binding: a binding names Variable.Field — Track B, id from the backend block]
  A2b[CE-2132 rest: DangerCrossing resolver + Params.field bindings]
  B1[CE-2133 B1 flat parse + asset names its DTO]
  B2[CE-2134 B2 contract on the behaviour + ParamsDtoRegistry]
  B3[CE-2135 B3 no roles, reserved Params]
  B4[CE-2136 B4 params DTO asset + editor]
  B5[CE-2129 B5 stateful slots]
  C1[CE-2137 C1 DisTypeMask]
  C2[CE-2138 C2 class table + DIS names hard-coded + CE-2127]
  C3[CE-2139 C3 unit DIS Kind 11]
  D1[CE-2140 D1 order DTOs + Order attribute]
  D2[CE-2141 D2 unit order behaviours]
  D3[CE-2142 D3 receiver resolves by class chain]
  D4[CE-2143 D4 generic menu / RTS / HTTP]
  E1[CE-2144 E1 Health in the cross-role set]
  R0 --> A1
  B2 --> A1
  R0 --> B1
  R0 --> C1
  R0 --> D1
  B1 --> A2
  B3 --> A2
  A2 --> A2b
  FB --> A2b
  A2b --> B3b[B3b delete Role]
  B1 --> B2
  B1 --> B3
  B2 --> B4
  B2 --> D4
  C1 --> C2
  C2 --> C3
  C2 --> D3
  C3 --> D3
  D1 --> D2
  D1 --> D3
  D3 --> D4
```

| id | task | depends | lane (lean) | acceptance |
|---|---|---|---|---|
| **CE-2130** R0 | the authoring rules (§1 P1–P2, O2 naming) as a **conformance rail** over every registered behaviour (curated, BTree, HSM, blueprint): one params DTO; no multi-Input asset; no `[BehaviorContract]` contract ≠ parsed type. Today's violators listed in an **allow-list that may only shrink** | — | behaviors | rail green with the allow-list; a new violating behaviour turns it red (red-proved) |
| **CE-2131** A1 | ⚠ *(amended 2026-10-12: the NoParams part waits for CE-2134)* the six empty DTOs (`Idle`, `Ambush`, `InfantryCombat`, `ConvoyEscort`, `JoinFormation`, `WanderMilitary`) → `NoParams`; fix the two wrong contracts (CE-2128: `FollowRoute`, `PlatoonHillAttack`) | R0, CE-2134 (NoParams) | behaviors | their allow-list entries removed; `GET /behaviors` publishes what each parses |
| **CE-2132** A2 | ⚠ *(amended 2026-10-12, measured after B3a)* `BasicInfantrySop`, `BasicSquadSop`, `FiringPosition`, `Flank` → `NoParams` (no caller sends them JSON; their variables are baked tuning — B3a's T31–T34 precedent) ✅; `DangerCrossing` → its blueprint twin's contract `{Objective, WalkSpeed, RushSpeed, CrossWithin}` through a resolver that fills a config struct in `Params`, its nodes bound to `Params.<field>`; the 2 keyed params strings (`ua-danger-crossing`, `TacticsTreesTests`) rewritten flat | B3a; **field binding** (Track B) for DangerCrossing | behaviors | the CE-2132 rail + allow-list shrink; each feature's rails; live `ua-danger-crossing` |
| **CE-2133** B1 | a single struct-typed Input parses FLAT; an asset may name its params DTO (`ParamsDtoTypeId`, FQN string; the generator emits `typeof(global::X)` + `Deserialize<global::X>`); BTree, HSM, blueprint | R0 | Track B | per-tier round-trip rails; generator goldens show only the intended diff |
| **CE-2134** B2 | `[Behavior(Params = …)]` on the behaviour replaces `[BehaviorContract]` on the DTO; `ParamsDtoRegistry` (one scan of loaded assemblies; order DTOs carry their order name); the blueprint palette de-duplicated by DTO type; load check P3 | B1 | Track B | `BehaviorSchemaDiscovery` / `BehaviorCatalog` consumers moved; CE-2128 cannot recur |
| **CE-2135** B3 | drop Input / State: one variable kind, reserved `Params` (no resolver only), `NoParams` stores nothing (fix the `InputBytes`=1 vs 0 trap); editor sections merged; Parameter Model §1 / §P.7 updated | B1 | Track B | AQ76 rails; hosted-child rails; the size pre-check still skips unsizable types |
| **CE-2136** B4 | `*.params.json` asset + build-time generator + editor (variables-panel rows, an order-name field); appears in `ParamsDtoRegistry` | B2 | Track B | a generated DTO used by a behaviour end to end |
| **CE-2129** B5 | stateful slots salted by behaviour and detached on every change except a paused task's | — | Track B | A(slots) → B(none) → C(same key) starts clean |
| **CE-3182** | a binding targets `Variable.Field` (`Params.<field>`): one target resolver for every emitter, the editor picker / rename / targets understand the path (§5d) | — | backend (user, 2026-10-12) | a field binding is keyed at the CLR offset on BTree and HSM; DangerCrossing can bind `<var>.<field>` |
| **CE-2137** C1 | `DisTypeMask` in `Fdp.Core`: parse (`*`, `n`, `a-b`, `a,b,c`), `Matches`, `Specificity` (segment by segment from Kind: exact > list/range > `*`) | R0 | Track C | parse / match / specificity rails |
| **CE-2138** C2 | the hard-coded `EntityClassTable` grown from `VisualFamilies` + `CountryTable`; `VisualFamilies.Of` and `DisNameTable` built from it; `DisNames.json` deleted; picker path = class chain; CE-2127 fixed | C1 | Track C | a golden: every built-in type keeps its 3-D family and picker folder; no two classes share a name or mask |
| **CE-2139** C3 | units: Kind 11, Category = arm, Subcategory = echelon (the `TkbCompositionDef.Echelon` string becomes the code); composite special cases → DIS; scenario load prefers the template's DIS type; CE-1017 rail updated | C2 | Track C | a unit is in its own class; no tank mask matches a unit |
| **CE-2140** D1 | `OrderKind`, `MoveOrder` / `AttackOrder` / `HoldOrder` with `[Order(name, gesture)]` in `Hrot.AI.Behaviors`; `OrderAttribute` + `NoParams` in `Hrot.Core` | R0 | behaviors | — |
| **CE-2141** D2 | `InfantrySquadMove` (today's `SquadMarch`), `InfantrySquadHold`, the squad attack drill, each taking the order DTO; a drill that ends releases its members; a member that is a unit receives an order | D1 | behaviors | `tt-squad-march`, `tt-react-contact` live |
| **CE-2142** D3 | `TacticalIntentResolutionSystem` resolves `Order.<name>` through the class chain (O2), tie = load error; no soldier fallback for a body-less unit | C2, C3, D1 | behaviors | an M1 and a T-72 resolve the same; a squad resolves its own |
| **CE-2143** D4 | `EntityOrders.Order(unit, name, json)`; HTTP `order {kind, params}`; menu + RTS generic over `ParamsDtoRegistry`; picks from field types via `MapPickBroker`; `Possess` hidden on a unit | D3, B2 | behaviors | the menu lists exactly the orders the unit's class fulfils |
| **CE-2144** E1 | `HealthApplicationSystem` into the cross-role infrastructure on every host (R-275) | — | any | a passenger owned on a non-CGF node dies there |

⛔ Out of this programme (decided, built later): carry capacity and seats per vehicle type, and the human-carrier profile
(R-274). Embarkation itself is NOT deferred (R-282) and may run in parallel, following §1's rules.

## 7. D2 — the unit order behaviours *(CE-2141; build-state: BUILT `2026-10-12` — as-built §5a)*

⭐ **In one line:** a squad fulfils Move / Hold / Attack with the drills it already has, a unit member is ordered by
order name (A4), and **the orders a commander's run gave its members belong to that run**, like its sensors (CE-485 D4),
so they end when the run ends, for any reason (A5).

### 7.0 Claims *(measured `2026-10-12`; both columns)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a drill orders a member as a tactical intent at `Superior` whose id IS the behaviour (`CombatPosture` / `AdvanceTo`) | `SquadManeuverRunner.cs:386-405` | Decision Layer §4 (origins); Squad Tactics §3.2 |
| ⛔ no drill releases its members: the play `Release` hooks drop sensors only, the march's is empty | `SquadMarchBehavior.cs:233`; `SquadContactBehaviors.cs:97,225` | AQ90 A5: "a drill that ends, for any reason, clears the Superior orders it gave its members" |
| ⛔ the ingress applies a frame's assigns BEFORE its clears ⇒ a clear and a new order for one member in the same frame leave it with nothing | `BehaviorIngressSystem.cs:97-136` (assign handler, then clear handler) | the same hazard named for one intent in `TacticalIntentResolutionSystem.cs:107-110` (CE-3167); ⛔ searched `docs/` for two intents in one frame: none |
| `ReactToContact` ends one play and starts the next in the SAME tick | `SquadContactBehaviors.cs:310-327` | Squad Tactics §4.7 (one stateful action, stages) |
| ⇒ a release inside the runner's end path would race the next play's orders | follows from the two rows above | — |
| a behaviour run's owned parts are released at EVERY site that ends a run (start of another, re-assign of the same, clear, finish, a dropped paused task) and NOT at a pause | `BehaviorIngressSystem.cs:567-569, 1641-1642, 444` | `DESIGN_Behaviour_Fault_And_Teardown.md` §1 D4 ("one release step, three call sites, no per-route hook") |
| an order's clear over a running REACTION is weighed against the paused task; admitted, today it ends the reaction too | `AdmitsWithReactions` + the clear handler `:124-136` | Decision Layer §4.1 table: "admitted ⇒ the paused task is dropped" — silent on the reaction |
| a Clear intent's `IntentId` already crosses the wire | `TacticalIntentEgressTranslator.cs:92`, message `IntentId` | CE-3167 (assign and clear share one wire path) |
| the squad pool keys a contact by the LOCAL entity; an `EntityRef` resolves a network id to it | `SquadManeuverRunner.TopContact`; `EntityRef.TryResolve` | DESIGN_Entity_Reference |
| geodetic → local metres through the `IGeographicTransform` singleton (CGF has it) | `HillAttackCommanderNodes.cs:717-778` | — |
| ⚠ the mission editor's per-type behaviour list sees only `[BehaviorContract]` DTOs in `Hrot.Core` ⇒ the order behaviours are NOT in it until the class table replaces it (✅ resolved: `[BehaviorContract]` retired by CE-2134, the list reads `[Behavior(Params=…)]`) | `BehaviorCatalog.cs:45-56` | §5 row "behaviour filter per type" (C2/D3) |
| ⚠ `Order.<name>` is not resolved by anything until D3 | `TacticalIntentResolutionSystem.cs:129-148` (falls back to a behaviour named `Order.Move`, warns) | §3.1 (D3 resolves it) |

### 7.1 Classes

```mermaid
classDiagram
  direction LR
  class InfantrySquadMove { <<NEW behaviour, Library/Squad>> resolver: MoveOrder to SquadMarchParams · runs SquadMarchPlay }
  class InfantrySquadHold { <<NEW behaviour>> resolver: HoldOrder to SquadHoldParams (no end) · runs SquadHoldPlay }
  class InfantrySquadAttack { <<NEW behaviour>> resolver: AttackOrder to SuppressAndManeuverParams with TargetId · runs SuppressAndManeuverPlay }
  class SquadMarchPlay { <<existing>> }
  class SquadHoldPlay { <<existing>> }
  class SuppressAndManeuverPlay { <<existing, EXTENDED>> TargetId: the threat is the named target, pooled or not }
  class SquadManeuverRunner { <<existing, EXTENDED>> Hold and Move take the commander · a UNIT member gets Order.Hold / Order.Move }
  class SubordinateOrders { <<NEW, Fdp.Toolkits Behavior, brain-local managed>> per member: behaviour name, origin, owning run · Record · Release }
  class BehaviorOwnedParts { <<existing, EXTENDED>> Release also releases the run's SubordinateOrders }
  class ClearBehaviorEvent { <<existing, EXTENDED>> +OnlyBehaviorHash (0 = whatever runs) }
  class TacticalIntentResolutionSystem { <<existing, EXTENDED>> Clear names a behaviour (IntentId) · a Clear followed by an Assign to the same entity in one frame is dropped }
  class BehaviorIngressSystem { <<existing, EXTENDED>> a NAMED clear ends only that behaviour: running, or paused under a reaction }
  class OrderAttribute { <<existing>> +IntentPrefix "Order." }
  class CuratedBehaviorGenerator { <<existing, EXTENDED as built>> a typed resolver taking an Order DTO also publishes it as the params DTO }
  InfantrySquadMove ..> SquadMarchPlay
  InfantrySquadHold ..> SquadHoldPlay
  InfantrySquadAttack ..> SuppressAndManeuverPlay
  SquadMarchPlay ..> SquadManeuverRunner
  SquadHoldPlay ..> SquadManeuverRunner
  SuppressAndManeuverPlay ..> SquadManeuverRunner
  SquadManeuverRunner ..> SubordinateOrders : Record per order
  SquadManeuverRunner ..> OrderAttribute : unit member
  CuratedBehaviorGenerator ..> InfantrySquadMove : RegisterJsonParamsDtoType
  BehaviorOwnedParts ..> SubordinateOrders : Release at run end
  SubordinateOrders ..> TacticalIntentResolutionSystem : Clear intent naming the behaviour
  TacticalIntentResolutionSystem ..> ClearBehaviorEvent
  BehaviorIngressSystem ..> ClearBehaviorEvent
```

*What the picture shows that prose hid: nothing new runs a squad — the three order behaviours are new FRONT DOORS to the
three existing plays; the only new mechanism is the release, and it hangs off the one run-end step the engine already has.*

### 7.2 A drill ends, for any reason

```mermaid
sequenceDiagram
  participant C as commander run (any drill)
  participant SO as SubordinateOrders (on the commander)
  participant ING as BehaviorIngressSystem (commander's node)
  participant TIR as TacticalIntentResolutionSystem (member's brain owner)
  participant M as member
  C->>SO: Record(member, "AdvanceTo", Superior, run)
  C->>M: AssignTacticalIntent AdvanceTo (Superior)
  Note over C,ING: the run ends: finish, clear, replaced, re-assigned, a dropped paused task (NOT a pause)
  ING->>SO: BehaviorOwnedParts.Release(commander, run) releases its orders too
  SO->>TIR: AssignTacticalIntent Clear, IntentId "AdvanceTo" (Superior)
  alt a newer Assign to M in the same frame (the next drill, the resumed task)
    TIR->>TIR: the Clear is dropped (the last word wins)
  else
    TIR->>M: ClearBehaviorEvent OnlyBehaviorHash = AdvanceTo
    alt M runs AdvanceTo
      M->>M: cleared, its SOP picks next
    else M reacts (own SOP) over the paused AdvanceTo
      M->>M: the paused task is dropped and the reaction runs on, then the SOP picks
    else M runs something else
      M->>M: nothing (another order replaced it)
    end
  end
```

*What the picture shows that prose hid: the release never touches what a member is doing on its own — its reaction, or a
newer order — and the two ordering hazards (assigns before clears in the ingress; plays chained in one tick) are both
closed at the one place intents are resolved.*

### 7.3 Modules

```mermaid
graph TD
  AIB["Hrot.AI.Behaviors: InfantrySquadMove / Hold / Attack · runner (Record, unit members)"] --> TK
  TK["Fdp.Toolkits: SubordinateOrders · BehaviorOwnedParts.Release · BehaviorIngressSystem (Input, every brain node)"]
  CGF["Hrot.CGF: TacticalIntentResolutionSystem (Simulation, CgfLogicPack) — drops a superseded Clear, names the hash"]
  AIB -->|"AssignTacticalIntentEvent (bus or wire)"| CGF
  TK -->|"Clear intents from the run-end step"| CGF
  CGF -->|"ClearBehaviorEvent / AssignBehaviorEvent, next frame"| TK
```

*What the picture shows that prose hid: the release is published from the INGRESS (where runs end), not from the
behaviour, so a run ended from outside — an operator's new order, a release, a fault — releases its members exactly like
one that finished.*

### 7.4 Decisions *(leans)*

| # | decision | ⭐ lean | why |
|---|---|---|---|
| **D2-A** | the order behaviours vs the drills | NEW front doors `InfantrySquadMove` / `InfantrySquadHold` / `InfantrySquadAttack` over the existing plays; `SquadMarch`, `SquadHold`, `SuppressAndManeuver` stay | the drills carry finer authored params (shape, spacing, duration) scenarios use; one implementation (the play), two doors (R-137: unifying may not cost a feature) |
| **D2-B** | where the release lives | the commander's RUN owns the orders it gave; released by the existing run-end step (`BehaviorOwnedParts.Release`) | the step already fires at every end and never at a pause (D4); in the runner it would race `ReactToContact`'s chained plays |
| **D2-C** | what the release clears | a Clear that NAMES the ordered behaviour: running ⇒ cleared; paused under the member's own reaction ⇒ only the paused task dropped; anything else ⇒ nothing. An unnamed clear is unchanged | a drill's end must not end a member's reaction to being shot at, nor a newer order; abort-all / mission end keep today's meaning |
| **D2-D** | a Clear and an Assign to one entity in one frame | `TacticalIntentResolutionSystem` drops a Clear followed by an Assign to the same entity in the same batch | the ingress reads two buses (assign then clear), so publication order is lost there; it is kept at the one place intents are read in order |
| **D2-E** | the squad's shape on Move | the squad decides (O3): `RoadUse` Prefer / StronglyPrefer ⇒ File (a squad on a road walks in file), else Wedge | the order says where, not how |
| **D2-F** | the height of a geodetic `Location` | the unit's own height (it stands at its men's centre, CE-514); the navmesh snaps ±4 m | the order carries lat/lon only; z 0 would put the point off the walkable area on hilly ground |
| **D2-G** | Attack on a target the squad has not seen | the designation is the knowledge: the threat point is the target's position when ordered, followed once the squad pools it; no target ⇒ the top contact | an operator who designates an enemy has told the squad where it is |
| **D2-H** | a member that is a UNIT | `Order.Hold` / `Order.Move` (HoldOrder / MoveOrder JSON, geodetic); released by an UNNAMED clear (the commander cannot know what it resolved to) | A4; resolution is D3's — until then the intent warns and starts nothing |

Rejected: **rename `SquadMarch` to `InfantrySquadMove`** — loses the shape/spacing door the scenarios use; **release in each
play's `Release`** — `ReactToContact` ends a play and starts the next in one tick, so the clear would wipe the next order;
**a BTree deactivator** — it is a node-exit hook inside the tree, not the run's end, and the run-end step already exists;
**every order's clear leaves a reaction running** — wider than D2 needs (abort-all, mission end); **reorder the ingress
handlers** — they read two buses.

### 7.5 Acceptance

| rail | where | asserts |
|---|---|---|
| the order behaviours | `SquadManeuverTests` (the feature's suite) | Move: geodetic Location → the march to the local point, Wedge (File on a road); Hold: everyone holds, never ends by itself; Attack: a named target the squad never pooled is attacked at its position |
| the release | `SquadManeuverTests` | a march that ends clears each member's last order (named); a drill replaced from outside does too; a PAUSED drill releases nothing |
| unit members | `SquadManeuverTests` | a member that is a unit gets `Order.Move` with a geodetic Location, and an unnamed clear at the end |
| the named clear | `SopSlotTests` (the gate's suite) | running ⇒ cleared; paused under a reaction ⇒ the reaction runs on and nothing resumes; another behaviour ⇒ untouched; unnamed ⇒ unchanged |
| the superseded clear | `TacticalIntentResolutionSystemTests` | Clear then Assign to one entity in one frame ⇒ only the assign; Assign then Clear ⇒ both, in order |
| live | `SquadTacticsScenarioTests` (cluster): `tt-squad-march` with `InfantrySquadMove` ordered at run time; `tt-react-contact` unchanged | everyone arrives, and after the march no member still runs its drill order |

## 8. D3 — the receiver resolves an order by its class *(CE-2142; build-state: BUILT `2026-10-12` — as-built §5a)*

⭐ **In one line:** an intent `Order.<K>` reaching an entity's brain owner starts `<Class><K>` for the entity's most specific
class (its DIS type through the one class table) that has such a behaviour, then broader classes; nothing else maps it (R-273).
The classes and sequence are §2 (`OrderResolver`) and §3.1; nothing new beyond them.

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| every order path ends in TIR on the brain owner; it tried a mapper, then the intent id as a behaviour name | `TacticalIntentResolutionSystem.cs` (assign path) | AQ90 §3-A (the handoff's measurement) |
| an entity's DIS type is in its header on every node: stamped at spawn (owner) and on ingress (replica) | `NetworkSpawningSystem.cs:160`; `EntityMasterIngressTranslator.cs:260`; read by `EntityRepository.GetDisType` | rule K1 |
| `EntityClassTable.Chain(dis)` lists the matching classes general → specific (stable by table order) | `Hrot.Core/Tkb/EntityClassTable.cs:72` (CE-2138) | §2, rule O2 |
| a squad is `InfantrySquad` (`11.1.*.1.2`), a tank platoon `TankPlatoon` (`11.1.*.2.4`) | `EntityClassTable.cs` units block; `UnitDis` (CE-2139) | rule K2 |

| # | decision | ⭐ as built | why |
|---|---|---|---|
| **D3-A** | where the lookup lives | ONE pure function `Hrot.Core.Tkb.OrderResolver.Resolve(table, dis, order, isBehaviour)`; TIR calls it for an intent starting `Order.` (`OrderAttribute.IntentPrefix`) before any mapper | the menu that offers orders (D4) must ask the same question — one function, never two answers |
| **D3-B** | the walk | most specific class first; within one specificity, two classes that both have the behaviour ⇒ **Tie** (logged as an error, nothing starts) | O2 — a tie is never guessed. The built-in table has no equal-specificity overlap (CE-2138's `Ties()` rail), so a tie can only come from a new class |
| **D3-C** | no class fulfils it | **nothing starts** (a warning); ⛔ no fallback to the intent id as a behaviour name, nor to a soldier behaviour | a body-less unit given `MoveToLocation` stands still for ever (AQ90 §3-A) |
| **D3-D** | the params | the order's JSON passes through unchanged | the order DTO IS the fulfilling behaviour's params DTO (P3); a rail checks every `<Class><Order>` behaviour takes its order's DTO |
| **D3-E** | the table | the engine's `EntityClassTable.Default`; a test may pass its own | R-279: hard-coded, one table |

Rejected: **unit-aware mappers** (Move → `SquadMarch`, the embark handoff's lean A) — R-273, the sender would own the mapping;
**the unit's SOP slot as the decomposer** — the order would land in a slot that only reacts; **a cached name per DIS value** —
orders are rare, the walk is a dozen mask matches.

## 9. D4 — one generic order path: menu, RTS, HTTP *(CE-2143; build-state: BUILT `2026-10-12` — as-built §5a)*

⭐ **In one line:** the sender names an ORDER (a DTO marked `[Order]`), never a behaviour; what a unit is offered and what it
runs both come from the same question — `OrderResolver.Resolve(its class, the order)` (§8). Supersedes Entity Control §3.1 /
§10 / §11's sender-side mapping (Move → `MoveToLocation`, Engage → `CombatPosture`, Stop → `Idle`; R-273).

### 9.0 Claims *(measured `2026-10-12`)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| the HTTP route, the menu and the RTS tool all call `EntityOrders`, which publishes ONE intent per order (Operator, `ClearsPriorIntent`) | `EntityOrders.cs:199-208`; `MenuOrders.cs`; `RtsCommands.cs:59-67`; `DebugApiService.Orders.cs:66-104` | Entity Control §3.1 (one service) |
| ⚠ `EntityOrders` maps orders to SOLDIER behaviours by name: Move → `MoveToLocation`, Attack → `CombatPosture`(target, assault), Hold → `Idle` | `EntityOrders.cs:70-117` | ⛔ overruled by R-273 (AQ90 A1) |
| the unit menu is fixed pre-serialised permutations (degraded × brain × orders), ids `MoveHere 1 · Engage 2 · Stop 3 · Possess 255` | `ContextMenuProjectorGizmo.cs:46-79`; `GlobalActionIds.cs` | Entity Control §11 |
| every behaviour declares its params DTO, and order DTOs carry their order name, in ONE registry readable by any host | `ParamsDtoRegistry` (CE-2134: `Dtos[].OrderName`, `TryGetBehavior`) | §2 (ParamsDtoRegistry) |
| an entity's class is answerable on EVERY node (DIS type in the header) | §8 claims | K1 |
| a pick is chosen by the field TYPE: `PickableGeoPoint` = a point, `EntityRef` = an entity | `MoveOrder.Location`, `AttackOrder.Target`; `DtoJsonSchemaExtractor.cs:193` | DESIGN_Map_Picking_Unification P5 |

### 9.1 Classes

```mermaid
classDiagram
  direction LR
  class EntityOrders { <<existing, CHANGED>> +Order(unit, orderName, json) publishes Order.name · Move / Attack / Hold build the order DTO JSON and call Order · +Offered(unit) orders this unit's class fulfils }
  class OrderMenu { <<NEW, Hrot.Common>> order vocabulary from ParamsDtoRegistry · action id per order · menu items for a DIS type (cached) · the pick a DTO needs }
  class OrderResolver { <<CE-2142, Hrot.Core>> Resolve(table, dis, order, isBehaviour) }
  class ParamsDtoRegistry { <<CE-2134, Hrot.Core>> Dtos with OrderName · TryGetBehavior }
  class ContextMenuProjectorGizmo { <<existing, CHANGED>> order items from OrderMenu for the unit's DIS · no Possess on a UnitEntity }
  class MenuOrders { <<existing, CHANGED>> one handler per order id · pick by the DTO's pick field · then EntityOrders.Order }
  class RtsCommands { <<existing, CHANGED>> RMB ground = the GroundClick order · RMB hostile = the EnemyClick order (OrderGesture) }
  class OrderRoutes { <<existing, CHANGED>> kind = any order name, params = its DTO JSON · move / attack / hold / stop kept as builders }
  class PersonOrders { <<NEW behaviours, Hrot.AI.Behaviors>> PersonMove · PersonAttack · PersonHold over MoveToLocation / CombatPosture / Idle }
  class PlatformOrders { <<NEW behaviours>> PlatformMove · PlatformAttack · PlatformHold, the same three }
  EntityOrders ..> OrderResolver : Offered and refusal
  OrderMenu ..> ParamsDtoRegistry
  OrderMenu ..> OrderResolver
  ContextMenuProjectorGizmo ..> OrderMenu
  MenuOrders ..> OrderMenu
  MenuOrders ..> EntityOrders
  RtsCommands ..> OrderMenu : gesture order
  RtsCommands ..> EntityOrders
  OrderRoutes ..> EntityOrders
```

*What the picture shows that prose hid: three front-ends, one question. The menu's items, the RTS click, the HTTP refusal and
the receiver's own choice all go through `OrderResolver` over the same registry — so a menu can never offer an order the unit
then ignores, and no front-end names a behaviour.*

### 9.2 A menu order, end to end

```mermaid
sequenceDiagram
  participant CM as ContextMenuProjectorGizmo
  participant OM as OrderMenu
  participant MO as MenuOrders
  participant EO as EntityOrders
  participant TIR as TacticalIntentResolutionSystem (owner)
  CM->>OM: items for this unit's DIS type
  OM-->>CM: Move, Attack, Hold (those its class fulfils) with action ids
  MO->>OM: the order for the clicked id: its DTO and its pick field
  MO->>MO: pick a point (PickableGeoPoint) or an entity (EntityRef), or none
  MO->>EO: Order(unit, "Move", {"Location":[lat,lon]})
  EO->>EO: resolvable for this unit? else refuse with the reason
  EO->>TIR: Order.Move, Operator, ClearsPriorIntent
  TIR->>TIR: Resolve → PersonMove / InfantrySquadMove / … (§8)
```

### 9.3 Modules

```mermaid
graph TD
  CORE["Hrot.Core: ParamsDtoRegistry · OrderResolver · EntityClassTable"]
  COM["Hrot.Common: EntityOrders · OrderMenu · ContextMenuProjectorGizmo"]
  PRES["Hrot.Presentation: MenuOrders (MapInteractionPack, live map hosts) · RtsCommands"]
  ED["Hrot.Editor DebugApi: OrderRoutes (the editor and every cluster node's HTTP)"]
  AIB["Hrot.AI.Behaviors: Person* / Platform* / InfantrySquad* order behaviours (brain owners register them)"]
  COM --> CORE
  PRES --> COM
  ED --> COM
  AIB --> CORE
  REG["ParamsDtoRegistry.Default scans Hrot.AI.Behaviors BY NAME"] -.->|"a host without that assembly offers NO orders"| COM
```

*What the picture shows that prose hid: the menu and the HTTP refusal read the behaviour declarations through
`ParamsDtoRegistry.Default`, which finds them only where `Hrot.AI.Behaviors` is loadable — a host without it offers no orders
rather than wrong ones (measured per host as part of the build).*

### 9.4 Decisions *(leans)*

| # | decision | ⭐ lean | why |
|---|---|---|---|
| **D4-A** | the service | `EntityOrders.Order(unit, orderName, json)` publishes `Order.<name>`; `Move` / `Attack` / `Hold` stay as builders of `MoveOrder` / `AttackOrder` / `HoldOrder` JSON | one publish; the builders keep the menu, RTS and HTTP callers' shapes |
| **D4-B** | soldiers and vehicles keep their orders | NEW order behaviours on the broad classes: `PersonMove/Attack/Hold` and `PlatformMove/Attack/Hold`, thin resolvers over today's `MoveToLocation` / `CombatPosture` (target, assault) / `Idle` | ⭐ parity: today every brained entity gets Move / Engage / Stop; without these the menu would offer them nothing. A more specific class overrides later (`TankMove`) |
| **D4-C** | refusal at the sender | `EntityOrders` refuses an order the unit's class does not fulfil (same resolver, `ParamsDtoRegistry.Default` as the behaviour list) | the operator / AI player learns WHY now, not by a silent receiver |
| **D4-D** | the menu | order items = the vocabulary filtered by the resolver for the unit's DIS type; label = the order name, shortcut its first letter; ids `OrderActionBase + index` (orders sorted by name); cached per DIS type × the existing permutations | a menu that lists exactly what the unit's class fulfils (the D4 acceptance) |
| **D4-E** | follow-up pick | from the DTO's fields: one `PickableGeoPoint` ⇒ a point, one `EntityRef` ⇒ an entity, none ⇒ issue at once; an order needing more than one pick is HTTP-only | the type is the pick (P5); no per-order code |
| **D4-F** | RTS | RMB ground ⇒ the order whose `Gesture = GroundClick`, RMB hostile ⇒ `EnemyClick`, each only if the unit's class fulfils it | no order name in UI code (AQ90 §2.3k ①) |
| **D4-G** | HTTP | `kind` = any order name (case-insensitive) + `params` = its DTO JSON; `move` / `attack` / `hold` / `stop` keep their old fields (built by D4-A); `behavior` / `release` unchanged | AI players keep working; new orders need no route change |
| **D4-H** | Possess | not offered on a `UnitEntity` (no body to drive) | AQ90 §6 D4 |

Rejected: **keep the soldier mapping in `EntityOrders`** — R-273 (the sender would own the mapping); **one generic `EntityMove`
class covering everything** — not a class in the table (R-279); **label orders from a new display attribute** — the order name
is the label until someone asks otherwise.

⭐ **As built, CE-4575 (X-9, backend, `2026-11-14`) — ONE form for a point, written and read in one place.** Since S0 item 5 a point in an
order or a designation is local metres `[x, y, z]` (a `PointLink`). `Hrot.Common.Orders.OrderPoints` is now the only writer
(`Of(Vector3)`, `Of(Vector2)` → z = 0) and the only reader (`TryRead`, 2 or 3 numbers). The RTS click, the menu pick, the HTTP / MCP `move`
and the designation overlay all go through it. `PointLinkJsonConverter` reads `[x, y]` as well (z = 0), which is what the send-time check
`OrderMenu.MalformedIn` already accepted. `EntityOrders.Order` does the receiver's own parse before publishing (the DTO with
`BehaviorParams.JsonOptions`), so a point the brain would drop gets a 400 with the reason, never an ok. `move {lat, lon}` converts through
the node's geographic frame and is refused when there is none.
⛔ SUPERSEDED: `EntityOrders.Move` wrote the retired geodetic `[lat, lon]` (or `[y, x]` with no frame); `RtsCommands.OrderPoint` wrote
geodetic; `DesignationOverlayGizmo.PointOf` read geodetic. The brain could parse none of these, so every RTS ground move and HTTP move
was dropped. Rails: `MenuOrdersTests.X9_*`, `S0TypesTests.PointLink_ReadsTwoOrThreeNumbers_*`, `DebugApiOrdersTests.X9_*`,
`RtsCommandToolTests.CE3171_*`.

## 10. CE-2145 — FollowRoute converts its route on the RECEIVING side *(build-state: BUILT `2026-10-12`, behaviors — as-built §5a)*

**Why:** R-273 (behaviors) — the receiver converts. Today the authored contract `{routeEntityId, Speed, Loop}`
(`FollowRouteParamsJsonDto`) is turned into `{trajectoryId, Speed, Loop}` by `MissionControlBehaviorParamsHelper` inside
`MissionControlExecutionSystem` (CGF), and the curated resolver parses only that converted shape (`CgfNodes.cs:227`). ⇒ a
FollowRoute assigned any other way — HTTP, an order, an SOP row, a blueprint, a scenario's saved AI — with the published contract
gets trajectory 0 and does nothing. This is CE-2128 ①'s remaining half.

**INVENTORY** *(2026-10-12; grep + the graph's file list)*: the conversion exists twice — `Hrot.Core/Systems/Common/MissionControlBehaviorParamsHelper.cs`
(called once, `MissionControlExecutionSystem.cs:331`) and a dead copy in `Hrot.SimHost/Systems/MissionControlBehaviorParamsHelper.cs`
(called only by its own test). `RouteTrajectoryCache` is written by `RouteTrajectorySyncSystem` and read on CGF by
`RouteContextSystem`; the mission path, the FollowRoute brain and the trajectory pool are on the same node (CGF), so moving the
lookup into the behaviour does not move it across a node.

```mermaid
classDiagram
  direction LR
  class FollowRouteParamsJsonDto { <<existing, Hrot.Core — the authored contract>> EntityRef RouteEntityId · float Speed · bool Loop }
  class FollowRouteParams { <<existing, CHANGED>> int TrajectoryId (0 = not resolved yet) · float Speed · bool Loop · long RouteNetworkId NEW }
  class ResolveFollowRoute { <<NEW typed resolver, CgfNodes>> in FollowRouteParamsJsonDto → ref FollowRouteParams }
  class RouteTrajectoryLookup { <<NEW, CgfNodes — the ONE lookup, moved from the helper>> TryFind(world, routeNetworkId, out trajectoryId) }
  class Action_WriteFollowRouteChannel { <<existing, CHANGED>> TrajectoryId 0 ⇒ look up again ⇒ still 0 ⇒ Running, writes nothing }
  class MissionControlBehaviorParamsHelper { <<DELETED, both copies>> }
  class MissionControlExecutionSystem { <<existing, CHANGED>> passes a FollowRoute task's params through unchanged }
  ResolveFollowRoute ..> FollowRouteParamsJsonDto
  ResolveFollowRoute ..> RouteTrajectoryLookup
  Action_WriteFollowRouteChannel ..> RouteTrajectoryLookup
  ResolveFollowRoute --> FollowRouteParams : writes
  Action_WriteFollowRouteChannel --> FollowRouteParams : caches TrajectoryId
```

*What the picture shows that prose hid: one lookup with two callers — the resolver at start and the action while the route is not
compiled yet — replacing two helper copies on the sending side; and the resolver is TYPED, so the generator checks
`TAuthored == Params` (BEH002), which the raw resolver it replaces could not.*

```mermaid
sequenceDiagram
  participant S as any sender (mission, HTTP, order, SOP, scenario)
  participant I as BehaviorIngressSystem
  participant R as ResolveFollowRoute
  participant L as RouteTrajectoryLookup
  participant A as Action_WriteFollowRouteChannel
  S->>I: Assign FollowRoute with routeEntityId, Speed, Loop
  I->>R: authored DTO
  R->>L: TryFind(routeNetworkId)
  L-->>R: trajectoryId, or 0 when not compiled yet
  R-->>I: FollowRouteParams with RouteNetworkId and TrajectoryId
  loop every tick
    alt TrajectoryId is 0
      A->>L: TryFind(routeNetworkId)
      L-->>A: still 0
      A-->>A: Running, channel untouched
    else resolved
      A-->>A: write FollowRoute to the locomotion channel
    end
  end
```

*What the picture shows that prose hid: "not compiled yet" was a RETRY of the whole assignment on the sending side (the mission
system's 10-frame queue); now the behaviour starts at once and WAITS — the same outcome for the mission path, and the first one
that exists for every other path.*

| claim | code | design |
|---|---|---|
| the conversion runs only on the mission path | ✅ one caller, `MissionControlExecutionSystem.cs:331` | ✅ OC1-S001 (`docs/designs/orbat-context-menu/OC1-DESIGN.md` §2.1) put it at the mission ingress |
| the receiver should convert | ✅ FireAtTarget already does (`CgfNodes.ResolveFireAtTarget`) | ✅ R-273 (behaviors) |
| the mission, the brain and the trajectory pool share a node | ✅ `CgfLogicPack.cs:164` builds the mission system; the helper reads `RouteTrajectoryCache` there | ⛔ searched, no record — the measurement stands |
| an action may cache into its params block | ✅ `ref FollowRouteParams p`, the root slot; R-153: a re-assign starts from empty | ✅ R-153 |

Rejected (one line each): **keep the sender conversion and add one per path** — five copies of a lookup the receiver can do once ·
**resolve in the resolver only** — a route not compiled at start would leave trajectory 0 forever (the helper's retry existed for
exactly that) · **look the route up through `NetworkEntityMap`** — the helper's proven query also finds routes the map may not
hold (`WithLifecycle(All)`); one lookup, moved as is.

Design docs checked: OC1-DESIGN §2.1 (OC1-S001) — *superseded here*: its reason, *"the FDP engine and the BTree layer remain
network-agnostic"*, still holds, because the lookup lives in `Hrot.AI.Behaviors` (HROT), not FDP; its §2.1 gets a superseded
note. Parameter Model §P.2 (bake → overlay → resolve) — *applies*: the typed resolver is its resolve stage.

## 11. CE-2144 E1 — health application is cross-role *(build-state: BUILT `2026-10-13` as option D — §11.2, R-2008; was ⏸ STOPPED `2026-10-12` on a measured ordering question; behaviors)*

**Why:** R-275 (behaviors) — every node that can own live entities is equal in capability. `HealthApplicationSystem` (the owner
side of damage: it applies a `DamageAssessedEvent` where this node holds the entity's Health claim) is built only by
`CgfLogicPack` (`CgfLogicPack.cs:199,231`). A passenger, door or soldier owned by SimHost or IG therefore never dies there: the
damage is assessed (`DamageCalculationSystem` / `AreaEffectSystem`, and `EmbarkedStateSystem` for an enclosed passenger) and
nothing applies it.

**INVENTORY** *(grep + the graph's file list, 2026-10-12)*: `CoreInfrastructureCapabilities` already holds the cross-role owner
side (`UnitHierarchy`, `Interactions`); `Interactions` is declared by SimHost (`SimHostNodeBootstrapper.cs:333`), IG
(`IgNodeBootstrapper.cs:283`), CGF (`CgfSubsystem.cs:984`), both editor arms (`EditorCapabilities.cs:104,141`), and wired by hand in
two harnesses (`EditorHarness.cs:326`, `SimHostInstance.cs:402`). `DamageSystem` (the old local path) has no production
registration, so there is no second applier to double-count.

```mermaid
graph TD
  subgraph every host plan
    SH[SimHostNodeBootstrapper]
    IG[IgNodeBootstrapper]
    CGF[CgfSubsystem]
    ED[EditorCapabilities x2 arms]
  end
  HA[CoreInfrastructureCapabilities.HealthApplication NEW]
  INT[CoreInfrastructureCapabilities.Interactions existing]
  HAS[HealthApplicationSystem - Simulation tail]
  PACK[CgfLogicPack]
  SH --> HA
  IG --> HA
  CGF --> HA
  ED --> HA
  SH --> INT
  HA --> HAS
  PACK -. no longer builds it .-> HAS
  K[ModuleHost kernel Simulation phase] -->|calls each frame| HAS
```

*What the picture shows that prose hid: the system moves from ONE role pack (Brain) to a capability every plan declares, and
the kernel's Simulation phase ticks it on SimHost and IG too; a fused Brain+Muscle node resolves it once (de-duplicated by Key),
exactly like `Interactions`.*

| claim | code | design |
|---|---|---|
| it gates itself on ownership, so it costs nothing where nothing is owned | ✅ `HealthApplicationSystem` authority check (the Health claim) | ✅ BS-1 (`docs/designs/brain-split/BS-1-DESIGN.md`) |
| no second applier exists in production | ✅ `DamageSystem` has no registration; `DamageAssessmentModule` runs only `DamageCalculationSystem` + `AreaEffectSystem` | ⛔ searched, no record |
| its position in CGF's list does not matter | ⛔ **FALSE, measured:** it runs at `CgfLogicPack.cs:231`, BEFORE the cognitive runtime (`:243`, `CognitiveInterruptSystem` reads `CanMove`) and the action dispatch (`:244`, `Locomotion`/`WeaponDispatcherSystem` read the capabilities) | ⛔ searched, no record |

Rejected (one line each): **put it in `Interactions`** — damage is not an interaction; the key would lie · **register it in
SimHost's pack too** — a fused node would run it twice (the CE-221 disease).

### 11.1 ⏸ Found before building — the position is load-bearing *(2026-10-12)*

Events are read from the PREVIOUS frame (`FdpEventBus.Read`), and module systems are scheduled by their `[UpdateInPhase]`
attribute in registration order (`SystemScheduler.GetPhaseAttribute`). A cross-role capability lands at the TAIL of Simulation
(that is how `UnitHierarchy` / `Interactions` are placed). ⇒ on CGF a unit killed this frame would still be dispatched a move or a
shot this frame, and its cognitive interrupt would fire one frame later than today. Small, but a behaviour change on the main path,
and R-275 rules out the cheap fix (keep it in the CGF pack and add it per host elsewhere — *"no per-host initializations"*).

| option | what | cost |
|---|---|---|
| ⭐ **A (lean)** | the capability at the Simulation tail on every host, AND the action dispatchers gate on `Health.Current > 0` as well as on the capabilities | one frame later interrupt on CGF; the extra-shot window closed where it matters. Small, all in owner-side code |
| B | the capability declares a scheduling anchor so it runs before the cognitive runtime on hosts that have one | needs an ordering seam the node plan does not have (`NodeCompositionPlan` orders by declaration only) |
| C | accept the one-frame delay with no gate | the dead unit may fire once more |
| ⭐ **D (lean, 2026-10-13)** | a `CoreInfrastructureCapabilities.HealthApplication` capability declared **FIRST** in every host's plan ⇒ it lands at the HEAD of Simulation (registration order is execution order, `CgfSubsystem.cs:970-975`); `CgfLogicPack` stops building it | no frame lost on CGF (it stays ahead of the cognitive runtime and the dispatchers); ahead of `MissionAdapter` / `TacticalIntentResolution` too, which read no Health (grep); the plans + 2 harnesses + the pack-count rails move |

⚠ **A re-measured (2026-10-13): its gate closes nothing.** `HealthApplicationSystem` writes `Health` AND strips the capabilities in
one call (`HealthApplicationSystem.cs:87-105`, `CombatLife.ApplyHitCapabilities`). At the tail, both are still unchanged when the
dispatchers run, so a dispatcher testing `Health.Current > 0` sees what the capability test sees. ⇒ A = C plus code. The lean moved to D.

~~**User decision needed** before building (the blast radius is every host's Simulation order).~~ ⭐ Decided — D, §11.2.

### 11.2 ⭐ D, as approved — one shared plan head *(R-2008, 2026-10-13; build-state: READY-TO-BUILD → BUILT, as-built below)*

🔒 **User, 2026-10-13:** *"D approved (provided it runs unified on any ECS enabled node running live simulation - shared code, shared bootstrap)"*.

**INVENTORY** *(grep `new NodeCompositionPlan()` over production sources, `has 6 hits` — the graph does not model constructor calls)*: the
six host plans are `CgfSubsystem.cs:976`, `SimHostNodeBootstrapper.cs:322`, `IgNodeBootstrapper.cs:271`, `EditorCapabilities.cs:96`
(default arm), `EditorCapabilities.cs:128` (injected arm), `StrideCapabilities.cs:79`. Every one is a bare `new` — nothing shared
starts a plan today. Hand-wired harnesses that build `CgfLogicPack` and run its lists: `EditorHarness`, `SimHostInstance`,
`OfflineKernelBootTests`, `TheHaltCannotStopTheClockTests`, `EditorCapabilitiesTests`.

```mermaid
classDiagram
  class NodeCompositionPlan {
    +Capability(role, cap) NodeCompositionPlan
    +Resolve(role) IReadOnlyList~INodeCapability~
  }
  class CoreInfrastructureCapabilities {
    <<static>>
    +LiveSimulationPlan(role)$ NodeCompositionPlan
  }
  class HealthApplication {
    NEW
    +Key = cap:infra:health-application
    +Systems
    +PopulateSystems(..simulation)
  }
  class UnitHierarchy { existing, plan tail }
  class Interactions { existing, plan tail }
  class HealthApplicationSystem { existing, Fdp.Toolkits }
  class CgfLogicPack { no longer builds it }
  CoreInfrastructureCapabilities ..> NodeCompositionPlan : creates, head declared
  CoreInfrastructureCapabilities *-- HealthApplication
  CoreInfrastructureCapabilities *-- UnitHierarchy
  CoreInfrastructureCapabilities *-- Interactions
  HealthApplication o-- HealthApplicationSystem
  INodeCapability <|.. HealthApplication
```

*What the picture shows that prose hid: "first" is not a convention each host keeps — the plan is BORN with the head, so a host
cannot declare anything before it. The shared code is the capability; the shared bootstrap is the factory.*

```mermaid
graph TD
  F["CoreInfrastructureCapabilities.LiveSimulationPlan(role)"]
  CGF[CgfSubsystem] --> F
  SH[SimHostNodeBootstrapper] --> F
  ED1[EditorCapabilities default arm] --> F
  ED2[EditorCapabilities injected arm] --> F
  ST[StrideCapabilities] --> F
  IG[IgNodeBootstrapper] --> F
  F --> HA[HealthApplication - declared FIRST]
  HA -->|PopulateSystems: head of the sim list| G1[CgfSimulation group]
  HA --> G2[SimHostSim / StrideSim / editor plan sim group]
  IG -.->|"PopulateSystems is EMPTY (IgNodeBootstrapper.cs:226): declared, never ticked"| X[no IG sim system]
  K[kernel Simulation phase] -->|each frame, head of the group| G1
  K --> G2
  style X stroke:#c00,stroke-dasharray: 5 5
```

*What the picture shows that prose hid: IG declares every cross-role capability and runs none of them — its `PopulateSystems`
walks nothing (red edge). That is pre-existing and also true of `UnitHierarchy` / `Interactions` there; IG says it "runs no
simulation of its own", so R-2008's "node running live simulation" does not include it today. Filed as `CE-2150`, not changed here.*

🔒 *User, 2026-10-13 (R-2010): "CE-2150 for sure they need to run there, IG is no different (just having different role but most of the entity related capabilities should dbe same as on other nodes)" — the red edge is a defect; CE-2150 makes IG walk its capabilities.*

```mermaid
sequenceDiagram
  participant K as kernel Simulation (one frame, CGF)
  participant HA as HealthApplicationSystem
  participant MD as MissionDirector
  participant CR as cognitive runtime
  participant AD as action dispatch
  K->>HA: head: apply last frame's DamageAssessedEvent, strip CanMove/CanShoot at 0 HP
  K->>MD: HealthCritical trigger reads Health (now this frame's, was one frame late)
  K->>CR: CognitiveInterrupt sees lost CanMove (same frame as before)
  K->>AD: dispatchers see the stripped capabilities (same frame as before)
```

| claim | code | design |
|---|---|---|
| registration order is execution order inside a host's sim group | ✅ every host walks the resolved list into one list (`CgfSubsystem.cs:1002`, `SimHostNodeBootstrapper.cs:375`, `StrideNodeBootstrapper.cs:351`, `EditorSubsystem.cs:1661`) | ✅ `NodeCompositionPlan` remarks (flat ordered list) |
| nothing on CGF before the old position reads Health except `MissionDirectorSystem` | ✅ grep: `MissionAdapter`, `TacticalIntentResolution` none; `MissionDirectorSystem.cs:187-192` reads it (HealthCritical) ⇒ it gets this frame's value, one frame EARLIER — a correction | ⛔ searched, no record |
| harmless where nothing is assessed | ✅ `FdpEventBus.Read` returns empty for an unregistered event (`FdpEventBus.cs:231-249`); the Health claim gate (`HealthApplicationSystem.cs:79`) | ✅ BS-1 |
| a fused node runs it once | ✅ `Resolve` de-duplicates by Key, first wins (`NodeCapability.cs` Resolve) — an injected Stride plan's copy loses to the editor's head | ✅ CE-221 |
| replay does not apply damage | ✅ it lands in each host's TOGGLABLE sim group, which replay disables (as in `CgfLogicPack` before) | ✅ `SharedApplicationBootstrapper.cs:200-209` |
| AQ90 §3 D's open item: "`HsmDamageBridgeSystem` reads its result" | ✅ **gone** — no `class HsmDamageBridgeSystem` anywhere (grep, 2026-10-13); nothing else is placed relative to it | ✅ AQ90 §3 D |
| AQ90 §3 D's open item: does damage reach a non-CGF owner | ✅ the network ingress (`EntityHitDamageIngressTranslator`) is built for the Brain role only (`SimHostAuxiliaryTranslatorPack.cs:78-83`); a SimHost / Stride owner gets it from its OWN bus — `DamageCalculationSystem`, `AreaEffectSystem.cs:154`, `EmbarkedStateSystem.cs:109` (a passenger) — which is exactly what nothing applied before | ✅ AQ90 §3 D |

**Decisions (leans, built):** a **factory** `LiveSimulationPlan(role)` rather than an extension called first — first-by-construction
beats first-by-convention · **every host goes through it, IG included** (its plan is shared even though nothing ticks there yet) · a
**source rail**: no production `new NodeCompositionPlan()` outside the factory — the shared bootstrap cannot be bypassed silently.
Rejected: **a head + tail helper pair** — the tails differ per host (IG has no EQS update, SimHost/editor append the animation muscle),
so a shared tail would reorder systems silently; **enable IG's walk now** — it would also start `UnitHierarchySystem` on IG, which has
no authority gate (`UnitHierarchySystem.cs:41-90`): its own measurement, `CE-2150`.

**As built (2026-10-13, behaviors):** exactly the diagrams above — `CoreInfrastructureCapabilities.LiveSimulationPlan(role)` +
`HealthApplication` (key `cap:infra:health-application`, `Systems` for harnesses); the six plans start from it (CGF, SimHost, IG, both
editor arms, Stride); `CgfLogicPack` no longer builds the system (sim 20 → 19, input + sim 25 → 24); the two hand-wired harnesses
(`EditorHarness`, `SimHostInstance`) run it first. Rails: `LiveSimulationPlanRails` (no production `new NodeCompositionPlan()` outside
the factory; damage applied on a Brain-less plan; inert without the event), `EditorCapabilitiesTests.CE2144_*` (first and once on both
arms, an injected head de-duplicates), the Stride and pack-count rails, and `NodeRolePersistenceRails` now pins the factory call.
Deviations: none from the diagrams.

## 12. CE-2136 B4 — the params DTO asset *(build-state: B4a BUILT `2026-10-12` — as-built §12.1 · B4b DESIGN, awaits the user — behaviors, taking Track B overnight)*

**Why:** AQ90 §2.3j / one-page row "authoring params DTOs" (approved in principle, R-277): a params DTO must be authorable without
C# — a `*.params.json` asset (fields, types, defaults, an optional order name) that a BUILD-TIME generator turns into the DTO,
the same Category-2 path the editor-managed blackboard takes (`Blackboard_Authoring_Detailed_Design.md` v2: *"the asset JSON is the
source and the struct is generated at build"*). B3b needs it: the blueprint behaviours' Parameters move to a named DTO, ideally
with no C# (§5c B3b row).

**INVENTORY** *(read-only sweep + grep, 2026-10-12)*:

| what | measured |
|---|---|
| an asset kind whose generator emits only a C# TYPE | ⛔ none. The enum design forbids an enum catalogue (`ENUM-DESIGN.md:3-45`); the closest are the per-asset blackboard structs (`BTreeEmitCore.EmitBlackboardStructSource:204`) and the blueprint's nested `Params` |
| generator wiring | `Hrot.AiEditor.Generators` (netstandard2.0, `IsRoslynComponent`; sees only JSON text, `ENUM-DESIGN.md:79-84`); AdditionalFiles only in `Hrot.AI.Behaviors.csproj:177-191`; generated code lands in `Hrot.AI.Behaviors` |
| does a generated struct reach `ParamsDtoRegistry` | ⛔ no — `Dtos` = `[Behavior(Params=…)]` types ∪ `[Order]` types (`ParamsDtoRegistry.cs:125-150`); generated code carries neither |
| does it reach the editor's type list | ⛔ no — `BlackboardTypeChoiceBuilder` scans `[BlackboardDtoStruct]` (`:102-133`); generated code carries none |
| editor kinds | `AssetKind {Blueprint, BTree, Hsm, Blackboard, Utility, Scenario}` (`AssetKind.cs:3-11`); per-kind switches in `AssetSavePath:59-65`, `AssetRoots:197-203`, `AssetBaseNameCollisionGuard:41-43`, `AssetSelectionValidator:157-161`, `CompanionFileDiscovery:179`, the browser filter (`AssetBrowserPanel:39-90`), icons, `AiDocumentViewStateBinder:123-150` (every document is a graph canvas) |
| a field-list control | `VariablesPanelControl(IRefactorService, IEditableAsset, IReadOnlyList<VariableTypeChoice>)` (`:244`) over an `IVariablesSchemaSource` (~19 members; standalone stubs exist in tests) — rows need a CLR `Type`; its only production host is `BlackboardAuthoringWindow:553` |

```mermaid
classDiagram
  direction LR
  class ParamsDtoAsset { <<NEW, *.params.json>> Name · Namespace · OrderName · Gesture · Fields[] }
  class ParamsDtoField { <<NEW>> Name · TypeId (FQN) · DefaultJson · Comment }
  class ParamsDtoJsonGenerator { <<NEW, Hrot.AiEditor.Generators, IIncrementalGenerator>> *.params.json → struct source }
  class GeneratedDto { <<GENERATED into Hrot.AI.Behaviors>> [ParamsDto] [Order]? sequential struct, one public field per row }
  class ParamsDtoAttribute { <<NEW, Hrot.Core>> ~~DefaultJson~~ (retired, R-3002 — initialisers) · Comment }
  class ParamsDtoRegistry { <<existing, CHANGED>> Dtos also lists every [ParamsDto] type }
  class OrderAttribute { <<existing>> }
  class ParamsDtoDocument { <<B4b, NEW — awaits the user>> a form document hosting VariablesPanelControl over a ParamsDtoSchemaSource }
  ParamsDtoAsset o-- ParamsDtoField
  ParamsDtoJsonGenerator ..> ParamsDtoAsset : reads JSON text only
  ParamsDtoJsonGenerator --> GeneratedDto : emits
  GeneratedDto ..> ParamsDtoAttribute
  GeneratedDto ..> OrderAttribute : when OrderName is set
  ParamsDtoRegistry ..> ParamsDtoAttribute : one more scan arm
  ParamsDtoDocument ..> ParamsDtoAsset : edits
```

*What the picture shows that prose hid: the generated DTO is an ordinary params DTO the moment it carries `[ParamsDto]` — every
reader already goes through `ParamsDtoRegistry` (orders, menus, the palette, `GET /behaviors`), so nothing downstream changes; the
new code is one generator, one attribute and one scan arm. The EDITOR is the separate, larger half.*

```mermaid
sequenceDiagram
  participant A as Assets/Params/X.params.json
  participant G as ParamsDtoJsonGenerator (build)
  participant B as Hrot.AI.Behaviors.dll
  participant R as ParamsDtoRegistry (runtime)
  participant U as a behaviour asset naming ParamsDtoTypeId
  A->>G: AdditionalFiles text
  G->>B: struct X with ParamsDto and fields
  R->>B: scan: ParamsDto types join Dtos
  U->>B: Params of type X (B3a), bound fields (CE-3182)
```

```mermaid
graph TD
  CS[Hrot.AI.Behaviors.csproj AdditionalFiles Assets/Params/**/*.params.json] --> G[ParamsDtoJsonGenerator]
  G --> DLL[Hrot.AI.Behaviors assembly]
  DLL -->|loaded by name| R[ParamsDtoRegistry.Default]
  R --> M[OrderMenu / BehaviorSchemaDiscovery / palette]
```

*The module view: no host registers anything new; the generator runs in the one project that already compiles every AI asset,
and the registry already loads that assembly by name on every node (`ParamsDtoRegistry.cs:30`).*

| decision | ⭐ lean | why |
|---|---|---|
| **B4a** the shape | a `[StructLayout(Sequential)]` **struct** with public fields | it can be a no-resolver `Params` (B3a needs unmanaged); the platform JSON options include fields |
| **B4a** defaults | per field in the asset; ⛔ ~~the generator also emits the whole default as `[ParamsDto(DefaultJson = …)]`~~ — ⭐ **SUPERSEDED by R-3002 (§13.10a): the generator emits field INITIALISERS + a parameterless constructor** | `default(T)` ignores initialisers (R-237); one string a host or the editor can seed `ParamsDefaultJson` from |
| **B4a** an order DTO | `OrderName` (+ `Gesture`) on the asset ⇒ the generator adds `[Order]` | the menu then offers it with no other change (§9) |
| **B4a** the type of a field | an FQN string, emitted `global::FQN` | generators see only JSON text; an unknown type is a compile error in the generated file |
| **B4b** the editor ⏸ | a new `AssetKind.Params`, a FORM document (the first non-graph one) hosting `VariablesPanelControl` over a new `ParamsDtoSchemaSource`, plus an order-name field | ⚠ touches ~10 per-kind switches and adds the first non-graph document — **the user decides the shape** |
| **later** one params-DTO scan for the editor | `BlackboardTypeChoiceBuilder` also lists `[ParamsDto]` types (AQ90 row: one scan replaces `[BlackboardDtoStruct]`) | after B4b, so a generated DTO is selectable as a variable type |

Rejected (one line each): **a class DTO** — cannot be a no-resolver `Params` (B3a stores unmanaged) · **listing generated DTOs by
namespace** — a convention nothing checks; an attribute is checkable · **the editor first** — the generator is the part every later
step needs, and it is additive.

Design docs checked: AQ90 §2.3j + one-page row — *applies* (the asset, the generator, the editor); Blackboard Authoring DD v2/v2.1 —
*applies* (Category-2: JSON is the source; discovery latency until reload); ENUM-DESIGN — *applies as a constraint* (JSON text only),
*does not apply* as precedent (it forbids an enum catalogue, a different question).

### 12.1 B4a as built *(2026-10-12)*

| piece | where |
|---|---|
| the asset model, validation, emitter, sequential layout | `Hrot.AiEditor.Persistence/Params/ParamsDtoAsset.cs` (`ParamsDtoAssetDto`, `ParamsDtoJson`, `ParamsDtoEmitCore.Validate / Emit / ~~DefaultJsonOf~~ (deleted, CE-3194) / TryLayout`) |
| the generator | `Hrot.AiEditor.Generators/ParamsDtoJsonGenerator.cs` — `PARAMS0001` on a bad asset (descriptor inline: RS2008, the siblings' rule) |
| the attribute and the registry arm | `Hrot.Core/MapDefinitions/Behavior/ParamsDtoAttribute.cs` (~~`DefaultJson`~~ retired by CE-3194 / R-3002); `ParamsDtoRegistry.Scan` lists `[ParamsDto]` types (`FromDeclarations(…, markedDtos)`) |
| sibling sizing / field binding | `GeneratedTypeCatalog` collects `*.params.json`: `Declares`, `SizeResolver` and `FieldResolver` lay a generated DTO out from its JSON (fail closed on an unknown field type) |
| wiring | `Hrot.AI.Behaviors.csproj`: `AdditionalFiles` / `UpToDateCheckInput` `Assets\Params\**\*.params.json` |
| the end-to-end fixture | `Assets/Params/Tests/T41Params.params.json` + `Assets/BTrees/Tests/Authoring/T41_GeneratedParamsDto.btree.json` (names it, bakes `ParamsDefaultJson`) |
| rails | `ParamsDtoJsonGeneratorTests` (valid → struct + `[ParamsDto]` + `[Order]`; six invalid cases → a diagnostic; the sequential layout) · `ParamsDtoAssetTests` (listed by the registry with its default; the CLR layout equals the computed one, 24 bytes; the behaviour publishes it and parses flat over the bake) · the corpus count 33 → 34 |

⚠ Deviation from the lean: none. ⚠ Not yet: the editor (B4b) and `BlackboardTypeChoiceBuilder` listing `[ParamsDto]` types.

## 13. Finishing the params story *(build-state: DESIGN — measured `2026-10-13`, leans await the user; behaviors leads)*

> 🔒 **User, 2026-10-13:** *"I would like to finish this parameter story before continuing with embark and other squad development.
> We can postpone the editor parameter editing in favor of hardcoding the dto for now … backend lane can work on the param
> infrastructure refactor and asset conversion, you can lead this effort making handoff to other sessions."*

**INVENTORY** *(four read-only sweeps + codebase-memory CLI `search_graph` / `search_code` after a fresh index + grep; the two
surprising claims spot-checked by reading the file)*:

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| an asset names its DTO by FQN; it is resolved at BUILD time only (`typeof(global::X)` in the generated registrar) | ✅ `BTreeBridgeEmitCore.cs:1772`, `HsmBridgeEmitCore.cs:470`, `CSharpEmitter.cs:644` | ✅ §6 CE-2133 |
| nothing in the assembly marks a generated DTO apart from a hand-written one (`[ParamsDto]` may sit on either; the namespace is a convention) | ✅ `ParamsDtoAttribute.cs:8-17`, `ParamsDtoAsset.cs:137` | ✅ §12 rejected the namespace as a marker |
| ⚠ the registry misses every DTO that is named only by an ASSET: it scans `[Behavior]`, `[Order]`, `[ParamsDto]` types (e.g. `ThreatCountParams`, `EqsTacticsParams`, `HullDownAttackParams` carry none) | ✅ `ParamsDtoRegistry.cs:107-109`; `SensorNodes.cs:44` | ⛔ §6 B2 says "one scan of loaded assemblies" — it never covered asset-named DTOs |
| no DTO record carries a source location; `SourceFileOpener` + `ClrSourceLocator` open a METHOD only (portable PDB) | ✅ `ParamsDtoRegistry.cs:14`; `SourceFileOpener.cs:24`, `ClrSourceLocator.cs:27` | ⛔ searched docs/ + .dev/, none found |
| a changed DTO arrives only by a FULL rebuild (quick reload compiles the active asset only); three caches keep the old Type: `BindJsonParamsDtoTypes` runs at CGF load only, `BlackboardTypeHelper.ResolveClrType` returns the first match, `IntentContractPaletteEntries` is cached with `??=` | ✅ `AiAssetReload.cs:101`; `BehaviorRegistry.cs:911`; `BlackboardTypeHelper.cs:64`; `IntentContractPaletteEntries.cs:31` | ✅ quick-reload DESIGN: structure change = Hard reload; ⛔ no doc covers a params DTO changing |
| no field is MANDATORY anywhere: no attribute, the schema emits no `required`, the generic HTTP path checks nothing | ✅ `DtoJsonSchemaExtractor.cs:43-58`; `EntityOrders.cs:122-131` | ⛔ none |
| ⚠ the menu supports ONE pick: `PickOf` reads PROPERTIES only (a B4a generated DTO has FIELDS ⇒ classed None, sent as `{}`); two pickable fields ⇒ the order is not offered; `[MapPickableEntity]` presets are not passed; the right-clicked point is not carried | ✅ `OrderMenu.cs:77-87`; `ContextMenuProjectorGizmo.cs:70`; `MenuOrders.cs:79`; `GlobalActionRequestedEvent.cs:15` | ✅ D4-E: "an order needing more than one pick is HTTP-only" |
| no "default order arguments" component exists; `Roe` (sticky unit state, `SetBy` origin gate, on `dtBrainIntent`) and `EqsSensor`'s context slots + mask bit are the patterns; Sensors & Doctrine **G3** (a per-unit intent component doctrine and orders write, behaviours read live) is OPEN | ✅ `Roe.cs:43`; `EqsComponents.cs:167` | ✅ `DESIGN_Sensors_And_Doctrine.md` G3 (open); R-136 / R-138 constrain it |
| 21 live docs still state the old rules (6 likely read as current), 9 more still describe `[BehaviorContract]` | sweep, 2026-10-13 | — |

### 13.0 User decisions *(2026-10-13)*

> 🔒 **User, 2026-10-13, verbatim:** *"Hot reload lean accepted, param change forces full rebuild. We must support plain fields, not
> just propweties, actually propreties in param dtos are undesired as unnecessary code bloat with no added value. F7 stage 1 accepted
> just needs explanation on details. F1-F3 accepted. [Required] accepted. Not all params are just picking, some are numbers (various
> distances etc.) and ui should allow editing them - some kind of parameter filling modeless floating form allowing for picking from
> 2d/3d map (as attempted in the mission plan editor panel) and/or list picker with incremental search , but avoidable for simpler
> orders where RTS style is desired (pre-filling params from previously clicked entity/place etc.) F9 accepted. Sector as area for sure."*
> · on F1's identity: *"Is the json asset path a good id? Shoukdnt we have a guid baked in the json asset and same in the dto attrib to
> stay indwpwndent on where the asset is? Or at least to force the param dto unique and force the json asset fike name define the param
> dto name?"*

> 🔒 **User, 2026-10-13 (later), verbatim:** *"Blueprints should use param dto either from asset or hardcoded struct as anyone else, no own
> declaration, getparameters node probably already provides the parameter fields as pins so single-field parameter either need to refer
> to the field of the single param dto or gets retired as redundant. Json must support fields everywhere, and in case insetive way,
> sharing the json option settring."*

> 🔒 **User, 2026-10-13 (third), verbatim:** *"All blyeprint types, retire getparameter node, feel feee to retire PlatoonHillAttackBp
> with its scenario (too complex to maintain, we prefer csharp hardcoded version), json always should read enums as strings not numeric
> constants,"*
> · then: *"I do not want to lose tests and checks regarding the nodes"* (on retiring `PlatoonHillAttackBp`)

| decision | state | ledger |
|---|---|---|
| F1–F3 (every params DTO carries `[ParamsDto]` with its origin; one registry; open source / asset) | ✅ accepted; identity refined in F1 below (the path is a LOCATOR, never an id) | R-2000 |
| F4 a params DTO shape change needs a full rebuild | ✅ accepted | R-2001 |
| F5 `[Required]` marks a mandatory field | ✅ accepted | R-2002 |
| F11 *(new)* params DTOs use plain public FIELDS; properties are not allowed | ✅ ruled by the user | R-2002 |
| F6 how the UI fills params | 🔁 revised by the user: a modeless floating params form + the RTS fast path — see F6 below | — (lean awaits a nod) |
| F7 stage 1 (sender-side fill from per-unit designations) | ✅ accepted; details in §13.3 | R-2003 |
| F9 one registry for every authored data struct | ✅ accepted | R-2000 |
| F10 a sector is an area entity | ✅ ruled | R-2003 |
| F8 *(replaced 2026-10-13)* — blueprints declare NO Parameters: every blueprint kind names a params DTO (a `.params.json` asset or a hand-written struct) like any behaviour; Get All Parameters projects the DTO's fields as pins; Get Parameter retires | ✅ ruled — see F8 below | R-2004 |
| F12 *(new)* — every JSON path supports fields, case-insensitively, through ONE shared options instance | ✅ ruled — see F12 below | R-2005 |
| F8 confirmed — ALL blueprint kinds (behaviour, resolver, AiPrimitive action / condition); Get Parameter RETIRES | ✅ ruled | R-2004 |
| P9 *(new)* — retire `PlatoonHillAttackBp` and its scenario `hill-attack-close-bp`; the C# `PlatoonHillAttack` is the hill attack | ✅ ruled — §13.5 | R-2006 |
| F12 enums — JSON reads and writes enums as STRINGS, never numbers (the shared options' `StrictStringEnumConverter` stays; numeric enum JSON in data is converted) | ✅ ruled | R-2007 |

### 13.1 Decisions *(leans)*

| # | question | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| **F1** | how does a behaviour reference its DTO, and how is a generated one told apart | unchanged: asset `ParamsDtoTypeId` (FQN) / `[Behavior(Params=…)]`. ⭐ **Every params DTO carries `[ParamsDto]`**, hand-written included; the attribute records its origin: `SourceAsset` (set by the B4a generator ⇒ generated) or the C# file + line (caller-info arguments filled by the compiler at the use site ⇒ hand-written; ✅ verified 2026-10-13 with a console probe: `[CallerFilePath]` / `[CallerLineNumber]` on an attribute constructor yield the struct's absolute file and line; `Directory.Build.props` sets no `PathMap`, so the path is the machine's). A conformance rail (CE-2130's suite) fails a DTO a behaviour names without it | a namespace convention (unchecked) · a separate source-map generator (a second producer for one fact) · ⭐ **identity, refined 2026-10-13:** the DTO's IDENTITY is its CLR type FQN — what `ParamsDtoTypeId` / `[Behavior(Params=…)]` already store, unique by the compiler and checked at build (`typeof(global::X)`); the path is only a LOCATOR. A `.params.json` asset carries an `AssetId` GUID like every `.bp` / `.btree` / `.hsm` asset (36 / 34 / 10 measured) and the generator emits it as `[ParamsDto(AssetId = …)]` ⇒ the editor opens the asset through `AssetCatalog.FindByAssetId` (exists, `AssetCatalog.cs:24`) wherever it moved; the generator ENFORCES file name = `Name` (a diagnostic), `AssetBaseNameCollisionGuard` gains `.params.json` (no same-named `.cs` beside it), and the registry refuses two `[ParamsDto]` types with the same simple name (the UI and order names show the simple name). Rejected: behaviours referencing a generated DTO by GUID (CE-417 4c binds a blueprint by GUID) — a hand-written DTO has no asset, so it would be a second reference mechanism |
| **F2** | one registry the editor picks from | `ParamsDtoRegistry` = the `[ParamsDto]` scan (the other two arms become redundant once F1 holds); `BlackboardTypeChoiceBuilder` lists `[ParamsDto]` types; `GET /orders` publishes each order DTO's schema | keep three scan arms (an asset-named DTO stays invisible) |
| **F3** | open source / open asset | the registry entry exposes the F1 location; the editor reuses `SourceFileOpener` (file + line). The struct EDITOR is postponed with B4b (user) | PDB lookup (a field-only struct has no sequence points) |
| **F4** | hot reload | a DTO shape change needs a FULL rebuild (accepted); fix the three stale caches; a quick reload of an asset whose DTO changed refuses with "full rebuild needed" instead of running stale | compiling DTOs in quick reload (re-lays every block that embeds it — the Hard path anyway) |
| **F5** | mandatory params | `System.ComponentModel.DataAnnotations.RequiredAttribute` (`[Required]`) on a DTO field — BCL, no new attribute; the schema emits `required`; the generic HTTP path answers 400 naming the field; the receiver's resolver may still refuse | a new `[Mandatory]` (duplicates the BCL) · "zero means default" for every field (cannot say "must pick") |
| **F6** *(revised by the user 2026-10-13)* | how the UI fills params | ⭐ two paths, one rule. **RTS fast path:** the gesture fills the `[Required]` fields — the right-clicked / RTS-clicked entity or point, then the unit's designations (F7), then the DTO defaults; if every `[Required]` field is filled the order is sent at once (as today's one-pick orders). **Otherwise, or on request** (a modifier, or an "Order…" menu entry), a MODELESS floating **order form** opens, prefilled the same way: it is `BehaviorParamsForm` (exists; the mission panel and the AI details view host it) over the order DTO — numbers edited inline, `PickableGeoPoint` → a map pick button (2D built; 3D not verified), `EntityRef` → a map pick AND a searchable list (the node editor's fuzzy `PickerWindow` with favourites / recents exists, `NodeEditor.UI/Picker/PickerWindow.cs`; an entity source adapter is new), `[MapPickableEntity(presets)]` narrowing both; Send / Cancel; it stays open while the user picks. `PickOf` / the form read FIELDS (F11) | a chain of one pick per field (cannot enter numbers) · a modal dialog (blocks the map the user must pick on) · a params dialog for every order (slow for the common one-click order) |
| **F7** | default order arguments (the user's idea) | ⭐ **stage 1: fill on the SENDER.** A per-unit "designations" store (target, point, route, area) set by UI gestures; `EntityOrders.Order` fills any missing `[Required]` field from it before publishing, so the order on the wire stays COMPLETE (replay, logs, HTTP and AI senders see explicit args). Stage 2 (a replicated per-unit intent component read live by behaviours) is G3 — a larger question, decided separately | receiver-side fill now: needs a new descriptor + component id (AQ87 budget), adds hidden state to every order, and pre-empts G3 |
| **F8** *(replaced by the user 2026-10-13)* | blueprint parameters | ⭐ ruled: **no blueprint declares Parameters** — every kind names a params DTO through `ParamsDtoTypeId` (the compiler reads it: `BlueprintAsset.cs:36`, BP1689), a `.params.json` asset or a hand-written struct. Measured: 14 of 93 blueprints declare Parameters — 4 Behavior (`PlatoonHillAttackBp` 6, `DangerCrossingBp` 4, `Demo_MissionPlan` 3, `Demo_TaskChain` 2), 2 resolvers (`HsmResolverDemoResolver`, `T40Resolver`), 8 AiPrimitive actions / conditions (`ChannelMoveAndWaitDemo`, `ParamDemo`, `HsmDriveActivity`, `HsmFireActivity`, `HsmTwoRegionParamsDemo`, `GateConditionDemo` ×2 declarations, `HsmGuardDemo`). ⭐ ruled (*"All blyeprint types"*): all 14 convert — minus `PlatoonHillAttackBp`, which retires (P9) ⇒ 13. **Get All Parameters** (`Nodes.cs:235`, one data-out pin per declared Parameter today, used by 5 assets) is retargeted to one pin per FIELD of the named DTO. ⭐ ruled: **Get Parameter** (`Nodes.cs:218`, reads one declared Parameter by GUID; used by 3 assets: `HsmGuardDemo`, `DangerCrossingBp`, `PlatoonHillAttackBp`) **retires** — Get All Parameters with one pin connected says the same thing; those 3 graphs migrate. ⚠ the compiler must know the DTO's fields: a hand-written struct by reflection in the editor / Roslyn in the generator, a `.params.json` through `GeneratedTypeCatalog` (exists) | Get Parameter re-targeted to a field name (a second node for what one node already shows) · keeping `ParameterDecl` as a view of the DTO (the earlier F8 lean — two declarations of one shape) |
| **F9** *(user, 2026-10-13: "we might need a dto registry not just for params")* | one registry for EVERY authored data struct, not only params | measured: four separate type catalogues, one marker each — `[ParamsDto]` (`ParamsDtoAttribute.cs`), `[Order]`, `[BlackboardDtoStruct]` (editor variable types, 13 production files, `Fbt.Kernel/BlackboardAnnotations.cs:12`) and `[UnitMemory]` (`:37`, 1 shipped struct `FiringPositionMemory`). ⭐ lean: one base `DtoAttribute` carrying the origin (F1) that the purpose attributes derive from; ONE registry scans the base and records each entry's purposes; `[BlackboardDtoStruct]` retires into the base (any registered struct is a variable type). where it lives, measured: `Fbt.Kernel` references nothing, and `Hrot.Core` → `Fdp.Toolkits` → `Fbt.Kernel`; the kernel itself never uses either attribute (only their declaration file names them). ⇒ move `[BlackboardDtoStruct]` / `[UnitMemory]` out of the vendored kernel to the base attribute in `Fdp.Core` (referenced by `Fdp.Toolkits` and `Hrot.Core`) — a namespace move, by Roslyn | a registry per purpose (today: four scans, four pickers, none knows the source) |
| **F10** *(user: "squads might need to know their sectors where they fight as area of interest")* | where a squad's SECTOR lives | measured: an area is already an authored entity (a tactical graphic: `MapOverlayStyle`, picked as `EntityRef` + `[MapPickableEntity("tactical_graphics")]`, e.g. `PlatoonHillAttackParamsJsonDto.cs:45-46`); no sector / area-of-interest component exists (§13 inventory). ⭐ lean: the sector IS an area entity; WHICH area is a unit's sector is standing unit state read continually while it fights ⇒ it belongs in the G3 per-unit intent component (with target, objective, route), not only in a params field; until G3 is decided, a behaviour takes it as an `EntityRef` params field (works today). ⇒ sectors are the strongest case so far for G3's receiver-side, live-read stage | sector only as a params field forever (lost at the next order) · unit memory (behaviour-only: not replicated, not saved, invisible to the UI) |
| **F11** *(user, 2026-10-13: "propreties in param dtos are undesired")* | fields or properties in a params DTO | plain public FIELDS only. Measured: 21 hand-written DTO files hold 87 properties (mostly `Hrot.Core/MapDefinitions/Behavior/*ParamsJsonDto.cs`); the params parse already reads fields (B4a's T41 parses flat); `OrderMenu.PickOf` reads properties only (`OrderMenu.cs:79`). ⇒ a conformance rail rejects a property on a params DTO; the 21 files convert; every reader (`PickOf`, the schema extractor, `ComponentEditDrawer`, the registry) reads fields — ⚠ whether `DtoJsonSchemaExtractor` reads fields is not measured | keep both (two shapes every reader must handle) |
| **F12** *(user, 2026-10-13)* | JSON options | ⭐ ruled: one shared options instance, field-aware and case-insensitive. ⭐ It EXISTS: `Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed` (`IncludeFields`, `PropertyNameCaseInsensitive`, trailing commas, comments, frozen; its header already says *"All JSON serialisation in the platform must use one of these two singletons"*) — under-adopted: 42 production `new JsonSerializerOptions` measured. ⇒ every params / order JSON path (parse AND send) uses it; the remaining ad-hoc instances move to it or carry a one-line justification, and a rail lists the justified ones (an allow-list that may only shrink). ⭐ ruled (R-2007): enums are STRINGS in every JSON — `DefaultRelaxed`'s `StrictStringEnumConverter` (`FdpJsonOptionsRegistry.cs:77`) is the rule, not a caveat; any data that sends an enum as a number is CONVERTED, the converter is never relaxed. It also omits nulls on write — measure who relies on an explicit null | a params-only options instance (a third producer for one setting) |

### 13.3 F7 stage 1 — designations filled on the sender *(accepted 2026-10-13; build-state: BUILT `2026-10-13`, behaviors — P6, CE-2149; as-built at the end of this section)*

⚠ **Revised before the build (2026-10-13):** the first diagram had `EntityOrders` fill the designations. That contradicts this
section's own row *"HTTP and AI senders: unaffected"* — `EntityOrders.Order` IS the HTTP path (`DebugApiService.Orders.cs:27`). Built
on P5 (§13.11), the one place only operator gestures pass through is `OrderMenu.Draft` (one draft per unit: `MenuOrders.Begin`,
`RtsCommands.Gesture`) ⇒ the fill lives there and `EntityOrders` is unchanged.

```mermaid
classDiagram
  direction LR
  class OrderDesignations { <<NEW, Hrot.Common/Orders, world singleton id 368>> Set(unit, kind, value) · ClearAll(unit) · Lookup(world, map) }
  class DesignationKind { <<NEW enum>> Target · MapPoint · Route · Area }
  class OrderMenu { <<existing, CHANGED>> Draft(…, designation) fills after the context · KindOf(field) }
  class OrderField { <<existing>> Kind · Presets }
  class MenuOrders { <<existing, CHANGED>> Designate submenu handlers; drafts with the designation lookup }
  class RtsCommands { <<existing, CHANGED>> drafts with the designation lookup }
  class EntityOrders { <<existing, UNCHANGED>> the HTTP and AI path never sees designations }
  class ContextMenuProjectorGizmo { <<existing, CHANGED>> + Designate submenu where orders are offered }
  class DesignationOverlay { <<ui lane, P5b handoff U6>> draws each designation from its unit }
  OrderDesignations --> DesignationKind
  OrderMenu ..> OrderDesignations : lookup (unit, kind)
  OrderMenu ..> OrderField : KindOf
  MenuOrders ..> OrderDesignations : Set / ClearAll
  MenuOrders ..> OrderMenu
  RtsCommands ..> OrderMenu
  MenuOrders ..> EntityOrders
  RtsCommands ..> EntityOrders
  DesignationOverlay ..> OrderDesignations : reads
```

*What the picture shows that prose hid: designations never reach `EntityOrders`, the network or the brain — the operator's draft is
complete before it is sent, so every receiver, replay and log sees explicit arguments, and the HTTP / AI path cannot be affected.*

```mermaid
sequenceDiagram
  participant U as Operator
  participant M as MenuOrders
  participant D as OrderDesignations
  participant OM as OrderMenu
  participant O as EntityOrders
  U->>M: Designate > Set sector (unit menu)
  M->>M: PickEntityAsync(tactical_graphics)
  M->>D: Set(squad, Area, areaNetId)
  U->>M: order whose required Area field is unset
  M->>OM: Draft(order, [squad], context none, lookup)
  OM->>D: lookup(squad, Area) — alive? else dropped
  D-->>OM: areaNetId
  OM-->>M: draft complete
  M->>O: Order(squad, name, {Area: areaNetId})
```

```mermaid
graph TD
  MIP[MapInteractionPack<br/>every live map host] -->|registers, ticks each frame| MO[MenuOrders]
  MIP -->|sets the world singleton| OD[OrderDesignations]
  RTSG[RtsCommandGizmo] --> RTS[RtsCommands]
  CMP[ContextMenuProjectorGizmo<br/>builds the unit menu] -->|Designate submenu, ids 470-474| MO
  MO --> OD
  RTS --> OD
  MO --> EO[EntityOrders]
  RTS --> EO
  HTTP[DebugApiService<br/>POST /orders] --> EO
  OV[DesignationOverlay<br/>ui lane] -.->|not built yet| OD
  style OV stroke:#c00,stroke-dasharray: 5 5
```

*What the module picture shows: the HTTP box has no edge to `OrderDesignations` — by construction, not by convention. The dashed
overlay is the ui lane's (the main con of the idea is hidden state; until it is drawn, the menu is the only place a designation shows).*

| detail | ⭐ lean | why |
|---|---|---|
| the kinds | `Target` (an `EntityRef` field without a route / area preset), `MapPoint` (a `PickableGeoPoint`), `Route` (an `EntityRef` with `[MapPickableEntity("road_graphs")]`), `Area` (an `EntityRef` with `[MapPickableEntity("tactical_graphics")]` — a sector, F10) | the four the user named; each maps to a field TYPE + picker preset the registry already sees (measured: `road_graphs` ×2, `tactical_graphics` ×2) |
| which field a designation fills | a missing `[Required]` field of its kind, when the order has exactly ONE such missing field; explicit JSON first, then the gesture's context, then designations | two candidate fields ⇒ ambiguous ⇒ the order form opens instead (F6) |
| `[Required]` only, or optional fields too | `[Required]` only | an optional field keeps the behaviour's default; filling it silently would change behaviour nobody asked for |
| where it lives | a world singleton per station (component id 368), keyed by the unit's network id; not replicated, not saved | it is operator UI state, not entity state (R-136 binds entity state); stage 2 (G3) is where it becomes entity state |
| how it is set | the unit menu's **Designate** submenu: Set target… · Set point… · Set route… · Set sector… (one pick each, presets passed) · Clear | explicit gestures — no silent capture from the last order. ⚠ "a selection sets it for every selected unit" and the form's "remember" tick are the ui lane's (P5b) |
| visibility | drawn on the map from the unit while it is selected — ui lane (handoff U6) | the main con of the idea is hidden state; drawing it removes it |
| staleness | checked at draft: an entity no longer alive (or a deleted route / area) is dropped from the store and not filled ⇒ the pick or the form | a dead target must not silently become `0` |
| HTTP and AI senders | unaffected: they send explicit JSON through `EntityOrders`, which never reads designations | nothing downstream learns a new concept |

**P6 as built** *(2026-10-13, `CE-2149`; matches the revised diagrams)*: `Hrot.Common/Orders/OrderDesignations.cs` (`DesignationKind`
`Target · MapPoint · Route · Area`, component id 368, `IsLive` = exists and not killed — the CE-466 meaning for a target); `OrderMenu.Draft`
gained the `designation` lookup (fills only a one-unit draft); `MenuOrders` (Designate handlers, ids 470–474 in `GlobalActionIds`, the
lookup on every draft), `RtsCommands` (the lookup), `ContextMenuProjectorGizmo` (the Designate submenu, only on a unit that takes orders).
`EntityOrders` untouched. Rails: `OrderVocabularyTests` `CE2149_KindOf…`, `CE2149_Draft_Fills…`; `MenuOrdersTests`
`CE2149_ADesignatedTarget_LetsAttackGoWithoutAPick…`, `CE2149_AGoneTarget_IsDropped…`, `CE2149_TheUnitMenu_OffersDesignate` — red-proved
(fill disabled ⇒ 3 red). The overlay, multi-select and the form's remember tick: ui lane, handoff U6.

### 13.2 The work and the lanes *(lean)*

| # | item | lane | depends |
|---|---|---|---|
| P1 | F1 + F2 + F9: one `[Dto]` base (in `Fdp.Core`) with the origin (`AssetId` / caller file+line); `[ParamsDto]`, `[Order]`, `[UnitMemory]` derive from it; `[BlackboardDtoStruct]` retires; registry = one scan with purposes; `.params.json` gets `AssetId`, file name = `Name` enforced, the collision guard covers it; the rail | backend | — |
| P2 | F4: the three stale caches; quick reload refuses a changed DTO | backend | P1 |
| P3 | B3b-1: 14 allow-list entries (5 parameter-less blueprints → `NoParams`, `OperatorControl`, the 2 resolver behaviours, 6 fixtures) | backend | — |
| P4 | B3b-2 (F8) then delete `Role`, `StatefulSlotRole`, `StatefulSlotInfo.Role` (§5c re-measured) — allow-list empty | backend | P3 |
| P5 | F5 + F6 rule: `[Required]`, schema `required`, HTTP 400, the RTS fast path (gesture context + designations + defaults), `PickOf` over fields, presets passed, `GET /orders`; `MoveOrder.Location` / `AttackOrder.Target` marked | behaviors | P8 |
| P5b | F6 form: the modeless floating order form (`BehaviorParamsForm` over the order DTO), an entity source for the fuzzy `PickerWindow`, 3D map picking if absent. ⭐ **Separable by one seam P5 defines:** an `OrderDraft` (units, order name, the prefilled DTO JSON, the `[Required]` fields still missing) and `IOrderForm.Open(draft)` — P5 calls it when the fast path cannot send; the ui lane implements it; until then a stub reports "needs the order form" | ui | P5's seam |
| P8 | F11: params DTOs become plain fields (21 files, 87 properties), the rail, every reader over fields | backend | — |
| P9 | retire `PlatoonHillAttackBp` + `hill-attack-close-bp` without costing a feature (§13.5) | behaviors | — |
| P6 | F7 stage 1: the designations store + the Designate menu + the draft fill (§13.3) | behaviors (ui: the overlay, multi-select, the form's remember tick) | P5 |
| P7 | docs: the 6 high-risk rewrites + `OVERVIEW` box (behaviors); the remaining 15 known-rot lines + the 9 `[BehaviorContract]` mentions (any session) | behaviors leads | as each item lands |
| — | B4b editor, the struct editor | postponed (user) | — |

### 13.4 Docs that still state the old parameter rules *(sweep 2026-10-13; P7 works this list)*

⭐ Fix each when the item that retires its rule lands; a doc already marked SUPERSEDED / HISTORICAL is skipped.

| rank | doc (under `docs/`) | what it still says | fix |
|---|---|---|---|
| 1 | `blueprints/DESIGN_Parameter_Model.md` | §1 / §P.7: `Role=Input` is the parameter role; the DTO is a generated mirror; classification by section | known-rot now; rewrite §1 when B3b lands |
| 2 | `blueprints/Variables_Designer_Quickstart.md` | four kinds as Role + Scope; "set its Role to Input"; "never field-by-field" (CE-3182 allows `Params.walk`) | rewrite |
| 3 | `blueprints/Behavior_Parameter_Resolver_Detailed_Design.md` | role enum { Input, State } in §3.2, §4.1, the diagram | known-rot → this design §1 / §5c |
| 4 | `blueprints/EXPLAINER_Where_Parameters_And_State_Live.md` | "the authored DTO is an auto-generated mirror of the Input variables" | known-rot (predates B1 / B3a) |
| 5 | `blueprints/Blackboard_Authoring_Addendum_v3_ActionParamAuthoring.md` | binds a WHOLE DTO to one variable | known-rot (CE-3182) |
| 6 | `blueprints/GUIDE_Blueprint_Visual_Check.md` | sections "Inputs · Working State · Asset Globals" | rewrite the row |
| 7–8 | `designs/blueprint-finalize/ACTION-NODE-DESIGN.md` · `blueprints/Hsm_Parameters_And_Variables_OPENING_PROMPT.md` | whole-DTO binding · { Input, State } | STATUS block + known-rot · superseded-by this design |
| 9–16 | `blueprints/DESIGN_Variable_Details_And_Editing.md` · `DESIGN_Hsm_Storage_Model.md` · `DESIGN_Unified_Behaviour_Run.md` · `Architect_Question_76_…` · `DESIGN_Behavior_Action_Binding.md` · `DESIGN_Occurrence_Scoped_Storage.md` · `Variable_Model_Unification.md` · `Blackboard_Authoring_Detailed_Design.md` | `Role=Input` / `Role=State` vocabulary | a known-rot line each |
| 17–21 | `DESIGN_Decision_Layer.md` · `blueprints/DESIGN_Resolver_World_Reach.md` · `blueprints/RESUME_Hsm_Blueprint_Behaviour.md` · `blueprints/RESUME_START_HERE.md` · `blueprints/BTree_HSM_JSON_Persistence_Detailed_Design.md` | small mentions | low; a note each |
| + | `OVERVIEW_Behaviour_Building_Blocks.md` | the params box says "designed, not built" | refresh the box |
| + | `[BehaviorContract]` still current in: `UX/UX_Design.md`, `UX/UX_Requirements.md`, `UX/UX_Feature_Entity_Commanding.md`, `UX/UX_Golden_Path.md`, `designs/tactical-intent/DESIGN.md`, `designs/group-maneuvers/DESIGN_Squad_Tactics.md`, `designs/group-maneuvers/DESIGN_Squad_Wiring.md`, `projects/Hrot/Engine/Hrot.Core.md`, `blueprints/DESIGN_Entity_Reference.md` | replaced by `[Behavior(Params=…)]` (CE-2134) | one pass |

**P7 sweep 2026-10-13:** known-rot lines added (ranks 1, 3–5, 7–21; two docs with no STATUS block got a minimal one), ranks 2 and 6 corrected where already false (Quickstart's "never field-by-field"; the visual-check guide's BTree/HSM first section, now "Variables"), the `[BehaviorContract]` pass and the OVERVIEW box done; the Role / blueprint-Parameters rewrites wait for P4 (§13.10).
**P7 after P4 ⑦ (2026-10-13, behaviors):** rank 1 rewritten — `DESIGN_Parameter_Model.md` §1's Role/Scope rows and §3.1's labels now state
the derived working state (backend had already done §P.7); rank 2 rewritten by backend with CE-3193; rank 3's known-rot line now records
the retirement. The rank 4–21 known-rot lines stand: they name a vocabulary that is gone, which is what they say.

Already correct (leave): this design, `RULINGS.md` R-273..R-282 / R-2000..R-2003, AQ90, the orders resume / handoffs,
`DESIGN_Entity_Interactions.md`, `tools/ai-debug-mcp/SKILL.md`, `AI_DEV_GUIDE.md`, `HROT-PROGRAMMERS-GUIDE.md`, `TUTORIAL_Behaviour_Composition.md`.

### 13.5 P9 — retiring `PlatoonHillAttackBp` *(ruled 2026-10-13, R-2006; measured before deleting — R-137: unification may not cost a feature)*

| what depends on it | measured | what happens |
|---|---|---|
| the asset + its scenario | `Assets/Blueprints/Demos/HillAttack/PlatoonHillAttackBp.bp.json`, `scenarios/hill-attack-close-bp/` | deleted; the C# `PlatoonHillAttack` stays the hill attack |
| its own tests | `Hrot.Blueprints.Tests/Authoring/PlatoonHillAttackBpAuthoring(+Tests).cs`, `Hrot.SimHost.Tests/HillAttackBlueprintTests.cs`, the emit golden `Snapshots/Golden/Emit/PlatoonHillAttackBp.cs.txt`, `persistence-shape.txt`, the corpus counts in `GoldenCorpusTests` / `CorpusCanonicalisationTests`, the CE-2130 allow-list entry | deleted / counts moved, as a reported diff shape |
| ⚠ **five node kinds only it uses in the corpus**: `Cast`, `FlowForEach`, `GetTime`, `Not`, `SendIntent` | measured over all 93 `.bp.json`. 🔒 user: *"I do not want to lose tests and checks regarding the nodes"*. Per kind, what proves it today (`NodeCoverageTests.cs:600-660`): `Cast`, `Not`, `GetTime`, `SendIntent` each have their OWN full-Roslyn coverage fixture (`Inline/Cast` `:605`, `Inline/Not`, `Inline/GetTime`, `Inline/SendIntent`) — unaffected. ⛔ **`FlowForEach` is the gap**: its fixture is validate-only (stages 1–7; the generated loop references `UnitRosterOps`, which the coverage compile does not load) and its REAL-build compile and its RUNTIME run are proven ONLY by this asset and `HillAttackBlueprintTests` (`:655`) | ⭐ **built BEFORE the delete**: a small corpus behaviour blueprint `SubordinateForEachDemo` — `FlowForEach` over `UnitRoster` subordinates using `CurrentItem`, `CurrentIndex` and `Count`, one `SendIntent` (`MoveToLocation`) per member, with a `Cast`, a `Not` and a `GetTime` in the same graph — compiled by the real `Hrot.AI.Behaviors` generator (the corpus is the generator's glob), held by the corpus goldens, authored by a builder with a "the asset on disk is what the authoring builds" rail, and RUN by a SimHost rail (commander + N subordinates ⇒ exactly one intent per live subordinate, its X from the index). `NodeCoverageTests`' FlowForEach note is re-pointed to it. The hill-attack PARITY test (blueprint vs C# commander) retires with the asset — its subject is the asset, not a node |
| ⚠ **feature suites that use it as their SUBJECT** | `TheClusterAiDebugSurfaceAnswersTests` (live cluster: the trace and variables of a running BLUEPRINT behaviour, `:167-199`), `AGeneratedBehaviourAdvertisesItsManifestTests` (`:78`) | re-pointed to another blueprint BEHAVIOUR that runs in a scenario (e.g. `DangerCrossingBp` and its scenario twin), so the features keep their rails |
| ⚠ **its C# types are shared** | `HillAttackBlueprintTypes.cs`: `HillAttackSlot` (also `DtoDiagnosticMapper`, `EventSerializationHelperTests`), `HillAttackRunner` (also `BlueprintDebugSession`, `StructSizeResolverEnumTests`, `BlueprintTooltipTests`), `HillAttackPhase` (its tests only) | each kept, moved, or re-pointed per user — never deleted while something reads it |
| comments that cite it as the case that found a bug | `RootParamsAccess.cs:264`, `EmissionContext.cs:67`, `InstanceEmitter.cs:1228`, `BehaviorIngressSystemTests.cs:848` | kept as history (they record why the code is shaped so) |
| docs | `DESIGN_Hill_Attack_Blueprint_Behaviour.md`, AQ78, `DESIGN_Hill_Attack_Eqs_Migration.md`, `designs/hill-attack/DESIGN.md`, `DESIGN_Cluster_Ai_Debug_Surface.md`, the CE-464 tracker row | a RETIRED banner / known-rot naming R-2006; the debug-surface design names the new subject |

**P9 as built** *(2026-10-13, behaviors — two commits: the replacement first, the delete second)*:
- `SubordinateForEachDemo.bp.json` (`Assets/Blueprints/Samples/`), authored by `Hrot.Blueprints.Tests/Authoring/SubordinateForEachDemoAuthoring.cs`
  — the first `.bp.json` to name a params DTO (`NoParams`, R-2004). Beyond the plan it also carries the FIXED-LIST usages the
  hill-attack asset alone had (measured per node configuration, not only per kind): an enum list (`Slots`, `SubordinateSlot`) and a
  struct list (`Orders`, `SubordinateOrder`) written by `ListWrite` Clear / Resize / SetAt / Add, read by `ComponentItemGet`, walked
  by `ComponentForEach`, with Make / Break struct — and an enum-typed variable (`LastOrder : OrderKind`) for the debug-surface rails.
- The plain-data types are generic (`Hrot.AI.Behaviors/Brains/SubordinateForEachDemoTypes.cs`), replacing `HillAttackBlueprintTypes.cs`
  (user: *"lets convert rhem to more generic shape"*); `StructSizeResolverEnumTests` and `BlueprintTooltipTests` hold the new struct.
- Rails: `SubordinateForEachDemoAuthoringTests` (compiles with no diagnostic · carries the node usages · on disk = authoring) and
  `SubordinateForEachDemoTests` (SimHost: 3 subordinates ⇒ one order each with its index and the count, then one confirming order
  each read back through both lists, then it holds) — red-proved (slot check broken ⇒ 3 orders, not 6).
- Re-pointed: `TheClusterAiDebugSurfaceAnswersTests` (6/6 on the demo), `ABlueprintBehaviourAdvertisesItsParameters` →
  `DangerCrossingBp` (interim until backend P4), `NodeCoverageTests`' FlowForEach note, the CE-2130 allow-list (−1, 18 → 17).
- Deleted: the asset, `scenarios/hill-attack-close-bp/`, its authoring + tests, `HillAttackBlueprintTests` (the blueprint-vs-C# parity
  rail — its subject was the asset), its two goldens, `HillAttackBlueprintTypes.cs`. Code comments that cite it as the case that found
  a bug are kept as history. Docs: `DESIGN_Hill_Attack_Blueprint_Behaviour.md` and AQ78 → HISTORICAL; the EQS-migration, hill-attack
  and cluster-debug-surface designs carry a known-rot line.

### 13.6 P8 — params DTOs are plain public fields *(CE-3184; build-state: BUILT `2026-10-13`, backend)*

| claim | code — how it IS | design basis |
|---|---|---|
| the send side already writes params JSON with the field-aware options | ✅ every production `JsonSerializer` call on a params DTO passes `FdpJsonOptionsRegistry.DefaultRelaxed` (`SquadManeuverRunner.cs:398-419`, `HillAttackCommanderNodes.cs:157,480,744`, `DefendAreaMapper.cs:74`, the blueprint `ToJson` emit `StatementEmitter.cs:221`); `EntityOrders` builds its `JsonObject` by hand; the typed resolver reads with `BehaviorParams.JsonOptions` (= `DefaultRelaxed`, `BehaviorParams.cs:148`) | ✅ `BehaviorParams.JsonOptions` doc: "deliberately the SHARED registry" — ⇒ the "one shared options instance" the handoff leaned to ALREADY EXISTS; nothing new built |
| `DtoJsonSchemaExtractor` reads fields | ✅ `DtoJsonSchemaExtractor.cs:178-187` (properties, then fields) — the handoff's unmeasured ⚠ is answered | ✅ CE-224 |
| the other reflective readers read fields | ✅ `EntityRefRemap.cs:71-74`, `IntentContractPaletteEntries.PinnableMembers`, `BehaviorParamsForm` (`BehaviorParams.JsonOptions`) — ⛔ only `OrderMenu.PickOf` read properties alone | §13.1 F11 |

**As built.** 22 files, **102** auto-properties → fields *(the dispatch counted 87 in 21 files; the rail found `DangerCrossingParams`
too)*: the 20 `Hrot.Core/MapDefinitions/Behavior/**` DTOs (with the nested `CombatPostureAdvanceJsonDto`, `SquadDismountParamsJsonDto`),
`OrderDtos.cs`, `DangerAreaNodes.DangerCrossingParams`. Attributes (`[JsonPropertyName]`, `[JsonConverter]`, `[JsonIgnore(WhenWritingDefault)]`)
and initialisers moved unchanged. `OrderMenu.PickOf` reads fields (and still properties), skipping `[JsonIgnore]` members — ⚠ a cross-lane
edit to the behaviors lane's file, named in the commit. Four tests that deserialised with DEFAULT options now pass `BehaviorParams.JsonOptions`
(what production uses).

**R-2005 (steer 1, the shared options) against P8, measured:** every params / order JSON path, parse and send, already passes
`FdpJsonOptionsRegistry.DefaultRelaxed` (the table above) — nothing to switch. ⚠ The steer's warning (`StrictStringEnumConverter` reads enums
as STRINGS only): the params DTOs hold two enums (`RoadUse`, `StanceId`); every authored value across `scenarios/`, the assets, the tests and
the scripts is a string (`"Prone"`, `"StronglyPrefer"`, …), none a number — and the typed resolver already parses with these options. The
other ad-hoc `new JsonSerializerOptions` (42) are their own item, **CE-3187**.

**The one exemption, deliberately:** a `[JsonIgnore]` COMPUTED view — `MoveToLocationParamsJsonDto.PickableLocation`, the mission panel's
map-pick target over the `targetLat`/`targetLon` wire pair (`MissionPanelRegistryTests` binds `.PickableLocation`). It stores nothing, so it is
not the "bloat" R-2002 rules out; deleting it would remove the panel's map pick.

**Rail** (CE-2130's suite): `CE3184_ParamsDtosArePlainPublicFields_NeverProperties` walks every published DTO + every registry DTO + the
Hrot types their members hold; red-proved (`MoveOrder.Speed` back to `{ get; set; }` → fails naming it). Companion
`CE3184_TheRuleCatchesAPropertyAndExemptsAJsonIgnoredView`.

### 13.7 P1 — one `[Dto]` base, its origin, one registry *(CE-3185; build-state: BUILT `2026-10-13`, backend — as-built at the end of this section)*

```mermaid
classDiagram
  direction LR
  class DtoAttribute { <<NEW, Fdp.Core>> +SourceFile: string · +SourceLine: int · +AssetId: string? · ctor([CallerFilePath], [CallerLineNumber]) }
  class ParamsDtoAttribute { <<MOVED Hrot.Core → Fdp.Core>> ~~DefaultJson~~ retired R-3002 }
  class UnitMemoryAttribute { <<MOVED Fbt.Kernel → Fdp.Core>> }
  class OrderAttribute { <<existing, Hrot.Core>> +Name · +Gesture }
  class BlackboardDtoStructAttribute { <<RETIRED → [Dto]>> }
  class ParamsDtoRegistry { <<existing, Hrot.Core, CHANGED>> +Behaviors · +Dtos (params purpose) · +All (every [Dto]) · +TryGetDto(Type) }
  class ParamsDtoInfo { <<existing record, CHANGED>> +Type · +Purposes · +OrderName · +BehaviorNames · +Origin }
  class DtoOrigin { <<NEW record struct, Hrot.Core>> +SourceFile · +Line · +AssetId · +IsAsset }
  class DtoPurpose { <<NEW flags>> Variable · Params · Order · UnitMemory }
  class ParamsDtoEmitCore { <<existing, CHANGED>> emits AssetId · checks file name = Name }
  class BlackboardTypeChoiceBuilder { <<existing, CHANGED>> lists [Dto] value types }
  DtoAttribute <|-- ParamsDtoAttribute
  DtoAttribute <|-- UnitMemoryAttribute
  DtoAttribute <|-- OrderAttribute
  ParamsDtoRegistry *-- "many" ParamsDtoInfo
  ParamsDtoInfo *-- DtoOrigin
  ParamsDtoInfo ..> DtoPurpose
  ParamsDtoRegistry ..> DtoAttribute : one scan
  ParamsDtoEmitCore ..> ParamsDtoAttribute : emits AssetId
  BlackboardTypeChoiceBuilder ..> DtoAttribute : predicate
```

*What the picture shows that prose hid: `ParamsDtoAttribute` must leave `Hrot.Core` — `ThreatCountParams` (`Fdp.Toolkits`) is named by an asset
and cannot see `Hrot.Core`, so the attribute every params DTO must carry has to live where `Fdp.Toolkits` sees it. `OrderAttribute` stays an
Hrot concept and derives across the assembly line.*

```mermaid
sequenceDiagram
  participant C as caller (CgfBehaviorSetup / OrderMenu / BehaviorCatalog / type picker)
  participant R as ParamsDtoRegistry.Default
  participant A as each loaded assembly
  C->>R: Default
  R->>R: load KnownBehaviourAssemblies
  loop assemblies that reference Fdp.Core or Hrot.Core (latest copy per name)
    R->>A: [Behavior] on assembly / types / methods
    R->>A: types carrying a DtoAttribute (any derived)
    A-->>R: purposes (Params / Order / UnitMemory / Variable) + origin (file:line or AssetId)
  end
  R->>R: two [ParamsDto] types, one simple name ⇒ THROW (load error)
  R-->>C: Behaviors · Dtos (Params purpose) · All
```

```mermaid
graph TD
  FC["Fdp.Core<br/>DtoAttribute · ParamsDtoAttribute · UnitMemoryAttribute"]
  FT["Fdp.Toolkits<br/>ThreatCountParams [ParamsDto]"]
  HC["Hrot.Core<br/>OrderAttribute · ParamsDtoRegistry · the *ParamsJsonDto"]
  AI["Hrot.AI.Behaviors<br/>order DTOs · asset DTOs · generated [ParamsDto(AssetId)]"]
  GEN["Hrot.AiEditor.Generators (netstandard2.0)<br/>emits [ParamsDto(AssetId=…)] as TEXT"]
  CGF["CgfBehaviorSetup.LoadFromAiAssembly — at CGF load"]
  MENU["OrderMenu.Orders — first menu build"]
  PICK["BlackboardTypeChoiceBuilder — editor type picker"]
  FT --> FC
  HC --> FC
  AI --> HC
  GEN -. "names by FQN string" .-> FC
  CGF --> HC
  MENU --> HC
  PICK --> FC
```

*Who calls it: nobody per frame — the scan runs on first use (CGF load, the first menu build, the editor's type picker) and is cached until
an assembly loads.*

| # | decision | ⭐ lean (building on it) | rejected |
|---|---|---|---|
| P1-a | the base's home | `Fdp.Core`, namespace `Fdp.Core` (beside `BirthCriticalAttribute` and the other engine attributes) — the one assembly `Fdp.Toolkits`, `Hrot.Core` and the editor all see (`Fbt.Kernel` references nothing) | `Fbt.Kernel` (vendored; the kernel never reads them) · `Hrot.Core` (`Fdp.Toolkits` cannot see it) |
| P1-b | `[ParamsDto]`'s home | moves to `Fdp.Core` with the base | stays in `Hrot.Core` — `ThreatCountParams` could never carry it |
| P1-c | does `[Order]` also need `[ParamsDto]` | no — `[Order]` implies the Params purpose (an order DTO IS a params DTO, R-277) | both attributes on every order DTO (two markers for one fact) |
| P1-d | `[BlackboardDtoStruct]` | retires; its 3 readers test `DtoAttribute` (a derived attribute matches) ⇒ every registered struct is a variable type (F9) | keep it as a fifth purpose (a marker that says what `[Dto]` already says) |
| P1-e | origin of a generated DTO | `AssetId` set ⇒ the origin is the asset; the caller file is then the generated `.g.cs` and is ignored | carry both (the generated file is not where a human edits it) |
| P1-f | a `.params.json` with no `AssetId`, or file name ≠ `Name` | generator ERROR diagnostics (`PARAMS0002`, `PARAMS0003`) | warnings (the identity would silently drift) |
| P1-g | "open the asset" in this slice | the registry entry carries the `AssetId`; ⚠ **no catalog contributor for `.params.json` is built** — `AssetCatalog` holds editable documents, and the params asset's editor is B4b (postponed by the user). A file-scan locator `ParamsDtoJson.FindByAssetId(root, id)` answers the lookup until then | a read-only catalog contributor now (a new `AssetKind`, ripples into the browser and asset tokens — ui-lane surfaces — for an asset nobody can edit yet) |
| P1-h | the rail "a behaviour's DTO lacks `[ParamsDto]`" | over every PUBLISHED DTO of the production registry (generated mirrors excepted until P3/P4 retire them) — a rail, not a load error (a test fixture would throw) | a load error |

**As built** *(2026-10-13)* — matches the diagrams, with these deviations and findings:
- `DtoAttribute`, `ParamsDtoAttribute`, `UnitMemoryAttribute` in `FDP/Engine/Fdp.Core/DtoAttribute.cs` (namespace `Fdp.Core`); the `Hrot.Core`
  `ParamsDtoAttribute.cs` is deleted; `Fbt.Kernel/BlackboardAnnotations.cs` keeps only the two parameter-access attributes. `[BlackboardDtoStruct]`'s
  three readers (`BlackboardTypeChoiceBuilder`, `ISharedStructTypeProvider`, `BlackboardFieldClassifier`) test `DtoAttribute` on VALUE types; its
  three declarations became `[Dto]` (`CustomEventDemoEvents`) or were dropped (the order DTOs — `[Order]` is a `[Dto]`). The method name
  `DiscoverBlackboardDtoStructTypes` is unchanged (a rename is Roslyn work, not part of this item). `UnitMemoryParams.AttributeName` = `Fdp.Core.UnitMemoryAttribute`.
- `[ParamsDto]` added to 29 DTOs: the 21 `*ParamsJsonDto`, the 2 intent DTOs, `NoParams`, `DangerCrossingParams`, `EqsTacticsParams`,
  `PlatoonHillAttackParams`, `HullDownAttackParams`, `ThreatCountParams` (`Fdp.Toolkits`) — and `CgfNodes.JoinFormationParams`, found by the rail.
- ⚠ **Deviation:** the generator reports the two new asset errors (no `AssetId`; file name ≠ `Name`) under its existing single id `PARAMS0001`
  with distinct messages, not as `PARAMS0002` / `PARAMS0003` — the generator's one-descriptor rule (RS2008) is kept.
- ⚠ **Deviation (P1-g, as designed):** no catalog contributor; `ParamsDtoJson.FindByAssetId(root, id)` is the locator.
- ⚠ **Found, fixed in place:** CE-2130's `IsGeneratedMirror` could not see an HSM's Inputs mirror (`Hrot.AI.Behaviors.Machines.<A>_<A>_Blackboard`)
  ⇒ `HsmChannelE2E`, `HsmCuratedBindingDemo`, `HsmPolledGuardDemo`, `HsmVariableShowcase` always broke P2 unlisted. The test now sees them; they are
  listed for P3 with a note (not new violations).
- ⚠ **Found, fixed:** `ParamsDtoRegistry.Default` scanned while holding its lock, and its `AssemblyLoad` hook takes the same lock. With the scan
  widened to every `Fdp.Core` referencer a `Hrot.Presentation.Tests` run hung 17 min (not reproduced; suspected, not proven). The scan now runs
  outside the lock; a generation counter keeps a scan that raced a load from being cached. Presentation then ran 124/0 three times in a row.
- Rails: `CE3185_EveryPublishedParamsDto_CarriesParamsDto` (CE-2130's suite; red on first run, naming the 4 HSM mirrors + `JoinFormationParams`),
  `CE3185_TheRegistryRecordsEachDtosOrigin_AssetOrSourceLine` (SimHost), `CE3185_OneScan_RecordsPurposesAndOrigin` and
  `CE3185_TwoParamsDtos_OneSimpleName_AreRefused` (Core; the clash twin lives in a dynamic assembly — a static twin made every scan of the test
  assembly throw, 9 reds), `CE3185_FindByAssetId_LocatesTheAsset_WhereverItMoved` + two invalid-asset cases (generator), the collision guard's
  `.params.json` cases.

### 13.8 P2 — no stale DTO type after a rebuild *(CE-3186; build-state: BUILT `2026-10-13`, backend — as-built at the end of this section)*

| claim | code — how it IS | design basis |
|---|---|---|
| a full rebuild reaches a running editor / CGF as a NEW COPY of the AI assembly, scanned into a staging registry and merged | ✅ `Fdp.Toolkit.Behavior.AiHotReloadCoordinator.ApplyReload` (`:332` scan, `:339` `MergeFrom`) — used by CGF (`CgfSubsystem.cs:2787`) and the editor's quick-reload service (`EditorSubsystem.cs:4629`); `Hrot.Editor.AiHotReloadCoordinator` (`:301`, `:362`) — the editor's file watcher | ✅ `DESIGN_Unified_Behaviour_Run` hot reload; R-2001 |
| ⚠ the merge puts the OLD copy's DTO back | ✅ `BehaviorRegistry.MergeFrom` (`:899-936`) copies the staging declarations first (empty — nobody binds the staging registry) and then sets `def.JsonParamsDtoType` from the LIVE map, bound once at CGF load (`CgfBehaviorSetup.cs:64`) from the old copy | ⛔ no doc covers a DTO changing (§13 inventory) |
| the type helper returns the FIRST copy | ✅ `BlackboardTypeHelper.ResolveClrType` walks `GetAssemblies()` in load order and returns the first hit (`:64-87`) | — |
| the intent palette is cached forever | ✅ `ReflectionIntentContractProvider._cached ??=` (`IntentContractPaletteEntries.cs:31`); `ParamsDtoRegistry.Default` itself IS invalidated on an assembly load (`ParamsDtoRegistry.cs`, `AssemblyLoad` hook) | — |
| quick reload compiles ONE asset against the loaded DTO types | ✅ `AiAssetReload.ReloadBTree` / `ReloadHsm` (`:99-124`) emit topology + bridge only; the DTO is named by FQN (`typeof(global::X)`) | ✅ R-2001: a DTO change needs a full rebuild |

```mermaid
sequenceDiagram
  participant W as file watcher (full rebuild)
  participant C as AiHotReloadCoordinator (Fdp / Hrot.Editor)
  participant S as staging BehaviorRegistry
  participant L as live BehaviorRegistry
  W->>C: new copy of Hrot.AI.Behaviors loaded
  C->>S: BlueprintRegistrarScanner.Scan(newCopy)
  Note over C,S: NEW (Hrot.Editor coordinator) — BindJsonParamsDtoTypes(S, ParamsDtoRegistry.Pinning(newCopy))
  C->>L: MergeFrom(S)
  Note over L: NEW — every declared DTO type is re-based to its LATEST loaded copy (same assembly name, same FullName) before it is applied
  L-->>C: definitions carry the new copy's DTO types
```

```mermaid
classDiagram
  class BehaviorRegistry { <<existing, Fdp.Toolkits, CHANGED>> MergeFrom(source) · LatestCopyOf(Type) NEW }
  class BlackboardTypeHelper { <<existing, CHANGED>> ResolveClrType — the LAST loaded match }
  class ReflectionIntentContractProvider { <<existing, CHANGED>> cache keyed by the ParamsDtoRegistry.Default instance }
  class AiAssetReload { <<existing, CHANGED>> ReloadBTree / ReloadHsm refuse a stale params DTO }
  class ParamsDtoStaleness { <<NEW, Hrot.AiEditor.Persistence>> Check(typeId, loadedType, assetRoot) → null | "full rebuild needed" }
  AiAssetReload ..> ParamsDtoStaleness
  ParamsDtoStaleness ..> ParamsDtoJson : FindByAssetId
```

*What the picture shows that prose hid: the stale type is not cached by the hot-reload coordinators at all — it is re-applied by
`MergeFrom` from the declaration map the CGF loader filled once. One re-base inside `MergeFrom` fixes both coordinators (CGF's cannot see
`Hrot.Core`); the editor's, which can, also rebinds from the new copy so a RETARGETED declaration (`Params = typeof(OtherDto)`) lands too.*

| # | decision | ⭐ lean | rejected |
|---|---|---|---|
| P2-a | where the re-base lives | `BehaviorRegistry.MergeFrom` (`Fdp.Toolkits`) — one place both coordinators pass through; `LatestCopyOf(t)` = the same `FullName` in the last-loaded assembly of `t`'s name | a hook on the Fdp coordinator (an API for one caller) · a second rebind in each coordinator only (CGF's cannot reach `Hrot.Core`) |
| P2-b | how quick reload detects a changed DTO | a GENERATED DTO (`[ParamsDto(AssetId)]`) is compared field by field (name + type id) with its `.params.json` on disk; a mismatch refuses with "full rebuild needed" before compiling. A hand-written DTO cannot change without a build, which IS the full rebuild | compare a layout hash re-emitted by the generator (needs the generator in the editor process; the field list says the same) · compile the DTO in quick reload (rejected by the user, R-2001) |
| P2-c | the palette cache | recomputed when `ParamsDtoRegistry.Default` is a different instance (the registry already drops itself on every assembly load) | an `AssemblyLoad` hook of its own (a second invalidation rule) |

**As built** *(2026-10-13)* — matches the diagrams:
- `BehaviorRegistry.LatestCopyOf(Type)` (public, `Fdp.Toolkits`) + the re-base loop at the top of `MergeFrom`. ⚠ It does NOT skip dynamic
  assemblies (a real reload copy is not dynamic; the rails need a dynamic twin — see below).
- `Hrot.Editor.AiHotReloadCoordinator` (the file-watcher path) binds the staging registry from `ParamsDtoRegistry.Pinning(<the new copy>)`
  before `MergeFrom`. ⚠ Its `ApplyQuickReload` path is left alone: a quick reload compiles one asset and no DTO, so there is nothing to rebind.
- `BlackboardTypeHelper.ResolveClrType` walks the loaded assemblies LAST-to-first. `ReflectionIntentContractProvider` recomputes when
  `ParamsDtoRegistry.Default` is a new instance.
- ⚠ **Deviation (home):** the refusal is `Hrot.Editor.AiShared.Documents.ParamsDtoStaleness` (not `Hrot.AiEditor.Persistence`, which is
  `netstandard2.0` and has no type helper); `AiAssetReload.ReloadBTree` / `ReloadHsm` call it before emitting. ⚠ **Not covered:** the blueprint
  arm — its compile runs inside `Hrot.Blueprints.Editor` and no `.bp.json` names a generated DTO yet (P4 changes that; the check is one call).
- Rails: `CE3186_LatestCopyOf_IsTheNewestLoadedCopy`, `CE3186_MergeFrom_AfterARebuild_PublishesTheNewCopysDto` (`BehaviorRegistryTests`, the
  feature's suite; red-proved by removing the re-base), `CE3186_ResolveClrType_AnswersTheNewestCopy`, `CE3186_AnUnchangedGeneratedDto_IsNotRefused`,
  `CE3186_AChangedGeneratedDto_IsRefused_FullRebuildNeeded`, `CE3186_AHandWrittenDto_OrNoDto_IsNeverRefused` (`ParamsDtoStalenessTests`). ⚠ The
  "rebuilt copy" is a minimal DYNAMIC assembly with the same name and one type: a second real copy of a test assembly would make every
  scanner that walks the loaded assemblies see its fixtures twice (CE-3180).


### 13.9 P3 — B3b-1, the allow-list entries that need no Parameters *(CE-2135; build-state: BUILT `2026-10-13`, backend)*

**Measured per entry** (read-only sweep: every caller of each behaviour, scenarios / C# / scripts / assets): **12** convert to `NoParams`
with no caller change — the 5 parameter-less blueprints (`BlueprintBehaviourDemo`, `Demo_Advance`, `Demo_Engage`, `Demo_Retreat`,
`Demo_TakeCover`: `"ParamsDtoTypeId"` after `Primitive`, where the serializer writes it), `OperatorControl` (the possession sends `"{}"`;
`[Behavior(Params = typeof(NoParams))]` + a `[BehaviorResolver]` clearing `Control` — the `Disembark` shape), and `T10`, `T35`, `T39`,
`BTreeCuratedBindingDemo`, `HsmCuratedBindingDemo`, `HsmPolledGuardDemo` (only `""` / `"{}"` callers; the B3a precedent: one top-level line,
the variables untouched and now plain). The two v1 migration fixtures of converted assets (`T35`, `HsmPolledGuardDemo`) got the same line.

⚠ **Deviation — 6 entries moved to P4**, each for a measured reason: `T20` (a caller sends `{"cursorB":{"Limit":…}}` — it needs a named
DTO), `HsmChannelE2E` (its scenario sends keyed JSON, and its variables are AiPrimitive blueprints' generated `Params`, which P4 changes),
`HsmResolverDemo` / `T40` (their resolver blueprints declare Parameters — P4 §13.10 P4-e), and `T09` / `HsmVariableShowcase` (no caller, but
the legacy Inputs path's own rails pin them — `AGeneratedBehaviourAdvertisesItsManifestTests`, `HsmGoldenCorpusTests`; they are rewritten once,
when P4 deletes that path, not twice). Allow-list 22 → 10 (with the 4 HSMs CE-3185 found and `PlatoonHillAttackBp`, retiring in P9).

**Goldens** (regenerated, `AI_REGENERATE_SNAPSHOTS` / `BLUEPRINT_REGENERATE_SNAPSHOTS`; diff shape): 6 AI registrars lose the Input-overlay
switch for `RequireNoStoredFields` + `JsonParamsDtoType = NoParams` (−29 to −41 lines each), `HsmCuratedBindingDemo` +1; 5 blueprint emits +2 lines
each (the same two lines); 3 persistence-shape hash files move (8 / 4 / 10 lines). Gates: Generators 431/0 (twice), Editor DebugApi 73/0,
Fdp.Toolkits tick arms + possession 85/0, SimHost 16/0, Blueprints 4203/2 — the 2 reds are in files this item does not touch
(`ViewsAreUnreadTests` flags `Stage2_Validate.cs:2835`, CE-2133's BP1689 rule, which P4 rewrites; `CatalogTests` AimAndFire pins 4 vs 8 — the
channel-command catalog). ⚠ Not re-run at the base sha.

### 13.10 P4 — no blueprint declares Parameters; every kind names a params DTO *(CE-2135 B3b-2; R-2004, steers 1–2; build-state: BUILT `2026-10-13`, backend — steps ①–⑦ built (⑦ = CE-3193), as-built at the end of this section; the editor gaps under "Not yet" closed by CE-1061 except U5b)*

**INVENTORY** *(read-only sweep 2026-10-13 + grep; file:line in the CE-2135 report)*: `ParameterDecl` (`Declarations.cs:16`) is ALSO the
element type of graph Inputs / Outputs, custom-event and dispatcher parameters ⇒ only its use as a blueprint **Parameter declaration kind**
retires, not the type. 12 shipped `.bp.json` declare Parameters (after `PlatoonHillAttackBp` retires, P9): Behavior `Demo_MissionPlan` (3),
`Demo_TaskChain` (2), `DangerCrossingBp` (4); AiPrimitive `ChannelMoveAndWaitDemo` (2), `GateConditionDemo` (1), `ParamDemo` (3),
`HsmDriveActivity` (2), `HsmFireActivity` (1), `HsmGuardDemo` (1), `HsmTwoRegionParamsDemo` (1); resolvers `HsmResolverDemoResolver` (1),
`T40Resolver` (1). Get Parameter: 2 graphs (`HsmGuardDemo`, `DangerCrossingBp`). The pin builder (`Stage0_Rehydrate.EnrichGetAllParametersPins`
`:340`, editor twin `NodePinSchema.cs:962`), the IR (`IrOp_ReadParam`, `Stage5_Schedule.cs:2979`), the `Params` struct (`AiPrimitiveEmitter.cs:88`,
`InstanceEmitter.cs:401`, `LibraryEmitter.cs:231`) and the legacy parse (`ParseParams`, flat, keyed by Parameter name) all read `asset.Parameters`.
The AiPrimitive hosts bind the generated `{Name}_{Id:X8}_Bp+Params` by NAME (`BTreeMethodCompatibilityValidator.cs:373`) and size it from the
`.bp.json` Parameters (`GeneratedBlueprintSchemaCatalog.TryResolveParamsSize`).

```mermaid
classDiagram
  direction LR
  class BlueprintAsset { <<existing>> +ParamsDtoTypeId · +Parameters (a VIEW, now synthesized) }
  class ParamsDtoFields { <<NEW, Hrot.Blueprints.Compiler>> +Materialize(asset, source) · synthesizes one Parameter per DTO field }
  class IParamsDtoFieldSource { <<NEW>> +TryGetFields(typeId) → (Name, TypeId)[] — DefaultJson dropped, CE-3194 }
  class ReflectionFieldSource { <<NEW, editor / in-process>> loaded type's public fields (defaults: new T(), CE-3194) }
  class RoslynFieldSource { <<NEW, Hrot.AiEditor.Generators>> ITypeSymbol fields; a .params.json via GeneratedTypeCatalog }
  class CompileOptions { <<existing, CHANGED>> +ParamsDtoFields: IParamsDtoFieldSource? }
  class V_ParamsDtoRules { <<existing, CHANGED>> BP1689: any kind may name a DTO; a declared Parameter is an error }
  class GetParameterNode { <<RETIRED>> }
  class GetAllParametersNode { <<existing>> one pin per (synthesized) Parameter = per DTO field }
  class GeneratedBlueprintSchemaCatalog { <<existing, CHANGED>> Params size + names from the DTO's fields }
  class ResolverBpClass { <<generated, CHANGED>> +PublishedParams : Type }
  class BTreeBridgeEmitCore { <<existing, CHANGED>> host JsonParamsDtoType = Resolver.PublishedParams }
  IParamsDtoFieldSource <|.. ReflectionFieldSource
  IParamsDtoFieldSource <|.. RoslynFieldSource
  CompileOptions o-- IParamsDtoFieldSource
  ParamsDtoFields ..> IParamsDtoFieldSource
  ParamsDtoFields ..> BlueprintAsset : fills Parameters
  GetAllParametersNode ..> BlueprintAsset : Parameters
  RoslynFieldSource ..> GeneratedBlueprintSchemaCatalog : one Roslyn walk (ParamsDtoFieldsOf)
  BTreeBridgeEmitCore ..> ResolverBpClass : reads PublishedParams
```

*What the picture shows that prose hid: nothing DOWNSTREAM of `asset.Parameters` changes. The DTO's fields are materialized as the
Parameter view at load (editor) and at Stage 0 (compiler); the `Params` struct, the flat parse, `IrOp_ReadParam`, Get All Parameters' pins and
the AiPrimitive hosts' `_Bp+Params` binding keep working because the generated `Params` still has the same names, types and order — now
the DTO's. ⇒ the AiPrimitive conversion needs the DTO only (steer 1's stop condition does not trigger).*

```mermaid
sequenceDiagram
  participant G as BlueprintIncrementalGenerator / editor compile
  participant F as ParamsDtoFields
  participant S as field source (Roslyn / reflection)
  participant C as Stage0 → … → emitters
  G->>F: Materialize(asset, source) — asset.ParamsDtoTypeId = X
  F->>S: TryGetFields(X)
  S-->>F: (Name, TypeId) per public field, in order — CE-3194 dropped DefaultJson
  F->>F: Parameters := one ParameterDecl per field (Id = deterministic from asset + name)
  F-->>G: asset (no Parameter is STORED in the file)
  G->>C: compile — Params struct, flat ParseParams, pins, ReadParam unchanged
  C-->>G: JsonParamsDtoType = X (the published contract)
```

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| P4-a | how the compiler learns the DTO's fields | a field source on `CompileOptions` (generator: Roslyn symbol fields, or a `.params.json` through `GeneratedTypeCatalog`); null ⇒ reflection over loaded assemblies (the editor / in-process path) — the `ClrSignatureResolver` / `StructSizeOracle` precedent | a fields list stored in the `.bp.json` (a second declaration of the DTO's shape — what R-2004 retires) |
| P4-b | how the rest of the compiler sees them | synthesized Parameters (deterministic ids) — every reader keeps reading `asset.Parameters` | teach each reader about the DTO (5 emitters + 2 pin builders + IR + layout: the blast radius for nothing) |
| P4-c ⛔ **REVERSED by R-3002 (§13.10a, CE-3194): defaults are C# INITIALISERS, read at run time by `new T()` — the build-time view never needs them** | defaults | `[ParamsDto(DefaultJson)]` per field, for hand-written AND generated DTOs, read the same way by both sources | C# initializers (Roslyn sees only constants; reflection sees all ⇒ the two compilers would disagree) |
| P4-d | the AiPrimitive hosts | unchanged: the generated `_Bp+Params` still mirrors the DTO's fields, names and order; the generator's size prediction reads the DTO's fields | hosts bind the DTO type directly (every host asset's variable type changes — a second migration) |
| P4-e | resolvers | the resolver blueprint names the DTO; its `Params` is synthesized; the host behaviour publishes the resolver's DTO (`JsonParamsDtoType`) | keep publishing `{Resolver}_Bp+Params` (the CE-2130 mirror the rule forbids) |
| P4-f | Get Parameter | retires (steer 2); its 2 graphs move to Get All Parameters (links re-pointed by pin name) | migrate-on-load of old files (no shipped file needs it after the 2 are rewritten) |
| P4-g | where the DTOs come from | hand-written C# structs beside the behaviour (the user: "no problem writing dto class in csharp"); `DangerCrossingBp` names `DangerCrossingParams`, its C# twin's contract — ONE contract for both | `.params.json` assets for all 12 (fine, but the C# twin already has the DTO) |
| P4-h | order | ① field source + materialize + BP1689 + emit (rails) → ② 3 behaviours → ③ 7 AiPrimitives (+ their hosts' goldens) → ④ 2 resolvers (+ HsmResolverDemo, T40) → ⑤ Get Parameter retires → ⑥ the legacy BTree / HSM Inputs (T09, T20, HsmVariableShowcase, HsmChannelE2E) → ⑦ delete `Role`, `StatefulSlotInfo.Role`, `StatefulSlotRole`; the allow-list ends EMPTY | one big bang (no red-proof per step) |

**P4 as built — steps ① ②** *(2026-10-13, backend; the design above held, deviations below)*:
- **① field source + materializer** — `ParamsDtoFields` (`Hrot.Blueprints.Compiler/Compiler/ParamsDtoFields.cs`): `Materialize` runs in
  `BlueprintCompiler.Compile` on the compiler's OWN store copy, after the store copy and before Stage 0, so the caller's asset never gains
  the made Parameters (rail: `CE2135_AMisplacedParamsDto_IsBP1689` checks `ok.Parameters` stays empty). The made ids are
  `ParamsDtoFields.ParameterId(assetId, field)` — PINNED by `CE2135_TheMadeParameterId_IsPinned`, because a converted file references them
  (a task's `ParamsVariable`, a `GetParameter`'s `ParameterId`). Sources: `ReflectionParamsDtoFieldSource` (the default — last-loaded copy
  wins, R-2001; loads the referenced closure once when a DTO's assembly is not loaded yet) and the generator's `RoslynParamsDtoFieldSource`
  (`CompileOptions.ParamsDtoFields`), which reads a hand-written DTO from the semantic model or a sibling `.params.json` through the
  shared `GeneratedTypeCatalog`. ⭐ ONE Roslyn field walk: `GeneratedBlueprintSchemaCatalog.ParamsDtoFieldsOf` — the generator's field
  source and the AiPrimitive hosts' `_Bp+Params` size path both read it (public instance fields, `[JsonIgnore]` dropped, `FullName`
  spelling — the reflection twin applies the same filter).
- ⚠ **Deviation — BP1689 lives in ONE place**: `V_ParamsDtoRules` (Stage 2), not the materializer, because `BlueprintCompiler.Validate`
  runs Stage 2 on the RAW asset without materializing. The materializer reports only "not a known type". `ParamsDtoFields.HasParams`
  is the one predicate both use (Behavior, AiPrimitive, a Library with a `ResolverSubject`) — measured: materializing on a plain
  Library first raised BP1011 ("a library declares nothing") and hid BP1689.
- **emit** — `InstanceEmitter`'s CE-2133 B1 branch (one Parameter whose type IS the DTO, `OverlayFlat`) is deleted: a named DTO's fields
  are the Parameters, so the ordinary keyed `ParseParams` reads the JSON flat; a field-less DTO (`NoParams`) keeps `RequireNoStoredFields`.
  Rail `CE2135_ANamedParamsDto_ItsFieldsAreTheParameters_AndItsJsonLandsFlat` reads the block back AS the DTO (layout identity).
- **editor twin** — `NodePinSchema.GetAllParametersPins` reads `ParamsDtoFields.ParametersOf(asset)` (declared, else the DTO's fields),
  so the canvas shows the pins the build will have.
- **② three behaviours** — `Demo_MissionPlan` → `DemoMissionPlanParams`, `Demo_TaskChain` → `DemoTaskChainParams`
  (`Hrot.AI.Behaviors/Brains/DemoMissionParams.cs`), `DangerCrossingBp` → `DangerCrossingParams` (its C# twin's contract, now with
  `DefaultJson` = the initializers' values — ⛔ attribute removed by CE-3194, the initialisers alone are the default). Converted by a text-level script (declarations removed, `ParamsDtoTypeId` before
  `Declarations`, every old Parameter id re-pointed to the made id), then the corpus canonicaliser; the JSON callers send is
  unchanged. CE-2130 allow-list −3. ⭐ **Golden movement, measured: ONE line per asset** — `JsonParamsDtoType` names the DTO instead of
  `_Bp.Params`; the `Params` struct, the parse and the IR are byte-identical and Tier 1 did not move (P4-b's claim, confirmed).
- ⚠ **Every pipeline copy materializes** — `GoldenCorpus.Compile` (the golden harness runs the stages itself) calls `Materialize`
  before Stage 0 as `Compile` does; measured: without it the harness and the real compiler disagreed on `StructureHash` for the three
  converted assets (`HarnessPipelineMatchesTheRealCompiler`). A future second pipeline must do the same.
- **③ seven AiPrimitives** *(2026-10-13)* — `ChannelMoveAndWaitDemo`, `GateConditionDemo`, `ParamDemo`, `HsmDriveActivity`, `HsmFireActivity`,
  `HsmGuardDemo`, `HsmTwoRegionParamsDemo` name hand-written DTOs (`Hrot.AI.Behaviors/Brains/BlueprintDemoParams.cs`, each mirroring its
  former Parameters and defaults). ⭐ **Golden movement, measured: NONE in code** — every AiPrimitive emit golden and every BTree/HSM host
  golden is byte-identical (only the corpus file hashes in `persistence-shape.txt` moved): the hosts' `_Bp+Params` binding and size are
  unchanged (P4-d confirmed). `HsmGuardDemo`'s Get Parameter keeps working on the made id until ⑤ retires the node.
- ⚠ **A rail that saw only value-type contracts**: `SopParamsRoundTripTests.CE2079_…` exercised value-type DTOs only, so after ② no blueprint
  behaviour was exercised (`DangerCrossingBp` publishes the class `DangerCrossingParams`) — widened to any contract with a parameterless
  constructor (T-1 ③: the blindness fixed in the feature's own rail).
- **④ two resolvers** *(2026-10-13)* — `T40Resolver` → `T40ResolverParams`, `HsmResolverDemoResolver` → `HsmResolverDemoParams`
  (`BlueprintDemoParams.cs`). ⚠ **Deviation from P4-e's wording, same result**: the host does not look the resolver up. The resolver's
  class publishes its own contract — `LibraryEmitter` emits `public static readonly Type PublishedParams = typeof(<named DTO, else Params>)`
  — and the host bridge emits `JsonParamsDtoType = {ResolverClass}.PublishedParams` (`BTreeBridgeEmitCore.ResolverPublishedParams`,
  shared by the BTree and HSM bridges). ⭐ Why: three callers emit host bridges (both generators and the editor's quick reload,
  `AiAssetReload.cs:110,129`); a lookup would have to be passed by each — the silent-default pattern — while a member of the resolver
  class is right by construction. Golden movement: the two host lines + one member per resolver class. CE-2130 allow-list −2 (T40,
  HsmResolverDemo); `T40_BehaviorResolverAsset_ProofTests.ThePublishedContract_IsTheResolversParameters` now asserts the DTO.
  ⭐ **No shipped `.bp.json` declares a Parameter any more.**
- **⑤ Get Parameter retired** *(2026-10-13, steer 2)* — `GetParameterNode` deleted (its JSON kind, registry row, Stage 0/5 arms, editor
  title/category/pin projection/pin label). The two graphs that used it (`HsmGuardDemo` 1, `DangerCrossingBp` 4) were migrated by script:
  each node became a pin-less `GetAllParameters` node with the SAME id and position, its links re-pointed to the pin named after the
  parameter (`DeterministicIds.PinId(node, name, "Out")` — measured identical to an existing asset's pins before use). Test sites
  re-homed: the resolver fixture reads `Speed` off Get All Parameters; the editor pin rail now pins the DTO-naming projection
  (`GetAllParameters_ADtoNamingAsset_ProjectsOnePinPerDtoField` — the editor-twin rail ① owed); the coverage fixture and title test went
  with the node. `BlueprintGraphModel.ResolvePinDisplayLabel` stays (its doc names other future clients); only its Get Parameter arm went.
  Golden movement, measured: none in code — the migrated graphs emit byte-identical C# (only the corpus hashes moved).
- **⑥ legacy BTree / HSM fixtures** *(2026-10-13; 4 of 4)* — `T09_BlackboardManaged` → `T09Params` (its four Input variables, unbound);
  `T20_MultiStateful` → `T20Params` (fields `cursorA`/`cursorB`/`counter` at the SAME offsets 0/4/8, its nodes rebound to `Params.<field>`
  — the `DangerCrossing` CE-3182 precedent — and its MigrationV1 fixture given the same conversion); `HsmVariableShowcase` → `NoParams`
  (measured: no caller sends it JSON; `Threshold` stays a plain packed variable, so the expression-target rails keep their carrier).
  Rails that pinned the retired legacy path were re-pointed, not deleted: `HsmGoldenCorpusTests.AnHsmPlainVariable_IsBaked_AndItsJsonIsTheNamedDto`
  (was BP-281's keyed `case "Threshold":` overlay) and `AGeneratedBehaviourAdvertisesItsManifestTests.AnHsmBehaviourPublishesItsNamedDto_AndLaysOutItsBlock`.
  ✅ **`HsmChannelE2E` — CE-3190, built 2026-10-13 (user approved the lean the same day)** → `HsmChannelE2EParams { HsmDriveActivityParams
  Drive; HsmFireActivityParams Fire; HsmGuardDemoParams Guard; }`. Each field is a hosted blueprint's NAMED DTO, and its layout IS that
  blueprint's generated `Params` (the blueprint's Parameters are the DTO's fields, R-2004). The two states and the guard bind
  `Params.Drive` / `Params.Fire` / `Params.Guard`, and `scenarios/tests/hsm-channel-e2e` sends the flat DTO. As generated: `OverlayFlat` into the DTO at
  block offset 0, seed offsets Driving 0 / Firing 8 / guard site 16 (`HsmParamBindings`). Rail:
  `SopParamsRoundTripTests.CE3190_AnHsmHostingBlueprints_SeedsEachFromItsOwnFieldOfTheNamedDto` parses the scenario's own text through the
  registered behaviour and reads each slice at its looked-up seed offset. ⭐ **The CE-2130 allow-list is EMPTY.**
  ⚠ **Correction to the stop note:** the HSM path has NO hosting type check. `BTreeMethodCompatibilityValidator` is BTree-only
  (`BTreeJsonGenerator.cs:176`), and the HSM bridge seeds by byte offset alone (`BindingTargets.TryResolve`). So the only change was the
  asset itself, once its fields were hand-written types the Roslyn layout can see. A BTree hosting a blueprint the same way would still
  need the validator to accept the named DTO, and nothing in the corpus does that today.
  ⚠ The golden harness emits no params for this asset, before or after the change: it cannot lay out `Hrot.AI.Behaviors` types. The
  as-built offsets above were read from the real generated registrar instead.
- **⑦ delete `Role` — 🛑 STOPPED `2026-10-13` (R-106), CE-3193 — the premise below is WRONG; superseded note follows it** — the original measurement: `Role` has two values, and the second survives as `Scope`: in the corpus `Role=State` ⇔
  `Scope=Behavior` EXACTLY (8/8; 44 Input variables all `Scope=Node`), and the editor forces `Scope=Behavior` whenever a variable becomes
  `State` (`UpdateVariableRole`). ⇒ `Role` can go with `Scope=Behavior` as the working-state marker. Persisted key: lean ⭐ a one-time
  corpus rewrite (8 files), the loader ignoring the unknown key (System.Text.Json default), so an old file still loads — over a
  migrate-on-load shim that would keep the name alive.
  🛑 **Superseding finding (2026-10-13, CE-3193).** "`Role` can go with `Scope=Behavior` as the marker" is false. There are THREE
  variable kinds, and two of them share `Scope=Node`:
  - plain: `Input+Node`, 34 in the corpus;
  - shared working state: `State+Behavior`, 8 in the corpus;
  - node memory: `State+Node`. None is persisted today, but the BTree editor creates one when a stateful AI primitive is picked
    (`AutoManagedVariables.cs:178`, called from `BTreeFacetMapper.cs:232`, `bpWorkingState`).
  Deleting `Role` would make node memory indistinguishable from a plain packed variable. §5c's line "node-scoped working state
  survives; only `Role` goes" missed this collision.
  ⭐ Lean, awaiting the user: one enum `VariableKind { Plain, Shared, NodeMemory }` replaces `Role` and `Scope` on a variable.
  - Persisted as a `Kind` key, omitted when `Plain`. An old `Role`/`Scope` pair is still read on load, and the 8 corpus files are
    rewritten once.
  - The runtime `StatefulSlotInfo` keeps its `Scope` byte and drops `Role`.
  Rejected:
  - deriving node memory from bindings — a variable's kind would depend on who binds it;
  - keeping `Role` — fails P4's acceptance and keeps the misleading name.
  ⛔ **That lean is RETRACTED (2026-10-13, user: "why would we show the user those variable kinds? what would he do with that?").**
  The target is §5c B3a: the author sees `Params` (read-only) and ONE list of variables, with no kind. Measured:
  - `Scope=Node` has not been authorable since CE-435 (`BlackboardVariableEnums.cs:24`). It exists only for the memory the
    editor creates when a stateful primitive is picked, and its storage already requires a node binding (`StateVariableStorage.cs:57`).
  - The runtime never reads `Role`, and reads `Scope` only for inspector labels (`StatefulWorkingStateProjection.cs:84`,
    `BehaviorParamSlotResolver.cs:70`). The difference is only the slot-key formula the generator picks.
  - The 8 `State` variables are ordinary values (`Cursor`, `Ticks`, `Doubled`, `SharedCursor`, three working-state structs).
  - The outline still shows three sections ("Variables", "Working State", "Asset Globals",
    `BlackboardMyBlueprintModel.cs:85-100`), and the old panel still draws Role/Scope dropdowns. That is leftover, not the target.
  ⇒ Storage (packed vs working-state, node-keyed vs shared) becomes a generator decision derived from what the file already
  says (type, bindings), with no persisted kind.
  📐 **Storage measured (2026-10-13).** One block per behaviour slot, `{Asset}_Block { In; St; }`:
  - `In` at offset 0, offsets computed by the GENERATOR: `Params` + the plain variables. Offsets must be known at generate time
    (the params parse, the manifest, action-param bindings bake them, a host seeds a child by offset), so its types must be sizable.
  - `St` after it, laid out by the CLR, reached only by name (`block.St.X`, `BTreeBridgeEmitCore.AppendWorkingStateResolve`). It
    exists for types the generator cannot size (`HillAttackMutableState`'s fixed buffers) and for working state that nodes share.
  - Both halves get their defaults on every assign (`EmitStateDefaultBake`), so they behave the same; only addressing differs.
  - Outside the block: a stateful node's PRIVATE working state, its own occurrence slot keyed by (asset, node id).
  The 8 `St` variables: `PlatoonHillAttack.State` (7 nodes bind it), T35 `bpSharedWorkingState` (2), `HsmStatefulBindingDemo.steps`
  (1) are named as working state by a binding; `Doubled` ×2 (a resolver writes it), `Cursor`, `Ticks`, `SharedCursor` are named
  by nothing.
  ⭐ Lean: the generator rule "named as a node's working state, or not sizable ⇒ `St`; else `In`". It moves only the 4 unbound
  values in test / sample assets (`HsmResolverDemo`, `T40`, `HsmVariableShowcase`, `HsmOrthogonalRegions`) from `St` to `In`;
  goldens regenerate, no shipped behaviour moves, and a running behaviour sees the layout change through its structure hash
  (`BrainTickSystem.cs:504`). The editor's auto-created per-node memory then lives in `St` under its variable name, not in a
  node-keyed side slot. Same behaviour while one node binds it; to be proven by a rail when built.
  ✅ **BUILT `2026-10-13` (CE-3193, user: "yes, build it")** — the lean above, as built:

```mermaid
classDiagram
  direction LR
  class BehaviorActionBindingDto { WorkingStateTargetField }
  class BlackboardVariableDto { Name · Type · DefaultValueJson · IsAutoManaged · IsWorkingState «derived, JsonIgnore» }
  class WorkingStateVariables { <<Hrot.AiEditor.Persistence>> NamesOf(BTree|HSM) · Mark(BTree|HSM) }
  class Asset_Block { In @0 = Params + plain variables · St = working-state variables }
  class IStatefulScopeAsset { <<editor model>> WorkingStateVariableNames() · GetSharedScopeKeys() }
  WorkingStateVariables ..> BehaviorActionBindingDto : reads every binding
  WorkingStateVariables ..> BlackboardVariableDto : sets IsWorkingState
  BlackboardVariableDto ..> Asset_Block : St when IsWorkingState, else In
  IStatefulScopeAsset ..> BehaviorActionBindingDto : the same rule on the editor model
```

  *What the picture shows that the prose hid: the kind has ONE source — the bindings — and both the file-side generator path
  and the editor model read it the same way; nothing persists it.*
  - **Deleted**: `BlackboardVariableRole`, the variable `Role`/`Scope` properties (DTOs, `BlackboardVariableEntry`, the panel
    view model), `UpdateVariableRole/Scope` (model, asset interface, schema source, `SupportsRoleScopeEditing`), the panel's
    Scope column, the outline's Working State / Asset Globals sections (one "Variables" section), `StatefulSlotInfo.Role` and
    `StatefulSlotRole`, and `StateVariableStorage` with its diagnostics `BTREE0003` / `HSM0002` (a working-state variable is
    bound by definition, so "State variable has no storage" cannot arise; the codes are retired, not reused).
  - **Derived**: `WorkingStateVariables.Mark` runs on load (`BTreeJsonServices` / `HsmJsonServices.Deserialize`), at each
    generator entry (`BTreeEmitCore.EmitTopologyCore`, `BTreeBridgeEmitCore.EmitBridge`, `HsmBridgeEmitCore.EmitBridge` /
    `BlackboardOwner`) and in both editor mappers' `ToDto`. A working-state variable keys by name (`WorkingStateScope.Behavior`);
    `WorkingStateScope` survives only as the generator's slot-key formula (a stateful node that names no variable keys by node).
  - ⚠ **Simplified from the lean**: the "or not sizable ⇒ `St`" clause was not built. Every unsizable shipped type
    (`HillAttackMutableState`) is already bound as working state; an unbound unsizable variable fails packing as before.
  - **Corpus**: `Role`/`Scope` keys stripped from 7 assets; an old file's keys are ignored on load (the frozen `MigrationV1`
    snapshots keep them and still load). `Doubled` (two resolver assets), `Cursor`, `Ticks`, `SharedCursor` moved `St` → `In`;
    the two resolver blueprints' `ResolverSubject.StateVariables` emptied accordingly.
  - **Editor surfaces** (ui / behaviors lanes): the shared variables panel, outline and Details heading in `Hrot.Editor.AiShared`,
    and the BTree / HSM models — named here and in the commit as cross-lane edits.
- **Not yet** *(measured 2026-10-13; ui lane — ⚠ NOT P5b, which is the order form and is built, §13.12)*:
  - the **blueprint** editor's "Inputs" section (`BlueprintMyBlueprintModel.cs:128/335`) lists only DECLARED Parameters — the
    corpus has **0** left and all 18 `.bp.json` name a DTO, so it is empty everywhere; the canvas pins are right (`ParametersOf`).
    "Create parameter" (`editor.create-parameter`) still authors a `ParameterDecl`; ✅ FIXED by CE-1061 U1/U2/U3/U5a (§13.10b);
  - the **BTree / HSM** `Params` row is ONE read-only entry (`BlackboardAuthoringWindow.cs:323`) — the DTO's fields are not
    listed (`VariablesPanelControl` has no struct expansion); ✅ FIXED by CE-1061 U3 (§13.10b);
  - no editor surface writes an asset's `ParamsDtoTypeId` or a BTree / HSM `ParamsDefaultJson` (hand-edited JSON). ✅ `ParamsDtoTypeId`: FIXED by CE-1061 U5a (the picker); ⏳ `ParamsDefaultJson`: U5b, open (§13.10a).
  ⇒ dispatched: [HANDOFF_Params_Panels_Ui.md](blueprints/HANDOFF_Params_Panels_Ui.md) (U1–U5; U5 ruled below).

#### 13.10a The params DTO and its defaults, per asset *(R-3001, CE-3194; build-state: backend half BUILT `2026-10-13` (CE-3194, as-built at the end of this section) — editor half the handoff's U5)*

🔒 **User, 2026-10-13:** *"editor should allow choosing the csharp hardcoded dto OR json asset dto and editing the default values of
the fields per asset (using structEdit - already existing) and save those defaults in the asset. Both DTO (hardcoded or json) come
with their own defaults but the assent must be able to override them (shared DTO for multiple assets might need different defaults
per asset)"*. 📌 The case exists: `TakeCover` and `FallBack` both name `EqsTacticsParams`, with different `ParamsDefaultJson`.

```mermaid
sequenceDiagram
  participant Bake as generated BakeDefaults (BTree / HSM / blueprint)
  participant D as ParamsDefaults (NEW, Fdp.Toolkits)
  participant Ov as BehaviorParams.OverlayFlat (exists)
  participant Ord as ParseParams (exists)
  Bake->>D: DefaultOf(T)
  D-->>Bake: new T() (the DTO's field initialisers, R-3002)
  Bake->>Ov: overlay the ASSET's ParamsDefaultJson (only the keys it overrides)
  Ord->>Ov: overlay the ORDER's JSON (only the keys it sends)
```
*What the picture shows that prose hid: three layers, one overlay function — the DTO's default, then the asset's override, then the
order. Today the middle step is `JsonSerializer.Deserialize<T>(assetJson)` (`BTreeBridgeEmitCore.cs:1812`): a whole REPLACEMENT, so an
absent key loses the DTO's default; and a blueprint has no `ParamsDefaultJson` at all (`BlueprintAsset.cs:36` has only the type id).*

| decision | lean (ruled R-3001) | rejected |
|---|---|---|
| what `ParamsDefaultJson` means | the asset's **overrides only** — a sparse object of field → value; an absent key inherits the DTO's default, so a changed DTO default reaches every asset that did not override it | a full copy seeded from the DTO (a DTO change never reaches its assets) |
| the DTO's own default *(R-3002)* | ⭐ **its field initialisers — `new T()`, nothing else.** 🔒 User, 2026-10-13: *"Param Dto defaults od csharpstruct should be written as initializers, not as attributes. Even structs support initializers (if ctor is used.)"* ⇒ a hand-written DTO declares initialisers + `public T() {}`; the `.params.json` generator EMITS the same (it emits `[ParamsDto(DefaultJson)]` today, `ParamsDtoAsset.cs:169`); `ParamsDtoAttribute.DefaultJson` and its readers retire (`ParamsDtoFields.cs:49`, `GeneratedBlueprintSchemaCatalog.ParamsDtoDefaultJsonOf`). The bake writes `new T()` at RUN time — never a compile-time literal (the blueprint `InitDefault` writes literals today, `InstanceEmitter.cs:673`; a build-time generator cannot read a referenced assembly's initialisers). The editor reads `Activator.CreateInstance(type)`. ✅ Verified 2026-10-13 (net8 console probe): `Activator.CreateInstance`, `JsonSerializer.Deserialize` (an absent key keeps its initialiser) and a generic `new T()` all run the initialisers; ⛔ `default(T)` / zeroed memory do NOT — so no bake may start from zeroed bytes | the attribute (a second copy of the default, beside the code that owns it) · `new T()` then the attribute (two sources) |
| which DTOs the editor offers | every `ParamsDtoRegistry` entry — hand-written C# and generated from `.params.json` alike, the origin shown | a separate list per origin |
| the editing surface | StructEdit over the DTO (`BehaviorParamsForm`, exists) showing the effective value; a field the asset overrides is marked and can be reset (the key removed) | a hand-written per-field table |
| blueprints | `BlueprintAsset.ParamsDefaultJson` (new), baked the same way | blueprints take only the DTO's defaults |
| the corpus | unchanged: today's files list every key, i.e. override every field — the same values, the same bake result | rewriting them to sparse (a behaviour change only where a DTO default differs; none needs it) |

**As built (CE-3194, `2026-10-13`):**

```mermaid
classDiagram
  class ParamsDefaults { <<NEW, Fdp.Toolkits/Behavior/BehaviorParams.cs>> New~T~() · DefaultOf(Type) · Effective(Type, overridesJson) }
  class BehaviorParams { <<existing>> OverlayFlat · FromBlockResolver (no JSON ⇒ New~T~, was default) · FromBlockResolverSource }
  class ParamsDtoEmitCore { <<CHANGED>> Emit: initialisers + public T() · InitialiserOf(typeId, json) }
  class ParamsDtoAttribute { <<CHANGED>> AssetId only — DefaultJson retired }
  class BlueprintAsset { <<CHANGED>> + ParamsDefaultJson }
  class ParamsDtoFields { <<CHANGED>> ParamsDtoField(Name, TypeId) · OverridesOf(json) · Materialize: Parameter default = the asset's override }
  class InstanceEmitter { <<CHANGED>> EmitParamsDefaults: new Dto() then the overrides }
  class BTreeEmitCore_HsmBridgeEmitCore { <<CHANGED>> WithParamsVariable: Params always baked (empty object when no override) }
  ParamsDtoEmitCore ..> ParamsDtoAttribute : emits
  ParamsDtoFields ..> BlueprintAsset : reads ParamsDefaultJson
  InstanceEmitter ..> ParamsDtoFields : made Parameters
  ParamsDefaults <.. BehaviorParams : no-JSON baseline
```
*What the picture shows that prose hid: there are THREE bake paths (BTree/HSM generated, blueprint generated, curated C#) and each
needed its own fix to start from `new T()` — the BTree/HSM one baked nothing at all when the asset carried no default, and the curated
one used `default(T)` when no order JSON came.*

| as built | where |
|---|---|
| the `.params.json` generator emits each `DefaultJson` as an INITIALISER (a literal for the primitives and `System.Numerics` vectors, else `JsonSerializer.Deserialize<T>(…, BehaviorParams.JsonOptions)`) and a `public T() { }`; `[ParamsDto(DefaultJson)]` is gone | `ParamsDtoAsset.cs` `Emit`, `InitialiserOf` |
| the 9 hand-written uses converted: 5 all-zero defaults just dropped the attribute; `T40ResolverParams`, `HsmResolverDemoParams`, `T20Params` gained initialisers + a constructor; `DangerCrossingParams` (a class) already had them | `BlueprintDemoParams.cs`, `DangerAreaNodes.cs` |
| BTree / HSM: the reserved `Params` is baked on every assign (`"{}"` when the asset overrides nothing), read by `Deserialize<T>` — which runs the parameterless constructor, so an absent key keeps its initialiser (measured, §13.10a decision row) | `BTreeEmitCore.WithParamsVariable`, `HsmBridgeEmitCore.WithParamsVariable` |
| blueprint: `BlueprintAsset.ParamsDefaultJson` (persisted when set, copied into the compiler's working copy); a made Parameter's default is the asset's override (keys case-insensitive), an override naming no field is `BP1689`; the emitted baseline is `var __dto = new Dto(); p.F = __dto.F;` then the overrides — a ZERO override is written as `default` (it lowers to no literal; `IrField.HasDefault` carries it) | `BlueprintAsset.cs`, `ParamsDtoFields.Materialize`, `InstanceEmitter.EmitParamsDefaults`, `IrField.HasDefault` |
| curated C# behaviours: no order JSON ⇒ a STRUCT contract is `ParamsDefaults.New<T>()` (was `default(T)`); ⚠ a CLASS contract stays `null` = "nothing was sent" (`DangerAreaNodes.ResolveDangerCrossing` keeps the asset's bake on it — measured while building; a fresh instance would overwrite the tuning); an unbound hosted child (always unmanaged) gets `New<T>()` | `BehaviorParams.FromBlockResolver`, `FromBlockResolverSource` |
| the field sources carry no default any more (`ParamsDtoField(Name, TypeId)`); `GeneratedBlueprintSchemaCatalog.ParamsDtoDefaultJsonOf` and `ParamsDtoEmitCore.DefaultJsonOf` deleted | `ParamsDtoFields.cs`, `RoslynParamsDtoFieldSource.cs` |
| the end-to-end fixture: `T41_GeneratedParamsDto` now overrides only `Range` (30); `Home` / `Loops` come from `T41Params`' initialisers | `ParamsDtoAssetTests` (the feature suite, 4/4) |

#### 13.10b The params panels *(ui lane, CE-1061; build-state: BUILT `2026-10-13` (U1–U3, U5a; as-built after the decisions) — designed READY-TO-BUILD the same day — dispatched by [HANDOFF_Params_Panels_Ui](blueprints/HANDOFF_Params_Panels_Ui.md) at f7ee65c37; U1–U3 + U5a; U5b waits for CE-3194)*

⭐ **Merge note (behaviors, `2026-10-13`):** backend's `CE-3194` is now BUILT (`da8598a84`, as-built in §13.10a above) — U5b (editing the defaults per asset) is UNBLOCKED; the "OPEN" mentions of `CE-3194` in this section predate it.

🔒 **User, 2026-10-13:** *"why would we show the user those variable kinds? what would he do with that?"* ⇒ the panels show `Params`
(the DTO's fields) and the variables, nothing about kinds. R-3001: *"editor should allow choosing the csharp hardcoded dto OR json
asset dto and editing the default values of the fields per asset"*.

**INVENTORY** *(codebase-memory CLI `search_graph` Class / Interface / Enum over `.*ParamsDto.*`, `.*MyBlueprintModel.*`,
`.*VariablesPanel.*`, `.*BlackboardAuthoring.*`, `.*ParamsDtoFields.*`, `.*DeclarationKind.*`; grep for every `create-parameter`,
`IsReservedParams`, `ParamsDtoTypeId` writer and `IBlackboardManagedAsset` implementer; each file below read)*:

| claim | code — how it IS | design basis |
|---|---|---|
| the pins' field source is `ParamsDtoFields.ParametersOf(asset)` (declared Parameters, else the named DTO's fields via `ReflectionParamsDtoFieldSource`) | ✅ `ParamsDtoFields.cs:144`, `NodePinSchema.cs:961` | ✅ §13.10 P4 |
| `Hrot.Editor.AiShared` (the BTree / HSM panel) cannot reach `ParamsDtoFields`: it lives in `Hrot.Blueprints.Compiler` (netstandard2.0), which only the blueprint editor references | ✅ `Hrot.Editor.AiShared.csproj` references; `Hrot.Blueprints.Editor.csproj:24` | — |
| what a `Params.<field>` BINDING reads: the variable's CLR type's public instance fields (`ActionBindingCompatibility.AddFieldPaths`) | ✅ `ActionBindingSources.cs:168-175` | ✅ handoff §4 "U3 reads what the bindings read" |
| the reserved `Params` entry is built from `ParamsDtoTypeId` + `ParamsDefaultJson` on load (`ReservedParamsVariable.AddTo`) and saved back as the two asset fields; save falls back to `asset.ParamsDefaultJson` when the entry is gone | ✅ `ReservedParamsVariable.cs:24`, `BehaviorTreeAssetMapper.cs:41-44,236`, `HsmAssetMapper.cs:208-209,491` | ✅ §5c B3a |
| `IBlackboardManagedAsset` has 2 production implementers (`BehaviorTreeAsset`, `HsmAsset`) and 8 test fakes | ✅ graph + grep | — |
| the blueprint outline's sections are a static list projected per read; Inputs = `BuildDeclarationItems(Parameter)`; the "+" is registered twice (`RegisterCreateDeclarationCommands`, quick-add for tests and the dialog for production) and drawn by `_createParameterModal` | ✅ `BlueprintMyBlueprintModel.cs:128,335`, `BlueprintDocumentFactory.cs:1791-1840`, `BlueprintMyBlueprintWindow.cs:763` | ✅ `DESIGN_Variable_Details_And_Editing.md` §1c (section = control) |
| a DTO entry carries its type, purposes (`DtoPurpose.Params`) and origin (`DtoOrigin`: asset id or file + line) | ✅ `ParamsDtoRegistry.cs:13-45` | ✅ F1 / F2 / F9 |
| the panel picks a variable TYPE with an ImGui combo over `VariableTypeChoice` | ✅ `VariablesPanelControl.cs:182`, `BlackboardTypeChoiceBuilder.cs:41` | — |
| `DefaultOf(T)` (the DTO's own default) does not exist yet | ✅ graph: no `ParamsDefaults` class; tracker CE-3194 OPEN | ✅ §13.10a, R-3002 |

```mermaid
classDiagram
  direction LR
  class ParamsDtoFields { <<existing, Blueprints.Compiler>> ParametersOf(asset) }
  class ActionBindingCompatibility { <<existing, AiShared>> + BindableFieldsOf(type) «extracted from AddFieldPaths» }
  class BlueprintMyBlueprintModel { <<existing, CHANGED>> Inputs = ParametersOf rows, read-only · header names the DTO · no create }
  class BlueprintMyBlueprintWindow { <<existing, CHANGED>> draws ParamsDtoChooser above the outline }
  class BlackboardAuthoringWindow { <<existing, CHANGED>> + ParamsFields rows under the reserved Params }
  class VariablesPanelControl { <<existing, CHANGED>> draws the child rows + ParamsDtoChooser }
  class ParamsDtoChoices { <<NEW, AiShared>> Build(registry) → Choice(TypeId, Display, Origin) }
  class ParamsDtoChooser { <<NEW, AiShared>> Draw(current, choices) → picked TypeId? }
  class IParamsDtoAsset { <<NEW, AiShared>> ParamsDtoTypeId · SetParamsDto(typeId) }
  class BehaviorTreeAsset { <<existing, CHANGED>> }
  class HsmAsset { <<existing, CHANGED>> }
  class BlueprintParamsDto { <<NEW, Blueprints.Editor>> Set(asset, typeId, markDirty) }
  class ParamsDtoRegistry { <<existing, Hrot.Core>> Dtos · Purposes · Origin }
  class ReservedParamsVariable { <<existing>> AddTo · Find }
  BlueprintMyBlueprintModel ..> ParamsDtoFields : Inputs rows
  BlackboardAuthoringWindow ..> ActionBindingCompatibility : field rows
  ParamsDtoChoices ..> ParamsDtoRegistry
  VariablesPanelControl ..> ParamsDtoChooser
  BlueprintMyBlueprintWindow ..> ParamsDtoChooser
  VariablesPanelControl ..> IParamsDtoAsset : SetParamsDto
  BehaviorTreeAsset ..|> IParamsDtoAsset
  HsmAsset ..|> IParamsDtoAsset
  BehaviorTreeAsset ..> ReservedParamsVariable : rebuild the entry
  HsmAsset ..> ReservedParamsVariable
  BlueprintMyBlueprintWindow ..> BlueprintParamsDto
```

*What the picture shows that prose hid: each panel lists fields from the source its own consumer reads — the blueprint Inputs from the
pins' `ParametersOf`, the BTree / HSM rows from the bindings' field walk (now one extracted function) — so no third field source
appears; and ONE chooser (model + widget) serves all three asset kinds.*

```mermaid
sequenceDiagram
  participant U as Author
  participant W as VariablesPanelControl / BlueprintMyBlueprintWindow
  participant C as ParamsDtoChooser
  participant A as IParamsDtoAsset / BlueprintParamsDto
  participant R as ReservedParamsVariable
  U->>W: opens the asset
  W->>C: Draw(current ParamsDtoTypeId, ParamsDtoChoices.Build(Default))
  U->>C: picks EqsTacticsParams (C# · file:line) or a .params.json DTO
  C-->>W: picked type id
  W->>A: SetParamsDto(typeId)
  A->>A: ParamsDtoTypeId = typeId · ParamsDefaultJson = null (another DTO's overrides are meaningless)
  A->>R: remove the reserved entry · AddTo(typeId) (BTree / HSM)
  A-->>W: Changed · dirty
  W->>W: Inputs / Params rows re-read the new DTO's fields
```

```mermaid
graph TD
  BPE[Blueprint editor<br/>BlueprintMyBlueprintWindow.DrawClientArea] -->|each frame| CH[ParamsDtoChooser]
  AIE[BTree / HSM editor<br/>BlackboardAuthoringWindow] -->|builds rows on change| VPC[VariablesPanelControl]
  VPC -->|each frame| CH
  CH --> CHO[ParamsDtoChoices<br/>over ParamsDtoRegistry.Default]
  BPM[BlueprintMyBlueprintModel.GetItems] -->|each frame, Inputs| PO[ParamsDtoFields.ParametersOf]
  BAW[BlackboardAuthoringWindow.Build] --> BF[ActionBindingCompatibility.BindableFieldsOf]
  CMD[editor.create-parameter] -.->|retired: no section creates it| X[ ]
  style CMD stroke:#c00,stroke-dasharray: 5 5
  style X stroke:#c00,stroke-dasharray: 5 5
```

*What the module picture shows: every edge is drawn from a window's own frame — no host wiring changes; the retired command (dashed) has
no replacement edge, by design (adding a field is B4b, postponed).*

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| D1 | U1 rows | `ParametersOf(asset)` → read-only rows `param:{name}` (name, type badge, the DTO default as tooltip); the section is titled `Inputs — <DTO simple name>` | the asset's declared Parameters (0 in the corpus — the section is empty everywhere) |
| D2 | U2 | delete `CommandCreateParameter`, both `RegisterCreateDeclarationCommands` overloads' Parameter registration and `_createParameterModal`; the section keeps no "+" (`CanCreateItems=false`) | keep the "+" disabled with a reason (it would teach a gesture that no longer exists) |
| D3 | U3 field source | extract `ActionBindingCompatibility.BindableFieldsOf(Type)` from `AddFieldPaths` and use it for both — the rows list what a binding can bind | `ParamsDtoFields` (unreachable from AiShared, a cross-assembly move into backend's compiler) · a third reflection walk |
| D4 | U3 values *(⛔ SUPERSEDED by §13.10c E7 — `DefaultOf` exists now)* | the value column shows the asset's override from `ParamsDefaultJson` when it sets the field, else "(DTO default)" | computing the DTO default here (that is `DefaultOf`, CE-3194 — building it in the panel would be a second producer) |
| D5 | U5a write path | a small `IParamsDtoAsset` (AiShared) implemented by `BehaviorTreeAsset` / `HsmAsset`; the blueprint writes `BlueprintAsset.ParamsDtoTypeId` + `MarkDirty`. A DTO change clears `ParamsDefaultJson` | widening `IBlackboardManagedAsset` (8 fakes to touch for one member) · keeping the old overrides (they name another DTO's fields) |
| D6 | U5a choices | `ParamsDtoRegistry.Default.Dtos` with `DtoPurpose.Params`, displayed `Name — C# File.cs:line` or `Name — asset`, plus `(none)`; the current type kept even when the registry does not list it | a list per origin (F2: one registry) |
| D7 | U5b *(⛔ SUPERSEDED — built by §13.10c)* | ⏸ not built: needs `ParamsDefaults.DefaultOf` and `BlueprintAsset.ParamsDefaultJson` (CE-3194 ①–③, OPEN) | an editor-side default (a second producer of the DTO's default) |

**As built** *(2026-10-13, ui, `CE-1061`; matches the three diagrams — no deviation in shape)*:
- U1 `BlueprintMyBlueprintModel.BuildInputItems` (`param:{name}` rows, read-only, type badge, default in the tooltip); `Sections` projects
  the Inputs title (`Inputs — <DTO>`) beside the locals' disabled reason.
- U2 deleted: `CommandCreateParameter`, both `RegisterCreateDeclarationCommands` overloads (they registered only that id) and the window's
  `_createParameterModal`. `BlueprintDocumentFactory.CreateDeclaration` / `AddDeclaration` stay: they are the generic per-kind create path
  (variables use them). An asset that still DECLARES a Parameter keeps showing it — `ParametersOf` returns declared ones first.
- U3 `ActionBindingCompatibility.BindableFieldsOf` (extracted; `AddFieldPaths` calls it); `ParamsFieldRow.Of(dto, assetDefaultJson)` on the
  reserved row's `VariableViewModel.ParamsFields`; `VariablesPanelControl` draws them as indented read-only rows ("(DTO default)" where the
  asset sets nothing).
- U5a `IParamsDtoAsset` + `ParamsDtoChooser` (`Choices` / `Draw`, AiShared); `BehaviorTreeAsset` / `HsmAsset.SetParamsDto` →
  `ReservedParamsVariable.Retarget`; `BlueprintParamsDto.Set`. The chooser draws above the variables table and above the blueprint outline
  (only on a kind that takes params). ⚠ The blueprint write marks dirty but is not an undoable edit (as `AddDeclaration`).
- Rails: `DeclarationSectionsTests` `CE1061_NoCreateParameterCommand_IsRegistered`, `CE1061_ADtoNamedBlueprintsInputs_ListExactlyParametersOf_ReadOnly`,
  `CE1061_ChoosingTheParamsDto_NamesIt_AndTheInputsFollow` (three C-sections rails restated); `NodeOwnedVariableTests.CE1061_TheParamsRow_ListsItsDtosFields_ReadOnly`;
  `BehaviorTreeAssetModelTests.CE1061_PickingAParamsDto_WritesTheTypeId_AndRebuildsTheParamsEntry`; frame rail
  `TheParamsPanelRendersTests` (U4 evidence, screenshot).

#### 13.10c U5b — editing an asset's params defaults, and undo for the params edits *(ui lane, CE-1061 U5b + CE-1062; build-state: BUILT `2026-10-13` (as-built after the decisions) — designed READY-TO-BUILD the same day — unblocked by backend CE-3194 at 2928ff2f0)*

🔒 **R-3001 / R-3002** (above). Backend, as built: `Fdp.Toolkit.Behavior.ParamsDefaults.DefaultOf(Type)` (= `new T()`),
`ParamsDefaults.Effective(Type, overridesJson)`; `ParamsDefaultJson` on BTree, HSM and now `BlueprintAsset`; a blueprint override naming a
field the DTO lacks is `BP1689`. User, 2026-10-13: *"make the per-field default edits undoable, and the blueprint DTO chooser too"*.

**INVENTORY** *(codebase-memory CLI `search_graph` Class / Interface `.*(Undo|Undoable|EditHistory|CommandSink).*` (3 interfaces, 37
classes: `UndoStack`, `BTreeCommandSink`, `HsmCommandSink`, `BlueprintCommandSink`, the gizmo stacks); grep for every
`BlueprintEditCommand` / `view.Execute` user, `UpdateVariableDefaultValueJson` caller and `ParamsDefaults` member; files below read)*:

| claim | code — how it IS | design basis |
|---|---|---|
| a document's undo is its `GraphView.Undo` (`UndoStack`), applied through the kind's sink; `GraphView.Execute(forward, inverse, label)` records both | ✅ `GraphView.cs:73`, `UndoStack.cs:66` | ✅ BP-11 (Q22-A1/C2): property edits on the SAME stack as structural ones |
| only the blueprint has an "apply this / undo that" command (`BlueprintEditCommand`), and BTree / HSM cannot reference it (Blueprints.Editor) | ✅ `BlueprintEditCommand.cs:36`; `BTreeCommandSink.cs:50-120`, `HsmCommandSink.cs` have no such arm | — |
| ⚠ the blueprint sink's `default:` arm returns SUCCESS (an unknown command silently no-ops); the BTree sink's returns failure | ✅ `BlueprintEditCommand.cs` remarks, `BlueprintCommandSink.cs:215`; `BTreeCommandSink.cs:118` | — |
| an AI document's view is reachable as `AiGraphCanvasWindow.ActiveContext.View`; the registrar already DERIVES that resolver for the outline (`SetCanvasContextResolver`) | ✅ `PerspectiveWorkspaceRegistrar.cs:837-842`, `AiCanvasContext.cs:54` | ✅ Batch 81 "derived, not passed" |
| the blueprint outline receives its document's `GraphView` in `Retarget` | ✅ `BlueprintMyBlueprintWindow.cs:316-323` | — |
| a BTree / HSM save writes `ParamsDefaultJson` = the reserved entry's default `??` the asset field ⇒ clearing the entry alone would resurrect the loaded value | ✅ `BehaviorTreeAssetMapper.cs:41-44` | — |

```mermaid
classDiagram
  direction LR
  class AssetEditCommand { <<NEW record, AiShared>> Label · Mutate : GraphCommand }
  class BlueprintEditCommand { <<existing, CHANGED>> now : AssetEditCommand }
  class AssetEdits { <<NEW, AiShared>> Run(view?, label, apply, undo) }
  class BTreeCommandSink { <<existing, CHANGED>> + case AssetEditCommand }
  class HsmCommandSink { <<existing, CHANGED>> + case AssetEditCommand }
  class BlueprintCommandSink { <<existing, CHANGED>> + case AssetEditCommand (after BlueprintEditCommand) }
  class IParamsDtoAsset { <<CHANGED, AiShared>> ParamsDtoTypeId · ParamsDefaultJson · SetParams(typeId, defaultsJson) }
  class ParamsDefaultsModel { <<NEW, Hrot.Presentation/Behavior>> Sync(dto, overrides) · Session · IsOverridden(f) · TryEdited(out json) · Without(f) }
  class ParamsDefaultsForm { <<NEW, AiShared>> Draw(model, label) → commit(json, label)? }
  class ParamsDefaults { <<existing, Fdp.Toolkits>> DefaultOf · Effective }
  class BlueprintParamsDto { <<CHANGED>> Set(asset, typeId, defaultsJson, view?, markDirty) }
  class VariablesPanelControl { <<CHANGED>> chooser + defaults form → AssetEdits }
  class BlueprintMyBlueprintWindow { <<CHANGED>> keeps its view; chooser + defaults form → AssetEdits }
  BlueprintEditCommand --|> AssetEditCommand
  AssetEdits ..> AssetEditCommand
  BTreeCommandSink ..> AssetEditCommand
  HsmCommandSink ..> AssetEditCommand
  BlueprintCommandSink ..> AssetEditCommand
  ParamsDefaultsModel ..> ParamsDefaults : Effective
  ParamsDefaultsForm ..> ParamsDefaultsModel
  VariablesPanelControl ..> ParamsDefaultsForm
  VariablesPanelControl ..> AssetEdits
  VariablesPanelControl ..> IParamsDtoAsset : SetParams
  BlueprintMyBlueprintWindow ..> ParamsDefaultsForm
  BlueprintMyBlueprintWindow ..> AssetEdits
  BlueprintMyBlueprintWindow ..> BlueprintParamsDto
```

*What the picture shows that prose hid: ONE "apply / undo" command family for every AI document (the blueprint's existing one becomes a
subtype, so nothing about it changes), ONE write per asset kind (`SetParams(type, defaults)` covers the chooser, an edit and a reset —
and each undo is the same call with the old pair), and ONE form model over `ParamsDefaults.Effective`, the bake's own answer.*

```mermaid
sequenceDiagram
  participant U as Author
  participant F as ParamsDefaultsForm
  participant M as ParamsDefaultsModel
  participant E as AssetEdits
  participant V as GraphView.Undo (the document's)
  participant S as the kind's sink
  participant A as asset (SetParams / BlueprintParamsDto.Set)
  U->>F: edits Radius (or clicks Reset on it)
  F->>M: TryEdited / Without("Radius")
  M-->>F: the new overrides JSON (only overridden keys)
  F->>E: Run(view, "Edit params default Radius", apply = set(new), undo = set(old))
  E->>V: Execute(AssetEditCommand(apply), AssetEditCommand(undo), label)
  V->>S: Apply(forward)
  S->>A: Mutate() → SetParams(dto, new) · MarkDirty
  U->>V: Ctrl+Z
  V->>S: Apply(inverse)
  S->>A: SetParams(dto, old)
  F->>M: Sync(dto, old) — the session reopens from the outside change
```

```mermaid
graph TD
  REG[PerspectiveWorkspaceRegistrar.Register<br/>canvas window] -->|SetCanvasContextResolver, derived| BAW[BlackboardAuthoringWindow]
  BAW -->|view of the active document| VPC[VariablesPanelControl]
  BPW[BlueprintMyBlueprintWindow.Retarget] -->|its document's view| BPW
  VPC --> AE[AssetEdits.Run]
  BPW --> AE
  AE --> UNDO[GraphView.Undo]
  UNDO --> SINKS[BTree · HSM · Blueprint sinks<br/>case AssetEditCommand]
  NOV[no view: a headless host / a test] -.->|applies directly, NOT undoable| AE
  style NOV stroke:#c00,stroke-dasharray: 5 5
```

*What the module picture shows: the undo path is derived from the canvas the registrar already holds (no new host argument to forget);
the dashed path is the fallback where no document view exists — the edit still applies, without an undo entry.*

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| E1 | what an edit writes | `ParamsDefaultJson` = the asset's overrides only: editing a field sets that key (to the edited value, even if it equals the DTO default — the author asked for it), Reset removes it; `{}` is written as null | write the whole effective value (a DTO default change would never reach the asset — R-3001) |
| E2 | the form | `ParamsDefaultsModel` (headless) over `ParamsDefaults.Effective(dto, overrides)`; `ParamsDefaultsForm` draws each field with `ComponentEditDrawer.DrawEditNode` in a 3-column table (field · value · * overridden + Reset) | `BehaviorParamsForm.DrawFields` (a 2-column table: no room for the per-field marker / reset) · a hand-written per-type table |
| E3 | the write | ONE call per kind — `IParamsDtoAsset.SetParams(typeId, defaultsJson)` (BTree / HSM: both asset fields + the reserved entry), `BlueprintParamsDto.Set(asset, typeId, defaultsJson)`. The chooser = `SetParams(new, null)`; an edit = `SetParams(same, json)`; every undo = `SetParams(old, oldJson)` | a setter per field (three undo shapes for one pair of values) |
| E4 | undo | `AssetEditCommand(Label, Mutate)` in AiShared; `BlueprintEditCommand` derives from it (unchanged for its callers); each sink gets an explicit arm — the blueprint sink's `default:` would otherwise report success for a no-op | a third "apply/undo" record for BTree / HSM (two implementations of one concept) · a per-panel undo stack (Ctrl+Z on the canvas would not reach it) |
| E5 | finding the view | BTree / HSM: `BlackboardAuthoringWindow.SetCanvasContextResolver`, installed by the registrar from its canvas window (the outline's precedent); used only when its context's asset IS the panel's asset. Blueprint: the `view` `Retarget` already receives | a new constructor argument on the window (a silent default to forget) |
| E6 | a DTO change | clears the overrides (they name another DTO's fields; for a blueprint they would be `BP1689`) and is ONE undo entry restoring both | keep the overrides (a compile error on the next build) |
| E7 | U3 rows | now show the EFFECTIVE value (`ParamsDefaults.Effective`), overridden ones marked "*" — D4's "(DTO default)" stood in for the missing `DefaultOf` | keep "(DTO default)" (the answer exists now) |

**As built** *(2026-10-13, ui, `CE-1061` U5b + `CE-1062`)* — the diagrams hold, with three deviations (⚠):
- ⚠ `ParamsDefaultsModel` and `ParamsDefaultsForm` live in `Hrot.Presentation/Behavior/ParamsDefaultsForm.cs`, beside `BehaviorParamsForm`
  (the one params form family), not in AiShared — both consumers (AiShared, Blueprints.Editor) reference it.
- ⚠ `AssetEdits.Run` takes the document's `UndoStack` (`GraphView.Undo`), not the `GraphView`: `GraphView.Execute` only forwards to it, and
  the rails build an `UndoStack` over a real sink without an ImGui-bound view. The window resolves `ctx.View.Undo`; the blueprint outline
  `_view?.Undo`. `BlueprintParamsDto.Run(asset, type, defaults, label, undo, markDirty)` + `Set(asset, type, defaults)`.
- ⚠ The "Params defaults" section opens by default (`DefaultOpen`) on both surfaces. ⚠ The override marker is "*", not the designed "●": the
  frame rail showed "?" — U+25CF is outside every glyph range `EditorFontService` loads (General Punctuation is in, so "—" is fine).
- `IParamsDtoAsset` is `ParamsDtoTypeId` · `CurrentParamsDefaults` · `SetParams(type, defaults)` (U5a's `SetParamsDto` is gone — the chooser
  is `SetParams(new, null)`). `ReservedParamsVariable.Retarget` takes the defaults. The form commits only when no ImGui item is active
  (one undo entry per drag / typed value). `ParamsFieldRow` = `(Name, TypeName, ValueJson, IsOverridden)`.
- `BlueprintEditCommand` now derives from `AssetEditCommand`; `BlueprintCommandSink`'s one arm matches the base (`ApplyBlueprintEdit` takes
  it); `BTreeCommandSink` / `HsmCommandSink` gained the arm.
- Rails: `BehaviorParamsFormTests.CE1061_EditingADefault_WritesOnlyThatKey_AndResetRemovesIt` (acceptance 4);
  `BehaviorTreeAssetModelTests.CE1062_ParamsEdits_UndoAndRedo_OnTheDocumentsStack`; `HsmAssetBlackboardTests.CE1062_TheHsmParamsWrite_IsUndoableThroughItsSink`;
  `BlueprintUndoUnificationTests.CE1062_TheParamsDtoChooserAndDefaults_AreUndoable`; `NodeOwnedVariableTests.CE1061_TheParamsRow_…` (E7);
  the frame rail now renders the defaults form. Red-proved: dropping the BTree sink arm, writing every field instead of the edited
  key, and narrowing the blueprint arm back to `BlueprintEditCommand` each turned their rail red.
- ⚠ Not proven: Ctrl+Z in the real editor reaching these entries (the rails drive the `UndoStack` directly; the resolver wiring is
  covered by the registrar, not a frame). With no document view open, an edit still applies but has no undo entry (the dashed path).

### 13.11 P5 — mandatory fields, the fast path, `GET /orders`, the order-form seam *(CE-2148; build-state: BUILT `2026-10-13`, behaviors — as-built at the end of this section)*

**INVENTORY** *(codebase-memory CLI `search_graph` `EntityOrders.*` (8), `.*MenuOrder.*` (12), `.*DtoJsonSchema.*` (3),
`.*MapPickable.*` (10), `.*GlobalActionRequested.*` (8), `.*ContextMenuProjector.*` (4) + grep for `OrderMenu.` callers; every file
below read whole)*:

| claim | code — how it IS | design basis |
|---|---|---|
| every operator order goes through `EntityOrders.Order` (menu, RTS, HTTP) | ✅ `MenuOrders.cs:85,95,102`, `RtsCommands.cs:90`, `DebugApiService.Orders.cs:73,111` | ✅ `DESIGN_Entity_Control.md` §3.1 (R-270) |
| the menu and the RTS tool fill exactly ONE field (`OrderMenu.Json(order, picked)`) | ✅ `OrderMenu.cs:129-134` | ✅ D4-E |
| an order with two pickable fields is hidden from the menu (`Several`) | ✅ `ContextMenuProjectorGizmo.cs:70` | ✅ D4-E "HTTP-only" — ⭐ superseded by F6: it needs the order FORM |
| `[MapPickableEntity]` presets never reach the pick | ✅ `MenuOrders.cs:86` calls `PickEntityAsync()` bare; the service takes `filterPresets` (`IMapPickService.cs:32`) | ✅ `DESIGN_Map_Picking_Unification` P5 |
| no field is mandatory; the schema has no `required` | ✅ `DtoJsonSchemaExtractor.cs:43-58` | ✅ F5 (R-2002) |
| a BadRequest refusal is HTTP 400 | ✅ `DebugApiService.Orders.cs:160-165` | — |
| `PickOf` reads fields (P8 done) | ✅ `OrderMenu.cs:79-91` | ✅ F11 |

```mermaid
classDiagram
  direction LR
  class OrderField { <<NEW record>> Name (JSON) · Type · Kind · Required · Presets }
  class OrderFieldKind { <<NEW enum>> MapPoint · MapEntity · Value }
  class OrderInfo { <<existing, CHANGED>> + Fields · Pick/PickField from the REQUIRED fields }
  class OrderMenu { <<existing, CHANGED>> + FieldsOf(dto) · Draft(order, units, context) · MissingIn(order, json) }
  class OrderContext { <<NEW record struct>> the gesture's Entity (network id) · Point [lat, lon] }
  class OrderDraft { <<NEW record>> Units · Order · Params JsonObject · Missing · Send(json) }
  class IOrderForm { <<NEW interface>> Open(draft) }
  class EntityOrders { <<existing, CHANGED>> Order refuses a missing Required field (BadRequest, names it) }
  class MenuOrders { <<existing, CHANGED>> draft → send · one pick (with presets) · or the form }
  class RtsCommands { <<existing, CHANGED>> the gesture is the context; incomplete → the form }
  class DtoJsonSchemaExtractor { <<existing, CHANGED>> + required }
  class DebugApiService { <<existing, CHANGED>> + GetOrders(entityId?) }
  class OrderForm { <<P5b, ui lane>> BehaviorParamsForm over the draft }
  OrderInfo *-- OrderField
  OrderField --> OrderFieldKind
  OrderMenu ..> OrderInfo : builds
  OrderMenu ..> OrderDraft : Draft
  OrderDraft ..> OrderContext : filled from
  MenuOrders ..> OrderMenu
  RtsCommands ..> OrderMenu
  MenuOrders ..> IOrderForm : incomplete draft
  RtsCommands ..> IOrderForm : incomplete draft
  OrderForm ..|> IOrderForm
  MenuOrders ..> EntityOrders
  RtsCommands ..> EntityOrders
  DebugApiService ..> EntityOrders : POST
  DebugApiService ..> OrderMenu : GET /orders
  DebugApiService ..> DtoJsonSchemaExtractor
  EntityOrders ..> OrderMenu : MissingIn
```

*What the picture shows that prose hid: ONE rule (`OrderMenu.MissingIn`) decides "complete", and it is asked twice — by the front-ends to
choose send / pick / form, and by `EntityOrders` as the refusal every sender gets (HTTP 400 included). Nothing downstream of
`EntityOrders` changes: the order on the wire is the same JSON.*

```mermaid
sequenceDiagram
  participant U as Operator
  participant F as MenuOrders / RtsCommands
  participant M as OrderMenu
  participant P as IMapPickService
  participant Form as IOrderForm (ui, P5b)
  participant O as EntityOrders
  U->>F: order (menu item / RTS gesture with its click)
  F->>M: Draft(order, units, context)
  M-->>F: draft (Params filled from the context, Missing)
  alt Missing is empty
    F->>O: Order(unit, name, json) per unit
  else one missing pickable field (menu)
    F->>P: PickLocationAsync / PickEntityAsync(presets)
    P-->>F: the pick (a later frame)
    F->>O: Order(unit, name, json + pick)
  else more is missing
    F->>Form: Open(draft)
    Form->>O: draft.Send(json) when the operator presses Send
  end
  O->>M: MissingIn(order, json)
  O-->>F: refused (BadRequest, names the field) or published
```

```mermaid
graph TD
  MIP[MapInteractionPack<br/>every live map host] -->|registers, ticks each frame| MO[MenuOrders]
  RTSG[RtsCommandGizmo<br/>input, RMB] -->|calls| RTS[RtsCommands]
  HTTP[DebugApiHost<br/>GET/POST /orders, HTTP thread → RunMain] --> SVC[DebugApiService]
  MO --> EO[EntityOrders]
  RTS --> EO
  SVC --> EO
  MO -.->|world singleton, absent until P5b| FORM[IOrderForm]
  RTS -.-> FORM
  style FORM stroke:#c00,stroke-dasharray: 5 5
```

*⭐ SUPERSEDED 2026-10-13 by §13.12 (CE-1059): the form is built and registers itself where a host draws it, so the dashed edge is live on windowed hosts. — What the module picture showed: until the ui lane registers an `IOrderForm` (P5b) the dashed edge is DEAD — an order that needs the
form is refused with "needs the order form" (logged), and the unit menu keeps hiding such orders so no menu item does nothing.*

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| P5-a | what "complete" means | every `[Required]` field present in the JSON (key matched case-insensitively, R-2005) and not null; an `EntityRef` of 0 is missing | a sender-side check only (HTTP and AI senders would skip it) |
| P5-b | which fields the context fills | a missing `[Required]` field of the context's kind, when the order has exactly ONE missing field of that kind; explicit JSON always wins | fill optional fields too (changes a default nobody asked to change, §13.3) |
| P5-c | `Pick` / `PickField` | computed over the REQUIRED fields: one missing pick ⇒ `Point` / `Entity`; none ⇒ `None`; anything else (two picks, a required number) ⇒ `Several` = needs the form | over all pickable fields (an optional pick would force a pick) |
| P5-d | where the form is found | an `IOrderForm` world singleton (the ui lane registers it); absent ⇒ refused + logged | a static registry (one process hosts several worlds in `--mode all`) |
| P5-e | the menu and `Several` | stays hidden until an `IOrderForm` exists (P5b flips it, showing `Name…`) | show it now (a menu item that does nothing) |
| P5-f | `GET /orders` | every order: name, gesture, pick, fields (name, kind, required, presets) and its schema with `required`; `?entityId=` narrows to the orders that unit fulfils | a per-order route (one call answers the vocabulary) |

**P5 as built** *(2026-10-13, behaviors, `CE-2148`; matches the diagrams above, three deviations)*:
- ⚠ `OrderFieldKind` is `Value · MapPoint · MapEntity` (not `Point · Entity`): the CycloneDDS code generator emits every enum of
  `Hrot.Common` into one IDL scope per source file, and `OrderPick` already declares `Point` / `Entity` (`idlc`: *"Declaration 'Point'
  collides"*). Enumerators of two enums in one file must not repeat.
- ⚠ `IOrderForm` carries `[ComponentId(GlobalComponentIds.IOrderForm)]` (= 367, measured free on backend, ui and behaviors): a managed
  world singleton needs an id, as `IGeographicTransform` has.
- `OrderMenu.Json` (one picked field) is retired — `OrderMenu.Draft` does its job for the menu and the RTS tool.
- Rails: `OrderVocabularyTests` (+5: required picks, `Several` = form, `MissingIn`, `Draft`, schema `required`), `MenuOrdersTests` (+2:
  the refusal names the field; an incomplete draft opens the form and sends through it), `DebugApiOrdersTests` (+1: `GET /orders`, a
  missing field is a 400). `MissingIn`'s entity-0 check compares JSON text — the rail caught that a `JsonValue` built from an `int` does not
  answer `TryGetValue<long>`. MCP: `list_orders` (catalog + SKILL.md regenerated).

### 13.12 P5b — the order form *(CE-1059, ui lane; build-state: BUILT `2026-10-13` — as-built at the end of this section; designed READY-TO-BUILD the same day — dispatched by [HANDOFF_Order_Form_Ui](blueprints/HANDOFF_Order_Form_Ui.md) at 846c8021d)*

🔒 **User, 2026-10-13:** *"some kind of parameter filling modeless floating form allowing for picking from 2d/3d map … and/or list
picker with incremental search, but avoidable for simpler orders where RTS style is desired"*.

**INVENTORY** *(codebase-memory CLI `search_graph` Class + Interface: `.*OrderForm.*` (1: `IOrderForm`), `.*Designation.*` (4),
`.*MapPick.*` (10 + 2 interfaces), `.*EntityFilter.*` (2 + 2 interfaces), `.*ParamsForm.*|.*ParamsEditor.*` (3),
`.*EntityList.*|.*EntityPicker.*` (3, no list source); grep for every `new CanvasMapPickAdapter`, `.DrawFrame()`, `BehaviorParamsForm.`
caller; every file named below read whole)*:

| claim | code — how it IS | design basis |
|---|---|---|
| ONE params form exists and is drawn by the mission panel and the AI details view | ✅ `BehaviorParamsForm.cs:24`, `MissionPanel.cs:508`, `EntityAiDetailsView.cs:323` | ✅ `DESIGN_Sensors_And_Doctrine.md` §7.6b (CE-1023) |
| a pickable field is drawn with a map pick button by its TYPE, through `IMapPickContext`; the broker turns `IMapPickService` into per-frame polling | ✅ `ComponentEditDrawer.cs:326-365`, `MapPickBroker.cs:17` | ✅ `DESIGN_Map_Picking_Unification.md` P4/P5 |
| no entity LIST source exists for the fuzzy picker | ✅ graph: no `*EntityList*` / list source class; `PickerRegistry.OpenPicker(request, onChosen)` has no cancel callback (`PickerRegistry.cs:85`) | ⛔ searched docs/ + .dev/, none found (F6 names it new) |
| ⚠ map entity picks honour `[MapPickableEntity]` presets ONLY on IG and the Editor: CGF and SimHost build `CanvasMapPickAdapter` with no filter factory ⇒ match-all | ✅ `IgApplication.cs:536`, `EditorSubsystem.cs:2385` pass `HrotEntityFilterFactory`; `CgfSubsystem.cs:1900`, `SimHostVisualization.cs:368` do not; default `MatchAllFilterFactory` (`CanvasMapPickAdapter.cs:29`) | ✅ `MapLayerAssignmentSystem` (which the filter reads) runs on all four hosts (`CgfSubsystem.cs:1482`, `SimHostApp.cs:542`, `EditorSubsystem.cs:1823`, IG `MapLayerModule`) ⇒ the filter would work everywhere — **CE-1060** |
| 3-D picks need no new code: the location and entity pick gizmos run through the unchanged input chain | ✅ `CanvasMapPickAdapter.cs:94` (gizmo on the canvas), `EntityBoxPicker.cs` | ✅ `DESIGN_Map_3D_Mode.md` §3.8 (built) — ⚠ not visually checked here |
| the four windowed hosts draw an ImGui frame hook: SimHost / IG call `EntityAuthoring.DrawFrame()`, Editor / CGF draw their shell pickers | ✅ `SimHostApp.cs:665`, `IgApplication.cs:1365`, `EditorSubsystem.cs:3051`, `CgfSubsystem.cs:1867` | ✅ §5 "One wiring" of `DESIGN_Add_Entity_Picker.md` |
| no shipped order is `Several` today (Move: `Location`, Attack: `Target`, Hold: none) ⇒ the form is reached by "Order with options" until an order with two picks or a required number ships | ✅ `OrderDtos.cs` | ✅ §13.11 P5-c |
| a menu click carries only (action id, entity) — no modifier, no point | ✅ `GlobalActionRequestedEvent.cs:15-20` | ✅ §13 inventory |

```mermaid
classDiagram
  direction LR
  class IOrderForm { <<existing, behaviors>> Open(draft) }
  class OrderDraft { <<existing, behaviors>> Units · Order · Params · Missing · Send(json) }
  class OrderForm { <<NEW>> Open(draft) · Draw() — registers itself as the world's IOrderForm on its FIRST draw · Entries }
  class OrderFormEntry { <<NEW, no ImGui>> Draft · Session · Json() = Params + changed fields · Missing · Remember · Send() · Results }
  class BehaviorParamsForm { <<existing>> Open · DrawFields · CommitToJson }
  class MapPickBroker { <<existing, CHANGED>> + EntityList opener · CanListEntities · RequestEntityListPick }
  class IMapPickContext { <<existing, CHANGED>> + CanListEntities (default false) · RequestEntityListPick (default no-op) }
  class ScopedMapPickContext { <<existing, CHANGED>> forwards the two }
  class ComponentEditDrawer { <<existing, CHANGED>> EntityRef leaf: Pick Entity + List… }
  class EntityListSource { <<NEW>> Entries(world, filter, exclude) → PickerEntry per networked entity }
  class HrotEntityFilterFactory { <<existing, MOVED Hrot.IG → Hrot.Presentation.Map>> presets → layer mask }
  class CanvasMapPickAdapter { <<existing, CHANGED>> no factory + a world ⇒ HrotEntityFilterFactory (CE-1060) }
  class PickerRegistry { <<existing, NodeEditor.UI>> OpenPicker · DrawFrame }
  class OrderDesignations { <<existing, behaviors>> Set · Of · KindOf }
  class DesignationOverlayGizmo { <<NEW>> passive global gizmo: draws each selected unit's designations }
  class MenuOrders { <<existing, CHANGED>> Order with options (ids 480+) · Designate over the selection · Selected }
  class ContextMenuProjectorGizmo { <<existing, CHANGED>> form registered ⇒ Several as "Name…" + "Order with options" submenu }
  OrderForm ..|> IOrderForm
  OrderForm *-- OrderFormEntry
  OrderFormEntry --> OrderDraft
  OrderFormEntry ..> BehaviorParamsForm
  OrderFormEntry ..> OrderDesignations : Remember
  OrderForm --> MapPickBroker : one, scoped per entry
  MapPickBroker ..|> IMapPickContext
  ScopedMapPickContext ..|> IMapPickContext
  ComponentEditDrawer ..> IMapPickContext
  MapPickBroker ..> PickerRegistry : list pick
  MapPickBroker ..> EntityListSource
  EntityListSource ..> HrotEntityFilterFactory
  CanvasMapPickAdapter ..> HrotEntityFilterFactory
  DesignationOverlayGizmo ..> OrderDesignations : reads
  MenuOrders ..> IOrderForm
  ContextMenuProjectorGizmo ..> IOrderForm : registered?
```

*What the picture shows that prose hid: the form adds no second editor, no second pick path and no second entity filter — the list pick
is one more way the SAME broker answers the SAME `TryConsumeEntityPick`, so every params form (mission panel, AI view) can offer it,
and the list and the map pick narrow by ONE preset rule.*

```mermaid
sequenceDiagram
  participant U as Operator
  participant MO as MenuOrders
  participant OM as OrderMenu
  participant F as OrderForm
  participant E as OrderFormEntry
  participant B as MapPickBroker
  participant P as IMapPickService / PickerRegistry
  participant EO as EntityOrders
  U->>MO: "Order with options › Move" (or a Several order "Name…")
  MO->>OM: Draft(order, selected units ∋ clicked, context none)
  MO->>F: Open(draft)
  F->>E: new entry, session over the DTO seeded from draft.Params
  loop every ImGui frame (host: mi.DrawOperatorUi)
    F->>E: DrawFields(session, scoped broker)
    U->>B: Pick Map / Pick Entity / List…
    B->>P: PickLocationAsync / PickEntityAsync(presets) / OpenPicker(entities matching presets)
    P-->>B: the pick (a later frame)
    B-->>E: TryConsume… ⇒ the field
    E->>OM: MissingIn(order, Json()) ⇒ Send enabled?
  end
  U->>E: Send
  E->>EO: draft.Send(Json()) — once per unit
  EO-->>E: results (refusals shown in the form)
  E->>E: Remember ⇒ OrderDesignations.Set(unit, kind, value) for each designatable field sent
```

```mermaid
graph TD
  MIP[MapInteractionPack<br/>live map host, not a replay] -->|builds, registers actions| MO[MenuOrders]
  MIP -->|builds| OF[OrderForm]
  MIP -->|registers, ticks each frame| OV[DesignationOverlayGizmo<br/>GlobalGizmoManager]
  HOST[Editor · CGF · SimHost · IG<br/>ImGui frame] -->|mi.DrawOperatorUi each frame| OF
  OF -->|first draw: SetSingletonManaged| ISF[IOrderForm world singleton]
  CMP[ContextMenuProjectorGizmo] -->|reads| ISF
  MO -->|OpenForm| ISF
  RTS[RtsCommands] -->|OpenForm| ISF
  HEADLESS[headless host / test<br/>never draws] -.->|no draw ⇒ never registered| ISF
  style HEADLESS stroke:#c00,stroke-dasharray: 5 5
```

*What the module picture shows: the form is OFFERED exactly where it is DRAWN — it registers itself on its first draw, so a headless
node (dashed) never shows "Name…" or "Order with options", by construction rather than by a flag each host must set.*

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| O1 | what the form sends | `draft.Params` plus only the fields the operator CHANGED (compared with the value the session opened with); `OrderMenu.MissingIn` over that JSON enables Send — the one rule | the whole committed DTO (a never-picked `[Required]` point serialises as `[0,0]`, which `MissingIn` counts as set) |
| O2 | where it lives, who draws it | built by `MapInteractionPack` beside `MenuOrders` (live hosts only); every windowed host calls `mi.DrawOperatorUi()` once per ImGui frame (the authoring pickers + the form); the form registers itself as `IOrderForm` on its first draw | register at build (a headless pack offers a form nobody draws) · a context flag (one more input four hosts must remember) |
| O3 | the searchable entity list | `MapPickBroker` gets an optional list opener (the map's `PickerRegistry`); `IMapPickContext` gains `CanListEntities` / `RequestEntityListPick` as default members; the drawer shows **List…** beside **Pick Entity** when the context can list; entries = networked entities matching the field's presets, named by `EntityInfo.Name`, foldered by side | a combo private to the form (a second entity chooser the mission panel and the AI view could not use) |
| O4 | one preset rule (CE-1060) | move `HrotEntityFilterFactory` to `Hrot.Presentation.Map` (same name); `CanvasMapPickAdapter` defaults to it when it has a world; the list uses the same factory | a list-only filter (the list and the map would disagree on what "a route" is) |
| O5 | the unit menu | with a form registered: a `Several` order shows as `Name…` (its own id ⇒ `MenuOrders.Begin` ⇒ the form); an **Order with options** submenu lists every offered order (ids `480 + index`, 64 reserved, ⇒ the form prefilled) | a Shift-click modifier (a relayed menu click carries no modifier) |
| O6 ⛔ SUPERSEDED `2026-11-07` by R-4162 — every menu command acts on the selection; right-clicking an unselected entity selects it alone ([Action Catalogue §8](UX/DESIGN_Action_Catalogue.md)) | several selected units | Designate › Set… and Order with options apply to the SELECTION when the clicked unit is in it, else to the clicked unit; plain menu orders stay one unit | every menu order on the selection (changes behaviour nobody asked to change) |
| O7 | the remember tick | on Send, every designatable field (`OrderDesignations.KindOf`) present in the sent JSON is stored for every unit of the draft | remember on every send (silent hidden state, §13.3) |
| O8 | the designation overlay | a passive global gizmo (the `LayerControlGizmo` shape) registered by the pack: for each SELECTED unit, a dashed line to each designation — target (red), point (green, + ring), route (amber, its waypoints drawn), area (blue, its outline drawn) | an entity projector (draws for every unit, not the selection) |
| O9 | 3-D | no new code — picks run through the unchanged input chain (`DESIGN_Map_3D_Mode.md` §3.8) | a 3-D-only pick path |

**P5b as built** *(2026-10-13, ui, `CE-1059` + `CE-1060`; matches the three diagrams above — deviations marked ⚠)*:
- `Hrot.Presentation/Orders/`: `OrderForm` (`IOrderForm`; `Draw()` registers it and draws one ImGui window per open draft — fields,
  "Remember as designations" when the order has a designatable field, "Missing: …", Send disabled until nothing is missing, Cancel, Esc
  on the focused form, refusals listed; a form whose Send every unit accepted closes), `OrderFormEntry` (the headless model: `Json()`,
  `Missing`, `Send()`, `Remember`), `EntityListSource` (entries + `Opener` for the broker), `DesignationOverlayGizmo`.
- `MapInteraction.OrderForm` + `DrawOperatorUi()`; the four windowed hosts call `DrawOperatorUi()` once per ImGui frame (SimHost / IG
  replaced their `EntityAuthoring.DrawFrame()` call; the Editor / CGF call it after their shell pickers). The rail
  `EveryWindowedMapHostUsesTheOneEntityAuthoringWiring` now requires it.
- `IMapPickContext.CanListEntities` / `RequestEntityListPick` (default members), forwarded by `ScopedMapPickContext`; `MapPickBroker.EntityList`;
  `ComponentEditDrawer` draws **List…** after **Pick Entity** when the context can list. ⚠ The list sets NOTHING pending while it is open
  (`PickerRegistry.OpenPicker` has no cancel callback, so a pending state could hang); the choice lands as a completed entity pick.
- ⚠ O4 refined: `CanvasMapPickAdapter`'s default (with a world) narrows only a pick that HAS presets, and only where
  `MapDisplayComponent` is registered; a preset-less pick stays match-all, as it was on CGF / SimHost. (`HrotEntityFilterFactory` with no
  presets requires a layer mask, which would have newly hidden unclassified entities there.) The Editor no longer passes the factory (the
  default is the same rule); IG still passes its own instance of the same class.
- `ContextMenuProjectorGizmo.OrderItem(order, degraded, form)` — the per-order item, factored out so the `Several` ⇒ `Name…` rule has a rail
  (no shipped order is `Several`); menu-cache flag 8 = "a form is registered here". `GlobalActionIds.OrderWithOptionsBase = 480`, 64 ids.
- `MenuOrders.Selected` (set by the pack): Designate › Set… / Clear and Order with options act on the selection the clicked unit is in.
- Rails (`MenuOrdersTests`, the feature's suite): `CE1059_ATwoPickOrder_OpensTheFormPrefilled_SendsOncePerUnit_AndAnIncompleteFormSendsNothing`,
  `CE1059_OrderWithOptions_OrdersTheSelection_ThroughTheForm_AndRemembersThePoint`, `CE1059_TheMenu_OffersTheForm_OnlyWhereOneIsRegistered`,
  `CE1059_DesignateOnASelection_SetsEveryUnit_AndTheOverlayDrawsIt`, `CE1059_TheEntityList_AnswersThroughTheSamePick_AndLeavesOutTheOrderedUnits`.
- ⭐ **2026-10-13 (user: "add the entity list to the mission panel and AI view too")** — `MissionPanel.EntityList` (init, forwards to its
  broker) and `EntityListSource.Opener(Func<EntityRepository?>, …)` (world and registry read at OPEN time: hosts build panels before
  their world). Passed by the Editor (its mission panel, the Scenario view's mission panel, the AI view's broker) and CGF (its mission
  panel), each over its shell pickers. ⛔ ExCon's mission panel stays map-only: ExCon holds no local entity world (its picks go to a
  remote IG). Rails: `MissionPanelRegistryTests.CE1059_TheEntityList_ReachesTheTasksParamsForm_AtTheTasksScope`;
  `TheScenarioWindowsAreSharedTests.EveryParamsFormHostPassesTheEntityList` (the silent-default rule, per host).
- ⛔ Not built: an RTS modifier that opens the form (F6 "or on request") — the menu's Order with options covers it. ⚠ Not visually checked
  on a real window (2-D or 3-D).

### 13.13 CE-3187 — one shared JSON options instance *(R-2005 / R-2007, F12; build-state: BUILT `2026-10-13`, backend — CE-3191 carries the calls that pass no options)*

```mermaid
classDiagram
  class FdpJsonOptionsRegistry {
    <<Fdp.Core, existing>>
    +DefaultRelaxed : JsonSerializerOptions
    +Indented : JsonSerializerOptions
    +Derive(delta, indented) JsonSerializerOptions
  }
  class OneSharedJsonOptionsTests {
    <<Fdp.Core.Tests, new rail>>
    -Exempt : path to (count, why)
  }
  class DerivedSite {
    <<call site>>
    shared settings + ONE named delta
  }
  class ExemptSite {
    <<call site>>
    netstandard2.0 / external lib / published contract
  }
  FdpJsonOptionsRegistry <.. DerivedSite : Derive(...)
  OneSharedJsonOptionsTests ..> ExemptSite : allow-list, shrink only
  OneSharedJsonOptionsTests ..> FdpJsonOptionsRegistry : the only other legal source
```
*What the picture shows that prose hid: there are exactly three legal sources of options — the two singletons and `Derive` — and every
other construction is a NAMED exemption the rail counts. A variant can no longer drop a shared setting by forgetting it.*

**As built `2026-10-13`.** Inventory (grep over two spellings, `new JsonSerializerOptions` and a target-typed `= new(`; three read-only
classification sweeps, one per area): **72 production sites**, not the 42 the row first counted (the target-typed spelling was missed).

| verdict | sites | where |
|---|---|---|
| ⭐ the shared instance as-is (`DefaultRelaxed` / `Indented`) | 44 | orchestration aggregators and translators, SimHost config, scenario DOM writes, breakpoint session / watch / clipboard files, `DefaultValueAuthoring` (now the runtime's own parser), blueprint clipboard / preferences / event catalog, replay search / export fallback, window and dialog settings, navigation snapshot |
| ⭐ `Derive` with a named delta | 11 | `HrotJsonOptions` (camelCase) · `PanelDump` (camelCase, nulls kept — goldens pin them) · DebugApi envelope (camelCase, nulls kept) · DebugApi dump/patch (NaN-safe converters first) · DebugApi command reader (unmapped refused, per-perspective `Entity` converter) · recording export ×3 (diff-node, compact-diff-list, `Entity` converters) · `EntityRefRemap` (relaxed encoder) |
| ⭐ deleted (unused) | 3 | `MissionPanel`, `CgfNodes`, `HillAttackTankNodes` |
| ⛔ exempt, on the rail with a reason | 17 in 16 files | the registry (3) · FastBTree / GizmoMap / StructEdit (external, no `Fdp.Core`) · BTree / HSM / params-DTO / blueprint asset formats, debug map, fragment cloner (`netstandard2.0`) · DebugApi spawn transform (documented `{x,y,z}` objects) · Stride camera bookmarks (per-user files store vector objects) |

**Enums (R-2007) on the options half:** four readers that accepted integers now refuse them — the DebugApi patch reader (HN-002's
integer tolerance retired; the API emits names and round-trip still holds), the DebugApi command reader (CE-3168's "by name or number"),
the search-predicate reader, and the blueprint clipboard. Writers that printed numbers now print names: `ClusterUiCache` payloads
(display only), breakpoint session / watch / clipboard files, `DefaultValueAuthoring`, the recording export's reflection fallback.

**The data half, built `2026-10-13`:**
- **43 numeric enum values converted to names in 9 blueprint files.**
  - 8 under `Hrot.Blueprints.Tests/TestAssets/Recipes/`, plus `HealthThresholdReaction.bp.json`'s When condition (`"Operator": 0` → `"And"`).
  - The edit touched only those values, and each file still parses to the same tree apart from them.
  - The keys involved: `Dispatch`, `TierHint`, graph `Kind`, Return `Status`, When `Mode` / `Edges`, `EqsResult.Trigger`, `ValueChanged.Source`, `Primitive.Intent`.
- **The emitted When-condition reader passes the shared options** (`InstanceEmitter.cs`, `EmitInitializePredicates`).
  - It used to pass none, which accepted numbers and would have rejected names.
- **The four asset readers refuse integers** (`JsonStringEnumConverter(null, allowIntegerValues: false)`, which is `netstandard2.0`-safe).
  - They are BTree, HSM, blueprint, and the fragment cloner.
  - So a number in an asset is now a load error, never a silent read.
- **One test read an asset with default options** (`SquadPrimitiveNodeTests`). It passed only because the file stored numbers, and now loads through `BlueprintJsonServices`.

**CE-3191 — calls that pass NO options, built `2026-10-13`** *(user approved the lean the same day)*.

**Scope.**
- Inventory: 252 `JsonSerializer` calls read in full, multi-line calls included.
- 42 of them passed no options.
- Generators: none of the code generators emits a no-options call.

**What was done with the 42.**
- 34 plain swaps take `DefaultRelaxed`. These are the orchestration translators and aggregators (each writer/reader pair changed together), the IG and its capabilities publisher, ExCon, the Presentation spawner and placement code, gizmo settings files, the road network loader, and the scenario header fields.
- 5 stay exempt, each with a reason on the allow-list (see the rail below):
  - NodeEdit, an external library.
  - `ParamsDtoAsset` ×2 and `Stage5_Schedule` ×1, both built for `netstandard2.0`.
- 3 were live bugs, and the shared options alone would not have fixed them:
  - **Map overlay styles were lost on the wire.** `MapVisualOverlayEgressTranslator` serialized `MapOverlayStyle`, whose colours are fields and whose properties are `[JsonIgnore]`, so the payload was `{}`. It now sends the type's own `ToJson()`, the hex-string form `FromJson` reads.
  - **The debug API's spawn route bound no component field.** The `components[i].data` read now uses `DebugApiPatchOptions`, so fields bind and both vector shapes are accepted.
  - **`HrotHandlerAdapter`** (latent): a numeric enum would have thrown on the reader. It now uses the shared options.
- One more defect, found while classifying: the ExCon time-scale command (`NedTimeControlGateway`) sent a bare number, while `ClusterMaster` reads `SetTimeScalePayloadDto`. The bind error was swallowed and the scale fell back to 1.0, so the control never worked. The payload is now `SetTimeScalePayload(scale)`, the DTO.

**Rails.**
- `OneSharedJsonOptionsTests.EveryProductionSerializerCall_PassesOptions_OrIsAnExemptionWithAReason`: a shrink-only allow-list of no-options calls.
  - It is a tripwire, not proof: it misses `Deserialize(json, type)`, and it skips calls inside string literals.
- `OrchestrationSchemaTests.TheGatewaysSetTimeScalePayload_IsWhatTheMasterReads`.
- `SpawnTransformBindsTests.AComponentInASpawnBodyBindsItsFields` (both vector shapes).

## 14. CE-4350 — the tasks a unit is OFFERED fit it: the behaviour filter by CLASS *(behaviors, `2026-11-08`, overnight O-2 · build-state: BUILT `2026-11-08` — as-built at the end of this section)*

🔒 User report (CE-4350): *the entity mission plan editor offers tasks / behaviours that do not fit the entity's type.* ⭐ §5 already ruled the
target — **"behaviour filter per type: the class table (classes declared by the order behaviour's name, or by a class list on a non-order
behaviour)"** — and it was never built. This section builds it.

INVENTORY *(measured)*: `search_graph name_pattern=".*(ActionAvailab|Requires|TaskPicker|MissionTask|TaskCatalog|OrderCatalog).*" label=Class` ⇒ 3
(`DomainMissionTask`, `MissionTask`, a test attribute — no task catalogue exists); grep: the "+ Add task" popup (`OrdersTab.cs:202-215`) lists Wait,
the ORDERS through `OrderMenu.OfferedFor(dis)` (already by class, CE-2143 ✓) and the BEHAVIOURS through
`ScenarioMissionService.GetAvailableBehaviorChoices` (`ScenarioMissionService.cs:70`): ① `BehaviorCatalog.GetValidBehaviors(tkbType)` — a switch over
**11 TKB type ids** onto `BehaviorCategory` lists, `s_defaultBehaviors` for every other type; ② ⛔ **`AppendEditorBTreeBehaviors` then appends EVERY
registered behaviour of every technology that is not already listed** (its own comment: *"INTERIM … available to every entity type"*) ⇒ **the
cause of CE-4350**: a tank is offered the infantry drills, a squad the vehicle ones. 118 `[Behavior]` declarations carry `Categories`
(Commander 33 · Objective 19 · AllMilitary 19 · MilitaryApc 14 · Infantry|Insurgent 12 · …). The tabs' `Requires` is a component AND
(`DetailsViewRegistry.Evaluate` → `RequirementsMet`, `DetailsViewRegistry.cs:100-119`); `ActionDecl` itself carries no `Requires` yet.

```mermaid
classDiagram
  class BehaviorAttribute {
    <<EXISTING · Hrot.Core>>
    Categories : BehaviorCategory
    +Classes : string[]  NEW — class names (EntityClassTable)
    +Requires : Type[]  NEW — components the entity must carry (equipment)
  }
  class BehaviorFit {
    <<NEW · Hrot.Core/Tkb — the ONE filter>>
    +ClassesOf(behaviour) : the declared Classes, else the order name's class prefix, else the category table
    +Fits(table, dis, behaviour, probe) : bool
  }
  class CategoryClasses {
    <<NEW · inside BehaviorFit — the ONE translation>>
    Infantry, Insurgent → Infantry · Civilian → Civilian · MilitaryApc → LandPlatform · Commander → Unit · Objective / Trigger → their classes
  }
  class EntityClassTable { <<EXISTING>> +ChainContains(dis, name) }
  class OrderResolver { <<EXISTING>> orders by class (CE-2142) }
  class ComponentRequirements {
    <<NEW · Hrot.Common — moved out of DetailsViewRegistry.RequirementsMet>>
    +Met(probe, entity, Type[]) : bool  AND
  }
  class DetailsViewRegistry { <<EXISTING>> tabs' Requires }
  class ScenarioMissionService { <<EXISTING>> GetAvailableBehaviorChoices }
  class BehaviorCatalog { <<EXISTING — the TKB-id switch RETIRED>> }
  BehaviorFit --> EntityClassTable
  BehaviorFit --> CategoryClasses
  BehaviorFit --> ComponentRequirements
  DetailsViewRegistry --> ComponentRequirements
  ScenarioMissionService --> BehaviorFit : every behaviour, curated AND authored
  BehaviorCatalog ..> BehaviorFit : delegates
```

*What the picture shows that the prose hid:* the editor's behaviour list and the unit's order list end at the SAME class table (orders through
`OrderResolver`, behaviours through `BehaviorFit`), and the equipment check is the tabs' own `Requires` — two filters become one vocabulary.

```mermaid
sequenceDiagram
  participant OT as OrdersTab "+ Add task"
  participant S as ScenarioMissionService
  participant R as BehaviorRegistry (every technology)
  participant F as BehaviorFit
  participant C as EntityClassTable
  OT->>S: GetAvailableBehaviorChoices(net)
  S->>R: registered names (curated + authored)
  loop each behaviour (no SOP)
    S->>F: Fits(table, dis, behaviour, probe)
    F->>C: ChainContains(dis, class) for its classes
    F->>F: Requires met (ComponentRequirements)
  end
  S-->>OT: the fitting behaviours, grouped
```

```mermaid
graph TD
  ED[Hrot.Editor.AiShared OrdersTab — editor, every host's Details] --> SMS[Hrot.Presentation ScenarioMissionService]
  EXC[ExCon MissionEditorService] --> BC[Hrot.Core BehaviorCatalog]
  SMS --> BF[Hrot.Core BehaviorFit]
  BC --> BF
  BF --> ECT[Hrot.Core EntityClassTable]
  BF --> CR[Hrot.Common ComponentRequirements]
  DVR[Hrot.Editor.AiShared DetailsViewRegistry] --> CR
```

*Module picture:* `BehaviorFit` sits in `Hrot.Core` beside `EntityClassTable` and `OrderResolver`, so the editor, ExCon and the HTTP/MCP order
path all ask ONE place; ⚠ if `ComponentRequirements` cannot live where `Hrot.Core` sees it, `BehaviorFit` takes the probe as a delegate and the
AND loop stays in ONE helper both callers use.

| rule | lean (taken overnight, R-4156: no question) |
|---|---|
| a behaviour's classes | ① `Classes` declared on `[Behavior]`; ② else an order behaviour's name prefix `<Class><Order>` (`PersonMove` → `Person`), the same split `OrderResolver` uses; ③ else its `Categories` through ONE translation table |
| an authored asset (BTree / HSM / blueprint) with no class | ⚠ still offered to every entity, listed under its group — until assets can declare classes (a later step); ⛔ not hidden: the user would lose behaviours they authored |
| equipment | `Requires` component types, the tabs' AND; declared only where measured (a fire behaviour needs the weapon component every armed spawn carries — measure which) |
| the 11-id switch | retired; ⭐ a GOLDEN pins every built-in TKB type's list before / after, every difference named |

### 14.1 AS-BUILT *(`2026-11-08`, behaviors, O-2)*

| what | where |
|---|---|
| `[Behavior]` takes `Classes` (string[]) and `Requires` (Type[]); the ONE scan records both on `BehaviorDeclaration` (`Classes`, `Requires`) — the curated source generator reads only `Params` / `Curated` / `ParamsType` / `Group` by name, so the new named args pass through (build clean) | `BehaviorAttribute.cs`, `ParamsDtoRegistry.cs` (`FromDeclarations`) |
| `BehaviorFit` (Hrot.Core/Tkb): `ClassesOf` = declared `Classes` → the order name's class prefix → `CategoryClasses`; `Fits` = any class in the DIS chain AND `Requires`; no class at all ⇒ an authored asset ⇒ fits everyone (rule 2). Cached per registry for the shipped table | `Hrot.Core/Tkb/BehaviorFit.cs:28` (`CategoryClasses`), `:56` (`ClassesOf`), `:86` (`Fits`) |
| the order split is shared: `OrderResolver.BehaviourName` builds `<Class><Order>`, `ClassOfBehaviour` is its inverse (prefix must be a table class, else it falls to the categories) | `OrderResolver.cs:44, :59, :61` |
| the component AND is one helper, `ComponentRequirements.Met`; `DetailsViewRegistry.RequirementsMet` and `BehaviorFit` both call it | `Hrot.Core/Tkb/ComponentRequirements.cs`, `DetailsViewRegistry.cs:169` |
| `GetAvailableBehaviorChoices` = every registered behaviour (curated AND authored, every technology; SOPs still removed) through `FittingBehaviours`: a declared behaviour must `Fit`, an undeclared one (an authored asset) is kept if its brain tier is BTree / HSM / blueprint. `AppendEditorBTreeBehaviors` and its "all to all" are gone | `ScenarioMissionService.cs:72, :129` |
| `BehaviorCatalog.GetValidBehaviors(tkbType)` keeps its signature for ExCon / the HTTP list and delegates to `BehaviorFit` over the built-in TKB's DIS type; the 11-id switch and the civilian lists are retired | `BehaviorCatalog.cs:38, :41` |
| `OrdersTab.LastAddMenu` — what the popup listed in the last drawn frame (for the frame rail) | `OrdersTab.cs:252` |
| `Eject` and `AirArmedSearch` declare `Classes = {"AirPlatform"}` (they are aircraft behaviours filed under the MilitaryApc category) | `EjectAndEvadeBehaviors.cs:145`, `AirArmedSearchBehavior.cs:70` |

**Deviations from the design above — each with its measured reason**

| deviation | why |
|---|---|
| `ComponentRequirements` lives in **Hrot.Core**, not Hrot.Common | `BehaviorFit` is in Core and Core cannot see Common (the design's own ⚠) |
| `MilitaryApc` → **`Armor`, `WheeledUtility`, `SelfPropelledArtillery`, `AirPlatform`**, not one class | the shipped military land types span three classes (tank 1.1.\*.1 + IFV/APC \*.2 = Armor; HMMWV and the technicals \*.6 = WheeledUtility; M109 \*.4) and no single class covers them without `Car` (1.1.\*.81, the civilian traffic) — `LandPlatform` holds the cars. `AirPlatform` because the category also meant military aircraft (`MoveToLocation`, `Idle` were offered to a helicopter before); the golden showed them vanish without it |
| `Infantry` / `Insurgent` → `Infantry` **and `SecurityForce`** | the security forces (3.1.\*.3: shield, baton, launcher) run the infantry drills (`BatonCharge` is AllMilitary); without it they lost 71 behaviours with nothing replacing them |
| `Objective` / `Trigger` → **pseudo-classes matched on the TKB type id** (8860 / 8861) | measured: both templates carry NO DIS type (DIS `none`), so no class of the table names them |
| `BehaviorFit.Fits` takes the registry and the TKB type besides the DIS | the order name is read from the DTO the registry holds; the pseudo-classes need the TKB id |
| `BehaviorCatalog` for an unknown TKB id returns the short default list | the old switch keyed on the legacy ids 502–505, which have no template (the urban catalogue's are 2001–2003) — three tests moved to the real ids |
| **equipment `Requires` NOT declared on any behaviour** | measured: `WeaponState` sits on the weapon MOUNT entities (child parts, `WeaponMountQuery.EnumerateMounts` — the owner carries it only when it is its own primary mount), not on the unit; the unit carries no component that says "armed" reliably. A declared `Requires` would hide fire behaviours from armed units. The mechanism is built and railed (`BehaviorFitTests`); it waits for a unit-level marker |
| `WanderCivil` / `PanicFlee` | registered nowhere in production (only names in demo constants), so nothing to declare; the Core test host declares them with `Classes = {Civilian, Car}` |

**The golden** — `Hrot.Editor.Tests/Catalog/OfferedBehaviours.golden.txt` (62 built-in TKB types, `before` recorded at HEAD, `after` now). BEFORE: **161 behaviours for every type** (all to all). Diff shape, per group (nothing is ever ADDED; every removal is a declared curated behaviour — a rail proves no authored one is removed):

| types | before → after | what disappears |
|---|---|---|
| 12 military vehicles (tanks 100, 103; IFVs 101, 2001; HMMWVs 102, 111; technicals 104–106, 108–110) | 161 → 77 | the infantry/person/squad/platoon drills and orders, civilian brains, objectives |
| 107 M109 self-propelled howitzer | 161 → 78 | same, but keeps `SelfPropelledArtilleryStrike` |
| 23 people (riflemen 200–211, 2002–2009, security forces 1201–1203) | 161 → 90 | `Platform*` / `Air*` / vehicle drills, squad and platoon commands, civilian brains, objectives |
| 4 civilians 1101–1104 | 161 → 65 | all combat drills and vehicle behaviours; keeps `CivilianHsm`, `CivilianReact`, `PersonMove` / `Hold` |
| 8 civilian cars 1002, 1050–1056 | 161 → 54 | everything military; keeps the `Platform*` order behaviours (a car is a platform) |
| 7 aircraft 400–406 | 161 → 81 | ground vehicle and infantry behaviours; keeps `Eject`, `AirPlatform*`, `MoveToLocation` |
| 301, 303, 305 tank / infantry platoons | 161 → 79 | vehicle and person behaviours, `InfantrySquad*` orders |
| 302 infantry squad | 161 → 82 | vehicle behaviours, person orders |
| 304 artillery battery | 161 → 80 | same as a unit |
| 8860 objective / 8861 trigger | 161 → 69 / 51 | every unit behaviour; the objective keeps the objective brains, the trigger keeps `Trigger` |

⚠ **Known limit (a later step, not a defect of the filter):** the categories are coarse — `AllMilitary` behaviours (`HoldTheLine`, `BreachDoor`, `TriggerIed` …) are still offered to a tank, because their declaration says so; tightening one is a `Classes = …` on that `[Behavior]`. Authored BTree / HSM / blueprint assets still fit everyone (rule 2).

**Rails:** `BehaviorFitTests` (Hrot.Core.Tests, 6) · `TheOfferedBehavioursFitTheEntityTests` (Hrot.Editor.Tests: the golden + tank / squad / rifleman / civilian / aircraft / objective + authored-asset rails) · `TheOrdersAddTaskPopupFitsTheEntityTests` (a real ImGui frame of the Orders tab's open popup for a tank and a squad, `xvfb-run -a`).


## 15. CE-4612 — orders as TYPED state, not behaviour names *(behaviors, `2026-11-14` · build-state: BUILT `2026-11-14` · R-4251 R-D11 A′ steps ①–⑤; ⛔ step ⑥, routing the 18 `CommandOrders.Assign` sites, is NOT here)*

🔒 User (R-D11): *"name comparisons to find out what entity is doing is pretty fragile"*. 📄 basis: [Aggregate Squad §17.2 R-D11](designs/aggregate-units/DESIGN_Aggregate_Squad.md).

### 15.0 INVENTORY *(step ①; `scripts/cbm.sh search_graph name_pattern ".*(CurrentOrder|OrderKind|CommandOrders|OrderJournal).*"` (27 rows: `OrderKind` + its vocabulary rail, no `CurrentOrder`) + grep for every `ActiveBehaviorHash ==/!=`, `BehaviorHash.FromName(..) ==`, `.Behavior/BehaviorName == BehaviorNames.X` outside tests; ⚠ coverage not checkable through the CLI)*

| reader | asks | verdict |
|---|---|---|
| `SquadContactBehaviors.HoldsFirm` (paused task's NAME ∈ {SquadDefend, SquadHold}) | was I ORDERED to hold? | ⭐ **migrate** → kind ∈ {Defend, Hold} — fixes CE-4609 (`InfantrySquadHold`) |
| `SquadDefendBehavior.NotDefending` · `PlatoonDefendBehavior.NotDefending` (`ActiveBehaviorHash != Defend`) | is my order a defence? (CE-2359, DA-55) | ⭐ **migrate** → kind ≠ Defend |
| `CommandOrders.StillRunning` (member's hash == the behaviour I named) | does he still run MY order? | ⭐ **migrate** → his order's request id == the one I gave · ⭐⭐ **`CE-4666` (`2026-11-18`): PAUSED under a reaction counts** — it is still his order (the sequence below: a reaction pauses it, the reaction ends → resume). ⛔ SUPERSEDED: "runs (not paused)" — the play re-sent the identical order, the gate admitted it over the reaction, and a stress break restarted each second (📐 live `pc-defend-house`: every broken defender cycled Break ⇄ CombatPosture and lay where he broke). Rail `SquadManeuverTests.CE4666_AnOrderAReactionPaused_IsNotSentAgain_TheReactionRunsItsCourse` |
| `CommandVerbs` order verb (target's hash == `runs`) | was my order accepted? | ⭐ **migrate** → his order's request id == the one the verb sent |
| `UrbanMovementBehavior :240, :260` | is the platoon on UrbanMovement — and its ROUTE (the start record's params) | keep — it reads that behaviour's own params; a kind cannot give them |
| the order journal (`CommandNodes.Journal`, `CommandHistoryOf.Order`) | — (it WRITES the hash for display) | keep — not a decision; a surface can show `OrderKinds.Of(hash)` |
| the replay search (`PredicateCompiler :430, :475`) | did the entity run behaviour X (the user's query) | keep — the user searches by behaviour |
| `NotAttacking`, `NotCommandingSupport`, `RestlessSystem.HoldOrders` | not in R-D11's list | keep this round (`SupportCommand` has no kind) |
| reaction identities (`PlatoonConvoy :466`, `CasualtyCare :232`, `SquadDismount :300`, `HillAttack :685, :696`, `CivilianBehavior :338`), the gizmos, the ingress, the SOP, visualizers | WHICH TREE runs (not what was ordered) | keep — behaviour identity is the question |

### 15.1 Claims

| the design rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| an order's kind is known from the behaviour alone | ✅ an `Order.X` resolves to `<Class>X` whose DTO carries `[Order(X)]` (`TacticalIntentResolutionSystem.cs:139-150`, `ParamsDtoRegistry` DTO → OrderName) | ✅ §1 O1–O2 |
| a reaction PAUSES the order, it does not replace it | ✅ `PauseRecord` → `PausedTask` (`BehaviorIngressSystem.cs:357`); `HoldsFirm` reads the paused task | ✅ §4.9a (CE-2081) |
| the slot already owns "what runs and who started it" | ✅ `BehaviorState.{ActiveBehaviorHash, Origin}` + `BehaviorStartRecord` + `PausedTask` | ⭐ CLAUDE.md "one owner per piece of state" |
| a commander's own memory of its order | ✅ `SubordinateOrders.Entry` (`SubordinateOrders.cs`) | ✅ §7 |

### 15.2 Classes

```mermaid
classDiagram
  direction LR
  class OrderKind { <<existing enum, Hrot.AI.Behaviors — EXTENDED>> Move · Attack · Hold · Strike · ObserveFire · NEW Defend · Bound · FireAndMovement · ClearBuilding · BreakContact · Recover · Embark · March }
  class BehaviorAttribute { <<existing, Hrot.Core>> +Params · NEW +string? Fulfils }
  class ParamsDtoRegistry { <<existing, Hrot.Core>> NEW +OrderNameOf(behaviour) = Fulfils ?? the DTO's Order name }
  class OrderKinds { <<NEW, Hrot.AI.Behaviors>> +Of(int behaviourHash) OrderKind · built ONCE from the registry (load / the brain phase's serial pre-pass) · a bad Fulfils is a load error }
  class CurrentOrder { <<NEW readonly struct, Hrot.AI.Behaviors>> +OrderKind Kind · +BehaviorOrigin Origin · +Guid RequestId · +int BehaviorHash · +bool Paused }
  class CurrentOrders { <<NEW, Hrot.AI.Behaviors>> +Of(world, unit) CurrentOrder — DERIVED, no new component }
  class BehaviorState { <<existing, unchanged>> ActiveBehaviorHash · Origin · InstanceId }
  class BehaviorStartRecord { <<existing record>> BehaviorName · JsonParams · InstanceId · NEW +RequestId }
  class PausedTask { <<existing record>> Hash · Origin · … · NEW +RequestId }
  class AssignTacticalIntentEvent { <<existing>> RequestId (now ALSO the order identity) }
  class AssignBehaviorEvent { <<existing>> RequestId · NEW +IsResume }
  class SubordinateOrders_Entry { <<existing>> Member · Behavior · Run · Json · NEW +RequestId }
  class RequestIds { <<NEW, Fdp.Toolkits>> +For(issuer, run, member, now) · +ForStart(entity, instance) — deterministic Guids }
  BehaviorAttribute ..> ParamsDtoRegistry : read by
  OrderKinds ..> ParamsDtoRegistry
  OrderKinds ..> OrderKind
  CurrentOrders ..> BehaviorState
  CurrentOrders ..> BehaviorStartRecord : running
  CurrentOrders ..> PausedTask : paused under a reaction
  CurrentOrders ..> OrderKinds
  CurrentOrders --> CurrentOrder
  SubordinateOrders_Entry ..> RequestIds
  AssignTacticalIntentEvent --> AssignBehaviorEvent : TacticalIntentResolution copies RequestId
  AssignBehaviorEvent --> BehaviorStartRecord : ingress Start
```

*What the picture shows that prose hid: nothing new is STORED except the request id beside records that already exist — the kind is a function of the
behaviour, the origin and "running or paused" are already the slot's, so `CurrentOrder` cannot disagree with what the unit runs.*

### 15.3 Sequence — a commander orders, a reaction pauses, the order resumes

```mermaid
sequenceDiagram
  participant C as commander (CommandOrders.Assign)
  participant T as TacticalIntentResolution
  participant I as BehaviorIngress (member's node)
  participant M as member slot
  participant R as reader (HoldsFirm / StillRunning)
  C->>C: id = RequestIds.For(commander, run, member, now) · Entry.RequestId = id
  C->>T: AssignTacticalIntent(SquadDefend, json, Superior, RequestId = id)
  T->>I: AssignBehavior(SquadDefend, Superior, RequestId = id)
  I->>M: Start → BehaviorState(Defend hash, Superior) · BehaviorStartRecord.RequestId = id · no outcome reply (not an Operator)
  R->>M: CurrentOrders.Of → {Defend, Superior, id, running}
  Note over I,M: a contact: ReactToContact (Reaction) pauses it
  I->>M: PausedTask{Defend hash, Superior, RequestId = id}
  R->>M: CurrentOrders.Of → {Defend, Superior, id, PAUSED} ⇒ HoldsFirm holds
  I->>M: the reaction ends → resume: BehaviorStartRecord.RequestId = id again
```

### 15.4 Modules — who writes, who reads, each frame

```mermaid
graph TD
  CN[CommandNodes / CommandVerbs — AI, the commander's brain phase] -->|AssignTacticalIntentEvent + RequestId| TIR[TacticalIntentResolutionSystem — CGF pack, serial]
  TIR -->|AssignBehaviorEvent + RequestId| ING[BehaviorIngressSystem — serial, before the brains]
  ING -->|writes its OWN entity: BehaviorStartRecord / PausedTask| SLOT[(the member's task slot)]
  SLOT -->|read: CurrentOrders.Of — the member's OWN slot, or a declared read| RD[readers in the brain phase: HoldsFirm, NotDefending, StillRunning, the order verb]
  LOAD[CgfBehaviorSetup / BrainPhase serial pre-pass] -->|OrderKinds.Build once| OK[OrderKinds table — immutable]
  OK --> RD
```

*Caption: the only cross-entity read is the commander's `StillRunning` / the order verb reading its MEMBER's slot — the same read
`StillRunning` already makes (`BehaviorState`), now with the member's `BehaviorStartRecord` declared beside it.*

### 15.5 Decisions *(lane decisions — for the user's review)*

| # | decision | why |
|---|---|---|
| **R-2088** | ⭐ `CurrentOrder` is **DERIVED** (`CurrentOrders.Of`: the running task when its origin is Superior / Operator, else the paused task's when it is), not a second component "written on acceptance, cleared on the end" as R-D11 worded it; only the order's **request id** is stored, beside the start record and the paused task | the slot already owns what runs, who started it and what a reaction paused; a second copy would have to be kept in step on every start, pause, resume, restart, drop and clear path of a 1 933-line ingress — CLAUDE.md "one owner per piece of state" |
| **R-2089** | ⭐ a behaviour's kind = `[Behavior(Fulfils = "<OrderKind>")]` if declared, else its params DTO's `[Order]` name; `Fulfils` names an `OrderKind` member or the load FAILS | the name rule O2 already gives every `<Class><K>` its kind through the DTO; a concrete play (`SquadDefend`) declares the kind it fulfils in one place — never inferred from its name |
| **R-2090** | ⭐⭐ an order's identity is its **`RequestId`** — the edit framework's existing id (CE-4306 F5), ONE id, never a second (🔒 user, `2026-11-14`: *"why order id when we have request id?"* · *"isnt request id unique enough? what for order id?"*). A station mints it as today (`Guid.NewGuid`); a COMMANDER now mints one for every order (`RequestIds.For(issuer, run, member, now)`, deterministic — no shared counter or RNG); an order that arrives without one (a mission phase, a direct assign) gets `RequestIds.ForStart(entity, instance)`; a non-order start (SOP, reaction, self) has none. The task keeps it (`BehaviorStartRecord`, `PausedTask`, the commander's `SubordinateOrders` entry); it already crosses the wire. ⭐ The outcome reply (`InteractionOutcomes`) goes to every request a STATION made, as before (any origin — `F5_ARefusedOrder_AnswersRefused_WithTheGatesWords`), never to an id minted here: `RequestIds` stamps its Guids **UUIDv8** (RFC 9562's vendor-specific version; a station's `Guid.NewGuid` is v4), and `RequestIds.IsMinted` gates the reply — a superior's order is answered by its subordinates' reports, a resumed task was answered already | ⛔ SUPERSEDED the same day: a separate `uint OrderId` beside it — the user's question showed it was a second identity for one order. The obstacle was only the reply side effect (a non-empty id sends an `EditOutcome`, `InteractionOutcomes.cs:15-24`) — gated by origin instead |
## 16. CE-4686 ④ — the neutral BOUND order *(backend, `2026-11-24`; a user-authorised cross-lane edit — user: *"feel free to give the aggregated unit behavior to the backend (all 4)"*; build-state: BUILT `2026-11-24`)*

```mermaid
classDiagram
    class BoundOrder {
      <<NEW, Order Bound>>
      +PointLink Position
      +PointLink SupportPoint
      +float Speed
    }
    class PlatoonBoundParamsJsonDto {
      <<existing, + Position>>
      +PointLink SupportPoint
      +PointLink Objective
      +PointLink Position
    }
    class BoundingOverwatchParamsJsonDto {
      <<existing, + Position, SupportPoint>>
      +PointLink Objective
      +PointLink Position
      +PointLink SupportPoint unused at a squad
    }
    class AttackOrder {
      <<existing, the stochastic generic attack reads it>>
      +PointLink Position
      +bool HoldBack
    }
    class ResolutionRoutingTable {
      <<existing>>
      +Bound stochastic: StochasticUnitAttack
      +Bound physical platoon: PlatoonBound
    }
    ResolutionRoutingTable ..> AttackOrder : routes a stochastic Bound
    BoundOrder ..> PlatoonBoundParamsJsonDto : read strictly (R-8300 rail)
    BoundOrder ..> BoundingOverwatchParamsJsonDto : read strictly (R-8300 rail)
    BoundOrder ..> AttackOrder : Position projected (OrderReissue.Project)
```

*What the picture shows that the prose hid: the neutral Bound names its place `Position`, as Attack and Defend do — the one name the stochastic
generic attack (where the table routes a stochastic unit's Bound) already reads, so ONE order means the same to a physical and a stochastic subordinate.*

| | as built |
|---|---|
| the DTO | `BoundOrder { Position, SupportPoint, Speed }` (`Orders/OrderDtos.cs`) — the kind's ONE neutral DTO, on the R-8300 pattern of `DefendOrder` / `BreakContactOrder` (`docs/designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md` §23.5) |
| the plays | `PlatoonBound` and `BoundingOverwatch` accept every field strictly (the R-8300 contract rail now walks the Bound pairs) and read `Position` as the objective when `Objective` is unset; `PlatoonBound` with NO support point sets its cover AT the objective (⛔ before: (0, 0) — the commanders always filled it) |
| the first sender | the LLM commander's whole-unit Bound (`CommanderActionSystem.RunPlay`) — ⛔ it sent `PlatoonBound`'s own `{SupportPoint, Objective}` |
| rail | `BehaviorParamsValidationTests.CE4686_OneBoundOrder_MeansTheSameToAPhysicalAndAStochasticSubordinate` (red-proved) |
| ⚠ not done | the order MENU: `OrderMenu.OfferedFor` offers an `[Order]` kind only where the `<Class><Order>` name rule resolves it (§14) — `InfantryPlatoonBound` does not exist, so the menu's offer is unchanged; the platoon's Bound reaches it through the routing table's fallback row |



### 14.2 FINDING — a lone man is offered no *Defend* *(ui, `2026-12-13`, CE-4959 / LC-31; STOPPED — behaviours' code)*

`Defend` is fulfilled only by `SquadDefend`, `PlatoonDefend`, `CompanyDefend`, `StochasticUnitDefend` (class Unit). `OrderResolver` builds `<Class>Defend` along the DIS chain; a rifleman has no `PersonDefend`, so `OrderMenu.OfferedFor` omits it. `DefendArea` (the mapper that makes a lone man a one-man squad, CE-2375) is an intent mapper, not a registered brain, so `ScenarioMissionService.FittingBehaviours` never lists it either. Needs a Person-class behaviour `[Behavior(Fulfils = Defend, Classes = {Person})]` that calls `OneManCommand.Request` (behaviors lane).


### 14.3 AS BUILT — what the params form tells an author *(ui, `2026-12-13`, CE-4955 / LC-27, `a98af90df3`)*

`BehaviorParamsForm.DrawFields(…, unit: <the unit's DIS type>)` — the ONE form of the Orders tab and the Brain tab — sets `ParamFieldNotes` (Hrot.Presentation/Behavior) on the struct-table drawer (`IFieldNotes`, FDP `ComponentEditDrawer.Notes`). Per field, cached: **unit** (the doc's "(m/s)" / "(m)" / "(s)", else the name's last word: *Speed* m/s · *Radius/Range/Distance* m · *Timeout/Delay* s · *Heading/Arc* °) · **help** = the first sentence of the DTO's XML-doc summary (Hrot.AI.Behaviors emits the `.xml`; `[EditDoc]` wins) · **"default"** where the summary says "0 =" / "zero" (`NumberInput.ZeroReads`) · **"A (or b)"** for a `[RequiredAnyOf]` pair · **hidden** where the field does not apply to the unit (`Lights` — DIS kind 3, a man, has none). The place row (`PointLink`) wraps into radios / pick buttons / x y z lines when the panel is too narrow (`ReferenceLeafDrawers.MinXyzWidth`). To add: a new class-dependent field = one line in `ParamFieldNotes.Applies`; a DTO assembly without `GenerateDocumentationFile` shows no help.

⛔ **CORRECTED `2026-12-14` (CE-4970, LC-44) — §14.3 was inert for two of its four cues in the product:** ① `Hrot.Core` — where 65 of the params DTOs live,
`SquadDefendParamsJsonDto` among them — emitted no XML, so their help and their *default* never appeared (only `Hrot.AI.Behaviors`'s did) ⇒ `Hrot.Core.csproj`
now sets `GenerateDocumentationFile` (doc warnings muted, as AI.Behaviors does). ② a number field is drawn by the struct table's TEXT cell (`DrawTextCell`, N-3), which
never read `NumberInput.ZeroReads` — CE-4955's rails checked the notes and `NumberInput.FormatOf`, never a frame ⇒ the cell now holds an EMPTY text with the hint
*default* while the value is 0 and the field says "0 = …" (`CellState.ZeroDefault`); emptying it again writes 0. Rails: `BehaviorParamsFormTests.CE4970_…`
(a cell reads default at 0, a stored 8 reads "8") · `TheOrdersTabEditsTests.CE4970_…` (the real Orders tab, a squad: click Search radius while Position is being
typed, type 8 ⇒ `"SearchRadius":8` in the plan's JSON).
③ 📐 **found LIVE, invisible to every rail:** the editor HOT-SWAPS `Hrot.AI.Behaviors` — where the order DTOs live (`DefendOrder`, the walk's *Defend*) —
loading it from a STREAM (`AiHotReloadCoordinator`, watching the app folder). Such an assembly has no `Location`, so the notes found no XML: every order field
lost its help and its *default* after the first reload. ⇒ `ParamFieldNotes.DocPathOf`: beside the file, else by the assembly's name in the app folder (where the
reload's DLL and its rebuilt XML sit). Rails: `BehaviorParamsFormTests.CE4970_AHotSwappedAssembly_StillFindsItsXmlDoc` (a stream-loaded copy of an
assembly nothing scans — ⚠ a second `Hrot.Core` in a test process makes `ParamsDtoRegistry` see every DTO twice) · `TheOrdersTabEditsTests.CE4970_TheDefendOrder_…`.
⚠ A second reader of the same files exists (`ClrXmlDocSource`, the blueprint palette; it returns null for a stream-loaded assembly) — CE-6554.

### 14.4 AS BUILT — a squad is offered its OWN play, not the company's *(ui, `2026-12-14`, CE-4972 / LC-46)*

| rule | where | why |
|---|---|---|
| `OrderMenu.Resolve` (what *Orders — the unit's own*, the map menu and the wheel offer) goes through `ResolutionRoutingTable.Default.Resolve(…, Physical, …)` — the name rule, then the table's physical rows | `Hrot.Common/Orders/OrderMenu.cs` | the receiver already resolved through the table (`InfantrySquad · Defend → SquadDefend`) while the menu used the bare name rule (`InfantrySquadDefend` — no such behaviour) ⇒ a squad's own orders had no *Defend*. ⭐ The design basis is R-8300's own words (`MapMenuActions.cs:237`): *"the unit menu offers them only once the routing table resolves them"* |
| `BehaviorFit` ②a — a behaviour whose Categories are EXACTLY `Commander` (③ would say *Unit*, i.e. every echelon) fits the classes whose physical routing row names it (`ResolutionRoutingTable.PhysicalOwnersOf`) | `Hrot.Core/Tkb/BehaviorFit.cs` | `SquadDefend` / `PlatoonDefend` / `CompanyDefend` declare only `Commander` ⇒ a squad was offered the company's and the platoon's defence. ⚠ **Only that case:** a first cut applied the rows to every behaviour and WIDENED a rifleman's list (insurgent and civilian plays: 14 → 18 in one folder) — a category that already narrows stays the answer |
| a plan row reads the task's WORDS (`TaskNames.Words` / `OrderWords`) | `OrdersPlanModel.VerbOf` | *"SquadDefend, then when done"* → *"Squad defend, then when done"* — the picker's own words, one source |

Rails: `BehaviorFitTests.CE4972_…` (squad ⇒ SquadDefend only; `BreakContact` keeps every echelon) · the golden `OfferedBehaviours.golden.txt` (regenerated; its diff is the as-built list) · `TheTaskPickerTests` · `TheOrdersAddTaskPopupFitsTheEntityTests`.

### 14.5 AS BUILT — a coordinate survives the params form's edit session *(ui, `2026-12-15`, CE-4974 / walk 4)*

📐 **The cause, measured:** the form opens a StructEdit session over the params value. A DTO holding an ARRAY (`SquadDefendParamsJsonDto.Posts`) is
non-blittable ⇒ `BoxedStructEditBuffer` deep-clones it through JSON with PLAIN options (`IncludeFields` only). `PointLinkJsonConverter.Write` wrote its
point through the OPTIONS' `Vector3` writer ⇒ there `{"X":…,"Y":…,"Z":…}`, a form its own `Read` skips ⇒ every `PointLink` in such a DTO opened as
`0, 0, 0`, and any edit wrote it back. `DefendOrder` (no array) took the byte-copy buffer — why the *Order.Defend* form was fine and T1's saved
*SquadDefend* was not.

| rule | where | why |
|---|---|---|
| a `PointLink` writes `[x, y, z]` WHATEVER the options — the shared `Vector3ArrayConverter` (the one the file options already use ⇒ identical text) | `Links.cs` `PointLinkJsonConverter.Write` (FDP, cross-area) | a converter writes what its own reader reads; ⛔ not a StructEdit change — any host's options would have hit it. `AreaLink` reads AND writes through the options, so it already round-trips |

Rails: `TheOrdersTabEditsTests.CE4974_…` (both `SquadDefend` and `Order.Defend`: re-opened ⇒ 635.4; edit Search radius ⇒ Position kept) ·
`S0TypesTests.CE4974_…` (plain options round trip; file-option text unchanged).

### 14.6 *Pick sector on map* — a person DRAWS a Defend sector *(ui, `2026-12-15`, CE-4979 / walk 6 S-1, R-4397; build-state: BUILT — mockup [`UX/defend-sector-visual.svg`](UX/defend-sector-visual.svg))*

**INVENTORY** *(grep only — ⚠ the graph was still indexing: `scripts/cbm.sh search_graph name_pattern ".*(Sector|PickPrompts|MapPick).*"` did not return in 15 min; unconfirmed by the graph, coverage not checked).* A sector reaches the map as
`EngagementArea` arcs drawn by `CommandPictureGizmo.SectorArcGizmo.DrawArc` · picks are asked through `IMapPickContext` (one broker, `MapPickBroker`, scoped per
form by `ScopedMapPickContext`) and run as gizmos by `CanvasMapPickAdapter` (`IMapPickService`) · the two-click precedent is `SegmentPickerGizmo` (CE-6500) · the ONE
params form is `BehaviorParamsForm.DrawFields` (orders tab, order form, AI details). ⇒ nothing drew a sector from a pick; every piece around it existed and is reused.

**Finding (R-106: the squad half STOPPED).** The handoff says *squad and platoon*. ⛔ Measured: `SquadDefendBehavior.Resolve`
(`Hrot.AI.Behaviors/Brains/SquadDefendBehavior.cs:309-316`) never reads `Left` / `Right` — `SquadDefendParamsJsonDto` marks them *"Accepted — unused at this echelon"*
(R-8300, the Defend order's neutral DTO); a squad's sector is its commander's `EngagementArea` (DA-52). `CompanyDefendParamsJsonDto` says the same. Only
`PlatoonDefendBehavior.Resolve` (`:192-215`) turns them into `plan.Area`. ⇒ the pick is offered where it does something: a DTO says so with **`[SectorFields]`**
(on `PlatoonDefendParamsJsonDto` today); behaviors adds it to the squad DTO when `SquadDefend` honours its own arc (NOTE sent).

**As built `2026-12-15` (the squad half and NoFire).** behaviors' CE-2585 (`d6edd7d65c`) made the squad read its arc and range and put
`[SectorFields]` on `SquadDefendParamsJsonDto` ⇒ the squad form shows the same *Sector* row with no ui change; the company stays without one. ⭐ CE-4981: both
Defend DTOs carry `NoFire` (`EntityLink[]`, `[MapPickableEntity("tactical_graphics")]`) ⇒ the form draws it as a list of area chips narrowed to drawn areas — the
generic list + entity-chip path, ⛔ no NoFire-specific code — ⚠ after TWO StructEdit fixes found live: a NULL array now binds an empty stand-in container (it had no *Add*), and an element with a custom field editor now inherits its list's attributes (the chip offered soldiers).
⭐ **CE-4984 (`2026-12-16`, found live building T4).** The Orders tab edits a plan's Defend as the NEUTRAL `DefendOrder` (R-8300), not a play
DTO — so the sector row and NoFire's area filter must be on it too: both attributes added (behaviors' file, cross-lane). ⭐ So no order drops a
form attribute again, a rail walks every `[Order]` DTO against the plays that fulfil it: `[SectorFields]` and every picker attribute
(`Fdp.Toolkit.Behavior.Attributes`) on a play ⇒ on the neutral DTO (`TheOrdersTabEditsTests.CE4984_*`; it found only these two). Rails `BehaviorParamsFormTests.CE4979_*`,
`CE4981_*`.

⭐ **CE-4985 / CE-4986 (`2026-12-16`, found live building T4b).** The pick writes ALL of the sector's fields it was asked for, the range included when it
is 0 (Enter = no limit clears an earlier range). ⭐ It writes them from OUTSIDE the drawer's table, so it then calls `ComponentEditDrawer.ValuesWrittenOutside()`:
a number cell caches its text and re-reads its value only when the drawer's epoch moves — without the call *Max range* kept its pre-pick `default`.
⭐ Any host that writes a form's fields from outside the table makes the same call. Rails `BehaviorParamsFormTests.CE4985_*` / `CE4986_*`.

```mermaid
classDiagram
  class SectorFieldsAttribute { <<new, Hrot.Core>> Apex Left Right MaxRange }
  class PlatoonDefendParamsJsonDto { <<existing>> Position Left Right MinRange MaxRange }
  class BehaviorParamsForm { <<existing>> DrawFields() SectorRowFor() }
  class SectorPickRow { <<new>> Bind(owner) Apply(PickedSector) AfterField }
  class ComponentEditDrawer { <<existing, FDP>> DrawRoot() AfterField }
  class IMapPickContext { <<existing, FDP>> RequestSectorPick() TryConsumeSectorPick() }
  class MapPickBroker { <<existing>> }
  class IMapPickService { <<existing>> PickSectorAsync() }
  class CanvasMapPickAdapter { <<existing>> }
  class SectorPickerGizmo { <<new, FDP>> Step Left Right }
  class SectorArc { <<new, FDP>> Draw() Dir() Sweep() }
  class CommandPictureGizmo { <<existing>> DrawArc() }
  PlatoonDefendParamsJsonDto ..> SectorFieldsAttribute : carries
  BehaviorParamsForm --> SectorPickRow : one per session
  SectorPickRow ..> ComponentEditDrawer : AfterField hook
  SectorPickRow --> IMapPickContext
  IMapPickContext <|.. MapPickBroker
  MapPickBroker --> IMapPickService
  IMapPickService <|.. CanvasMapPickAdapter
  CanvasMapPickAdapter --> SectorPickerGizmo : RunPickAsync(PickSector)
  SectorPickerGizmo --> SectorArc
  CommandPictureGizmo --> SectorArc
```
*What the picture shows that prose hid:* the picked arc and the arc the platoon then holds are drawn by ONE function (`SectorArc.Draw`), so the pick looks exactly
like the result; and the pick enters through the same broker as every other field pick, so no host wires it.

```mermaid
sequenceDiagram
  participant U as Person
  participant F as BehaviorParamsForm / SectorPickRow
  participant B as MapPickBroker
  participant A as CanvasMapPickAdapter
  participant G as SectorPickerGizmo
  U->>F: Pick sector on map (Position set)
  F->>B: RequestSectorPick("$.Sector", apex, withRange)
  B->>A: PickSectorAsync(apex, withRange)
  A->>G: run (banner: click the LEFT edge)
  U->>G: click 1 (left) · click 2 (right) · click 3 (range, platoon)
  G-->>A: PickedSector(left, right, maxRange)
  F->>B: TryConsumeSectorPick (next frame)
  F->>F: Left, Right, MaxRange written in the form's buffer
  U->>F: Apply ⇒ ONE plan commit (one Ctrl+Z)
```

| decision | why |
|---|---|
| the row sits right after the last sector field (`ComponentEditDrawer.AfterField`, a generic hook) | the mockup's place; ⛔ not a second field loop in the form |
| it writes the form's buffer, never the plan | Apply is already one commit ⇒ one undo step for free (§14.5) |
| bearings clockwise from north, measured from the order's Position | the fields' own meaning (`Bearing`, DA-36) |
| Esc / right-click cancel; Enter at step 3 keeps no range | the pick gizmos' contract (`SegmentPickerGizmo`) |
| disabled with *pick the Position first* while Position is 0 | the apex is undefined; ⛔ a sector from the map origin |

**Rails:** `SectorPickerGizmoTests` (clicks ⇒ bearings, range, Enter, Esc, the arc drawn) · `SectorPickRowTests` (the attribute selects the DTOs; Apply writes
Left / Right / MaxRange; the read-out). **Rejected:** a sector as a NEW area entity per order — R-2003 rules a sector IS an area, but the Defend order's fields are
bearings today, and the handoff asks to fill them; · drawing the row last in the table — off the mockup.

### 14.5a AS BUILT — the guns and launchers are offered *Fire at point* *(behaviors, `2026-12-28`, CE-6688 — ui's note)*

📐 ui measured that a sentry gun (608) was not offered *Fire at point* though it ran it (`ts-fire-discipline`): `FireAtPointBehavior`'s classes named no weapon system. ⭐ Added the crewed and robotic guns and launchers by name — `SentryWeaponSystem`, `HmgWeaponSystem`, `MinigunWeaponSystem`, `AaGunWeaponSystem`, `AtgmWeaponSystem`, `LauncherWeaponSystem`. ⛔ Not the parent `WeaponSystem`: it also holds the pick-up rifle / pistol (42.6 / 42.7), the explosive charge (43.4) and MANPADS (43.3), none of which fires at a ground point. Golden (`OfferedBehaviours.golden.txt`) re-read: 17 types gain `FireAtPoint` (600–608, 615, 619–624, 627), nothing removed; the refresh also adds the types other lanes introduced since it was last written (168–175, 1117).

### 14.6.1 *Pick point on map* — a place kept as three numbers *(tutorial, `2026-12-27`, CE-18077; build-state: BUILT)*

*Fire at point* saves its place as `x`, `y`, `z` (23 scenarios, scripts and the squad plays write it so). `[PointFields]` on the DTO gives its form a *Point* row right after `z`, built as §14.6's row (`PointPickRow`, `BehaviorParamsForm`); the pick writes `x` and `y`, and `z` only when the pick has a height, each rounded to 0.1 m (a click is not finer). A new DTO uses a `PointLink` field instead, which has its own *Pick Map*.

⭐ **ONE row (`CE-13273`, ui, `2026-12-27`).** The all-lanes merge kept two rows for this one concept: drone's `PlacePickRow` (`CE-15024`, found by the float `X` / `Y` fields, whole-click rounding, always wrote `z`) and this `PointPickRow`. ⛔ `PlacePickRow` is deleted; `PointPickRow` is the row and took drone's 0.1 m rounding. Every params DTO with a bare `X` / `Y` carries `[PointFields]` (the five drone listed — *Fire at point*, *Suppress*, *Baton charge*, *Carry casualty*, *Door locksmith* — already did), and `CE18090_EveryPlaceKeptAsNumbers_OffersTheMapPick` keeps a new one from forgetting it — so finding the row by the fields bought nothing the attribute plus that rail does not. ⚠ `StopAtSignal` keeps no row: a checkpoint sends it, nobody authors it. Rails: `BehaviorParamsFormTests.CE18077_…`, `CE15024_…` (both rows' intents, one path), `CE18090_…`.

### 14.7 Every behaviour names its classes · authored assets may too · tests and demos only in developer mode *(ui, `2026-12-17`, CE-6558; build-state: BUILT — as built §14.7.1)*

🔒 User, `2026-12-17`: *"Are now all behaviors categorized properly? So are they offered per entity type?"* → *"go, hide demos behind a developer-mode switch"*.

**INVENTORY** *(measured `2026-12-17`; the graph had no project indexed — `scripts/cbm.sh list_projects` → `projects: 0`, an index was started — so grep only, coverage not checked)*

| asked | answer |
|---|---|
| `grep '\[Behavior('` over production `Hrot/` `FDP/` | **209** declarations; **5** declare `Classes` (Hunt, RamTarget, DriveBy, Eject, AirArmedSearch); the rest fall to `Categories` (Commander 54 · Objective 47 · AllMilitary 21 · MilitaryApc 18 · …) or to nothing |
| `OfferedBehaviours.golden.txt` (135 types) | **50** behaviours fit EVERY type, an archery target included; an M1 tank is offered BatonCharge, BreachDoor, DoorLocksmith, Surrender, WindowDuel, TriggerIed (AllMilitary → every military class, `BehaviorFit.cs` `CategoryClasses`) |
| of the 50 | ~40 are authored assets under `Tests/` `Samples/` `Demos/` (`assets/behaviors/**`: 70 files, ALL in those three folders); the rest are curated with no category (LibraryTactics: TakeCover, FallBack, Flank, FiringPosition, Sentry; OperatorControl; InertSop) |
| prior art for hiding demos | ⭐ `TaskPicker.IsHiddenGroup` (`TaskPicker.cs:80`) + the picker's *Show tests and demos* tick (`HideToggle`, `:153`) — demos are ALREADY off by default in the picker; the SERVICE list (`ScenarioMissionService.GetAvailableBehaviorChoices`) and the HTTP list still hold them |
| prior art for a user setting | `PerformanceSettings` (`Fdp.Core/Jobs/PerformanceSettings.cs`, user-folder JSON) + `PerformanceMenu` (`View ▸ Settings ▸ Performance`) — no developer-mode setting exists (`grep DeveloperMode` → only the hot-reload PDB option) |
| an asset's group | `BehaviorGroups.FromAssetPath` (the folder) → `BehaviorDefinition.Group` → `BehaviorRegistry.GroupOf` |

```mermaid
classDiagram
  direction LR
  class BehaviorAttribute { <<EXISTING>> Classes : string[]  ⭐ now REQUIRED in effect · Categories (no longer read by the fit) }
  class BehaviorFit { <<EXISTING>> ClassesOf: ① Classes ② order prefix ②a echelon rows ③ categories ④ authored Classes  · Fits }
  class BehaviorDefinition { <<EXISTING · Fdp.Toolkits>> Group · +Classes : string[]  NEW (authored assets) }
  class AssetJson { <<EXISTING .btree/.hsm/.bp.json>> +Classes : string[] optional NEW }
  class AssetGenerators { <<EXISTING BTree/Hsm/Blueprint JsonGenerator>> emit Classes into the registrar }
  class DeveloperSettings { <<NEW · Hrot.Presentation, beside UserFiles>> DeveloperMode : bool · Load · Change · Current }
  class DeveloperMenu { <<NEW · ClusterRunner, beside PerformanceMenu>> View ▸ Settings ▸ Developer mode (applies at once) }
  class TaskPicker { <<EXISTING>> IsHiddenGroup · HideToggle only when DeveloperMode }
  class EveryBehaviourNamesItsClasses { <<NEW rail · Hrot.Core.Tests>> ClassesOf ≠ ③, ≠ empty, for every curated declaration }
  AssetJson --> AssetGenerators
  AssetGenerators --> BehaviorDefinition
  BehaviorFit --> BehaviorAttribute
  BehaviorFit --> BehaviorDefinition : ④
  DeveloperMenu --> DeveloperSettings
  TaskPicker --> DeveloperSettings
  EveryBehaviourNamesItsClasses ..> BehaviorFit
```

*What the picture shows that prose hid:* nothing new decides a fit — the curated half is the EXISTING rule ① filled in on 200 attributes and held there by a rail; the authored half is one field travelling the path `Group` already travels; and demos keep the picker's existing hide, now gated by one setting.

```mermaid
sequenceDiagram
  participant U as user: + Add task
  participant P as TaskPicker
  participant S as ScenarioMissionService
  participant F as BehaviorFit
  participant D as DeveloperSettings.Current
  U->>P: open for entity
  P->>S: GetAvailableBehaviorChoices(net)
  S->>F: Fits(behaviour) for each registered one
  F-->>S: ① declared Classes / ④ authored Classes / none → fits all
  S-->>P: fitting choices (with Group)
  P->>D: DeveloperMode?
  alt off
    P->>P: drop every IsHiddenGroup entry, no tick
  else on
    P->>P: today's picker: hidden behind "Show tests and demos"
  end
```

```mermaid
graph TD
  CR[Hrot.ClusterRunner DeveloperMenu] --> DS[Hrot.Presentation DeveloperSettings]
  TP[Hrot.Presentation TaskPicker] --> DS
  TP --> SMS[Hrot.Presentation ScenarioMissionService]
  SMS --> BF[Hrot.Core BehaviorFit]
  BF --> REG[Fdp.Toolkits BehaviorRegistry · BehaviorDefinition.Classes]
  GEN[Hrot.AiEditor.Generators x3] --> REG
  HTTP[Hrot.Editor DebugApi GET behaviours] --> SMS
```

*Module picture:* the HTTP / MCP list goes through the service, never the picker ⇒ **agents and scenario tests keep seeing the test trees** whatever the setting (they author with them); only the person's picker is gated.

| decision | lean (user said go) | why |
|---|---|---|
| D1 every curated behaviour declares `Classes` | ✅ all ~200, from the behaviour's BODY (what it moves, fires, opens, commands), never from its category | the categories are the coarse cause (AllMilitary → a tank breaches doors) |
| D2 the rule is CHECKED | ✅ rail: every curated declaration's classes come from ①, ② or ②a — never ③, never empty | the same shape as R-1068's one-DIS rail: a convention nothing checks decays |
| D3 authored assets | ✅ an optional `Classes` in the asset JSON → `BehaviorDefinition.Classes` → rule ④; absent ⇒ still fits every entity (§14 rule 2: never hide what a user wrote) | today no production asset exists outside the dev folders, so nothing moves; the field is for the user's next asset |
| D4 what is "developer only" | ✅ the existing `TaskPicker.IsHiddenGroup` (`Tests` · `Demos` · `Samples`) — ONE function, no new flag | the folder already says it; a second flag would be a second source |
| D5 the switch | ✅ `View ▸ Settings ▸ Developer mode`, default OFF, user-folder `developer.json` (`UserFiles`, the folder `AudioSettings` / `UserRecentPicks` use), applies at once | the Performance menu is the precedent for the menu; ⚠ the setting lives in **Hrot.Presentation** beside `UserFiles`, not in Fdp.Core beside `PerformanceSettings` as first drawn — only the editor's picker reads it, and `UserFiles` is there |
| D6 a body-less static object (a target) | ✅ falls out of D1 + D4: no curated behaviour names its class ⇒ nothing is offered | no special case |

**Rails:** `EveryCuratedBehaviourNamesItsClassesTests` (Hrot.Core.Tests, D2) · `OfferedBehaviours.golden.txt` regenerated, every removal accounted for by class (Hrot.Editor.Tests) · `TaskPicker` in developer mode off / on (Hrot.Presentation.Tests: no hidden entry and no tick when off) · `DeveloperSettings` load / save round trip.
⛔ Rejected: *keep `Categories` and narrow the translation table* — a category cannot say "a person who can open a door"; *hide demos in the service* — the HTTP list feeds agents and scenario tests that use the test trees; *a `Developer` flag on assets* — the folder already says it (D4).

#### 14.7.1 AS BUILT *(ui, `2026-12-17`, CE-6558)*

| what | where |
|---|---|
| D2 the rail: `BehaviorFit.RuleOf` + `FitRule` say WHICH rule named a behaviour's classes; every curated declaration must be `Declared`, `OrderPrefix` or `Echelon` — two exact exceptions measured on the way: the `Objective` / `Trigger` categories (each names one pseudo-class) and an EQUIPMENT-gated behaviour (`Requires` only — a device has no DIS, so a class would hide it from the device itself) | `BehaviorFit.cs` (`RuleOf`, `FitRule`, `FitsAnyClass`) · rails `TheOfferedBehavioursFitTheEntityTests.CE6558_EveryCuratedBehaviour_NamesItsClasses_*`, `CE6558_EveryDeclaredClass_IsAClassOfTheTable` |
| D1 the classes: **115** curated `[Behavior]`s declare `Classes` (`/* CE-6558 */` beside each) — a draft from every behaviour's summary, then each unsure row read in code; three draft errors the rails and the golden diff caught: `WanderMilitary` (10 m/s over 1 km ⇒ a VEHICLE wander, not a man), the fire / track / air-defence behaviours (`LandPlatform` gave a sedan *Fire at target* ⇒ the military vehicle classes `Armor` · `WheeledUtility` · `SelfPropelledArtillery` · `AirDefenceVehicle`), the raid plays (`LandUnit` gave an artillery battery a motorbike raid ⇒ `InfantrySquad` · `InfantryPlatoon`, the 302 commander their scenarios use) | `Hrot.AI.Behaviors/**` (behaviors' files, attribute only) · `Hrot.Editor/ExampleBehaviorDeclarations.cs` |
| D3 authored assets: `Classes` on the BTree / HSM / blueprint asset JSON → the editor models + both mappers (round trip: a save never drops it) → `BehaviorGroups.ClassesLiteral` (the ONE formatter) → the registrar's `BehaviorDefinition.Classes` → `BehaviorRegistry.ClassesOf` (kept across a hot-reload merge like the group) → `ScenarioMissionService.FittingBehaviours` | rails `CE6558_AnAuthoredAssetThatNamesItsClasses_*` (Editor.Tests), `BTreeJsonGeneratorTests.CE6558_TheAssetsClasses_AreTheRegisteredClasses` |
| D5 developer mode: `DeveloperSettings` (`developer.json`) + `View ▸ Settings ▸ Developer mode` (`DeveloperMenu`, beside `PerformanceMenu`); `TaskPicker.Entries` / `Request` take `developer` (default the setting): off ⇒ no `IsHiddenGroup` entry, no tick | `Hrot.Presentation/DeveloperSettings.cs` · `Hrot.ClusterRunner/Presentation/DeveloperMenu.cs` · rail `TheTaskPickerTests.CE6558_DeveloperModeOff_*` |

**The golden** (`OfferedBehaviours.golden.txt`, 136 types) — curated + non-demo behaviours offered, before → after:

| types | before → after | what left |
|---|---|---|
| 19 tanks, IFVs, HMMWVs, technicals | 46–48 → 23–25 | the person drills (door breach, baton, surrender, window duel, IED), the infantry EQS tactics |
| 35 soldiers | 56 → 50 | baton charge, hold the line (security forces), checkpoint compliance (civilians), parked bomb, push through, radar SAM |
| 3 security forces | 56 → 46 | the IED / charge / drone / recon / spotting drills |
| 17 civilians (the Hunter included) | 26 → 21 | the EQS tactics, the animal brain, parked bomb; gained *Idle* and *Surrender* |
| 16 animals | 11 → 8 | every person tactic; gained their own `AnimalHsm` (it was filed under *Civilian*) |
| 14 aircraft | 48 → 13–14 | every ground behaviour |
| 6 units | 48–55 → 8–43 | the other echelons' plays (a tank platoon is no longer offered squad drills) |
| 10 devices and targets | 7 → **0** | everything — a target is offered nothing |

⚠ **Known, NOT changed here (the orders' rule, §8):** an order behaviour's class is its name prefix (`PlatformMove` → `Platform`), so a civilian sedan is still offered *Platform attack* and a helicopter *Platform move* beside its own *Air platform move*. They were offered before too; narrowing them is the order resolver's question, not this filter's.
