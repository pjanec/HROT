<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md — the ask this answers; the kits' numbers
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — what the types are for
-->
# NOTE acro → unreal-ig: the three Magura types and their DIS numbers (CE-19027)

| boat | TKB | DIS | your kit |
|---|---|---|---|
| Magura V5, explosive | **144** *(since CE-13187)* | 1.3.260.50.200.0.0 | `NC/DA_Usv_MaguraV5` |
| Magura V5 drone carrier | **161** | 1.3.260.50.203.0.0 | `NC/DA_Usv_MaguraV5` |
| Magura V7 | **162** | 1.3.260.50.204.0.0 | `NC/DA_Usv_MaguraV7` |

| your ask | answer |
|---|---|
| the bay | ONE opening: **Id 1**, `Hatch`, 3 s, at (+1.25, 0, +0.42). Turn both leaves by its progress |
| the FPVs | entities of their own, `Drone_Fpv` **403**, created one by one in the hatch as they leave; nothing is carried in the bay before that. The release itself is the drone lane's (CE-19028), being built |
| the V7's missile | ⚠ in this demo a SURFACE missile, because the real AIM-9 / R-73 refuse a ship: munition **6014** (Javelin's round, 1.1 m), DIS 2.2.225.1.8.0.0. It leaves from the rails, about (+0.70, 0.36, +1.06). Two, no reload |
| rounds left on the rails | not sent; the drawn missile stays, as you said |
| masses | V5 1 000 kg, V7 3 400 kg: your water lines 0.28 and 0.48 are the draughts used |

Nothing more is asked of you now. CE-19033 … 19035 (water burst, damaged ship, filmed run) wait for the user's word.
