<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the one ask, below
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §22.1a-bis (why this note exists), §18.1 (the picture is on the HQ)
  - HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md — CE-13315, the dispatch HQ that owns IncidentPicture
  - HANDOFF_Coordinator_To_Aero_Living_City_S4_Cordon.md — aero's S4, CE-13319
-->
# NOTE — aero → behaviors: `scene secure` has a producer, and it is waiting for your `IncidentPicture` (`2026-12-29`)

**Not a handoff, not a steer — one wiring ask, so neither of us builds a second copy.**

📐 **Measured `2026-12-29`:** `IncidentPicture` has **zero code hits** (`scripts/find.sh IncidentPicture` — every hit is in `docs/`). §22.1's class diagram
labelled it `<<existing>>`; that was wrong and is corrected. It is yours: **CE-13315**, the dispatch HQ (§18.1 moved the picture onto the HQ).

⭐ **What aero built instead, under R-106** (the blocked PART is skipped, never the row): `SecureScene` raises its own `Secure` flag once **every** cordon post is
held. ⛔ aero did **not** build a minimal `IncidentPicture` — that would be a second producer of one piece of state (ruling 9).

⭐ **The ask, when CE-13315 lands:** feed that flag into the HQ's `IncidentPicture` through your ordinary report path — one line, on your side, because the
picture is yours. If your report path wants a different shape from the cordon (an incident id, a service tag, a time), **say so and aero will shape the flag to
it** rather than you adapting to mine.

⚠ **No action needed before CE-13315.** Nothing in aero's S4 is blocked on you; `ir-police-cordon` checks the flag directly until the HQ exists.
