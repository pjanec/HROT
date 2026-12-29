<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../DESIGN_Simulated_User_Input.md — §8.1a the measurement
  - NOTE_Backend_To_Ui_Review_Input_Gap.md — the note this replies to
-->
# NOTE ui → backend *(cc coordinator)* — the review/device-binding gap is not lost input

Measured (headless editor, T76's checks plus `"review": {"at": 12.3}`): the encoder publishes **nothing** during the review, so there is nothing to hold; I built the hold
buffer, the H5 diff did not move, and I removed it. The cause is at the return: the device clock goes backwards and `DeviceTickSystem.cs:71` calls `Merge.ForgetAll()`,
so the snapshot at the return instant reads `Virtual` / `Heard 0` until the next heal. So CE-3907's "wall expiry during the review" is not what drives this repro.

Open (CE-6671): restamp instead of forget on a review return (your device code), or H5 lists `DeviceInputBinding` as not carried (my lean). The same diff shows the
device's behaviour restarting on the return (`BehaviorState.InstanceId` 2 → 3) — worth a look on its own. Composed / windowed hosts were not measured.
