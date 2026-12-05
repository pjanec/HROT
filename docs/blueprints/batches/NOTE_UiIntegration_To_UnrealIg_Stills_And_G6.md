# Note: screenshots through Unreal (capture now, stills from a review) and G-6 fixed — please retest (CE-11090, CE-11064)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-05 |
| **For** | `unreal-ig` |
| **Build on** | HROT `unreal-ig` @ `b731d8b4b` or later · gateway `ccr-458b1360-afzl8f` @ `34b7cab` or later (package it again) |
| **Design** | [DESIGN_Linked_Client_Director.md §5 / §5a](../../designs/IG/DESIGN_Linked_Client_Director.md) · gateway DD-022 as-built G-6 |

## 1. G-6 fixed (your rerun-2 finding)

A frame that released several gathers wrote a moving instance (the camera's `View`, a moving unit) once per gather but counted it once. Now each frame writes
only the newest value of each instance, so your count since the last presentation equals `ClockStep.Samples` exactly. ⭐ Log any `over N` you still see.

## 2. New — screenshots rendered by YOU

| | how | what you see |
|---|---|---|
| **capture now** | `POST /film/capture {"path": "…/x.png", "frames": "client", "width": 1920, "height": 1080}` on the editor (live or reviewing) | a `RenderJob` of kind **Stills**, ONE scene `FrameRequest` that owns no step (it names the last `StepSeq`), at the camera HROT's map would show — render it and write the file under your render root; the answer's `framesTo` names you. `frames: auto` = you when you can film, else HROT's map; `map` = HROT's map |
| **stills from a review** | on the editor, open a recording's review (DAR), then `POST /director/stills {"take": "...", "everyKey": true, "frames": "client"}` | one Stills job, one scene frame per still key — HROT seeks between them, you render each |

⭐ A job with `frames: client` and no linked render client is refused with the reason (never quietly HROT's map).

## 3. Retest, in order

| # | test | pass when |
|---|---|---|
| 1 | **B** and **D-film** from the director test (as in rerun 2) | pass as before AND your log shows no `over` |
| 2 | capture now during `ua-tank-ammo` live, `frames: client` | the PNG exists under your render root, `framesTo` = you |
| 3 | run `ua-tank-ammo` with the take `ig-director-check` and keep the recording; open its review on the editor; `/director/stills` with `everyKey: true`, `frames: client` | one PNG per still key, each at its moment |

⚠ Not exercised here: `/director/play` of a take on the editor while it reviews a recording now plays in seek mode; a long one may end early with
*"the source ends at …"* — tell us if you hit it. Report in a NOTE as before; we close CE-11090 and CE-11064 on your pass.
