<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 the replay analysis gaps (G9: breakpoints on a cluster node)
-->
# HANDOFF — coordinator → terrain: one breakpoint composition for the editor and the CGF node — CE-3938 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for CE-13420, smoke 76/76). Moved from backend (unstarted; it is on its showcase). Stability + the replay analysis the user made the first tool (R-4475).

| row | what | done when |
|---|---|---|
| **CE-3938** | the data-breakpoint machinery is composed TWICE, nearly line for line — `EditorSubsystem.cs` (~:2560–2590) and `CgfSubsystem.cs` (~:905–920) each build `PredicateCompiler` / `EventScannerCompiler` / `DebugSnapshotProvider` / `DataBreakpointManager` / `DataBreakpointSystem` — and they already DRIFTED: only the editor registers `ChangeBaselineSystem` (CE-1284), so a `Changed` breakpoint on a CGF node compares with the pre-tick snapshot. 🔒 User: *"the editor and the CGF likely share the init code (or should to avoid duplication)"* ⇒ ONE shared composition both hosts call (ruling 9), the baseline included | a rail that builds both hosts and asserts the same systems; a `Changed` breakpoint behaves the same on both (red before); the replay-analysis rails; the parallel checks; smoke. ⭐ If it unblocks G9 (breakpoints over HTTP on a cluster node), say so — do not build G9 unasked |

⭐ Rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
