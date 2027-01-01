<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.5 the incident picture and machine (OWNS it; design the change there)
  - docs/designs/city-life/DESIGN_City_Director.md — CD-0, why it comes first
  - docs/DESIGN_Scenario_Macros.md — §1.1 the instructor's live incident (needs several)
-->
# HANDOFF — coordinator → terrain: the HQ closes an incident and answers several at once (CD-0) — CE-13432 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now** (you are idle — thank you for G9). 🔒 User: *"do CD-0 now with terrain"*.

| row | what | done when |
|---|---|---|
| **CE-13432** | today the HQ answers ONE incident per run: `IncidentPicture` is one component (Called … Working), nothing closes or removes it (`IncidentPicture.cs:10, :189-207`); a second call is counted into the first (drone measured it walking T119: two incidents 300 m apart become one, the ambulance passes the second hurt man). ⭐ Design the change in the OWNING design — Urban Incident Response §21.5 (INVENTORY, UML) — ⛔ no second incident owner: ① an incident CLOSES when its scene is done (casualties taken, suspect taken, fire out, units released) and its cars / crews are free again; ② the HQ holds SEVERAL open incidents, each with its own place, kind, picture and units; a new call joins an open incident only by place AND kind, else opens one; ③ when units run short, a major before a small one — the waiting one is never dropped | `ir-two-incidents` (a fight, then an accident elsewhere: both answered; the first one's car free again) · drone's T119 case (two 300 m apart, both answered) · each incident feature's `--group` · `lc-showcase-square` still green · the parallel checks · smoke |

⚠ This touches the code EVERY incident uses — ⭐ keep one open incident behaving exactly as today (the groups prove it). ⭐ Neighbours: drone T119 (CE-13430) and backend's instructor inject (CE-13428) both wait for it; ship CE-16046 is in the man-down incident code right now — tell me before editing the same files. ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
