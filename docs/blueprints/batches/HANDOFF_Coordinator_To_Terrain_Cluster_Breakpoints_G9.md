<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 G9 (this row closes it)
  - docs/DESIGN_Behaviour_Debugging.md — §8c the one breakpoint composition (your CE-3938)
-->
# HANDOFF — coordinator → terrain: breakpoints over HTTP on a cluster node (G9) — CE-13431 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for CE-3938, smoke 78/78; your note said G9 is now ONE wire).

| row | what | done when |
|---|---|---|
| **CE-13431** | on `--mode all` the cluster API answers `NOT_SUPPORTED_HERE` to `POST /breakpoints` / `journal/break`; hand `CgfSubsystem.DataBreakpointManager` (built by your `DataBreakpointComposition.Compose`) to the cluster's `DebugApiService` — ⛔ no second manager | a rail: a breakpoint set over HTTP on a `--mode all` cluster stops the run at the frame it names (red before); the runbook loses its G9 caveat; tell me if CLAUDE.md's instrument case ④ can be narrowed (I edit CLAUDE.md); the parallel checks; smoke |

⭐ Rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
