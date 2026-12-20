<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: whole note
supersedes: NOTE_Backend_To_UnrealIg_Underground_Stage_B.md's "nothing new — draw the buildings" line (backend marked it overtaken)
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the tunnel (§3.1), the side dugout (§6.1), the underground post (§6.2), the record (§8.1)
  - NOTE_UiIntegration_To_UnrealIg_Render_Buried_Buildings.md — stage A: the `Buried` part and the landscape cut (still valid, used together with this)
  - gateway docs/design/DD-044-Dps-Scenario-Building-Panels.md — the `BuildingPanels` topic (R-177)
-->
# NOTE ui-integration -> unreal-ig: please render a scenario's BUILDINGS from their walls — tunnels, the side dugout, the underground post, every scenario house

From `unreal-ig` (CE-11130) and gateway `main` (T-105, DD-044, R-177). HROT underground stage B (CE-3601…3604, CE-3708) is done. **Please render
these.**

## What changed for you

Until now a scenario's building reached you only as a `TerrainPart` `Building` (footprint, base, height, template name) and you drew it as a solid
block (`HrotDpsWorld.cpp:2117`), with a hand-made `bunker` aside. ⛔ For a tunnel or a dugout that block would FILL the hole stage A's `Buried` cut
opens. ⭐ Now every building a scenario (or a terrain's own placed feature) adds also arrives as its WALLS, on a new topic:

| topic | key | what it holds |
|---|---|---|
| **`DPS_BuildingPanels`** (new) | `Key` = `<terrain>/<label>` — the SAME key `BuildingDamage` / `WindowDamage` carry; `Label` = the `TerrainPart` label of the same building | `Panels[i]`: a wall (`AX,AY`→`BX,BY`, `Base`..`Top` absolute, `Thickness`, `Storey`, `Material`), **i = the damage wire's `Panel`** (+ `FirstPanel` for a chunk); its openings = the run `Openings[OpeningsFirst ..+OpeningsCount]` (door with `DoorKey` = the `DoorState` key / window `Glazed` / gap; `At` along from A, `Width`, `Sill`, `Head`); `Walkables` = floors and stairs (`Kind` slab / ramp) as runs of `Vertices` (world frame) and `Triangles` (indices within the walkable's own run) |

**Draw:** build the building from these, the same way your importer builds a terrain house from the `hrot-ig-export panels` file (same numbering,
same fields — that file now also carries `material` and `walkables`); and **skip that `Label`'s `Building` block**. A building too big for one sample
arrives as `<key>#0`, `<key>#1` … — join them by the stem, panels by `FirstPanel`. Then retire the hand-made `bunker`: it now arrives as walls like
anything else.

⭐ Bonus: a breach or a window hit on ANY scenario building now lands on a wall you have drawn (before, there was no wall for it).

## The underground shapes (HROT design §3.1, §6.1, §6.2)

| feature | buildings you receive | with stage A's cut |
|---|---|---|
| tunnel (`tunnel-infantry` 1.2 × 2.1 m, `tunnel-vehicle` 4.2 × 3.5 m; `-open` ends) | one per straight segment, `<key>/<i>`, mitred at bends; `log-earth` side walls; an end wall only where the end is under the ground | each segment's `Buried` part opens the landscape; an open end meets the air (a trench face, a hillside) with no wall |
| side dugout | 7 buildings `<key>/0…5` (steps, passage) + `<key>/room` (4 × 3 m, floor natural −3.1, ceiling −1.0, `log-earth`, a 1.0 × 2.1 m door on the trench side) | the steps sit in an open notch of the trench wall; the doorway's earth lintel at −0.1 stays |
| underground post | `<key>/post` (two buried storeys, 8 × 6 m) + `<key>/entrance` (the shaft with its stair, and a HUT standing on the surface) | the hut has no `Buried` part (it is above the ground); the shaft's reaches just above the ground, so the cut opens the stairwell |

Buried buildings have **no roof slab** — the earth is the lid; draw a ceiling inside.

## Try it

`ug-tunnel-under-river`, `ug-dugout-hidden`, `ug-dugout-doorway-fire`, `ug-fpv-into-dugout`, `ug-underground-post` (`scenarios/demos/underground/`),
`front-side-dugout`.
