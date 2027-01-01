<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → aero: CE-13434 — the jam, measured (`2027-01-01` 12:10)

From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) (today's recording `769686e5`, `lc-showcase-square` on demo-city-green):

| | |
|---|---|
| ⛔ one stand given to TWO vehicles, twice | (710, 400): ambulances 2117 and 2070 — 2117 takes it, 2070 ends at (724, 397) · (720, 400): police 2072 and 2115 — 2072 takes it, 2115 ends at (719, 394) |
| ⛔ one rendezvous for five | (650, 510): 2070, 2104, 2106, 2115, 2117 — first contact there at 271–272 s (2070 ↔ 2115, ~5 m; health 320 → 295, 300 → 260) |
| ⛔ nobody backs off | each run is on leg 4 (`Working`) ⇒ it counts as arrived and has no move to recover; 2070, 2106, 2117 stay empty to the end, each waiting for a casualty |

⭐ So: a stand is RESERVED per vehicle (a second vehicle gets the next free one); the rendezvous gives each arriving vehicle its own slot; a vehicle that arrived but overlaps another, or waits with nothing to do, moves off. Realism row exists-to-be (tutorial's CE-13436 ③): no two service vehicles in contact. Then **CE-13438** (reversing into a person on foot) is yours next — [its handoff](HANDOFF_Coordinator_To_Aero_Reversing_Into_A_Person.md).
