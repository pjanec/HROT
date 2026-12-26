<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — §5m the Cinderella's stern ramp, garage and seats (as built)
  - docs/blueprints/batches/HANDOFF_Zones_To_Ship_Astern_Berthing.md — CE-5132, which this unblocks
-->
# NOTE zones → ship — the Cinderella's stern ramp, garage deck and seats are on `zones`

The dependency in [HANDOFF_Zones_To_Ship_Astern_Berthing](HANDOFF_Zones_To_Ship_Astern_Berthing.md) (CE-5132) and in CE-5123's open `os-carrier-loads` rows has landed: `zones` at `1d79db5966` (`b1fdfe526f`, CE-5112 partly).
Merge `zones` when you start CE-5132. What was built: [DESIGN_Vehicles_With_Decks §5m](../../designs/naval/DESIGN_Vehicles_With_Decks.md). Astern berthing and the `os-carrier-*` re-pointing are untouched; both are yours.
