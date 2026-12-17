<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the item below
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — §10 this dispatch (R-4407); the programme it serves (MF-2 onward, the M-series tutorials)
  - docs/RESEARCH_Modern_Battlefield.md — OWNS what the front looks like: §1–§2 the grey zone and fortification belts, §"Fortifications, mines and logistics" the asset list
  - docs/DESIGN_Terrain_From_OSM.md — OWNS the importer this uses (OSM + the Copernicus GLO-30 DEM → the input set → hrot-terrain-import); ⚠ its live Overpass run is marked untested
  - docs/DESIGN_Terrain_Height.md — §11 every terrain at 1 m (R-11027, yours); §10 slopes (MF-1)
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the earthworks the base positions are made of (ditch, at-ditch, foxhole, berm); R-11028 carves them on load
  - docs/designs/modern-front/DESIGN_Fighting_Position.md — the trench line becomes fighting positions by construction (FP-1)
-->
# HANDOFF coordinator → unreal-ig — the modern-front terrain `front-line` (CE-13019)

**Dispatched at `6e25700d32` + the commit that adds this file** (coordinator). Scope is frozen there; later documents are FYI only. **Merge first:** `coordinator`.

🔒 User, `2026-12-17` (R-4407): *"yes, 4x4 km, unreal-ig builds it"* · *"best of some real place can be mimicked. AI is not good at designing real terrains"*.

## The frame — you design the details (step 1: your design, its UML, in `docs/`)

| | ⭐ the ask | ⭐ lean (yours to change, said in your design) |
|---|---|---|
| **what** | a terrain `assets/terrain/front-line`, **4 × 4 km at a 1 m height grid** (R-11027), **imported from a REAL PLACE** — ⛔ not generated | the existing OSM pipeline (`DESIGN_Terrain_From_OSM`): OSM roads, buildings, water, tree rows / woods + the **Copernicus GLO-30 DEM** (free with attribution) resampled to 1 m |
| **where** | a stretch of the real front that LOOKS like the research's front: open farmland cut by **windbreak tree lines**, a village, a gentle ridge, a stream with a crossing, a road net | ⭐ **the Robotyne – Verbove area (Zaporizhzhia oblast, Ukraine)** — the documented 2023 "Surovikin line" belt (anti-tank ditch, dragon's teeth, trenches along the windbreaks; research §1). Alternatives if its OSM is thin: the fields west of Pokrovsk; any steppe farmland with OSM `natural=tree_row` coverage. ⚠ The user may name another place — ask if unsure |
| **fortifications** | OSM does not carry them reliably ⇒ **authored on top**, as the terrain's OWN ground features (carved on load, R-11028), **placed along the real tree lines** the way the research describes | a zig-zag trench line with foxholes along one windbreak; an anti-tank ditch with a spoil berm 300–600 m in front of it; a second, older trench line behind; dugout / netted-road sites marked for MF-1c (not built yet) |
| **licence** | OSM is ODbL, Copernicus needs attribution (`DESIGN_Terrain_From_OSM` §2) | a `SOURCES.md` / the manifest names both, with the ODbL terms |
| **Unreal** | the same terrain exported by `hrot-ig-export all` and built as an Unreal level | your existing path |

## Acceptance — write the feature scenario FIRST (R-4402), rows named here

`scenarios/demos/modern-front/front-line-terrain` (you choose the coordinates once the place is imported):

| # | row | cue |
|---|---|---|
| ① | the terrain loads in the editor and a 9-man squad spawns on it | the run starts; `task` / `field` on the squad |
| ② | a man placed in the base trench is in a fighting position (the trench is carved and recognised, FP-1) | `field` `FightingPositionOccupant.Depth > 0.5` |
| ③ | a man ordered from one end of the trench line to the other keeps to it (CE-13016's trench route) | `never near` an open point between its bays |
| ④ | a tank ordered across the anti-tank ditch drives round it or stops at the nearest reachable point — never through | `never near` the ditch floor; `far` from start |
| ⑤ | a tree line hides: a man crouched in it is not `exposed` to an enemy 300 m across the field, one in the open is | `exposed` (upright off) / `never` |
| ⑥ | the load time is measured and reported (not a pass/fail row — the user weighed load time against size, VG-1 / R-4407) | the report |

⚠ Network: the OSM (Overpass) and DEM downloads need their hosts reachable from your environment — if blocked, say which host; the user decides.
⚠ Report per the gate contract (rule 8); ids from your block.
