<!--STATUS
state: DRAFT — under discussion with the user (2026-12-29), not agreed
updated: 2026-12-29
build-state: DESIGN
current-answer: §3 (the picture) and §4 (the decisions)
stale-below: none
known-conflict: DESIGN_Sensor_View.md §9 (L-1) — `SceneLights` is designed and NOT BUILT (CE-1990, ui, OPEN). This design draws the lamps and windows as SEEN
  sources only; the light they throw on the road waits for CE-1990 (§4 NL-9).
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §10 NL-1…NL-3 (the defaults this builds, R-4456)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — PL-9 (night) and the `pl-night` scenario; this doc is PL-9's as-built
  - docs/designs/sensor-view/DESIGN_Sensor_View.md — §9 OWNS the light model (`SceneLights`, L-1…L-7); this doc adds street lamps as a source kind
  - docs/DESIGN_Glass_Windows.md — OWNS the window panes (`GlassLayer3D`); a lit window is a pane drawn lit
  - docs/designs/city-life/DESIGN_Living_Town.md — the test town; gains one track for the "none on a track" row
  - docs/designs/IG/DESIGN_IG_Export_Tool.md — the export tool; gains a `night` verb
-->
# DESIGN — night lights: street lamps and lit windows *(CE-13326, CE-13327; R-4456)*

A town at night: lamps along its streets, windows lit by the hour and the building's use. ⭐ **Derived at load from the road net and the buildings, never
authored.** One rule (`NightLights`) is read by the 3-D map, the scenario checks and the IG export, so they cannot disagree.

## 1. INVENTORY *(2026-12-29 — one read-only sweep: docs first, then code)*

Queries: `search_graph name_pattern ".*SceneLight.*|.*StreetLight.*|.*LitWindow.*"` (0) · `search_graph ".*Light.*" label Class` (60, vehicle lamps and
traffic signals only) · grep `SceneLights` on `terrain`, `ui`, `backend`, `behaviors` (0 in C#) · grep `SunElevationDeg` · grep `new RoadSegment`.

| piece | ✅ exists (where) | used here as |
|---|---|---|
| the road net at runtime | `RoadNetworkBlob` / `RoadSegment` (`CarKinem/Road/RoadSegment.cs:11`), one builder (`RoadNetworkBuilder.AddSegment`), loaded from `roads.json` (`RoadNetworkLoader`) | the poles' source. ⛔ **no road class** ⇒ NL-4 adds one |
| a road class | only in the SUMO net (`type="highway.residential"`) and `Hrot.Terrain.Synth.RoadClass` — neither reaches the runtime | ⛔ not reused: the runtime net is `roads.json` |
| the panes | `TerrainWorld.PaneLeaves` / `Panes` (every glazed window; a window is glazed unless it says not, `TerrainBuildingExpander.cs:410`), drawn by `GlassLayer3D` | ⭐ a lit window is a pane drawn lit — the one pane owner |
| a building's use | `TerrainBuilding.Template` (`TerrainBuildings.cs:99`); `scripts/terrain_furniture.py` `kind_of` maps a template name to a use | `NightLights.UseOf(template)` — the same name rule |
| the sun | `WeatherField.At(world, p).SunElevationDeg` (`Weather/WeatherField.cs:333`) | the lamps' switch |
| the local hour | `ScenarioTime.Utc(world)` + `ScenarioClock.DisplayUtcOffsetMinutes` (`ScenarioClock.cs:26,101`) | the windows' schedule |
| a lamp drawn as SEEN | `EntityBodyLayer3D.DrawLightPoints` (`Fittings.cs:144`): emissive sphere + halo, `ctx.Emissive` handles every view | the lamp head's look (same calls) |
| the light model | ⛔ `SceneLights` — designed (Sensor_View §9 L-1), **not built** (CE-1990 OPEN) | NL-9: lamps exposed for it; no illumination yet |
| checks reading terrain state | `ConditionBook` cues `window`, `door`, `edge` (`ScenarioVerification.cs`, `WindowHolds` :624) | two new cues, NL-8 |
| IG export | `Hrot.Tools.IgExport` verbs `panels`, `roads`, `parts` | a `night` verb, NL-10 |
| roadside furniture derived from roads | ⛔ none | this is the first |

## 2. The proven solution, and what we take

Procedural city tools and open-world games place street lamps by walking the road splines at a fixed spacing on alternating sides, offset past the kerb,
and skip a spot that lands in a junction or a building; they light windows with an emissive window material whose per-window random threshold is compared
with an hourly "occupancy" curve, so windows come on one by one rather than all at once. ⭐ We take both as they are — each is cheap, deterministic and
needs no authoring. ⛔ We do NOT take real-time lights per window (16 forward lights a frame, Sensor_View L-3) nor shadowed street lighting (L-4).

## 3. The picture

```mermaid
classDiagram
  direction LR
  class RoadSegment { <<existing struct>> P0 T0 P1 T1 LaneWidth LaneCount +Kind }
  class RoadKind { <<NEW enum byte>> Street Track MotorwayLink Path }
  class RoadNetworkBuilder { <<existing>> AddSegment(…, +kind) }
  class RoadNetworkJson { <<existing>> segments[].kind (optional, the OSM highway word) }
  class NightLights { <<NEW static, Fdp.Toolkits Terrain>> Poles(blob) LampsOn(sunDeg) UseOf(template) LitShare(use, hour) PaneLit(pane, use, hour) LocalHour(world) }
  class StreetLamp { <<NEW struct>> At Heading Segment }
  class BuildingUse { <<NEW enum>> None Home Shop Office Public }
  class StreetLightsLayer3D { <<NEW, Hrot.Presentation Map3D>> Draw3D: posts, lamp heads }
  class GlassLayer3D { <<existing>> DrawPane: +a lit pane is warm and emissive }
  class ConditionBook { <<existing>> +streetlights +litwindows cues }
  class NightVerb { <<NEW, IgExport>> night-lights.json }
  class SceneLights { <<CE-1990, NOT BUILT>> }
  RoadNetworkJson --> RoadNetworkBuilder : kind
  RoadNetworkBuilder --> RoadSegment : Kind
  RoadSegment --> RoadKind
  NightLights --> RoadSegment : walks, skips Track / MotorwayLink / Path
  NightLights --> StreetLamp : Poles (cached per blob)
  NightLights --> BuildingUse
  StreetLightsLayer3D --> NightLights
  GlassLayer3D --> NightLights : PaneLit
  ConditionBook --> NightLights
  NightVerb --> NightLights
  StreetLightsLayer3D ..> SceneLights : later — adds each lit lamp (r 12 m)
```
*What the picture shows that prose hid:* every consumer reads ONE static rule, so the map, the checks and the IG cannot place a pole or light a window
differently; the only new runtime state is the pole cache. The dotted edge is the half that waits for CE-1990.

```mermaid
sequenceDiagram
  participant W as world (load)
  participant N as NightLights
  participant S as StreetLightsLayer3D
  participant G as GlassLayer3D
  participant C as ConditionBook (checks)
  W->>N: Poles(road blob) — once per blob, cached
  loop every frame
    S->>N: LampsOn(sun at the eye) · Poles
    S->>S: posts always; heads emissive when on (0 B)
    G->>N: LocalHour(world) · per pane UseOf + PaneLit
    G->>G: a lit pane warm + emissive, else the glass
  end
  C->>N: the same calls at the check's frame
```
*What the picture shows that prose hid:* the checks do not read the drawing — they read the rule the drawing reads, so the scenario judges the rule and
the frame rail judges that it is drawn.

## 4. The decisions *(NL-1…NL-3 are PLAN §10's; NL-4… are this design's)*

| # | decision | why · rejected (one line) |
|---|---|---|
| **NL-1** | a pole every **30 m** along a segment (first at 15 m), **alternating sides**, set back **half the carriageway + 1 m** from the centre line (`LaneWidth · LaneCount / 2 + 1`); a spot within 0.5 m of ANY segment's carriageway (a junction) or inside a building's footprint is skipped; lamp head at 6 m, warm white; ON while the sun at the eye is **below −4°** | PLAN §10 · ⛔ a pole per node — gaps on a long street |
| **NL-2** | `LitShare(use, hour)`, piecewise-linear in the local hour: **Home** 0 at 18:00 → 0.60 at 23:00 → 0.10 at 02:00, 0.10 to 06:00, 0.20 at 07:00, 0 from 08:00; **Shop** 0.9 from 08:00 to 19:00, else 0; **Office** 0.9 from 08:00 to 18:00, else 0; **Public** (hospital, police, fire, news) 0.7 always; **None** (car park, garage) 0. A pane is lit when its seeded threshold `u(pane) < LitShare` ⇒ windows come on one by one | PLAN §10 · ⛔ a building all lit or all dark |
| **NL-3** | the IG gets the poles and the schedule (NL-10); ⛔ perception is unchanged — a lit street does not yet change who sees whom | PLAN §10 |
| **NL-4** | `RoadKind` (byte) on `RoadSegment`, from an OPTIONAL `kind` on a `roads.json` segment (the OSM highway word: `track`, `motorway_link`, `path`, `footway`, `cycleway` → Track / MotorwayLink / Path; anything else or absent → Street) | the runtime net had no class · ⛔ reading the SUMO net's edge type — not every terrain has a net |
| **NL-5** | the rule is ONE static class `NightLights` in `Fdp.Toolkits/Terrain`; the pole list is cached per road blob (a `ConditionalWeakTable`), built on first ask | one owner · ⛔ the layer computing its own poles — the checks would need a copy |
| **NL-6** | `UseOf(template)` by the template's name, the same rule as `terrain_furniture.py kind_of`: `house*` → Home · `shop*`, `store*` → Shop · `office*` → Office · `hospital`, `police*`, `fire*`, `news*` → Public · else None | one name rule for the furniture and the windows |
| **NL-7** | drawing: `StreetLightsLayer3D` — a 6 m grey post and a 1 m arm over the road, the head an emissive sphere + halo when on (the `DrawLightPoints` look), dark grey when off; poles within 300 m of the eye; ⭐ 0 B per frame. A lit pane: `GlassLayer3D.DrawPane` draws it warm (255, 214, 140) through `ctx.Emissive` instead of the pale-blue glass; a broken or gone pane is never lit | `ctx.Emissive` already gives every view its look (L-2) · ⛔ a second pane pass |
| **NL-8** | two check cues, read through `NightLights` at the check's frame: **`streetlights`** — `{"streetlights": "on" \| "off"}` (every pole), `{"streetlights": "count", "roadKind": "track", "max": 0}`, `{"streetlights": "clear"}` (every pole ≥ 0.5 m outside every carriageway); **`litwindows`** — `{"litwindows": "home" \| "shop" \| …, "min": 0.4, "max": 0.6}` (the lit share of that use's panes) | the grammar had no cue for it · ⛔ a verdict from a log |
| **NL-9** | ⛔ **illumination waits for CE-1990** — the layer exposes its lit lamps (`Lamps`, position + on) so `SceneLights` adds each as a 12 m warm-white source the day it exists; a NOTE to ui says so | the handoff's premise "the existing list" is false: `SceneLights` is not built · ⛔ building CE-1990 inside this batch — ui's row, and it changes the shader every lit draw uses |
| **NL-10** | `hrot-ig-export night <terrain>` writes `night-lights.json`: every pole (x, y, z, heading), and per building its use and the `LitShare` table by hour; the unreal-ig lane places lamp actors and drives an emissive window parameter | the export verbs are the IG's one source · ⛔ the IG re-deriving poles |
| **NL-11** | `living-town` gains ONE gravel **track** (`kind: track`), kept out of the SUMO net, so "none on a track" is tested | the test town had no track |

## 5. Scenarios *(R-4277)*

| scenario | expect rows |
|---|---|
| `pl-night` (living-town, 22:00) | `streetlights on` · `streetlights count roadKind track max 0` · `streetlights clear` · `litwindows home` in 0.40–0.60 · `litwindows shop` max 0 |
| `pl-night-noon` (the same town, 12:00) | `streetlights off` · `litwindows home` max 0 |

Plus a frame rail (`xvfb-run -a`): at 22:00 a lamp head and a home's lit pane are bright warm pixels; at 12:00 they are not.

## ⛔ HISTORY

*(none yet)*
