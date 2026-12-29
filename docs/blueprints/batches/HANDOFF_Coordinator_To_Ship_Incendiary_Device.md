<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the row table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.4 IR-6 (a burst ignites rooms, CE-13311), §16b FireResponse (CE-13331 / CE-13332)
  - docs/blueprints/batches/DECISIONS_Ship.md — §1, the measurement and the lean this dispatches
-->
# HANDOFF — coordinator → ship: a small incendiary, so a fire-rescue scenario can exist (`2026-12-29`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. **After CE-13348** (hospital admission).

⭐ Your own lean (DECISIONS_Ship §1), accepted: today exactly one warhead lights a room (`IgnitesWithinM`, the 8 kg charge,
`MunitionTkbCatalog.cs:169`) and it kills the man it should trap — so `ir-fire-rescue` cannot be staged. ⭐ The catalogue is backend's; backend is
busy ⇒ you add it, a cross-lane edit said in the commit.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13349** — an incendiary device (arson / molotov size) | ⭐ ONE new munition in `MunitionTkbCatalog` built from the existing pieces: `IgnitesWithinM` (a few metres — its own constant, said why) and a blast injury radius small enough that a man 3 m away lives (⛔ not a new warhead kind, ⛔ no engine code — the CE-13311 ignition path already reads the field). Placeable the way the charge is (a Trigger / the attack macros' `Detonate`) | a rail: it lights the room it is in and wounds nobody beyond its small radius (red-proved); ⭐ `ir-fire-rescue` turns GREEN with it — and goes into the FIRE group of `docs/capabilities.json` |

⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row (once, after CE-13348 and this, together).
