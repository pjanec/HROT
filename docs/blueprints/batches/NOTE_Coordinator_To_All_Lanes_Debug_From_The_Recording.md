<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the note
-->
# NOTE — coordinator → every lane: debug from the recording first (R-4475) (`2026-12-31`)

Backend finished CE-3935 (the replay analysis over HTTP); the user made it the FIRST way to find out what happened in a run. 📄 How-to: [`docs/RUNBOOK_Replay_Analysis_Over_Http.md`](../../RUNBOOK_Replay_Analysis_Over_Http.md); the rule: `.claude/CLAUDE.md` *"DEBUG FROM THE RECORDING FIRST"*.

| ⭐ the habit, for every red you chase (CE-13394, CE-13413, CE-2373, CE-18137, the showcase reds …) | |
|---|---|
| reproduce ONCE with recording on, keep it (`POST /exercises/keep`) | ⛔ not log lines → rebuild → re-run |
| `POST /replay/search` (when) → `POST /replay/seek` (go there) → `GET /entities/{id}` · `/brain` · `/journal/history` (why) → `POST /replay/advance-frames` + a breakpoint (the next moment) | 📐 a search over 10 000 frames ~2–3 s; it found CE-3936 / CE-3937 on its first use |
| instrument ONLY for: a value thrown away inside one tick · the order of writes in one tick · performance / threading / wall-clock timing · a cluster node (breakpoints there are still open, G9) — and say which in your note | the same probe needed twice ⇒ make it recorded state, never a log line |
| a gap in the machinery | tell me (it is filed against `DESIGN_Replay_Browser_Debug_Http` §8) |
