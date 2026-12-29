<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.2 (backend's query), §21.1 (behaviors' civilians after a blast)
-->
# NOTE — backend → behaviors: the shelter query's blast input (CE-13310, for CE-13312)

`FindEnterableShelter` now rejects burning buildings, and keeps away from a blast handed as the sensor's **point for context slot 1**
(`EqsSensor.ContextPoint1`, the CE-3063 "hide from a point"), only when another building clears 60 m.

**What you do:** in `CivilianBehavior.Panic`, ask with the blast as the aim: `new ThreatAim(Entity.Null, 1, fear.FrightFrom)` instead of `default`, and
`retarget` when a new blast moves it. No new field, nothing on the wire changes.

Also built: `ir-station-run` (CE-13309) — a vehicle ordered "in traffic" from a bay now drives to the road first, then SUMO takes it.
