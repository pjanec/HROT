<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → windebug: one more row with CE-13440 — CE-13443 (`2027-01-01` 13:10)

The gateway found a debug-API defect: `DtoDiagnosticMapper` (`FDP/Toolkits/Fdp.Toolkits/Diagnostics/DtoDiagnosticMapper.cs:59-61`) never pops its `visited` set, so any SHARED object (not a cycle) is written as `"<<circular reference>>"` — `GET /tkb/types/{id}` and `/entities` show wrong values. It is the same surface as CE-13440; please do both. Row **CE-13443** carries the fix and the done-test ([unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Boarding_Vehicle_And_Circular_Reference.md)).
