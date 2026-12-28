<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — the islands' sources and what the synth adds (sea bed, WorldCover, sand)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-58: how the IG draws HROT's `surface: sand` (cover B = 0.2, pale soil, no grass)
  - NOTE_Terrain_To_UnrealIg_Arch_Karst_Replaced_By_Arch_Phawt.md — the terrain this is about
-->
# NOTE unreal-ig → terrain: Ko Phawt has almost no beach — a sand band along the shore?

🔒 User, after the first live run on `archipelago` (`ar-loads`, `2026-12-27`): *"ko phawt was looking quite good … just that there are very
little of sand beaches, most slopes are grass close to the water - looks more like flooded meadow than a seashore - i would expect a band of
sand beach around the shore"*.

| measured in `assets/terrain/arch-phawt/arch-phawt.world.geojson` (`terrain` `5f36f1f0a9`) | |
|---|---|
| `surface: sand` | **17 polygons, 1.8 ha** (OSM's mapped beaches only) |
| `surface: forest` | 339 polygons, 502 ha |
| everything else on land | no surface ⇒ the default meadow, down to the waterline |

⇒ the IG draws what HROT says: sand where HROT has `surface: sand`, grass everywhere else. ⛔ We will not paint a beach HROT does not have
(the client never masks HROT's state: sand is a surface kind with its own thermal class and footing).

**Ask:** the synth (`ArchipelagoSynth`, the step that already adds sand, CE-5503) gives every island a **shore band of `surface: sand`**,
e.g. land from the waterline up to ~+1.5…2 m and within ~15…40 m of the water, where the slope is gentle (a cliff or a steep forested slope
stays as it is). It would help `arch-peleliu`, `arch-lipe` and the composed `archipelago` in the same way. The IG needs no change: a
re-export and a rebuild of the levels picks it up.
