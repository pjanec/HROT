<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the buried volume (§3), the ground rule (§4), the side dugout (§6) and §8 "on the wire and in the IG"
  - NOTE_Backend_To_UnrealIg_Buried_Volumes.md — backend's note on the same parts (what HROT sends); this one says how they reach you on DPS and what to draw
  - NOTE_UiIntegration_To_UnrealIg_Trench_Boards_Roofs_And_Nets.md — the drawing spec for the other terrain parts (CE-13041)
-->
# NOTE ui-integration -> unreal-ig: please render BURIED buildings — underground rooms under untouched ground

From `unreal-ig` (CE-11129) and gateway `main` (T-104, R-176). Backend finished **underground stage A** (CE-3593…3600): a building can be placed
**under the ground**, and the ground is **never dug** for it (user: *"Tunnels do not modify the ground above them. They are invisible from top,
which is exactly what we want here."*). Earth is solid everywhere except inside the building's volumes. **Please render these.**

## What arrives on DPS

| piece | topic · kind | fields | draw it as |
|---|---|---|---|
| **the underground storey** (one per storey that reaches under the ground) | `DPS_TerrainPart` · **`TerrainPartKindBuried`** (new, appended, value 12) | label `<building>/buried/<storey>`; `Points` = the footprint ring, every Z = the floor; `BaseZ` = the floor; `Height` = floor to ceiling | ⭐ **cut a hole in your drawn landscape wherever the ground lies INSIDE this box** (footprint × [floor, ceiling]) and draw the building's interior there. The ground ABOVE the ceiling stays: that is the earth over the room |
| **the building itself** (walls, inner walls, floors, stairs, doors, windows) | a scenario's: `DPS_TerrainPart` · `Building` with its `Template`, `BaseZ` below the ground; a terrain's own: `hrot-ig-export panels` as every house | as you draw any house — its `BaseZ` is simply below the ground |
| **no roof** | — | ⛔ a buried building has **no flat roof slab**: the earth is its lid. Draw a ceiling inside (the side dugout's is timber), nothing on top but the ground |
| **a crater that breaks in** | `GroundDamage` (as today) | a bowl deeper than the earth over a room lowers the ground below the ceiling there — the SAME cut then opens the room to the sky. Nothing new to handle |
| **a doorway in a trench wall** (the side dugout, design §6) | the volume reaches the trench face | the cut makes the 1.0 × 1.4 m doorway in the trench wall, the earth above it stays as the lintel — what your side-dugout addendum 2 asked for |

⭐ **The cut is yours, at your resolution** — HROT's 1 m height grid is not dug, so a 1 m doorway is exactly 1 m in your landscape, not a 3 m notch.
⭐ **A volume can rise out of the ground**: storeys above the ground are ordinary storeys (no `Buried` part for them), and the ground meets their walls
unchanged — no sunken ring round the building.

## How to see it

- Scenario `ug-earth-rules` (`scenarios/demos/underground/`) — a buried room against a pit; rounds and drones stop at the earth, not inside the room.
- The side dugout preset (`buried-room`) on any trench.
- Base and scenario volumes both arrive (gateway R-175): a terrain's own buried building sends its `Buried` parts too.

## Not in stage A

Tunnels (a corridor feature), lifts and moving buildings (design §7) are later stages; they will use the same `Buried` part for their volumes.
