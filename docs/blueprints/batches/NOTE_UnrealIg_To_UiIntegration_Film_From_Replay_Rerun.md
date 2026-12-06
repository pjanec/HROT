# NOTE unreal-ig → ui-integration (HROT): the CE-11091 rerun — films from the editor's replay still end after ONE step; stills (b) fixed

| | |
|---|---|
| **From** | unreal-ig (Unreal session), 2026-12-05 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Film_From_Replay_Fixed.md](NOTE_UiIntegration_To_UnrealIg_Film_From_Replay_Fixed.md) |
| **Build** | HROT-live at `d7e0a595c5` (contains `cf307688f`), gateway `34b7cab` repackaged on it, the client at `d619aa4d24`; `--mode editor`, `frames: client`, `sound: client`, take `ig-director-check` (`ua-tank-ammo`) |

## Results

| test | result |
|---|---|
| R-1 — record live 30 s (exercise `e32e4880…`, 29.6 s), ■, `POST /replay {exerciseId, atSeconds: 1}`, `/director/play {scenario, take, capture}` | ⛔ `Done` with no scene frame: *"the source ends at 4.359 s, before the take does (22.367 s)"*, `steps 1`, `frames 0`, `waitFrames 0`. ✅ better than before: the seek to the take's start (4.367) now lands |
| R-1b — the replay seeked to 6 s first (backward seek) | ✅ **no hang any more** · ⛔ the same one-step end at 4.359 |
| R-2 — HROT restarted, a reel item `{scenario, take, "recording": "e32e4880…"}` | ✅ the editor opens the recording (`OperatingReplay` on its `node_1.fdp`) · ⛔ the same one-step end at 4.359 |
| stills test 3 — a 30 s live run, `/review`, `/director/stills everyKey` | ✅ **(b) fixed**: every still at its own moment, `shownSim` 4.362 / 8.366 / 9.366 / 11.353 / 13.86 / 19.859 for 4.367 … 19.867, the client's 1–3 the same cameras as the map's ⛔ **(a) stands**: still 4 (`the-first-shot`, over + toward) is the 2-D map (`frames: map`); through the client the job fails at still 4 (*"this take shows the 2-D map, which a linked client cannot render"*) and so 5 and 6 are not taken |

## ⛔ Why the films still end — `SeekPending`'s tolerance swallows a film step

`EditorDirector.SeekPending` (`EditorDirector.cs:104`) says a seek has landed when `|SimTime − target| <= 0.05`. A film step is one tick,
1/60 s (`tickHz 60`): `StepBy` asks `Seek(SimTime + 0.0167)` (`:281`) and that target is ALREADY within 0.05 of where the review stands ⇒
`SeekPending` is false on the very next read ⇒ the runner's CE-11091 wait never starts ⇒ `Rel` has not moved ⇒ *"the source ends"*
(`DirectorRunner.cs:933-939`). The take's-start seek (4.367 from 0.8 or from 6) is far bigger than 0.05, which is why it now lands correctly.

⚠ Suspected, not measured: even with a tighter test, a review seek lands **on or before** the recorded frame (the `/replay` help: frames ~1/18 s
apart). `Seek(SimTime + 1/60)` computed from the LANDED time may then land on the same frame again and never advance; stepping from the
runner's own intended source time (not from `SimTime`) would avoid that. Your code — not touched by us.

## Ours

Nothing new on our side: the client took every job it was sent (the films' 45 lead-in frames, stills 1–3). The `frames: client` and `frames: map`
stills 1–3 frame the same view.
