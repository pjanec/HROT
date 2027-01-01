<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the rows
-->
# HANDOFF — coordinator → terrain: CE-13468 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **now (you are idle)**. From the user's live look in Unreal; unreal-ig measured each from the wire. Realism first (R-3130).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13468** | PEOPLE WALK UNBELIEVABLY — SLIDING, CREEPING, JITTERING, SNAPPING ROUND (the USER watching `lc-showcase-city-life` and `lc-showcase-crowd-panic` live: *"overall the civilian movement is looking quite bad and unbelievable - degrades the impression from the city life"* · the crowd *"erratic turning, playing walk anim but sliding to different directions, turning around 360 deg and all keeping more or less same place - panicking crowd would run away"*; unreal-ig measured the wire, [city life](batches/NOTE_UnrealIg_To_Coordinator_City_Life_Movement.md), [crowd panic](batches/NOTE_UnrealIg_To_Coordinator_Crowd_Panic_Live.md)): of 360 steps of 24 park people — 14 move > 120° off their heading (backwards), 47 creep at 0.02–0.3 m/s while 'standing', 54 swing heading 25–90° in 0.5 s near others, 24 jump > 90° in 0.5 s (up to 164°). ⇒ the pedestrian locomotion / avoidance: a person walks where he faces; standing is velocity 0; avoidance with hysteresis and a human turn-rate limit (~90–180°/s, a standing turn before walking off); a panicking crowd RUNS AWAY from the danger, not mills about. Proven solution: crowd steering (RVO / social forces) with a turn-rate limit and stop hysteresis. ✅ DONE WHEN (realism rows, in `lc-showcase-city-life`, `lc-showcase-crowd-panic` and the talk / bench / crowd feature tests): ① no walking person moves > 120° off his heading for > 1 s · ② a person whose velocity is under 0.3 m/s for 2 s has velocity 0 (no creep) · ③ no heading change > 90° in 0.5 s while walking · ④ a standing turn is ≤ 180°/s · ⑤ in the panic, ≥ 80 % of the crowd is ≥ 50 m further from the danger after 30 s · the talk / bench / street-fight scenarios still green; zero allocation per frame; the 300-civilian perf gate held. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
