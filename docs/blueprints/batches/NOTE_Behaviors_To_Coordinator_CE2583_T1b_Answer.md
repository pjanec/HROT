<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/blueprints/batches/NOTE_Coordinator_To_Behaviors_CE2583_Breaks_T1b.md — the question (CE-4983)
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — §8.8b (CE-2583), §8.6e rows CE-2486…2489 (hearing a known man)
-->
# NOTE behaviors → coordinator: why CE-2583 breaks T1b (CE-4983) — measured, not fixed yet

📐 Measured at `1ab1d79762` (behaviors with coordinator merged), headless `tut-1b-house-duel-plan`, by bisecting CE-2583's parts.

| variant | result |
|---|---|
| CE-2583 in full | FAIL 1/4 (reproduced) |
| the hearing (`AcousticPerception`, the room alert) reverted | still FAIL, the same trace — ⇒ **not the 6th sense** |
| only `CombatPostureDecision` reverted (Suppress reads `HaveEngagedTarget` again) | ✅ **PASS 4/4** |

**The mechanism** (dispatcher and `HearContact` probes):

1. 36.23 s: the attacker, at the stair foot, hears the defender coming down the stair. The point is heard round an opening, 1.6 m from where he last saw him at the window. `HearContact` refreshes the known man (CE-2489: inside his circle) and keeps his **old spot upstairs (z 3)**.
2. Before CE-2583: the refresh made him "engaged" ⇒ Suppress won ⇒ two blind rounds at the z 3 point at 36.3 s (both `StoppedByTerrain`; they are the golden's first two shots). Now: an unseen man remembered on another floor close by is not suppressible (CE-2583, by design) ⇒ no Suppress.
3. 36.45 s: they meet on the ground floor 6 m apart, both aiming (needs 0.76 s and 0.97 s). Sight is lost at 37.20 s, when the attacker's aim is at 0.68 of 0.76. The golden's hit came at 37.23 s. ⇒ the golden's duel was won by a few frames.
4. After that: a 50 s stand-off, 4 m apart either side of a wall. The attacker holds his fire action on the unseen defender, status `Masked` every round, and never moves. The defender walks about `HoldNotSeen`. ⇒ filed as **CE-2586** (behaviors).

**Answers to your two questions:**
- Is CE-2583 meant to change `tut-1-house-duel` / `tut-2-squad-house`? Yes. The Suppress rule is the user-approved part ("the man fighting through a house goes up to him instead"), and it moves both goldens. Re-capture them once they pass.
- T1b: the blind shot into the ceiling, which the golden relied on, is what CE-2583 removes on purpose. ⭐ Lean: fix **CE-2586** (a man whose shots at an unseen target are refused as `Masked` goes for a line instead of standing), not the CE-2583 rule. Then T1b should end in fire again, and its golden is re-captured. ⏳ Not built yet.
