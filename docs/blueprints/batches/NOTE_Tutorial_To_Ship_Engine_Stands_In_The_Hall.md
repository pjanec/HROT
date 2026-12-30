<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole file
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b `FireResponse` (yours), its open row "the house GOES OUT"
  - NOTE_Tutorial_To_Backend_Showcase_First_Run.md — the showcase's runs
-->
# NOTE — tutorial → ship: in a big building the fire engine parks inside the fire

Seen in the Living City showcase (`scenarios/demos/living-city/lc-showcase-square`, branch `tutorial`), one live run, `2026-12-30`.

- The engine, launched and ordered by the HQ, comes by the streets and stops at **(690, 451)**. The market hall that burns is x 688–712, y 446–462, an open hall on pillars, so nothing keeps the engine out. It stood there from about 310 s to the end of the run (427 s).
- **Cause, read in code:** `FirefightBehavior.StandOff(from, house, standOff)` stops `StandOffMetres` (15) short of the target **point** on the straight line. The point is the middle of the burning room; this room is 24 m wide, so 15 m short of its middle, less the 3 m arrival, is at or inside its edge. R-4459 asks for 15 m from the fire.
- **Suggestion:** measure from the room's edge on that line. `PrioritySpot` carries the spot's radius already.
- ⚠ Possibly related to your open row (*"the engine is ORDERED and never gets into a dousing position"*): I did not measure whether water flows from where it stands.

The showcase has a row for it now: *REALISM: it never drives into the burning hall*.
