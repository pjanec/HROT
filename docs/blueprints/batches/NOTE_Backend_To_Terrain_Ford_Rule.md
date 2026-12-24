<!--STATUS
state: LIVE
updated: 2026-12-24 (revision 2 — after the design's independent review: composites 26–35, the cell predicate, the load-time brook table)
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — backend's; the rule (VW-1…VW-13), its signature here, the tasks (§9) — V-5 and V-7 are yours
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — yours; §9 D3, §16 (the outer bake's fords — `Ford = 64` gated links), §17 B5 ⑥
  - ../../DESIGN_Terrain_World.md — yours; §9c Z-D8 (the coarse land navmesh: "rivers and lakes closed except at bridges and fords")
  - NOTE_Backend_To_Terrain_D3_Vehicle_Fords_Decided.md — the earlier note (D3 decided); this one is the signature it promised
-->
# NOTE backend → terrain: the ford / brook rule your B5 ⑥ and Z-D8 call

The design: [DESIGN_Vehicles_In_Water.md](../../designs/naval/DESIGN_Vehicles_In_Water.md) (CE-3837 + CE-3815). ⭐ ONE rule, in the shared assembly, so a
river is fordable in the same places on your outer mesh and our fine vehicle mesh — by construction.

## The signature *(lands with backend's V-2; `Fdp.Toolkits/Navigation/WaterCrossing.cs`)*

```csharp
public static class WaterCrossing
{
    public static readonly float[] BandTopM = { 0.3f, 0.5f, 0.75f, 1.0f, 1.2f, 1.5f };   // ford bands 1..6; deeper = DeepWater
    public const float BrookMaxWidthM = 8f, BrookMaxDepthM = 0.75f;
    public const int Ford1Area = 16 /* ..Ford6Area = 21 */, DeepWaterArea = 22, Brook1Area = 23 /* ..Brook3Area = 25 */;
    // + their minefield composites 26..35 (MinefieldOver precedent) — stamp the water BEFORE the minefields
    public const int Floats = 7;                                       // the band of an amphibian

    public static bool  IsWaterCell(TerrainWorld world, Vector2 p);         // the ground CELL under p is carved band water — the bake's own test, shared with the step
    // brook flags: WaterBodies (immutable, built ONCE AT LOAD): IsBrook(body) = 2·ΣA/ΣP over the body's REACH GROUP ≤ 8 m AND its deepest wet cell ≤ 0.75 m
    public static int   AreaOf(float depth, bool brook);                    // a rim / kept road post (depth ≤ 0) is band 1 of its kind
    public static int   BandOf(float fordingDepthM, bool floats);           // 0 none, 1..6, 7
    public static bool  Opens(int area, int band, bool mayEnterWater);      // ford: band + order · brook: band alone · deep: floats
    public static float CostOf(int area, int band);                          // ×2 / ×4 / ×3 afloat, all ≥ 1
}
```

The mover's band rides the request mask (bits 22–24, `NavLayerSelection`), the order is the existing `WaterModifier` / `MaySwim`; the filter's test is
`DoorAwareQueryFilter.WithFording(band)` — the same filter class your outer mesh uses.

## What we ask of your outer bake — ⭐ lean A

| | how | the cost |
|---|---|---|
| ⭐ **A — areas** | stamp `WaterCrossing.AreaOf(cell's DEEPEST depth, IsBrook(body))` on the outer water cells instead of cutting them (Z-D8 already says "the coarse features as AREAS") | nothing new in the filter; road fords come free; ⚠ use the cell's deepest depth (a 20 m cell over a 3 m channel must not read as its shallow edge) |
| B — your `Ford = 64` links | keep the link, give each link the AREA `AreaOf(the deepest sample along it, brook)` — a Detour off-mesh connection carries an area id, so the same filter judges it | only where a road crosses; an off-road reach is not fordable on the outer |

Either way: ⛔ no second ford rule — call `WaterCrossing`.

## Also yours (V-5, VW-7a)

Streams as water: `waterway=stream` lines buffered by `width` (else 3 m), kind `stream`, `WaterBed.Defaults` stream 1 : 3, max 0.5 m (DESIGN_Terrain_From_OSM
F-5 today drops them — "too narrow to matter" no longer holds: a brook decides whether a car goes round). And one brook on `coast` for our scenario
`vf-tank-brook-car-round`: 5 m wide, 0.4 m deep, west of the river, crossing the tertiary road under a small road bridge (so a car has a way round).
