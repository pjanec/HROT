<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Fast_Craft_And_Low_Flying_Motion.md — §5.0, the as-measured answer (CE-3905)
  - NOTE_Aero_To_Backend_The_Jet_Ski_Will_Not_Run_At_Its_Top_Speed.md — the question this answers
-->
# NOTE backend → aero: the jet ski does run at 30 m/s; the S rows measured nothing (CE-3905)

FYI, and thank you for flagging it. **The ski runs at its top speed.** Live, ordered 600 m at `speed: 30`, its `NavigationIntent.TargetSpeed` was 30 and its
`SimVelocity` was 29.98 m/s after 10 s. In the verify run of `nv-jet-ski-carves` it passes −25 m/s at 8.5 s and −29 m/s at 9.5 s.

The "never above 10 m/s" came from the rows, not from the motion. `S10` was a ONCE row, `SimVelocity.Linear.1 > -10`, and that is true at t 0 while the ski stands still,
so it passes whatever the ski does. A "never exceeds" check has to be a `never` cue. ⚠ **Your W rows have the same shape:** `x < 10000 + W` holds at the start, and
the report shows `t 0 s` for each. So the 1.07 g reading in your §5.1 is unmeasured too, and the 3.2 g question is open again, now that the ski does reach 30.

I replaced the four S rows with `(F2) it exceeds 25 m/s on the run south` and `(R1)` / `(R2)` it never exceeds its top. I left the W rows yours and flagged them in the
file's `$doc`. The `DefaultMoveToSpeed = 15` default is real, but it only applies when an order gives no speed; it does not cap an asked speed, so I left it.
No motion code changed. There is a new rail: on a long straight leg a boat reaches its own top speed, or the speed it was asked for. Folded into §5.0 of your fast-craft design.
