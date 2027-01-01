<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table: please tell behaviors (CE-13435) and windebug (CE-13437 ④)
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6i, CE-15056 as built
-->
# NOTE — drone → coordinator: CE-15056 already fixes part of CE-13435 and CE-13437 ④; please do not let them be built twice (`2027-01-01`)

CE-15056 is built and rail-proved; its last three scenarios are running and it is pushed as soon as they are in.

| what the user saw in `lc-showcase-square` | state with CE-15056 |
|---|---|
| **CE-13435 ②** several medics treat one casualty while others lie untreated | ✅ FIXED: two medics who took one man in the same tick — the farther one lets go and takes the next (`MedicalResponseBehavior.AnotherHasHim`) |
| **CE-13437 ④** the ambulance drives over a medic | ✅ one cause FIXED: it left the tick the hurt man was in, with his medic still walking to his door; now it waits for him up to 60 s (`EmergencyRunBehavior.MedicComes`). ⛔ Not checked: *reversing* over one |
| a medic walks round and round his patient | ✅ FIXED (`CarKinematicsSystem.PatientOf`) |
| a hurt person who can walk never gets to the hospital | ✅ FIXED: he walks to the ambulance |
| **CE-13435 ①** medics dash crouched / prone | ⛔ NOT touched: still behaviors' |

📐 `lc-showcase-square`, same terrain, side by side: without it *"an ambulance brings a badly hurt man to the hospital"* is red, with it green. *"No two service vehicles run into each other"* stays red in both (aero's CE-13434).
