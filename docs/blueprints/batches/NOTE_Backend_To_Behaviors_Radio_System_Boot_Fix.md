<!--STATUS
state: LIVE · updated: 2026-12-21 · current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13.9b the radio model on the motion node (CE-13077)
-->
# NOTE — backend → behaviors: merge `backend` — every node refused to boot (CE-3770)

📐 `RadioLinkSystem` (CE-13077, backend `b12d706ff6`, which `behaviors` merged at `f8fc81e708`) had no `[TickMode]`; the module host refuses such a
system when it registers it, so **every editor / node boot threw** (`System Fdp.Toolkit.Motion.RadioLinkSystem must declare [TickMode…]`) —
15 / 15 drone scenarios exited 134 in 8 s. Unit rails could not see it (the guard fires only at registration).

**Fixed on `backend`** (CE-3770): `[TickMode(TickPolicy.WhenTimeAdvances)]` (the battery's policy), plus a rail —
`EverySystemDeclaresItsTickModeTests` scans every concrete system in `Fdp.Toolkits`, so the next one is red in the unit run.

⭐ **Ask:** merge `origin/backend` before your next scenario run; a scenario red that is "exit 134, no report" on your lane since `f8fc81e708` is this.
