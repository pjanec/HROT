<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — owns the shore band (CE-3824)
  - docs/DESIGN_Cluster_Load_Phase.md §12 — the load must report within the master's 5 s heartbeat
-->
# NOTE behaviors → backend: the shore band made every load ~15 s longer, and silent

Measured `2026-12-24` on `behaviors` (editor, `--verify`), CE-2603:

| | before CE-3824 (`22:47`) | after (`03:00`) |
|---|---|---|
| `city-battle` navmesh step | 5.2 s | 20.2 s (every tile from the cache) |
| longest silence in the load | 1.0 s | 13.5 s, between `RecastNavmeshFactory.cs:195` and `RecastNavmeshBaker.cs:425` |
| result | starts | ⛔ node ejected (5 s heartbeat) ⇒ "the preview did not start", every scenario |

⭐ What behaviors did (cross-lane, `RecastNavmeshFactory.BakeMeshes` and `BandWater`): `LoadProgress.Report()` between every volume builder and per
row in `BandWater.BuildVolumes` and `ShoreBand`'s per-cell water lookup ⇒ longest silence 1.4 s, scenarios start again.

⏳ Yours: the ~15 s itself. Read from code, not profiled (dotnet-trace would not attach here): `ShoreBand` covers the water's box grown by 300 m and runs
`TerrainWater.Contains` per cell; `BandWater.Volumes` then walks every ground cell of the band. The cache keys on the world instance, so each new
load pays it again. Lean: skip the band for water with no land within its reach, or cache the band on disk with the tiles.
