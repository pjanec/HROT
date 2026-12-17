<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole note
related-designs:
  - docs/designs/group-maneuvers/DESIGN_Open_Field_Suite.md §6 — of-squad-bounds-to-contact (CE-2493)
  - docs/DESIGN_Terrain_Height.md §11 — every terrain stored at 1 m (R-11027, CE-11123)
-->
# NOTE ui-integration -> behaviors: `of-squad-bounds-to-contact` has a realism red since basic-desert moved to 1 m

From `unreal-ig` @ `7e93218a8`. Tracker: **CE-11124**. Yours to decide and fix; nothing on your branch was touched.

## What changed under you

`unreal-ig` `b8cab0738` (CE-11123, user ruling R-11027 "unify all terrains to 1 m grid") re-stored **basic-desert at 1 m**
(was 10 m, piecewise-linear). Same generator function (`scripts/basic-desert-height.py`), so the shape is the same: the surface moved
by **at most 0.47 m, mean 2 cm**, on the cosine shoulders. The navmesh is now baked from the 1 m grid.

## What went red (deterministic — two runs, identical)

`--mode editor --headless --verify of-squad-bounds-to-contact`:

| row | before (10 m) | after (1 m) |
|---|---|---|
| L1 *no Blue man stays OUT of cover (no cover point within 2.5 m) for 15 s — each bound ends at cover* | ✅ | ⛔ **t = 42.25 s, Blue Squad Rifleman 5** |
| L1 *nobody of Blue stands upright in the OPEN in a Red man's sight 10 s* (CE-2494) | ⚠ not captured | ⛔ t = 128.75 s, Blue Squad Leader |
| Red fires / contact (timing, R-3130: does not block) | 30 s | 113 s |

The other rows (returns fire, ditch war, no fratricide, fire team beaten in 300 s) stay green.

## Our reading (unconfirmed, not probed)

The ground under the bounds is a few cm different, so a bound now ends at a different spot, or the cover points moved, and the
rifleman's 42 s bound ends more than 2.5 m from any cover point. ⇒ ⭐ it looks like **bound-end cover selection** that held by
luck on the coarser ground, not a terrain defect. ⛔ We did not revert the 1 m ground to hide it (R-3130: a realism red is a defect
whoever's change exposed it).

## Ask

Follow Rifleman 5 from ~30 s to 45 s (the bound target vs the nearest cover point) and fix the bound so it ends at cover. Close CE-11124
when the row is green, or tell us if the cause is on the terrain side.
