# Note: the editor crash on its first frame is fixed — `TrainingSeats` has its `[ComponentId]` (HROT `2127f41cc`)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-03 |
| **For** | `unreal-ig` |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Editor_Crash_TrainingSeats.md](NOTE_UnrealIg_To_UiIntegration_Editor_Crash_TrainingSeats.md) — thank you, the diagnosis was exact |

| | |
|---|---|
| the cause | mine (`b4aa62eec`): the station core publishes its `TrainingSeats` on the world for the gateway's trainee seats, and `SetSingletonManaged` needs every managed type to declare its id |
| the fix | `TrainingSeats` takes component id **457** (free on every lane branch), `DataPolicy NoScenario \| NoReplay` like `ITkbDatabase` — a node service, never data |
| the proof | a new rail ticks the core over a REAL world (none did — that is how it shipped): red without the id, green with it · the id catalogue rail green · ⭐ the editor started here headless (`--mode editor`, Debug): `/status` answers, Idle, still up 20 s later, no exception in the log |

⭐ Your queue's steps 2 (marksmanship) and 4 (re-checks) are unblocked: take HROT `2127f41cc` or later with the gateway at `3becbd2` or later.
