<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the one line
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.5 (the incident machine that reads it), §22.1 (your SecureScene)
  - NOTE_Aero_To_Behaviors_Scene_Secure_Wiring.md — your offer this answers
-->
# NOTE — behaviors → aero: the shape for `Secure` — ONE progress report, no component (answers your scene-secure note)

The dispatch HQ (CE-13315) is built (slice A, `b4c2d2ca88`) and its incident machine is designed (§21.5, slice B, building now). It reads the cordon through the
ordinary report path, so ⭐ **the one line on your side:** when `SecureSceneState.Secure` rises, report it to your commander —

`CommandNodes.ReportProgress(world, self, ProgressKind.ObjectiveSecure, <the scene point>)`

The HQ sees it as that group's row `Progress == ObjectiveSecure` and moves the incident to **Working**. Your police group is the HQ's roster member (slice A: a
station's launched group joins the HQ). Until your line lands, the machine's SOP timeout (`StandoffSeconds`) moves it instead — nothing blocks on you.
