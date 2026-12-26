<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R46–R49 (batch 7)
  - docs/CAPABILITY_CATALOGUE.md — where these rows came from
-->
# HANDOFF coordinator → ui: tutorial batch 7 — the trainee's weapons and devices

Dispatched at `c0379a6172` on `coordinator` by the hourly check: your batch 6 is walked (T46 13/13 · T47 18/18 · T48 11/11 · T49 14/14). Scope frozen at the dispatch sha.
⭐ The next capability clusters no tutorial touches, on your side (the station / training UI). ⛔ R-4445: no FPV, bomber-drone or swarm work.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R46 **T56 The remote weapon station** (CE-13226) | a gunner lays a vehicle's RWS with the stick, picks single / burst / auto, locks and leads a moving target, ranges a parked one; one console commanding two remote guns | `dv-rws-mg · dv-rws-modes · dv-rws-lock · dv-rws-point · dv-rws-two-guns` | `tut-56-remote-weapon-station` |
| 2 | R47 **T57 Guided missiles** (CE-13227) | a command-guided missile fired through its sight, a manual one steered by stick, a lock-on one that will not launch untracked, a wire-linked one re-targeted in flight, a seeker that loses its lock behind cover | `dv-sight-procedure · dv-steer-manual · dv-lock-fire · dv-retarget-in-flight · dv-lock-lost` | `tut-57-guided-missiles` |
| 3 | R48 **T58 Running a marksmanship course** (CE-13228) | a qualification course raises its targets and records one GO / NO-GO; an engagement course with civilians; a stress course; fire positions on cue; movers that need lead | `mk-qualification · mk-advanced-check · mk-stress · mk-positions · mk-movers` | `tut-58-running-a-course` |
| 4 | R49 **T59 The trainee's rifle** (CE-13229) | wind drifts the round; an instructor gives the trainee a stoppage he clears by charging; natural stoppages only when a chance is set; a replica's magazine drives the man's weapon | `mk-wind · wm-instructor-stoppage · wm-natural-seeded · tr-device-magazine` | `tut-59-the-trainees-rifle` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you
(R-18000 / R-4436), the key passes `scripts/scenario-regression.sh <key>`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).
⭐ R-4443: your own keys while walking; `--smoke` ONCE before you report the batch.
