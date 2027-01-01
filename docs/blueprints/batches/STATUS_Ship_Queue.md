<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2026-12-31` 23:45)

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-13394 · CE-15028 · CE-3794 · CE-16043** (a ramp and those on their way over it) | BUILT, rails red-proved, scenarios pass · 📄 [§5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md) · [note](NOTE_Ship_To_Coordinator_CE13394_The_Ramp_Closed_On_Them.md) | strict parallel, 1 / 4 / 8 threads, smoke; then close the rows and put the gates in the note |
| **CE-13403** (`lc-showcase-patrol-notices`, the nice city) | scenario written, first run pending | its rows, golden, `preview.jpg` (`scripts/thumbnails.py --scenarios`). ⚠ "Notices a FIRE" was never built (CE-13373 sees a man down, a fight, a crime): tell the coordinator |

## NOT IN THE QUEUE ANY MORE
CE-13324 / CE-13325 (EmergencyRun, the way home): DONE `2026-12-29`.

## PARKED
CE-16038 · CE-16039 (a swimmer to a seat on a long hull) · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario
