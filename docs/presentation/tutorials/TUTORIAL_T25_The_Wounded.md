<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R15, CE-13193)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 3, R15) and its outline; this file is T25's takes
  - ../../UX/DESIGN_Details_Forms.md — OWNS the Unit tab's Role row (CE-4951) used to make the Medic
-->
# Tutorial T25 — The wounded

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used; the wound itself is the answer key's inject, as in the model.
⭐ What it teaches: casualty care — a man is hit in the open; the squad covers him with fire; its medic runs out, drags him to cover; the squad carries on.

⚠ **Models at the start** (PLAN §1, one run, `JOBS=2`): `ua-casualty-care-leader` ✅ · `ua-casualty-care` ❌ one REALISM row (*the squad then leaves
CasualtyCare* — it stays in the drill) · `ua-casualty-care-heavy` ❌ one row (*the casualty is alive* — he dies). Both → [NOTE to behaviors](../../blueprints/batches/NOTE_Ui_To_Behaviors_Casualty_Care_Drill_Never_Ends.md); the walk went on (the rule: never a wait).

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 25.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ `tutorials` ▸ `tut-25-the-wounded` | A town edge. | ✅ |
| 25.2 | 🖥 | *Add Entity ▸ Friendly… ▸ **Infantry Squad*** ▸ (180, 200) — it comes with its nine men ▸ rename *Squad*, its leader *Leader* | A squad holds the street. | ✅ |
| 25.3 | 🖥 | the B Grenadier ▸ *Unit ▸ Role* ▸ **Medic** ▸ rename *Medic* | One of them is the squad's medic. | ✅ (the Role row, CE-4951) |
| 25.4 | 🖥 | drag the A Rifleman to (150, 215) ▸ *Rifleman 3*; drag the B Rifleman to (225, 232) ▸ *Rifleman 1* | One man out in the open; one forward, watching. | ✅ (the first drop landed on a roof at z 9 m — dragged again to open ground) |
| 25.5 | 🖥 | *Add Entity ▸ Hostile… ▸ **InfantrySoldier*** ▸ (215, 295) ▸ *Hostile*; *Brain ▸ Assign ▸ SOP* **InertSop** | An enemy in the open. | ✅ (⚠ 100 HP, the type's max: the model's 600 cannot be authored — Strength stops at the max) |
| 25.6 | 🖥 | *File ▸ Save*; Play (the key wounds Rifleman 3 at first contact) | Contact — the man in the open is hit. The squad fires to cover him; the medic runs out, drags him back behind the corner. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| ❌ model | `ua-casualty-care`: the squad never leaves CasualtyCare after the man is in cover (realism); `ua-casualty-care-heavy`: the casualty dies | NOTE to behaviors; that row left out of this key ⏸ |
| ⚠ key | the model's inject drops the man to **25 HP** — this squad's Army riflemen have **25 HP max**, so it wounded nobody and no drill ran (5 reds) | the inject drops him to **6 HP** (the same quarter); the key says why |
| P3 | Strength cannot exceed the type's max, so a tougher target (the model's 600-HP hostile) cannot be authored · a man dragged onto a building lands on its roof (z 9 m) without a word | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-25-the-wounded`

The model's rows and its inject (6 HP, §2): contact · the care drill · covering fire before the medic moves · the medic carries him · puts him down · he
lives · nobody but the medic carries. ⚠ Left out: *the squad then leaves CasualtyCare* (red in the model, NOTE).

**Result: PASS 9/9** — contact 1.18 s; the drill 3.25 s; covering fire 1.52 s, the medic goes 8.5 s; carried 22.75 s; down in cover 31.75 s; alive at 90 s.
