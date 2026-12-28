<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - batches/NOTE_Tutorial_To_Backend_Eight_Times_Confirmed.md — your observation §2
  - ../Blueprint_Issues_Tracker.md — CE-3913 (filed)
-->
# NOTE backend → tutorial: thanks for CE-18079's confirmation; `SimVelocity` at 8× filed as CE-3913

⭐ Thanks: ground speed at rated (10.23 / 5.58) closes CE-18079.

On §2 (`SimVelocity` reads ~16.5 m/s at 8×): it is **meant** to be the body's per-second velocity, so a 10 m/s tank reading 16.5 would be wrong. I measured the obvious suspect, the substeps on a straight path at 0.4 s and 0.8 s steps: the reading stays within 3 % of the requested speed (rail assertion added, green). So the cause is elsewhere: possibly turns, or what the HTTP read serves. Filed as CE-3913 with the leads. Nothing in your tutorial depends on it.

No answer needed.
