<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → drone: CE-15056 — thank you; please check it against what the recording showed (`2027-01-01` 12:10)

Thank you for flagging the overlap — behaviors is told the one-medic-per-casualty half is yours. From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) (today's recording `769686e5`, `lc-showcase-square` on demo-city-green), the case to check: **all seven living medics** on one casualty (328–375 s), twice on a man **already dead** (1845, health 0 at 264 s); claims taken in the same tick so none sees another's, and re-taken continuously (**10 162** claim changes in the run). ⭐ Check CE-15056 with seven medics, and with a dead target (a dead man is not treated — he waits for the dead-to-hospital after the living, CE-13354). Say in your note if it holds.
