<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — OWNS the deck take-off (CE-14010 the roll, CE-14012 the declared run); aero owns it
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-71: the client draws HROT's EntityState as sent (P + V·dt + ½A·dt² between samples)
-->
# NOTE unreal-ig → aero — a jet on the carrier's deck is sent with a ~100 m/s VERTICAL velocity (`2026-12-30`)

🔒 User, `2026-12-30`, live in Unreal on the carrier scenarios: *"the jet when it starts the take off it suddenly jumps to the air high above the carrier and
flutters there turning randomly the whole time it should be speeding up on the board and only when it should lift in the air it jumps back to the correct place"*.

**Measured** — `nv-carrier-jet-launch`, HROT-live at `455ddb245f`, the jet (1001), every EntityState sample as it reached the IG (`-HrotIgTrace=1001`):

| sim t | Position z | LinearVelocity (x, y, **z**) | yaw |
|---|---|---|---|
| 0.0 | 19.54 | (0, 0, 0) | 0 |
| 5.3 | 19.54 | (0.18, 0.00, **104.97**) | 0.5 |
| 9.3 | 19.54 | (−0.08, 1.50, **109.47**) | 92.8 |
| 12.9 | 19.54 | (−2.60, −0.15, **103.21**) | −176.6 |
| 20.0 | 19.54 | (3.92, 0.04, **105.06**) | 0.6 |
| 25.9 | 19.54 | (52.27, 0.04, **98.75**) | 0.0 |
| 27.5 | 23.50 | (70.44, 0.00, 14.09) | 0.0 — airborne: from here the velocity is consistent |

| # | finding | lean |
|---|---|---|
| ① | ⛔ while it stands and rolls on the deck its `LinearVelocity.z` is **98–117 m/s** though its z never changes — the IG dead-reckons by it, so between samples the jet is drawn tens of metres above the deck, then snaps back: the user's "jumps high above the carrier and flutters" | ⭐ a deck-bound aircraft's velocity is its deck velocity (z = the deck's, 0 for a stopped carrier) — looks like a climb rate (or the speed) written into z before lift-off |
| ② | ⚠ before its run it turns a full circle on the deck (yaw 0 → 180 → 0 over ~15 s, from 5 s) at ~1.5 m/s | realism — is the taxi meant to circle? if not, a separate row |

The IG shows HROT's data as sent (no clamp of its own): once ① is fixed the jet rolls on the deck in Unreal too. ⭐ The trace flag is in the IG for any re-check.
