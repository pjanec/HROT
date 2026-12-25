<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R12, CE-13190)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 3, R12) and its outline; this file is T22's takes
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (the task picker, Civilian hsm's form)
-->
# Tutorial T22 — The crowd

Walked through the editor UI only (`POST /ui/input` with clicks, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔ no
scenario file is edited (the header's description excepted) and no authoring route is used. ⭐ What it teaches: a crowd — a protest at a police line,
one man who provokes it, the police's non-lethal answer, and bystanders who cower — placed and given their mood in the editor.

⚠ **Models at the start** (PLAN §1, one run, `JOBS=2`): `ua-civ-protest` ✅ · `ua-civ-police-line` ✅ · `ua-civ-escalation` ✅ · `ua-civ-cower` ✅.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 22.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ folder `tutorials` ▸ name `tut-22-the-crowd` ▸ Create | A street in a small town. | ✅ |
| 22.2 | 🖥 | right-click ▸ *Add Entity ▸ Friendly…* ▸ search **Security** ▸ **SecurityShield** ▸ *Place on map* (96, 197); the same for **SecurityBaton** (96, 200) and **SecurityLauncher** (96, 203); rename *Police shield / baton / launcher* | Three policemen form a line: a shield, a baton, a launcher. | ✅ (⚠ *Police* finds no policeman — P3) |
| 22.3 | 🖥 | *Police shield ▸ Brain ▸ Assign ▸ Rules of engagement ▸ Force* — reads **Non-lethal** | Police start non-lethal: stun grenades, gas, baton rounds. | ✅ (the default; CE-6633 is what lets an author change it) |
| 22.4 | 🖥 | *Add Entity ▸ Neutral…* ▸ **CivilianAdultMale** ▸ (108, 200), rename *Instigator*; four more at (110, 197) (110, 203) (112, 199) (112, 201) ▸ *Protester 1–4* | A small crowd, twelve metres from the line. | ✅ |
| 22.5 | 🖥 | *Instigator ▸ Orders ▸ + Add task ▸ Crowd and surrender ▸ **Civilian hsm*** ▸ *Protest* ✓, *Protest at* **108, 200**, *Instigator* ✓ ▸ Apply; each protester the same at his own spot, *Instigator* off | They protest — and one of them stirs the others up. | ✅ (⚠ searching *protest* finds nothing: the task is named *Civilian hsm* — P3) |
| 22.6 | 🖥 | *Add Entity ▸ Map Graphics ▸ **Stone Source*** ▸ four clicks round (109, 200) ▸ Enter | Loose stones underfoot. | ✅ (an AREA; searching *Stone* in a side's picker lists 60 unrelated things — P3) |
| 22.7 | 🖥 | *Add Entity ▸ Neutral… ▸ CivilianAdultFemale* at (125, 215) (128, 188) (122, 225) ▸ *Bystander 1–3*, no orders | Passers-by. | ✅ |
| 22.8 | 🖥 | *File ▸ Save*; Play | The instigator throws; the police answer with non-lethal rounds; the bystanders cower; the crowd riots and breaks up. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| P3 | *Police* in the entity picker finds an explosive charge, an AAV and two helicopters — the police are *SecurityShield / Baton / Launcher* under *Law Enforcement* (the picker's keywords: category, DIS, group, chip, role line; no everyday word) | on CE-6592 |
| P3 | the crowd behaviour is the task *Civilian hsm* (an engine name); *protest* (one of its parameters) finds nothing in the task picker | on CE-6592 |
| P3 | after *Place on map*, the next right-click opens no Add menu until Escape (the placing tool stays armed) | on CE-6592 |
| P3 | the picker's category list (*Props*) highlights but does not narrow the grid; *Stone* fuzzy-matches 60 things | on CE-6592 |
| P3 | a new scenario's Reports panel still lists the previous scenario's preview reports (negative ages) | on CE-6592 |
| P3 | with nothing selected, typing a unit's name lands in the Scenario panel's *Start* field (refused, the date kept) | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-22-the-crowd`

Rows from `ua-civ-police-line`, named explicitly (`*Protester`, `Instigator` — ⚠ the model's `*st` would also match *Bystander*): the riot starts · the
police use force · nobody dies (police, protesters, the Instigator) · a bystander cowers · the riot breaks up; plus one REALISM row: the Instigator riots
before the police use force (no force on a peaceful crowd).

**Result:** 7/7 on the first run (riot 40.75 s, police force 2.58 s, a bystander cowers 3.75 s, broken up at 90 s); then **8/8** with the realism row: the Instigator riots at 0.25 s, the police's first round is at 2.58 s.
