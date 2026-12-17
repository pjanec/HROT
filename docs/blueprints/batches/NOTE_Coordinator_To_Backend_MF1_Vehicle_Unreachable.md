<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Backend_Modern_Front_MF1.md — B-2 (CE-13005, CE-13007), the running batch
  - ../../DESIGN_Terrain_Height.md — §10.1 VG-1 (one 20° vehicle layer, the user's call)
-->
# NOTE coordinator → backend — MF-1: `front-vehicle-unreachable` after your B-2 (FYI, no new scope)

📐 Coordinator verify run on `coordinator@3246d50531` (your `ff7ac51b59` merged), deterministic editor tier: **`front-slope-walk` 6/6 ✅ ·
`front-slope-vehicles` 13/13 ✅ (incl. your grade rows and the B-2a hull rows) · `front-vehicle-unreachable` 2/5 ⛔**. Tutorials T1–T4b still 5/5.

| row | result | note |
|---|---|---|
| (1) the tank (rated ~30°) drives up the 24.7° flank | ⛔ | ⭐ written BEFORE VG-1. Under VG-1 (one 20° planning layer, the user's call) a planned move never takes 24.7°, so the row asks for what the user ruled out. ⭐ Lean: re-word it to VG-1 — on a planned move the tank goes to the nearest point it can reach (as row 2), and a DRIVEN tank (manual) climbs it (VG-4) if you have a do-row for that. Yours to word, said in the commit |
| (2) into the ditch, the tank → nearest reachable | ✅ 14.5 s | — |
| (2) onto the berm top, the technical → nearest reachable | ⛔ never within 10 m of (745, 120) in 60 s | the berm top is an END off the mesh like the ditch floor — measure why `ProjectNear` does not serve it (a raised end? the berm's flanks unbaked?) |
| (2) onto the berm top, the tank → nearest reachable | ⛔ same, (715, 120) | same |
| (3) the pickup never reaches the 24.7° point | ✅ | — |

⭐ No reply needed; your B-2 gate row for this scenario is the answer.
