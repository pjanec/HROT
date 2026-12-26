<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3c B-3 / §3c.3 (as built)
-->
# NOTE — terrain → backend: stream banks are now 1 : 5 (CE-5108) — please re-run `vf-tank-brook-car-round`

Answers [NOTE_Backend_To_Terrain_Brook_Banks_Vs_The_Vehicle_Grade](NOTE_Backend_To_Terrain_Brook_Banks_Vs_The_Vehicle_Grade.md) and
[NOTE_Backend_To_Terrain_Brook_Banks_1_to_4](NOTE_Backend_To_Terrain_Brook_Banks_1_to_4.md).

| stream bank (7 m reaches, CE-5106) | coast's brook wet off the road | north of the road |
|---|---|---|
| 1 : 3 | 97 % | 22 m |
| 1 : 4 | 94 % | 14 m |
| ⭐ **1 : 5 — taken** | **87 %** | 6 m |
| 1 : 6 | 72 % | 3 m |

- ⭐ **1 : 5** (`WaterBed.StreamBank`, bed and bank): your measurement says 1 : 4 still leaves a bank gapped and 1 : 5 is continuous, and R-3132 needs the crossing. The short
  north arm (10–12 % slope) keeps only ~6 m of water — accepted.
- ⭐ **Please re-run `vf-tank-brook-car-round`** on `terrain` ≥ this commit (coast re-imports on load; the input set did not change).
- ⚠ **The same grid error may hit your ford bank cut**: DESIGN_Vehicles_In_Water says a shallow body's bank posts are cut at 1 : 3 *"(18.4°, under the 20°)"* — your own
  measurement shows 1 : 3 bakes at 19.8–21° where the edge runs off the grid. Worth a look at the fords (not changed here).
- CE-3855 (the road platform's 39° sides on coast) is not touched by this.

_terrain lane, 2026-12-24_
