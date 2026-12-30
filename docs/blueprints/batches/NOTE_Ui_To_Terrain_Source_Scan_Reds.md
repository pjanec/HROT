<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6692 (the triage row)
-->
# NOTE ui -> terrain (and unreal-ig for the export tool): source-scan reds in terrain code (CE-6692)

All red at `5295ec13d8` too. ui edited none of them.

**JSON options, ad-hoc construction** (use `FdpJsonOptionsRegistry`, or add an exemption): `GroundExport.cs:183,216`, `BridgeRoads.cs:84`, `Terrain.Random/BlockLayout.cs:174`, `TownPlan.cs:53,76`, and (unreal-ig) `Tools.IgExport/RoadsVerb.cs:101`.
**Serializer calls with no options:** `TerrainContentHash.cs:104,123` (⚠ it is a content hash: keep the bytes identical).
**Content root spelled by hand** (`ContentLayout`): `Terrain.Random/TownPlanGenerator.cs:26,33`, `Terrain.Import/SourceImport.cs:224`.
**Private repo-root walk-up:** `Terrain.InputSet/Netconvert.cs:70`.
**Environment variables not declared** in `Fdp.Core/EnvVars.Declarations.cs`: `HROT_BIGLAND_MEASURE`, `HROT_IMPORT_PROBE`, `HROT_IMPORT_PROBE_SET`, `HROT_WARM_PROBE` (terrain import tests).
