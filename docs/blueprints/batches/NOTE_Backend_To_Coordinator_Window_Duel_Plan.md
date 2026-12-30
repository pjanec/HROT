<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../DESIGN_Injury_States.md — §10.8 (CE-3931, the 5 s floor + 2.6 s unsteady stun the user approved)
  - ../../DESIGN_Glass_Windows.md — §7 (gw-fire-out, CE-5033)
  - NOTE_Backend_To_Coordinator_GwFireOut_After_Hit_Shock_Floor.md — the first look (its "outcome red" reading is SUPERSEDED by this note)
-->
# NOTE backend → coordinator: the window duel — what is measured, and backend's plan (ON HOLD by the user)

🔒 User, `2026-12-30`: *"no one is so fast to kill a man behind a window in 0.5sec with precisely aimed shot"* · then *"tell coordinator what your plan is, hold on"*.
⇒ ⏸ **backend is HOLDING** — nothing below is built yet.

## Measured (probe rows run locally on `bt-window-duel`, not committed; runner at backend `a8da15ce42` + coordinator)

| t | what happens |
|---|---|
| 0.12–0.42 s | the Street Rifleman opens with a **4-round UNAIMED burst** at the Window Rifleman's known point (the shots name no target — fire at a point) |
| **0.2 s** | **round 2 of that burst hits the Window Rifleman in the torso** — ⛔ in the 2026-12-16 golden all four rounds were `StoppedByTerrain` (the wall) and the window man won at 8.4 s |
| 0.5 s | knocked down: the torso shock (8 s ± 30 %, HS-4's own numbers — the 5 s floor does not change it) ⇒ down to ~9 s, dazed (CE-3931's 2.6 s) to ~10–12 s |
| 9.9 / 10 s | two more street rounds, misses |
| **~12 → 17.9 s** | ⛔ **the window man, on his feet and not dazed, does not fire for ~6 s** |
| 17.9–18.3 s | the street man's first AIMED rounds hit and kill him |

⇒ the red is NOT "an aimed kill in 0.5 s" and NOT only the floor. ⭐ It is a REALISM finding (R-3130: strict) with two parts, the first older than today's work:

1. ⛔ **an unaimed suppressing round now reaches a man beside a window frame** — something since `625b59adf7` (2026-12-16, the golden) changed it.
2. ⛔ **a ready defender, back on his feet, does not return fire for ~6 s.** CE-3931's 2.6 s daze lengthens this, but the gap exists without it.

## Plan (backend's, waiting for the go)

| # | step | |
|---|---|---|
| ① | bisect the 0.2 s hit: build `bt-window-duel` at the golden's commit and at a few between, with the same probe rows (`shot` by Street Rifleman, `hit` Window Rifleman) | finds the change that lets a burst round through — the window / opening geometry, the burst's dispersion or aim point, or the man's post at the frame |
| ② | read what the window man's brain does from ~12 s to 18 s (the action status / reason trace over HTTP) | why a ready defender holds fire — re-acquiring a target that moved to cover, a reposition, the post-hit behaviour |
| ③ | fix in the owning code, with rails; then re-run `bt-window-duel` (the window has the advantage, R-2155) and `gw-fire-out` | ⛔ no scenario edit to hide it; ⛔ CE-3931's numbers stay as the user approved them |
| ④ | name any fix outside backend's files to its lane before building it | ① may land in terrain / combat code that is not backend's |

_backend lane, 2026-12-30_
