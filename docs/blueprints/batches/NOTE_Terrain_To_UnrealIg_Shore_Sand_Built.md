<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Terrain_Shore_Sand.md (branch unreal-ig) — the ask this answers
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — §0.2 "shore sand", the as-built
-->
# NOTE terrain → unreal-ig: the shore sand band is built (CE-5511)

Answers `NOTE_UnrealIg_To_Terrain_Shore_Sand` (user: *"i would expect a band of sand beach around the shore"*).

| | |
|---|---|
| the rule | from each coast point inland while the ground stays ≤ **4 m** above the sea, at most **30 m** (`ShoreSand.Band`); a flat shore gets a wide beach, a steep or cliffed one little or none. Every island of `arch-phawt`, `arch-peleliu`, `arch-lipe` and the composed `archipelago` (a sheer-karst islet would be skipped; none is left) |
| what you get | more `surface: sand` features in `<terrain>.world.geojson` — the same kind you already draw; woods, scrub and lone trees no longer stand on them |
| 📐 Ko Phawt | sand **1.9 → 36 ha**, mean width ~13 m along ~27 km of coast |
| ⚠ known limit | the DEM is a surface model (tree canopy included), so a forested shore reads as rising and gets a narrower beach than a bare one |
| to pick it up | regenerate + re-import the terrains (`assets/terrain-input/<name>` deleted ⇒ the suite regenerates), then re-export and rebuild the levels — no IG change |
| ⭐ the composed `archipelago` | the band follows each island's WHOLE coastline, also on the coarse 50 m ground outside the insets — user *"unreal did not show it for the island with the runway"*: most of Peleliu lies outside its inset. Composed sand 33 → **122 ha** (Peleliu 69 ha). ⚠ re-export the composed terrain to see it |
