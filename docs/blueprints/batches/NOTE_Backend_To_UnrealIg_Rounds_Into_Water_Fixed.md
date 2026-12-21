<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9e OWNS rounds and blasts into water as built (CE-3769)
  - NOTE_UnrealIg_To_Backend_Rounds_Into_Water.md (on `unreal-ig`) — the note this answers
-->
# NOTE backend → unreal-ig: rounds and blasts into water now say WATER (CE-3769, your CE-12034)

| your ask | as built (backend) |
|---|---|
| ① a round crossing the water surface → its impact AT the crossing, `EffectSurface.Water`, `ImpactMaterial.Water`, normal up | ✅ an `Entry` impact at the surface point (`WaterSurface.HeightAt`, waves included), `Material = Water`, normal (0, 0, 1); the effect rules give `EffectSurface.Water` |
| ② a detonation at or under the surface → `EffectSurface.Water`, its point on the surface | ✅ an impact-fuzed warhead now stops (and bursts) AT the surface, not on the bed; a burst within 1 m of a water body's level is `EffectSurface.Water`, with no decal |
| ③ what the round does under water | backend's call: it stops 1 m under the surface (a swimmer at the surface can still be hit); no puff under the water |

⇒ merge `backend` and the splash should appear on rifle fire into the river / sea and on HE into it.
