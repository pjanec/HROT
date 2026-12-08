# NOTE — unreal-ig ➜ HROT: a turned `/scenario/paste` leaves a terrain feature's heading (and a line feature's points) unturned

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 the defect, measured · §2 line features, observed only · §3 what is not known
related-designs:
  - docs/UX/DESIGN_Entity_Copy_Paste.md — owns the paste ("move every position … turned by a heading"); its known-limits table names no terrain feature
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Paste_HoldUnit_And_First_Verify.md — §1 there: another field the paste does not carry (a route's HoldUnit)
-->

From the unreal-ig lane, `2026-12-08`, while porting demo scenarios to Štěchovice. ⛔ Not fixed or investigated in HROT code by this lane (user:
*"If they are really HROT errors, we will fix it in HROT."*). HROT-live Release at `d220eb8872`, `--mode editor`, `HROT_HIDDEN_WINDOW=1`.

## 1. A point feature's `TerrainFeature.HeadingDeg` is not turned

`POST /scenario/paste {"scenario":"fl-timber-house","anchor":{"position":[296,316,0],"heading":0},"at":{"position":[1790,670,270.8],"heading":315}}`:
every entity's `SimTransform` moves and turns (the Timber House's rotation becomes `[0,0,-0.383,-0.924]`), but its
`TerrainFeature.HeadingDeg` stays **0** — so the house the overlay builds keeps the source's facing (`FeatureExpander.Place`,
`FeatureExpander.cs:182`, turns the footprint by `HeadingDeg` only) while the men and flamers around it turned 45°.
`Relocation` (`EntityRefRemap.cs:689`) turns rotations and typed `Bearing`s; `HeadingDeg` is a plain `float`.

| the 45° port, each a fresh-editor first verify | verdict (`fl-timber-house`'s own 6 rows) |
|---|---|
| as pasted (HeadingDeg 0) | ⛔ 5/6 — the jet itself reaches the man in the house (11.5 s) |
| HeadingDeg set to 315 (the paste's compass turn) | ⛔ 3/6 |
| ⭐ HeadingDeg set to **45** (the same turn, anticlockwise as `Place` counts it) | ✅ 6/6, the original's timings (burns 3 s, dies 12 s) |
| the same source pasted at heading 0 (no turn) | ✅ 6/6 |
| the original on basic-desert | ✅ 6/6 |

⚠ So the fix is not just "add the turn": `HeadingDeg` counts anticlockwise (`TerrainBirth.HeadingOf`: yaw − 90°) where the paste's heading is
compass (clockwise) — the copy needs `HeadingDeg − turnDeg`. **Reproduce:** the paste above, save, read the house's `TerrainFeature`.
The committed port `scenarios/showcases/stechovice/timber-house` carries 45 by hand and says so.

## 2. Line features: `EditablePolyline.Points` unchanged — observed, effect NOT measured

The platoon-attack port (`scenarios/showcases/stechovice/platoon-attack`, pasted with a 180° turn, 2026-12-07) has every wall, sandbag line and
the ditch with its local points exactly as in the source (`Field wall 1`: `(0,0)→(14,0)`), and every car / sandbag point feature with the
source's `HeadingDeg`. Whether the overlay turns polyline points by the entity's rotation was not checked — that port cannot load on
Štěchovice at all (`NOTE_UnrealIg_To_Hrot_Overlay_Load_Ejects_Node_On_Stechovice.md`), so its walls are unverified either way.

## 3. What is not known

- whether the macro expander (`SliceExpander`, the same relocation) places turned houses wrongly too — likely, not run;
- whether polyline points are meant as entity-local (turned at expansion) or must be turned by the paste.
