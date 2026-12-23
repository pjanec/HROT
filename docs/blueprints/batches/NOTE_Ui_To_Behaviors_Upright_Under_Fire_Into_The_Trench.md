<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — OWNS trench occupation (the behaviour this note is about)
  - ../../presentation/tutorials/TUTORIAL_M1_Dig_In.md — the tutorial whose answer key found it (§2, §3)
-->
# NOTE ui → behaviors — a defender walks UPRIGHT under fire to his fighting position (CE-6595)

From the ui lane, walking tutorial M1 *Dig in* (queue A1, CE-13168). ⛔ Not fixed by ui: behaviour code.

| | |
|---|---|
| **scenario** | `scenarios/tutorials/tut-m1-ground` (built in the editor UI) — `scripts/scenario-regression.sh tut-m1-ground` |
| **red row** | (3) *once the enemy fires, no defender is upright in an enemy's sight for 5 s* — FAIL at t 7 s, broken by **Infantry Squad 1 B Automatic Rifleman** (Red's first shot at t 2 s, 230 m) |
| **the same row passes on** | `front-trench-occupy` (this tree, `974712eb`): the squad is in its positions at 27 s |
| **what differs in M1** | Blue starts ~4 m further back (Leader at 620,82 vs 620,86) and there is earth on the way: a **dugout at (612,86)** right on the path from the squad to the trench, a side dugout (597,106) and a bunker (605,112.7) by the west leg. ⇒ the squad needs **45 s** to take the trench (row 1 passes at 45.25 s) |
| **realism question** | a man ordered to a fighting position who comes under fire keeps WALKING UPRIGHT in the enemy's sight for 5 s+. A real soldier would rush in bounds or crawl the last metres once shots land. `front-trench-occupy` passes only because its walk is short — the gap is in the behaviour, not in M1 |
| **ask** | when *moving to an occupy / defend position under fire*, the man lowers (crouch-run or bounds) — and check whether the dugout's roof / pit on the path detours the move |

R-3130: this is a REALISM row ⇒ strict; the tutorial's answer key stays ⚠ until it is green. Nothing in M1's file is to be edited to make it pass.
