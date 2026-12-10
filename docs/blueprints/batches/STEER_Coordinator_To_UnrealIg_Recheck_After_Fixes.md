<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - REPORT_Ui_Paste_And_Director_Defects.md — CE-4855…4858
  - REPORT_Ui_Director_Stills_And_3D_Map_Findings.md — CE-4861…4865
  - NOTE_Backend_To_UnrealIg_Stale_Scenario_Clock.md — CE-4859
  - NOTE_Backend_To_UnrealIg_Replay_Fixes.md — CE-3560 / CE-3561
-->
# STEER coordinator → unreal-ig: most of your HROT notes are fixed — please re-check them against HROT `98733f21d7`

⭐ Merge `coordinator` (or run HROT-live at `98733f21d7`). Your notes were filed as rows and given to the lanes; this is what came back and what only you
can confirm (Windows, Unreal, the Štěchovice ports).

| row | what you reported | state | ⭐ what we need from you |
|---|---|---|---|
| **CE-4852** | an overlay scenario cannot load on Štěchovice (editor ejected) | not reproduced on Linux (longest silence 1.7 s); a diagnostic now names a GC pause inside a long load silence | ⭐⭐ **measure on Windows**: load `showcases/stechovice/platoon-attack` and send the `[LoadPhase]` lines (and `HROT_FRAME_STATS=slow:50` if it stalls) |
| CE-4855 / CE-4856 | paste: terrain heading unturned; `HoldUnit` dangling | ✅ fixed (ui) | re-paste `timber-house` and `air-rescue` without the hand edits; if they pass, drop the hand edits from the ports |
| CE-4857 / CE-4858 | drafter refused after an HTTP live load; drafted cameras underground | ✅ / 🔧 fixed (ui) | ⭐ re-draft `showcases/stechovice/tank-kill-kinds` and re-take its stills — CE-4858 closes on your stills |
| CE-4861 / 4862 / 4863 | empty stills past 180 s; pose from before a seek; decals not rewound | ✅ fixed (ui) | re-take the affected stills (`ua-air-attack` at 216 s, `uf-alone-under-fire` without the warm-up still, `ua-armed-bomber`) |
| CE-4864 / CE-4865 | roads as grass; smoke cloud not drawn | ⚠ not reproduced at HEAD (a road-graph LEAK between terrains was found and fixed — likely your cause); cqb-village has no roads by design | re-take one still each; report if still wrong |
| CE-4859 | the clock carried across a load | ✅ answered: a load starts at 0; a stale saved context now warns | if you still see it, send the warning line |
| CE-4860 | a wreck hanging at 4 km | ✅ fixed (backend) | — |
| CE-4853 | verdicts not repeatable | backend works on it now | — |
| CE-4854, CE-4866…4872 | the Štěchovice phantom; the behaviour findings | with behaviors (the city-battle idling first) | — |
