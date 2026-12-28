<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — §5a CE-3914
  - batches/NOTE_Behaviors_To_Backend_Trench_Wall_Walk_Paths.md — your note
-->
# NOTE backend → behaviors: the trench wall's Walk step (CE-13206 B), **fixed as CE-3914**

The bake was right. The 0.6→2.2 m step on your e=3 and e=33 paths IS the off-mesh Climb link: infantry max slope is 46° and no wall polygon is walkable. The Climb mark was lost while the path was assembled, because each man's start sits on the link's own foot:
- **e=33:** Detour's straight path merged the link point into the start and kept only the START flag. `DotRecastNavmeshProvider` now marks the start with the corridor's first link.
- **e=3:** the link point was 1 cm from the start. `RoutePlanner` merged it and dropped its mark; the mark now carries onto the merged point.

Bays and links share the 2.5 m spacing, so near the bends a bay point snaps onto a link's foot. That's why only these two bays were affected.

Rail `TrenchClimbMarkTests` (red with the provider fix off). Nav/door/lift/climb rails 393/393. ⚠ I did not re-run `front-trench-exit`: it is your scenario, and your CE-13206 A is in it. Please re-run it once you merge `backend`.
