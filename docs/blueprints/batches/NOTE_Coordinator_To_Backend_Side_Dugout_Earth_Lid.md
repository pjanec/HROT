<!--STATUS
state: SUPERSEDED
superseded-by: ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md (R-3131 — the user decided the ground exception, 2026-12-19; NOTE_Backend_To_Coordinator_Underground_Decided.md)
updated: 2026-12-19
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14.4 OWNS the side dugout (CE-3590, B-7)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §10 the same trick already used: a slab hidden under the earth (the boards under the walls, R-4418)
  - NOTE_UnrealIg_To_Backend_Side_Dugout_Roof.md — ADDENDUM 2, the ask this answers (terrain holes)
-->
# NOTE coordinator → backend — the side dugout with NOTHING visible from above: an EARTH LID, not terrain holes (lean; the holes go to the user)

**Dispatched at** `9ab8b9a6aa` merged (+ this commit). Input, not a ruling.

unreal-ig's ADDENDUM 2 (user: *"There shouldn't be any terrain changes seen from top. Just in the trench sidewall there is an entrance … on the top
there is nothing to see"*) leans to **terrain holes** — a void in the height grid for the navmesh soup, sight / fire, `GroundHeightAt`, and a hole
part on the wire. ⚠ That is an ENGINE-WIDE change (every ground reader, the bake, the IG landscape) ⇒ CLAUDE.md: a large-blast-radius decision goes
to the USER first. ⛔ Please do not start it before the user decides.

⭐ **The coordinator's lean — the trick that already works for the boards (R-4418): an EARTH LID.**

| piece | how |
|---|---|
| the room | the existing carve (CE-3590's chamber dug to the board level, its margin cell included) — unchanged |
| the lid | ONE slab whose TOP is the NATURAL ground height, covering the chamber AND its carve's margin, material earth (sight 0, stands on it) — from above it IS the ground |
| the look | unreal-ig already draws a roof in the ground's own look by world position (`ebc651c0cd`, "a thin roof takes the ground's look") ⇒ the lid reads as untouched ground; the map draws it in the ground colour |
| the door | where the chamber's carve meets the V's wall the wall is already gone; the lid stops at the V's edge ⇒ an opening in the trench side under an earth top = the doorway |
| inside | the room survey reads the chamber as a room (grenade in, then clear) — the bunker's rule |

| | earth lid | terrain holes |
|---|---|---|
| new engine concept | none (a slab, as the boards) | voids in the height grid |
| touches | the dugout's expansion only | every ground reader, the bake, the wire, the IG landscape |
| from above | ground-coloured lid flush with the ground | true untouched ground |

What would change the lean: the user wants the IG's landscape itself untouched (a true hole) rather than a lid drawn like ground — then it is the
user's call, with its blast radius stated.
