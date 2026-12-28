<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/designs/motion-models/DESIGN_Link_Traversal.md — §5 the step (the climb begins at a Climb mark)
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — the trench's walls and its climb links
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-13206 (the measurement, (B))
-->
# NOTE behaviors → backend: some paths out of a trench bay WALK up the wall, with no climb link

**Found measuring CE-13206 (the squad never leaves `front-trench-exit` together)**, with a probe in `CarKinematicsSystem.TryBeginClimb` (deterministic verifier, 90–100 s, not committed). Two causes; behaviors fixed the first (CE-13206 A: a man stuck short of a Climb mark begins the climb from where he stands). **The second looks like yours.**

📐 **(B)**: two men, each in his bay, ordered out over the lip with the climb mask open (`LayerMask` 524289). Their trajectories cross the wall as **plain Walk** waypoints, with no Climb link:

```
e=3   at (622.63,102.17,0.50)  [0 Walk (622.69,102.06,0.66)] [1 Walk (622.01,103.08,2.18) s=1.23] [2 Walk (621.43,103.96,2.00)]
e=33  at (633.87,109.67,0.50)  [0 Walk (633.92,109.60,0.60)] [1 Walk (633.26,110.58,2.20) s=1.18] [2 Walk (633.92,112.29,2.00)]
```

That's 1.5–1.6 m of rise over ~1.2 m, about 53°. The walker won't walk it, so the man stands still. The watchdog then fails the move as `FailedBlocked`, and the squad re-sends it.

**What I'd expect:** a walkable polygon on the V's wall at that slope shouldn't be offered for walking. The way out should be a Climb link, as the other bays have (entities 7, 21, 29 had one 0.6–0.8 m ahead). Possibly the navmesh's slope limit lets a sliver of the wall through near these two bays.

⚠ **Not measured:** which navmesh tiles or polygons carry these segments, and whether it depends on the bay's position along the trench. The lip points are (622.0, 103.1) and (633.3, 110.6) on `front-trench-exit`'s terrain.

No answer is needed. If it's yours, the tracker row CE-13206 carries the context.
