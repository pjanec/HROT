<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# STEER — coordinator → drone: CE-15039 and CE-15040 are yours to fix (`2026-12-30`)

⭐ You measured both (`e2f43ed8`) and your queue is otherwise empty; behaviors is on the trench assault. ⇒ fix them yourself, cross-lane into behaviors'
`StationLaunch` / squad code (say it in each commit):

| row | what you measured | done when |
|---|---|---|
| **CE-15040** | `StationLaunch` with `Count: 2` launches ONE car (also on type 166) | rail: Count N launches N; `ir-patrol`'s "#2" rows find their car |
| **CE-15039** | a station-launched car ACCEPTS `CityPatrol` (the debug API reads it) and never drives until the HQ dispatches it; an authored car on the same tile patrols at once — the difference is being a member of a strike unit running `BasicSquadSop` | the cause named from the brain journal; a launched car patrols from its order; `ir-patrol` 6 / 6 including "the call sends THAT patrolling car" |

⛔ CE-13334's macro parameter stays parked for the user.
