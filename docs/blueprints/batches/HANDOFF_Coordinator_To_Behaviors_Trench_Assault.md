<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — §4 TrenchClear (the state diagram), §7 TF-2′ / TF-3, §8 `front-trench-clear`, §12 stage 2 (READY-TO-BUILD, every decision approved R-4412…R-4415)
  - docs/designs/group-maneuvers/DESIGN_Building_Clearing.md — the room drill TrenchClear REUSES (roles, the grenade before entry, CB-6, the friend-in-radius rule)
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — §4 / §5 VT-4 who may climb (CE-13040)
  - docs/designs/modern-front/PLAN_Modern_Front.md — MF-6 (CE-13018, `front-trench-assault`)
-->
# HANDOFF — coordinator → behaviors: the trench assault — `TrenchClear` (`2026-12-29`, R-4412…R-4415)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-29`: *"I cannot find the trench clearing scenario. Is there any?"* → *"yes, give trench assault to behaviors"*. ⭐ `front-trench-assault`
exists and is red by design (written before the feature, R-4402); this builds the drill.

⭐ **ONE drill, two rows:** CE-13018 (the plan's MF-6, `front-trench-assault`) and CE-13049 (the design's `TrenchClear`, `front-trench-clear`) are the
SAME drill — build it once, tick both. ⛔ A second clearing implementation is TF-2′'s rejected alternative: reuse the room drill's pieces.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13040** (the part the assault needs) — who may climb | the trench assault opens the climb links (VT-4): attackers get INTO the trench over the lip; measure first what CE-13017 / the ordered climb already built (`lt-trench-climb-out`, `front-trench-exit` exist) and build only the assault's part | the attackers enter the trench in `front-trench-assault` (its row 3) |
| 2 | **CE-13049 = CE-13018** — `TrenchClear` | Trench Fighting §4 as drawn: Approach · Enter · File · HoldAtCorner · Grenade · Advance · Junction · Cleared — legs by fire, corners by grenade (the #2 man throws, TF-3 / RUSI), a rear guard per junction, role succession, a two-man team valid. ⚠ It WAITS on backend's stage 1 (CE-13042 the grenade check counts the earth, CE-13043 trench corners as EQS answers — dispatched to backend FIRST, now): design the details and build what does not need them meanwhile; ⛔ never a local stand-in for them | `front-trench-assault` 4/4 (cover · a grenade before the first man enters · an attacker in · no defender alive in a position 120 s after entry) and `front-trench-clear` (new, §8's rows) passing; the parallel checks; the design §4 updated to the as-built |

⭐ Realism rows strict, outcomes not (R-3130). Autonomous under the protocol, a started commit, red-proof by a compiling mutation, `--smoke` ONCE in the
background before you report. ⭐ The hill-attack smoke you have running counts for nothing here — this batch reports its own.
