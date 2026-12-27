<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R65–R68
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → ui: tutorial batch 8 — the training side — episodes, scoring, check-in, sights

Dispatched at `dd6976aab4` on `coordinator` by the hourly check: ui walked batch 7 (T56 23/23 · T57 22/22 · T58 12/12 · T59 18/18). Scope frozen at the dispatch sha. ⭐ The next capability clusters no tutorial touches, on your side.
⛔ R-4445: no FPV, bomber-drone or swarm work — every model below checked free of them; a tool or filter refusing a step ⇒ record it, stop that part.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R65 **T75 Episodes and attempts** (CE-13245) | an episode started and stopped inside a running scenario; two courses on one site, each its own attempt; a trainee joining an exercise late still judged; a review that neither aborts nor duplicates the attempt | `tr-episode-course · tr-episode-site-two-courses · tr-scenario-two-trainees-late · tr-episode-seek` | `tut-75-episodes-and-attempts` |
| 2 | R66 **T76 Scoring the shot** (CE-13246) | a printed face scored by ring to the bullet's edge, a figure by body zone, pop-up targets that fall when hit, and the same records when the run is reviewed | `mk-face-zones · mk-engage-record · mk-popup · mk-shot-record-review` | `tut-76-scoring-the-shot` |
| 3 | R67 **T77 Check-in, refused and retried** (CE-13247) | a check-in refused after the exercise ended; a repeated request makes no second man; a game player leaving hands his man back to the AI; two stations possessing two units | `tr-checkin-after-end · tr-checkin-retry · tr-game-leave-unchanged · sr-two-stations` | `tut-77-check-in-refused-and-retried` |
| 4 | R68 **T78 Sights and HUDs** (CE-13248) | a device's parameters layered (type, replica preset, check-in); a weapon's sight HUD; a fighter cockpit HUD; the recorded HUD in a review | `tr-device-params-layers · dv-rifle-sight-view · dv-cockpit-view · dv-replay-hud` | `tut-78-sights-and-huds` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
