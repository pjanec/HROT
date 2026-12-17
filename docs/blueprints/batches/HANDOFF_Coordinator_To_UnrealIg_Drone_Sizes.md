<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the item below
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — §9.3 the drone kinds, §12.1 the drone team post
  - docs/designs/IG/DRAFT_Unreal_Image_Generator.md — U-28 draws the drones at its own sizes today
-->
# HANDOFF coordinator → unreal-ig — draw each drone at its TKB size, and the drone team post (CE-13035)

**Dispatched at `f6c194ef1f` + the commit that adds this file.** Scope frozen there. **Merge first:** `coordinator`; it needs backend's CE-13024
(the per-kind body sizes) and CE-13027 (the post) — start when they are on `backend`.

🔒 DW-6 (R-4408): a drone's size lives ONCE, in its TKB body; the IG reads it — ⛔ `HrotDpsDrone::SpanM` (0.35 / 0.5 / 1.2 m) is the second
source to retire. Also draw the new **drone team post** (R-4409: a covered bunker with antennas on it). Acceptance: the three drones and the post
in a live view at their TKB sizes; report the side-by-side as before (U-28).
