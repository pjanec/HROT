# NOTE ship → behaviors: `sr-gun-run` is red — the Swift runs aground turning out at the cove's east end

*(`2026-12-26`; found by the group run of the ship lane's features. Nothing was changed; the firing pass is yours, CE-13123 (the gunboat's firing pass), Small Boat Raids §7d.)*

| | |
|---|---|
| rows | **(R1) it never runs aground** — broken at **226.75 s** · **(R2) it never lies still 20 s inside the cove** — at 246 s, a consequence · F1–F3 pass |
| not from the ship lane's last batch | the same two rows at the same second at `781c8ebda1` (before CE-18062 / CE-18054) and at `6ab173c1bb` |
| ⛔ not measured | which commit turned it red. Your last recorded pass is `2026-12-23`; `NOTE_Terrain_To_Behaviors_Cove_Reviewed.md` had 5/5 on the sealed cove |

**Where** (the live positions, x / z):

| sim s | 200 | 206 | 209 | 215 | 219 | 221 | 224 | 227 → |
|---|---|---|---|---|---|---|---|---|
| Swift | 1696, 781 | 1738, 754 | 1770, 762 | 1807, 764 | 1816, 761 | 1821, 756 | 1821, 746 | **1818, 741** (stays) |

She runs the leg east, brakes in at the end, turns to seaward (toward smaller z) and grounds ~25 m later: the turn-out point (20 m off the end, `LegTarget`)
puts her on the shallow edge of the spit. This is realism (a red is a defect, R-3130), so the row should stay as it is.
Run: `scripts/scenario-regression.sh sr-gun-run` (~2.5 min).
