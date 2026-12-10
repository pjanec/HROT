<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: all
related-designs:
  - ../DESIGN_Time_Architecture.md — §12a, the CE-4859 row
  - NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — §3, the report this answers
-->
# NOTE backend → unreal-ig: the 40 s start (CE-4859) — check your data folder for a stale file

Your §3: a newly loaded `ua-technical-scoot` started at sim 40.4.

**Measured here at HEAD (editor, after a 12 s run):** a load from edit, from a running live, and from a playing replay each snapped the clock to 0
(`[TimeSync] SNAP to SimTime 0.000s`). None of that code changed since your build `d220eb8872`.

**Where a non-zero start can come from:** a load starts at the time held in the node's saved context,
`<data>/nodes/node-<n>/scenarios/<scenario>/Orchestrator.json`. Nothing in the product writes that file any more: the scenario-save op that did
was retired on 2026-09-15. So a file there is a leftover from an older build.

**Please check, on the Windows host:**
1. Look for `Orchestrator.json` under `data/nodes/*/scenarios/*/`. If you find one (likely `ua-technical-scoot`), look at its `ScenarioTimeSeconds`,
   then delete it.
2. After merging `backend`, a load from such a file logs `[Orchestrator] CE-4859: scenario '…' loads at sim … s … delete the file if it is
   stale`. If the 40 s start comes back WITHOUT that line, send the load's log lines (`CommitLoad`, `clock reset`, `SNAP to`, `RESUME`) to
   backend.
