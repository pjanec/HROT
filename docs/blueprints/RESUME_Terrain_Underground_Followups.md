<!--STATUS
state: LIVE
updated: 2026-12-20 (§1a progress, terrain)
current-answer: §1 (start here) and §2 (the four tasks)
stale-below: nothing yet
related-designs:
  - ../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried volumes, tunnels, the side dugout (§6.1), the underground post (§6.2), the ground cut (§4.1)
  - ../designs/underground/PLAN_Buried_And_Moving_Buildings.md — the programme (stages A–D); stage B is DONE, this file is its leftovers
  - ../DESIGN_World_Query_Seam.md — §5c owns order heights (CE-3710 as built, R-3150)
  - ../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench the side dugout hangs off (CE-3706)
  - RESUME_Terrain.md — the terrain lane's own resume (dynamic terrain); this file is a second queue for the same lane
  - batches/STATUS_Backend_Underground_Stage_B.md — the evidence: gates, the live trace, scenario verdicts
-->

# RESUME — terrain lane: the underground stage B leftovers (CE-3706 · CE-3709 · CE-3712 · CE-3713)

🔒 User, `2026-12-20`: *"I would like to move these remaining terrain tasks to the terrain lane. Can you please write a resumption for them?"*
Written by the backend session that built underground stage B (now on `backend`, last commit of that work `932e182e9d` + this file).

## 1. Start here

| | |
|---|---|
| branch | ⭐ `terrain`. **Merge `origin/backend` first** — every file below is there, not on `terrain` yet. Name the merge in your started note |
| ids | the four rows keep their backend ids (CE-37xx — never renumber); anything NEW you file takes **your** block (`CE-5000`–`CE-5999`, rulings `R-5000`…) |
| canon | `RULINGS.md` — ⭐ **R-3150** (zero height is a real height) · R-3131 (underground is an exception in the ground, never a dig) · R-252 (no `Z = 0` meaning "on the ground") |
| order | ⭐ **CE-3713 first** (a ruling is waiting to be built; it touches orders on every lane), then CE-3709 (engine, any stair), CE-3706, CE-3712 |
| proof | ⭐ the rails named per task, red-proved by a compiling mutation; then the scenario set in §3 (all green at hand-over) |

## 1a. Progress (terrain, `2026-12-20`)

| id | state |
|---|---|
| CE-3709 | ✅ `44a706587` — the monotone partition (BakeFormat 2); scenario set §3 9/9 |
| CE-3706 | ✅ `44a706587` — the side dugout's passage 1.2 m; scenario set §3 9/9 |
| CE-3712 | ✅ code `3ca9a91e2` (`AnchorSpec.NearHolds`, `dz`; 24 `[x, y, 0]` rows made 2-D) — 16 scenarios run: 9 pass; the 7 reds, A/B at base `9a525ec874`: 5 red there too (the three `agg-*` splits, `tut-2`, `tut-4`); `tut-4b` → **CE-5067** (the monotone partition, CE-3709: line squads fire at 153 s vs 67 s — a realism look owed); `front-line-terrain` → **CE-5066** (a first-use import ejects the editor node) |
| CE-3713 | ✅ code (user: *"shared default with opt-out"*) — `WorldPoint.HeightNotGiven`; `[x, y]` ⇄ it; `OrderPointHeights.Settle` in every parse (typed, raw, blueprint-emitted), opt-out `[KeepsHeightNotGiven]`; 2-D producers send `[x, y]`, a crosshair HIT keeps its height. Safety net 41 → 0. 📄 [DESIGN_World_Query_Seam §5c](../DESIGN_World_Query_Seam.md). order scenarios at HEAD `8619822f7`: 5/8 pass (`ug-underground-post`, `ug-tunnel-under-river`, `front-trench-move`, `agg-march-mounted`, `agg-mixed-company-attack`); `tut-2` base red, `tut-4b` CE-5067 (unchanged by CE-3713: 153.28 s before and after), `front-line-terrain` CE-5066 |

## 2. The four tasks

### CE-3713 — "height not given" must not be z = 0 (⭐ RULED, build it)

🔒 User, `2026-12-20`: *"Zero altitude cannot be the convention. There are few places on the earth where are even below the sea level. In Israel,
in Azerbaijan, and probably many other like Netherlands. … We might have to introduce something else, like a named constant for some very low
negative number or something like that."* ⇒ **R-3150**.

| where z = 0 means "not given" today | file |
|---|---|
| the 2-D order point ("z = 0: the mover puts it on the surface") | `Hrot/Engine/Hrot.Common/Orders/OrderPoints.cs` — `Of(Vector2)` |
| JSON `[x, y]` ⇒ z 0 | `FDP/Toolkits/Fdp.Toolkits/Replication/Links.cs:340` — `PointLinkJsonConverter.ReadLocal` |
| the reader: `z == 0` ⇒ the 2-D on-surface flag, else the surface nearest z | `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/CgfNodes.cs` — `OrderDestination` (CE-3710) |
| the producers that write 0: the 2-D map, RTS right-click, command wheel, HTTP `x/y`, the CGF commander (18 surveyed; only a typed z, a named point and an entity-derived point carry a real height; the 3-D picks HAVE one and drop it) | the CE-3713 tracker row |

⭐ **Lean:** ONE named constant (e.g. `OrderPoints.HeightNotGiven`, a large negative sentinel, compared EXACTLY — never `<`), written by every
2-D producer and by `[x, y]` JSON, read by `OrderDestination` in place of `z == 0`; the 3-D picks keep their hit height. ⚠ Weigh it against
a flag on the point before building (a sentinel is free on the wire and fits `MoveToParams`' full 32 bytes; a flag cannot be mistaken for a
height). ⚠ Search for every other `== 0` / `z: 0` that means "not given" on the order path (graph + grep), not just these four.
**Rails:** extend `Hrot/Subsystems/Hrot.SimHost.Tests/OrderMoveHeightTests.cs` (×5 today) with an order at z = 0 on a terrain whose ground is
at −20 m (a real height, must stay 3-D) and a 2-D pick there (must land on the surface). Run with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.
**Design:** fold the as-built into `DESIGN_World_Query_Seam.md` §5c (the R-3150 paragraph is the placeholder).

### CE-3709 — a stair ramp across a 24 m navmesh tile seam can lose its link (engine)

📐 The shipped `assets/buildings/house-2f.building.json` (stair local x 8, y 1→6) placed so the seam y = 72 crosses the stair, at 25 offsets
0.25 m apart: no route ground → first floor at ONE (seam 4.0 m up the stair, house origin y 67.0), routes at the other 24. Not localised:
`FDP/Toolkits/Fdp.Toolkits.Navigation.Recast/RecastNavmeshBaker.cs` `BakeTile` (per-tile height range / border) or Detour's portal link on a
steep edge. ⚠ The underground post's gap at (640, 60) was NOT this (it was CE-3714, fixed) — only the house measurement stands.
⭐ **Lean:** a rail in the navigation suite — a ramp crossing a seam at 0.05 m offsets — red first, then fix in the baker (e.g. a border wide
enough that seam polygons agree in height). Impact: any stair on a seam at the wrong alignment is silently unclimbable.

### CE-3706 — a side dugout on a grid-DIAGONAL trench has no route into its room

📐 Flat 2 m ground, trench through (12, −63.7): headings 10° / 33° / 45° no route; 0° / 90° / 180° / 270° route. The V carved on the 1 m height
grid is WIDER on a diagonal (merged ground meets natural ground at u ≈ 1.5–2.0 m, not `GroundShapes.VHalfWidth` = 1.0,
`FDP/Toolkits/Fdp.Toolkits/Terrain/GroundPatches.cs:788`), and `SideDugout` (`FDP/Toolkits/Fdp.Toolkits/Terrain/UndergroundFeatures.cs`) lays
its notch, treads and doorway for the axis-aligned width — it cannot see the V (a ground shape applied after it runs). Not yet localised which
step shuts. ⭐ **Lean:** lay the boxes from the V as it WILL be carved (the same grid rule `GroundShapes` uses), or carve the V's top edge
straight across the notch. **Repro:** `FDP/Toolkits/Fdp.Toolkits.Tests/Terrain/TerrainWorldMergeTests.cs` `CE3705_*` — add heading 33 (the rail
keeps grid-aligned headings only today). Design: §6.1 of the buried-buildings design (the heights table and the CE-3704 headroom rule).

### CE-3712 — the scenario cue `near` is 2-D

📐 `Hrot/Subsystems/Hrot.Editor/Director/ScenarioVerification.cs` `case "near":` (~:1167; the distance is `Vector2.Distance`) though rows write a
3-D `point`: `ug-underground-post` F1 once "passed" with the man on the ground over the room. Guarded meanwhile by a `field` row on
`SimTransform.Position.2` (post F1b, `front-side-dugout` R2, `ug-tunnel-under-river` R1). ⭐ **Lean:** `near` honours a third coordinate when the
row gives one (a vertical tolerance, e.g. `"dz"`, default 1.5 m); 2-point rows unchanged. ⚠ Shared grammar: say it in
`docs/DESIGN_Scenario_Regression.md` §3 and re-run the whole regression set once (rows that wrote a careless z would change verdict).

## 3. The scenario set (all green at hand-over — `artifacts/scenario-regression/stageB-10` / `-11`)

```bash
scripts/scenario-regression.sh ug-underground-post,front-side-dugout,ug-tunnel-under-river,front-bunker,front-trench-move,ug-earth-rules,ug-dugout-hidden,ug-dugout-doorway-fire,ug-fpv-into-dugout
```

Background it (~25 min). ⛔ No row may be loosened (R-3130: realism rows are strict).

## 4. Not yours (for orientation)

- **ui:** CE-3715 (the Ground feature Details view knows only ditch presets; the dugout and buried kinds show level / raise / lower) · CE-3716 (a
  pick for a buried building at a chosen depth) · CE-13063 (Space climbs out of a trench).
- **unreal-ig:** gateway DD-044 (rendering buried rooms), awaiting the user.
