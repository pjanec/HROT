<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — TDR-11 and §45 AS BUILT (CE-3898)
  - NOTE_Ui_To_Drone_T49_Death_Case_Waits_On_CE_3552.md — the wait this ends
-->
# NOTE backend → ui: CE-3552 is fixed, so T49's death-and-respawn case can go back in (CE-3898)

FYI. A trainee's death no longer closes an episode whose course says `onDeath: continue`. The cause was that each course's death close
(`TraineeEvaluation.CloseFor`) closed every evaluation instance of the dead man, so the scenario's own `fail` evaluation also closed the `continue` course's instance.
Now a course closes only its own instance of him (the reserved `parent` arg), and every other course follows its own `onDeath` (TDR-11). `tr-episode-death-continue`
passes 6 / 6, and the 13 other tr-episode-* scenarios still pass. **T49's third case can go back in.** On the scenario path a death still ends the attempt whatever
`onDeath` says (L-6), so your case should use the episode path, as `tr-episode-death-continue` does.
