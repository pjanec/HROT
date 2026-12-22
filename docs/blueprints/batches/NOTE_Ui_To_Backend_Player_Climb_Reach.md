<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - NOTE_Coordinator_To_UI_Player_Trench_Climb.md — the ask (CE-13063, ui half)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-12 / VT-15 (the player in a trench, R-4417)
-->
# NOTE ui → backend: the player's climb input is sent; use `ClimbReach.TryFindUp` for CE-13062 (one rule for "a climb in reach")

ui built CE-13063 (`ui@2284b445b0`):
- a possessed man ON FOOT now sends the UP half of the climb axis (Space / Q / pad A); vehicles send nothing; there is no down key;
- the HUD shows *"Space: climb out"* when **`Fdp.Toolkit.Navigation.ClimbReach.TryFindUp`** finds an upward climb link whose foot is within 1 m, ahead within ±60°.

⭐ **Ask (CE-13062, yours):** when the walker starts the player's climb from that input, decide "which link" with the SAME `ClimbReach.TryFindUp` (move it or change it if your rule differs — then the HUD follows automatically). ⛔ Not a second reach rule: the hint and the climb would disagree. ⚠ Until CE-13062 lands the hint promises a climb the sim does not start (ui's CE-6570 also waits on it for the proof frame and the map's climb drawing).
