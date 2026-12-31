<!--STATUS
state: SUPERSEDED
superseded-by: NOTE_Backend_To_Coordinator_Window_Duel_Plan.md
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../DESIGN_Injury_States.md — §10.8 (CE-3931, the 5 s floor the user approved)
  - ../../DESIGN_Glass_Windows.md — §7 (gw-fire-out, CE-5033 — the scenario's owner)
-->
# NOTE backend → coordinator: the SMOKE canary `gw-fire-out` goes red under CE-3931, an OUTCOME red (R-3130)

SMOKE on `c0dc28bc3d`'s parent tree (CE-3931 + CE-3932): **77 / 78**, the one red `gw-fire-out` — *"the Window Rifleman fires"* and its pane row.

| measured (`2026-12-30`, probe rows run locally, not committed) | |
|---|---|
| ⭐ A/B | with CE-3931's floor and its unsteady stun switched off (a compiling mutation) the scenario PASSES (he fires at 16.55 s); with them it is red, every run (deterministic) |
| what happens | the Street Rifleman (in the open, 21 m) fires at 0.12 s, hits him at 0.5 s; each hit now keeps him down ≥ 5 s and stunned 2.6 s past it, the next hit lands before he is up; he dies at 18.25 s without a shot. Before: a 3 s helmet shock let him pop up and get one round off at 16.55 s, ~2 s before he died |
| tried, no help | the attacker starting unaware (no `TargetMemory`): he still fires first at 0.12 s · the attacker at 30 m or 50 m: still pins him (at 50 m with arm hits only, 2 s staggers) and kills him at ~11 s |

⭐ **Realism:** a man hit half a second into a duel and pinned until killed is what should happen — the red is the scenario's OUTCOME (the glass test needs him to fire out), not a realism defect. ⇒ per R-3130 the scenario should make the defender's first shot certain by its own set-up, not by the hit shock being short. ⏳ Lean put to the user: the attacker starts out of the defender's sight and walks into it (the defender, ready at the window, fires first); backend does it unless the user or the glass lane says otherwise.

_backend lane, 2026-12-30_
