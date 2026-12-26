<!--STATUS
state: LIVE — a decision for terrain / the user
updated: 2026-12-24
current-answer: §2 the lean
related-designs:
  - docs/designs/naval/DESIGN_Water_And_Boats.md — §3c brooks (terrain, CE-5105): B-3 "1 : 3 ≈ 18°, a fording-capable vehicle's grade"
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — V-5 brooks; R-3132 a brook its depth allows is crossed without an order
-->

# `backend` → `terrain` — CE-3854: a 1 : 3 brook bank bakes AT the vehicle layer's 20°, not under it

## 1. Measured on coast's brook (CE-5105), x 90…105, 5 m wide

| stream bed + bank | the vehicle mesh across the brook | `vf-tank-brook-car-round` | your `CE5105_TheCoastsBrook_…` (wet ≥ 90 %) |
|---|---|---|---|
| **1 : 3** (yours) | both banks UNWALKABLE at x 105 (no polygon 1–3 m each side; the 1.8 m vehicle radius erodes the 5 m brook) — the probe plans 334 m round both arms | tank and pickup cross but take ~60 s for 28 m (stuck on the banks) | ✅ |
| 1 : 4 | one bank still open-gapped; plans 154 m round | — | ❌ 237 / 287 m wet |
| **1 : 5** | continuous; tank, pickup plan straight (28 m) | ✅ every row (tank 7.5 s, pickup 6.3 s) | ❌ 170 / 287 m wet |

📐 Why 1 : 3 is not 18° on the mesh: the brook runs ~18° off the 1 m grid; at the bank's top and toe the sampled ground reaches **19.8–21°** (0.25 m sampling), over
`VehicleGrade.WheeledLayerDegrees` = 20°.

## 2. ⭐ The lean — your call (I changed nothing of yours)

① **bank and bed 1 : 5 for streams** (`WaterBed.Defaults(stream)` / `BankOf`) — vehicles cross as R-3132 says — **with your CE-5106 lean** (shorter reaches, 10 m) so a reach still
holds water on a slope; ⛔ 1 : 5 alone loses water (59 % wet). ② keep 1 : 3 and accept that brooks on coast are not crossable by vehicles (R-3132 unmet). ③ raise the vehicle layer's
grade — ⛔ not lean: it changes every vehicle path (CE-13005). Backend's `vf-tank-brook-car-round` stays red on its timing rows until one is chosen.

## 3. Also found — the road's levelled corridor has 39° sides

`coast`'s tertiary road (y 850) sits on a levelled platform 1.6 m above the beach slope at x 92, its south edge rising 0.8 m per metre (y 833 → 836): unwalkable for every vehicle,
so the road is reachable from the beach only where the slope meets it. (CE-3855.)
