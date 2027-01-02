<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the rows
-->
# HANDOFF — coordinator → tutorial: the car theft search and the carjacker, as the user saw them live — CE-13491, CE-13492 (`2027-01-02`)

Dispatched at `0b7f4d195b`. Your scope is FROZEN at `0b7f4d195b`; documents that change after it are FYI only. Mark `🟡 BUILDING` + push first. Each row carries its DONE WHEN (R-4478). You built the stolen-car drive (CE-13466) and the police stances (CE-13472). ⛔ No submarines.

| row | what |
|---|---|
| **CE-13491** | THE SEARCH NEVER LOOKS IN THE STOLEN CAR (the USER live, the thief possessed — [note](NOTE_UnrealIg_To_Coordinator_Car_Theft_Search.md)): *"when possessed car thief stays in the car, police officer searching the place wont find him, going around the area, while the stolen car with the thief is standing on the street"* ⇒ the stolen car is the first place the search looks; a man seated in it is found (AI thief or player). ✅ DONE WHEN: a variant of `lc-showcase-car-theft` with the thief staying seated in the stopped car — the officer reaches the car within 60 s of the search starting and the thief is held; the showcase's rows green. |
| **CE-13492** | THE CARJACKER (the USER live — [note](NOTE_UnrealIg_To_Coordinator_Carjacking_Seat.md)): ⛔ *"carjacker pulls out the driver, but then … go around the car to front right passenger seat and gets in (should use drivers seat)"* — he boards door 1 seat 1 (a passenger) after emptying seat 0 through door 0 ⇒ he takes the seat he emptied, by that door, and drives · ⛔ *"the carjacker probably dashed as if under fire (alternating prone-crouched forward-prone when moving)"* ⇒ a criminal with no one shooting at him runs upright (the CE-13472 rule: no crouch / prone without a threat). ✅ DONE WHEN in `lc-showcase-carjacking`: the carjacker boards by door 0 into seat 0 and drives off · no crouched / prone stance for him while nobody fires at him (a realism row) · its rows green. |
