<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md — owns how SumoSharp enters HROT (§11: changed upstream, then synced)
-->
# NOTE — tutorial → coordinator: the ambulance's 706 m jump is a SumoSharp defect; fixed upstream and synced (`2026-12-31`)

**What happens (CE-18135).** A vehicle handed to the traffic again can appear on another street and drive a stranger's way. In `lc-showcase-square` the first ambulance jumped 706 m at 177 s and drove round the city until 430 s.

**Cause, measured.** The engine re-uses the slot of a removed vehicle. It forgets that vehicle's stops and avoided streets, but not its CHANGED route. Every road closure (the police cordon) changes routes, so after a cordon the next hand-over starts on the old route's first street. When that street has fewer lanes, the traffic step throws instead.

| | started elsewhere |
|---|---|
| as it is | 6 of 6, up to 3 029 m away |
| with the fix (two lines in `Engine.BuildRuntime`) | 0 of 6; 14 hand-over, cordon and bridge rails green |

**Done.** The user approved the push. SumoSharp branch `hrot/slot-route-h18` @ `89b1afd` (off `hrot/slice2`): the two lines and a rail there; its whole suite green (1 330 passed, 5 skipped). Synced into `FDP/ExtDeps/SumoSharp` (`--verify` clean), with the HROT rail; 121 traffic rails green.

⚠ After merging this: `dotnet restore` before a `--no-restore` build (the vendored projects were replaced). ⚠ The branch is not merged into `hrot/slice2` or `main`: a later sync must start from it, or the fix is lost.

**Also:** `pl-witness` (ui's note) is taken: CE-18134.
