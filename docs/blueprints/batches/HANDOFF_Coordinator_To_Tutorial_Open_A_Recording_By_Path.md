<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 the debug API's gaps and additions
  - docs/RUNBOOK_Replay_Analysis_Over_Http.md — the recipe to update
-->
# HANDOFF — coordinator → tutorial: open a recording read-only from any folder — CE-13467 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **after CE-13466**. 🔒 User: *"the read-only open from a path wherever it is without copying; that is the most frequent use; recordings are long, copying makes no sense is most cases"*. Neighbours: windebug (the main user — it analyses unreal-ig's recordings on the same Windows machine; R-4481).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13467** | OPEN A RECORDING READ-ONLY FROM ANY FOLDER, WITHOUT COPYING IT: today an HROT opens only recordings inside its own store (`data/nodes/node-1/exercises/<id>/`), so windebug copied unreal-ig's recording into its own checkout to analyse it. ⇒ the debug API opens a recording where it lies — `POST /replay` with a folder path (any checkout, any disk) — READ-ONLY: nothing is written into that folder (no index, no meta update, no keep, no lock files), and the live HROT that owns it is never disturbed; search, seek, advance, breakpoints, `GET /entities` / `brain` / `journal` all work on it. A recording still being written opens up to its last complete frame (or says clearly that it is still recording). Runbook (`docs/RUNBOOK_Replay_Analysis_Over_Http.md`) and `DESIGN_Replay_Browser_Debug_Http.md` §8 updated: *open by path* is the normal way; copying only when the folder cannot be reached. ✅ DONE WHEN: a rail — a recording opened by a path outside the store: every file in that folder byte-identical and no new file after a full analysis (search + seek + advance + entity reads), red if anything is written; a rail — a path to a recording in progress opens to its last complete frame (or the clear refusal); the replay / search rails green on a by-path recording; the runbook's recipe run once on a real recording (`lc-showcase-square`'s) and said in the report. |

⭐ Mark `🟡 BUILDING` + push first.
