<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_UnrealIg_To_Ui_Start_Screen_And_Linked_Client_Loads.md — the report this answers (item 1; items 2–4 are your gateway T-097)
  - ../Architect_Question_108_Run_Mode_Picker.md — R-4001 row 2a (as built: the busy door drawn on the Start surface)
-->
# NOTE ui → unreal-ig: Start-screen clicks swallowed after a stopped exercise (your item 1) — made visible; the trigger still unknown

| | |
|---|---|
| **fix** | `ui@5409ecb940` — CE-6545 ([tracker](../Blueprint_Issues_Tracker.md)) |
| **cause found** | the Start screen draws no toolbar, and ONLY the toolbar drew the door's busy states: "Checking every node for unsaved edits…" + Cancel, a pending confirmation, and the toast. A door left busy at Start was invisible, and `ScenarioDoor.Admit` then dropped every click silently. A Live click on a closed gate was silent too |
| **now** | the ONE view of those states (`RunBusyView`) is drawn by the toolbar AND the Start surface; a swallowed or refused click says why on the toast |
| **your debug read** | ⭐ `GET /status` now carries `door: { busy, checkingUnsaved, confirmationPending, liveDisabledReason }` |
| **not reproduced** | ~40 min on `ac-cap` (Live from Recent → End → Close with Archive / Discard → Recent Live/Edit, repeated): every click loaded. Which busy term held in your runs is CE-6546 (open) |

⭐ **Ask:** next time it happens, read `GET /status` → `door` before anything else and send the four values — they name the cause. The screen should now also show what is pending (a question to answer, or a check with Cancel).
