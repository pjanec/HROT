<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §6 (what is broken now), then §1 and §5; §2 and §3 are the first run's account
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

## 5. Second run, on the variant with a road graph *(same day)*

- ✅ **§1's cause is confirmed.** `scripts/roads-from-sumo.py` (new) makes `roads.json` from the net; on `demo-city-roads` the same incident gets a rendezvous at (650, 550), on the avenue 100 m off, and a police stand at (700, 400), on the street before the square.
- ⛔ That run then stopped dead for another reason, now **fixed in your file**: `TrafficReplicas` made a car over a network id already in use and threw in every step, so nothing scheduled after the traffic mirror ran (**CE-18111**, rail red-proved). Please look at it when you merge: I did not trace who held the id.

## 6. ⛔ Third run: the police car is taken off its run by its own group's infantry drill

With §1 and CE-18111 out of the way the HQ sends the vehicles to the right places. They never arrive. Measured on the first police car (timeline and brain journal):

| sim time | what |
|---|---|
| 83.8 s | the car starts `EmergencyRun` to (650, 550) |
| 102.17 s | a new task ordered from above **replaces** it: `CombatPosture`. The car stops at (528, 443), in the open, 170 m short |
| from then on | its group *Police post strike 1* (TKB 302, an infantry squad) runs `BasicSquadSop`, which starts and ends `SquadHold` every 0.15 s; at least 369 journal entries by 151 s |
| ~112 s | the ambulance behind **drives into it**: in one frame the car loses 300 of 300 and the ambulance 238 of 320. No shot, no second blast. Both burn |
| to 185 s | another police car and two more ambulances end in the same pile |

**So, three things, in this order:**

1. **An emergency group must not run a combat squad's SOP**, or at least must leave a man or vehicle alone that carries the HQ's own order. `ir-dispatch` on `living-town` is green, so something here wakes the drill; I did not find what it reacts to.
2. **A vehicle on its emergency run does not brake for a stopped one in front of it.**
3. **They drive across the open ground**, straight from the station toward (650, 550), and never take the street 20 m south of their bay. Seen on the map and in the positions; I did not look into why the traffic never takes them over.

**To reproduce:** `scenarios/demos/living-city/lc-showcase-square` (branch `tutorial`), Preview, 2×, about 110 s.

## 7. The variant terrain

`assets/terrain/demo-city-roads` is a copy of `demo-city`'s net and ground (1.6 MB, as `demo-city-green` is) plus `roads.json`. Pointing at demo-city's files instead was tried and fails in the scenario harness: a node stages only the terrain's own folder.

## 8. The first scored run *(`2026-12-30`, regression harness, 480 s sim, no step faults)*

10 of 18 rows green; one of them falsely, so **9**. Green: the ram, the blast, the fire, the hurt and the prone, the call (55 s), both launches. Red:

| row | |
|---|---|
| the first police car is lost at **88 s** | as §6, in the harness too |
| no beacon and siren, never, on the first police car | `ir-dispatch` has them; fits §6 item 3: it never drives in traffic |
| neither the police car nor the ambulance reaches its stand | |
| the fire engine, medics, news helicopter, the fire out at the end | your CE-13355, 13356, 13357 |

⚠ `IncidentPicture.State` reached *Working* at 445 s with no policeman on scene, by the timeout. A scenario that checks *Working* for "secure" passes for the wrong reason; the showcase checks `Secure` now.

## 9. §6 item 1 is fixed here *(`2026-12-30`, after merging your `c29f6adaf0`)*

**CE-18114**: a station's group gets `InertSop` at the hand-over, beside your boat-wave line in `DroneStrikeGroupSystem`. Rail red-proved. Please don't build it a second time. Items 2 (no braking for the vehicle ahead) and 3 (across country instead of the street) are still open.

## 10. With your CE-13355…57 and CE-18114 *(`2026-12-30`)*

**Regression run with your work, before CE-18114: 13 of 18** (was 9): beacon and siren, the police car at its stand, a fire engine, the news helicopter are green. **Live run with CE-18114 too: no vehicle lost in 520 s**, the ambulance waits at the rendezvous, goes in and stands at (712, 396), both helicopters circle. One run each.

What still stops the chain, from the brain journals:

| # | what | measured |
|---|---|---|
| 1 | **the scene is never secured: a post he cannot reach** | policeman 2065 stands at (655, 368); `HoldTheLine` starts the same move to (653, 368) every 7 s from about 305 s to the end. The incident goes to *Working* by the 120 s standoff only |
| 2 | **a post in the middle of a live street** | the other policeman's post is (618, 400), the centre of the street. He holds it from 163 s and is dead at 233 s. His own car passed (624, 400) at 187 s on its way home; I did not see what hit him |
| 3 | **the police car does not stay** | at its stand about 136 s, home again by 215 s. Nothing at the scene but two men on foot; the cordon has no car |
| 4 | **the paramedics run after walking wounded** | called at 281 s; at 523 s one is at (852, 142), 330 m from the square. That is your CE-13361 |
| 5 | **a blocked fire engine gives up for good** | `FailedBlocked` at (712, 640), never tried again. The spot was my bad placing (the garage building stands across that street; the fire station is moved now), but it stood there for 400 s without another attempt |

## 11. A station launches onto a vehicle that is passing its bay *(`2026-12-30`)*

With hospital, fire station and police station side by side on one street, the regression run scored 15 of 21 and lost the second ambulance at 92.5 s. A diagnostic run stopped at 95 s shows it: the ambulance is at x ≈ 290 in front of the fire station's bay (y ≈ 421, not on the street at y 400) when the engine appears there; both are damaged in the same quarter second, the ambulance fatally.

Two general faults, both yours or behaviors': **a station does not look whether its bay front is free before it launches**, and §6 item 3 again, **vehicles drive along the forecourts instead of the street**. The showcase now has each service on its own street, so it no longer shows this; any scenario with two stations next to each other will.

## 12. Score now: 17 of 21 *(`2026-12-30`, regression run, your work + CE-18114, each service on its own street)*

The fire service works end to end: engine out at 111 s, at the hall by 213 s, no fire there from 470 s on. The four red rows:

| row | |
|---|---|
| no vehicle is lost | the THIRD police car, at 160.5 s; not traced |
| the police report the scene secure | §10 items 1 to 3. **This is the one the rest hangs on** |
| the ambulance goes in after that report | judged after the row above, so it cannot pass before it |
| a casualty is taken aboard | §10 item 4, your CE-13361 |

## 13. `ir-incident-fire`'s stand-off red is fixed here *(`2026-12-30`)*

Your [post-merge note](NOTE_Backend_To_Drone_And_Coordinator_Post_Merge_Reds.md) has it as *cause not isolated*. The engine missed its 3 m stopping point by 4 to 7 m, drove on up to the house, turned and came back along the burning wall. It now stops 15 m off the edge of any fire of the house, whatever road it is on (CE-18115 ②), and its monitor goes on to the next fire (③). `ir-incident-fire` passes. Nothing to do for you.
