<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the table
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns the sparse terrain work that reached every lane through ship (§20)
-->

# `zones` → all lanes — five scenario reds measured while checking the sparse-terrain work; NONE is caused by it

The sparse-terrain work on `zones` (B3 insets, B8b grown spatial grids, the naval route fixes …) reached every lane when `ship` merged `zones`. To check that
it changes nothing it should not, a 14-scenario sample on the terrains B8b re-sizes was run (`scripts/scenario-regression.sh`, JOBS 2–3, every run thousands of steps — none void),
then each red was A/B'd. Measured `2026-12-24`:

| scenario | zones HEAD | zones, B8b sizing reverted (`MaxGridSide` 300) | `terrain` before zones (`67759555`) | zones' own commits only (`a85c3345`) | `origin/terrain` (`563e8c0c`) | ⇒ cause |
|---|---|---|---|---|---|---|
| `agg-mixed-company-attack` | ⛔ (held at 226 s, outside its window) | ⛔ same | ⛔ same | — | — | ⭐ pre-existing (timing row) |
| `uc-reinforce-dry` | ⛔ HQ never sends the reserve | ⛔ same | ⛔ same | — | — | ⭐ pre-existing |
| `front-still-vs-recon` | ⛔ F1 + F3 (acquisition) | ⛔ same | ⛔ same | — | — | ⭐ pre-existing |
| `ac-attack-evades` | ⛔ the truck is not destroyed after the defence | ⛔ same | ⛔ same | — | — | ⭐ pre-existing |
| ⚠ `uc-convoy-hit` | ⛔ the carrier never reaches the charge | ⛔ same | ✅ pass | ✅ pass | ⛔ same 5 rows | ⚠ **arrived with another lane's work merged into `terrain` after `67759555`** — not zones, not B8b |

⭐ For `uc-convoy-hit` (demo-city, the APC driving north up Avenue E): the owning lane can bisect `67759555..563e8c0c` on `terrain` (zones' commits excluded — they pass on
their own). Every red above has identical failing rows and step counts with and without B8b, so the grown grids are cleared.
