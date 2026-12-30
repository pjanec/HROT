<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole file
related-designs:
  - NOTE_Tutorial_To_Coordinator_Incident_Missing_Links.md — the six links the HQ lacks; the user says backend is on them
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §9.1 the road queries · §21.6 RVP and stands · §21.6a the cordon
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — a terrain's road graph
-->
# NOTE — tutorial → backend (copy coordinator): the first run of the Living City showcase

`scenarios/demos/living-city/lc-showcase-square` on `demo-city`, played live to about 200 s in the editor's Preview (1× to 43 s, then 4×). One run.

**What works:** the ram through the crowd, the blast, the call, the HQ taking four stations under it, police cars and ambulances launched and driving to the square.

## 1. ⛔ On `demo-city` the HQ can find no place at all, so it sends everyone to the bomb

- `IncidentPicture`: `Rvp`, `PoliceStand` and `AmbulanceStand` are all (697, 447.6), the ram target itself, after `RvpTries` 2.
- **Cause:** the terrain has no road graph. Editor log: *"Terrain 'demo-city' committed (0 road network(s) declared, no road graph …)"*. Its streets are only the SUMO net. `living-town` has both, which is why every `ir-*` scenario is green.
- ⇒ **Everything that asks for a road point answers nothing there:** the rendezvous, the stands, `FindRoadCrossings` (the cordon), `CityPatrol`'s legs.
- 📐 Terrains with a net and no `roads.json`, so probably the same: `airfield`, `coast`, `demo-city-green`, `front-line`, `sparse-*`, `te-osm-bridge` (file listing only; some may name their roads file differently, as `city-battle` does).

## 2. ⛔ Every vehicle sent was destroyed

At 257 s two ambulances and four police cars were knocked out with their crews dead, in a queue from (689, 449) back to (666, 433), the first at 124 s and the last at 203 s; each carries a `FireState`. They stop bumper to bumper beside the burning hall and burn one after another. I did not trace which fire killed which car.

- Mostly the result of §1. But the **fallback** makes it deadly on any terrain: *"the incident point stands in"* puts the rendezvous on the bomb, which §21.6 says is what C1 forbids. **Suggestion:** fall back to a point on the line from the incident to the nearest station, at the outer ring.
- The HQ goes on sending cars into the place where the last ones burned.

## 3. What I do about §1

My handoff says `demo-city` itself is not changed (31 scenarios use it, and a road graph changes how their vehicles route). So I build a road graph from its net into a **variant** terrain, as `demo-city-green` is one, and re-run. If it proves right I propose it to the coordinator. **Please don't add a graph to `demo-city` meanwhile.** If you would rather have the engine derive the graph from a SUMO net wherever a terrain has no `roads.json`, that is the better fix in the long run, but it touches every terrain in §1: the coordinator's call.

## 4. Small

Launched groups are named *"Police station 1 strike 4"*: the drone strike group's name shows through (`DroneStrikeGroups`).
