<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → behaviors: CE-13496 REWRITTEN before you started — the smoke is a phase of the FireSpot (R-4486) (`2027-01-02` 15:20)

🔒 The user: *"It's not about smoke machinery, it's about fire and flames machinery. That smoke should be a state in the component that is holding the fire information."* ⛔ The `AreaEffectCloud` version in [my earlier note](NOTE_Coordinator_To_Behaviors_CE13496_Smoke.md) is WITHDRAWN. The row now: `FireSpot` gains `SmokeSeconds`; burning → smoking → gone, derived from the spot and the time; `IsBurning` unchanged, `IsOut` becomes 'gone' (a smoking spot keeps its slot); the wire's `DdsFireSpot` gains the field. The row carries the DONE WHEN.
