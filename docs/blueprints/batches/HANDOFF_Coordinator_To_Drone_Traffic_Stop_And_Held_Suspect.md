<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the rows
-->
# HANDOFF — coordinator → drone: the taxi broke s6-traffic-stop (first), then the held suspect's second car — CE-13482, CE-13479 (`2027-01-02`)

Dispatched at `6b11207eb3`. Your scope is FROZEN at `6b11207eb3`; documents that change after it are FYI only. Mark `🟡 BUILDING` + push before the first line of code. Each row carries its DONE WHEN (R-4478). ⛔ No submarines.

| row | what |
|---|---|
| **CE-13482** | THE TAXI TURNED `s6-traffic-stop` RED (ship found it, measured in a clean worktree — [note](NOTE_Ship_To_Coordinator_Taxi_Broke_The_Traffic_Stop.md)): 17/17 at `6e1a957eb8^`, 12/17 at `6e1a957eb8` (CE-13444 stages 2–5) and since; the speeder does not pull over at the kerb, so the officer never reaches its door and it never drives on (Patrol A stops at y ≈ 154.8, the anchor asks ≥ 155). Not a smoke canary. ✅ DONE WHEN: `s6-traffic-stop` 17/17 again with the taxi in; `lc-showcase-taxi` 16/16; the smoke. |
| **CE-13479** | THE SECOND CAR FOR A HELD SUSPECT NEVER COMES (backend's CE-3946 proposal, never filed — [note](NOTE_Backend_To_Coordinator_CE13428_CE13423_Injects_Noticing.md)): in `lc-showcase-noticing` the HQ folded the `SuspectHeld` call (30 m from the open robbery) into the robbery's incident and the held man stayed cuffed on the pavement. ⇒ check it on today's IncidentBook (S2: a call joins its own incident) — the held-suspect call becomes a task of that incident (its lead car comes back for him, or a second car is sent). ✅ DONE WHEN: `lc-showcase-noticing` — the held man is collected and driven to the station; every row green. |
