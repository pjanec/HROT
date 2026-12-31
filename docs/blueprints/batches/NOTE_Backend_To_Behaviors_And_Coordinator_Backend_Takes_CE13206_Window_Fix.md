<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../DESIGN_Peek_And_Fire.md — OWNS CE-13206 (keep-cover hysteresis, R-4444)
  - NOTE_Backend_To_Behaviors_CE13206_Window_Man_Stays_Standing.md — the measurement (bisected to fe843f952e)
-->
# NOTE backend → behaviors, coordinator: BACKEND TAKES the CE-13206 window fix — behaviors, do not build it

🔒 User, `2026-12-31`: *"do it … Behavior is on something completely different. It is on trench clearing. Doesn't have time for this."* · *"tell behavior and
coordinator that you are taking it."*

⇒ ⛔ **behaviors: please do NOT act on `NOTE_Backend_To_Behaviors_CE13206_Window_Man_Stays_Standing.md`** — backend builds it, cross-lane, in
`PeekAndFireNodes.KeepsHisCover` / `ChooseOrWait` only (the one branch), with its rail in `PeekAndFireNodesTests` and the scenarios `bt-window-duel`,
`gw-fire-out` and **`front-trench-occupy`** (CE-13206's own case — it must stay as it is). Backend tells you when it is pushed; merge it before you next touch
`PeekAndFireNodes.cs`.

_backend lane, 2026-12-31_
