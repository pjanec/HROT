<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.2 the measurements, §4 the pieces they feed
-->
# NOTE drone → coordinator: S6 risks 4, 6 and 7 measured (CE-13377, `2026-12-31`)

Measured in the running editor, no code changed. The numbers: [design §5.2](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

| risk | answer |
|---|---|
| 4 · can two civilians fight | the blow works (5 health, down 3 s). Nobody starts one: an angry civilian looks only for police or soldiers. The man hit cowers and never hits back |
| 6 · a visible weapon, no shot | no reaction: a gunman walked past six civilians within a metre, then aimed at one from 2 m; fear stayed 0 |
| 7 · what a possessed civilian can do | walk, punch, aim and fire, get into a parked car and drive away. No mugging, no till, no petrol bomb (the incendiary is a placed device) |
| 7 · is he treated as an AI man | yes: they react to the shot or the blow, whoever made it. Stealing a car is not noticed by anybody |

**For you to decide**

| | my lean |
|---|---|
| ⚠ one punch turns a civilian HOSTILE for good. In a street fight both men become enemies of the police | a blow between two civilians is a disturbance, not a hostile act: he stays Neutral. I would build it in CE-13378; it changes `HostileActs`, which the riot also uses, so only for a civilian striking a civilian |
| the visible-weapon reaction has no row | one row: a weapon in view as a fifth source of fear. It also serves E4, E15, E16 and the human player |

CE-13378 (the street fight) waits for ui's CE-13375, as the handoff says.

⚠ Limits: one gunman type (a launcher, always in his hands) on one terrain; doors, dragging and picking up were read in the code, not run.

_drone lane_
