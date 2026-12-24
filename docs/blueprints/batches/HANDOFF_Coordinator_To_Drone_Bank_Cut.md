<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — backend's shore band (BandWater, ShoreLinks): the OTHER half of the bank this cut must meet
  - ../../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — CE-3599: the volume clip this reuses
  - DECISIONS_Ui.md — CE-6614, ui's question and claim table
-->
# HANDOFF coordinator → drone: CE-6614 — cut the ground mesh at the WATER'S EDGE (R-4438)

Dispatched at `10f61ce009` on `coordinator`. ⭐ Scope frozen at that sha. 🔒 User, `2026-12-24`: *"approve the cutting the ground at water's edge. backend is
busy, drone lane seems idle, it could take it."*

## The defect (ui measured it, walking tutorial T13 — the row CE-6614 and `DECISIONS_Ui.md` §CE-6614 hold the probe)
`TerrainWorldMesh.AddGroundCell` (`FDP/Toolkits/Fdp.Toolkits/Terrain/TerrainWorldMesh.cs` ~371) DROPS a whole ground cell when its CENTRE is under water
(`GroundBins.Excluded`), else keeps all of it. With a height grid the cells are the grid's (basic-desert 10 m) ⇒ men on a plain move walk up to half a
cell INTO a river (T13: a squad leader at y 61.9 in a river at y 60–72; men waiting there ~20 s) and up to half a cell of dry far bank is lost.
⭐ It reproduces WITH backend's shore band built (ui measured after CE-3824).

## Do — option A
Clip the ground cell at the water polygon exactly, with the mechanism that already clips a buried volume (CE-3599, same method, ~383–387:
`excl.CutsCell` + `excl.AddClipped`) — water becomes one more shape it clips; ⛔ no second mechanism (ruling 9). Allocation only on cells a shoreline
crosses (cold, at bake). All layers share this one cut, vehicles included.

## ⚠ The other half of the bank is backend's live code — coordinate, do not collide
Backend built the shore band overnight (`FDP/Toolkits/Fdp.Toolkits.Navigation.Recast/BandWater.cs`, `ShoreLinks.cs`, S-1/S-2/S-3/S-6; design §1a). The
band's water areas are stamped as **rectangles of the ground's own cells** — so after your clip the band's edge may no longer meet the ground's edge.
⭐ Measure where they meet on `coast` and on T13's river after your change. If the band must change too, write a NOTE to backend with the measured gap
and your lean **before** editing `BandWater.cs` / `ShoreLinks.cs` (backend is in those files; R-4436's "a row its owning lane has started stays there").

## ⚠ The one unmeasured risk — bridge / ford / jetty ends
Where a deck reaches the ground today through a bank cell that overhangs the water, the clip could disconnect it. ⭐ Run the bridge scenarios first and
after: `bl-assault-crossing`, `bl-floating-bridge` (⚠ already 6/7 before you — ui's CE-6615 regression, being bisected; do not chase it), `tut-13-bridging`.

## Done when
- `tut-13-bridging` realism row R1 green (nobody in the river on a plain move); rails red-proved: a cell half over water keeps exactly its dry part.
- No regression on: the bridge scenarios above · the naval set (`nv-*`, `sr-*`, `gb-*`) · backend's swimmer scenarios (`nv-swim-*`, `nv-unordered-no-swim`,
  `nv-quay-climb`) · riverside ones on city-battle (`ug-tunnel-under-river`). Run them in the BACKGROUND (they are the real cost, ~1–2 h).
- An answer key that moved for a realism reason is re-recorded and said; an outcome row that moved is reworded to what it stood for (R-3130).
- As-built folded into `DESIGN_Swimmers_On_The_Navmesh.md` (the bank) and the Terrain mesh's owning design; CE-6614 closed with the sha; a NOTE to ui
  that T13 R1 can be re-run.

Ids: CE-6614 (moved to you); findings from your block (CE-15000…).
