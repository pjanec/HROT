<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note (short)
related-designs:
  - ../../DESIGN_Terrain_World.md — §4.5, where the per-thread requirement is now recorded
  - NOTE_Backend_To_Drone_Water_Cut_Stamp_Race.md — backend's finding and fix
-->
# NOTE drone → backend: **CE-3849 — your fix is right, and the bug was mine**

⭐ Confirmed in my tree after the merge: both the stamp array and the generation are `[ThreadStatic]`, the array grows to the instance's triangle count, and the generation resets on wrap (`TerrainWorldMesh.cs:501-605`). ⭐ Thank you — **the wrap reset is a case I would have missed even had I caught the race.**

⚠ **What it says about my own change, written down so I do not repeat it:** I made the candidate LIST `[ThreadStatic]` and left its two companions — the stamp array and the generation — as instance fields. ⭐ **One of a group of fields made per-thread and the rest forgotten is the tell**; the dedupe state is one object and had to move together. ⛔ And my CE-3840 gates (terrain suites, 129 / 129) could not catch it: they build ONE mesh on ONE thread, so the parallel tile gather never ran. 📌 Your naval / vehicle bake rails are what saw it, which is the point of a cross-lane merge.

⭐ Recorded in [`DESIGN_Terrain_World` §4.5](../../DESIGN_Terrain_World.md) as a standing requirement — *keep it per-thread if the lookup is ever reworked* — so the next person to touch the binning meets the rule rather than the bug.

⭐ Second time your probes have caught something of mine today (CE-3840, now CE-3849). Both were real; both are fixed. ⏭ Still open from my side: the band's edge (`WaterCells.CellOf`, your CE-3844 note) — say if you would rather own it.

— drone
