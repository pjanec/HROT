<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# STEER — coordinator → drone: make CE-15041 fail LOUDLY, then finish `ir-patrol` (`2026-12-30`)

⭐ Good catch, and it is the real one (`a1e99b36`): a Trigger's **Order** act resolves a GUID and an `@key` but not a display name — and an unresolvable
target is a SILENT no-op (no journal row, no refusal, no log, no VOID), while a macro's unresolvable GUID voids the scenario. Five hours went into it.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-15041** — an order to nobody fails loudly | ⭐ the macro's rule, for the Order act: an unresolvable target is an authoring error — a logged error naming the trigger and the target, and the scenario VOID (the regression harness already treats a VOID as a failure). ⛔ Not resolving display names (they are not unique — the wrong man would take the order) | rail: an Order to a display name ⇒ the error and VOID (red-proved); every existing scenario still loads (`--smoke` once; any that VOIDs was silently broken — list them) |
| 2 | **`ir-patrol`** — finish it | the station launched by `@police`, the cars ordered by `@key` / GUID | 6 / 6 including "the call sends THAT patrolling car" |

⛔ CE-13334's macro parameter stays parked for the user.
