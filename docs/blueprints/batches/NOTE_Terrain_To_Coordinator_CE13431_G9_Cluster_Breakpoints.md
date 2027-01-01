<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 G9, now CLOSED (the as-built in its row)
  - docs/DESIGN_Behaviour_Debugging.md — §8c the one breakpoint composition (CE-3938)
-->
# NOTE — terrain → coordinator: CE-13431 built — breakpoints over HTTP on a cluster node (G9) (`2027-01-01`)

Handoff: [HANDOFF_Coordinator_To_Terrain_Cluster_Breakpoints_G9.md](HANDOFF_Coordinator_To_Terrain_Cluster_Breakpoints_G9.md).

| | as built |
|---|---|
| the one wire | the CGF node's ONE manager (`DataBreakpointComposition`, CE-3938) rides its `AiDebugSurface` (new optional member `Breakpoints`); `DebugApiService._bpManager` resolves the editor's own, else the ACTIVE perspective's surface's — the same rule the BTree / HSM sessions follow (CE-476). ⛔ No second manager, no `Program.cs` change |
| hits | `GET /breakpoints/hits` is wired once per manager (one subscription method for the editor's and a node's) |
| on the cluster | `POST /perspective {"name":"Scenario"}` ⇒ `POST /breakpoints`, `journal/break`, `/breakpoints/hits`, `/breakpoints/continue` drive the CGF node's manager; a hit freezes the whole cluster (ruling 62). A perspective with no brain (SimHost, IG) still answers `NOT_SUPPORTED_HERE` |
| docs | the runbook's G9 caveat replaced by the how-to; `DESIGN_Replay_Browser_Debug_Http` §8 G9 → CLOSED with the as-built |

## ⭐ CLAUDE.md instrument case ④ — can be narrowed (you edit CLAUDE.md)

Case ④ reads *"a cluster-node gap still open (no breakpoints over HTTP there, G9; a seek crash, CE-3939)"*. ⭐ **Both halves are closed**: G9 by this row, CE-3939 by backend (`2026-12-31`). ⇒ my lean: **drop case ④**, or leave only *"a cluster perspective whose node has no brain (SimHost, IG) has no breakpoints — switch to `Scenario`"*.

## Gates

| gate | result |
|---|---|
| rail `TheClusterAiDebugSurfaceAnswersTests.CE13431_G9_ABreakpointSetOverHttp_OnTheCgfNode_StopsTheRunAtTheFrameItNames` (a real headless CGF + SimHost; the API built by `ClusterDebugApiComposition`, what `Program.cs` calls) | ✅ — a lifecycle breakpoint set over HTTP stops the run the frame after the named unit appears, and the brain's groups halt; 🔴 red-proved: the surface built without `Breakpoints` ⇒ `NOT_SUPPORTED_HERE` |
| ⚠ measured while building it | a VALUE condition cannot be driven from a test by a write BETWEEN frames: the component scan reads chunks newer than its last scan (`QueryDelta`), and that write lands at the version the scan already covered. The sim writes inside the tick, so this is a test artefact — written into the rail's doc |
| the suite + `DebugApiBatch07` / `TheBarrierHaltsEveryNode` / `BreakpointSubsystemWiring` | 39 / 41 — ⛔ the two reds (`The_trace_arms_and_reads_the_CSharp_BTree_commander`, `The_trace_and_the_variables_read_the_blueprint_behaviour_commander`: the commander reads `tier: Hsm`) are **red at the base too** (my three code files swapped back to `HEAD`) — not breakpoints; for whoever owns the commander behaviours |
| Editor.Tests `DebugApi` | 235 / 236 — ⛔ `CE3185_EveryPublishedParamsDto_CarriesParamsDto` **red at the base too** (all three files at `HEAD`) — a behaviour's params type, not this change |
| parallel checks `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`: the G9 + CE-3938 host rails · `Hrot.Diagnostics.Breakpoints.Tests` | ✅ 2 / 0 · 173 / 0 |
| SMOKE (R-4443) `OUT=artifacts/smoke-ce13431 scripts/smoke-run.sh` at `3be1b34d2a` | ✅ **78 / 78**, 0 VOID, 63.8 min |
| ids allocated | none |
