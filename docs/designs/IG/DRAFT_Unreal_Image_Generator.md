<!--STATUS
state: LIVE — a DRAFT (recorded direction, not a buildable design)
updated: 2027-01-01
current-answer: the whole file; the measured results in "Measured on Windows `2026-11-17`"
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drone war's named behaviours (DroneRecon / DroneFpvHunt / DroneBomberRaid, ShelterFromAir revised, SkyWatch, the kill chain); the drone size moves into the TKB body (DW-6)
  - ../../DESIGN_Ned_As_The_Client_Wire.md — PROPOSES that the client reads simulation STATE from NED (cluster or editor) and only looks + the player station from DPS
  - ../city-life/DESIGN_City_Pattern_Of_Life.md — §10 (CE-13405) OWNS when people talk and argue in HROT: gestures Talking / Pointing / Yelling and PersonState.PartnerId (asked of the gateway, §10.8)
  - ../../reference/NED_DDS_Protocol.md — OWNS the wire an outside node reads and writes (its first outside reader is the DIS/HLA gateway)
  - ../naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md (on acro) — acro: the harbour demo as built in HROT (the scene U-56 draws)
  - DESIGN-IG.md — the image-generator node role (IG) inside HROT, today raylib / the 3-D map; the Unreal client is another IG
  - ../thermal/DESIGN_Thermal_Drivers.md — the external INFRARED image generator connects the same way (DDS, the drivers on the entities)
  - ../weapons/DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — physical devices in the loop: another outside node on the same bus
-->

# DRAFT — Unreal Engine as an image generator next to HROT (option B) — CE-4651

> ⭐ **`2026-12-17` (CE-11121, R-11026; cross-lane pointer from the ui lane):** the exporters named below as `hrot-building-panels` and `hrot-roadscene` are now the verbs `panels` and `roads` of ONE tool, **`hrot-ig-export`**, which also writes the ground (`ground`: core 1 m + band, §U-28's two landscapes) — see [DESIGN_IG_Export_Tool.md](DESIGN_IG_Export_Tool.md). The old executables are gone; the output bytes are unchanged. Older lines below keep the names they were written with.

🔒 User, `2026-11-16`: *"Is there any real possibility how to embed the HROT engine into an Unreal based application?"* — then, on the two options:
*"Yes, the option B looks very attractive."* · `2026-11-17`: *"we talked about Unreal Engine integration using option B, which is actually HROT engine running
in parallel to Unreal Engine plugin, and they talk over DDS. Is that recorded somewhere?"* — recorded here.

## The direction (option B)

**Unreal runs next to a background HROT and joins its cluster as an IMAGE-GENERATOR node** — just another node on the bus:

| part | how |
|---|---|
| process | the Unreal plugin starts `Hrot.ClusterRunner` (headless) as a background process, or connects to a cluster already running elsewhere |
| data in | the plugin subscribes to the **DDS Player Station (DPS)** topics that SimNetGateway's `dps` plugin publishes from inside a HROT node (positions and rotations, damage, effects, …) through CycloneDDS's native C library — the contract and the client guide: SimNetGateway `docs/clients/DPS-Client-Guide.md`, IDL in `docs/clients/idl` (DD-017/018/019). ⚠ superseded: this row first named `NED_DDS_Protocol.md` (HROT's inter-node wire) — the IG reads DPS instead. The plumbing: U-18a |
| same machine | ✅ **local sockets** (🔒 user, `2026-11-17`: *"no shared memory support, we will use local sockets"*) |
| control | the existing HTTP debug API (load, play, pause, possess) or the command topics |
| what HROT changes | nothing — the IG role exists; Unreal only subscribes and draws |

**Why B, not A** (A = the .NET runtime hosted INSIDE the Unreal process via `nethost` / `hostfxr`, the way the Stride host composes a node in-process):
B keeps two processes (a crash in one does not kill the other; each debugs normally), changes nothing in HROT, fits the cluster design, and the same client
can later point at a remote cluster or join a multiplayer session. ⇒ A only for a specific need: one executable to ship, the lowest possible latency for a
first-person player, or game code that must call the simulation synchronously (and even then HROT steps on its own threads, Unreal reads snapshots).

## The user's direction, `2026-11-17`

🔒 *"unreal should play the same role as the 3d map, including the gizmos and FPS player inputs"* · *"how to import terrains is the right question,
likely the one to be solved first as everything depends on that. I need to use the nice unreal renderer and its capability to render nice terrain. Out
terrains are minimalistic but unreal can render them in nice way. We could import our terrain to unreal to make it nicer, or vice versa."* ·
*"maybe we can author terrain in unreal is a way compatible with our terrain?"*

⇒ the Unreal client is a full **3-D map station**: it draws the world, the gizmos (selection, routes, areas, labels, the NATO symbols) and takes the
FPS player's input — the role the 3-D map has in HROT today. ⇒ **the terrain comes first.**

## What a HROT terrain IS *(measured `2026-11-17`)*

| layer | today | file |
|---|---|---|
| ground | a HEIGHT GRID — small terrains an ASCII grid (10–100 m cells, e.g. `basic-desert` 61 × 61 at 10 m); the large imported ones a TILED store (256 × 256 posts, 1 m, 16-bit) from a GeoTIFF DEM | `*.height.asc`, `DESIGN_Terrain_Import_UTM.md` §2 |
| the semantic world | ONE GeoJSON: `building` (footprint + height; interiors designed), `wall` (a line + a material: hedge, wood fence, steel plate, …), `surface` (an area of class `open` / `forest` / `water`), `prism`, `ramp`, `slab`, lone trees | `*.world.geojson` (`city-battle`: 472 buildings, 194 walls, 146 surfaces) |
| roads | the SUMO network (lanes with their geometry) + `roads.json` | `roads.json`, the `.net.xml` |
| geo | an origin (lat / lon) or a UTM frame | `terrain.json` |
| changes at run time | breaches, craters, felled trees, collapsed buildings, bulldozer cuts — replicated (Dynamic Terrain, §2b of CAPABILITIES) | the terrain feature topics |

⇒ our terrain is **minimal geometry + rich MEANING** (what each area and line IS). That is exactly what a renderer needs to DRESS it procedurally.

## How Unreal makes it look far better — dressing the MEANING, not replacing the ground

| what | Unreal feature | driven by our data |
|---|---|---|
| the ground surface | a **Landscape** from our height samples (World Partition for the large terrains); an **auto-material** blending grass / dirt / rock / sand by slope, height and noise, with **Runtime Virtual Texturing** so roads and objects blend into the ground; fine **displacement** (Nanite tessellation) for close-up relief — cosmetic only, within a few cm | the height grid + the `surface` classes as landscape layer weights |
| forests, grass, rocks, hedges | the **PCG framework** (procedural content generation) scatters trees in `forest` polygons, grass and small stones on `open`, hedges along `hedge` walls, reeds at water edges; **Nanite foliage**; free photogrammetry assets (**Fab / Megascans**) | the `surface` and `wall` features; lone trees placed EXACTLY |
| buildings | **procedural facades** on our footprints and heights (PCG shape grammar / modular kits: walls, windows, roofs, doors where our doors are); damaged variants for breaches | `building` footprints, heights, doors, interiors |
| roads | road meshes and markings along the SUMO lanes (landscape splines or PCG along a spline), kerbs, sidewalks | the SUMO network's lane geometry |
| water | the **Water** plugin (lakes, rivers, shores with foam) | `surface: water` + OSM waterways |
| sky, light, weather | **Lumen** global illumination and reflections, **Sky Atmosphere**, **Volumetric Clouds**, height fog, rain / snow particles, the sun from the date and lat / lon | our replicated weather and time of day (`WeatherConditions`, the solar position) |
| effects | **Niagara** explosions, smoke, fire, dust, muzzle flashes; **decals** and mesh patches for craters and scorch; **Chaos** fracture for a breaching wall | our effect and terrain-change messages |
| beyond the map edge | **Cesium for Unreal**: real-world terrain and imagery around the play area, georeferenced by our origin — a horizon instead of the world's end (aircraft already fly beyond the map, RS-2a) | the terrain's geo origin |
| people and vehicles (later) | MetaHumans, motion matching driven by our pose and gait | the replicated pose, stance, animation state |

## ⭐ The one rule — what may differ between HROT and Unreal

| must be IDENTICAL (it changes the simulation) | may be Unreal-ONLY (cosmetic) |
|---|---|
| ground height (a man and a tank stand on the same ground; line of sight is HROT's) · every building's footprint, height, doors and windows · walls and their materials · forest outlines and lone trees · water · roads | ground texture and micro-relief (≤ a few cm) · grass, flowers, small stones, leaves · facade detail, signs, clutter that blocks nothing · lighting, sky, post-processing |

## The direction — ⭐ the terrain PACKAGE is the contract, written and read by both sides *(lean, not decided)*

| option | what | lean |
|---|---|---|
| **A** HROT → Unreal | an exporter turns the terrain package into an Unreal level: the landscape from the heights, the semantic features as data the plugin's PCG graphs dress | ⭐ FIRST — every existing and OSM-imported terrain becomes beautiful with no hand work; one-way, simple |
| **B** Unreal → HROT (the user's idea) | the terrain is AUTHORED in Unreal — sculpt the landscape, place TAGGED actors (a `HrotBuilding` with its footprint and height, `HrotWall` splines with a material, `HrotSurface` volumes: forest / water / open, road splines) — and an exporter WRITES the same package (heights → our tiles; tagged actors → the GeoJSON; roads → a SUMO network) | ⭐ SECOND — feasible because the package's vocabulary is small; the Unreal-only dressing stays in the level, untagged, never exported |
| round trip | A and B are one MAPPING TABLE used both ways; the package is versioned by content hash (terrain versions, AQ112), so a terrain edited in Unreal is a new version every node loads | — |
| ⛔ rejected | Unreal-native data as the truth (HROT reading `.umap` / landscape assets) — HROT would depend on an Unreal installation, and the OSM pipeline and the editor's terrain tools would lose their output format | — |

## Open — to measure before a design (updated)

| # | question |
|---|---|
| U-2 | the minimal entity snapshot (pose, type, damage, person pose, effects) — which topics and rates |
| U-3 | type → Unreal asset (the DIS type / TKB class chain — the same key the 3-D map's families use) |
| U-4 | the FPS player's input from Unreal back to HROT (`ManualDrive`, station commands) and its latency |
| U-5 | the terrain export (option A): landscape sizes (Unreal needs particular vertex counts per component — pad or resample our posts), 1 m posts for the large terrains, the world-partition grid, the UTM / lat-lon frame |
| U-6 | ⭐ **the gizmos in Unreal**: HROT draws them with its own projectors (ImGui / raylib); lean — stream the projectors' PRIMITIVE draw lists (lines, rings, labels, icons in world space) to the client so ONE gizmo implementation serves both maps, rather than re-implementing each gizmo in Unreal |
| U-7 | dynamic terrain in Unreal: a breach, a crater, a felled tree, a collapsed building — which become mesh swaps, decals or a landscape patch |
| U-8 | option B's tagged-actor vocabulary and the exporter (an Unreal editor plugin) |

## Where the terrain starts — OSM straight into Unreal, or OSM into HROT then amended in Unreal? *(`2026-11-17`; lean, not decided)*

🔒 User: *"or we import from open street maps directly to unreal using some existing importer that does it nice? or we import to our terrain and ammend
it in unreal?"*

**Existing OSM → Unreal importers** (web search `2026-11-17`; vendor claims, not verified): **City Generator** and **Road Generator (OSM to Unreal)** on Fab
— roads on landscape splines, buildings and driveways from OSM through PCG graphs (a 4 × 4 km Miami recreation is shown); **Landscape Combinator** — real
DEM landscapes, OSM ways as splines, buildings from OSM; **TopoFetch** — elevation, satellite texture, buildings and roads, UE 5.8+; the old
**StreetMap** plugin (UE4, flat — no heights); **Cesium for Unreal** — streamed OSM buildings or Google photorealistic tiles, georeferenced, with only
approximate collision. ⚠ DEM support and what each exposes as data is unconfirmed.

| option | what | ⭐ verdict |
|---|---|---|
| **1** OSM → Unreal directly (one of the importers) | the nicest look fastest | ⛔ as the SOURCE: it is a SECOND interpretation of the same OSM — its building heights, road geometry and ground resampling will not match HROT's, and HROT needs its own data anyway (SUMO's network for traffic, the navmesh, line of sight, breaching). Two importers of one source drift ("one implementation per concept") — and the simulation and the picture would disagree on where a wall is |
| **2** OSM → **HROT** (our pipeline, built: DEM heights, buildings, walls, surfaces, the SUMO network by `netconvert`) → export to Unreal → **amend in Unreal** → the sim-relevant amendments exported back (tagged actors, option B above) | one interpretation of OSM; the simulation and the picture agree by construction; Unreal adds the beauty and the hand edits | ⭐ **the lean** |
| **2 + 1's generators** | in step "export to Unreal", feed the importers' PCG building / road generators OUR footprints, heights and lanes instead of raw OSM — their nice facades and road meshes on our geometry | ⭐ worth measuring (U-9): do their PCG graphs accept generic polygons / splines as input? |
| Cesium | the real world BEYOND the play area (a horizon), never inside it | ✅ as a backdrop |

| # | open |
|---|---|
| ~~U-9~~ | ✅ answered below: Landscape Combinator yes (GeoTIFF + GDAL vectors), City / Road Generator only through splines, TopoFetch no |
| U-10 | what an Unreal amendment may change and still export (a moved building, a new wall, a sculpted ditch) — the tag vocabulary of option B |

### U-9 answered from the documentation *(`2026-11-17`; three web readers — vendor docs, not tried in Unreal)*

| plugin | price · licence | takes OUR data? | fit |
|---|---|---|---|
| **Landscape Combinator** (open source, GitHub; UE 5.8, Windows + Linux) | free for personal use from GitHub; ⚠ commercial = its paid Fab listing (the LICENSE file not read) | ✅ **heightmap**: a local **GeoTIFF**, georeferenced (CRS default EPSG:4326), or a folder of `_x0_y0` tiles; Z scale 1 = real size · ✅ **vectors**: "any vector file supported by GDAL (e.g., Shapefile, GeoJSON, KML)" · ✅ **buildings** from closed footprint SPLINES, height from a `height` tag / floors from `building_levels` (⚠ whether a local file's attributes reach those tags is not stated) · ✅ **roads** from spline components | ⭐ **the best fit** — our height tiles as GeoTIFF, our `*.world.geojson` (⚠ local metres today: needs our geo frame written into it, or "Skip Coordinate Conversion"), our lanes as splines |
| **City Generator** ($99.99) / **Road Generator** ($39.99), Fab | licence text blank on both listings | ⛔ not documented: OSM import or splines drawn by hand; building height one parameter stepped by floor; roads are landscape splines; no GeoJSON / CSV / heightmap input | ⚠ usable only through a script of ours that creates their splines from our data — their docs do not promise it |
| **TopoFetch** ($49.99, commercial licence) | — | ⛔ downloads everything itself (OpenTopography, OSM, imagery); no own-file input | ⛔ out |
| Epic's PCG / Georeferencing / landscape import | free with Unreal | ⚠ not verified — the docs pages did not render for the reader | to check in an installed Unreal (`Engine/Plugins`) |

⇒ **lean for option A's first step**: export our terrain as a **GeoTIFF heightmap + GeoJSON vectors with our geo frame**, and let **Landscape Combinator** build the landscape, buildings and road splines in Unreal; dress the rest with Epic's PCG. ⚠ The first concrete test (on the Windows machine with Unreal): one of our terrains through Landscape Combinator — do the heights line up to the centimetre, and do our building heights reach its tags?

Sources: [StreetMap](https://github.com/MikeFricker/StreetMap) · [OSM importer forum](https://forums.unrealengine.com/t/plugin-openstreetmap-importer/81775) ·
[Landscape Combinator](https://forums.unrealengine.com/t/plugin-landscape-combinator-a-plugin-to-create-real-world-landscapes-free-for-personal-use/772305) ·
[Road Generator (OSM to Unreal), Fab](https://www.fab.com/listings/f205fd21-1428-4a4b-b067-a46d1a2fe86f) · [City Generator thread](https://forums.unrealengine.com/t/yazan-hanna-city-generator/2719107) ·
[Miami City Environment](https://forums.unrealengine.com/t/miami-city-environment/2856143) · [Cesium photorealistic tiles](https://cesium.com/learn/unreal/unreal-photorealistic-3d-tiles/) ·
[Cesium collision](https://community.cesium.com/t/enabling-collision-sun-shadows/27862) · [Landscape Combinator docs](https://landscapecombinator.github.io/LandscapeCombinator/) · [its GitHub](https://github.com/LandscapeCombinator/LandscapeCombinator) · [City Generator, Fab](https://www.fab.com/listings/657d0a1d-dd2f-4016-a3df-821560216c78) · [TopoFetch docs](https://topofetch.com/docs)

## ⭐ Measured on Windows `2026-11-17` — our terrain through Landscape Combinator (CE-4651, branch `unreal-ig`)

Unreal 5.8.4, Landscape Combinator 0.9.0 (GitHub `main`, compiled into a C++ project outside the repo, `D:\Work\HrotUnreal`), driven headless-ish
by the editor's own Python (`scripts/unreal/lc-measure.py` → `hrot_lc_import.py`); the export is `scripts/terrain-to-unreal.py`. Machine,
timings and every run: [`STATUS_Windows_Unreal_Terrain.md`](../../blueprints/batches/STATUS_Windows_Unreal_Terrain.md).

| measured | `basic-desert` (61 × 61 posts, 10 m) | `city-battle` (1 501 × 1 501, 1 m, UTM 32N) |
|---|---|---|
| ⭐ ground height at the posts, Unreal line trace − HROT `TerrainHeightGrid.Sample` | mean 1.1 mm, max 1.8 mm (2 000 posts) | mean 0.4 mm, max 2.3 mm (2 000 posts) |
| between the posts | max 0.47 m — ⚠ Unreal splits a cell along the OTHER diagonal (UL-6) | max 2.6 mm (2 000 cell centres) |
| placement | exactly 0…600 m (after UL-4) | exactly 0…1 500 m |
| landscape build | 1–24 s, 16 components | 18–26 s, ⚠ 10 000 components (UL-7) |
| buildings | — | ✅ all 472 built in 26 s, each on the ground (base − ground 0.0 m); ⭐ **footprints exact** (median edge 0.00 m per template); ⚠ **heights = 3 m × floors + ~1.2 m** (UL-8): +0.9…+1.7 m above ours, −0.3 m on the barn |

| # | decision / finding | why (measured) |
|---|---|---|
| UL-1 | the plugin from GitHub compiles against 5.8.4 with no change (431 actions, 333 s), its own GDAL bundled | — |
| UL-2 | drive the editor with its Python: `-ExecutePythonScript` + `EditorPythonScripting.set_keep_python_script_alive(True)`, a Slate tick callback, and the plugin's "Generation for … finished / failed" log line as the completion signal | without keep-alive the editor closes one tick after the script returns; the plugin's status is not readable from Python |
| UL-3 | the CRS handed to the plugin is its SHORT form (`EPSG:n`, or a PROJ string) — never WKT | it names a working folder after the CRS; WKT is not a valid path |
| UL-4 | the GeoTIFF's pixel north-west CORNER sits on the HROT post | the plugin puts a landscape vertex there; pixel-is-area put the landscape half a cell (5 m) off |
| UL-5 | the vector files it reads are WGS84 lon / lat | its spline importer reads every vector file as EPSG:4326, whatever the file declares |
| UL-6 | ⚠ OPEN: Unreal's landscape triangulates each cell along the other diagonal than HROT (south-west → north-east) | harmless at 1 m posts (below the 16-bit step); up to ~0.5 m between 10 m posts on a slope. Either HROT adopts Unreal's diagonal (a sim change: `TerrainHeightGrid.Sample`) or coarse terrains are exported resampled to 1–2 m |
| UL-7 | ⚠ OPEN: pad the export to an efficient component size (e.g. 127 quads) by repeating the edge posts | 1 500 quads divide only by the 15-quad component ⇒ 10 000 components (Unreal advises ~1 000); the frame-time cost not yet measured |
| UL-8 | ⚠ OPEN: building HEIGHTS do not follow ours | the plugin's height is floors × its style's `LevelHeight` (+ a wall top): no per-building metres. Options: one style per height class · scale each generated building to our height afterwards · our own generator on our footprints (the footprint half already matches exactly) |

⇒ **U-5 answered for the ground** (the frame, the padding question as UL-7, sizes); **U-9 verified in Unreal**: GeoTIFF + vectors ✅, building footprints ✅,
building heights ⚠ (UL-8). Not yet measured: road splines, walls, forests, the frame time in the viewport, the large tiled terrains (no Stechovice
package on this machine).

## ⭐ The look in Unreal — built `2026-11-17/18` (UL-9 … UL-14), and what the user asked for next

🔒 User, `2026-11-18`: *"so far it looks amazing. note we would like to have some windows transparent so that we can place character behind them -
maybe stechovice as OSM imported terrain is missing opened windows but that would be nice (later) adding to HROT as imported building post-process
to include internal floors to selected houses so that we can really place characters inside and they see outside."*

| built | how (all from OUR terrain package) |
|---|---|
| UL-9 the ground | `tools/unreal/HrotTerrain` `ImportHeights` — exact (≤ one 16-bit step) in seconds; Landscape Combinator dropped |
| UL-10 the look | `scripts/unreal/look.py` + `hrot_look.py`: sky / sun / clouds / fog / Lumen; a ground material placing Megascans surfaces by OUR cover mask (forest / water / open) and slope; soil patches |
| UL-11 trees | European beech (Nanite, Fab) at points inside OUR forests, on HROT's ground (`ScatterInstances`) |
| UL-12 roads | the ground's roads mask by OSM class (asphalt / dirt) + SUMO's junction polygons |
| UL-13 houses | each house from ITS template (`scripts/terrain_look.py`): walls by storey, the template's windows (frame + glass) and doors, a pitched roof from the imported roof volume, wall / roof materials varied; grass and ferns near the cameras |
| UL-14 road meshes | `hrot-roadscene` → HROT's own `TrafficRoadScene` (SumoSharp `Sim.Scene`: lanes, junction fills, sidewalks, markings, crosswalks) |

| # | open — the user's list |
|---|---|
| U-11 | ⭐ **transparent windows** a character can stand behind — the glass is opaque today (UL-13 draws a frame and a pane on a solid wall) ⇒ cut the wall at the template's openings and use a translucent glass |
| U-12a | 🔒 User, `2026-11-18`: *"HROT is working on converting non-enterable solid houses into houses with inner floors and windows. And to mark windows as having glass (by default) or shattered or damaged (cracks with bullet holes). We not yet done. Just record we should return to it later."* ⇒ ⏸ RETURN LATER: when HROT's building conversion lands, the Unreal houses follow the template — interior floors, and each window drawn by its STATE (glass · shattered · cracked with bullet holes), the state replicated at run time (U-7) |
| U-12 | ⭐ **enterable houses**: an import post-process in HROT that gives SELECTED imported houses their internal floors (and the opened windows OSM does not carry), so characters stand inside and see out — the HROT side first (the building template's storeys / slabs / openings), then Unreal draws what the template says |
| U-16 | ⭐ **people**: 🔒 user, `2026-11-18`: stances (stand with idle sway, crouch, prone), gaits (walk, run, crouch-run with aimed weapon, crawl), weapons (rifle, pistol, shoulder-fired tube) lowered / aimed / holstered with upper-body aim twist, fire with kick, grenade / stone throw, phone carried and used; dressed — uniforms and civilian clothes. 🔒 *"i need to show 1000+ characters in scene so the assets need to support LOD"* ⇒ every character asset on ONE skeleton with a LOD chain; tiers by distance (full skeletal + layers near, cheap skeletal mid, instanced vertex-animation / impostors far). Sources being fetched: Game Animation Sample, Lyra, Mixamo, City Sample Crowds, MetaHumans |
| U-16a | ✅ built `2026-11-19` (contact sheets, scratchpad): **the state-driven person** — `UHrotPersonState` (an actor component: HROT's per-person state lands here) + `UHrotPersonAnimInstance` (native, no graph): base = stance + gait in place, upper body = weapon + state layered from `spine_01`, an additive action (fire / reload / grenade toss), aim yaw / pitch over the spine; every change CROSSFADES (`BlendTime` 0.25 s, the stride phase kept) and the aim turns at `AimTurnRate` (240 °/s). Sources on ONE skeleton (UE5 mannequin): Lyra (rifle / pistol / unarmed, aim, fire, reload, toss, hits), Mixamo retargeted by script (`scripts/unreal/hrot_mixamo.py`: prone, crawl, kneel, phone, idles). ⚠ an unattended editor does not tick animation: the sheets pose explicitly (`PoseNow`) — the game / IG ticks normally, not yet checked there. Missing: stone throw, shoulder-fired launcher, holster, texting |
| U-16b | ✅ built `2026-11-19`: **dressed people + PLAY MODE**. The same state-driven person on the City Sample crowd bodies (`/Game/Hrot/People/BP_Person_NN`): the clip set retargeted Manny → crowd skeleton `SK_Base` by script (`scripts/unreal/retarget.py` → `/Game/Hrot/People/Anims`, same names, IK rig auto-generated, 40 clips); the weapon at `hand_r` where `weapon_r` sits on the mannequin (the crowd skeleton has none). Checked in **Simulate** (the engine ticks the people, no explicit posing): states switched live, actors moved by the host at the gait's speed (anim lab `live` row). 📐 Measured traps: ① the crowd Blueprint's LEADER is a hidden root `SkeletalMeshComponent0` (the `*_base` mesh) — Body / Top / Bottom / Shoes copy its pose, so the anim instance goes on the leader, never on `Body`; ② the retargeted clips carry the pelvis HEIGHT in `root` (the retargeter's root-motion op) — so "in place" drops only the root's horizontal travel, and the copies get `enable_root_motion` + `force_root_lock` OFF (either pins the root to the reference pose: the people sank ~80 cm); ③ the crowd body faces its actor's +Y, like the mannequin; ④ an ADDITIVE clip in the upper slot (Lyra's `MM_Rifle_Fire`) played as a pose collapsed the upper body — the anim instance now adds it on top (fading with the crossfade), so HROT's clip table may put either kind there; ⑤ first-time crowd texture builds (4K, ~750 MB each) exhausted memory ⇒ `Editor.AsyncTextureCompilationMaxConcurrency=2` in the project. Next: a uniformed soldier body (a uniform outfit on the same skeleton) and the LOD tiers for 200 people |
| U-16c | ✅ built `2026-11-19`: **the uniformed soldier + SHOTS**. Fab "US_Soldier" (user's pick: modular low-poly, its own skeleton with the mannequin's proportions — pelvis / head / hand within 0.1 cm; ⚠ **no LODs**, 15 parts, 12 materials on the body ⇒ LODs + a merge before 200 of them) gets the same 40 clips (`retarget.py --target …SK_US_Soldier_Base`). **The weapon is PART OF THE PERSON STATE** (`UHrotPersonState.Weapon` / `WeaponSocket` / `WeaponOffset`, a static or skinned mesh, null = unarmed): a component of the person, re-applied in play. **`UHrotWeaponFx::FireShot(weapon, fx, hits, normals)`** = one shot as HROT will report it: Lyra's Niagara set (`/Game/Effects`, copied as is: muzzle flash `NS_WeaponFire`, tracer, shell eject, concrete impact), driven by their `User.*` parameters the way Lyra's `B_WeaponFire` / `B_WeaponImpacts` do; a miss still draws its tracer (300 m). 📐 Measured traps: ① a Character Blueprint (US_Soldier) starts its own idle on BeginPlay ⇒ the state component re-applies our anim on its first tick (once) and on re-register; ② Character movement (gravity, AI possession) ⇒ off: HROT moves people; ③ a separate weapon ACTOR attached to a Blueprint body lost its attachment in play ⇒ a component of the person; ④ `set_editor_property` on a Blueprint person REBUILDS its components (anim reset, weapon doubled, crowd face loose) ⇒ state written without the edit notification; ⑤ hold Lyra's **SK_** weapons (Muzzle / ShellEject sockets; SM_Rifle is SK_Rifle turned 180°) with Lyra's attach transform (yaw −90 at `weapon_r`) — a body without `weapon_r` holds it where the mannequin does, transferred **through a shared animated pose** (the bone-relative offset tilted it 25°, the reference poses reversed it); ⑥ a skinned weapon's bones must refresh (its muzzle socket rides on a bone); ⑦ the body's own gun hidden (`BODY_HIDE`); ⑧ **retarget poses NOT auto-aligned** (user caught twisted feet): `auto_align_all_bones` re-aimed the feet — Lyra's clips came out toes-up ~80° on the crowd and the soldier, Mixamo's with pointed toes on the mannequin; now Manny → crowd / soldier keep the shared reference pose (identical foot axes), Mixamo → Manny aligns the ARM bones only — measured heel→ball within 0.5 cm of the mannequin on every body; ⑨ Lyra's `weapon_r` transform only on the mannequin skeleton — the crowd skeleton has its own `weapon_r` (the civilians' rifles came out reversed); measured muzzles now agree on all bodies. ⚠ the contact sheet poses explicitly ⇒ the crowd FACE (own head anim) is posed after the body, or it stays at standing height. Not yet: the impact on a surface checked in a picture, a pooled effect per weapon (one Niagara system per shot today) |
| U-16d | ✅ measured `2026-11-19`: **200 soldiers**. ① LODs generated for the soldier pack (`scripts/unreal/hrot_lods.py`, Unreal's skeletal reduction, 4 levels): 25 703 → 6 380 → 3 181 → 1 583 vertices a soldier, sections 37 → 32 → 31 → 31. ② `UHrotPersonState::MergeBodyParts` merges the parts that follow the leader (same skeleton) into ONE mesh, cached per combination and shared (Epic's SkeletalMerging plugin); sections kept. ③ the person setup is ONE module, `scripts/unreal/hrot_person.py` (`PersonKit.make`), used by the anim lab and the crowd test. 📐 Stechovice, editor, AC power, uncapped — 200 armed soldiers: street view **+5.7 ms separate → +2.4 ms merged** (empty 12.2 ms), village aerial +3.9 / +4.1 ms (far: LODs carry it, the merge does not). ⚠ single runs inside the editor — a direction, not a budget. 📐 traps: the editor throttles to 60 Hz **on battery** (`r.DontLimitOnBattery 1`) and never above the engine's SmoothedFrameRateRange (62 fps; lifted in the project's DefaultEngine.ini) — an empty scene at exactly 16.67 ms is a cap, not a cost; a person is NAMED and foldered at spawn (a later rename is an edit: the Blueprint rebuilds and leaves the weapon behind). Next: draw calls (~31 a soldier: a texture atlas / fewer materials), the cheap far tier, measured in play rather than the editor |
| U-16e | ✅ built + measured `2026-11-19`: **MANY shots, cheaply** (user: *"performance of the fire effects - there will be many"*, *"more realistic muzzle flash than the laser beam"*). `UHrotShotRenderer` (a world subsystem, ticks in the editor and in play): every MUZZLE FLASH of the world = 3 cards (one facing along the barrel, two along it) in ONE instanced mesh with Lyra's flipbook art (`T_MuzzleFlash_Directional_01_MSK`: 4 × 2 frames along U × V; B = the flash from the front, R / G = the tongues from the side — read off a channel render), 60 ms; every TRACER = a 1.5 m streak flying at 850 m/s, 1 round in 5 per weapon, in a second instanced mesh — replaces Lyra's beam drawn muzzle → impact. Materials by script (`scripts/unreal/hrot_shotfx_assets.py`; ⚠ a Power node's inputs are `Base` / `Exp`). The NEAR extras (Lyra's smoke + sparks, shell, impact) stay Niagara, pooled, each with a RATE budget per second (smoke 60, shell 60, impact 30) within range of the view (40 m; impacts 150 m). `FireShot`'s signature is unchanged. 📐 200 merged soldiers, Stechovice street view, ~970 rounds/s (10 rounds/s in 1 s bursts): **old way 125 ms (8 fps, then out of memory) → per-frame budget 22.8 ms → rate budgets ≈ 0 ms** (under the 120 fps cap); flash + tracer + 4 lights alone: 0 ms measurable; each extra alone at 8 a frame: shell +0.1, smoke +0.7, impact +2.0 ms; pooling changed nothing (the cost is running the effects, not creating them). `StartTestFire` (native) drives the measurement; `crowd.py --fire 10 [--all-niagara] [--only smoke|shell|impact]`. ⚠ the editor's frame cap moved to 120 fps (8.33 ms) in these runs: costs under it are unmeasured |
| U-16f | ✅ measured `2026-11-19`, **in PLAY mode** (Simulate, `crowd.py --play`): **200 soldiers 31.8 ms → 9.0 ms** (empty map 8.33 ms, the 120 fps cap), checked in a picture (posed, armed). Not draw calls: shown vs hidden differed ~2 ms. ① **people animate only when rendered** (`UHrotPersonState::ApplyAnimation` sets it, + URO; the anim lab alone asks `always_tick` for its off-screen rows) — always-tick cost +23 ms, when-rendered +8–10 ms; ② **`UHrotPersonState::QuietOwner`**: the body actor's tick and every hidden / meshless skinned component off (the 14 parts merged into the body and the Character's empty mesh ticked every frame in play — ~8.7 ms with NOTHING drawn or animated). Measured on the way: our layered state animation costs ~0.5 ms over the engine's plain single-clip animation for 200; animation fully frozen saved ~1 ms; forcing URO to every 8th frame ~1.5 ms. ⇒ the vertex-colour / single-material soldier (the soldier pack is textureless flat colours — `M_*` with no textures) is **parked**: rendering is ~2 ms of the old 23. ⚠ a measurement that changes a person's property with `set_editor_property` REBUILDS it in play too (its parts tick again: +8 ms) — the crowd test writes by attribute |
| U-16g | ✅ built `2026-11-19`: **combat states** (user: grenade, launcher, camos to tell the sides apart at a glance, dying / dead). ① `UHrotPersonState.bBaseLoops` = false: the base clip plays ONCE from its start and holds its last frame — dying → dead is one state (the clip HROT picks: front / back / left / right). ② the UNIFORM is person state: `MaterialOverrides` (slot → material, `ApplyMaterials`, again in play and after a merge); sides by script (`hrot_person.SIDES`): A = the pack's camo tinted woodland green, B = FLAT desert tan (⚠ measured: a tint alone left both camo-brown — the camo texture carries its own colours). ③ grenade: Lyra's full-body toss once, or its additive on any gait. 📐 Lyra's 6 death clips END MID-COLLAPSE (kneeling / bent — Lyra dissolves its dead into cubes): full falls come from Mixamo (`Dying` lies flat, held) — more requested from the user. ⏳ shoulder-fired launcher: no mesh or pose on disk (Fab / Mixamo); ragdoll: decided AGAINST as the default (user asked) — a death clip is identical on every IG channel and in replay, a ragdoll is not; an opt-in for blasts later, computed once and shared |
| U-17 | ⏳ **vehicles** (user, `2026-11-19`: *"vehicles with controllable turrets and damaged/destroyed states"*): first thinking — per-vehicle STATE from HROT (hull pose, speed, turret yaw, gun pitch, secondary weapon, hatches, lights, damage intact / damaged / destroyed + kill kind; events gun fired, hit); Unreal: hull + turret + gun as child parts rotated from the state (no animation system); gunfire through `UHrotShotRenderer` (a muzzle socket on the gun); damaged = budgeted smoke + scorch; destroyed = burnt material, fire → smoke, turret displaced. Waiting: which vehicle types, and assets with SEPARATE turret / gun parts (Fab) |
| U-17a | 📐 measured `2026-11-19` (`scripts/unreal/hrot_inventory.py`: LOD0 triangles from the asset registry, LODs, bounds, bones): **the user's vehicle packs.** ⭐ turret + gun as SEPARATE parts: **M4 Sherman** (static parts: hull 18k, turret 4.2k, main gun 1.8k, tracks 47k, wheels, hatches, interior; 4 LODs on most — the best fit) and **M103** (skeletal parts: hull `CHETI` 16k, turret `PAOTA` 7.4k, mantlet/gun `PAODUN` 2.3k, wheels `LUN` 29k, track `LVDAI` 29k with 199 bones + a track animation; 98k total, 1 LOD, ⚠ bounds ~2.8 m long = imported at the wrong scale). ⛔ ONE merged mesh (the turret cannot turn without splitting it): T-34-85 (70k), IS-3M (103k, ⚠ 13.9 m long), BTR-60PA (1.7k — cheap), the light tank of *Low Poly Armor* (3.1k), the RTS pack's three (2–3k; ⚠ two are 15–21 m). ⛔ too heavy for many on screen, no LODs: the 40 mm AA gun (533k, ⚠ 18 cm), the robotic rover (489k), the bulldozer (967k), the B-21 (561k), the OH-1 helicopter (275k), the F-16 (174k); fine: the Apache (14k), the MiG-15 (0.6k). People: two rigged characters (Rigify skeletons, ~100k triangles each, 1 LOD — heavier than the US soldier). Props: RPG-7 (20k), Strela (8.9k), sandbags / trench walls (Megascans, Nanite) |
| U-17b | ⚠ built `2026-11-19`: **the first steerable vehicle — the M4 Sherman.** `AHrotVehicle` (no tick: the state moves two pivots when it changes) built from a **kit** (`UHrotVehicleKit` data asset: parts = mesh + parent hull / turret / gun + transform; turret pivot = the ring centre, gun pivot = the trunnion, muzzle, engine deck). The kit is made by `hrot_vehicle_kit.py` from the vendor's showcase map, read by `hrot_level_probe.py` (every part placed; the Sherman's turret and gun meshes are pivoted at the ring and the trunnion) — 45 parts, interiors skipped. State: `TurretYaw`, `GunPitch`, `Damage` (Intact / Damaged = smoke from the engine deck / Destroyed = `M_HrotBurnt` on every part, fire + smoke, the turret lifted and knocked askew — a fixed pose, the same on every channel); `FireMainGun()` = an instanced flash ×8 (`AddFlash` gained a size), a light, muzzle smoke (budgeted). ⚠ measured: the parts are transient construction components, so a PLAY copy arrived without them — it builds them at `BeginPlay`. Pictured: `hrot_vehiclelab.py` (5 Shermans: intact, yaw 45 / pitch 12, yaw −150, damaged, destroyed; one fires). ✅ yaw, pitch, the wreck's fire and smoke, the knocked turret. ⏳ the burnt material reads too rust-orange; the damaged smoke is a faint wisp (too weak); the main-gun flash card is not in the 0.03 s picture (flash life 0.06 s — the capture is probably later; not proven) |
| U-17c | ⚠ built `2026-11-20` (user: *"sherman, with muzzle flash and smoke effect. And civilian cars. And aircraft. And animals"*). **Sherman:** ✅ the main gun's flash — measured, not assumed: the 0.15 s flash is not in the lab's 0-s picture, but with a 1.5 s test life (`UHrotVehicleKit.FlashLife`) it is drawn at the muzzle, lighting the ground ⇒ the lab's picture lands later than 0.15 s of game time (live at 60 fps it shows ~9 frames); ✅ the blast smoke (`P_Explosion_Smoke` ×1.5 ahead of the muzzle, growing over 2 s) — ⚠ measured: its `sparks` / `sparks_l` emitters threw firework sparks (and so did `Big_A`, dropped) ⇒ those emitters are switched off at spawn; ✅ damaged smoke ×3 (was a wisp); ✅ the burnt material darker (mostly soot). **Cars:** the City Sample vehicles as kits (`DA_City_*`: 4 cars, a van, a truck, a bus) — each part modelled IN PLACE (the wheels too: measured bounds), so a kit = the parts at the origin, no probe (their Blueprints do not load here: the City Sample game code is absent); the vendor's merged `_LOD` mesh (1.3 M triangles) skipped; ✅ textured, damaged / destroyed — `DamageFxScale` per kit (⚠ measured: a tank-sized fire hid a whole car; cars ×0.5). **Aircraft:** kits from the 10-pack (Apache, F-16, F-22, Typhoon, AC-130) + the MiG-15, centred, ⛔ **WHITE**: the pack is bare FBX (materials named `AC130_USAF_Gray` … but no textures, the colours lost on import) — needs a textured pack or our own paint. **Animals:** ⛔ the *Lowpoly Animal* pack is ONE merged static mesh (horse, cow, goat, sheep, pig, … fused, untextured) — cannot walk or be placed one by one; rigged animals with clips are needed (e.g. Epic's *Animal Variety Pack* — to be confirmed on Fab). Kits: `hrot_vehicle_kit.py` builds several per run and updates an existing kit IN PLACE (⚠ measured: a lab map referencing a kit blocks deleting it). Lab: `hrot_vehiclelab.py` takes per-entry kits or bare meshes and a fire picture series (`firePics`) |
| U-17d | ⚠ built `2026-11-20` (user: *"plain military paint for aircraft until i find something better"*; added the *Animal Variety Pack*). **Aircraft paint:** `hrot_paint.py` — one flat material `M_HrotPaint` (Color / Roughness / Metallic) + instances (`/Game/Hrot/Paint/MI_Paint_*`: olive drab, USAF grey, dark grey, silver, glass, rubber, metal, exhaust); each slot is painted by a regex over its slot + material name (glass / tyre / exhaust / interior / rotor / metal; *nacelle* = body), the rest the aircraft's body colour (Apache, OH-1 olive; F-16, Typhoon, AC-130 grey; F-22 dark grey; MiG-15 silver). ⚠ it rewrites the VENDOR mesh's slots (outside git) — every user is painted; a textured pack replaces it. **OH-1** (the Japan helicopter): the same untextured FBX (4 slots, one merged mesh, rotor not separate) ⇒ painted, kit `DA_Air_OH1` (`hrot_vehicle_kit.py` `"ground": true` = centred, lowest point on the ground, from the mesh bounds). ✅ all seven painted (pictured). **Animals:** the *Animal Variety Pack* (crow, doe, stag, fox, pig, wolf) — skeletal, textured, each its own skeleton and clips (idle, walk, run, death, rest, attack …, in-place and `_RM` root-motion variants) ⇒ no retargeting. `hrot_vehiclelab.py` gained `"skeletal"` + `"anim"` entries, `"at"` (a grid) and `"views"` (any framing). ⚠ measured: the saved single-node data alone left a one-shot death STANDING in play ⇒ the lab starts each clip in the game world and freezes a one-shot on its last frame. ✅ idle / walk / run / dead for all six (pictured). ⏳ an animal ACTOR driven by HROT state (like `AHrotVehicle` / the person), wheels and rotors do not turn |
| U-17e | ⚠ built `2026-11-20` (user: *"i need one heli one jet one transport plane but they must look right … many are broken"*; *"I'd add an animal actor that HROT drives the way it drives people — yes"*). **Aircraft — checked from three exact directions** (the lab's `"views"` gained `"az"`; ⚠ measured: the U-17d pictures were taken at an angle with neighbours and the floor's edge in frame, and read as fine). ⛔ **the 10-pack F-16, Typhoon and Apache are BROKEN in the source** (parts out of place: a one-sided wing, engines and stores beside the body, the Apache's tail and stubs scattered) — ⚠ measured: re-importing with Unreal's classic FBX importer (`hrot_fbx_import.py`, `Interchange.FeatureFlags.Import.FBX False`) gave the SAME meshes (same bounds) ⇒ the vendor's FBX itself, not our import. ✅ **the three kept: OH-1 (helicopter), F-22 (jet, 57 k triangles), AC-130 (transport)** + the MiG-15 (0.6 k, no landing gear) — each turned nose onto the actor's +X (`hrot_vehicle_kit.py` `"rot"` with `"ground"`: F-22, AC-130 180°, OH-1, MiG-15 +90°). **Animal actor:** `AHrotAnimal` + `UHrotAnimalKind` (body, `MeshYaw`, one clip per `EHrotAnimalState`: Idle / Walk / Run / Rest / Attack / Fly / Dead; a missing state plays Idle's) — ⭐ the pose is played by the PERSON machinery (`UHrotPersonState` + `UHrotPersonAnimInstance`: in place, crossfade, a one-shot held), no second player; no tick of its own; a fixed per-name time offset (neighbours out of step, the same on every channel). Kinds by `hrot_animal_kinds.py` (`/Game/Hrot/Animals/DA_Animal_*`: crow, doe, stag, fox, pig, wolf). ✅ every state pictured (`hrot_vehiclelab.py` `"animal"` entries; `"then"` = a state change in play: a running wolf → Dead). ⏳ wheels and rotors do not turn; the crow is not checked up close |
| U-17f | ⚠ built `2026-11-20` (user: *"flamethrower effect and the flame on the ground, and the flamethrower from soldier and from helicopter and from dragon. And basically everything can be burning"*). ⭐ **ONE fire implementation** (`HrotFire.h`): **`UHrotBurning`** — any actor on fire, `SetBurning(Actor, Intensity)`: `P_Fire_Big` spread over its local bounds (≤ 6, each ~2.5 m) + a smoke column, a small thing (< 1.2 m) a small fire; `SetBurningAt` = one fire at a point — ⭐ the vehicle WRECK now burns through it (was its own spawn); **`AHrotGroundFire`** — Radius + Intensity: low flames on a sunflower spiral (≤ 24) + a heart fire for a wide patch + embers + a scorch decal that outlasts the flames; **`UHrotFlamethrower`** — attach to any point (X = the stream), `SetFiring`; ticks only while firing (its landing point burns). State: **`UHrotPersonState.bFlamethrower / bFlameFiring`** (on the weapon's `Muzzle`), **`UHrotVehicleKit.FlameMount / FlameSize` + `AHrotVehicle.bFlaming`** (the OH-1's nose; the **dragon** as a kit: the Fab mesh ×6, nose turned onto +X, grounded — a STATIC mesh, it cannot flap or walk). 📐 measured (fire lab, `hrot_vehiclelab.py` `"fx"` entries): `P_flamethrower` streams along its **+Z** (−90 pitch onto X), ~10–12 m; `P_Fire_Big` ~3 m + a black column; `P_Fire_Wall` a low ~1 m flame (×2.2 for ground — at ×1 it read as flickers); `P_Fire_Small` too weak to use; `P_Molotov` a one-shot. ⚠ measured: the dragon's head is along its mesh +Y and its pivot at its centre (half underground) — the kit turns and grounds it (`hrot_vehicle_kit.py` scale-aware `"ground"`, `"flame"`). ✅ pictured: soldier, OH-1 and dragon streaming; ground fire 3 m / 7 m; a tank, a car, a soldier, a pig burning; the wreck unchanged |
| U-17g | ⚠ built `2026-11-20` (user: *"missiles in flight … the smoke trail so we can see the trajectory … four rockets fired from helicopter, RPG-7 or … Javelin, anti-aircraft missile like Igla or Stinger, and air-to-air missiles … ground to air"*). **`AHrotMissile`** — HROT sets its transform each frame + `bMotor`; the IG adds the body, the motor's flame (flash cards back from the tail) and ⭐ a **smoke trail**: puffs dropped along the path (`UHrotShotRenderer::AddPuff` — every puff of the world ONE instanced mesh, 3 crossed soft cards each, growing and fading; `M_HrotTrailSmoke`, translucent lit), `Launch()` = a backblast burst + flash, `Detonate()` = `UHrotExplosionFx`. **`UHrotMissileKind`** (`hrot_missile_kinds.py`, `/Game/Hrot/Missiles/DA_Missile_*`): Rocket70 (helicopter rocket: the AIM-120 ×0.38), **RPG7** (the user's RPG-7 — its rocket CUT out of the loaded launcher by material slot, `hrot_missile_meshes.py`, Geometry Scripting), Javelin (the Strela's missile, cut the same way, ×6.5), Manpads (Igla / Stinger: the Strela missile ×9.5), AAM (AIM-120 ×1), SAM (AIM-120 ×1.5). 📐 measured: the packs' scales are wrong (RPG-7 63 cm, Strela 18 cm, AIM-120 correct 3.65 m); every mesh's nose is along its −Y (yaw +90 onto X — measured from a still line-up, first guessed wrong); trails at 45 cm ×4 read as hair-thin lines at a few hundred metres ⇒ 50–160 cm ×5–8, opacity 0.8. ✅ pictured: the helicopter's 4-rocket salvo, the Javelin's top-attack arc onto a tank, MANPADS, air-to-air, surface-to-air. ✅ **the RPG-7 on the shoulder** (user: *"when fired, it needs to be on the shoulder"*): no RPG animation exists ⇒ the soldier takes the AIMED-rifle pose and the launcher (×1.5, its real 95 cm) takes the rifle's place along the rifle's barrel line (`hrot_vehiclelab.py` `shoulder_launcher`: the barrel from the rifle's `Muzzle` socket); on firing the loaded rocket's slot gets `M_HrotInvisible`, a flying `AHrotMissile` leaves the tube's front (`AHrotMissile::SpawnMissile` — ⚠ measured: Python cannot spawn into the play world) and `Launch()` throws the backblast behind — ✅ pictured from above: the trail forward, the backblast behind the soldier. ⚠ measured: swapping a person's weapon between a skeletal and a static mesh was a FATAL error (the destroyed `HrotWeapon` kept its name) — fixed in `UHrotPersonState::ApplyWeapon` (renamed before it is destroyed). ⏳ the shoulder hold as a person-state option (today the lab computes it). Test flights: `AHrotMissile::FlyTest` (an arc, the lab's stand-in for HROT) |
| U-17h | ⚠ built `2026-11-20` (user: *"minigun fire from a helicopter … tracer … heavy machine gun … just few per second … puffs when the round hits the surface"*). ⭐ the SAME shot path as a soldier's rifle, per-weapon settings on `FHrotShotFx`: `TracerEvery`, `TracerLength`, `TracerWidth`, `FlashSize`, impact `Dust*` (a puff where each round lands — instanced, `AddPuff`, any range, unlike the near-only Niagara impact). Presets: **`MinigunFx`** (every round a tracer, 9 m streaks — at 50 rounds/s and ~850 m/s the rounds fly ~17 m apart: a dashed stream, which the user approved as it is), **`HeavyMgFx`** (1 in 5, 3.5 m thick streaks, big flash and dust). `UHrotWeaponFx::FireShotAt` (an explicit muzzle) + **`AHrotVehicle::FireGun`** (the kit's Muzzle: the OH-1's chin). ⚠ measured: a 4 cm tracer 70 m away drew under a tenth of a pixel ⇒ **`TracerMinAngle`** (a tracer glows: at least ~2.5 mrad wide on screen). Lab: job `"guns"` (rate, target patch). ✅ pictured: minigun stream and dust; ✅ HMG tracers — ⚠ measured: over a 50 m lab range a tracer flies 0.06 s (2 a second ⇒ on screen ~13 % of the time: 18 pictures caught none); over 400 m, ~0.5 s each, caught in 5 of 6 pictures |
| U-17i | ⚠ built `2026-11-20` (user: *"can it flap his wing while flying"* → *"try doing the wing cut"*). 📐 measured: the Fab dragon (glb) has NO skeleton and NO animations; its 6 'parts' are one ~660 k-triangle mesh split into chunks that each span the whole body. ⇒ **the wings CUT out**: `hrot_mesh_cut.py` (Geometry Scripting) profiles the vertices along the wingspan (the body \|x\| < 20, a wing a strip y 3–37 beyond) and splits the mesh by boxes into `SM_Dragon_Body` (508 k) + two wings (76 k each). The kit gained **wing parts**: `EHrotVehicleParent::WingLeft / WingRight`, `UHrotVehicleKit.WingLeftPivot / WingRightPivot` (the shoulders) + `FlapAmplitude` / `FlapRate`; **`AHrotVehicle.bFlying`** beats them (a rigid roll about each shoulder, both up together) — the actor ticks ONLY while flapping. ✅ pictured: the beat (down / up / up / down), the body without a hole, the resting dragon unchanged. **The BOB** (user: *"synchronized up/down motion on top of HROT steady altitude"*): a **`Lift`** component between the actor (HROT's transform, never moved) and everything the vehicle is — parts, turret, wings, flamethrower, riders (`UHrotRiding` seats on it) — rises `FlapBob` cm with the beat: wings down → body high, wings up → body low. ⚠ measured (five identical side pictures against reference lines): a positive beat angle LOWERS the wings, so the first sign had the body rising with them — flipped and re-pictured ✅ (the dragon: 60 cm). ⚠ a rigid flap, no fold; still ~660 k triangles, no LODs |
| U-17j | ⚠ built `2026-11-20` (user: *"a character like human could be placed on the back of the animal … the deer … best if it will work also with the dragon … two seats, one for the driver and the other for the passenger … Mixamo animation for driving"*). **`FHrotSeat`** (name, a bone to ride on — an animal's spine follows its stride — an offset in the mount's frame, the seated clip) on **`UHrotAnimalKind.Seats`** and **`UHrotVehicleKit.Seats`**; **`UHrotRiding::SitOn(rider, mount, seat)`** / `GetOff` — the rider placed upright in the mount's frame, attached keeping that, its person state playing the seat's clip. The user's Mixamo **Driving** clip imported and retargeted onto the US soldier (`RTG_Driving_mixamo_com`, `animlab.py` group `seated`). Seats (`hrot_animal_kinds.py` / `hrot_vehicle_kit.py` `"seats"`): the stag's driver and passenger on its back, the dragon's at the base of its NECK (user: *"move the dragon seat forward, closer to the neck … now the rider is flying above the back"*): 📐 measured — the body's vertices profiled along a 36 cm strip down the spine (`hrot_mesh_cut.py` `"within"`): the back's top at mesh z ≈ 2–3 for y 10–22, the neck rising from y 23 ⇒ in kit space the back is at ~250 cm (the first seats at 330–340 hung ~90 cm above it); seats driver (128, 0, 266), passenger (85, 0, 261) = the back + 17 cm (a rider actor's origin is its hips). ✅ pictured: two soldiers riding the walking stag; two sitting ON the flying dragon's back behind its neck. ⚠ the car pose: legs forward, not astride; from straight side-on a raised wing hides them; seats on the mount's root today (the stag's spine bones logged for a stride-following seat: `STAG_-Spine1` ~96 cm) |
| U-17k | ⚠ PARTLY built `2026-11-20` (user: *"deal with the sounds, like shots, detonations, flamethrower hum, hit sounds … rotor … tracks … dragon wing whoosh"*; *"Sounds should play on any IG channel. And relatively to the camera position and direction"*). ⭐ ONE path: **`UHrotShotRenderer::PlaySound`** — heard from the view (each channel's camera is its listener), arriving after distance ÷ `SpeedOfSound` (the flash first, the bang later), `SoundRange`. Sounds on **`FHrotShotFx`** (shot + impact: Lyra's `MSS_Weapons_Rifle_Fire`, `ATT_Rifle`, `SCON_Guns_StopFarthest`, `sfx_ImpactDefault`; HMG / minigun = the rifle pitched — ⚠ stand-ins) and per blast kind in `UHrotExplosionFx` (Lyra's `MSS_Explosions_Grenade`, deeper and louder for rocket / mortar / tank HE — ⚠ stand-ins). Lyra's `/Game/Audio` copied from the Lyra project (309 MB, same engine). 📐 measured (the lab's per-sound log, `bLogSounds`): a tank shell 343 m away started **1.013 s** after its flash; shots and impacts 21 / 60 m away 0.06–0.19 s; all on the play world's device, its active sounds rising. ⚠ **the project must set `[Audio] UnfocusedVolumeMultiplier=1.0`** in `Config/DefaultEngine.ini` (set here; the engine default 0.0 SILENCES any window not in focus — every IG channel but one). ⚠ NOT proven audible: the lab's hidden editor records exact silence even for a 2D sound, though the device is soloed (`ActivateWorldAudio`) and real-time audio is on — an editor-Simulate quirk; a standalone / visible run is the audible check. ⏳ loops (flamethrower, rotor, tracks, missile motor, the dragon's whoosh) and real heavy-weapon sounds: no assets yet (Lyra has none) — a library is needed (the user was pointed at the Sonniss GDC bundle) |
| U-17l | ⚠ built `2026-11-20` (user: *"a motorcycle model … can we use the driving pose with it?"* → *"add a passenger behind the driver … just want to be prepared for HROT sending the passenger"*). The user's bike (`/Game/Bike`, `SK_rsg_bike_UE_04`: a Chaos-vehicle pack — one SKINNED mesh, 2.7 m, textured; bones `FR` / `RR` (wheels), `rudder_bone` (fork), `suspension_F`). ⇒ the kit gained a **skinned body**: `UHrotVehicleKit.SkinnedBody` / `SkinnedTransform` (shown in its rest pose on `Lift`; burnt with the parts when destroyed); `DA_Motorcycle` with two **seats** (`hrot_vehicle_kit.py` `"skinned"`, `"seats"`): driver at the front of the saddle (10, 0, 148), passenger snug behind (−38, 0, 144) — placed by the user from the pictures (driver up 30 / forward 30, then back 10 / down 10; passenger up 10 / forward 10); both the Driving pose — ⚠ measured (user: *"sitting way too low, below the saddle … too far from handlebars"*): a person actor's origin is the capsule centre, and in the seated pose the hips sit ~40 cm BELOW it — the first seats (−24, 88 / −62, 96) put the hips ~40 cm under the saddle; raised 40 cm and 14 cm forward — the same `UHrotRiding::SitOn` as the stag and the dragon. ✅ pictured: driver + passenger from four sides. ⚠ the Driving pose: the hands fall short of the bars, the legs a car's; ⏳ wheels spinning / the fork steering from HROT's state (the bones are there) |
| U-17m | ⚠ built `2026-11-20` (user: *"do we have some apc vehicle? HROT supports embarkation … likely not rendering entities that are embarked INSIDE a vehicle … HROT will later send you more info on how this is described"*). **Transport vehicles** from the user's packs (📐 measured `hrot_inventory.py`): the **BTR-60PA** (8-wheeled APC, 7.45 m, 1.7 k triangles, one merged mesh) → `DA_BTR60`; the RTS pack's **ATV** (an armoured 4×4 truck, 5.1 m, 3 k) → `DA_ArmoredTruck`. ⚠ both UNTEXTURED (white) ⇒ the plain paint (`hrot_paint.py`, olive drab; the ATV's wheels rubber — its own material slot); the BTR is ONE material, so its wheels were CUT out (`hrot_mesh_cut.py`: the triangles inside two side boxes |x| 100–150, z < 140 → `SM_BTR60_Wheels` 962, `SM_BTR60_Hull` 728) and painted rubber (user: *"paint the BTR wheels in much darker color"*), the kit = both parts; ⚠ the RTS pack's `*_LOD4/5` assets are MATERIALS, not meshes (only `*_LE` are vehicles); its other two are 15–21 m (wrong scale). Both turned nose onto +X and grounded (`hrot_vehicle_kit.py`). **Embarkation, the IG's half**: **`UHrotRiding::Embark(person, vehicle)`** — attached to the vehicle (it travels with it), HIDDEN, its skeleton not updated (an embarked soldier costs nothing to draw); `Disembark` = detached and shown where it is (HROT places it next). ✅ pictured before / after: three soldiers by the BTR, two embark at 8 s and are gone, one stays. **Turnable guns** (user: *"cut the machine gun/turret on the top of the vehicles and make it turnable"*): 📐 measured (vertex profiles above each roof): the BTR's MG (z 216–261, its post at mesh y ≈ 146) and the truck's weapon station (z 250–299) CUT out (`SM_BTR60_MG` 194, `SM_ATV_MG` 184 triangles; painted dark grey) and put on the kit's **GUN** pivot — `hrot_vehicle_kit.py` mesh parts now take `"parent": TURRET | GUN` (placed relative to that pivot) — turret pivot at the post, gun pivot at the trunnion, the muzzle set: HROT's `TurretYaw` / `GunPitch` turn them as on the Sherman, `FireGun` fires from the muzzle. **Matte finish** (user: *"recolor the wheels to much darker"*, *"too shiny … unrealistic for a military vehicle"*): ⚠ measured — the paint's default specular 0.5 made near-black rubber read mid-grey and the olive roof glare pale; `M_HrotPaint` gained a `Specular` parameter (`hrot_paint.py` adds it to the existing base), rubber 0.006 / rough 1 / specular 0.1, the body paints rough 0.92 / specular 0.2 (shared instances: the aircraft follow). ✅ pictured: straight, turned (BTR 60° / +15°, truck −45° / +10°) and firing the HMG. ⏳ how HROT describes embarkation (to come from the HROT side); the wheels static |
| U-18a | ✅ built `2026-11-20`: **the DDS PLUMBING** (user: *"the idl is still changing so pls do just the plumbing"*). Reads the **DPS** contract (SimNetGateway `docs/clients/DPS-Client-Guide.md`, committed IDL `docs/clients/idl`, DD-017/018/019) — ⛔ no topic is mapped onto actors yet. ⭐ **Nothing contract-specific is hand-written**: `scripts/unreal/dps_gen.py` ① copies CycloneDDS C (headers, `ddsc.lib`, `ddsc.dll`) from the CycloneDds.NET native build (`D:/Work/CycloneDds.NET/artifacts/native-install`, idlc 11.0.1 — no source build needed) into `Source/ThirdParty/CycloneDDS`, ② runs `idlc -l c` on the committed IDL into `Source/HrotDps/Private/Generated`, ③ writes the topic table (name, idlc descriptor, QoS) from the gateway's `[DdsTopic]`/`[DdsQos]` attributes in `DpsTopics.cs` — ⚠ the QoS is NOT in the IDL and a durability mismatch fails the match silently. Both outputs are git-ignored: after a contract change, re-run the script and rebuild. **Runtime module `HrotDps`**: `FHrotDpsClient` — one participant in the station's domain + partition, a reader / writer per topic made on first use with the gateway's QoS, `Poll()` takes on the GAME THREAD (DDS buffers between frames: state topics keep the latest per instance, events 1024) and calls handlers with `FHrotDpsSample` (the idlc struct + valid / alive / disposed); `Write()` for the player topics (automatic liveliness with the contract's lease). `UHrotDpsSubsystem` (engine subsystem) polls every frame; console `hrot.dps.start <domain> <partition>` · `hrot.dps.stop` · `hrot.dps.stats`. ⚠ measured: `ddsc.dll` is delay-loaded and loaded by full path from the plugin's Binaries (Windows does not look there); the C sources need `UndefinedIdentifierWarningLevel` off (CycloneDDS tests `__GNUC__` with `#if`). ✅ **proved** (`scripts/unreal/hrot_dps_probe.py`, commandlet): a C# stand-in publisher using the gateway's own protocol assembly (CycloneDDS.NET 1.2.20, as the gateway) wrote Session, 2 Entities, EntityState at 50 Hz and 50 Fire on domain 77; Unreal matched all of them and decoded every field exactly (strings, int64 type id, quaternion, bank, Fire origin), the late-joined Session/Entity arrived (TRANSIENT_LOCAL), the Entity dispose arrived as a key-only sample. ✅ **re-run on DPS round 4/5** (gateway `75de5e9`, DD-020: rate classes, `PersonAim`, timed motions as start time + target + duration, contract enums, `Session.Vocabulary`): regenerated with no hand edit — 35 topics, 31 subscribed, same decode; `dps_gen.py` now also fails when a topic named in `DpsProtocol.cs` is not parsed from `DpsTopics.cs` (the gateway added a `[DpsRate]` attribute in front of `[DdsTopic]`; a pattern miss would have dropped the topic silently). ⏳ next: the mapping (entities → actors, dead reckoning, frames) once the contract settles; a run against the real gateway in HROT's `showcases/player-station` |
| U-18b | ✅ built `2026-11-20`: **the DPS WORLD — entities as actors, moved on the sim clock** (user: *"what we can do now already - some basics like entity locations and damage state…"*; developed against the stand-in publisher, HROT + the real gateway only when ready). `UHrotDpsWorld` (`Source/HrotDps`, a game / PIE world subsystem): `Start(domain, partition)` restarts the DDS client (so this world's readers get the late-join history) and takes `Session` / `Entity` / `EntityState`; an entity gets an actor once it has both; a not-ALIVE sample removes it; a new `WorldEpoch` drops everything. ⭐ **Which model**: `KitsByType` (the contract's type id) → `KitsByDis` (DIS prefix, longest wins) → `KitsByDomain` → a plain box, so nothing is ever invisible; people are a stand-in (`PersonMesh` + a looped `PersonClip`, `PersonMeshYaw`) until their animation is mapped; Munition / Animal are counted, not drawn yet. `EntityState.Damage` → `AHrotVehicle::SetDamage` (intact / damaged smoke / destroyed fire). ⭐ **Motion** (`HrotDpsMotion`, pure functions + 3 automation rails `Hrot.Dps.Motion.*`): all math in the contract's frame (m, ENU, forward +x), converted once — position `(x, −y, z)·100` (the terrain importer's +Y = south), rotation `(−x, y, −z, w)`; the guide's LIVE curve: second-order dead reckoning (the SENDER's reference model, so the error stays within its 0.05 m / 1° thresholds), held after 10 s; `EntityState.Bank` as a look-only roll. ⭐ **Sim clock** (`FHrotDpsClock`): moves only FORWARD on samples (a late joiner's history carries old times), runs at `Session.TimeScale`, 0 while paused. ⚠ **measured, three defects found by the scene test and fixed**: ① a kit loaded on its first spawn stalled the editor ~9 s inside the poll → the kit table is loaded at `Start`; ② a correction blended from the last DRAWN pose (a frame old, or a stall old) pulled every entity back by a frame of travel (5 m after a 1 s stall) → from where the old curve puts it NOW; ③ a lerp from a FIXED start pose trails a moving entity by up to v·0.25 s/4 (0.75 m at 12 m/s) at every sample → the correction is an OFFSET riding on the moving curve, fading over 0.25 s (rail: a sample that agrees with the curve changes nothing). ✅ **proved** (`scripts/unreal/hrot_dps_scene.py`, editor + Simulate; the stand-in publisher sends like the gateway — threshold against its own dead reckoning + 5 s heartbeat — and writes the truth): 6 entities (BTR-60 by DIS prefix, armoured truck by type id, Sherman by DIS, Apache by domain, a walking soldier, an unknown type → box), 24 s; shown position vs truth at the same sim time — median 0.0–0.9 cm, p95 ≤ 3.2 cm (the 12 m/s Apache on a 25 m circle), the truck 0.1 cm; actor yaw within 1.5° of the true heading (screen pictures top-down confirm the axes); the Sherman went damaged → destroyed, the Apache's dispose removed it, the writer leaving removed all. ⚠ open: the contract does not state the FRAME of `AngularVelocity` (taken as world) — ask the gateway owner; the type → kit table is the test's, the product table (HROT's TKB types → kits) is still to make; `HrotTerrain` is an Editor module that `HrotDps` now depends on (fine for the editor-run IG, a split before a packaged game). ⏳ next: Fire / Detonation / Effect onto the existing weapon and blast effects, `VehicleLook` + `Articulation`; then the live run against HROT. |
| U-18c | ✅ built `2026-11-20`: **SHOTS AND BLASTS from DPS** (the next step of U-18b; on the gateway's round 6, `12bdbd9` — `PersonState.StanceFrom` added, regenerated with no hand edit, the U-18b rails and scene unchanged). ⭐ **Drawn from what the station SENDS** (the guide: *"where DPS carries the result, Unreal draws what it receives and does not re-derive it"*), onto the effects U-17 built: `Effect` MuzzleFlash → `UHrotShotRenderer::AddFlash` at the anchor's muzzle (`AHrotVehicle::MuzzleTransform` for a kit, else the effect's own position and rotation; size `Effect.Size × FlashPerMetre`, ⚠ a first guess) · `Effect` Explosion → `UHrotExplosionFx::Explode` by size class (Small → Grenade, Medium → Rocket, Large → TankHE; no class → by `Size`) · `Fire` MachineGun / Autocannon → a tracer from `Fire.Origin` along `Fire.Velocity` out to 500 m + the heavy MG's sound (HROT's `FireStreams`: tracers are the client's rule, not on the wire; ⏳ its dash spacing not ported) · `Fire` SmallArms → the rifle sound · `Fire` TankGun / Howitzer → `AHrotVehicle::FireMainGun` (the kit's tuned flash, blast and smoke) — and the Effect flash anchored to that vehicle within 0.5 s is then SKIPPED, so one shot is one flash · `Articulation` turret 0 → `SetAim(−deg(Azimuth), deg(Elevation))` (kept on the entity, applied at spawn too) · `Detonation` counted only (its blast and mark come as `Effect`). Not drawn yet, counted as such: ground marks, wreck flame / smoke effects (the vehicle's own damage look stands for them), Fire of rockets / missiles / mortars (their rounds are entities, later). `UHrotDpsWorld::EventCounts()` says what was drawn per kind. ✅ **proved** (`hrot_dps_scene.py` + the stand-in's `SceneEvents`; pictures now timed on the SIM clock): sent 41 Fire, 44 Effect, 3 Detonation, 143 Articulation → drawn 3 main-gun shots (their 3 Effect flashes skipped as the gun's own), 38 tracers, 38 flashes, 1 Grenade + 1 Rocket + 1 TankHE explosion, 117 turret updates (KEEP_LAST 1 per instance: the newest per frame); the shot renderer reported up to 14 live tracers and flashes on 372 frames; positions unchanged (medians 0–1 cm). ⚠ measured: a tracer at 850 m/s crosses the 30 m around its gun in 0.035 s — a picture of a burst rarely shows one; the renderer's `LiveTracers` is the proof, not the frame. ⏳ next: `VehicleLook` (part damage, kill kind, burning / smoking, openings and the rotor spool as timed motions), then PEOPLE (stance timing is now complete on the wire: `StanceFrom` → `TargetStance` from `StanceChangedAt` over `StanceSeconds`; posture, `PersonAim`, seats), then the live run against HROT `coordinator` (the gateway tests at `c5f8c1971`). |
| U-18d | ✅ built `2026-11-20`: **PEOPLE from DPS** (user: *"People first, for sure."* — the stance timing is complete on the wire since the gateway's round 6). ⭐ **`UHrotPersonKit`** (`HrotTerrain/Public/HrotPersonKit.h`, the person twin of `UHrotVehicleKit`): one body as one asset — the Blueprint or mesh, its leader mesh's yaw and height on the actor, the components to hide, the rifle and its grip, the two sides' camouflage, and the **clip table by ROLE**; built by `scripts/unreal/hrot_person_kit.py` from what `hrot_person.PersonKit` already measures (no second copy of those rules). `DA_Person_USSoldier`: 24 roles, none missing (yaw −90, z −90 cm, rifle at `hand_r`). ⭐ **`HrotDpsPeople`** (pure rules, 2 rails `Hrot.Dps.People.*`): `Look()` PersonState → roles — `<Rifle|Unarmed>.<Stand|Crouch|Prone>.<Idle|Walk|Run>` (gait from speed on HROT's LocomotionBlend thresholds, with hysteresis), the posture on the upper body (`Upper.Ready` hip-fire / `Upper.Aimed` ADS; none prone), a stated stance transition (`StanceFrom` → `TargetStance` from `StanceChangedAt` over `StanceSeconds`: a crossfade that long, crouch→prone its own clip played once at length/seconds), dead = the death of the stance he fell from once and held, incapacitated = dying, phone / wave / throw, hidden while seated inside (`SeatVehicleId`, not exposed); `Fallback()` when a body lacks a role; `Aim()` HROT's rule (guide "People aiming" = `Hrot.Look` `UpperBody.TryAim`): shoulder 1.31 / 0.98 m, twist ±75°, pitch ±35°, none under 0.1 m, none prone or dead, the target's chest (its shown position + 1 m) or the stated point, eased 0.12 s on SIM time. `UHrotDpsWorld` takes `PersonState` + `PersonAim`, spawns the kit's body (a Character: no AI possession, its movement off), and writes `UHrotPersonState` every frame (clip, loop, crossfade, play rate = speed / the clip's own, 0 while paused, the rifle in or out of the hand, the aim). ✅ **proved** (`hrot_dps_scene.py` + the stand-in's `PeopleScene`: 11 soldiers + a walking enemy): all 19 checks — at ease, walk-ready, run, crawl, phone, wave, hidden in a vehicle, the walker; P6 stand → crouch (0.6 s) → `Transition.CrouchToProne` once over 1.2 s → prone idle → stand (1.0 s); P7 `Death.Crouch` once; P2's twist follows the enemy (−39.7 → −26.3 → +6.0 vs the geometry's −37.5 / −25.0 / +7.6), P3's crouched aim at a point 31.0° / −2.4° exact; ON SCREEN P2's shoulder line turned −48° for a −45° change of the asked twist. ⚠ **measured, three traps of the MEASURING, none in the product** (they cost a wrong "fix", reverted): ① people animate only when rendered (the product default) — a bone read off screen is a stale pose, so a test reads bones only with `ALWAYS_TICK_POSE_AND_REFRESH_BONES` on (test only); ② a held skinned rifle's `Muzzle` socket lagged the hand by frames — measure the shoulder line (clavicles), not the weapon; ③ `unreal.Rotator(a, b, c)` is (ROLL, PITCH, YAW) — a probe spawned the soldier pitched over and "showed" a broken twist; with the yaw named, U-16a's spine twist is exact on the soldier and the mannequin (±45.0°). ⚠ open: the soldier's standing idle with a rifle is Lyra's hip-fire pose (raised) — no relaxed rifle idle in the pack; the head turn (`HeadYaw`, look target) is not drawn (the anim instance has no head layer); seats shown in place, carrying, gestures beyond wave / throw, the second body (insurgents) and side → kit choice, crowds' LOD at 1000+. ⏳ next: `VehicleLook`, then the live run against HROT. |
| U-18e | ✅ built `2026-11-20`: **THE FIREFIGHT from DPS** (user, asked whether shooting, hitting and their effects were tried: *"Yes, please."*). ⭐ **Explosion effects by HROT's TYPE** (`Effect.EffectType`, vocabulary `hrot/1` = `EffectTkbCatalog`): ⚠ measured — HROT's `ExplosionSmall` (7111, 0.8 m) is a BULLET's IMPACT PUFF and the inert-round puffs (7115/7116), the backblast (7161) and the gun blast (7162) are Explosion effects too; U-18c's size-class mapping would have drawn every bullet hit as a grenade. Now: puff → `UHrotShotRenderer::AddPuff` (HROT's size and lifetime; lighter on a building, a SPARK on a vehicle), backblast / gun blast → a dust cloud (a main gun's own skipped), 7112 / 7113 / 7114 → Grenade / TankHE / Mortar blasts; an unknown type falls back by size. ⭐ **A soldier's shot**: `Fire` from a person → his sound (and the machine gun's tracer; HROT's `FireStreams` draws none for small arms) + the **kick** (`Action.Fire` = `MM_Rifle_Fire`, ADDITIVE, held at its time since the shot); the MuzzleFlash Effect anchored to him → a flash at **his rifle's `Muzzle` socket**. `Impact` → the surface's sound + Lyra's chips near the view (the puff is the Effect). `Detonation` on a person → the **flinch** (`Hit.Front` = `MM_HitReact_Front_Hvy_01`, also ADDITIVE — ⚠ measured: played as the body clip an additive collapses the pose, so both ride the action layer; not while he goes down, prone or hidden). `ManDowned` counted (the fall is his `PersonState`). ⭐ **Rounds in flight** (`Round` + `MunitionLook`, Domain Munition): a motor or a smoke trail → the U-17g `AHrotMissile` (`MissileKindsByType` / `DefaultMissileKind`; `Launch()` = its backblast; the motor flame while `now − LaunchedAt < BurnSeconds`; the trail as it moves; removed with its entity — the blast is the Effect, never `Detonate()`); else a small body of its `MunitionLook` size (≥ 6 cm). ⚠ **measured, a product bug the pictures caught**: `Place()` set the full actor transform → scale 1: the grenade flew as a 1 m ball (and U-18b's unknown-type box was never box-sized) — the actor's scale is kept now. ✅ **proved** (`hrot_dps_scene.py` + the stand-in's `FightScene`: two squads, a concrete wall, a BTR; `EventCounts` against what was SENT, one for one): 17 rifle shots, 16 MG tracers, 34 flashes all at a rifle's muzzle (the RPG launch flash on B3's included), 15 soil + 16 concrete impacts, 33 puffs and no bullet drawn as a blast, 1 backblast dust cloud, 2 blasts, 2 hits + the flinch on the standing one, 1 man down → `Death.Stand`, the throw, kicks, the RPG drawn as `DA_Missile_RPG7` (flame, trail, its blast destroying the BTR), the grenade as a 6.5 cm body lying until it blew — 0 failed. ⚠ **test traps (not the product)**: a high-res screenshot is taken at a LATER render — moving the camera for the next picture first changed the earlier one (two close pictures came out the same); the test now waits for each file. Each picture stalls ~0.7 s, and a 0.8 s flinch inside a stall is never drawn — so short looks are proven by counts of what STARTED on screen (`drawn: flinch`, `drawn: <role>`), not by sampled looks. ⚠ open: HROT's impact puff (0.8 m, 0.35 s, sand colour) is faithful but hard to see on sand — whether the IG exaggerates it is a look decision (the user's); ground marks and the wreck flame / smoke effects not drawn; a person's other weapons (pistol, the RPG tube on his shoulder); casualties' blood; the dash spacing of tracer streams. ⏳ next: `VehicleLook`, then the live run against HROT. |
| U-18f | ✅ built `2026-11-20`: **VEHICLES AND AIR FIGHTING from DPS** (user: *"exaggerate a little bit to make it better visible … test that you can turn the turrets and fire from tank cannon and from the machine gun mounted on the APC vehicles, and that there are tracers … so that we know where we are aiming … fire from helicopters … the minigun and the rocket … RPG launch from the tube on the soldier … burning vehicles"*). ⭐ **Tracer STREAMS — HROT's `FireStreams` ported 1:1** (`Hrot.Look/Effects/FireStreams.cs`, `Dashes`): every machine-gun / autocannon shot shows, for 0.35 s, 1.8 m dashes every 5 m running out at 900 m/s from the gun's muzzle AT EACH INSTANT (a turning turret carries its stream) toward its target (a person's chest) else along the shot 300 m, ≤ 500 m, fading 1 → 0 — a dashed line that shows where the gun aims. `UHrotShotRenderer::AddDash` (new: a dash for the next frame only, drawn with the tracers' glowing cards); `UHrotDpsWorld::DrawStreams`. ⚠ measured: U-18c's one streak per shot at 850 m/s showed as specks — not an aim. ⭐ **A vehicle's gun**: its machine-gun stream and flash start at ITS KIT's muzzle (`UHrotVehicleKit::Muzzle` — the BTR-60 and armoured-truck MGs cut out and turnable in U-17m, the Sherman's cannon); a kit with no gun (the Apache) uses the station's origin. ⭐ **The RPG tube**: `TkbType` (subscribed; HROT's JSON, PascalCase, enums by name — `descriptors[type=WeaponSuiteDto].data.Mounts[i].Category`, read case-insensitively) gives a type's mounts; while `PersonState.ActiveSlot` selects a Rocket / ATGM mount the soldier holds `UHrotPersonKit::Launcher` (the Fab RPG-7, ×1.5) at `LauncherOffset` — measured by `hrot_person_kit.py` with the vehicle lab's `shoulder_launcher` rule (70 cm behind the rifle's muzzle, 8 cm up, along its barrel) once instead of on a posed soldier — in the aimed pose; with no type data, for 1.5 s after a rocket shot. ⭐ **Helicopter rockets**: `MissileKindsByType` (Hydra 70 → `DA_Missile_Rocket70`): the U-17g missile, its motor for `BurnSeconds`, its trail. ⭐ **Burning**: `VehicleLook` subscribed — a kill or `Burning` → destroyed (fire, then smoke), `Smoking` or a hurt part → damaged; the shown damage is the worse of it and `EntityState.Damage`; a `WreckFlame` effect on a vehicle → its destroyed look, off one → an `AHrotGroundFire` for the effect's lifetime (`WreckSmoke` → a long dark puff). ⭐ **Puffs exaggerated** (tunable `PuffSizeScale` 2.5, `PuffLifeScale` 3, `PuffMinLife` 1.5 s, brightness 0.8 / 0.85 — ⚠ measured: ×1.6 and a darker 0.4 rendered as faint bluish dots: a dark puff draws MORE transparent, not more visible). ✅ **proved** (`hrot_dps_scene.py` + the stand-in's `VehicleScene`: the Sherman's turret turns to a truck and fires twice — the truck blows up and burns; the BTR-60's MG turns and fires 5 s; an Apache at 25 m fires its chain gun 5 s then 4 Hydras; a soldier switches to his RPG (ActiveSlot → the Rocket mount of his `TkbType`) and hits a second truck, which smokes, then burns; a wreck fire on open ground): 22 / 22 — turrets, 2 cannon shots, every MG / chain-gun shot a stream (the BTR's all from its kit muzzle), 45 flashes, 5 missiles (Hydras as `DA_Missile_Rocket70`), 7 blasts, the puffs, the backblast, the tube only while the rocket slot is selected, both trucks burning, the ground fire; pictures: the BTR's dashed stream from its gun to the impacts, the Apache's streams to the ground, rockets on their trails, burning wrecks. ⚠ **test traps**: a high-res screenshot renders ~0.5–1 s after it is asked — a 0.35 s stream or a 1 s puff is gone by then unless the burst lasts (bursts of 5 s); the first run after a C++ rebuild stalled the editor ~13 s loading packages (the stand-in played meanwhile) — rerun. ⚠ open: the Apache kit has no gun muzzle (its stream starts where the station says); the tube is shown in the rifle's aimed pose (no RPG clip); the minigun of a door-gun helicopter is the same rule (Autocannon / MachineGun) but no such kit exists yet. ⏳ next: the live run against HROT. |
| U-18g | ✅ run `2026-11-20`: **LIVE — Unreal on the REAL station** (user: *"Yes, sure"* to the live run; *"you will need to import one of the mini terrains … because the scenario is using one of the terrains"*). ⭐ **Set-up, reproducible**: HROT `coordinator` `4a3800d29` in a WORKTREE (`D:/Work/HROT-live`, detached — the `unreal-ig` checkout untouched), Release `Hrot.ClusterRunner` (1 min 35 s); SimNetGateway `35c9536` built with `HROT_ROOT` = that worktree (⚠ `../hrot` resolves to the `unreal-ig` checkout on Windows: names ignore case) and packaged with `scripts/package-extension.sh` from Git Bash (⚠ the solution's test project calls `bash` in a post-build step: fails from PowerShell, the plugins are fine); `simnetgateway.json` `{dps: {domain 5, partition ig-live}}`; the editor hidden with `HROT_DEBUG_API_PORT` 8111; `POST /scenario/load/live showcases/player-station` (it stays paused), Unreal joins, THEN `POST /sim/play` — the firefight is in the first minute. ⭐ **demo-city in Unreal** (`/Game/Maps/demo_city_look`): the scenario's terrain is FLAT (its world has no `heightGrid`: groundZ 0 over 0…800 m) — the exporter refuses a flat terrain, so a scratch COPY gets a synthesized flat grid at groundZ (`flat_copy.py`, scratchpad) and coordinator's own `scripts/terrain-to-unreal.py --look` + `scripts/unreal/look.py` build it unchanged: the ground, HROT's 169 buildings in place, sky. ⏳ the exporter itself could treat a world without a heightGrid as flat at its groundZ (a small change in coordinator's script; not made from this lane); SUMO roads are not exported. ✅ **measured live** (75 s from the first shot; `scripts/unreal/hrot_dps_scene.py` with `map`, `simBase: join`, pictures that `follow` a unit): 75 rifle shots each with its flash at the shooter's rifle and the kick, 44 detonations (40 hits on soldiers, 5 flinches), 8 men down (dying, prone deaths), 77 impact puffs on soil / concrete, 3 sparks on vehicles, the 8 kg breach as a Mortar blast, 4 vehicles destroyed / burning and 11 damaged, soldiers walking, running, crouching, going prone through the transition clip; Blue in woodland, Red in tan; every unit on demo-city's ground where HROT has it. ⚠ **measured live, fixed in the product**: ① 510 of 551 entities were Domain Other — HROT's DOORS (sent as entities with no state yet), groups, score holders, the terrain's own buildings — each drawn as a 5 m box (one under Rifleman 1) ⇒ Domain Other is counted, never drawn; ② every soldier drew UNARMED: HROT's `WeaponPosture.HeldItem` is the civilians' (CE-3234 — a phone, binoculars, a stone; only `HeldItems.Set` writes it), a soldier's stays None while HROT's map draws his weapon from his MOUNTS ⇒ None + a weapon on his selected mount (`TkbType` `WeaponSuiteDto`) = armed; ③ the M2 HMG beside the HMMWV is its own entity (a HROT WEAPON SYSTEM, DIS category 50 — `NedTkbCatalog.WeaponSystemType`: the M2, the M134, Kornet; it arrived with `ParentId` 0) and drew as a vehicle-sized box that hid the HMMWV ⇒ a weapon system with no model is a gun-sized box (1.6 × 0.25 × 0.35 m), and an entity mounted on another (`ParentId` set) with no model is not drawn. ⏳ not drawn yet on the live station: the flamethrower (`FlameJet`, `FireSpots`), ground marks, traffic (`Mover` / `MoverTracks`), animals; a model table for HROT's types (here the run's own `kitsByDis`: HMMWV → the armoured truck, motorcycle, cars); the player's own join (`JoinRequest` / `ControlFrame`). |
| U-18h | ✅ built `2026-11-20`: **ANIMALS, TRAFFIC AND FLAME from DPS** (user: *"Vehicles, animals, flamethrower would be nice, of course, it's nice effect."*). ⭐ **Rules ported, not re-invented** (`HrotDpsLife`, 4 new rails `Hrot.Dps.Life.*`, all 9 `Hrot.Dps` rails green): the animal FAMILY from the DIS category (HROT `VisualFamily`, CE-4623: 200 cattle … 209 rabbit), the gait bands (`QuadrupedGaits.BandsOf`), a FLOCK's birds at `FlockBirds.Offset` / `Yaw` (closed form of seed, index, sim time, mode: every channel shows the same birds), the delayed traffic track (SimNetGateway `TrackCurve`: Hermite with the knots' velocities, `MoverPlayback`: 1.2 s behind, shown from the second knot), the spot fade and jet length (`FlameLook`). ⭐ **Wiring** (`UHrotDpsWorld`): an Animal entity = an `AHrotAnimal` (U-17e) of its family's kind (`AnimalKinds` / `AnimalScales`, defaults from the Animal Variety Pack: cattle and horse as the stag, sheep and goat as the doe, dog as the wolf, cat and rabbit as the fox, birds as the crow), its clip from `Animal.Mode` + speed (dead, fly, rest, attack, idle, walk, run with the rate following the speed); a flock (type 707) = up to `MaxFlockDrawn` (40; HROT draws 400 boxes) crows. A `FlameJet` lights the shooter's `UHrotFlamethrower` (U-17f; a person's at his weapon's muzzle via `UHrotPersonState::ApplyFlame`), turned to the aim (the target's chest when it is drawn) and as long as `min(distance, RangeM)`; `PersonState.Burning` = `UHrotBurning` on the man; `FireSpots` = `AHrotGroundFire` at HROT's world points, a holder's burning vehicle not doubled; a `BurnedArea` ground mark = a scorch decal (thermal marks not drawn). Traffic: `Mover` + `MoverTracks` (never an `Entity`) = a city car kit by length (car / van-truck / bus, picked by mover id), pedestrians counted, not drawn yet. ✅ **measured live** (`showcases/player-station`, HROT `coordinator` `4a3800d29` + SimNetGateway `35c9536`): 6 cattle, a riding horse, a yard dog and a flock drawn and switching idle / walk / run (55 cattle walk changes in 80 s), the flamer's jet in the first seconds with the ground burning where it lands (`flame-1..3` pictures), 1 fire spot, 1078 SUMO cars drawn on their tracks. ⚠ **measured, not ours**: demo-city's SUMO net reaches 4.9 km (`origBoundary` 150…4900 m) while its terrain and buildings cover 800 m — HROT lays the net flat at groundZ and drives cars far past its own terrain, so in Unreal they ride over the backdrop beyond the 800 m ground (⏳ a flat ground to the net's extent, `flat_copy.py` now takes an extent). ⚠ the harness's first "densest car" pick was all-pairs over 1078 cars and stalled the editor ~30 s ⇒ nearest-to-a-point. ⏳ not yet: civilian pedestrians (`PersonLook` by seed), the cars' paint (`ColourRgba`), riders on horses (`UHrotRiding` exists, U-17j), real cattle / horse / dog bodies, a vehicle's flame by its TKB mount, the frame cost of ~1000 cars (not measured). |
| U-18i | ⚠ built `2026-11-20`, PEDESTRIAN PERFORMANCE OPEN (user: *"pedestrians, car colors, riders on horses. We actually have just deer in Unreal, so riders on deers."* · *"Riders on motorcycles. and the passenger can be firing. There is a special scenario for this motorcycle stuff."*). ⭐ **Riders**: `PersonState.SeatVehicleId` / `SeatIndex` on a mount whose kit or kind has that seat (U-17j stag: driver + passenger; U-17l motorcycle: driver + pillion) = `UHrotRiding::SitOn` (attached, the seat's clip as the body), the upper body still readies and aims, the twist and the kick as on foot; `Place` leaves a seated rider to its mount; a closed seat (none on the kit) stays hidden inside. ⚠ HROT's `SeatExposed` is not "visible" (the motorcycle driver's seat does not say it) ⇒ the kit's seat list decides. ✅ **measured live, `ua-moto-drive-by` on test-town** (a new `test_town_look` level, flat 400 m, same route as demo-city): rider + pillion seated all run; the pillion readies at 13 s, aims 57-75° to his side from 15 s with the kick, the sentries go down. ✅ **`ua-animal-horse-rider` on farm** (`farm_look`): the rider on the war horse (the stag) at a gallop, aims and fires at 14 s — ⚠ he sat 15 % low with his legs under the belly: `SitOn` placed the seat `NoScale` while the horse is the stag ×1.15 ⇒ the seat offset now scales with the mount (`HrotRiding.cpp`; ⏳ not re-pictured). ⭐ **Car colours**: HROT's street paint (`Mover.ColourRgba`, 0xRRGGBBAA, `TrafficPaint` in the gateway) on the City Sample paint slot — measured (`probe_cars.py`): every city car kit has `veh_carPaint` with a `BaseColor` vector ⇒ `UHrotVehicleKit::PaintSlot` / `PaintParam`, `AHrotVehicle::SetPaint` (a dynamic instance per part with the slot, re-applied on `Build`); ✅ 1078 / 1078 cars painted (⏳ not looked at up close). ⭐ **Civilians and pedestrians**: 8 civilian person kits from the City Sample crowd bodies (`DA_Person_Civ_00…28`, `hrot_person_kit.py` now builds a list in one run; 22 roles, no death clips — the dying clip stands in); a civilian entity (DIS life form category 2) gets one by its id, a pedestrian `Mover` by its seed, driven by `ApplyPerson` from its track's speed. No HROT scenario authors pedestrians ⇒ the run raises `TrafficDemand.TargetPedestrians` to 300 over the debug API (`POST /entities/{id}/component`) before Unreal joins. ✅ 299-308 pedestrians drawn walking. ⛔ **measured: 1078 cars + 300 pedestrians ran at ~1.3 fps** (frames counted by the harness) — the DPS people had none of U-16's savings. Fixed so far: people join `UHrotPeopleLod`'s distance tiers; no actor is RENAMED after spawn (a tag instead — a rename rebuilds a Blueprint person, U-16d); at most `MaxMoverSpawnsPerFrame` (16) new traffic bodies a frame. ⛔ `MergeBodyParts` on 300 pedestrians spawned together froze one frame for 320 s ⇒ removed (⏳ one merged body per kit, made once). ⏳ NOT YET MEASURED after these changes: the steady-state frame rate with the cars alone vs with the pedestrians — the measuring runs were stopped by the machine running out of memory (two HROTs and Unreal at once). ⚠ HROT side, measured: `POST /sim/pause` after a live load reports *"the cluster pause barrier appears stuck"* and the exercise keeps running (Unreal joined at sim 15-63 s); after many reloads the editor HROT stopped sending traffic tracks (restart fixed it). The test HROT now runs on DDS domain 7, so a developer's `run_Editor.bat` (domain 0) on the same machine does not cross it. |
| U-18j | ✅ measured `2026-11-20`: **TRAFFIC AND PEDESTRIANS AT A USABLE FRAME RATE, THE PAINT VISIBLE** (U-18i's open items; frames counted by the harness between pictures, editor in Simulate, `showcases/player-station` on demo-city, the developer's own HROT running beside it). 📐 the chain, each step measured: ① ~1050 cars, all of them built and moved every frame (8 parts each) = **~9 fps** and ~9 GB in Unreal ⇒ ② a **traffic draw distance** (`TrafficDrawRadiusCm`, 800 m from the nearest view in `UWorld::ViewLocationsRenderedLastFrame` — an editor viewport, a game camera, every cluster channel; 5 % hysteresis): a mover beyond it is neither spawned, moved nor animated ⇒ cars alone **30-36 fps** (174-241 drawn of ~1000) ⇒ ③ 6 pedestrians on screen halved it (**~17 fps**): a City Sample crowd FACE runs its own head Anim BP (RigLogic) every frame ⇒ `UHrotPersonState::QuietOwner` now makes a visible part that animates on its own FOLLOW the leader's pose and drops its Anim BP (a neutral face) ⇒ 30 pedestrians **30-39 fps** ⇒ ④ **300 pedestrians + ~1000 cars: 13-15 fps** steady (40-85 pedestrians and 220-380 cars within 800 m) — ~0.4 ms a pedestrian in view, ⏳ a shorter pedestrian radius or a merged body per KIT (made once) is the next step. ⚠ also: at most `MaxMoverSpawnsPerFrame` (16) new traffic bodies a frame; nothing renamed after spawn (tags `DPS_Mover` / `DPS_Walker` — a rename rebuilds a Blueprint person). ✅ **the paint is VISIBLE now**: ⚠ measured (`probe_paint.py`): the City Sample paint takes the body colour from a palette texture (`Paint Var Tex` / `Paint Var Lookup`, Mass Traffic's) while its static switch **Paint Variation** is on — `BaseColor` alone did nothing (1078 'painted', all beige). ⇒ `scripts/unreal/hrot_car_paint.py` makes, per city kit, `MI_HrotPaint_<kit>` (child of the slot's own material, Paint Variation and Albedo Variation OFF) as the kit's `PaintMaterial`; `SetPaint` instances that ⇒ black, silver, white, grey cars as HROT's `TrafficPaint` says. ✅ **the rider on the deer — the SEAT was too low, not the clip** (user: *"the deer is higher than motorcycle so the deer rider must sit higher on deer's back and not inside deers belly; this has little to do with animation but with the relative location"* — right; an earlier reading here blamed the car-driving clip and was WRONG). 📐 measured, both meshes profiled along their centre line (vertex tops per 10 cm): the motorcycle's seat ~120 cm under seats at 148 / 144 (**+23…28 cm**); the stag's back ~126 cm under seats at 127 / 122 (**+1 / −4**) — U-17j's "back + 17" was measured on the dragon and never carried to the stag ⇒ the stag's seats raised to the bike's calibration, driver (15, 0, 152), passenger (−45, 0, 148) (`hrot_animal_kinds.py`, scratchpad `unreal/riding/kinds-job-u18j.json`); with the seat now scaling with the mount (×1.15 for a horse) ✅ pictured live: the rider ON the galloping deer's back, thighs on it, the shins along its side. ⚠ the seated clip is still a car's (legs forward) — an astride clip would put the feet in stirrups, a refinement, not a fix. ⚠ HROT side, measured again: after many reloads an editor HROT cleared the old world and never loaded the new one (cluster Idle, 0 entities) ⇒ the runner now aborts with LOAD FAILED; a restarted HROT loads fine. |
| U-18k | ✅ built `2026-11-20`: **THE FRENCH ARMY VEHICLES — kits, turrets, dark wheels, a matte GREEN livery, the stand-ins replaced** (user: *"great use them, replace stand-ins, cut turrets, recolor wheel to dark; bet if can have matt green version of these"*). 📐 measured (`hrot_inventory.py`): Fab *French Army Vehicles Low Poly* — Leclerc, VBCI, Griffon, Jaguar, Serval, VAB, Panhard, VBL: ONE static mesh each, 1.5–2.5 k triangles, one material (colour, normal, packed AO R / roughness G, 2k), forward = mesh +y, origin on the ground, true lengths (the tall bounds are whip antennas). ⭐ **CUT** (`hrot_mesh_cut.py`, now several meshes a run): the wheels by the dense |x| band near the ground (measured per vehicle, `probe_fr.py`), the turret and the gun of the Leclerc / VBCI / Jaguar by boxes read off ASCII side and top elevations of the vertices (`probe_elev.py`). ⚠ measured: the Leclerc's barrel continues INSIDE its turret — the first gun box (from y 180) took 47 triangles and the barrel stayed on the hull (top view: the turret turned, the gun did not) ⇒ the gun slab from y 40 (78 triangles, the whole barrel), the turret's boxes split round it. ⭐ **LIVERIES** (`hrot_camo.py`, new): one base `M_HrotCamo` — the vehicle's own textures; BaseColor = lerp(colour, desaturated colour × Tint × Gain, TintAmount) so GREEN keeps the camouflage's pattern as brightness; Roughness = max(texture, RoughMin) — matte (0.7 desert, 0.88 green); Specular 0.3 / 0.2. Wheels: the matte rubber paint (U-17m). ⭐ **one mesh, two liveries**: `FHrotVehiclePart.Materials` (per-slot overrides, `hrot_vehicle_kit.py` `"materials"`) ⇒ 16 kits `DA_FR_<Name>` (desert) and `DA_FR_<Name>_Green`, the gun vehicles with turret ring, trunnion and muzzle. ✅ pictured: green and desert, turrets turned 60° / −45° with their guns, dark wheels. ⭐ **stand-ins replaced** (`UHrotDpsWorld::DefaultLife`, by DIS prefix, a job's entry wins): `1.1.225.1` US tank (M1, M67) → Leclerc green (was the Sherman), `1.1.222.1` T-72 → Leclerc desert (was the BTR-60), `1.1.225.2` Bradley → VBCI green (was a box), `1.1.225.6` HMMWV → VBL green (was the armoured truck), `1.1.225.6.9` drone-jammer HMMWV → Serval green, other Russian `1.1.222` → BTR-60; the test harness's own Sherman / truck mappings removed. ✅ **live**: `farm-under-fire` — HROT's M1 Abrams drawn as the green Leclerc. ⚠ the vehicle lab now names its map per run (`<level>_R<time>`): the editor reopens the lab's last map, and deleting a loaded map leaves its `.umap` on disk. ⏳ the remote weapon stations of the Griffon / Serval / VBL (not cut); the Jaguar, Griffon, VAB and Panhard await HROT types; no live T-72 / Bradley scenario pictured yet. |
| U-18l | ✅ built `2026-11-20`: **THE IG CAMERA — free flight and FOLLOW, HROT's** (user, on *"the free camera and over the shoulder entity bound cameras … entity selection gizmo … player inputs"*, step 1 of the agreed order: *"yes"*). ⭐ **the rules ported 1:1** (`HrotDpsCamera.h`, 3 rails `Hrot.Dps.Camera.*`, all 15 `Hrot.Dps` rails green): HROT's `UnitCameraRig` (the continuum — orbit beyond 12 m, the pivot smoothstepped to the shoulder under 3 m, 0.55 m aside / 0.2 m up reached at 1.5 m, his eyes at 0; the spring arm 0.25 m before a wall, in at once, out at 4 m/s; lifted toward 0.6 m over his eyes when squeezed; a vehicle ×4, a flyer ×8), `FollowCameraDriver.Step` (×1.2 a notch, eyes under 0.4 m, out of the eyes to 1.5 m, 400 m max), `MapCamera3D`'s free flight (0.4 m/s per metre of eye height, ≥ 1.2, doubled near the ground; 25 % → full in 1 s → ×5 in 3 s; Shift ×4, Ctrl ×20, both ×100; a wheel click 0.1 s of flight, growing in a fast streak). Kept in HROT's frame (metres, ENU, yaw counter-clockwise) so the numbers compare with HROT's own. ⭐ **`AHrotDpsCamera`** (a pawn, Player0 possesses it): right button + W/S/A/D/E/Q flies, the wheel steps; a LEFT CLICK selects the entity under the cursor (its actor → its id, a rider or a part resolving to what it rides); **F** follows the selection; following, the wheel walks the continuum, the right button orbits (at his eyes it offsets the look and springs back at 4/s), W/A/S/D or Esc hand back to free flight at the same spot, the unit's end too. Placed from the unit's pose for THIS frame (`UHrotDpsWorld::PoseNow` — HROT's BeforeDraw, CE-1352); the arm traces Unreal's world ignoring the unit and what rides it; never below the ground. Callable without input (a test, a render node): `Follow`, `Orbit`, `Wheel`, `CameraTransform`. ✅ **live** (`farm-under-fire`, pictures taken THROUGH the rig: the harness copies its camera into the viewport every frame): the tank orbited at 30 m and from the side, its chase at 9 m, a soldier at 14 m (orbit), 2.2 m (over his shoulder), 0 (his eyes), one notch out = 1.5 m (shoulder) — at 86 fps. ⚠ measured: at his eyes the camera was INSIDE his head (helmet and gun from within) ⇒ his visible meshes are hidden while at his eyes and only those come back. ⏳ at his eyes the look is his body heading (HROT: his gaze, `PersonAim`'s look target); the mouse delta's scale (Unreal's units, not pixels) to be set by hand in a visible editor; the player (possessed) camera, selection's gizmos and player input are the next steps. ⚠ seen, not chased: farm-under-fire's Rifleman holds his rifle ~83° off his body (aim 0) — a person-look item, not the camera's. |
| U-18m | ✅ built `2026-11-21`: **THE PLAYER — possession, input, the HUD, the unit menu, HROT's** (user: *"Player possession and player input, please … head-up display … which weapon is selected and what the health is, and where from the damage comes, and the aiming cross, and how the mouse moves turns the view … escape will exit … returning back to the free flight camera … right-clicking, opens a menu. This is how HROT is doing that."*). ⭐ **the rules ported 1:1** (`HrotDpsCamera.h` namespace `HrotPlayer`, 3 rails `Hrot.Dps.Player.*`): `FpsCameraDriver` — the look 0.0025 rad/px scaled by the zoom (`FpsZoom.SensitivityFor`, 45° → 30° iron sights), pitch ±1.4; over the shoulder the body lags the look (dragged past 45° standing, turned at 540°/s moving) and W/A/S/D are camera-relative turned into the body frame by `Wrap(yaw − bodyYaw)`; the wheel walks the play distance (0.5 m × scale a notch, ahead of the eyes ≤ 0.75 m, his eyes at 0, ≤ 5 m a person / 24 m a vehicle; O toggles eyes ↔ shoulder); a vehicle's look eases back behind the hull after 1.5 s at 90°/s; a flyer's heading led 0.8 rad by A/D and HELD when released (CE-1354); 1-4 weapon from `OwnUnit.Ammo`, R round, L sight/lock, X cancel, F use, C/Z crouch/prone, Ctrl held crouched, Shift run, Q/E lean (the camera goes to that shoulder), B binoculars, LMB press = `ShotSeq` (+ the unit under the crosshair) and held = trigger, RMB zoom; the aim = the crosshair ray against terrain and units, else 1000 m. `HitFeedback` — the arc's screen angle, 6-18 px by damage, 2 s; the marker 0.3 s, red when the man went down. ⭐ **`UHrotDpsStation`** (the DDS side): reads `PlayerSlot` (state, offers) / `OwnUnit` / `Detonation` (on us = an arc FROM the round's travel or the shooter; by us = the marker) / `ManDowned`; writes `JoinRequest` (Kind Unit), `ControlFrame` (both the old bytes and the new enums), `Leave`; one random ClientId; re-subscribes when `UHrotDpsWorld::Start` restarts the client. ⭐ **`AHrotDpsCamera` Player mode**: possession FOLLOWS THE SLOT (HROT's view follows `PossessedBy`): `Possess` asks and watches him; the slot saying Playing our unit switches to his view (cursor captured); losing it (dead, taken) or Esc (`Leave`) flies free from where the camera is. ⭐ **the unit menu** (right CLICK = press + release < 0.35 s, < 6 px; a drag stays the look / orbit): HROT's `MapMenuActions` rows *Follow with the camera* (F) and *Possess (FPS)* (P, greyed with the reason: not offered / taken / no slot). ⭐ **`AHrotDpsHud`** (one drawing, `HrotDpsHud::Draw`, also through the debug-draw service when there is no controller): the crosshair, the spread circle, the hit marker, the damage arcs, the use prompt, bottom-left HEALTH, every weapon (`> 1 RIFLE 5.56x45 ball 149/150 [29]`, LOADING / OVERHEATED / heat), STANCE, AIM SIGHT/LOCK, ZOOM; watching: the status line and the menu. ⭐ **`AHrotDpsGameMode`** — Play puts you behind the IG camera with the HUD and joins the station (`Domain` / `Partition`, or `-HrotDpsDomain=` `-HrotDpsPartition=`; the gateway's defaults 0 / empty); set it as a level's GameMode Override. 📌 **measured LIVE** (`player-station`, PIE, real player controller): Choosing → join → **Playing in 60 ms** → 485 control frames → Leave → Choosing; the body lag (look 62°, body dragged to 17°), the eyes (body hidden), a burst at zoom (rifle 149 → 140, heat 3 %, the impact at the crosshair), the menu's Possess row joining Rifleman 2; 22 fps. ⚠ **found**: the DPS client guide says `Lateral` is *(forward, right)*, but HROT's own station sends A = +1 = LEFT (`EmbodiedKeys` MoveSide) — ported as HROT does; the guide needs correcting. ⚠ **harness**: a high-res screenshot holds no canvas — the HUD is proved by a UI shot in PIE (`pie` job key), and one screenshot request at a time (Unreal keeps one global request). ⏳ the gaze at the eyes (still the heading); J/G/H/U/T/I/M (not in the contract, guide §83); the barrel circle and the blocked X (no muzzle point on the wire); death screen / kill cam; the mouse-scale tuning by hand. |
| U-18n | ✅ built `2026-11-21`: **THE SOUNDSCAPE — ambience, engines, animals, surfaces, heavy weapons** (user: *"check … Sonniss.com-GDC2024-GameAudioBundle … if there is anything we could use as sounds"*, *"ambient sounds are important as well; also animal sounds, vehicle sounds whatever makes the scene more realistic"*, *"yes please"*). ⭐ **the library** (raw WAVs and cuts outside git: `D:\Work\Unreal\sounds`, assets `/Game/Hrot/Audio/<group>/<name>`, HrotUnreal not in git): the GDC 2024 bundle (royalty-free, commercial use without attribution per its Readme; a sampler, 609 files, 3-4 per pack) → 147 files of 44 packs (6.6 GB) extracted → `scripts/unreal/sound_cut.py` (numpy, recipes in the file): loops = the steadiest window (lowest spread of 0.25 s loudness), made seamless by an equal-power crossfade into the audio before it; one-shots = the loudest separate onsets until a 50 dB decay; AmbiX / surround downmixed, 96/192 kHz decimated to 48 kHz, 16-bit → **159 sounds, 242 MB cut, 152 MB imported** (`hrot_sound_import.py`, commandlet: 31 loops, 128 one-shots). ⭐ **`UHrotSoundscape`** (`HrotTerrain`, a world subsystem, PIE / game worlds only): **ambience** — 12 stereo beds (countryside, meadow wind, forest, tree wind calm / gusts, night woods, town day / night, city traffic, rain light / heavy, town rain at night) crossfaded over 4 s by town (buildings + traffic near the view), forest (foliage), open, night (the atmosphere sun's elevation, -6° .. +4°), `RainAmount`, `WindAmount`, faded above 60 m over the ground; **engines** — the nearest 12 `AHrotVehicle`s get an idle + run loop, attached, crossfaded and pitched by the speed they actually move, the class from the kit (tracked: Bandkanon 1C; heavy wheeled: the V8 pitched down; light: Range Rover V8; motorcycle: Suzuki VS800; helicopter; propeller), a destroyed one goes off once (car explosion) and falls silent; the dragon: a whoosh per wing beat; **animals** — calls by HROT's family (`AHrotAnimal::Family`, new): horse snorts and a trot loop when it moves, pig, poultry (chicken / goose / rooster), a lone bird's raptor call (flocks silent); **fires** — ground fires and burning wrecks crackle, a firing flamethrower roars (a leaf blower's roar); **hits** — `ImpactFor(material)`: armour, metal, glass, wood, flesh, stone (else Lyra's). Hooked: impacts by surface, the main gun's report (FH77 howitzer), the rocket launch (RPG), rocket / mortar / tank HE blasts (library; the grenade stays Lyra's) + debris rattle within 60 m. Console `hrot.snd.Rain|Wind|Night|Ambience|Engines`. 📌 **measured LIVE** (`player-station`, PIE, the game's mixed output recorded: `AudioMixerLibrary` start / stop recording; harness `sound` job key, `run_live2.ps1 -Sound`): town 0.8-0.96 in the city, 12 engines, the rain / night beds on cue; five recordings with signal (RMS -20 .. -28 dB, peaks -1.6 .. -8.9 dBFS); 21-25 fps. ⚠ **found**: (1) a hidden, unfocused editor mixes to EXACT digital silence (the unfocused volume multiplier 0, background audio off) — `ActivateWorldAudio` now lifts both, as Movie Render Queue does; (2) the demo city's houses are NOT primitives in this level (a scan of every visible primitive found 7 building-sized pieces, none near) — town is carried by traffic until the houses are drawn; (3) the Python names: `unreal.AudioMixerLibrary` (ScriptName), a subsystem through a static `for_world`. ⏳ no dog, cattle, sheep, deer, jet, rocket motor, outdoor MG bursts, footsteps, voices / radio in this bundle (the GDC 2023 bundles are being downloaded); glass and door events are not on the DPS wire; weather (rain, wind) is not on the wire either (a gateway request); the live sound runs on the wall clock — the film soundtrack on sim time is DD-022's S-1. |
| U-18o | ✅ built `2026-11-21`: **COMBAT SOUND FROM THE PURCHASED PACK** (user: *"for warfare lets use the purchased one (note the purchased ones should not be published, only shipped as part of compiled unreal app where they are hopefully not stored as free files)"*, *"we can take animals from GDC (btw check out the older one)"*, *"put those sounds aside for now (will be great for ambient but later)"*). ⛔ **PRIVATE**: the Military Warfare SFX Pack (GfxSounds, 1305 WAVs, 1.8 GB) — raw and cuts only in `D:\Work\Unreal\sounds\military_*` (outside git), assets only in `/Game/Hrot/AudioPro` (HrotUnreal is not in git); the repo holds only `sound_cut.py`'s recipe rows (file names); a packaged IG holds them cooked inside its pak / IoStore containers (encryptable), never as loose files. ⭐ **two libraries, one lookup**: `UHrotSoundscape::LibraryOf(set)` = AudioPro when it has the set (or its _01), else the free `/Game/Hrot/Audio`; the variants of a set come from ONE library (no mix) — a checkout without the purchase still sounds. ⭐ **cut** (`sound_cut.py --set pro`, 59 recipes → 240 sounds, 63 MB; `loopfile` = a finished loop converted whole): rifle single shots (M4 / M16 / HK416 / SCAR / spec-ops / tactical; the east's side an AK-47), single ROUNDS cut from the M240B, heavy-MG and slow-MG bursts, pistol, sniper, tank cannon, artillery cannon, rocket launcher, mortar, missile fly-by, flamethrower bursts + a burst loop; bullet hits (body, head, metal, dirt), tank armour hit, bullet / sniper cracks; grenade, large grenade, mine, C4, wooden-structure, distant bomb, smoke grenade; jeep / truck idle + running loops, tank moving + interior loops, turret, helicopter idle + flight loops, jet pass-bys, truck horn; boots on dirt / mud / sand / street / metal / glass, bodies falling, bone snaps. ⭐ **hooked**: small arms → the rifle shot (Side 2 → AK) + a CRACK where a supersonic round passes within 8 m of the view (not within 15 m of the muzzle); MG / autocannon → a round per Fire (+ crack); tank gun / howitzer → their own; rocket / ATGM → the launcher; a Detonation on a person → the body hit at him; impacts: earth → dirt, flesh → body, armour, metal (+ the free stone / wood / glass); blasts by size (grenade / rocket / shell) and the distant boom beyond 800 m; engines: tracked → the tank loops, heavy wheeled → the truck, light military (VBL, Serval, Panhard, HMMWV) → the jeep, civilian cars → the free V8, helicopter flight ↔ idle by speed, a jet → a pass-by when it closes within 900 m; **footsteps**: a soldier on his feet walking (1.8 strides/s scaled by speed) or running (2.7), crouched quieter, within 30 m, street in town else dirt. **GDC 2023** (14 zips indexed, 897 files): geese flock, sheep (sheep / goats now call), the draft horse's walk loop (a walking horse is heard walking, trotting one trotting), crickets. Ambience beds OFF by default (`AmbienceVolume` 0; `hrot.snd.Ambience 1`). 📌 **measured LIVE** (`player-station`, PIE, the mixed output recorded): 55 rifle shots and 37 hits on people sounded from the pack (library misses 0), 61 footsteps, 12 engines, 27 fps; five recordings with signal (RMS -21 .. -28 dB, peaks -2.2 .. -8 dBFS). ⏳ no crack heard in the run (no round passed within 8 m of the camera); the horse's first call now comes 0.5-5 s after it is near (it fell outside the 9 s window); the radio voices (~160 lines) wait for a design (HROT's callouts); no pack loop for a rocket motor in flight; no dog / cattle / deer in either free bundle. |
| U-18p | ✅ built `2026-11-21`: **DPS ROUND 7 §1 — THE STATION'S CLOCK, STEPS, VIEW WITH RATES, WORLD READINESS** (SimNetGateway handoff `docs/clients/HANDOFF-2026-11-21-Unreal-DPS-Round-7.md`, DD-022 rev 5 §3b-3d / §3g, IDL at gateway `ff6b413`; types regenerated by `dps_gen.py`, 46 topics). ⭐ **`SimClock`** → `FHrotDpsClock` becomes HROT's slave formula once anchored (Continuous: AnchorSimTime + (stationNow − AnchorWallTicks)/10⁷ × TimeScale; Stepped: held), samples no longer move it; a re-anchor in one TimelineEpoch eases < 0.5 s out over 0.25 s, a pause freezes at once (D-A2), a new TimelineEpoch jumps and entity / view curves restart (no blend across it); before any SimClock the old sample-fed clock. ⭐ **`ClockProbe`/`ClockEcho`** on a PROBE THREAD (`HrotDpsWorldClock.cpp`): CycloneDDS's sample info has no reception time and the client polls once a frame, so an echo stamped at the poll is late by up to a frame on ONE leg → ~16 ms offset bias; the thread writes the probe and waits on the echo (waitset). HROT's TimeConfig constants (RTT > 200 ms dropped, first / > 1 s snap, else steer 10 %); the local tick = UtcNow once + the monotonic clock. ⚠ **measured by the rail** `Hrot.Dps.Motion.Anchor`: a tick is ~6.4e17 where a double resolves 128 ticks (12.8 µs) — the formula subtracts in int64 first. **`ClockStep`**: while Stepped the TargetSimTime exactly; ⏳ `StepAck` + the D-B4 barrier with render jobs (handoff §2). **`View`**: read and dead-reckoned like an entity (AngularVelocity body frame), a new CutSeq / timeline jump = hard cut; the camera's new **Director** mode (V): bound (Orbit / Eyes / Shoulder / Chase + TargetId) = the IG's own follow rig at the binding's distance and side against OUR prediction of the unit, look from View's orientation; unbound = the view's pose; FovDeg vertical → Unreal horizontal. **`ClientWorld`**: Ready for each Session.WorldEpoch (the IG presents the level it was started in), Loading before a Session, `WaitForMe` (`bWaitForMe`, default true), re-said every 2 s (volatile QoS). One process ClientId (`UHrotDpsSubsystem::GetClientId`) for the player slot, the probe and ClientWorld. 📌 **proved**: rails 17/17 (`Hrot.Dps.*`; new `Motion.Anchor`, `Motion.AnchorProperty` = DD-022 §7's clock equivalence over 400 seeded play / pause / step / scale / seek ops, 1e-6 s, one jump per epoch); END TO END over real DDS against the plugin's FAKE STATION (`UHrotDpsSubsystem::FakeStation*` test probes, `scripts/unreal/hrot_dps_round7.py`, PLAY on a private domain, no HROT / gateway) 18/18: offset to a station 3 s ahead 3002.2 ms (the fake stamps probes at its poll — the bias the gateway note warns of), the formula within +3..+7 ms (that bias × scale), pause and three steps EXACT, a seek jumps, the unbound view at 10.01 m/s with no jump within a cut and a hard cut on a new one, the bound view following unit 77 from our own curve (x 116.02 vs 116.00), ClientWorld Loading → Ready epoch 1 → Ready epoch 2 with the entities dropped. ⏳ the live gateway does not publish SimClock / ClockEcho / View rates yet (its next step); §2 (render jobs, FrameRequest, the soundtrack) next. |
| U-18q | ✅ built `2026-11-21`: **THE RENDER CLIENT — DPS ROUND 7 §2** (handoff §2, DD-022 §3e/§3f, D-B4): `UHrotDpsRender` (`HrotDpsRender.h/.cpp`), only in a process started `-HrotDpsRender [-HrotDpsRenderRoot=<dir>] -deterministicaudio` (view-only, D-7). ⭐ **RenderClient** every 2 s (volatile QoS): limits 3840×2160 ×2, PNG, WAV PCM16 only with the non-real-time device, its rate; `ReadyJobId` after the job's warm-up (shader compile flush, streaming). **RenderJob** Starting = validate (size / supersample / Dir under the root / audio needs the NRT device and its rate) — a job beyond the limits fails BEFORE frame 0 with the limit named (RenderJobResult Failed); Done = the track closed + RenderJobResult; Failed / Cancelled = dropped. ⭐ **the D-B4 barrier, counted since our last presentation**: in lockstep nothing of step n is written before we answer n−1, so every WORLD sample taken after presenting n−1 is step n's (`FHrotDpsClient::GetWorldTaken`, all topics but the clock's, render topics, GizmoFrame and the client-written ones; in render mode every world topic is read so none goes uncounted) — exact also for topics with NO SimTime (Entity, TkbType …: the window rule could not place them); then **StepAck**. ⭐ **one step = one frame**: the engine on a FIXED time step (0.1 ms while idle, FilmRate / Fps for the frame's own engine frame), then at end of frame a **scene capture** (SCS_FinalColorLDR, persistent rendering state) through the request's exact camera (vertical fov → horizontal), 4 warm-up captures after a cut (jump > 30 m / turn > 25° / new TimelineEpoch), the **overlay drawn into the image** (subtitle by position + alpha; Ring / Arrow / Route / Area / Label projected through the frame's camera), box-filter supersampling, PNG under the render root (`..` / absolute refused); the IG camera stands at the frame's camera so it is the LISTENER. ⭐ **the soundtrack (S-1)**: Movie Render Queue's recipe — the master submix recorded, `Update(true)` + `RenderAudio(1 / Fps)` per frame, remainder carried; the speed-of-sound delays on SIM time (`UHrotShotRenderer::TimeSource`); title cards zeroed in the finished track. ⚠ **measured, each a run**: `au.nrt.RenderEveryTick` (default 1) rendered FApp's start delta on every tick → a 45-frame track 574 s long; set the way MRQ does (`SetWithCurrentPriority`) with `au.NeverMuteNonRealtimeAudioDevices` and `au.NeverDisableSubmixes`; **every SPATIALIZED sound mixed to digital zero** — isolated by playing one sound 2-D (heard), spatialize-only (silent), attenuate-only and attenuate+LPF (heard): Epic **UE-381932** (open; the NRT platform reports an 8-speaker layout on a 2-channel device) ⇒ during a job the soundscape's falloffs attenuate (distance, air LPF) but do NOT pan (`UHrotSoundscape::SetSpatialize`) — ⏳ stereo panning needs S-2 (the cue sheet) or our own panner; **async decodes** finish in wall time → the same shot 59 vs 181 ms after its frame in two identical runs ⇒ `au.ForceSyncAudioDecodes` 1 (then two runs differ by one 1024-sample mixer buffer only); a constant mixer latency ⇒ `hrot.render.AudioLatencyFrames` 2 (head dropped, tail drained); zeros inserted mid-stream landed 2 frames early ⇒ cards zeroed at the end. 📌 **proved** (`scripts/unreal/hrot_dps_render7.py` against the plugin's fake station — `FakeStationRenderJob/RenderStep/Frame/Fire` — PLAY, a private domain, `-deterministicaudio`) 7/7: RenderClient announced; an 8000×4000 job refused with the limit named; ReadyJobId; a step whose world sample is held back 0.6 s NOT presented, then presented; 45 frames in lockstep (45 FrameDone + 45 StepAck, ~40-50 ms a frame at 640×360); 43 PNGs (the truck at its sim time, the ring + label and the subtitle in the image), the 2 title cards without images and exact zeros in the track; the track 71552 of 72000 samples (within one mixer buffer); the two shots 29 m away start 93 / 96 ms after their frames (85 ms of air). Rails 17/17. ⏳ LayersOn / LayersOff are not drawn; a voice starts at its frame, not at its sub-frame offset (≤ 1 frame); slow motion (FilmRate < 1) is untested; the reel item boundary fade (Q-10) is not built; HROT's runner is not driving it yet (CE-11018). |
| U-18r | ✅ built `2026-11-21`: **THE BARRIER BY INSTANCES, AND THE IG FOLLOWS THE STATION'S TERRAIN** (the gateway's answer to the render note, NOTE-…-Round-7-Render §5 / DD-022 rev 6; HROT `ui`'s linked-client load step CE-11026 trusts ClientWorld). ⭐ **D-B4 counted as the gateway states it**: since `ReadyJobId` and each presentation, a STATE topic counts once per INSTANCE taken (keep-last-1 can fold two writes of one instance into one sample), an EVENT topic (Fire, Detonation, Effect, Impact, ManDowned, PlayerMessage, MoverTracks) once per sample (`FHrotDpsClient::ResetStepCount / GetStepCount`); present at equality, above it = the gateway's defect, logged and presented (`over`). ⭐ **the terrain**: on a new `Session.WorldEpoch` the world resolves `Session.Terrain` to a level (`UHrotDpsSubsystem::TerrainLevels`, else `-`→`_` and `/Game/Maps/<name>_look`, else `<name>`: demo-city → demo_city_look, farm → farm_look, test-town → test_town_look, city-battle → city_battle, basic-desert → basic_desert); this level → Ready; none → **ClientWorld Failed** with the names looked for (the station's load fails with it, never a wrong-place film); another level → `OpenLevel` (with the IG game mode) and Loading said by the ENGINE subsystem (`BeginTravel`, every second) until the new world's Session confirms it. ⚠ **the participant is KEPT across the load**: the world's Start used to restart the DDS client for the late-join history — that deletes our ClientWorld writer, which the station reads as the client gone (its waiter lets the load go on without us); now each topic's reader is made fresh instead (`FHrotDpsClient::Refresh`) and the game mode of the new level rejoins the same station. `bFollowTerrain` (default on). 📌 **proved** against the fake station: the render test 8/8 with a doubled write in one step counted once (over 0, timeouts 0); `scripts/unreal/hrot_dps_travel.py` 7/7 — alpha → Ready in level A; beta → `2 Loading 'level DpsTravelB for terrain beta'` → Ready in B 0.3 s later; an unknown terrain → Failed with the reason; beta again in a new epoch → Ready with no load; the ClientWorld writer never lost; the round-7 clock test and rails 17/17 again green. 🧹 the test scripts now reuse ONE scratch level each (DpsRound7, DpsRender7, DpsTravelA/B, deleted by the runner before a run); 21 timestamped scratch levels of the day removed. ⏳ eight of HROT's 13 terrains have no Unreal level yet (air-range, berlin, bt-range, cqb-village, highway-rest, indirect-fire-range, roadblock-street, scale-1); the live run against the gateway's round-7 build (`610cb14`) and HROT `ui`'s load step is next. |
| U-18s | ✅ built `2026-11-21`: **THE IG AS ONE PACKAGED CLIENT APP (step 1 of terrain packages)** (user: *"i would like to have one unreal client app that is able to load preprocessed terrain bundles by name (name comes from HROT). cooking on machine with editor is no issue. just i do not want to recompile the client for every new terrain."*). ⭐ **the plugin split**: `HrotTerrain` held the runtime classes (vehicles, people, animals, missiles, fire, the shot renderer, the soundscape) in an EDITOR module — a shipped app cannot load one; it is now a **Runtime** module (its name kept: every kit asset points at `/Script/HrotTerrain.<Class>`), the importer `UHrotTerrainLibrary` moved to the new editor module **`HrotTerrainEditor`** (same class name — the scripts keep calling `unreal.HrotTerrainLibrary`), its two runtime functions to `UHrotRuntimeLibrary` (PoseNow, AddPersonState; the editor library forwards); UnrealEd only under `bBuildEditor`; the ShaderCompiler include guarded. ⭐ **`scripts/unreal/hrot_package_client.ps1`**: the start level `/Game/Maps/IgStart` (`hrot_ig_start_level.py`: ground, sun, sky, the IG game mode), a marked packaging block in the project's DefaultGame.ini (IoStore + pak; cook ONLY the start level + the shared folders the code loads by path: /Game/Hrot Vehicles · People · Air · Dragon · Paint · Missiles · Animals · Fx · Audio · AudioPro, and exactly the Lyra subfolders of the assets named in code — NO terrain level), `GameDefaultMap=IgStart`, then `BuildCookRun … -createreleaseversion=1.0` → `D:\Work\HrotIG\1.0` (5.9 GB) and `HrotUnreal\Releases\1.0` (the base a terrain package is cooked against). ⚠ **measured on the way**: cooking Lyra's whole /Game/Audio and /Game/Characters/Heroes failed (203 errors: gameplay Blueprints needing LyraGame, MotionWarping, GameplayMessageRuntime); then 40 of OUR animations (`/Game/Hrot/People/Anims*`, copied from Lyra) carried Lyra's editor-only FootstepEffectTagModifier record, whose Blueprint the cooker loads and fails on → `scripts/unreal/hrot_strip_lyra_modifiers.py` (dry-run first; strips only records naming that modifier; the footstep notifies stay) — cook 0 errors. ⭐ **the packaged client reports on itself** (no Python there): `-HrotIgStatusEvery=<s>`, `-HrotIgShotAt=<s>` (HighResShot), `-HrotIgQuitAt=<s>` on AHrotDpsGameMode. 📌 **proved LIVE** (test HROT, `showcases/player-station`, the gateway on domain 5 / ig-live, the client off-screen `-RenderOffScreen` 1280×720): joined, ClientWorld Ready for epoch 1, 557-561 entities and ~1070 traffic movers tracked, ~35 fps, the screenshot shows the scenario's vehicles on the start level (camera at the origin; this HROT build sends no terrain name, so no level switch). ⚠ found: `ddsc.dll` is staged next to the exe, the module looked only in the plugin folder (a false error; now both); **CitySample's `M_Crowd_Head_v2` does not compile when cooked** (it needs mesh distance fields, off in this project) → civilians' heads use the default material in the packaged client — enabling `r.GenerateMeshDistanceFields` changes the editor for every mesh: the user's call. 🗂 outside git (the Unreal project): IgStart.umap, the config block, the 40 stripped animations. ⏳ step 2: a terrain cooked as its own package against release 1.0; step 3: mounted by name. |
| U-18t | ✅ built `2026-11-21`: **TERRAINS AS SEPARATE PACKAGES, LOADED BY NAME** (steps 2-3 of U-18s; the user: one client, terrain bundles by HROT's name, cooking on an editor machine fine, no client recompile per terrain). ⭐ **a terrain package = a content plugin `HrotTerrain_<name>` cooked as DLC against the client's release**: `scripts/unreal/hrot_package_terrain.ps1 -Terrain <name> [-Source <level>]` writes the plugin (mount point `/HrotTerrain_<name>/`), COPIES the terrain's level into it as `/HrotTerrain_<name>/Maps/<name>` (`hrot_terrain_into_package.py`; the source level stays), runs `BuildCookRun -dlcname=HrotTerrain_<name> -basedonreleaseversion=1.0 -iostore` (only what the release lacks is cooked in: the landscape, its buildings, trees, materials and their shader library) and copies the package into `<client>\Windows\HrotUnreal\Terrains\<name>\`. ⭐ **the client mounts by name**: `UHrotDpsSubsystem::ResolveTerrain` (called for every Session.Terrain, U-18r) tries TerrainLevels, the /Game/Maps convention, then the package — present (the editor) or `<TerrainsDir>/<name>/*.pak` mounted through `FCoreDelegates::MountPak` (with its IoStore container), the content path registered (`FPackageName::RegisterMountPoint`) and its **shader library opened** (`FShaderCodeLibrary::OpenLibrary(<plugin>, …)` — a plugin manager mount would, a hand mount must; without it the terrain's materials fall back); TerrainsDir = `-HrotTerrains=<dir>` or `<project>/Terrains`; the Failed reason names the folder looked in. `-HrotIgTerrain=<name>` shows a terrain without a station (preview / check), `-HrotIgView=X,Y,Z,Pitch,Yaw` places the camera. The base packaging sets `Plugins\HrotTerrain_*` aside while it runs (no terrain in the base) and warns that packages of an older build of the release must be re-cooked. 📌 **proved**: the client re-packaged (release 1.0, 0 errors), then `farm` cooked as a package (0 errors; 814 MB ucas; its own shader library ~900 shaders), then the packaged client — built BEFORE the terrain existed — started with `-HrotIgTerrain=farm`: mounted the package and its shader library, opened `/HrotTerrain_farm/Maps/farm` in 0.98 s; the screenshot shows the landscape with its blended materials, the farmhouse and the sky. The terrain-follow test (fake station) 7/7 again. 🗂 outside git: `HrotUnreal/Plugins/HrotTerrain_farm` (the copied level), the client in `D:\Work\HrotIG\1.0` with `Terrains\farm`. ⏳ the other terrains (demo-city, test-town, city-battle, basic-desert) not packaged yet; a live Session naming the terrain (this test HROT build sends none) not yet run; package encryption (the purchased sounds in the base) not yet on; the importer could write terrains straight into their plugin. |
| U-18u | ✅ built `2026-11-21`: **ENCRYPTED PACKAGES, ALL FIVE LEVELLED TERRAINS PACKAGED, THE UNREAL PROJECT UNDER LOCAL VERSION CONTROL** (user: *"yes"* to encryption + the other terrains, after the Sonniss licence was read: games are allowed (*"synchronization with … games"*, *"may be sold as incorporated into licensee project"*), sharing the files is not (*"may not … share … with any other party"*, no *"network-drive, server"*), one workstation (*"sole editor, otherwise a multi-user license"*); no encryption required). ⭐ **encryption**: `hrot_package_client.ps1` makes an AES-256 key ONCE into the project's `Config/DefaultCrypto.ini` (never printed, never in git) and turns on pak index / asset / ini encryption; the key is compiled into the client, terrain packages are cooked with it. 📌 measured: the base container mounts `Flags=(Compressed|Encrypted|Indexed)`, so do the terrain containers; the client re-packaged (0 errors), then farm, demo-city, test-town (~814 MB each), city-battle (4.4 MB), basic-desert (3.9 MB) packaged (0 errors each) and the client showed farm and demo-city by name (each loaded in ~1.2 s). ⚠ what it is: an obstacle, not a lock — the key sits in the shipped exe (community tools find it). If the key is LOST: shipped clients keep working; new packages need a new key → re-package the client + re-cook every terrain (no work lost). ⭐ **the Unreal project's local VCS** (user: *"no github and no public server then, we can stay local"* · *"what i want to keep in local VCS is our own content (or the modification of the original assets…) … pick what is easiest for you (and for me to backup)"*): `D:\Work\HrotUnreal` is a git + LFS repo (843 files, 1.5 GB, 824 LFS objects): Content/Hrot, our levels, the terrain-package plugins, Config, Source, and the 86 files we changed inside third-party packs (force-added; the rule: force-add any pack file changed later); out: the re-downloadable packs (THIRD_PARTY.md lists them), the sound cuts (licensed audio; regenerated by sound_cut.py + hrot_sound_import.py), caches, Releases, Data, the key. `backup.ps1` mirrors `.git` + the key to `E:\HrotUnrealBackup` (the external SanDisk SSD; C: and D: are ONE physical disk) — fsck clean, all LFS objects, the key identical. ⏳ the three big packages each carry the same trees and ground (EuropeanBeech 3.7 GB source, Fab/Megascans, MSPresets): a shared terrain kit in the base is next. |
| U-18w | ✅ built `2026-11-21`: **THE SHARED TERRAIN KIT IN THE BASE CLIENT** (user: the terrain packages of farm, demo-city and test-town were ~814 MB each because every one repeated the same vegetation and ground materials). `scripts/unreal/hrot_terrain_kit.py` (run in the editor, `-nullrhi`) takes the UNION of the `/Game/...` packages in every `Plugins/HrotTerrain_*/…/Metadata/ReferencedSet.txt` (232 packages: `/Game/EuropeanBeech` textures + SimpleWind meshes + materials, `/Game/Fab/Megascans` plants and surfaces, `/Game/MSPresets/MS_Foliage_Material`, `/Game/Fab` material functions, textures and parameter collection), excluding `/Game/Hrot/Buildings|Roads`, `/Game/Maps` and every `/HrotTerrain_*` package, and writes the 54 FOLDERS holding them to `Config/HrotTerrainKitDirs.txt` of the Unreal project (a union with the existing file - the list only grows, because once the kit is in the base the terrain packages no longer reference it); `hrot_package_client.ps1` adds each folder to `DirectoriesToAlwaysCook`. ⚠ **a PrimaryAssetLabel does NOT work for this** (tried first, as designed): the label with `explicit_assets` and AlwaysCook was created and the AssetManager scanned it (`DumpTypeSummary` count 1, it listed the assets as dependencies) - ⛔ yet the client cook pulled in none of them, with the rule priority -1 and with 1; so the label asset was dropped and the folder list is the mechanism. 📌 measured (the same five terrains, 0 errors each): the base client `.ucas` 5108 → 6437 MB (the whole `D:\Work\HrotIG.0` ≈ 7374 MB without the terrains, was ~5.9 GB; the base's cook set 4532 → 4838 packages); terrain packages farm **814 → 26.9 MB**, demo-city 814 → 26.9, test-town 814 → 26.7, city-battle 4.4, basic-desert 3.8 (all five together 89 MB, was 2.4 GB). The client showed farm and demo-city by name (terrain package mounted, `LoadMap(/HrotTerrain_farm/Maps/farm)` 1.09 s, demo-city 1.14 s), 0 `invalid ShaderMap`; the farm frame has the grass / dirt ground materials and the farmhouse. ⚠ ALSO FOUND: the client build failed with C++ duplicate-definition errors in unity files (`HrotWeaponFx.cpp` vs `HrotExplosionFx.cpp`, `HrotDps*.cpp` - anonymous-namespace helpers of the same name) because the project became a git repo and UBT's adaptive unity (working set from `git status`) cannot see the HrotTerrain sources, which are a link into this repo; so the client script now builds with `-ubtargs=-DisableUnity` (the duplicates stay in the C++, harmless without unity). ⚠ caveats: a folder is cooked whole (a few unused neighbours of the used assets ride along); a terrain using a NEW kit asset carries it in its own package until `hrot_terrain_kit.py` is run again and the client re-packaged (then every terrain cooks again); the 11 loose `/Game/Hrot/*` assets stay in the terrain packages. |
| U-18x | ✅ built `2026-11-21`: **TERRAIN PACKAGES BY NAME AND CONTENT; THE FIRST LIVE RUN AGAINST HROT `ui` + THE GATEWAY; UNITY-BUILD COLLISIONS FIXED** (the gateway's NOTE-…-Gateway-Terrain-Seats-Offers: `Session.Terrain` + appended `TerrainBaseHash` / `TerrainOverlayHash`, "pick your bundle by name AND hashes"; types regenerated at gateway `0563759`). ⭐ **a package's identity**: `scripts/unreal/hrot_terrain_manifest.py` writes `hrot-terrain.json` beside a package — the HROT terrain's content hash, HROT's `TerrainContentHash.OfTerrain` reproduced byte for byte (📌 equals HROT's own `terrain.hash` for test-town) — and `hrot_package_terrain.ps1` writes it every time; manifests written for the five packages. ⭐ **the client** (`UHrotDpsSubsystem::ResolveTerrainVersion`): a stated base hash must match the manifest, a stated overlay must be carried (none is yet) — else ClientWorld Failed naming which; the editor's /Game/Maps working levels are not checked (logged); the world re-resolves on a new epoch OR a changed terrain / version. 📐 HROT: the base hash is stated ONLY with an overlay (`TerrainResidency.Commit`: `ResolvedBaseHash = OverlayFolder != null ? BaseHash : ""`), the overlay hash is the overlay header's. ⚠ **unity-build collisions (measured)**: since the Unreal project is its own git repo, UBT's adaptive unity no longer sees our plugin's files as edited and merges them — `HrotDpsWorldClock.cpp` / `HrotDpsRender.cpp` re-defined `Real`, `V3`, `Copy`, `StateName` (anonymous namespaces), `HrotCamera::Near` shadowed a local, two identical `LoadRooted` templates — renamed per file, the local renamed, `LoadRooted` made ONE `HrotLoadRooted` (HrotRuntimeLibrary.h); the worker's `-DisableUnity` workaround removed; editor and game build with unity. 📌 **LIVE** (HROT `ui` `f5851caf0` Release + gateway `0563759` via `package-extension.sh`, the packaged client): the clock anchors on SimClock (sim 3.798 → 7.799 → 11.798 at 4 s reports; pause → Stepped held at 11.997), the probe offset 0.77-1.1 ms (RTT 0.3-0.8 ms); farm mounted + loaded 0.82 s, test-town 0.77 s, berlin Failed with the reason. ⛔ **HROT's load did not wait for the client**: the epoch's FIRST Session named no terrain (the name came 10 ms later), and a Failed for exactly the load's epoch did not fail it (the LinkedClient step logged nothing) — reported: gateway NOTE-2026-11-21-Unreal-Live-Linked-Load.md (`b740b39`). Rails 17/17, the terrain-follow test 7/7. ⏳ Megascans grass (`MI_skFjJ`, `MI_rbEkI` + billboards) lack the InstancedStaticMeshes usage flag → default material in the cooked client; DD-022 P-7 (FrameKindRepeat, Fade) when it reaches the IDL. |
| U-18y | 🔄 IN PROGRESS `2026-11-21`: **ENTITY LABELS (3-D CARDS), HROT's WAY** (⭐ `2026-11-22`, user: *"we can leave the HROT labels via Gizmo, but we do not need to subscribe to that layer, so it stays optional"* ⇒ the cards are the CLIENT's, drawn from entity data; DD-024's card layers only with `-HrotIgWireCards` (`bWireCards`); the missing facts — symbol, health fraction, commander, behaviour, stress — asked of HROT as an on-change `EntityStatus` on the world partition, [NOTE_UnrealIg_To_Ui_Entity_Status.md](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Entity_Status.md)) (owner R-143 three modes; gateway DD-024 / R-144: HROT's card gizmos over `GizmoFrame`, cutoffs the CLIENT's, rule A = an Air anchor's card never cut; our counter-proposal NOTE-2026-11-21-Unreal-Labels-Via-Gizmos `6a2e289`). ⭐ built: `HrotCards.h/.cpp` — HROT's `SymbolCode` / `SymbolGeometry` / `SymbolRenderer.Measure` and `EntityCardRenderer.Layout` / `DrawCard` ported line by line (MinWidth 72, Padding 4, RowGap 2, Leader 20; frame row 0, bar row 10, name row 20; items carry a client-side m/px cutoff); `HrotCardLayer` — a card painted once into a render target (2x supersampled, the anchor at the texture centre) shown as a screen-space `UMaterialBillboardComponent` at the body's top, DEPTH-TESTED (HROT's per-pixel occlusion); repaint only on content / visible-items change (R-2084); material `/Game/Hrot/Fx/Labels/M_HrotCard` (`scripts/unreal/hrot_card_material.py`: AlphaComposite, unlit, after DOF, opacity max(a,r,g,b) because runtime-font canvas text writes RGB only); `HrotDpsCards.cpp` — a STAND-IN source from Entity data in HROT's card shape until DD-024 lands; modes 1 off / 2 commanders (+ aircraft) / 3 every unit, L key, `-HrotIgLabels=`, status line; `UHrotCardLayer::ExportSymbolSheet`. Rails `Hrot.Dps.Cards.Symbol` / `.Layout` ✅ (19/19 with the rest). ⏳ the scene check `scripts/unreal/hrot_dps_labels.py` (cards, wall occlusion, cutoffs, rule A, the symbol sheet) not yet passed — `new_level` failed to save on the editor's 2nd frame (retried with a 5 s delay); the billboard's screen-size formula (`ScreenSize`) is UNVERIFIED against a measured frame; then the DD-024 wire adapter (when built) and a re-package. |
| U-18z | 🔄 IN PROGRESS `2026-11-21`: **HROT's GIZMOS IN THE IG** (SimNetGateway DD-017 §3.7, DPS-Client-Guide "Gizmos"). ⭐ built, compiles, UNVERIFIED: `HrotDpsGizmos.cpp` — `GizmoLayers` (HROT DebugTraceLayers names) sent as `GizmoView` (ClientId = the ClientWorld id, 10 Hz, re-sent every 2 s: the view is VOLATILE), `GizmoFrame` per layer kept as its complete primitive list (a disposed layer removed), drawn every frame through the line batcher (DrawDebug*, Development builds): LineStrip, Arrow, Circle (a sphere, Width = radius m), Polygon (a triangle's outline on the ground, z 0 on the wire), Box (centre + extent x / y / angle), Text; Icon reserved. G key toggles Paths / Contacts / FireTraces / Routes; the status line reports it. ⏳ a fake-station rail (FakeStationGizmoFrame) and a live run against the gateway; filled triangles; the DD-024 entity cards as one more kind here (U-18y). |
| U-19 | ✅ built against FAKES `2026-11-22` (U-19a `f1feb79d4` · b `f1feb79d4` · c `733ba0478` · d `ea87a55f7` · e `beebeb6e4`; 28 rails, the fake-station scene green) — ⏳ LIVE once the gateway writes the topics (T-064..T-067); ⏳ a man's `UnitId` asked (gateway `a98df9f`): **THE SQUAD'S RADIO — HROT's shouts, reports and orders as the private pack's recorded lines** (user: *"it might be nice effect if we follow that leader or simply be somewhere close to hear those"*, *"Yes, please start."*). ⭐ Design: [DESIGN_IG_Squad_Radio.md](DESIGN_IG_Squad_Radio.md) — slices U-19a (the contract regenerated: Utterance / Report / Order / Ambience / Weather, bursts, fade), U-19b (the voice: `HrotVoiceLines` pure map, `UHrotVoicePlayer`, world vs earpiece), U-19c–e (bursts, ambience + weather, fade / subtitle). Wire: SimNetGateway DD-026/027/028, nothing written yet ⇒ built against fakes. |
| U-19g | ✅ built `2026-11-22`: **five fixes from a LIVE run** (`player-station`, demo-city, the user watching). ① **prone death** (U-18d, `HrotDpsPeople::Look`): incapacitated in a crouch / prone plays `Death.Crouch` / `Death.Prone` (the kit's roles), standing keeps `Dying` (→ `Death.Stand`); dead from the same stance is the same base, so no fall replays; the standing death used to jump a prone man up. ② **no idle engine on an empty parked vehicle** (U-18n, `UHrotSoundscape::UpdateEngines`): pure `EngineWanted(bGround, bCrewed, stillFor)` — a ground vehicle with nobody aboard that stood < 0.5 m/s for 2 s has no voice (a new one is assumed still until seen moving); aircraft and crewed vehicles unchanged. ⭐ ONE owner of the crew fact: `UHrotDpsWorld::UpdateCrews` (a person entity's `SeatVehicleId` / `ParentId` names the vehicle) writes `AHrotVehicle::bCrewed` each frame (default true for hosts that do not know); the soundscape never scans riders. ③ **click-to-select on soldiers** (U-18m, `AHrotDpsCamera::PickAt`): the visibility trace does not see skeletal bodies, so every drawn entity (`UHrotDpsWorld::CentreOf`: a man 1 m up, a vehicle's bounds centre, a body-less unit's anchor) is projected to the screen; the nearest within 24 px (the projection is in mouse units, so DPI is already in it) wins unless the trace hit is nearer the camera (pure `HrotDpsPick::Choose`). Nothing drew the selection: the HUD now draws four yellow brackets at the selected entity (`DrawSelection`). Hooks `ScreenOf` / `TestClick`; proved by the labels scene (man 30 m ahead: left click selects, brackets drawn, a click on nothing deselects, right click opens the unit menu). ④ the sound log also goes to the UE log (`LogHrotSound`, Display; DESIGN_IG_Squad_Radio.md §8). ⑤ `-HrotIgFollow=<id>`: follow that entity as soon as it exists (beside `-HrotIgFollowFirst`). Rails `Hrot.Dps.People.Look` (extended), `Hrot.Dps.LiveFix.Pick` / `.Engine`, each red-proved by one mutation. ⭐ **Second batch (live play):** ③a a man is a SEGMENT feet -> head, not a point (clicking his head worked, his body did not): `UHrotDpsWorld::BodyBox` = his visible skeletal meshes' bounds (a held rifle excluded; prone / crouched shrink by themselves); `HrotDpsPick::FCand` has a second screen point (`bSeg`), the distance is point-to-2D-segment (`DistToSegment`), threshold 24 px; a vehicle / unit stays a point at its box centre. ③b the brackets enclose the entity's OWN body: the vehicle's mesh components only (not `GetActorBounds` of the whole actor - effects, parts, sockets - which put the rectangle far above a HMMWV), the 8 projected corners' screen rectangle (+4 px a vehicle, +6 a man) via `AHrotDpsCamera::ScreenRectOf`; the pick uses the same box. ⑥ the mouse: RMB held for LOOK (past `MenuClickSeconds` or `MenuClickTravel`) hides the cursor and switches to `FInputModeGameOnly` (relative, no screen edge); on release the cursor is put back at the press point (`SetMouseLocation`); a short click is untouched and opens the menu where it was clicked. ⑦ the follow camera crossing the eyes stage keeps the view: pure `HrotCamera::EyesEntry` (the held offsets from his heading that make the gaze = the orbit's yaw / pitch) in, `EyesLook` out (the orbit continues from the gaze); Follow mode only (a director-bound view is the station's pose). ⚠ the eyes' HROT spring (4 / s, `LookSpringRate`) still eases the held offset back to his heading after entry - unchanged by design. Rails `Hrot.Dps.LiveFix.Pick` (+ the segment cases), `.Eyes`; labels scene: body click, 30 px beside misses, the vehicle's box and rectangle ignore a 6 m attached part, eyes in / out worst step 0.00 deg (50 deg with the fix removed). ⚠ the mouse capture is input and not provable by a scene - checked by code and by the user's run. ⭐ **Third batch (remote drive, `2026-11-23`, against HROT `ui` CE-11041 + gateway DD-029 / T-070 / T-071):** ⑧ the camera follows the SLOT when HROT moves our seat to another unit (`AHrotDpsCamera::Tick`: Playing, `PlayedUnit` non-zero and not ours ⇒ `EnterPlayer` on it — the drive hand-over's vehicle, get-out's soldier), never a client-side decision; ⑨ `OwnUnit.Actions` (HROT's offered-verb list, in its order) is read into `UHrotDpsStation::Actions()` (`FHrotDpsUseAction`) and logged with the use line — the hold-F list draws from it (⏳ not drawn yet). The check script `hrot_drive_check.py` now aims until the crosshair rests on the vehicle 10 ticks, holds W, measures the vehicle's travel, then taps use again (get out). ✅ **Measured live `2026-11-23`** (`--mode editor`, HROT `ui` `cd48f7c97` + gateway `f996d96` T-072, the deploy-flow seat): Drive at 2.8 m ⇒ seated as driver ⇒ the slot moves to the HMMWV, the camera follows; W 6 s ⇒ the HMMWV moved **71.1 m**; a second press ⇒ Get out, the slot and the camera back on the soldier. (Earlier runs: T-072 missing — the slot stayed on him; the script pressing at the reach's edge — refused OutOfReach; it now presses only while HROT offers the action.) ⭐ **U-19h (`2026-11-23`, the user away; `0cb8e33aa`, `af58cdc62`):** ⑩ the hold-F list (`HrotDpsUseList.h`: a tap = the primary on release; held ≥ 0.25 s = HROT's `OwnUnit.Actions`, wheel / 1-8 over available rows, release sends that `Verb`); ⑪ a missing death clip falls back Death.Crouch/Prone → Death.Stand → `Dying` (the civilian kits have only `Dying` — measured by `hrot_kit_audit.py`; a shot civilian showed the reference pose); ⑫ a SUMO car HROT takes over (same network id = the mover id, `TrafficGather.cs:76`; DIS `1.1.0.81`, TKB 1002/1050-1056) gets the mover's car / van / bus model by TypeId (`HrotDpsTrafficKit.h`); a weapon system (DIS cat 50, the M2) is a cube-built gun stand-in (no HMG mesh in the project); ⑬ ATGM / SAM / air-to-air Fire plays `wpn/missile_launch` (mono, weapon-levelled); ⑭ demo-city's roads: HROT's road scene (`Hrot.Tools.RoadScene`, 301 tiles) laid into the existing `demo_city_look` (`hrot_add_roads.py`; per-terrain flat materials, ⛔ never the shared `M_HrotRoad`); ⚠ a PACKAGED client needs the demo-city terrain package re-made. Measured: the civilians stand upright (bones and pictures; `hrot_person_pose_check.py`, `hrot_live_shots.py`); the freezes are the editor building skinned assets on first draw (19.8 s) and first-use synchronous loads (1-3 s), none at the first shot (`hrot_freeze_check.py`; [note](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Models_And_Freezes.md)). ⑮ the freezes, fixed at join (`4b2b44914`, `989c9a891`): one preload loads every person kit, builds each civilian body class 6 times to collect the outfit / face meshes its Blueprint picks (32 beyond the kits'; the 6th round adds 0), finishes their skinned-mesh build in the editor, and loads all 637 sounds — measured live: the first-appearance hitch 19.8 s → 14.7 s (kits only) → **3.2 s**; in play ≤ 0.44 s (was 1.1–2.9 s); the join pays 25 s once in the editor. ⑯ civilians lying (user: after a few minutes): NOT reproduced in four live runs (12 min, and with gunfire toward them): HROT sends them upright (`SimTransform` yaw-only, polled over HTTP), the client draws them upright (bones at LOD 0, pictures every 90 s); in these runs HROT deletes them after they hide (CivilianBehavior `Inside`, CE-2236, by design — DESIGN_Civilians_And_Crowd_Control R-4035). The user's session (22 Nov, before the CitySample 16-bit bone-index setting) kept them in the `Unarmed.Stand.Run` clip for 10 min. ⭐ a diagnostic now logs any person who ARRIVES tilted from HROT (`HROT person %d arrives tilted`, pitch / roll > 20°, log only). ⑰ **Stechovice performance, measured `2026-11-23`** (HROT `ui` `96722b016` headless + gateway, the client as a game, 1920 × 1080, Ryzen 7 6800H / RTX 3070 Laptop; Unreal CSV profiler, 6,000 frames, load excluded): frame 24.1 ms mean (≈ 41 fps), p95 32.9 — ⭐ **game-thread bound**: game thread 24.0, render thread 12.1 (12.1 of it waiting), GPU 11.1, RHI 5.4. Game thread: EndOfFrameUpdates 8.6 ms (render-state / transform pushes), Tickables 6.2 (UHrotDpsWorld's tick: DDS reads, Place of every entity, cards, sound), Animation 3.3, TickActors 1.8. ⏳ ours: place only what moved, measure the tickable by part. HROT's side: [NOTE_UnrealIg_To_Ui_Headless_Performance_Stechovice.md](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Headless_Performance_Stechovice.md). ⭐ Step A (`4b124cdbe`): CSV scopes `HrotDps/<part>` — our world tick 4.1 ms (Place 3.1 for 89 bodies re-placed every frame). Step B (`84f021d22`): a still body is not re-placed (`NeedsPlace`) — 89 → 33 bodies, our tick 4.1 → 3.0 ms, the frame unchanged. Step C (Unreal Insights, `-trace=cpu,frame -statnamedevents`, the game thread's events exported by `TimingInsights.ExportTimingEvents`, the last 60 s): ⛔ **the US soldier is 16 skinned meshes** (SK_US_Soldier_Base + 15 accessories: helmet, scope, glass, backpack, pouches, belt, guards, holsters) — each one's `SkelComp UpdateTransform → MeshObject Update` every frame ≈ 30 % of the game thread (47,000 updates / s); Cascade `P_Fire_Wall` (fire spots) 6 %. Step D (`509be0bf8`): one merged mesh per soldier kit (the existing `UHrotPersonState::MergeBodyParts`, cached and rooted, merged at the preload: 14 parts → 1 mesh, 28 material slots, 0.01 s; merged-in parts destroyed) — ✅ **measured: frame 21.1 → 13.2 ms (≈ 76 fps, p95 15.4), game thread 20.9 → 8.0, EndOfFrameUpdates 7.3 → 0.55, Animation 3.0 → 1.0**; the client is now render-thread / GPU bound (12.7 / 11.7 ms). ⚠ a packaged build needs CPU access on the 15 soldier part meshes for the runtime merge; crowd bodies are not merged yet. ⑲ **Stechovice live play (`2026-11-23`, HROT `ui` `9208d62fe` with CE-11045/11046)**: HROT alone headless 48.3 sim ticks/s (was 23), with the gateway + client attached 25.6 ticks/s (⏳ why); the client 13.7 ms mean / 21.7 p95, render-thread / GPU bound. The user's list: soldiers float / sink; grey, giant grass that drops detail early; the Vltava dry; Apache and A-10 grey blocks; label cards squashed and cut on the left; no tracers; no rotor / jet sound; walk cadence faster than the motion (sliding feet). Measured (`hrot_ground_compare.py`, 74 soldiers, HROT z vs the Unreal ground below): mean 0.88 m, max 2.78 m, both signs; the best single horizontal shift within ±60 m leaves 0.88 m ⇒ ⛔ not an offset — the same 30 m source interpolated into two different surfaces ⇒ ✅ rebuilt (`terrain-to-unreal.py --look` from HROT's imported `assets/terrain/Stechovice`, `hrot-roadscene`, `look.py`): 0.01 m mean, 0.16 m max over the same 74 soldiers; HrotUnreal `baca6f6`. ⚠ `hrot_look.py` named a terrain's cover / road masks and ground / road materials ONE name for every terrain (`T_HrotCover`, `T_HrotRoads`, `M_HrotGround`, `M_HrotRoad`) — a rebuild overwrote what the other look levels read; now `<name>_<terrain>` (`tname`). |
| U-19h | ✅ built `2026-12-05` (CE-11089 marksmanship leftovers; CE-11090 stills): **BLOOD WHERE HE WAS HIT, AND EVERY STILL ITS OWN PICTURE.** ① `UHrotDpsHitMarks` draws HROT's `DPS_HitMarks` (the ring of the last 24 marks: part, a point in the part's unit box, the face entered, the kind — the gateway maps HROT's part id to the wire `BodyPart`, `HitMarksGather.cs:48`) on OUR skeleton: `HrotMark::Place` puts the torso / head by all three coordinates in a body frame read off the bones (up pelvis → neck_01, left thigh_r → thigh_l, so a prone man is right too), a limb along it by x and round it on the face entered; each spot is a DECAL (`M_HrotBloodMark`, `scripts/unreal/hrot_shotfx_assets.py`) attached to the part's bone and projected INTO the body along the hit — ⚠ a flat disc on HROT's thin box was hidden inside the vest, pack and sleeves (measured live); arrows / bolts are shafts; looks per Map 3D §6y HM-2 (bullet 9 cm, fragment 6, burn 16 char, the newest three fresh). Rail `Hrot.Dps.HitMarks`; live on `df-lone-soldier-reflex` (test-town): 41 marks drawn on two men, visible from four sides. ② ⛔ **a capture / still job after the first in a world wrote the FIRST job's image**: each job's start drops the scene capture, the kept render target was bound only when IT was made ⇒ the new capture had no target (`HrotDpsRender.cpp` `RenderFrame` now binds it every frame; the old capture is destroyed). 📌 measured: four captures from four cameras byte-identical before, all distinct after |
| U-19i | ✅ built `2026-12-06` (gateway T-093 / DD-022 §3i, HROT CE-11094): **FILMING A REVIEW — A SEEK IS A JUMP STEP.** In a render job on the editor's review no `ClockStep` ever comes; each landed seek is a `ClockStep` with `JumpSeq` > 0 (its `StepSeq` the last real step's). ① `UHrotDpsRender` keeps jump steps apart (`JumpsSeen`, keyed by `JumpSeq`); a `FrameRequest` naming a `JumpSeq` not yet presented waits on THAT jump's `Samples` (counted since the last presentation, whatever their `SimTime`), then acks it and remembers it (`LastJump`). ② `FHrotDpsClock::OnJumpStep` holds the world at the jump's `TargetSimTime` — the WORLD's sim time, which in a review differs from a `SimClock` anchor's — and ignores that epoch's anchors until the job ends (`EndJumpHold`). Rail `Hrot.Dps.Motion.Anchor`. **Live:** R-1 / R-1b / R-2 (`ig-director-check` from the editor's review, a reel naming the recording) 765 frames each to 22.367 s, 600 jump frames, barrier waits / timeouts / over 0; stills test 3 through the client 6 / 6, each still's units where `frames: map` has them |
| U-19j | ✅ built `2026-12-13`: **V — the view locked to the hull's nose** (user: *"when possessed a vehicle, i need a way how to lock the view to the front direction of the vehicle so that (for example for a helicopter or dive attacking plane) i know where the rockets or bullets from a fixed cannon will go. Hrot uses "V" key to lock the view to the vehicle's front direction, where the aiming needs to be done by steering the vehicle"*). Ported from HROT's `EmbodiedKeys.LookLock` / `PossessionStation` CE-1351: a vehicle or a flyer only; V toggles; the keys still steer; the mouse still looks OFF the nose (`HullLookYaw` / `HullLookPitch`, zeroed by every V) and V again frees the look; no re-centre while locked (HROT's `Recentres` has `!HullLocked`); a new possession starts unlocked. ⚠ **deviation, deliberate**: the client locks the PITCH to the hull's as well — HROT's lock is yaw only (`_yaw = hullYaw + _hullLook`, pitch stays the mouse's), which in a dive keeps the view level while a fixed gun points far below it. The HUD's AIM line says `V: hull view` / `HULL VIEW (V: free look)` (yellow). At his eyes (O) the crosshair is the boresight; behind the vehicle it is along the nose from the camera, so a near target has parallax. Code: `AHrotDpsCamera::TickPlayer`, `HrotDpsHud.cpp`; script hooks `PlayerToggleHullLock` / `IsHullLocked`. ✅ **Measured live** (`hrot_hull_lock_check.py`, HROT-live + gateway, ah-flame-attack with its Flame Helicopter made playable in a scratch copy): free look 40° off the nose → V → 0.0° / 0.0° off (yaw / pitch); turning with A for 4 s (the hull swung 213°) worst 0.03° off; a 20° mouse look while locked → 20° off; V again → free, and 4 s of turning left the view 148° off the nose. ⚠ seen in the pictures: at his eyes (O) a helicopter's eye is inside the drawn Apache's fuselage (`RotorcraftEyeHeight`, not this change). |
| U-16h | ⚠ PARTLY built `2026-11-19`: **projectiles + explosions** (user: *"grenade in flight position will be sent from HROT; what is needed are grenade model and explosions (also for other stuff like tank/mortar shells)"*). A projectile in flight = HROT's position each frame on a plain mesh (Lyra's `SM_grenade` copied to `/Game/Weapons/Grenade`; the lab flies it on an arc). **`UHrotExplosionFx::Explode`(location, normal, kind)** — kinds Grenade / Rocket / Mortar / TankHE, one table row each (effect scale, flash light, scorch size); the flash always (`UHrotShotRenderer::Flash`, pooled lights), the effect + scorch within `BlastRange` under `BlastPerSecond`. ✅ the flight, the call, the flash light. ⛔ **the explosion LOOK**: Lyra's `NS_Grenade_Explosion` drew nothing spawned this way (Lyra sets it up from its game-feature code; stylised anyway) — a realistic pack is wanted (Fab: Vefects' free *Realistic Starter VFX Pack*), one system per kind; ⏳ the scorch: our own soot decal (`M_HrotScorch`) replaces Lyra's particle-only decal (it painted a flat tan box) — not yet checked in a picture |
| U-16j | ⚠ built `2026-11-19`: **the explosion look + the Mixamo deaths and throw.** ① `UHrotExplosionFx` takes any effect (`UFXSystemAsset`: a Cascade `ParticleSystem` or a Niagara system; `ExplodeWith` for a trial); the table now names the user's **Realistic Starter VFX Pack Vol 2** (Cascade): Grenade = `P_Explosion_Big_B` ×1, Rocket = `Big_A` ×1, Mortar = `Big_B` ×2, TankHE = `Big_A` ×2 — from the ISOLATED trial (`animlab.py --only live --blasts Effect@scale,…`, each blast 40 m from the last, its own camera): Big_B = fire + dust + debris, Big_A = a fireball, debris, then a smoke cloud; at ×2 both read as a heavy shell; Big_C = a fireball → a smoke mushroom, Molotov = lasting fire, Side / Smoke = small puffs. ⛔ SUPERSEDED: the first trial (side by side) mixed one blast's smoke into the next picture and was read as "Big_C / Side / Molotov = a black column for a destroyed vehicle" — wrong. ⚠ **the lab's pictures were throttled**: the editor runs hidden and idles when not in front — six blast pictures 0.12 s / 1 s apart showed the SAME frame; the live phase now switches the throttling off (the crowd test's console commands) and times blast pictures by GAME time — ⏳ the default three kinds not yet re-pictured since. ② the user's Mixamo clips (7 deaths: front, back, both headshots, crouching headshot, crouch, prone; an overhand throw) imported (`hrot_mixamo.py`), retargeted onto the US soldier (52 clips, none missing), pictured (`animlab.py --only deaths,throw`, new `--only`). ⚠ pre-existing: the `throw` row's *hit heavy* soldier is not drawn (also in an earlier sheet) |
| U-16k | ⚠ built `2026-11-19` (user: *"try adopting the Middle East fighter"*): **the Fab "Middle Eastern Armed Fighter" as a person body** — a bare skeletal mesh (no Blueprint: `hrot_person.BODY_MESHES`, hand bone `HAND`), a Blender **Rigify** skeleton (`DEF-*` bones). 📐 measured: Unreal's auto retarget definition returned success with **0 chains** on it ⇒ the 20 chains by hand, named as `IK_Mannequin`'s (`retarget.py --body-spec`); T-pose arms: `CHAIN_TO_CHAIN` alignment ran (upper arm 122°) and still left the arms raised (rifle at the face, left hand reaching out) — **`MESH_TO_MESH` fixed it** (both hands on the rifle). 52 clips (`/Game/Hrot/People/Anims_Fighter`), 4 LODs (it had 1; ~100 k triangles at LOD0, 13 material slots). Pictured: `animlab.py --only fighter`. ⛔ **untextured (white)**: its FBX references ~40 texture files (`Afghan-Head-Color.jpg` …) that the Fab download did not contain (the bare FBX only, `%TEMP%/FabLibrary/…/afghanbetter_fbx.fbx`) — waiting on the user for the texture files |
| U-16l | ✅ built `2026-11-20` (user: the fighter's textures were missing — *"probably bad choice of model"*; two packs from one maker instead): **Fab "Modern Insurgent 7" and "Modular Insurgent 2" as person bodies** (`hrot_person.BODY_MESHES` `Insurgent` = `SK_Insurgent_P7`, `Insurgent2` = `SK_Preset3`). Unreal-native packs: textured, material variants (camo / colours), separate parts + merged presets, **UE4-mannequin skeletons** ⇒ the AUTO retarget definition works (21 chains, root pelvis), no alignment, no hand chains — the same path as the US soldier. 52 clips each (each pack has its own skeleton asset ⇒ its own copies: `Anims_Insurgent`, `Anims_Insurgent2`), 4 LODs (they had 1). 📐 `SK_Insurgent_P7` 40 k triangles, 11 material slots; `SK_Preset3` ~32 k vertices at LOD0. Pictured (`animlab.py --only insurgent,insurgent2`, the states shared as `animlab.INSURGENT_STATES`): rifle in both hands, walk / jog / crouch-walk aimed, yaw, unarmed, prone, dead — all correct. ⏳ the packs' other skins (`P7_Skin2/3`) and material variants for variety are not used yet |
| U-16i | ✅ measured `2026-11-19` (user: *"stechovice with 1000 fighting soldiers … at least at 30Hz, optimize"*): **1000 armed soldiers within 150 m, firing ~4 900 rounds/s, in play: 21.0 ms → 11.3 ms mean (p95 26.1 → 13.3 ms)** — 88 fps, checked in a picture. ① a SKINNED weapon is posed once and never ticks again (`ApplyWeapon`; its bones never animate) — −3.1 ms; ② **`UHrotPeopleLod`** (a world subsystem, every person registers in play): the body's tick by distance — within 25 m every frame, to 60 m 30 Hz, beyond 15 Hz — re-tiered a SLICE per frame, so each person's updates start on their own frame (staggered). 📐 why: the cost was the body component's tick COUNT (~7.5 µs each, every frame); URO, even forced to every 8th frame, changed nothing; one interval for all cut the mean but left the p95 (everyone on the same frame). The shots: firing driver + FireShot 1.1 ms, instance rebuild 0.2 ms (the renderer's own timers). ⚠ a still cannot show the far tiers' 15 Hz motion — to be judged live; editor play mode, not a packaged IG |
| U-13 | asphalt reads brown (darkened gravel) — a grey asphalt surface; the street view a little dark |
| U-14 | conifers: the Megaplants trees are SKELETAL (not instanceable) — a static Megascans spruce / pine set |
| U-15 | lane markings on rural roads: Sim.Scene draws dividers only between same-direction lanes — a centre line would be a SumoSharp change (read-only in HROT, R-4046): the user decides |

## ⭐ Building panels for Unreal — `hrot-building-panels` *(CE-11052, ui, `2026-11-24`; build-state: BUILT)*

Unreal's ask ([`5c36842fa`](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Missiles_And_Building_Damage.md) §2.3; our answer [NOTE_Ui_To_UnrealIg_Rounds_And_Building_Damage_Decisions.md](../../blueprints/batches/NOTE_Ui_To_UnrealIg_Rounds_And_Building_Damage_Decisions.md)):
`BuildingDamage` / `WindowDamage` name a wall by `(building key, panel, opening)` — the panel is its rank within the building (`BuildingPanelIndex`), the opening its index on that panel —
but the panels exist only after HROT's loader splits the footprint walls. A second copy of that split in the Python converter would drift, so HROT writes the table.

```mermaid
classDiagram
  class Program { <<hrot-building-panels, NEW>> +Main(terrain folder, out.json) }
  class TerrainFolderWorld { <<exists, Fdp.Toolkits>> +ReadDefinition() +ReadWorld() }
  class TerrainWorld { <<exists>> Panels Buildings }
  class BuildingPanelDump { <<NEW, Fdp.Toolkits/Terrain>> +Write(TerrainWorld, Stream) +ToJson(TerrainWorld) }
  class WallGroups { <<exists>> Count() IsBuilding() }
  class BuildingPanelIndex { <<exists>> ToGlobal(group, rank) ToLocal(panel) }
  class BuildingDamages { <<exists>> KeyOf(world, group) }
  Program --> TerrainFolderWorld : the ONE folder to world step (node load, navmesh prefill, roadscene)
  Program --> BuildingPanelDump
  TerrainFolderWorld ..> TerrainWorld
  BuildingPanelDump --> TerrainWorld
  BuildingPanelDump --> WallGroups
  BuildingPanelDump --> BuildingPanelIndex : rank order
  BuildingPanelDump --> BuildingDamages : the wire's key
```

```mermaid
sequenceDiagram
  participant C as scripts/terrain-to-unreal.py (offline, once per terrain)
  participant T as hrot-building-panels
  participant L as TerrainFolderWorld + TerrainWorldParser
  participant D as BuildingPanelDump
  C->>T: hrot-building-panels assets/terrain/Stechovice panels.json
  T->>L: ReadDefinition(terrain.json), ReadWorld(...)
  L-->>T: TerrainWorld (buildings expanded into panels, openings kept)
  T->>D: Write(world, file)
  loop every wall group (buildings, then free-wall lines)
    D->>D: key = BuildingDamages.KeyOf, then panels by BuildingPanelIndex.ToGlobal(group, 0..n)
    D->>D: per panel its openings in list order (kind, at, width, sill, head, glazed, doorId)
  end
  D-->>C: panels.json (invariant culture, byte-identical for the same terrain)
  Note over C: at join the client keys BuildingDamage.Panel / WindowDamage.Panel / Opening into this table
```

*What the pictures show that prose hid:* the tool owns no geometry rule — it is `TerrainFolderWorld` (the loader every HROT path shares) plus one writer that numbers panels by the
same `BuildingPanelIndex` the save, the load and the wire use; ⛔ the base terrain only (a scenario's overlay blocks are not merged — they are part of the scenario, not the terrain).

**File** `{ "format": 1, "terrain": "<name>", "buildings": [ { "key": "<terrain>/<label>", "kind": "building" | "wallLine", "group": n, "template", "baseZ", "storeys", "panels": [ { "panel": rank, "a": [x, y], "b": [x, y], "base", "top", "thickness", "storey", "openings": [ { "opening": i, "kind": "window" | "door" | "gap", "at", "width", "sill", "head", "glazed", "doorKey"?, "doorId"? } ] } ] } ] }` —
metres, absolute Z; `at` = metres along the panel from its `a` end. A free-wall line is keyed `<terrain>/wall:<label>` (`BuildingDamage` keys it the same way).
**Rails** (`FDP/Toolkits/Fdp.Toolkits.Tests/Terrain/BuildingPanelDumpTests.cs`): a breach and a window hit written through the damage records and the save are found at the same panel and opening in the dump;
every panel sits at its rank; the bytes are identical twice and under `cs-CZ`; cqb-village dumps every panel deterministically.

## ⭐ U-20 Building destruction in Unreal *(unreal-ig, `2026-11-24`; build-state: READY-TO-BUILD)*

🔒 User: *"whenever a building is first time destructed, we should somehow replace it with another model which is breakable for performance"* ·
*"let's work on some different terrain that supports destructible buildings from templates … larger stechovice terrain later"*.
Inputs: HROT's panels (`hrot-building-panels`, section above) and DPS `BuildingDamage` (gateway DD-018/DD-030: breaches with `MadeAt` + `Blast`,
windows with `HitAt`, `Collapsed` + `CollapsedAt`; 0 = from a save). Proving ground: `bt-range` + `scenarios/demos/buildings-and-doors/bd-destruction`
(passage, hole, collapse), then `demo-city`, then Stechovice (HROT's Stechovice destruction test, terrain lane).

**INVENTORY** (`scripts/cbm.sh search_graph` `.*Building.*` / `.*Breach.*` / `.*Rubble.*` Class, + grep `tools/unreal`, `scripts/`): the client has
**no** building-damage reader; `scripts/terrain_look.py` `write_buildings` / `build_house` (the ONE house builder: template walls by storey, openings
as glass + frame OVERLAYS on an uncut wall, merged 500 m tiles); `UHrotTerrainLibrary::BuildMesh` (editor: a tile `.bin` → a static mesh, UV0
planar); `AHrotExplosionFx` (blasts, scorch); GeometryScripting is enabled in the project. HROT: `BuildingPanelDump` (exists), `RubbleMound`
(HROT's own rubble: 55 % footprint heap + blocks — the look is ours, R-146).

| decision | lean | rejected (one line each) |
|---|---|---|
| D-1 the proven solution | ⭐ **static merged houses, a destructible proxy on first damage** (the swap games use for large static cities) | Chaos fracture of every house — precomputed collections for 4,099 houses, memory and build time, and HROT decides the damage anyway |
| D-2 one house builder | ⭐ `terrain_look.py` stays the ONLY builder; it builds template houses **from the panels file** (HROT's numbering) with **openings CUT** through the wall (reveals at the cut) and a floor slab per storey | a C++ port of the builder for the runtime — a second copy that drifts |
| D-3 identity in the mesh | ⭐ **UV channel 1 per vertex**: x = the building's index in its tile (+1; 0 = not a house), y = `panel*256 + opening + 1` on glass, frame and door (0 = wall / roof / floor). Vertex data survives the mesh build; a sidecar `<name>.buildings-index.json` maps key → tile + index (+ footprint, for rubble) | triangle ranges (the static-mesh build reorders triangles) · a material mask texture (every look material would need our own master) |
| D-4 taking a house out | ⭐ on its FIRST `BuildingDamage`: the tile's static mesh is swapped for a dynamic mesh of the same tile **minus that house** (Geometry Script, from the tile mesh with CPU access, delete triangles by UV1.x); the house becomes its own dynamic mesh | rebuilding tiles offline per house (4,099 actors) — unmeasured draw cost; kept as the fallback if D-4's swap measures slow |
| D-5 a hole | ⭐ Geometry Script **boolean subtract** of a box: the breach's panel (a → b), `From`..`To` along it, `Bottom`..`Top`, depth = thickness + 0.2 m; a broken-brick rim decal | our own rectangle cutting — the boolean is proven and exact |
| D-6 a window | ⭐ `Hits` 3: delete its glass triangles (UV1.y); 1–2: a crack decal on the pane | — |
| D-7 a collapse | ⭐ the house's dynamic mesh replaced by a rubble heap built from its footprint (HROT's rule: top 55 % of the footprint, blocks on it); a solid (untemplated) house collapses the same way, found by label | — |
| D-7a the collapse's look *(as built `2026-12-15`)* | ⭐ the heap's outline ragged (noise on the footprint distance), no flat skirt; an `M_HrotRubbleDust` decal fading ~5 m into the terrain in the walls' colour; ⭐ **a dust SURGE hides the swap** (the user: *"a temporary dust cloud … in the color of the debris and the size of the area affected"* · *"most of the dust goes from the bottom level to the sides and up … only then the dust settles back"*): `HrotDust::Surge` — puffs released at the BASE over ~2 s, mostly along the walls, thrown outward 4–9 m and up (drag), then SETTLING to rest 1.2 m above the ground; the higher a puff went the sooner it thins (the top clears first, the ground layer lingers ~55 s); the walls' dust colour (`AddPuffTinted`: colour, velocity, drag, settle floor, delay). For a blast (with its explosion) and a ram alike. ⭐ **The same surge at a HOLE** (the user: *"such dust but smaller (sized a bit larger than the hole dimension) … when we ram/hit the building and the hole appears"*): from the hole's area, mostly out on the far side of the blow, reaching ~1.5× the hole, settling to the wall's foot, ~15–20 s. ✅ `sc-garage-shelled` (shed: dust out and up at +3 s, settled, the heap showing at +31 s); `bd-destruction` (the charge's 2.4 m breach: dust out of the hole and down to the wall's foot, gone by ~+20 s) | grey puffs only (the old 4 puffs for a ram) |
| D-8 live vs at join | ⭐ the gateway's rule: a stamp of 0 or older than what we hold ⇒ draw only; a new / changed stamp ⇒ dust, debris thrown away from `Blast`, glass shards | — |

```mermaid
classDiagram
  class terrain_look_py { <<exists: write_buildings, build_house>> CHANGED: houses from panels.json, openings cut, floors, UV1 ids, buildings-index.json }
  class hrot_building_panels { <<exists, HROT CE-11052>> panels.json }
  class UHrotTerrainLibrary { <<exists, editor>> BuildMesh(bin...) CHANGED: UV1 from the bin's id trailer, CPU access }
  class UHrotDpsWorld { <<exists>> Sub(DPS_BuildingDamage) NEW · Tick }
  class UHrotBuildingDamage { <<NEW, HrotDps>> OnBuildingDamage(sample) Tick() Houses: key to FHouse }
  class FHouseIndex { <<NEW, HrotTerrain>> Load(buildings-index.json) Find(key): tile, index, footprint }
  class UHrotHouseProxy { <<NEW, HrotTerrain>> TakeOut(tileActor, index) Cut(breach) BreakGlass(panel, opening) Collapse() }
  class AHrotExplosionFx { <<exists>> dust, debris, scorch }
  hrot_building_panels ..> terrain_look_py : offline, once per terrain
  terrain_look_py ..> UHrotTerrainLibrary : tile bin + ids
  UHrotDpsWorld --> UHrotBuildingDamage : owns, forwards samples, ticks
  UHrotBuildingDamage --> FHouseIndex
  UHrotBuildingDamage --> UHrotHouseProxy : one per damaged house
  UHrotBuildingDamage --> AHrotExplosionFx : live changes only
```

```mermaid
sequenceDiagram
  participant G as gateway (DPS_BuildingDamage)
  participant D as UHrotBuildingDamage
  participant I as FHouseIndex
  participant P as UHrotHouseProxy
  participant T as tile (static mesh)
  G->>D: sample key <terrain>/<label> (first time)
  D->>I: Find(key)
  I-->>D: tile actor, index, footprint
  D->>P: TakeOut(tile, index)
  P->>T: hidden; a dynamic copy without the house's triangles (UV1.x) replaces it
  P->>P: the house alone as a dynamic mesh
  loop each breach / window not yet applied
    D->>P: Cut(panel, From, To, Bottom, Top) / BreakGlass(panel, opening)
  end
  G->>D: Collapsed
  D->>P: Collapse() - rubble from the footprint
  D->>D: stamp new? then dust / debris / shards (away from Blast), else nothing
```

```mermaid
graph TD
  subgraph offline["offline, once per terrain"]
    HP[hrot-building-panels] --> TU[terrain-to-unreal.py --look / terrain_look.py]
    TU --> LK[hrot_look.py in the editor: BuildMesh per tile]
  end
  subgraph runtime["the game, every frame"]
    W[UHrotDpsWorld.Tick] --> BD[UHrotBuildingDamage.Tick: applies queued samples]
    S[DDS reader DPS_BuildingDamage] --> W
    BD --> HX[UHrotHouseProxy]
  end
  LK -.->|tile meshes with UV1 ids, buildings-index.json| BD
```

*What the pictures show that prose hid:* the only per-frame caller is `UHrotDpsWorld.Tick` (the reader is already there for every topic — one more
`Sub`); the house geometry has ONE builder, offline, and the runtime never builds a house — it only takes one out of a tile, cuts it and swaps it
for rubble. ⚠ Unmeasured, to measure on bt-range first: the cost of the tile swap (D-4) and of a boolean on a house (D-5).

**Steps:** ① the converter: houses from panels, openings cut, floors, UV1 ids, the index (bt-range, flat copy) · ② `BuildMesh` UV1 + CPU access ·
③ the client reader + take-out + holes + glass · ④ collapse + rubble · ⑤ live effects · ⑥ demo-city · ⑦ Stechovice.

### ⛔ U-20 as built `2026-12-13` — the ids were overwritten; free-standing walls added

📌 A user shot houses and walls in `cqb-village-green` live (`pc-defend-house-green`): HROT made breaches (the client logged H1 10, OBJ 7, H3 4,
H4 2) and Unreal drew none. Measured: the tile ASSET held house ids 0 and 1 only (3582 / 704 triangles) where the export holds 1–9 — Unreal's
build **generated lightmap UVs into UV channel 1**, over the ids (a lightmap coordinate rounds to 0 or 1). Since `BuildMesh` commits the full
build (`2026-11-26`), only "house 1" could ever be taken out, and with the wrong triangles. ⭐ Fixed: `BuildMesh` turns lightmap generation off
for an id tile (`bGenerateLightmapUVs = false`, lightmap index 0); existing tiles are re-imported in place by
`scripts/unreal/hrot_rebuild_building_tiles.py` (`HROT_REBUILD_TERRAINS`); a house with no triangles now SAYS so, with the ids the tile holds.
⭐ Free-standing wall lines (HROT keys `<terrain>/wall:<label>`) are in the damage index (`"wallTile": true`, cut in `SM_<terrain>_walls_<x>_<y>`);
a hedge or an earth berm is planted, not built — it gets no hole. 🔒 User: *"the small walls and fences when a tank or animal breaches them they should not have the top thin line shown"* — on a wall line a breach whose top is within max(0.5 m, 35 % of the wall's height) of the wall's top is cut THROUGH it (a strip cannot hang unsupported); a house wall keeps its lintel. Proven by `hrot_destruct_check.py` on `cqb-village-green`: H1, OBJ, H3, the low
wall and the compound's south wall each cut.

⭐ **Re-export `2026-12-13`** (user: *"please reexport the terrains"*): `hrot-building-panels` + `terrain-to-unreal.py --look --panels` for bt-range
(wall lines 9, buildings indexed 4 → 13; HROT now has it flat, so exported from a flat copy with `--crs local`, its old frame), basic-desert (1 wall
line) and Stechovice (22 wall lines in 14 new wall tiles, 4822 → 4844 buildings — exported from HROT-live's newer terrain; this checkout lacks it);
then `hrot_rebuild_building_tiles.py`, which now also ADDS a tile with no asset yet (the terrain's own materials, a `Walls_x_y` actor in
`/Game/Maps/<terrain>_look`, the level saved): **93 tiles rebuilt, 15 of them new**, both levels saved; no old index key lost. demo-city-green (no
free-standing walls) and city-battle (hedges only) were not re-exported.

## ⭐ U-21 Reshaped ground and dug soil in Unreal *(unreal-ig, `2026-12-13`; build-state: BUILT)*

🔒 User: *"craters and trench digging? HROT changes the ground profile; could we publish this so Unreal can show it too? … for trenches the ground
stays green but it should become soil-colored (brown or something) where dug"*; `2026-12-13`: *"order is ok"* (ground first). Wire: gateway
[DD-036](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-036-Dps-Scenario-Terrain-Parts.md) `HeightPatch` (the scenario's
reshaped ground: absolute heights + `Soil` 0–255 on the terrain's grid, ≤ 64 × 64 per tile) and the older `GroundDamage` (craters per 64 m cell);
the request: [NOTE_UiIntegration_To_UnrealIg_Scenario_Terrain_And_Dug_Soil](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Scenario_Terrain_And_Dug_Soil.md).
HROT's rules copied, not re-derived: the crater profile `Crater.TryOffset` and soil `GroundSoil.At`
(`FDP/Toolkits/Fdp.Toolkits/Terrain/GroundDamage.cs`, `GroundSoil.cs`): bowl parabola −Depth → +Rim at `Radius`, rim falls linearly to 0 at
1.4 × `Radius`; soil 255 in the bowl, linear to 0 across the rim.

```mermaid
classDiagram
    class UHrotDpsWorld {
        existing: subscribes DPS topics, owns the station
        OnHeightPatch(sample)
        OnGroundDamage(sample)
        Clear() on a new WorldEpoch
    }
    class UHrotGroundChange {
        NEW
        Patches: map PatchId to heights+soil
        Craters: map cell key to crater list
        Delta[] Soil[]: one value per landscape vertex
        Tick(): rebuild dirty rects, upload
        ChangeCmAt(Unreal xy) float
    }
    class ALandscapeProxy {
        engine
        GetHeightAtLocation()
        SetLandscapeMaterialTextureParameterValue()
    }
    class M_HrotGround {
        hrot_look.py
        WPO z += R x 100
        colour, grass lerp by G to soil
    }
    class UHrotBuildingDamage {
        existing U-20: same queue then Tick shape
    }
    UHrotDpsWorld *-- UHrotGroundChange
    UHrotDpsWorld *-- UHrotBuildingDamage
    UHrotGroundChange --> ALandscapeProxy : base height, texture params
    ALandscapeProxy --> M_HrotGround : renders with
```
*What the picture shows that prose hid: the ground is NOT re-meshed — the existing Landscape is moved in its material, so one texture is the only
new GPU state, and the owner is the DPS world beside U-20's damage (the same queue → Tick shape).*

```mermaid
sequenceDiagram
    participant GW as gateway (DDS)
    participant W as UHrotDpsWorld
    participant G as UHrotGroundChange
    participant L as Landscape + M_HrotGround
    GW->>W: HeightPatch / GroundDamage (or disposed key)
    W->>G: Queue(patch / cell craters / removal)
    Note over W,G: a new WorldEpoch: G.Reset() (forget all, texture back to zero)
    W->>G: Tick (each frame)
    G->>G: dirty rect: delta = patch height (else base) - landscape height, + crater offsets; soil = max
    G->>L: first change: create the R16G16F texture, set HrotGroundChange + origin/extent params
    G->>L: UpdateTextureRegions(dirty rect)
    L-->>L: vertex: z += delta; pixel: lerp to soil by soil; grass x (1 - soil)
```

| decision | why (measured / read) |
|---|---|
| ⭐ the Landscape's **material moves its vertices** (World Position Offset) from one runtime texture: R = height change (m), G = soil (0–1), one texel per landscape vertex | ⛔ a Landscape's heightmap cannot be edited outside the editor; ⛔ a runtime hole is a per-component painted visibility layer. People and vehicles are placed at HROT's Z (no ground trace — `HrotDpsWorld.cpp`, the traces are gizmo drape `HrotDpsGizmos.cpp:185`, obstacle corners `HrotDpsWorld.cpp:2563`, the camera's height) ⇒ drawing the ground lower is enough; those three traces add `ChangeCmAt` |
| the resolution is HROT's own: the landscape vertex = the terrain's grid post (`terrain-to-unreal.py`, `scaleCm = cell × 100`) | HROT's patch is on the same grid; a crater is sampled at the posts as HROT's bake does (`CraterTable.Bake`) |
| a crater's offset is ADDED on top of a patch | a crater made in play is never in a patch (note); ⚠ a crater SAVED in the scenario may already be in a patch's heights (the patch is cut from `merged.Height`, which can hold baked craters) — asked of HROT |
| UE 5.8 runtime APIs: `SetLandscapeMaterialTextureParameterValue`, `GetHeightAtLocation` (`LandscapeProxy.h:1044, :1101`) | ⚠ `FlushGrassComponents` re-generates grass maps only in the editor (`:1163`) — fine for PIE filming; a packaged game keeps grass on dug soil until noted otherwise |
| ⛔ not drawn here: `TerrainPart` (the scenario's walls, water, woods, houses, removals) | a separate step |

**Acceptance (live, HROT-live + gateway `231c268`):** `tt-ground-shaping` (bt-range): the 2 m raise, the 1 m hollow and the ditch at y = 60 drawn at
HROT's heights (the three riflemen stand on the drawn ground, not floating or buried), soil-brown in the hollow and the ditch, green on the raise;
a crater where a bomb lands, a brown bowl (`ua-air-strike`, basic-desert — `morale-barrage-green` is on cqb-village, which has no Unreal map).

### U-21 as built `2026-12-13`

- **Code:** `UHrotGroundChange` (`HrotDps/Public/HrotGroundChange.h`, `Private/HrotGroundChange.cpp`), owned and ticked by `UHrotDpsWorld`
  (`Ground()`, `OnHeightPatch`, `OnGroundDamage`, reset on a new `WorldEpoch`); the gizmo drape and a deck's corner traces add `GroundChangeCmAt`.
  Materials: `hrot_look.py` `ground_change()` for new looks; ⭐ `scripts/unreal/hrot_ground_change_material.py` adds the same to the EXISTING
  `M_HrotGround*` in place (idempotent; repairs its own first version). Check: `scripts/unreal/hrot_ground_check.py` (`HROT_GROUND_JOB`).
- ⚠ **Measured, the trap:** the landscape's parameter setters act only on per-component dynamic instances, made at registration only when
  `bUseDynamicMaterialInstance` (`LandscapeBlueprintSupport.cpp:49`, `Landscape.cpp:2498`). Our looks are saved without it ⇒ the first live run
  had the RIGHT texture values and an unchanged ground. ⭐ The client switches it on and re-registers the components (16 instances on bt-range).
- ⚠ **Measured:** a `VectorParameter`'s default output is RGB — masking its B, A did not compile (the default material was drawn); the extent is
  `AppendVector(B, A)` from its own pins.
- ✅ **Live, `tt-ground-shaping`:** 6 patches arrived (the ditch in 4 tiles of 64 × 5 posts, the raise and the hollow 39 × 39); drawn change +2.0 m
  (raise), −1.0 m (hollow, soil 1.0), −1.0 m (ditch, soil 1.0), 0 untouched; each rifleman's actor 0.9 m above the drawn ground (his origin) on
  the raise, in the hollow, in the ditch. Pictured: a trench with a brown floor and the man in it, the brown hollow, the raise.
- ⭐⭐ **SUPERSEDED `2026-12-15` — a crater is CUT out of the landscape and drawn as a BOWL MESH** *(the user: a crater "looks like a cover on top
  of a hole in the ground, hiding what is laying in the hole … he looks like wading in the mud")*. ⚠ Measured why: the green maps' vertices are
  4 m apart (solid-yard 5 m, basic-desert 10 m) and HROT's craters are 1.2–3 m across (`craters.json`) ⇒ the vertices could not draw the bowl,
  the decal painted it on the uncut ground, and HROT stood the soldier at the real bottom. ⭐ Now:
  - **the cut:** `MF_HrotGroundCut` (`hrot_shotfx_assets.py ground_cut()`) on every ground material's opacity mask (masked blend;
    `hrot_ground_cut.py` patches the existing `M_HrotGround_*` in place, `hrot_look.py ground_change()` wires new ones). It reads the crater
    FIELD texture (`HrotCraterField`, `PF_FloatRGBA`, 2 slots per landscape vertex: centre offset + radius, `RecomputeField`) and discards the
    landscape's pixels inside HROT's crater RADIUS — exact at any vertex spacing. ✅ Measured first on the empty yard (a red cube under the ground
    showed through a 3 m disc).
  - **the bowl:** one dynamic mesh per crater (`BowlCell`), HROT's profile (`Want`, deepest crater wins where they overlap) out to the outer rim
    (1.4 R), a skirt 3 cm under the ground beyond; `M_HrotCraterSoil` — dug soil, darker toward the centre, its soil thinning out raggedly in the
    outer 4.5 % of the rim (a band further in stood as a 5–10 cm lip and cast a shadow, measured). The landscape's own height texture no
    longer carries craters (`Want(…, bCraters=false)`); the soil channel still does (no grass in or round a crater).
  - ✅ **`sc-garage-shelled` (solid-yard, 5 m vertices):** 4 bowls, HROT's 155 mm crater radius 1.50 m, depth 0.66 m, rim 0.15 m; pictured from
    above — an open hole, its rim meeting the grass. ⏳ Not yet seen: a soldier standing in one; a crater on a slope (Stechovice).
  - ⛔ the crater decal below is no longer spawned (`M_HrotCrater` stays built, unused).
- ⛔ *(history)* **Craters need a DECAL as well — measured on `ua-air-strike` (basic-desert):** that landscape's vertices are 10 m apart, so the Mk-82's
  crater (a few m across) moved ONE vertex: −1.5 m at the impact (HROT sank the technical by the same 1.53 m) and nothing to see. ⭐ Each crater
  also gets a permanent deferred decal `/Game/Hrot/Fx/M_HrotCrater` (`hrot_shotfx_assets.py crater()`): dug soil darker to the centre, a ragged
  edge, lit by a normal from HROT's own profile (`DepthRatio`, `RimRatio` per decal); one per crater, held per cell, rebuilt when the cell
  changes. ⚠ A decal paints everything in its box: vehicles no longer receive decals (`AHrotVehicle`, `bReceivesDecals = false` — the blast
  soot no longer stains them either), and the crater fades above the ground + rim + 30 cm (`TopZ`), so a man in it gets muddy boots at most.
  ⇒ bullet holes on vehicles (next) are small hole meshes on the body, not decals.
- ⚠ `tt-ground-shaping` has no landscape grass (bt-range), so the grass rule (`HrotGcGrass`, weight × (1 − soil)) is wired in the four looks that
  have grass but not yet seen live.

## ⭐ U-22 Worn parked cars, wrecks and the bulldozer *(unreal-ig, `2026-12-13`; build-state: BUILT)*

> 🔒 **User, `2026-12-13`:** *"parked cars that are now the "obstacles" … they are nice and shiny. in this rural terrain i would like to have them
> ugly and worn"* · *"added wrecks which are good as replacements for the "parked car obstacle""* · *"how could we have a bulldozer"* · (the JCB)
> *"JCP dozer model from cgtrader … clarkair comes form Fab … i guess it can be used"*

| HROT | before | now | where |
|---|---|---|---|
| parked car, obstacle `8806` | a City traffic car, as made (shiny) | the same kit, **worn 0.6..1 by id**: the City paint's own weathering pushed (dust, matte, clearcoat off, edges to primer and rusty metal), the colour faded toward dust | `AHrotVehicle::Wear` → `SetPaint`; `UHrotDpsWorld` obstacle `8806` |
| wreck, obstacle `8819` | a black box | **a burnt junkyard chassis** (two Megascans, by id), or the **rusty cement mixer** for a short high box; one scale fitted to HROT's box length | obstacle `8819` |
| bulldozer, TKB `112` | a grey box | **the JCB backhoe loader** (the user's model), 8 m long, weathered JCB yellow | `DA_Dozer_JCB`, `KitsByType[112]`; `hrot_jcb_materials.py` |

- ⭐ **Wear needs no new material — measured:** the City car paint (`M_Veh_CarPaint`, via `MI_HrotPaint_*`) already has run-time weathering
  parameters (`Dust Amt PI`, `Min/Max Roughness`, `ClearcoatIntensity`, `Primer/Metal Threshold PI`, …; static switches Dirt / Dust / Damage on).
  ⚠ A wear with threshold 0.45 / 0.6 showed no worn edge at filming distance — pushed to 0.3 / 0.4, and the paint's own dents (`Dent Params`)
  pushed with the wear.
- ⭐ **No HROT field:** an obstacle car is an abandoned one, so it is always worn; the traffic cars stay as made. ⚠ If a scenario ever needs a clean
  parked car, that is a field on the obstacle (a condition), asked of HROT then — not now.
- ⛔ **The Fab "Clarkair Bulldozer" is not usable** — measured in the vehicle lab: a photoscan of a derelict WWII airborne dozer (olive, white
  star) lying on its side, half in the ground, 967k triangles.
- ⭐ **The JCB:** OBJ, Y-up, 56 groups ⇒ 56 static meshes in `/Game/Hrot/Vehicles/JCB/` sharing one origin; the kit places all 56 with roll +90
  (⚠ measured: −90 put the machine under the floor) and yaw 180 (⚠ measured: the backhoe is at the model's +X, so without it the dozer drove
  backhoe-first), at (133.6, 0, 1.4) cm, scale 4.79 (167 units ⇒ HROT's 8 m; 3.9 m wide, 3.45 m high against HROT's 4.3 × 4.0).
  Its .mtl is all grey ⇒ each OBJ material was painted a debug colour and pictured to map it (body / tyres / buckets / exhaust); the cab has no
  glass. ⚠ A backhoe loader, not a D9 — it pushes with its front bucket, which reads right on film.
- ⚠ Wrecks are drawn only — HROT's `8819` box is what blocks; nothing of the mesh collides.

## ⭐ U-23 Bullet holes on vehicles *(unreal-ig, `2026-12-13`; build-state: BUILT)*

> 🔒 **User, `2026-12-13`:** *"bullet holes"* (the planned step 4) · *"hrot is sending bullet holes on vehicles"* — HROT CE-11113 / gateway T-099
> ([NOTE](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Bullet_Holes_On_Vehicles.md))

```mermaid
sequenceDiagram
    participant G as gateway (DPS)
    participant H as UHrotDpsHitMarks
    participant V as AHrotVehicle
    G->>H: Detonation (TargetId, Velocity) - kept per target as the latest round's direction
    G->>H: HitMarks (EntityId, ring of 24: Part, Kind, Frame, BodyX/Y/Z m)
    H->>V: frame origin: actor (Body) / Turret dropped to the ground plane (Turret) / Gun (Gun)
    H->>V: LineTraceComponent per part along the round, else toward the centre, else down
    H->>V: a Plane with M_HrotHole attached to the part it hit (turns with the turret)
```
*What the picture shows that prose hid: the hole is placed by THREE inputs from two topics, and it hangs on OUR part component, not on HROT's box.*

- ⭐ **HROT's point is on HROT's box, not our mesh** — measured: the M1's / T-72's holes are 43 cm from our surface, the technical's 11 cm ⇒ the
  point is SNAPPED by a ray through it to the nearest surface of our parts (within 1.5 m; else not drawn, and logged).
- ⭐ **A mesh, not a decal:** vehicles receive no decals (U-21: a crater painted soil on them) ⇒ a small Plane with `M_HrotHole`
  (`hrot_shotfx_assets.py hole()`): a ragged black centre in a chipped ring, world-space noise so no two match; a window hit is a crazed star,
  a penetration a scorched crater, a burn soot only. ⚠ The first try (two flat discs) read as "googly eyes" — replaced.
- ⭐ **Checked by picture:** `hrot_ground_check.py` act `{"holes": true, "dist": m}` puts the camera in front of every drawn hole
  (`UHrotDpsHitMarks.HolePoses`).
- ⛔ **HROT's bulldozer (TKB 112) gets no marks** — measured on `bulldozer-armour`: rifle hits and the RPG kill, zero `HitMarks`. Its DIS type
  (1.1.225.9.1, an engineer vehicle) matches no profile in `bodies.json` ⇒ no body kit ⇒ no parts ⇒ no marks. Reported to HROT, not worked round.
- ⏳ Not yet seen: a turret mark turning with the turret, a moving car, marks after a client restart / replay jump.

## ⭐ U-24 Furniture along the inside walls — Unreal only *(unreal-ig, `2026-12-14`; build-state: BUILT)*

> 🔒 **User:** *"can you put there some furniture? arounf the walls, just in unreal"*

```mermaid
graph TD
  IX["export: buildings-index.json<br/>(HROT panels: walls, doors, windows per storey)"] --> TF[scripts/terrain_furniture.py]
  BG["export: buildings.geojson<br/>(template, origin, rotation)"] --> TF
  TPL["*.building.json templates<br/>(stairs, upper-floor stairwell rings)"] --> TF
  CAT[scripts/terrain_furniture.json<br/>Fab meshes: bounds, front axis, size, house kinds] --> TF
  TF --> BIN["furniture.json + furniture.&lt;kind&gt;.bin"]
  T2U["terrain-to-unreal.py --look"] -->|calls after the buildings| TF
  BIN --> ADD["hrot_add_furniture.furniture_into<br/>(Furniture_&lt;kind&gt; HISM, no collision)"]
  LOOK["hrot_look.py step_furniture (full build)"] --> ADD
  EXIST["hrot_add_furniture.py (existing level)"] --> ADD
```
*Caption: what the picture shows that prose hides — HROT is not on it. The furniture is derived from data the export already has and never reaches the simulation (no collision, no line of sight, no `HitMarks`): a picture, like the grass.*

- **Placement rules:** backs to a wall on its inner side, on every storey with a ceiling (not the roof); clear of a door's walkway (1.2 m, both sides), a stair (0.8 m past both ends) and a stairwell; a piece taller than a sill stays out from under the window; no overlap with walls or other pieces; about half of each wall left free. The mix follows the house kind (house / office / shop / store). Deterministic per house (seeded by its key).
- **demo-city-green:** 164 houses, 375 storeys, ~3 800 pieces.
- ⚠ **The Fab glTF imports share `/InterchangeAssets/gltf/M_Default`, which is NOT flagged for instanced meshes** ⇒ in the game every piece drew the grey fallback checker. Their material instances now parent `/Game/Hrot/Furniture/M_FurnitureGltf` (a copy with the flag); the engine's own material is left unchanged. ⛔ A new Fab furniture mesh needs the same reparent.
- Dropped from the catalogue: the low-poly kitchen (a whole miniature kitchen in a display box), the L-shaped kitchen corner, the toilet (its front could not be read from the renders).

## ⭐ U-25 Rifle tracers — HROT's tracer rounds as streaks *(unreal-ig, `2026-12-14`; build-state: BUILT)*

> 🔒 **User:** *"HROT renders nice yellow tracer effect for soldiers every few shots which tremendously helps the observer to understand where the soldiers are shooting, could you pls use something similar?"*

```mermaid
sequenceDiagram
  participant H as HROT (tracer munition, e.g. 6004 5.56 mm T)
  participant G as gateway
  participant W as UHrotDpsWorld
  participant R as UHrotShotRenderer
  H->>G: the round entity (Round + EntityState) and its type's MunitionLook (Tracer = true)
  G->>W: DPS_MunitionLook (RoundLooks[type].bTracer) / DPS_Round (Muzzle) / EntityState (track)
  loop every frame while the round flies
    W->>W: Place(round): its ball hidden; DrawTracerRound
    W->>R: AddDash(tail, head) - the last 0.03 s of flight, at most 25 m, never behind its muzzle
  end
```
*Caption: what prose hides — the streak is NOT a per-shot effect. It rides HROT's own tracer round, so "every few shots" is HROT's ammunition mix, and the streak goes exactly where HROT's round flies (and stops where it hits).*

- **The rule is HROT's** `Hrot.Look/Effects/RoundLook.TracerOf`, ported: length = min(speed × 0.03 s, 25 m, distance from the muzzle); none when the round lies or is still. Velocity = the EntityState track's `V + A·dt`.
- **Drawn with the machine-gun streams' dash** (`AddDash`: the glowing card, at least `TracerMinAngle` wide), so rifle and MG tracers look alike. ⚠ The colour is the renderer's tracer colour, not `MunitionLook.TracerColourRgba` (HROT's 5.56 T is `#FF6A30`) — not carried yet.
- Machine guns and autocannons keep their stream of dashes from the shot (HROT's `FireStreams`, U-18f).

## ⭐ U-26 Bullet holes on buildings — HROT's impact marks *(unreal-ig, `2026-12-14`; build-state: BUILT)*

⚠ live `2026-12-22` (user, Štěchovice: "when firing with HEAT MP into a building i get a huge dark decal instead of a hole"): a big mark (> 0.5 m) was a SOLID dark sheet of HROT's size × 1.4 in front of the wall, covering the breach HROT cut. ⭐ now a RING (`HoleFrac` 0.45: its middle open, the hole behind shows) of at most 2.5 m.

> 🔒 **User:** *"What about bullet holes on the buildings? Hrot supports them, unreal shows just small dust cloud"*

```mermaid
sequenceDiagram
  participant H as HROT EffectRules.ForImpact (CE-1129)
  participant G as gateway (PivotEnum: Decal -> GroundMark)
  participant W as UHrotDpsWorld
  H->>G: per surface a round struck: its puff (Explosion) + its mark (Decal: 6 cm, 60 s, turned onto the face)
  G->>W: DPS_Effect Kind=Explosion -> the dust puff (already drawn)
  G->>W: DPS_Effect Kind=GroundMark, Surface=Building, Rotation(+Z = the face's normal), Size, LifetimeSeconds
  W->>W: AddWallMark: snap to our wall (trace along the normal, 25 cm), a Plane with M_HrotHole (chipped plaster, dark hole)
  loop every frame
    W->>W: TickWallMarks: gone at Born + Lifetime, or on a jump back before its birth; at most WallMarkCap (HROT's DecalCap 256)
  end
```
*Caption: what prose hides — the mark was already on the wire. HROT's impact mark is a separate Effect (its "Decal") beside the puff; the client drew the puff and dropped the mark as "not drawn: ground mark".*

- **Building surface only.** On the ground HROT's mark is left to the ground's craters (U-21); on a vehicle HROT sends `HitMarks` (U-23).
- **Look:** M_HrotHole (U-23's vehicle hole) recoloured — plaster ring (0.55, 0.53, 0.5), hole 34 % of the radius, not metallic; size HROT's × `WallMarkScale` 1.4 (a 6 cm mark → ~8 cm). A mark over 0.5 m (a grenade's 1.8 m) is a soot scorch with no hole.
- **Lifetime is HROT's** (`Effect.LifetimeSeconds`, 60 s for a bullet), so a wall heals as HROT's does — ⚠ HROT's choice, not ours.

## ⭐ U-27 Felled trees — a stump and the tree lying where it fell *(unreal-ig, `2026-12-15`; build-state: BUILT)*

> 🔒 **User:** *"trees crossed over by tank disappear in hrot but they keep staying in unreal"* · *"or we should keep showing at least the stump"* ·
> `2026-12-15`: *"do we have enough info from HROT now to make them falling and to render that laying on the ground after the fall … if not the 3d?"*

Wire: gateway [DD-042](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-042-Dps-Felled-Trees.md) `FelledTrees` (T-098, R-174), fed by HROT's
`TreeDamage.FelledAt` / `FallYaw` per trunk ([CE-11110](../../blueprints/Blueprint_Issues_Tracker.md), backend; `DESIGN_Vehicle_Breaching.md` §7.11).

```mermaid
sequenceDiagram
  participant H as HROT TreeDamage (per 64 m cell, trunk keys in cm + FelledAt + FallYaw)
  participant G as gateway FelledTreesGather
  participant W as UHrotDpsWorld.OnFelledTrees
  participant T as UHrotFelledTrees
  H->>G: dtTreeDamage (Falls appended)
  G->>W: DPS_FelledTrees {Cell, Trees[X, Y, FelledAt, FallYaw, HasFall]} (the WHOLE list; disposed = none any more)
  W->>T: QueueCell (a copy)
  T->>T: Tick: index our Trees_* / LoneTrees_* instances once (4 m grid); a key matches the instance within 0.25 m, else logged + counted
  T->>T: new key: hide the instance (shrunk under ground), a stump, the tree's own mesh laid from the stump along FallYaw
  T->>T: fresh (HasFall, within 4 s): 84 deg x (t / 1.6 s)^2, then dust along the crown; old / late join / no fall: laid at once (no fall = a yaw hashed from the key)
  T->>T: a key gone from its cell, a disposed cell, a new epoch: the instance back, stump and lying tree removed
```
*Caption: what prose hides — the client keys nothing of its own: HROT's centimetre trunk key finds the tree because both sides place it from the same terrain
feature (`terrain-to-unreal.py` writes `lonetrees.bin` from the `tree` Points); the forest scatter (`trees.bin`) is never a trunk and never matches.*

| decision | why |
|---|---|
| the tree's OWN mesh, rotated about the stump (not a decal on the ground) | the user asked for 3-D if possible; one static-mesh component per felled tree costs what a decal would |
| lean 84°, not 90°, pivot on the stump top | the crown rests on its branches; flat, half the crown sinks into the ground |
| `UpdateInstanceTransform` to hide (shrunk 50 m under), never `RemoveInstance` | removal re-numbers the instances; the held indices must stay valid for "stand again" |
| one class, `UHrotFelledTrees`, beside `UHrotGroundChange` | the same cell-list shape as craters (`GroundDamage`): queue on the DDS thread, apply on Tick, reset on an epoch |
| the stump stands on the DRAWN ground (`GroundChangeCmAt`, rechecked each second) | a shell fells the tree it craters: on the old ground level the stump and the trunk hung in the air above the bowl (first live run) |

✅ **Live `2026-12-15`** (HROT `unreal-ig` `d69ac0d257` + gateway `07e43aa`, demo-city-green, a scratch scenario: an M109 shells three lone trees in a park): 2579 tree
instances indexed; HROT felled ONE trunk (334.67, 34.01) — the other craters landed 3.8–6.4 m from any trunk, beyond the 155 mm's 2.25 m felling radius (`trees.json`:
1.2 × ∛6.6 kg), so HROT was right; matched **0.00 m** off, laid at Unreal yaw 45° = away from the burst at (334.4, 34.3). The fall on cue (`hrot_ground_check.py` act
`"fell"`, the same path a sample takes): standing → ~45° at 0.3 s → down with dust at 0.6 s, westward as given; the cratered tree's stump down in the bowl.
⏳ not seen: a tank or dozer felling (player hulls only, B-D1), a seek back standing a tree up, a saved scenario's `HasFall` false.

## ⭐ U-28 Foxholes on `city-battle`, and HROT's small drones drawn as drones *(unreal-ig, `2026-12-17`; build-state: BUILT)*

Asked by [NOTE_UiIntegration_To_UnrealIg_Foxholes_And_City_Battle](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Foxholes_And_City_Battle.md)
(the modern-front programme, CE-13000): import `city-battle`, run `front-foxhole-vs-rifle` / `front-foxhole-vs-fpv`, report each terrain's landscape spacing.
Nothing new on the wire — a foxhole is a scenario ground shape and arrives as U-21's `HeightPatch`.

```mermaid
graph TD
  SC["scenario TerrainFeature Kind 13, Template foxhole (620, 60)"] -->|HROT bakes the cut| HP["HeightPatch 7 x 7 posts of 1 m + Soil (gateway DD-036)"]
  HP --> GC["UHrotGroundChange (U-21): R = height change, G = soil, one texel per landscape vertex"]
  GC --> L["city_battle_look Landscape, 1 m vertices: the material lowers them (WPO)"]
  D["DIS 1.2.x.50.200-202 (FPV / recon / bomber drone)"] -->|"KitFor: no kit (was the Air default F-16)"| Q["quadcopter from engine shapes, HrotDpsDrone::SpanM 0.35 / 0.5 / 1.2 m"]
```
*Caption: what the picture shows that prose hid — the foxhole is drawn by the SAME vertex path as U-21's ditch, so its fidelity is the landscape's
vertex spacing; a terrain whose vertices are coarser than the hole needs U-21's crater path (cut + own mesh) instead, see the table.*

**The import** (`scripts/terrain-to-unreal.py --look --panels` from HROT-live's `assets/terrain/city-battle`, `hrot-building-panels`, `hrot-roadscene`,
`scripts/unreal/look.py`): `/Game/Maps/city_battle_look` — a 1525 × 1525 landscape at **1 m** (HROT's grid), 474 buildings and 194 wall lines (7656 panels),
HROT's road scene (21 tiles), the river, lone trees, meadow grass. (The older `/Game/Maps/city_battle` was the 2026-11-17 Landscape Combinator
measurement, bare ground.)

✅ **Live `2026-12-17`** (HROT `unreal-ig` `f9f0e18916` Release + gateway `07e43aa`; `hrot_ground_check.py`, probes and `atEntity` views):
- **the hole is real:** one patch arrives (7 × 7 posts of 1 m at (617, 57), soil 49 texels); drawn change at the centre −1.0 m, 1 m along the hole −1.0,
  1 m across −0.93, 2 m out −0.26, 4 m out 0; soil 1.0 on the floor. The walls slope over ~1 m — HROT's own heights on its 1 m grid (a 2 × 1.5 m
  hole is 2–3 posts), not a client approximation.
- **nobody floats:** the man in the foxhole at Z 1.9 = the drawn floor 1.0 + his 0.9 m origin; the men in the open 2.9 = 2.0 + 0.9. Pictured: standing
  in the hole with the floor brown, later prone in it (rifle run), and from Red's position the hole with nobody showing above the rim.
- ⚠ a cosmetic: the hole wall's shadow on the floor is near-black at a low sun (no sky light reaches it) — left as is.
- **the drone run:** both Blue men leave their spots and are killed (the man in the foxhole 26 m away — HROT's open CE-13009, the row this
  scenario holds red); both stand on the drawn ground (2.0 m).

**U-28a — the drones were jets.** HROT's FPV drone (TKB 403, DIS Air 50.200) fell to `KitsByDomain["Air"]` — a full-size F-16 diving on a
rifleman (and, wrecked, a burning F-16 over him; the ground trace under the men hit its wing 4–5 m up). ⭐ `HrotDpsDrone::SpanM` (`HrotDps/Public/HrotDpsDrone.h`,
keyed on `HrotDisCodes`): kind Platform, domain Air, category Unmanned, sub 200 / 201 / 202 ⇒ 0.35 / 0.5 / 1.2 m; `KitFor` returns no kit for it
(a job's own kit by type or DIS still wins), and the box branch builds a quadcopter (hub, two crossed arms, four rotor discs, dark grey, no
collision) on an unscaled empty root (a rotated part under a stretched parent shears). A weapon system (land category 50) is no longer confused
with an air drone. Rail `Hrot.Dps.LiveFix.Drone`. ✅ live: the quadcopter with its label card at 62 m on the dive.
⚠ **HROT's data, reported, not masked:** the drone that detonated stays as a body 1.3 m above the ground with a fire spot of r 1.8 m for 900 s
(`BurnSystem` ignites any platform whose TKB type has burn seconds at the death crossing) — a 3.6 m fire burning 15 min where an FPV drone blew up.

| terrain | landscape vertices | a 2 × 1.5 m foxhole |
|---|---|---|
| city-battle, Stechovice (HROT's 1 m grid); bt-range, farm, test-town (flat in HROT, exported at 1 m) | 1 m | drawn as HROT has it (measured above on city-battle) |
| demo-city (flat in HROT) | 2 m | a dip ~1 vertex wide — shallow, the wrong shape |
| demo-city-green, cqb-village-green (flat in HROT) · solid-yard (flat) | 4 m · 5 m | mostly lost between vertices |
| basic-desert (HROT's 10 m grid) | 10 m | lost |

*Measured `2026-12-17`: each `/Game/Maps/<terrain>_look` Landscape's scale (an editor pass over the ten levels).*

⭐ **Coarse terrains — the lean:** a `HeightPatch` that LOWERS the ground goes U-21's crater way: cut the landscape out where the patch is below it
(the field texture the crater cut already reads, so the edge is exact at any spacing) and draw the patch's own surface as a mesh at HROT's post
spacing, soil-coloured by its `Soil`. ⏳ not built — no modern-front scenario is on a coarse terrain yet. ⚠ HROT's own patch on a 10 m terrain is
itself on a 10 m grid (DD-036: "on the terrain's grid"), so there HROT's foxhole is as coarse as ours — asked of HROT in the NOTE.
⭐ **Decided `2026-12-17` (user: *"the fine grid is meant for where the usual high resolution terrain is, not the autogenerated surrounding hilly band"*):**
every terrain becomes TWO landscapes — the terrain's own bounds at **1 m**, the surrounding band coarse. ⛔ Not built from our own maths: HROT holds the
base ground's `kind: "ground"` shapes (`TerrainWorldParser.cs:325`, applied in the merge) and the hilly band (`TerrainWorld.Beyond`, `DESIGN_Map_3D_Mode.md`
§6ad-2, read by `GroundHeightAt`) ⇒ asked HROT for one export tool `hrot-ground-heights` (core ≤ 1 m by `TerrainHeightGrid.Sample` of the merged base ground,
band by `GroundHeightAt`, a collar seam): [NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export](../../blueprints/batches/NOTE_UnrealIg_To_UiIntegration_Ground_Heights_Export.md).
A flat terrain needs nothing from HROT for this: `TerrainWorldMerge.FlatGrid` already carves shapes on 1 m posts. ✅ HROT built it as `hrot-ig-export ground` (CE-11121) — used as U-29 below.

### ⭐ U-28b — a dug wall lit as a wall, and shade that reads as shade *(`2026-12-17`, BUILT)*

📌 User: *"what is the black spot in the foxhole? undesired"* · *"i am ok with dark shadow if it looks like a shadow, not like a pitch black hole"*.
Measured (`front-foxhole-vs-rifle`, sun 23° up in the east): the black was the east wall's REAL shadow (shadows off ⇒ gone; Lumen / DFAO off ⇒ no
change), black because ① the moved vertices kept the flat ground's normal — no wall shading, a flat patch with a stamp on it — and ② every shade was
~black (16/255 in the hole, 18–29 under a man on grass, vs 108 in sun).

| fix | where | why |
|---|---|---|
| the slope of the height change → the Normal (4 extra taps, one texel E/W/N/S, world → tangent, whiteout-blended with the ground's own) | `scripts/unreal/hrot_ground_normal.py` — ONE function, called by `hrot_look.py` (new levels) and `hrot_ground_change_material.py` (existing); `HrotGcTexelCm` set by `UHrotGroundChange` from the landscape scale | walls go light → dark with the sun |
| sky fill ×4 (`SkyClear` 1.6 → 6.4) | `HrotSky.cpp` | measured with `r.SkylightIntensityMultiplier` 1 / 2.5 / 4: at 4 the shaded floor keeps the soil's colour, the sunlit ground is unchanged under auto-exposure |
| soil drawn from `saturate(4 × Soil)` | `hrot_look.py` `ground_change` | HROT's `Soil` is the dug FRACTION (CE-11111: the skirt's height weight, by design) ⇒ a half-deep wall read as grass; freshly dug ground is bare. The value is HROT's, the look ours |

### ⭐ U-29 — every look level from `hrot-ig-export`: the terrain at 1 m + HROT's own band *(`2026-12-17`, BUILT)*

```mermaid
graph TD
  X["hrot-ig-export all (HROT, CE-11121)"] --> P[panels.json]
  X --> R[roads/]
  X --> G["ground/: core.heights (1 m) · band.heights (40 m) · ground.json (collar)"]
  G --> T["terrain-to-unreal.py --ground"]
  P --> T
  T --> C["core r16: grown to the COLLAR, ring zipped edge→collar line, beyond sunk"]
  T --> B["band r16: inside the collar sunk"]
  C --> L["hrot_look.py: two landscapes, MI_HrotGround_*_core / _band clipped at the collar (HrotClip / Side / Bias)"]
  B --> L
  L --> U["UHrotGroundChange: binds the FINEST landscape"]
```
*What the picture shows that prose hid:* the two landscapes meet on ONE line — the collar, a band lattice line — where the core's 1 m posts are
sampled from the band linearly, so both edges hold the same heights (no crack, no step); each hides the other's side by its opacity mask, and each
side's hidden part is sunk 30 m below the lowest post so no trace (men, vehicles, the ground probe) ever lands on it.
Measured on city-battle: core 1652 × 1652 at 1 m, band 253 × 253 at 40 m to 4 km (`sumo-field`); probes collar −40 m 2.006, ring −20 m 2.003,
band −100 m 2.639 — continuous; the foxhole at (620, 60) −1.0 m with soil 1.0 as before. ⚠ `ground.json` `commit` reads `unknown` from a git
worktree (`.git` is a file there) — told HROT.
⭐ **U-29 v2 — sparse terrains: `ground.json` schemaVersion 2 as PARTS** *(`2026-12-24`, on `unreal-ig`; terrain's
[NOTE_Terrain_To_UnrealIG_Ground_Json_V2](../../blueprints/batches/NOTE_Terrain_To_UnrealIG_Ground_Json_V2.md), answered in
[NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer](../../blueprints/batches/NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer.md))*: the picture above
repeats per level — each inset over the outer, the outer over the band.

| piece | as built |
|---|---|
| reader | `terrain-to-unreal.py` `ground_parts_v2`: every part drawn over another grown to its collar (`grow_to_collar`, v1's zip, shared); the posts inside every collar drawn over a part sunk |
| landscapes | one per part: the finest is `<terrain>`, every other `<terrain>-<part>`; frame.json `unreal` = the finest, `unreal.parts` = the rest, each with `keepCm` (its collar) and `holesCm` (the collars drawn over it); component size = the one that pads least |
| clip | ⭐ ONE form for every ground (`hrot_look.grounds`): each landscape keeps the inside of `HrotKeep` and the outside of `HrotHole0..7` (+5 cm). v1 is the same form (core keeps the collar; band has it as its one hole) — `HrotClip`/`HrotClipSide`/`HrotClipBias` SUPERSEDED |
| skirt | ⚠ live `2026-12-24`: Unreal's landscape LOD drops a fine edge's vertices at distance, so it leaves the coarse kinks on the collar line — over a coarse part sunk to the pit the cracks showed as a dark notched line. ⇒ `sink_collar`: the coarse part's FIRST ring inside a collar is a skirt, `SKIRT` 0.5 m under the lowest fine post within one coarse cell; the rest sinks to the pit; the hole is the collar less that ring (`hole_of`; v1: `bandHoleCm`) |
| look | the look inputs read ONE composite grid over the outer (each post from the finest part there), at the finest cell × k so a side stays ≤ 4 096 posts; `--look` REFUSES a composite coarser than 2 m |

📐 Measured on `sparse-land-mini` (a stand-in for the v2 exporter, built from the zones input set): step on each collar line 0.00 cm (village,
farm over the outer; the outer over the band); a sunk part (skirt included) never rises above the part drawn over it. v1: the core unchanged; the band changes ONLY on the skirt ring
(coast 200, vltava-reach 152, basic-desert 60 posts), each ≥ 0.5 m under the core.
⏳ Not built: ② the look over an outer above ~8 km (a 40 km outer would need a 10 m composite — trees and water in the insets would sit on the
wrong heights): per-part look inputs; ③ `UHrotGroundChange` binds the FINEST landscape — with several insets it must bind the inset under the
change; ④ the real exporter (terrain, `GroundExport` v2, B3 step 4) — then rerun the measurement on its output.
⛔ **What the U-29 rebuild LOST, found `2026-12-22`** (user, live on Štěchovice: a shot building collapsed in HROT kept standing; a HEAT hole drawn as a
wall-size dark patch; "cars crossing the river fly above the road"; "the river water surface is flat"): the levels were built from exports in a scratch
folder, and three things the look build did not make itself never came along — ① **the building index**: the client reads `<project>/Data/<terrain>/
<terrain>.buildings-index.json` (`HrotBuildingDamage::LoadIndex`), which stayed the OLD export's (Štěchovice 403 of 4844 buildings at the same tile / index;
cqb-village-green, demo-city-green 0; city-battle, demo-city, farm, test-town none) ⇒ HROT's damage was drawn on the wrong building or not at all;
② **the water sheets** and ③ **the bridges** — their tile files are made by their own scripts (`hrot_water_mesh.py`, `hrot_bridge_mesh.py`), so the level was
built without them ("no bridges-mesh.json - no bridges") ⇒ Štěchovice's river was the ground's dark tint and every car on HROT's bridge deck drove 1–2 m
above the drawn road. ⭐ Fixed: the seven indexes copied into `Data`, Štěchovice's 9 bridges and its water laid back in; ⭐ `look.py` now MAKES the water
tiles and (with `--terrain`) the bridge decks from the export it builds, and copies its building index into `Data` - a rebuild can no longer drop them.

⭐ **Bridge PIERS — look only** *(user, `2026-12-22`: "some supporting pylons … just a few not to block the river … simple thin blocks/towers rising from
ground to the top surface")*: `hrot_bridge_mesh.py` adds a blade pier (60 % of the deck's width across, 1.4 m along, the deck's concrete, slot 1) at even
stations along each deck's centre line — spans ≤ 40 m, none within 10 m of an end, only where the underside clears the ground by ≥ 2.5 m — from 1 m
under its footprint's lowest ground up to the underside; the stations are in `bridges-mesh.json` (`piers`). 📐 Štěchovice: 13 piers on 5 bridges
(most Vltavanů 6, clearances 5.9–18.9 m). ⚠ **HROT has no pier** (`DESIGN_Terrain_OSM_Bridges.md`: a deck is a walkable with nothing under it) ⇒ a pier
is no obstacle there — a man or a boat may pass through one; a real obstacle is the terrain lane's to add (the same stations, written to
`world.geojson`), and the client would then draw HROT's piers instead of its own.

⭐ **Roads ON the decks, not under them** *(user, `2026-12-22`: brown bands "under the bridge" and "across the water without being rendered as a
bridge")*: 📐 the road ribbons (`hrot-ig-export roads`) laid EVERY vertex on our ground, so a bridged lane (on its deck in HROT's net, D-7 — 211–220 m
on most Vltavanů) was drawn on the river bed (199.5 m in the 17-Dec level, the water's level then; 193–195 m on today's carved bed); and the ground's
painted road mask (`terrain-to-unreal.py` → `terrain_look.sumo_lanes`) painted the same lanes onto the banks under the deck. ⭐ Fixed: the ribbons keep
the net's own height where it stands > 0.5 m over the ground (`RoadsVerb.DeckRise`), and the mask drops those lane points (`on_deck`, `DECK_RISE`);
`hrot_add_roads.py` re-lays a level's ribbons keeping their materials and re-imports the mask (`roadsMask`).
All ten levels rebuilt this way. ⚠ basic-desert (`of-squad-meets-fire-team`): HROT's `HeightPatch` there is still on **10 m posts** (its stored
grid), so its foxholes arrive 0.06 m deep / flat — HROT's data, drawn as sent; HROT's CE-11123 (every terrain at 1 m) fixes it at the source.
Frame time there: 17.0 / 16.9 ms mean (ground / 60 m up), ~59 fps both — capped, so no loss shown, not headroom.
✅ Re-run at HROT `b8cab0738` (basic-desert stored at 1 m): patches on 1 m posts, the three foxholes −1.0 m with soil 1.0, the ditch drawn.
[NOTE_UnrealIg_To_UiIntegration_Levels_Rebuilt_From_Ig_Export](../../blueprints/batches/NOTE_UnrealIg_To_UiIntegration_Levels_Rebuilt_From_Ig_Export.md).
**Base shapes:** the importer exports the terrain's stored height grid (`<name>.heights` / `.asc`) and the `world.geojson` features it knows
(buildings, walls, prisms, surfaces, trees, roads). ⇒ a ditch already baked into the stored heights comes along; a ground shape kept as its OWN
feature in the base terrain does not — the exporter has no reader for one. Searched: no terrain in `assets/terrain` has such a feature today
(city-battle: buildings, prisms, ramps, slabs, surfaces, walls), so nothing is lost now; ⏳ asked of HROT where a base foxhole / trench would live.

### ⭐ U-30 — a terrain's DERIVED parts in the look level: trench boards, thin roofs, nets *(CE-13041, `2026-12-18`; build-state: BUILT offline · BUILT live `2026-12-19`)*

🔒 User, `2026-12-18`: *"yes pls draw the boards and show trenches and holes from different angles"*. The parts are HROT's expansion of a terrain's own
features (the V trench's board floor, a dugout's branch roof, an anti-drone net — DESIGN_Earthworks_V_Trench VT-8: never stored, made on load).

```mermaid
graph TD
  W["terrain folder: world.geojson hrot.features (trench / foxhole / net)"] --> RW["TerrainFolderWorld.ReadWorld → BaseFeatures.Expand (HROT, CE-13038)"]
  RW --> PO["ScenarioTerrain.PartsOf (HROT) — ONE list"]
  PO --> GW["gateway → DPS_TerrainPart (live, CE-11128)"]
  PO --> PV["hrot-ig-export parts / all → parts.json (CE-13041)"]
  PV --> PM["hrot_parts_mesh.py → <name>.parts_tx_ty.bin + parts-mesh.json"]
  PM --> AP["hrot_add_parts.parts_into ← hrot_look.step_parts (full build) or HROT_PARTS_JOB (existing level)"]
  GW -.-> LV["HrotDps: no reader of DPS_TerrainPart yet ⏳"]
  style LV stroke-dasharray: 5 5
```
*What the picture shows that prose hid:* the offline level and the live view draw from the SAME list (`PartsOf`, the gateway's source), so a
board can never be in one and missing from the other by construction; the dashed edge is the half not built — the live client subscribes to
no `DPS_TerrainPart` reader yet, so a LIVE view of a trench shows the V but not its boards.

| piece | as built |
|---|---|
| export | `hrot-ig-export parts <terrain> <out.json>`, and `all` writes `parts.json` (`PartsVerb`); rail `IgExportToolTests.Parts_OfATerrainWithItsOwnTrench_…` (red-proved: `all` without the step ⇒ no file) |
| mesh | Slab / Ramp: the corners are the TOP (absolute Z), drawn with a thickness under it — boards 5 cm, else 30 cm; Building only WITH a material (a feature's prism — houses come from the panels, never twice): footprint from `baseZ` up `height`. 512 m tiles; slots by material: boards / branches / anti-drone-net / other |
| Unreal | `/Game/Hrot/Parts/SM_<terrain>_Parts_<tx>_<ty>`, actors `Parts_*`; flat placeholders (weathered wood, branches, net, concrete) — a real plank / branch material is a later look pass |
| front-line | 3574 board pieces (backend's CE-13056: 2 m pieces that follow the ground + bend joints) in 13 tiles |
| the look (user `2026-12-18`) | ⛔ never a light floor a soldier stands out on: the floor slot takes the woods' **forest-floor** surface (`MI_HrotTrenchFloor`, two-sided; a flat light board, then the Megascans soil — *"wet rock reflecting sun"* — were both rejected; *"the soil used in woods is exactly right for trench walls and the board floor"*). Steep ground likewise: a per-terrain look option `steepSurface` (`<name>.look-options.json`; `rock` default for real cliffs, `forestFloor` for front-line, where the only steep ground is dug). ⛔ The board WIDTH and the V's walls are HROT's and stay (user: *"No widening of the boards, no decreasing the steepness of the walls"*) |
| ✅ live (`2026-12-19`) | `UHrotDpsWorld::OnTerrainPart` keeps `DPS_TerrainPart` by label (a disposed label drops it); `TickParts`, 0.5 s after the last change, rebuilds ONE procedural mesh (sections: floor / roof / net / other) of the offline mesher's prisms in the look level's own materials (`MI_HrotTrenchFloor`, `MI_HrotBranchRoof`, …); a part with no material (a house) or ground-relative is not drawn. Live check `front-dugout-vs-bomber` (city-battle; HROT-live at `ff910c50c4`, gateway `366b598`): **3 parts drawn** (two board floors, the thin roof), the rifleman crouched under the roof. ⭐ A roof takes the ground's look by WORLD POSITION: `M_HrotRoof_<terrain>` (`hrot_add_parts.roof_material`, ONE implementation — the level build calls it; a `roofs` job builds it for every terrain at once, done for all 11) samples the terrain's cover mask: leaf litter where forest, grass elsewhere; the live client loads it by the station's terrain (`TickParts`), so live and offline agree. Re-checked live on city-battle: the roof reads as grass. ⛔ superseded: the woodland-only live roof (`2026-12-19` morning). ⏳ a torn net bay (`DPS_FelledTrees` on a net part's centre) is not drawn torn yet |

### ⭐ U-31 — a BURNT wood / tree line *(CE-12023, `2026-12-18`; build-state: BUILT on front-line)*

🔒 User, `2026-12-18`: *"do yo think you could make from that burnt wood/tree line look? the burnt forest floor, few burnt trees"* → *"yes"* to:
the burnt stretch along trench 1 (not row ⑤'s belt) and HROT KNOWS it is burnt (a low density - bare trunks hide far less).

| piece | as built |
|---|---|
| HROT data | the input set's wood carries `look: "burnt"` + its own `density` (front-line: 150 / ha; `scripts/front-line-fortify.py` `burn()` splits ~750 m of trench 1's windbreak, 2.5 ha); the importer passes `look` to the world's forest surface (CE-12023, `AreaFeature.Look`, rail `ImporterTests.WoodsPolygons_…`, red-proved) — a LOOK mark the simulation ignores, like `tall-grass`; HROT's sight reads the density |
| cover mask | RGBA: **A = 255 − burnt** (an RGB cover reads A = 1 ⇒ burnt nowhere: every older export unchanged) |
| ground | the Megascans **Burnt_Forest_Floor** layer where 1 − A (`textured_ground`) |
| standing dead | at HROT's density, 50 % tall dead trees 8–14 m / 30 % trunks 3–7 m / 20 % stumps 0.6–1.5 m (`<name>.burnt-tall / -trunk / -stump.bin`, field 5 = height; `scatter_to_height` scales each Megascans mesh by its bounds); **2 m off every lane** (an OSM wood covers its field track) |
| lying | one log per ~180 m² — Burnt_Log + Nordic_Forest_Tree_Log_Large (`<name>.burntlogs.bin`) |
| front-line | 252 standing dead + 96 logs; `front-line-terrain` passes every row (`front-line-9`) |
| ⭐ **U-31b — generated trees** (user `2026-12-22`: *"burnt and cut-in-the-half trees … procedurally in multiple variants sizes and shapes … not forced to use one model we have, also … burnt fallen tree logs"*) | `scripts/unreal/hrot_burnt_trees.py` (plain numpy, seeded) writes 27 OBJ variants: 8 **Tall** snags (tapering, broken stubs low, bare forked branches + twigs high, root flare with buttresses and root strands), 6 **Trunk** (snapped, jagged splintered top, often a side leader carrying on up), 5 **Stump**, 8 **Log** (broken both ends, a few stubs, sunk 20 % of their radius); `hrot_burnt_assets.py` imports them to `/Game/Hrot/BurntTrees` with `M_HrotCharBark` (the plant library's Black Poplar bark, its colour pressed to soot, normal kept) and `M_HrotCharWood` (the broken inner wood), 3 LODs, no collision. `look.py` prefers them over the one Megascans set (which, stretched to every height, repeated and swelled into giant stumps); `hrot_add_burnt.py` re-lays a burnt wood in an existing level (the same `burnt_into` `hrot_look.step_burnt` runs; the scatters shared in `hrot_scatter.py`). Placement and density unchanged — still HROT's |
| ⭐ **U-31b, round 2** (user `2026-12-22`: *"more of them … those with the branches pointing out of the tree trunk (not just clean logs) … get rid of the original pre-modelled ones … cut at different heights as if after shell hit … trees standing in a trench is not good. but fallen trees over the trench is no issue"*) | 50 variants: 10 Tall, 12 Trunk (snapped 1.8–7 m, splinters short to shattered), 8 Stump, 6 Log, ⭐ 14 **Fallen** (a Tall or Trunk snapped at its foot and laid along +X, branches and all; `lay_down`); the Megascans burnt set is no longer used (`look.py`: generated only). `terrain-to-unreal.py`: fallen trees one per ~120 m² + clean logs one per ~400 m² (their own random stream), anywhere in the wood — across a trench too; the STANDING ones keep 3.5 m off HROT's dug features (`dug_keepout`: the world's `hrot.features` ditch centrelines / foxhole / dugout `at`, raw `ground` lines by width). front-line: 177 standing (75 kept off the trenches), 147 fallen, 42 logs |

### ⭐ U-32 — IRREGULARS get the insurgent bodies *(`2026-12-19`; build-state: BUILT, live-checked)*

🔒 User, `2026-12-19`: *"are we using the insurgent animated character models? like the modern insurgent 7?"* → *"use insurgents for irregulars"*.
Until now the Modern Insurgent 7 / Modular Insurgent 2 bodies (U-16l: 52 clips each, checked in the anim lab) were never used live: every soldier
was the US soldier, sides told apart by a tint.

```mermaid
graph TD
  T["HROT TKB type: OutfitDto (OutfitCatalog)"] --> G["gateway → DPS_TkbType (JSON, every descriptor)"]
  G --> O["UHrotDpsWorld::OnTkbType: top options name no 'Uniform' ⇒ IrregularTypes"]
  E["DPS Entity (TypeId, Dis)"] --> K["KitOfPerson"]
  O --> K
  K -->|DIS category 2| C["CivilianKits (crowd)"]
  K -->|irregular type| I["IrregularKits: DA_Person_Insurgent / _Insurgent2 (by id)"]
  K -->|else| S["PersonKit: DA_Person_USSoldier"]
  O -.->|a type record after the body| R["re-spawn: the body re-dressed"]
```
*What the picture shows that prose hid:* the client decides from HROT's OWN wardrobe (OF-11: an irregular's top is never a `Uniform`), not a list of
type numbers — a new fighter type HROT adds is an insurgent here by construction; and a body drawn before its type record arrived is re-spawned.

| piece | as built |
|---|---|
| the rule | `OnTkbType`: an `OutfitDto` whose `top.options[].kind` has no `Uniform` ⇒ `IrregularTypes` (HROT's insurgent helper: 2003 Insurgent, the Middle-East and Afghan fighters, the archer, the crossbowman) |
| bodies | `DA_Person_Insurgent` (`SK_Insurgent_P7`) and `DA_Person_Insurgent2` (`SK_Preset3`), built by `hrot_person_kit.py` — 26 roles each, none missing, the RPG tube on the shoulder; chosen by the entity's id; preloaded at join with the others (11 kits) |
| live check | `ua-weapon-choice` (basic-desert): the Insurgent (2003) drawn as the Modern Insurgent — jacket, cap, chest rig, no helmet / armour / camo |
| ⏳ not yet | the packs' other skins (`P7_Skin2/3`) for more variety; the archer / crossbowman share the insurgent bodies (no closer pack) |

### ⭐ U-33 — the NETS: a see-through anti-drone net, torn bays, a camouflage net *(`2026-12-19`; build-state: BUILT, live-checked)*

🔒 User, `2026-12-19`: *"How would you render the bay? How to render the transparent camo net?"* → *"Do both and tell hrot how to tell net roof
from branch roof"* ([NOTE_UnrealIg_To_Backend_Camo_Net_Roof.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Camo_Net_Roof.md)).

| piece | as built |
|---|---|
| materials | MASKED, never translucent (sorts with people, casts a dappled shadow, cheap): `M_HrotNet` — a 5 cm cord lattice from the mesh UVs (metres), dark olive; beyond ~20 m a 35 % `DitherTemporalAA` coverage (a 3 cm cord would flicker) = a veil. `M_HrotCamoNet` — the same + leaf garlands (world noise, ~55 %) in the camouflage fabric tinted field olive. Built by `hrot_add_parts.net_materials` (job `{"nets": true}`) |
| geometry (live, `TickParts`) | a net part is a SHEET, not a box: the canopy (`/canopy`) a 12 × 6 grid sagging 0.4 m to its middle on four look-only poles (HROT models none); a curtain a vertical sheet along its long axis; UVs in metres |
| torn bay | HROT's `DPS_FelledTrees` entry at a net part's centre ⇒ that bay TORN, never a tree (`ApplyFelledCell` / `NetBayAt`; a tear that came first is matched when the net arrives); its canopy split lengthways, both halves hanging 60° from their long edges, a ragged edge |
| live check | `front-netted-road` (city-battle): 30 net parts (10 bays), the lattice see-through on its poles; after the FPV, 1–2 bays torn and drawn hanging |
| camo net | the material is ready; drawn for a part of material `camo-net` — HROT sends none yet (the note asks for it: `camo-net` + template `dugout-net`) |
| ⏳ not yet | the offline look level draws a net as plain prisms (no base terrain has a net); the poles' material is the plain grey placeholder |

### ⭐ U-34 — the BUNKER, dressed with the Megascans trench kit *(CE-13061 item 1, `2026-12-19`; build-state: BUILT live)*

🔒 User, `2026-12-19`: *"I guess HROT supports also bunkers in the trenches … can you render it?"* · *"I also added some tunnel entrance, which could be
used as a model for bunkers."* HROT's bunker (backend CE-13045, DESIGN_Trench_Fighting §14): a 4 × 3 m log-earth room (`assets/buildings/bunker.building.json`,
a 0.9 × 1.9 m door on its trench side) sunk to the boards, a 0.7 m `log-earth` roof `dugout-roof/<key>`, a board approach `<key>/boards/approach`.

| piece | as built (live, `TickParts` / `DressBunker`) |
|---|---|
| the room | the part with template `bunker` (no material — it was skipped before): plank sheets (Megascans Wooden_Planks) BaseZ..+2 m, the door wall (the one facing the approach) with a 0.9 m gap and a lintel at 1.9 m; a board floor |
| the roof | the `log-earth` prism: its TOP in the terrain's roof material (the ground's look), its SIDES planks; logs (Nordic_Forest_Tree_Log_Large) laid across it every 0.32 m, ends 0.35 m out both sides |
| the entrance | the trench kit's arch segment (Military_Trenches_Tunnel_Metal_Corrugated: 1.4 × 1.0 × 1.04 m, its tube along local Y — measured in the vehicle lab) repeated over the approach, 1.2 m wide × 2.0 m high; sandbag walls (Military_Trenches_Equipment_Sandbag_Canvas_Stack: 1.38 m along X) either side of its mouth, along the trench |
| fitting | `HrotBunkerKit::Fit` — a mesh's LENGTH axis is given per mesh (measured), never guessed by its longest side (that put the tunnel's width along the approach: a post and a plate) |
| live check | `front-bunker` (city-battle): 1 bunker, the room in its pit, the roof mound, the entrance frame and the sandbags |
| ⏳ not yet | the offline look level (no base terrain has a bunker); the room's pit walls are HROT's carve, shown as is |
| ⛔ the SHAPE is wrong (user `2026-12-19`) | *"It's not a house … a bigger dugout that has a stronger roof, aligned with the surface of the terrain"*: below ground, the roof's top flush with the terrain, the soil against the walls, a strengthened entry from the trench — HROT's geometry today stands +1.2 m with an open pit ⇒ asked of backend ([NOTE_UnrealIg_To_Backend_Bunker_Below_Ground.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Bunker_Below_Ground.md)); the IG keeps drawing the parts as sent (never reshaping them), and re-dresses the entry when the new shape lands |

### ⭐ U-36 — the client keys on HROT's DIS codes BY NAME (`HrotDisCodes.g.h`) *(`2026-12-19`; build-state: BUILT)*

📌 HROT's CE-6557 (R-1067) moved every built-in type to SISO DIS codes; the client still compared numbers of the old scheme in five places, and each
failed quietly the same way — a fallback body. The user saw two: *"dogs and hens appear in unreal as deers"* and a HMMWV *"with some weird gray block"*.

| what the client reads | old | CE-6557 | was drawn as |
|---|---|---|---|
| an animal's family | category 200…209 = the family | category 200 (mammal / bird), the SPECIES in the subcategory | every animal: category 200 = "cattle" ⇒ the stag |
| a weapon system | land category 50 | 42 fixed gun · 43 fixed launcher (50 = an unmanned ground vehicle) | the 5 × 2.5 × 2 m fallback box over its HMMWV |
| a civilian | life-form category 2 | 120–139 | a US soldier |
| the jammer HMMWV / the dragon | `1.1.225.6.9` / `1.2.0.20.99` | `1.1.225.6.1.34.200` / `1.2.0.20.199` | a plain HMMWV / an F-16 |

⭐ **The rule:** every DIS comparison uses the generated `HrotDisCodes.g.h` (HROT writes it from `FDP/Engine/Fdp.Core/DisCodes.cs`: *"the IG keys its
kits / families on these names, never on a number"*). The old animal / civilian schemes stay as a fallback for older recordings; the old weapon category
does not (50 is the UGV now). Rails: `Hrot.Dps.Life.Animal` (every species, both schemes).

### ⭐ U-35 — BURIED buildings: the landscape CUT where its ground lies inside a buried volume *(CE-12025; CE-11129 / backend CE-3600; `2026-12-19`; build-state: BUILT; the live check — see the last table)*

🔒 User, `2026-12-19`: *"HROT designed the underground buildings, superseding the previous ideas of the trench dugouts … make ready for rendering
those."* HROT never digs its height grid for a buried room ([DESIGN_Buried_Buildings_And_Moving_Rooms §4, §8](../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md));
the gateway sends one `Buried` part per storey under the ground (`<building>/buried/<storey>`: footprint ring at the floor, `BaseZ` floor, `Height`
floor→ceiling — [NOTE_Backend_To_UnrealIg_Buried_Volumes](../../blueprints/batches/NOTE_Backend_To_UnrealIg_Buried_Volumes.md),
[NOTE_UiIntegration_To_UnrealIg_Render_Buried_Buildings](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Buried_Buildings.md)).

```mermaid
sequenceDiagram
    participant G as gateway (DPS_TerrainPart Buried)
    participant W as UHrotDpsWorld
    participant C as UHrotGroundChange
    participant M as MF_HrotGroundCut (every M_HrotGround_*)
    G->>W: OnTerrainPart (kind Buried, footprint, floor, height)
    W->>W: TickParts: triangulate each footprint (PolygonTriangulation), Unreal cm
    W->>C: SetBuried(rows: 2 per triangle)
    C->>C: Tick: UploadBuried - texture HrotBuried 256 x 2 RGBA32F, HrotBuriedInfo.x = count
    C->>M: landscape dynamic instances: the texture + the count
    M->>M: per pixel: world position (WITH offsets) inside a triangle x [floor, ceiling] => Keep 0
    W->>W: draw the room from inside: timber ceiling, (non-bunker template) plank shell + board floor
```

*What the picture shows: the cut rides the crater cut's seam (the same function, the same landscape instances, the same component) — one ground cut
for craters and buried rooms, no second mechanism.*

| decision | why |
|---|---|
| ⭐ **the cut is in `MF_HrotGroundCut`** (a second custom node × the crater keep) | ⭐ shared, never duplicated: every ground material already calls it and is masked; rebuilding the function in place updates every level |
| ⭐ the buried test reads the world position **WITH** the shader offsets (the crater one without) | a scenario's reshaped ground (a trench) is drawn by the ground change's WPO — the cut must test the ground where it is DRAWN |
| ⭐ an exact per-pixel test, not a texture at the landscape's resolution | ⭐ the user's 1 m doorway is 1 m (design §6: "the cut is yours, at your resolution") |
| ⛔ no roof drawn, ⛔ no bunker dressing for a buried `bunker` room (`buried-room` places that template) | the earth is the lid (§8); logs / tunnel / sandbags would be under the ground |
| ⭐ the room from INSIDE: both faces of its walls, a timber ceiling (planks) at the ceiling | §6: *"the IG draws a timber ceiling under it"* |
| ⚠ a template other than `bunker`: a plank SHELL round the footprint + a board floor | the template is not on the wire ⇒ its inner walls and doors are not drawn (⏳ when one is needed) |
| ⚠ 256 triangles at most | a loop bound in the shader; a warning names the overflow |
| ⛔ **the function is rebuilt KEEPING its `Keep` output node** | 📌 measured: `delete_all_material_expressions_in_function` made a new output, every ground material's call lost it and the WHOLE landscape stopped drawing (no error logged) — a latent bug of the crater cut's builder, hit by the first rebuild; the committed asset restored the ground, the builder now deletes every node but the output |

| ⏳ not yet | |
|---|---|
| ✅ the live check, `2026-12-19` | `front-side-dugout` + `buriedTest [645, 101.5, 1, 2, 0.5, 1.9]` (the §6 doorway's shape in the trench's north wall): `buried: 2 triangles cut`; a crisp 1.0 m doorway from the boards to 0.1 m under the surface, the ground over it whole (the lintel), nothing else touched |
| ⛔ the first live check was NOT one | the scratch rig (`ug-earth-rules` with its trench run over the room): HROT keeps ≥ 1 m of earth over the room even under the trench (the V stays shallow over it), so no drawn ground lay inside the volume — and the rebuilt function had not saved (read-only asset). ⇒ ⭐ the TEST HOOK `UHrotGroundChange::TestBuried` (the shot job's `buriedTest`): a doorway-shaped volume in a real trench wall. ⏳ a FEATURE scenario: none shows a cut until stage B's side dugout (CE-3602) or a crater breaking in |
| a crater over a room | the crater's bowl mesh would cover the cut room — the bowl's material needs the same buried test (when a crater can break in live) |
| the offline look level | a terrain's own buried building: the look build would need the volumes baked into the texture (no base terrain has one yet) |
| the doorway's timber frame | the user's tunnel-entry model at a stage-B doorway |

## ⭐ U-37 A scenario's buildings drawn from their WALLS — tunnels, the side dugout, the underground post, every scenario house *(unreal-ig, `2026-12-20`; build-state: BUILT)*

📌 From [`NOTE_UiIntegration_To_UnrealIg_Render_Scenario_Buildings_Tunnels_Dugouts.md`](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Scenario_Buildings_Tunnels_Dugouts.md)
(CE-11130). HROT CE-3708 (`ScenarioTerrain.BuildingsOf`, [`DESIGN_Buried_Buildings_And_Moving_Rooms.md`](../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md) §8.1)
→ gateway DD-044 / T-105 (topic `DPS_BuildingPanels`). ⛔ Before it, a scenario building reached the client only as a `TerrainPart` `Building`
(footprint, base, height) and was drawn as a solid block — it would have FILLED the hole U-35's cut opens.

```mermaid
sequenceDiagram
    participant G as gateway (DD-044)
    participant W as UHrotDpsWorld
    participant M as the parts' procedural mesh
    G->>W: DPS_BuildingPanels key=<terrain>/<label>[#k]: Panels, Openings, Walkables, Vertices, Triangles
    W->>W: OnBuildingPanels: BuildingPanels[key] (a chunk is self-contained)
    G->>W: DPS_TerrainPart label (Building block, Buried volume)
    W->>W: TickParts (0.5 s after the last change)
    W->>M: a label WITH panels: no solid block, no bunker dress, no buried plank shell
    W->>M: each panel: both faces minus its openings, caps and reveals, window frame + glass
    W->>M: each walkable: HROT's triangles, one face up
    W->>M: a buried volume's ceiling, one face down, ONLY where the drawn ground is above it
```

*What the picture shows: one more topic into the SAME parts mesh and the same rebuild — the panels replace the block for their label, and the
buried volume (U-35) still gives the cut and the ceiling.*

| decision | why |
|---|---|
| ⭐ the wall builder is the offline importer's `build_panels` / `_free_rects` (`scripts/terrain_look.py`) ported to C++ | a scenario house looks like a terrain house: the same panels, the same holes, the same frames |
| ⭐ materials by HROT's word: `log-earth` / `timber` planks, `brick`, `concrete` plaster, any other old plaster; glass and frames the look level's | R-146: HROT gives the meaning, the client the look |
| ⭐ floors, stairs, landings from HROT's own triangles | the post's shaft stair and the dugout's steps are HROT's, never re-derived (R-157) |
| ⭐ a floor or ceiling is ONE face (up / down) | 📌 measured: two coplanar faces of a two-sided material fought — the dugout room's floor drew black |
| ⭐ a buried volume's ceiling is skipped where the drawn ground (landscape + the scenario's reshaping) is below it | 📌 measured: the side dugout's steps reach above the ground (the notch, open to the sky) — their ceilings floated over the trench |
| ⭐ a SKIRT round each drawn ceiling: a plank face from it up toward the drawn ground (≤ 2 m) | 📌 user `2026-12-20`: *"looking from the trench to the entrance, there is no roof … I see the terrain from the bottom"* — the passage's ceilings step down (1.9 / 1.6 / 1.3 m) and the face between two ceilings was nobody's: a man looked up through the landscape's underside at the sky (a still from the notch showed the Red walker standing on the surface). ⚠ The two steps in the notch stay open to the sky — HROT §6.1 builds them that way (the log names every ceiling: drawn, or skipped where the ground is below it) |
| ⭐ the wall texture runs along the wall and up (the shared quad's UVs) | the plan-only UVs streaked a wall's texture down its height (the bunker's walls had it too) |

| ⏳ not yet | |
|---|---|
| door leaves on a scenario building | the doorway is open; DD-041's leaves are built for the terrain's own houses (the offline index) — `DoorKey` is on the wire |
| breaches / window hits on a scenario building | the wire's panel rank (`FirstPanel` + index) is there; `UHrotBuildingDamage` knows only the terrain's houses |
| a pitched roof | the record has walls and walkables only; a scenario house's roof is not drawn |
| the hand-made `bunker` | still drawn when a bunker arrives WITHOUT panels (older recordings); retired once every source sends panels |

| ✅ live, `2026-12-20` (city-battle, HROT-live @ unreal-ig, gateway `b49c3e7`) | |
|---|---|
| `ug-tunnel-under-river` | 1 building, 2 walls, 1 floor: the mouth in the entry pit, the tunnel from inside to the daylit exit 70 m on, the ground above whole |
| `ug-dugout-hidden` | 7 buildings, 12 walls, 1 opening (the room's door), 7 walkables: the notch and passage from the trench, the room from inside with its men, nothing above the room |
| `ug-underground-post` | 2 buildings, 17 walls, 5 openings, 13 walkables: the hut on the surface with its door, the two-storey room below from inside (walls, floor, ceiling), the ground over the room whole. ⚠ the hut's flat roof takes the buried building's floor look (one material per building's walkables) |

## ⭐ U-38 The walls of dug ground are SOIL, not stretched grass *(unreal-ig, `2026-12-20`; build-state: BUILT)*

🔒 User `2026-12-20`: *"I see the sidewalls of the trench. They are mostly green as the surface of the terrain. I think much more realistic is that the
sides have the same material as the floor, meaning the soil, something brown. And only at the very top they are blending into the surface material."*

📐 Why they were green: HROT's ground change moves the landscape's vertices (U-21, WPO), so a trench wall is the old grass surface pulled down; its
textures are mapped by plan x, y, and a wall spans almost no x, y ⇒ the grass colour, normal and roughness maps were STRETCHED down it (green, streaked,
shiny). HROT's dug soil (G) did not reach the walls either.

```mermaid
graph LR
    R["HrotGroundChange.R (change of height, m — per pixel down a wall)"] --> W["wall = saturate((−R − 0.1) / 0.3) × HrotGcWallSoil"]
    G["HrotGroundChange.G (HROT's dug soil)"] --> S["soil = saturate(max(G…, wall))"]
    W --> S
    S --> C["base colour: the brown soil (existing)"]
    W --> L["HrotGcWallLook: base colour → Megascans soil mapped ALONG the wall and UP (drawn world position)"]
    W --> N["the ground's detail normal → flat (only the wall's slope, U-28b, lights it)"]
    W --> Q["HrotGcWallRough: roughness → 0.95 (matt)"]
```

*What the picture shows: one term from HROT's own height change drives every part of the wall's look; HROT's data is untouched.*

| decision | why |
|---|---|
| ⭐ the term is the DEPTH below the original ground: soil from 10 cm, fully at 40 cm | the user's *"only at the very top they are blending"* — the lip stays grass |
| ⭐ ONE implementation, `scripts/unreal/hrot_ground_wall_soil.py` (`add_wall_soil`, `add_wall_look`, `add_wall_rough`), called by both `hrot_look.py` (a new level) and `hrot_ground_change_material.py` (every existing `M_HrotGround*`) | shared, never duplicated; each step idempotent by its marker parameter |
| ⭐ the wall's colour from a texture mapped by (x + y, z) of the DRAWN position | the plan UVs cannot texture a vertical face |
| ⭐ the detail normal flattened and roughness matt on the wall | 📌 measured live: after the colour alone the walls stayed streaked and shiny — the stretched normal and roughness maps |
| ⚠ any ground lowered by the scenario is soil (a pit, a crater, a trench) | it was dug; a gently lowered field would read as soil too (none in a scenario yet) |

| ✅ live, `2026-12-20` | `ug-dugout-hidden` on city-battle: brown, matt walls, grass only at the lip, from inside the trench and from above |
| ⚠ applied to every `M_HrotGround*` (12) | the run also added U-21's grass rule (no grass blades on dug soil) to the 10 levels' materials that never had it, and the slope normal to the base `M_HrotGround` — the same patch, never run on them before |
|---|---|

## ⭐ U-39 Boats — four vehicle kits: gunner-aimed MGs, a turret, a lowering ramp, seated passengers *(unreal-ig, `2026-12-21`; build-state: BUILT, waits for HROT's types; HrotUnreal `b93c2b2`)*

🔒 User `2026-12-21`: *"swift boat is with 2 machine guns i need them to be turnable · Sweeden Military Boat has turrent with cannon - should be
turnable · HROT did not yet assigned DIS types so it is now just about 3d model preparation · the landing craft shouldl support lowering the ramp ·
Drivable Speed Boat should support seating passengers"* → *"for HROT define the boat model properly … where the usual water surface height is on the
ship"* ⇒ 📄 [NOTE to backend: the four models](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Boat_Models.md) (sizes, weapons, seats, water line).

```mermaid
classDiagram
    class UHrotVehicleKit { Parts[] · TurretPivot · GunPivot · Muzzle · Seats[] }
    class FHrotVehiclePart { Mesh · Parent · Transform · Materials
      AimSeat · AimPivot · AimBarrel (NEW) · Aim limits
      OpenAngle · HingePivot · HingeAxis (NEW) }
    class AHrotVehicle { TurretYaw · GunPitch · Open (NEW)
      SetAim() · AimSeatGun(seat, point) · SetOpen(0..1) (NEW) · ApplyState() }
    UHrotVehicleKit "1" *-- "many" FHrotVehiclePart
    AHrotVehicle --> UHrotVehicleKit : builds its parts from
```

*What the picture shows that prose hid: every boat feature is an existing kit mechanism except two fields — a part's barrel axis and a hinged part;
no boat class, no second turret system.*

| boat (kit, `/Game/Hrot/Vehicles/Boats/`) | made from | moving parts |
|---|---|---|
| `DA_Boat_Swift` | Fab *Swift Boat* — ONE mesh ⇒ cut (`hrot_mesh_cut.py`, a box ∩ material slots) into body, forward twin MG + cradle, aft MG + cradle | both MGs `AimSeat` 1 / 2 (`AimBarrel` −X / +X: the mesh's barrels) |
| `DA_Boat_CB90` | Fab *Sweeden Military Boat* — ONE mesh, one material ⇒ cut into body, turret house, twin barrels | the kit turret + gun; ⚠ modelled facing AFT ⇒ `turretTurn` 180 bakes it facing forward at yaw 0 |
| `DA_Boat_LandingCraft` | *Landing Craft 2* — the vendor Blueprint's 31 parts, as placed | the bow ramp (`SM_Door`): `OpenAngle` 95° about the hull's +Y through its own origin (the hinge at the well floor) |
| `DA_Boat_Speed` | *ShipAndSea* `SM_SpeedBoat` | 5 seated seats (`RTG_Driving`) |

| decision | why |
|---|---|
| ⭐ kit frame z 0 = the WATER LINE (each kit's "lift" = −scale × (water line − lowest point)) | the user: HROT places the ship on the water ⇒ the entity's z is the water surface, nothing else needed |
| ⭐ scaled to the real type's length (Swift ×0.82 → 15.4 m, CB90 ×0.65 → 15.8 m); landing craft and speedboat ×1 | measured beside a soldier: the two Fab boats were 20–50 % too big |
| ⭐ a flat paint (`hrot_paint.py`: navy grey / hull black / gunmetal / CB90 green), on OUR cut meshes | both Fab packs ship NO textures (FBX Lambert placeholder colours; a white glTF material) |
| ⭐ a cut part keeps the source's coordinates and is placed with the WHOLE boat's offset | 📌 measured: `"ground"` centred each cut part on its own bounds — the guns landed at the boat's centre |
| ⭐ one generator owns every number (cut boxes, pivots, seats, the HROT table) | the NOTE and the kits cannot disagree |
| ⭐ fixed on the way: a damage change reset every part to the mesh's own material, dropping a kit's livery (U-18k) | `ApplyState` now restores `Part.Materials` when not a wreck |

| ✅ pictured, `2026-12-21` (`hrot_vehiclelab.py`: `"open"`, `"aimSeats"`) | the Swift's two MGs aimed from their gunners; the CB90 turret at yaw 60 / pitch 30; the ramp lowered flat; troops standing in the well; the speedboat's riders seated |
|---|---|
| ⛔ ~~⏳ HROT's types (DIS) and the ramp's wire state~~ | SUPERSEDED `2026-12-21`: answered (row below) |
| ✅ HROT's types (CE-13094, [NOTE_Backend_To_UnrealIg_Boat_Types](../../blueprints/batches/NOTE_Backend_To_UnrealIg_Boat_Types.md)) | `KitsByType` 124 Swift · 125 CB90 · 126 LCM · 127 speedboat (`UHrotDpsWorld`); ⭐ the RAMP needs no new wire field: it is the landing craft's **opening 0** in `VehicleLook.Openings` - `TickOpenings` sets `AHrotVehicle::SetOpen` from `lerp(1 − target, target, clamp((t − ChangedAt) / Seconds))` (HROT's `VehicleOpenings.Progress`, 8 s); the Swift kit gained HROT's two STATION seats (3 / 4, unseated) so the seat order is HROT's |
| ⏳ | the boats MOVE and bob once backend's naval motion (CE-13094 part 2) places them with `WaterSurface.HeightAt`; the CB90's barrels rest ~8° up in the model (GunPitch 0 is not level) |

## ⭐ U-40 Water as HROT has it — beds, still levels and HROT's waves; the `coast` terrain *(unreal-ig, `2026-12-21`; build-state: BUILT offline, live ⏳)*

🔒 User `2026-12-21`: *"please check hrot and gateway they added climbing, ladders, waves, and seashore terrain we would like to render"* ⇒
[NOTE_UiIntegration_To_UnrealIg_Climbs_Ladders_Water](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Climbs_Ladders_Water.md) (CE-11131),
gateway T-108 / DD-045; HROT's model: [DESIGN_Water_And_Boats](../naval/DESIGN_Water_And_Boats.md) §3a, §3b.

```mermaid
graph TD
  W["HROT world: water surface + kind + level (W1: the bed CARVED into the ground at import)"] --> T2U["terrain-to-unreal.py: the surface keeps water / level / depth / slope"]
  T2U --> WM["hrot_water_mesh.py: a body with a level = a FLAT sheet at it, one cell past the shore; per vertex UV1 = (shoal = clamp((level − bed) / 3), waves = sea|lake)"]
  WM --> AW["hrot_add_water.py → M_HrotWaterWaves"]
  DPS["DPS Weather.WaveHeightM / WavePeriodS / WaveFromDeg"] --> TW["UHrotDpsWorld::TickWaves: the sea state at the camera (region, else global)"]
  TW --> GT["HrotWaves::GpuTrains: HROT's three trains, the phase folded in DOUBLE"]
  GT --> MPC["MPC_HrotWaves: Train0..2 (dir, k, amp) · Phase"]
  MPC --> AW
  HW["HrotWaves::Wave (the port)"] -.proved by.-> V["wave-vectors-v1.json: 1152 cases (Hrot.Dps.Waves)"]
```

*What the picture shows that prose hid: the water's shape is HROT's twice over — its still level and bed come with the terrain, its motion is HROT's
formula evaluated from the weather row; nothing per frame crosses the wire, and a boat HROT floats rides the same surface.*

| decision | why |
|---|---|
| ⭐ the waves are HROT's function, ported once (`HrotWaves.h`), proved against HROT's numbers | the guide: *"so your water moves exactly as HROT moves hulls and swimmers"*; 📐 measured: 1152 cases, worst 0.00004 m (tolerance 0.0005); the GPU form (float, a level origin 1.2 km off) worst 0.00008 m |
| ⭐ the phase `−ωt + φ − k·(dir·origin)` is folded on the CPU in double, wrapped to 2π | ⛔ a float sim time of hours on the GPU loses the phase |
| ⭐ the material is standard nodes (dot, sine, cosine), no Custom HLSL | UE5's large-world position and a Custom node do not mix |
| ⭐ the shoal (last 3 m) and the sea / lake rule are per VERTEX (UV1, the existing tile trailer) | HROT: a beach is flat; a river and a pond never wave; ⛔ no C++ change to the tile reader |
| ⭐ a body with a level is FLAT at it | 📐 measured `coast`: every water vertex at 0.0 m; ⛔ SUPERSEDED for such bodies: U-19h's sheet `lift` m over the DEM (the DEM was the water's surface before W1) |
| `coast` imported in HROT-live (`hrot-terrain-import`, 62 s, navmesh 9000 tiles), `hrot-ig-export all`, the look level `coast_look` | core 2001² at 1 m + HROT's band; 4 water bodies → 22 tiles, 777 k triangles |
| ⭐ Štěchovice (user `2026-12-21`: *"river bed and small waves … also on the river in stechovice"*): HROT's importer (revision 7, the same that re-imports it on first use) into a scratch folder, 591 s; `terrain-to-unreal.py` → `hrot_water_mesh.py` → `hrot_add_water.py` with `heights` | 📐 14 beds carved (992 k posts); levels 198.5–200.4 m on the Vltava; depth p50 3–4.8 m, max 8.2 m; 39 tiles |
| ⭐ the bed goes INTO the existing level (`HrotTerrainLibrary::ReplaceHeights`, the landscape's own encoding, its transform kept; the U-29 core export's grid, HROT's posts at +40 m) | ⛔ no look-level rebuild (buildings, roads, bridges, trees untouched); 📐 the core matched HROT's pre-W1 heights to 2 mm; the U-29 range starts at 151.7 m, so the whole bed fits (992 k posts changed, none clamped) |
| ⚠ found: since the U-29 rebuild (`2026-12-19`) the level had NO water sheets (`hrot_add_water` was not re-run) — the river was the ground material's dark tint, a still mirror | the sheets are back: flat at HROT's levels, `M_HrotWaterWaves` (HROT's waves on its lakes, the wind's ripples everywhere) |
| ✅ live `2026-12-21` on importer revision 8 (terrain CE-5069: only WET posts carved, the bank cut 1 : 1 and never a wall; overlapping bodies one level, the Vltava 198.51 m; backend CE-3739): `ig-stech-river` - a speedboat 28 m off the east bank, out over the side, swim, wade, up the 1 m bank, back, all three seated (Swimming cleared); the steps over 2 m between posts back to the pre-W1 count (6 205) | ⛔ still: every man's climb aboard starts at one point ~5 m out (CE-12033 ③) |
| ⭐ the water MASK follows HROT's wet line: `terrain-to-unreal.py` paints a body with a level as water only where HROT's ground is ≤ level + 0.1 m | OSM's area also holds dry bank (left ground by CE-5069) - it was drawn as glossy water; 📐 Štěchovice 251 912 → 169 143 water pixels; the ground material rebuilt alone (`"only": "ground_material"`) |
| ⚠ live `2026-12-22` (user, Štěchovice battle - no weather in it: "the river water surface is flat and reflective as a mirror, some little waves necessary") | the wind ripples' calm floor 0.15 → 0.45 (`TickWaves`, `MPC_HrotWaves.Ripple`); the wind adds the rest - look only, HROT's surface unchanged |
| ⭐ a STEEP face inside the water mask is a bank: rock, not water (user `2026-12-21`: *"if it looked like a rock which such a big walls usually are - some brown rock texture would help"*) | `hrot_look.py` ground material: water tint and gloss weighted by cover G × (1 − steep); `"only": "ground_material"` rebuilds just that material on an existing level (Štěchovice done, 223 s). ⚠ the rock is projected from above, so a vertical face shows it stretched (a triplanar projection would fix it) |

| ⏳ open | |
|---|---|
| the coast's FIRST picture shows a long dark straight band across the sea and a dark band beside the river | the water sheets measured flat ⇒ landscape or lighting — being measured |
| ✅ `2026-12-24` the sea / shore terrains (user: *"there are multiple sea/shore terrains, can you import those?"*) | `coast` rebuilt (HROT's cove, CE-13123: import 111 s, 10 196 navmesh tiles; 7 water polygons → 23 tiles) and ⭐ `vltava-reach` as its own level `/Game/Maps/vltava_reach_look` (8 bodies, 12 tiles; [line-endings note](../../blueprints/batches/NOTE_UnrealIg_To_Terrain_Vltava_Reach_Line_Endings.md)). ⛔ not imported: `opensea` (HROT itself runs out of memory loading it, DESIGN_Open_Sea_Navigation §6) and `sparse-sea-mini` / `-tiny` (wait for the sparse terrain build) — no scenario uses them |
| a sandy beach | no sand surface in the project (asked the user); every other terrain with water needs its ground re-exported once (the guide) |
| live: waves seen moving, a boat riding them | needs a coast scenario and backend's naval motion |

## ⭐ U-41 Ladders — a building's, a placed one, an unlinked one: ONE shape *(unreal-ig, `2026-12-21`; build-state: BUILT, live ✅ lt-ladder-roof, lt-placed-ladder, lt-tower-lookout)*

| source (DD-045) | drawn |
|---|---|
| `DPS_BuildingPanels.Ladders` (`Foot` on the wall LINE, `TopZ`, facing) | `HrotLadder::Fixed` in the parts mesh (the frame look): rails 0.5 m apart, rungs every 0.3 m, from `Foot.Z` to `TopZ` + 0.9 m (a hand-hold), standing 0.1 m off the wall's FACE — the half thickness from the panel through the foot. 📐 measured live: 0.1 m off the LINE put it inside the 0.3 m wall |
| a placed ladder (TKB 8827), `Obstacle.LadderLinked` | linked: on the wall line at the entity's position, from `LadderFoot`'s height to `LadderTop`'s + 0.9 m, its base 0.5 m off the wall face, its top on the face (the roof HROT found, never re-derived, R-157); unlinked: leaning at 75° at its reach on its heading; rebuilt when HROT re-sends the answer. ⛔ SUPERSEDED: drawn BETWEEN `LadderFoot` and `LadderTop` - 📐 measured live, those are the climber's STAND points (0.6 m out / 0.6 m in), so the ladder ran through the wall and its upper half was hidden |

## ⭐ U-42 A man on a crossing — the ladder and the trench lip *(unreal-ig, `2026-12-21`; build-state: BUILT, live ✅ lt-ladder-roof, lt-placed-ladder, lt-tower-lookout, lt-trench-climb-out, lt-trench-jump-in)*

| | |
|---|---|
| input | `PersonState.LinkKind` / `LinkFrom` / `LinkTo` / `LinkStart` / `LinkDuration` → `HrotDpsPeople::FIn` (the FIRST `LinkStart` of a crossing kept, the guide) |
| ⭐ the kind decides, never the height | Ladder: `Cross.Ladder` upright, no rifle, no aim, the body turned from the LOWER stand point to the HIGHER one; the loop slowed to HROT's 0.5 m/s rise (one Mixamo cycle ≈ 0.8 m), reversed going down. Climb: crouched, `Cross.ClimbOut` (up) / `Cross.ClimbIn` (down) once over `LinkDuration` |
| ⭐ which clip (the contact sheet, `animlab.py --only climb-*`) | ladder = *Climbing Ladder*; OUT = *Climbing (2)* (onto the hands, a leg swung over the rim — user: *"crawl over the rim … ideal for climbing out of trenches and holes"*); IN = *Climbing Down* (lowered from a crouch on the lip); `Cross.Slide` = *Climbing Down (1)* (stretched flat — user: *"sliding down good for going down steep hills"*; no HROT state yet). ⛔ SUPERSEDED: OUT = *Climbing To Top* (a sheer-wall climb) |
| ⭐ facing | 📐 measured (user: *"his back facing the ladder"*): *Climbing Ladder*'s ROOT was at yaw −177 at t = 0 (every other clip 3..30) — the clip turned him away; fixed IN THE ASSET once (`hrot_clip_turn.py`: the root track pre-rotated 180°, −177 → 3), so a correctly authored clip in another kit still works; the body's heading goes through the same mapping as `Place()` (contract → `ToUnreal` → `MeshYaw`) |
| clips | the user's Mixamo set (`Climbing Ladder`, `Climbing To Top`, `Climbing Down` + 3 more, `Swimming`, `Treading Water`) → `hrot_mixamo.py` (a fresh Mixamo skeleton: 📐 the old one no longer exists) → `hrot_retarget.py` onto the US soldier (new `keep`: ADD to `Anims_USSoldier`, never clear it — ⚠ it used to delete the folder) → `hrot_person_kit.py` (31 roles, none missing). 📐 measured: pelvis and root stay put in every clip (in place) ⇒ HROT's path is not doubled |
| ⭐ a CLIMB, LOW and ON the ground | 🔒 user (the first picture: he floated upright over the lip): *"the guy is meant to be crawling on the ground surface on top of the trench … he should not draw himself upright"* ⇒ OUT: over HROT's first 30 % only the climb clip's crouch on the lip (hands on the edge; `UHrotPersonAnimInstance.BaseTimeForced` holds it at 33–37 % of *Climbing (2)*), then his own PRONE CRAWL (`Rifle.Prone.Walk`) up the V's sloped wall and over the rim; IN: *Climbing Down* shown at HROT's progress. ⭐ The body is kept on HROT's ground: the posed clip's LOWEST bone eased onto his feet point, applied to the whole actor in `Place()` (`FEnt.CrossDrop`). 📐 measured live, in order: ① Mixamo's climbs are authored hanging on a ledge (hips at standing height while the body lies forward: ~1 m over the grass); ② moving only the leader mesh did nothing (the outfit parts copy its pose but keep their place); ③ past ~40 % *Climbing (2)* stands him up — a stand-up from a ledge, never a crawl; ④ the crawl over only the last 30 % (0.75 s) was never seen. ✅ at 0.2× (`/sim/timescale`, four pictures through the climb): low at the lip → in the trench → flat on the rim. ⚠ a high-res capture stalls the game ~1 s, so a 2.5 s crossing is pictured slowed (the rig's `-Scale`) |
| ⛔ HROT's data vs the intent | the stance right after a climb-out arrives STANDING (he walks off upright) where R-2177 says crouched / prone ⇒ [NOTE_UnrealIg_To_Backend_Climb_Out_Low](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Climb_Out_Low.md) |
| fallback | no clip ⇒ `Unarmed.Stand.Idle` (ladder), `Rifle.Crouch.Idle` (lip) |

## ⭐ U-43 Swimming — drawn from HROT's flag; a swimmer's ORDER is blocked in HROT *(unreal-ig, `2026-12-21`; build-state: BUILT)*

🔒 User `2026-12-21`: *"i also added swimming animation and treading water as we need swimming for soldiers"* · *"hrot has some swimming stuff for you"*.

| | as built |
|---|---|
| the state | `PersonState.Swimming` (gateway T-109, HROT `StanceStatus.Swimming`, CE-13095) → `FIn.bSwimming` → `FLook.bSwimming`; a log line on each change |
| the clip | `Swim.Move` when his speed > 0.25 m/s, else `Swim.Tread` (both loop); fallbacks `Swim.Move` → `Swim.Tread` → `Unarmed.Stand.Idle`; ⛔ no weapon drawn |
| the height | HROT's z is the water surface (waves included) ⇒ the body is lowered so the HEAD bone sits 6 cm above it |
| wading | nothing new — HROT walks him on the bed, `Swimming` false |
| the stroke's depth | ⚠ live 2026-12-21 ("like rocks", then user: "like a floating corpse"): the crawl drawn TILTED 25° head-up (`SwimPitch`, eased) with the head 12 cm above the line - a soldier in kit swims head up, legs low; treading keeps the head 6 cm above |
| aboard from the water | HROT CE-3737: seated first, then OverSide UP (3 s) — no seat drawn until it ends (`UpdateRiding`); the pull-up clip (`Cross.ClimbOut`, 0–72 %), facing the hull, his lowest bone eased from chest deep to the seat; ⚠ live: HROT still flags him swimming meanwhile ⇒ the look reads the CROSSING before the swim |
| wind ripples (U-40) | ⚠ live (user: "the water is perfectly still like a mirror"): `M_HrotWaterWaves` adds two panning tiles of the engine's water normal (3.5 m, 9 m) — a NORMAL only, no height (HROT's surface stays HROT's); strength `MPC.Ripple.z` = 0.15 + 0.85 × HROT's wind (15 m/s = full), along the waves; roughness 0.05 + 0.08 × it |
| over a boat's side | HROT `LinkKind` OverSide (8, CE-3735, ~1.5 s): the climbing-down clip on HROT's timeline, FACING the hull, his lowest bone eased from the seat he was drawn on (`SeatHipZ` − 12 cm) to chest deep (surface − 1.2 m) — ⚠ live: first drawn striding on the water |

✅ Measured live (`ig-swim-ashore`, coast): the flag arrives, Treading Water plays, head at the surface, no rifle. ✅ Live (`ig-boat-to-beach`, local: a speedboat 60 m off, 3 riflemen): seated aboard → over the side → swim → wade → walk out — since CE-3743 with no hand-set flag; back in, swim, climb aboard, seated (CE-3737; leftovers CE-12033).
⛔ **The swim stroke, the wade and the walk out are not yet seen:** HROT fails a move order given in deep water (`FailedUnreachable` at route
planning, 0.55 s) — reported in [NOTE_UnrealIg_To_Backend_Swim_Order_Unreachable](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Swim_Order_Unreachable.md) (CE-12032).
⛔ The client never infers swimming from a height (it never masks or guesses HROT's state).

## ⭐ U-44 Wakes — foam behind a moving boat or swimmer *(unreal-ig, `2026-12-21`; build-state: BUILT — the quick version)*

🔒 User `2026-12-21`: *"any chance of rendering some kind of wake behind a moving floating object in the water? ship, soldier..."* → *"let's start with the quick version"*.

```mermaid
graph LR
  T["HROT track: position, velocity (DPS)"] --> W["UHrotDpsWorld::TickWakes (each frame)"]
  K["KitsByType: a kit under /Vehicles/Boats/"] --> W
  S["PersonState.Swimming"] --> W
  W -->|"a unit grid per hull / swimmer, at the STILL level behind him, along his velocity, scaled by speed"| M["UProceduralMeshComponent + MID(Strength)"]
  M --> MAT["M_HrotWake (hrot_water_wake.py)"]
  G["hrot_wave_graph.wave_sum (ONE wave graph)"] --> MAT
  G --> WAT["M_HrotWaterWaves (hrot_water_waves.py)"]
```

*What the picture shows: the wake knows only what HROT sends (where he is, how fast, which way) - it is a look layer; and it rides the sea through the SAME
wave graph as the water (shared module), so foam and water cannot disagree.*

| | as built |
|---|---|
| who | a vehicle whose kit is a boat (`/Vehicles/Boats/`, types 124–127) · a person HROT marks swimming (not seated) |
| shape | a 40 × 14 unit grid, u along (0 at the BOW - ⚠ user: "it should start on the front"; the churn from the stern, `SternU`), v across; boat: length = hull × (1.2 + 0.25 × speed), 6–90 m, width 0.72 × length (the Kelvin wedge); swimmer 3.5 × 1.4 m |
| strength | boat: speed / 7 m/s; swimmer: speed / 0.7 × 0.45; eased (1.5 / s) - none below ~0.05 m/s |
| height | the still level + the waves (material, + 8 cm): a swimmer's = his z minus `HrotWaves::Wave` there (HROT's z is the surface at his point); ⚠ a HULL's z is its float over four samples, so its still level is its z averaged over ~6 s (measured live: the point formula sank half the foam) |
| material | translucent: the V's two arms + the churn behind the stern, fading along u, broken up by the Water plugin's foam texture (world-anchored); white with a little emissive |
| ⚠ limits | a rigid V: it does not curve with a turn and does not persist (step 2 would paint a fading foam map); the material always applies the waves (a river with a sea state set would lift it - not met yet) |

✅ Live (`ig-boat-wake`, local: a speedboat at 8 m/s across coast's bay, a swimmer ashore; 0.6 m sea): the V seen from above and the side, the swimmer's short trail.

## ⭐ U-45 Splashes — a round or a blast into water *(unreal-ig, `2026-12-21`; build-state: BUILT, live ✅ `ig-stech-splash` — backend CE-3769 sends Water)*

🔒 User `2026-12-21`: *"And splash particle effect when a bullet hits the water surface?"*

```mermaid
graph LR
  B["HROT BallisticsSystem"] -->|"CE-3769: the Entry impact AT WaterSurface.HeightAt, Surface Water; the round stops 1 m under"| E["Effect / Impact (DPS)"]
  E -->|"Surface Water"| W["UHrotDpsWorld::OnEffect"]
  W --> R["UHrotShotRenderer::AddSplash: spray thrown up, falling to the water; a ring of mist"]
  E -->|"Impact, Surface Water"| I["UHrotDpsWorld::OnImpact: no stone chips, no hard hit sound"]
```

*What the picture shows: the splash hangs on HROT's surface value alone — the IG never compares HROT's point with its own water.*

✅ Live (`ig-stech-splash`, local: a hostile speedboat's crew swims for the bank under three Blue riflemen's fire): spray columns around the swimmers and the boat; a grenade sets the boat burning.

| | as built |
|---|---|
| look | 7 spray clusters thrown up (peak ≈ 0.5 + 1.1 × size m: a rifle round ~1 m, a mortar ~9 m), sinking back, never below the water; 8 mist puffs spreading on it — the shot renderer's puffs (one instanced mesh, the dust puff's cost) |
| a bigger blast | the splash, then its own fire and sound above it |
| ⚠ sound | the library has no water hit — a water impact is silent for now |
| HROT | asked in [NOTE_UnrealIg_To_Backend_Rounds_Into_Water](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Rounds_Into_Water.md) (CE-12034), built by backend CE-3769 |

## ⭐ U-46 Climbing out of a trench — tuned in an Unreal lab, its path handed to HROT *(unreal-ig, `2026-12-22`; build-state: BUILT in the IG, HROT ⏳ CE-12036)*

🔒 User `2026-12-22` (phased stills): *"when climbing he is not animated at all (frozen posture) and just gets dragged along the trench wall up - then
weirdly rotates and then weirdly gets dragged prone"* → *"final-phase-of-climb-up-over-rim-to-crouch.fbx is even better - ends up in crouch"* →
*"what about developing the whole movement in unreal and then simply tell HROT how to move the character"* → *"show just the trench model and animation
completely without HROT - much easier to iterate"* → *"ok looks good"*.

```mermaid
graph LR
  FBX["the user's Mixamo edit (Downloads)"] --> IMP["hrot_mixamo → hrot_retarget → hrot_person_kit: role Cross.RimCrouch"]
  IMP --> LAB["/Game/Maps/TrenchLab (hrot_trenchlab.py): HROT's V trench as one mesh, the soldier, LS_TrenchOut in Sequencer"]
  LAB -->|"the user tunes: clip, root offset"| PTS["timed points: hips from the lip, hips and head over the floor (11 rows, 2.87 s)"]
  PTS -->|"NOTE CE-12036"| HROT["HROT LinkTraversals.At / the Climb profile"]
  HROT -->|"From · To · Start · Duration (DPS)"| IG["UHrotDpsWorld::ApplyPerson: the clip anchored at the drawn lip"]
  IMP --> IG
```

*What the picture shows: the animation is authored ONCE, in the lab, on HROT's own trench numbers - the client plays it and HROT gets its path from
the same clip, so the drawn climb and the simulated one cannot drift apart.*

| | as built |
|---|---|
| the lab | `scripts/unreal/hrot_trenchlab.py` + a job (trench numbers, stand, clips, root keys): HROT's V (VT-1 / VT-2: floor 1.5 m under the ground, the wall 0.625 → 1.0 m off the centre line) as one mesh (`HrotTerrain.BuildMesh`), the US soldier (his LEADER mesh driven in single-node mode - ⚠ his own Anim BP ignores Sequencer; ⚠ held still: a Character falls in Play), `LS_TrenchOut` with the clip and a transform track; the editor stays open for the user |
| the clip | `Cross.RimCrouch` (RTG_Rim_To_Crouch, 2.87 s): authored on a 2.45 m wall ⇒ its ROOT sits 2.45 m under the top and 0.07 m past the lip (the user: "10 cm farther from the wall") - hands start on the rim, it ends crouched on the ground, for any depth |
| live | HROT's crossing time plays it over the first 85 %; the last 15 % slides the crouch to HROT's `To` until HROT takes the clip's path (CE-12036); facing the wall; the drawn lip found by walking From→To on the drawn ground to within 3 cm of the top (⚠ under a V trench the landscape is cut deep: the floor is HROT's From) |
| fallback | no `Cross.RimCrouch` in a kit ⇒ the step-out clip (`Cross.TrenchOut` = Mixamo "Climbing (2)") at the wall, then the prone crawl |
| ⚠ live `2026-12-22` (user: "he suddenly teleports to deep inside the trench wall (just backpack visible)", "teleports few meters above and then falls") | measured (a per-frame log of his hips / head against the lip): ① the actor was placed at the clip's root, not his feet + MeshZ (0.9 m low); ② the person's clips play IN PLACE, so his hips stayed where the root was - in the wall; ③ the next pose BLENDED in from the clip, whose root sits 2.45 m under the top (the hips 2.74 m over his feet for ~0.1 s). ⭐ now: his hips at HROT's own position (HROT follows the clip's path since CE-12036), only the height anchored to the top; no blend in or out of the clip. ✅ re-filmed: hips 91 → 37 cm short of the lip, then 36 cm past it; 51 → 190 cm over the floor - the lab's numbers; ⚠ the pose lags the actor 2-3 frames after the crossing ends ⇒ he stays where the climb last drew him while his drawn hips are > 1.5 m over his feet (only the clip does that), and moves to HROT's point in the frame they drop. 📐 re-filmed: 108 of 110 frames after the end at the normal 81 cm; ⏳ a 2-frame step remains (the measured pose is a frame old) |
| ⛔ unchanged | getting IN (user: "the jump in looks quite good") |
| ⭐ U-46 c, the blends `2026-12-22` (user: "on top where soldier ends up in crouched position he then immediately switch to standing upright pose ... can you blend the poses? same at the beginning ... suddenly teleports close to the wall") | the climb's start and end are CROSSFADES the client DRIVES (`UHrotPersonState::BaseBlendForced` / `BaseBlendFrom`): 0.35 s in, 0.5 s out, eased, on the real clock; the actor glides from where he was drawn to the clip's anchor (in) and from the crouch's place to HROT's point (out) by the weight the pose on screen was last given, so the fading pose is never drawn at the other pose's anchor (2.45 m apart). ⛔ SUPERSEDES "no blend in" and the end hold (pelvis > 1.5 m ⇒ stay). 📐 measured: a self-run crossfade was restarted by HROT's idle → walk a few frames after the climb, dropping the crouch (the walking body drawn 2 m under the top) ⇒ the from-pose is held through any clip change; a once-clip fading out holds its last frame (it wrapped to the hanging start) |
| also found | ⚠ city-battle (user: "a lot of grass underground"): HROT's band landscape lies sunk under the core and grew the engine's landscape grass - `hrot_look.py` `ground_clip` now cuts the grass weight with the same keep as the surface (city-battle rebuilt; every U-29 level takes it on its next ground-material rebuild) |

## ⭐ U-47 Combat robots — the gun robot and the kamikaze robot on one rover body *(unreal-ig, `2026-12-22`, CE-13073; build-state: BUILT)*

🔒 User `2026-12-22`: *"yes please draw the robots"* — HROT's [NOTE_Backend_To_Ui_UnrealIg_Robots_Built](../../blueprints/batches/NOTE_Backend_To_Ui_UnrealIg_Robots_Built.md)
(CE-13067) and [DESIGN_Combat_Ugv](../modern-front/DESIGN_Combat_Ugv.md) §10 task 7.

```mermaid
graph LR
  R129["HROT 129 Ugv_Gun · DIS 1.1.0.50.200"] -->|"KitsByDis 1.1.0.50 (land, unmanned)"| KIT["DA_Ugv_Rover (hrot_ugv_kit.py)"]
  R130["HROT 130 Ugv_Kamikaze · DIS 1.1.0.50.201"] --> KIT
  MG["HROT 627 WeaponSystem_UgvMg · DIS 1.1.0.42.3.1 (its own entity, ring seat 0)"] -->|"the existing weapon-system path"| GUN["SM_HrotRoofMg on the carrier's roof, turned by the MG's own TurretYaw / GunPitch (GunOnCarrier)"]
  GUN -->|"carrier DIS land 50 ⇒ x1 (1.08 m), not x1.5"| KIT
```

*What the picture shows: nothing new is a robot class - one body kit keyed by the DIS category both robots share, and the gun is the same mounted-gun
entity every RWS ring already is.*

| | as built |
|---|---|
| the body | the Fab *Military Robotic Rover* (six wheels, 2.60 × 1.85 × 2.01 m with its mast) turned so its sensor mast leads and scaled to HROT's 1.5 m (×0.576 ⇒ 1.07 m wide, 1.16 m to the mast top); every number in `scripts/unreal/hrot_ugv_kit.py` |
| the gun | the MG entity, drawn by `GunOnCarrier` like the HMMWV's RWS: on the drawn roof, aimed by HROT's lay; on a land-unmanned carrier at ×1 (a PKT / M240 class gun) |
| the kamikaze | the same body; its charge is HROT's concealed cargo (not drawn) until it bursts — the burst is HROT's detonation, drawn as every explosion |
| ⚠ not the real one | HROT's robots are TRACKED; the only robot model we have runs on wheels — a stand-in until a tracked body is found |
| live | ✅ pictured `2026-12-22` on a local `ig-ugv` (HROT-live, city-battle): both robots driving north, the gun robot firing at a Red rifleman (tracers). 📐 HROT seats the MG 0.8 m up and its pintle pivots 0.3 m above (1.1 m) - the drawn deck is ~0.6 m, so a pedestal fills the gap (drawing only). ⚠ the rover mast was first taken for the roof (the gun on the mast top) ⇒ a robot's gun keeps HROT's pivot |

## ⭐ U-48 A possessed jet — the camera in step, its cannon's stream from its gun, a whole MiG-29 *(unreal-ig, `2026-12-22`; build-state: BUILT, live ⏳)*

🔒 User `2026-12-22`: *"the aircraft model. Jumping around a little bit, not in sync with camera … the tracers, when I fire the cannon of the aircraft, are drawn
somewhat from the behind of the aircraft … one of the jet aircraft is missing its left wing."*

```mermaid
sequenceDiagram
  participant TO as Tickables (UHrotDpsWorld::Tick)
  participant CM as UpdateCameraManager (LevelTick.cpp:1847)
  participant PU as TG_PostUpdateWork (LevelTick.cpp:1877)
  TO->>TO: Place every body at PlacedReal (PoseAt)
  CM->>CM: AHrotDpsCamera::CalcCamera - the camera carried by its unit's move since it was placed (CarryId / CarryAtM)
  CM-->>CM: the frame's view CACHED here
  PU->>PU: AHrotDpsCamera::Tick - input, PlacePlayer / PlaceFollow on PoseNow (= PlacedReal), NoteCarry
```

*What the picture shows: the camera pawn places the camera AFTER the engine has cached the view, so without the carry the view was always the frame before
while the bodies were this frame's — `v × frame time` (4 m at 250 m/s, 60 fps), changing with each frame's length. A slow helicopter hid it.*

| | as built |
|---|---|
| the jitter | `PoseNow` answers at the time the bodies were placed (`PlacedReal`, was a fresh `RealNow()` a few ms later: 25 cm per ms at 250 m/s); `CalcCamera` carries the camera by its unit's move inside the camera cache (Player and Follow) |
| the cannon's stream | `FStream.Carry`: a mounted gun's drawn tip rides its carrier's actor (1); no drawn gun ⇒ HROT's muzzle point in the shooter's body frame AT THE SHOT (its track run back / on to the shot's time), drawn on its pose now (2). Was a fixed world point: a jet left it ~90 m behind over the stream's 0.35 s |
| the MiG-29 | `DA_Air_F22` (was `DA_Air_Typhoon` — U-17e had measured that vendor FBX broken: one wing, its stores in the air). The F-16 and F-22 were pictured whole from above (`hrot_vehiclelab.py`) |
| rails | `Hrot.Dps.LiveFix.*` 9/9 (the Aircraft rail's MiG-29 row moved to the F-22; its dragon row read the stale `20.99` since CE-6557 — now the generated constant) |

## ⭐ U-49 Moving buildings and airborne descent *(unreal-ig, `2026-12-22`, CE-12039; build-state: BUILDING — as-built below the decisions)*

Contracts: gateway DD-046 (moving buildings, [NOTE](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Moving_Buildings.md), CE-11133) and DD-047
(descent, [NOTE](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Paratroopers_Fast_Rope_Ejection.md), CE-11134). ⚠ first: the client's DPS code
predates both (no `AboardVehicleId` / `DescentKind` in `DpsTopics.h`) ⇒ regenerate from gateway `main` `2c4061e`.

| decided | by the user, `2026-12-22` |
|---|---|
| canopies, ropes, the ejection seat | ⭐ generated by us (no parachute model exists): round (~10 m, gores, lines, risers), ram-air (8.5 × 3.4 m, cells), each with a fallen sheet; opening = HROT's formula scaling the canopy, collapse = a crossfade to the fallen sheet; ⛔ no cloth simulation (not the same on every channel) |
| poses | the user's Mixamo clips *Hanging (parachute)*, *Hanging (rope)*, *Sitting Idle*; hand-posed bones only where no clip fits (tuck, flare, arch until a clip arrives) |
| the ejected pilot | 🔒 *"use the sitting-idle animation (… one frame is enough) as the ejected pilot does not need to raise hands - he does not steer his parachute (… round parachute) - different from normal paratrooper using ram air canopy"* ⇒ one held frame of *Sitting Idle* in the seat and under the round canopy; the raised-hands hang is for the ram-air jumper |
| the C-130 | 🔒 *"c130 without interior is what fits - we can render inner floor ourself; we will need the ramp"* · *"should c130 have side walls? i guess there are none … not sure if anything actually needs rendering besides the ramp - maybe the cargo floor"* · *"i do not have any other c130 model; so let's tell hrot where to put ramp hinges and the floor to match our model"* ⇒ the Fab AC-130 stays: we lower it 1.15 m and raise its main tyres into the belly (they hung 1.15 m low; measured), flip it nose onto +X if the asset still has it at −X (measured: props and cockpit at −X), put the proposed CG at the actor origin + 4.4 m; we draw ONLY the ramp and the cargo floor (+ stair, flight deck floor), no walls; the skin two-sided. HROT asked to match ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md), CE-12040). ⛔ SUPERSEDED: the inside lining and "a realistic model is wanted" |
| the C-130 model *(later the same day)* | 🔒 *"I found probably much more realistic model of C130 … We will use this one"* · *"The model is freely usable."* ⇒ a low-poly Blockbench glTF at 2× its units: 29.7 m long, 38.8 m span, a 4.24 × 3.6 m fuselage, the belly 0.88 m up, the gear separate with a retract animation; HROT asked to fit it ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_C130_New_Model.md), CE-12042, supersedes CE-12040). ⛔ SUPERSEDED: the Fab AC-130 kit (cut, lowered, flipped) |
| a breached vehicle wall | 🔒 *"scorched hole mark on the hull is ok for now … would likely lead to destruction of the whole plane so no hole simulation necessary"* ⇒ a decal at `Centre` / `Normal` |
| men standing aboard | attached under the vehicle actor at `AboardLocal` / `AboardYaw` (the seated riders' mechanism) |


**As built** *(`2026-12-22`; ⏳ not yet seen live)*

```mermaid
graph TD
    PS[DPS PersonState: Aboard*, Descent*] --> OPS[UHrotDpsWorld::OnPersonState]
    VL[DPS VehicleLook: Layout, RopesOut, RopeAnchors, Openings] --> OVL[OnVehicleLook]
    BP[DPS BuildingPanels key terrain/frame/template] --> OBP[OnBuildingPanels: frame keys bump LayoutVersion, never the world builder]
    T[UHrotDpsWorld::Tick, every frame] --> PL[Place: a man aboard = the vehicle's PoseAt x AboardLocal]
    T --> TL[TickLayouts: once per layout version - not-merged walkables and panels, a mesh under the vehicle actor]
    T --> TD[TickDescent: canopy / fallen sheet / seat on the man; ropes and coils on the helicopter]
    OPS --> LK[HrotDpsPeople::Look: Descent.* roles, before crossings and swimming]
    OVL --> AV[AHrotVehicle::SetOpen - the FIRST opening drives the hinged parts; SetFlight hides bGear parts]
```
*What the picture shows: nothing new is scheduled - all three new passes ride the client's one Tick, and a layout never reaches TickParts (the
world's buildings), which would have drawn the C-130's floor at the map origin.*

| piece | as built |
|---|---|
| men aboard | `FEnt.AboardVehicleId / AboardLocal / AboardYaw`; `Place` draws him at `PoseAt(vehicle) x Local`, heading + AboardYaw - one smoothing |
| layouts | `FPanelIn / FWalkIn.bMerged`; `TickLayouts` builds once per `LayoutVersion`: floors face up, unmerged walls both faces (no openings cut), dark grey, no collision; placed at the inverse of the actor's model offsets (MeshYaw, MeshZ, the CG drop) |
| hinged parts | follow opening 0, else the lowest id (the C-130's ramp is opening 1) |
| landing gear (CE-13145) | `FHrotVehiclePart.bGear`: hidden while flying (`VehicleLook.Airborne`); kit job `"gear": true` |
| the C-130 kit | the Fab AC-130 cut (`hrot_mesh_cut.py`) into body, main gear, nose gear, ramp (`/Game/Hrot/Vehicles/C130`); nose onto +X (📐 it flew tail-first: props and cockpit at -X), the proposed CG over the origin, lowered 1.15 m with the main tyres raised 1.15 m (they hung that low), the ramp hinged at the belly's upsweep, 33° down |
| descent poses | `Descent.Rope` / `Hang` / `Seated` = the user's Mixamo *Hanging (rope)*, *Hanging (parachute)*, *Sitting Idle* (`hrot_person_kit.py`); `Arch`, `Flare` fall back to `Hang`, `Tuck`, `Roll` to the crouch, `SitOut` to `Seated` (a held frame) |
| canopies, seat, ropes | `hrot_parachutes.py` (OBJ) → `hrot_parachute_assets.py` (`/Game/Hrot/Airborne`, flat paint, fabric and lines two-sided); `TickDescent` runs the guide's three formulas: the canopy at his shoulders in his body frame scaled (opening, opening, 1), sinking with the collapse, the fallen sheet from collapse 0.5; the seat while Ejection + Exit; a rope per anchor down to the first static surface, the coil when ≥ 0.2 m is spare. ⏳ the seat's rocket flame, the empty seat tumbling (optional) |
| ⏳ | pictures of each; the descent vectors (`descent-vectors-v1.json`) not yet run against our port |

## ⭐ U-57 The client's free camera starts at the scenario's saved camera *(unreal-ig, `2026-12-26`; build-state: BUILT, live ✅ `nv-carrier-heli-return-she-is-MOORED`)*

🔒 User: *"Can we position the initial camera to what hrot is (hopefully) publishing as map camera?"* · then: *"It should not depend on what camera hrot is
switched to. Hrot saves the initial camera location to scenario and this is the starting location for unreals camera when starting in its free flight mode"*.
⭐ Answers [`NOTE_Ui_To_UnrealIg_Scenario_Initial_Camera.md`](../../blueprints/batches/NOTE_Ui_To_UnrealIg_Scenario_Initial_Camera.md) (ui, `2026-12-22`) ask ①; its ask ② (how the gateway keys it) needs nothing: the client keys on the TKB type.

| decision | why |
|---|---|
| ⭐ the free camera starts at HROT's **Map Camera entity** (TKB **7201**, "the view the scenario opens in", R-260, `DESIGN_Map_3D_Mode.md` §3.12): its `SimTransform` eye, body +X the look, +Z up - once (`AHrotDpsCamera::TakeStationViewOnce` → `UHrotDpsWorld::MapCameraNow`) | it is saved with the scenario by the node that saves it, and the gateway sends it as an ordinary entity: ⛔ no new wire, no DIS type (the client already reads `Entity.TypeId` = the TKB type) |
| ⭐ never drawn (`SpawnIfReady` skips 7201) | a view, not a body - HROT draws none either (`EntityBodyLayer3D.cs:2467`) |
| ⭐ the field of view stays the client's own | the entity carries no lens |
| ⭐ no saved camera ⇒ the level's start; the client stops waiting 5 s after the first entity (`MapCameraWaitSeconds`) | 📐 25 of 660 committed scenarios carry one (the note) |
| ⭐ skipped when the command line places the camera (`HrotIgView=`, `HrotIgFollow=`, `-HrotIgDirector`) or the user has already flown | an explicit camera wins |

📐 Live (`nv-carrier-heli-return-she-is-MOORED`, saved camera (926.67, −36.94, 2639.56) m looking straight down): the client logged *"started at the scenario's saved camera X=92666.669 Y=3693.701 Z=263955.591, looking P=-89.897"* = the saved eye, y flipped; 12 entities, 11 drawn (the camera is not).

⛔ **SUPERSEDED (same day):** the first build (`a0be99a13c`) took the first `DPS_View` sample (HROT's live map camera, `CameraSuggestions.Write`) - that is
whatever HROT's map shows at that moment, and HROT writes it only while its map is 3-D (`MapViewModeLayer.cs:82`; the editor starts 2-D). V's director
mode still follows `DPS_View`.

## ⭐ U-56 The harbour demo drawn — standing guns, the Damen's gangway, white water, the sea drones' wakes *(unreal-ig, `2026-12-26`; build-state: BUILT, live ✅ `usv-harbour-attack`; HrotUnreal `b77d664`, `9898cc1`)*

🔒 User, after watching `usv-harbour-attack` (acro's [demo design](https://github.com/pjanec/HROT/blob/acro/docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md)): *"ramp from damen to quay not shown.
static guns (MG on damen and some other on quay) not rendered as the models with tripod/stand i provided … no wake after the magura boats when they move.
ram boat burst happened, ordinary ground burst, water burst would be nice."* — then, on the result: *"nice!"*.
Note to acro: [NOTE_UnrealIg_To_Acro_M2_And_Zu23_Standing_Guns](../../blueprints/batches/NOTE_UnrealIg_To_Acro_M2_And_Zu23_Standing_Guns.md).

```mermaid
graph LR
  WS["HROT weapon system (DIS land 42/43): 600 M2 · 615 ZU-23"] --> D{"1 s after first seen: another vehicle (not a person, not a standing gun) within 4 m 2D?"}
  D -->|"no ⇒ bStanding"| SK["StandingKitsByType: Weapons/DA_Ws_HmgM2Tripod · DA_Ws_Zu23 (turret = traverse, gun = elevation, crew seats)"]
  D -->|"yes"| RM["the roof MG (SM_HrotRoofMg) via GunOnCarrier - as before"]
  EX["HROT Explosion, Surface = Water, a Mortar / TankHE look"] --> WB["AddWaterBurst: dome · column leaning AwayFromHull · smoke · fall-back · foam ring"]
  EX --> FL["ExplodeWith(bScorch = false): flash + sound only"]
  O0["HROT opening 0 of 163 Damen LSV"] --> GW["kit part Gangway: openAngle 112° about its port hinge (U-39 hinged part)"]
  MT["144 / 145 / 161 / 162 Magura · 146 Sea Baby"] --> KB["KitsByType ⇒ NC/DA_Usv_* · Boats/DA_Usv_SeaBaby"] --> IB["IsBoat ⇒ the U-44 wake"]
```

*What the picture shows: the one new decision is the standing test - everything else routes an existing HROT value into an existing mechanism (the U-39
hinged part, the U-44 wake, the U-45 splash's place in `OnEffect`).*

| decision | why |
|---|---|
| ⭐ a weapon system is STANDING when no vehicle stands within 4 m 2D — decided ONCE, 1 s after it first appears (`HrotDpsWorld.cpp:2069-2085`; `KitFor` :2046) | 📐 an HMMWV's M2 is type 600 too, so the type cannot decide; the gateway's `Entity.ParentId` is not a mount link. The second's wait lets the carrier arrive first (`DeferredSpawns`); deciding once keeps a gun from swapping models as a vehicle drives past |
| ⭐ the standing kits are ordinary weapon kits (U-54): turret = traverse, gun = elevation, crew on seats | M2 (Ilshat52, CC-BY): ring (0,0,0.96), trunnion (0,0,1.27), gunner STANDING at the grips; ZU-23-2 (LuckySkink9661, CC-BY): ring (−0.20,0,0.45), trunnion (−0.25,0,0.97), two seated gunners turning with the mount — every number in the note |
| ⭐ the Damen's gangway is opening 0 as a kit part (HROT: hinge (0, +5.06, +3.7) m, 5.0 × 1.5 m, progress 1 = 112°) | ⛔ no new code: `AHrotVehicle::ApplyState` turns a part with an `OpenAngle` by the opening (U-39) |
| ⭐ a large burst on the WATER is white water (`AddWaterBurst`, `HrotShotRenderer.cpp:164`), and the explosion keeps only its flash and sound (`bScorch` false, no fireball) | the ground burst's dirt and scorch decal on a water sheet read as a land hit. The column leans away from a ship's hull within 25 m (`AwayFromHull` :1053) - the blast vents outward. Rifle rounds and grenades keep U-45's splash |
| ⭐ `IsBoat` = a kit under `/Vehicles/Boats/` OR named `/DA_Usv_` (`:3404`) | the sea drones' kits are under `NC/` (CC-BY-NC models, U-50) - the folder test missed them, so they had no wake |

| ✅ live `2026-12-26` (HROT-live at acro `e65d532e19`) | log: 1004 (615), 1005 / 1006 (600) *"standing on its own - its standing kit"*; the gangway lowered to the quay; wakes behind the Maguras; the ram boat's burst as white water. User: *"nice!"* |
|---|---|
| ⚠ HROT, not fixed here | the editor shut down once and hung once with its window shown (main thread in native frames, 0 CPU, the debug port queued); hidden (`-HideHrot`) it ran twice - reported in the note |
| ⏳ | acro: does HROT seat the M2 gunner standing; the gun-on-carrier kits (U-54's 600 / 601 / 602 / 608 still the roof MG on a vehicle); the damaged ship (CE-19034: smoke, settling, list as HROT states); the filmed run (CE-19035) |

## ⭐ U-104 From the second showcase round (`2027-01-02`) — the IG's queue *(unreal-ig; build-state: A–E, K, M, N, O, P, Q BUILT — lab ✅ (A C D E B O P), tests 49/49; live ⏳; F G H I J L open)*

The user watched buffalo, traffic-stop, weapon-in-view, window-rescue and street-fight live (recordings kept: see the coordinator notes of the day). HROT's findings went to the coordinator; these are the IG's.

| | the user saw | cause (measured) | fix |
|---|---|---|---|
| A | the Bell H-13 drawn as a fighter jet | type 430 missing from the type-to-kit table ⇒ the Air fallback F-16D | `{430, NC/DA_Air_BellH13}` (in the source) |
| B | a surrendering woman holds her purse over her head | the outfit's hand props were hidden only while HROT fills the hands | also while both hands are busy: hands up, cuffed, treating, a sign, a throw, surrender (in the source) |
| C | the firefighters carry a rifle | any mount category but grenade / unknown was taken for a firearm — theirs is `WaterCannon` (`Fire_Hose`) | a firearm is smallarms / machinegun / atgm / rocket; any other category is logged once and holds nothing (in the source) |
| D | the incendiary device drawn as a standing machine gun | a placed charge (every mount grenade, `explosive_charge`) fell to the armed-item look | `IsPlacedCharge`: the IED model for a home-made one (IED / incendiary), else the C4 block, on the ground (in the source) |
| E | "Man with a pistol" drawn as a woman | the IG never read the DPS `Appearance` topic (`Sex`, `AgeClass`, `IsWoman`, `IsChild`, `Seed`) — the crowd body is random | subscribe; the crowd body by sex and age class |
| F | the buffalo's legs — the user (the lab picture): *"the far leg is drawn on top of the near leg"* | ⭐ measured on the component: it RENDERED translucent (blend 2 - the glTF's `alphaMode BLEND`) though the editor read the instance opaque | the instance forced MASKED (`hrot_opaque_animal.py`; depth written, the fur's cut-out kept) — lab ✅ the near leg in front (HrotUnreal `2f43a391`) |
| G | the hands apart on the gun — the user (2027-01-02): *"happening for civilians. The soldier characters look quite good in most cases. Maybe just the left hand of the soldiers is way too high, probably made for holding the Lyra rifle ... showing the point finger up all the time. This is low priority. The hands far from each other for civilians and also for the police who hold the pistol - this is more visually distractive"* | the rifle / pistol clips are the soldier's (Lyra-foregrip) retargets; on the crowd and police bodies the arm lengths differ, so the left hand ends 30+ cm off the gun | ⭐ BUILT (lab-checked from the SIDE, ABOVE and the FRONT - the user: *"from side it looks great, but we do not know how close the hands are together"*): the left arm solved onto the gun each frame (two bones, the clip's elbow plane kept; out of reach it stops short, the elbow bent). **Pistol** (🔒 the user: *"for police this is the most frequent case so lets get it right"*): the support hand MIRRORS the gun hand - its wrist the right wrist mirrored across the gun's vertical plane, its palm and fingers the right hand's mirrored - the two-hand grip on all three police bodies ✅. **Long gun**: the grip 18-32 cm ahead of the pistol grip at the handguard's height (half the barrel was out of reach: 47-55 cm arms against 64-71 cm) - on the handguard from above ✅ (the AK / M4 civilians, the soldier); ⏳ its PALM: the hand keeps its forearm's turn (from the front not under the handguard) - two orientations tried and measured worse (fixed palm-up axes stood the fingers up; the mirrored grip turned palm-up curled the hand beside it) - the wrist must go below-left of the handguard, a pass of its own |
| H | ladder climbing not facing the building (firefighter, crowd body); the carry down slides vertically into the wall | HROT's path is tilted and faces the wall (measured) — the IG's ladder drawing on the non-soldier kits, and the carry ignoring the tilt | lab: the ladder on each kit, the carried pair along the ladder line |
| I | the casualty laid face up, then turning face down | after Carry.LaidDown an incapacitated man lay FACE DOWN when he had first gone down prone or moving | a man laid down by his carrier stays on his back (`HrotDpsPeople.cpp`) — built; live ⏳ |
| J | the police look "pale like a ghost" during get in / out (the mesh crumpled) | every police body HAS its own 30 boarding / seat clips (`Anims_Police*`); the lab (`brd`): the female police body and the PoliceOfficer board the same car looking the SAME - not reproduced with the textures fully streamed | ⏳ likely M (the texture pool ran over budget live: blurred, washed-out bodies) — check live with the 2000 MB pool |
| K | after getting out, a pause and then a ~0.5 m jump to the standing figure | the clip ends where its own root put him, then the IG snaps to HROT's point | ease the clip's last part onto HROT's stand point (no snap) |
| L | the seated officer's hand raised through the seat | seat 0 is the DRIVER's: its clip is the driving pose (hands up on the wheel) - on the female police body distorted like J | follows J |
| M | textures blurred ("STREAMING POOL OVER BUDGET") | `r.Streaming.PoolSize` 1000 (the engine's default); the GPU has 8 GB | 2000 (`DefaultEngine.ini`, HrotUnreal `3871685d`) |
| N | the police silent at an arrest | HROT sends no police utterance (only the military set) | asked of HROT: `Police` · `HandsUp` · `GetDown` · `DropIt` · `UnderArrest` · `StepBack` ([note](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Police_Shouts.md)); the IG plays `police/<kind>_<m\|f>` at the officer by his sex (`hrot_police_lines.ps1`, 36 lines) — in the source |
| O | the fire engine comes without beacons | HROT sent them (type 170 Beacon, mask 0x10); `DA_Truck_FireUral` had no lit lamps | the user: *"the beacons behind the crew compartment on the roof ... one on each side"* — lit lenses ON the model's own blue domes (measured on its doors: the crew cab x 0..180, roof z ~255), the truck's lamps kept — lab ✅ |
| P | the air ambulance's position / anti-collision lights and beacon, the police and ambulance beacons "too strong" | 80–800 cd over 2.5–6 m painted the ground | the helicopters 12 / 120 cd over 1.2 / 3 m (`hrot_heli_lights.py`); every car kit's Beacon / AntiCollision capped at 120 cd / 3 m (`hrot_dim_beacons.py`) |
| Q | crabs in the city park | U-103 took any ground at beach height for a beach | a SEA is ≥ 0.25 km² of water tiles (a pond / a river: no sea life); a beach is within 25 m of the water — in the source |
| R | the soldiers crouched / prone turn "driven just by yaw" | measured (the lab): the turn clips started only above 30 deg/s - at 20 every stance spun idle | `TurnOnDegPerSec` 12 / off 6: all stances step at 20 and 60 (lab ✅) |
| S | out of the car, "a short pause and then suddenly turning very fast, almost like teleported, 180 degrees" | HROT's heading jumps after the crossing; the IG applied it at once | the drawn body turns at most 300 deg/s from where it faces (`MaxPersonTurnDegPerSec`), the yaw rate for the turn clips is the DRAWN one; the exit eases its heading onto HROT's too — lab: -36 -68 -102 -162 with the turn clip ✅ |
| T | the new rifles fire with no muzzle flash, only its light | U-97's guns have no Muzzle socket: the flash fell back to HROT's point inside the body | the shared socket-less guess (`UHrotWeaponFx::MuzzleTransform`, the barrel = the longest axis) — built, live ⏳ |
| U | the police cruiser's windows dark — the user: *"the front shield and the side windows be transparent ... the rear window can stay"* · *"and the same for the taxi"* | measured: the glass is Mat4 - on the doors only the windows, on the body also the lamps and the rear window | `hrot_car_glass.py`: the body's windscreen (48 faces) + rear side windows (24) split into a Glass slot, re-imported (the same bounds), Glass and the doors' Mat4 -> `M_HrotVehicleGlass`; the rear window, lamps, beacons kept — lab ✅ the seated men seen through the windscreen and side windows of both |
| V | *"I also have never seen a garage door opening and closing and car driving in and out"* | measured: HROT built it (CE-13292, `lc-garage-drive` 5/5, a car out of house-garage-1 and back); the IG draws a Garage door rolling up (U-71, kind from the terrain's index); living-town's index has 7 garage doors (house-garage-1/2, the fire-station bays, police / hospital / news bays); `demo-city-green` (the showcases) has none of any kind (507 doors, no kinds - OSM) | ⏳ demonstrate: `lc-garage-drive` on `living_town_look` (unattended with pictures, or with the user) |
| V2 | the gateway's answer (DD-054, T-127, R-195; main `179015a`) | P-1 BUILT: `BuildingOpening.DoorKind` (Single 0 · Double 1 · Garage 2) on DPS `BuildingPanels` - the SCENARIO buildings (DD-044: the underground garage, the tank-through-garage houses) carried no kind, so their garage doors would swing; the terrain's buildings keep theirs from the index. P-2 (the smoke phase, `FireSpot.SmokeSeconds` + the gather keeping a smoking spot listed - measured: it lists only burning ones) waits on HROT CE-13496 | ⏳ at the next full update (dps_gen + the gateway repackaged TOGETHER - a mismatch drops the topic): `OnBuildingPanels` reads `DoorKind` into its doors' `Kind` (U-71 draws 2 as the roll-up) |
| W | the fire after it is put out: *"we should leave the smoke there for some time"*; R-4486 (the user): *"that smoke should be a state in the component that is holding the fire information"* | HROT adds one field per fire spot (CE-13496, lean `SmokeSeconds`) | ⏳ the gateway asked (main `b9c2dae`); then the IG draws BURNING (flames by Intensity) · SMOKING (no flames, grey-white smoke thinning) · GONE from the spot alone |
| X | the dolphin and the shark (NOTE_Coordinator_To_UnrealIg_Sea_Animal_Types) | HROT types 719 / 720 (DIS 3.4.0.200.230 / 231), new `AnimalState.Mode` 7 porpoising · 8 riding a bow · 9 curious · 10… | ⏳ import the two models (the user's shark CC-BY, dolphin NC), route by type, swim / leap / pitch / roll |
| Y | household cars, the car park's ramp and deck, the underground garage (NOTE_Coordinator_To_UnrealIg_Garages_How_And_Where) | living-town (its index already has the 7 Garage doors); the car park a ramp to a covered deck; the underground garage a scenario-placed ground feature (`pl-underground`) | ⏳ check the look level has the car park's ramp / deck and draw the underground feature |
| Z | a dispatch radio — the user: *"hear some simulated communication ... that the HQ is receiving a phone call, that the HQ is sending a police or ambulance or helicopter or fire crew ... it's not immediately obvious what is happening"* | only the squads' radio exists on the wire (DD-026), muted for civil speakers (U-90) | ⏳ asked HROT for dispatch events ([note](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Dispatch_Radio.md)); the IG: a phrase bank (offline voices) joined into sentences under a radio filter, the scenario's radio channel |

## ⭐ U-103 Ambient sea and beach life around the view — IG-only *(unreal-ig, `2027-01-02`; build-state: BUILT — lab ✅, live ⏳)*

> 🔒 **User:** *"the fish130 - please break into individual animated models, please create randomly around the camera in the sea/beach - one hrot type for
> small fish, octopus, crab, tortoise etc, once placed and until camera flies it moves like a fish (unreal visual only, no hrot involved)"*.
> ⇒ decoration, like the soundscape's birds: **never on the wire, never recorded, no HROT type**. HROT still owns the animals that ACT (the shark, the
> dolphin — `NOTE_UnrealIg_To_Coordinator_Sea_Animals_Shark_Dolphin`).

| piece | how (measured `2027-01-02`) |
|---|---|
| the pack | "Fish (130)" (MATICS 0456, CC-BY 4.0): 130 species in one scene, rigid parts moved by node animation, one 4 s take, colour in VERTEX colours (no textures, "unlit" materials) |
| split | `scripts/unreal/gltf_split_species.py`: per species a SKINNED glTF — every node a joint, each part bound 100 % to its node, rest bounds centred. ⚠ imported unsplit / unskinned, Interchange made a skeletal mesh PER PART and every part a static mesh |
| import | `scripts/unreal/hrot_sea_species_import.py` → `/Game/Hrot/Animals/Sea/<S>/<S>/SkeletalMeshes/<S>` + `<S>_Anim` (130 / 130, 0 errors) |
| material | `scripts/unreal/hrot_sea_material.py`: `M_HrotSeaLife` (lit, base = vertex colour) / `…Glow` (+ emission, the pack's `Mat_Emissive` slots) — Interchange's material rendered every species white |
| kinds | `HrotSea::KindOf(species number)`: Reef · School · Big · Shark · Ray · Eel · Deep · Crawler · Cephalopod; fresh-water species and snails = None (not placed) — 90 species in 9 kinds |
| habitat | `KindsAt(depth)`: the beach (−1.5 … 0.3 m) crabs only; reef < 15 m; school > 2 m; big game and sharks > 6 m; deep > 40 m; crawlers / octopus on the bottom |
| water | the soundscape's sea level (`UHrotSoundscape::SeaLevel`) + the `_Water_` tiles' XY boxes (a seabed below the sea with no tile over it is dry lowland) + a trace to the ground |
| life | ≤ 40 within 45 m (kept to 65 m, then recycled); real length per kind (the pack is all ~1 m); wander: a new heading every 3–8 s, turning ≤ 35°/s, turning back at its habitat's edge; schools of ~9 |
| lab | `HROT_SEA_NEAR=<m>` spawns within that range (a picture judges only what is near); `beach_yard_look`: the species coloured, a ray / eel / damsels / tang seen swimming |

```mermaid
classDiagram
  class UHrotSeaLife {
    <<NEW HrotDps tickable world subsystem>>
    +Tick(dt)
    -Catalogue()
    -ScanTiles()
    -Spawn(at, kind)
    -Move(creature, dt)
  }
  class UHrotSoundscape {
    <<existing HrotTerrain HrotSoundscape.h>>
    +SeaLevel(outZ) bool
  }
  class UHrotShotRenderer {
    <<existing HrotTerrain>>
    +ViewLocation() FVector
  }
  class HrotSea {
    <<namespace HrotSeaLife.h>>
    +KindOf(number) EKind
    +KindsAt(depthM, kinds, weights)
  }
  UHrotSeaLife ..> UHrotSoundscape : the sea level
  UHrotSeaLife ..> UHrotShotRenderer : the view
  UHrotSeaLife ..> HrotSea : kind / habitat
```
*Caption: the only new box is the subsystem; it reads two existing ones and nothing reads it — HROT's entities never see it.*

```mermaid
sequenceDiagram
  participant W as World tick (game / PIE)
  participant L as UHrotSeaLife
  W->>L: Tick(dt)
  L->>L: no sea level or no water tile ⇒ return
  L->>L: each creature: beyond 65 m ⇒ destroy, else Move (heading, habitat edge, depth)
  L->>L: every 0.2 s, < 40 alive: 4 random points 16–45 m ⇒ trace ground ⇒ KindsAt ⇒ Spawn (a species of the kind at random)
```
*Caption: the whole per-frame life cycle — the tick is the engine's, no HROT call or sample is involved.*

## ⭐ U-102 From the showcase round: seats by the type, weapon items, seated crowd bodies, boarding tolerance *(unreal-ig, `2027-01-02`; build-state: BUILT — lab ✅ except ⏳ rows)*

| the user saw (live) | cause (measured) | built |
|---|---|---|
| shoplifter: the officer on the prisoner's seat; in the review *"sometimes there was prisoner, sometimes the policeman driver sitting on the rear seat - seems like client has its own memory"* | U-99 chose the drawn seat from a REMEMBERED entry crossing — not rebuilt on a seek | the type's own seat points (`CarrierDefDto.Seats`, `TypeSeats`): HROT's seat N is drawn on the kit seat nearest its point — from the type alone, the same after any seek; the remembered point only when a type has none |
| street-robbery: *"a machine gun floating above his head while he was holding a pistol"* | the pistol is an ITEM entity (TKB 617 "Pistol (pick-up)", DIS fixed gun, a gunner seat, mount `Appearance.Look "Pistol"`) — drawn as the standing roof MG | a weapon item whose mount's Look is a hand weapon is drawn as its gun (by its WeaponType, else the 9 mm) lying on its side; hidden while its seat is taken (held). Lab ✅ |
| noticing / the H-13 lab: a seated crowd civilian lying across the seat (*"strongly oriented"*; the lab: tilted 79°) | ⭐ measured: she played the SOLDIER's clip (`skel clip SK_US_Soldier_Base_Skeleton mesh SK_Base`, the root rolled 180°) — `OwnClip` refused the crowd's own copy (on `metahuman_base_skel`, COMPATIBLE with `SK_Base`, not the same) | `OwnClip` accepts a compatible skeleton's copy. Lab ✅ (no tilt) |
| noticing: the prisoner drawn into the cruiser with no clip | HROT's seat point 0.70 m off the car's own row (allowed 0.5) | an own row accepted to 1.2 m, moved to HROT's seat point (as a borrowed row) |
| street-fight: *"i think i could not see any fight"* | no punch was drawn; nothing said whether a Strike came | every Strike received is logged (HROT sent none that run: the fighters only argued — to the coordinator) |
| ⏳ patrol-notices: the paramedic *"appeared"* inside the ambulance | its REAR doors (openings 0 / 1) have no boarding row | open — the fire truck's climb row turned to face the rear door; needs its own lab |
| ⏳ the EC 135: the paramedic's legs through the hull | the cabin seat's height for the Mixamo bodies | open |

## ⭐ U-101 The civilians' look — the crowd's own clips, props, standing turns, small talk *(unreal-ig, `2027-01-01`; build-state: A B C D BUILT (lab / rails ✅); E BUILT, live ⏳)*

> 🔒 **User (live `lc-showcase-city-life`):** *"overall the civilian movement is looking quite bad and unbelievable"* — the idle *"still tilted, claw like fingers, bent feet … dont they come from unreal sample, so why cant we play them as they were meant to be?"* · *"the turning animations are not using any of provided standing-turning clips"* · *"some civilians having 2 bags (or 2 different items) in the same hand"* · *"no voice (can you prepare some small talk sentences, man/woman voice …)"*

| the IG's part (measured) | the plan |
|---|---|
| the crowd bodies play our MIXAMO clips retargeted onto the City Sample skeleton (claws, tilt, bent feet) — while the pack ships its OWN: `CitySampleCrowd/Character/Anims/Loco/{FTN,FTU,FTO,MTN,MTU,MTO}_Set` (per body build) with idles (5 variants), walks (variants, quickly), **backward and diagonal walks** (`Walk_B`, `45FL/FR/BL/BR`), phone talk / look-at, cup / briefcase / backpack holds | ⭐ **A** — a crowd body plays its build's own set for idle / walk / quick walk / phone; the walk by the angle between HROT's velocity and heading (a backward step drawn as the backward walk — the wire as sent, not masked); the Mixamo clips stay for the acts the set has not (gestures, boarding, carry) |
| the outfits carry their own props (cup, phone, thermos) — with HROT's bag the hand holds two | **B** — an outfit prop hidden while HROT's HeldItem puts something in that hand; kept otherwise, with its own hold clip (the cup idle) |
| the standing turn loops (U-76) are the ARMED man's only | **C** — an unarmed man turning on the spot plays the user's `Left / Right Turn 90 / 180` |
| creeping (0.02 – 0.3 m/s, HROT's) drawn as the idle | **D** — a slow walk at its rate |
| no voice | **E** — small-talk lines (a man's, a woman's voice; generated once, offline, with the Windows speech voices) played now and then near a phone call; near talkers once HROT sends a conversation signal ([NOTE_UnrealIg_To_Coordinator_City_Life_Movement](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_City_Life_Movement.md) row 5) |

⭐ **As built (A, B — `2027-01-02`):** `CrowdClip` — a body whose leader mesh is `[m|f]_tal_[nrw|unw|ovw]_…` plays its build's own set (`MTN…FTO`) for `Unarmed.Stand.Idle` (5 variants by id), `Unarmed.Stand.Walk` (3 variants by id, its rate from its own root speed) and `Phone` / `Phone.1` (`Phone_Talk_A` / `CellPhoneIdle_1`); every other role keeps its clip (the gestures, the hands-up, boarding, carrying — ⛔ nothing lost). Lab: 8 crowd kits, no tilt / T-pose warning, upright idles and walks. **B:** the outfit props on `weapon_l` / `weapon_r` (measured: phoneA, cupB, purseB) hidden while HROT fills the hands (a phone call keeps the outfit's phone). Lab: HROT's bag alone in the hand; the phone call with the outfit's phone at the ear; the free hand keeps its cup.

⭐ **As built (C, D):** an unarmed man standing and turned by HROT (the U-76 rule, now for the unarmed too; not with a bag) plays `Unarmed.Stand.TurnL / R` — the user's Left / Right Turn 90, given to all 24 kits from each body's own folder (`scripts/unreal/hrot_unarmed_turns.py`); the idle threshold is a hysteresis — a walk starts above 0.12 m/s and stops below 0.06 m/s (was 0.2: creeping drawn as a sliding idle, and the walk / idle flicker). Rails: `Hrot.Dps.People.Look` (unarmed turn right / left, creeping walks, starting needs 0.12 m/s).

⭐ **As built (E):** `scripts/unreal/hrot_small_talk.ps1` writes 40 lines (10 phone, 10 small talk × David / Zira, the Windows voices, offline) → `hrot_sound_import.py` → `/Game/Hrot/Audio/talk/{phone,chat}_{m,f}_NN` (the audio folder is not versioned — the script regenerates it). `VoiceTalk`: a phone call (HeldItem Phone / Gesture PhoneCall) or a talking group (CivilianMode Gather) says a line every few seconds, attached to him, heard within 18 m (played only within 25 m of the view); the voice by the body's sex (`f_` crowd mesh / a `…Female…` kit). ⏳ heard live — the lab runs silent; the log says `voice: <who> says <line>`.

⭐ HROT's part (measured live, the note above): walking backwards 4 %, creeping 13 %, heading jitter 15 %, heading snaps > 90° in 0.5 s 7 % of the steps; no conversation signal.

## 📋 U-100 PLANNED — one person actor layout for every body, and a body conformance lab *(unreal-ig, planned `2027-01-01` by the user: "we can plan it but not do now"; build-state: DESIGN)*

> 🔒 **User:** *"is it feasible to unify the skeletons & models instead of adding exceptions to many character types to handle all of them in the same way?"*

| the cause of the special cases so far | the special cases it produced |
|---|---|
| ① the ACTOR layout differs per body — the US soldier is a Character (origin at the hips, mesh −90° yaw, `MeshZ` 90 cm); the other kits put the origin at the feet | the `MeshYaw` / `MeshZ` corrections, the seated rider's −90° / −90 cm correction and `SeatsFittedOn` (U-98), the 1 m-low boarding (U-98 actor-relative fix), the floating dropped gun (U-98) |
| ② each skeleton's copy of a clip is retargeted DIFFERENTLY | the crowd bodies dropping the boarding clip's root travel (U-99), the police bodies' open pistol hands, the `Anims_<folder>` / `People/Anims` clip lookups (U-96) |

| ⭐ the plan (lean) | |
|---|---|
| **A — one person actor layout**: every body in the same actor, its mesh attached at a fixed transform (feet on the origin, facing +X); the US soldier by its bare mesh, not its Character blueprint | removes ① by construction: seats, boarding rows, carry and gun offsets fit every body with one set of numbers; ⚠ then the U-98/U-99 corrections are re-measured and the ones that no longer fire removed (the labs re-run as the proof) |
| **B — a body conformance lab** every kit passes at import: feet on the ground, facing, the boarding root travel drawn, the grip in the right hand (and the left hand on the handguard once U-98's hand IK exists), the seated hip height | catches ② when a body is ADDED, not in a showcase |
| ⛔ rejected: one skeleton for all bodies | 24 kits from three sources (Mixamo rigs, the City Sample crowd, the US soldier pack): re-skinning is heavy and fragile; runtime retargeting costs every frame per crowd member; the offline per-body retarget we have gives the same once B holds it consistent |

⭐ When: after the live showcase round, one batch, with the left-hand IK (U-98 ⏳) — ⛔ not before the user says so.

## ⭐ U-99 The Bell H-13; the seated-after-boarding man; inside-out meshes *(unreal-ig, `2027-01-01`; build-state: BUILT — lab ✅, live ⏳)*

| the user (live `lc-showcase-buffalo` and asked) | cause (measured) | built |
|---|---|---|
| *"policeman stays in this pose out of a car stuck to the car when car drives away"* | ① the seat came on the wire BEFORE the crossing: he was seated (attached) at once, and after the clip `UpdateRiding` never re-seated him (already riding) — he stayed at the clip's last placement; ② HROT's seat 0 was the FRONT PASSENGER (the right door, the seat point 0.00 m off the passenger row), the cruiser kit's seat 0 the driver | no seating while a door crossing (9 / 10) runs; the drawn seat is the kit's NEAREST to HROT's own seat point for him (kept in the vehicle frame at the entry, `FEnt.SeatLocal`). Lab: in by the right front door → on the kit's passenger seat, inside |
| the paramedic *"cap is turning depending on what side i am looking from, his hands … behind his back"* · the buffalo *"legs on the other side of the body are seen"* | both meshes' materials are OPAQUE and one-sided (measured) — their faces are wound inside out, so the FAR side was drawn | `scripts/unreal/hrot_two_sided.py`: their material instances overridden Two Sided (depth-sorted, each side shaded by its facing) |
| the possessed thief: the get-in clip *"played in place before the car"*, the get-out *"fully INSIDE THE CAR"* | the boarding clips carry the walk into / out of the seat on the ROOT bone (178 cm across the door); the crowd bodies (SK_Base, playing the crowd copy) render the root's HEIGHT but DROP its travel — measured in the lab: clip root (−24.6, 52.3, 96.1) cm at 1 s, rendered (0, 0, 95.5) | `PlaceBoarding` adds the travel the body does not render (the clip root's horizontal place minus the rendered root's, > 2 cm), through the actor's scale — a mirrored row walks to its own side. Lab: DA_Person_Civ_12 into the City car's rear right door, seated inside |
| *"Bell H-13 … i will need the side door removed so the guy will be visible"* · *"please make the heli glass transparent"* · *"tell hrot the parameters of the bell heli and seats"* | the glTF is split by material (no parts) | `hrot_gltf_kit.py` by material: body, glass (see-through), main / tail rotor (pivots (232, 0, 282) / (−410, 22, 181) cm, radius 458); the LEFT half of the bubble dropped (the gunner's door); seats pilot right / gunner left at hips 95 cm (lab ✅); `NC/DA_Air_BellH13`. HROT told: [NOTE_UnrealIg_To_Coordinator_Bell_H13_Helicopter](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Bell_H13_Helicopter.md) — a TKB type asked; the gunner aims by the seated rider's way (Upper.Aimed + the spine's yaw to HROT's aim) |

## ⭐ U-98 Live fixes from `lc-showcase-armed-response` *(unreal-ig, `2027-01-01`; build-state: BUILT — lab ✅, live ⏳)*

| the user saw (live) | cause (measured) | built |
|---|---|---|
| *"soldiers in cruiser rendered 1 meter below … making the cruiser entering/exiting animation invisible"* | `PlaceBoarding` solved the actor from `Body->GetRelativeTransform()` — relative to the mesh's PARENT; the US soldier's leader (`SkeletalMesh_0`) hangs under a component carrying his 90 cm origin height | the body's transform relative to the ACTOR; lab: the soldier and a police officer board the City car through the borrowed cruiser rows and sit in it |
| *"a weapons is flying over a dead soldier"* | the dropped gun was laid at the actor's Z + 3 cm; the soldier's actor stands `MeshZ` (90 cm) above his feet | at actor Z − `MeshZ` |
| *"medic still holding the patient around 1 meter way too far"* | `CarriedForwardCm` 80 — lab pelvis gap 91 cm | 20 cm (lab gap 20 cm; 0 cm gives 45 cm behind); `PlacedForwardCm` 60 → 0 (the same 20 cm relation) |
| (a kit whose seats were fitted on another body) | the rider correction assumed every kit's seats fit the US soldier (the cruiser's do: police and soldier feet both at −35 cm, head 127 cm under a 164 cm roof) | `UHrotVehicleKit.SeatsFittedOn` (none = the US soldier); the rider log names the body |

⏳ Not fixed: the LEFT hand on a gun shorter than the Lyra rifle (the AK on the insurgent / civilian bodies reaches past the handguard) — needs left-hand IK to a per-gun handguard point; the police bodies' pistol clip holds the hands OPEN (the kit's own 9 mm too — their retargeted hand pose, not the gun).
⭐ HROT's (in [NOTE_UnrealIg_To_Coordinator_Armed_Response_Live](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Armed_Response_Live.md), measured from the run's recording): the ambulance's loop round the block and its weaving; the endless treatment; idle paramedics.

## ⭐ U-97 The gun in his hands by HROT's weapon name *(unreal-ig, `2027-01-01`; build-state: BUILT — lab ✅, live ⏳)*

> 🔒 **User:** *"It would be nice to have different weapon type which looks as what it should be … Please check and tell me what weapon models should I provide."* (then gave them)

```mermaid
graph LR
  T["DPS_TkbType · WeaponSuiteDto.Mounts[i]<br/>Category + WeaponType"] --> C["MountCategories[type][i]"]
  T --> W["MountWeaponTypes[type][i]"]
  P["PersonState.ActiveSlot"] --> G["GunLookOf(E)"]
  W --> G
  G --> L["HrotDpsPeople::GunLookFor<br/>keyword → FGunLook (mesh, grip, pistol?)"]
  L --> X["GunToKitWeapon × kit WeaponOffset / PistolOffset<br/>→ UHrotPersonState.Weapon"]
```
*What the picture shows: the gun comes from the wire's NAME on the selected mount; the body's own hand offset is reused — a gun is placed where the kit's rifle (SK_Rifle: barrel +Y, origin at the grip) or 9 mm sits, so no body needs new tuning.*

| HROT WeaponType (keyword) | model | grip (cm) |
|---|---|---|
| M1014 / SHOTGUN | M1014 | (−20, 0, 5) |
| M249 | M249 | (−19, 0, 10) |
| M110 | M110 | (−27, 0, 6) |
| M24 | M24 | (−26, 0, 6) |
| PKM / PKP | PKM (`Weapons/NC`, CC-BY-NC) | (−30, 0, 12) |
| SVD / DRAGUNOV | SVD | (−30, 0, 6) |
| AK | AK-47 | (−20, 0, 12) |
| GLOCK / 9MM / PISTOL | Glock 17 (pistol pose only) | (−6.5, 0, 6) |
| M4 / M16 | M4 | (−16, 0, 7) |
| *(empty — HROT's unnamed `Rifle()`)* | the kit's Lyra rifle, as before | — |

⭐ A long-gun name in a pistol pose (or back) keeps the kit's own. The dead man drops the gun he held (barrel +X, on its side).
⭐ **Rounds and the stuck arrow (same U-97):** a round's model by its type's **name** (every TkbType record's, `TypeNames`) — GBU-12 / Paveway, JDAM / GBU-38, Mk 82,
smoke / tear (a grenade), stun / flash (a grenade), IED, C4 / explosive charge — else by `MunitionLook.Shape` (Grenade → F1, Bomb → Mk 82, Arrow → the arrow); at HROT's
`Length` (uniform). An arrow / a bomb points along its velocity while it flies (HROT's round carries no flight orientation — the old stretched sphere seen end-on was
the user's *"weird disc"*), its last pose once it stops. A HitMark of kind Arrow / Bolt stands out of the surface as the arrow model, point in (was a brown cylinder).
⚠ Whether munition types' TkbType records (their names) reach the IG is **unmeasured live** — without a name the shape fallback draws.

⭐ Conversion: `hrot_gltf_kit.py --length <real m> --forward=<axis> --up=<axis> --spec '{"parts":{"Gun":".*"},"hull":"*"}'` → `gun_obj_fix.py` (the AK: `--drop` its loose spare magazine, `--roll=-90 --yaw=180`; the PKM: `--pitch=9`) → `hrot_kit_assets.py` with `"dest": "/Game/Hrot/Weapons/<name>"`. Lab: rows' `"mounts"` (category + weaponType) and `"heldLook"`.

## ⭐ U-96 The helicopters' lights, the EC 135's glass and seats *(unreal-ig, `2027-01-01`; build-state: BUILT — lab ✅, live ⏳)*

> 🔒 **User, live `lc-showcase-air-ambulance`:** *"adac heli has weird location & orientation of seats"* · *"helicopters (police, rescue, newspaper) have no
> position light/flashing beacon visible"* · *"if the ADAC helicopter has interior, it would be nice to make its glass transparent"*

| found (measured) | built |
|---|---|
| the EC 135 kit had 4 seats at z 75 / 85 — everyone sat at the SKIDS (the seat lab: the soldier too, so not the body correction); the two front ones put HROT's pilots on the MODELLED pilots | cabin seats 2 / 3 at z 150 (hips); seats 0 / 1 `FHrotSeat.bModelled` — HROT's man there is drawn as inside, the seats after it keep their index |
| the crowd bodies lay flat in a seat: `UHrotRiding::OwnClip` looked only in `Anims_<mesh folder>`; their own copies are in `People/Anims` | `OwnClip` falls back to `/Game/Hrot/People/Anims/<clip>` when its skeleton matches |
| HROT sends the light groups (Nav, AntiCollision, Landing, Searchlight, Beacon; mask 3 / 0B live) — no helicopter kit had a light, so nothing was drawn | `scripts/unreal/hrot_heli_lights.py`: per kit a glowing lens + a point light per group — position lights on the stabiliser tips (red left, green right), red anti-collision flashing on the fin top and belly, landing light under the nose, a blue beacon on the boom; EC 135, police, news |
| the EC 135's windows were an opaque light-blue paint (`Mat1Mat`) over a modelled cabin | that slot is `M_HrotVehicleGlass` |
| the person lab's vehicles never drew: a bare package path named no object | the lab appends `.<name>`; new lab states `seatIn` / `seat` (PersonState.SeatVehicleId / SeatIndex, with `bInSeat`) and a vehicle's `lights` list (its groups on, VehicleLook.LightMask) |

⏳ the paramedic's body (its cap / hands drawn wrong from some sides — a mesh or material fault, not the animation) and the carry gap are next.
⭐ HROT's two (the carry walking through the landed aircraft, the patient never leaving it on the roof): [NOTE_UnrealIg_To_Coordinator_Air_Ambulance_Live](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_Air_Ambulance_Live.md).

## ⭐ U-95 Every city car opens its doors and boards by a BORROWED clip *(unreal-ig, `2027-01-01`; build-state: BUILT — lab ⏳, live ⏳)*

> 🔒 User, `2027-01-01`: *"I would like every car be able to open the doors and play the animation for get in, get out … we cannot have animation for
> every single vehicle type. We can accept some visual artifacts. At the cost of those animations being reusable for multiple vehicle types."*

```mermaid
graph TD
  TT["HROT traffic type<br/>1002 · 1050 · 1054 · 1055 · 1056 · 1051"] -->|KitChoicesByType, by car id| K["City Sample kit<br/>c02 · c03 · c05 · t04 · v01 (c06: typeless SUMO only)"]
  TJ["DPS_TkbType.Json<br/>VehicleOpeningsDto Openings[].Name"] -->|OnTkbType| DS["DoorSlots[type]<br/>opening id → FL 0 · FR 1 · RL 2 · RR 3"]
  VL["VehicleLook.Openings"] --> AP["ApplyOpenings"]
  DS --> AP
  AP -->|SetOpening 100 + slot| DP["kit door parts<br/>(cut: hrot_city_doors.py)"]
  PS["PersonState LinkKind 9/10 · LinkOpeningId · LinkVehicleId"] --> RB["ResolveBoarding"]
  DS --> RB
  RB -->|no own row| BD["BoardDonor(kit)<br/>slot → donor kit + opening"]
  BD --> BR["BoardRow(donor)<br/>cruiser · Defender · ambulance cab"]
  RB -->|BoardShift = HROT seat − donor hips| PB["PlaceBoarding<br/>the donor's path, moved"]
```

*What the picture shows that prose hid: the doors are matched by NAME, never by number — the traffic types count them 1–4, the CivilianCar and the
cruiser 0–3 — so one kit's door parts (openings 100 + slot) follow every type that draws it; and a borrowed clip is ANCHORED at HROT's seat point,
so the body always sits where HROT seats it and only the hands' reach to the door is approximate (the accepted artifact).*

| why | |
|---|---|
| doors CUT, not bones | the City Sample skeletons have 13 bones — wheels only (measured, every `SKM_veh*`); the doors are part of the body and glass meshes ⇒ cut from BOTH with the same boxes (`obj_door_cut.py`, normals and UVs interpolated), the boxes measured from the door seams (`obj_seams.py`) — `scripts/unreal/labs/city_doors.json` |
| ⚠ the export keeps each section's MATERIAL SLOT | a section's index ≠ its slot (car 03: `[3, 0, 1, 2, …]`) ⇒ grouped by index the paint got the glass's material (measured: dark bodies, red windows) — `StaticMeshEditorSubsystem().get_lod_material_slot` (an instance: a commandlet has no editor subsystem to get) |
| one type, one boarding class | the four cars were picked by car id for ANY car type ⇒ a 4-door sedan drawn as the 2-door coupe; now each type draws kits of its class only (low: c02 / c03; high: c05 / t04; cab: v01) |
| the donors | low → the cruiser's rows (Low, LowPass, Rear); high → the Defender's front rows + the cruiser's rear; the van's cab → the ambulance cab's; a slot with no donor (the van's sliding door, the coupe's rear) plays nothing |
| the tolerance | an own row still needs HROT's seat point within 0.5 m of its hips; a borrowed one is moved up to 1.2 m |
| ⏳ HROT's seats | the traffic types' seats and door points are CE-13419's ESTIMATES (one set for every passenger type) — the lab measures each kit and the numbers go to the coordinator |

## ⭐ U-89 Boarding played from the wire — crossings 9 / 10, the door, the side *(unreal-ig, `2027-01-01`; build-state: BUILT, live ⏳ — the crossing's vehicle asked of the gateway)*

```mermaid
sequenceDiagram
  participant G as gateway (DD-053, 775ee8f)
  participant W as UHrotDpsWorld
  participant T as HrotDpsPeople::BoardRow (HrotBoardClips.gen.inl)
  participant P as HrotDpsPeople::Look
  G->>W: PersonState LinkKind 9 / 10, LinkFrom / To, LinkStart, LinkDuration, LinkOpeningId, LinkSide
  W->>W: ResolveBoarding - once per crossing (its LinkStart)
  W->>T: seat vehicle's kit name, opening, in / out, cuffed
  T-->>W: row (role, length, stand / seated transforms, blend keys, seated hips, door side) or none
  W->>W: checks - row side == LinkSide, body has the role, HROT's seat point within 0.5 m of the row's hips
  W->>P: In.BoardRole, In.BoardRate = row length / LinkDuration
  P-->>W: L.bBoarding, Base = role, window from LinkStart x WinRate
  W->>W: PlaceBoarding - BODY mesh = lerp(stand, seated, w(t)) x vehicle actor, mirrored by the row
```

*What the picture shows that prose hid: the table is GENERATED from the lab (`scripts/unreal/hrot_board_table.py` ← `labs/*.json` + the lab's `ends_*.json`), so the IG cannot drift from what the user approved; and every fact the clip needs arrives on the wire or is checked against it — a failed check draws him walking along HROT's path (the log says why).*

| why | |
|---|---|
| the body mesh is placed, not the actor | the lab's man is a bare skeletal mesh at identity; an IG body sits in its actor with the kit's yaw / height offsets ⇒ the actor is solved from the body's relative transform, the mirror on the body's own lateral axis (U-86's rule) |
| a door the lab did not tune | the mirror TWIN of the opposite door (FL 0 ↔ FR 1, RL 2 ↔ RR 3; the Ural's cab 0 ↔ 1) — the kits are symmetric. 28 rows: cruiser, Defender, HMMWV, ambulance cab, Ural |
| cuffed | HROT's Cuffed gesture takes the cuffed row (the cruiser's rear doors); a plain man never takes a cuffed row — no plain rear-seat clip yet ⇒ walking |
| which vehicle | ⭐ `PersonState.LinkVehicleId` (gateway T-124 `1779309`, HROT's `LinkTraversal.Vehicle` — right for the EXIT too); ⛔ SUPERSEDED `2027-01-01`: the interim `SeatVehicleId`, kept only while the id is 0 (a node that only replicates the man, until HROT CE-13433) |
| ⚠ `RTG_Car_Enter.*` | the person kit's old regex took the first sorted name — `…_AmbPass_…` once the variants existed ⇒ pinned; the variants are roles `Board.Enter.<v>` / `Board.Exit.<v>`, baked for every body by `hrot_lowcar_all.py` |
| supersedes | U-86's car row (`ActionSide`): the old embark-action path stays only as a fallback where no boarding crossing comes |

## ⭐ U-88 The vehicle lab with nobody at the desk; the VAB Mephisto *(unreal-ig, `2027-01-01`; build-state: BUILT)*

| | |
|---|---|
| ⚠ measured | with the desktop locked the editor draws no viewport (~3 fps, every screenshot queued until the end — only the last one written) ⇒ each picture is a `SceneCapture2D` into a render target (spawned before Simulate, found in the play world by label); ⚠ a capture has no bounce light — the side away from the sun is black, exposure changes nothing (measured EV 6–14) ⇒ frame the sunny side, or the job's `lamps` |
| the VAB Mephisto (42manako, CC-BY-NC) | `labs/vabm_kit.json`: the launcher mast's part INSIDE the hull left out (a closed box floor to roof — the "black cube"), the two rear doors cut exactly and hinged on their outer edges (openings 0 / 1, 100°); behind them a compartment 1.1 m deep to a bulkhead |

## ⭐ U-86 Surrender, the car clips (both sides, mirrored), a second punch reaction *(unreal-ig, `2026-12-31`; build-state: BUILDING)*

| what | as built | waits for |
|---|---|---|
| surrender (user: *"the waving hands, 2 hands up … cut just that part with hands up, not waving"*) | `Gesture.HandsUp` = ONE frame of Waving both hands up (both hands above the head, the least hand motion — measured), held, for HROT's `HandsUp` gesture or the Surrender mode, standing | the frame measured |
| getting in / out of a car (user's Entering / Exiting Car) | `PersonState.Action` Embark / Disembark while Running at a vehicle (gateway guide: "Unreal animates climbing in or out for as long as it is Running"): the clip once, facing the car's way; ⭐ the other side by MIRRORING (a −1 scale across his own left-right axis for the clip). 🔒 User: *"The code cannot assume anything, it needs to come from the gateway, which side"* ⇒ the side is the gateway's; until it sends one, NO car clip | ⭐ gateway `NOTE-2026-12-31-Unreal-Embark-Side.md` (`f910699`): `ActionSide`; HROT (coordinator note): does a car's Embark run for a moment, or is it instant |
| pulling the driver out (user's Removing Driver) | imported, role `Car.RemoveDriver`; nothing plays it | HROT: no carjacking act yet (coordinator note `NOTE_UnrealIg_To_Coordinator_Car_Clips_And_Carjacking.md`) |
| a second punch reaction | `Hit.Punch.1`, one of the two by the target's id, on the gateway's `Strike` | — |


## ⭐ U-87 The boarding lab and the low-car clips *(unreal-ig, `2026-12-31`; build-state: BUILT in the lab, the IG wiring waits for the style on the wire)*

```mermaid
graph TD
  KIT["DA_Car_PoliceCruiser (hrot_vehicle_kit): doors cut at the body seam x -21, hinged FL/FR/RL/RR"] --> LAB
  CLIP["Anims_BODY/RTG_Car_Enter / Exit (no root motion: the travel is in the hips)"] --> BAKE
  BAKE["hrot_lowcar.py: legs by two-bone IK - seated onto the footwell, stepping feet onto the street / floor"] --> LOW["RTG_Car_Enter_Low / Exit_Low"]
  LOW --> LAB["hrot_boardlab.py: /Game/Maps/BoardLab, LS_BoardInLow / OutLow - the user scrubs it (the trench lab's way, U-46)"]
  LAB -->|"lengths, door shares, door point"| NOTE["NOTE_UnrealIg_To_Coordinator_Boarding_Lab_Cruiser_Timings -> HROT's own crossing arm (9 / 10)"]
```

*What the picture shows that prose hid: the lab's numbers flow to HROT, never the reverse - the IG anchors the clip at the SEAT, solved from the clip itself.*

| why | |
|---|---|
| the stand is SOLVED, not assumed | the actor is turned and moved so the clip's seated hips land on the seat's, facing the car's way; the clip's door side is MEASURED from where its standing hips land (⭐ both Mixamo clips: the LEFT door; the earlier "right" read Unreal's left-handed frame as right-handed) |
| the seat is MEASURED on the mesh | ray casts on the body OBJ: the cruiser's cushion 50 cm, floor 36, backrest ~28° ⇒ hips at 60 cm, leaning back 15°; the kit's seat pose (hips 122 cm) is too high |
| low-car legs by IK, not the driving pose | measured: the driving pose's legs also go 11-26 cm under the floor; IK puts the ankles 8 cm over it, 70 cm ahead of the hips (user: "perfectly placed") and lifts a stepping foot onto the street (user: "left leg on the ground as it should be") |
| ⚠ UE 5.8 | `-ExecutePythonScript` QUITS the editor when the script ends ⇒ a lab the user keeps open is started with `-ExecCmds="py <script>"`; `unreal.Rotator(a, b, c)` is (roll, pitch, yaw) - keywords only |
| getting out plays to its END (5.80 s) | ⛔ SUPERSEDED: a cut at 5.10 s (frame 153, the last upright frame). User: *"in 153 he is still turning, half turn remaining"* - the crossfade blends the pose, not the heading, so a cut mid-turn spins him in 0.25 s. ⭐ The whole clip ends the turn; its walk-off lean blends into a walk, or straightens in the 0.25 s crossfade (`BlendTime`). ⇒ HROT's heading at the end = the clip's final facing (measured, sent) |
| ⭐ the vehicles (U-87d-k) | the Defender 166, the HMMWV (the real M1151 now draws DIS 1.1.225.6 - was the French VBL; its kit's seats in HROT's `HmmwvSeats` order), the ambulance's cab, the Ural 170, the Puma's rear ramp (bottom-hinged, 82.5 deg to the ground). Door seams found on the converted meshes (`scripts/unreal/obj_seams.py`), seats by ray casts (`obj_raycast.py`) - no Unreal |
| ⭐ the bake (`hrot_lowcar.py`) | per clip: seated legs by two-bone IK onto the measured floor; stepping feet lifted onto the surface (OFF for getting out - user: "stay on the ground as the original"); the passenger's / prisoner's ARMS from a pose (hands on the thighs, cuffed), blended by a ramp; **compose**: two clips in one frame, either placed at the cab or in the seated frame, crossfaded, a part reversed / repeated / turned. ⚠ a pose sampled past a clip's end is NOT its last frame - ends clamped |
| ⭐ the Climb style (the Ural) | in = `Climbing_To_Top`'s grab and two steps (0-1.3 s: the feet at 85 / 116 cm on its 80 cm step and 124 cm floor) composed into Car_Enter's step-in and sit; out = the climb in played BACKWARDS, then `Turn_Left_180` (user: the climb-down clip "might be ok for soldier getting out of rear door of APC but not here") |
| the numbers HROT uses | `docs/blueprints/batches/NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md` - the door points, headings, seated hips and timings per vehicle, in HROT's frame (the lab measures them: `startPose` / `endPose`) |

## ⭐ U-85 The Mixamo lean fixed at its root, the stone thrown, the carry turned, the showcase's level *(unreal-ig, `2026-12-31`; build-state: BUILDING — rebuild of every clip running)*

| what | as built | measured |
|---|---|---|
| ⛔ the City Sample people "feet bent, posture tilted backwards" (user, live showcase) — and every body, less visibly | ⭐ ROOT CAUSE, measured (`S/crowdfix/posture.py`: the trunk and shin angles of one idle on every body): **every Mixamo clip came out on the mannequin tipped BACK as a whole about the pelvis** — trunk −10.6°, shins −5.8°, where Lyra's own idle stands at +5.4 / +5.3 on the same mannequin and the City Sample's own at −3.0 / +5.0; the knee (18° vs 20.5°) and the toes are normal. ⇒ `hrot_mixamo.py` pitches the target pelvis FORWARD in the retarget pose, `pelvisLean` (default **10°**, about the mannequin's lateral axis). ⛔ Ruled out on the way: the second pass's IK op (no change), aligning spine and legs onto the T-pose (CHAIN_TO_CHAIN: leaned MORE; MESH_TO_MESH: the clip broke) | with 10°: trunk **−0.3°**, shins **+4.1°**, knee 18.1° — as the reference clips. Every batch and body rebuilt with it |
| the stone (user's "pick from ground and Throw"; coordinator: the pick-up is `HeldItem` None → Throwable on the wire, the throw is the `Fire`) | an unarmed man standing: the clip's pick-up from the moment the stone is in his hand (held at its end), its throw from his grenade-category `Fire` — sim-timed windows (`PickThrowSplit` / `PickThrowLen`); a soldier's grenade keeps its own throw | ⏳ split measured on the imported clip |
| the carried man turned 90° while his carrier walks (user) | Carry Walking holds him across its front: +90° (`-HrotIgCarryWalkYaw=` to flip live) while the carrier moves; standing and the put-down unchanged | lab `S/crowdfix/carry`; ⏳ live |
| "no Unreal level for terrain demo-city-roads" (the showcase) | a terrain that is another's ground, houses and net plus HROT data only (a road graph) uses that terrain's level: `demo-city-roads` → `demo_city_look`. ⛔ never the green look (its trees are HROT data the run lacks). ⭐ coordinator: terrain CE-13397 gives demo-city-green the road graph, tutorial CE-13398 moves the showcase there | — |

## ⭐ U-83 Emotive gestures for civilians and crowds, the shopping-bag walk *(unreal-ig, `2026-12-31`; build-state: BUILT, live ⏳ ua-civ-protest)*

🔒 User: *"emotive gestures for civilians and crowd"* (13 Mixamo clips). ⭐ Driven ONLY by what HROT sends — the gesture (his act) first, then his mood
(`CivilianMode`, `Fear` / `Anger` in quarters 0..4); the clip by his id so a crowd is not in step. ⛔ Nothing invents an act HROT does not send.

| HROT sends (standing still, unarmed) | drawn |
|---|---|
| `Waving` | frightened (Fear ≥ 3) or Alarmed / Panic: **both hands up** (calling for help); else one of two waves |
| `FistRaised` (protest, the street fight's argue) | Anger ≥ 3: **yelling in anger**; else **shaking the fist** or **yelling out**; walking: the shaken fist over the walk |
| `Warning` (an unarmed warner) | the **angry point** |
| no gesture, mode Protest | cheering · yelling out · shaking the fist (a chanting crowd) |
| no gesture, mode Riot | yelling in anger · the angry point |
| no gesture, mode Gather / Watch | one of **four talks** (a group talking) |
| no gesture, Routine, Anger ≥ 2 | **arguing** |
| `HeldItem Bag`, walking | the **shopping-bag walk** (right hand), the bag model in that hand (U-81) |
| U-84: no gesture, mode Watch | every third onlooker **points forward** at it; the rest talk (five talks: Talking 1–4, **Agreeing**) |
| U-84: no gesture, mode Alarmed | every other man **points back over his shoulder** at what scared him |
| U-84: `Treating`, the casualty within 1.6 m Incapacitated | **CPR** (user: *"for medics at laying body"*); a Wounded casualty keeps the two treating clips — the IG reads HROT's injury of the man at his knees |

⏳ HROT has no gesture for a conversation, applause or an argument between two people — the mood mapping above stands in; a real `Talking` / `Cheering`
gesture would need HROT (and the gateway to name it, see U-81's enum finding).

## ⭐ U-82 Cuffed, the phone call, the punch *(unreal-ig, `2026-12-31`; build-state: BUILT — the punch waits for the gateway, live ⏳ s6-street-robbery)*

| what | as built | waits for |
|---|---|---|
| cuffed (HROT `GestureKind.Cuffed` 14, CE-13375 the arrest; user's Mixamo "Male Standing with hand behind his back") | role `Gesture.Cuffed`: standing still the whole clip; walked to the car its UPPER body over his walk | the gateway naming 14 (SimNetGateway `NOTE-2026-12-31-Unreal-Cuffed-And-Melee-Strike.md`, `e08e26a`) — the number passes already |
| the phone call (Held Phone / `GesturePhoneCall` 13; user's "Talking On A Cell Phone", "Talking Phone Pacing") | two standing calls by the person's id (`Phone`, `Phone.1`); walking, `Phone.1`'s upper body over the walk. `Phone.Pace` imported, not used (a pacing clip moves; pinned to HROT's position its feet would slide) | — |
| the punch (user's "Punching", "Getting Hit by punch") | roles `Gesture.Punch`, `Hit.Punch` on every kit | ⭐ HROT's `StrikeNotification` (striker, target, weapon — CE-3266) is not on DPS; asked as an event. ⛔ not guessed from `FistRaised` (a protest raises its fist too; no blow time) |

## ⭐ U-81 Crime-scene looks — drawing the pistol, the handbag in the hand *(unreal-ig, `2026-12-31`; build-state: BUILT, live ⏳ s6-street-robbery)*

| what | as built | measured |
|---|---|---|
| drawing the pistol (user's Mixamo "Drawing Gun", Y Bot) | role `Pistol.Stand.Draw` on all 16 bodies; `PersonIn.DrawAt` = the sample where `Held` Weapon + `HeldLook` Pistol first holds (not his first sample — authored drawn, he does not draw); standing still, the clip plays once from then (`PistolDrawSeconds`), then the low ready. HROT moves the pistol to the hands at once, so the IG times the draw from that moment | ⏳ |
| the hidden / holstered pistol | hidden (a concealed station): nothing drawn — the gateway does not send it (gateway R-154) ✅ by construction. Holstered (a stowed, not concealed station; HROT draws it on the right hip): ⏳ the IG does not read `Carried` yet | — |
| the handbag (user: "a thief could be stealing in a crime scene … render carried in hand") | HROT's `HeldItemKind.Bag` (5, CE-13381, S6 §12) → one of three models by the person's id: "YSL 5 à 7 Hobo Bag" (Carlos.Maciel), "Burberry Bag" (Yevhen Artamonov), "Gucci" (Konstantin R.), all Sketchfab CC-BY, `/Game/Hrot/Props/Bag*`; hanging upright from the weapon socket of the right hand, the handle at the hand. ⚠ the gateway does not name 5 in `HeldItem` yet (SimNetGateway `NOTE-2026-12-31-Unreal-HeldItem-Bag.md`); a bag ENTITY (dropped, evidence) is a question to the coordinator | ⏳ |

## ⭐ U-80 Panic and weather sounds *(unreal-ig, `2026-12-30`; build-state: BUILT, live ⏳)*

| what | as built | measured |
|---|---|---|
| the crowd's panic (user: "panic sounds for crowd after incident") | `UHrotDpsWorld::VoicePanic`: HROT's civilian in PANIC → a single scream now and then per man (heard to 120 m); the IG counts panicking civilians near the view → `UHrotSoundscape::PanicAmount` (count / 6) fades in the crowd-panic bed | ⏳ not yet counted in a live probe |
| the weather | `HrotSoundscape`: past 0.7 heavy rain becomes a STORM (rain with rolling thunder + a crack every 15–60 s, near or far); a town's rain; strong wind's cold roar + gusts. `-HrotSndRain=` / `-HrotSndWind=` force it (probe) | — |
| sources | freesound, `sound_cut.py --set panic / weather`; CC0, CC-BY 4.0, one CC-BY-NC 4.0 (Robinhood76, internal demonstrator) — credits in the script | — |

## ⭐ U-79 The civilians' walk, the zombie posture fixed, the dead settle with their weapon *(unreal-ig, `2026-12-30`…`31`; build-state: BUILT — live ✅ ir-blast-civilians)*

| what | as built | measured |
|---|---|---|
| ⛔ the "zombie" posture (user: bent knees, tilted back, distorted feet) | ⭐ ROOT CAUSE: the Mixamo→Manny retargeter's **Run IK Rig** op pulled the feet toward the pelvis. `hrot_mixamo.py` / `hrot_retarget.py` now clear the op stack (`remove_all_ops`) and disable that op (`disableOps`, default `["Run IK Rig"]`); every batch and every body rebuilt | walk knee bend at mid-stride: Mixamo raw 30.7°, IK on **52.6°**, IK off **29.4°**; feet on the ground ±1–3 cm. CrowdBody walk 45° → 26°, idle 33° → 15° |
| the unarmed walk | the user's Y Bot "Walking" → `Unarmed.Stand.Walk` / `Pistol.Stand.Walk`, its own pace `UNARMED_WALK = 1.55 m/s` (`UHrotPersonKit` unarmed walk speed) | — |
| the dead settle (user: "Sleeping Idle is also quite good for dead soldiers") | past 3 s, by id: the death clip's end or one of two held frames of Sleeping Idle | ⏳ no live probe |
| the dropped weapon (user: "just the dropped rifle would be good to show nearby") | 0.6 s after death the rifle (or the kit's pistol) lies flat by his hand — a picture only, HROT keeps no dropped weapon | ⏳ no live probe |

## ⭐ U-78 Knocked down — the fall, the dazed get-up on HROT's time *(unreal-ig, `2026-12-30`; HROT CE-3930 / CE-3931, gateway T-118; build-state: BUILT, live ⏳)*

| what | as built |
|---|---|
| `PersonState.KnockedDownUntil` | the user's "Getting Up — shocked" (7.6 s) timed so its 5.0 s on-his-feet mark is `KnockedDownUntil`; the fall 1.2 s; under 2.5 s the hit's stagger instead (`HrotDpsPeople.h` `GetUpOnFeet / KnockMinSeconds`) |
| ⏳ | `StunnedUntil` / `IrritatedUntil` (gateway DD-051 §11, CE-11142) not drawn yet |

## ⭐ U-77 The police officer with a pistol, the police bodies, two helicopters *(unreal-ig, `2026-12-30`…`31`; build-state: BUILT — live ✅ ir-traffic-accident)*

| what | as built | measured |
|---|---|---|
| the pistol (`PersonState.HeldLook` Pistol) | `UHrotPersonKit::Pistol` (Pistol9mm) in the same hand; roles `Pistol.Stand.Lowered` (Y Bot "Pistol lowered"), `Pistol.Crouch.Aimed` ("Pistol Kneeling aim"), `Pistol.Stand.Walk`, plus Lyra `MM_Pistol_*`; a kit without them falls back to the rifle's clip of that stance | lab ✅ |
| the police bodies (user's re-rigs, cm) | PoliceOfficer / PoliceMale1 / PoliceFemale1 (65 bones, Hips root, ~180 cm), 81-role kits; HROT's patrol officer **TKB 1204** gets one by `id % 3` (`KitOfPerson`) | ir-traffic-accident: officer 1203 at low ready |
| ⛔ T-pose live, posed in the lab | ⭐ ROOT CAUSE: the police kits were loaded on demand and held only by the weak `E.Kit` → garbage-collected → `ApplyPerson` fell back to the US soldier kit, whose clips cannot drive the police skeleton. Fixed: `HrotLoadRooted`. A one-time warning now names a SHOWN body that cannot animate | after the fix: 0 "cannot animate", 0 "foreign skeleton" |
| the helicopters | 428 police — "Helicopter-police" (surveytown, CC-BY); 429 news — "Animated civilian Helicopter" (assetfactory, **Sketchfab Standard**: kept out of git under `Vehicles/Standard/`, a machine without it draws the EC 135) | lab ✅ |

## ⭐ U-76 Turning on the spot, dying where he lies, the wounded voice *(unreal-ig, `2026-12-30`; build-state: BUILT — live ✅ tut-25 (turns), u75-carry-probe (voice))*

| what | as built | measured |
|---|---|---|
| turn on the spot (user's Mixamo "Turn — weapon aimed", stand / crouch / prone × L / R) | roles `Rifle.<Stance>.TurnL/R` on every kit; `HrotDpsPeople::Look`: armed, idle gait, not seated → the loop of his stance and side while the drawn heading turns faster than **30°/s** (off under 12°/s), played at \|rate\| / 90°/s (0.6 – 1.8); a kit without it falls back to its idle | ⭐ the clips are IN-PLACE step loops of 0.83 – 1.33 s: the pelvis keeps its heading (±7°), so HROT keeps the turning, no double turn; pelvis / head yaw within 8° of the idles (no twist at the switch). tut-25: TurnL 2, TurnR 1 among 93 standing idles |
| dying where he lay (user: "it goes into face down pose which turns him wildly") | `DeadLying` (face up / face down) captured when Incapacitated → Dead; the dead man holds frame 0 of `Wounded.Lying.5` (lying still) or `Wounded.FaceDown`, crossfaded 1.2 s — never `Death.Prone` (face down) for a man on his back | ⏳ no bleed-out seen in a probe yet |
| ⚠ two defects found on the way | `bDownProne` was assigned INSIDE a comment (never set: a man down from prone lay face up); `DownSince = SimTime` was 0 for a man authored down at the start, and `> 0` is the "down" test (he was never down: no lying loop, no voice) — both fixed | carry probe: `Wounded.FaceDown` drawn after the fix |
| the wounded voice (user's five freesound takes, all **CC0**: 592988 JalynCatbtg, 867172 Lord_Bennelengtone, 166943 qubodup — credit asked on his profile, 556006 Morshuman, 811265 M0nsterHD; raw `D:\Work\Unreal\sounds\wounded_cc0`) | `sound_cut.py --set wounded` (shots): `pain/moan` 4, `pain/moan_b` 3, `pain/moan_c` 1, `pain/scream` 1, `pain/cough` 6. ⚠ HROT has no pain utterance (`Speech.cs` `UtteranceKind`), so `UHrotDpsWorld::VoiceWounded` voices HROT's STATE: Incapacitated and alive → a scream as he goes down, then a moan (15 % a cough) every 4 – 12 s at random per man, heard to 60 m | carry probe: scream 1, moans 8 in ~60 s |

## ⭐ U-75 The bomber drone, animal voices, riders, the carry *(unreal-ig, `2026-12-30`; build-state: BUILT — live ✅ front-bomber-drop, rabbit-hunt, ua-animal-guard-dog, u75-carry-probe)*

| what | as built | measured |
|---|---|---|
| the bomber (HROT TKB 408, span 1.2 m) | a hexacopter from engine shapes at HROT's span (`DroneSpanM ≥ 1`): hub, battery, six arms, motors, prop discs, skids, a drop rack; buzz pitch by size (bomber ×0.5, heard 500 m; FPV up to ×1.6) | ✅ front-bomber-drop (city_battle): it released **munition 6002, the 81 mm bomb the scenario's `AmmoLoadout` authored** — the payload is per scenario; detonation, crater, the foxhole man down |
| ⚠ the rack | `RackShells` (2, the type's M67 rack); HROT's `AmmoShare` when known, else the rack less the rounds HROT says this drone released (`Round.ShooterId`) | HROT sends −1 (not known) for a drone — first read as 0 (empty rack); fixed. ⏳ the authored load (3 × 81 mm) is not on the wire: the rack still draws the type's 2 |
| ⚠ crash | a `static` raw material pointer (`M_HrotRotorDisc`) went stale between two spawns (GC) — the second bomber crashed the client; loaded per spawn now | ✅ no crash since |
| riders | `SitOn` given the body's yaw / height against the US soldier the seats were fitted on | war-party, cp-moto-attack: −90° / −90 cm corrected |
| animal voices (dogs CC0 / CC-BY crazymonke9; cows CC0; hens CC-BY dobroide; pigs CC0 / CC-BY yottasounds) | HROT's `Bark` / `AnimalCall` / `AnimalAlarm` utterances → the family's set at the animal (`HrotVoiced`: the soundscape's own calls leave it) | rabbit-hunt: hunting dogs bark 2 in the chase; guard dog: bark 17, attack 4 |
| the carry (user's Mixamo Carry Walking / Carrying / Being Carried / Tender Placement pair / Lifting Object / Getting Up — shocked) | `PersonState.CarryRole`: Carrying → `Carry.Walk` (moving) / `Carry.Stand`; Carried → `Carry.Carried` (its first 0.9 s, held), drawn on the carrier **0.8 m ahead** (the pair's roots differ, measured); put down → both play the Tender Placement pair from 1.8 s (`Carry.PutDown` / `Carry.LaidDown`), the casualty 0.6 m ahead of the carrier for its length | ✅ u75-carry-probe (`carry: true`; `ce15035-carry-authored` DRAGS him): carried in the arms, laid down kneeling. ⚠ he then jumps ~1.5 m to HROT's spot; HROT's pick-up / put-down are instant and the carry runs ≈ 2.5 m/s (clip 0.89 m/s) → `NOTE_UnrealIg_To_Backend_Carry_And_GetUp_Timing.md`. ⏳ the pick-up (`Carry.PickUp` / the pair reversed) and `GetUp.Shocked` wait for HROT's time and the gateway's `KnockedDownUntil` (`NOTE_UnrealIg_To_Backend_Blast_Knockdown.md`; gateway `f0125fe`) |
| probe tools | `-HrotIgFollowDist=<m>`, `-HrotIgFollowYaw=<deg>` (a side view), `-HrotIgCarryFwd=<cm>`; every EventCount logged at quit (`HROT IG count:`) | — |

## ⭐ U-73 Beacon, siren and the type's light groups from the gateway *(unreal-ig, `2026-12-30`; gateway DD-051 / T-117 `093560c`; build-state: BUILT — live ✅ lc-beacon)*

| what | as built | measured |
|---|---|---|
| light groups (`TkbType.Json` `VehicleLightsDto`, P-4: HROT's effective list) | `OnTkbType` → `LightGroupKinds[type]`; HROT `EmergencyBeacon` = the kits' `Beacon` | police car 166: Head, Tail, Brake, Interior, Beacon |
| ⚠ which bit | **bit i = the i-th group in id order** (HROT `LightRuleSystem.MaskOf`), ⛔ not "the group whose Id is i" as the DPS guide says — noted to the gateway (`NOTE-2026-12-30-Unreal-LightMask-Bit-Is-The-Place`, gateway `eee548b`) | beacon lit ⇒ mask `0x10` = the 5th group (Id 9) |
| the Defender police kit (166) | its blue roof dome split out (`SM_DefenderMilicija_Beacon`, 414 tris) as a flashing `Beacon` part + a blue flashing light | `vehicle (Police 2): Beacon on` 12.7 s while it drives with right of way, off when it stops |
| `VehicleLook.Siren` | a looping `veh/siren` on the vehicle while HROT says it sounds — ⭐ only the Siren flag, never the beacon (HROT `LightRuleSystem.EmergencyOf`: beacon = the crew's switch OR a priority drive; siren = a priority drive AND > 0.5 m/s, so a car standing at the scene keeps its beacon, silent). U-74: the sound is freesound pack 3714 (guitarguy1985, **CC0**; raw `D:\Work\Unreal\sounds\sirens_cc0`): `sound_cut.py --set siren`, new mode `cycle` (whole pitch sweeps from a pitch minimum, 60 ms crossfade): `veh/siren` = the wail, 2 × 7.7 s; `veh/siren_yelp`, `veh/siren_hilo` kept, unused (the wire says on / off only); each car starts at a random point in the first 15 s | ✅ lc-beacon: Police 2 beacon 1 siren 1 for 11.5 s, the sound found (no `no veh/siren` warning), off with the beacon at the end of its priority drive. ⏳ not heard by ear in the probe (HROT_AUDIO=0, client recorded nothing); a car standing at the scene with its beacon on not yet seen live |
| `M_HrotBeacon` | + used with instanced meshes (U-71's lamp heads drew the default material) | the warning is gone |
| gestures 11–13 | already mapped in U-71 (the enum now names them) | — |

## ⭐ U-72 The ladder drawn on HROT's feet, its top over the rim *(unreal-ig, `2026-12-30`; build-state: BUILT — live ✅ lt-ladder-roof, measured)*

🔒 User: *"the ladder climbing now visually ends more than 1 meter ABOVE the ladder end … could it be that HROT climbs to the ladder end and unreal adds
'crawl over the rim' animation on top? I think it would look way better if the final phase of the climb started around 1.5 m lower."*

| measured | before | after |
|---|---|---|
| HROT's feet at the top (trace, `-HrotIgTrace`) | 8.2 m on an 8.0 m roof — ⭐ **not HROT's fault** | — |
| drawn feet over HROT's height on the rungs (`ladder drawn` log) | 105–160 cm — Mixamo's ladder loop is authored ON the rungs (its lower foot 102–148 cm over the clip origin, sampled) | 0–47 cm (a foot on a rung) |
| the top | the ladder loop played on through HROT's 1 s dismount, ~1.3 m high | `Cross.RimCrouch` (U-46 b's trench clip) over the last 1.45 m of the rise + the dismount, root 2.45 m under the top ⇒ ends crouched on the roof, then the trench's 0.5 s blend into his next pose |

⚠ Down a ladder: lowered the same way; its top still plays the reversed loop (no climb-onto-the-ladder clip yet). Code: `HrotDpsWorld.cpp` `U-72`.

## ⭐ U-71 The user's scenario walk-through, fixed on the IG side *(unreal-ig, `2026-12-30`; build-state: BUILDING — rails ✅ `Hrot.Dps.People.*` 3/3, labs ✅, live ⏳)*

🔒 User, `2026-12-30`, going over the scenarios in Unreal (27 notes) — the IG items below; the HROT ones went to HROT, not fixed here (*"if they are really HROT errors, we will fix it in HROT"*).

```mermaid
graph LR
  T["HROT TKB id"] --> K{"KitsByType has it?"}
  K -->|"was no: 132 147-155 168-178 427 2001 107"| BOX["grey 5 m box"]
  K -->|"U-71: routed"| KIT["the kit we built (stand-in where no model)"]
  SP["a kit seat's pose clip (Anims_USSoldier)"] --> OC{"rider's skeleton = the clip's?"}
  OC -->|"no (Sketchfab / Mixamo bodies)"| OWN["UHrotRiding::OwnClip: Anims_body/same name"]
  OC -->|"yes"| SAME["played as is"]
```
*What the picture shows that prose hid: two causes produced most of the "not rendered" and "lying on his back" notes — one missing table and one foreign skeleton.*

| user note | cause (measured) | fix |
|---|---|---|
| jet ski, tanker, nv-deck-cover ship, convoy APC, Shell Gun drawn as grey blocks / missing | HROT gave our kits TKB ids (CE-13187, CE-3899, CE-3908, CE-13296, CE-3924) and the routing was never added | `KitsByType` for 147–154, 168/169, 171–176, 178, 427; stand-ins 132 → feeder, 2001 / 143 → VAB, 107 → Leclerc, 155 → M-ATV, 177 → city van |
| mortar crew, horse rider, motorcycle riders lie on their backs | every kit seat names the USSoldier's `RTG_Driving`; the U-68 bodies are on other skeletons | the rider's own copy (`Anims_<body>/<same name>`) — the lab reproduced it on the EC 135 and showed it fixed |
| ramps start down and rise | a never-moved opening arrives Closed with `ChangedAt` 0; the edit clock stands at ~0 ⇒ the lerp drew it from the other end | `ChangedAt` ≤ 0 or `Progress` = `TargetProgress` ⇒ settled, drawn at its target |
| STOP keeps the destruction | the gateway disposes each house's damage at a rewind (measured "alive 0") — the client never restored a house | `PutBack`: the house back into its tile, rubble / cracks / its fire gone, its doors shown |
| unit cards blurred while moving | a translucent card writes no velocity: the background's blur | `M_HrotCard` writes its own velocity (After-Motion-Blur would drop the depth test) |
| boat gunner / driver run | an exposed seat's speed is the boat's | in a seat the gait is idle (rail) |
| jets sound like propellers | the pack's "aircraft idle loop" is in its HELICOPTERS folder (a 59 Hz beat) | `veh/jet_idle` = the steady 3 s of a jet pass |
| drone silent | the quadcopter is not an `AHrotVehicle` — the soundscape never saw it | its own `veh/drone` loop, ~250 m |
| no splash at the stream's end (fw-*) | the mist path pointed at `Particles/Hit/` (the asset is under `Smoke/`) | the path, plus a spray thrown every 0.25 s where the water lands |
| dust clears too slowly | — | the dust puffs' life halved (55 … 18 s → 27.5 … 9 s) |
| Stechovice 1 FPS | every fire spot ran its full look (≤ 24 flame emitters + embers) | detail by camera distance, 500-emitter budget, the far ones step down first |
| UH-60 rotor eccentric | the kit's rotor pivot was at x 0, the rotor mesh shifted −87 | pivot (−87, 0, 360) — lab ✅ |
| EC 135: keep the pilots (user) | HROT seats two real men up front (backend note §4) | the modelled pilots kept; the kit has no seats ⇒ HROT's men there are drawn as inside |

Also built in U-71 — the Living City handoff ([HANDOFF_Coordinator_To_Unreal_Ig_Living_City_Visuals](../../blueprints/batches/HANDOFF_Coordinator_To_Unreal_Ig_Living_City_Visuals.md)):
row 1 (CE-13306 B) the index carries each door's `doorKind`; a Double swings two half leaves from both jambs, a Garage rolls its panel up — needs each look level re-exported;
row 2 (CE-13335) `PanicRun` 11 (a panic run, the plain run until a clip exists), `Treating` 12 (`Medic.Treat` / `.1`, kneeling), `PhoneCall` 13 (the phone) — the gateway
asked to append them to the DPS enum by HROT's numbers (`NOTE-2026-12-30-Unreal-Living-City-Gestures`); row 3 (CE-13336, night) BUILT (`HrotDpsNight.cpp`): a lamp
every 30 m along HROT's own road net (`Data/<terrain>/<terrain>.roads.json`, carried by `terrain-to-unreal.py` → `look.py`), alternating sides past the kerb, none
on a road under 5 m, lit below −4° of sun, 16 real lights on the nearest; windows lit by `MPC_HrotNight.LitShare` (`hrot_night_assets.py`: a per-window hash
in `M_HrotGlass` — ~55 % in the evening, 12–30 % after midnight, by the sun's azimuth) — ✅ live `2026-12-30` (test-town at 22:30: lamps on at sun −6.6°, 42 % of windows lit; 600 cd / 18 m after the first look read as floodlights); the windows' glow not yet seen up close.

**Measured by the new sample trace** (`-HrotIgTrace=<entity id>`: every EntityState as it arrives) — three user notes are HROT's data, sent as notes, not masked:

| user note | measured on the wire | note |
|---|---|---|
| the carrier jet jumps above the deck and flutters | on the deck z stays 19.54 m while `LinearVelocity.z` is 98–117 m/s (the IG dead-reckons by it); it also circles 360° on the deck | [NOTE_UnrealIg_To_Aero_Carrier_Jet_Deck_Velocity](../../blueprints/batches/NOTE_UnrealIg_To_Aero_Carrier_Jet_Deck_Velocity.md) |
| the lift ride is not smooth | the height rises smoothly (2 → 8 m in 4.3 s) but the velocity stays his walk's (6.8 m/s horizontal, 0 vertical) | [NOTE_UnrealIg_To_Backend_Lift_Rider_Velocity](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Lift_Rider_Velocity.md) |
| the ferry does not carry the jeep when moved | in edit the jeep is a plain entity; the editor moves only the one dragged | [NOTE_UnrealIg_To_Ui_Editor_Move_Carries_The_Deck](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Editor_Move_Carries_The_Deck.md) |
| os-ships-cross: the ships pass through each other | the scenario's own description: expected red until ships give way (CE-5088, backend S-5) | — (known) |

Missing levels (air-range, beach-deep, cqb-village, indirect-fire-range, living-town, roadblock-street, sparse-sea-tiny, te-osm-bridge) and stale ones (coast: the
brook and the deep sea beyond the quay, CE-5104 / CE-5105; bt-range: tiles and walls HROT added) rebuilt by the terrain chain. The netted road: the 30 net parts ARE
drawn (measured) — near-black at a 35 % far veil they were lost on the asphalt: now olive grey at 50 %.

## ⭐ U-69 The wounded lie ALIVE, the stretcher, the medic's treating pose *(unreal-ig, `2026-12-29`; build-state: BUILT — lab ✅, the medic waits for HROT's Treating gesture)*

🔒 User: *"animations laying for wounded people"* · *"usable as a medic treating the wounded lying patient"* · *"the Laying Sleeping might fit also the
laying on the medical stretcher"*. HROT's half: [NOTE_UnrealIg_To_Backend_Wounded_And_Medic](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Wounded_And_Medic.md).

| HROT `PersonState` | role (`HrotDpsPeople::Look`) | clip (the user's Mixamo set, `Retargeted_U68`) |
|---|---|---|
| `Injury` Incapacitated, under `FallSeconds` (3 s) since he went down | `Dying` / `Death.<stance>` (as before) | — |
| `Injury` Incapacitated, after it | ⭐ `Wounded.Lying.<id % 6>` (crossfade 1.2 s) | Laying Breathless · Laying Nodding · Laying Moaning · Writhing In Pain · Picking At Shirt · Laying Idle |
| `CarryMode` Stretcher, alive | `Wounded.Stretcher` | Laying Sleeping |
| ⏳ `Gesture` Treating (HROT IR-9, not on the wire) | `Medic.Treat` | the user's tree-planting clip |
| unused yet | `Wounded.Seizure` · `Wounded.Dying` · `Wounded.Unconscious` | Tonic Seizure · Dying (renamed "Dying Lying": the older `Dying` stays) · Sleeping Idle |

⭐ **U-70** (user: *"shocked people walking out of blast scene before the character finally drops down"*, the injured walk, a trip, face down, a lie-down, a
second treating clip): a civilian `Casualty` (`CivilianMode` 7) on his feet staggers (`Shock.Walk.<id % 3>`: Walking-uncontrolled · Drunk Walking Turn ·
Walking-drunk-2); `Injury` Wounded walking limps (`Wounded.Walk`: Walking-broken-leg). HOW he went down is recorded at that moment: moving ⇒ `Fall.Trip`
(Tripping) then `Wounded.FaceDown` (lying-face-down); prone ⇒ face down; a casualty standing still ⇒ `Transition.LieDown` = Idle To Situp played
BACKWARDS (`FLook.bReverse` → `BaseTimeForced` from its end) then on his back; else the old fall, then on his back (`Wounded.Lying.<id % 7>`, Laying-head-
tilted-up added). `Medic.Treat.1` = Working On Device. The falls get the lying ground contact; the kneeling medic his lowest bone on the ground.

⭐ Fallbacks: a kit without the set holds the fall (`Wounded.*` → `Dying`). The same pass retargeted the later Mixamo batches (`U42` … `U49`: climbing,
ladder, rope, sitting, swimming, the trench steps) onto every body that lacked them — every soldier / special kit now 50 roles, the crowd kits 45
(their missing five fall back as before). The DPS `CarryMode` is read now (it was not). Rail: `Hrot.Dps.People.Look` (the U-69 block).

## ⭐ U-68 City bodies, the ambulance with rear doors, the police car, the stretcher — and the BEACON *(unreal-ig, `2026-12-29`; build-state: BUILT — lab pictures ✅, live ⏳ waits for HROT's types and the light groups on the wire)*

🔒 User: *"few more soldier variation characters for rigging"* · *"ambulance - that one would need to cut openable rear doors to move stretcher with
patients inside"* · *"the police car and ambulance have beacon on the roof - i will need it to be flashing when HROT says so - please prepare the
effects and tell HROT"*. HROT's half: [NOTE_UnrealIg_To_Backend_City_Models](../../blueprints/batches/NOTE_UnrealIg_To_Backend_City_Models.md);
the gateway's: `docs/clients/NOTE-2026-12-29-Unreal-Light-Groups-And-Openings.md` (SimNetGateway main).

```mermaid
graph TD
  VL["VehicleLook.LightMask (bit i = type group i)"] --> AL["UHrotDpsWorld::ApplyLights"]
  TK["DPS_TkbType light groups (⏳ not on the wire)"] -.-> GK["LightGroupKinds[type] = Kind per bit"]
  GK --> AL
  AL -->|SetLightKindOn Beacon| V["AHrotVehicle"]
  V --> LENS["glowing lens parts (M_HrotBeacon: Colour, Glow) flashing by FlashHz / FlashPhase"]
  V --> PL["kit point lights of that kind, flashing"]
  OP["VehicleLook.Openings (every OpeningId)"] --> TO["TickOpenings"] -->|SetOpening id| V
  V --> HP["hinged parts by FHrotVehiclePart.Opening (the ambulance: 0 left leaf, 1 right leaf)"]
```
*What the picture shows that prose hides: the beacon has no path from the wire until the type's groups arrive (dashed) — the client never guesses a bit.*

| piece | as built |
|---|---|
| bodies | 7 Sketchfab CC-BY bodies that come **Mixamo-rigged in the glTF** (doctortex; Box Games): bone names cleaned (`mixamorig:LeftHand_011` → `LeftHand`), parts merged into ONE skinned mesh (`hrot_gltf_clips.py --merge`), each on its own skeleton (`hrot_person.py` BODY_MESHES, hand `RightHand`), the clip set retargeted (`retarget.py`, arms aligned as the firefighter's), kits `DA_Person_<name>` (27 roles) |
| 📐 trap | ⛔ Unreal's glTF import applies a PARENT node's scale to the skinned MESH but not to its SKELETON ⇒ the body 100× tall in play (the mesh's import bounds looked right). ⭐ The centimetre scale is baked INTO the data (vertex positions, joint translations, inverse bind matrices × 0.01) and stripped from the nodes above — the source files' 0.01 node or none |
| routing | ⭐ `Swat` → HROT's Security police **1201 / 1202 / 1203** (`PersonKitsByType`); the others wait for HROT's types (the note's ②) |
| ambulance | `DA_Car_Ambulance` (Shvan '92, 5.9 m): the rear door leaves cut from the body (box cuts, `hrot_gltf_kit.py`), hinged on their outer edges (z axis, ±160°), opening 0 = left, 1 = right; the lightbar split in two red lenses flashing alternately at 2 Hz + a point light each |
| police car | `DA_Car_PoliceCruiser` (Murphy '97, 5.3 m): red left / blue right lenses at 2.5 Hz + point lights |
| stretcher | `DA_Prop_Stretcher` (2.0 m, Nanite) — a one-part kit, so HROT can place it as an entity |
| air ambulance | `DA_Air_EC135` ("EC 135", GRIP420, ADAC livery): a SKINNED glTF whose two rotors are their own meshes — cut by node (`#7` tail, `#9` main) onto MAIN_ROTOR / TAIL_ROTOR pivots, the body Nanite (199k triangles); its two seated pilots kept (user). [NOTE_UnrealIg_To_Backend_Air_Ambulance](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Air_Ambulance.md) |
| beacon | ⭐ `FHrotVehiclePart` / `FHrotVehicleLight` gain `LightKind` + `FlashHz` / `FlashPhase` (+ the part's `GlowColour`); `AHrotVehicle::SetLightKindOn` lights them, the actor ticks only while one flashes, a wreck's is dark. `M_HrotBeacon` (`scripts/unreal/hrot_beacon_material.py`) |
| openings | ⭐ `FHrotVehiclePart.Opening` (HROT's OpeningId) + `AHrotVehicle::SetOpening`; the world drives EVERY opening by id (the old first-opening rule stays for opening 0's parts: the C-130's ramp) |

⏳ the beacon on the wire (the type's light groups — the gateway note; `EmergencyBeacon` groups on the types — HROT IR-10) · the siren · the climbing / rope /
sitting clips (as the firefighter: they exist on the US soldier's skeleton only) · the lens colours and flash rates are the IG's own until HROT sends a pattern.

## ⭐ U-67 A scenario's own bridge draws its deck *(unreal-ig, `2026-12-28`; build-state: BUILT — live ✅ br-boat-under-bridge)*

🔒 User: *"br-boat-under-bridge … boat stands idle, only the pylon is rendered from the bridge"*
([NOTE](../../blueprints/batches/NOTE_Behaviors_To_UnrealIg_Bridge_Deck_Not_Drawn.md)) · *"whatever makes the bridge visible in unreal"*

| piece | as built | why |
|---|---|---|
| ⭐ the cause (`UHrotDpsWorld::OnTerrainPart`) | every `GroundRelative` part was dropped, and every part with no material | 📐 the gateway already sends a scenario bridge (DD-036, DPS-Client-Guide "A scenario's own terrain") as `Slab` + `Ramp` parts with `Structure` = the bridge, `GroundRelative`, material `''`; the pier is an absolute prism (`<bridge>/pier/<k>`) and was drawn ⇒ the pier stood alone. ⛔ No gateway change |
| ⭐ kept: a `Slab` / `Ramp` with a `Structure` | `FPartIn::bGroundRel`, `Structure` | ⭐ log `bridge part <label> (<structure>): slab/ramp, N points, ground-relative` |
| ⭐ drawn (`TickParts`) | each corner's Z = the DRAWN ground under it (`GroundCmAt`: the landscape + the scenario's reshaping) + the point's Z (DD-036: height above the ground); a 0.6 m slab: top `M_HrotBridgeDeck`, sides and underside `M_HrotBridgeConcrete` (sections 11, 12 — the offline bridges' materials, `hrot_add_bridges.py`); no ground under a corner ⇒ not drawn, a warning | ⭐ the client's own ground, so the deck meets the bank it draws. Log `drawn: top z … m, centre HROT (x, y) = Unreal …`; summary `N bridge parts` |
| ✅ live `2026-12-28` (HROT-live `2cf0a37a5a`) | the deck 3.0–3.5 m over the river, ramps 1.5 → 3.2 m to both banks, on the pier; the boat under way to it (CE-2618 trigger) | still sent in chat |
| ⏳ | the deck's thickness / railings are the client's (HROT states no thickness for a scenario bridge); a material HROT names would win once it sends one | |

## ⭐ U-64 / U-65 / U-66 Night sky, jungle green, the hose's water arc — and the wake's lost material *(unreal-ig, `2026-12-28`; build-state: BUILT — U-66 live ✅ bt-range, U-64 stills, U-65 levels rebuilding)*

🔒 User: *"could we have some moon and celestial bodies at night? can we add some ambient light at night so it is never pitch black"* · *"the island
vegetation (the trees, not the palms) is very light green almost light gray"* · *"hrot added water spray arc, gateway implemented it, unreal needs to
render it"* ([NOTE CE-11139](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Liquid_Stream.md), gateway DD-050 `0e8d7db`) · *"the moving speed boat
was missing wake - how to make sure the wake is present for any moving ship?"*

| piece | as built | why |
|---|---|---|
| ⭐ U-64 night FLOOR (`UHrotSky::Apply`) | a transient overhead directional light (no shadow, `SpecularScale` 0, no fog shaft, blue-white), `hrot.sky.NightFill` lux (0.6) × (1 − smooth(−4°, +2°, sun)); night exposure bias `hrot.sky.NightBias` (−1.5, was −3) | 📐 a moonless night was BLACK: the sky light re-lights from the captured sky, black once the sun is down. ⚠ a floor that came in only by −10° left a −6° twilight darker than the night (stills `2026-12-28`) |
| ⭐ U-64 STARS | a transient 100 km dome (`/Engine/EngineSky/SM_SkySphere`) with `M_HrotStars` (`hrot_sky_assets.py`: additive, unlit, no fog; the engine's `T_Sky_Stars` ×10, cubed; masked below the horizon by the view ray), `HrotStars` = `hrot.sky.Stars` (10) × (1 − smooth(−12°, −6°, sun)) × (1 − 0.9 cover) | the moon was already HROT's (a light + the atmosphere's disc) — it shows when HROT puts it up |
| U-64 `hrot.sky.Test sunEl moonEl lit [octas sunAz moonAz]` | poses the sky with no HROT — stills by `-ExecCmds` on a look level (`?game=/Script/HrotDps.HrotDpsGameMode`, or the game mode's timers never start) | tuning by measurement |
| ⭐ U-65 jungle leaves (`hrot_look.py jungle_leaves / leaf_override`) | `/Game/Hrot/Flora/M_HrotJungleLeaves` on the pack's own jacaranda textures: luminance × `HrotLeafTint` (0.40, 0.85, 0.20) mixed 0.85, two-sided foliage, rougher, specular 0.3 — set on the jacaranda's LEAF slot of its scattered instances | the pack's leaf material is a plain DefaultLit texture (no parameters) of a pale grey-green leaf; ⚠ `ScatterInstances` sets slot 0 only (the branches) |
| ⭐ U-66 the WATER arc (`AHrotLiquidStream`, `UHrotDpsWorld::OnLiquidStream / TickLiquids`) | HROT's arc as sent, never further: 20 bent `/Engine/BasicShapes/Cylinder` pieces (spline meshes) through `P(t)`, radius 3 cm + tan(half) per cm (≤ 150 cm), `M_HrotLiquidStream` (`hrot_stream_assets.py`: translucent, the foam texture running along it); a mist puff where it lands (steam when it lands on / in a building), none on `Aim` | 📐 live `fw-hose-through-window`: water 0.6 s, Inside House A room 1, 8 l/s — the arc ends in the window, the room goes out |
| U-66 the FLAME stream | drawn ONCE by the existing flamethrower look, aimed at the stream's `Landing` (`FEnt::bFlameStream`) | the gateway: a flamethrower arrives on both `FlameJet` and `LiquidStream` |
| ⭐ the WAKE's material | `M_HrotWake` rebuilt; `hrot_water_waves.py mpc()` KEEPS the collection's parameters and only adds missing ones | 📌 the U-61 surf rebuild re-made `MPC_HrotWaves`'s parameters (new ids) ⇒ `M_HrotWake` failed to compile (`CollectionParameter has invalid parameter None`) and every wake drew as the default material — the speedboat's wake WAS made (logged) and invisible. Only the water and the wake use the collection (measured) |

⏳ the firefighter holds no hose model · a submerged sub (its kit is under `Boats/`) would draw a surface wake.

## ⭐ U-60 / U-61 / U-63 The islands look and sound tropical — plants, surf, island beds *(unreal-ig, `2026-12-27`…`28`; build-state: BUILT, levels rebuilt — no live run yet)*

🔒 User: *"tried to add to the project some tropical and other vegetation for the islands … Tropical Island Environment project … seems interesting"* →
*"yes pls use the tropical island, import from there"* · *"what about the waves on the beach"* → *"ok"* · *"oh yes the ambient sound would be great"*.
⭐ Terrain's shore sand (CE-5511, [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Terrain_Shore_Sand.md)) built the beaches (Ko Phawt 1.9 → 36 ha); the IG draws them as before.

| piece | as built | why |
|---|---|---|
| ⭐ U-60 `"flora": "tropical"` (look option) | `look.py find_tropical`: woods = 2 of 5 the pack's ORIGINAL jacaranda + coconut / royal palm + a 5 m island tree; lone trees = 4 palms; shrubs = Megascans cat / Alexandra / tropical palm + 2 small island trees; ferns = the pack's (×2), leather fern (×1.4), zamia (×1.2) (`hrot_look PLANT_SCALE`, specific names first). A set missing from the project keeps the beech | 📐 measured (bounds, LOD0 tris): the pack's "island trees" are 2.6–5 m (bushes); pachira 20–28 k tris (left out); Fab "Tropical Plant" is 193 m (left out). ⚠ all-palm woods read as a plantation over bare ground ⇒ the jacaranda's 24 m crown closes the canopy. ⚠ the pack's "New" jacaranda never drew (its base 2.4 m above its origin) ⇒ the original (`E11_TreeRestore`) |
| the pack in the project | `/Game/E11_TropicalIsland` copied whole (not its Demo / Maps / HLOD / Promo; its outside `/Game/` strings are import notes); `.gitignore`d like every bought pack | 📌 its materials lacked the instanced-mesh usage flag ⇒ `scripts/unreal/hrot_material_usage.py` ("folders" mode) set it on 22 |
| ⭐ U-61 the SURF (`hrot_water_waves.py`, look only) | white foam over the water colour: the BREAKERS = the crests of HROT's live wave sum (h / Σ amplitudes > 0.35) where 0.2–3 m deep; the SWASH = a lapping edge < ~0.5 m deep, two slow pulses (8 s, 13 s); both broken by the Water plugin's tiled foam (4 m, 1.6 m, drifting). Standard nodes only | ⛔ the pack's shore foam is Custom-HLSL bands over a distance map baked for ITS island, and its ocean is the Water plugin's (its own waves, not HROT's) ⇒ ours rides what every tile already carries (UV1 = HROT's shoal, sea / lake) |
| ⭐ U-63 the ISLAND BEDS (`UHrotSoundscape`) | the pack's four loops as beds: `amb/jungle` (Amazon forest: in the woods), `amb/birds_insects` (land by day), `amb/surf_breaking` (½ the ground within 60 m is sea: a beach), `amb/surf_lapping` (150 m); only where the pack's trees stand (`bTropical`); the sea = 12 traces on a ring, the ground below the sea tiles' level (the median of the `_Water_` meshes). Own volume `IslandVolume` = 1 (`hrot.snd.Island`), ⛔ the library's beds stay at 0 (user `2026-11-21`) | a finished island bed restarts (the pack's waves may not be flagged as loops) |

⏳ a live run on `archipelago` (the surf on HROT's waves, the beds by ear) · the pack's ocean / shore-foam materials not used.

## ⭐ U-59 The sea past the terrain's edge, and HROT's paved surfaces *(unreal-ig, `2026-12-27`; build-state: BUILT, levels only)*

🔒 User: *"Terrain lane remove apron for some cases where it does not make sense"* → *"Go"*. Terrain (`33b7d6b436`): CE-5505 the band past a sea edge is
the sea bed (`band.seaLevel`), CE-5506 `hrot-ig-export surfaces` (a runway's strip and pads), CE-5507 / R-5081 no band past a sparse terrain's outer
(`"beyond": "edge-held"`, top-level `seaLevel`). Our v2 reader needed no change (a part with no `over` is a root; the composite ranks by kind).

| piece | as built | why |
|---|---|---|
| ⭐ `seaApron` | `terrain-to-unreal` writes `frame.json` `seaApron {level, cell, inner, outer}` (local m): v1 — the band's rectangle round the core when `band.seaLevel` is set (cell = band cell / 2); v2 — the outer grown by `--sea-beyond` (default 8 000 m) when `seaLevel` is set and there is no band | HROT draws nothing past a sparse outer now — a 20 km sea would end on an edge in the sky. Look only: HROT's sea polygon stays the terrain's |
| water sheet | `hrot_water_mesh.py` lays four strips round `inner` (each its own lattice from the terrain's edge outwards, the last cell clamped), flat at `level`, waves on; every body with a `level` is clipped (cells clamped) to `inner` | no coplanar overlap at the edge (two translucent sheets read as a darker line) |
| wet bed outside the cover | `hrot_look` `textured_ground(uv=)`: with `--sea-bed-level`, ground OUTSIDE the cover map's UV square is the wet bed wherever it is under the sheet | 📌 the band past Peleliu's sea edge drew as a green meadow under clear water — the cover's clamped edge pixel is not the sea there |
| ⭐ paved | `terrain-to-unreal --surfaces <surfaces.geojson>`: its `kind: paved` polygons (else the world's own `paved` surfaces) join the roads mask as asphalt areas | Peleliu's runway was a grass clearing; now HROT's strip — 45 m since CE-5509 (terrain `5a35ac6c59`: the runway fills its treeless band, capped at 45 m, woods 20 m back), re-imported the same day |
| ⭐ the cover's PADDING is sea | `terrain-to-unreal` `write_look(apron=)`: cover-mask pixels outside `inner` get water (G) — the material still keeps a bed above `--sea-bed-level` dry | 📌 user: *"what are the green bands where there should be plain sea?"* — the cover map is padded 40–100 m past the core and that margin had no water drawn, so the bed under the apron sheet read as a green frame round every terrain |
| `look.py --water-args` | the 20 km map passes its `--fine` boxes here as well as to the separate water run | look.py re-runs `hrot_water_mesh.py` itself, so its arguments decide the sheet the level gets |

⏳ HROT's side ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Terrain_Band_Past_A_Dry_Edge.md)): past a DRY core edge the band holds the land 4 km out —
`arch-peleliu` 37 km² of invented land (a ribbon off the south tip, a plain to the north).

## ⭐ U-58 The archipelago drawn — `arch-phawt` (was `arch-karst`), `arch-peleliu`, `arch-lipe`, `archipelago` *(unreal-ig, `2026-12-27`; build-state: BUILT, levels only — no live run yet)*

🔒 User: *"Archipelago ready, pls import"* (terrain's [landed note](../../blueprints/batches/NOTE_Terrain_To_UnrealIg_Archipelago_Landed.md), on `terrain`). Real islands
(Phang Nga karst, Peleliu, Ko Lipe) from OSM + Copernicus + ESA WorldCover; built in HROT-live at `terrain` `9f10d54676` (`hrot-terrain-synth --preset`,
`hrot-terrain-import` — ⚠ needs `netconvert`: `HROT_SUMO_HOME`, else no roads), then the usual chain (`look.py --sea-bed-level 0`).

| piece | as built | why |
|---|---|---|
| ⭐ `sand` | `terrain-to-unreal`: cover **B = 51** (0.2) under HROT's `surface: sand` (below the meadow's 128..255); `hrot_look`: `sand_mask` (1 at 0.2, 0 by ±0.08) mixes the **soil surface paled** (×2.5 / 2.3 / 1.8) over the ground; no landscape grass and no near-view grass on it | CE-5503 (HROT's new kind); no sand surface among the installed Megascans |
| ⭐ objects on the FINEST ground | `terrain-to-unreal` `refine`: forest trees, lone trees, shrubs, clutter, near grass, building bases and views take their height from the 1 m inset under them; the composite only places the masks | the 20 km outer forces a **5 m** look composite (`--look-cell-max 5`, as `sparse-sea-mini`) — 1 000 houses and the karst-top woods would sit on 5 m heights. Ko Lipe draws the same in `archipelago` as in `arch-lipe` |
| ⭐ several fine water boxes | `hrot_water_mesh.py --fine "box;box;box"` (each snapped out to the far lattice; the far grid skips every box) | one box round three insets 15 km apart was ~14 × 13 km of fine cells; built: 6.4 M cells, 1 718 tiles, 92 s |
| levels | ~~`arch_karst_look`~~ (SUPERSEDED, next row) (632 s), `arch_peleliu_look` (399 s), `arch_lipe_look` (461 s), `archipelago_look` (1 714 s) | HrotUnreal — the water pass exits 0xC0000005 after "saved" on two of them (as beach-yard) |
| ⭐ `arch-phawt` replaces `arch-karst` (`2026-12-27`) | terrain CE-5510 ([NOTE](../../blueprints/batches/NOTE_Terrain_To_UnrealIg_Arch_Karst_Replaced_By_Arch_Phawt.md)): Ko Phawt, Mergui Archipelago, 5 393 × 6 580 m; built at `terrain` `5f36f1f0a9`: `arch_phawt_look` (765 s, 862 water tiles) and `archipelago_look` again (1 390 s; the phawt inset's collar 1250..6150 × 6950..13050 → its fine water box). `arch_karst_look` and every `arch_karst` asset deleted, with 25 `archipelago` tiles of the old inset no level references | User: *"Terrain lane updated the terrain please reimport"* · *"make sure there are no green bands instead of water"* — stills: plain sea round both |

⏳ HROT's side ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Terrain_Archipelago_Band_And_Runway.md)): the band around a sea terrain is LAND (median +12..+19 m:
a meadow beyond a straight shore) · Peleliu's runway reaches us as a centreline only (expanded on load). ⏳ Ours: a tropical tree set + palms · a cliff material
for the towers' walls (the top-down ground stretches) · a live run (`ar-*` scenarios; the editor and gateway in HROT-live need the rebuild first).

## ⭐ U-55 Sparse terrains drawn — `sparse-sea-mini`, `sparse-land-mini` *(unreal-ig, `2026-12-24`…`26`; build-state: BUILT, live ✅ both; builds on U-29 v2)*

🔒 User, live: *"a band cut out from the water surface"* · *"the shallows' bed drew as a second blue water"* · *"in low LOD from distance the inset seams are
very visible"* · then on the cap tried for that: *"pls revert to previous, now the low LOD is way less detailed … completely smoothing out the cut in the
mountain ridge where the road is"*. Note to zones (the v2 exporter): in the `37b130f4b7` commit — `hrot-ig-export ground` for terrains WITH INSETS
(schemaVersion 2, frozen), from the COMPILED terrain in the compiled frame, the collar on both lattices.

| piece | as built | why |
|---|---|---|
| ground | U-29 v2 parts (band, outer, insets) from HROT's own v2 export (zones `810ac4111c`, CE-5094) | 📐 against the stand-in, 18 412 harbour posts differ by up to 0.97 m (HROT levels its roads) - the stand-in is retired |
| composite order | the look composite paints by KIND — band, then outer, then insets — not by cell size alone (`03189e77d2`) | 📐 on HROT's export the band has the OUTER's cell, so the band (posts sunk under the outer) could paint last: 93 942 trees stood at 9.4 m under a 62–121 m hill. After: median 0.00 m against HROT's posts |
| the sea | `look.py --sea-bed-level <m>` (opt-in): the ground under the sheet is a wet sand bed, wet only BELOW the sheet by the pixel's height, no grass there | the shallows' bed drew as a second blue water, grass showed through, a quay wall half blue. `sparse-land-mini` uses it too (60: its river bed) |
| water mesh | `hrot_water_mesh.py` vectorised + a `--fine` box at 1 m inside a `--far-cell` sheet; the box snapped OUT to the far lattice (`5443f50f91`) | 📐 a 20 km sea was ~100 M cells at one cell size. The box edge at 17 150 on a 20 m lattice dropped the far cell it touched: a 10 m × 2.4 km strip had no sheet. A scan of every 50 m line now finds no gap |
| size caps | `terrain-to-unreal --look-cell-max`; the roads texture capped at 8 192 px | 📐 a 20 400 px texture stopped the level half-built |

| ⛔ rejected | the one fact |
|---|---|
| cap the insets' landscape LOD (`--inset-max-lod 3`, `18d899ca56`) | far away the inset lost its detail - it smoothed out the road cut through the ridge (user); reverted `f67d328fad` |

⏳ The far-view inset seam (Unreal's landscape LOD drops the inset's edge vertices at distance; U-29 v2's skirt covers the near view) — next try: a skirt on
the EDGE only, the inset's LOD untouched · `sparse-sea-mini` rebuilt with the kind order · its roads texture came out empty · U-29 v2's ②–③ still open.

## ⭐ U-54 Crew-served weapons as models — mortars, howitzer, minigun, Flak 88, sentry, the technical; five vehicles *(unreal-ig, `2026-12-25`; build-state: BUILT; 609–612 + the pickup wired, the gun-on-carrier kits ⏳)*

🔒 User `2026-12-25`: *"could you please import these make them (the machine guns) turnable on their mounts and tell hrot their dimensions and types and
for manned ones, the points where to seat a character with what pose to look right? maybe hrot already supports some"* ⇒ 📄
[NOTE to backend: crew-served weapons](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Crew_Served_Weapons.md) (sizes, pivots, muzzles, seats with poses, the asks).

```mermaid
graph LR
  W609["HROT 609 / 610 / 611 mortars · 612 105 mm (DIS class 10 / 5)"] -->|"KitsByType (NEW) - were the 5 m box"| WK["Weapons/DA_Ws_Mortar* · DA_Ws_HowitzerM10 (AHrotVehicle: turret = traverse, gun = elevation, seats)"]
  T104["HROT 104-110 pickup / technicals"] -->|"KitsByType (was the city truck)"| PK["Vehicles/DA_Pickup_Technical (post top 1.88 m = HROT station 1.6 + 0.3)"]
  G600["HROT 600 / 601 / 602 / 608 (fixed gun 42)"] -.->|"still the roof MG: GunOnCarrier draws a static mesh"| RM["SM_HrotRoofMg"]
  G600 -.->|"⏳ kits built, not routed"| GK["DA_Ws_HmgPintle · DA_Ws_MinigunM134 · DA_Ws_SentryDarwin"]
```

*What the picture shows: a ground weapon is just a kit (no weapon class); the dashed edge is the work left - a gun ON a carrier still bypasses kits.*

| decision | why |
|---|---|
| ⭐ every barrel laid LEVEL in its mesh about its trunnion (`b16_bake.py`: the PCA axis turned onto +X) | HROT's GunPitch is an elevation from the horizontal: a mortar modelled at 77° would draw 77 + 65° |
| ⭐ a weapon kit's seats in HROT's order, the rider's hips at the seat (stand 0.95 / kneel 0.60 / sit 0.12 m over his feet / cushion); only SIT has a clip | 📐 the Lyra crouch clip as a seat pose tumbled the rider (lab) ⇒ a kneeling man is HROT's stance; ⚠ the lab's bare mannequin has its origin at the FEET (floated by its hip height) - the IG's soldier Blueprint, at the hips, is what the seats are for |
| ⭐ the 81 mm = the M224 ×1.27, the 105 = the 152 mm M-10, the HMG = the technical's own gun | no model of those yet (the M2 and the 2A65 links were not downloaded) |
| ⭐ converter (`hrot_gltf_kit.py`): `--up`, `--scale`, `_`-parts left out, `seg` cuts (a slanted cradle), mirrored nodes re-wound | the minigun's file, the M120's ammunition, the M-10's cradle inside its shield's mesh |
| ⚠ a mortar's bipod yaws with the tube but does not fold; the Flak's pedestal drawn ×0.35 (trunnion 2.45 m, the model's 3.75) | drawing only |

| ✅ pictured `2026-12-25` (`hrot_vehiclelab.py`, US soldier body in each seat) | the tubes at 65°, the M-10 at 15°, the Flak at 30°, ZSU / Fennek turned; gunners kneeling at the sights, loaders at the muzzles; the technical's driver seated, its gunner standing at the HMG on the post |
|---|---|
| ✅ also `2026-12-25`: the **Damen LSV** (`Boats/DA_Ship_DamenLSV`, HrotUnreal `695986c`; [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Damen_LSV.md)) | an UNTEXTURED model painted by place and facing (`damen_paint.py`, scratch): antifouling / boot-top by the water line (assumed 3.0 m over the keel), decks = faces up, superstructure = above the deck + 0.8 m. ⚠ glTF colours are LINEAR: 0.36 drew a pale grey in the sun - hull 0.10, superstructure 0.28 |
| ⏳ | HROT's seat places / poses (the NOTE's ③), types for ZSU-23-4 / Fennek / F/A-18C / police Defender / Flak 88; routing 600 / 601 / 602 / 608 to their kits (GunOnCarrier learns kits); live check of 609–612 |

## ⭐ U-53 Magura V5's FPV bay and the Magura V7 *(unreal-ig, `2026-12-25`; build-state: BUILT, waits for HROT's types; HrotUnreal `a7b5347`)*

🔒 User: *"they should be able to carry a swarm of FPV drones … released using some kind of bay opening mechanism"* · *"just scale up the existing V5 …
the same with the existing model of a missile … V7 should also have a slightly different color"* · *"two-part door and each part tilts up. The HROT will
control it like one single"*. Note to HROT: [NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md).
⛔ Nothing new is drawn by new code: the doors are U-39 hinged parts — `AHrotVehicle::ApplyState` turns EVERY hull part with an `OpenAngle` by the one
`Open` value (`HrotVehicle.cpp:301-311`), so one HROT opening drives both leaves.

| kit | moving parts | how it was built (`b15_build.py`, scratch) |
|---|---|---|
| `NC/DA_Usv_MaguraV5` (one kit for the strike and the FPV types) | `BayDoorL` / `BayDoorR`: 100° about (125, ∓32, 70) cm of their meshes, axes ±X (the OBJ import flips y: the port leaf is at Unreal y < 0) | the deck's top skin (z > 0.6, normal up) clipped to the hatch x 0.85 … 1.65, \|y\| ≤ 0.32 and split at y 0 into the two leaves (the deck's own texture); a dark bay box under (floor 0.30 above the keel) |
| `NC/DA_Usv_MaguraV7` | none (the missiles are fixed: no stores-left on the wire) | the V5 body scaled (x 1.257, y 1.40, z 1.30) to the published 7.2 × 2.1, its texture tinted blue-grey; a launcher (boxes); the Harpoon mesh scaled (x 0.648, across 0.45) to 3.0 m × Ø 0.12, twice, 8° up; water line 0.476 at 3400 kg |

## ⭐ U-52 Two ferries and a cutter — the LCT's bow ramp, the cutter's aft turret *(unreal-ig, `2026-12-25`; build-state: BUILT, routed `2026-12-26` by TKB type 158 / 159 / 160; HrotUnreal `b93c2b2`)*

⚠ **`2026-12-26`, live (user, `os-carrier-sails`: *"Cinderella is rendered as gray block"*):** HROT gave the kits their types after they were built (CE-5121: `TkbEntityTypes.Ship_CarFerryLct` 158, `Ship_CruiseFerry` 159, `Ship_Cutter` 160) and the client's type table never got them, so all three fell to the box. Now in `KitsByType` beside the carrier (139).

⭐ **U-52b `2026-12-26` — the garage LIT** (user: *"There is no inner floor shown for cinderella … is that just Unreal is not rendering the inner floor?"*). HROT has the floor (`assets/buildings/cinderella-garage.building.json`: z +2.13, x −90.7 … +40, every piece *merged* = the model draws it), and the kit's `CarDeck` part drew it at the same height (8.73 above the keel = 6.60 + 2.13) — ⛔ but dark grey (0.12) in a closed, unlit box: it read black. ⭐ Fix on the drawing side: the deck 0.42 grey, the walls 0.70, the lanes brighter (`cin_cardeck.py`, scratch), and **kit lights** — `UHrotVehicleKit::Lights` (`FHrotVehicleLight`: hull-space point, candela, radius, colour; shadowless, attached to `Lift`), set by `hrot_vehicle_kit.py`'s `"lights"`: 14 at 500 cd, radius 14 m, ceiling height, x −85 … +35 m, y ±6.5 m. Checked in the vehicle lab through the open stern (HrotUnreal `5669536`).

🔒 User: *"pls import the ferry ship. i will need its front ramp tiltable so that vehicles can go in/out. tell HROT the technical parameters."* ·
*"also one small ship with a gun turret"*. Note to HROT: [NOTE_UnrealIg_To_Backend_Ferries_And_Cutter](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md).
⛔ Nothing new is drawn by new code (the converter reads a spec-gloss glTF's diffuse as its base colour now: the cutter was white): the ramp is U-39's hinged part (`OpenAngle` × the opening's progress), the turret U-39's `turretTurn` (modelled aft).

| kit | from | moving parts | how it was cut |
|---|---|---|---|
| `Boats/DA_Ship_FerryLCT` 65.6 × 11.4, water line 1.65 (est. ~700 t) | *Korean LCT Type Car Ferry* (inches, 1:1) | the bow **ramp**: 35° down from closed about (2362, 0, 249) cm of its mesh = the car deck's forward edge, axis +Y | ⭐ every node is "Material2" ⇒ `hrot_gltf_kit.py` now matches a part pattern against `#<node index>` too (the ramp is node `#14`) + a cut box for its outer skin (\|y\| < 3.7: the bow walls' inner faces stay) |
| `Boats/DA_Ship_FerryCinderella` 191 × 29, water line 6.60 (the published draught) | *Viking Line M/S Cinderella (1989)* | the **stern door** (HrotUnreal `c5bbc5e`): 81° down from closed about (−9070, 0, 873) cm of its mesh, axis −Y; + a drawn **garage** part (floor z 8.73 above the keel, x −90.7 … +40, y ±13) | the door is the model's dark red transom panel (`Mat25`), cut, then clipped at its hinge line (`cin_post.py`, scratch: its foot stays behind the stern lip); the red transom panel drawn behind it is removed inside \|y\| < 9.65; the garage is generated (the shell is hollow). ⚠ the garage height is the model's door (8.86 m), not the real 4.8 m deck |
| `Boats/DA_Ship_Cutter` 26 × 7.5 (⚠ estimated: a stylised model), water line 4.30 above the prop tips | *Coast Guard Cutter 3D* (one mesh) | twin turret aft (ring −855, 0, +265; trunnion −940, 0, +390 cm), `turretTurn` 180, muzzle 3.6 m | two cut boxes: the gun house (z ≥ 6.95: not the deck strip; x ≥ −10.95: not the stern rail) and the barrels (taken from the body too: their tips lie aft of the gun house box) |

## ⭐ U-51 A vehicle's air drop and an air show's display smoke *(unreal-ig, `2026-12-24`, CE-11137 / CE-11136; build-state: BUILT, live ✅ `2026-12-25`)*

HrotUnreal `54a0d0a` (the platform mesh, the MB-339's nozzle at its tail cone x −5.30 / z 1.30; HROT's MB-339 is TKB 419 → `DA_Air_MB339`). HROT's notes: [cargo drop](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Cargo_Drop.md) (gateway DD-049) · [display smoke](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Render_Display_Smoke.md) (DD-048); our ask: [MB-339 and smoke](../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_MB339_And_Display_Smoke.md).

```mermaid
classDiagram
  class UHrotDpsWorld {
    +OnVehicleLook()
    +TickDescent(Real)
    +TickCargo(FEnt, AActor, Now)
    +TickDisplaySmoke(Real)
  }
  class FEnt {
    +CargoKind, CargoPhase, CargoFailed
    +bCargoRigged, bCargoTouchedDown, CargoBox
    +bDisplaySmoke, SmokeRgba, SmokeLastU, SmokeEpoch
  }
  class UHrotShotRenderer {
    +AddPuffTinted(At, sizes, life, colour, Tag)
    +RemovePuffs(Tag)
  }
  class UHrotVehicleKit {
    +SmokeNozzle
  }
  class AirborneMeshes {
    +SM_HrotCanopy_Round
    +SM_HrotCanopy_RoundFallen
    +SM_HrotRope
    +SM_HrotCargoPlatform
  }
  UHrotDpsWorld --> FEnt
  UHrotDpsWorld --> UHrotShotRenderer : trail puffs, existing
  UHrotDpsWorld --> UHrotVehicleKit : nozzle
  UHrotDpsWorld --> AirborneMeshes : DescentPart, existing
```
*What the picture shows that prose hid: nothing new draws either effect — the cargo drop is U-49's canopy / rope parts and the smoke is the missile trail's puff list, with a tag added so ONE aircraft's trail can be taken away.*

```mermaid
sequenceDiagram
  participant G as gateway (VehicleLook)
  participant W as UHrotDpsWorld
  participant R as UHrotShotRenderer
  G->>W: DisplaySmokeOn / Rgba / Since
  loop every frame
    W->>W: the nozzle's world point from the kit SmokeNozzle, else the rear of the hull
    W->>R: a puff every 1.5 m since the last in its colour, 3 m to 22 m over 45 s, tagged by the entity
  end
  Note over W,R: a new TimelineEpoch, a replay seek: RemovePuffs(Tag), the trail starts again
  G->>W: DescentKind CargoDrop, phase, start, rig
  W->>W: TickCargo: platform, 3 canopies (opening, failed = streamers, collapse in Landed), 4 slings
```

| decision | why |
|---|---|
| the cargo canopy = the man's round canopy ×2 across, its axis tilted from ONE confluence 5 m over the deck to a skirt 20 m up, 11.6 m out (one ahead, 120° apart) | its own lines meet at its origin ⇒ they ARE the guide's eight lines a canopy; only the four slings are drawn (the rope mesh, aimed) |
| the platform = a unit box (`hrot_parachutes.py`) scaled to the vehicle's own box +1 m / +0.6 m, its top the deck | the box is measured ONCE before the platform is added (it would grow it) |
| the smoke reuses the shot renderer's puffs (`MaxPuffs` 6000 → 24000) | ⛔ a second trail system; five 45 s trails ≈ 5 × 3600 puffs. ⛔ HISTORY: 1 m puffs every 3 m (`MaxPuffs` 14000) — live they drew a string of beads |
| ✅ live `2026-12-25` (`demos/air/as-trio`, airfield) | smoke on at 44 s in HROT's three colours (#FFFFFF, #009246, #D0202A), off at 95 s, on again at 200 s: three continuous ribbons. Cargo drop (`ab-c130-heavy-drop-raid`): HMMWV 1005 / 1006 exit at 59 s, deploying 60.6 s, canopy 64.6 s, landed 110.7 s (touched down), descent off ~112.7 s; three canopies with lines, the platform under the rigged load, the collapse on landing |
| ⚠ HROT finding (reported, [note](../../blueprints/batches/NOTE_UnrealIg_To_UiIntegration_Cargo_Drop_And_Smoke_Live.md)) | before the exit the rigged HMMWV is drawn ~10 m aft of where HROT holds it, under the tail: HROT places it in the hold (+1.26 m fwd, −1.65 m = the floor, probe at 30 s) but sends its velocity 0 while it flies with the Hercules at 65.6 m/s ⇒ the client dead-reckons it standing still. ⛔ Not masked here (no velocity borrowed from the carrier); the C-130's own frame is right (CG body, feet 2.70 m below, received) |
| a seek clears the trail, never rebuilds it | one look sample cannot give the path flown before it (our note §3; the guide agrees) |
| ⏳ not built | the client's own switch (`ControlFrame.SmokeSeq`, S-5): the smoke is switched by HROT / the gateway; the IG has no director UI. Wind drift: the puffs rise 0.15 m/s, no wind |

## ⭐ U-50 The user's downloaded models — converted, credited, wired in *(unreal-ig, `2026-12-23`; build-state: BUILT, live ⏳)*

🔒 User: *"are they usable instead of our existing usually much more ugly models?"* · *"please keep importing what you can"*. Sketchfab CC-BY downloads
(credits: HrotUnreal `THIRD_PARTY.md`). ⭐ CC-BY-NC models ARE usable (user `2026-12-23`: *"This is really just a demonstrator … The only real customer is the internal customer in my company"*) - kept under `/Game/Hrot/Animals/NC` and marked NC in `THIRD_PARTY.md` so they can be dropped in one step; ⛔ NoDerivatives ones still refused (Doberman: converting is a derivative). ⛔ HISTORY: NC was refused until then (my caution, not a ruling).

| tool | does |
|---|---|
| `hrot_gltf_kit.py` | a glTF vehicle → kit parts in HROT's frame (node regexes, box cuts for a gun / rotor / door leaf, the real length, the origin under the middle); keeps each material's `doubleSided` and alpha cut-out (📐 measured: imported one-sided, the truck's box wall vanished) |
| `hrot_kit_assets.py` | the parts + base-colour textures into `/Game/Hrot/Vehicles/<name>`; two-sided / masked instances as the glTF says |
| `hrot_gltf_clips.py` | a rigged animal: one chained take cut into named clips (pose strips found the cuts), the meshes merged into ONE body, scaled and centred IN THE FILE (⚠ a scaled actor would shrink its riders) |
| `hrot_vehicle_kit.py` | + `"gear"` parts, + rotor parents (`MAIN_ROTOR` / `TAIL_ROTOR` in hull space; the actor places them about the hub) and pivots / rates |

| HROT | drawn as now | moving parts |
|---|---|---|
| T-72 (1.1.222.1) | `DA_Tank_T72` (T72M1, DustyMojito) | turret, gun |
| box truck 1053 | `DA_Truck_Box` (Truck, ROY), 11.6 m | two rear door leaves (the first opening) — ship asked to fit 1053 (CE-12045) |
| AH-64 (+ the flame AH-64 by prefix) | `DA_Air_AH64` (AH-64D, M. M. Arrafi) | main + tail rotor |
| F-16, A-10, any aircraft | `DA_Air_F16D` (F-16D Block 60, M. M. Arrafi) | — |
| horse / dog / ~~cattle~~ | `DA_Animal_Horse` (rider seats) / `_Dog` / `_Cow` (⛔ cattle no longer: it cannot walk - kept for a walking cow's return) | clips: gallop, walk, idle, graze / run, idle, walk / idle, rest, attack, death |
| poultry (`2026-12-23`) | `DA_Animal_Chicken` (stylized chicken, AnimalMesh 3D, CC-BY-NC), 0.4 m (was the crow ×1.6) | walk (also for run), pecking idle, sitting (rest); ⚠ no death clip ⇒ a dead chicken shows its idle |
| cattle (`2026-12-23`, user: *"use the buffalo in place of the cow … Maybe later I will find a cow which is animating"*) | `DA_Animal_Buffalo` (stylized buffalo, AnimalMesh 3D, CC-BY-NC), 3.0 m long, 1.6 m high | idle, walk, run, lying (rest), attack, death - and 13 more clips imported (shot, fall, get up, jump, hoof scrape …) |
| UH-60 (all three variants, 1.2.225.21) | `DA_Air_UH60b` (UH-60, Hurricane) | its own open cabin door: four riders a side on the sill (40 cm apart, legs out), the door gunner forward of them with the roof MG at his lap (seats 8 / 10 aim it), the gunner window glass cut; main rotor cut; fast-rope ropes come from HROT's `RopeAnchors` (no kit data). ⚠ tail rotor not cut |
| ⚠ fixed 2026-12-23 | every converted model was MIRRORED | the converters wrote OBJ y = −HROT y, but Unreal's OBJ import flips y itself: a model's left came out on its right. Both writers (`hrot_gltf_kit.py`, `hrot_c130_gltf.py`) now write y as it is, and every kit was re-imported; the truck's door hinges and the Apache's tail-rotor pivot moved sides with it |
| M1 Abrams, M67 (1.1.225.1) | `DA_Tank_M1` (M1 Abrams, Artem Goyko) | turret, gun cut from one mesh |
| kits, no HROT type yet | `DA_Tank_Leopard2` (Leopard 2 Revolution) · `DA_Tank_T62` (T-62A) · `DA_Air_CH47` · `DA_Air_MH6` (all Muhamad Mirza Arrafi) | tanks: turret / gun cut; CH-47: two counter-rotating rotors (the aft one on the tail-rotor slot, its axis vertical) with the parked drooped blades cut WITH them; MH-6: turned 135° in its file (`--yaw`), length from the fuselage (`measureBelow`), its see-through glass drawn as a dark pane. ⏳ mapping waits for HROT types |
| kits, no HROT type yet | `DA_IFV_Jaguar` (turret / gun) · `DA_Air_RAH66` Comanche (main rotor; its blades cut by an `outside` radius - they lie over the spine) · `DA_SAM_PatriotLauncher` · `DA_SAM_PatriotTruck` (launcher + MAN truck) · `DA_Truck_TrmRadar` (radar up) · `DA_Air_Cessna172` (Sousinho; the rest Muhamad Mirza Arrafi) | static apart from the named parts; ⚠ the Comanche's fenestron fan is not cut (buried in the tail), the Cessna's propeller does not turn |
| ⭐ the USS Enterprise (CVN-65), `2026-12-23` | `Boats/DA_Ship_CVN65` (Muhamad Mirza Arrafi), 342.3 m; the boats' frame (mid-length, the hull's centre line - the model's is 3.45 m off its bounds' middle - the water line = the boot-topping band's middle, keel −11.0); flight deck z +19.54, flat; under `Boats/` ⇒ a wake | 📄 [the deck for HROT's moving building](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Carrier_Deck.md); ⏳ HROT's type + DIS; the four lifts drawn fixed; no hangar inside |
| ⭐ HROT's Assault RHIB (131, CE-13119), `2026-12-23` | `Boats/DA_Boat_RHIB7` ("navy Boat v2", PVE-visp): the US Navy 7 m RHIB, 7.87 × 2.68 m, water line 0.55 above the keel; 12 seats in HROT's order (coxswain and bow gunner standing, the MG station on the bow step, nine troops on the tubes and the engine-box cushion) | no gun in the model: HROT's pintle MG entity is drawn at the station. ⏳ backend moves 131 from its 11 m design values to the real boat — 📄 [NOTE_UnrealIg_To_Backend_Small_Boats.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Small_Boats.md) |
| kits, no HROT type yet (`2026-12-23`) | `DA_Boat_Inflatable` (red 4.9 m dinghy, the user's RESCUE boat, 8 seats) · `DA_Boat_AssaultBoat` (4.0 m CRRC, 8) · `DA_Boat_Zodiac` (4.7 m RIB, twin outboards, 7; ⚠ 352k triangles, no LOD) | the seats and the box from ONE script, `scripts/unreal/hrot_small_boat_jobs.py` (the kits and the table sent to HROT). 📐 measured: the vehicle lab's default person is spawned feet-first facing +Y — seated riders looked lying and 1 m high; with the body `US_Soldier` the lab is the live actor (hips at the seat, facing +X) |
| ✅ mapped `2026-12-24` (HROT `49dfc087f6`) | HROT answered ([coordinator](../../blueprints/batches/NOTE_Coordinator_To_UnrealIg_Map_The_New_Types.md), [backend](../../blueprints/batches/NOTE_Backend_To_UnrealIg_New_Vehicle_Types.md)): `KitsByType` 133 Leopard 2 · 134 T-62A · 135 Jaguar · 136 / 137 Patriot trailer / MAN · 138 TRM radar · 415 CH-47 · 416 MH-6 · 417 RAH-66 · 418 Cessna · 139 carrier · 140 rescue inflatable · 141 CRRC · 142 fast RIB | by TKB id, not DIS: by DIS they fell to the F-16D, the AH-64 and the T-72. Plugin build ✅; ⏳ not seen live |
| ⭐ asked `2026-12-23` | HROT types + DIS for the ten kits above | 📄 [NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md) |
| ⭐ 26 kits / kinds, no HROT type yet (`2026-12-24`, HrotUnreal `b8a1512`, `54a0d0a`: + the FFG-7 and Type 054A frigates on their water line, the T-72B3, the Harpoon and Angel Arrow missile kinds) | USVs Magura V5 / V3 (`Vehicles/NC`, CC-BY-NC) and Sea Baby on their WATER LINE (from the hull: the lowest surface per 2 cm cell vs the displaced sea water of a mass); the Sea Trident UUV, the Type 209 and a generic submarine, the 533 mm torpedo (also a missile kind) on their HULL AXIS; Orion-E, Chaklun, P1-SUN (drawn in forward flight); Puma, M-ATV, EQ240, Tigr, HEMTT, Foxhound (NC), S-400 (NC), Su-75, UH-1Y, V-22, the Pelican (a game vehicle's fan model) | Puma turret / gun (the turret 0.43 m left of the centre line), M-ATV turret, UH-1Y / V-22 rotors - 📄 [NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md) |
| ⭐ converter, `2026-12-24` | `hrot_gltf_kit.py`: a SKINNED mesh is baked in its bind pose through its joints (the node's own transform ignored, glTF spec - the Pelican); the size and the middle are measured on the vertices a triangle USES (a stray unreferenced vertex - the Sea Trident's 10 m spike - set the length); a part regex list is FIRST MATCH WINS, so the catch-all `.*` part goes LAST. `hrot_kit_assets.py` `"dest"` puts a kit's assets elsewhere (`Vehicles/NC/<name>`). A model turned per node in its file (the S-400: tractor and trailer yawed apart) is straightened by dropping those nodes' matrices | — |
| ⭐ two jet skis (`2026-12-27`) | `Boats/DA_Boat_JetSki` ("Jet Ski (RWB)", KnightOwl, 3.40 m) · `DA_Boat_JetSki2` ("Jet-ski", COCO-3001, 3.30 m), 3 seats each (seat 0 the driver) from `hrot_small_boat_jobs.py`; ⭐ the water line now rasterises the hull's underside per 2 cm cell (📐 measured: sampling triangle centroids missed most cells of a low-poly hull — 0.37 → 0.27, the JetSki2 0.92 → 0.26) | 📄 [NOTE_UnrealIg_To_Backend_Jet_Ski.md](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Jet_Ski.md); ⏳ HROT type; ⚠ the 2026-12-23 small boats' water lines used the old sampling — to recheck |
| ⏳ | C-RAM (stands on its end in its file - needs a pitch turn), the Kiev carrier, train carriages | not yet converted |

Gaps: no horse death (only Horse2 has one, its mesh broken), no cow walk, no dog death.

## ⭐ Filming terrains — `demo-city-green`: parks, paths and greenery as HROT data *(unreal-ig, `2026-12-11`; build-state: BUILT)*

🔒 User, `2026-12-11`: *"the test ones use little minimalistic terrain, which looks ugly and empty as there is no vegetation, no grass, lots of flat
empty areas … likely also in the original HROT terrain so the data are consistent (that might need second copy of the HROT terrain as some scenario
might rely on unlimited visibility)"* → *"no need to add houses. i just need some parks in big empty areas (needs walking paths there) and some
vegetation in other areas"*.

```mermaid
graph TD
  DC["assets/terrain/demo-city (28 scenarios, unchanged)"] --> G["scripts/demo-city-green.py (NEW)"]
  G --> DG["assets/terrain/demo-city-green"]
  DG -->|"SUMO net + 35 footway edges"| NET["SumoNetTerrainLoader → Sim.Scene (HROT map) · hrot-roadscene (Unreal roads)"]
  DG -->|"tree Points"| TR["TerrainWorldParser: trunk prisms (sight, cover, navmesh)"]
  DG -->|"surface scrub / open / water / forest"| SF["surfaces: walked, drawn; forest = woods grid (hides units)"]
  DG --> X["scripts/terrain-to-unreal.py --look (flat grid copy, UL-9)"]
  X -->|"lonetrees.bin · shrubs.bin (NEW)"| L["hrot_look.step_lone_trees (NEW): field / forest beech, young beech hedges, scaled to HROT heights"]
  X -->|"trees.bin (forest)"| F["hrot_look.step_trees"]
  UF["uf-car-shootout"] -->|"terrainName"| DG
```

*What the picture shows that prose hid:* nothing about the greenery lives only in Unreal — every tree, path, hedge and pond is a HROT terrain feature
first, so the sim (sight, cover, movement) and the picture agree; the one look-only layer is the grass. The original terrain is untouched.

| decision | why (measured) |
|---|---|
| a NEW terrain, not an edit of demo-city | 28 scenarios use demo-city; some rely on its open sight lines (premises.json) |
| paths = pedestrian-only edges APPENDED to the net (own dead-end junctions) | a netconvert round trip of demo-city's net moved 9 lanes and added 8 — appending keeps every existing lane byte-identical |
| trees = lone `tree` Points; woods only > 300 m from the fight; nothing within 110 m of it | a lone tree is a 0.3 m trunk; a wood hides units (§11 Terrain World) — `uf-car-shootout` stays 12/12 PASS on the new terrain |
| hedges / shrub beds = `scrub` (walked through, seen over) | HROT's existing low-brush surface (T-2); in Unreal young beeches — a beech hedge is the common Central European hedge |
| species: the field beech + beech forest shapes for every lone tree | the project's Megaplant oak / birch are SKELETAL (U-14) — lime / plane / chestnut (the Central European street and park trees: Berlin's inventory is ~⅓ lime) need assets |

The layout follows the Central European city park: a perimeter walk with an avenue, paths (straight in a square, curving in the landscape park) to a central
round, a pond, lawns with free-standing clumps, shrub beds at the corners; street trees beside the pavements every ~11 m; garden trees and hedges by the
houses. ⚠ HROT's ground is 800 × 800 m (the SUMO net is 4.75 km): the parks fill four empty blocks of that box.

## ⛔ HISTORY — the first open list

| # | question |
|---|---|
| ~~U-1~~ | ✅ answered: no shared memory — local sockets |
| U-2 | the minimal entity snapshot an Unreal client needs (pose, type → its Unreal asset, damage state, pose of a person, effects) — which topics, which rates |
| U-3 | the type → Unreal asset mapping: the DIS type / the TKB class chain (the same key the 3-D map's families use) |
| U-4 | the possessed player: input from Unreal back to HROT (the existing `ManualDrive` / station commands) and the latency it adds |
| U-5 | the terrain: the same height field and buildings as HROT (the terrain package export) so a body stands on the same ground on both sides |

⛔ Not approved as a build; a design comes when the user asks for one.
