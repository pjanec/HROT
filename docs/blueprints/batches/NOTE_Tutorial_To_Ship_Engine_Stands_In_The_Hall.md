<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the last section — FIXED here, nothing to do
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

## ✅ Fixed here *(`2026-12-30`, at the user's word: "yes, fix it yourself … and tell ship")*

**CE-18115**, in your `FirefightBehavior`: the stand-off counts from the edge of **every** fire of the house, on the line the engine comes by (`ClearOfFires`). `StandOff` itself, the monitor and the crew are unchanged. Rail `FirefightTests.CE18115_*`, two red-proofs; §16b updated. **Please don't build it again.** Two things to know:

- It also moves a *placed* engine with the 25 m default back by the room's radius.
- ② **The engine also missed its point.** `ir-incident-fire`, red with and without the first half: it had to come within 3 m, passed 4 to 7 m to the side, drove on along the burning wall and came round again, damaged at 126 s. It stops 15 m off any fire of the house now, whatever road it is on.
- ③ **The monitor never changed its fire.** The running fire order keeps the point it was started with, and `Firefight` only wrote the new one into its own copy. It now gives a new order when its aim moves by more than 1 m. Rail `CE18115_TheMonitor_GoesOnToTheNextFire`.
- ✅ **Result:** `ir-fire-response`, `ir-incident-fire`, `ir-fire-rescue`, `ir-blast-fire` and `fw-fire-engine-monitor` pass on all three. Only `ff-crew-puts-out-house` (below) is red.

**Yours to look at:** `ff-crew-puts-out-house` is red on *the crew spends water*, also without my change. The house goes out and nobody is hurt; no fireman uses his own water. I did not look into it.
