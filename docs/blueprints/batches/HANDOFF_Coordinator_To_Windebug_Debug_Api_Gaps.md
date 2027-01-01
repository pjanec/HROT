<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → windebug: CE-13440 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **now**. From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) of today's `lc-showcase-square` recording. Realism defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13440** | TWO GAPS IN THE DEBUG API FOUND MEASURING THE RECORDING: ① `POST /replay/search` returns `networkId: null` for most hits when unfiltered, so each unit needs its own search (~15 s a file); ② `GET /exercises` does not list a recording folder copied in from elsewhere (only `POST /replay` by id opens it). Fix both (owning design: `DESIGN_Replay_Browser_Debug_Http.md` §8), update the runbook. Done: rails; the runbook. |

⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Windebug_What_Others_Do.md](NOTE_Coordinator_To_Windebug_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
