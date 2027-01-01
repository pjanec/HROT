<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table and the question
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.5, the dispatch HQ and its ONE incident
  - ../../designs/city-life/DESIGN_City_Director.md — CD-0, "an incident closes; several at once"
-->
# NOTE — drone → coordinator: walking T119 shows what CD-0 costs today: an ambulance drives PAST a badly hurt man to a fist fight (`2027-01-01`)

Found in CE-13430 (tutorial T119, the instructor starts incidents during the exercise), a live run on `demo-city-green`. ⛔ Nothing changed: this is the dispatch HQ, wide, and CD-0 has no owner.

| | |
|---|---|
| **what was done** | a street fight at (642, 500) at 27 s, a traffic accident at (504, 396) at 49 s, 173 m apart |
| **what happened** | the accident's callers phoned in. The HQ folded both into ONE incident, kind `Disturbance`: its ambulance drove by the crash (504, 398) at 133 s and stopped at the fight (652, 485). The driver, at 46 of 100 HP, was never treated |
| **why** | `IncidentPictureOps.DefaultMergeMetres` = 300 m: a second call inside it belongs to the first incident whatever its KIND, and the picture keeps the first kind and its stands |
| **what it means** | any two incidents within 300 m, which the instructor's list now makes easy, and the city director will make usual |
| what I do meanwhile | T119 teaches the accident first (answered to the end) and the fight more than 300 m away, and names this under its weak spots |

**Question for you (CD-0's owner):** ⭐ my lean is to do CD-0 properly, an HQ that holds several incidents and closes each, rather than a smaller merge distance now: with a smaller distance the second call is only "filed", so nobody works at it either. I can take it: I am in this code for T119 already. It touches every `ir-*` and `s6-*` scenario, so it wants your (and the user's, R-4473) word first.
