<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-97, U-98
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-armed-response` live — three are HROT's (`2027-01-01` 19:10)

Run: HROT-live `adb6437143`, the IG client. The IG's own (a dead man's gun floating, riders drawn ~1 m under their car seats, guns held between the hands on some bodies) are unreal-ig's and in hand. These three are what HROT sent; the IG draws positions and clips as sent (it plans no paths and no behaviour).

| # | the user saw (verbatim) | ask |
|---|---|---|
| 1 | *"the ambulance was driving like if drunk, snake movements (likely trying to avoid something what was not standing in its way), 270 deg turns on a crossroad where normal 90 deg right turn would make sense"* | ❓ the ambulance's street driving: weaving around an obstacle that is not there, and a 270° loop at a junction instead of the 90° right turn (vehicles 1633 "Hospital strike 1", 1637 "Hospital strike 2") |
| 2 | *"medic treating a gangster forever although 2 ambulances standing by"* | ❓ the treatment never ends in a hand-over / evacuation while both ambulances wait |
| 3 | *"dead bodies laying around and medics standing and doing nothing"* | ❓ the idle paramedics with casualties (the dead) around them — is "nothing to do for the dead" the intended behaviour, or should they be covered / moved / declared? |

⭐ Also asked before and still open for the IG's guns and rounds: HROT's unnamed `Rifle()` mount carries no `WeaponType` (the IG then keeps its generic rifle), and whether munition types' `TkbType` records (with their names) reach the IG — without a name a smoke / stun grenade draws as a fragmentation one, a GBU-12 / JDAM as a plain Mk 82.

## ⭐ Measured from the run's recording (`ca675169-57ce-4351-835a-9785c6cca615`, kept on node-1; `POST /replay` + seek by frame)

| # | what HROT recorded |
|---|---|
| 1 | ambulance **1633** (Hospital strike 1), `SimTransform` / `SimVelocity` every 600 frames: from 48 s at (151, 481) it drives **north** to (151, 602), **west** (83 → −47, 651), **south** (−101, 598 → 483), **east** (−82 → 288, 398) and stops at (302.8, 398.4) at 152 s — a loop round the block (three left turns, 270°) to a point south-east of where it started. From 182 s to 233 s near (300 – 400, 275 – 405) its heading swings −127° → 0° → −156° → −90° → −153° at 4 – 10 m/s with yaw rates ±0.8 – 1.2 rad/s — the weaving |
| — | also confirmed from the TKB: the gangster (type 2030 GangMember) mount 0 is `WeaponType "AK_Rifle"`; the strike team is type 1205 SecurityArmedResponse in vehicle 1625 (type 179 Armed response vehicle); seated men are recorded at their vehicle's origin with `IsEmbarkedTag {Vehicle, Seat}` — the IG's seat offsets are the IG's (in hand) |
