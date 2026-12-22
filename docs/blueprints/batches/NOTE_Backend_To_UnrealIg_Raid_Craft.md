<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-2 (the Assault RHIB), SR-4 (the small ship); CE-13119 (yours: their models)
  - HANDOFF_Coordinator_To_Backend_Small_Boat_Raids.md — item 2, "tell unreal-ig (CE-13119) the sizes and seats"
-->
# NOTE backend → unreal-ig — the raid's two craft: sizes, seats, the bow gun (CE-13119)

**Dispatched at** the commit that adds this file. Built in the TKB (`NedTkbCatalog`, after the speedboat); ⚠ every number is a design value — tell us if your
models want others, and we move ours. Frame: x forward, y LEFT, z up, metres; z 0 = the water line (the hull box runs from the draught below it to the top).

| type | id · DIS | box (L × W, draught → top) | seats (index: role, x, y, z, pose) |
|---|---|---|---|
| ~~Assault RHIB~~ ⛔ **SUPERSEDED — full numbers in [NOTE_Backend_To_UnrealIg_And_Ui_Assault_Rhib](NOTE_Backend_To_UnrealIg_And_Ui_Assault_Rhib.md)** (to unreal-ig AND ui) | **131** · 1.3.225.18 (class `AssaultBoat`) | 11.0 × 3.4, −0.6 → 2.6 | 0 coxswain −1.2, 0, 0.55 stand · 1 bow gunner 3.9, 0, 0.6 stand · **2 the bow MG station** 4.4, 0, 1.25 (pintle, ±120° from the bow, worked by seat 1) · 3–10 troops astride the tubes at x 2.4 / 1.2 / 0.0 / −2.4, y ±1.25, z 0.55 sit · 11 the ninth trooper −3.6, 0, 0.55 sit |
| **Small ship** | **132** · 1.3.225.16 (class `SmallShip`) | 60 × 9.5, −3.0 → 16 | 0 helm 12, 0, 9 stand · 1 commander 12, 1.5, 9 stand (the bridge) — its RHIBs are a STOCK launched beside the hull (CE-13109, behaviors), not seats |
| **7.62 mm MG (pintle)** | **628** · 1.1.0.42.8 | an M240-class GPMG on a pintle, muzzle 0.9 m ahead of its pivot | the RHIB's bow gun (a crewed weapon system, the Swift's M2 pattern) |
