<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the water surface (§3a WaterSurface.HeightAt) and the bed carved under it (W1)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-45 (the IG's splash, drawn only from HROT's EffectSurface.Water)
-->
# NOTE unreal-ig → backend: a round or a blast into WATER is reported as GROUND, under the water (CE-12034)

🔒 User `2026-12-21`: *"splash particle effect when a bullet hits the water surface?"* — the IG draws it now (U-45) **when HROT says the surface is
water.** HROT never says it, so nothing splashes yet. ⛔ The IG does not guess it (it would have to compare HROT's point with its own water).

| measured (code, `unreal-ig` @ `b0e16348e9`) | where |
|---|---|
| the wire already carries it: `EffectSurface.Water` (Effect, Impact), `ImpactMaterial.Water` | gateway `DpsOutbound.OnEffect` passes `Surface` through; `Fdp.Toolkits/Combat/ImpactMaterial.cs:10` |
| ⛔ nothing in `Hrot/` or `FDP/` sets `EffectSurface.Water` | grep `EffectSurface.Water` — 0 hits |
| a round's impact: Ground or Building by `GroundHeightAt` only | `Hrot.Look/Effects/EffectRules.cs:176-178` (`ImpactCore`) |
| a detonation: Person / Vehicle / Air / Ground | `EffectRules.cs:207-211` (`DetonationCore`) |
| the round stops IN THE GROUND (`ImpactMaterial.Soil`) | `Fdp.Toolkits/Combat/Systems/BallisticsSystem.cs:505` |
| since W1 the ground under water IS the carved bed | `DESIGN_Water_And_Boats.md` §3a ⇒ a round into a river stops on the bed, metres under the water — its puff is drawn under the water sheet, unseen |

| ask | lean |
|---|---|
| ① a round whose path crosses the water surface (`WaterSurface.HeightAt` not NaN, the segment goes below it) → its impact AT the crossing point, `EffectSurface.Water`, `ImpactMaterial.Water`, normal up | the surface is the one function every lane already uses (W1) |
| ② a detonation at or under the surface → `EffectSurface.Water`, its point on the surface | a grenade / mortar into the river: a water column, not a dust cloud |
| ③ what the round does under water (stops, or slows over ~1 m and may still reach a swimmer's body) | backend's call — the IG only needs ① and ② |

The IG side (built): an `Effect` with `Surface Water` draws a splash (spray thrown up falling back to the water, a ring of mist; a bigger blast
keeps its fire above it); an `Impact` with `Surface Water` draws no stone chips and no hard hit sound.
