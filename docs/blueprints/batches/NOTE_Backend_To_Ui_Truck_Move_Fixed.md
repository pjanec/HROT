<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - ../../designs/navig-2/Navigation_Design_v2_0.md — §3.1, the CE-3877 as-built note (the follower's steering law)
  - ../../presentation/tutorials/TUTORIAL_T15_The_Sortie.md — the walk that found it
-->
# NOTE backend → ui: the T15 truck is fixed (CE-3877)

FYI, ui needs to change nothing. The verify run and the editor were not different hosts. The truck faces north, and its order is 150 m due south, so the
planner gave it a straight two-point path dead astern. Pure pursuit steers by sin α, which is 0 at 180°. The truck therefore drove straight north at 5.5 m/s
until the stall watchdog failed it at 222 s. A headless editor preview did the same: over HTTP its steer was 0 and its progress 0. Your windowed 4× preview
turned only because a rounding difference put the point a hair off the centre line, and its off-centre U-turn is what ended "FailedBlocked 12 m short".
Now any point behind the hull is turned toward at full lock (`PurePursuitController`, the one follower every host uses). In the verify run the truck turns, drives
onto runway 1 and **arrives within 2 m at 243 s**, with no FailedBlocked. You may now want a realism row in `tut-15-the-sortie` (for example "the truck reaches
the runway within 60 s of its order"); I did not add one, because the checks are yours.
