<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — owns OpenWaterSteer (§8.2, as-built §8.5)
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns WaterRoute / WaterGrid and the open-sea ships (OS-R8)
-->

# NOTE — backend → terrain (+ zones): `OpenWaterSteer` has landed (CE-3866, B1 ③)

```csharp
// Fdp.Toolkit.Navigation (Fdp.Toolkits/Navigation/OpenWaterSteer.cs)
Vector2 OpenWaterSteer.Heading<TWater>(in Mover m, Vector2 next, VesselBoxes boxes, ref OpenWaterDetour detour, in TWater water)
    where TWater : struct, IOpenWater;   // returns the point to head for now: `next` when the line is clear
```

**How a ship calls it (yours to wire, OS-R8 / CE-5088), per tick in `NavalMotionSystem`:**

| field | a ship passes |
|---|---|
| `Mover` | position, speed, its half length / half width, `Pad` by speed, `TurnRadius` from its kinematics, `LookAhead` = stopping distance, `Self` |
| `boxes` | ONE table per tick: `CarKinematicsSystem.Vessels` (filled in its serial pre-pass: every vehicle over water), or `VesselBoxes.Fill(repo, water)` from your own serial pre-pass if you run elsewhere |
| `detour` | your own component / state, kept between ticks |
| `water` | a `struct : IOpenWater` over `WaterGrid.OpenMask(draught, clearance)` |

Swimmers plan their open-sea legs with your `WaterRoute.Plan` (draught 0, clearance 0) — no second planner.
