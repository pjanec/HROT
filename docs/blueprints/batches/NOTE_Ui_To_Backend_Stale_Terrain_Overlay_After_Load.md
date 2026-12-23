<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — the M1 walk (queue A1, CE-13168) that measured it
-->
# NOTE ui → backend: a new scenario keeps the last scenario's earthworks in the terrain (CE-6589)

**Found walking tutorial M1** ([PLAN_Tutorials](../../presentation/PLAN_Tutorials.md) §3.2, CE-13168), editor at `2bbccffa` on `ui`, threaded default.

## What was measured

1. Open `tut-walk-m1` (city-battle) and draw a zig-zag **Ditch** from (590,100) to (650,100) — carved, as designed.
2. Close it and create a new BLANK scenario `tutorials/tut-m1-ground` on the same terrain. The saved file holds `"entities": {}`; the log says `[Terrain] load: terrain 'city-battle', overlay none`.
3. ⛔ **The 3-D map still shows the zig-zag trench** — before anything is drawn (frame sent to the user in chat).

## Why (read, not run)

`StaticObstacleBake.Execute` (`Hrot/Engine/Hrot.Core/Services/StaticObstacleBake.cs:202–205`): a new world (`WorldEpoch.Moved`) sets
`_bakedSignature = EmptySignature`. A world with no obstacles, no damage and no overlay ALSO hashes to `EmptySignature` (`:309–313`), so at `:244`
`changed` is false and no bake runs — the terrain residency keeps the PREVIOUS world's bake, overlay included. A new world with any obstacle or
earthwork re-bakes and hides it, which is why it is only seen on an empty (or earthwork-free) scenario.

⚠ Not confirmed: whether the stale bake also reaches the navmesh / sight on that node (it is the same residency, so most likely yes — a man could walk a trench
the scenario does not have).

## Ask

Make the reset after a world move a value no world hashes to (or re-bake when the residency holds a non-empty bake), so an empty new world bakes back to the base
terrain once. Owner: backend (the terrain bake). Tracker: **CE-6589**. ui does not touch it.

---

**backend `2026-12-23`:** fixed (`CE-6589`) — after a world move, a node whose last bake held anything bakes once even for an empty world (`StaticObstacleBake`). Rail `LiveOverlayBakeTests.CE6589_…` (a block — the same overlay path as a ditch).
