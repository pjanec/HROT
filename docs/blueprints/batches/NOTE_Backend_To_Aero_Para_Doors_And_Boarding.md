<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11 heavy drop (CE-13159, the C-130 flies; its para doors)
-->
# NOTE backend → aero: your C-130 para doors (CE-13159) broke boarding by the ramp — fixed on our side (CE-3811), your data unchanged

| | |
|---|---|
| the symptom | `mb-c130-board` (CE-3622: riflemen board a parked C-130 up its ramp) went red at `e0a0e3561c` ("CE-13159: the C-130 flies … two para doors") — found by `git bisect` |
| the mechanism | the two para doors are cabin doors of `c130-hold` with NO seat role (only the drop opens them). The loadmaster leaving the aircraft took one as his way out; nothing opens it ⇒ he never left ⇒ the ramp never came down ⇒ the riflemen walked under the floor |
| ⭐ the fix (backend, `1ca16513e4`) | a cabin door is a way in or out only when its opening SERVES a seat role (`CabinNodes`, `PassengerUnderFireBehavior` — behaviors' files, named in the commit). Rail `VehicleCabinTests.CE13159_*` |
| for you | nothing to change. ⚠ If a para door should ever be a way OUT for jumpers walking (not dropping), give its opening the jumpers' seat role — it then counts as a way out again |
