<!--STATUS
state: LIVE
updated: 2026-12-14
build-state: BUILT 2026-12-14 (HROT; P-6, the gateway topic, is NOT in this build) — was READY-TO-BUILD — P-1 … P-7 APPROVED 2026-12-14 (R-11025, the user: "yes, approved."); tracker CE-11116. Rev 2 (2026-12-14, the user: "are you sure we want to combine fallen trees and fallen buildings into same component? feels weird"): a SEPARATE `SolidDamage` record on the shared `CellRecordSystem` (P-2) and its own DPS topic (P-6)
current-answer: §6 the decisions (leans), §3 classes, §4 sequences, §5 the starting thresholds; §1 is the measured ground
stale-below: §8 HISTORY (rev 1's P-2 / P-6: the collapse in `TreeDamage`, the DPS on DD-042) — SUPERSEDED, do not quote
known-rot: none
known-conflict: none
related-designs:
  - ../../DESIGN_Terrain_Import_UTM.md — §8 OWNS destruction of ENTERABLE buildings (breaches, the collapse into a rubble mound, `BuildingDamage`, the bake); this file extends its collapse to SOLID buildings and reuses its mound rule
  - ../../DESIGN_Terrain_From_OSM.md — §14.7 R-4193 OWNS why garages, sheds and anything under 25 m² are SOLID prisms, not enterable buildings
  - ../../DESIGN_Vehicle_Breaching.md — OWNS the contact-breach table (who breaks what by a ram or a held push), the felled lone trunks (§7.7, `TreeDamage`, CE-4603) and R-4232's query-time rule; this file adds solid buildings to both
  - DESIGN_Structure_Damage.md — the structure-damage programme's requirements (buildings, bunkers, bridges, runways)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS P-0 (dirty rectangles, the rebake latency) and R-4232 (truth at QUERY time, the bake a cache)
  - gateway SimNetGateway docs/design/DD-042-Dps-Felled-Trees.md — the DEFERRED DPS topic for felled trunks; rev 1's P-6 widened it, rev 2 does NOT (the solid collapse gets its own topic, P-6)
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
| per-64 m-cell records are ONE generic mechanism: `CellRecordSystem<TRecord, TItem>` serves craters (`GroundDamage`), felled trunks (`TreeDamage`), ground fire (`FireState`) and heat marks (`GroundHeatMarks`) — a new record is a sibling, not a copy | `CellRecordSystem.cs:16, :34`; `GroundDamageSystem.cs:46`, `TreeDamage.cs:170`, `GroundFire.cs:57`, `GroundHeatMarks.cs:215` | CE-4591 (craters), CE-4603 (trunks) |
| a collapsed HOUSE becomes a rubble mound: its footprint, ⅓ of its height, material `rubble` | `BuildingDamageTable.RubbleOf` / `PiecesOf` (`BuildingDamageTable.cs:142-151`), `StaticObstacles.cs:235-241` | UTM §8 D-7 |

**INVENTORY** (`scripts/cbm.sh search_graph`, name_pattern, all labels, `2026-12-14`): `.*Collapse.*` 60 (houses, bridges, test names — no solid-prism collapse) · `.*Rubble.*` 18 (`IsResidentRubble`, `IsRubble`, `MakeRubble`, `RubbleMound` — all house mounds) · `.*Felled.*` 15 (`FelledTrees`, its rails) · `.*TreeDamage.*` 22 (record, NED descriptor + translators, `TreeDamageTkb`) · `.*ContactBreach.*` 33 · `.*SolidBuilding.*` 3 (rails of the solid prism's look only) · `.*BreachRule.*` 14 · `CellRecordSystem` subclasses (grep `: CellRecordSystem<`): 4 (`GroundDamageSystem`, `TreeDamageSystem`, `GroundFireSystem`, `GroundHeatMarkSystem`). ⇒ **nothing collapses a solid prism; every piece needed exists for trunks or houses.** ⚠ `check_index_coverage` is not available through the CLI.

**The proven solution for the problem class:** destructible scenery in games and simulators is a per-object *state* (intact → destroyed) applied by a damage threshold and a model SWAP (the intact mesh for a ruin), recorded as state so late joiners and replays see it — never an incremental physics break-up for small clutter. HROT already does exactly this for trunks (state + removal) and houses (state + mound swap). ⇒ **adopt it, as the same mechanism.**

## 2. Modules — who registers what, who runs it each frame

```mermaid
graph TD
  DAM["DamageAssessmentModule (registers)"] --> AES["AreaEffectSystem (each tick, deciding node)"]
  DAM --> SDS["NEW SolidDamageSystem = CellRecordSystem (each tick)"]
  DAM --> TDS["TreeDamageSystem = CellRecordSystem (unchanged)"]
  CK["CarKinematicsSystem (each step, the driving node)"] --> CB["ContactBreach.OnContact"]
  AES -- "NEW CollapseSolids" --> EV["NEW SolidCollapseEvent"]
  CB -- "NEW solids row" --> EV
  EV --> SDS --> REC["NEW SolidDamage per cell (recorded, replicated dtSolidDamage, saved #solids)"]
  REC --> VIEW["NEW CollapsedSolids view (DoorStates.Solids)"]
  VIEW --> Q["TerrainWorld traces: sight, fire, hull (QUERY time, R-4232)"]
  VIEW --> BAKE["TerrainObstacles.With (the rebake: navmesh, drawing)"]
  REC --> GW["gateway: NEW SolidCollapse topic (P-6) -> Unreal"]
```

*What the picture shows that prose hides: the collapse is a SIBLING of the trunk path at every step — its own event, record, view and topic — while the
machinery under it (`CellRecordSystem`, the query-time check, the rebake input, the recorder) is the shared one. The trunk path is untouched.*

## 3. Classes

```mermaid
classDiagram
  class CellRecordSystem~TRecord_TItem~ { <<existing generic>> per-cell records, owner, overflow to a 2nd record }
  class SolidDamageSystem { <<NEW>> }
  class TreeDamageSystem { <<existing, unchanged>> }
  class SolidDamage { <<NEW unmanaged, per 64 m cell, 16 entries>> CellX; CellY; Count; X[16]; Y[16] centre cm; At[16] sim s; Cause[16]; BlastX/Y/Z[16] }
  class SolidCollapse { <<NEW item>> Key; At; Cause; Blast }
  class SolidCollapseEvent { <<NEW, local>> X; Y; Cause; BlastX/Y/Z; ExplosiveKg; By }
  class CollapsedSolids { <<NEW view>> Collapsed(prism) bool; Contains(key) bool; Hash }
  class SolidBuildings { <<NEW static rule>> IsSolid(prism) bool; KeyOf(prism); AreaOf(prism) float; RubbleOf(prism) TerrainPrism }
  class SolidCollapseTable { <<NEW data, solids.json>> MinKg; KgPerSquareMetre; ReachZ; RubbleFraction }
  class ContactBreachRow { <<existing>> Trees; NEW Solids; NEW SolidsMaxAreaM2 }
  class BreachCause { <<existing enum>> Detonation; Ram; Blade; Push }
  CellRecordSystem <|-- SolidDamageSystem
  CellRecordSystem <|-- TreeDamageSystem
  SolidDamageSystem ..> SolidCollapseEvent : consumes
  SolidDamageSystem ..> SolidDamage : writes
  SolidDamage *-- SolidCollapse
  SolidCollapse ..> BreachCause
  CollapsedSolids ..> SolidDamage : union of every record
  CollapsedSolids ..> SolidBuildings
  SolidBuildings ..> SolidCollapseTable
  ContactBreachRow ..> SolidBuildings
```

*The record carries what a client needs to animate the collapse — when, why (the house's `BreachCause`: Detonation / Ram / Push), the blast point
— the same facts a house's collapse keeps on `BuildingDamage` (CE-11051, CE-11054). The key is the prism's box centre in cm (`SolidBuildings.KeyOf`,
the trunk rule's shape), so a pitched solid's body and roof cap share it and fall together. `RubbleOf` is the house mound's rule called with a prism.*

## 4. Sequences

### 4.1 A tank's HE shell bursts on a garage

```mermaid
sequenceDiagram
  participant FP as FireProcessing / ballistics
  participant AES as AreaEffectSystem (deciding node)
  participant SB as SolidBuildings + SolidCollapseTable
  participant SDS as SolidDamageSystem
  participant V as CollapsedSolids view
  participant T as traces (sight, fire, hull)
  participant B as rebake (navmesh, drawing)
  FP->>AES: DetonationNotification (burst, warhead kg)
  AES->>SB: solids near the burst (footprint index)
  SB-->>AES: garage 18 m2 - kg 1.6 >= max(MinKg, 0.07 x 18) and burst within ReachZ x cbrt(kg)
  AES->>SDS: SolidCollapseEvent(key, Detonation, blast point, kg)
  SDS->>SDS: add to the cell's SolidDamage (recorded, replicated)
  SDS-->>V: the view rebuilds when the records change
  T->>V: Collapsed(prism)? yes - test its rubble height instead
  B->>V: the next bake drops the garage (and its roof cap) and adds its rubble prism
```

### 4.2 A player drives a tank (or a bulldozer) into a shed

```mermaid
sequenceDiagram
  participant CK as CarKinematicsSystem (driving node)
  participant CB as ContactBreach
  participant R as contact-breach.json row
  participant SDS as SolidDamageSystem
  CK->>CB: the hull meets a solid prism
  CB->>R: the first row the vehicle qualifies for (tracked, mass, dis)
  R-->>CB: tank - solids true, SolidsMaxAreaM2 40, MinRamSpeedMs 1.5
  CB->>CB: shed 9 m2 <= 40 and speed into it >= 1.5 (a ram) or full throttle held PushSeconds (a push)
  CB->>SDS: SolidCollapseEvent(key, Ram or Push, hull centre)
  CB-->>CK: drive on, keeping SpeedKept of the speed
  Note over CB: a car, an IFV or a too-big solid - no row takes it - the hull stops as today
```

## 5. Starting thresholds (data, tunable)

| knob | lean | what it gives (measured or stated warheads) |
|---|---|---|
| `solids.json` `minKg` | **1.5 kg** | from `Tkb/Reference/Data/ammo.json`: a hand grenade (0.24), a 60 / 81 mm mortar (0.4 / 0.95), a 70 mm rocket (1.04) never flatten a shed |
| `kgPerSquareMetre` | **0.07** | the M1's 120 mm HEAT (1.6 kg, its general-purpose round, CE-11097) flattens a solid ≤ 23 m² (a garage, a shed: R-4193's < 25 m²); the T-72's 125 mm HE-frag (3.4) ≤ 48 m²; a 105 mm howitzer (2.1) ≤ 30; a 120 mm mortar (3.0) ≤ 43; the Mk-82 (94) anything solid |
| `reachZ` (× ∛kg, from the footprint) | **0.5** | 3.4 kg ⇒ within 0.75 m: a direct hit or a burst against its wall; a near miss in the street does not |
| `rubbleFraction` | **0.18** (was ⅓, the house rule D-7 — SUPERSEDED for solids at build: a third left a 0.77-0.87 m heap, above the hull's 0.5 m step `CarKinematicsSystem.VehicleMaxStepM`, which HELD a tank / bulldozer after it flattened the solid) | a 2.6 m garage leaves a 0.47 m heap, a 2.3 m shed 0.41 m: under the step, a hull drives across it, still cover for a man. The HOUSE mound stays ⅓ |
| contact rows `"solids": true` | **tank, bulldozer** (not IFV, not cars) | the user's two vehicles; an IFV (15 t) and a car stay stopped by a garage |
| `solidsMaxAreaM2` | **40** | a garage or a shed folds; a solid house without a stair (often larger) stops even a tank |

## 6. Decisions — APPROVED 2026-12-14 (R-11025)

| # | proposal (lean) | rejected (one line each) |
|---|---|---|
| **P-1** | ⭐ **a solid building collapses into a rubble mound** — the house's mound rule (footprint, `rubble`) at 0.18 of the height for a solid (a house's stays ⅓: a hull must cross a flattened garage), body and roof cap together | vanishing like a trunk: a hole in the town where a garage stood, no cover · a per-shed ruin model: no data, a mound does the job (D-7's own reasoning) |
| **P-2** | ⭐ **its OWN per-cell record `SolidDamage`, a sibling on the shared `CellRecordSystem`** (§3): per entry the prism's centre key, when, the cause and the blast point; recorded, replicated (a new `dtSolidDamage` descriptor + translators, the `dtTreeDamage` pair's pattern), saved as `"#solids"`, its own view `CollapsedSolids` | ⛔ rev 1: inside `TreeDamage` — a record named for trees holding sheds; the two need different facts (a trunk's fall time and direction, DD-042 rev 2; a collapse's cause and blast point) and would share 16 slots per cell · `BuildingDamage`: keyed by the enterable building index, which a solid has not |
| **P-3** | ⭐ **truth at QUERY time** (R-4232): sight, fire and the hull test a collapsed solid at its rubble height, from the tick its record is written; the bake is the cache (navmesh, drawing) | waiting for the rebake: a man would hide behind a garage that is already a heap for the bake's latency |
| **P-4** | ⭐ **HE trigger**: a burst with explosive ≥ `max(minKg, kgPerSquareMetre × footprint area)` inside the footprint or within `reachZ × ∛kg` of it (§5) — in `AreaEffectSystem` beside `FellTrees` | the house rule's 80 kg: no gun ever flattens a garage · a fixed kg for every size: one number cannot be right for a 6 m² shed and a 40 m² solid house |
| **P-5** | ⭐ **ram / push trigger**: a contact-breach row with `"solids": true` (tank, bulldozer) collapses a solid ≤ `solidsMaxAreaM2` by a ram (speed into it ≥ the row's `minRamSpeedMs`) or the held full-throttle push, and the hull drives on (`speedKept`) — the trunk path's shape | strength by material × wall thickness: a solid prism has no wall thickness; its area is the honest size |
| **P-6** | ⭐ **Unreal: its own small DPS state topic `SolidCollapse`**, keyed by the solid's terrain label (`<terrain>/<label>`, the `BuildingDamage` key's shape), carrying when, the cause and the blast point (to throw the debris away from it, as for a house); a late joiner gets every collapsed solid; disposed on a new world. The felled-trees topic (DD-042) stays deferred and separate | ⛔ rev 1: riding on DD-042 — couples the collapse to the paused tree work · on `BuildingDamage.Collapsed`: needs an index space a solid lacks. ⚠ that Unreal's terrain import keeps a solid building's label is NOT measured — asked in the note |
| **P-7** | ⭐ **scenarios are the acceptance** (R-4277): `sc-garage-shelled` (a tank's HE on a garage, on a shed, on a 60 m² solid house — two heaps, the house stands), `sc-tank-through-garage` (a possessed tank rams a garage and drives on; a car stops at a shed; an IFV stops), `sc-dozer-sheds` (a bulldozer pushes through a row of sheds) — each with `checks.json` expect rows | rails alone: every scenario so far found defects no rail had |

**Edge cases.** A man on a garage roof when it collapses: he ends on the heap (a fall, no casualty in v1; nobody is ever INSIDE a solid). A solid in
two cells: its key's cell owns it (the trunk rule). A cell over 16 keys: a second record for the cell (`CellRecordSystem`, as craters and trunks). A
seek back before the collapse: the record is gone, the view and the next bake restore the garage (as a trunk). Replay: recorded state, replayed. The
editor's scenario save: `"#solids"` holds the solid's key (the trunks' `"#trees"` pattern) (a scenario may start with flattened garages).

**Tests (with the build).** The trigger rails: a 3.4 kg burst on an 18 m² solid collapses it, the same on a 60 m² solid does not, a 1 kg burst never;
a tank row ram at 2 m/s collapses a 9 m² shed and keeps 60 % of its speed, a car is held; the roof cap goes with the body; the traces see the rubble
height the tick the record is written; the bake swaps the prism for the mound; save/reload, seek back, replica view. the record's NED round trip (key, time, cause, blast). Mutations: area ignored, the
solids flag ignored, the roof cap kept, the query-time check missing, the cause not carried.

## 7. As built *(CE-11116, `2026-12-14`, unreal-ig; P-6 — the gateway topic — NOT in this build)*

The design was built as drawn (§2 modules, §3 classes, §4 sequences). Where and with what ids:

| piece | as built |
|---|---|
| rule | `SolidBuildings` (`Terrain/SolidBuildings.cs`): `IsSolid`, `IsRoofCap`, `KeyOf`, `AreaOf`, `DistanceTo`, `RubbleOf` (the HOUSE mound rule, now `BuildingDamageTable.RubbleOfFootprint`, called with a prism; cached per prism), `RubblePiecesOf` (clipped to land by `RubbleMound`), `Near` (a 16 m footprint grid), `Collapses` |
| data | `SolidCollapseTable` from the embedded `Terrain/Data/solids.json` (1.5 / 0.07 / 0.5 / 0.18), overlaid by a terrain folder's own `solids.json` (`TerrainAssets.Solids` to `TerrainWorld.Solids`, the `breaches.json` path) |
| record | `SolidDamage` (component **194**, 16 entries per cell), `SolidCollapseEvent` (event **5116**), `SolidDamageSystem` (a `CellRecordSystem`), TKB **7212** (`SolidDamageTkb`), NED **`dtSolidDamage` = 269** (`EntitySolidDamage` + `DdsSolidCollapse`, egress / ingress, Reliable + TransientLocal + KeepLast 1; `NED_DDS_Protocol.md` updated), saved as `#solids` (rows `[x, y, at, cause, bx, by, bz]`; `[x, y]` = authored flattened) |
| view / query time | `CollapsedSolids` on `DoorStates.Solids`; the three `TerrainWorld` trace sites test a collapsed solid as its mound (cached) and skip its roof cap; the bake (`TerrainObstacles.With(..., CollapsedSolids)`) swaps prism + cap for the mound, `TerrainResidency.SolidDirt` is the dirty box |
| triggers | `AreaEffectSystem.CollapseSolids` (P-4); `ContactBreach.Identify(... out SolidContact)` + the tank and bulldozer rows `"solids": true, "solidsMaxAreaM2": 40` (P-5: cause Ram, or Push when held; the hull keeps `speedKept`) |
| scenarios (P-7) | `sc-garage-shelled`, `sc-tank-through-garage`, `sc-dozer-sheds` (`scenarios/demos/buildings-and-doors/`) on the new `solid-yard` terrain (`scripts/gen-solid-yard.py`), each with checks and a golden |

**Deviations, argued**
- ⭐ **A new check cue, `solid`** (`{"on":"solid","building":"<label>","is":"collapsed"|"standing"}`): the grammar could not say "this solid collapsed"; it reads the records (`CollapsedSolids.Fresh`) and the base / baked world's prisms.
- ⭐ **The solid heap is 0.18, not the house's ⅓ (FIXED in the shipped default).** §5 expected a 0.8 m heap "drivable by a tank"; measured: `VehicleMaxStepM` is **0.5 m**, so at ⅓ (0.77-0.87 m) a tank rammed the garage, climbed in and was HELD by the heap after the 3 s grace. `solids.json` now ships `rubbleFraction` 0.18 (0.41-0.47 m); the scenarios run on the shipped table (no terrain override); a rail asserts the garage's heap is under the step. The house mound (UTM D-7, ⅓) is unchanged.
- ⭐ **Scenario drivers.** A shell needs an HE round: `FireAtPoint` mount 0 on an M1 / T-72 is APFSDS (no burst), so `sc-garage-shelled` uses the M109 (6.6 kg: it flattens a solid up to ~94 m2, so the standing house is 100 m2, not 60); the hulls of `sc-tank-through-garage` / `sc-dozer-sheds` are driven by a `RamTarget` task (a RamOrder: the break gate's non-player way), each leg inside the 50 m run-in.
- The ids 194 / 5116 / 7212 / 269 were free on every lane (the 194 hole is shared with a private test struct in `Fdp.Core.Tests`, a suite that never registers toolkit types).
- ⭐ **`TheHostCompositionIsFrozenTests` is red independently** (its goldens did not match the code before this build, CE-11118): the new translator pair was NOT added to them.
- Not done here: the gateway topic (P-6); a man on a collapsing roof (v1: no casualty, as §6 says).

Rails: `SolidCollapseTests` (12), `CarKinematicsSystemTests.CE11116_*` (2), `SolidCollapseBakeTests` (3); mutations red: area ignored, solids flag ignored, roof cap kept, query-time check missing, cause not carried (system and wire).

**`CE-11120` (built `2026-12-15`) - the client's key (P-6 of the gateway: its own DPS topic).** `SolidBuildings.LabelKeyOf(TerrainWorld world, (int X, int Y) key)` returns `<terrain>/<body label>` in the form of `BuildingDamages.KeyOf` (`world.Name + "/" + label`, the bare label for a nameless world), the BODY's label - never the `-roof` cap's, which shares the key - and `null` for a key that names no solid body (or one without a label). Built once per world (`ConditionalWeakTable` of a key -> string dictionary; the strings are made at the build, so a call is one lookup, 0 B). The gateway (DD-043, `SolidCollapse` topic) sends this key with HROT's `RubbleOf` heap height. Rails: `SolidCollapseTests.CE11120_*` (the garage and its cap, a nameless world, null, 0 B, and every solid of the real solid-yard and Stechovice terrains).

## 8. ⛔ HISTORY — rev 1 (2026-12-14), SUPERSEDED by rev 2 the same day

- ~~P-2: recorded in the EXISTING `TreeDamage` per-cell record, keyed by the prism's centre; rejected a new record as "a second copy of the same mechanism (ruling 9)".~~ Wrong: the mechanism is the generic `CellRecordSystem` (§1), so a sibling copies nothing. The user: *"are you sure we want to combine fallen trees and fallen buildings into same component? feels weird, i guess they are identified differently, arent they?"*
- ~~P-6: un-defer gateway DD-042's state half, widened to carry collapsed solids.~~ Replaced by a separate `SolidCollapse` topic.

