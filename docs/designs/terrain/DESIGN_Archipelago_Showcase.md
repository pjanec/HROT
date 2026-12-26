<!--STATUS
state: LIVE
updated: 2026-12-26
build-state: READY-TO-BUILD
current-answer: §1 the map · §2 decisions · §3 the parts · §4 UML · §5 scenarios · §6 build order
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Sparse_Terrain_Build.md — OWNS the coarse outer + fine insets model, the import, the outer navmesh, the boats' layers in insets, the IG export v2; this terrain only USES it
  - ../naval/DESIGN_Water_And_Boats.md — OWNS boat motion, beaching, the boats' draught classes; this terrain gives them channels and beaches
  - ../naval/DESIGN_Open_Sea_Navigation.md — OWNS the open-water route and the berths (Moor, astern); this terrain gives the harbour and the ferry berths
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the submarine; this terrain gives the deep channel and the reef it must avoid
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS the ferries' ramps and decks; this terrain gives the ferry route and quays
  - ../../blueprints/batches/HANDOFF_Coordinator_To_Terrain_Archipelago_Showcase.md — the frame this designs (user, 2026-12-26)
-->
# DESIGN — the ARCHIPELAGO showcase terrain (20 × 20 km sparse sea, Phang Nga-style karst)

🔒 User, `2026-12-26`: *"Can the archipelago be much bigger, like 20x20km of coarse open sea terrain with island insets, some [close] to each other like in Phang Nga Bay
for impressive speed boat runs and chasing and beaches …"* · *"Shrink to 10x10km if 20x20km not achievable"* (when taking the handoff).

## 1. The map

![the archipelago — 20 × 20 km, input frame](archipelago-map.svg)

*What the picture shows that prose could not: where each 1 m inset sits against the deep channel, the reef and the ferry route — i.e. that the submarine's channel runs
between the karst and the harbour island, the reef lies across the karst ↔ beach-island short cut, and the ferry crosses open water clear of both.*

## 2. Decisions — the handoff's leans, measured

| # | the handoff's lean | ⭐ designed | why (measured) |
|---|---|---|---|
| A | sparse preset, 20 km outer at 50 m, 1 m insets | ✅ as leaned — `archipelago` | `sparse-sea-mini` is 20 km at 50 m and loads; `opensea --sparse` (40 km) loads in 16.6 s on a cluster (DESIGN_Sparse_Terrain_Build §14). ⚠ The insets are ~2.7× `bigland`'s area (§3) — the budget is MEASURED in step ② and the 10 km fallback (user) applies if it fails |
| B | karst cluster 15–30 towers in ~4 × 3 km | ✅ **22 towers** in the `karst` inset: radius 40–150 m, 60–200 m high, sides ≥ 75° (a height field: the wall is one to three 1 m cells), forest on each top, 30–200 m channels | the boats' layers live in insets only (CE-5098), so the channels must be inside the inset; the importer cuts each island out of the sea polygon by its heights (CE-5104) |
| C | one large + 2–3 medium islands + skerries | ✅ **harbour island** (town, quay, ferry berth, deep berth for a stern-ramp ship, roads, a village, a helipad, a ridge position) · **beach island A** (a landing beach, a village, a jetty) · **resort island B** (a cove, a jetty, the ferry's far berth) · ~30 skerries in the outer | the skerries are coarse mounds (≥ 75 m radius at 50 m) — no inset |
| D | depth bands | ✅ open sea 40–100 m · **deep channel ≥ 30 m, 3 km wide** S→N between the karst and the harbour island · channels 10–25 m · a **reef < 5 m** across the karst ↔ island A short cut · the harbour basin 12 m at the quay | a surfaced Type 209 (5.5 m) must take the channel, never the reef |
| E | green and sandy cover | ✅ `vegetation/woods.geojson` forest on every island and tower top · palms as trees along the beaches · ⭐ **a NEW surface kind `sand`** on every beach | ⚠ DEVIATION from the fence *"no new terrain model"*: `TerrainSurfaceType` has open / forest / water / scrub / paved and **no sand** (`TerrainWorld.cs:17`, `TerrainWorldParser.cs:470`). It is one enum value + one parser case + the IG export of the kind, exactly the shape of `scrub` (T-2, CE-4429): drawn and walked, no concealment. ⛔ Without it the IG draws grass on beaches — the very thing unreal-ig asked to stop |
| F | a ferry route | ✅ harbour quay ↔ resort B, ≥ 8 m all the way (the Cinderella draws 6.6 m) | the ferry features (drive-on, astern berth) |
| H | ⭐ **runways** (user `2026-12-26`: *"I will need airport runway on one or more of the islands"*) | ✅ **a 2 000 × 45 m runway on the harbour island**, along its long (E–W) axis, both approaches over open sea, a parking apron and a hangar · **an 800 m strip on beach island A** (light aircraft, short take-off) | the airfield model (DESIGN_Airfields_And_Runways §13, AF-16) keeps a runway a TERRAIN FEATURE compiled into the terrain; the generator levels its ground (≤ 1.5 % grade) and keeps its approaches clear, as `AirfieldSynth` does. ⚠ Whether the terrain's OWN feature set can carry the runway (so every scenario has it) or it ships as a scenario preset is measured in the build; the lean is the terrain's own |
| G | two small cuts | ✅ `archipelago-karst-mini` (2 × 2 km of the towers + a channel, one grid at 1 m) · `archipelago-beach-mini` (2 × 2 km: island A's beach + village) | written by the SAME `Height` / features functions, cropped — ⛔ never a second shape |

**Rejected:** a 10 × 10 km first — the user asked for 20 km and nothing measured says it fails; it stays the named fallback. · Insets at 2 m to save load time — buildings, pads and the beaching rules are tuned at 1 m; measure first. · Karst as walls / prisms — towers are ground (a height field) so boats, sight and the navmesh all read one surface.

## 3. The parts (input frame, metres; centred, ±10 000)

| part | box (x0, y0 → x1, y1) | cell | area | holds |
|---|---|---|---|---|
| outer | −10 000, −10 000 → 10 000, 10 000 | 50 m | 400 km² | sea bed, channel, reef, skerries |
| `karst` | −8 000, 2 000 → −4 000, 5 000 | 1 m | 12 km² | 22 towers, channels |
| `harbour` | 1 000, −2 000 → 6 000, 1 000 | 1 m | 15 km² | the island ~4.6 × 2.6 km |
| `beach` | −5 000, −6 500 → −3 000, −5 000 | 1 m | 3 km² | island A |
| `resort` | 5 000, 4 500 → 6 500, 6 000 | 1 m | 2.25 km² | island B |
| ring | 100 m (as `sparse-sea-mini`) | | | |

📐 For scale: `bigland`'s three 2 km towns are 12 km² of inset; these are **32 km²**.

## 4. UML

```mermaid
classDiagram
  class ArchipelagoSynth {
    <<NEW · Hrot.Terrain.Synth>>
    +Name = "archipelago"
    +Height(x, y) float
    +Water() AreaFeature list
    +Woods() AreaFeature list
    +Sand() AreaFeature list
    +Trees() palms
    +Roads() polylines
    +Buildings() list
    +Layout() SetLayout
    +Write(dir, log) problems
    +WriteCut(dir, name, box, log) problems
  }
  class SparseSeaMiniSynth { <<existing>> +WriteHeights(dir, part, ring, frame, height) }
  class BigLandSynth { <<existing · the pattern>> }
  class SparseLandMiniSynth { <<existing>> +House(id, x, y, height) }
  class RoadNetwork { <<existing>> +FromPolylines() }
  class SumoWriter { <<existing>> }
  class GeoJsonWriter { <<existing>> +WriteAreas() }
  class SynthPresets { <<existing>> +Write(preset, dir, args) }
  class TerrainSurfaceType { <<existing enum + Sand>> }
  class TerrainWorldParser { <<existing + "sand" case>> }
  class GroundExport { <<existing · IG v2>> }
  SynthPresets --> ArchipelagoSynth : archipelago, archipelago-karst-mini, archipelago-beach-mini
  ArchipelagoSynth ..> SparseSeaMiniSynth : WriteHeights
  ArchipelagoSynth ..> SparseLandMiniSynth : House
  ArchipelagoSynth ..> RoadNetwork
  ArchipelagoSynth ..> SumoWriter
  ArchipelagoSynth ..> GeoJsonWriter
  TerrainWorldParser --> TerrainSurfaceType : "sand"
  GroundExport ..> TerrainSurfaceType : sand drawn as sand
```
*What it shows: ONE new class; everything it writes goes through writers that exist, and the only engine change is one surface kind.*

```mermaid
sequenceDiagram
  participant S as SynthPresets
  participant A as ArchipelagoSynth
  participant I as SourceImport (first use)
  participant L as load (TerrainResidency + navmesh stamp)
  participant G as hrot-ig-export
  S->>A: Write(assets/terrain-input/archipelago)
  A-->>S: input set (outer + 4 insets, water, woods, sand, roads, buildings)
  I->>I: import: compose, cut islands from the sea (CE-5104), bake + stamp
  L->>L: stamped load — measured against ≤ 30 s / ≤ 4 GB (R-5079)
  G->>G: ground.json v2 + sand cover → unreal-ig
```

```mermaid
graph TD
  P[SynthPresets.Write — the tool, by hand or generate-if-missing CE-3881] --> A[ArchipelagoSynth]
  R[ScenarioTerrains.EnsureGenerated — before a verify run] --> P
  A --> IS[assets/terrain-input/archipelago*]
  IS --> IMP[SourceImport — first load]
  IMP --> T[assets/terrain/archipelago*]
  T --> LD[every node's load]
  T --> X[hrot-ig-export ground — unreal-ig]
```
*Who calls it: nothing at runtime — the generator runs when a scenario names a missing terrain (CE-3881) or by hand.*

## 5. Scenarios — on the CUTS (minimal data), never on the 20 km terrain

| scenario | cut | expect rows |
|---|---|---|
| `ar-speedboat-between-towers` | karst-mini | F arrives through the channel · R never below the surface (grounded) · R never inside a tower (`near` each tower centre within its radius) · ⭐ `route` passes the channel point |
| `ar-sub-refuses-the-reef` | the full set's reef + channel is a SCALE check ⇒ ⭐ on karst-mini a deep pool + a reef: a Type 209 ordered across the reef | F its plan goes round by the pool (`route avoids` the reef) · R never on the reef |
| `ar-beach-landing` | beach-mini | landing craft beach, troops ashore, an attack on the village: F troops at the village · R nobody in the water after landing |
| `ar-loads` (scale) | archipelago | `load ≤ 30 s` · F a boat's plan from the harbour to the karst whole (plan only, user: no long travel) |

## 6. Build order (each step's gate in brackets)

1. ⭐ NOTE unreal-ig the plan (cells, inset area, the `sand` kind) **before** building — the fence.
2. `ArchipelagoSynth` + presets; the import of the full set measured [≤ 30 s / ≤ 4 GB load, else shrink to 10 km per the user].
3. The `sand` surface kind [a parser rail + the IG export carries it].
4. The two cuts + the four scenarios [`scenario-regression.sh`].
5. `preview.jpg` for each terrain; NOTE unreal-ig when it lands.
