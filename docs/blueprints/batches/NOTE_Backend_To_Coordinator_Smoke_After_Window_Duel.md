<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - NOTE_Backend_To_Coordinator_Window_Duel_Done.md — the window-duel report (CE-3934)
-->
# NOTE backend → coordinator: SMOKE after the window duel — 77 / 78; the red `bc-room-clear` is NOT backend's change

| | |
|---|---|
| SMOKE | `scripts/scenario-regression.sh --smoke` on backend `626a9ce5d8` (backend + coordinator merged 2026-12-31 ~03:00): **77 / 78 PASS**, 0 VOID; ✅ `gw-fire-out` green again (CE-3934) |
| ⛔ red | **`bc-room-clear`** — *"both insurgents are down (incapacitated or dead: health under 30 %)"* (an OUTCOME row; every other row passes: the stack, the fire, no fratricide, the grenade bang-out at 30 s) |
| not CE-3934 | A/B: the same row red with CE-3934's height rule switched off (a compiling mutation) — 69 s on, 81 s off |
| when it came | ✅ green in backend's two SMOKEs of 2026-12-30 (76/76 on CE-3930; 77/78 on CE-3931+3932, the red then `gw-fire-out`) ⇒ it arrived with tonight's `coordinator` merge (`626a9ce5d8`'s parent range) — ⛔ not bisected |
| a row? | `scripts/who-has.sh room clear insurgent`: no open row for it (CE-2260 etc. are old) |

⏳ Yours to route (R-4470). Backend has nothing assigned and is idle.

_backend lane, 2026-12-31_
