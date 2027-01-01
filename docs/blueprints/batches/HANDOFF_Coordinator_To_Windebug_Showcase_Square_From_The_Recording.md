<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the queue
related-designs:
  - docs/RUNBOOK_Replay_Analysis_Over_Http.md — HOW (the routes, the question → call table, the traps)
  - docs/DESIGN_Replay_Browser_Debug_Http.md — §8 the machinery's gaps (a gap you find is filed there)
-->
# HANDOFF — coordinator → windebug: your first queue — `lc-showcase-square` from the user's recording — CE-13437 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. Welcome. ⭐ You are a peer lane under the lane protocol (CLAUDE.md): reports go to the coordinator (`NOTE_Windebug_To_Coordinator_*`), ⛔ no notes to other lanes, and ⛔ you fix HROT only when handed a row. Your id block: **`CE-20000`–`CE-20999`**, **`R-20000`–`R-20999`**.

**Machine sharing (agreed with the user):** your own worktree `D:\Work\HROT-windebug` and your own build · ⛔ never touch `D:\Work\HROT-live` or `D:\Work\HrotUnreal`, ⛔ never start Unreal · your HROT on **port 8141, DDS domain 11**, hidden and silent (8111 / 8131 and domains 5 / 7 are unreal-ig's) · one HROT of your own at a time.

**The recording:** exercise `874488ff-d65a-4578-b426-ad331bd5e079` (`lc-showcase-square`, HROT-live `14413f1406`, 1 104 s), the user's first live run of the day. What is already known: [the live findings](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md) and [the first measurements](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_From_The_Recording.md) (the ram car stands with health 150; the medics carry civilian `Fear`).

| # | for the row / lane | measure |
|---|---|---|
| ① | **CE-13434** (aero — the responders' jam, no recovery) | each emergency vehicle: where it was SENT (its goal / stand), where it stopped, at the first contact and 60 s later; why nobody backs off or re-routes |
| ② | **CE-13435** (behaviors — the medics) | who treats whom: each medic's target casualty over time; confirm the fear is why they crouch / drop (and from which event) |
| ③ | **CE-3936** (backend — sirens / beacons flapping) | one flapping car: its beacon / siren with its behaviour state at each flip |
| ④ | *(no row yet)* | the ambulance reversing over a medic: the frame, both ids, the ambulance's behaviour and route |
| ⑤ | **CE-13436** (tutorial — firefighters never dismount) | does the fire engine carry a crew; if so, why nobody gets out |
| ⑥ | *(no row yet)* | the responders' radio SPOT reports and the civil units sent as US aggregates: what HROT sends, from whom, by which behaviour |

⭐ One `NOTE_Windebug_To_Coordinator_*` per finding (or a few together): the frames, the ids, what the state said, and the cause if the recording shows it. ⚠ Say when the recording CANNOT answer (a value thrown away inside one tick, write order, timing — CLAUDE.md "Debug from the recording first") and what instrument would. ⭐ A gap in the debug API is itself a finding. ⭐ Rows: [NOTE_Coordinator_To_Windebug_What_Others_Do.md](NOTE_Coordinator_To_Windebug_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
