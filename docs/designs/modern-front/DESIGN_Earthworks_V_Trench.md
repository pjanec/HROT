<!--STATUS
state: LIVE
updated: 2026-12-18
build-state: READY-TO-BUILD — VT-1…VT-8 APPROVED (R-4410); §7 cover leans VT-9 / VT-10 await the user; dispatched: backend CE-13036…CE-13039, behaviors CE-13040, unreal-ig CE-13041
current-answer: §2 the shape (the drawing) · §3 classes · §4 the climb · §5 decisions (VT-8 where the floor comes from) · §6 scenarios · §7 cover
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
| **VT-3** ✅ | **climb links** over every earthwork edge (trench and foxhole), every 2–3 m, a **Climb** flag CLOSED by default; opened by a `ClimbModifier` on the mover's layer mask | lean — the user's *"an exception for navigation when we order the soldier to jump in or climb out"*; the animals' jump links already work this way | a 45° walkable bank (not real: *"they have pretty steep sides"*) · links open to everyone (he would leave the trench for any shortcut) |
| **VT-4** ✅ | **who opens it** (behaviors): an ordered *climb out / jump in*, the trench assault (CE-13018), leaving together (CE-13017), an escape (a grenade in the trench, the position falling); the climb costs ~2–3 s out, ~1 s in, upright | lean | an open link priced high (he would still climb out under a long detour) |
| **VT-5** ✅ | **foxholes by the same rule**: a pit deepest at its centre with a board square at its floor (1.5 m); climb links round its edge | lean | the 1.5 × depth banks (CE-13002) for people |
| **VT-6** ✅ | **the dugout = such a foxhole with a thin roof** of branches or a camouflage net over part of it: it blocks SIGHT and stops nothing — no ramp, no 2 m shelter, no log-earth roof | lean — the user: *"a real foxhole has very thin roof made of branches or sometimes even just a camouflage net, and has no ramp"*; survival is the drone NOT finding him (DESIGN_Drone_War_Behaviours) | the as-built ramp + 2.2 m shelter + 0.7 m blast-proof roof (CE-13020) — moves to the heavy drone team post (R-4409) |
| **VT-8** | **the floor is never stored** — a trench / foxhole / bridge / dugout is stored as ONE feature (its line + template); the ONE expansion (`OverlayExpansion.Feature` → `FeatureKinds`) makes its parts (the V, the boards, a deck, a roof). In a scenario this is today's path (the overlay folder is a cache rebuilt on save, `OverlayCompiler.cs:21-25`); ⭐ NEW: a BASE terrain stores its trenches / bridges as features too and expands them ON LOAD (today only its ground shapes are carved, `TerrainWorldParser.cs:58-62`, R-11028) | ✅ **user** (*"The floor cannot be scenario solid. The floor needs to be part of the terrain the same way as the roof on the building is … And of course we want to create the trench in a scenario as well."*) | a stored deck / roof part beside the trench (two records of one thing) |
| **VT-7** ✅ | **vehicles**: the vehicle layer keeps the earthwork closed (as today); a tank crossing a 2 m infantry trench is a later item (a vehicle crossing link) | lean — say it, do not build it now | — |

⚠ **Unreal:** the V arrives as the existing `HeightPatch`; the boards and the thin roof are DERIVED terrain parts (VT-8) — from a base terrain they reach the IG through its terrain export (as building roofs do); from a scenario's overlay the IG does not draw them yet
(asked in [NOTE_Coordinator_To_UnrealIg_Dugout_Shape](../../blueprints/batches/NOTE_Coordinator_To_UnrealIg_Dugout_Shape.md) — decks join it).

## 6. Scenarios (the existing trench scenarios, re-based on the V)

| scenario | rows |
|---|---|
| `front-trench-move` | he walks the boards along the trench and never climbs out (no modifier) · never upright in the enemy's sight for 3 s |
| `front-trench-exit` | on the order the squad CLIMBS OUT at once along the trench (not at one end) · it leaves together |
| `front-trench-assault` | the attackers JUMP IN over the edge near the defender, not at the trench's end |
| `front-trench-occupy` | the squad takes the bays on the boards within 60 s |
| `front-dugout-vs-bomber` | the drone overhead sees the man in the open foxhole, never the man under the thin roof · an FPV that does hit the roof wounds him (no blast-proof roof) |

## 7. Cover — how the cover search treats a V trench and a hole *(user `2026-12-18`: "How the cover sensor will work with trenches and holes?")*

📐 **Measured — the three readers of a hole, all keyed to the ground shape's DEPTH today:**

| reader | today | with the V (4 m deep) — ⛔ would break |
|---|---|---|
| the cover database's ground cover (`TerrainCoverProvider.cs:76-110`) | along both banks of a Ditch quad, a point every few m just inside the bank, facing it; a foxhole's four all-round points; stance by depth (≥ 1.5 stand · ≥ 0.9 crouch · ≥ 0.45 prone) | depth 4 ⇒ "stand" at the V's depth, the point's place on a V wall |
| fighting positions (`FightingPositions.cs`, FP-1) — what `FindFightingPosition` finds and the occupant mark | a Ditch quad **0.9–1.8 m** deep; bays every 2.5 m along a trench facing each bank; a foxhole's centre pair | ⛔ 4 m > `MaxDepth` 1.8 ⇒ **no positions at all** |
| the trench route (`TrenchArea`, CE-13016) | the same 0.9–1.8 m rule prices the trench floor ×0.7 | ⛔ no trench area |
| overhead cover (`OverheadCoverTest`, used by `FindShelter`) | a vertical sight line from just above a STANDING eye; blocked ⇒ covered | a thin roof laid on the ground is BELOW a standing man's eye on the boards (his eye ≈ 0.2 m above the lip) ⇒ ⛔ the dugout roof would not count |

**What does NOT change:** whether he is seen or hit is the body-point lines through the GROUND — the V's walls are ground, so a man on the boards is
hidden or exposed by the real shape, at every angle (the sight and fire traces need nothing new).

| # | decision (lean — the user approves) | why |
|---|---|---|
| **VT-9** | ⭐ **an earthwork's depth for people = its FLOOR's depth** (the boards, 1.5 m), never the V's: the ground cover stance, the fighting positions (1.5 m is inside 0.9–1.8), the trench route all read it; every such point stands ON the boards (their surface), facing a bank | one number the three readers share — ⛔ not three special cases for the V. At 1.5 m: crouched (eye 1.1) he is 0.4 m below the lip — hidden; standing (eye 1.7) he fires over it (H-2's rule: 1.2 m and deeper ⇒ crouch below, stand to fire) |
| **VT-10** | ⭐ **the thin roof is a material that hides and stops nothing** (branches / a camouflage net: sight ~0.1, ~5 mm RHA per m — `materials.json` keeps sight and fire apart already); `OverheadCoverTest` starts from the occupant's **crouched** eye when the point is in a hole | the roof lies at the ground; the test's standing-eye start would miss it. ⭐ It then means "concealed from above" — what hiding from a drone needs; ⛔ not protection from shells (a later "protected" weight if artillery shelter needs it) |
