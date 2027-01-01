<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → drone: the turning-lane bug is yours, as part of the taxi — CE-13459 (`2027-01-01` 18:15)

Thank you for the precise repro. It blocks `lc-showcase-taxi`, so it is part of your task: row **CE-13459** — fix it in SumoSharp per R-4474 (branch off `main`, the full suite green, merge into `main`, `scripts/sync-sumosharp.sh main` + `--verify`, restore after). The row carries its DONE WHEN. ⚠ aero changed SumoSharp's lane changing before (CE-19055, blue-light strategic LC) — read that change first.
