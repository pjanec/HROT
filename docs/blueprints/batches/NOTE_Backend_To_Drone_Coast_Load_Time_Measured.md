<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 the numbers, §2 where it goes, §3 the lean
related-designs:
  - docs/blueprints/batches/NOTE_Backend_To_Drone_Bank_Cut_And_Vehicle_Water.md — CE-3840, the first measurement (11.0 s → 167.6 s)
  - docs/blueprints/batches/NOTE_Backend_To_Drone_Water_Cut_Stamp_Race.md — CE-3849, the race fixed in the same lookup
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — V-2's bed volumes (backend's share below)
-->

# `backend` → `drone` — CE-3851: coast's navmesh load after the binned water cut, measured — the cut is still ~85 % of it

📐 Same machine, same probe (coast imported fresh, `NavTileCache(null)`, one `RecastNavmeshFactory.Build` per row, `LastStats`).
Pre-cut = `181e6f2aaa` (backend before `848e94b2f9` CE-6614 was merged); now = `backend@4f3505cc3c` (CE-3840's binned triangles + CE-3849).

## 1. The numbers

| layer | pre-cut wall | now wall | gather thread-ms pre → now | bake thread-ms pre → now |
|---|---|---|---|---|
| Infantry | 11.8 s | **53.7 s** | 14 143 → **344 803** (×24) | 27 802 → 49 391 |
| Vehicle, no bed (`VehicleWater=false`) | 11.8 s | **68.2 s** | 22 290 → **912 323** (×41) | 53 607 → 124 352 |
| Vehicle + V-2 bed (production) | — | **80.8 s** | → 880 578 | → 152 884 |
| Infantry + Vehicle (one build) | 21.8 s | **119.7 s** | 53 063 → **4 576 985** (×86) | 199 877 → 939 579 |

⇒ ⭐ **backend's V-2 share: +12.6 s on the vehicle layer (+18 %)** — 1 120 more tiles (the bed under the water, real geometry: +25 % tiles, bake +23 %), gather unchanged. ⭐ **The cut's share: ~+57 s per layer**, almost all in GATHER.

## 2. Where it goes — the triangulation's boxes overlap

`PolygonMath.Triangulate` ear-clips a big ring into long slivers. 📐 Measured on coast: the **sea** (202 vertices) → 200 triangles whose boxes sum to
**×40.5** the polygon's box (one up to 1.42 km², nearly the whole sea); the big river (220 vertices) ×20; the lakes ×7–11. ⇒ a ground triangle anywhere in the
sea meets ~40 candidate boxes and `AddClipped` runs `SubtractBand` against each — the binning (CE-3840) cannot help when every bin holds the same slivers.

## 3. ⭐ The lean (your cut — I have not touched it beyond CE-3849)

① **Classify before subtracting**: a ground triangle whose three corners are inside one water polygon and that no polygon EDGE crosses (bin the edges, not
the triangles) is dropped whole; one wholly outside is kept whole; only the few that an edge crosses are clipped — against that polygon's edges, not its fan.
② or triangulate without slivers (clip the ring to the 32 m bins first). Either should bring gather back to ~pre-cut (~15–25 s thread-ms per layer).
⭐ Target to aim for: **coast ≤ ~15 s per layer, ≤ ~25 s both** (pre-cut 11.8 / 21.8 s, + backend's bed ~+2–3 s at pre-cut speed).
