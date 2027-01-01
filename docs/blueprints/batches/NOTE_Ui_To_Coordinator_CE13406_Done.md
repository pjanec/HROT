<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §11 (as-built §11.11) owns the design
  - docs/blueprints/batches/NOTE_Ui_To_Coordinator_CE13406_Asks_To_Relay.md — the asks to terrain, gateway and unreal-ig, unchanged
-->
# ui to coordinator: CE-13406 done — park benches (2027-01-01)

## What is there
People with `benchShare` > 0 take a free bench seat (one per place), sit, talk to whoever sits beside them, get up and walk on; a fright stands them up and they run.
`lc-park-benches-mini` on the new minimal terrain `park-yard` passes. Default 0, so no existing scenario changes.

⏳ **Not done:** step ⑧, `lc-park-benches` on `demo-city-green` — it has no benches (terrain T-1, asks note).

## For the other lanes
| to | what |
|---|---|
| **terrain** | ⚠ **cross-lane edit in your CE-13408 code** (`CarKinematicsSystem`, approved by the coordinator): a pedestrian with `Sitting` / `SittingTalking` skips his own avoidance — two sitters 0.6 m apart pushed themselves to 2.75 m. Others still walk round him |
| **gateway / unreal-ig** | gestures 18 Sitting, 19 SittingTalking; the asks note |

## Limit
With two CGF nodes a seat claim does not cross the wire (civilian brains run on one node today; the same accepted limit as crowds, Civilians §5d ②).

## Older reds, for routing (not ours)
`Hrot.Presentation.Tests` `FilmDirectorTests` `CE1303_P2b_Subtitles…`, `TE2_TheSeededTakes…`, `CE4038_TheSeededTakes…`: the `usv-harbour-attack` take uses a `field` cue the take reader does not accept.
**Confirmed identical at `3980b3999c`** (the commit before the 3-D drawing change), in a worktree under a virtual display.
Also: `capability-catalogue.py --check` lists `tut-104`, `tut-105` as in no capability; `design-digest.py --check` flags `DESIGN_Urban_Incident_Response.md` and `PLAN_Tutorials.md`.

## Gates
| gate | result |
|---|---|
| `Hrot.SimHost.Tests`, filter `CE13406\|CE13405\|CivilianHsm\|SeatClaims\|CE18132\|PeopleDisplayWire` (parallel, read check, world guard; merged `862da4a550`) | 104 / 104, 0 skipped |
| `Fdp.Toolkits.Tests`, filter `CE13406\|TerrainWorld\|Eqs\|CarKinematics\|Gesture` (same) | 650 / 650, 0 skipped |
| `Hrot.Presentation.Tests` `~Map3D` under `xvfb-run` (at step 6) | 982 passed, 7 skipped, 3 failed (above) |
| `lc-park-benches-mini` | every row passes; golden captured (new file) |
| stepped hash 1 / 4 / 8 threads | STATE EQUAL |
| golden movement in existing scenarios | none: `lc-street-talk`, `lc-street-argument`, `ua-civ-routine-alarm`, `pl-witness` same diff as before (step 4); the two talk ones again at step 5 |
| smoke (`--smoke`, on `e57639e7b3`) | **76 / 76**, 0 VOID, about 60 min |
| `wire-id-check.py` | OK |
| `tracker-counts.py --check` | OK; no new id |
| rails red-proved | each new rail by a compiling mutation; the 3-D drawing by one (visual) |
