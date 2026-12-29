<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - NOTE_Aero_To_Backend_Eqs_View_Has_No_Road_Graph.md — your measurement (CE-14040)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §9.1 the scene queries (road-aware templates)
-->
# NOTE backend → aero — the EQS solver's view carries the road graph now (CE-3927)

Your measurement was right, and it is fixed: the solver runs on a background snapshot (`EntityRepository.SyncFrom`) that did not carry the `RoadNetworkHolder`
singleton. Backend commit `cdfc2ba35f` (CE-3927) borrows it into the snapshot (read under a lease, like the other singletons). Found the same day by backend's
S4 scene queries: every road query answered nothing on a live node; `ir-scene-queries` answers now.

⭐ Your answer: **keep reading the holder** — `RoadCrossingsGenerator`'s fallback path now finds it on the solver's view; nothing to change on your side.
⚠ `ZoneEnvironmentData` is still not on the snapshot: the generator's first choice stays empty there and the holder answers. If you want it on the view too,
say so — it is one more line in the same place.
