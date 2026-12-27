<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — drone; PLAN_Tutorials R69, CE-13249)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R69) and what "done" means (§1); this file is T79's takes
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — OWNS how a big ship finds deep water, gives way and berths
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — OWNS the cruise ferry and her stern ramp (§8, §10)
  - TUTORIAL_T68_Eject_And_Evade.md — teaches the same Waypoint Editor (*Hold*) for a helicopter
-->
# Tutorial T79 — Ships at sea

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a big ship thinks for herself** — she knows her draught, goes round what she cannot cross, gives way — and **a berth is one waypoint**: *Kind* **Moor**.

## 1. The takes

### A. The open sea — `tut-79-ships-at-sea`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 79.1 | 🖥 | *New scenario… ▸* **sparse-sea-mini** ▸ `tutorials` ▸ `tut-79-ships-at-sea` ▸ Create; zoom out: the island, and north of it a pale ring | A small sea. An island — and a shoal: three metres of water. | ✅ |
| 79.2 | 🖥 | *Friendly… ▸* **Aircraft carrier (CVN-65)** ▸ drag north at (10000, 12200), name `Carrier`; *Orders ▸* **Move to location** ▸ (10000, 16000), *Speed* 15, *Arrival radius* 100 ▸ **Apply** | A carrier: eleven metres deep. Her way north leads straight over the shoal. | ✅ |
| 79.3 | 🖥 | two more, bow to bow: `Ship A` (12500, 12000) ▸ to (16500, 12000); `Ship B` (16500, 12000) ▸ to (12500, 12000), speed 15 | Two more, sailing straight at each other. | ✅ |
| 79.4 | 🖥 | *File ▸ Save*; Play | Nobody told them how. | ✅ |
| 79.5 | 🎬 | watch: high over the shoal · from Ship A's deck, Ship B growing ahead | She goes round. / And they give way. | §3 |

### B. Stern to the quay — `tut-79b-stern-to-the-quay`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 79.6 | 🖥 | *New Scenario… ▸* **harbour-yard** ▸ `tut-79b-stern-to-the-quay` ▸ Create; **Cruise ferry (Cinderella)** ▸ drag toward the quay at (250, 560), name `Cinderella` | A ferry. Her ramp is at the stern. | ✅ |
| 79.7 | 🖥 | *Map Graphics… ▸* **Route** ▸ (250, 700) · (250, 902.5) · (250, 450) ▸ **Enter**, name `Berth Route`; *Edit Route* ▸ the second point ▸ *Kind* **Moor**, *Hold* **Seconds**, 30, *Target Speed* 1.5; the others 6 | Three points: off the quay, at the quay, and out. The middle one is her berth. | ✅ |
| 79.8 | 🖥 | `Cinderella` ▸ *Orders ▸* **Follow route** ▸ `Berth Route`, 6 ▸ **Apply**; *File ▸ Save*; Play | — | ✅ |
| 79.9 | 🎬 | watch: from the quay | She stops, turns on the spot — and comes in backwards. The ramp to the quay. Half a minute, and she is off. | §3 |

### C. Out of the berth — `tut-79c-out-of-the-berth`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 79.10 | 🖥 | *New Scenario… ▸* **sparse-sea-mini** ▸ `tut-79c-out-of-the-berth` ▸ Create; to the harbour in the north: a basin just wider than the ship; a **Carrier** ▸ drag north at (10000, 16500) | The same carrier. Now into a basin just wider than she is. | ✅ |
| 79.11 | 🖥 | `Berth Route`: (10000, 17400) · (10000, 18070) *Moor*, 30 s, speed 1.5 · (10000, 16800); **Follow route**, 6 ▸ **Apply**; *File ▸ Save*; Play | The same three points. | ✅ |
| 79.12 | 🎬 | watch: above the basin | She cannot turn in there. So she backs out, dead straight — and turns outside. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🟠 **CE-15025** | a ship was a five-metre magenta box on the map, whatever her size: her length, her deck and the room in the basin could not be seen | ✅ fixed: she is drawn at her hull's size, and so is the shape under the mouse while placing her |
| P3 | the Cinderella's picture in the *Add* window shows a piece of her side only · the labels in the *Waypoint Editor* are cut | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-79-ships-at-sea tut-79b-stern-to-the-quay tut-79c-out-of-the-berth` — all green.

| key | what it checks |
|---|---|
| `tut-79-ships-at-sea` | the carrier reaches her point, never over the shoal, never stopping; the two ships arrive, their hulls never touching; nobody grounds |
| `tut-79b-stern-to-the-quay` | moored within half a metre, turned right about, her stern never into the quay, her heading held; then out again |
| `tut-79c-out-of-the-berth` | moored; backing out her heading holds; never into the quay, never aground; on to her last point |
