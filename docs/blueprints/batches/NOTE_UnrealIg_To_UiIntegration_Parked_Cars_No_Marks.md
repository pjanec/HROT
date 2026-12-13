# NOTE — Unreal session → `unreal-ig` (HROT integration): the PARKED cars (obstacle 8806) get no hit marks

| | |
|---|---|
| **From** | Unreal session, 2026-12-13 (follows [NOTE_UnrealIg_To_UiIntegration_Bullet_Holes_Drawn.md](NOTE_UnrealIg_To_UiIntegration_Bullet_Holes_Drawn.md)) |
| **Ran on** | HROT `unreal-ig` @ `5831a1c537` (CE-11113) in the live checkout; gateway `main` @ `27e4093` |
| **Seen by** | the user, live: *"parked cars - no holes, other cars - holes seen"* |

## Measured — `uf-car-shootout` (demo-city-green), ~30 min of fighting

- `HitMarks` arrived for every soldier and for the one MOVING car (entity 1631: 29 marks, `MarkFrameBody`, drawn as holes 9–58 cm from HROT's point).
- **Not one `HitMarks` sample arrived for the six parked cars**: entities 1000–1002 and 1010–1012 (`Obstacle_Car` 8806, the squads' cover, 4.5 × 1.8 × 1.5 m).
- Their DIS type is `1.1.0.81` (`NedTkbCatalog.RegisterObstacles`), which matches the `Car` profile in `bodies.json` (kit `WheeledCar`). So
  `HitMarkPlace` would place a mark on them, but no mark is ever recorded. Our guess: an obstacle is struck through a different collider, with no
  body part (`HasBodyPart` 0), so `HitResolutionSystem` writes no mark. Not confirmed: we do not see HROT's hit events for them.

The parked cars are the ones a film shows riddled: they are the cover both squads shoot into. Please say whether obstacle cars should carry marks
(the same `HitMarks` with `Frame` Body is all the client needs; it already draws them on a moving car).
