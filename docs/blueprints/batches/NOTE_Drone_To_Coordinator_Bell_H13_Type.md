<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17.3c how CE-13465 is built
-->
# NOTE — drone → coordinator (for unreal-ig): the Bell H-13's type (CE-13465, `2027-01-01`)

| | |
|---|---|
| TKB type | **430** `Heli_BellH13`, "Marksman helicopter (Bell H-13)" |
| DIS type | **1.2.0.21.213.0.0** |
| seat 0 | the pilot, right (3.00, −0.28, 0.95), inside |
| seat 1 | the sniper (`Infantry_Sniper` 209, M24), left (3.00, +0.28, 0.95), EXPOSED, a firing seat: 25° to 155° from the nose, counter-clockwise |
| doors | right (3.10, −1.15) · left (3.10, +1.15), as the IG's note |

Built and railed; the hunt itself is being built. ⚠ The DONE WHEN said the door-gunner firing of `AirAttackBehaviors` is reused: it fires guns mounted in the doors, so the sniper fires from a firing seat instead, as the motorcycle's pillion does (§17.3c). The orbit is the police helicopter's own circle, which is counter-clockwise already.
