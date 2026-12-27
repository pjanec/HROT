<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — drone; PLAN_Tutorials R71, CE-13251)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R71) and what "done" means (§1); this file is T81's takes
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — OWNS when a man swims, and how he climbs out over a quay or aboard a craft
  - TUTORIAL_T26_Water_Crossing.md — teaches VEHICLES in the water; this one men
-->
# Tutorial T81 — Swimmers

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a soldier goes into the water only when he is told to.** One tick on his order, *Ford*, and he wades and swims; without it he looks for a bridge, or
stays dry. A man who is in the water already needs no tick: he swims, and climbs out where he is sent.

## 1. The takes

### A. River, quay and landing craft — `tut-81-swimmers`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 81.1 | 🖥 | *New scenario… ▸* **coast** ▸ `tutorials` ▸ `tut-81-swimmers` ▸ Create; to the river mouth | A river mouth. An island in it. | ✅ |
| 81.2 | 🖥 | *Neutral… ▸* **Bridge** ▸ three clicks across the river, (440, 730) · (485, 730) · (530, 730) ▸ **Enter** | One bridge. | ✅ |
| 81.3 | 🖥 | two **Rifleman** on the west bank, `Walker` (440, 715), `Swimmer` (440, 770); `Walker` ▸ *Orders ▸* **Move to location** (540, 715) ▸ **Apply** | The first is sent to the other side. No more than that. | ✅ |
| 81.4 | 🖥 | `Swimmer` ▸ **Move to location** (530, 800), tick **Ford** ▸ **Apply** | The second too — with one tick: ford. | ✅ |
| 81.5 | 🖥 | east, to the harbour; a **Rifleman** in the water, `Quay Swimmer` (1525, 800) ▸ **Move to location** (1525, 840), on the quay ▸ **Apply** | A man in the harbour. He is to get onto the quay. | ✅ |
| 81.6 | 🖥 | off the western beach: **Landing craft (LCM)** ▸ drag at the beach, (300, 642), `Landing Craft`; three **Rifleman** in the water at her bow, `Boarder 1…3` ▸ **Embark** ▸ *Vehicle* `Landing Craft`, speed 2 ▸ **Apply** | A landing craft, afloat. Three men in the water: get aboard. | ✅ |
| 81.7 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 81.8 | 🎬 | watch: over the bridge · beside the swimmer · at the quay's edge · at the ramp | He takes the bridge. / He swims. / Hands on the edge, and up. / And up the ramp, one after the other. | §3 |

### B. The ford — `tut-81b-the-ford`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 81.9 | 🖥 | *New Scenario… ▸* **sparse-land-mini** ▸ `tut-81b-the-ford` ▸ Create; to the river at (2800, 6000), where a road runs through it | Here the road runs through the river. A ford. | ✅ |
| 81.10 | 🖥 | **HMMWV (M2, crewed)** (2700, 6000), `HMMWV`; two **Rifleman**, `Ford Man` (2760, 6008), `Dry Man` (2760, 5996); all three ▸ **Move to location** ▸ the far side; only `Ford Man` with **Ford** ticked ▸ **Apply**; *File ▸ Save*; Play | The same order for all three. Only one of the men has the tick. | ✅ |
| 81.11 | 🎬 | watch: from the far bank | The jeep comes through. So does he. The other one stays on his bank. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| P3 | a man placed in deep water lies on the sea bed until the scenario runs: then he comes up and swims · *Ford*'s tooltip speaks of a *mesh* and a *shore band* | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-81-swimmers tut-81b-the-ford` — both green.

| key | what it checks |
|---|---|
| `tut-81-swimmers` | the walker crosses on the bridge and never swims; the swimmer swims and arrives; the third climbs over the quay's edge, never through its body; all three get aboard the craft over her ramp, through no wall, nobody walking under water |
| `tut-81b-the-ford` | the vehicle and the man ordered to ford cross at the road; the other man never steps into the river |
