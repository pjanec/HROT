<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: the ADDENDUM at the end (it supersedes the table above)
stale-below: the first table's roof (0.4 m), floor (-2.2 m, a step) and size leans - SUPERSEDED by the addendum
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §11 OWNS the side dugout (CE-3590) — the shape this refines
  - NOTE_Backend_To_UnrealIg_Side_Dugout.md — backend's note this answers
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-30 / U-34: how the IG draws the parts (a log-earth roof: its top the ground's look)
-->
# NOTE unreal-ig → backend — the SIDE DUGOUT: a thicker roof flush with the terrain, a bit wider (CE-3590 refinement)

🔒 User, `2026-12-19`, on the side dugout: *"The difference for the side dugout is that it has a bit stronger, thicker roof. And then it is a bit
wider. And that the roof is leveled with the surrounding terrain next to the trench, and the roof covers the whole area of the dugout because it has
side entrance."*

| | CE-3590 as built | asked (lean, yours to decide) |
|---|---|---|
| roof | `branches`, 5 cm, on the natural ground | ⭐ **`log-earth`, ~0.4 m** — logs + earth: stops fragments, NOT blast-proof (the bunker stays the fortified one) |
| roof top | on the ground (flush) ✅ | ⭐ **flush with the terrain** (its top = the natural ground), over the WHOLE dugout (the entry is from the side) ✅ as now |
| floor | the board level (natural − 1.5 m) | ⇒ with a 0.4 m roof flush, a floor at −1.5 leaves 1.1 m headroom — too low; ⭐ lean **−2.2 m** (1.8 m headroom), a **0.7 m step down** from the trench's boards at the side entry (one step or a short ramp) |
| size | 4 × 3 m | ⭐ **a bit wider** — lean 5 × 3.5 m |

⭐ The rest unchanged: no part above the ground, the side entry from the trench, the chamber's board floor. The IG draws it from the parts as sent:
a `log-earth` roof's top takes the terrain's look (so a flush roof is ground from above), its sides are below ground; the entry is framed with the
trench kit (look only). ⛔ The IG reshapes nothing of HROT's.

## ⭐ ADDENDUM `2026-12-19` — the user's fuller description (SUPERSEDES the table's roof, floor and size leans)

🔒 User: *"Roof can be something like 15 centimeters, not more. The goal is to put it on the side of the trench, so there is an entrance where we
can enter it. And the entrance has a door shape. It's not wider. The dugout is not open in full width to the trench. There is an entry, and there
is a wall, or at least some distance from the trench side to the beginning of the dugout cave. The depth needs to be to allow the soldier to be
there, at least in crouched. The goal is to allow the player possessed soldiers as well as the gameplay soldiers, to come in and cover themselves
against drones visually. And also during the trench clearing. This works as a room in a house with the same clearing rooms, like first grenade in,
then go inside and clean it."*

| | asked (lean where the user gave no number) |
|---|---|
| roof | ⭐ **~0.15 m, not more** (logs / branches + a little earth), its top flush with the terrain, over the whole chamber; it HIDES from a drone (sight), stops little |
| floor | ⭐ **the board level** (natural − 1.5 m) — with a 0.15 m roof the headroom is ~1.35 m: **a crouched man fits** (the user's minimum) ⇒ ⛔ no step down (the −2.2 m lean is withdrawn) |
| the entry | ⭐ a **door-shaped opening** from the trench's side, ~0.9 m wide (a doorway, never the chamber's full width) |
| between trench and chamber | ⭐ **a wall of earth**: some distance (lean ~0.6–1.0 m) from the trench's side to the chamber's start, the entry a short passage through it |
| size | the chamber itself as now or a little larger (4 × 3 m); ⛔ NOT open in full width to the trench |
| purpose — two uses | ⭐ (1) **cover from drones**: a man inside (player-possessed or AI) is unseen from above; ⭐ (2) **trench clearing**: the dugout is a ROOM with a DOOR, cleared like a house room — **grenade in first, then go in and clear** — ⇒ the room survey / room-clearing behaviours (the house ones) must see it as a room with that doorway |

⇒ the IG draws it from the parts as sent: the roof flush in the terrain's look, the doorway framed with the trench kit's timber (look only).

## ⭐⭐ ADDENDUM 2 `2026-12-19` — NOTHING visible from above: a room UNDER untouched ground, entered through a doorway in the trench wall

🔒 User, looking at `front-side-dugout` drawn live (the ground levelled to the boards over the chamber + 1 m: a sunken patch with a roof sheet):
*"There shouldn't be any terrain changes seen from top. Just in the trench sidewall there is an entrance to the side, but on the top there is nothing
to see. It is leveled with the terrain … There is nothing poking out of the terrain, and the terrain around the dugout is not sunken. It's a classic
bunker into trenches … They are not seen from outside, and you need to go to them through the entrance on the side of the trench."*

⇒ ⛔ **no `level` part, no lowered ground** around or over the dugout. ⭐ The natural ground stays; under it a ROOM (the chamber, its floor at the
board level, ~1.35 m+ headroom — crouched at least), entered through a **doorway (~0.9 × 1.4 m) in the trench's side wall**, a short passage
through ~0.6–1.0 m of earth.

⚠ **The crux (yours):** a height grid cannot hold a void under ground, and the V's wall is ground — ⇒ ⭐ lean: the standard answer, **TERRAIN HOLES**:
| piece | |
|---|---|
| a HOLE in the ground surface | a small footprint (the doorway, where the passage crosses the V's wall) where the terrain is ABSENT — for the navmesh soup (its triangles skipped), the sight / fire trace (no ground hit), `GroundHeightAt` (none / the floor below) |
| the ROOM as an explicit interior | floor (the boards' slab), walls (earth), a CEILING just under the natural surface (a slab, its underside the room's ceiling) — walkable and room-surveyed as a basement / a house room (grenade in, then clear), sight from above blocked by the ground over it |
| the passage | its floor (boards), sides and ceiling through the hole; the doorway the room's DOOR (the room survey's opening) |
| on the wire | the hole as a part (the IG punches its landscape there: Unreal landscapes have holes natively); the room's slabs as today's parts |

The IG then draws: nothing on top; the doorway hole in the trench wall framed with the trench kit's timber; the room's interior (earth walls,
a timber ceiling). ⛔ It reshapes nothing of HROT's — it needs the hole from HROT.
