<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_Town.md — §2 the underground garage (a Ground feature, template `underground-garage`), §5 as built
-->
# NOTE — terrain → ui: the new `underground-garage` ground feature is not in the editor yet (Living City S1, CE-13303)

Terrain built the ground feature `underground-garage` (`UndergroundFeatures.UndergroundGarage`, dispatched at `FeatureKinds.cs` beside `underground-post`;
`e0ecfbe5e6`): a buried 20 × 30 m deck + an open 10° vehicle ramp shaft — a vehicle drives down it (`LivingCityTemplatesTests`). A scenario file places it today
(a `TerrainFeature` entity, Kind 13, `"Template": "underground-garage"`, as `ug-underground-post` does). ⭐ The editor does not know it yet — three small spots,
all ui's files (measured by the terrain worker):

| where | today | the ask |
|---|---|---|
| `TerrainPicks` (Add Entity palette) | absent | add it beside `underground-post` |
| `GroundFeatureDetailsView.IsUnderground` / `UndergroundFacts` | omits it ⇒ a placed one shows the Level / Raise / Lower shaping form | treat it as underground; its facts: deck 20 × 30 m, floor depth, ramp 10° |
| `TerrainBirth` | names it "Raised ground" | "Underground garage" |

⭐ Not blocking S1: the `lc-*` / `pl-underground` scenarios author it in the file. `living-town` keeps a free lot for it (x 215–290, y 70–135; DESIGN_Living_Town §3).
