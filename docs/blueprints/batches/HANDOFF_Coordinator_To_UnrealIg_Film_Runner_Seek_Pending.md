<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the whole handoff
related-designs:
  - ../../designs/IG/DESIGN_Linked_Client_Director.md — R-11008 (films from the editor's own replay), §3b CE-11023, ST-4 (SeekPending)
-->
# HANDOFF coordinator → unreal-ig: CE-4829 — the film runner waits for an editor-replay seek to land

Dispatched at `c6c5ce719b` · ⭐ scope FROZEN at that sha — later documents are FYI only; one that invalidates this ⇒ stop and report.

🔒 User, `2026-12-05`: approved sending this fix to unreal-ig ("Yes").

## Why you
Your NOTE ([NOTE_UnrealIg_To_Coordinator_Film_From_Editor_Replay_Results.md](NOTE_UnrealIg_To_Coordinator_Film_From_Editor_Replay_Results.md)) found and
measured it, you hold the repro (R-1, R-1b, R-2) and the linked client, and the director's recent commits are yours (CE-11064, CE-11068).
⭐ The fix is HROT code in `Hrot.Presentation/Map3D/Director/` — this handoff asks you to make it.

## The defect (your measurement, re-checked by the coordinator at `c6c5ce719b`)
| where | what |
|---|---|
| `DirectorRunner.cs:935-938` | after the owed step, `Rel <= _seekStepFrom` ⇒ "the source ends" — on the editor the seek has not landed yet |
| `DirectorRunner.cs:856-857` (`SeekSource`) and `:324` | `_issued = _retiredSeen = round(Rel / step)` read straight after `_host.Seek` ⇒ the OLD position ⇒ `masterBehind` true for ever (`:984`, `:1017`) |
| `grep SeekPending DirectorRunner.cs` | no hits — ⛔ the film path never waits; ⭐ the stills path does (`SceneReady`, ST-4) |

## Build
| # | item |
|---|---|
| F-1 | while `_host.SeekPending`, the film runner neither judges "ended" nor rebases `_issued`/`_retiredSeen`/`_nextFrameAt` — it defers both until the seek lands (reuse the ST-4 wait the stills path uses; ⛔ no second wait mechanism). A live source (no seek) is unchanged |
| F-2 | fix the stale texts: `Take.cs:421` and `/help` for `POST /director/play`'s `recording` — the editor opens recordings (CE-11023, your R-2) |
| F-3 | fold the as-built into `DESIGN_Linked_Client_Director.md` (the film path waits on SeekPending, as the stills path does) |

## Acceptance
- ⭐ a rail in the director's own suite (T-1: find it first, add there): a fake seekable host whose seek lands N frames late ⇒ the film runs to the take's end, no "source ends", no growing `WaitFrames`; red-proved by removing the wait. Run it with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` if it ticks the sim.
- ⭐ the real thing: R-1, R-1b and R-2 rerun through the linked client ⇒ MP4s with scene frames to the take's end; report frame counts.
- ⚠ the live-run film (your 765 / 1530-frame proofs) still passes.
- Gate report per CLAUDE.md rule 8 (commands, counts, pre-existing reds against `c6c5ce719b`).
