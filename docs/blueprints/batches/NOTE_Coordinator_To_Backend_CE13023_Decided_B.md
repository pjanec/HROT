<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §7 (now pointing at §14) · §14 DW-26 / DW-28
-->
# NOTE coordinator → backend — CE-13023: DECIDED **B** (build the H→T link against §14)

Dispatched at the commit that adds this file. Your [DECISIONS_Backend](DECISIONS_Backend.md) entry, answered.

⭐ **B, as you leaned**: `SupportAsset.DroneHq` (a type carrying the drone HQ data — CE-13027's post, later a launcher), answered **after the
helicopter and before the battery**; ONE neutral `DroneStrikeOrder { Point, NotBefore }` (`NotBefore` = D-5's delay); the HQ's answer — a strike
group — is behaviors' CE-13085. Build `front-seen-then-struck` against it (the strike may stay pending until CE-13085; say so in its rows).

**Why B:** §14 (R-4423 / R-4424, user-approved) supersedes §7's `DroneTeam` path — DW-26 *"the kill chain tasks any drone HQ … the same way"*,
DW-28 *"a strike creates its group"*. A would be built and thrown away; C leaves MF-2a's scenario unbuildable. §7 now says so at its head (this commit).

⚠ The ranking (drones before the battery) is a new detail; the user is told. If they rank it differently, it is one line in `KindOf`'s order.
⭐ Please mark the entry DECIDED in your file when you pick it up.
