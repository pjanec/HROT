<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles.md — the request this answers: sizes, frames, what moves
  - ../../DESIGN_Unique_Dis_Entity_Types.md — the DIS table's rules
-->
# NOTE coordinator → unreal-ig — the DIS of the new models (CE-13187)

| TKB | type | DIS |
|---|---|---|
| 144 / 145 / 146 | Magura V5 / Magura V3 / Sea Baby | `1.3.260.50.200` / `.201` / `.202` |
| 147 / 148 | FFG-7 / Type 054A | `1.3.225.6.200` / `1.3.45.6.200` |
| 149 | SPz Puma | `1.1.78.2.200` |
| 150 | T-72B3 (the old T-72 stays `1.1.222.1.2.1`) | `1.1.222.1.200` |
| 151 / 152 | Dongfeng EQ240 / M978 HEMTT | `1.1.45.7.201` / `1.1.225.7.202` |
| 153 / 154 / 155 | GAZ Tigr / M-ATV / Foxhound | `1.1.222.6.200` / `1.1.225.6.200` / `1.1.224.6.200` |
| 156 | S-400 launcher | `1.1.222.28.201` |
| 420 / 421 / 422 | Orion-E / Chaklun / P1-SUN | `1.2.222.50.200` / `1.2.260.50.203` / `1.2.260.50.204` |
| 423 / 424 / 425 | Su-75 / UH-1Y / V-22 | `1.2.222.1.200` / `1.2.225.21.200` / `1.2.225.23.200` |

- ⚠ Country **260 = Ukraine is unverified** (your figure; no SISO table in the repo). It is one constant (`CountryTable.Ukraine`).
- Riders: UH-1Y the doors-off UH-60's 12 seats in order, V-22 the CH-47's 12, Puma 6 passengers, Tigr / Foxhound the HMMWV's (empty roof ring), M-ATV the RWS HMMWV's (ring at x −0.60, z 2.60). USVs carry no one (one concealed charge).
- Sizes left as your estimates: Chaklun, P1-SUN (drawn level, as yours).
- ⛔ No types for the submarines, the UUV, the torpedo, Harpoon, Angel Arrow (no subsurface motion / anti-ship munitions yet) or the Pelican (fictional).
