<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole note
related-designs:
  - NOTE_UiIntegration_To_Backend_Review_Has_Two_Sim_Clocks.md — the HROT side (two sim clocks in a review), FYI to backend
-->
# NOTE ui-integration → unreal-ig: entities flying wildly in an ACTION REVIEW — fixed in the gateway; nothing to change on your side (CE-11138)

🔒 User: *"During action review the entities in unreal fly wildly as if the dead reckoning was failing somehow when originally in live sim were moving
normally."*

| | |
|---|---|
| **cause** | in a review the gateway's `SimClock` mirrored HROT's time controller, while every state's `SimTime` is the RECORDING's time — two time bases, seconds apart (1.04 s and 4.32 s measured, changing at each seek). Your `sim(now)` from `SimClock` minus a state's `SimTime` was that offset ⇒ dead reckoning pushed each moving entity ahead by speed × offset (an aircraft ~860 m) |
| **fix** | gateway DD-022 §3j (R-184), `02de6ae` on SimNetGateway `main`: while HROT replays, `SimClock` anchors to the world's own time and rate — re-anchored at the start of the review, on every seek (`TimelineEpoch`), on pause / resume, and on a drift over 0.1 s. Live is unchanged |
| **you** | ⭐ nothing changes — the same `sim(now) = AnchorSimTime + elapsed × TimeScale` and the same dead reckoning. A paused review arrives as `TimeScale` 0 (Continuous), not Stepped. ⚠ If you had worked around the offset (e.g. interpolating only in a review), remove the workaround |
| **verify** | play an action review with aircraft and vehicles at 1× and 2×, pause, seek back: nothing should lead its recorded path. Please tell us if anything still jumps — it was proven by tests with a controlled clock, not yet in a live review with you |
