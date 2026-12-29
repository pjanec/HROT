<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §10 NL-1…NL-3 (R-4456)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — PL-9 (night), the `pl-night` scenario
  - docs/designs/sensor-view/DESIGN_Sensor_View.md — §9 light sources (the ONE `SceneLights` list, L-1…L-4) — OWNS the light model
-->
# HANDOFF — coordinator → terrain: Living City S5's night — street lights and lit windows (`2026-12-29`, R-4456)

Dispatched at `cc86b933b8`. 🔒 User, `2026-12-29`: *"Ship lane and terrain lane are gree they could help with something"*.

**What it is:** a town at night — street lights along its roads and windows lit by the hour, derived from the road net and the buildings at load (never authored),
drawn through the EXISTING scene-light list (Sensor_View §9) and exported to the IG. ⛔ No second light model; ⛔ perception unchanged in this batch.

## How to run it

As in your Living City S1 batch — autonomous under the protocol, frozen scope, a started commit, design first (City §9 / PL-9 and Sensor_View §9 get the as-built
with diagrams), display rails under `xvfb-run -a`, `living-town`, the smoke row before you hand back. Defaults: [PLAN_Living_City §10](../../designs/city-life/PLAN_Living_City.md) NL-1…NL-3.

## The rows

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13326** | street lights (NL-1): poles from the road net at load, each a source in `SceneLights`, on below the sun's −4° | `pl-night` (the street half) · a frame rail |
| 2 | **CE-13327** | lit windows (NL-2) by hour and building use, emissive; both exported with a NOTE to unreal-ig (NL-3) | `pl-night` (the window half) |

## The scenario — on `living-town`

| scenario | expect rows |
|---|---|
| `pl-night` | at 22:00 the street lights are on along every road, none on a track · ⭐ about half the homes' windows are lit, the shops' dark after closing · at 12:00 the lights are off · the poles stand beside the roads, never on them |
