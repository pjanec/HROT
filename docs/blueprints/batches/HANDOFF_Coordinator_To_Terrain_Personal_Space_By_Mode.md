<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §5.3 the civilian contact rule (CE-13376)
-->
# HANDOFF — coordinator → terrain: personal space by mode — civilians only (`2026-12-31`)

Dispatched at `cd8632a5fa`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13397** (before or with CE-13404, the crowd-panic showcase).

🔒 User, `2026-12-31`: *"when crowd is panicking, it is not really avoiding each other. It is pushing on each other very close"* · *"In panic situations, there is no need. Actually, it's the opposite need. So only for riots or other non-panicking situations it makes sense"* · *"I am afraid that a lot of stuff can break when we change the spacing for the soldiers"* · *"in the trenches I meant when they need to go against each other. Pass."*

| row | what | done when |
|---|---|---|
| **CE-13408** | ⭐ two different things: (1) BODY CONTACT (your CE-13376: no walking through another body — closest pair 0.46 m) is physical and stays — a panic crush presses body to body, it never passes through; (2) PERSONAL SPACE (civilians keep ~1.6 m apart while walking — drone measured) is social: right for a calm stroll, wrong in a panic, smaller in a protest / riot. ⭐ Measure first: the spacing of a calm street, a protest, a riot and `s6-crowd-panic` against real densities (calm ~0.5 p/m², protest 2–4, crush 5–7); then personal space by mode (calm keeps it, protest / riot smaller, panic ~0) and, if the crush is still too loose, the body-contact distance trimmed to body size (~0.4 m). ⛔⛔ **SOLDIERS ARE NOT CHANGED** — they must squeeze past each other in a trench or a staircase; any soldier change is its own measured row, only if the user asks | the measured table in the design; `s6-crowd-panic` presses (a realism row: peak density in the crush band); calm `pl-*` walkers keep their space; the riot group green |

⭐ Current rows: [NOTE_Coordinator_To_Terrain_What_Others_Do.md](NOTE_Coordinator_To_Terrain_What_Others_Do.md). Mark the row `🟡 BUILDING` and push before code (R-4470). Report `NOTE_Terrain_To_Coordinator_*`. ⛔ No submarines.
