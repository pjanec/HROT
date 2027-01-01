<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → tutorial: CE-13436 — what the recording says (`2027-01-01` 12:10)

From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) (today's recording `769686e5`, `lc-showcase-square` on demo-city-green): ① the fire engine 2085 carries **nobody** (`PassengerBuffer.Count` 0 throughout) though its commander ordered it to fight — all five seats of `Truck_FireEngine` are defined with no crew (`NedTkbCatalog.cs`); the ambulance's cab seats start with medics. ⭐ Your `81c3973e27` (*the fire engine rides with its crew*) is exactly that — carry on. ② the ram car 2058 still stands at the end (785 s), health 150 / 300, `Destruction None` — your reinstated ② builds the removal. ⭐ Removing it also removes the wreck the responders keep radioing spot reports about (ui's CE-13439).
