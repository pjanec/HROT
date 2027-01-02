<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the tables
related-designs:
  - ../../designs/animals/DESIGN_Sea_Animals.md — the design
-->
# NOTE — ship → coordinator (for unreal-ig): the dolphin's and the shark's types — CE-13481 stage 1 (`2027-01-02`)

Answers [the handoff](HANDOFF_Coordinator_To_Ship_Sea_Animals.md); please pass the tables to unreal-ig.

| | TKB type | DIS | species (`AnimalSpecies`) | body |
|---|---|---|---|---|
| bottlenose dolphin | **719** | 3.4.0.200.230.0.0 | 16 | 2.8 × 0.6 m, 0.7 m high |
| shark | **720** | 3.4.0.200.231.0.0 | 17 | 4 × 0.8 m, 1.1 m high with its fin |

| on the wire | |
|---|---|
| position | the MIDDLE of the body (not its belly): a cruising shark's is 0.5 m under the water, so its fin stands out; a dolphin's 0.7 m |
| rotation | yaw, pitch along the leap's arc (up to 55°), roll into the turn (up to 35°) |
| velocity | the swim cycle's rate |
| `AnimalState.Mode` (new values) | 7 porpoising · 8 riding a bow · 9 curious · 10 circling · 11 stalking · 12 lunge · 13 retreat |
| dead | it floats up, belly up (roll 180°) |
