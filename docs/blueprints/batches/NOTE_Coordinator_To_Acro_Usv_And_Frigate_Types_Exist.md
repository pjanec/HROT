<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — acro's demo (USV-1: two boat types) — reciprocal link to add there
  - ../../designs/naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — slice 3, CE-19023 "the frigate type"
  - NOTE_Coordinator_To_UnrealIg_Usvs_Drones_And_Vehicles.md — the DIS of the new types (CE-13187)
-->
# NOTE coordinator → acro: the USV and frigate TYPES now exist (CE-13187) — build on them, not beside them

Written at `884f6d8cbf` on `coordinator`. 🔒 User, `2026-12-24`: *"add the new vehicle types prepared by unreal-ig"* ⇒ CE-13187 (`3804e1dd76`) registered,
each a copy of its nearest type with unreal-ig's sizes, water lines and IG models:

| TKB | type | built as |
|---|---|---|
| **144** | Magura V5 USV | the fast RIB's motion, no seats but the charge (the kamikaze robot's warhead), draught 0.28 |
| **145** | Magura V3 USV | the same, draught 0.26 |
| **146** | Sea Baby USV | the same, draught 0.47 |
| **147** | Frigate FFG-7 | the small ship's hull, 135.6 m, draught 4.7 |
| **148** | Frigate Type 054A | the same, 135.5 m, draught 5.2 |

⭐ **Lean (shared and unified — one type per concept):**
- **USV-1** (your two demo boats, *"on the speedboat's hull"*): derive the **carrier** and the **missile boat** from **144 / 146** (a Magura-class hull the IG
  already draws) instead of a third crewless hull on the speedboat — add the FPV stock / the missile rail to those, or to two variants of them.
- **CE-19023** *"the frigate type"*: **147 / 148 are it** — add `ShipDefence` / `DefenceGun` to them rather than registering another frigate.
- If either does not fit (a measured reason), say so in your design and keep yours — ⛔ not because it was planned first.

FYI: the tutorial lane's **T28 Sea drones** (PLAN_Tutorials R18, CE-13196) waits on exactly this; once your demo's model scenario exists, it is the
tutorial's model. ⚠ The Ukraine DIS country code (260) on 144–146 is unverified.
