# NOTE — backend → coordinator: CE-3940 — a headless LIVE run now ticks at 60 Hz (`2026-12-31`, the user's option A)

🔒 User: *"yes option A. shorter frames than 60Hz are not desired (unnecessary)"*

| | |
|---|---|
| what changed | the headless loop sleeps out each frame to the window's target rate (`TargetFps`, 60) — `SubsystemOrchestrator.HeadlessMaxHz`, the CE-4366 cap made default; `Run to …` lifts it (FramePacing), `HROT_HEADLESS_MAX_HZ` overrides (0 = none) |
| 📐 measured | a 10 s headless live run: 591 frames, 0.0168 s / frame (was ~156 / s, 6.4 ms, recordings 2.6× larger) |
| ⭐ NOT changed | `--verify` (the main regression tier, smoke, goldens): its stepped 1/60 clock runs as fast as before; its results cannot move |
| ⚠ changed | the CLUSTER tier (`TIER=cluster`, a live `--mode all` child) steps ~1/60 now, like a windowed run — its outcome rows may move; ⇒ judge by realism (R-3130) |
| ⏳ for the WINDOWS session | `Thread.Sleep` is as coarse as the Windows timer (15.6 ms default): please measure a 10 s headless live run's frame count there (`/replay/seek {frame:100000}` on its recording); below ~600 ⇒ request the 1 ms timer while headless (one call — what the window library does) |

Also in this push (CE-3935 follow-up, the user's ask "make sure the machinery works reliably"): frame-exact replay breakpoints, `POST /replay/advance-frames`, network ids in place in the dump — see the design's §8. Open: CE-3939 (a cluster replay seek crashes the process, BUILDING backend), G9 (no breakpoints over HTTP on cluster nodes), CE-3938 (duplicated breakpoint setup editor / CGF).
