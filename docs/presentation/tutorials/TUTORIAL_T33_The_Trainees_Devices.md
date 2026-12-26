<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R23, CE-13201)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 4, R23) and its outline; this file is T33's takes
  - ../../DESIGN_Simulated_Devices.md — OWNS the devices: the designator (§3.13d D-113..D-118), the RWS console's look-lay (§3.13f D-151), the rangefinder (§5a)
-->
# Tutorial T33 — The trainee's devices

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: how an author sets up what a TRAINEE operates. A device is something a unit carries in its **kit** (*Unit ▸ Kit ▸ Equip…*), and a
station can come with its vehicle. Three stations: a laser designator guiding a bomb, a remote weapon station laid on a target, a rangefinder on range targets.

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `dv-ltd-procedure` · `dv-ltd-guided-bomb` · `dv-rws-look-lay` · `dv-range-targets` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 33.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **berlin** ▸ OK ▸ `tutorials` ▸ `tut-33-the-trainees-devices` ▸ Create | A city edge, open ground east. | ✅ (⚠ the handoff's key name has an apostrophe — kept out of the folder name) |
| 33.2 | 🖥 | right-click (130, 170) ▸ *Add Entity ▸ Friendly… ▸ **Rifleman*** ▸ *Place on map* ▸ drag at (150, 150) ▸ Esc; name `Observer` | The trainee's man. | ✅ |
| 33.3 | 🖥 | *Unit ▸ Kit ▸ + Equip…* ▸ search *designator* ▸ **Laser designator** ▸ Equip; its tree row ▸ name `Designator` | A laser designator in his kit. | ✅ (kit station 1 — the type's PRF code 1688) |
| 33.4 | 🖥 | *Brain ▸ Assign ▸ Standing procedure ▸* **InertSop** ▸ Apply | He waits for the trainee's hands. | ✅ |
| 33.5 | 🖥 | wheel out until x 600 shows; *Add Entity ▸ Hostile… ▸* search *truck* ▸ **BoxTruck** ▸ click (600, 150) and (600, 0) ▸ Esc; names `Designated Truck`, `Basket Truck` | Two trucks: one he marks, one at the briefed point. | ✅ |
| 33.6 | 🖥 | wheel out until x −2000 shows; *Add Entity ▸ Friendly… ▸* search *A-10* ▸ **A-10C (GBU-12)** ▸ drag east at (−2000, 0) ▸ Esc; name `A-10` (on its **Unit** tab — an aircraft opens on *Home runway*) | An A-10 with laser-guided bombs, 300 m up. | ✅ (placed at 300 m by itself) |
| 33.7 | 🖥 | A-10 ▸ *Brain ▸ Assign ▸ What he does ▸ Choose…* ▸ search *strike* ▸ **Strike** ▸ Add ▸ *Location ▸ Pick Map* (600, 0) ▸ tick **Danger close** ▸ Apply | Its strike order: the briefed point. | ✅ (⚠ the row first showed a task picked for another unit — **CE-6645**, fixed) |
| 33.8 | 🖥 | *Add Entity ▸ Friendly… ▸* search *RWS* ▸ **HMMWV (RWS)** ▸ drag east at (−450, −300) ▸ Esc; name `RWS vehicle` | A remote weapon station — the console comes with the vehicle. | ✅ (crew, the 7.62 mm MG and the RWS console arrive with it) |
| 33.9 | 🖥 | *Add Entity ▸ Hostile… ▸ BoxTruck* ▸ click (−393.6, −279.5) ▸ name `Truck` | A target 60 m out, 20° left: the trainee lays the gun by looking. | ✅ |
| 33.10 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* ▸ click (−450, 400) (−250, 400) (0, 400) (450, 400) ▸ Esc; names `Spotter`, `Marker 200`, `Marker 450`, `Marker 900`; each ▸ *Brain ▸ Assign ▸* **InertSop** ▸ Apply | Range targets: men at 200, 450 and 900 m. | ✅ |
| 33.11 | 🖥 | Spotter ▸ *Unit ▸ Kit ▸ + Equip…* ▸ search *rangefinder* ▸ **Laser rangefinder** ▸ Equip | A laser rangefinder in his kit. | ✅ |
| 33.12 | 🖥 | Save | — | ✅ |
| 33.13 | 🎬 | the trainee (the answer key's hands): possess the Observer ▸ view the designator ▸ aim at Designated Truck ▸ POWER ▸ LASE | He marks the truck; the bomb follows the spot. | ✅ (key) |

## 2. What the walk found

| id | what | state |
|---|---|---|
| **CE-6645** | a task picked in *Brain ▸ What he does ▸ Choose…* landed on whichever unit was shown next (the A-10's row held *Mine strike*, picked for a truck) | ✅ FIXED — rail `TheTaskPickerTests.CE6645_…`, red-proved |
| CE-6642 (from T32) | a map click to pick a unit now completes the pick — verified live here (*Board…* ▸ click the man ▸ the Board answer) | ✅ verified |
| P3 | the Board refusal for a MAN reads *"a vehicle cannot board itself"* · *Equip…* search *designator* also offers "Native American warrior" · the aircraft's Details open on *Home runway*, so *Unit*/*Brain* sit one tab right of a man's | P3s, in CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-33-the-trainees-devices` — the scene above; `checks.json` takes the model `dv-ltd-guided-bomb`'s trainee steps and rows
unchanged (runFor 22 s). ✅ **5 of 5 pass:** lases on PRF 1688 (4 s) · the GBU-12 bursts at y 142–158 (17.75 s) · Designated Truck destroyed · Basket
Truck at the unguided aim point untouched (22 s).
⚠ The trucks are the picker's BoxTruck (TKB 1053, 300 HP; the model's TKB 111 has 350). ⭐ The RWS and range stations are placed and equipped here; what a
trainee does with them is proven by their models (`dv-rws-look-lay`, `dv-range-targets`) — one key possesses one station.
