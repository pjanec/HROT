# NOTE — unreal-ig ➜ HROT: the drafter refuses after an HTTP live load; its drafted cameras land inside real terrain

<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: §1 live load leaves no scenario shown · §2 drafted cameras inside the hills · §3 what is not known
related-designs:
  - docs/DESIGN_Director_Timeline_Editor.md — owns the drafter (§11q) and the stills (§11r) this note uses
  - docs/UX/DESIGN_Entity_Copy_Paste.md — the ports filmed here were made by its /scenario/paste
-->

From the unreal-ig lane, `2026-12-08`, while taking map stills (`frames: map`, no Unreal) of the Štěchovice ports for the showcase. ⛔ Not fixed
or investigated in HROT code by this lane (user: *"If they are really HROT errors, we will fix it in HROT."*). HROT-live Release at `d220eb8872`,
`--mode editor`, `HROT_HIDDEN_WINDOW=1`.

## 1. After `POST /scenario/load/live` the editor shows no scenario — `/director/draft` refuses

`POST /scenario/load/live {"name":"showcases/stechovice/tank-kill-kinds","waitForReady":true}` → `ok`, `OperatingLive`; play 32 s, pause. Then:

| | answer |
|---|---|
| `GET /status` | `data.scenario: null` — while `data.load.scenario` is `"showcases/stechovice/tank-kill-kinds"` |
| `GET /director/moments` | 3 moments, `"scenario": null` |
| `POST /director/draft {"lane":"combat.shot","eventIndex":0}` | ⛔ `"no scenario is shown (load a scenario, or open a recording that names one)"` — the same inside `POST /review` |

The drafter's scenario is `EditorSubsystem.cs:1897` → `_editorLogic.LoadedScenarioName`, which the session sets in its own load sequence
(`EditorScenarioSession.cs:144`) — the HTTP live load apparently does not pass through it. **Workaround, measured:** `POST /scenario/load/edit`
first, then `/scenario/load/live` → `/status` names the scenario and the draft opens (`take: "draft"`, 5 keys).

## 2. A drafted shot sequence on real terrain: three of five cameras inside the hills

The draft above (port `tank-kill-kinds`, the tanks at (3350, 2910) in the Vltava valley, z ≈ 204) filmed with `POST /director/stills {everyKey, frames: map}`
inside a review: stills 2, 3 and 5 show the sky BELOW the horizon and terrain filling the top — the camera is under the ground (the terrain is
drawn one-sided). The keys: `over Tank toward Enemy Tank` (still 2) · `follow Enemy Tank, distance 600, pitch −6, fov 18` (still 3) ·
`follow, distance 347, yaw 120, pitch −6, fov 18` (still 5, the reverse-angle replay). At pitch −6 a 600 m camera stands ~63 m above the
target — below the valley sides. Stills 1 and 4 (pitch −40 / −35) are above ground. On basic-desert (flat, z 0) no key can go underground,
which may be why no rail sees it. Plausible, not traced: the drafter places cameras without the ground (its `groundAt` is used for a blast's
point only, `DirectorPack.cs:156`).

## 3. What is not known

- §1: whether a live load from the editor's UI (not HTTP) sets the name — not tried;
- §2: whether `over`/`toward` keys go underground for the same reason or another (the shooter stands on a slope there).

Hand-authored demo takes (`follow`/`over` keys at 14–100 m, and fixed `eye`/`target` points once moved with the port) film well on the same
terrain: 8 of 13 ports' `main` takes gave good stills, 3 partial (subjects small or out of frame). Two did not film: `hill-attack`'s
stills are all the 2-D map, and `casualty-care`, as the FIRST item of an editor session, never left sim 0 in 21 min after `/sim/play` answered
`ok` (as the 6th item of the previous session it ran, and its stills were refused only because its anchors never happened) — both unexplored.
