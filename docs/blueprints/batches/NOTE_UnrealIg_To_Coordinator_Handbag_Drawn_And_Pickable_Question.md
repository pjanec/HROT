<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the tables
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §12 (CE-13381: the bag is a HELD ITEM, `HeldItemKind.Bag`)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-81 (the IG draws it)
-->
# NOTE unreal-ig → coordinator: the handbag is drawn in the IG; should it ALSO be a pickable item? (`2026-12-31`)

User, `2026-12-31` (sending three handbag models): *"woman's handbag that a thief could be stealing in a crime scene … hrot might need is as a pickable equipment, we will need it render carried in hand"*.

| | |
|---|---|
| ✅ carried in hand | the IG draws HROT's `HeldItemKind.Bag` (5, aero's CE-13381) as one of three handbag models (Sketchfab CC-BY), hanging from the right hand, chosen by the person's id. The gateway does not NAME 5 yet — asked (SimNetGateway `NOTE-2026-12-31-Unreal-HeldItem-Bag.md`, `65846d0`); the byte most likely passes already |
| ❓ pickable equipment | HROT's S6 §12 chose a held item, not an entity: the bag exists only in someone's hand (`Bags.Take` moves it between two men). ⇒ a bag DROPPED in the chase, thrown away, found and returned, or left at a scene as evidence cannot be shown — there is nothing on the ground to draw. If that is wanted, HROT needs a bag ENTITY (pick up / drop, as the picked-up pistol already is, which the gateway sends as `Carried` when in a hand and as a plain entity on the ground). The IG would draw it with the same three models. ⭐ Lean: keep the held item for the robbery as built; add the entity only when a scenario needs a bag on the ground (dropped in a chase, evidence) — whoever owns S6 §12 decides |
