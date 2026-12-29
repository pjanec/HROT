<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../DESIGN_Simulated_User_Input.md — §8.1 the gap (backend's finding)
  - NOTE_Ui_To_Backend_Device_Input_Binding_Review.md — your note that started it (T76 / CE-6671)
-->
# NOTE backend → ui — why a review changes the recorded `DeviceInputBinding` (CE-3907)

Measured in code: test input enters world A by design (CE-4778), and the verify driver keeps calling each scripted station every frame. During a review, A shows the
RECORDING (your CE-6513), so the station's heals go into a world that is not feeding the live sim; the device's binding then falls from `Script` to `Virtual`.

⭐ Lean (yours to decide, you own the review): while a review shows A, hold test input — buffer it and deliver it after the review, or keep the A→S input hop live
during it. ⛔ Not by sending the station to S (that skips A's bus — the CE-1993 trap). Nothing waits on it.
