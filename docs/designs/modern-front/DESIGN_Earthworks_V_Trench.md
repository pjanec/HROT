<!--STATUS
state: LIVE
updated: 2026-12-20 (VT-17, R-2177: the climb is low; prone on top when threatened)
build-state: BUILT (backend, 2026-12-18) — V-1 CE-13036 · V-2 CE-13037 · V-3 CE-13038 · V-4 CE-13039; see §8 AS BUILT. Open: behaviors CE-13040 (the order that opens the climb), unreal-ig CE-13041; §9 the player in a trench + ONE climb (R-4417) — DISPATCHED: backend CE-13062, ui CE-13063, unreal-ig CE-13064; §10 the boards reach the walls (R-4418) — backend CE-13065
current-answer: §11 the side dugout (CE-3590, as built) · §10 the boards reach the walls (R-4418) · §9 the player in a trench, one climb for AI and player (R-4417) · §2 the shape (the drawing) · §3 classes · §4 the climb · §5 decisions (VT-8 where the floor comes from) · §6 scenarios · §7 cover
stale-below: nothing
supersedes: the ramp-and-shelter dugout of PLAN_Modern_Front §11.1 (built by backend as CE-13020) and, for people, the 45° earthwork banks of CE-13002 (DESIGN_Terrain_Height §10 SL-5)
known-rot: §11's side-dugout shape (carve + thin roof) is superseded by DESIGN_Buried_Buildings_And_Moving_Rooms §6 (CE-3591); §4 shows the climb's time (~2–3 s out, ~1 s in) as if built — ⛔ it was not (measured 2026-12-18); §9 VT-11 builds it
known-conflict: none (DESIGN_Ground_Patches_And_Road_Blockage.md §4c-2 is marked SUPERSEDED by this design, 2026-12-18)
related-designs:
  - ../motion-models/DESIGN_Link_Traversal.md — GENERALISES VT-11: one LinkTraversal for climbs, ladders, vaults, lifts (user 2026-12-20: design climbing in general first); the trench climb is its first kind
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried buildings, tunnels and moving rooms (CE-3591/3592); REPLACES §11's side-dugout shape with a buried one-room building + an infantry tunnel
  - DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding; §14.4 OWNS the fortified BUNKER (a sunk log-earth room under a heavy roof) — the side dugout here is its unfortified sibling
  - PLAN_Modern_Front.md — §9 trenches for soldiers (R-4406), §11.1 the dugout (superseded by §5 here)
  - DESIGN_Fighting_Position.md — the earthwork IS the position (FP-1); bays along a trench; the occupant mark the brain reads (R-4405)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS ground shapes (§4c ditch / foxhole presets, §4c-2 the dugout) — the V mode joins them
  - ../../DESIGN_Terrain_Height.md — §10 OWNS the slope rules (SL-3 the gait's 45°, SL-4 the navmesh, SL-5 the banks) and §10.2 the trench route (CE-13016)
  - ../animals/DESIGN_Animals.md — §9a OWNS the off-mesh jump links (AB-6) the climb links reuse
  - DESIGN_Drone_War_Behaviours.md — the soldier who hides in a hole under a drone (§6.1)
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-21 draws the ground; scenario decks / prisms are not drawn yet (asked)
  - DESIGN_Front_Line_Terrain.md — the first IMPORTED terrain whose trenches and foxholes are V features (its input set's ground layer → hrot.features, CE-12022)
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

![Earthworks for people](EARTHWORKS_Layout.svg)

*What the layout shows: how the three earthworks are USED — the boards a man stands on, the bays he fights from, the climb links he may take only when allowed, and the thin roof that hides him; generated by [`EARTHWORKS_Layout.py`](EARTHWORKS_Layout.py) from the same V rule.*

![The V trench on the grid](V_TRENCH_Geometry.svg)

*What the picture shows that prose hid: the grid decides the walls (one cell each side, so a V 2 m wide at the top), and the boards — not the ground —
are what the soldier stands on; at every angle and offset the ground stays ≥ 0.33 m below them within his body's width (⛔ on a FLAT base: a board is a plane through its four corners, so on rolling ground a long board drifts off "1.5 m under the ground" — see §8, CE-13056), so the navmesh's floor is the boards. The generator [`V_TRENCH_Geometry.py`](V_TRENCH_Geometry.py) holds the rule and prints the check.*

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
  M->>M: the climb: ~2-3 s out, ~1 s in, LOW (rolls over the lip, crouch height) - ends in the stance the brain asked (VT-17)
  Note over B,M: without the modifier the links are closed: he walks the boards inside the trench (CE-13016 prices the trench lower)
```

## 5. Decisions

| # | decision | status / lean | rejected |
|---|---|---|---|
| **VT-1** | the trench is a **V** carved on the 1 m grid: depth **4.0 m** at the centreline, 0 one cell (1 m) to each side — walls ≈ 76°, top 2 m (to ~2.8 m on a diagonal) | ✅ **user** (*"I want the V shape. It can be deeper"*); 4.0 m measured: 3.0 m buries the floor in 5.7 % of places, 3.5 m clears by 0.10 m, 4.0 m by 0.33 m | a flat 1 m floor in the ground (two posts across — only along the grid) · a 0.5 m grid (every terrain's storage and the IG's patch) |
| **VT-2** | the floor is a **board floor** (⭐ its width is SUPERSEDED by VT-16, §10: derived from the V, reaching under the walls): a walkable deck (a `slab`) 1.0 m wide at **1.5 m** below the natural ground along the centreline — he stands, walks and fires from it | ✅ **user** (*"the floor, like a bridge deck, could make a natural narrow floor"*); real trenches have boards / pallets | the ground as the floor (the V has none) |
| **VT-3** ✅ | **climb links** over every earthwork edge (trench and foxhole), every 2–3 m, a **Climb** flag CLOSED by default; opened by a `ClimbModifier` on the mover's layer mask | lean — the user's *"an exception for navigation when we order the soldier to jump in or climb out"*; the animals' jump links already work this way | a 45° walkable bank (not real: *"they have pretty steep sides"*) · links open to everyone (he would leave the trench for any shortcut) |
| **VT-4** ✅ | **who opens it** (behaviors): an ordered *climb out / jump in*, the trench assault (CE-13018), leaving together (CE-13017), an escape (a grenade in the trench, the position falling); the climb costs ~2–3 s out, ~1 s in, ⭐ low — ⛔ SUPERSEDED: "upright" (VT-17, R-2177). ⭐ **As built:** IN — a man's move to a fighting-position post (CE-13040, `AdvanceParams.MayClimb`); OUT for an ordered move — `CE-13017` (`2026-12-22`, ⭐ NARROWED `2026-12-23`: only a man standing IN a fighting position — 📐 bisect + A/B: for any man it sent a Rifleman crossing the open to his bay into a dither under fire, front-trench-occupy (3) red; with it narrowed the scenario passes; IN is the post's own climb, CE-13040): an ordered move (`AdvanceAndAttack`) that fails UNREACHABLE is re-sent at once, ONCE, with the `ClimbModifier` (`AdvanceState.ClimbOut`) — the navigation's own verdict decides, the brain reads no terrain (R-4405); the modifier opens only the climb links, so an upper floor stays unreachable (CE-2523's wait). Never the first try, so a move with a way along or round a trench keeps to it (`front-trench-move`). ⛔ SUPERSEDED the same day: "OUT only, for a man standing in a fighting position" — the defend's march to a point ON the trench's floor failed the same way and never walked. Leaving TOGETHER: ⭐ a SQUAD's order reaches its men as `AdvanceTo`, and an `AdvanceTo` resolved for a man standing IN a fighting position carries `MayClimb` from the FIRST try (`129c5ba584`) — every man gets it on one tick and climbs out over the lip beside his bay. ⛔ SUPERSEDED the same day: "each climbs at his first failed try" — a trench whose ends run out gave every man some way along the floor, so nobody failed and each walked off to an end (📐 front-trench-exit: the last 20 s+ after the first). A lone man's own move (`PersonMove`) keeps to the floor (front-trench-move). ⭐ **BLOCKED too** (the trace, `2026-12-22`): a move that fails BLOCKED while the man has not moved (< 0.5 m since it was sent) counts toward CE-2523's give-up (wait 3 s, retry, fail after 3 — his squad posts him elsewhere) — ⛔ never a climb: tried first, it sent a man blocked on the floor under fire out over the lip (front-trench-occupy (3) red: a Rifleman upright in sight at 81.5 s); a blocked man who moved keeps CE-2450's immediate re-send. 📐 front-trench-exit: the march slot lay on the one-man-wide floor with squad-mates in their bays across it — "blocked" every ~2 s, re-sent for good | lean | an open link priced high (he would still climb out under a long detour) |
| **VT-5** ✅ | **foxholes by the same rule**: a pit deepest at its centre with a board square at its floor (1.5 m); climb links round its edge | lean | the 1.5 × depth banks (CE-13002) for people |
| **VT-6** ✅ | **the dugout = such a foxhole with a thin roof** of branches or a camouflage net over part of it: it blocks SIGHT and stops nothing — no ramp, no 2 m shelter, no log-earth roof. ⭐ **Its floor is the trench's 1.5 m (CE-6575, `2026-12-22`)** — 🔒 user `2026-12-22`: *"the dugout men must see over the edge otherwise he could not watch and defend. i guess the dugout depth was not wrong, i thing the guy could stay inside under the roof in crouched posture if he wanted himself to be hidden from drones. he also needs to be able to climb out which the not so deep (similar depth as the trenches) dugout would do well"*: STANDING he watches over the edge (his head above the flush roof), CROUCHED he is under the roof and hidden; ⛔ a deeper dugout floor was built and reverted | lean — the user: *"a real foxhole has very thin roof made of branches or sometimes even just a camouflage net, and has no ramp"*; survival is the drone NOT finding him (DESIGN_Drone_War_Behaviours) | the as-built ramp + 2.2 m shelter + 0.7 m blast-proof roof (CE-13020) — moves to the heavy drone team post (R-4409) |
| **VT-8** | **the floor is never stored** — a trench / foxhole / bridge / dugout is stored as ONE feature (its line + template); the ONE expansion (`OverlayExpansion.Feature` → `FeatureKinds`) makes its parts (the V, the boards, a deck, a roof). In a scenario this is today's path (the overlay folder is a cache rebuilt on save, `OverlayCompiler.cs:21-25`); ⭐ NEW: a BASE terrain stores its trenches / bridges as features too and expands them ON LOAD (today only its ground shapes are carved, `TerrainWorldParser.cs:58-62`, R-11028) | ✅ **user** (*"The floor cannot be scenario solid. The floor needs to be part of the terrain the same way as the roof on the building is … And of course we want to create the trench in a scenario as well."*) | a stored deck / roof part beside the trench (two records of one thing) |
| **VT-7** ✅ | **vehicles**: the vehicle layer keeps the earthwork closed (as today); a tank crossing a 2 m infantry trench is a later item (a vehicle crossing link) | lean — say it, do not build it now | — |

⚠ **Unreal:** the V arrives as the existing `HeightPatch`; the boards and the thin roof are DERIVED terrain parts (VT-8) — from a base terrain AND from a scenario they arrive the same way, as `DPS_TerrainPart` (CE-11128, gateway R-175: one feature, one path — the base's carved ground still comes in its terrain export) (drawing spec: [NOTE](../../blueprints/batches/NOTE_UiIntegration_To_UnrealIg_Trench_Boards_Roofs_And_Nets.md), CE-11126 fixed the prism `BaseZ` that was sent as 0); from a scenario's overlay the IG does not draw them yet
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

| # | decision — ✅ APPROVED (R-4411; user `2026-12-18`: *"Approved."*) | why |
|---|---|---|
| **VT-9** | ⭐ **an earthwork's depth for people = its FLOOR's depth** (the boards, 1.5 m), never the V's: the ground cover stance, the fighting positions (1.5 m is inside 0.9–1.8), the trench route all read it; every such point stands ON the boards (their surface), facing a bank | one number the three readers share — ⛔ not three special cases for the V. At 1.5 m: crouched (eye 1.1) he is 0.4 m below the lip — hidden; standing (eye 1.7) he fires over it (H-2's rule: 1.2 m and deeper ⇒ crouch below, stand to fire) |
| **VT-10** | ⭐ **the thin roof is a material that hides and stops nothing** (branches / a camouflage net: sight ~0.1, ~5 mm RHA per m — `materials.json` keeps sight and fire apart already); `OverheadCoverTest` starts from the occupant's **crouched** eye when the point is in a hole | the roof lies at the ground; the test's standing-eye start would miss it. ⭐ It then means "concealed from above" — what hiding from a drone needs; ⛔ not protection from shells (a later "protected" weight if artillery shelter needs it) |

## 8. AS BUILT *(backend, `2026-12-18`; CE-13036 V-1 · CE-13037 V-2 · CE-13038 V-3 · CE-13039 V-4)*

| piece | as built | where |
|---|---|---|
| **V ground mode** (VT-1) | `GroundShapeMode.V`; the shape's `Polygon` holds the CENTRELINE; weight `max(0, 1 − dist ÷ 1)` (`VHalfWidth`), depth `Value` = 4.0 m (`DitchPresets.VDepth`); the deepest wins where V's overlap (`Group` union); skirt = 1 m; cut off a road corridor in 1 m slices (`OffCorridors`, the V's runs between the slices stay) | `GroundPatches.cs` (`WeightOf`, `SkirtOf`, `VRunsOffCorridors`), `TerrainWorldParser.cs` |
| **presets** | `ditch` = V trench (obstacle, boards), `foxhole` = V hole 1.5 m long (no obstacle, boards), `dugout` = foxhole + thin roof. ⭐ **Stay as before:** `at-ditch` (the anti-tank ditch, 2 m, vehicle obstacle), `berm`, every `mf-*` minefield ditch, `level` / `raise` / `lower` | `FeatureKinds.cs` (`TrenchV`, `FoxholeV`, `Dugout`) |
| **board floor** (VT-2) | per segment a walkable `slab` ring, 1.0 m wide, z = the base terrain's ground − 1.5 (explicit absolute z: an overlay parses with `baseZ` 0), joints overlap half a board | `FeatureKinds.Boards` |
| **thin roof** (VT-6/VT-10) | a prism of the new `branches` material (sight 0.1, 5 mm RHA/m, no movement block), 5 cm thick, laid on the natural ground over u ∈ [−1.7, 0.2] × v ± 1.4 of the hole's frame; a prism thinner than 0.3 m (`TerrainWorld.IsScreen`) is no surface, no solid to stand on / in and no footprint band — it only hides | `FeatureKinds.Dugout`, `TerrainWorld.cs`, `Data/materials.json` |
| **removed** | the dugout's ramp, 2 m shelter, 0.7 m log-earth roof and the per-side skirt (`GroundShape.SideSkirts`, `SideWeight`) — nothing else used them. ⭐ **Kept:** the `log-earth` material and `blastResistanceMmRhaPerM` (CE-3583) — proven by `AreaEffectSystemTests.CE3583_…` and `NedTkbBuilderCombatTests.CE3583_…` — for the drone team post (R-4409) | |
| **depth for people** (VT-9) | `FightingPositions.IsTrench` is true for an obstacle V; `AddV` puts a bay every 2.5 m along a trench (a pair at a foxhole's middle) ON the boards (`BoardZ`, depth 1.5); `TrenchArea` volumes per V segment (`NavDoorways.Ditches`); the cover database's ground cover skips a V (its cover IS its fighting positions) | `FightingPositions.cs`, `NavDoorways.cs`, `TerrainCoverProvider.cs` |
| **climb links** (V-2, VT-3) | `ClimbLinks.For(world)`: Climb-flag off-mesh links every 2.5 m, both sides of every V segment, from the boards' edge to the ground 1.6 m beside it; ONE off-mesh machinery with `JumpLinks` (a `Flag` on the link record, `NavPolyFlags.Climb = 4`, `NavLayerSelection.ClimbModifier = 1u << 19`); closed unless the mover carries the modifier (`DoorAwareQueryFilter._linkFlags`, `WithClimb`) | `ClimbLinks.cs`, `JumpLinks.cs`, `NavLayerSelection.cs`, `DotRecastNavmeshProvider.cs`, `RecastNavmeshBaker/Factory.cs` |
| **base terrain features** (V-3, VT-8) | `world.json` `hrot.features[]` = `{key, kind (name or number), template, headingDeg, pad, seed, at, points}`; `TerrainFolderWorld.ReadWorld` calls `BaseFeatures.Expand` — the SAME `OverlayExpansion.Feature` + `TerrainWorldMerge.Merge` a scenario goes through; nothing expanded is stored | `BaseFeatures.cs`, `TerrainFolderWorld.cs` |
| **overhead cover from a hole** (V-4, VT-10) | `OverheadCoverTest` starts a man's line from his CROUCHED eye when the point is in a hole (`InHole`: the ground 1.5 m away on some side ≥ 0.9 m above the point) | `OverheadCoverTest.cs` |

**Deviations (stated):**
① the boards under a road corridor are not cut — only the V's ground is (a V stops at a road; its boards stay below the level road, a walkable island reaching nothing). ② the `ditch` / `foxhole` presets' old plain-cover ring (CE-4593 G-27) is gone for a V: the cover is the fighting positions on the boards. ③ the climb links exist and are closed; the ORDER that opens them is behaviors' CE-13040 — until it lands, `front-trench-exit` / `front-trench-assault` keep their pre-V rows.

**User decision `2026-12-18` (VT-1, width):** the V is 2 m across at the top (about 2.8 m on a diagonal) and the 4 m is its DEPTH. Earth fill blocks that would narrow the open trench to 1 m are **DEFERRED, not built**: *"No need for earth walls. … We will first see what the ditches looks like with pure terrain grid approach without adding the walls first."* Revisit once the user has seen the pure-grid V.

**CE-13056 — "a V-trench walker drops under the boards" (unreal-ig NOTE, `2026-12-18`), as found and fixed.**
- ⛔ **Lean refuted:** a walkable second floor under the boards did not appear in the bake on any minimal world (flat or rolling, headings 0 / 22.5 / 30 / 45 / 67.5°, half-cell offsets, a zig-zag): the V's bottom triangles are ≥ 76° steep except at a half-cell offset, where the flat floor is only 0.5 m under the boards (< the 1.8 m agent).
- **Reproduced instead (`FightingPositionTests.CE13056_*`, red-proof: one slab per segment):** a board was ONE planar slab through its four corners per segment. On rolling ground (the front-line terrain's) a long board drifted off "natural − 1.5 m", meeting or sinking under the V's own ground, and a body that steps off the board finds only the V's bottom (the ground follower takes the highest surface ≤ feet + 0.6 m).
- **Fix:** boards are made in ≤ `BoardPieceM` = 2 m pieces that follow the natural ground (`FeatureKinds.Boards`); a 12-gon JOINT slab fills the outside wedge at every bend; the navmesh `Ditches` volumes now stamp the BOARD band (`TrenchArea`, was the V's carved height −4…−2, i.e. the bottom and not the boards) and a NULL volume (area 0) makes every span > 0.7 m under the boards non-walkable (defence in depth; vehicles keep the earthwork closed as before; animals share the infantry layer and get the same). Not red-proved on its own: the joint and the null volume (the rail stays green without them); the 2 m pieces are.
- ⚠ NOT verified on the reporter's terrain by me beyond one `front-line-terrain` run (see the reply NOTE).

## 9. The player in a trench — one climb for the AI and the player *(user `2026-12-18`, R-4417)*

> 🔒 User: *"the human control player might not be able to jump out of the trench, and I'm not sure if he will be able to jump in … Climbing out is
> probably easy if we use the jumping key, like the space."* · then: *"we do not have to prevent the player to just fall down if he goes forward
> towards the trench. That's natural. So the jump key or the climb key should be likely left for upwards movement … going down is something
> automatic … So I would allow it."*

📐 **Measured `2026-12-18`** (unreal-ig's [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md) addendum, confirmed):

| claim | where |
|---|---|
| a player's step may not leave the walkable mesh: it slides along the edge or is held | `ManualMotion.KeepOnNavmesh`, called for an operator's man at `CarKinematicsSystem.cs:343` |
| a V's walls are not walkable; the boards and the ground are joined only by the climb links (§8) | `ClimbLinks.cs` |
| the links are path-search shortcuts, closed without the modifier; a player's direct steps never use them | `ClimbLinks.cs`, `DoorAwareQueryFilter` |
| ⇒ a player can neither climb out (he slides along the wall) nor walk in (the step is refused) | the three above |
| Space / gamepad A are bound to the `Climb` axis (`ManualDrive.Vertical`), but only a flyer sends it; a man on foot sends 0 | `EmbodiedKeys.cs:225`, `PossessionStation.cs:2289` |
| ⛔ no timed climb exists — the design's ~2–3 s out / ~1 s in is not built; an AI path over a link would walk it | searched `FDP/Toolkits` + `Hrot/Subsystems`: none |
| a body already OFF the mesh moves free ⇒ one pushed into the slot under the boards stays there | `ManualMotion.cs:67` |

```mermaid
sequenceDiagram
  participant K as player keys (HROT station / any station)
  participant D as ManualDrive
  participant C as CarKinematicsSystem (manual walker)
  participant L as ClimbLinks index (the baked links)
  participant T as EarthworkClimb (NEW - one traversal)
  participant A as AI path follower
  K->>D: Space held -> Vertical +1 (a man on foot too)
  D->>C: his drive, this tick
  C->>L: a link within 1 m, its far end higher, about ahead of him?
  L-->>C: the link
  C->>T: climb OUT on it (low over the lip, ~2.5 s, ends in his requested stance)
  T-->>C: at the link's ground end, on the mesh
  K->>D: W toward the trench
  C->>C: the step leaves the mesh at a V's lip
  C->>L: the nearest link whose far end is LOWER, within reach?
  C->>T: DROP IN on it (~1 s, lands on the boards)
  A->>T: a path crossing a Climb link (the modifier, CE-13040) - the SAME traversal
```
*What it shows: the player and the AI meet in ONE traversal over the SAME baked links — the player only chooses differently (Space up; walking over
the edge down); nothing new goes on the wire (`ManualDrive.Vertical` exists).*

| # | decision | why | rejected |
|---|---|---|---|
| **VT-11** | **ONE climb traversal** (`EarthworkClimb`) over a climb link — ⭐ LOW while on it (VT-17: rolls over the lip at crouch height; ⛔ SUPERSEDED "upright"), ~2.5 s up, ~1 s down, ending at the link's far end on the mesh — used by the AI's path (a Climb link on it) AND the player | one implementation; the AI's climb was not built either | a player-only climb (two of one movement) |
| **VT-12** | **up = Space**: a man on foot sends `ManualDrive.Vertical` like a flyer; held while a link is within 1 m, its ground end higher, about ahead (± 60° of his facing) ⇒ he climbs out; no link ⇒ nothing | the user's key; the input field already exists | a new key / a new wire field |
| **VT-13** | **down = walking**: a player's step that leaves the mesh at a V's lip TOWARD the trench / foxhole drops him in (the nearest link down, within its reach) — ⭐ no key, no refusal | user: *"going down is something automatic … So I would allow it"* | Space to jump in (an extra step a soldier does not take) |
| **VT-14** | **a man in the slot under the boards is put back** on the nearest board point (inside a V only; elsewhere an off-mesh body stays free as today) | unreal-ig's open hole; a man must never be stuck under the floor | a wider board (user: no widening) |
| **VT-15** | **the HUD says it**: in HROT's station, *"Space: climb out"* while a link is in reach; the climb is drawn from the replicated position and stance (HROT map and Unreal) | the player must know where he can climb | — |
| **VT-17** *(user `2026-12-20`, R-2177)* | ⭐ **the climb keeps him LOW, and danger leaves him LYING on top** — out: he pushes up and rolls over the lip on elbows and knees (crouch height, head and back above the lip for the climb's ~2.5 s), never standing on it; in: he sits on the lip and slides down (~1 s). ⭐⭐ **How he ends on top is the BRAIN's parameter, never the body's judgement** (🔒 user: *"The theme host, who usually handles the movement, doesn't know whether there are enemies or something. This is the brain job. … It needs to be a parameter."*): the climb ends in his REQUESTED stance — `StanceIntent.TargetStance`, which the brain already writes with every move (`StanceRequest.Set`, via the move's gait). The brain asks PRONE when an enemy is known or fire is on him lately, CROUCHED when quiet (behaviors, CE-13040); the SimHost only plays the low climb and then takes that stance — ⛔ it reads no threat. No new field: `MoveToParams` is full and the stance already travels. ⭐ Getting up and running is NOT the climb's decision: the move's under-fire rules (AQ96 — the rush, the crawl to near cover, the drop) and his order decide — an attack / leave order rises and rushes (his stress may stop him), no such order stays down or crawls. ⭐ **The PLAYER gets the same rule** (🔒 user: *"something similar should apply also to when a player is trying to climb out"*): his Space climb is the same low traversal and ends in his requested stance — his own stance key sets it, before or after when he chooses — his key stands where the AI's order stands | 🔒 user: *"Shouldnt the soldier climb out in some kind of low profile, not upright position? … when climbed up he could stay in laying position And only then he can stand up if he really needs to run or it is safe to standup … If there is enemy he should stand up and run only if he is ordered to attack.( If his morale allows.)"* | upright on the lip (VT-4 / VT-11 as first written: an easy target every climb) · the climb deciding to stand him up (two owners of one choice) · a low-nerve man refusing the climb (later, a stress rule) |
| **VT-18** *(user `2026-12-21`, CE-3742)* | ⭐ **a climb OUT ends 1.4 m beyond the lip; a jump IN starts at the lip** — each climb point is TWO one-way links (`ClimbLinks.ReachOutM` 2.4 m, `ReachInM` 1.6 m from the line): the man who rolls over the lip has his whole body on the ground (room to lie, VT-17; the IG draws the roll ending on the surface), the man going in sits on the lip as before. 📐 One two-way link at 2.4 m turned `lt-trench-jump-in` red (base green) | 🔒 user: *"Move it to 1.4 m"* (unreal-ig's ask: "at least a body length beyond the lip") | one two-way link at 2.4 m (breaks the jump-in) · 1.6 m both ways (the roll ends half on the lip) |
| **VT-18b** *(user `2026-12-22`, CE-12036)* | ⭐ **a climb OUT ends 0.45 m beyond the lip** (`ClimbLinks.ReachOutM` 1.45 m from the line) — where the tuned climb clip leaves him CROUCHED (user: *"ends up in crouch which looks realistic"*); ⛔ SUPERSEDES VT-18's 1.4 m (room to lie after a roll); the jump IN unchanged (1.6 m) | the trench scenarios re-run (`lt-trench-*`, `front-trench-*`) |

| scenario | rows |
|---|---|
| `front-player-trench` | a possessed man on the boards holds Space at the wall ⇒ he is on the ground beside the trench within 4 s · ⭐ holding W at the wall WITHOUT Space never gets him out (he stays below the natural ground) · walking forward off the lip drops him onto the boards within 2 s (his z ≈ the boards' 1.5 m) · while climbing he is upright (exposed) |
| `front-player-slot` | a man placed in the slot under the boards ⇒ on the boards within 1 s |
| `front-trench-exit` *(existing)* | the AI's climb out now runs the same traversal (CE-13040 opens it) — unchanged rows |

| task | lane | what |
|---|---|---|
| **CE-13062** | backend | VT-11 `EarthworkClimb` + a links-by-position index; VT-12 / VT-13 in the manual walker; VT-14 the slot rescue; the AI path's Climb link runs it; scenarios `front-player-trench`, `front-player-slot` |
| **CE-13063** | ui | VT-12 Space → `Vertical` for a man on foot (the station; the gamepad A too); VT-15 the HUD hint and the climb drawn in the map |
| **CE-13064** | unreal-ig | the climb-out and drop-in drawn (a clip or a blend from the replicated stance and z) for a player and an AI alike |

### 9a. AS BUILT — VT-14, the slot rescue (backend `2026-12-21`)

| | as built |
|---|---|
| the rule | `CarKinematicsSystem.FinishMove` → `TrySlotRescue`: a PERSON's step that would drop him more than `SlotDropM` (0.25 m) inside a V to below its boards puts him on the NEAREST BOARD POINT instead (`FightingPositions.TryBoardPoint`: across the line, 0.15 m inside the boards' edge, at `BoardZ`). Loops only, on a drop only |
| 📐 why | behaviors' [NOTE](../../blueprints/batches/NOTE_Behaviors_To_Backend_Men_Under_The_Boards.md), measured live on `front-trench-occupy`: a man who climbed in (the AI climb, DESIGN_Link_Traversal CE-3720) stepped 0.1 m off the 1 m boards' edge — a 0.48 m drop, inside the ledge rule's `MaxStepDown` (1 m) — and stood on the V's floor (z 0.02) for good. With the rule: on the boards (z 0.5), the same two men. 📐 Their posts are ON the zig-zag line (0.03 m); the drop was at 0.50 m out — the boards' edge at a bend (VT-19's case) |
| rail | `LinkTraversalTests.VT14_APointInTheSlot_HasItsNearestBoardPoint_APointOutsideTheVNone` (red-proved: the lateral clamp out). ⚠ The WALK is proven live only: in the rail's fixture the navmesh keeps a man on the boards (CE-2304), so a walker rail passed with the rule out — a vacuous rail, removed |
| ⭐ CE-13106 — only onto the V's GROUND | the rule is one function, `CarKinematicsSystem.TrySlotRescue`, and it rescues only a landing ON THE GROUND (`GroundGrade.OnGround`) where the man is NOT standing in a buried room's air (`InVolume` 1 m over the landing, `SlotRoomProbeM`). 📐 Measured with a log in the rescue: he steps onto the first notch step at its trench-side EDGE (y 100.52, landing 0.15), where the V's floor is only 0.06–0.11 under it — within the floor tolerance, so "on the ground" alone still fired; the room-air test is what tells the step from the slot. Rescue off ⇒ the scenario passes (the rescue WAS the cause). 📐 coordinator ([NOTE](../../blueprints/batches/NOTE_Coordinator_To_Backend_Slot_Rescue_Blocks_Side_Dugout.md)): `front-side-dugout` row (1) went red — the side dugout's two notch steps are BUILT floors 0.35 / 0.70 m under the boards inside the V (§10a), and the rescue lifted a man going down them back. Rail `TerrainWorldMergeTests.CE13106_TheSlotRescue_LeavesAManOnTheSideDugoutsSteps_ButStillCatchesADropIntoTheSlot` (centre AND edge points; red-proved: the room-air probe out ⇒ the edge is "rescued") |
| ⏳ still open | CE-13065 (§10): the boards reach the walls, so the slot no longer exists; VT-14 stays as the safety net (VT-19) |
| ⛔ not built yet | VT-12 / VT-13 (the player's Space at the lip, walking over the edge drops in) — DESIGN_Link_Traversal CE-3726, waits on ui's CE-13063 |

### 9b. AS BUILT — the boards are a floor for the gait's slope rule too (CE-2636, behaviors `2026-12-31`)

⭐ CE-13003's 45° rule (`CarKinematicsSystem`, `DESIGN_Terrain_Height` §10 SL-3) read the heightfield ahead of a man — and on V boards that is the V's cut UNDER them (📐 `front-trench-defend`:
`GroundGrade.Ahead` −2.15, 860 refusals in 15 s, every man authored in the trench frozen; `front-trench-move` passed only because its man walks the line from the trench's end).
⭐ A step whose start AND end are on the boards (`CarKinematicsSystem.OnTrenchBoards` — `FightingPositions.TryBoardPoint` answers his own spot at the boards' height) skips the rule, exactly
as a floor frame does (CE-5132). Rail `CarKinematicsSystemTests.CE2636_AManOnATrenchsBoards_WalksRoundTheBend`.

## 10. The boards reach the walls — no slot, the trench as narrow as before *(user `2026-12-18`, R-4418)*

> 🔒 User: *"The unreal likely mentioned also widening the board. I told him not to because I thought it meant widening the width of the floor in the
> trenches, which I do not want. I want the trenches to stay narrow, but it meant probably widening it to avoid the space between the edge of the
> board and the side of the trench or hole. This is desired."* ⇒ ⛔ **SUPERSEDES** the withdrawal in unreal-ig's
> [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md) (*"No widening of the boards …"*) — the walls stay, the trench stays as narrow; only the BOARD reaches under them.

📐 **The geometry** (the V rule `4 · max(0, 1 − d / 1)`, the boards' top 1.5 m down): the wall reaches the boards' top at **d = 0.625 m** on a run
along the grid and **0.884 m** on a diagonal (`0.625 · √2`) — ✅ unreal-ig measured **0.88 m at 99 %** on `front-line`: the same number. Beyond it the
board lies UNDER the wall's earth, with **0.3 m (at 0.7 m out) to 1.3 m (at 0.95 m)** of earth over it — less than a man's 1.8 m ⇒ not standable.

| # | decision | why | rejected |
|---|---|---|---|
| **VT-16** | the board is **derived from the V**: `2 · VHalfWidth · (1 − BoardDepth / VDepth) · √2 + 0.2` ≈ **1.97 m** (follows `VDepth` / `BoardDepth` if they change) — the floor a man SEES and walks is still wall to wall (1.25 m on a straight run, ~1.77 m on a diagonal — exactly today's opening); the rest is hidden under the earth | closes the slot everywhere the V can open; never visible | a fixed 1.8 m (unreal-ig's first lean — misses the joints' margin and does not follow the V); the walls made shallower (user: no) |
| **VT-17** | the **walkable band = the OPEN part only**, and an AI's centre stays **≥ 0.3 m (the infantry radius) from the wall's foot** — 📐 measured: the walkable floor comes from the RASTERISED board slab, and Recast drops a span with less than 1.8 m of clearance (the buried part has 0.3–1.3 m of earth over it) and erodes the rest by the agent radius (`RecastNavmeshBaker`, radius 0.3); the CE-13056 volumes (`NavDoorways.Ditches`) only re-label areas and blank the V's bottom ⇒ ⭐ the AI's band grows from ~0.4 m (1.0 board − 2 × 0.3) to ~0.65 m on a straight run (1.25 − 0.6), ~1.2 m on a diagonal — **never into the wall**. ⚠ to PROVE in the rail, not assumed: the clearance filter on a sloped wall cell | a buried edge must not become a place to stand; a body must not clip the wall | stamping the whole board walkable |
| **VT-18** | the **climb links' board end stays at the OPEN floor's edge** (today `ClimbLinks.BoardEdgeM = BoardWidth / 2` — ⛔ it would move under the earth): the wall's foot at the boards' height | a climb starts where a man can stand | — |
| **VT-19** | the **slot rescue (VT-14) stays** as the safety net (joints, a bend) | belt and braces | — |

| scenario / rail | rows |
|---|---|
| rail (backend) | across 600 random board pieces of `front-line`: no open slot wider than 0.05 m between a board's edge and the V's ground at the boards' top (unreal-ig's measurement, inverted) · the navmesh has no walkable point where earth lies over the board · every walkable point is ≥ 0.3 m from the V's ground at the boards' height (no AI centre inside the wall) |
| `front-line-terrain` *(existing)* | row ③ (the runner, 600 m along trench 2) and the trench rows unchanged |
| `front-player-slot` | stays (VT-14 / VT-19) |
| Unreal | the boards read as a floor wall to wall (unreal-ig draws whatever `PartsOf` lists — nothing changes on its side) |

**Task:** **CE-13065** (backend) — VT-16…VT-18; with the visuals.

#### 10a. ⏸ CE-13065 STOPPED `2026-12-21` (backend) — the wider slab covers the SIDE DUGOUT's steps; a decision is needed

📐 **Built and measured** (then reverted — nothing of it is on `backend`): the slab derived per VT-16 (1.97 m), `OpenHalfWidth` = 0.625 for the climb
links' board end (VT-18) and the slot rescue, on V trenches at five headings + a zig-zag, flat and rolling ground (the CE13056 rail's world):

| check | result |
|---|---|
| ① no open slot — wherever the V's ground is below the boards' top, a board covers it | ✅ 0 slots |
| ② no walkable navmesh where earth lies over the board | ✅ 0 vertices |
| ③ every board-level walkable vertex ≥ 0.25 m from the wall's foot | ⚠ 11 of 221 closer — all at a trench's END or a zig-zag's CORNER (the 0.3 m erosion is one 0.3 m voxel: ± half a cell) |
| ⛔ **the side dugout** (§11 / `UndergroundFeatures.SideDugout`, CE-3602 / CE-3705) | 🔴 **13 route rails red**: its first two steps are cut into the V's wall from 0.5 to 1.0 m out (floors 0.35 / 0.70 under the boards); the slab now reaches 0.98 m and lies OVER them — no route from the boards into the room |

⇒ **§10 never met the side dugout.** ⭐ **Lean (for the user / terrain lane): the dugout's entry starts at the OPEN floor's edge (0.625) on a landing at
the boards' level** — the slab already is that landing — and its steps go down beyond the slab's edge (0.98), inside the buried volume that already
makes the earth air there; ⛔ not a slab notched per dugout (the board generator cannot see the dugout: a second feature would have to cut the first).
⚠ It changes a built terrain-lane feature (its steps' positions), so it is not done silently. Until then **VT-14 (§9a) keeps men out of the slot.**

## 11. The side dugout — a chamber beside the trench, entered from its side *(user `2026-12-19`; CE-3590, as built)*

> ⛔ **SHAPE SUPERSEDED `2026-12-19`** (user: *"Tunnels do not modify the ground above them. They are invisible from top, which is exactly what we want here."*): the carve + thin roof below is the v1 as built; the side dugout is being rebuilt as a buried one-room building + an infantry tunnel to the trench face, the ground untouched — [DESIGN_Buried_Buildings_And_Moving_Rooms §6](../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md) (CE-3591). Quote the section below as history only.

🔒 User, `2026-12-19`: *"I need something that is sitting fully underground, leveled with the terrain surface, leveled with the side of the trench, just a big dugout."* ·
*"It doesn't need a heavy roof. It can have a thin roof. It is just a dugout which is next to the trench and side entry from trench. It's not fortified. The fortified one is the
bunker you made before, and we can keep it. I just want something that is doable in the trenches and doesn't look out of it. Leveled."*

```mermaid
graph LR
  T["trench boards (natural − 1.5)"] -->|"the same boards, in from the side"| F["chamber board floor 4 × 3 m (natural − 1.5)"]
  G["ground dug to the board level, 1 m past the floor (sides, far end)"] --- F
  R["thin roof: branches, 5 cm, ON the natural ground, over the whole hole past the V's edge"] -.->|"a screen: hides, no solid"| F
  E["the entry over the V's side: open sky"] --- T
```
*What it shows: three FEATURE parts and nothing above the natural ground — the floor is the trench's own boards continued sideways (no step, no ramp), the roof lies flush on the
ground, and a man walks in upright because the 5 cm screen is no solid (`TerrainWorld.IsScreen`).*

| # | as built | why |
|---|---|---|
| SD-1 | a Ground template `side-dugout` (`DitchPresets.SideDugout`): placed ON a trench's line, its heading (compass, 0 = north) the side the chamber goes; the editor's Earthworks picker lists "Side dugout" | the earthworks' convention (the dugout, the foxhole) |
| SD-2 | the chamber: from the boards' edge (0.4 m, overlapping them 0.1 m) 3 m out, 4 m along the trench (`SideDugoutDepth`, `SideDugoutLength`) — a `boards` slab at the trench's board level | the trench's own floor continued: the walker steps in level, the navmesh routes in (rail) |
| SD-3 | the ground dug to the board level (a `level` part) **1 m past the floor** at its sides and far end (`SideDugoutDigMargin`) | 📐 the height grid is 1 m: a polygon exactly the floor's kept its edge posts at the natural ground — earth ramped up inside the chamber (0.52 at 1.2 m in, ~1 m by its far wall) |
| SD-4 | the roof: the dugout's thin roof (`branches`, 5 cm, label `foxhole-roof/<key>`) on the LOWEST natural ground under it, over the whole dug hole from the V's edge out; the entry over the V's side left open | VT-6's roof — hides, stops nothing; flush, so nothing stands out of the ground |
| — | not a building: no room for `ClearRoom`; no fighting positions of its own | the fortified, clearable one is the BUNKER (DESIGN_Trench_Fighting §14.4) |

Rails (`TerrainWorldMergeTests`): `CE3590_ASideDugout_IsAChamberBesideTheTrench_AtItsBoardLevel_UnderAThinRoofFlushOnTheGround` · `CE3590_TheNavmeshRoutesFromTheTrenchsBoardsIntoTheSideDugout`.
Scenario `front-side-dugout` (a runner ordered from the trench into the chamber; never above the ground).

## 12. The forms — AS BUILT *(ui `2026-12-22`; CE-13036…39 · CE-13020 · CE-13021 · CE-13022 · CE-3715 · CE-3716; R-4393: the smallest additions to the existing forms)*

| item | built | rail (red-proved where marked) |
|---|---|---|
| CE-13036…39 the presets are V shapes | the picks' texts say what they are now (ditch: 4 m at the line, 4 m deep, a 1 m board floor 1.5 m down; foxhole: 1.5 m long, no obstacle); the Details Preset row reads the backend's `DitchPresets` numbers (no copy); a dugout's Width read-out is the foxhole's. ⚠ The Effect rows' cover wording ("4 points all round") is the pre-V text — the numbers are backend's `GroundEffect` | `TerrainAuthoringPickerTests` (the Earthworks list) |
| CE-13020 the dugout in the Ground Details | `Presets` gains *Dugout* — a click like the foxhole (`IsPointKind`); one Effect row: *thin roof — hides, stops nothing*. ⛔ the shelter / ramp / overhead-cover rows the DG-6 note asked for are NOT built (VT-6 removed them) | `GroundFeatureDetailsViewTests.CE3715_…` (frame) |
| CE-3715 the underground kinds | `GroundFeatureDetailsView.ShapeOf` — ONE table: ground patches ⇒ Modes, ditch / anti-tank / foxhole / dugout ⇒ Presets, side dugout · tunnels · underground posts · buried room ⇒ the READ-ONLY form (kind, heading, size, *under ≥ 1 m of earth*, the way in — the sizes read off `FeatureExpander`'s constants; a buried room's floor depth is the one editable row). ⛔ never a Mode / Preset button | `CE3715_EveryTemplate_…` (12 cases; **red-proved**: a buried kind mapped back to Modes ⇒ 2 reds) + the frame rail |
| CE-3716 the buried-room pick | an Earthworks tile *Buried room* (point + heading, `Pad` = the floor's depth, default 3.5 m) beside the side dugout. ⚠ **NOT built:** the earth-cover refusal as a red line (it is thrown when the terrain is EXPANDED — a later stage; CE-6568) and step 2 *Buried building* (needs a mockup and a nod) | the picker list rail |
| CE-13021 the Netting row | the draw panel of a `netting` Fence: *Canopy* height (4.5 m default), a *Width* row that WRITES THE TEMPLATE (`netting` / `netting:<w>`), *N bays* in the tail (`ceil(length / 10 m)`, cached: 0 B steady) | `CE13021_TheNettingPanel_…` (**red-proved**: `SetNetWidth` not writing the template) |
| CE-13022 the Fibre-optic share | the Scenario form's *Fibre-optic drones (%)* row (Drones section, a 0–1 slider): attribute `World.FibreOpticShare` (id 502) through the vocabulary, a reader, a JSON path and a binary handler that ADDS `FibreOpticShare` on the World Environment when absent (clamped 0–1); the row reads **100 %** when the component is absent. ⚠ The replication caveat stands (no `dtFibreOpticShare` descriptor: a cluster whose drone brains run off the loader's node — CE-6569) | `CE13022_TheFibreShareHandler_…` (**red-proved**: the add removed ⇒ 3 reds) · `CE13022_TheScenarioForm_…` · the four routing tables' agreement rails |

### 12a. AS BUILT — CE-13063 Space climbs for a man on foot; the HUD says where *(ui `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| VT-12 Space → `ManualDrive.Vertical` for a man on foot | `PossessionStation`: `vertical = IsFlyer ? climbKeys : Person ? max(0, climbKeys) : 0` — the UP half only (Space, Q, the pad's A); C / Z / B stay stance keys for him (their negative half is never sent); ⛔ no key for going down — walking over the lip drops him in (backend, VT-13) | `PossessionStationTests.CE13063_…` (**red-proved**: back to flyer-only ⇒ red) |
| VT-12 "a link within 1 m, its ground end higher, about ahead (± 60°)" — ⭐ ONE rule. ⭐ **`2026-12-22` (CE-6570): the reach is now 1.35 m ALONG the trench (half the link spacing + 0.1), 1 m back, facing the wall** — [Link_Traversal §5g](../motion-models/DESIGN_Link_Traversal.md) | `Fdp.Toolkit.Navigation.ClimbReach.TryFindUp(world, position, facing)` beside `ClimbLinks` (links cached per world): ⭐ **backend's walker (CE-13062) must call THIS** when Space arrives — never a second copy | `FightingPositionTests.CE13063_…` (6 cases — **red-proved**: the facing test removed ⇒ red) |
| VT-15 the HUD says *Space: climb out* — ⭐ **`2026-12-22` (CE-6570): CE-13062 built the climb, so the hint keeps its promise; proof frames shot; the 3-D map draws the climbing man crouched from `StanceStatus` (it drew him upright from the order)**. ⛔ The deviations in this row are history | `PossessionStation.ClimbHint` → a line under the crosshair (with the use prompts) while the possessed man stands in reach of an upward link; ⚠ **DEVIATIONS:** the climb itself (VT-11 `EarthworkClimb`) is backend's and NOT built yet, so the hint promises a climb the walker cannot do until CE-13062 lands; the map drawing the climb from the replicated stance and z needs that traversal too; and the proof frame of `front-player-trench` was not shot (CE-6570) | — (the hint's text and reach: the two rails above) |

