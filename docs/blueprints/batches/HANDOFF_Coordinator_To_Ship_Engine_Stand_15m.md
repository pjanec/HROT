<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the row table, then the measured basis
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §9 SP-3 (the engine stand, revised by R-4459) and SP-4 (every fire + 15 m, kept)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b FireResponse (yours: the engine stand is where your play sends the engine)
  - docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — §6.2 F-2 (StreamLandsInsideTest; water douses only its own side of a wall)
  - docs/blueprints/batches/DECISIONS_Backend.md — "CE-13322 the engine's stand" (backend's 2 m lean, REJECTED by the user)
-->
# HANDOFF — coordinator → ship: the fire engine's stand stays 15 m from the fire, and is found (`2026-12-29`, R-4459)

Dispatched at `5467f3147f`. Your scope is FROZEN at that sha. **After CE-13348 and CE-13349.**

🔒 User, `2026-12-29`: *"is 2 meters from the big fire safe?"* → *"yes, keep 15 m and give it to ship"* (R-4459). ⭐ Backend's lean (the engine alone at the
2 m keep-out) is REJECTED: 2 m from a burning room's circle is against the wall — heat, glass, the collapse zone.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13350** — the engine stand at 15 m | ⭐ `FindEngineStand` keeps `HazardTest` at 15 m (SP-4, unchanged). ⭐ It no longer FILTERS on the roof monitor's stream landing inside the room — that is what left no stand on `living-town` (backend, DECISIONS_Backend CE-13322). ⭐ Instead: a vehicle stand outside the 15 m, within the crews' reach of the house (their `Extinguish` finds its own hose stand, R-2037 — use the existing hose / stream data for the distance, say the number), and **SCORED** toward stands from which the monitor's stream goes in through an opening (`StreamLandsInsideTest` as a preference, not a filter). ⭐ `FirefightBehavior` plays the monitor only when its stream enters the room; ⛔ otherwise it does not play it at the wall (water on an outside wall douses nothing — `FireDousing.SameSide`) | `FindEngineStand` answers on `living-town` with the hazard test ON (rail, red-proved: the old filter restored ⇒ no answer); `ir-blast-fire`'s engine rows put back (backend left them out) and passing; your FireResponse play drives the engine there; SP-3 in PLAN and Urban Incident §16b updated to the as-built |

⭐ **Not in scope — a design question for the user, do not build:** whether water on the OUTSIDE of a burning building should cool it or slow the spread (a
defensive exterior attack). Today it does nothing by design (Water Jets §6.2). If your scenario shows the engine useless without it, report it with a lean.

⭐ Report with the gate contract (CLAUDE.md) and ONE SMOKE row covering CE-13348, CE-13349 and this.

## The measured basis (coordinator)

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a fire is a circle the size of the burning room; margins are measured from its EDGE | ✅ `FireZones.cs` (`Collect`: centre + `spot.Radius`), `SceneQueries.cs:266-294` `HazardTest.FireMarginMetres = 15` | ✅ SP-4 "every fire + 15 m" |
| the engine stand FILTERS on the stream landing inside the room | ✅ `SceneTemplates.cs` `FindEngineStand` → `StreamLandsInsideTest` (FilterExpensive) | ⚠ SP-3 (the coordinator's default, now revised) |
| water on the outside wall douses nothing | ✅ `HoseStand.cs:13` "on the outside wall it puts nothing out" (`FireDousing.SameSide`) | ✅ Water Jets §6.2 F-2 |
| the crews already fight the inside, room by room; the monitor plays on the nearest spot | ✅ `FirefightBehavior.cs:40` | ✅ FR-5 "orders the existing ones" |
| no stand passes on living-town with both filters | ✅ backend measured (DECISIONS_Backend CE-13322): candidates 17–19 m from the fire, the monitor enters a window only from about there | — |
