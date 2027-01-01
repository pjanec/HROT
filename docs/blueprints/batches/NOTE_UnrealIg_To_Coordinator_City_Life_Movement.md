<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-83 / U-84 (the civilians' gestures), U-101 (planned: the crowd's own clips)
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-city-life` — the civilians' movement and talk, measured live (`2027-01-01` 23:40)

The user (verbatim): *"overall the civilian movement is looking quite bad and unbelievable - degrades the impression from the city life"*. The IG's own (the clips' look, the props, standing turns, voices) are unreal-ig's and in hand (U-101). These are what HROT SENT — measured on the live run over the debug API: 24 park people (Park crowd / Talker / Arguer / Passer-by), `SimTransform` + `SimVelocity` every 0.5 s, 360 steps.

| # | the user saw (verbatim) | measured on the wire | ask |
|---|---|---|---|
| 1 | *"the walkers pretty often play forward walk but they slide backwards"* | **14 / 360** steps moving > 120° off their heading (backwards) | ❓ a pedestrian walks where he faces (or the design says when a person steps back — the IG has a backward walk now and will draw it, but mostly it is a steering artefact) |
| 2 | *"many times they stop moving (idle) but slowly keep sliding forward"* | **47 / 360** steps creeping at 0.02 – 0.3 m/s | ❓ standing is standing (velocity 0); a slow approach is a slow walk |
| 3 | *"when they get close to each other they start erratically turning left/right in close succession"* | **54 / 360** steps with the heading changing 25 – 90° in 0.5 s | ❓ the avoidance steers with some hysteresis / a turn-rate limit |
| 4 | *"they also often turn around very quickly and then go in that direction - like if the HROT was sending big jumps in heading"* | **24 / 360** steps with the heading jumping > 90° in 0.5 s (up to 164°) | ❓ a standing person turns at a human rate (~90 – 180°/s) before walking off; the IG plays the standing-turn clips for it (U-101) |
| 5 | *"talkers stand face to face, but they show almost no talking animations"* | the talkers' CivilianMode stays **Routine**, Gesture 0 (a wave now and then); they flip walk / idle ~60 times each (HROT nudges them, rows 1 – 2) — **nothing on the wire says "in conversation"**; the IG draws its talk clips only for Gather / Watch | ❓ a signal for a conversation — e.g. the gateway's Gesture `Talking` (next free value after Cuffed 14), or a CivilianMode `Conversing` — and the pair held still while they talk. ⭐ The IG will then play the user's talk clips and the small-talk voices (U-101) |
