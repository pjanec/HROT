<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Dispatch_Radio.md — THE design (approved): §3 UML, §4 decisions, §5 scenarios
-->
# HANDOFF — coordinator → drone: the dispatch radio — CE-13499 (`2027-01-02`)

Dispatched at `77374ef385`. Your scope is FROZEN at `77374ef385`; documents that change after it are FYI only. ⭐ Before CE-13430 (T119). Mark `🟡 BUILDING` + push first. The row carries its DONE WHEN (R-4478). Check the design's three diagrams and report match / deviation. ⚠ The incident book's writers (`IncidentMachine`, `IncidentScene`) are also touched by behaviors (CE-13489, CE-13495) — name shared files in your commits. ⛔ No submarines.

| row | what |
|---|---|
| **CE-13499** | THE DISPATCH RADIO ([DESIGN_Dispatch_Radio.md](../../designs/city-life/DESIGN_Dispatch_Radio.md), DR-1…DR-7 approved): the HQ's incident-book changes voiced as radio lines — CallReceived · Dispatch (Control → unit) · Ack ("copy, en route", 1–2 s later) · OnScene · more help requested (ambulance / backup / fire) · Clear — on the existing `SquadReport` (DD-026 Report) with new dispatch kinds (no new topic, no new field; Subtype = the incident kind, Subject = the unit); HROT's civil callsigns (Control · Patrol N · Ambulance N · Engine N · Rescue N — the service + the unit's number in its station's stock, no new state); one channel per HQ (`RadioChannel.NextFreeAt`, no overlaps, sim time); ⛔ no place names (DR-3, the user); the same lines as a text log for the instructor and a checks cue `radio`. ✅ DONE WHEN (full rows: the design §5): `dr-one-call` (new, a shoplifter, one patrol) — CallReceived names Theft · Dispatch to Patrol 1 within 5 s of the book's dispatch · its Ack 1–2 s later · OnScene within 5 s of reaching its stand · Clear when it closes · no two lines overlap · `dr-escalation` (new, a traffic accident with a hurt driver) — the lead's ambulance request, Dispatch to Ambulance 1, its OnScene, every unit sent has a Dispatch and a Clear · `lc-showcase-square`, `lc-showcase-buffalo`, `lc-showcase-window-rescue` — every unit sent has its Dispatch line, every CallReceived precedes its first Dispatch, no overlaps, their rows unchanged · the same lines at 1 / 4 / 8 threads · zero allocation per frame · the smoke · a note with the final Report kind numbers for unreal-ig. |
