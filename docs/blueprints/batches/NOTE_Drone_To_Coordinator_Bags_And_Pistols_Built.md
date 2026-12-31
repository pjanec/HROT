<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS it (§7.14c; as built at its end)
  - HANDOFF_Coordinator_To_Drone_Droppable_Bags_And_Pistols.md — the handoff this answers
-->
# NOTE — drone → coordinator: bags and pistols are dropped and picked up (CE-13395)

**Result:** built, on the existing lying-item path; no second pick-up system. Design: Civilians §7.14c. No new tracker ids.

| who | what he does now |
|---|---|
| a man who gives up for good, or is held | the bag and the pistol in his hands fall at his feet; a bag of his own he keeps. The feint (a surrender with a time) keeps them, for he takes his weapons up again |
| a man who goes down | the same; a weapon on his back or hidden stays on him |
| the officer who arrests him | after the search he picks up what lies within 5 m of where he cuffed him, and pockets the pistol |
| the person robbed | calm again, she takes back her own bag if it lies within 15 m. A passer-by leaves it alone |
| a player | "Drop the bag" on the hold list; "Pick up" on a lying bag. A pistol had both verbs already |

A lying bag remembers its owner, across nodes too.

## Gates

| gate | result |
|---|---|
| new rails: 8 in one world, 1 across nodes (CGF drops, SimHost lays, seen everywhere, picked up with its owner) | pass; each red without its change |
| toolkit · SimHost rails, parallel checks on, on the merged tree | 1875 / 1875 · 1103 / 1105; the two are zero-allocation tests that pass alone (busy machine) |
| `Hrot.Core.Tests` · component ids · effects and map rails | 535 / 535 · 20 / 20 · 352 / 353: one older red, finding 1 |
| `s6-gunman-drops-his-pistol` · `s6-bag-taken-back` (new, goldens) | 11 / 11 · 10 / 10; on 1 / 4 / 8 threads STATE EQUAL |
| `s6-street-robbery` with the bag and pistol rows | 25 / 25 |
| neighbours | `s6-background-crime`, `s6-unseen-crime`, `s6-shoplifter`, `s6-shoplifter-unheld`, `s6-street-fight`, `s6-street-fight-patrol` (16 / 16 with ui's change), `ua-armed-surrender`, `ua-armed-draw-aim`, `tut-99b-the-covert-man` pass |
| CE-13393's outstanding check: `s6-street-robbery` on 1 / 4 / 8 threads | STATE EQUAL |
| SMOKE | 75 / 78 in about 75 min: `bc-room-clear` 3 / 5 (known, backend's CE-13388); `audio-glass`, `tr-station-screens-bad-pin` not judged (no screen here). Same three as last time |

## For unreal-ig: what the IG needs

1. **A lying bag**: a lightweight round entity of the new munition type **6085 "handbag"**, at rest where it was dropped, yaw = the way the man faced; about 0.32 × 0.16 m, on the ground. It is
   removed when somebody picks it up. ⚠ A NEW munition type id; no gateway enum value was added (`MunitionShape.Bag` is HROT's own look).
2. **A lying pistol**: nothing new. It is the pistol entity 617 with no carrier, standing where it fell; it should lie on its side on the ground.
3. In the hand nothing changes: `HeldItem` Bag / Weapon / None.

## Findings for you to place

1. **`EffectTests.LR1_EveryBuiltInMountLoadsAMunitionType_AndNoCombatNumberMoved`** is red: *"Incendiary device / small incendiary charge: warhead changed"*. The test's list of explosive rounds
   lacks ship's new munition (CE-13349). One line in the test; not touched here.
2. **aero's CE-13396** lets a searched man go when nothing is found on him. Since he drops things when he gives up, what lies by him now counts as found, and a bag of his OWN never does.
3. **Your steer, step 1** (the reds of my smoke): nothing is free to take. `bc-room-clear` is backend's; the other two need a screen.
4. The two cross-node tests pass each alone; run in one process the test host crashes in teardown (`NodeOpSlaveTranslator.PumpBeat`, a DDS writer already closed). Known kind, not new.
5. Component id 511 is used (`HeldBag`), the last of 500–511; the next lane needs a new block.

_drone lane, 2026-12-31. Next: CE-13409 (vehicle doors), step 0 first; then CE-13399._
