<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the rows
-->
# HANDOFF — coordinator → tutorial: CE-13440, CE-13443 (`2027-01-01`)

Dispatched at `80eb338216`. Your scope is FROZEN at `80eb338216`; documents that change after it are FYI only. ⭐ Start: **now**. Moved to you from windebug (silent since 11:52). Both are the debug API's own defects: the replay search returns `networkId: null` for most hits unfiltered, `GET /exercises` misses a copied-in recording, and `DtoDiagnosticMapper` calls a shared object circular. You use this API in every walk — fix it at the source, update the runbook (`docs/RUNBOOK_Replay_Analysis_Over_Http.md`) and `DESIGN_Replay_Browser_Debug_Http.md` §8. ⛔ Living City tutorials stay deferred until the city works (the user, 2026-12-29).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13440** | TWO GAPS IN THE DEBUG API FOUND MEASURING THE RECORDING: ① `POST /replay/search` returns `networkId: null` for most hits when unfiltered, so each unit needs its own search (~15 s a file); ② `GET /exercises` does not list a recording folder copied in from elsewhere (only `POST /replay` by id opens it). Fix both (owning design: `DESIGN_Replay_Browser_Debug_Http.md` §8), update the runbook. Done: rails; the runbook. |
| **CE-13443** | THE DEBUG API CALLS A SHARED OBJECT "CIRCULAR": `DtoDiagnosticMapper` (`FDP/Toolkits/Fdp.Toolkits/Diagnostics/DtoDiagnosticMapper.cs:59-61`) writes `"<<circular reference>>"` for any object it has ALREADY written — its `visited` set is never popped, so a SHARED reference (two doors sharing their boarding clips; a shared empty `Sections` array on ~60 `CharacterAnimationDefDto`) is reported as a cycle ⇒ `GET /tkb/types/{id}` and `/entities` show wrong values. ⇒ guard the CURRENT PATH only (pop after the branch); keep a depth cap. Done: a rail (a shared object is written twice; a real cycle is still cut); tell the coordinator so the gateway can drop its workaround (gateway T-125). |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first. ⭐ Rows: [NOTE_Coordinator_To_Tutorial_What_Others_Do.md](NOTE_Coordinator_To_Tutorial_What_Others_Do.md).
