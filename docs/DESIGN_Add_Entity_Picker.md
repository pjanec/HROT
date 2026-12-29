<!--STATUS
state: LIVE
updated: 2026-12-28 (§2l placing a station + a population area — CE-13305, READY-TO-BUILD, ui) · 2026-11-06 (§2j the entity thumbnail atlas, embedded; scenario stills a small JPEG — CE-4271, R-4117, READY-TO-BUILD — coordinator) · 2026-11-05 (§2i entity framing by the drawn pixels — coordinator) · 2026-11-05 (§2i one thumbnail pipeline for both pickers, CE-4268 — DESIGN) · 2026-11-03 (§2h the gallery as built, CE-4142; §2f accepted 2026-11-01)
build-state: BUILT — all slices on Editor, CGF, SimHost and IG; Stride mode 2 deferred (CE-1030). Approved by the user 2026-10-07 (all leans, §2–§2e); CE-1031 is the terrain owner's follow-up; §2f–§2h the thumbnail gallery (CE-4142) BUILT `2026-11-03` GL1–GL4 — ⏳ the PNG snapshots (director stills) and G8 smart tactical symbols (CE-4169) are later
current-answer: ⭐ §2l stations + population areas (Living City S1) · §2 every decision D1–D10 in its final wording (+ retired ids) · §2a–§2e the measured basis and the shapes (SpawnHeight, wire fields) · ⭐ §2f THE THUMBNAIL GALLERY G1–G10 (mockup docs/designs/add-entity-picker/) · §2h the gallery AS BUILT (read it before §2g: it lists where the build deviates) · ⭐ §2j THE ENTITY THUMBNAIL ATLAS (overrides §2i on where entity pictures and scenario stills live) · §3 diagrams · §5 slices and as-built
stale-below: nothing — superseded revisions removed 2026-11-01; full history at commit de422e11b (`git show de422e11b:docs/DESIGN_Add_Entity_Picker.md`)
known-rot: (2026-11-06, CE-4271) §2j's first scenario rule (stills on the NAS only) — SUPERSEDED the same day: scenario stills are committed beside scenario.json (user)
known-rot: (2026-11-06, CE-4271) §2i "the PNGs go into the NAS root only — never the repository" — SUPERSEDED for ENTITY pictures by §2j (JPEG atlas pages in git, embedded; R-4117) and for scenario stills by preview.jpg 320×180; capture and resolve ①–③ unchanged
known-rot: (2026-10-19, CE-3271) §2e / §5 "NetworkSpawningSystem resolves" — SUPERSEDED: 8b now only ASKS (a replicated SpawnLevelRequest) and SpawnLevelSystem resolves it on the node that owns the position (Q94 D, R-3018) — docs/blueprints/Architect_Question_94_Brain_Geometry_Sites.md §5.2a. The rule (SpawnHeight.Apply, level 0 = ground) is unchanged.
known-rot: (2026-10-31, CE-259ax) §2e's "eleven direct SpawnEntityCommand publishers" was measured 2026-10-07; CE-259ax routed them through CreateEntityRequestSystem (docs/DESIGN_Scenario_Entity_Keys.md §00c)
known-conflict: none
related-designs:
  - designs/urban-incident/DESIGN_Urban_Incident_Response.md §19 — OWNS the station model (terrain building + station entity linked by label); §2l here places both in one step
  - designs/city-life/PLAN_Living_City.md §6 — OWNS the S1 defaults D-1…D-25 §2l follows
  - designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.13 — OWNS placing a lift car and a train (two Map Graphics rows), a train car's born route, its couplings; and the rule that a car's cabin template is not a Building
  - docs/DESIGN_Unique_Dis_Entity_Types.md — owns R-1067: no two entity types share a DIS (Extra numbering), the ONE DisCodes file for every DIS value code branches on, and a TKB type's DIS comes from its template on load
  - designs/devices/DESIGN_Simulated_Devices.md — §3.10b (SD-S5e Equip): the picker gains a Devices filter, opened by the Unit form's Equip…; device types keep HiddenFromPalette for the map palette
  - designs/person-looks/DESIGN_Person_Outfits.md — six new person types 1105–1110 need thumbnails (CE-4648)
  - UX/DESIGN_Map_Interaction.md — E8: how the armed placement tool behaves (level choice, airborne aircraft, heading, the ghost look)
  - docs/DESIGN_Scenario_Macros.md — §14.2 SR-180: a PlacementResolver (nearest suitable spot on the navmesh, per mobility layer) beside D6b's SpawnHeight — the same creating-node intent pattern, extended to x, y; offered to Add Entity too
  - docs/blueprints/Architect_Question_108_Run_Mode_Picker.md — D26 OWNS the generic picker's extensions (P1 side pane … P5 image cache) that §2f's gallery is built on, shared with the scenario picker (D25)
  - blueprints/Architect_Question_94_Brain_Geometry_Sites.md — §5.2a owns WHERE the level is resolved (the position's owner, CE-3271); this doc owns the rule and the wire fields
  - docs/DESIGN_Orders_Params_Entity_Classes.md — C2 (CE-2138): the picker path from the class chain; DisNames.json deleted
  - DESIGN_Building_Interiors.md — resolves CE-1031 (ground inside buildings); storeys become levels through SurfacesAt
  - designs/gizmos-1/canvas-context-menu-design.md — owns HOW the empty-map menu is built (JSON in
    CanvasContextMenuState, per-subsystem CanvasMenuUpdateSystem). This doc adds the "Add Entity" submenu.
  - DESIGN_Entity_Authoring_Surface.md — owns THE creation call (RequestEntityCreation) and §5b "the request is sent
    per host". This doc chooses the type and arms the tool; the tool's drop calls it.
  - DESIGN_Entity_Creation_Unification.md — owns the creation pipeline every host runs (EntityCreationPack).
  - designs/main-toolbar-1/ASSET-PICKER-UX-DESIGN.md — owns "adopt NodeEdit's PickerWindow (Tree layout), build no
    parallel picker" and DEC-14/15 (icons by IconKey; open with OpenPicker). Reused.
  - designs/tkb-1/DESIGN.md — owns the TKB schema; this doc adds VisualDefinitionDto.IconName and
    TkbMasterDto.HideFromPalette.
  - UX/UX_Feature_Tool_Model.md — owns the placement tools (EntityPlacementGizmo; area/route/zone PointSequenceGizmo).
    This doc makes every pick arm one of them and adds always-multi placement (right-click/Esc ends), the ground level and north heading.
  - UX/UX_Issues.md#uxi-12 — "Spawn UI ×4"; the spawn panels STAY and call this picker (slice S4).
  - DESIGN_Terrain_World.md §7 W8 — owns "no ground clamp; the movement model sets Z = SurfaceZ(x, y, zHint = current Z)"
    (user ruling). §2a here only chooses an entity's BIRTH Z / level; it adds no clamp step.
  - DESIGN_Node_Roles_And_Policies.md — owns the role list (Map2D = IG only) and R-138/R-140; §2a D9 gates on capabilities.
  - blueprints/Blueprint_Issues_Tracker.md CE-1024 — the named geopoint; a "Map Graphics" point type when it exists.
-->

# Add Entity — one grouped type picker, always followed by a placement tool *(CE-1017)*

> 🔒 **User, `2026-10-06/07`:** *"Empty map context menu now shows just 'Measurement Tool'. It should show 'Add Entity'
> which should open the generic picker filled with entity types, grouped by hierarchical entity category using DIS
> Entity Type categorization (Kind → Country → Category etc.)"* · *"This should feel intuitive to the user. Good
> grouping, incremental filter, ideally also entity 3D model icon (TKB defines icon name, assumes some new icon library
> dedicated for entities)."*
>
> 🔒 **Rulings, `2026-10-07`:** *"hand-made PNGs first, snap to terrain. Facing North. No unknown side. Existing spawn
> panels should not go away. They just should call the new grouping picker instead of showing plain selector popup.
> Grouping should include special area entities and map symbol entities. Some entity kinds like the areas need their
> own placement tool started when that kind of entity selected (independently on clicked point). Likely unifying that to
> always call a placement tool instead of immediately placing the entity? The placement tool could then easily allow for
> multi-placement if shift is pressed when click placing. Some of those entities like areas also do not have any concept
> of hostile or friendly or neutral, so they might need extra submenu."*

## 1. What exists — the measured basis

### INVENTORY *(codebase-memory graph + grep, `2026-10-07`)*

| query | total | what it found |
|---|---:|---|
| `search_graph name_pattern=".*(Picker\|Spawn\|Placement).*" label=Interface` | 7 | `IPickerSource<T>`, `IPickerRegistry`, `IPickerRenderContext` (NodeEditor.Core) · `IPickerSourceAdapter` · `IPickerListSource` · `ISpatialPickerContext` · **`ISpawnController`** |
| `search_graph ".*(Spawn\|Placement\|EntityType\|Tkb).*(Panel\|Window\|Picker\|…)"` label=Class | 10 | **`SpawnerPanel`** (Editor, CGF, ExCon) · `SimHostSpawnPanel` · `ExConSpawnerWindow` · `SpawnerPanelWindow` · tests |
| `search_graph ".*Picker.*"` label=Class (paged) | 107 (≈35 non-test) | one real picker window: **`PickerWindow`** (NodeEditor.UI); sources: node/variable/type/asset/recipe/terrain; combos elsewhere |
| `search_graph ".*Icon.*"` label=Class | 50 | `IIconProvider`/`IconHandle`, `IconAtlas`, `SilkIconProvider`, `MenuIconRenderer`, `IconsFontAwesome6`, `MilStd2525Renderer` (placeholder shapes) — **no entity icon library, no thumbnail renderer** |
| `search_graph "TkbCatalogEntry\|.*TkbCatalog.*"` | 13 | `NedTkbCatalog`, `UrbanCombatTkbCatalog` (the real types, in C#) · `TkbCatalogEntry(TkbId, Name)` |

### Claim table — what this design rests on

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| the empty-map menu has one item, built in one live place | ✅ `CanvasMenuUpdateSystem.cs:26` writes `[{"id":200,"label":"Measurement Tool"}]` each frame; `SharedContextMenuPopulator.PopulateEmptyMapMenu` (`:70`) has **no production caller** | ✅ `canvas-context-menu-design.md` L96: *"Place Entity for the editor can be added later without changing the architecture"* |
| the menu action carries no clicked point | ✅ `GizmoMenuActionEvent{AnchorId, ActionId}` → `GlobalActionHandler(view, Entity)` | ✅ same doc §5.6 (canvas target = `Entity.Null`); ⛔ no doc discusses a position |
| …but the point is already delivered, to selection | ✅ empty-space right-click emits `Started` with `worldPos3` + `MapMouseButton.Right` (`GizmoMap.Presentation/Layers/DebugGizmoLayer.cs`, empty-space branch of the right-click handler), consumed by `SelectionInteractionSystem` | ✅ `UX_Feature_Selection.md` §2.3 (empty-space clear) |
| the spawn type lists are hand-written, not the TKB | ✅ `ScenarioSpawnerCatalog.Default` (14 entries) and ExCon's own 9-entry array (`ExConSubsystem.cs:501`) | ⭐ `UXR-83`: *"No shared UI role has two implementations… spawn UI has four"* |
| one generic picker exists, with tree + fuzzy filter + icons | ✅ `PickerWindow` + `PickerEntry(Id, Name, Description, Category "A/B/C", Keywords, IconTextureId, Tag, IconKey, IsEnabled)`; `PickerTreeBuilder` splits `Category` into folders; fuzzy tiers + highlights; Recent/Favourites (in-memory) | ✅ `ASSET-PICKER-UX-DESIGN.md` D1 *"Adopt NodeEdit's picker (PickerLayout.Tree); do NOT build a parallel picker"* |
| the Tree layout has no preview pane and does not fold single-child folders | ✅ `Layouts/TreeLayout.cs` (Description only as a disabled-row tooltip, `:332`); Grid has an 80 px detail strip | ⛔ searched, none found |
| the shared map library can reach `PickerWindow` | ⛔ **not today**: only `Hrot.Editor.AiShared`/`Blueprints`/`BTree`/`Hsm` editors reference `NodeEditor.UI`; ✅ but `NodeEditor.UI` depends only on `NodeEditor.Core` + ImGui.NET, so `Hrot.Presentation` may reference it with no cycle | ⛔ searched, none found |
| DIS data is too thin to group by on its own | ✅ `NedTkbCatalog.cs:56-237`: Country **0** on every type; platoons are Kind 1/Domain 1 like tanks; `UrbanCombatTkbCatalog` sets **no** DisType; the JSON loader never copies `TkbMaster.DisType` into `template.DisType` | ✅ `tkb-1/DESIGN.md` L313 `GetEntitiesByCategory` *"for editor tree building"* (`CategoryPath`) |
| no DIS name table exists | ✅ names only in comments (`DISEntityType.cs:14-15`) | ⛔ searched `docs/`+`.dev/`, none found |
| no icon field, no entity icon library | ✅ `VisualDefinitionDto{SymbolCode, ModelPath, ColorHex, Scale, ShowLabel, MapShapeName}`; no thumbnail code anywhere | ⛔ only `tkb-design-ideas.md` L1299 (a model browser *idea*) |
| creation ends in one call | ✅ `EntityCreation.RequestEntityCreation` (`EntityCreation.cs:183`) — today **only the debug API** calls it; `ScenarioSpawnAdapter` builds `EntityCreationRequest` itself | ✅ `DESIGN_Entity_Authoring_Surface.md` (one method; §5b per-host send) |
| the spawner already asks for force | ✅ `SpawnerPanel` Friend/Hostile radio → `{Affiliation}` JSON; `eForceIdentifier {UNKNOWN, FRIENDLY, OPPOSING, NEUTRAL}` | ⛔ no design rule on default force |
| placement faces EAST today, not north | ✅ `EntityPlacementGizmo.cs:217` `Rotation = Quaternion.Identity`; `SimTransform` (`SimComponents.cs:25-27`): *"yaw: 0=X axis direction (east), +90=Y axis direction (north)"* ⇒ north = yaw +90° about Z | ⛔ searched, none found |
| placement does not snap to terrain | ✅ `EntityPlacementGizmo.cs:216` `Position = (x, y, 0f)`; `TerrainWorld.SurfaceZ(x, y, zHint)` exists (`TerrainWorld.cs:98`) and the loaded terrain is an ECS managed singleton (`TerrainResidency.cs:256`) — no Hrot production caller of `SurfaceZ` yet | ✅ `DESIGN_Terrain_World.md` (the surface query) |
| Shift+click does nothing today | ✅ `EntityPlacementGizmo.OnMouseEvent` tests `button == MapMouseButton.Left` exactly, and a Shift click carries `MapMouseButton.ShiftMask` (`MapMouseButton.cs:12`) ⇒ no match; `autoPopOnPlace` removes the tool after one drop (`:157`) | ⛔ searched, none found |
| areas, routes and zones have their own tools | ✅ `ScenarioSpawnAdapter.StartAreaAuthoringMode` / `StartRouteAuthoringMode` / `StartZoneAuthoringMode` → `PointSequenceGizmo` (`ScenarioSpawnAdapter.cs:29-30,279`); `AreaAuthoringArm`. **`TacGraphic_FireLine` (8801) has no template and no tool** | ✅ `ISpawnController` doc (zone = same mechanism as area, `TkbType` is the discriminator) |
| the spawn panels that choose a TKB type | ✅ `SpawnerPanel` combo (Editor, CGF, ExCon) · ExCon ORBAT "Unit Type" combo (`OrbatPanel.cs:355,370`) · IG `MiniExConPanel` typed numeric "TKB Type" field (`:85-128`). `SimHostSpawnPanel` picks a `VehicleClass`, **not** a TKB type ⇒ out of scope | ✅ `UXI-12` (four spawn UIs) |

## 2. Decisions *(✅ approved by the user `2026-10-07` — all leans; the rulings are marked 🔒)*

| # | decision | ⭐ lean / 🔒 ruling | rejected (one line each) |
|---|---|---|---|
| **D1** | which picker | ⭐ **`PickerWindow`, Tree layout**, opened at the mouse; `Hrot.Presentation` references `NodeEditor.UI` (it depends only on `NodeEditor.Core` + ImGui.NET — no cycle); each host runs ONE `PickerRegistry` | a new popup — the asset-picker rule forbids it · a host-side picker interface — exists only to dodge a project reference |
| **D2** | grouping | ⭐ `Category` = **DIS names, unknown (0) levels skipped**, single-child chains **folded** into one row (generic `PickerTreeBuilder` option); composite units under **`Units`**; 🔒 **map graphics included** under **`Map Graphics`**: 🔒 *"map symbol entities"* = **every tactical graphic (overlay) the map draws** — `Area`, `Route`, `Terrain Zone`, `Fire Line` (shown **disabled**, *"no placement tool yet"*) — **+ the named GeoPoint** (`CE-1024`); all side-less (§2a quote); no DIS ⇒ `CategoryPath` ⇒ `Other` | raw DIS levels — every country is 0 today, so the tree would read *"Country 0"* · point symbols only — the user: *"By map symbol entities I meant any kind of tactical graphics"* (§2a) |
| **D3** | icons | 🔒 **hand-made PNGs first**: `VisualDefinitionDto.IconName` → `Assets/EntityIcons/<IconName>.png` (64×64) packed by **`EntityIconLibrary`** into one atlas, `IIconProvider` keys `entity/<IconName>`; fallback **IconName → generic glyph per DIS kind/domain or graphic kind → none** | runtime 3D render — a renderer in every host for a 16 px icon · 2525 symbols — the renderer is a placeholder |
| **D3c** | big icon | ⭐ Tree layout gains an optional **preview pane** (64 px icon, name, DIS string, description); rows keep a line-height icon | 64 px rows — five visible rows |
| **D4** | what a pick does | 🔒 **always arms a placement tool — never creates directly**, independent of the clicked point. The tool comes from the type's **`PlacementTool`**: `Point` (`EntityPlacementGizmo`) by default; `Area`, `Route`, `Zone` (the existing `PointSequenceGizmo` tools) for those graphics — a small **`PlacementToolRegistry`** keyed by TKB type in `Hrot.Presentation` | create at the right-clicked point, immediately (`CanvasContextMenuState.AnchorWorld` from `SelectionInteractionSystem`) — areas cannot be created that way, and two behaviours confuse · a TKB field for the tool — tools are editor UI, the TKB is shared sim data |
| **D5** | multi-placement | 🔒 **physical entities only; areas, routes, zones single** (they keep their finish-then-end behaviour). 🔒 **APPROVED `2026-10-07`: always multi** for physical entities: each click places, **right-click / Esc ends**; a cursor hint reads *"click: place · right-click/Esc: done"*. ⭐ The ghost shows the type's icon + name (not the numeric `tkbType`) | Shift+click keeps the tool armed (+ a "+" badge) — a modifier the user must discover and hold; always-multi costs at most one Esc · Shift+Enter arms the tool — moot once every pick arms one (D4) · a "count" field — the user places, not counts |
| **D6** | sides | 🔒 **no Unknown.** ⭐ Menu: **`Add Entity ▸ Friendly… · Hostile… · Neutral… · ─ · Map Graphics…`**. The three side items open the picker filtered to side-bearing types and pass the side to the tool; **`Map Graphics…`** opens it filtered to side-less types. `HasSide` comes from `PlacementToolRegistry` (graphics and point symbols: false; everything else: true) | Friendly / Hostile / Neutral only — areas have no side (the user: *"they might need extra submenu"*) · a side toggle in the picker — `PickerWindow` has no header controls · one picker with a per-row side question — a second dialog after every pick |
| **D6b** | landing pose | 🔒 **face north**: `Rotation` = yaw **+90°** about Z (the transform's yaw 0 is EAST). 🔒 **height: the request carries a LEVEL INTENT `SpawnHeight { Mode, Level }` (§2b, §2c) and the CREATING node resolves it** from its own `TerrainWorld`, ignoring the sent Z; Add Entity sends `OnLevel`, level 0 = the ground; with no terrain the sent Z stays. Wire + in-process shapes: §2e. Applies to every point placement, the spawn panels' included | `Quaternion.Identity` — measured to face east · the issuer snaps `Z = SurfaceZ(x, y, zHint: 0)` — fails issuers without terrain (MCP / debug-API lat-lon spawns, `CreateEntityCommand` with an unreferenced `Altitude`, hand-written scenarios) and splits the level vocabulary from "move to level", which MUST run on the owner · a continuous clamp step — contradicts W8 (a second writer of `Position`) · `SurfacePlacement { Top \| Index n (0 = lowest) }` with default `Top` — replaced by the user's level scheme (0 = ground, ±n, explicit modes; §2b) |
| **D6c** | "move to level" — ✅ **BUILT `2026-12-13`** (ui, CE-4961 · `7e18db6614`; as built: [Map Interaction "AS BUILT — D16 in 3-D"](UX/DESIGN_Map_Interaction.md)) | ⭐ an owner-routed entity command `MoveToSurfaceLevel(n)` using `SurfacesAt` (`EditKind.MoveToLevel` → `SpawnLevels.MoveToLevel`, the one body; a non-owner asks the owner with the `{"$level":n}` patch), offered in the entity's Details as a **Level** list (State section; only where > 1 level stands at his feet; top first) — ⚠ worded by `LevelWording` *"Roof  9.6 m · 2nd floor above ground  6.4 m · 1st floor above ground  3.2 m · Ground  0.0 m · Basement  −3.0 m"* (not the `+1 Deck` form drafted here) — and by PgUp / PgDn on the map's selection (one undo step for a multi-selection); the movement model then keeps it there (zHint = new Z) | a free Z field — the user wants floors, not metres |
| **D7** | which types | ⭐ **built from the TKB**: templates carrying a `TkbMasterDto`, minus **`TkbMasterDto.HideFromPalette`** (sensor children, internal parts), **plus** the `PlacementToolRegistry` graphics (they carry no master). Replaces the two hand-written catalogs | keep the hand-written lists — they disagree (14 vs 9) and list `Infantry_Officer`, which has no template |
| **D8** | search | ⭐ fuzzy match over `Category/Name` + keywords (DIS numbers and names, `CustomName`, model name); Recent first | name substring (today's panel) |
| **D9** | where the picker is used | 🔒 **the spawn panels stay and call this picker** instead of their combos: `SpawnerPanel` (Editor, CGF, ExCon — its side radio gains *Neutral*, its Draw Area/Route/Zone buttons stay), ExCon ORBAT *New Unit* (opened rooted at `Units`), IG `MiniExConPanel` (replaces the typed number). 🔒 **APPROVED `2026-10-07`: the map menu is offered by CAPABILITY, not the `Map2D` bit** (TKB + terrain + the creation pack + the shared spawn adapter + a `PickerRegistry`), **installed by `MapInteractionPack` on every ECS map host at once** — Editor, CGF, IG, SimHost (§2b); Stride mode 2 deferred (`CE-1030`, §2c); ExCon keeps its remote route through an IG; ReplayBrowser gets none. ⭐ **Enabled in Preview** (R-1012, §5 S3). `SimHostSpawnPanel` picks a `VehicleClass`, not a TKB type — unchanged | retire the panels (UXI-12) — overruled: *"Existing spawn panels should not go away"* · the literal `Map2D` role — would offer it on IG only, not on Editor/CGF · Editor + CGF first, the other hosts "later" — the user: *"sooner, not later"* (§2b) · greyed in Preview — the user: *"When preview, adding new entities is diabled.in the menu, i need it enabled"* (R-1012) |
| **D10** | the create call | ⭐ the point tool's drop goes through `ScenarioSpawnAdapter` → **`EntityCreation.RequestEntityCreation`** (its first UI caller); ExCon's send path (`CMD_PLACE_ENTITY` → IG) is unchanged, per `DESIGN_Entity_Authoring_Surface.md` §5b | a fifth hand-built `EntityCreationRequest` |

**Retired decision ids**

| id | replaced by |
|---|---|
| **D2b** (DIS names in a data table, `DisNames.json`) | R-280 (behaviors, `2026-10-12`): names are hard-coded and come from the shared entity class table — `Architect_Question_90_Unit_Orders_Carry_Capacity.md` §2.3p; as built in §5 S0 *names* |

## 2a. Ground placement, map graphics, which hosts — the measured basis *(user, `2026-10-07`, 2nd round)*

> 🔒 **User:** *"if we press Shift during placement it needs to change the symbol … Alternatively we could keep the
> placement mode of the usual single-click-to-place entities always in multi-placement with right/ESC to cancel"* ·
> *"How the snap to terrain works in case of multi-story buildings and multi-level grounds? lean: highest surface for
> now, later … 'move to height level' … The ground-clamping is likely not done on the issuer side … but as part of entity
> spawn process on the node owning the entity … the spawn request should somehow also contain the request for
> ground-clamping (… the height level index …) and ignoring the height coordinate provided"* · *"Add Entity menu should
> be available on any Map2d role host which has enough information available"* · *"By map symbol entities I meant any
> kind of tactical graphics (overlays) that are drawn by the map. named GeoPoint is similar kind."* · *"Areas, routes and
> zones should not support multi-placement mode, only 'physical' entities (platform) should."*

⇒ D5 (always multi, physical only), D6b (a level intent resolved by the creating node), D9 (capability, not `Map2D`), D2 (every tactical graphic).

### Claim table — ground placement *(measured `2026-10-07`)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| nothing clamps at spawn | ✅ `CreateEntityRequestSystem.cs:260-266` takes the `SimTransform` as given; SimHost spawners hard-code Z=0 (`SimHostScenarioManager.cs:105,154,…`) | ✅ `DESIGN_Terrain_World.md` W8 *"no ground clamp … spawns at Z=0 settle on the first movement tick"* |
| the movement model is the only runtime Z writer, and it keeps the CURRENT level | ✅ `CarKinematicsSystem.cs:303-310` `z = SurfaceZ(x, y, tf.Position.Z)`; `SurfaceZ` takes the highest surface ≤ `zHint + 0.6 m`, else the lowest (`TerrainWorld.cs:90-130`) | ✅ W8 + user ruling (Terrain_World §7): *"entity movement model clamps them to ground height or on top of building or to building floor"* |
| ⇒ the birth Z SELECTS the level the entity then keeps | ✅ follows from the two rows above (zHint = current Z) | ⛔ no doc says it — this is the gap |
| entities without a movement model never settle | ✅ only `CarKinematicsSystem` writes Z; `LinearKinematics` was not built | ⚠ W8 lists `LinearKinematicsSystem` as intended |
| no "levels at (x,y)" API | ✅ the per-candidate loop is private inside `SurfaceZ`; inputs public (`Prisms`, `Walkables`, `GroundZ`) | ⛔ searched, none found |
| the request has room for a level intent | ✅ `EntityCreationRequest.InitialComponents` / `InitialAttributesJson`; wire `CreateEntityRequest.Flags` uses bit 0 only (`GenericMessages.cs:158-193`); ⛔ no field today | ⛔ searched, none found |
| every ECS map host has terrain | ✅ `RoleLoadRequirements.UniversalParts = {KnowledgeBase, Terrain}` (`:39`) — Editor, CGF, IG, SimHost load it; ExCon (not ECS) does not, and places through an IG (`CMD_PLACE_ENTITY`) | ✅ Terrain_World W3 *"the world becomes a universal load part"* |
| `Map2D` is IG's role only | ✅ `NodeRole.Map2D` passed only by `IgApplication.cs:1034`/`IgNodeBootstrapper`; Editor, CGF, SimHost draw a map without it | ✅ `DESIGN_Node_Roles_And_Policies.md:112` *"presentation only, no simulation logic"*; `DESIGN_Stride_Node_Modes.md` §6.3 *"the 2-D map is a surface, not a node role"* |

## 2b. The level scheme, and every map host at once *(user, `2026-10-07`, 3rd round)*

> 🔒 **User:** *"specify the desired 'height level' as int 0=ground floor (good default, same as usual ground clamps),
> -1 = first underground, +1 = first above ground floor, whatever above existing floors is the 'put highest as
> possible', similarly also in underground direction … some special values for using given z-coordinate and let the
> motion model clamp and also for 'treat z-coordinate as height above the specified level'"* · *"SimHost/Stride needs
> the creation pipeline and the tools and the picker sooner, not later — there should be nothing preventing it, we
> should be unifying and sharing to high extents."*

📐 **What the terrain model allows** (`TerrainWorld.cs`): the ground is ONE flat plane `GroundZ`; `TerrainWalkable`
slabs and ramps carry their own Z, **above or below** `GroundZ`; a `TerrainPrism` (building, wall) is **solid** — its
roof is walkable, its interior is not, and the ground is not a surface inside its footprint (`SurfaceZ` skips
`GroundZ` when `insideSolid`); `Floors` is a label only in v1.

### D6b — `SpawnHeight { Mode, Level }`

| field | values | meaning |
|---|---|---|
| `Level` *(int, default **0**)* | `0` | 🔒 **always the ground plane, `GroundZ`** — in the open AND inside a building footprint; the roof is an explicit `+n` (§2c) |
| | `+n` / `−n` | the n-th surface above / below `GroundZ` (slabs, ramps, roofs; basement slabs, tunnel floors); past the end ⇒ the **highest** / **lowest**; surfaces within 0.3 m of `GroundZ` merge into level 0 (a ramp foot meeting the ground is not a second level) |
| `Mode` | ⭐ **`OnLevel`** *(Add Entity's default)* | `Z = level surface`; the sent Z is **ignored** |
| | **`AboveLevel`** | `Z = level surface + sent Z` — 🔒 for the rare multi-domain cases (§2c): a parachutist (level 0, +800 m), a submarine (level 0, −50 m) |
| | **`Absolute`** *(when the field is absent — today's behaviour)* | the sent Z is used as is; the motion model clamps per W8 |

⭐ **Explicit `Mode` + `Level`, not magic `Level` values** — a reserved int (say `int.MinValue` for "absolute") reads
like a real level in logs and every reader must know the sentinel.

⚠ **`AboveLevel` only survives for entities whose motion model does not ground-clamp** — a car's `SurfaceZ(x, y,
zHint = current Z)` drops it back to the highest surface ≤ its Z + 0.6 m, i.e. the ground. That is W8 working as
ruled, not a defect; it is the mode for air platforms.

**One function serves everything:** `TerrainWorld.SurfacesAt(x, y) → float[]` (ascending, merged) plus
`ResolveLevel(x, y, level)` — used by the creating node, by the placement ghost (so the preview stands where the
entity will), and later by *"Move to level"* (D6c), whose list labels levels the same way.

Rejected: level 0 = *"the lowest surface at or above `GroundZ − StepHeight`"* (the roof inside a solid footprint) — the user: level 0 is always the ground (§2c).

### D9 — every ECS map host in the same slices *(capability gating APPROVED)*

🔒 **No host is "later".** Measured: `MapInteractionPack.Build` is ALREADY called by **five** hosts (Editor
`EditorSubsystem.cs:1928`, CGF `CgfSubsystem.cs:1374`, IG `IgApplication.cs:806`, SimHost `SimHostApp.cs:404`,
ReplayBrowser `ReplayBrowserSubsystem.cs:191`). ⭐ **Add Entity is installed BY that pack** — the menu item, the
shared spawn adapter (`ScenarioSpawnAdapter`), the picker host (`PickerRegistry` drawn each frame) and the entity
icon library — so a host gets all of it by the call it already makes. A host that lacks the creation pipeline
(ReplayBrowser) gets no item, by capability, not by a host check. *(As built: §5 "One wiring".)*

| host | what it must gain | note |
|---|---|---|
| Editor, CGF | nothing new beyond the pack | already have adapter, picker, creation pack |
| **IG** | the shared adapter replaces `MapCommandController`'s own placement gizmo | already ruled: `DESIGN_Entity_Authoring_Surface.md` §5b.2 ① |
| **SimHost** | adapter + picker + icons, via the pack | has creation pack, terrain, TKB, canvas menu |
| **Stride mode 2** | ⚠ the pack itself: it reuses `SimHostVisualization` but has **no gizmo registry** (`StrideNodeShell.cs:751`, `CE-253`/`CE-254`), **no** `CanvasMenuUpdateSystem`, and its TKB load is **unconfirmed** | deferred — `CE-1030` (§2c) |
| Stride mode 1 | nothing (hosts the Editor) | |
| ExCon | unchanged — places through an IG (`CMD_PLACE_ENTITY`) | not an ECS host |
| ReplayBrowser | no item (no creation pipeline; read-only) | |

⚠ An owner-0 request needs an arbiter (CGF or Editor) in the cluster; IG, SimHost and Stride are not arbiters ⇒ when
none is present the host creates with `owner = self` (R-138: every node can create).

## 2c. Level 0 is always the ground *(user, `2026-10-07`, 4th round)*

> 🔒 **User:** *"can level 0 be always ground level; even inside a solid building (buildings are not usually solid in
> real world) — if we want placing on the roof, we select that option explicitly. 'Above level' should be possible for
> some rare cases like parachuter and similar multi-domain entities. Submarines can use negative height and level=0.
> Stride can be left out for now, but pls record it as a task so we don't forget."*

⇒ §2b's `Level 0` and `AboveLevel` rows. `AboveLevel` holds only while the entity's own motion model does not ground-clamp it (W8).

### ⚠ The consequence, measured — v1 buildings are SOLID in movement and navigation

| claim | code | design |
|---|---|---|
| inside a footprint the ground is not a surface | ✅ `TerrainWorld.SurfaceZ`: `if (!insideSolid) Consider(GroundZ, …)` — and with every candidate above reach it returns the LOWEST, i.e. the **roof** | ✅ `TerrainPrism`: *"Storeys, for the label only in v1 (a prism is solid)"* |
| ⇒ a ground vehicle placed at level 0 inside a building is **lifted onto the roof on its first movement tick** | ✅ `CarKinematicsSystem.cs:303-310` (`zHint = current Z = GroundZ`) | ✅ W8 — working as ruled for a solid prism |
| the navmesh has no ground inside a building | ✅ `TerrainWorldMesh` adds roof + walls only; rail `Mesh_GroundSkipsBuildingsAndWater_ButKeepsTheGarageGroundFloor` | ✅ `DESIGN_Terrain_World.md` §2 (prism = solid) |

⇒ **Placement can honour level 0 inside a building only if the terrain stops treating buildings as solid at ground
level.** ⭐ **Filed as `CE-1031`, not done here** — it changes movement (`SurfaceZ` keeps `GroundZ` inside a
`Building` prism; walls stay solid), navigation (ground-floor polygons inside buildings, with doors to reach them) and
the `Floors` label (storeys becoming real slabs). That is the terrain owner's design (`DESIGN_Terrain_World.md`,
backend lane; resolved by `DESIGN_Building_Interiors.md`), and it is the same change "buildings are not usually solid in real world" asks for. **Until it lands**,
Add Entity at level 0 inside a footprint places on the ground and the motion model lifts a ground vehicle to the roof;
the ghost shows a warning *"inside a solid building — will settle on the roof"* so it is not a surprise.

### Stride mode 2 — deferred, recorded

🔒 Left out for now; recorded as **`CE-1030`** (the Stride node gains the pack: gizmo registry first — `CE-253`/`CE-254`
— then canvas menu, picker, icons; confirm its TKB load).

## 2d. How the spawn request encodes the height request — measured *(user asked, `2026-10-07`)*

> 🔒 **User:** *"how the entity spawn encodes the height request?"*

### Claim table *(measured)*

| claim | code — how it IS | design |
|---|---|---|
| the request crosses the wire as descriptors + JSON + a flags word | ✅ `CreateEntityRequestDescriptorBuilder.Build` sends `dtEntityMaster`, `dtWorldPos` (the anchor `SimTransform` as lat/lon/**alt**), overlay/route descriptors, `InitialAttributesJson`; every other `InitialComponents` entry is DROPPED (`:43-143`); `Flags` (Int64) has ONE bit used — `Transient = 1L<<0` (`NedEntityCreationRequestEgress.cs:36`) | ⛔ none on height |
| attribute records exist on the wire but nothing uses them at creation | ✅ `CreateEntityRequest.InitialAttributeRecords` read/written only by tests; records are the UPDATE path (`UpdateEntityAttributeRequestSystem.cs:240`) and their interpreter writes components | ⛔ |
| a request field consumed at creation is the established pattern | ✅ `PreAllocatedNetworkId` / `IsTransient` are request fields, never carried components (`StagingEntityExtractor.cs:258,378`; `NetworkSpawningSystem.cs:196`) | ✅ |
| the resolution point exists | ✅ `CreateEntityRequestSystem.ProcessPendingRequest`: after the transform is extracted (`:264-272`), before `SpawnEntityCommand` is published (`:324`), only on the node servicing the request (`:183`); TKB children inherit the parent transform (`:455`) | ✅ §2b (creating node resolves) |

⇒ the decision is §2e. Rejected (one line each): a component — the descriptor builder drops it on the wire, and it would linger on the entity ·
an attribute record — both ends unbuilt and the record model is for component attributes · a JSON key — JSON routes land on components and
need a strip step · two fields packed into the `Flags` word (bits 1-2 mode, 8-15 level) — the user: explicit fields for clarity (§2e) ·
resolving in `CreateEntityRequestSystem` — measured eleven direct `SpawnEntityCommand` publishers that bypass it (§2e).

## 2e. Explicit fields on the wire, and the in-process shapes *(user, `2026-10-07`)*

> 🔒 **User:** *"CreateEntityRequest is not limited in size so much, we can specify the level number and the flags (byte
> sized enum) as separate fields for clarity. what the in-process fdp bus event would look like?"*

📐 **Measured — creation has TWO in-process stages, and many callers skip the first:**
`EntityCreationRequest` (a queued request object, `EntityLifecycleInterfaces.cs:26`, not a bus event) → serviced by
`CreateEntityRequestSystem` (local, or forwarded on the DDS topic `CreateEntityRequest`) → it publishes the FDP bus
event **`SpawnEntityCommand`** (managed struct, `NetworkSpawning/Events/SpawnEntityCommand.cs:19`), consumed by
`NetworkSpawningSystem` (`:99`), which sets `InitialTransform` (`:201`). **Eleven** production sites publish
`SpawnEntityCommand` DIRECTLY (`SimHostScenarioManager` ×6, `CgfSubsystem.cs:647`, `MiniExConPanelState.cs:123`,
`AreaAuthoringArm.cs:129`, `EntityPlacementGizmo.cs:208`, `ScenarioSpawnAdapter.cs:419`) and never pass
`CreateEntityRequestSystem`.

⇒ ⭐ **Resolve in `NetworkSpawningSystem`, from a field on the bus event**, so every path gets it (resolving in `CreateEntityRequestSystem`
would miss every direct publisher).

```csharp
// shared value type (Fdp.Core or Fdp.Toolkits.NetworkSpawning) — the one vocabulary
public enum SpawnHeightMode : byte { Absolute = 0, OnLevel = 1, AboveLevel = 2 }
public readonly record struct SpawnHeight(SpawnHeightMode Mode, short Level);  // Level 0 = ground, +n above, -n below

// ① the queued request (in-process) — EntityCreationRequest gains
public SpawnHeight? SpawnHeight { get; init; }          // null = Absolute (today)

// ② the DDS topic "CreateEntityRequest" (GenericMessages.cs:158) gains two explicit fields
public byte  SpawnHeightMode;   // SpawnHeightMode; 0 = Absolute = today's behaviour
public short SpawnLevel;        // used when SpawnHeightMode != Absolute

// ③ the FDP bus event SpawnEntityCommand gains
public SpawnHeight? SpawnHeight;   // set only by the CREATOR; replica/ghost ingress never sets it
```

| ⭐ lean | rejected (one line each) |
|---|---|
| **Explicit fields** on the topic (`byte SpawnHeightMode`, `short SpawnLevel`) — readable in `ddsmonitor`, no bit packing (🔒 user) | bits in `Flags` — the user asked for separate fields |
| the "above level" height stays the sent Z (`dtWorldPos` altitude / `InitialTransform.Z`) | a third field for the offset — the Z is already there and otherwise unused in that mode |
| **`CreateEntityRequestSystem` copies** the request's `SpawnHeight` into the `SpawnEntityCommand` it publishes (parent AND TKB children, so children resolve to the same level at their own x,y) | |
| **`NetworkSpawningSystem` resolves** when `SpawnHeight` is set: `Z = TerrainWorld.ResolveLevel(x, y, Level)` (+ sent Z for `AboveLevel`) before writing `SimTransform`; no terrain singleton ⇒ the sent Z. Direct publishers (the placement gizmo, SimHost scenario manager, …) set the field themselves | resolving in `CreateEntityRequestSystem` — eleven direct publishers bypass it |
| ✅ verified while building (§5 S2): no replica/ghost ingress path sets the field (it is creator-only by construction — the wire field travels only on the request topic, never on replication descriptors) | |

## 2f. The THUMBNAIL GALLERY — ✅ ACCEPTED `2026-11-01` (user: *"G points accepted with one note"* — the note is G8) *(CE-4142; user `2026-11-01`: "design the new add entity picker with the thumbnails … some grouping of the thumbnails into few groups, like soldiers, vehicles, aircraft, tactical symbols, these groups could be selected on left side from a list, and on right side there could be the grid of thumbnails, each with short line of description … A fresh look on the problematics might be useful.")* — leans

📐 Mockup: [`docs/designs/add-entity-picker/`](designs/add-entity-picker/README.md). ⭐ Built as a SOURCE of the one generic picker on its
extensions P1–P5 (`Architect_Question_108_Run_Mode_Picker.md` D26, CE-4168) — ⛔ no entity-only picker.

**The fresh look, in one paragraph.** Today's tree mirrors the DIS hierarchy (4–7 levels: Kind ▸ Domain ▸ Country ▸ Category …); an author
thinks *"I want an IFV"*, not *"Platform ▸ Land ▸ Russia ▸ Armored fighting vehicle"*. ⇒ ⭐ a SHORT list of user-meaning groups on the left,
ONE more level as chips inside a group, pictures on the right, search that ignores groups — and the DIS tree stays one toggle away (List).

| # | decision | lean | measured basis |
|---|---|---|---|
| **G1** | the GROUPS | ⭐ ~10 curated groups (Recent & favourites · Soldiers · Ground vehicles · Aircraft · Weapon systems · Units · Civilians · Tactical symbols · Areas & routes · Props), each = a list of `DisTypeMask`s (+ *Units* = DIS Kind 11, *Tactical symbols* / *Areas & routes* = `PlacementToolRegistry.Graphics`) in ONE data file beside the thumbnails (`assets/thumbnails/groups.json`); a type in no group lands in *Other* (shown only when non-empty) | the masks and their `Specificity` exist (`DisTypeMask`, `Fdp.Core`; `EntityClassTable` uses them); the catalogue already groups by DIS path (`EntityTypeCatalog.cs:35`) |
| **G2** | inside a group | ⭐ CHIPS for the NEXT DIS level below the group's masks (Tanks · IFV / APC · Trucks …), named by `DisNameTable`; *All* first; no deeper folders | `DisNameTable.Path` names every level (CE-2138) |
| **G3** | a TILE | ⭐ thumbnail (default 160 × 92, a size slider) + the name + ONE line: the TKB master's short description if set, else *class · main weapon* composed from the TKB | `EntityTypeEntry{Name, Category, DisText, IconName}` (`EntityTypeCatalog.cs:19`) — the one line is new data or composed |
| **G4** | which THUMBNAIL | the TKB type's explicit thumbnail → the most specific `DisTypeMask` match in `assets/thumbnails/map.json` → today's DIS glyph (`assets/icons/_tank.png` …) on a dashed tile (*no thumbnail yet*) — CE-4142's precedence | 18 icons in `assets/icons/` today; `EntityIconLibrary` packs icons |
| **G5** | the SIDE | ⭐ chosen ONCE at the top (Friendly · Hostile · Neutral), tinting the preview; the map menu's *Add Entity ▸ Friendly / Hostile / Neutral* opens the gallery with it preset | D6 (`HasSide`) |
| **G6** | the SIDE PANE (P1) | big picture, description, facts from the TKB (crew / seats, speed, weapons, DIS), *with crew* (D4 / unit composition), **Place on map** (placing several is always on — D5; `2026-11-01` the Shift dropped, user: *"Yes"*); drag a tile onto the map (the picker's `AllowsDragOut`) | D4, D5 |
| **G7** | SEARCH | over ALL groups (name, role line, DIS text, keywords — D8's fuzzy match); tiles show their group; the sidebar shows per-group counts and fades empty ones | D8 |
| **G8** | TACTICAL SYMBOLS | 🔒 (user, `2026-11-01`: *"The tactical symbols, they might have their own type, which determines how they are drawn. Sometimes are smart, meaning they are not just a set of lines clicked by the user, but they offer some handle points, and when the user moves them, the shape draws itself according to its own internal logic. This is not yet implemented, but it means that we can show thumbnails also for the tactical symbols."*): ⭐ every tactical symbol is a TYPE that owns its drawing (a *smart* graphic: handle points the user drags, the shape drawn by the type's own logic — CE-4169, not built); ⇒ its THUMBNAIL is that type drawn at its DEFAULT handles, made by the SAME automatic snapshot pipeline as every other thumbnail (one mechanism, G4's precedence unchanged); the side colour is applied in the side pane's live preview and at placement | the map draws graphics today (`MilStd2525Renderer` placeholder shapes, the tactical-graphics layer); the film's graphics are a closed enum (`GraphicKind { Ring, Arrow, Route, Area, Label }`, `Map3D/Director/FilmGraphics.cs:10`) — no typed / smart graphic exists yet |
| **G9** | LIST ⇄ THUMBNAILS | one toggle + the tile size, remembered per picker (P4); List = today's tree rows with a small thumbnail | the Tree and Grid layouts exist |
| **G10** | RECENT & FAVOURITES | the first group: the last 8 placed + ☆ starred types (F on a tile) | the picker's `RecentStore` (CE-4098) |

⭐ **Cost:** thumbnails load lazily on first show and are cached (P5); a group of ~30 tiles is the usual page. ✅ decided `2026-11-01` (user: *"The thumbnail PNG, of course, will be a snapshot. Very likely doable automatically through the film director's capture, yes - You as an AI model has the full API via AI debug HTTP already available for that."*): the PNGs are SNAPSHOTS made AUTOMATICALLY through the film director's capture (`POST /director/stills` over the ai-debug HTTP API — one placed entity per type, framed, rendered, written to `assets/thumbnails/`), runnable by an AI session; ⛔ open: the tile size default.

## 2g. The gallery as built ON THE ONE PICKER — the UML *(ui, `2026-11-02` — build-state: READY-TO-BUILD; G1–G10 are §2f's, accepted)*

**INVENTORY** — `search_graph .*(EntityType|EntityIcon|DisTypeMask|DisName|PlacementTool|Thumbnail|Gallery).* Class` → 9: `EntityTypeCatalog`,
`EntityTypeEntry`, `EntityIconLibrary`, `DisTypeMask`, `DisNameTable`, `PlacementToolRegistry`, `TkbEntityTypes`, `DISEntityType`,
`DisEntityTypeTranslator` — ⛔ no thumbnail map, no group table, no gallery (coverage unchecked: `check_index_coverage` is not on the CLI).
The picker side (built `2026-11-02`, CE-4168): `PickerRequest.ShowSidePane / DrawPane / Actions / LayoutChoices / DefaultSize`,
`PickerEntry.ImageKey`, `PickerImageCache` wired once in `EntityAuthoring.CreatePickers`, `RecentStore`, `FavoritesStore`; the Wide layout's
240 px category sidebar (`WideLayout.cs:20-60`); the Grid layout has NO sidebar. The TKB visual's `IgVisualDef.IconName` (`IgVisualDef.cs:45`).

*What the class diagram shows that §2f's table could not: the gallery adds only DATA (two JSON files and their readers) and ONE generic
picker option (a group sidebar for the Grid, the Wide layout's own sidebar shared) — every other box already exists.*

```mermaid
classDiagram
  class EntityTypeCatalog { <<existing>> Build(tkb) EntityTypeEntry[] }
  class EntityTypeEntry { <<existing, grows>> +Thumbnail string? +RoleLine string? +Group string }
  class GalleryGroups { <<NEW, Hrot.Presentation/AddEntity>> Load(assets/thumbnails/groups.json) GroupOf(entry) ChipOf(entry, names) }
  class ThumbnailMap { <<NEW>> Load(assets/thumbnails/map.json) Resolve(visual, dis) path? }
  class DisTypeMask { <<existing, Fdp.Core>> Matches · Specificity }
  class DisNameTable { <<existing>> Path(dis) }
  class IgVisualDef { <<existing, grows>> IconName · +ThumbnailName }
  class AddEntityAction { <<existing>> BuildRequest(tkb, side, anchor, root) }
  class PickerRequest { <<existing, CE-4168>> ShowSidePane · DrawPane · Actions · LayoutChoices · +GroupSidebar }
  class GridLayout { <<existing, grows>> +the group sidebar when GroupSidebar }
  class CategorySidebar { <<NEW helper, moved out of WideLayout>> one sidebar for Wide and Grid }
  class PickerImageCache { <<existing, CE-4168>> }
  EntityTypeCatalog --> EntityTypeEntry
  EntityTypeCatalog ..> GalleryGroups : group + chip
  EntityTypeCatalog ..> ThumbnailMap : thumbnail
  ThumbnailMap ..> DisTypeMask : most specific match
  ThumbnailMap ..> IgVisualDef : explicit ThumbnailName wins
  GalleryGroups ..> DisTypeMask
  GalleryGroups ..> DisNameTable : chip names
  AddEntityAction ..> EntityTypeCatalog
  AddEntityAction --> PickerRequest : Grid + GroupSidebar + side pane + Place
  GridLayout ..> CategorySidebar
  GridLayout ..> PickerImageCache : tile thumbnails
```

*What the sequence shows: the thumbnail precedence (G4) is decided ONCE when the catalogue is built, so a tile only asks the cache for a path;
the picker stays generic — the group and the chip ride in `PickerEntry.Category` as `"Ground vehicles/Tanks"`.*

```mermaid
sequenceDiagram
  participant U as Map menu (Add Entity ▸ Friendly)
  participant A as AddEntityAction
  participant C as EntityTypeCatalog
  participant T as ThumbnailMap + GalleryGroups
  participant P as PickerWindow (Grid + group sidebar)
  participant I as PickerImageCache
  U->>A: BuildRequest(tkb, Friendly)
  A->>C: Build(tkb)
  C->>T: per type: explicit ThumbnailName, else best mask, else glyph · group, chip
  C-->>A: entries (Category = group/chip, ImageKey = path or null)
  A->>P: Open(request: Grid, GroupSidebar, side pane, Place)
  P->>I: Get(ImageKey) for the tiles on screen only
  I-->>P: texture (lazy, cached)
  U->>P: click a tile, Place
  P-->>A: PickerResult(entry, ActionId = place)
  A->>A: arm the placement tool (D4), as today
```

*Who builds it — every map host already composes the Add Entity picker through `EntityAuthoring` (D9), so the gallery reaches all of them at
once; the thumbnails folder is read where the icons folder is read today.*

```mermaid
graph TD
  MP["MapInteractionPack (Editor, CGF, SimHost, IG)"] --> EA["EntityAuthoring.CreatePickers: the ONE picker registry + PickerImageCache"]
  MP --> AE["AddEntityAction.BuildRequest"]
  AE --> CAT["EntityTypeCatalog.Build"]
  CAT --> TM["ThumbnailMap (assets/thumbnails/map.json)"]
  CAT --> GG["GalleryGroups (assets/thumbnails/groups.json)"]
  EA --> PW["PickerWindow: Grid + CategorySidebar"]
  DIR["film director stills (POST /director/stills)"] -. "writes the PNGs, not built here" .-> TM
```

| slice | scope | done when |
|---|---|---|
| **GL1** | `GalleryGroups` + `groups.json` (G1's ten groups as masks) + chips (G2) + `EntityTypeEntry.Group`/`Category = group/chip` | every TKB type lands in exactly one group (or *Other*); a rail over the shipped TKB |
| **GL2** | `ThumbnailMap` + `map.json` + `IgVisualDef.ThumbnailName` (G4 precedence) → `PickerEntry.ImageKey` | explicit beats mask beats glyph; most specific mask wins (rail) |
| **GL3** | `CategorySidebar` shared by Wide and Grid; `PickerRequest.GroupSidebar`; tile line (G3); size slider + List ⇄ Thumbnails (G9, P4) | Wide unchanged; the Grid shows groups left, chips on top, tiles right |
| **GL4** | the Add Entity request: side preset (G5), side pane facts + *Place on map* (G6), search across groups (G7), Recent & favourites first (G10) | the live editor shows it (xvfb screenshot) |
| ⏳ | the PNGs themselves (snapshot run through the director's stills) and G8's smart tactical symbols (CE-4169) | — later; until then tiles show today's glyph on a dashed tile |

## 2h. The gallery AS BUILT *(ui, `2026-11-03` — CE-4142 GL1–GL4; supersedes §2g's "READY-TO-BUILD" where a row says Deviation)*

📸 Live (xvfb, editor): *Add Entity ▸ Friendly…* opens the 1100 × 700 gallery — ten groups with counts (empty ones faded), chips on top, 160 px tiles
(dashed glyph tile while no PNG exists), the side pane with *Placed as / Speed / Weapons / DIS*, *Place on map*. Rendered to the session scratchpad, not committed.

| decision | as built | deviation |
|---|---|---|
| **G1** groups | `assets/thumbnails/groups.json` → `GalleryGroups` (`Hrot.Presentation/AddEntity/GalleryGroups.cs`): a side-bearing type lands in the group of the MOST SPECIFIC matching mask (`DisTypeMask.Specificity`; tie ⇒ first listed), a graphic in the group listing its tool, else *Other*. Shipped masks: Soldiers `3` · Civilians `3.1.*.2` · Ground vehicles `1.1` · Weapon systems `1.1.*.42,43` + `1.1.*.5,10` (⭐ CE-6616: the mortars and the towed howitzer; and weapon systems are LISTED — `NedTkbCatalog.WeaponSystemType` no longer hides them, their `WeaponKits` drawings exist) · Aircraft `1.2` · Units `11.1`,`11` · Props `2,4-9` · Tactical symbols tool `None` · Areas & routes tools `Area,Route,Zone`. Rail: every type of the shipped TKB is in exactly one group, none in *Other* | ➕ `groups.json` carries an optional `"chips"` level per group (`next`·`kind`·`domain`·`category`·`none`); a broken file is REFUSED (`GalleryData.TryLoad` → null ⇒ Add Entity offers the old DIS tree, never a one-group gallery) · ⭐ CE-4958 (U-7, LC-30): an **Animals** group (`3.1.*.200-209`, `3.2.*.205-209`; chips by species) sits after Civilians — animals no longer list under Soldiers; group / chip NAMES come from `EntityClass.ShownName` (the table's " (HROT)" tag is a maintainer's note, never shown); a real group's tiles keep a STABLE order (`PickerState.StableIndices`) — only *Recent & favourites* and a search rank by recency |
| **G2** chips | `GalleryGroups.ChipOf`: the first NAMED level (Domain, Category — a country is never a chip) below the winning mask, named by `DisNameTable`; the picker shows the chip row when a group has ≥ 2 chips | Soldiers chips are the category names *Infantry (HROT)* / *Security Force (HROT)* — the class table's own names |
| **G3** tile line | `EntityRoleLine`: `TkbMasterDto.ShortDescription` (➕ new, empty = compose) else *class · main weapon* (class from `EntityClassTable`, weapon = first mount's category in words) | the weapon is the mount's CATEGORY (*Tank gun*), not the weapon template's name — a mount holds a GUID, not a name |
| **G4** thumbnail | `ThumbnailMap` (`map.json`): explicit `ThumbnailName` (➕ on `IgVisualDef` and `VisualDefinitionDto`, copied by `NedTkbBuilder`) → most specific mask → null (glyph on a dashed tile); decided once in `EntityTypeCatalog.Build`; `PickerEntry.ImageKey` = the full path | an explicit name whose file is missing falls through to the mask. `map.json` ships EMPTY, no PNGs |
| **G5** side | the menu item presets it (title, pane's *Placed as*) | no tint on the preview |
| **G6** pane | the picker's default pane content + `AddEntityPane` rows; footer action *Place on map* (id `place`, default; Enter / double-click take it) arms exactly the tool the tree pick armed | *with crew* and drag-onto-map are not built |
| **G7** search | `ToPickerEntries(gallery: true)` adds group, chip and tile line to the keywords; while the search box has text the group filter is off and tiles show their group | — |
| **G9** toggle | `LayoutChoices [Tree, Grid]` (*List* ⇄ *Thumbnails*); tile width slider remembered per context in `PickerViewStore` (`TileWidths`) | *List* shows the GROUP ▸ CHIP tree (the picker entry's `Category`), not the DIS path; the DIS path stays in the keywords and the *DIS* fact |
| **G10** recent | the first group is virtual (`PickerGroupSidebar.RecentGroup`): the rows that are recent or starred; the picker's own `RecentStore`; `F` over a tile (or right-click) stars it | the star store is the picker's in-memory `FavoritesStore` — not persisted across restarts |
| **§2g classes** | `CategorySidebar` (NodeEditor.UI) moved out of `WideLayout` — Wide unchanged (rail); `PickerRequest.GroupSidebar` (`PickerGroupSidebar(Order, RecentGroup)`); the Grid draws the gallery only when it is set | the gallery request is `AddEntityAction.BuildRequest(…, gallery)`; the tree request stays for `SpawnerPanel` and the rooted *New Unit* request. The pack forwards the data (`EntityAuthoringInputs.Gallery`, default `GalleryData.Shipped` = the NAS `assets/thumbnails`, seeded from the repository's) — railed on the constructed pack |

⏳ Not built: the PNG snapshots (a director-stills run writes them and fills `map.json`) · G8 smart tactical symbols (CE-4169) · persisted favourites.

## 2i. ONE thumbnail pipeline for BOTH pickers — CE-4268 *(ui, `2026-11-05`; build-state: BUILT — as-built below; confirms §2f's "director stills" and changes only WHERE they live)*

🔒 User, `2026-11-05`: *"the scenarios and entities need their thumbnails to be shown in their pickers (some defaults only shown there)"*.
📐 Measured `2026-11-05`: **0 of 127** scenarios have a `preview.png` (`ScenarioPaneFacts.cs:75` looks beside `scenario.json`); entity types: `assets/thumbnails/map.json`
has **no rules and no PNG** — §2f's director-stills run was never made, so every tile is G4's fallback glyph.

```mermaid
classDiagram
  class thumbnails_py { <<NEW, scripts/>> scenarios · types · drives an editor over HTTP }
  class ScenarioLoadEdit { <<existing route>> POST /scenario/load/edit }
  class EntitiesRoutes { <<existing routes>> GET /entities · POST /entities/spawn }
  class FilmShot { <<existing route, CE-3289>> POST /film/shot eye+target }
  class FilmCapture { <<existing route, CE-3289>> POST /film/capture path }
  class ContentLayout { <<existing>> +ThumbnailAssets(NasRoot) +Scenarios(NasRoot) }
  class ContentSeed { <<existing>> copies repo to NAS, never deletes extra files }
  class ThumbnailMap { <<existing>> +Resolve(explicit, dis, typeName) — step 3 generated/ NEW }
  class ScenarioPaneFacts { <<existing>> preview.png beside scenario.json }
  class PickerImageCache { <<existing, D26 P5>> }
  thumbnails_py --> ScenarioLoadEdit
  thumbnails_py --> EntitiesRoutes : bounds · one entity of a type
  thumbnails_py --> FilmShot : frame the bounds
  thumbnails_py --> FilmCapture : PNG into the NAS root only
  ThumbnailMap --> PickerImageCache
  ScenarioPaneFacts --> PickerImageCache
```
*What the picture shows: nothing new renders and nothing new reads a scenario image — the one new piece is a client of four routes that
exist; the only engine change is ThumbnailMap's third, lowest step (a generated file fills only a gap a hand-made one left).*

| ⭐ decision | why |
|---|---|
| ⚠ **SUPERSEDED `2026-11-06` by §2j** (entity pictures → an atlas in git, embedded; scenario stills → `preview.jpg`) — the PNGs go into the **NAS root** only — scenarios `<NasRoot>/scenarios/<name>/preview.png`, types `ContentLayout.ThumbnailAssets(NasRoot)/generated/<type>.png` — ⛔ never the repository | the user's "no screenshots in git"; `ContentSeed` copies repo → NAS file by file and **never deletes** an extra file, so a generated image survives restarts |
| a **hand-made** image wins: the script skips a scenario whose repo folder has a `preview.png`; `ThumbnailMap.Resolve` = ① the TKB's explicit `ThumbnailName` → ② the most specific `map.json` mask → ③ ⭐ NEW `generated/<type>.png` → glyph | R-132 (one producer per slot); ⛔ the script never edits `map.json` (seeded from the repo — an edit on the NAS would be overwritten) |
| a scenario's still = its START on the editor: `/scenario/load/edit` → the entities' bounds (`GET /entities`) → `/film/shot {eye, target}` looking down at ~45° over them → `/film/capture` | ⛔ **§2f's `/director/stills` is refused on the editor** (📐 its route doc: *"refused on a host that cannot seek (the editor)"* — it needs a recording); the editor's own camera and capture routes are what CE-3289's `film.py` already drives |
| an entity type's still = one entity spawned (`/entities/spawn`) on flat ground in a studio scenario, framed by its size, captured, removed — ⭐ **SUPERSEDED `2026-11-05` (coordinator, user: *"the entities are not shown as a few pixels in the middle but they fill the thumbnail with just a little margin"*) by the row below** | the same four routes; ⛔ no offscreen renderer |
| ⭐ **AS BUILT `2026-11-05` (coordinator, `scripts/thumbnails.py`): the type is cropped to what it DREW** — captured large (2048 × 1152) from a generous view, then the SAME view with the entity removed; the pixels that differ are its drawing, cropped to a 16:9 window where they fill ~92 %, downscaled to 512 × 288. A tiny drawing gets a zoomed second pass; a drawing that runs off the view a zoomed-out one. Nothing drawn, or only the 3-D view's purple placeholder box, ⇒ **no picture** (munitions, effects, decals, sounds, voice cues, roles keep the picker's default). A scenario's cast is fitted the same way from each member's real size (`fit_view`). 📐 Full run: 127 scenarios, 77 types drawn, 201 skipped, 0 failed; ⚠ `A-10C` crashes when spawned on the ground and `Car` drives off between the two captures — both left out | the user's fill rule; the data-only size guess made specks of small items and cut aircraft |
| run by hand / CI under Xvfb (`scripts/thumbnails.py --scenarios --types`); a missing image keeps today's fallback | capture needs a window — never at picker-open time |

⛔ **Rejected:** committing generated PNGs (the user's rule) · a render at picker-open time (needs the 3-D view, seconds per tile) · a
second offscreen renderer · `/director/stills` (Replay Browser only) · writing generated rules into `map.json` (the seed owns it).

**As built `2026-11-05` (ui):** `ThumbnailMap.Resolve(explicit, dis, typeName)` step ③ = `generated/<GeneratedFileName(typeName)>.png` (letters, digits `. _ -` kept, anything else `_`; a name holding `..` refused; same `FileIn` guard). The name passed is the TKB template's **`Name`** (what `GET /tkb/types` lists; stable — `CustomName` is a label that may repeat). `scripts/thumbnails.py` writes the same stem. Measured on the editor: `POST /entities/spawn` is a REQUEST the sim serves — the script enters preview paused (`/preview/enter`), steps until the new entity appears (diff of `GET /entities`), frames it, captures, `DELETE /entities/{id}`. A scenario's bounds use the CAST (entities with `EntityInfo`, else `EntityGuid`) — scenery and the scenario camera entity (Z 120+) would otherwise throw the frame off. The studio for types is `test-move` (no terrain). The unit cards (`Units.Labels`, a toggled gizmo row) ARE filmed when on — so `POST /film/shot {spec:{eye, target, layers:{}}}` applies the shot's own layers through the director's one `MapLayerOverride` (a transient clean start: the scene rows only; `DELETE /film/shot` clears it; never the user's file) and the script sends it (measured: `layers:{}` alone suffices). A type is framed by its REAL size: `PhysicsCollider.Height` + `VehicleParams.Length/Width` of the spawned entity (a Pedestrian is 1.8 m), a low pitch (-15 deg), so it fills ~60% of the tile height; a type's eye is IN FRONT of it, 30 degrees off its heading (measured: identity rotation faces +X). A scenario is framed on its FIRST cast entity and the cast within 30 m of it (all of the cast if that is one entity and the rest are within 60 m), the bounds have a minimum radius and are fitted to the tile width; a lone figure or pair is shot lower (-28 degrees) from the side of the rest of the cast (a camera behind a house frames its wall).

## 2j. The ENTITY THUMBNAIL ATLAS — embedded in the executable; scenarios a small JPEG — CE-4271 *(coordinator, `2026-11-06`; build-state: BUILT — see "As built" below; owner: ui)*

🔒 User, `2026-11-06`: *"how to make them part of the executable, meaning to avoid distributing them as hundreds small PNG files. Maybe
something like Icon Atlas, but with larger icons … It should also allow adding new entities later by simply adding new thumbnails into the
atlas … we will need some kind of mapping coming together with the atlas, which maps the name into the atlas coordinates"* — then, on the
leans: *"ok jpeg, approve all three leans, write the design. No atlas for scenarios, Small JPEG is exactly right. Entity thumbnails atlas to
Git, and a documented way maybe with some  script or http support built in the apps that to add a new entity type into that."* (R-4117)

⭐ **Changes §2i in two places only:** the entity pictures move from 75 loose PNGs on the NAS into JPEG atlas pages **committed to git and
embedded** (a named exception to *"no screenshots in git"*, R-4117); a scenario's generated still becomes a small `preview.jpg` **committed beside its `scenario.json`** (R-4117, amended the same day). Capture
(§2i's `scripts/thumbnails.py`) and the resolve order ①–③ are unchanged.

### INVENTORY (`2026-11-06`)

| query | total | what it found |
|---|---|---|
| `search_graph name_pattern=".*(Atlas\|Thumbnail).*" label=Class` | **4** | `IconAtlas` (Fdp.Presentation, the silk grid: one texture, square cells, `"a1"` coordinates → UV), `EmbeddedAtlasResources` (reads an embedded image), `IconAtlasAdapter` (GizmoMap), `IconAtlasTests` |
| grep `ImageKey` / `PickerImage` | 1 cache, 3 draw sites | `PickerImageCache` (LRU, per-frame load budget, unloads on eviction); `GridLayout.cs:189`, `:297`; `PickerPaneContent.cs:28` — all draw the WHOLE texture (UV 0..1) |
| grep `SilkIconProvider` | name → cell map | `SilkIconProvider(IconAtlas, IReadOnlyDictionary<string,string> cellMap)` → `IconHandle(texture, w, h, uv0, uv1)` — ⭐ the name → cell idea already works for icons |
| grep `preview.png` | 2 readers | `ScenarioPaneFacts.cs:75`, `AssetPickerLauncher.cs:121` |
| raylib's JPEG decoder | present | `strings` on Raylib-cs 7.0.2's `libraylib.so` and `raylib.dll`: `JFIF`, `bad huffman code`, `.jpg` (decode only is needed — the packer is Python) |

📐 **Measured on the 75 entity pictures of `2026-11-05`:** 75 loose 512 × 288 PNGs = **7.6 MB** · 2 pages of 320 × 180 cells as PNG = 3.6 MB ·
⭐ **as JPEG q85 = 0.54 MB**. A tile is at most 320 px wide (`PickerState.MaxTileWidth`), so a 320 × 180 cell is drawn 1:1 at the largest.

### The classes

```mermaid
classDiagram
  direction LR
  class IconAtlas { <<existing, Fdp.Presentation>> +TextureId +GetUvCoordinates(cell) +GetUvForRect(x,y,w,h) NEW }
  class AtlasIndex { <<NEW, Fdp.Presentation, pure>> +Cell(w,h) +Pages +Parse(json) +Contains(name) +TryGet(name, page, rect) }
  class EmbeddedAtlasResources { <<existing>> +Read(resourceName) }
  class ThumbnailAtlas { <<NEW, Hrot.Presentation>> +Shared +Contains(name) +TryGetImage(name) PickerImage }
  class ThumbnailMap { <<existing>> +Resolve(explicit, dis, typeName) key }
  class PickerImage { <<existing record struct>> Texture Width Height +Uv0 +Uv1 NEW }
  class PickerImageCache { <<existing>> +resident lookup NEW +TryGet(key) }
  class GridLayout { <<existing>> draws with Uv0 Uv1 }
  class PickerPaneContent { <<existing>> draws with Uv0 Uv1 }
  class EntityAuthoring { <<existing>> +CreatePickers() wires resident }
  class ScenarioPaneFacts { <<existing>> preview.jpg then preview.png }
  class thumbnails_py { <<existing script>> --pack --add-image --atlas-list --atlas-remove NEW }
  ThumbnailAtlas --> AtlasIndex : parses the embedded index
  ThumbnailAtlas --> EmbeddedAtlasResources : page bytes
  ThumbnailAtlas --> "1..*" IconAtlas : one per page, uploaded on first use
  ThumbnailMap --> ThumbnailAtlas : Contains(stem) — no GPU
  EntityAuthoring --> PickerImageCache : resident = ThumbnailAtlas.TryGetImage
  PickerImageCache --> PickerImage
  GridLayout --> PickerImageCache
  PickerPaneContent --> PickerImageCache
  thumbnails_py ..> AtlasIndex : writes the same JSON
```
*What the picture shows that prose hid: no second atlas class — a page IS an `IconAtlas`, and the only new UV math is a rectangle lookup on
it; the index is pure (no GPU), so `ThumbnailMap` can ask "is it in the atlas?" on any thread; the cache gains a RESIDENT path, because an
atlas page is shared by 66 pictures and must never be unloaded by the LRU.*

### The files — one atlas, `entities`

| file (in git, embedded by a wildcard `EmbeddedResource` so a new page needs no `.csproj` edit) | content |
|---|---|
| `Hrot/Engine/Hrot.Presentation/Thumbnails/entities.atlas.json` | `{ "version": 1, "cell": [320, 180], "page": [2048, 2048], "pages": ["entities-0.jpg", …], "items": { "<stem>": [page, col, row], … } }` — keys sorted, so a diff shows exactly the names added |
| `…/Thumbnails/entities-<n>.jpg` | 2048 × 2048, JPEG q85, 6 × 11 = **66 cells**; an empty cell is black |

⭐ **Seeded `2026-11-06` (coordinator):** the 75 pictures of `2026-11-05` are packed in this format and committed (`entities-0.jpg`, `entities-1.jpg`, `entities.atlas.json`; slots in sorted stem order) — the packer extends them, nothing is re-shot.

⭐ **The index is NOT a user-facing file** (user, `2026-11-06`: *"keep JSON, Embed it in the executable."*): it is a source file in git, compiled in as an embedded resource with the pages, written only by `thumbnails.py`; ⛔ nothing reads an index or a page from disk or the NAS at run time, and there is no override file. (The only on-disk layer is ③, the loose `generated/<stem>.png`.)

⭐ `<stem>` = `ThumbnailMap.GeneratedFileName(typeName)` — the SAME name the loose `generated/<stem>.png` has, so nothing about how a type
finds its picture changes. ⭐ **Fixed cells, not tight packing**: a name keeps its slot forever; adding takes the next free slot (or opens a
page); only a page whose pixels changed is re-encoded, so adding one type rewrites one ~270 KB file.

### Resolving and drawing a picture

```mermaid
sequenceDiagram
  participant Cat as EntityTypeCatalog
  participant Map as ThumbnailMap
  participant Atl as ThumbnailAtlas
  participant Grid as GridLayout (render thread)
  participant Cache as PickerImageCache
  Cat->>Map: Resolve(explicit, dis, typeName)
  Note over Map: ① explicit file → ② map.json mask → ③ loose generated/<stem>.png (a path)
  Map->>Atl: ④ NEW Contains(stem)
  Atl-->>Map: true
  Map-->>Cat: key "atlas:entities/<stem>" (else null ⇒ glyph)
  Grid->>Cache: TryGet(key)
  Cache->>Atl: resident lookup TryGetImage(stem) — no load budget, not in the LRU
  Note over Atl: first use of the page: LoadImageFromMemory(".jpg") → LoadTextureFromImage → bilinear → new IconAtlas(page)
  Atl-->>Cache: PickerImage(page texture, 320, 180, uv0, uv1)
  Cache-->>Grid: image
  Grid->>Grid: AddImage(texture, p0, p1, uv0, uv1)
```
*What it shows: the loose file (③) still wins over the atlas (④) — that is how a new picture shows at once, before anyone rebuilds; and a
page is uploaded once, lazily, on the render thread, then shared — a scroll over every type costs at most two texture uploads.*

| ⭐ decision | why |
|---|---|
| resolve order ① explicit → ② `map.json` → ③ loose `generated/<stem>.png` → ④ **atlas** → glyph | R-132: a hand-made picture always wins; ③ before ④ so a fresh capture or a replaced picture shows without a rebuild |
| an atlas key is `atlas:entities/<stem>`; a file key stays a path | the picker's `ImageKey` is a string already — the key, not a new field, says where the picture lives |
| `PickerImage` gains `Uv0`/`Uv1`; a whole-file image is `(0,0)–(1,1)` | the same shape as `IconHandle`; the three draw sites pass them (today they hard-code 0..1) |
| the cache's NEW **resident** lookup is consulted first: no load budget, never evicted, never unloaded | ⛔ an LRU eviction of one picture would unload the page texture the other 65 share |
| pages are uploaded on first use, kept for the process | ≤ 2 textures of 16 MB GPU each; the hot path allocates nothing after the first frame (R-2084) |
| `ThumbnailAtlas.Shared` is built once from the embedded index; `GalleryData.Shipped()` and `CreatePickers()` both PASS it | ⛔ the silent-default pattern: a `ThumbnailMap` built without it resolves nothing from the atlas and looks fine — a forwarding rail per caller |
| ⛔ no runtime writing of the atlas | the atlas is a build input in git; the running app only reads it |

### Adding a new entity type's picture — the documented way

```mermaid
sequenceDiagram
  actor Dev as developer
  participant Py as scripts/thumbnails.py
  participant Ed as running editor (HTTP)
  participant NAS as NAS generated/
  participant Repo as Thumbnails/ in git
  Dev->>Py: --types <TypeName> --pack
  Py->>Ed: existing routes: /scenario/load/edit, /entities/spawn, /film/shot, /film/capture (§2i)
  Ed-->>NAS: generated/<stem>.png — the picker shows it at once (step ③)
  Py->>Repo: pack: slot of <stem> (kept, or the next free), re-encode that page, update the index
  Dev->>Repo: commit the changed page + index, rebuild ⇒ embedded (step ④)
```
*What it shows: one command, against a running editor, over routes that already exist — no new app route and no second packer.*

| command | what it does |
|---|---|
| `python scripts/thumbnails.py --types <TypeName> --pack` | capture the type (§2i, needs a running editor) **and** pack it into the atlas |
| `python scripts/thumbnails.py --add-image <file> --name <TypeName>` | a hand-made or downloaded picture: centre-crop to 16:9, scale to 320 × 180, pack — no editor needed |
| `python scripts/thumbnails.py --pack` | fold every loose `generated/*.png` on the NAS into the atlas (a name already in it is replaced in its slot) |
| `python scripts/thumbnails.py --atlas-list` · `--atlas-remove <TypeName>` | list stems with page/col/row; free a slot (the cell is blacked, the slot reused by the next add) |

⭐ The packer lives ONLY in `thumbnails.py` (PIL — the script already needs it for the crop); ⛔ no C# encoder. ⭐ The RUNBOOK section
"thumbnails" carries these commands for Windows (`py -3` and the NAS root `C:\FDP_Temp\shared`). ⚖️ **HTTP in the apps — lean: none new.**
The capture already runs over the editor's HTTP; the one gap is a RUNNING editor seeing a picture just written: ⚠ **measure first** whether
the Add Entity picker re-resolves `EntityTypeCatalog` on open and whether a remembered failure in `PickerImageCache` hides the new file —
only if it does, add `POST /thumbnails/reload` (re-resolve + `Images.Invalidate`), nothing more.

### Scenarios — a small JPEG beside `scenario.json`, IN GIT, no atlas

🔒 User, `2026-11-06`: *"The thumbnails for the scenarios can of course be saved to the Git next to where the scenario JSONs are located. They do
not change much. And the same applies to the entity atlas textures. Just we need to make sure that the orchestrator deploys those scenario JPEGs
together with the scenarios."* ⭐ **SUPERSEDES** this section's first version (*"scenario stills stay out of git"*, written the same day).

| ⭐ decision | why / measured |
|---|---|
| `scenarios/<name>/preview.jpg`, **320 × 180, q85**, committed beside `scenario.json` — ⭐ **seeded `2026-11-06`: all 127 scenarios** (1.1 MB in total) | 🔒 the user; a scenario folder is what people copy — its picture travels with it |
| `thumbnails.py --scenarios` writes into the REPOSITORY folder and skips a scenario that already has a `preview.jpg` / `preview.png`, unless `--force` | a committed picture is the source; re-shooting one is deliberate |
| readers (`ScenarioPaneFacts.cs:75`, `AssetPickerLauncher.cs:121`) look for `preview.jpg`, then `preview.png` | a hand-made `.png` still works |
| ✅ **it deploys with the scenario — measured, no code change needed:** ① a dev start seeds it to the NAS — `ContentSeed.SeedTreeFrom` copies every file of a curated scenario folder (`ContentSeed.cs`, `CopyTree`); ② a load's prefetch delivers it to every node's staging — `StorageGatewayModule.PrefetchScenarioCoreAsync` sends EVERY top-level file (`Directory.GetFiles(sourceDir)`), and the terrain-name check reads only `*.json` (`CheckTerrainNameConsensus`), so a JPEG is safe; ③ an exercise's snapshot copies the whole folder (`CopyScenarioFiles`); ④ a distributed save rewrites only `scenario.json` (+ `foreign/`) in place (`StorageProcessManager`), so the picture survives a save | ⚠ ② sends ~7 KB per node per load that only the editor's picker reads — accepted (one file, skipped when the node already holds it: same length + mtime) |
| ⚠ a scenario SAVED AS a new name starts with no picture | the next `--scenarios` run fills it; not built now |

### Acceptance (rails in the picker's and the presentation's suites)

`AtlasIndex` parses / rejects a malformed index; `IconAtlas.GetUvForRect` math · `ThumbnailMap` step ④ and that ③ wins over ④ · the
resident path: no budget used, never unloaded on eviction · a forwarding rail per production caller of `ThumbnailAtlas.Shared` · a
`…FrameRail` under `xvfb-run -a` that a tile draws its own cell (not the page) · `thumbnails.py --add-image` round-trip: the index names the
stem, the page pixel at its cell matches · the shipped atlas holds the 75 pictures of `2026-11-05` (A-10C and Car still excluded) ·
scenario pane shows `preview.jpg`.

⛔ **Rejected:** PNG pages (3.6 MB vs 0.54 MB on photographic renders, no alpha needed) · WebP (raylib cannot decode it) · a page per
gallery group (groups are display data in `groups.json` — regrouping would move pictures) · tight rectangle packing (one add reshuffles
every page) · fetching the pages from the NAS at build time (a build depending on a share) · a C# packer behind an HTTP route (a second
encoder; the app never writes build inputs) · an atlas for scenarios (user) · scenario stills only on the NAS (superseded by the user the same day: they go in git).

### §2j AS BUILT (ui, `2026-11-06`, CE-4271) — the design above holds; deviations and measurements

| # | as built | vs the design |
|---|---|---|
| ① | `AtlasIndex` (Fdp.Presentation, pure; refuses a bad version/size/out-of-range cell/two names in one cell) · `IconAtlas.GetUvForRect` · `EmbeddedAtlasResources.TryRead` · `ThumbnailAtlas` (Hrot.Presentation; `Shared`, `TryGetImage` resident lookup, a page uploaded once, a failed page remembered) · `PickerImage.Uv0/Uv1` · `PickerImageCache.Resident` · the 3 draw sites pass the UVs · `ThumbnailMap` step ④ · `GalleryData.ShippedOver` + `CreatePickers` pass `ThumbnailAtlas.Shared` | as designed; the wildcard `EmbeddedResource` (`Thumbnails\*.jpg;*.atlas.json`, logical name `Thumbnails/<file>`) is in `Hrot.Presentation.csproj` |
| ② | `thumbnails.py --pack / --add-image F --name T / --atlas-list / --atlas-remove T / --atlas-dir`; it READS the shipped index and extends it: a stem keeps its slot, only a page whose cell changed (mean abs diff > 6 — JPEG round trips are not bit exact) is re-encoded, the index is rewritten only when its text changed | added: `--atlas-dir` (tests use a temp copy, never the shipped paths); no `--types` re-shoot was done |
| ③ | `--scenarios` writes the REPOSITORY `scenarios/<name>/preview.jpg` (320x180 q85), skips a scenario with a `preview.jpg`/`.png` unless `--force`; no NAS writing, no deleting | as the amended design. ⭐ **deviation (smaller):** both readers (`ScenarioPaneFacts`, `AssetPickerLauncher`) already shared ONE function, `ScenarioPaneFacts.PreviewOf`, so one edit (`.jpg` then `.png`) covers both |
| ④ | **measured: no `POST /thumbnails/reload` needed.** The catalogue is re-resolved on every picker open (`RequestFor` → `BuildGalleryRequest` → `EntityTypeCatalog.Build` → `ThumbnailMap.Resolve` with `File.Exists`), and a not-yet-existing file never became a key, so the cache holds no remembered failure | ⚠ a file REPLACED at the same path keeps its cached texture until restart (the picker keys by path) |
| size | shipped atlas 0.55 MB: `entities-0.jpg` 66 cells, `entities-1.jpg` 9 cells | matches the 0.54 MB estimate |

⭐ **Rails:** `IconAtlasTests` (UV rectangle, index lookup, 8 malformed rows) · `PickerExtensionsTests` (resident: no budget, never evicted/unloaded) · `EntityTypeCatalogTests` (step ④ after ③ and through the mask; `ThumbnailAtlas` uploads a page once, serves the cell UV and allocates 0 bytes afterwards; `CE4271_EveryProductionCaller_PassesTheSharedAtlas`; the SHIPPED atlas round trip: 75 sorted stems, slot == position, embedded JPEG pages < 1 MB) · `AddEntityActionTests` (④) · `ThumbnailAtlasTileFrameRail` (xvfb: a tile draws its own cell, 0 px of the page background) · `AssetPickerLauncherTests` (`preview.jpg` then `.png`) · `StorageGatewayTests` (a `preview.jpg` prefetches and lands in the node's staging) · `scripts/test_thumbnails_atlas.py` (packer: round trip, slot kept, only the changed page re-encoded, sorted keys, slot reuse, page overflow, `..` refused).
🔴 **Red-proofs:** whole-page UVs ⇒ the atlas rail and the frame rail red · step ④ before ③ ⇒ the order rail red · `resident:` dropped from `CreatePickers` ⇒ the forwarding rail red.
⚠ ~~**Not done:** CE-4273 (Car drives off between the two captures; the hold-still belongs in the script) — left open.~~ ⭐ **U-12 (ui `2026-11-08`) — the script half is built:** `thumbnails.py` `hold_still` (order cancelled, `SimVelocity` zeroed, pose back at the spawn x, y — BEFORE the entity is framed and shot) and `wait_gone` (steps until the entity is really gone before the empty-view shot, not a fixed 3 steps); rail `scripts/test_thumbnails_hold_still.py` (a fake debug API). ~~⚠ The Car's picture itself still needs a run against a live editor~~ ⭐ **DONE (ui `2026-11-09`, Next_2 A-10) — the Car is in the atlas (page 1, col 3, row 1), captured headless (`xvfb-run`, the script's own launch). 📐 Measured: the Car (8806) does NOT drive off — it is `Obstacle_Car`, a STATIC OBSTACLE (`StaticObstacle` + `ObstacleShape`, terrain baked into the world). The ground is re-made round it, so the shot with it and the shot without it differ in a band across the whole frame; the crop read that as "runs off the view", zoomed out four times and packed a speck.** Fix in the script, not the type: for a subject carrying `StaticObstacle` the crop counts only the subject's own projected box, padded by 25 % (`project_box_px`, `crop_to_drawn(within=…)`). Every other subject is cropped as before. `entity_size` reads `ObstacleShape` (4.5 × 1.8 × 1.5 m, tighter than the collider radius). `hold_still` reads the GET's `[x, y, z]` position. Rails: `scripts/test_thumbnails_hold_still.py` (`CropWithinSubjectTests`, red-proven). ⚠ The packer writes its designed one-item-a-line index, so this first pack re-indented the seeded `entities.atlas.json` (one name added: `Car`).

## 2k. A UNIT WITH ITS MEN — *with its men* places the composite and its composition — CE-4953 *(backend, `2026-12-13`; build-state: BUILT; LC-25, tutorial T2; ui adds the toggle)*

⭐ **The planned *with crew* (G6) for an ECHELON composite** (a squad, …): placed from *Add Entity* it comes EMPTY (`NedTkbCatalog.cs:1789`,
`AutoCreateChildren = false`). ⇒ *with its men* asks the ONE creation tail (`CreateEntityRequestSystem`, R-145) to spawn one man per composition slot,
each **attached with his role and fire team**, laid out around the click — exactly as its step 5 already spawns a composite's CHILD blueprints
(`InitialUnitSubordinateIntent { CommanderNetworkId = the unit, Designation }`, same owner / init type / derived GUID), and as step 4c spawns a vehicle's
seat presets. 🔒 Handoff ruling: *"one spawn path — B-2's children through the placement's creation tail; ⛔ a second spawner."*

**INVENTORY** (graph `search_graph .*(MacroPreview|MacroLayout|SquadLayout|FormationLayout|PlaceComposite|CompositePlacement).*`; grep `TkbCompositionDef`,
`.Subordinates`, `AutoCreateChildren`, `InitialUnitSubordinateIntent`; ⚠ coverage not checkable): the tail's step 5 (`CreateEntityRequestSystem.cs` ~:503)
spawns `ChildBlueprints` (filled only when `AutoCreateChildren`, `NedTkbBuilder.cs:637`) at the parent's own transform, named *"<parent>-<n>"*;
`GenesisMaterializationSystem.cs:177` turns the intent into `UnitSubordinate` (+ roster, fire team). The slots are read by `StochasticUnitFill`
(unit resolution, `MemberRoles`, `PlayableBirth`) and the catalogue — so a real roster ALSO improves those (roles instead of 9 × Wingman).
⛔ Rejected path, measured first: the paste tool with a generated slice (`EntityClipboard.CopyScenario` + `ArmPaste`) — a second spawner (the handoff's ⛔).

```mermaid
classDiagram
  class TkbChildSlot { +TkbTypeId TkbType +int Count +TacticalDesignation Designation +FireTeam FireTeam ⭐ }
  class TkbCompositionDef { +IReadOnlyList~TkbChildSlot~ Subordinates +bool AutoCreateChildren }
  class MembersBirth { <<static ⭐ beside MacroBirth>> +string Mark(json) +(string, bool) Split(json) }
  class SpawnEntityCommand { +bool WithMembers ⭐ }
  class EntityCreationRequest { +bool WithMembers ⭐ +bool IsScenarioLoad }
  class EntityCreationRequestFlags { +WithMembers = 1 << 2 ⭐ +ScenarioLoad +Transient }
  class CreateEntityRequestSystem { step 5: children ⭐ + composition members when WithMembers }
  class CompositeMembers { <<static ⭐ pure>> +List~Member~ Of(TkbCompositionDef, parentName) · layout · names }
  class GenesisMaterializationSystem { InitialUnitSubordinateIntent → UnitSubordinate }
  TkbCompositionDef *-- TkbChildSlot
  MembersBirth ..> SpawnEntityCommand : ArmPlacement sets
  SpawnEntityCommand ..> EntityCreationRequest : ScenarioSpawnAdapter.Request
  EntityCreationRequest ..> EntityCreationRequestFlags : forwarded (egress / ingress)
  CreateEntityRequestSystem ..> CompositeMembers
  CompositeMembers ..> TkbCompositionDef
  CreateEntityRequestSystem ..> GenesisMaterializationSystem : InitialUnitSubordinateIntent
```
*What the picture shows that prose hid:* no new spawner — the flag rides the existing affordance and wire, and the members are step 5's children
from a second source (the composition slots), so ownership, init type, transience and GUID derivation are the children's by construction.

```mermaid
sequenceDiagram
  participant UI as Add Entity (ui toggle "with its men")
  participant A as ScenarioSpawnAdapter.ArmPlacement
  participant T as CreateEntityRequestSystem (creating node)
  participant M as CompositeMembers
  participant G as GenesisMaterializationSystem
  UI->>A: pending JSON marked (MembersBirth.Mark)
  A->>A: Split ⇒ cmd.WithMembers = true
  A->>T: EntityCreationRequest { WithMembers } (forwarded: Flags bit 2)
  T->>T: spawn the squad (as today)
  T->>M: Of(composition, "Squad 1")
  M-->>T: 10 members: type, designation, fire team, name, offset
  T->>T: one SpawnEntityCommand each (step 5's shape), at click + offset·heading
  T->>G: each carries InitialUnitSubordinateIntent { the squad, role, team }
  G-->>G: UnitSubordinate + roster
```

| ⭐ decision | lean (built) | why / rejected |
|---|---|---|
| K-1 the path | the creation tail's step 5, fed the composition slots when the request says `WithMembers` (and the template makes no child blueprints, and it is not a scenario load) | 🔒 the handoff; ⛔ the paste tool (a second spawner); ⛔ `AutoCreateChildren = true` (every squad from any source would arrive with men, and a scenario load already holds them) |
| K-2 the roster (`Unit_InfantrySquad`) | Squad Leader (Officer 201) + team A and team B, each: Team Leader (Rifleman 200), Automatic Rifleman (207), Grenadier (⭐ **216** — the US grenadier, CE-4987; ⛔ SUPERSEDED: the urban 2004, a different body), Rifleman (200, Wingman) — **10 men** | the plays read these roles (`SquadSensing` the team leader, `SquadRoles` the AR as support, `MemberRoles` CE-4951); ⛔ 1 + 9 Wingman |
| K-3 the layout | the leader 2 m ahead of the click; team A a column 3 m left, team B 3 m right, 3 m apart, turned by the placement's heading | readable; the plays re-form it once time runs. ⛔ all on one spot (step 5 today) |
| K-4 names | *"<unit> Leader"*, *"<unit> A Team Leader"*, *"<unit> A Automatic Rifleman"*, *"<unit> A Grenadier"*, *"<unit> A Rifleman"* … | the ORBAT and the Brain tab name them; ⛔ *"Squad 1-7"* |
| K-5 the carrier | `MembersBirth` in the pending JSON (as `MacroBirth`) → `SpawnEntityCommand.WithMembers` → `EntityCreationRequest.WithMembers` → wire `Flags` bit 2 | the existing per-placement carrier and the field the wire keeps for per-request booleans; ⛔ a marker component (would be created on the entity) |
| K-6 save / reload | nothing new: the men are ordinary entities with `UnitSubordinate` (the save keeps it); a reload is a scenario load ⇒ no second set of men | — |

⭐ **CE-15029** *(drone, `2026-12-27`, tutorial T82)* — *on the ground* / *on a deck* for an AIRCRAFT means on its gear (`SpawnLevels.Apply` + `FlightGround.RestHeightOf`): it was born with its reference point on the
surface, a jet 1.75 m too low. ⭐ **CE-15026** — `AssetPickerLauncher.Open` refreshes the scenarios first (`IAssetCatalog.Refresh`): one saved since the start is in *Load Scenario* at once.

### 2k.1 AS BUILT *(backend, `2026-12-13`, CE-4953 — the diagrams above are TRUE as built, with the deviations below)*

| ⭐ | as built |
|---|---|
| carrier | `MembersBirth` (`Hrot.Presentation/AddEntity/MembersBirth.cs`, key `$members`) → `SpawnEntityCommand.WithMembers` → `EntityCreationRequest.WithMembers` (`RequestEntityCreation(…, withMembers)`) → wire `Flags` bit 2 (`EntityCreationRequestFlags.WithMembers`, `IsWithMembers`, `Encode(…, withMembers)`; ingress in `NedCgfEntityLifecycleAdapters`) |
| the tail | `CreateEntityRequestSystem` step 5's loop body is ONE private method, `SpawnChild`, called by step 5 (child blueprints) and by new step 5b (the composition's men, `else if` of step 5: `WithMembers && !IsScenarioLoad` + a `TkbCompositionDef` + no child blueprints). Nothing else of step 5 changed (the tank platoon rail is unchanged) |
| pure layout | `CompositeMembers.Of(comp, parentName)` (`Hrot.Core/MapDefinitions/Tkb/CompositeMembers.cs`); the tail turns each body-frame offset by the unit's rotation and adds it to the unit's position |
| roster | `TkbChildSlot.FireTeam` (carried through `Build()`); `Unit_InfantrySquad` = `Infantry_Officer` (SquadLeader) + per team A / B: `Infantry_Rifleman` TeamLeader, `Infantry_AutomaticRifleman`, `TkbGrenadier` (2004) Grenadier, `Infantry_Rifleman` Wingman. `AutoCreateChildren` stays `false` |
| ⭐ one body — `CE-4987` *(backend, `2026-12-16`)* | the grenadier slot is `Infantry_Grenadier` (216, *"Rifleman (grenadier)"*): the `MachineGunner` body (the rifleman's health, 500 m vision, DIS 3.1.225.1) with the carbine on mount 0 and hand grenades on mount 1 (`HandGrenades()`: M67 entry 0 + smoke entry 1 — the urban Grenadier's count / throw speed / range, read from `UrbanCombatTkbCatalog`, not copied). ⛔ SUPERSEDED: `TkbGrenadier` 2004 (urban: health 100, vision 150 m, DIS 3.1.0.1 — 📐 measured in tutorial T4b). Its picker photo is the rifleman's (the same model). Rail `StochasticUnitFillTests.CE4987_ASquad_IsOneBody_TheGrenadierOnlyAddsGrenades` (red-proved) |

| ⛔ deviation | why |
|---|---|
| ⭐ **9 men, not 10** | K-2's own list is 1 leader + 2 teams × 4 = **9**; the text said "10 men" (the old roster was 1 + 9 = 10 soldiers). Built to the LIST. ⇒ a stochastic platoon of 3 squads flattens to **27** slots, not 30 (`StochasticUnitFillTests` updated to the new roster) |
| ⭐ **"ahead" is the body +X, not +Y** | the body frame's forward is +X (`WorldRotation`: body-forward +X, yaw 0 = east); the handoff's "+Y in the unit's frame" is the MAP's north when the unit faces north (the placement default). Left of the unit is body +Y. K-3 as drawn (leader 2 m ahead, A left, B right, 3 m apart) holds at every heading; team columns run BACK from the team leader (who stands level with the unit) |
| names | K-4 exactly; a slot with `Count > 1` and no team numbers its men (*"P Member 1"*) so generic composites get unique names too |

## 3. Diagrams

```mermaid
classDiagram
    direction LR
    class CanvasMenuUpdateSystem { <<Hrot.Presentation, existing>> + Add Entity submenu (4 items) }
    class AddEntityAction { <<Hrot.Presentation, NEW>> side or graphics: open picker, arm tool }
    class SpawnerPanel { <<existing>> combo replaced by picker NEW }
    class OrbatPanel_ExCon { <<existing>> unit combo replaced by picker NEW }
    class MiniExConPanel_IG { <<existing>> type number replaced by picker NEW }
    class EntityTypeCatalog { <<Hrot.Presentation, NEW>> TKB + graphics to PickerEntry; filter by HasSide }
    class PlacementToolRegistry { <<Hrot.Presentation, NEW>> tkbType to Point/Area/Route/Zone, HasSide }
    class DisNameTable { <<Hrot.Core, NEW, data>> }
    class EntityIconLibrary { <<Hrot.Presentation, NEW>> IIconProvider entity/IconName }
    class PickerRegistry { <<NodeEditor.UI, existing>> OpenPicker }
    class PickerTreeBuilder { <<existing>> + fold single-child chains NEW }
    class TreeLayout { <<existing>> + preview pane NEW }
    class ISpawnController { <<existing>> StartPlacementMode / Area / Route / Zone }
    class EntityPlacementGizmo { <<existing>> + always-multi, OnGround, north, named ghost NEW }
    class PointSequenceGizmo { <<existing>> area/route/zone tools }
    class EntityCreation { <<Hrot.Common, existing>> RequestEntityCreation }
    class ITkbDatabase { <<existing>> }
    class TerrainWorld { <<Fdp.Toolkits, existing>> SurfaceZ }
    CanvasMenuUpdateSystem --> AddEntityAction
    AddEntityAction --> PickerRegistry
    SpawnerPanel --> PickerRegistry
    OrbatPanel_ExCon --> PickerRegistry
    MiniExConPanel_IG --> PickerRegistry
    AddEntityAction --> EntityTypeCatalog
    SpawnerPanel --> EntityTypeCatalog
    EntityTypeCatalog --> ITkbDatabase
    EntityTypeCatalog --> PlacementToolRegistry
    EntityTypeCatalog --> DisNameTable
    AddEntityAction --> PlacementToolRegistry : which tool
    AddEntityAction --> ISpawnController : arm
    SpawnerPanel --> ISpawnController : arm
    ISpawnController --> EntityPlacementGizmo
    ISpawnController --> PointSequenceGizmo
    EntityPlacementGizmo --> TerrainWorld
    EntityPlacementGizmo --> EntityCreation : on drop
    PickerRegistry --> PickerTreeBuilder
    PickerRegistry --> TreeLayout
    TreeLayout ..> EntityIconLibrary : IIconProvider
```
*What it shows:* every entry point — the map menu and the three panels — ends in the same two calls: the picker, then
`ISpawnController` to arm the tool the type needs. Nothing creates an entity except the tool's drop.

```mermaid
sequenceDiagram
    actor U as Operator
    participant M as Map menu
    participant A as AddEntityAction
    participant P as PickerWindow
    participant R as PlacementToolRegistry
    participant S as ISpawnController
    participant T as EntityPlacementGizmo
    participant C as EntityCreation
    U->>M: right-click empty map, Add Entity > Hostile...
    M->>A: action 202 (Hostile)
    A->>P: OpenPicker(Tree, side-bearing types, at mouse)
    U->>P: types "t72", Enter
    P-->>A: T-72
    A->>R: tool for T-72?
    R-->>A: Point
    A->>S: StartPlacementMode(T-72, side Hostile)
    S->>T: arm (ghost: icon + name)
    U->>T: click
    T->>C: RequestEntityCreation(T-72, OnGround, facing north)
    Note over T: stays armed (always-multi)
    U->>T: click
    T->>C: RequestEntityCreation(...)
    U->>T: right-click or Esc
    Note over T: ends
```
*What it shows:* the clicked point plays no part; the tool owns placement. A `Map Graphics…` pick of *Area* takes the
same path to `StartAreaAuthoringMode` instead.

```mermaid
graph TD
    subgraph Editor and CGF
      CMU[CanvasMenuUpdateSystem<br/>each frame]
      SP[SpawnerPanel<br/>window, each frame]
      REG[PickerRegistry.DrawFrame<br/>AiEditorAdapterBundle, each frame]
      SSA[ScenarioSpawnAdapter<br/>arms tools]
    end
    subgraph ExCon
      XSP[SpawnerPanel + ORBAT New Unit]
      XREG[PickerRegistry NEW in S4]
      XCMD[CMD_PLACE_ENTITY to IG]
    end
    subgraph IG
      MINI[MiniExConPanel]
      IREG[PickerRegistry NEW in S4]
      MCC[MapCommandController places]
    end
    SH[SimHostSpawnPanel: VehicleClass, unchanged]:::dead
    RB[ReplayBrowser: read-only]:::dead
    CMU --> REG
    SP --> REG
    REG --> SSA
    XSP --> XREG --> XCMD --> MCC
    MINI --> IREG --> MCC
    classDef dead fill:#eee,stroke:#999,color:#777
```
*What it shows:* which host runs which piece each frame. ExCon and IG have no `PickerRegistry` today — S4 adds one;
ExCon's placement still happens on IG through its existing command. Grey boxes are panels that stay as they are: SimHost's VehicleClass roamer panel (SimHost itself now gets the picker through the map menu — §5 S3 as built); the ReplayBrowser is read-only.

#### S2 engine half — the birth-height path *(as built, backend `2026-10-07`)*

```mermaid
classDiagram
    direction LR
    class SpawnHeight { <<Fdp.Toolkits NetworkSpawning, NEW>> Mode, Level; Apply(levelZ, sentZ); FromWire(mode, level) }
    class SpawnHeightMode { <<enum, NEW>> Absolute=0, OnLevel=1, AboveLevel=2 }
    class EntityCreation { <<Hrot.Common, existing>> RequestEntityCreation(+ spawnHeight NEW) }
    class EntityCreationRequest { <<Hrot.Core, existing>> + SpawnHeight? NEW }
    class CreateEntityRequest_topic { <<NED wire, existing>> + byte SpawnHeightMode, short SpawnLevel NEW }
    class NedEntityCreationRequestEgress { <<existing>> writes the two fields NEW }
    class SpawnEntityCommandEgressTranslator { <<existing>> writes the two fields NEW }
    class NedCgfEntityLifecycleAdapters { <<ingress, existing>> FromWire NEW }
    class CreateEntityRequestSystem { <<Hrot.Common, existing>> copies to parent + TKB children NEW }
    class SpawnEntityCommand { <<bus event, existing>> + SpawnHeight? NEW }
    class NetworkSpawningSystem { <<Fdp.Toolkits, existing>> step 8b resolves NEW }
    class TerrainWorld { <<Fdp.Toolkits, existing>> + SurfacesAt, ResolveLevel NEW }
    SpawnHeight --> SpawnHeightMode
    EntityCreation --> EntityCreationRequest : enqueue
    EntityCreationRequest --> NedEntityCreationRequestEgress : addressed elsewhere
    NedEntityCreationRequestEgress --> CreateEntityRequest_topic
    SpawnEntityCommandEgressTranslator --> CreateEntityRequest_topic
    CreateEntityRequest_topic --> NedCgfEntityLifecycleAdapters
    NedCgfEntityLifecycleAdapters --> EntityCreationRequest
    EntityCreationRequest --> CreateEntityRequestSystem : serviced locally
    CreateEntityRequestSystem --> SpawnEntityCommand : publish
    SpawnEntityCommand --> NetworkSpawningSystem
    NetworkSpawningSystem --> TerrainWorld : ResolveLevel
```
*What it shows:* there is ONE resolution point (`NetworkSpawningSystem`, after every component override, so a transform
carried in `InitialComponents` is resolved too) and every route reaches it, including the eleven direct
`SpawnEntityCommand` publishers, which set the field themselves. `TerrainWorld.ResolveLevel` is the same call the
placement ghost uses (S2 UI half). Every other `CreateEntityRequest` writer (IG adapter, ExCon writers, translation
helper) leaves the fields 0 = `Absolute` = today.

```mermaid
sequenceDiagram
    participant T as Placement tool (ui, S2)
    participant C as EntityCreation
    participant Q as CreateEntityRequestSystem
    participant N as NetworkSpawningSystem
    participant W as TerrainWorld
    T->>C: RequestEntityCreation(type, (x,y,z), spawnHeight: OnLevel 0)
    C->>Q: EntityCreationRequest { SpawnHeight }
    Q->>N: SpawnEntityCommand { InitialTransform, SpawnHeight } (parent, then each child)
    N->>N: apply template, transform, InitialComponents
    N->>W: ResolveLevel(x, y, 0)
    W-->>N: GroundZ (levels ascending, merged within 0.3 m)
    N->>N: Z = SpawnHeight.Apply(levelZ, sentZ), then SetComponent(SimTransform)
    Note over N: no TerrainWorld singleton, the sent Z stands
```
*What it shows:* the resolution happens on the CREATING node only; replicas take the owner's replicated Z, because no
ghost/replica ingress sets `SpawnEntityCommand.SpawnHeight`.

## 4. Open questions

None. *"Map symbol entities"* is answered by D2 (every tactical graphic + the named GeoPoint); multi-placement for area / route / zone
tools by D5 (single). Still open in §2f: the tile-size default.

## 5. Slices

| slice | content | depends |
|---|---|---|
| **S0 data** | DisType (with country) on the 15 built-in templates; JSON loader copies `TkbMaster.DisType`; `IconName`, `HideFromPalette`; `DisNameTable` | — |
| **S1 picker** | `EntityTypeCatalog` + `PlacementToolRegistry`; fold + preview pane + keywords; `Hrot.Presentation` → `NodeEditor.UI` | S0 |
| **S2 tool + level** | `EntityPlacementGizmo`: always-multi for physical types (right-click/Esc ends), north, icon+name ghost at the resolved level; `TerrainWorld.SurfacesAt`/`ResolveLevel`; `SpawnHeight` in the request, resolved by the creating node; drop → `RequestEntityCreation` | — |
| **S3 menu, every map host** | `Add Entity ▸ Friendly/Hostile/Neutral/Map Graphics`, installed by `MapInteractionPack` on Editor, CGF, IG (onto the shared adapter), SimHost; Stride mode 2 deferred → `CE-1030` | S1, S2 |
| **S4 panels** | `SpawnerPanel`, ExCon ORBAT *New Unit*, IG `MiniExConPanel` call the picker; ExCon + IG get a `PickerRegistry`; retire both hand-written catalogs | S1 |
| **S5 icons** | `EntityIconLibrary`, fallback glyphs, hand-made PNGs for the built-in types and graphics | S1 |

### ✅ S0 as built *(backend, `2026-10-07`)*

| item | as built |
|---|---|
| DIS text form | `DISEntityType.ToString()` / `TryParse` — `Kind.Domain.Country.Category.Subcategory.Specific.Extra`; fewer fields leave the rest 0 (`FDP/Engine/Fdp.Core/DISEntityType.cs`) |
| loader | `TkbDeserializer.ParseAndRegister` copies a non-empty `TkbMaster.DisType` into `template.DisType`; a malformed string throws `TkbFormatException` naming the file (like a missing `$guid`) |
| one value, two places | `NedTkbBuilder.WithDisType` also writes the master's `DisType` text, so `template.DisType` and `TkbMasterDto.DisType` cannot disagree on built-in types |
| built-in types | the **13 physical** types carry a country: 8 in `NedTkbCatalog` (T-72 = Russia 222, the rest United States 225) and the **5 urban** types (`UrbanCombatTkbCatalog`, which had DIS 0 before). Map graphics (Fire Line, Route, Area, Terrain Zone) stay DIS 0 — they group under *Map Graphics* (D2) |
| ⚠ HMMWV category | **6** (small wheeled utility vehicle, SISO-REF-010), was 3 (armored utility vehicle — wrong) |
| ⚠ side effect: map layers | the 5 urban types now have a non-zero DIS ⇒ `MapLayerRegistry` puts them in the **Ground** layer (and the car/APC in **Vehicles**) — before, DIS 0 kept them out of every DIS layer. Intended: they are land entities |
| icons | `VisualDefinitionDto.IconName` / `IgVisualDef.IconName`, copied by `WithVisual`; built-in names `m1_abrams`, `m2_bradley`, `hmmwv`, `t72`, `rifleman`, `tank_platoon`, `infantry_squad` (S5 draws the PNGs) |
| palette | `TkbMasterDto.HideFromPalette` (default false) |
| names | ⭐ *(CE-2138, R-280, `2026-10-12`)* `Hrot.Core.Tkb.DisNameTable` is built from the hard-coded `EntityClassTable` (a level name IS a class pinning exactly that level, e.g. `Tank = 1.1.*.1`) and `CountryTable`; the first build's embedded `DisNames.json` and its `EmbeddedResource` are deleted (D2b retired). `Path(dis)` unchanged = named `Kind › Domain › Country › Category`, 0 levels skipped, unknown numbers read `Category 7`; a golden (`EntityTypeCatalogTests.CE2138_*`) pins every built-in type's folder and every name the JSON held |
| rails | `TkbDeserializerTests.CE1017_*` (3) · `DisFilterTests.CE1017_DisText_*` · `NedTkbBuilderVisualTests.CE1017_*` (2) |

### ✅ S2 engine half as built *(backend, `2026-10-07`)* — the UI half (the tool, the ghost) is the ui lane's

| item | as built |
|---|---|
| shapes | exactly §2e: `SpawnHeightMode`/`SpawnHeight` in `Fdp.Toolkit.NetworkSpawning` (`FDP/Toolkits/Fdp.Toolkits/NetworkSpawning/SpawnHeight.cs`), `EntityCreationRequest.SpawnHeight`, `SpawnEntityCommand.SpawnHeight`, topic fields `SpawnHeightMode`/`SpawnLevel` (appended last) |
| the call the tool makes | `EntityCreation.RequestEntityCreation(…, spawnHeight: SpawnHeight.OnGround)` — a new LAST optional parameter, so no caller changes |
| levels | `TerrainWorld.SurfacesAt(x, y, out groundIndex)` / `ResolveLevel(x, y, level)`: ground is ALWAYS present and ALWAYS level 0; prism roofs and slab/ramp heights at (x, y) add levels; within `LevelMergeDistance` (0.3 m) of the ground ⇒ merged into level 0; any other close cluster stands at its **highest** member (decided while building — the design said only "merge"; the higher surface never puts an entity inside the thicker one) |
| resolution | `NetworkSpawningSystem` step 8b, AFTER `InitialTransform` and `InitialComponents`; only when the mode is not `Absolute`, the entity has a `SimTransform` and a `TerrainWorld` singleton is resident |
| ✅ §2e's "to verify" | no replica/ghost ingress sets the field: its only writers are `CreateEntityRequestSystem` (copying the request, both publish sites) and future direct creators. `NedCgfEntityLifecycleAdapters` is the topic's ONLY reader |
| rails | `TerrainWorldTests.CE1017_*` (2) · `SpawnSystemTests.CE1017_*` (3) · `CreateEntityRequestSystemTests.CE1017_*` (2) · `NedEntityCreationRequestEgressRails.CE1017_*` (wire round trip) · `SpawnEntityCommandEgressTranslatorTests.CE1017_*` · ⭐ integration: `Hrot.SimHost.Integration.Tests` `EntityCreationFlowTests.CE1017_*` (the real SimHost pipeline over a deck; 📌 its first version, inside a SOLID building, showed §2c live — level 0 resolved to the ground and the tank's motion model lifted it to the roof within five ticks) |
| ⚠ until `CE-1031` | inside a solid building footprint, level 0 places on the ground and a ground vehicle's motion model then lifts it to the roof (§2c) — unchanged here |

### ✅ S2 UI half as built *(ui, `2026-10-07`)*

| item | as built |
|---|---|
| always-multi | `ScenarioSpawnAdapter.ArmPlacement` arms `EntityPlacementGizmo` with `autoPopOnPlace: false` — every click places, right-click/Esc ends; the ghost shows *"click: place · right-click/Esc: done"* |
| modifiers | Shift/Ctrl/Alt are masked off a click, so a modified click places like a plain one (D5: no Shift mode) |
| heading | `EntityPlacementGizmo.FacingNorth` = yaw +90° (Identity faces east) on every command |
| level | every command carries `SpawnHeight.OnGround`; the adapter copies it into `EntityCreationRequest` |
| ghost label | the TKB template's name (`displayName`), not the type number |
| ⚠ deviation | the ghost does NOT call `ResolveLevel` — the 2D map draws no Z, so it would change nothing visible. The 3D ghost belongs to Stride mode 2 (`CE-1030`). IG got always-multi when it moved onto the shared adapter ("One wiring", below) |
| rails | `EntityPlacementGizmoTests.CE1017_*` (4) |

### ✅ S1 as built *(ui, `2026-10-07`)*

| item | as built |
|---|---|
| picker | `PickerRequest.FoldSingleChildFolders` (a folder whose only content is one sub-folder merges into one row `A › B`, keeping the deepest `FullPath`) and `PickerRequest.ShowPreview` (pane under the Tree: 64 px icon by `IconKey`, name, category, description). Both default off; `TreeLayout` now keys folders by the builder's `FullPath` |
| catalog | `Hrot.UI.Common.AddEntity.EntityTypeCatalog.Build(ITkbDatabase)` — D7 + D2 exactly; composites under `Units/<country>` (decided while building: the DIS path of a unit stops at the country, so `Units` alone would mix nations). Description = `DIS <text>` or the disabled reason |
| tools | `PlacementToolRegistry` — Area / Route / Terrain Zone; Fire Line listed DISABLED (*"No placement tool yet."*); `Arm(spawn, type, side)` is the one mapping onto `ISpawnController`, side as `{"Affiliation":"FORCE_…"}` (the shape `SpawnerPanel` and the ghost already read) |
| icons | key `entity/<IconName>`, else `entity/_point` / `_area` / `_route` / `_zone` — S5 serves them |
| reference | `Hrot.Presentation` → `NodeEditor.UI` (same ImGui.NET 1.91.6.1 as every host) |
| rails | `EntityTypeCatalogTests` (10) · `PickerTreeBuilderTests.CE1017_Fold_*` (2) |

### ✅ S3 as built — Editor and CGF *(ui, `2026-10-07`)*

```mermaid
graph TD
    subgraph hosts["Editor, CGF and SimHost"]
      CTX[MapInteractionContext.AddEntity<br/>Tkb, OpenPicker, Spawn, SuspendedReason<br/>Editor, CGF, SimHost]
      PACK[MapInteractionPack.Build]
      AEA[AddEntityAction<br/>registered on mi.Actions 203-206]
      CMU[CanvasMenuUpdateSystem mi.AddEntity<br/>PostSimulation, each frame]
      DSP[GlobalActionDispatchSystem<br/>each frame]
      PK[shell PickerRegistry.DrawFrame<br/>each ImGui frame]
      SSA[ScenarioSpawnAdapter]
    end
    IG[IG: MapCommandController, no shared adapter]:::dead
    RB[ReplayBrowser: read-only]:::dead
    CTX --> PACK --> AEA
    PACK --> CMU
    DSP -->|action 203-206| AEA
    AEA -->|OpenPicker| PK
    PK -->|pick| AEA
    AEA -->|PlacementToolRegistry.Arm| SSA
    classDef dead fill:#eee,stroke:#999,color:#777
```
*What it shows:* the submenu exists only where all three dependencies resolve, and they resolve at CALL time (both hosts
build the pickers and the adapter after the map). Grey hosts pass no `AddEntity`, so their menu has no item rather than a
dead one (D9).

| item | as built |
|---|---|
| ids | `GlobalActionIds.AddEntityFriendly/Hostile/Neutral = 203/204/205`, `AddMapGraphic = 206` |
| menu | `CanvasMenuUpdateSystem(AddEntityAction?)` puts `Add Entity ▸ Friendly… · Hostile… · Neutral… · ─ · Map Graphics…` before *Measurement Tool* while the action is available; ⭐ **CE-1226 (R-1012, `2026-10-20`): enabled in Preview**; an entity added there lives until Stop (leaving Preview rewinds the world and the id allocator). The suspension mechanism (`EntityAuthoringInputs.SuspendedReason`) stays for other reasons (none set today) |
| ⚠ deviation | the picker opens CENTRED, not at the mouse: the action handler runs in a system, outside the ImGui frame, and the menu event carries no screen position |
| ✅ IG | on the shared surface — see "One wiring" below |
| ✅ SimHost *(🔒 user: "both cgf and simhost and editor of course should")* | 📐 it had neither a spawn adapter nor a picker; a windowed SimHost now gets both — and the Spawn tool — through the one wiring ("One wiring", below). A headless SimHost builds neither ⇒ no submenu |
| rails | `AddEntityActionTests` (8): hostile item → Tree picker → T-72 pick arms a hostile point tool; map graphics → area tool; cancel arms nothing; suspended opens nothing; menu shows / greys / omits / follows late availability |

### ✅ One wiring — `EntityAuthoring`, built by the map pack for every host *(ui, `2026-10-07`)*

> 🔒 **User:** *"Do we share unified code across simhost and cgf and ig and editor? We should."*
> 📐 **Measured before:** the LOGIC was shared (catalog, tool registry, action, icons, adapter type) but the WIRING was
> copied per host — **3** hand-built `ScenarioSpawnAdapter`s, **5** picker registries with two different icon setups,
> **4** `CanvasMenuUpdateSystem` registrations, **3** Add Entity service blocks — and **IG on none of them**.

```mermaid
classDiagram
    direction LR
    class MapInteractionContext { <<existing>> + EntityAuthoring : EntityAuthoringInputs? }
    class EntityAuthoringInputs { <<NEW>> Tkb, Requests, GeoTransform; SuspendedReason, HostPickers }
    class MapInteractionPack { <<existing>> Build() }
    class MapInteraction { <<existing>> + EntityAuthoring?, + CanvasMenu }
    class EntityAuthoring { <<NEW, Hrot.Presentation>> Spawn (lazy), Pickers, AddEntity, CanvasMenu, DrawFrame(), CreatePickers() }
    class ScenarioSpawnAdapter { <<existing>> }
    class AddEntityAction { <<existing>> }
    class CanvasMenuUpdateSystem { <<existing>> }
    class PickerRegistry { <<NodeEditor.UI>> }
    class EntityIconLibrary { <<existing>> }
    MapInteractionContext --> EntityAuthoringInputs
    MapInteractionPack --> MapInteraction : builds
    MapInteractionPack --> EntityAuthoring : builds when inputs given
    MapInteraction --> EntityAuthoring
    EntityAuthoring --> ScenarioSpawnAdapter : one per map
    EntityAuthoring --> AddEntityAction
    EntityAuthoring --> CanvasMenuUpdateSystem
    EntityAuthoring --> PickerRegistry : own, or the host shell
    PickerRegistry ..> EntityIconLibrary : CreatePickers
```
*What it shows:* everything entity authoring needs is constructed in ONE place from three host inputs; a host's whole
share is the inputs, scheduling `mi.CanvasMenu`, and drawing `mi.EntityAuthoring.DrawFrame()` (or its own shell registry).

```mermaid
graph TD
    subgraph every["Editor, CGF, SimHost, IG (windowed)"]
      IN[EntityAuthoringInputs<br/>Tkb, Requests = creation pack LocalRequests, GeoTransform]
      PACK[MapInteractionPack.Build]
      EA[EntityAuthoring]
      MENU[mi.CanvasMenu<br/>host schedules, PostSimulation]
      DRAW[picker DrawFrame<br/>host's ImGui frame]
      SPAWN[Spawn tool + Add Entity + spawner panels]
    end
    HL[headless node: EntityAuthoring null<br/>Measure-only menu, Spawn reports unserviceable]:::dead
    RB[ReplayBrowser: read-only, no inputs]:::dead
    IGR[IG MapCommandController: ExCon remote CMD_PLACE_ENTITY + acks only]
    IN --> PACK --> EA
    EA --> MENU
    EA --> DRAW
    EA --> SPAWN
    classDef dead fill:#eee,stroke:#999,color:#777
```
*What it shows:* the four map hosts run the same objects; what stays host-specific is only IG's remote-command service
(acking ExCon's requests), which is protocol, not authoring.

| item | as built |
|---|---|
| IG | joins through the shared adapter. 📐 Equivalent requests: the adapter enqueues onto the SAME `LocalRequests` with `OwnerAppInstanceId = 0` (untargeted) — exactly what `IgEntityCreationRequests.FromSpawnCommand` writes. IG's toolbar Spawn tool, never serviced on IG, now arms too. IG's Mini ExCon opens its picker in the map's registry |
| Editor, CGF | `_spawnAdapter = mi.EntityAuthoring.Spawn`; their shell registry (asset pickers live there) is adopted through `HostPickers` and built with `EntityAuthoring.CreatePickers(silk, theme)` |
| SimHost | the pack's own registry, drawn in `OnDrawUI` (no hand wiring) |
| pickers | `EntityAuthoring.CreatePickers(hostIcons?, theme?)` is the one factory (ExCon too) |
| headless | every host passes `null` when headless — no submenu, Spawn reports unserviceable, as before |
| rails | `EntityAuthoringPackTests` (5) · `TheScenarioWindowsAreSharedTests.EveryWindowedMapHostUsesTheOneEntityAuthoringWiring` (Editor, CGF, SimHost, IG — and none hand-builds an adapter, canvas menu or icon picker) |

### ✅ S4 as built — the spawn panels call the picker *(ui, `2026-10-07`)*

| host / panel | as built |
|---|---|
| `SpawnerPanel` (Editor, CGF, ExCon) | optional `Tkb` + `OpenPicker`: with them the "Entity Type" control is a button that opens the grouped picker for the panel's side, and a pick selects the type AND arms the tool (D4). Without them the flat combo stays. **Neutral** radio added (D6); the side radios now come first because the picker opens per side |
| lists | `ScenarioSpawnerCatalog` (hand-written, 14) is **deleted**; Editor and CGF take `EntityTypeCatalog.SpawnerEntries(tkb)`; ExCon's own 9-entry literal (cross-lane edit, backend's file) is replaced the same way, and its ORBAT unit list is the catalog's `Units` folder |
| ExCon TKB | ⚠ ExCon holds no cluster TKB, so it lists `HrotEnvironment.CreateTkb()` — the built-in default a node boots with. A TKB file loaded into the cluster later is NOT reflected in ExCon's picker |
| IG Mini ExCon | `SetPicker(tkb, openPicker)` + a *Choose…* button beside the raw type number; the pick SETS the type (this panel spawns at coordinates — it arms no tool). ⚠ Bug fixed on the way: its Affiliation combo listed *Unknown/Friend/Hostile/Neutral* over `ForceId` (Neutral=0, Friend=1, Hostile=2), so "Unknown" was Neutral and "Neutral" wrote 3 |
| ExCon ORBAT *New Unit* *(built `2026-10-16`, ui)* | optional `Tkb` + `OpenPicker` like the spawner: *New Unit…* opens the picker **rooted at `Units`** (`AddEntityAction.BuildRequest(…, rootFolder)` — only entries under the folder are offered), friendly, and a pick selects the type and arms the placement tool at once; the combo is the fallback |
| rails | `SpawnerPanelPickerTests` (3) · `MiniExConPanelPickerTests` (2) · `OrbatPanelPickerTests` (2) · `TheScenarioWindowsAreSharedTests.TheEditorAndCgfTakeTheirSpawnerCatalogFromTheTkb` |

### ✅ S5 as built — entity icons *(ui, `2026-10-07`)*

| item | as built |
|---|---|
| art | 17 **hand-drawn SVG icons** (`Hrot/Engine/Hrot.Presentation/Assets/EntityIcons/src/*.svg`, 128×128, side profile facing right, light body gradient + dark outline so they read on the dark theme, every type drawn as itself: M1 wedge turret + skirts, T-72 dome turret + fuel drums + IR light, Bradley box hull + TOW launcher, HMMWV, rifleman, platoon/squad in a unit frame with NATO echelon dots), rasterized to 128 px PNGs by `scripts/render-entity-icons.py` (cairosvg) and embedded in `Hrot.Presentation`. Edit an SVG, re-run the script. Rejected: Pillow-drawn placeholders (`scripts/gen-entity-icons.py`, deleted) — two sources of art; the SVGs are the one source |
| names | the 7 built-in `IconName`s + fallbacks by tool (`_point`, `_area`, `_route`, `_zone`, `_fireline`) and by what a type IS when its TKB names no icon (`_person` = DIS Life Form, `_tank`/`_afv`/`_wheeled` = land categories 1/2/3·6·7·81, `_unit` = composite) — so the 5 urban types show pictures with no data change. Map graphics name their glyph in `PlacementToolRegistry` |
| `EntityIconLibrary : IIconProvider` | serves `entity/<name>`: `<app>/Assets/EntityIcons/<name>.png` first (TKB authors add art without a rebuild), then the embedded PNG, then `_point`; uploads lazily through raylib, cached; texture id 0 (headless GL) ⇒ no icon, no crash; every other key goes to the host's provider (silk atlas) |
| hosts | Editor and CGF: `EntityIconLibrary(silk)` on the shell pickers; SimHost, ExCon, IG: `PickerRegistry.SetIcons(EntityIconLibrary())` (new overload — those hosts have no editor theme or silk provider, so folders draw without icons) |
| rails | `EntityIconLibraryTests` (6) — including *every icon key the built-in catalog asks for has embedded art*, which caught Fire Line asking for `_none` |

**Acceptance (S3):** right-click empty map → *Add Entity ▸ Hostile…* → type `t7` → Enter → click three times, right-click
⇒ three hostile T-72s on the ground, facing north, the tool ended; the picker showed `Platform › Land › Russia › Tank ›
T-72` with an icon. *Map Graphics… → Area* ⇒ the area tool is armed, no side asked.

### 2k.2 The picker's *with its men* switch — ui half *(ui, `2026-12-13`; CE-4953, handoff W-1)*

![with its men](UX/with-its-men-visual.svg) — `scripts/gen-with-its-men-mockup.py`. ⭐ Specifies the switch and the side pane's *Men* fact only (R-4393).

| | |
|---|---|
| shown | only for a type that CAN have men: a `TkbCompositionDef` and no child blueprints (backend's rule, §2k.1) |
| default | ON (an author placing a squad wants its men); remembered for the session |
| ON | `MembersBirth.Mark(pendingJson)` before the point tool is armed — the ONE call backend built |
| OFF | nothing — placed empty, as today |
| the Men fact | follows the switch: *9 — a squad leader and two fire teams of four, with their roles* / *none — it comes empty …* |
| done when | live: *Add Entity ▸ Units ▸ Infantry Squad*, switch on ⇒ the ORBAT shows 9 men with roles; off ⇒ empty; saved + reloaded ⇒ still 9, no duplicates |

**As built `2026-12-13` (ui, CE-4953 ui half; build-state: BUILT, walked live).** The picture matches the mockup, with these exact deviations:

| ⭐ | as built |
|---|---|
| where | `WithItsMenSwitch` (`Hrot.Presentation/AddEntity`) — ONE instance per `AddEntityAction` (`WithItsMen`, default ON, remembered for the session). The picker (`NodeEditor.UI`) gains one generic hook, `PickerRequest.DrawFooterExtra`: its OWN row above the footer buttons (the body reserves the row; the hook fills it with a `Dummy` when the focused type cannot have men, so nothing jumps) |
| ON | `AddEntityAction.Place` → `PlacementToolRegistry.Arm(…, withMembers)` → `MembersBirth.Mark(AffiliationJson(side))` before `StartPlacementMode` — the one call backend built; nothing else |
| the Men fact | `EntityRoleLine.Facts(t, dis, men)` — ON reads the count from the composition (`CompositeMembers.Of`, the same pure layout the creation tail spawns): *9 - a squad leader and two fire teams of four, with their roles*; OFF *none - it comes empty; attach its men after placing it* (plain ASCII hyphen, as CE-4958's text). Without a switch (the DIS tree, a type chooser, *New group…*) the old flag-keyed text stays |
| ⛔ deviation | the switch is an ImGui checkbox (the mockup's too) and the info mark is the blue `CircleInfo` glyph with the hover; the buttons keep the picker's own order and place (*Place on map*, *Cancel*, left) — the mockup draws context there, R-4393 |
| ⛔ left out | the ORBAT's **New group…** (a rooted request, no gallery) has no switch: it keeps placing the composite empty. One more host that wants men is one `men:` argument away |
| ✅ live walk `2026-12-13` (editor under Xvfb, `test-move`) | *Add Entity ▸ Friendly… ▸ Units ▸ Infantry Squad*: switch ON ⇒ the ORBAT (`GET /panels/editor_shared_orbat`, chevron opened) shows *Infantry Squad 1* with **9 men** — Leader, A / B Team Leader, Automatic Rifleman, Grenadier, Rifleman each; the switch OFF (a second squad) ⇒ *Infantry Squad 2*, no chevron, +1 entity; the switch stayed OFF for the next open (session memory); `POST /scenario/save` + `POST /scenario/load/edit` ⇒ 49 entities again, the same 9 men, **no duplicate names**. Side-by-side with the mockup: the Men text and the switch row (checkbox, label, blue info mark, own row above *Place on map*) match; the picker's own button order is unchanged (R-4393) |
| rails | `AddEntityActionTests.CE4953_W1_*` (the mark reaches the armed point tool ON, not OFF, not for a type that cannot have men; offered for a squad, not for a person / tank / child-blueprint platoon; the Men fact follows the switch) · `WithItsMenSwitchFrameRail` (the real gallery under Xvfb: the switch row measured — own row, left edge, one frame high, the info mark on the same row — squad only; ON/OFF → *Place on map* → the armed JSON) |

### 2k.2a The men choice grows a third option — *as one unit* *(ui, `2026-12-24`; CE-6628, found walking tutorial T18 CE-13182, R-4436; build-state: BUILT)*

📐 **The gap:** an author could not place a platoon as ONE aggregate (stochastic) unit. *with its men* OFF placed an empty unit with no
`AggregateUnit`, and the Unit tab's Resolution section (DESIGN_Stochastic_Unit_UI UI-1) is shown only for a unit that already carries one; the
live write cannot add it (`EcsPatchContext.GetUnmanagedComponent` is `GetComponentRW` — it throws on a missing component). **The creation patch
can** (`ListPatchContext` starts from a default), so the place to decide it is the placement.

**INVENTORY** (grep `WithItsMenSwitch`, `MembersBirth`, `AggregateUnit`, `StochasticUnitFill`, `Aggregate.Resolution`; graph unavailable — grep
only, coverage not checked): the switch has ONE owner (`AddEntityAction.WithItsMen`) and ONE consumer (`Place` → `PlacementToolRegistry.Arm`);
a stochastic unit needs only `AggregateUnit { Resolution = Stochastic }` at birth — `StochasticUnitFillSystem` fills `UnitSlotTable` /
`UnitHoldings` / the echelon from the TKB composite on the sim side (`StochasticUnitFill.cs:259-290`).

```mermaid
classDiagram
  class WithItsMenSwitch { +Mode : MenMode ⭐ +On (Mode == WithMen) +AsOneUnit ⭐ +FactFor(comp, tkb) ⭐ +AsOneText ⭐ +DrawFooter : three radio buttons ⭐ }
  class MenMode { <<enum>> WithMen · AsOneUnit · Empty }
  class AddEntityAction { Place → Arm(…, withMembers, asOneUnit ⭐) }
  class PlacementToolRegistry { +Arm(spawn, type, side, withMembers, asOneUnit ⭐) +AsOneUnitJson(side) ⭐ }
  class StochasticUnitFillSystem { existing — fills the slots from the composite }
  WithItsMenSwitch --> MenMode
  AddEntityAction --> WithItsMenSwitch
  AddEntityAction ..> PlacementToolRegistry
  PlacementToolRegistry ..> StochasticUnitFillSystem : "Aggregate.Resolution = 3 at birth ⇒ filled on the sim"
```

| ⭐ | as built |
|---|---|
| the choice | three radio buttons on the switch's own row: **with its men** (default; the mark, as §2k.2) · **as one unit** · **empty** (§2k.2's OFF); remembered per session; each says what it places on hover, ⓘ shows all three. Mockup updated: `docs/UX/with-its-men-visual.svg` |
| as one unit | `PlacementToolRegistry.AsOneUnitJson(side)` = `{Affiliation, "Aggregate.Resolution": 3}` — the attribute the Unit tab's Resolution row writes, applied by the creation patch; never the men mark |
| the Men fact | *27 - as one stochastic unit; it splits into its sub-units near the enemy* (a squad: *… into its men …*) |
| the Echelon row | `UnitFacts.EchelonText` reads the TKB composite while the stored echelon is still 0 (the fill runs in the sim, not in Edit) — a platoon said *Squad* |
| live `2026-12-24` | *Add Entity ▸ Infantry Platoon ▸ as one unit* ⇒ `AggregateUnit.Resolution = Stochastic`; the Unit tab shows the Resolution section; in Preview the fill gave 27 slots and the platoon split into `Blue Platoon/1..3` and then their men with a Red squad 550 m off (T18) |
| rails | `AddEntityActionTests.CE13182_AsOneUnit_*` · `CE13182_AnUnfilledUnitsEchelon_*` (both red-proved) · `WithItsMenSwitchFrameRail` (the real gallery: *empty* places it alone, *as one unit* carries the resolution) |

### 2k.3 A unit of UNITS — *with its men* recurses (platoon → squads → men) *(ui, `2026-12-15`; CE-4980, walk 6 S-2, R-4397; build-state: BUILT)*

📐 **The defect (handoff, editor at `40082d3754`):** *Infantry Platoon* placed *with its men* gave **4 entities** — the platoon and 3 squads,
each squad EMPTY. Step 5b spawned one member per slot and stopped: a member that is itself a unit (a composition, no child blueprints)
never got its own men, and the 3 squads were named *"1st Platoon Member 1…3"*.

**INVENTORY** (grep `CompositeMembers`, `TkbCompositionDef`, `MenCount`, `OnText`; the graph was unavailable this session — grep only, coverage not
checked): `CompositeMembers.Of` — the creation tail (5b) and the picker's *Men* fact (`WithItsMenSwitch.MenCount` / `OnText`) are its only callers;
the shipped nesting is `Unit_InfantryCompany` → 3 × `Unit_InfantryPlatoon` → 3 × `Unit_InfantrySquad` → 9 men (`NedTkbCatalog.cs:1803-1840`).

```mermaid
classDiagram
  class CompositeMembers { <<static pure>> +Of(comp, name) +Of(comp, name, unitOf) ⭐ +UnitsIn(ITkbDatabase) ⭐ +MenIn(comp, unitOf) ⭐ +UnitGap = 10 ⭐ +MaxDepth = 4 ⭐ }
  class CompositeMember { +TkbType +Designation +FireTeam +Name +Offset +Composition ⭐ (a sub-unit's own) }
  class CreateEntityRequestSystem { step 5b → SpawnMembers ⭐ recursive · SpawnChild(+commander ⭐) }
  class WithItsMenSwitch { +MenCount(comp, tkb?) ⭐ +OnText(comp, tkb?) ⭐ }
  class AddEntityPane { Rows → EntityRoleLine.Facts(…, tkb ⭐) }
  CompositeMembers ..> CompositeMember
  CreateEntityRequestSystem ..> CompositeMembers : Of(…, UnitsIn(tkb))
  WithItsMenSwitch ..> CompositeMembers : MenIn / Of(…, UnitsIn(tkb))
  AddEntityPane ..> WithItsMenSwitch
```
*What the picture shows that prose hid:* ONE rule says which child type is a unit (`UnitsIn` — a composition with slots and no child
blueprints, 5b's own gate) and both the spawner and the picker's count use it, so the pane can never promise a number the tail does not place.

```mermaid
sequenceDiagram
  participant T as CreateEntityRequestSystem (5b)
  participant M as CompositeMembers
  T->>M: Of(platoon, "1st Platoon", UnitsIn(tkb))
  M-->>T: 3 members "1st Platoon Squad 1…3", each with its Composition, side by side
  loop each squad
    T->>T: SpawnChild(squad, commander = the platoon, guid slot member:k)
    T->>M: Of(squad, "1st Platoon Squad k", UnitsIn(tkb))
    M-->>T: 9 men around the squad
    T->>T: SpawnChild(man, commander = THE SQUAD, guid slot member:k/member:j)
  end
```

| ⭐ decision | as built | rejected |
|---|---|---|
| where it recurses | `SpawnMembers` — 5b's loop as one method that calls itself for a member with a `Composition`; every entity still through `SpawnChild` | a second spawner per echelon |
| the commander | `SpawnChild` takes it (`commanderNetworkId`); a man's intent names HIS squad, a squad's the platoon | the root for all: 27 men under the platoon, squads empty |
| names | a sub-unit is *"<unit> <its Echelon> k"* (*"1st Platoon Squad 2"*); its men take that as their stem (*"1st Platoon Squad 2 A Grenadier"*) | *"Member k"* (the old generic) |
| layout | sub-units of one slot stand level with the unit, side by side, as far apart as one is WIDE (its members' reach, recursively) + `UnitGap` 10 m: squads 16 m apart, platoons 48 m | the 3 m man spacing: three squads on top of each other |
| GUIDs | derived from the placed unit's GUID and the member's PATH (`member:1/member:4`) — the same on every load and node | a flat index: a re-ordered composition would re-key everyone |
| a loop | `MaxDepth` 4 (company → platoon → squad → man is 3): a composition that names itself stops | none — a TKB typo would hang the creating node |
| the *Men* fact | counts the men down through the sub-units: *"27 - three squads of nine, with their roles"*, a company *"81 - three platoons of 27"* | the slot count ("3") — a lie once the tail recursed |

Rails: `CreateEntityRequestSystemTests.CE4980_*` (a platoon = 1 + 3 + 27, each man under his own squad, named by role, no two squads' men within the gap;
a company = 1 + 3 + 9 + 81 with distinct ids and GUIDs; no flag ⇒ empty) · `CompositeMembersTests` (names, spacing, `MenIn`, the depth stop) ·
`AddEntityActionTests.CE4980_APlatoonsMenFact_CountsTheMenOfItsSquads`. One undo step: measured live (§ walk-6 report).

### 2k.4 A unit placed IN A TRENCH takes its bays *(ui, `2026-12-23`; CE-6604, found walking tutorial T9, R-4436; build-state: BUILT)*

📌 **Measured (T9 answer key):** a squad dropped *with its men* into an east–west trench kept K-3's north–south formation — 2 of 9 men (the
team leaders, on the click's line) on the boards, 7 on the surface beside the trench, where the V is closed to them (backend's CE-6598
reply: the navmesh routes them round over the surface). ⇒ *placing a squad in a trench* did not put it in the trench.

| ⭐ decision K-7 | built | why / rejected |
|---|---|---|
| **where the men go** | the trench's **fighting positions** — `FightingPositions.Of`, THE one derivation (a bay every 2.5 m on the boards, facing each bank) the brains' EQS and the occupancy system read | ⛔ a single file along the trench line (a second, unrealistic model of a trench); ⛔ moving the men after the spawn (an edit on top of a wrong birth) |
| **which bays** | `FightingPositions.NearestFacing`: the bank the unit FACES (its placement heading, `LipFacing · forward > 0`; facing along the trench ⇒ the bank on its left), nearest the click first, within 30 m, one man each; each man faces his lip | readable and what a defender does — line the trench facing the enemy |
| **when** | step 5b, `SpawnMembers`, depth 0, when the creating world holds a `TerrainWorld` and the click stands in a V (`FightingPositions.TryBoardPoint`) | ⭐ the one creation tail every host passes ⇒ the editor, a CGF node and the HTTP placement all agree by construction. Men past the bays, a unit in the open and a scenario load keep K-3 / the file |

```mermaid
sequenceDiagram
  participant P as Placement (any host)
  participant C as CreateEntityRequestSystem
  participant F as FightingPositions
  P->>C: EntityCreationRequest (WithMembers, the click, heading)
  C->>F: TryBoardPoint(terrain, click)?
  alt the click is in a V trench
    C->>F: Of(terrain) then NearestFacing(click, forward, 30 m, men)
    F-->>C: bays, nearest first, on the bank ahead
    C->>C: man i at bay i, facing its lip (past the bays: K-3 offset)
  else in the open / no terrain
    C->>C: K-3 offsets turned by the heading
  end
  C-->>P: SpawnEntityCommand per man
```
*Caption:* the one branch the trench adds is inside the creation tail, so no host can lay a trench squad out differently.

**The height, as built after the live check:** a man in a bay stands on the BOARDS at the height the view's world query gives
(`WorldQuery.Of(repo).SurfaceZ(x, y, ground + 2.8)`), born with that height AS GIVEN (no `SpawnHeight` request). 📐 Measured live on
`tut-9-underground`: the bare `TerrainWorld` holds the V but not its boards (`FightingPositions.BoardZ` answered −2), and the placement's
own *level 0* request resolves to the V's FLOOR (`GET /terrain/levels`: level 0 = −2 *ground*, level 1 = 0.5 the boards) — both put
all nine men at −2 before the fix; after it all nine stand at 0.5.

Rail `CreateEntityRequestSystemTests.CE6604_ASquadPlacedInATrench_TakesItsBays_FacingTheBankItFaces` (9 men on the line, 2.5 m apart, facing
north, the nine nearest bays; the same squad off the trench keeps K-3) — red-proved (`TrenchBays` skipped ⇒ red).

### 2j.1 Every type shows a picture — photo, symbol or glyph, never a bare tile *(ui, `2026-12-13`; CE-4967, handoff W-2; build-state: BUILT)*

📐 **Recount `2026-12-13` (built-in TKB, `HrotEnvironment.RegisterBuiltInTkb`; the TKB the editor loads from files adds more — those go through the same rail):** the picker offers **144** entries (133 types + 11 map graphics); the atlas held 94 of them; **50 had no picture.**

| what had no picture | count | now |
|---|---|---|
| a type with a MODEL (animals 5, soldiers 9, aircraft 8, ground vehicles 8) | 30 | ⭐ **photo** — captured through the existing pipeline (`thumbnails.py --attach --types … --pack`, studio scenario, a running editor under Xvfb), packed as `entities-2.jpg` (page 2); the atlas holds **166** stems (+30) |
| a UNIT (Infantry Squad / Platoon / Company, Tank Platoon, Artillery Battery) | 5 | ⭐ **its NATO symbol** — `UnitSymbolDeriver.TryOfType` → `symbol/<code>` in the side's frame (the menu's side) → `ResidentPickerImages` → `SymbolRenderer.TextureOf`, the SAME cached texture the map and the ORBAT draw. No new drawing |
| an abstract DEVICE (binoculars, drone station, laser designator / rangefinder) | 4 | ⭐ **glyph** `gallery/device` (microchip, blue) on the dark square the terrain tiles use |
| a MAP GRAPHIC (area, route, zone, point, air arena, fire line …) | 11 | ⭐ **glyph** `graphic/<tool>` (the tools' teal; fire line red) |

⭐ The resident lookup is now ONE class, `ResidentPickerImages` (atlas keys + `symbol/` keys); `EntityAuthoring.CreatePickers` passes it (the forwarding rail `CE4271_EveryProductionCaller_PassesTheSharedAtlas` asserts the atlas inside it). ⭐ **Size:** the atlas rail's budget 1.25 → **1.4 MB** (1.38 MB measured: page 2 grew 155 → 312 KB; JPEG q85 unchanged). ⛔ No other image in git.
⭐ **The rail:** `EntityTypeCatalogTests.CE4967_EveryTypeThePickerOffers_HasAPhotoASymbolOrAGlyph_NeverABareTile` counts the catalogue's entries with no `Thumbnail` and no `GlyphKey` — **0**; the same count over an atlas-less gallery is not 0 (the rail sees a missing photo). A NEW type with a model fails it with the capture command in the message.

## 2l. Placing a STATION (building + station entity, one step) and a POPULATION AREA — CE-13305 *(ui, `2026-12-28`; Living City S1, R-4453; build-state: READY-TO-BUILD)*

🔒 Handoff [`HANDOFF_Coordinator_To_Ui_Living_City_S1`](blueprints/batches/HANDOFF_Coordinator_To_Ui_Living_City_S1.md) row 1, defaults [PLAN_Living_City §6](designs/city-life/PLAN_Living_City.md) D-1…D-4, D-14, D-24.
Owning engine designs: [Urban Incident §19](designs/urban-incident/DESIGN_Urban_Incident_Response.md) (IR-31 revised: the station = terrain building + station entity linked by label) ·
[Scenario_Macros §19.5](DESIGN_Scenario_Macros.md) (crowds are a POPULATION AREA — `AnimalArea` generalised in place).

🖼 Mockup (acceptance, R-4138): [station-placement.svg](designs/add-entity-picker/station-placement.svg) — generator `scripts/gen-station-placement-mockup.py`. In scope: the Stations group and its ghost, the Population area tile and form, the Details Station section; the gallery and the Details form around them are unchanged context.

**INVENTORY** *(`scripts/cbm.sh search_graph` `.*(AnimalArea|AddEntity|PlaceHouse|HousePlacement|TerrainBlockAction|CompositePlace|PlaceAction).*` Class → 14, `has_more:false`; grep `house:`, `ArmPlacement`, `EditSteps`; ⚠ coverage not checkable through the CLI)*:
`AddEntityAction` / `AddEntityPane` (the picker) · `ScenarioSpawnAdapter.ArmPlacement` (the ONE point commit every host passes) · `TerrainPicks` / `TerrainBirth` (a house = a terrain-feature entity 8818 born from the spec `house:<template>`, "one click = one entity") · `TerrainGhost` (the placing ghost) · `EditSteps` (`EditOp.cs:164`, the undo bracket) · `AnimalArea` / `AnimalAreaDto` / `AnimalAreaSystem` / `AnimalAreaOps` / `AnimalAreaDetailsView` (the area, its populating system, its form) · §2k's *with its men* (a composite + its members in ONE placement batch — the precedent for two entities, one step).
⛔ Backend's pieces this row consumes are NOT on `backend` yet (measured `2026-12-28` 23:59): the four station TKB types + `StationDto` / `HospitalDto` (CE-13294) and `AnimalArea`'s appended civilian fields (CE-13300). Their names below follow D-2 / D-24 and are verified when they land.

```mermaid
classDiagram
  class AddEntityPane { <<existing>> the picker }
  class ScenarioSpawnAdapter { <<existing>> ArmPlacement() — the one point commit }
  class TerrainBirth { <<existing>> house:template ⇒ TerrainFeature 8818 }
  class EditSteps { <<existing>> one undo bracket }
  class StationPlacement { <<new, ui>> Place(world, pick, point, heading) }
  class StationPick { <<new, ui>> service · template · stationType }
  class StationDto { <<backend CE-13294>> service · bay · pad(height) }
  class HospitalDto { <<backend CE-13294>> beds by priority }
  class DroneStock { <<existing, D-16 unchanged name>> the stock }
  class StationDetailsView { <<new, ui>> stock rows · beds rows }
  class AnimalArea { <<existing + appended fields CE-13300>> kind · 4 civilian types · behaviour · count · seed }
  class AnimalAreaOps { <<existing, extended>> SetKind · SetTypes · SetBehaviour }
  class AnimalAreaDetailsView { <<existing, extended>> the civilian half }
  AddEntityPane --> StationPick : Stations group (4)
  StationPick --> StationPlacement
  StationPlacement --> EditSteps : one bracket
  StationPlacement --> TerrainBirth : the building, label = key
  StationPlacement --> ScenarioSpawnAdapter : the station entity at the bay
  StationDetailsView ..> StationDto
  StationDetailsView ..> HospitalDto
  StationDetailsView ..> DroneStock
  AddEntityPane --> AnimalAreaOps : Population area
  AnimalAreaOps --> AnimalArea
  AnimalAreaDetailsView ..> AnimalArea
```
*What the picture shows: ONE new placer and ONE new details view; the building is born exactly as a house is today and the station entity exactly as any
entity — only the bracket around both is new. The population area adds no class: the animal area's ops and form grow a civilian half.*

```mermaid
sequenceDiagram
  participant U as author
  participant P as AddEntityPane (Stations ▸ Hospital)
  participant S as StationPlacement
  participant E as EditSteps (one bracket)
  participant B as TerrainBirth (house:hospital)
  participant A as entity creation (the one path)
  U->>P: pick Hospital, click the map (ghost = the template)
  P->>S: Place(point, heading)
  S->>E: open bracket "Place hospital"
  S->>B: the building, label = a fresh key (hospital-1)
  S->>A: the station entity at the template's bay (offset rotated by heading), @Key = the same key
  S->>E: close bracket ⇒ ONE undo step removes both
```
*What the picture shows: the link is the KEY (D-3 — no new component), written on both sides inside the same bracket, so undo, redo and save can never
separate them.*

```mermaid
graph TD
  MAP[ScenarioEditor map pack — EntityAuthoring, every host] --> P[AddEntityPane]
  P --> S[StationPlacement — ui, called on the user's click only]
  P --> AO[AnimalAreaOps — the outline tool, existing]
  AS[AnimalAreaSystem — backend, generalised CE-13300] -->|run start, once| POP[civilians inside the outline]
  S -.never per frame.-> X[nothing runs each frame]
```
*Who calls what: placement runs on a click (no per-frame cost); populating is backend's system at run start — the editor only writes the area.*

| # | decision | lean (built so) | rejected — one line |
|---|---|---|---|
| **LP-1** | where a station sits in the picker | a **Stations** group: Hospital · Fire station · Police station · News station | under Buildings — a station is a role, the building only its body |
| **LP-2** | the key | `<service>-<n>`, the first free n in the scenario | the template name alone — two hospitals would collide |
| **LP-3** | the bay point | read from the station template (backend's bay marker); rotated with the building's heading | a second click for the bay — one action is the requirement (D-4) |
| **LP-4** | deleting / moving | the station entity follows the building: moving or deleting the building moves / deletes it in the same bracket; deleting the station alone leaves the building | two independent entities — they would drift apart |
| **LP-5** | Details | a **Station** section: service (read-only), stock rows (`DroneStock`, editable counts), a hospital's beds by priority | a new tab — the Details form already groups by section |
| **LP-6** | the population area | Add Entity ▸ **Population area**: draw the outline (the animal-area tool), then the form: kind (Animals / Civilians), up to 4 civilian types (the type picker filtered to civilians), count (1…cap), behaviour + its params (`BehaviorParamsForm`), seed | a separate tool — D-24 generalises in place |

**Acceptance:** rails — one Place ⇒ two entities sharing the key + ONE undo step (undo removes both, redo restores both); moving the building moves the
station; the population area's form writes each field as one step; red-proved. ⭐ A walk through the UI only (`/ui/input`) on `living-town`: place a hospital
and a population area, save, reload — both back.


### 2l-1. AS BUILT — the STATION half *(ui, `2026-12-29`; the population area waits for backend's CE-13300)*

⛔ SUPERSEDED above: the `StationPick` class and "label = a fresh key" as something the existing house placement could already take — a placed house was labelled `<guid>/0`
(38 characters), longer than a `@Key` holds, so it could never equal one.

```mermaid
classDiagram
  class TerrainPickCatalog { +StationPicks() Stations group }
  class TerrainPick { +Kind Station · Id = template }
  class PlacementToolRegistry { +ArmTerrain(spawn, pick, side) }
  class ScenarioSpawnAdapter { -PlaceStation() }
  class StationBirth { <<new>> All · NewKey() · TryBay() }
  class TerrainFeature { <<existing>> Target names a house's building }
  class FeatureExpander { +House(..., label) }
  class StationSites { <<backend>> @Key = building label }
  class StationDetailsView { <<new>> service · stock · beds }
  class DroneStock { <<existing component>> }
  TerrainPickCatalog --> TerrainPick
  PlacementToolRegistry --> TerrainPick
  ScenarioSpawnAdapter --> StationBirth
  ScenarioSpawnAdapter --> TerrainFeature : Target = key
  FeatureExpander --> TerrainFeature
  StationSites ..> FeatureExpander : resolves the label
  StationDetailsView ..> DroneStock
```

```mermaid
sequenceDiagram
  participant U as author
  participant R as PlacementToolRegistry
  participant A as ScenarioSpawnAdapter
  participant S as StationBirth
  participant E as EditSteps
  U->>R: Add Entity ▸ Stations ▸ Hospital
  R->>A: point tool, spec station:hospital + the menu's side
  U->>A: click
  A->>S: TryBay(template, at, heading) · NewKey
  A->>E: Begin "Place hospital"
  A->>A: Request(house, Target = hospital-1)
  A->>A: Request(post 660 at the bay door, RefKey hospital-1)
  A->>E: End — one undo step
```

```mermaid
graph TD
  PICK[Add Entity gallery, every map host] --> TOOL[point tool - ScenarioSpawnAdapter]
  TOOL -->|on the click only| PLACE[PlaceStation]
  OV[LiveOverlay and OverlayCompiler] -->|OfKind passes Target| LBL[house label = the key]
  ED[EditorSubsystem details views] --> SD[StationDetailsView]
  PLACE -.nothing per frame.-> X[ ]
```

| as built | note |
|---|---|
| four picks in a **Stations** group (after Buildings); the station templates also stay under Buildings as plain houses | the pick kind is `TerrainPickKind.Station`, spec `station:<template>` |
| the post stands 1 m outside the first ground-storey Garage door whose id starts `bay`, facing out | vehicles appear `BayForwardM` further out |
| ⭐ **cross-lane (backend / terrain), one line each:** `FeatureExpander.House` takes `TerrainFeature.Target` as the building's label · `FeatureKinds.OfKind` passes it · `LiveOverlay.SignatureOfWorld` mixes it | empty Target ⇒ `<key>/0`, unchanged |
| Details: a **Station** tab (mockup panel B) — service, one editable stock row per type, beds **read-only** | ⚠ deviation: the mockup drew editable beds; they are the TYPE's (`Gen.Hospital`), not the entity's |
| ⚠ the gallery pane says no *Placed as* for a station (terrain rows have no side); the post is born with the menu's side | deviation from the mockup |
| ⭐ **CE-6695 (LP-4) built `2026-12-29`:** dragging the building carries its post, deleting it deletes the post, one undo step each | `StationBirth.PostsOf` (station TYPE, `@Key` = the house's `Target`) read by `GroupTransform` (the drag's group) and `SelectionInteractionSystem.DeleteUnits`; the post alone leaves the building · ⭐ **CE-6696:** turning the building (Terrain tab Heading, or the Rotate gizmo — which now writes a house's heading too) swings the post round the building's pivot and turns it, same step (`TerrainFeatureOps.WriteHeading`); a multi-selection group rotate is not covered · a house is picked on the map only while the Terrain toolbar is open |
| rails | `CE13305_*` (`TerrainAuthoringPickerTests`, `StationSitesTests`), `StationDetailsViewTests` |

**As built — the POPULATION AREA half** *(ui, `2026-12-29`; backend's CE-13300 fields, [Scenario_Macros §19.7](DESIGN_Scenario_Macros.md))*

```mermaid
classDiagram
  class AnimalArea { <<existing, appended by backend>> Kind · Type0..3 · Behavior · Preset · Count · Seed }
  class AnimalAreaOps { +SetKind() +SetType() +SetBehaviour() +CapOf() }
  class AnimalAreaDetailsView { Population area tab: Kind · Types · Count · Behaviour · Seed }
  class BehaviorPickerTree { <<existing>> the one behaviour combo }
  class ScenarioMissionService { <<existing>> FittingBehaviours() }
  class AnimalAreaSystem { <<backend>> populates at run start }
  AnimalAreaDetailsView --> AnimalAreaOps
  AnimalAreaDetailsView --> BehaviorPickerTree
  AnimalAreaDetailsView --> ScenarioMissionService
  AnimalAreaOps --> AnimalArea
  AnimalAreaSystem --> AnimalArea
```

| as built | note |
|---|---|
| **Add Entity ▸ Map Graphics… ▸ Population area** (the former *Animal Area*, same area tool) · the placed one is named *Population area n* | ⚠ deviation from the mockup: it stays in Map Graphics, not the side windows' *Areas & routes* (which is empty there) |
| Kind Animals keeps today's form; Civilians: up to 4 types (the TKB's civilians, the gallery's `3.1.*.120-139`), count 1…300, behaviour (those that fit the first type), seed | turning civilian with no type chosen gives adult men + `CivilianHsm`; each write one edit step through `AnimalAreaOps` |
| ⛔ NOT built: the behaviour's PARAMS (LP-6, mockup "Wander parameters") | `AnimalArea` has no field for them, and the `Preset` it has is logged and ignored (backend, §19.7) |
| walked on `living-town` | draw · two types · 30 · save · reload · Preview: 30 civilians (15 + 15) inside the outline |
| rails | `AnimalAreaDetailsViewTests.CE13305_*` |
