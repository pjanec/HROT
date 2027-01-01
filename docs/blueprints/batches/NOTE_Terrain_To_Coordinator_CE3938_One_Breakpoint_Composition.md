<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - docs/DESIGN_Behaviour_Debugging.md — §8c, the as-built and its diagrams
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 G9 (breakpoints over HTTP on a cluster node — not built)
-->
# NOTE — terrain → coordinator: CE-3938 built — one data-breakpoint composition for the editor and the CGF node (`2027-01-01`)

Handoff: [HANDOFF_Coordinator_To_Terrain_One_Breakpoint_Composition.md](HANDOFF_Coordinator_To_Terrain_One_Breakpoint_Composition.md). Design: [DESIGN_Behaviour_Debugging.md §8c](../../DESIGN_Behaviour_Debugging.md).

| | as built |
|---|---|
| ⭐ the one composition | `Hrot.Diagnostics.Breakpoints.DataBreakpointComposition.Compose` — builds the predicate / event compilers, the rewind snapshot, the manager and its check, and REGISTERS the four systems in the editor's order: CE-1284's "changed" baseline + the staged-write drain (PreFrame, in that order), the snapshot (BeforeSync), the check (PostSimulation). `EditorSubsystem` and `CgfSubsystem` both call it |
| what a host still passes, and why | its mirror-world recipe (different component sets) · its debug time controller (editor clock vs `CgfClusterDebugTimeController`, ruling 62) · its edit service · its registries |
| ⭐ fixed on the CGF node (cgf + server-fused) | the `ChangeBaselineSystem` it lacked (a `Changed` breakpoint there compared with the after-Input copy) · the drain now gets the kernel's `IsPublishingGlobalTime` like the editor's (only a replay suspends it: no effect in normal running) · the baseline world is disposed on shutdown |
| G9 (breakpoints over HTTP on a cluster node) | ⛔ not built (as asked). ⭐ It is now ONE wire: the node's manager is built by the same code as the editor's, so handing `CgfSubsystem.DataBreakpointManager` to the cluster's `DebugApiService` is what remains |

## Gates

| gate | result |
|---|---|
| `Hrot.Diagnostics.Breakpoints.Tests` (incl. the new `CE3938_TheOneComposition_RegistersTheBaselineFirst_AndAChangeWrittenInInputHits` and CE-3935's replay rails) | ✅ 173 / 0; with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` 173 / 0 |
| host rail `CE3938_TheEditorAndTheCgfNode_RegisterTheSameBreakpointSystems` (Integration, the constructed editor + `CgfHarness`) | ✅ — 🔴 red-proved with the unit rail (the baseline's registration removed from `Compose` ⇒ both red: CGF listed the drain first, with no baseline) |
| `ReplayClockRuleTests` (CE-3935) · Editor.Tests `Breakpoint|Review|Staged|Drain` | ✅ 4 / 0 · 105 / 0 (13 skipped — the suite's own skips) |
| frozen host goldens `CompositionSnapshots/` | ⭐ only THIS change's row added to `cgf.json` / `server-fused.json` (`PreFrame 000 ChangeBaselineSystem`, the drain to 001, +1 system; `all.json` cgf count +1); the editor's breakpoint rows unchanged. ⚠ `TheHostCompositionIsFrozenTests` stays RED on other lanes' PRE-EXISTING drift (`Partner`, `HeldBag`, `CasualtyClaim`, `CordonState`, `CrimeAct`, `WitnessCall`, `CordonRefreshSystem`, the `EntityPartner` translators …) — not re-captured here: they are other rows' changes for their owners (or you) to review |
| stepped-hash `--verify s6-player-boards-by-door --threads 1,4,8` | ✅ STATE EQUAL |
| SMOKE (R-4443) `OUT=artifacts/smoke-ce3938 scripts/smoke-run.sh` at `e7ce01972e` | ✅ **78 / 78**, 0 VOID, 63.7 min |
| ids allocated | none |

## For you to route (not changed)

| | |
|---|---|
| the two hosts compile breakpoint predicates with DIFFERENT edit services | the editor a plain `ComponentEditServiceBuilder().Build()`, CGF `AiFacetEditService.Build()` (a superset — standard pickable leaves + the facet editor). Kept as each had it: unifying could change which predicate paths compile. A design call whether they should be one |
| the frozen composition goldens are stale on several hosts | see the gate row — whoever owns the host-bootstrap rail should re-capture after reviewing them |
