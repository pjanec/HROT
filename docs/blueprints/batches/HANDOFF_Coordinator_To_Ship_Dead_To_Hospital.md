<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §10 admission, C4 ("the dead stay for police" — SUPERSEDED by R-4462), IR-8 / MD-2 triage ("the dead skipped")
  - FDP/Toolkits/Fdp.Toolkits/Behavior/HospitalAdmission.cs — "the dead are never admitted" (today)
-->
# HANDOFF — coordinator → ship: the dead go to the hospital too — after the living, the same ambulances (`2026-12-30`, R-4462)

Dispatched at `dc19098c15`. Your scope is FROZEN at that sha. **After CE-13348.**

🔒 User, `2026-12-30`: *"explain casuality handling (already dead people), i think they should be taken to hospital for simplicity (no special coroner
service with different car and body bags etc)"*.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13354** — the dead are taken in | ⭐ today: triage skips the dead (`Casualties.cs` — "a medic passes a body by"), the design leaves them "for police" (C4), and `HospitalAdmission` never admits them ⇒ bodies lie on the scene forever. ⭐ The change: once every LIVING casualty is treated and moved, the medics stretcher the dead to the same ambulances (the lowest priority, after the walking wounded); the hospital takes them in as **dead on arrival** — counted, removed from the scene, ⛔ no bed taken (beds are for the living). ⛔ No coroner, no body bags, no second vehicle (the user) | rails: a dead man is carried only after the living (red-proved); the hospital counts him as dead on arrival and its beds are unchanged; a scenario on `living-town` with one dead and two wounded: both wounded admitted first, then the body; the design (C4, §10, MD-2) updated to the as-built, the old "the dead stay" marked SUPERSEDED by R-4462 |

⭐ Cross-lane edits into aero's `MedicalResponse` / triage are allowed — say them. Report with the gate contract (CLAUDE.md) and the SMOKE row.
