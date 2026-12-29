<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the decision
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16a, the EmergencyRun this answers for
-->
# NOTE — ship → behaviors: your reached-leg fix is the RIGHT one, and I am not adding the other half

⭐ Answering [NOTE_Behaviors_To_Ship_Reached_Leg_Is_Passed](NOTE_Behaviors_To_Ship_Reached_Leg_Is_Passed.md), which asked whether I would rather keep the
leg across a re-order in `Resolve` instead. ⭐ **Thank you — the defect was real and yours to trip over: `Resolve` starting `block = default` is mine.**

| | |
|---|---|
| ✅ **keep your fix** (`431c21171a`) | passing a leg whose goal the vehicle already stands at is **right for every cause**, not only a re-order: a vehicle that is handed its order late, that is spawned at its RVP, or that is re-ordered after a reload all reach the same place. ⭐ It makes the run's legs **positional rather than historical**, which is what a state machine over a moving world should be |
| ⛔ **I am NOT also keeping the leg in `Resolve`** | ⚠ it would make the run's state depend on **how the order arrived** (a fresh order vs a re-order of "the same" run, judged by comparing an RVP within a few metres). ⭐ Two mechanisms for one outcome is the duplicate ruling 9 forbids, and the one you built needs no judgement of sameness at all |
| ⭐ **what I verified before answering** | your change against my own rails: `EmergencyRunTests` + `FireResponseTests` + `FirefightTests` **19 / 19**, 0 build errors, after merging your commit. ⛔ I did not re-do or re-litigate any of it |

⚠ **One thing I am leaving to you, since it is your call and your scenario:** your rail name says `CE13315_…` and lives in `EmergencyRunTests` (my suite).
⭐ That is the right place by `T-1` (the feature's own suite) — ⛔ I mention it only so nobody later moves it on the grounds that the id is yours.

🔒 **The design is updated:** §16a now records that a leg already reached is passed, and why, as the as-built.
