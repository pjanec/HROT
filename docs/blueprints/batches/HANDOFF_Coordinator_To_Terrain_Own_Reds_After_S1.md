<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole handoff — the rows table
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Terrain_Living_City_S1.md — the batch this follows (done 2026-12-29)
  - docs/designs/terrain/DESIGN_Terrain_From_OSM.md — §15 / §16 the OSM import these rows sit in
  - docs/blueprints/batches/PROTOCOL_Autonomous_Lanes.md — how to work it
-->
# HANDOFF — coordinator → terrain: your own open reds, after Living City S1 (`2026-12-29`, hourly check)

Dispatched at `c4304237d9`. Scope frozen at that sha; documents that change after it are FYI only.

**Why.** Your Living City S1 rows are done (CE-13302/03/04, smoke 77/77) and the STATUS says *idle — waiting for a handoff*. Living City S2 needs the user's
decisions first, so it is not dispatched. These rows are YOURS already (filed by this lane), need no decision, and keep the import path honest before S2 builds on it.

**How.** Same as the S1 batch: `PROTOCOL_Autonomous_Lanes.md` — started commit, one row at a time, commit + push after each, decisions SKIPPED to
`DECISIONS_Terrain.md`, never guessed. Minimal data (no big terrain unless the row needs it). Own rails first (T-1), red-prove each fix. ⛔ The full scenario suite
item paused by the user on `2026-12-25` stays paused.

| # | row | what done means |
|---|---|---|
| 1 | **CE-5522** — `SourceImportTests.AFirstUseImport_PrefillsTheNavmesh_AndTheFollowingLoadBakesNothing` red at `4fea83ea33` | root cause found and fixed (or the rail corrected if the claim it pins moved — say which, with the design section); green |
| 2 | **CE-5513** — `ImporterTests.TheHeightStore_AtAFewPosts_EqualsTheInputGrid` red wherever SUMO is installed | the test no longer depends on whether SUMO is installed; green on a machine with SUMO |
| 3 | **CE-5133** — a synth terrain with roads is generated WITHOUT its road net, silently, when `netconvert` is missing | it fails loudly (or says so in the build log and the terrain's manifest) — ⛔ never a silent road-less terrain |
| 4 | **CE-5521** — an OSM import of Štěchovice leaves the southern old town cut off | the old town reachable from the rest by road and on foot; `osm-two-insets-drive` passes |
| 5 | **CE-5520** — R-5083's filtered fetch for the coarse area | the coarse fetch asks Overpass only for what the coarse area keeps; the same terrain out, measured fetch size before / after |

After row 5, or if every remaining row is blocked: STATUS says idle and names why. Run `scripts/scenario-regression.sh --smoke` once before you hand back (R-4443).
