<!--STATUS
state: LIVE
updated: 2026-12-14
build-state: DESIGN — proposals P-1 … P-7 await the user's approval (§6); tracker CE-11116
current-answer: §6 the decisions (leans), §3 classes, §4 sequences, §5 the starting thresholds; §1 is the measured ground
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../../DESIGN_Terrain_Import_UTM.md — §8 OWNS destruction of ENTERABLE buildings (breaches, the collapse into a rubble mound, `BuildingDamage`, the bake); this file extends its collapse to SOLID buildings and reuses its mound rule
  - ../../DESIGN_Terrain_From_OSM.md — §14.7 R-4193 OWNS why garages, sheds and anything under 25 m² are SOLID prisms, not enterable buildings
  - ../../DESIGN_Vehicle_Breaching.md — OWNS the contact-breach table (who breaks what by a ram or a held push), the felled lone trunks (§7.7, `TreeDamage`, CE-4603) and R-4232's query-time rule; this file adds solid buildings to both
  - DESIGN_Structure_Damage.md — the structure-damage programme's requirements (buildings, bunkers, bridges, runways)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS P-0 (dirty rectangles, the rebake latency) and R-4232 (truth at QUERY time, the bake a cache)
  - gateway SimNetGateway docs/design/DD-042-Dps-Felled-Trees.md — the DEFERRED DPS topic for felled trunks; P-6 here widens it to collapsed solid buildings
-->

# Solid building collapse — sheds and garages flattened by a shell or a heavy vehicle

> 🔒 **User, `2026-12-14`:** *"The small building like sheds and garages are non enterable (ok) but they are also non destructible. If an high
> explosive tank shell hits them or player driven tank or bulldozer hits them i think they should simply collapse."* · *"Yes, write it, please."*

## 1. The measured ground

| fact | code | design |
|---|---|---|
| a garage / shed / hut / anything < 25 m² (and a house with no room for a stair) is ONE solid prism, `Kind = Building`, `Panel = −1`, `Building = −1`, labelled; a pitched one is two prisms with the SAME footprint (the body + `<id>-roof`) | `TerrainWorld.cs:10, :23-56`; the parse of `"enterable": false` | R-4193 ([OSM §14.7](../../DESIGN_Terrain_From_OSM.md)); UTM I-h (the roof cap) |
| breach and collapse read only `TerrainWorld.Buildings` (enterable houses); collapse needs ≥ 80 kg (an aircraft bomb) | `BreachRule.Collapses` (`BreachRule.cs:98`), `AreaEffectSystem.cs:581, :612-624`, `breaches.json` `collapseMinKg` | UTM §8 D-7, R-4188 |
| a vehicle ram on a solid building breaks NOTHING ("a solid building, a door") | `ContactBreach.cs:265-298` | Vehicle Breaching D-3 |
| a lone tree trunk is a solid prism too, and IS destroyed: a per-64 m-cell record of trunk centres (`TreeDamage`, unmanaged, recorded, replicated `dtTreeDamage`, saved `"#trees"`), a view `FelledTrees` that traces skip at QUERY time and the bake removes | `TreeDamage.cs:21-160`; `TerrainWorld.cs:955, 1144, 1296`; `StaticObstacles.cs:252`; `AreaEffectSystem.FellTrees` (`:486-505`); `contact-breach.json` `"trees": true` | Vehicle Breaching §7.7, CE-4603, R-4232 |
| a trunk's key is its prism's box centre in cm ⇒ a pitched solid's body and roof cap share ONE key | `TreeDamages.KeyOf` (`TreeDamage.cs:58-59`) | — |
| a collapsed HOUSE becomes a rubble mound: its footprint, ⅓ of its height, material `rubble` | `BuildingDamageTable.RubbleOf` / `PiecesOf` (`BuildingDamageTable.cs:142-151`), `StaticObstacles.cs:235-241` | UTM §8 D-7 |

**INVENTORY** (`scripts/cbm.sh search_graph`, name_pattern, all labels, `2026-12-14`): `.*Collapse.*` 60 (houses, bridges, test names — no solid-prism collapse) · `.*Rubble.*` 18 (`IsResidentRubble`, `IsRubble`, `MakeRubble`, `RubbleMound` — all house mounds) · `.*Felled.*` 15 (`FelledTrees`, its rails) · `.*TreeDamage.*` 22 (record, NED descriptor + translators, `TreeDamageTkb`) · `.*ContactBreach.*` 33 · `.*SolidBuilding.*` 3 (rails of the solid prism's look only) · `.*BreachRule.*` 14. ⇒ **nothing collapses a solid prism; every piece needed exists for trunks or houses.** ⚠ `check_index_coverage` is not available through the CLI.

**The proven solution for the problem class:** destructible scenery in games and simulators is a per-object *state* (intact → destroyed) applied by a damage threshold and a model SWAP (the intact mesh for a ruin), recorded as state so late joiners and replays see it — never an incremental physics break-up for small clutter. HROT already does exactly this for trunks (state + removal) and houses (state + mound swap). ⇒ **adopt it, as the same mechanism.**

## 2. Modules — who registers what, who runs it each frame

```mermaid
graph TD
  DAM["DamageAssessmentModule (registers)"] --> AES["AreaEffectSystem (each tick, deciding node)"]
  DAM --> TDS["TreeDamageSystem = CellRecordSystem (each tick)"]
  CK["CarKinematicsSystem (each step, the driving node)"] --> CB["ContactBreach.OnContact"]
  AES -- "FellTrees + NEW CollapseSolids" --> EV["TreeFellEvent (+ Solid flag)"]
  CB -- "trees row + NEW solids row" --> EV
  EV --> TDS --> REC["TreeDamage per cell (recorded, replicated dtTreeDamage, saved #trees)"]
  REC --> VIEW["FelledTrees view (DoorStates.Trees)"]
  VIEW --> Q["TerrainWorld traces: sight, fire, hull (QUERY time, R-4232)"]
  VIEW --> BAKE["TerrainObstacles.With (the rebake: navmesh, drawing)"]
  REC --> GW["gateway (P-6, DD-042 widened) -> Unreal"]
```

*What the picture shows that prose hides: no new system, no new record and no new wire descriptor — both triggers end in the event the trunk path already
publishes, and every consumer already reads the view. The two new edges are the two triggers' new branches.*

## 3. Classes

```mermaid
classDiagram
  class TerrainPrism { <<existing>> Kind; Footprint; BaseZ; TopZ; Label; Panel; Building }
  class SolidBuildings { <<NEW static rule>> IsSolid(prism) bool; AreaOf(prism) float; RubbleOf(prism) TerrainPrism }
  class TreeDamages { <<existing>> KeyOf(prism); CellOf(key); Add(ref d, key) }
  class TreeDamage { <<existing unmanaged, per 64 m cell, 16 keys>> CellX; CellY; Count; X[16]; Y[16] }
  class FelledTrees { <<existing view>> Felled(prism) bool; Contains(key) bool; Hash; NEW Collapsed(prism) bool }
  class SolidCollapseTable { <<NEW data, solids.json>> MinKg; KgPerSquareMetre; ReachZ; RubbleFraction }
  class ContactBreachRow { <<existing>> Trees; NEW Solids; NEW SolidsMaxAreaM2 }
  class AreaEffectSystem { <<existing>> FellTrees(); NEW CollapseSolids() }
  class ContactBreach { <<existing>> OnContact(); TryBreakable() }
  TreeDamage ..> TreeDamages
  FelledTrees ..> TreeDamage : union of every record
  FelledTrees ..> SolidBuildings
  AreaEffectSystem ..> SolidCollapseTable
  AreaEffectSystem ..> SolidBuildings
  ContactBreach ..> ContactBreachRow
  ContactBreach ..> SolidBuildings
  SolidBuildings ..> TerrainPrism
```

*The classes drawn as existing carry their file in §1; only `SolidBuildings`, `SolidCollapseTable` and three members are new. `RubbleOf` builds the
mound by the SAME rule as a house's (`BuildingDamageTable.RubbleOf`'s shape: the footprint, a fraction of the height, material `rubble`) — one rule,
called with a prism instead of a building.*

## 4. Sequences

### 4.1 A tank's HE shell bursts on a garage

```mermaid
sequenceDiagram
  participant FP as FireProcessing / ballistics
  participant AES as AreaEffectSystem (deciding node)
  participant SB as SolidBuildings + SolidCollapseTable
  participant TDS as TreeDamageSystem
  participant V as FelledTrees view
  participant T as traces (sight, fire, hull)
  participant B as rebake (navmesh, drawing)
  FP->>AES: DetonationNotification (burst, warhead kg)
  AES->>SB: solids near the burst (footprint index)
  SB-->>AES: garage 18 m2 - kg 1.6 >= max(MinKg, 0.07 x 18) and burst within ReachZ x cbrt(kg)
  AES->>TDS: TreeFellEvent(key of the garage, Solid)
  TDS->>TDS: add the key to the cell's TreeDamage (recorded, replicated)
  TDS-->>V: the view rebuilds when the records change
  T->>V: Collapsed(prism)? yes - test its rubble height instead
  B->>V: the next bake drops the garage (and its roof cap) and adds its rubble prism
```

### 4.2 A player drives a tank (or a bulldozer) into a shed

```mermaid
sequenceDiagram
  participant CK as CarKinematicsSystem (driving node)
  participant CB as ContactBreach
  participant R as contact-breach.json row
  participant TDS as TreeDamageSystem
  CK->>CB: the hull meets a solid prism
  CB->>R: the first row the vehicle qualifies for (tracked, mass, dis)
  R-->>CB: tank - solids true, SolidsMaxAreaM2 40, MinRamSpeedMs 1.5
  CB->>CB: shed 9 m2 <= 40 and speed into it >= 1.5 (a ram) or full throttle held PushSeconds (a push)
  CB->>TDS: TreeFellEvent(key of the shed, Solid)
  CB-->>CK: drive on, keeping SpeedKept of the speed
  Note over CB: a car, an IFV or a too-big solid - no row takes it - the hull stops as today
```

## 5. Starting thresholds (data, tunable)

| knob | lean | what it gives (measured or stated warheads) |
|---|---|---|
| `solids.json` `minKg` | **1.5 kg** | from `Tkb/Reference/Data/ammo.json`: a hand grenade (0.24), a 60 / 81 mm mortar (0.4 / 0.95), a 70 mm rocket (1.04) never flatten a shed |
| `kgPerSquareMetre` | **0.07** | the M1's 120 mm HEAT (1.6 kg, its general-purpose round, CE-11097) flattens a solid ≤ 23 m² (a garage, a shed: R-4193's < 25 m²); the T-72's 125 mm HE-frag (3.4) ≤ 48 m²; a 105 mm howitzer (2.1) ≤ 30; a 120 mm mortar (3.0) ≤ 43; the Mk-82 (94) anything solid |
| `reachZ` (× ∛kg, from the footprint) | **0.5** | 3.4 kg ⇒ within 0.75 m: a direct hit or a burst against its wall; a near miss in the street does not |
| `rubbleFraction` | **⅓** (the house rule, D-7) | a 2.5 m garage leaves a 0.8 m heap — drivable by a tank, cover for a man |
| contact rows `"solids": true` | **tank, bulldozer** (not IFV, not cars) | the user's two vehicles; an IFV (15 t) and a car stay stopped by a garage |
| `solidsMaxAreaM2` | **40** | a garage or a shed folds; a solid house without a stair (often larger) stops even a tank |

## 6. Decisions — the proposals for approval

| # | proposal (lean) | rejected (one line each) |
|---|---|---|
| **P-1** | ⭐ **a solid building collapses into a rubble mound** — the house's mound rule (footprint, ⅓ height, `rubble`), body and roof cap together | vanishing like a trunk: a hole in the town where a garage stood, no cover · a per-shed ruin model: no data, a mound does the job (D-7's own reasoning) |
| **P-2** | ⭐ **recorded in the EXISTING `TreeDamage` per-cell record**, keyed by the prism's centre (the trunk key) — one record, one wire descriptor, one save entry, one view for "solid prisms destroyed"; the prism's kind says which; the C# names stay (a doc comment says it holds both) | a new `SolidDamage` record: a second copy of the same per-cell mechanism (ruling 9) · `BuildingDamage`: keyed by the enterable building index, which a solid has not |
| **P-3** | ⭐ **truth at QUERY time** (R-4232): sight, fire and the hull test a collapsed solid at its rubble height, from the tick its record is written; the bake is the cache (navmesh, drawing) | waiting for the rebake: a man would hide behind a garage that is already a heap for the bake's latency |
| **P-4** | ⭐ **HE trigger**: a burst with explosive ≥ `max(minKg, kgPerSquareMetre × footprint area)` inside the footprint or within `reachZ × ∛kg` of it (§5) — in `AreaEffectSystem` beside `FellTrees` | the house rule's 80 kg: no gun ever flattens a garage · a fixed kg for every size: one number cannot be right for a 6 m² shed and a 40 m² solid house |
| **P-5** | ⭐ **ram / push trigger**: a contact-breach row with `"solids": true` (tank, bulldozer) collapses a solid ≤ `solidsMaxAreaM2` by a ram (speed into it ≥ the row's `minRamSpeedMs`) or the held full-throttle push, and the hull drives on (`speedKept`) — the trunk path's shape | strength by material × wall thickness: a solid prism has no wall thickness; its area is the honest size |
| **P-6** | ⭐ **Unreal**: un-defer gateway DD-042 for its STATE half only, widened: the per-cell topic carries collapsed solids too (each with its prism label and footprint centre, so the client finds its own mesh), the trees' fall time / direction stay deferred | a solid on `BuildingDamage.Collapsed`: needs a label the client resolves and an index space the solid lacks — ⚠ which key Unreal's terrain import keeps for a solid building is NOT measured: asked in the note |
| **P-7** | ⭐ **scenarios are the acceptance** (R-4277): `sc-garage-shelled` (a tank's HE on a garage, on a shed, on a 60 m² solid house — two heaps, the house stands), `sc-tank-through-garage` (a possessed tank rams a garage and drives on; a car stops at a shed; an IFV stops), `sc-dozer-sheds` (a bulldozer pushes through a row of sheds) — each with `checks.json` expect rows | rails alone: every scenario so far found defects no rail had |

**Edge cases.** A man on a garage roof when it collapses: he ends on the heap (a fall, no casualty in v1; nobody is ever INSIDE a solid). A solid in
two cells: its key's cell owns it (the trunk rule). A cell over 16 keys: a second record for the cell (`CellRecordSystem`, as craters and trunks). A
seek back before the collapse: the record is gone, the view and the next bake restore the garage (as a trunk). Replay: recorded state, replayed. The
editor's scenario save: `"#trees"` holds the solid's key like a trunk's (a scenario may start with flattened garages).

**Tests (with the build).** The trigger rails: a 3.4 kg burst on an 18 m² solid collapses it, the same on a 60 m² solid does not, a 1 kg burst never;
a tank row ram at 2 m/s collapses a 9 m² shed and keeps 60 % of its speed, a car is held; the roof cap goes with the body; the traces see the rubble
height the tick the record is written; the bake swaps the prism for the mound; save/reload, seek back, replica view. Mutations: area ignored, the
solids flag ignored, the roof cap kept, the query-time check missing.

## 7. As built

(empty — the build fills it)
