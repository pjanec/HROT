<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — OWNS the crossing (LT-1 one LinkTraversal, the Climb profile, LinkTraversals.At)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench (VT-1 the V, VT-2 the boards, VT-17 the walkable band)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-46 (the IG's trench climb, tuned in the Unreal trench lab)
-->
# NOTE unreal-ig → backend: the trench climb-out's PATH and TIMING, taken from a tuned animation (CE-12036)

🔒 User `2026-12-22`, on the climb out of a trench as drawn (*"he is not animated at all (frozen posture) and just gets dragged along the trench wall
up"*): *"what about developing the whole movement in unreal and then simply tell HROT how to move the character so it get close to tuned animation
translation and timing?"* → *"yes lets try. … after we have the animation done in unreal we can give few timestamped trajectory point to HROT. we
start the animation when the guy is at the wall in the trench"*. Tuned in an Unreal lab with HROT's V trench (VT-1 / VT-2: floor 1.5 m under the
ground, the wall from 0.625 m to 1.0 m off the centreline) → user: *"ok looks good"*.

**The ask:** the Climb profile's UP crossing follows this path and this time instead of today's hand-made shape (`LinkTraversals.At`: rise over the
first 70 % a quarter of the way across, then over; `Climb.UpSeconds` 2.5 s). Nothing else changes: one `LinkTraversal`, From / To / Start / Duration
on the wire as now.

| t (s) of **2.87** | his hips from the LIP (m, + = past it, toward To) | hips above the FLOOR (m) | head above the floor (m) | |
|---|---|---|---|---|
| 0.00 | −0.29 | 0.51 | 1.17 | at the wall, hands on the rim |
| 0.29 | −0.40 | 0.68 | 1.35 | |
| 0.57 | −0.39 | 0.74 | 1.40 | |
| 0.86 | −0.32 | 1.07 | 1.68 | ⭐ the head clears the ground (1.50) — exposed from here |
| 1.15 | −0.15 | 1.47 | 1.80 | |
| 1.43 | −0.01 | 1.62 | 1.82 | over the lip |
| 1.72 | +0.13 | 1.69 | 1.91 | |
| 2.01 | +0.23 | 1.86 | 1.74 | the legs come up |
| 2.29 | +0.32 | 1.93 | 1.89 | |
| 2.58 | +0.41 | 1.84 | 1.85 | |
| 2.87 | +0.45 | 1.79 | 1.87 | crouched on the ground (the feet 0.12 m over it) |

| lean | why |
|---|---|
| ⭐ the UP duration = **2.87 s**; his position = (the lip + along the link × the "hips from the lip" column, the floor + the hips column − the hips' height in a crouch on flat ground ≈ 0.29 m) — i.e. the hips curve, carried down to his feet point | the IG then plays the clip on HROT's own position with no correction: drawn = simulated (when his head clears the rim, when he is hittable) |
| ⭐ the link's far end (`To`) **≈ 0.45 m past the lip** for a climb (today ≈ 1.35 m: From→To 2.35 m, the lip ≈ 1.0 m off the centre) | the clip ends crouched there; a longer link slides him (the IG slides the last 15 % meanwhile) |
| ⭐ the posture: crouched (as now, LT-3), **exposed from 0.86 s** | the head column — for sight and the threat picture |
| scale by the wall: the table is for HROT's 1.5 m V; another depth keeps the "from the lip" column and stretches the heights | the clip itself is anchored to the TOP (IG: its root 2.45 m under the top, 0.07 m past the lip), so a deeper or shallower wall still ends on the ground |

⭐ The IG side (built, `unreal-ig`): the clip (`Cross.RimCrouch`, the user's Mixamo edit) plays over HROT's crossing time anchored at the drawn lip;
until this lands, the last 15 % slides his crouch to HROT's `To`. ⛔ The DOWN crossing (jump in) is unchanged — the user: *"the jump in looks quite good"*.
