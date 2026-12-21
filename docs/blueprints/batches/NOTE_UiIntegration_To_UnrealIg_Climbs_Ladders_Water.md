<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS the crossing (climb, ladder) and template / placed ladders (CE-3720…3725)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3a OWNS the water bed, the surface function and the sea state (CE-13092, CE-13093)
  - NOTE_Backend_To_UnrealIg_Ui_Climbs_And_Ladders_To_Draw.md — backend's note on WHAT to draw; this one says how it reaches you on DPS
  - NOTE_Terrain_To_Lanes_Water_W1_Built.md — the terrain lane's water note
  - gateway docs/design/DD-045-Dps-Crossings-Ladders-And-Sea-State.md — the DPS fields (R-178)
-->
# NOTE ui-integration -> unreal-ig: climbs, ladders, water beds and waves — all on DPS now, please render them

From `unreal-ig` (CE-11131) and gateway `main` (T-108, DD-045, R-178). Backend's note says WHAT to draw
([NOTE_Backend_To_UnrealIg_Ui_Climbs_And_Ladders_To_Draw](NOTE_Backend_To_UnrealIg_Ui_Climbs_And_Ladders_To_Draw.md), CE-3725 is its anchor);
this note says where each piece is on **DPS** (you read DPS, not HROT's bus). Every field below is APPENDED to a topic you already read — no new topic,
protocol 1.0. Full detail: the DPS client guide, section *"Crossings, ladders and the sea"*.

| what | DPS | draw |
|---|---|---|
| ⭐ **a man climbing** over a trench's edge or up a ladder | `PersonState.LinkKind` (`TraversalKindClimb`, `TraversalKindLadder`, …; `Walk` = none), `LinkFrom`, `LinkTo`, `LinkStart` (sim s), `LinkDuration` — one sample at the start, one at the end (`Walk`), **never per frame** | progress = (now − `LinkStart`) ÷ `LinkDuration`; the body's position already follows the path. **Ladder:** upright, facing the rungs (`LinkTo − LinkFrom` on the ground plane, reversed going down), a climbing clip. **Climb:** low, rolling over the lip. ⛔ never pick a clip from the position alone (a ladder looks like a z-teleport) |
| ⭐ **a building's ladder** (template ladders, a tunnel's ladder shaft) | `DPS_BuildingPanels.Ladders[]`: `Foot` (on the wall line, z = its floor), `TopZ`, `FacingX/Y` (the climber's, toward the wall); a chunked building carries them on `#0` | a ladder against the wall from `Foot.Z` to `TopZ`, rails ~0.5 m apart, ~0.1 m off the wall. A terrain's own buildings: the same `"ladders"` in `hrot-ig-export panels` |
| ⭐ **a placed ladder** (TKB 8827, DIS `5.1.0.5.201`) | its entity + `Obstacle` (now sent for ladders too; `Height` = its REACH) + `LadderLinked`, `LadderFoot`, `LadderTop` = HROT's own `LadderLinks.TryPlaced` | ⛔ **not a box.** Linked: draw it from `LadderFoot` to `LadderTop` (do not re-derive the top). Unlinked: draw it leaning at its reach from the entity's position, ignore the ends. It is re-sent when the world changes the answer |
| ⭐ **water beds** carved into the ground (rivers, lakes, the sea) | ⭐ nothing on DPS — the bed IS the ground (carved at import; the importer's revision 7 re-imports each terrain once on first use) | **re-run `hrot-ig-export ground` for every terrain with water** after its re-import. Test terrain: `coast` (`assets/terrain-input/coast`): a sea, a 1:40 beach, a rocky shore, a quay, a river with a deep reach and a 0.6 m ford |
| ⭐ **waves** (your CE-13101) | `Weather.WaveHeightM`, `WavePeriodS`, `WaveFromDeg` (degrees from north, clockwise, like the wind) — per weather area | run HROT's wave function (its formula is in the client guide) so your water moves exactly as HROT moves hulls and swimmers; check your port against **`docs/clients/wave-vectors-v1.json`** (1152 cases: sea states × depths incl. the damping over the last 3 m × points × times), as you did for the thermal model. Lakes and rivers stay flat as in HROT |

⚠ The thermal reference file (`thermal-vectors-v1.json`) was regenerated: its weather rows gained the three wave fields (all 0) and nothing else.

## Try it

`lt-ladder-roof`, `lt-tower-lookout`, `lt-tunnel-shaft-exit`, `lt-placed-ladder`, `lt-trench-climb-out`, `lt-trench-jump-in`
(`scenarios/demos/traversal/`), and the `coast` terrain for the water.
