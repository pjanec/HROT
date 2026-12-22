<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §2 the queue table
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the handoff this answers
  - PROTOCOL_Autonomous_Lanes.md — the overnight rules
  - STATUS_Ship_Queue.md — the OTHER bug lane; the claim rule keeps us apart
-->
# STATUS — drone lane, the old-bug sweep (46 behaviour / scenario reds)

**Handoff**: [HANDOFF_Coordinator_To_Drone_Bug_Sweep](HANDOFF_Coordinator_To_Drone_Bug_Sweep.md), scope frozen at `6c4cbb7ec9` + `e76e738e1a`.
**Branch** `drone`. **Id block** `CE-15000`–`CE-15999` / `R-15000`–`R-15999`; next free **`CE-15002`**.
**Self-wake-up**: `drone self-wake-up`, hourly, `trig_01M9uuyi8oJ1wSZxQmxzXVv4` — ⛔ never delete (R-4292).

## 1. Where I am

| | |
|---|---|
| merged before start | `coordinator` `ship` `behaviors` `backend` `ui` `terrain` `aero` `unreal-ig` → pushed `c7076e5bf5` (two tracker conflicts, both sides kept) |
| all 46 rows CLAIMED | `🔨 IN WORK by drone 2026-12-22` in the tracker, pushed before any code (handoff rule ②) |
| in progress | **wave A — validity**: re-run every row's own rail / scenario on the merged tree (rule ③) before any root-cause |

## 2. The queue

Legend: ⏳ not started · 🔄 running · ✅ closed (passes — evidence) · ⚠ re-described · 🔨 fixed (sha) · ⛔ skipped (why) · 📝 decision written

| # | row | scenario / rail | state | evidence |
|---|---|---|---|---|
| 1 | CE-2564 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 2 | CE-2565 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 3 | CE-2566 | HitModelTests.CE2566_* | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 4 | CE-2567 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 5 | CE-4630 | bt-doors (--mode all) | ⏳ | already "NOT REPRODUCED" |
| 6 | CE-4665 | pc-corridor-fight / uc-urban-battle | ⏳ | already "STILL NOT REPRODUCED" |
| 7 | CE-2160 | Roe-authoring scenario, cluster crash | ⏳ | |
| 8 | CE-2341 | bc-room-clear | ⏳ | |
| 9 | CE-3477 | bc-room-clear | ⏳ | |
| 10 | CE-2260 | BC-4 grenade before entry | ⏳ | live-blocked on backend |
| 11 | CE-2360 | AQ102 I-4 | ⏳ | |
| 12 | CE-2436 | cc-battalion | ⏳ | |
| 13 | CE-2451 | archer-ambush + 6 | ⏳ | |
| 14 | CE-2464 | ua-squad-danger-crossing-hold + 2 | ⏳ | |
| 15 | CE-2497 | uf-corner-fight | ⏳ | |
| 16 | CE-3449 | bt-grenade-posture / bt-mortar-roof / df-civilian-ordered / bc-house-clear | ⏳ | |
| 17 | CE-3478 | bt-doors | ⏳ | |
| 18 | CE-3479 | bt-window-duel | ⏳ | |
| 19 | CE-5036 | bt-doors (same row as 17) | ⏳ | |
| 20 | CE-3514 | dv-rifle-window | ⏳ | |
| 21 | CE-3552 | tr-episode-death-continue | ⏳ | |
| 22 | CE-3554 | bulldozer-armour | ⏳ | |
| 23 | CE-3555 | ia-area-defend + 2 | ⏳ | |
| 24 | CE-3559 | parallel-safety, Demeanour | ⏳ | |
| 25 | CE-8340 | ten civilian demos, parallel flags | ⏳ | |
| 26 | CE-8332 | fc-console-exposure-record (split) | ⏳ | |
| 27 | CE-8334 | AimAndFireExecutorTests.CE2166_* | ⏳ | |
| 28 | CE-8338 | an episode's debrief has no controller | ⏳ | ui's — likely skip |
| 29 | CE-8342 | ac-sam-dodge-route | ⏳ | |
| 30 | CE-2533 | farm-under-fire | ⏳ | |
| 31 | CE-2543 | ts-house-defenders | ⏳ | |
| 32 | CE-2546 | fc-debrief-c6 (split) | ⏳ | |
| 33 | CE-2547 | truck row, split | ⏳ | |
| 34 | CE-2553 | village-street-fight | ⏳ | |
| 35 | CE-2558 | village-street-fight | ⏳ | R-2164 may already have fixed it |
| 36 | CE-2560 | pc-defend-house | ⏳ | |
| 37 | CE-2561 | PersonHandsTests.CE3248_* | ⏳ | |
| 38 | CE-2563 | pc-defend-house, MG gunner | ⏳ | |
| 39 | CE-13105 | bl-river-crossing | ⏳ | |
| 40 | CE-9023 | uc-urban-battle | ⏳ | |
| 41 | CE-4666 | pc-defend-house live | ⏳ | |
| 42 | CE-4668 | pc-defend-house live | ⏳ | |
| 43 | CE-4669 | pc-defend-house live | ⏳ | |
| 44 | CE-4854 | Štěchovice ear verdicts | ⏳ | |
| 45 | CE-11057 | napalm live-play | ⏳ | |
| 46 | CE-1133 | RTS right-click | ⏳ | ui's surface |

## 3. Ids allocated

none yet (next free `CE-15002`).
