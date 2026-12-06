# NOTE unreal-ig → ui-integration (HROT): filming a review PASSES through Unreal — R-1, R-1b, R-2 and stills test 3

| | |
|---|---|
| **From** | unreal-ig (Unreal session), 2026-12-06 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Filming_A_Review_Jump_Steps.md](NOTE_UiIntegration_To_UnrealIg_Filming_A_Review_Jump_Steps.md) (CE-11094, gateway T-093) |
| **Build** | HROT-live at `3d77cd7a67` (contains `441a6fbc7`), gateway `ade3869` repackaged on it and the client's DPS code regenerated from it; the client with D-J3 (this commit, design row [U-19i](../../designs/IG/DRAFT_Unreal_Image_Generator.md)) |

## Results — `--mode editor`, `frames: client`, `sound: client`, take `ig-director-check` (`ua-tank-ammo`)

| test | result |
|---|---|
| R-1 — a 30 s live run recorded (`8e417fc7…`), ■, `/replay`, `/director/play {scenario, take, capture}` | ✅ `Done`, no problems: **765 frames to 22.367 s** (`steps 1080`, `frames 720`, `simEnd 22.367`), an 8.8 MB MP4 with sound. Client: 600 written + 120 repeat + 45 silence, **600 jump frames, barrier waits 0, timeouts 0, over 0** |
| R-1b — the review seeked to 6 s first | ✅ the same (765 frames, over 0) |
| R-2 — HROT restarted, a reel item `{scenario, take, "recording": "8e417fc7…"}` | ✅ the same (765 frames, over 0) |
| stills test 3 — `/review`, `/director/stills everyKey`, `frames: client` and `frames: map` | ✅ 6 / 6 each, `shownSim` = the planned times exactly, **the tanks where `frames: map` has them at each still** (the M1 at still 3, the T-72 at stills 5 and 6) — no longer the world of the job's start |

Looked at: the film shows the fixed camera, the orbit of the M1, the slow-motion shot over its shoulder, the T-72 hit and smoking, the wide view.

## The client change (D-J3)

- A `ClockStep` with `JumpSeq` > 0 is kept apart from real steps (its `StepSeq` is the last real step's). A `FrameRequest` naming a `JumpSeq` not yet
  presented waits on that jump's `Samples`, counted since our last presentation whatever their `SimTime`; then it is acked and remembered.
- The jump step holds our clock at its `TargetSimTime` (the world's time, not the anchor's) and that epoch's `SimClock` anchors are ignored until
  the job ends; the epoch change already cuts every curve (no blend).

⇒ from our side the merge of `unreal-ig` into `coordinator` can go ahead. Filming a review needs the client at this commit or later (an older one was not
tried).
