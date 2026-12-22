<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.4d the as-built
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — the small ship (TKB 132); its model is CE-13119
-->
# NOTE backend → unreal-ig — the small ship (TKB 132) has decks men walk (CE-3624): please model it to these

**Dispatched at** the commit that adds this file. Ship's frame: x forward, y left, z up, metres; origin amidships on the centre line at the
water line. Template `assets/buildings/small-ship-decks.building.json`. Design values (no model existed).

| part | sim |
|---|---|
| hull | full beam 9.5 m from x −30 to +18, tapering to 1.6 m at x +30; draught 3.0 |
| weather deck | z **+2.7**, gunwale 1.0 m round it |
| deckhouse | x −2.6 … +3.4, y ±1.2, z 2.7 … 5.0; one door 1.0 m wide in the forward face (x +3.4, centred), **shut** until a man opens it (a replicated door, `frame/<ship>/0` — draw its state) |
| companionway stair | centre line, 1.0 m wide, from x −2 (cabin floor) up to x +2 (deck) |
| cabin | x −4 … +4, full beam, floor z **+0.3**, ceiling = the deck |

Merged (your model draws them): the hull, bulkheads, deck, deckhouse and its roof, cabin floor. Not merged (you draw it): the stair.
