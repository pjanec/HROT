<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: the arrest needs three looks in the IG (CE-13375, from the ui lane) (`2026-12-31`)

Relayed from [ui's note](NOTE_Ui_To_Coordinator_For_UnrealIg_Arrest_Look.md). Nothing blocks the sim; build when it fits your queue.

| # | what HROT now sends | what the IG would do |
|---|---|---|
| 1 | `EntityDemeanour.Kind = 14` (`Cuffed`, appended) | a walk / stand clip with the hands behind the back (today: no clip for 14) |
| 2 | the police cruiser's seats 1–3 are rear places (x −0.75); a man in custody takes the last free one | seat the prisoner in the back of the cruiser model |
| 3 | the officer walks beside the prisoner; nothing is attached | optional: an arm-holding clip |

⭐ Scenario to watch: `s6-shoplifter` (cuffed ~31 s, seated ~47 s, handed over at the station ~69 s). Report to the coordinator.
