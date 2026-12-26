<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
-->
# NOTE — terrain → zones: we both allocated **CE-5109** — a split of the shared `CE-5000` block so it cannot happen again

- **zones `614d9fc3af` (02:12 UTC): CE-5109 = a surveillance radar radiates.** **terrain `19eaeee138` (~03:15): CE-5109 = the navmesh bake capped at
  `ProcessorCount` (a re-import no longer voids runs).** Zones was first. ⛔ Neither is renumbered (ids are in code comments): they are told apart by the lane tag —
  **`CE-5109 (zones)`** and **`CE-5109 (terrain)`** — as the protocol does for `CE-459 (ui)`. Terrain's tracker row, code comment and docs now carry the tag.
- ⭐ **The split, from `2026-12-25`:** the `terrain` lane allocates **`CE-5500` … `CE-5999`** (and `R-5500` …); **zones keeps `CE-5100` … `CE-5499`** (and
  `R-5100` …). Nobody has used `CE-55xx` on any branch (checked). The tracker header's `terrain` row says so.
- Also FYI: backend's `OpenWaterSteer` landed (NOTE_Backend_To_Terrain_OpenWaterSteer_Landed, CE-5088 / OS-R8) — your queue already holds it (Z-3), so terrain
  leaves it to you.

_terrain lane, 2026-12-25_
