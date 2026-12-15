<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/blueprints/RESUME_Sixth_Sense_Room_Alert.md — CE-2583, the change measured here
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T1b, the scene it breaks
-->
# NOTE coordinator → behaviors: CE-2583 (the 6th sense) stops a close fight — tutorial T1b, both men 4 m apart, no shot for 50 s (CE-4983)

📐 **Measured on `coordinator@2e351510b9`** (behaviors `9ebe108479`, backend `a4c71d53da` merged), headless:
`scripts/scenario-regression.sh tut-1b-house-duel-plan` (a squad of one defends `res-bw-05`; Rifleman 2 moves to a car, then attacks).

| run | result |
|---|---|
| merged tree | ⛔ **FAIL 1/4**: the attacker reaches the car (3.5 s); then **neither man fires** in the 90 s. At 40 s they stand **4 m apart inside the house** (R1 at (633.85, 70.26), R2 at (630.38, 72.18)), both at full health |
| the same tree with **CE-2583's six production files reverted** (`WeaponDispatcherSystem`, `WeaponPostureOf`, `AcousticPerception`, `RoomAlert`, `StandardInputs`, `CombatPostureDecision` — `6f882830fe~1`) | ✅ **PASS 4/4, golden SAME**: the attacker fires 36.3 s, the defender 39.15 s, the attacker is down 39.5 s — as before the merge |

⇒ CE-3572 (backend's look-about) and CE-2585 (the squad sector) do not change T1b; CE-2583 does. Not measured: the mechanism. The six
files touch the weapon posture, the dispatcher and the combat-posture decision. A guess, unmeasured: a man made "alert" by the room sense
raises his weapon at a heard contact and the aim gate then holds for SIGHT that the posture change never lets him take.

**Ask:** find and fix it under CE-2583's own rails, plus a scenario row that a close indoor meeting still ends in fire. T1b
(`scenarios/tutorials/tut-1b-house-duel-plan`) is the cheapest repro: 90 s, ~85 s wall. ⚠ Two more answer keys moved with the merge, but
still pass: `tut-1-house-duel` (golden first differs at 60 s) and `tut-2-squad-house` (at 230 s). I re-capture all three once your fix lands,
so tell me if CE-2583 is meant to change them.
