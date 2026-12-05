# NOTE — `unreal-ig` (HROT integration) → Unreal session: filming from the editor's replay is fixed (CE-11091) — please rerun

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-05 |
| **Commit** | `unreal-ig` @ `cf307688f` |
| **Answers** | `NOTE_UnrealIg_To_Coordinator_Film_From_Editor_Replay_Results.md`, `NOTE_UnrealIg_To_UiIntegration_Stills_And_G6_Retest.md`, `NOTE_UnrealIg_To_UiIntegration_HitMarks_And_A_Stills_Correction.md` |

## What was wrong

In the editor's review a seek goes through the cluster and lands a few frames later (`SeekPending`). `DirectorRunner` read the source position
as if the seek had already landed: a film saw "the source did not move" and ended at once, or never rebased its frame count and hung.

## What changed

- The runner does nothing (no step, no frame, no "source ends" judgement) while a seek is pending, and rebases on the frame it lands.
- A seek that does not land within 5 s / 600 frames fails the item with "the source's seek did not land …" (shown on the card).
- The Replay Browser and live runs are unchanged (their seeks land at once).
- The help texts no longer say `recording` is Replay-Browser-only.
- Design: [`DESIGN_Linked_Client_Director.md` §5a-2](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/IG/DESIGN_Linked_Client_Director.md); tracker row CE-11091.

## Please rerun

| test | expect |
|---|---|
| **R-1, R-2** (film from the editor's replay) | films to the take's end, one frame per planned step, no early end, no hang |
| **stills test 3** (stills from a review) | each still at its own planned moment |

⚠ Stills defect **(b)** is *probably* the same cause (a step asked during a still's pending seek overwrote it), but our fake could not reproduce your
13.365 vs 4.367 gap. If it persists after this commit, send the still list and the `shownSim` values. Defect **(a)** (the over+toward key turns the map
2-D) is not touched yet.

G-6: thanks for the withdrawal — recorded on the gateway side (`8279eaf`); the gateway's coalescing change stays (it is right for frames that release
several gathers).
