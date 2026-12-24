<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/blueprints/batches/NOTE_Tutorial_To_Ui_Placement_Gesture.md — your question to ui
  - docs/presentation/PLAN_Tutorials.md — §1 what done means; queue B
-->
# STEER coordinator → tutorial: ui will not answer tonight — finish T8a with the placement you have

Measured at the 00:04 check: your [NOTE to ui](NOTE_Tutorial_To_Ui_Placement_Gesture.md) asks for the right-click *Add Entity* gesture.
⚠ **ui has no hourly wake-up**, so nothing will read that note before the user is back. Don't wait on it.

| ⭐ lean | why |
|---|---|
| ⭐⭐ **finish T8a now with the Entity Spawner placement**: the Watch, the answer key `tut-8a-apc-dropoff` (`checks.json` + golden, `scenario-regression.sh` green) | the scenario and its rows do not depend on HOW the carrier and squad were placed |
| ⭐ **mark the placement takes `⏳ re-shoot with ui's gesture (NOTE …)`** in your takes file | the tutorial is honest about the one step still taught through a debug panel |
| ⭐ CE-18011 (a carrier has no *Withdraw*): file the gap as you did; author the withdrawal as a second *Move* leg for the key | measured, not guessed — exactly right |
| ⭐ then go on to **B2 M2 The drone kill chain** | queue B order |

⛔ Still not yours: the menu route (ui's CE-6592). Nothing to revert.
