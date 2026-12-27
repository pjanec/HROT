<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R57, CE-13237)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R57) and what "done" means (§1); this file is T67's takes
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — OWNS support by fire and the firing pass (SR-10)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS boats and their paths
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS standing and fighting on a deck or in a well
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab
-->
# Tutorial T67 — The gunboat fight

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **a boat fights as a boat** — it never stops, it turns its side so that both guns bear, it breaks off when badly hurt — and **the soldiers aboard
fight on their own**, from an open deck or a landing craft's well.

Three stages: **A** the duel (`sparse-sea-tiny`, open sea), **B** the run into a cove (`coast`: the only terrain with a cove), **C** riflemen on a moving deck (open sea).

## 1. The takes

### A. The duel — `tut-67-gunboat-fight`

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 67.1 | 🖥 | *New scenario… ▸* **sparse-sea-tiny** ▸ `tutorials` ▸ `tut-67-gunboat-fight` ▸ Create | Open sea. | ✅ |
| 67.2 | 🖥 | *Friendly… ▸* **Swift boat (PCF)** ▸ drag east at (400, 500); *Hostile… ▸* the same ▸ drag west at (1300, 620); names `Blue Swift`, `Red Swift`; the four guns `Blue Bow Gun`, `Blue Aft Gun`, `Red Bow Gun`, `Red Aft Gun` | Two gunboats, nine hundred metres apart. Each comes with its crew and two heavy machine guns. | ✅ |
| 67.3 | 🖥 | `Blue Swift` ▸ *Orders ▸ + Add task ▸* search *boat* ▸ **Boat duel** ▸ *Target ▸* `Red Swift` ▸ **Apply**; the same for `Red Swift` against Blue | One order each: fight that boat. | ✅ |
| 67.4 | 🖥 | `Red Swift` ▸ *Unit ▸ Strength* **340** | The Red boat is already damaged. | ✅ |
| 67.5 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 67.6 | 🎬 | watch: above the two boats | They close — and turn side-on. Now both guns bear. They never stop: a stopped boat is a dead one. | §3 |

### B. The run into the cove — `tut-67b-gun-run`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 67.7 | 🖥 | *File ▸ New ▸ New Scenario… ▸* **coast** ▸ `tutorials` ▸ `tut-67b-gun-run` ▸ Create | A rocky shore, with a cove behind a spit. | ✅ |
| 67.8 | 🖥 | *Hostile… ▸* **Rifleman** ▸ at the back of the cove (1700, 813); *Friendly… ▸* **Swift boat (PCF)** ▸ drag north at (1800, 450); names `Cove Gunner`, `Blue Swift` | A man at the back of the cove. From the sea nobody can see him. | ✅ |
| 67.9 | 🖥 | `Blue Swift` ▸ *Orders ▸* **Boat support by fire** ▸ *Target ▸ Pick Map* ▸ the gunner, *Seconds* **200**; *+ Add task ▸* **Move to location** ▸ out at sea (1800, 450), *Speed* 12 ▸ **Apply** | Two orders: fire on that spot, for two hundred seconds. How, is the boat's business. Then get out. | ✅ **CE-15011** |
| 67.10 | 🖥 | to the beach in the west: **Landing craft (LCM)** ▸ drag north at (300, 680); zoom in; **Rifleman** ▸ six clicks in its open well; *Hostile… ▸* **Rifleman** ▸ four along the shore (y 880); names `Landing Craft`, `Trooper 1…6`, `Shore Rifleman 1…4` | A landing craft off the beach, six men standing in its well. Four riflemen ashore. Nobody gets an order. | ✅ |
| 67.11 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 67.12 | 🎬 | watch: behind the gunboat into the cove · in the well, over the men's shoulders | In at full speed, firing, out — and in again. Then back to sea. The men in the well see the shore over the side, and fire. | §3 |

### C. Rifles on a moving deck — `tut-67c-deck-rifles`

| # | type | on screen — the gesture | subtitles | walked |
|---|---|---|---|---|
| 67.13 | 🖥 | *New Scenario… ▸* **sparse-sea-tiny** ▸ `tut-67c-deck-rifles` ▸ Create; *Friendly… ▸* **Swift boat (PCF)** ▸ drag east at (500, 450), `Blue Swift`; *Hostile… ▸* **Assault RHIB** ▸ drag east at (560, 710), `Red Boat` | A gunboat — and an enemy boat, two hundred and sixty metres off. | ✅ |
| 67.14 | 🖥 | zoom in to the Blue boat; *Friendly… ▸* **Rifleman** ▸ four clicks ON its deck (three aft, one forward); names `Rider 1…4` | Four riflemen on deck. A click on the deck puts a man on the deck. | ✅ |
| 67.15 | 🖥 | both boats ▸ *Orders ▸* **Move to location** ▸ due east (x 1400), *Speed* 8, *Arrival radius* 15 ▸ **Apply**; *File ▸ Save*; Play | Both boats just drive east, side by side. The riflemen have no order at all. | ✅ |
| 67.16 | 🎬 | watch: on the deck, behind Rider 1 | Fired at, they drop — and fire back, from a deck that runs at eight metres a second. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🟠 **CE-15011** | *Boat support by fire* took its target as three typed numbers | ✅ fixed with T65: *Pick Map* |
| 🔴 **CE-15019** | the picked target lay at height 0, three metres under the cove's ground: the boat could see it from nowhere and never fired | ✅ fixed: a picked place is on the ground |
| ⚠ model | the gunboat runs aground on its third pass, in the model `sr-gun-run` too | → behaviors ([note](../../blueprints/batches/NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md)) |
| ⚠ | riflemen on the DUEL boat never fire (400–500 m, out of their range) and stand up again under fire | → behaviors (same note); the riders have a stage of their own, C |
| P3 | the duel's *Near m* / *Far m* and the support order's *Wave* / *Shift* fields say nothing of what 0 means (the boat's own choice) | noted |

## 3. The answer keys

`scripts/scenario-regression.sh tut-67-gunboat-fight tut-67b-gun-run tut-67c-deck-rifles` — all green.

| key | what it checks |
|---|---|
| `tut-67-gunboat-fight` | both bow guns in the fight within a minute; neither boat stops, nor closes to 150 m; each keeps the enemy where both guns bear for half the time; badly hurt, it turns away. ⛔ Not who wins |
| `tut-67b-gun-run` | into the cove, firing, a second run, never aground, never lying still in there, back out to sea; the men in the well and on the shore fire at each other, nobody falls into the sea |
| `tut-67c-deck-rifles` | each of the four fires from the moving deck, never into his own boat; under fire nobody stays upright; nobody in the water |
