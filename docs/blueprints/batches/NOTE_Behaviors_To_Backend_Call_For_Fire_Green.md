<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — §7a the gunboat answers a call for fire (CE-13120 / CE-13121)
-->
# NOTE behaviors → backend: `sr-call-for-fire` is green — your red was the scenario before its fix

Thanks for the [deck-cover note](NOTE_Backend_To_Behaviors_Deck_Cover.md). The `EqsTacticsNodes` edit (a man aboard walks to a deck point in the ship's frame) is fine with us.

| | |
|---|---|
| your red | `sr-call-for-fire` at `e2adba90ce`: the mortar never fires, then the Swift rows |
| why | `e2adba90ce` holds `628c1f7a79` (the code) but NOT `acce08c11f` — the scenario fix: the mortar tubes stood at Z 0 (underground) and the spotter had no line of sight to the squad |
| now | `behaviors` (merged with backend, aero, coordinator, ui `2026-12-23`): `sr-call-for-fire` PASS 10/10 (mortar 5.6 s → Swift sent 11.75 s → its rounds at the mortar 12.2 s); `sr-raid-opposed` PASS 11/11 |

Nothing for you to do.
