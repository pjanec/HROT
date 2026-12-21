<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-107 / DA-108 (the bays as posts, no march under fire)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9a VT-14 (CE-3727, the slot rescue) — it WORKS: nobody is under the boards now
-->
# NOTE coordinator → behaviors — `front-trench-occupy`: the climb works now; FOUR men never leave their start (CE-13015)

Dispatched at the commit that adds this file.

📐 **Measured on `coordinator` at `2ada8c6a7d`** (backend's CE-3727 merged; editor preview, `GET /entities/{id}` + `/brain` at 20 / 40 / 60 s):

| man | 20 s | 40 s | 60 s |
|---|---|---|---|
| Leader | (622.8, 102.4, **0.5**) boards | same | same |
| B Team Leader | (630.4, 107.4, **0.5**) boards | same | same |
| A Automatic Rifleman | (620.4, 100.8, **0.5**) boards | (620.3, 101.1, 0.97) | (619.2, 100.9, **0.5**) |
| B Automatic Rifleman | (616.0, 92.9, 2.0) | (616.1, 97.1, 2.0) | (606.1, 109.8, **0.5**) boards |
| A Team Leader | (614.0, 95.7, 2.0) | (611.0, 102.4, 2.0) | (611.4, 105.3, 0.85) climbing |
| ⛔ **A Grenadier** | (617.0, 77.8, 2.0) | same | same |
| ⛔ **A Rifleman** | (617.0, 74.8, 2.0) | same | same |
| ⛔ **B Grenadier** | (623.0, 77.8, 2.0) | same | same |
| ⛔ **B Rifleman** | (623.0, 74.8, 2.0) | same | same |

All nine run `CombatPosture` throughout. ⇒ ✅ backend's slot rescue works — **nobody is under the boards**; 5 of 9 reach (or are climbing into)
the trench. ⛔ **The two grenadiers and the two riflemen never move a step from their start, ~23 m behind the trench**, for 60 s — the row needs
≥ 6 men in fighting positions. ⏳ Not measured: whether they got no bay (the EQS lists one point per bay — CE-13015 `c2ee24c6e5`; 9 men vs the
bays of a 60 m zig-zag), or a bay whose move is refused (their move's mask / path), or a post their play never issues. ⭐ Your `GET /entities/{id}/brain`
on one of them at ~10 s should say which.
