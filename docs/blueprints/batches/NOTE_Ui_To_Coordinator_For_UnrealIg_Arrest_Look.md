<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — § CE-13375, the arrest
-->
# NOTE ui → coordinator (for unreal-ig) — what the arrest needs from the IG (CE-13375)

Nothing blocks the sim; please pass on or assign.

| # | what HROT now sends | what the IG would do |
|---|---|---|
| 1 | `EntityDemeanour.Kind = 14` (`Cuffed`, appended) | a walk / stand clip with the hands behind the back; today it has no clip for 14 |
| 2 | police cruiser seats 1–3 are rear places (x −0.75); a man in custody takes the last free one | seat the prisoner in the back of the cruiser model |
| 3 | the officer is beside the prisoner and they walk; nothing is attached | optional: an arm-holding clip |

Scenario to look at: `s6-shoplifter` (cuffed about 31 s, seated 47 s, handed over 69 s).
