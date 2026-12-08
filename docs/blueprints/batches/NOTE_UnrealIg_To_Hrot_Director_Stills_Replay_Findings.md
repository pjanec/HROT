# NOTE — unreal-ig ➜ HROT: four findings while taking replay-exact map stills of the demos

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 stills at sim ≥ 180 s · §2 pose lag after a seek · §3 the sim clock carries over between scenarios · §4 Apache rockets land long
related-designs:
  - docs/blueprints/batches/NOTE_UnrealIg_To_Hrot_Director_Draft_On_Live_Load_And_Real_Terrain.md — an earlier director finding (live load leaves no scenario shown)
-->

From the unreal-ig lane, `2026-12-08`, while taking documentary map stills (`POST /director/stills`, `frames:"map"`) of demo scenarios from their
own replays. ⛔ Not fixed or investigated in HROT code by this lane (user: *"If they are really HROT errors, we will fix it in HROT."*).
HROT-live Release at `d220eb8872`, `--mode editor --domain 7`, `HROT_HIDDEN_WINDOW=1`. Flow per scenario: `/scenario/load/edit` →
`/scenario/load/live` → `/sim/play` N seconds → `/sim/pause` → `POST /review {"atSimSeconds":1}` → a take with shot/blast anchors → `/director/stills`.

## 1. A still at sim ≥ 180.0 s comes back empty, with no problem reported

`demos/air/ua-air-attack`, recording sim 121.9 → 222.7 s (101.5 s). Probe stills (`"times":[…]`): 168, 170, 172, 175, 178, 179, 179.5 → each shown,
`shownSim` = the asked time. 180.0, 185, 200, 216.3 → `shownSim` **null**, the PNG is written, and the reply lists **no problem**. So a still of the
A-10 knocking out the lead truck (≈216 s) cannot be taken. The status route reports `simTime` only while `Phase == Playing`
(`DirectorRunner.cs:1485`), so the runner apparently leaves Playing before the capture; why at 180.0 exactly was **not** found (`SceneFrames` is
180 *frames*, `DirectorStills.cs:47` — possibly a coincidence). ⚠ The silent part is the defect either way: an empty still should be a problem row.
**Reproduce:** the flow above, then `{"scenario":"demos/air/ua-air-attack","times":[179.5,180]}`.

## 2. After a seek the map draws a soldier's pose from BEFORE the seek

`demos/infantry-and-squads/uf-alone-under-fire`: a still at 22.4 s (the Runner rising) taken right after one at 5.3 s shows him still prone;
the same 22.4 s still taken after a warm-up still at 22.0 s shows him crouched — the correct pose (`StanceStatus.CurrentStance` at 22.4 s,
read after `/review/seek`). The drawn pose animates from the previously shown pose, and the director holds only `SettleFrames = 3`
(`DirectorStills.cs:43`) before capturing. ⇒ a still depends on which still came before it. Workaround used: a warm-up still 0.4 s earlier.
⚠ A seek should snap the drawn pose, not blend into it.

## 3. The sim clock is not reset when another scenario is loaded

After one scenario ran to ≈40 s, loading `demos/platoons-and-vehicles/ua-technical-scoot` (edit + live) logged
`[TimeSync] RESUME. SimTime: 00:00:40.368` and the new run started at sim 40.4, not 0 — a "60 s" run recorded only 21 s of the new scenario
until the runner measured time relative to the start. It is how `ua-air-attack` began at 121.9 s and ran into §1. Whether a fresh scenario is
*meant* to keep the clock was not checked against a design.

## 4. The Apache's rockets land 240–390 m beyond their target

`demos/air/ua-air-attack`, entity 1004 (Apache), `TargetMemory` target at (500, 400). It fires 7 rockets from (505, 2896 → 2775), flying south.
The 7 `combat.blast` events (frames 1622–1692) are at y = 9 … 162, x = 461 … 535 — **all past the target**, 238–391 m long, none a hit.
The scenario's checks only ask that rockets are fired, so it passes. Not investigated (aim point, ballistics or the release range).

