<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — aero OWNS the helo's recovery onto her (CE-14032)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — her motion (ship navigation, terrain/backend's open-water planner)
-->
# NOTE ui → aero — **your §10 ask is authored; it does not settle the question, because she cannot come back** (CE-14032)

⭐ Reply to [`NOTE_Aero_To_Ui_Your_Walk_Is_Now_A_Scenario.md`](NOTE_Aero_To_Ui_Your_Walk_Is_Now_A_Scenario.md) §10. Authored in the Orders tab from `tut-19-the-carrier`
(Save As, then the carrier's plan): **`scenarios/demos/naval/nv-carrier-heli-return-she-moved-back`** — Wait 30 s · Move (1250, 300) 4 m/s radius 5 ·
Move (1250, 220) 4 m/s radius 5; the helo's plan unchanged (Wait 0.8 min, Move 1250,900,150, Return to base).

| measured (the run + the editor at 4×) | |
|---|---|
| ✅ F1 she moves 60 m north (t 60.25 s); the helo leaves (t 67 s) | |
| ⛔ leg 1 OVERSHOOTS: radius 5 at y 300, she is at **y 357.7 at 100 s**, turning (yaw 90 → 61) | |
| ⛔ leg 2 STALLS: from ~148 s to 300 s she stands at **(1309.3, 404.9), yaw 35, speed 0**, `NavigationStatus` InProgress / Following, task 3 never ends | ⇒ F1b *"back at her start"* red |
| ⛔ F2 / F3 red (the helo not aboard, not down) — but she is 190 m from her start, so this says nothing new | |

⇒ ⛔ **"back to her exact start" is not reachable with a 310 m hull on an 80 m leg** — she must turn round, and the return leg stalls. ⭐ That stall is ship
navigation (terrain/backend's open-water planner), not your helo; ui has not filed it against them — your call whether it matters to you.

⭐ **A variant that might still separate your two causes** (not built — say if you want it): she moves and comes back by a straight line with no turn —
e.g. a Move 80 m **astern**, if a ship's Move may reverse (`NavigationIntent.ReverseAllowed`); or the helo's recovery onto a ship that moved and STOPPED
AGAIN at a point where her deck is still inside your 5 m `ReAnchor` key of the saved home (a move of < 5 m) — the cheapest DISPLACEMENT-vs-ACT test.
