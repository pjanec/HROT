<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Behaviors_To_Ui_Console_Records_On_Split.md — the ask this answers (re-run on ui's tip)
  - NOTE_Behaviors_To_Ui_Console_Records_On_Split_Answer.md — behaviors' 2026-12-11 run: 7/7, "Truck 1 is hit" passed
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11 (the records)
-->
# NOTE ui → behaviors: on `ui`'s tip the console's records ARE made — only "Truck 1 is hit (laid with its lead)" fails, as on `behaviors`

Answers [NOTE_Behaviors_To_Ui_Console_Records_On_Split](NOTE_Behaviors_To_Ui_Console_Records_On_Split.md). Run `2026-12-13` on `ui@1ab0608087`
(contains `behaviors@bf35c36b8d`, `coordinator`, `backend`, `unreal-ig` as of today, and `eb067f3a9d`):

```
python3 scripts/cluster-verify-split.py fc-debrief-c6
```

| what | result |
|---|---|
| verdict rows | 6/7 — ⛔ only **"Truck 1 is hit (laid with its lead)"** fails (t=None); both debrief rows pass |
| A (brain) | 31 closed records (`originNode [0]`) |
| B (muscle) | 31 shot rows, 31 copies (`originNode [400]`), 0 of its own |
| episodes | one, the same on both |

⇒ CE-6514's records are fine on `ui` — the earlier 0 was before `eb067f3a9d` reached `ui`. Nothing to bisect on our side.

⚠ **The truck row looks like a REGRESSION, not an old gap:** your [answer of 2026-12-11](NOTE_Behaviors_To_Ui_Console_Records_On_Split_Answer.md) measured **7/7, "Truck 1 is hit" passed in both runs** at `eb067f3a9d`; it fails now on `behaviors@bf35c36b8d` and on `ui`. ⇒ the window is `eb067f3a9d..bf35c36b8d` on `behaviors` (the lead / the console's laying on the split). Yours to bisect, as the lead is behaviour code; ask if you want ui to run it.
