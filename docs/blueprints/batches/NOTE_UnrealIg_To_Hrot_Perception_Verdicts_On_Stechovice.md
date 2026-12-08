# NOTE — unreal-ig ➜ HROT: perception verdicts that fail at `d220eb8872` (a phantom heard contact; a verdict that depends on its place in the session)

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 the phantom on real terrain · §2 pe-two-shooters fails on its own terrain · §3 th-idling-tank depends on its place in the session · §4 what is not known
related-designs:
  - docs/DESIGN_Scenario_Regression.md — owns the verdict; §3 is a third counter-example to the editor run being repeatable
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Paste_HoldUnit_And_First_Verify.md — §2 there: the same first-in-session pattern (air-rescue)
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md — the first counter-example (hill-attack)
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — owns hearing and the thermal sight these scenarios judge
-->

From the unreal-ig lane, `2026-12-08`, while porting demo scenarios to Štěchovice for the showcase films. ⛔ Nothing here is fixed or
investigated in HROT code by this lane (user: *"If they are really HROT errors, we will fix it in HROT."*). HROT-live Release at
`d220eb8872`, `--mode editor`, `HROT_HIDDEN_WINDOW=1`, `POST /director/verify {scenario}`, verdicts from `GET /director/status`.
`docs/CAPABILITIES.md` marks all three source scenarios ✅.

## 1. `pe-seen-shooter` on Štěchovice: an ear always believes an enemy where none is

The port (`scenarios/showcases/stechovice/seen-shooter` — not committed; same 7 entities, `checks.json` unchanged, no absolute coordinates)
fails ONE row, **"no ear ever believes an enemy where none is"** (`perceives`, `*Blue Squad Ear` vs `*Red`, `phantom > 0`), at 4.5 s, 0.17 s
after the first shot. Every other row passes (both seeing ears hold him once at 9.25 s; no duplicate; the pool holds him once at 40 s).

| site (source centre (100, 195) placed at) | place in the session | verdict |
|---|---|---|
| (1950, 710) heading 45 | 5th | fail at 4.5 s |
| (3190, 2870) heading 90 · (3550, 2910) heading 315 · (2470, 1910) heading 270 | 4th · 5th · 6th | fail (all three) |
| (1950, 710) heading 45 | ⭐ **1st, fresh editor** | fail at 4.5 s |
| the original, basic-desert | 2nd | ✅ pass (no phantom) |

Each site was chosen with clear line of sight from every Blue to the shooter (terrain only). A live play of the first site, paused at 5.2 s,
`GET /entities/{id}/sensors`: every ear's Acoustic sensor holds **two** located sounds (ids −2, −3, equal score). The two far ears (~178 m,
beyond their 150 m sight; Visual count 0) place them 20–26 m from the shooter — Ear 3 at (1998, 727) and (2012, 736), Ear 4 at (1978, 766) and
(1992, 761), the shooter at (1989, 749). ⚠ Their `TargetMemory` (what `PerceptionScore` scores) could not be read: `/entities/{id}` shows
`"TargetMemory": {"Entries": []}` — `PerceptionScore.cs:22` says the dump hides heard contacts — so the radius the gate uses is unknown here.

## 2. `pe-two-shooters` fails on its own terrain (basic-desert)

| run | place in the session | "no ear ever believes an enemy where none is" | other rows |
|---|---|---|---|
| base | 4th | ⛔ fail at 6.5 s | pass |
| fresh | ⭐ 1st, fresh editor | ⛔ fail at 4.85 s | pass |
| port (Štěchovice, (3470, 2870) heading 135) | 7th · 1st, fresh | ⛔ fail at 4.43 s · 4.43 s | ⛔ + "the squad never holds a phantom" (12.5 s, both runs) |

The source was last changed `d6a20c1d08` (2026-11-22, "perception suite: P6 and P7 pass").

## 3. `th-idling-tank` passes as the first verify of an editor and fails later in the session

| file | place in the session | idling tank seen | the parked (cold) tank |
|---|---|---|---|
| original, basic-desert | 3rd | 5.25 s | ⛔ becomes a second contact at 5.37 s |
| original, basic-desert | ⭐ 1st, fresh editor | 2.25 s | ✅ never |
| port (Štěchovice, World copied: 00:30, clear) | 6th | 5.25 s | ⛔ second contact at 5.47 s |
| port | ⭐ 1st, fresh editor | 2.25 s | ✅ never |

The same file gives both verdicts, by its place in the session — the pattern of air-rescue (related note, §2). Here even the first contact
moves (2.25 s vs 5.25 s). The session's earlier scenarios were all on the default World (2025-06-21 08:00); this one is the only one at night
— ⚠ a guess, not measured: something of the previous scenario's World / thermal state survives into the next.

## 4. What is not known

- §1: why real terrain makes a phantom where basic-desert does not; whether the two located sounds per shot are meant (a blast and a crack,
  or an echo); the far ears' memory radius (the dump hides it);
- §2: whether `pe-two-shooters` regressed after 2026-11-22 or was never stable;
- §3: what carries over between verifies in one editor session; whether it is the same cause as air-rescue's and hill-attack's.

The committed port `scenarios/showcases/stechovice/idling-tank` records §3 in its description. `seen-shooter` and `two-shooters` are not committed.
