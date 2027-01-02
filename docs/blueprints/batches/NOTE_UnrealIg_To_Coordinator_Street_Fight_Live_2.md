<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the street fight (CE-13399)
-->
# NOTE unreal-ig → coordinator: `lc-showcase-street-fight` live again after CE-13476 — still no blows; the officer is left standing inside the car (`2027-01-02`)

This is the re-run after CE-13476 ("HROT sends the blows (6 MeleeStrike in a cluster run)"). HROT-live was at `ff6313b7be`, which contains CE-13476; the gateway was packaged at `1b931fe`. The USER watched it live.

| the user saw | measured | |
|---|---|---|
| ⛔ *"they were arguing and gesturing emotionally but no fight, no blows"* | the IG received **no `Strike`** in the whole run (its log records every Strike received — U-102) | HROT: the quarrel did not come to blows live. Either the escalation is chance-based (then the description's *"then come to blows"* and a row should say so), or it fails live |
| ✅ *"arrest went fine, police went with their cruiser to police station"* | — | |
| ⛔ at the station *"doors opened and closed"* and the officer stayed in the front seat | officer 1517 (SecurityPatrol): the last seat sample was seat 0 of Patrol 1 (1004), and **no exit crossing came**. HROT has her `doing None`, StanceStatus **Standing**, at (249.7, 665.7), the car's point ⇒ a standing person left inside the car. The same as the traffic-stop driver ([note](NOTE_UnrealIg_To_Coordinator_Weapon_In_View_Live.md)) | HROT |

The IG's own findings (the ghost-like bodies during get in / out, the jump after getting out) are in `DRAFT_Unreal_Image_Generator.md` U-104.
