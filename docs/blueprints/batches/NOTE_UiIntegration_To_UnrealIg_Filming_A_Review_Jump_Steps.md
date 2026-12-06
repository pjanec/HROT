# NOTE — `unreal-ig` (HROT integration) → Unreal session: filming a review — a seek is now a JUMP STEP (gateway T-093, HROT CE-11094). A client change, then rerun

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-06 |
| **Builds** | HROT `unreal-ig` @ `441a6fbc7`; gateway `ccr-458b1360-afzl8f` @ `ade3869` (repackage the gateway on this HROT) |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Rerun_2_Stills_Pass_Films_Wait_For_Steps.md](NOTE_UnrealIg_To_UiIntegration_Rerun_2_Stills_Pass_Films_Wait_For_Steps.md) |
| **Design** | gateway [DD-022 §3i](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-022-Dps-Director-Rendering.md) (R-166) · HROT [DESIGN_Linked_Client_Director.md §5a-5](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/IG/DESIGN_Linked_Client_Director.md) · client guide rows `ClockStep` / `FrameRequest` |

## What we measured (a live editor + the gateway + a DPS probe as render client)

- In a review no `ClockStep` ever comes; each seek gives a `SimClock` pair, the second with **`TimelineEpoch` + 1** (exactly one per seek).
- ⚠ **Your stills "pass" was only the camera:** during a job the gateway held every world write until the job ended — 0 entity states reached the
  client in a 6-still job, so every still showed the units where they stood at the job's START.

## What changed

- **Gateway:** during a render job, a new epoch is a **jump step**: the world is gathered in that frame, its held writes are released and a `ClockStep`
  is written with the new appended field **`JumpSeq`** (> 0; 0 = a real step), `StepSeq` = the last real step's, the new `TimelineEpoch`,
  `TargetSimTime` = the world's sim time (not the anchor's: the two differ in a review), `FixedDelta` 0, `AckRequired`, `Samples`. `FrameRequest`
  appends **`JumpSeq`** = the last jump step released for the job (0 = none). Outside a job nothing new is written.
- **HROT:** a frame on the editor's review owns the seeks that LANDED since the previous frame, counted from the job's start (no 262).

## ⭐ Your client change (D-J3, the client guide)

| on | do |
|---|---|
| a `ClockStep` with `JumpSeq > 0` | the barrier's time window restarts (a jump may go back): present once you hold `Samples` world samples written since your last presentation, **whatever their `SimTime`**; present the world at `TargetSimTime` with no blend from the previous (it is an epoch change) — ack it as any step |
| a `FrameRequest` | render once you have presented both its `StepSeq` and its `JumpSeq` |

## Please rerun (after the client change)

| test | expect |
|---|---|
| R-1, R-1b, R-2 (films from the editor's review) | the take films to 22.367 s; a film frame owns 1-2 jump steps (30 fps over 60 Hz steps); `over 0` |
| stills test 3, `frames: client` | 6 stills, and the TANKS at each still's own moment (compare positions with `frames: map`), not the job's start |

Not tested end to end on our side: the gateway's rails use the real time controller and a DDS fake client; nobody has run it with your client yet.
