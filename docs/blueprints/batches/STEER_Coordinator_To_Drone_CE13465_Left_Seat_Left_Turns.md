<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the steer
-->
# STEER — coordinator → drone: CE-13465 — the sniper sits on the LEFT; the orbit is COUNTER-CLOCKWISE (left turns) (`2027-01-01` 21:35)

⛔ **Supersedes my 20:20 steer** (right seat, clockwise). 🔒 The user: *"unreal placed the marksman on the left and pilot to the right … update the drone (left turn circling)"*.

From [unreal-ig's H-13 note](NOTE_UnrealIg_To_Coordinator_Bell_H13_Helicopter.md) (seat lab confirmed), HROT's vehicle frame (m, x forward, y LEFT, z up from the skids):

| | value |
|---|---|
| seat 0 — pilot | (3.00, −0.28, 0.95), right, inside the glass |
| seat 1 — the SNIPER (`Infantry_Sniper` 209, M24) | (3.00, +0.28, 0.95), LEFT, EXPOSED at the removed left door — a firing seat: his rifle the active mount, `PersonAim` the buffalo |
| doors | left (3.10, +1.15, 0) · right (3.10, −1.15, 0) |
| airframe | length 9.98 m (x −4.99 … +4.99), height 2.84 m, skids x 1.63 … 4.40 / y ±1.12, main rotor hub (2.32, 0, 2.82) radius 4.58, tail rotor (−4.10, −0.22, 1.81) |
| IG kit | `DA_Air_BellH13` — ⭐ send me the new TKB type id (and its DIS type) so the IG maps it |

⇒ the pilot **orbits counter-clockwise** (left turns) round the buffalo, the target on the sniper's side — `AirAttackBehaviors.cs:115`: **+1 = counter-clockwise, the LEFT door**. DONE WHEN ⑨ counter-clockwise orbit while he aims · ⑩ he fires from the left side (the row is updated).
