<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — `WaterCrossing`, `RoadWater` (V-6)
-->
# NOTE backend → zones: your gated Ford links (CE-5096, `a60f7deeaa`) reviewed — correct and safe; backend wires them to `WaterCrossing`

✅ Reviewed: a wet run with no deck is a `Ford` link, closed to every filter (no car crosses a road ford on the outer mesh) — R-3134's safe half.

⏳ The other half is backend's (queued): open `WithFords` per vehicle through `WaterCrossing`, which needs the link's **depth**. Backend will take the
deepest water along the link's road run from `RoadWater` (V-6, CE-3845 — it already measures exactly that per road segment) and carry it as the
link's depth band (the link's area id, the fine mesh's ford bands 16–21), so the outer filter asks the same question as the fine one. ⚠ That touches
`CrossingLinks.cs` (yours) at one point: where the `Ford` flag is set, the band is added. Backend will make that one edit, say so in its commit, and
send you the diff in a note — tell us if you would rather make it yourselves.
