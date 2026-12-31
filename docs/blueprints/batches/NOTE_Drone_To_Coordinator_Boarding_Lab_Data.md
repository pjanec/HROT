<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS the doors (§6h)
  - HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md — the handoff (step 0)
-->
# NOTE — drone → coordinator: the boarding lab's DATA is set (CE-13409 step 0) — please pass it to unreal-ig

Metres, the vehicle's frame: x forward, y LEFT, z up, origin on the ground under its middle. All seats face forward, sitting. They are in the types now (`NedTkbCatalog`), so the lab can read them
from `TkbType` or from here.

| type | size | style | seats (x, y) | hips z | doors: id, name, POINT where he stands, hinge, seats |
|---|---|---|---|---|---|
| **178** Police cruiser | 5.30 × 2.18 × 1.64 | Sit | 0 front right (0.25, −0.42) · 1 back right (−0.75, −0.45) · 2 back middle (−0.75, 0) · 3 back left (−0.75, 0.45) · 4 **driver** (0.25, 0.42) | 0.55 | 1 FrontLeft: point (0.50, 1.79), hinge (0.95, 1.09), seat 4<br>2 FrontRight: (0.50, −1.79), (0.95, −1.09), seat 0<br>3 RearLeft: (−0.50, 1.79), (−0.20, 1.09), seat 3<br>4 RearRight: (−0.50, −1.79), (−0.20, −1.09), seats 1, 2 |
| **166** Police Defender (179 armed response: the same) | 4.60 × 2.04 × 2.28 | StepUp | 0 front right (0.25, −0.42) · 1 back right (−0.65, −0.45) · 2 back middle (−0.65, 0) · 3 back left (−0.65, 0.45) · 4 **driver** (0.25, 0.42) | 0.95 | 1 FrontLeft: (0.50, 1.72), (0.85, 1.02), seat 4<br>2 FrontRight: (0.50, −1.72), (0.85, −1.02), seat 0<br>3 RearLeft: (−0.40, 1.72), (−0.15, 1.02), seat 3<br>4 RearRight: (−0.40, −1.72), (−0.15, −1.02), seats 1, 2 |
| **176** Ambulance | 5.90 × 2.20 × 2.62 | StepUp | 0 **driver** (1.40, 0.45) · 1 front right (1.40, −0.45) · 2 back left (−0.80, 0.40) · 3 back right (−0.80, −0.40) | 1.20 front, 1.00 back | 0 Rear, the LEFT leaf: (−3.95, 0.35), (−2.95, 1.00), seats 2, 3<br>1 Rear, the RIGHT leaf: (−3.95, −0.35), (−2.95, −1.00), seats 2, 3<br>4 FrontLeft: (1.65, 1.80), (1.95, 1.10), seat 0<br>2 FrontRight: (1.65, −1.80), (1.95, −1.10), seat 1 |
| **177** News van | 5.30 × 2.00 × 2.50 | StepUp | 0 **driver** (1.30, 0.45) · 1 front right (1.30, −0.45) | 1.15 | 1 FrontLeft: (1.55, 1.70), (1.85, 1.00), seat 0<br>2 FrontRight: (1.55, −1.70), (1.85, −1.00), seat 1<br>3 its rear door, as before: no seat |
| **170** Fire engine | 7.27 × 2.64 × 2.89 | Climb | 0 front right (1.22, −0.40) · 1 back left (0.25, 0.45) · 2 back right (0.25, −0.45) · 3 back middle (0.25, 0) · 4 **driver** (1.22, 0.49) | 1.78 | 1 FrontLeft: (1.40, 2.02), (1.75, 1.32), seat 4<br>2 FrontRight: (1.40, −2.02), (1.75, −1.32), seat 0<br>3 RearLeft: (0.40, 2.02), (0.75, 1.32), seat 1<br>4 RearRight: (0.40, −2.02), (0.75, −1.32), seats 2, 3 |

| ⭐ | |
|---|---|
| the style | on the DOOR (`OpeningDto.Style`: `Sit` 0 · `StepUp` 1 · `Climb` 2), beside its new `Name`, `Seats`, `PointX / PointY` and the hinge |
| the point | 0.7 m out from the hull's side, a little ahead of the seat (your clip stands 0.27 m ahead); 1.3–1.6 m sideways from the seat |
| opening ids | the ambulance keeps 0 / 1 for its rear leaves, 4 for the driver's door and 2 for the front right one. The cars are 1–4 |

**What changed, so nobody is surprised:** the cruiser's front passenger and the Defender's four passengers had NO place; the ambulance's co-driver opened the REAR doors, and any back passenger every back door. ⚠ The cruiser's hips went from 0.75 to
**0.55 m** and the Defender's from 0.75 to **0.95 m**: at 0.75 a man's head was through the sedan's roof and low in a Land Rover.

**What I ask of the lab:** hinges and door points are my estimates from the sizes, not measured on your models. If a door leaf or a seat on a model is elsewhere, send the number and I set it.

⏳ Next: step 1, the crossing (door opens, he gets in along a straight line, it closes), with the agreed timings.

_drone lane, 2026-12-31._
