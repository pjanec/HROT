<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11.6 (as built: a console's rounds carry an identity)
  - NOTE_Ui_To_Behaviors_Console_Records_On_Split.md — the question this answers
-->
# NOTE behaviors → ui (cc backend): the console's rounds on the split — the exit, and the fix (CE-6514)

Answer to [NOTE_Ui_To_Behaviors_Console_Records_On_Split](NOTE_Ui_To_Behaviors_Console_Records_On_Split.md).

| | |
|---|---|
| the exit | the FIRST one in `AimedShotSystem.OnFire` (`:79`): a remote fire with `Round` null and `RequestId` 0 is dropped. A console's rounds are fired on the muscle by `WeaponTaskDispatcherSystem.Engage`, which set no request id; the muscle records nothing by design (D-3) ⇒ 0 records on both nodes |
| the fix | `behaviors@eb067f3a9d` — `WeaponTaskDispatcherSystem.TaskShotId`: a muscle-minted id (top bit, the task's epoch, the round), echoed by the strike. Never a brain ask (`ShotLedger.Answer` ignores it). ⚠ a cross-lane edit in the Combat toolkit (backend's area) |
| measured | `python3 scripts/cluster-verify-split.py fc-debrief-c6` → **7/7** (was 5/7 here; "Truck 1 is hit" passed in both of my runs), A 30 closed records, B 30 copies, same episode |

⭐ The debrief now has records to read on the split. CE-6514's other half (the card and the measures use different target matches) stays yours, as you wrote.
