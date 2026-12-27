<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — drone; PLAN_Tutorials R72, CE-13252)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R72) and what "done" means (§1); this file is T82's takes
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — OWNS runways, the runway claim (who goes first), taxiing, parking
  - TUTORIAL_T15_The_Sortie.md — teaches ONE jet's sortie from a drawn runway; this one several aircraft on the same field
-->
# Tutorial T82 — The busy airfield

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a runway belongs to one aircraft at a time, and the pilots settle it themselves.** You give each its order; who waits, who goes, who stops for a jeep
and who parks where follows from that.

## 1. The takes

### A. One runway, two jets — `tut-82-busy-airfield`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 82.1 | 🖥 | *New scenario… ▸* **airfield** ▸ `tutorials` ▸ `tut-82-busy-airfield` ▸ Create | A bare field. | ✅ |
| 82.2 | 🖥 | toolbar *Toolbars ▾ ▸ Terrain*; *Earthworks ▾ ▸* **Runway**; click (2400, 1100), click (4400, 1100) ▸ **Enter** ▸ Esc | One runway, two kilometres. | ✅ |
| 82.3 | 🖥 | *Friendly… ▸* **A-10C Thunderbolt II** ▸ hold **Shift** and click the west pad; `Departer` | One jet, parked. | ✅ (it stands on its wheels since CE-15029) |
| 82.4 | 🖥 | a second one, dragged west of the field, (−5000, 1100) → east; `Lander`, *Height* **400** | Another, on its way in. | ✅ |
| 82.5 | 🖥 | *Neutral… ▸ Route*: (−2600, 1100), then the pad (2487, 1032) ▸ Enter; `Landing Route` ▸ *Edit Route*: first point *speed* 150, *height* 400; last point *speed* 80, **Ground** | Its way home. The last point is on the ground. | ✅ |
| 82.6 | 🖥 | `Lander` ▸ *Orders ▸* **Follow route** `Landing Route`, 150 ▸ **Apply** | | ✅ |
| 82.7 | 🖥 | `Departer` ▸ **Idle**, *after* 0.5 min; **Move** (8400, 1100), 150 ▸ **Apply**; *File ▸ Save*; Play | And this one is to leave, half a minute from now. | ✅ |
| 82.8 | 🎬 | watch: the pad · the touchdown · the take-off | He is told to go. He looks, and he waits. / Down. Off the runway. / Now it is his. | §3 |

### B. Shot down on the approach — `tut-82b-shot-down`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 82.9 | 🖥 | *File ▸ Save As…* `tut-82b-shot-down`; `Departer`'s wait 0.1 min; `Lander` *Strength* **200** | The same field. | ✅ |
| 82.10 | 🖥 | *Hostile… ▸* **Technical (ZU-23-2)** (900, 900), `Gun Truck`; two **Rifleman (Stinger)** (800, 1350) and (1200, 850), `Stinger Gunner 1`, `2`; Save; Play | But there is somebody under the approach. | ✅ |
| 82.11 | 🎬 | watch: the pad · the approach · the pad | He holds: someone is coming in. / Hit. / Nobody will land any more. The runway is free, and he goes. | §3 |

### C. Traffic on the ground — `tut-82c-ground-traffic`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 82.12 | 🖥 | *New scenario…* `tut-82c-ground-traffic`, the same runway; two A-10s on the west pad, **Shift**+click its two ends: `Parked Jet`, `Taxiing Jet`; the second ▸ **Move** (8400, 1100), 150 | One stays. One leaves. | ✅ |
| 82.13 | 🖥 | **HMMWV (M2, crewed)** below the pad, (2470, 995), `Jeep` ▸ **Idle** 0.2 min, **Move to location** (2470, 1200), *Arrival radius* 3 | And a jeep that wants to get across. | ✅ |
| 82.14 | 🖥 | two **UH-60A Black Hawk (doors off)** from the west, (100, 1000) and (100, 900), `Dustoff 1`, `Dustoff 2`, *Height* 100; each ▸ *Home runway ▸* **Runway · 09/27**; *Orders ▸* **Return to base** ▸ **Apply**; Save; Play | Two helicopters. This is their home. That is all they are told. | ✅ |
| 82.15 | 🎬 | watch: the taxi lane · the take-off · the pad | He sees the jeep and stops. / And off. / One spot is taken. Each finds its own. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| CE-15029 | an aircraft put on a runway's pad (or on a deck) was born 1.8 m too low, its wheels in the concrete | ✅ whatever is placed on the ground there stands on its gear |
| CE-15030 | deleting a gun truck left its gunner and its cannon hanging in the air | ✅ the weapon goes with it; *Delete* asks about the men aboard, as it does for a squad's men |
| CE-15031 | the taxiing jet saw a jeep crossing only 2 s ahead: it stopped with its nose on the jeep's track | ✅ it looks as far ahead in time as it needs to stop |
| NOTE → aero | the plain **UH-60A Black Hawk** is a static body: it never flies, and *Add Entity* does not say so (only *doors off* flies) | [NOTE](../../blueprints/batches/NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md) row 9 |
| P3 | the *Waypoint Editor* opens over the ORBAT and takes the clicks meant for it | noted (as in batch 1) |

## 3. The answer keys

`scripts/scenario-regression.sh tut-82-busy-airfield tut-82b-shot-down tut-82c-ground-traffic`

| key | what it checks |
|---|---|
| `tut-82-busy-airfield` | never two aircraft on the strip at once; one lands, the other takes off; neither is lost |
| `tut-82b-shot-down` | the parked jet does not go while the other holds the runway; that one is shot down before it touches the ground; then the first takes off |
| `tut-82c-ground-traffic` | the jet never comes within 9 m of the crossing jeep and still takes off at flying speed; each helicopter lands on a free spot of its own, never on the strip; nobody is hurt |
