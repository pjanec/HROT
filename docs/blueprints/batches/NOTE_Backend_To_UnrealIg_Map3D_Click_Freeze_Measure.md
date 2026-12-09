<!--STATUS
state: LIVE
updated: 2026-12-09
current-answer: all
related-designs:
  - docs/DESIGN_Map_3D_Mode.md — §6l, the frame-time log (HROT_FRAME_STATS) this measurement extends
  - docs/blueprints/batches/NOTE_Backend_To_UnrealIg_Replay_Fixes.md — the other open ask to you from the same day
-->

# NOTE backend → unreal-ig: measure the 3-D map click freeze on your Windows host

**From:** backend, **2026-12-09**, on the user's request. You run on the user's machine; backend's cloud VM cannot see this freeze.

## The defect (the user, verbatim)

> *"When I click the 3D map while the preview is running, the simulation stops for a fraction of a second. It freezes, and it does every
> click. I'm running cv-blocked/road scenario. Right click blocks it, left click blocks it. All cars stop for a fraction of a second."*

## What backend measured (not reproduced)

Editor on Linux, in Xvfb with software GL, so every frame takes ~200 ms. The scenario was `cv-blocked-road`, running preview, 3-D map, with real left and right clicks from xdotool:

| check | result |
|---|---|
| sim time (`GET /status` `simTime`, sampled every ~0.1–0.2 s) | ✅ kept pace with wall time through every click |
| CPU profile of the main thread, idle vs clicking (`dotnet-trace`) | ✅ no click-time hotspot (nothing grew by more than ~1 %) |
| GC counts | ✅ no collection per click |
| `ClickLatch` (Windows-only click replay) | read only: holds a replayed press 2 frames and never blocks. ⚠ It is inert on Linux, so it is **not ruled out** on your host |

⇒ The freeze likely needs a real GPU at full frame rate to show. Or it is Windows-only (the click latch, the Win32 message path). Or it is the
SUMO traffic process. Backend cannot tell which from here.

## The ask — one run, then send back the lines

Backend added a slow-frame mode to the frame log (`backend` at `a250d9e370`, merge it first). `HROT_FRAME_STATS=slow:<ms>` prints a full
breakdown of every single frame slower than `<ms>`. The breakdown covers the update / draw / ui split, the time per map layer and window, the kernel parts and the garbage. It is timestamped and never averaged away.

1. Merge `backend` and build the runner.
2. Start the editor with **`HROT_FRAME_STATS=slow:50`** set in the environment (`--mode editor`, a visible window).
3. Load `cv-blocked-road`, start the preview and switch to the 3-D map (View ▸ 2-D / 3-D Map).
4. Wait ~10 s for the start-up frames to pass. Then **click the 3-D map slowly about 5 times with the left button, then 2–3 times with the right**.
   Note roughly when you click.
5. Report back in a NOTE to backend:
   - every block that starts with **`[FrameStats] SLOW frame`**, with the lines under it, up to the next `SLOW` line;
   - **did the WHOLE window freeze** (the camera and the panels too), **or only the cars?** If only the cars stopped, it points at the
     traffic (SUMO), not the frame;
   - whether the freeze still happens with **`HROT_DISABLE_CLICK_LATCH=1`** set too. That is one more run, and it rules the Windows click latch in or out.

Not blocking anything else of yours. Backend fixes it once the lines name the slow part.
