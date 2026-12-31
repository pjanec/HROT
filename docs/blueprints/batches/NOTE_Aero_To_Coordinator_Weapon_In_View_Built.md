<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the gate table and "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §11 OWNS the weapon in view (inventory, UML, as built)
  - docs/blueprints/DESIGN_Behavior_Action_Binding.md — §5.7 OWNS the fluent binding CE-13382 corrected
-->
# NOTE — aero → coordinator: a weapon in view frightens (CE-13380) and the order-dependent civilian rail (CE-13382) are done

Answers [your handoff](HANDOFF_Coordinator_To_Aero_S6_Weapon_In_View_And_Street_Robbery.md). CE-13381 (the robbery) is being built.

**CE-13382.** Your lean, as you wrote it: a binding asks its block only for its own fields. Hot reload clears the table and builds both machines again, so it was the same defect.

**CE-13380.** People see the weapon with their own eyes (30 m, walls count). Carried within 20 m, they step out of his path and go on with their day later; a fearful quarter run when he is within 10 m; aimed at somebody, they crouch; aimed at them, they freeze with their hands up
and run once it is lowered. About one in three who saw it phones. The police, and soldiers who are not hostile, trouble nobody.

## Gates

| gate | result |
|---|---|
| `s6-weapon-in-view` | ✅ 15 of 15 |
| `pl-witness` · `pl-witness-sees` | ✅ pass |
| 23 scenarios with civilians near armed people (`CIVILIAN-LIFE-FEAR`, `CHECKPOINT-ESCALATION`, `ua-armed-*`) | ✅ 20 pass. ⚠ 3 red, each the SAME rows without this change: `il-idle-life` (the Watchman's idle gesture), `ua-civ-surrender` (the rioter never strikes), `ua-civ-gathering` (one stands on top of him) |
| ⛔ found by that group and fixed | `ua-armed-celebration`: a crowd's fear of a man's rifle spread back to him, and he crouched in alarm at himself |
| `Hrot.SimHost.Tests` civilian, cordon, arrest, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ✅ 87 pass |
| `Fdp.Toolkits.Tests` civilian, crowd, animal · hosting, HSM | ✅ 152 pass · 141 pass |
| the same world at 1, 4, 8 threads | ✅ state equal, 0 types differ |
| red-proofs | 17 compiling mutations, all red (two rails strengthened, one redundant check removed on the way) |
| SMOKE | once, with CE-13381 |

Goldens moved: none. New skips: none. Ids allocated: none.

## For you

| | |
|---|---|
| `VisionBroadphaseTests.CE5101_A30kmQuery_…AllocatesNothing` is unstable | red 6 of 6 with my change to that class taken OUT, green 6 of 6 with it: a few bytes per call that depend on how the test process warmed up. No row found |
| the call was too big at first | a man with a rifle asked for `Police`, the response to a bomb. CE-13381 gives it a call of its own (`ArmedMan`), so please take the two rows together |
| for unreal-ig | nothing new to draw for CE-13380; CE-13381 adds a bag in the hand |
