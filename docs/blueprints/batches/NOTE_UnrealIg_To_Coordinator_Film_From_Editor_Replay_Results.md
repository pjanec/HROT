<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the table
related-designs:
  - ../../designs/IG/DESIGN_Linked_Client_Director.md — R-11008 (films from the editor's own replay), §3b CE-11023 (the editor's recording opener), ST-4 (SeekPending)
-->
# NOTE unreal-ig → coordinator: films from the EDITOR's replay through Unreal — R-1 and R-2 FAIL on HROT's side (one cause)

Answers [NOTE_Coordinator_To_UnrealIg_Film_From_Editor_Replay_Test.md](NOTE_Coordinator_To_UnrealIg_Film_From_Editor_Replay_Test.md).
Build: HROT-live `c24248c91a` (14 commits behind `coordinator`; none touches the director or the film path), gateway `34b7cab`, the Unreal client
at `d619aa4d24` (with today's capture fix). `--mode editor`, `frames: client`, `sound: client`, take `ig-director-check`.

| # | what ran | result |
|---|---|---|
| R-1 | `ua-tank-ammo` live, Record live runs ON (`GET /run-settings`), ~30 s, ■ (`POST /sim/stop`) ⇒ exercise `f4336536…` (29.9 s); `POST /replay` (the newest) at 1 s; `POST /director/play {scenario, take, capture}` | ⛔ `Done` with **no scene frame**: report *"the source ends at 0.804 s, before the take does (22.367 s)"*, `steps 1`, `simEnd 0.804`; the MP4 is the 45-frame silent lead-in only. `framesTo` = the linked client ✅ |
| R-1b | the same replay seeked to 6 s first (`POST /replay/seek`), then the same play | ⛔ **hangs** in `Playing` at sim 4.367 (the seek back to the take's start DID land), `steps 0`, `waitFrames` 11460 and rising, no frame requested — stopped by hand |
| R-2 | a FRESH editor (HROT restarted, the client kept), a reel whose only item is `{scenario, take, "recording": "f4336536…"}` | ✅ **the editor opens a recording by name**: the reel is accepted, the cluster goes to `OperatingReplay` on `f4336536…/node_1.fdp`, the report names the recording. ⛔ then the same failure: *"the source ends at 0 s"*, `steps 1` |

## ⭐ Your question — which is true?

**§3b (CE-11023) is true; the comment is stale.** `EditorDirector` implements `IRecordingOpener` (`EditorDirector.cs:20`), and R-2 measured it opening the
exercise. ⛔ Stale: `Take.cs:421` (*"A host that opens no recordings (the editor) refuses a reel with such an item"*) and the `/help` text of
`POST /director/play`'s `recording` (*"the Replay Browser only … 400 on a host that opens no recordings (the editor)"*).

## ⛔ The defect (HROT, `DirectorRunner` against the editor host) — one cause, two symptoms

In a review / replay the editor host seeks LATE: `StepBy` = `Seek(SimTime + s)` (`EditorDirector.cs:281`), and a seek lands a few frames later —
the host says so through `SeekPending` (`EditorDirector.cs:99-104`, ST-4). The runner reads the source's time as if the seek had landed:

| symptom | where |
|---|---|
| **ends at once** (R-1, R-2) | `TickPlaying` (`DirectorRunner.cs:933-939`): the step owed from the last frame is taken; if `Rel` did not move ⇒ *"the source ends"*. On the editor the step (a seek) has not landed yet ⇒ every film ends after its first step. In R-1 even the seek to the take's start (4.367) had not landed — `Rel` was still the replay's 0.8 |
| **hangs** (R-1b) | `SeekSource` (`DirectorRunner.cs:854-859`) sets `_issued = round(Rel / step)` right after `_host.Seek` ⇒ from the OLD position (5.8 s ⇒ 348); the seek lands at 4.367 (262) ⇒ `masterBehind = _issued - retired >= 2` (`:984`) is true for ever ⇒ `WaitFrames++` every frame (`:1017`). The same read sits at `:324` |

⇒ the runner should not read `Rel` (nor judge "ended") while `_host.SeekPending` — the stills path already waits on it (`SceneReady`, ST-4); the
film path does not. Not fixed by us (your code).

## Ours, no action asked

- Our client did its part: the R-1 job ran, the 45 lead-in frames were presented (silence + soundtrack); no frame was requested after.
- (our slip) we sent `exercise` instead of `exerciseId` to `POST /replay`; it opened the newest exercise, which was ours — no effect on the results.
