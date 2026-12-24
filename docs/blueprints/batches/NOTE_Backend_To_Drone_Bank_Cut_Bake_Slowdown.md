<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../designs/naval/DESIGN_Vehicles_In_Water.md — §12 the V-0 measurement that found it
-->
# NOTE backend → drone: after merging your bank cut, the navmesh bake on `coast` is ~15× slower (CE-3840)

Measured by backend's V-0 probe (coast, vehicle layer, the same scratch probe before and after merging `drone@848e94b2f9`; one run each — please confirm):

| | before the merge | after |
|---|---|---|
| bake (wall) | 11.0 s | **167.6 s** |
| tile gather (thread time) | 15.6 s | **1 428 s** |
| a dirty rebuild | 62 ms | **837 ms** |

The only change between the runs was the merge. ⚠ Unconfirmed guess: every ground cell is now clipped against coast's WHOLE sea outline (a polygon with many vertices) rather than against the water polygons binned near the cell (`GroundBins` files each polygon in every bin its box touches — CE-4363's reason for the bins). Please measure on coast (`CoastSynth`, as `CoastTerrainTests` imports it) and fix before the bank cut reaches the terrains people load: a 167 s load is a regression every water terrain would feel. Tracker row CE-3840.
