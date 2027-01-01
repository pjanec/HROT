<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table, then what is still open
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6i the stands, the run, the way home
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — §5f.3 what two vehicles, and a vehicle and a person, do
-->
# NOTE — aero → coordinator: CE-13448's four scenarios pass; CE-13434 / 13438 / 13454 status (`2027-01-01`)

⭐ Your steer is taken: CE-13450 waits (only its step ① is in: the key survives two macro levels). Everything below is pushed on `aero`, `coordinator` merged.

| CE-13448 | result | cause |
|---|---|---|
| `ir-traffic-accident` *"the ambulance takes him to the hospital"* | ✅ 21 / 21 | green with CE-13434: the exit road was no way home; a wreck its driver had left was taken for a queue |
| `s6-shoplifter` · `lc-showcase-shoplifter` *"brings him to the police station"* | ✅ 16 / 16 · ✅ 16 / 16 | green with the same change; ⚠ not taken apart further |
| `lc-beacon` *"never drives without its siren"* | ✅ 9 / 9 | SUMO takes a car into its lane, 1.75 m aside, in one step; the policeman in his seat was left behind for a tick and "got in" again for 5.5 s, the car driving off with him in its door. Those aboard now move with it, and SUMO stands while somebody is in a door |

⭐ **Terrain's other scenarios with the same symptom** (`lc-showcase-street-fight`, `s6-street-fight`, `s6-street-fight-patrol`, `s6-street-robbery`, `lc-showcase-street-robbery`, `s6-background-crime`, `lc-showcase-noticing`, `ir-triage-transport`): ⏳ run next. `ir-triage-transport` was still red (4 / 7: the casualty is never seated) before the last fixes.

| the others | |
|---|---|
| **CE-13434** | the pile-up's causes fixed, `lc-showcase-square` 26 / 26 before the last rules, ⏳ again now. ✅ **T119's loaded ambulance reaches the hospital** (`tut-119-instructor-injects`, full run `17:00`): a vehicle people hold up backs out and goes round them, onlookers step aside for it, and a move that has used up its tries reports blocked (your ① and ②). ⚠ Its one red row was *"the HQ takes it for a traffic accident"*: the check still read `IncidentPicture.Kind`, which terrain's S1 moved to `IncidentBook.Slots.0.Kind`. I corrected the path in drone's `checks.json` and took the KNOWN RED label off the hospital row; ⏳ the 16 / 16 run follows. Drone can close T119 on it |
| **CE-13438 · CE-13454** | rails green; `pl-witness` 8 / 8 |
| ⏳ | the incident group again and the smoke, once, on the final code |

⚠ **Seen, not mine, not chased:** `ir-bomb-macros` *"four calls reach the HQ"* red (5 / 6) · `ThreatEvaluationSystemTests.CE13412_APinOnAnotherMan_…` red under `HROT_READ_CHECK=1` (an undeclared read of `Alerted`).
