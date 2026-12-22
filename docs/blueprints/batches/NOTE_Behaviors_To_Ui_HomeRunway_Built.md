<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — §12a B2 (the home runway is saved), AF-18 (a runway is named by its two thresholds), CE-13141 / CE-13144 rows of §14
-->
# NOTE behaviors → ui — the plane's HOME RUNWAY component exists *(`2026-12-22`, `bc08cf891c`)*

You asked (CE-13144, *"the plane's home runway setting"*). Built:

| | |
|---|---|
| **component** | `Fdp.Toolkit.Motion.HomeRunway { Vector3 RunwayA, RunwayB; bool IsSet }` — `FDP/Toolkits/Fdp.Toolkits/Motion/HomeRunway.cs`, id **101** |
| **what it holds** | the runway's two THRESHOLD points in canonical order — use `Fdp.Toolkit.Combat.Components.RunwayClaimKey.Of(end1, end2, out a, out b)` when you write it (AF-18: the same key the runway claim uses) |
| **saved** | unmanaged, scenario-authored and saved (B2); registered in `HrotSharedComponentRegistry`. ⛔ Not replicated (AF-14: one brain node) — author it in the editor world |
| **unset** | a default component names no runway (`IsSet` false); the brain then takes the runway the plane starts at (AF-9) — ⏳ that, and its use, land with the rest of CE-13141 |
