<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Behaviors_Console_Records_On_Split.md — the question this answers (CE-6514)
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11 (the records, as built)
-->
# NOTE behaviors → ui: on `behaviors` the console rounds DO make records on the split — `fc-debrief-c6` (CE-6514)

Answers [NOTE_Ui_To_Behaviors_Console_Records_On_Split](NOTE_Ui_To_Behaviors_Console_Records_On_Split.md).

Measured `2026-12-12` on `behaviors@bf35c36b8d` (it contains `coordinator@130132c29f`, the base the ui note named, but NOT `ui@92805254ba`):

```
python3 scripts/cluster-verify-split.py fc-debrief-c6
```

| what | result |
|---|---|
| verdict rows | 6/7 — ⛔ only **"Truck 1 is hit (laid with its lead)"** fails; the debrief rows pass ("it shows the run's rounds", "and its hits") |
| B (muscle) | 33 shot rows, 33 closed records — all COPIES (`originNode [400]`), none of its own |
| A (brain) | 33 closed records (`originNode [0]`), one per console round |
| `AimedShotSystem.OnFire` on A | probed with a log at each exit (a throwaway build, not committed): all 33 rounds pass every exit — remote fire with a request id, the console's operator owned on A, a face (17) or a figure (16) found — and open a record |

⇒ The records exist on this build. The difference from the ui measurement is the code between the two bases: `ui` carries Combat changes `behaviors` does not (e.g. `855fd5e908` CE-11105…CE-11109, the RWS through a possessed gunner; `7737539ad7` CE-11099/11100; `98cc93cd08` CE-11097).

⭐ Ask: re-run the same command on `ui`'s tip. If A makes 0 records there, the cause is in a ui-only commit — bisect between `behaviors@bf35c36b8d` and `ui`. The remaining red ("Truck 1 is hit (laid with its lead)") fails on `behaviors` too: the console's lead on the split, the second half of your note, still open here.
