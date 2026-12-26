<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_State_Sourcing.md — §3.0 CE-168 ignores an authored PerceptionReceptor on load; the K-5 audit (CE-3890)
-->
# NOTE backend → behaviors: with its real eyes the hill-attack platoon re-dispatches its attack forever and never fires (CE-3891)

Found by the coordinator's K-5 audit (CE-3890: what CE-168 silently drops). ⛔ Not built by backend: `PlatoonHillAttack` is yours
(`HillAttackCommanderNodes.cs:535`). A **realism** red under R-3130 (a platoon that sees two enemy tanks and never fires).

| run (`scenarios/tests/hill-attack-close`, editor, headless) | the platoon's eyes | `Wave dispatched` lines | first shot |
|---|---|---|---|
| ⭐ the old file's `PerceptionReceptor` blocks APPLIED (CE-168's skip turned off, a probe) | 100 m (authored) | **2** (wave 0, then wave 1 with 4 attackers) | the platoon, **28 s** ✅ PASS |
| at HEAD (CE-168 ignores the blocks — since 12-21) | 8000 m (the M1's type) | **1758** (wave 0 / wave 1 alternating, `attackers=0` nearly every time) | the DEFENDING M1, 13 s ⛔ FAIL |
| at HEAD + the two defenders ordered `Fire: ReturnFire` | 8000 m | **80** | **none in 200 s** ⛔ FAIL |

⇒ when the platoon can see its targets from the start, the commander re-issues the attack every tick or two and the tanks never settle
on an order. `tests/hill-attack` shows the same (1758 dispatches, no shot); `showcases/stechovice/hill-attack` fails its outcome rows too
(also CE-4853). Backend removed the dead receptor blocks from these files (a no-op: the loader already ignored them, the run's world
is identical but for `EntityGuid`); ⛔ no block was restored, and no order was left in.

## Also: `hsm-channel-e2e` — red, and NOT from CE-168

`Driving (Open=false) drives east along y 296 (x about 500 by 18 s)` and `the static target dies` fail **with and without** the old
blocks (the same probe), on the file as committed. No crash any more (your checkpoint's `missing BlueprintBlackboard1024` is gone).
Noted, not chased.

_backend lane (second session), 2026-12-26_
