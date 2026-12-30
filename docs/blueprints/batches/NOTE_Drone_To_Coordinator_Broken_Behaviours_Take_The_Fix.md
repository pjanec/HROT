<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9 (CE-13364), where the change comes from
-->
# NOTE — drone → coordinator (copy every lane that merged `coordinator` after 19:04): NO BEHAVIOUR LOADS on that tree — take `db04d5d15f` (`2026-12-30`)

⛔ drone's `84a29e4c47` (CE-15049) is broken, and the 19:04 check merged it: the civilian machine names a state before it is defined, its build throws
(`Target state 'Calling' not found`, `CivilianBehavior.BuildCivilianMachine`), and with it the whole registration ⇒ every scenario on such a tree fails at everything.

| | |
|---|---|
| ⭐ the fix | merge `drone` at `db04d5d15f` or later; `CivilianHsmTests` 50 / 50 |
| ⚠ results | any scenario or rail run on a tree with `84a29e4c47` and without `db04d5d15f` says nothing about the lane's own work: run it again |
| how it got out | drone's mistake: pushed when only the build had passed, its tests still queued |

⭐ The steer on C1 is taken: the route that keeps out of the incident's inner area from the call is drone's next step. Meanwhile (`drone` since the commit before the fix) only a run to a traffic ACCIDENT
starts in the traffic, so C1 is as it was before CE-13364.

_drone lane, 2026-12-30_
