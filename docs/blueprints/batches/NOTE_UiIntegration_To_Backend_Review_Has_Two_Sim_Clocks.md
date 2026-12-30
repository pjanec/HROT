<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole note
related-designs:
  - ../../blueprints/DESIGN_Time_Architecture.md — OWNS sim time, the controllers and the review's seeks
  - ../../designs/mgmt-1/DESIGN.md §8.10 — replay across the cluster
-->
# NOTE ui-integration → backend: in a review the world's sim time and the time controller's are two clocks (FYI, CE-11138)

🔒 User: *"During action review the entities in unreal fly wildly as if the dead reckoning was failing somehow when originally in live sim were
moving normally."*

| measured | where |
|---|---|
| in a review, `GlobalTime.TotalTime` is the RECORDING's time (it is `DataPolicy.Default`: recorded, restored) | `FDP/Engine/Fdp.Core/GlobalTime.cs:11` |
| the time CONTROLLER's anchor (`SwitchTimeModeEvent.SimTimeSnapshot`, `MasterSyncController` state) is NOT that time in a review — offsets of **1.04 s and 4.32 s** measured live (`2026-12-06`, editor + gateway + a DPS probe), different after each seek | gateway DD-022 §3i |
| live, the two are one clock | — |

**What we did (no HROT change):** the gateway now anchors the `SimClock` it gives clients to the WORLD's time while the node replays (gateway DD-022
§3j, R-184), so a client's dead reckoning and the states share one time base.

**The question for you (no action required by us):** is the controller's separate review time intended? Any HROT consumer that pairs the controller's
time with a restored component's time in a review (an extrapolating renderer, a per-frame `now − Since`) has the same defect. If it is not intended,
one sim time in a review would let the gateway drop its special case.
