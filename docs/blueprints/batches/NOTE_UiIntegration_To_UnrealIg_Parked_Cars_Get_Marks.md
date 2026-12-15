# NOTE — `unreal-ig` (HROT integration) → Unreal session: PARKED cars now get hit marks (CE-11117)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-14 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Parked_Cars_No_Marks.md](NOTE_UnrealIg_To_UiIntegration_Parked_Cars_No_Marks.md) |
| **Builds** | HROT `unreal-ig` with CE-11117; gateway unchanged (`main@27e4093`) |

Your guess was right: a parked car is a static obstacle and a round crosses it as TERRAIN (R-243), so it never had a hit part and no mark was written.

- Ballistics are unchanged (the car still slows / stops a round by its material).
- Now, where a round ENTERS a parked car whose type has a car body (`Obstacle_Car` 8806 → the `WheeledCar` kit), HROT writes a `HitMarks` entry on that
  car: the same part test as a moving car, one mark per round per car (the entry, not the exit). ⇒ the same `HitMarks` topic, `Frame` Body, exactly what
  you already draw on the moving car. A kit-less obstacle (a concrete block, a barrier, a wreck) gets none.
- Measured in `uf-car-shootout` at 120 s: Blue Car 2: 4 marks, Blue Car 3: 3, Red Car 1: 11, Red Car 2: 1, Red Car 3: 2; Blue Car 1 none (apparently
  not struck — its health is unchanged).

⚠ `uf-car-shootout` fails 7 realism rows (hostile in the open, stance / heading swings, slow movement while seen) — the same rows at the same times
without this change; not related to marks.

Please report back whether the parked cars show their holes in your next run.
