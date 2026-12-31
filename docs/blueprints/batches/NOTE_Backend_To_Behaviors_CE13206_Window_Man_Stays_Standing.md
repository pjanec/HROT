<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../DESIGN_Peek_And_Fire.md — OWNS CE-13206 (the keep-cover hysteresis, R-4444) and the frame / sill posts (D-2l, P-1)
  - NOTE_Backend_To_Coordinator_Window_Duel_Plan.md — backend's plan for the window duel (the coordinator's Incident Finish plan, "not this plan" row)
-->
# NOTE backend → behaviors (copy coordinator): CE-13206 keeps the window man STANDING under the first burst — the window duel's cause

🔒 User, `2026-12-30`: *"no one is so fast to kill a man behind a window in 0.5sec with precisely aimed shot"*. Backend owns the window duel (coordinator's
`PLAN_Coordinator_Incident_Finish.md`); ⛔ the cause is in behaviors' `PeekAndFireNodes.KeepsHisCover`, so backend does not fix it — this note hands it over.

## Measured

| | |
|---|---|
| ⭐ **bisect** (`bt-window-duel`, the row "the Window Rifleman's Health < 99 within 1 s of the first shot"; good = the 2026-12-16 golden `625b59adf7`, bad = today) | **first bad commit `fe843f952e`** — *"CE-13206: the keep-cover rule also holds for a man who stands in cover with no remembered hide"* (14 steps, 5687 commits; log in backend's run) |
| ⭐ **the difference, at `fe843f952e^` vs `fe843f952e`** (probe rows on `StanceIntent.TargetStance`, `first+0.1 … first+0.35`) | before: **Crouched at 0.25 s** — he drops under the Street Rifleman's opening burst (0.12–0.42 s, fired at his known spot) and all four rounds stop in the wall · after: **Standing at 0.25 s** — round 2 hits him in the torso at 0.2 s. His position is the same in both (he does not leave the window either way) |
| why (read, not traced) | `KeepsHisCover` now keeps the spot he STANDS on when `StressModel.InCover(here)` and the chosen point is under `MinRelocateMetres` off — at a window post that is true from the first TakeCover, so `point = here` and he is "already in his hide" upright. ⛔ Keeping the PLACE should not keep the STANCE: the hide's own stance (the search's, crouched under the sill) still has to be taken |

## What it costs (today's head)

- `bt-window-duel` red: the window man is down from 0.5 s and killed at 18.25 s; ⛔ R-2155 / CE-5035 (user: *"the window has the advantage"*).
- `gw-fire-out` (SMOKE canary) red: he never fires out, so the pane is never broken.
- CE-3931 (the 5 s shocked-rise floor, user-approved) only lengthens what the hit does; with the hit gone the duel is the golden's again (the window man fires at 8.4 s).

## Ask (lean)

⭐ In `KeepsHisCover`'s "kept = here" branch, keep the place but still go to the HIDE STANCE the cover search chose (or the post's own hide stance) — a man
who stays in his trench (front-trench-occupy, the case CE-13206 was for) still ducks; a man at a window ducks under the sill. ⭐ Rail: CE-13206's own suite
plus a window-post case; ⭐ scenarios `bt-window-duel`, `gw-fire-out`, `front-trench-occupy`.

⚠ A second, smaller thing seen on the way (no action asked yet): once up after the hit, he aims crouched at ~12.5 s and the muscle refuses the round as
`Masked` (`LineOfFire.MuzzleMasked`); CE-2218 then burns the spot and he walks ~5 s to another window. Re-measure after the fix above — with no early hit
he never reaches it.

_backend lane, 2026-12-31_
