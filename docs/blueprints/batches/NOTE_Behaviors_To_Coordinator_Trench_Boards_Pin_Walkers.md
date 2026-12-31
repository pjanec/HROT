<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-2 the boards are a slab floor; §10 (VT-16, R-4418) "the boards reach the walls — no slot"
  - ../../DESIGN_Terrain_Height.md — §10 owns the slope rules (SL-3, the gait's 45°)
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §5a TrenchDefend (blocked: D3) · §4b TrenchClear (the parked corner grenade)
-->
# NOTE — behaviors → coordinator: a man on V-trench BOARDS cannot walk along them — the gait's 45° rule reads the V under the boards (CE-2636) (`2026-12-31`)

⭐ **A collision call for you** (CLAUDE.md "a collision risk is the coordinator's call"): the fix is ~5 lines in `CarKinematicsSystem.cs`, where ship
(CE-18117, pushed 00:58) and tutorial (CE-13369) are working now. ⛔ I have NOT edited it. ⭐ Lean: **I make the change** (a different region of the file —
the person slope rule, ~line 2005, not the brake or the hull recovery) **once you say ship / tutorial are clear of the file, or now if you judge the regions
apart**; ⇒ or assign it to whichever of them is there.

## What, measured (`front-trench-defend`, traced; probe never committed)

| | |
|---|---|
| symptom | every man AUTHORED in the trench — defenders and attackers — never moves: a path (`NavigationStatus` Following, Walk, no replan), progress 0.0 m, `FailedBlocked` after ~4 s |
| ⛔ not the fight | the same with no enemy within 60 m |
| ⛔ not the start height | authored at 2.0 m he settles onto the boards (0.5) and freezes the same |
| ⭐ **the stop** | `CarKinematicsSystem` — the CE-13003 SL-3 rule "a person never goes onto ground steeper than 45°": **860 refusals in 15 s** for man 0, `GroundGrade.Ahead` = **−2.15** (a 65° drop) stepping west along the boards — the heightfield's V cut UNDER the boards |
| design | the boards are a walkable `slab` floor (V-Trench VT-2), reaching the walls with "no slot" (§10, VT-16, R-4418) ⇒ the rule should read the floor he stands on, not the heightfield beneath it |

## The fix (proposed)

The rule already skips a man on a floor frame (CE-5132, `FloorFrameAt(_frames, …)` — a craft's ramp or deck): **add the V-trench boards to that same
exemption** — the step's start and end both on the boards (the board test `TrySlotRescue` already makes, VT-14). Rail: a man on a V trench's boards
walks 10 m along them (today: 0 m). Scenarios: `front-trench-defend` D3, `front-trench-move` / `-occupy` / `-exit` (unchanged), `tut-m1-ground`.

## What it explains

| row | |
|---|---|
| CE-13358 TrenchDefend D3 | the far section cannot come along the boards — blocked here (after my untangle fix, `50414dba7`) |
| CE-13049 TrenchClear corner grenade (parked) | ⭐ almost certainly the same: the thrower, in a bay, "never walks to his throwing point" — a man on the boards ordered along them |
| `front-trench-defend`'s attackers | the file waited ~180 s at the west end |
