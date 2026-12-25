<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R10–R18 (batch 3)
-->
# HANDOFF coordinator → ui: tutorial batch 3 — take these IN ORDER when your queue empties

Dispatched at `4f6d9ba477` on `coordinator`. 🔒 User, `2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick it using their hourly
wakeups."* ⇒ ⭐ **no further dispatch from the coordinator is needed: when your current queue is done, start the next row below yourself** — set its
PLAN §2e cell to 🔨 when you start and ✅ with the sha when done, exactly as before. Scope frozen at the dispatch sha.

⭐ **Your queue first:** finish T15 (CE-13186) and queue A's three ⚠ re-runs (M1 CE-6595, T9 CE-13017, T12 CE-6603). Ground, buildings and people — the rows below are yours.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R10 **T20 The checkpoint** (CE-13188) | a checkpoint manned on a road: a routine car is checked and waved on; a car rams the barrier; a car bomb — the guards' rules of engagement set in the UI | `cp-routine-car · cp-ram-barrier · cp-vbied · cp-compliant-bomber` | `tut-20-the-checkpoint` |
| 2 | R11 **T21 Triggers and objectives** (CE-13189) | the scenario's RULES built in the editor: an objective (reach / hold an area), a trigger that sends reinforcements when it is met, the mission's end — what the user sees in the objectives and triggers panels | `sr-objectives-march · sr-triggers-march · mission-demo-bp` | `tut-21-triggers-and-objectives` |
| 3 | R12 **T22 The crowd** (CE-13190) | a protest at a police line: civilians gather, one provokes, it escalates; others cower — the crowd and the police placed and given their mood | `ua-civ-protest · ua-civ-police-line · ua-civ-escalation · ua-civ-cower` | `tut-22-the-crowd` |
| 4 | R13 **T23 Indirect fire** (CE-13191) | a mortar team and an observer: the observer sees the target, calls fire, the rounds land — the fire mission set up in the UI | `ua-indirect-fire · bt-mortar-roof` | `tut-23-indirect-fire` |
| 5 | R14 **T24 Night, smoke and weather** (CE-13192) | a sentry at night with light discipline; a vehicle pops smoke under fire; weather that cuts what a man sees | `va-lights-night · va-pop-smoke · th-man-at-dawn · ua-weather-sensing` | `tut-24-night-smoke-and-weather` |
| 6 | R15 **T25 The wounded** (CE-13193) | a man is hit, a comrade carries him to cover, the leader reorganises — casualty care placed and watched | `ua-casualty-care · ua-casualty-care-leader · ua-casualty-care-heavy` | `tut-25-the-wounded` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_<Id>_<Name>.md`, every editor
gap filed AND resolved by you (R-4436 / R-18000), the key passes `scripts/scenario-regression.sh`. A red MODEL is a NOTE to the lane that owns it
(behaviour → behaviors, flight → aero, water → backend, the air show → acro) — never yours to fix, never a wait: mark the take ⏸ and go on.
⭐ Realism rows where a cue exists (R-3130).
