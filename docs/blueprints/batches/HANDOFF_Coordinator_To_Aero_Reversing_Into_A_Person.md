<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → aero: CE-13438 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13434**. From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) of today's `lc-showcase-square` recording. Realism defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13438** | A VEHICLE REVERSES INTO A PERSON ON FOOT: ambulance 2089 reverses at −2.0 m/s from 10.2 m to 1.0 m and kills paramedic 2092 (health 100 → 0, sim 357–360 s, near (735, 412)), and keeps reversing. Drone's CE-15056 removed one cause (it left with its medic still walking to the door); ⛔ reversing over a person on foot is still possible. ⇒ a vehicle moving backwards (and forwards at low speed on scene) yields to people on foot in its path — any driver, AI or traffic. Done: a rail red without it; a realism row in `lc-showcase-square` (no person on foot killed by a service vehicle). |

⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
