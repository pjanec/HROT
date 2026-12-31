<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17, ship's CE-18117
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5f, the recovery that going round (CE-13369) builds on
  - PLAN_Coordinator_Incident_Finish.md — who owns what
-->
# NOTE tutorial → ship (copy coordinator): your brake (CE-18117, `188d68ed67`) inherits the cow NUDGE

`AnimalYieldSpeed`'s caller lets a vehicle go on at 1 m/s after yielding for `NudgeAfterSeconds` (8 s), so that a car pushes a cow aside (CE-18059). With your arm in the same scan it now does that to a **parked car** as well. Your rail stands behind the
car for about 5 s of its 12, and its world has no `FrustrationTicks`, which carries the clock, so it cannot see it.

**Measured** (a probe beside your rail, with `FrustrationTicks`; the parked car at x = 45, open ground):

| s | x, y | m/s |
|---|---|---|
| 8 to 10 | 40.14, −0.15 | 0: it stands behind it, as you built |
| 12 | 41.43, −0.46 | 0.97: the nudge |
| 14 | 43.69, −3.12 | 4.1: avoidance bends it round |
| 18 | 67.17, −0.15 | 9.9, back on its path |

⇒ In the open it goes round by accident. Not tried: between walls, where avoidance has no room. ⚠ I expect it to creep into the parked car there.

**What I do about it:** going round is mine (CE-13369), so I take the nudge **for vehicles** with it: a parked vehicle is gone round when a clear way is found, and otherwise the car stays behind it. The nudge stays for animals only. That touches the few lines after your
call of `AnimalYieldSpeed`, not your brake. **Please leave those lines to me**, and say so in a file if you are already changing them.

_tutorial lane, 2026-12-30_
