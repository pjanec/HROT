<!--STATUS
state: LIVE
updated: 2026-12-18
build-state: DESIGN — VT-1 / VT-2 decided by the user (the V, the board floor); VT-3…VT-7 leans await approval; not dispatched
current-answer: §2 the shape (the drawing) · §3 classes · §4 the climb · §5 decisions · §6 scenarios
stale-below: nothing
supersedes: the ramp-and-shelter dugout of PLAN_Modern_Front §11.1 (built by backend as CE-13020) and, for people, the 45° earthwork banks of CE-13002 (DESIGN_Terrain_Height §10 SL-5)
known-rot: none
known-conflict: DESIGN_Ground_Patches_And_Road_Blockage.md §4c-2 (the dugout as built — ramp, 2.2 m shelter, 0.7 m log-earth roof) until backend folds this in
related-designs:
  - PLAN_Modern_Front.md — §9 trenches for soldiers (R-4406), §11.1 the dugout (superseded by §5 here)
  - DESIGN_Fighting_Position.md — the earthwork IS the position (FP-1); bays along a trench; the occupant mark the brain reads (R-4405)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS ground shapes (§4c ditch / foxhole presets, §4c-2 the dugout) — the V mode joins them
  - ../../DESIGN_Terrain_Height.md — §10 OWNS the slope rules (SL-3 the gait's 45°, SL-4 the navmesh, SL-5 the banks) and §10.2 the trench route (CE-13016)
  - ../animals/DESIGN_Animals.md — §9a OWNS the off-mesh jump links (AB-6) the climb links reuse
  - DESIGN_Drone_War_Behaviours.md — the soldier who hides in a hole under a drone (§6.1)
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-21 draws the ground; scenario decks / prisms are not drawn yet (asked)
-->
# Earthworks for people — the V trench, the board floor, climb links

🔒 User, `2026-12-18`: *"A real foxhole has very thin roof made of branches or sometimes even just a camouflage net, and has no ramp. … The real trenches
are pretty narrow, around 1 meter … not an obstacle for a human. Human can jump in or climb out almost at any place, just that he prefers moving inside
the trench unless he really needs to … Is there any way how to create an exception for navigation when we order the soldier to jump in or climb out?"* ·
*"The trench floor must be wide, at most 1 meter."* · *"Now I want the V shape. It can be deeper, and the floor, like a bridge deck, could make a natural
narrow floor."*

## INVENTORY *(queries run `2026-12-18`)*

| query | found |
|---|---|
| `search_graph .*(OffMesh\|Vault\|Climb\|Ladder\|JumpLink\|Mantle\|Scramble).*` Class | `JumpLinks` (`Fdp.Toolkits/Navigation/JumpLinks.cs`), `OffMeshLinkDetectionSystem`, `OffMeshTraversalStarted/EndedEvent` — ⛔ no climb |
| grep `JumpModifier` | `NavLayerSelection.cs:45` (the flag bit), `:97` (a jumping animal gets it), `DotRecastNavmeshProvider.cs:89-115` (the jump filter) |
| `RecastNavmeshBaker.cs:68-75, :119-125, :137, :307-314, :435` | infantry: radius 0.3, height 1.8, slope < 46°, step 0.4; cells 0.3 / 0.15 m; jump links baked into the infantry layer |
| `GroundPatches.cs:494-498` (`SkirtOf`), `:692` (`Weight`) | the ditch / foxhole banks: 1.5 × depth, smoothstep — the 45° rule this replaces for people |
| `TerrainWorldParser.cs:299+` | `slab` / `ramp` walkables, ground-relative heights — the board floor is one |
| the 1 m grid, measured (`V_TRENCH_Geometry.py`) | a flat 1 m floor needs two posts at depth across it — true only along the grid with post-aligned edges; at any other angle the floor is a V ⇒ the board floor |

## 2. The shape

![The V trench](V_TRENCH_Geometry.svg)

*What the picture shows that prose hid: the grid decides the walls (one cell each side, so a V 2 m wide at the top), and the boards — not the ground —
are what the soldier stands on; at every angle and offset the ground stays ≥ 0.33 m below them within his body's width, so the navmesh's floor is the
boards everywhere. The generator [`V_TRENCH_Geometry.py`](V_TRENCH_Geometry.py) holds the rule and prints the check.*

## 3. Classes

```mermaid
classDiagram
  class GroundShape { <<existing>> Mode · Polygon · Value · SideSkirts (CE-13020) }
  class GroundShapeMode { <<existing enum>> Level · Raise · Lower · Ditch · +V (NEW) }
  class FeatureKinds { <<existing>> Ditch · Dugout · +Trench V parts (NEW) }
  class TerrainWalkable { <<existing: slab / ramp>> +board floor (a slab at the floor depth) }
  class JumpLinks { <<existing, AB-6>> links at low free walls · flag Jump }
  class ClimbLinks { <<NEW, beside JumpLinks>> links over earthwork edges every 2-3 m · flag Climb }
  class NavLayerSelection { <<existing>> JumpModifier · +ClimbModifier (NEW) }
  class DotRecastNavmeshProvider { <<existing>> per-mover filter: a link flag is open only to a mover carrying its modifier }
  class OffMeshLinkDetectionSystem { <<existing>> traversal events -> the climb / jump-in clip and its time }
  FeatureKinds --> GroundShape : the V
  FeatureKinds --> TerrainWalkable : the board floor
  ClimbLinks ..> GroundShape : edges of V / foxhole shapes
  ClimbLinks ..> NavLayerSelection : flag Climb
  DotRecastNavmeshProvider ..> NavLayerSelection
  OffMeshLinkDetectionSystem ..> ClimbLinks
```
*What the picture shows: the climb is the animals' jump mechanism with its own flag — one off-mesh machinery, two flags, no second navigation path.*

## 4. The climb — closed unless he is allowed

```mermaid
sequenceDiagram
  participant B as brain (an order, an assault, an escape)
  participant N as NavLayerSelection
  participant P as path search (Detour, per-mover filter)
  participant M as muscle (kinematics)
  B->>N: allow climbing (the ClimbModifier on his layer mask)
  N->>P: his filter opens the Climb links
  P-->>M: a path that crosses a climb link (out over the edge / down into the trench)
  M->>M: the climb: ~2-3 s out, ~1 s in, upright and exposed while on it
  Note over B,M: without the modifier the links are closed: he walks the boards inside the trench (CE-13016 prices the trench lower)
```

## 5. Decisions

| # | decision | status / lean | rejected |
|---|---|---|---|
| **VT-1** | the trench is a **V** carved on the 1 m grid: depth **4.0 m** at the centreline, 0 one cell (1 m) to each side — walls ≈ 76°, top 2 m (to ~2.8 m on a diagonal) | ✅ **user** (*"I want the V shape. It can be deeper"*); 4.0 m measured: 3.0 m buries the floor in 5.7 % of places, 3.5 m clears by 0.10 m, 4.0 m by 0.33 m | a flat 1 m floor in the ground (two posts across — only along the grid) · a 0.5 m grid (every terrain's storage and the IG's patch) |
| **VT-2** | the floor is a **board floor**: a walkable deck (a `slab`) 1.0 m wide at **1.5 m** below the natural ground along the centreline — he stands, walks and fires from it | ✅ **user** (*"the floor, like a bridge deck, could make a natural narrow floor"*); real trenches have boards / pallets | the ground as the floor (the V has none) |
| **VT-3** | **climb links** over every earthwork edge (trench and foxhole), every 2–3 m, a **Climb** flag CLOSED by default; opened by a `ClimbModifier` on the mover's layer mask | lean — the user's *"an exception for navigation when we order the soldier to jump in or climb out"*; the animals' jump links already work this way | a 45° walkable bank (not real: *"they have pretty steep sides"*) · links open to everyone (he would leave the trench for any shortcut) |
| **VT-4** | **who opens it** (behaviors): an ordered *climb out / jump in*, the trench assault (CE-13018), leaving together (CE-13017), an escape (a grenade in the trench, the position falling); the climb costs ~2–3 s out, ~1 s in, upright | lean | an open link priced high (he would still climb out under a long detour) |
| **VT-5** | **foxholes by the same rule**: a pit deepest at its centre with a board square at its floor (1.5 m); climb links round its edge | lean | the 1.5 × depth banks (CE-13002) for people |
| **VT-6** | **the dugout = such a foxhole with a thin roof** of branches or a camouflage net over part of it: it blocks SIGHT and stops nothing — no ramp, no 2 m shelter, no log-earth roof | lean — the user: *"a real foxhole has very thin roof made of branches or sometimes even just a camouflage net, and has no ramp"*; survival is the drone NOT finding him (DESIGN_Drone_War_Behaviours) | the as-built ramp + 2.2 m shelter + 0.7 m blast-proof roof (CE-13020) — moves to the heavy drone team post (R-4409) |
| **VT-7** | **vehicles**: the vehicle layer keeps the earthwork closed (as today); a tank crossing a 2 m infantry trench is a later item (a vehicle crossing link) | lean — say it, do not build it now | — |

⚠ **Unreal:** the V arrives as the existing `HeightPatch`; the boards and the thin roof are scenario decks / prisms the IG does not draw yet
(asked in [NOTE_Coordinator_To_UnrealIg_Dugout_Shape](../../blueprints/batches/NOTE_Coordinator_To_UnrealIg_Dugout_Shape.md) — decks join it).

## 6. Scenarios (the existing trench scenarios, re-based on the V)

| scenario | rows |
|---|---|
| `front-trench-move` | he walks the boards along the trench and never climbs out (no modifier) · never upright in the enemy's sight for 3 s |
| `front-trench-exit` | on the order the squad CLIMBS OUT at once along the trench (not at one end) · it leaves together |
| `front-trench-assault` | the attackers JUMP IN over the edge near the defender, not at the trench's end |
| `front-trench-occupy` | the squad takes the bays on the boards within 60 s |
| `front-dugout-vs-bomber` | the drone overhead sees the man in the open foxhole, never the man under the thin roof · an FPV that does hit the roof wounds him (no blast-proof roof) |
