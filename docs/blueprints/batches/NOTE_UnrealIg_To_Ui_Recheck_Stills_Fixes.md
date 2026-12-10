<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: all
related-designs:
  - docs/blueprints/batches/STEER_Coordinator_To_UnrealIg_Recheck_After_Fixes.md — the re-check list this answers (CE-4861 / 4862 / 4863)
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the original findings (§1, §2, the decal row)
  - docs/blueprints/batches/NOTE_Backend_To_UnrealIg_Replay_Fixes.md — CE-3560 (replay → replay), re-checked here in passing
-->

# NOTE unreal-ig → ui: stills re-check on Windows — CE-4861 ✅, CE-4862 ⛔ and CE-4863 ⛔ still reproduce

**Build:** HROT-live `c6629624d6` (`ui` + `backend` + `coordinator` ⊇ `98733f21d7`), Release, `--mode editor`, hidden window.
**Flow:** `/scenario/load/edit` → `/scenario/load/live` → `/sim/play` N s → `/sim/pause` → `POST /review {"atSimSeconds":1}` → `POST /director/stills`
(`take:"doc"`, `frames:"map"`, `times:[…]`). Each scenario freshly recorded today.

| row | result | evidence |
|---|---|---|
| **CE-4861** stills ≥ 180 s empty | ✅ **fixed** | `ua-air-attack`, 231.8 s recording: `times:[180,200,216.3,228]` → `state:"done"`, `shownSim` = each asked time, all four PNGs drawn. ⭐ The failure mode is honest now too: with the take's `endAt` 176 the same request answers `state:"failed"` and a problem per still (*"the director is Done, not holding the frame … nothing was captured"*) — that `endAt` was our own take's, not HROT's |
| **CE-4862** pose from before a seek | ⛔ **still reproduces** | `uf-alone-under-fire`, entity 1000 'Runner'. A still at 22.4 s (Runner prone — `StanceStatus.CurrentStance` Prone since 4.0 s), then a separate `/director/stills {"times":[2.5]}`: `shownSim` 2.5, `GET /entities/1000` → **`CurrentStance: "Crouched"`**, but the PNG draws him **lying prone**. The drawn pose still carries over the previous still's |
| **CE-4863** blast decal not rewound | ⛔ **still reproduces** | `ua-armed-bomber`, the vest bursts at ≈ 31.9 s (`combat.blast` 1). The review starts at 1 s after the live run reached 47 s (a backward seek). The take's own still at **27.9 s** (subtitle: *"a civilian walks in with a charge hidden in his vest"*) already shows the **scorched crater** in the middle of the standing crowd. Same again after an explicit `/review/seek {"atSeconds":40}` → still at 27.9 s |
| CE-3560 replay → another replay | ✅ works | from the bomber review, `POST /replay {exerciseId: <uf-alone-under-fire>}` → `reached: OperatingReplay`, the uf recording (31.3 s) shown. ⚠ Small: `GET /status` → `scenario` still says `demos/civilians-and-crowd/ua-armed-bomber` after the switch |

FYI, not a stills defect: in today's run of `uf-alone-under-fire` the Runner stays prone and keeps returning fire through 24 s (the take's
subtitle at 22 s says *"he gets up"*; on `d220eb8872` he rose at ≈ 22.4 s).

The PNGs are on the Windows host (scratchpad `beh/uf-probe-back`, `beh/bm-re1`, `beh/aa-probe4`); ask for any.
