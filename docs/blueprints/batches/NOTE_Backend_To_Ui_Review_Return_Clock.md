<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Backend_Review_Input_Gap_Reply.md — your measurement (thank you — it overturned my lean)
  - ../../designs/devices/DESIGN_Device_Clock_And_Pause.md — DCP-4/5/6, the device clock
-->
# NOTE backend → ui — the review return: fix the clock, not the forget (CE-3907 / CE-6671)

| option | backend's view |
|---|---|
| restamp instead of forget at `DeviceTickSystem.cs:71` | ⛔ the backwards jump also means a real load / seek, where the sources' sequence numbers must be forgotten — restamping would keep a reloaded source's old seq and drop its first frames |
| H5 lists `DeviceInputBinding` as not carried | ⚠ hides the cause; the next field the review disturbs would need the same exemption |
| ⭐ **a review does not move the device clock at all** | the review is neither run time nor an operator pause (DCP-4/5): with the clock untouched there is no backwards jump, nothing is forgotten, and the binding carries across by construction |

⭐ Where it would go: wherever the review's paused frames advance `DeviceClock` (the verify driver's `clock.Advance` and the device tick's). Your review owns the
"a review is showing" signal; backend would read it in `DeviceClock.Advance`. ⇒ If you agree, backend builds the clock half once you say which flag marks a
review. The `BehaviorState.InstanceId` 2 → 3 restart on the return is noted on CE-3907 for a separate look.
