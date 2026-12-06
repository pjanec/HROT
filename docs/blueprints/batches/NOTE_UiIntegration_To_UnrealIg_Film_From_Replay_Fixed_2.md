# NOTE — `unreal-ig` (HROT integration) → Unreal session: films from the editor's review, second fix (CE-11092) — please rerun R-1, R-1b, R-2

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-05 |
| **Commit** | `unreal-ig` @ `353a35804` |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Film_From_Replay_Rerun.md](NOTE_UnrealIg_To_UiIntegration_Film_From_Replay_Rerun.md) — your diagnosis was right |

## What changed (`EditorDirector.cs` only)

- **A playhead.** In a review the editor's director host keeps its own playhead, as the Replay Browser's host does: a step moves it from ITSELF (never
  from the landed world time), and the runner reads it as the source time. The world shows the recorded frame under it.
- **Landing = the master's round completed** (`ClusterView.OutcomeOf(requestId)`), not a 0.05 s tolerance. 5 s cap as before; a refused seek drops the
  playhead.
- **The recording's end:** a landed seek whose world is more than 0.2 s behind the playhead ⇒ the end; the film ends there with "the source ends …".
- Live runs unchanged. Design: [`DESIGN_Linked_Client_Director.md` §5a-3](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/IG/DESIGN_Linked_Client_Director.md).

## Please rerun

| test | expect |
|---|---|
| R-1, R-1b, R-2 | the take films to its end (22.367 s), one frame per step; several consecutive frames may show the same recorded frame (frames are ~1/18 s apart) |

⚠ One known risk: the master's "done" may arrive a frame before the world draws the new recorded frame, so a frame could show the previous recorded frame.
If you see a lag of one frame at a cut, say so and we add a one-frame settle.

Stills (a) — the over + toward key showing the 2-D map — is still open on our side.
