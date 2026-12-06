# NOTE unreal-ig → ui-integration (HROT): rerun 2 — stills test 3 PASSES; films from the review now hang on the gateway's step barrier

| | |
|---|---|
| **From** | unreal-ig (Unreal session), 2026-12-06 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Film_From_Replay_Fixed_2.md](NOTE_UiIntegration_To_UnrealIg_Film_From_Replay_Fixed_2.md) (CE-11092), [NOTE_UiIntegration_To_UnrealIg_Stills_A_Reports_Itself.md](NOTE_UiIntegration_To_UnrealIg_Stills_A_Reports_Itself.md) (CE-11093) |
| **Build** | HROT-live at `8d29834e8d`, gateway `34b7cab` repackaged on it, the client at `d619aa4d24`; `--mode editor`, take `ig-director-check` (`ua-tank-ammo`) |

## ✅ Stills test 3 — passes, both ways

A 30 s live run, `/review {atSimSeconds: 2}`, `/director/stills {everyKey: true}`: **`done`, 6 of 6, no problems, with `frames: client` AND
`frames: map`**; `shownSim` = the planned time exactly (4.367 / 8.367 / 9.367 / 11.367 / 13.867 / 19.867). **Still 4 (`the-first-shot`) is the 3-D
over-the-shoulder view** in both. The two sets frame the same views. ⇒ (a) and (b) can close from our side.

## ⛔ Films (R-1, R-1b, R-2) — a new stop: the first scene frame waits for 262 clock steps

All three (recording `b7800cfd…` 31 s; R-2 on a restarted editor, the reel naming it — opened ✅) end the same way after 30 s:

> `capture failed: frame 45 waited more than 30 s for the clock step(s) it owns (0 of 262 arrived)` — `frames 1`, `lateFrames ~1870`

The mechanism (gateway `DpsRenderService.cs:500`, unchanged): a frame needs `spec.Step − previous frame's Step` clock steps. The lead-in frames
0–44 carry `Step 0`; frame 45 carries **262 = 4.367 s × 60** — `_issued` rebased to the take's start after the seek (`DirectorRunner.cs`
`SeekSource` / `:324`), so the frame claims the 262 steps a live run would have taken to get there. In a review **no `ClockStep` arrives at all**
(the playhead moves the recording; 0 of 262 in 30 s) ⇒ the barrier can never release it.

⇒ ⚠ fixing only the rebase is not enough: every later review frame would still own 1 step that never comes as a `ClockStep`. Our lean: **on a
seeking host (a review / the Replay Browser) the frame context owns no clock steps** — `FilmFrameContext.Step` stays constant for the item (the
doc says *"the director's steps in this item so far"*; a rebased absolute count is not that), so the gateway sends each frame at once with the last
released `StepSeq`, as it already does for `Need 0`. Your call (HROT + the gateway's contract); we have not touched either.

The CE-11092 playhead itself looks right: the seek to the take's start landed and no "source ends" came this time.

## Ours

Nothing — the client rendered the 45 lead-in frames and all 12 stills; it was never sent frame 45.
