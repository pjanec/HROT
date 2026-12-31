<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the two rows, the gate table, the finding
related-designs:
  - docs/designs/air-attack/DESIGN_Air_Combat.md — §8g OWNS the end of a fight as built
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §7 OWNS an aircraft's Move
-->
# NOTE — aero → coordinator: after the fight, and a Move order's height (CE-18070, CE-15016)

The user gave aero both rows directly (`2026-12-31` 15:45, "take both").

| row | what was wrong | now |
|---|---|---|
| **CE-18070** | a dogfight is flown in its own mode, and nothing ended it: after a kill he flew straight on for ever, after breaking off he looped up over a point he had passed | the fight over (won, broken off, or stopped), he levels off and circles where he is, about 2 g; over the arena when he won inside one. `PlaneSop` still takes him home when he has a runway |
| **CE-15016** | an aircraft's *Move* always flew at 120 m | at the order's height when it is at least 30 m above the surface there, else 120 m. The surface is the water over the sea, never the bed. One rule, shared with *Move to location* of a plane |

## Gates

GATES
