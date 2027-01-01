<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → behaviors: the air ambulance hands its patient to the hospital — CE-13456 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **after CE-13455**. Neighbours: drone CE-13426 built the air ambulance showcase; ship CE-16047 (the carry walk around the landed helicopter — not yours).

| row | what |
|---|---|
| **CE-13456** | THE AIR AMBULANCE NEVER HANDS ITS PATIENT TO THE HOSPITAL: 📐 after the roof landing `GET /entities/1002` still holds `PassengerBuffer` {pilot 1520, crew 1521, paramedic 1007, casualty 1005}; the ground ambulance's admission (`HospitalAdmission.AdmitFrom`, called from `EmergencyRunBehavior` at its home leg, CE-15057) is never called for an aircraft landing on the hospital's roof pad. ⇒ one admission for both: landed on the hospital's pad ⇒ the casualty is admitted (a bed of his priority, as the ground ambulance — CE-13354 / R-4466 rules), the paramedic gets out and goes in with him (or stays aboard for the next call — say which, realism first), after the brains' phase (R-4212). ✅ DONE WHEN: in `lc-showcase-air-ambulance` new rows: ① within 60 s of the roof landing the casualty is no longer aboard and is admitted (a bed taken, counted) · ② the paramedic is out of his seat (or the design says why he stays) · ③ the pilot and crewman stay with the machine · every existing row still green (14 / 14); `ir-air-ambulance` and `ir-hospital-admission` green; parallel checks; the smoke. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
