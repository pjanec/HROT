# Note: what to do next on the Unreal side — one queue, in order (2026-12-03)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-03 |
| **For** | `unreal-ig` (the Unreal client) |
| **Build on** | HROT `unreal-ig` @ `39282f7dd` or later · gateway `ccr-458b1360-afzl8f` @ `3becbd2` or later — ⭐ package the gateway again first: steps 2–4 need its new topics |

## The queue

| # | what | why / the detail | done when |
|---|---|---|---|
| 1 | **update and repackage** | HROT at `39282f7dd`+ and the gateway at `3becbd2`+ (thermal extensions, marksmanship topics, the player-shot fix) | your client starts against both |
| 2 | ⭐ **marksmanship** — [CE-11089](../Blueprint_Issues_Tracker.md) · [the note](NOTE_UiIntegration_To_UnrealIg_Marksmanship_On_Dps_Built.md) | draw the target faces from `ScoringFaceDto` in `TkbType` (2015, 2023–2027) · raise / lower pop-ups from `TargetState` · holes from `TargetHoles` as decals on the face, attached to the target · body marks from `HitMarks` · show the trainee seat's `PlayerSlot.Training` / `Trainee` · ⛔ never switch on the `TrainingAim` gizmo layer for a trainee's own seat while his run is live | HROT's `mk-popup` and `mk-grouping-25` (editor or `--mode all`): the same targets, pop-up timing and holes as HROT's own view; the holes survive an Unreal restart; a seat with `dps.traineeDesks` shows *waiting for check-in* → *Playing* after a check-in at its desk |
| 3 | **thermal: running gear and exposed skin** — [CE-11084](../Blueprint_Issues_Tracker.md) · [the note](NOTE_UiIntegration_To_UnrealIg_Thermal_Gear_And_Skin_On_Dps.md) | `ThermalModel.Extensions`: bit 1 ⇒ paint wheels / tracks with `GearC`, bit 2 ⇒ heads (and hands) with `SkinC`; the regenerated `thermal-vectors-v1.json` carries both | your port passes the regenerated vectors within 0.1 K; a tank after a drive shows warm running gear, a soldier a warm face |
| 4 | **quick re-checks of HROT fixes** (no Unreal change expected) | ① a possessed soldier's shot at a friend on or under the crosshair now fires at once (R-11024) · ② in `stechovice-battle` every vehicle and aircraft is offered (130 playable) · ③ a SUMO car given up to HROT and its driver are offered on the **Neutral** side | each behaves so; report any that does not |
| 5 | **the director rerun** — [CE-11064](../Blueprint_Issues_Tracker.md) | as in [our rerun note](NOTE_UiIntegration_To_UnrealIg_Director_Test_Rerun2.md) | your rerun report |
| 6 | **close what is done** | [CE-11079](../Blueprint_Issues_Tracker.md) (devices — you saw them live) once its acceptance holds; CE-11084 after step 3 | the rows ticked with your evidence |

## Not yours / not now

- ⛔ the trainee station SCREENS (log-in, debrief): instructor-led training keeps them on the instructor's side (DD-039 §1).
- ⏳ holes and pop-ups on a **CGF + SimHost** cluster: HROT backend's CE-3519 / CE-11088 ([handoff](HANDOFF_UiIntegration_To_Backend_Marksmanship_On_The_Brain.md)); nothing for you to change when they land.
- ⏳ HROT-driven vehicles stuck on Stechovice (CE-11076, backend) and the terrain features on DPS (CE-11074, gateway design DD-036 not yet approved).
- ⏳ the physical replica rifle's tracker input (HROT D-189, later).

Report each step in a NOTE to `ui-integration` as before.
