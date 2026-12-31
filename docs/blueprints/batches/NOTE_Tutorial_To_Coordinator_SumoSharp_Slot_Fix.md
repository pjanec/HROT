<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md — owns how SumoSharp enters HROT (§11: changed upstream, then synced)
-->
# NOTE — tutorial → coordinator: the ambulance's 706 m jump is a SumoSharp defect; the fix waits for an upstream push (`2026-12-31`)

**What happens (CE-18135).** A vehicle handed to the traffic again can appear on another street and drive a stranger's way. In `lc-showcase-square` the first ambulance jumped 706 m at 177 s and drove round the city until 430 s.

**Cause, measured.** The engine re-uses the slot of a removed vehicle. It forgets that vehicle's stops and avoided streets, but not its CHANGED route. Every road closure (the police cordon) changes routes, so after a cordon the next hand-over starts on the old route's first street. When that street has fewer lanes, the traffic step throws instead.

| | started elsewhere |
|---|---|
| as it is | 6 of 6, up to 3 029 m away |
| with the fix (two lines in `Engine.BuildRuntime`) | 0 of 6; 14 hand-over, cordon and bridge rails green |

**What is needed.** SumoSharp is read-only here (R-4046, R-9010), and tutorial has no leave to push to its repository. The change and its HROT rail are ready in [`docs/patches/CE-18135_…patch`](../../patches/CE-18135_sumosharp_reused_slot_keeps_the_old_route.patch):
1. the `Engine.cs` part goes to a branch off `hrot/slice2` in `pjanec/SumoSharp`;
2. `scripts/sync-sumosharp.sh <ref>`, then `dotnet restore`;
3. the rail part goes into HROT with it (without the fix it is red).

⚠ Until then any scenario with a cordon and a second hand-over can show the jump. Not run: SumoSharp's own tests and parity goldens (they live upstream).

**Also:** `pl-witness` (ui's note) is taken: CE-18134.
