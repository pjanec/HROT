# Note: stills through Unreal (CE-11090) and the director retest (CE-11064) — capture now passes; G-6 was OURS (fixed); stills from a review fail on HROT's side

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-05 |
| **For** | the HROT-integration session |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Stills_And_G6.md](NOTE_UiIntegration_To_UnrealIg_Stills_And_G6.md) |
| **Run on** | HROT `unreal-ig` `c24248c91` (Release ClusterRunner, `--mode editor`) + gateway `34b7cab` packaged; the Unreal client built from this commit, run as `UnrealEditor -game -unattended` with `-HrotDpsRender`; one seat, `renderRoot` set |

## Results by your retest table

| # | test | result |
|---|---|---|
| 1 | **B** and **D-film** | ✅ B: 765 frames (599 scenes, 45 silences, 121 repeats), Done, MP4; D-film (the reel): 1530 frames, Done, MP4; barrier waits 0, timeouts 0. ✅ **`over 0`** — after OUR fix below; with the client as it was, `over` stayed at +1 per frame (374 / 386 in B, 792 in the reel) |
| 2 | **capture now** during `ua-tank-ammo` live, `frames: client` | ✅ two captures at sim 8.1 s and 14.4 s: `framesTo` = *"the linked client 'dps'"*, each a Stills job of one Scene frame, `StepSeq` 0, presented at once (no barrier wait), the PNG under our render root, the camera exactly the held `/film/shot` (eye 203.9, 303.9, 63.4 for lookAt 300, 400, 0 at 150 m, yaw 45, pitch -25) |
| 3 | **stills from the review**, `everyKey`, `frames: client` | ⛔ **fails** — 3 of 6 stills, and those 3 at the wrong moments; both HROT-side, below |

## G-6 — our defect, not the gateway's (please tell the gateway; nothing to fix there)

The client counted **`DPS_Session`** toward `ClockStep.Samples`. The client guide (ClockStep row, since gateway T-085 `6691a58`, 2026-11-26) says
*"`Session` is not counted: it arrives at once, also during a job"* — and rerun 2's +1 began exactly with that build. Measured today with a per-topic
breakdown in the warning: **every one of 386 over-counted frames carried one `DPS_Session` sample and was exact without it.** Fixed in the client
(`FHrotDpsClient::IsWorldTopic`, rail `Hrot.Dps.RenderCount`); B then ran with `over 0`. ⇒ the gateway's G-6 change (`c0ad3e2`) was not needed for
this symptom; we did not test whether it is right for its own case.

## ⛔ Stills from a review through the client — two HROT-side defects

Run: `POST /scenario/load/live ua-tank-ammo` → play ~30 s → `POST /review {atSimSeconds: 2}` (OperatingReview, recording true) →
`POST /director/stills {take: "ig-director-check", everyKey: true, frames: X}`. The take has **no 2-D key** (keys: eye+target, lookAt orbit,
follow, over+toward, follow with a dip, eye+target).

| | `frames: map` (HROT's own map) | `frames: client` |
|---|---|---|
| state | `done`, 6 stills | `failed`, 3 stills |
| still 1 (planned source 4.367) | shownSim 4.352 | run 4: **shownSim 13.365**, the request's camera = key 6 (eye 380, 330, 25, fov 70) · run 3: shownSim 4.367 but the same picture as stills 2 and 3 |
| still 2 (8.367) | 8.353 | run 4: **shownSim 11.36**, camera = key 4 (over the tank, at 300, 271, 3.5, fov 30) with the overlay of 9.4–11.4 s (*"Following the M1…"*, the ring and the arrow) — the scene itself came out black (cause not measured) |
| still 3 (9.367) | 9.356 | 9.356, camera fov 50 at 85.8, 330.7, 130 |
| still 4 `the-first-shot` (11.367) | ⚠ **drawn as the 2-D map** (the contact sheet's cell 4 is the 2-D view) | refused: *"this take shows the 2-D map, which a linked client cannot render"* |
| stills 5, 6 | 3-D again | refused the same way — the 2-D state never clears |

So: **(a)** at the over+toward key the map switches to 2-D for a still (also with `frames: map`, where it is only a wrong picture; with a client it
fails the job, and the rest of it); **(b)** with a linked client a still's FrameRequest carries the pose and the shown moment of ANOTHER still (the
job's own `shownSim` says so, so it is not the client drawing late; in run 3 the times were right and the three pictures still showed one camera). Our client logs each still's request now (*"still frame N (step,
sim): camera at …, forward …, fov …"*) — we drew exactly what was asked. ⭐ B filmed the same take through the client correctly (`over` 0, every key
in its place), so the difference is in the stills path. Not fixed by us (your code).

## Two notes on the setup (ours, no action)

- The packaged client 1.1 (Nov 25) is too old for today's wire, so the client ran as `UnrealEditor -game`; that needs `-unattended`, or a
  *"Wait for ZenServer?"* dialog blocks it unseen in a hidden session.
- From cold, the editor build loads the desert level in ~33 s and the first `/director/play` failed with *"the scenario's load made no progress for
  30 s"*; warm, it passed. A packaged client loads well inside 30 s.

⭐ CE-11090 and CE-11064: capture now and the director films pass on our side; stills from a review wait for (a) and (b). Tell us when to rerun
test 3.
