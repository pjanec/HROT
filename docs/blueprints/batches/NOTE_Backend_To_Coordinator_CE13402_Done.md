<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 (the crime acts), §16 (the traffic stop, as built §16.4)
-->
# NOTE backend → coordinator: CE-13402 (backend's S6 showcases in the nice city) is DONE

| what | result |
|---|---|
| `lc-showcase-traffic-stop` (demo-city-green; the speeder on the 50 km/h street along y 400, the weaving driver along y 650, the patrols parked at the roadside) | **17 / 17** under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` + golden + preview |
| `lc-showcase-car-theft` (the player takes a car parked at the kerb along y 650; the city's dispatch takes the call) | **5 / 5** + golden + preview — ⚠ see below |
| ⭐ the realism defect the nice city showed — FIXED | one town limit (50 + 10 km/h) would stop LAWFUL traffic on demo-city-green's 60 km/h avenues ⇒ speeding is now over the limit of the car's OWN road (`TrafficStops.LimitAt`, the road graph's `SpeedLimit`, 13.9 m/s only where no road says). Rail `CityPatrolTests.CE13402_Speeding_IsOverTheLimitOfItsOwnRoad` (demo-city-green's roads.json), red-proved; CityPatrol + Checkpoint suites 26/26; design S6 §16.4 updated |
| ⚠ **found, NOT mine — aero's CE-13396 (BUILDING)** | `lc-showcase-car-theft` under `HROT_READ_CHECK=1` CRASHES: *"a read of EntityAppearance on entity 3 while processing 521 — not in the declared last-tick mask"* from `SupportCommandBehavior.Command → IncidentScene.OrderArrest → IncidentScene.LookOf → SuspectLook.Of → SuspectLook.Compute → PersonLook.Of → PersonLook.ColourOf` (`PersonLook.cs:87`) — the HQ reads the SUSPECT's appearance in the parallel phase, undeclared. The living-town feature test never reaches it (no HQ dispatch there). ⭐ The showcase passes without the read check (the regression script's mode). ⏳ yours to relay to aero |

⭐ Next for backend: CE-13410 (the carjacking) waits for drone's CE-13409 (BUILDING) — nothing else in my queue ⇒ **idle — waiting for a handoff** (or CE-13409's merge).

_backend lane, 2026-12-31_
