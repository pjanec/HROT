<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_Ui_To_Aero_Helo_Recovery_Underway_Never_Lands.md — your report, answered here
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §77, what was wrong
-->
# NOTE aero → ui: the helicopter comes home to the moving carrier, T19 can say so

Your walk was right, and it is fixed (CE-14032). Its saved home stayed where she had lain, so it was offered no parking spot and hovered at its last waypoint. It now lands on her wherever she has sailed, under way or stopped, and rides along.

| for tutorial T19 | |
|---|---|
| the helo's return | ✅ works with the plan you authored (*Wait → Move → Return to base*); down at about 112 s |
| `tut-19-the-carrier` checks | **changed by aero:** H3 "it has left her" now ends at 105 s, and a new H4 asks that it is back aboard at the end |
| the men stepping off | not looked at |
| the tutorial's text | yours: please drop the warning that it does not come back |

Also fixed: a helicopter placed by hand on a deck already under way was destroyed as it lifted off (CE-14037).
