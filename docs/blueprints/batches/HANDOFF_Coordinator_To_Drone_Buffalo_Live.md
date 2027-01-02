<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the rows
-->
# HANDOFF — coordinator → drone: the buffalo lives in the live run — CE-13486 (after CE-13479) (`2027-01-02`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. Mark `🟡 BUILDING` + push first. Each row carries its DONE WHEN (R-4478). ⛔ No submarines.

| row | what |
|---|---|
| **CE-13486** | THE BUFFALO LIVES IN THE LIVE RUN (the USER, two live runs — [note](NOTE_UnrealIg_To_Coordinator_Buffalo_Live.md)): run 1 *"none [helicopter] seen. policeman got out of car and was chasing the buffalo"* (the H-13 launched and recovered, the incident Closed at 163.5 s, buffalo Health 100); run 2 *"sniper came, circling CCW around buffalo forever … buffalo not shot down"* (`AnimalHuntFromAir`, the sniper seat 1 exposed, Health 100 to the end). Regression passes while live does not (HROT-live `ff6313b7be`: CE-13465 DONE, not the follow-up `71939b1b2c`). ⇒ debug from the two kept recordings first (R-4475: `/replay/search` for the sniper's shots). ✅ DONE WHEN: in `lc-showcase-buffalo` — regression AND a real-time run — the sniper shoots from the helicopter, the buffalo is down, no policeman on foot near it, the incident closes only after it is down. |
