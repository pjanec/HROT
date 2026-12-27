<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — drone; PLAN_Tutorials R45, CE-13225)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (R45) and what "done" means (§1); this file is T55's takes
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS the show this tutorial builds: the scene (§5), the hatch release (§3a), who waits for whom (§3b), what is NOT judged (§1)
  - ../../designs/naval/DESIGN_Gangway.md — OWNS the ramp the deck gunner runs up
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab: tasks, *then*, *give up after*
  - ../../UX/DESIGN_Condition_Editor.md — OWNS the rule's *When* (the fact "has finished task N", CE-15007)
-->
# Tutorial T55 — The harbour attack

Walked through the editor UI only (`POST /ui/input`: clicks, drags, typed text, keys), editor on `drone`. ⛔ No scenario file is edited (the header's
description excepted) and no authoring route is used.
⭐ What it teaches: **several units, one show, no commander.** Each boat has its own plan; a task of one plan waits until a task of ANOTHER unit's plan has
ended, and *give up after* keeps the show from hanging when that unit is lost. ⛔ What the drones, the missiles and the burst do to the ship is the
engine's business: the tutorial ends each attack at the order (user, demo design §1).

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `usv-harbour-attack` · `usv-hatch-release` · `usv-orders` · `usv-plans-wait` · `gw-gunner-runs-aboard` ·
`gw-gangway-boards` — 6 of 6 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 55.1 | 🖥 | *Start ▸ New scenario… ▸* **coast** ▸ OK ▸ `tutorials` ▸ `tut-55-harbour-attack` ▸ Create; wheel and middle-drag to the quay (1525, 820) | A small harbour: a quay, a breakwater, the open sea to the south. | ✅ |
| 55.2 | 🖥 | right-click ▸ *Add Entity ▸ Hostile… ▸* search *support ship* ▸ **Landing / support ship (Damen LSV)** ▸ *Place on map* ▸ drag EAST from (1525, 812) ▸ Esc; name `Support Ship` | A support ship at the quay, three metres off. Her gangway goes down by itself. | ✅ (her bridge crew of two comes with her) |
| 55.3 | 🖥 | *Hostile… ▸* **ZU-23-2** ▸ drag south at (1470, 828); **M2 HMG** ▸ drag south at (1580, 828); names `West Gun`, `East Gun` | Two guns on the quay. Nobody mans them. | ✅ |
| 55.4 | 🖥 | *Hostile… ▸* **M2 HMG** ▸ click ON the ship's deck (1541, 813), drag south; name `Deck Gun` | A third on her foredeck. | ✅ after **CE-15006** (it was born 4.6 m over the deck) |
| 55.5 | 🖥 | *Hostile… ▸* **Renault TRM radar truck** (1500, 850); **Rifleman** ▸ seven clicks: four sentries along the apron (y 840), three gunners at its back; names `Sentry 1…4`, `West Gunner`, `East Gunner`, `Deck Gunner` | Sentries on the quay — and three gunners, far from their guns. | ✅ |
| 55.6 | 🖥 | wheel out, south to the sea; *Friendly… ▸* search *Magura* ▸ **Magura V5 drone carrier** ▸ drag north at (1480, 150); **Magura V7 USV** at (1600, 100); **Magura V5 USV** at (1540, 60); names `Drone Boat`, `Missile Boat`, `Ram Boat` | Three boats with nobody aboard: one carries drones, one missiles, one a charge. | ✅ (the ram boat's charge comes with it) |
| 55.7 | 🖥 | Drone Boat ▸ *Orders ▸ + Add task ▸* **Move** ▸ type 1480, 370, arrival 15 | First the drone boat. It sails to 450 metres out. | ✅ |
| 55.8 | 🖥 | *+ Add task ▸* search *drone* ▸ **Defend** — *"a drone launcher launches … a swarm defending an area"* ▸ *Position* 1470, 830, *Search radius* **25**, *give up after* **0.7** min; again for 1580, 830 | Two launches, two drones each. Each pair gets its own target zone: the west end of the quay, the east end. | ✅ (the order is named *Defend*; the search finds it by *drone* or *launch*) |
| 55.9 | 🖥 | *+ Add task ▸ Move* 1200, 150 ▸ **Apply** | Its drones gone, it turns away. | ✅ |
| 55.10 | 🖥 | Missile Boat ▸ *Orders ▸* **Idle** ▸ *then ▸* **when a unit finishes a task** ▸ `Drone Boat`, task **3**, *give up after* 1.5 min | The missile boat waits — for the drone boat's third task. If that boat is lost, it goes after ninety seconds. | ✅ (the amber mark goes once *give up after* is ticked) |
| 55.11 | 🖥 | *Move* 1580, 415 ▸ **Fire at target** ▸ target `Support Ship`, *Max rounds* 2, *Cooldown* 2, *give up after* 0.7 ▸ *Idle* until `Ram Boat` finishes task 2 (give up 1.2) ▸ *Wait* 0.1 min ▸ *Move* 1640, 120, speed 4 ▸ **Apply** | It closes to 400 metres, fires its two missiles at the ship — and leaves only after the third boat has struck. | ✅ |
| 55.12 | 🖥 | Ram Boat ▸ *Idle* until `Missile Boat` finishes task 3 (give up 2.5) ▸ *Move* 1535, 801.5, speed **20**, arrival **4** (give up 1.5) ▸ **Detonate charge** ▸ **Apply** | The third goes last: full speed to the ship's side, and there its charge is set off. | ✅ |
| 55.13 | 🖥 | each gunner ▸ *Orders ▸ Idle* until `Missile Boat` finishes task 3 (give up 2) ▸ **Set up weapon** ▸ his gun, speed **6** ▸ Apply; *Brain ▸ Assign ▸ Reactions ▸* **Stay on task** | The gunners wait for the missiles too. Then they run — one of them up the gangway. | ✅ |
| 55.13b | 🖥 | each sentry ▸ *Brain ▸ Assign ▸ Rules of engagement ▸ Fire ▸* **Return fire** | The sentries fire only if fired upon: nobody has raised the alarm yet. | ✅ added after the key ran on the merged code (§3) |
| 55.14 | 🖥 | *View ▸ Windows ▸ Scenario ▸ Rules* ▸ **+ Add** ▸ *More… ▸ Trigger* ▸ *When ▸ Add condition ▸* **has finished task** ▸ who `Missile Boat`, task **3** ▸ *Do ▸ + Add step ▸* **SetAmbience** ▸ *Kind* `alarm.airraid`, place 1525, 850, radius 900, 90 s ▸ *Settings ▸ Title* **The alarm** ▸ Apply | One rule: when the missiles are away, the air-raid alarm sounds over the quay. | ✅ after **CE-15007**, **CE-15008**, **CE-15009** (it could not be authored) |
| 55.15 | 🖥 | *File ▸ Save*; Play | — | ✅ |
| 55.16 | 🎬 | watch: behind the drone boat · on the quay · beside the ram boat's way in | The hatch opens; the drones leave two by two, each pair for its zone. Two missiles. The alarm. The gunners run — one up the gangway. The last boat comes in. | §3 |

## 2. What the walk found

| id | what happened | resolution |
|---|---|---|
| 🔴 **CE-15008** | an ambience step with a place refused itself — *unknown property 'Positioned'* — so *Apply* stayed off: the alarm could not be authored at all | ✅ fixed: the step form writes the step's own fields only; a rail sweeps every action |
| 🟠 **CE-15006** | a gun clicked onto the support ship's open deck was born 4.6 m above it, on a roof nobody sees | ✅ fixed: the deck's template says it has no roof |
| 🟠 **CE-15007** | a rule could wait for a unit's WHOLE plan, never for one task of it | ✅ fixed: the fact *has finished task N* |
| 🟡 **CE-15009** | the ambience kind was a text box: the author had to know `alarm.airraid` | ✅ fixed: a pick over the known kinds |
| 🟡 **CE-15010** | every waiting row read *"Idle, then A task finished"* — not whose, not which | ✅ fixed: *"Idle, then Drone Boat has finished task 3"* |
| P3 | the *Fire at target* form labels its target *Target network id* · the carrier's *Defend* form shows a soldier's fields (sector, fall back, shoot and move) · its description says the *whole* stock is launched, a carrier with a hatch launches two · *Add a step* finds an action by its code name only (*alarm*, *sound* find nothing) · `GET /view`'s `rect2D` is shifted in y by twice the toolbar (a walker's tool only) | noted |

⚠ Checked and NOT a gap: the show's gunners end their plans with an extra "fight the gun" task the picker does not offer a man. It is not needed — a gunner who has
set his gun up fires it on his own (§3, F10).

## 3. The answer key — `scenarios/tutorials/tut-55-harbour-attack`

The stage as the walk saved it (`Description` = What · Judge). `checks.json` = the rows of the show `usv-harbour-attack` (F1–F10, R1–R3), `runFor` 200.
⛔ As there, no row on any hit, any target or the ship's fate.

**✅ PASS 18 / 18 in the editor and 18 / 18 on the cluster** (`2026-12-26`, coordinator merged). Editor times: the drones out by 27.25 s · both missiles 52.5 s · the alarm 53 s · the ram boat set off 98 s · a gunner at his gun 95.25 s · a gun opens fire 106.2 s.
⚠ History: 18 / 18, then 17 / 18 on the merged code (F6: the boat lost with its own drones, shot down over the hatch) — before take 55.13b.

| where the walked stage differs from the show | why |
|---|---|
| the sentries are the picker's **Riflemen** (type 200; the show's plain soldier is not offered) and only **return fire** | they see farther: free to fire, two of them shot at the drones over the hatch from 17 s, 450 m out, and 35 s before the alarm. 📐 Two drones burst there and once took the boat with them; with the sentries holding fire (a probe) nothing bursts and the boat is unharmed. ⇒ the stage was wrong, not the release: take 55.13b |
| F1a / F1b ask that each drone comes out | not that a pair is alive together: what is hit is not judged (R-3130) |
| the ram boat has its type's 200 of strength; the show gives it 800 | the *Strength* box stops at the type's most. She reaches the ship in the editor and in one cluster run. ⚠ The show measured her shot down in her last 50 m in one cluster run and not in another |
| the guns are placed ready to fire, not stowed | what the editor places; the gunner mans it and fires |
