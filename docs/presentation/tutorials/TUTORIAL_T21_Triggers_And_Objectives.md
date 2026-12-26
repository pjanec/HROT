<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R11, CE-13189)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 3, R11) and its outline; this file is T21's takes
  - ../../DESIGN_Rules_View_UI.md — OWNS the Rules window (+ Add, the gallery, the Details' Rule tabs)
  - ../../UX/DESIGN_Condition_Editor.md — OWNS the When tab (WHO · IS · VALUE rows, presets); §2 already said a rule reads "Objective: Hold the bridge" (CE-6635)
-->
# Tutorial T21 — Triggers and objectives

Walked through the editor UI only (`POST /ui/input` with clicks, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔ no
scenario file is edited and no authoring route is used. ⭐ What it teaches: a scenario's RULES — objectives the trainee is judged by, triggers that
react to them (a message, a new phase, the enemy's reinforcements), and the mission's end — built in the **Rules** window.

⚠ **Models at the start** (PLAN §1, one run each): `sr-objectives-march` ✅ · `sr-triggers-march` ✅ · `mission-demo-bp` ⚠ red on one TIMING row only
("fires at M1 Abrams" at 12.47 s, outside its window) — an outcome/timing row, never a block (R-3130), and peripheral to this walk.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 21.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ *Blank, on a terrain* ▸ folder `tutorials` ▸ name `tut-21-triggers-and-objectives` ▸ Create | A small town and its crossroads. | ✅ |
| 21.2 | 🖥 | *Add Entity ▸ Friendly… ▸ Infantry Squad* ▸ **with its men** ▸ (72, 58); *Orders ▸ + Squad march* ▸ *Objective* **175, 60**, spacing 4 ▸ Apply | A squad is sent to the crossroads. | ✅ |
| 21.2b | 🖥 | *Orders ▸ + Add task ▸ **Defend*** ▸ *Position* **175, 60** ▸ Apply | Once there, it takes up the crossroads. | ✅ added after the first key run: a 9-man column halts strung 40 m down the road — only its head at the point (*1/4 men* on Hold); defending pulls the squad onto it |
| 21.3 | 🖥 | *View ▸ Windows ▸ Scenario ▸ **Rules*** | The scenario's rules: what the trainee is judged by, and what happens when. | ✅ ("No rules yet.") |
| 21.4 | 🖥 | **+ Add** ▸ *Objectives ▸ **Reach an area*** ▸ *Rule ▸ Settings*: title **Reach the crossroads**, *Subject* **Infantry Squad 1**, *Deadline* **300** s, *Area* circle **175, 60, r 15**, *Min men* **4** ▸ Apply | First objective: get four men to the crossroads within five minutes. | ✅ (Apply sits at the panel's foot) |
| 21.5 | 🖥 | **+ Add** ▸ ***Take and hold an area*** ▸ title **Hold the crossroads**, same subject and circle, *Min men* 4, *Hold* **20** s, *Required* ✓, *Parent* cleared, *Start active* **No** ▸ Apply | Second: hold it for twenty seconds — but only once it is reached. | ✅ after CE-6634 (*Start active* drew as the word "null" — could not be set) |
| 21.6 | 🖥 | **+ Add** ▸ *Messages ▸ **Tell everyone when …*** ▸ *When ▸ From preset ▸ 5 minutes after the start* ▸ time **5 s**; *Do ▸ Message* text **Move to the crossroads and hold it**; title **Briefing** ▸ Apply | At five seconds, everyone hears the briefing. | ✅ |
| 21.7 | 🖥 | **+ Add** ▸ *Phases ▸ **Begin a phase when …*** ▸ *When ▸ From preset ▸ Objective achieved* ▸ *who* **Objective: Reach the crossroads**; *Do ▸ + Add step ▸ SetObjectiveActive* ▸ *Target* **Objective: Hold the crossroads**; *+ Add step ▸ Message* **Crossroads reached - hold it for 20 seconds**; title **Phase 2: hold** ▸ Apply | When the crossroads is reached, phase two begins: hold it. | ✅ after CE-6635 (no rule could be picked — the picker listed units only) |
| 21.8 | 🖥 | **+ Add** ▸ *Reinforcements ▸ **Bring in … when …*** ▸ *Do ▸ Bring in* ▸ *Macro* **forces/red-qrf** at **60, 250**; *When* **Objective: Reach the crossroads** is achieved; title **Enemy reinforcements** ▸ Apply | And the enemy answers: its quick-reaction force arrives. | ✅ (the macro was a typed PATH — since CE-6637 a pick over the macro library; its args form still open) |
| 21.9 | 🖥 | **+ Add** ▸ *Phases and timing ▸ **End the exercise when …*** ▸ *When* **Objective: Hold the crossroads** is achieved; *Do ▸ End the exercise* reason **The crossroads is held**, winner **Friend**; title **End** ▸ Apply | Held — the exercise ends. | ✅ after CE-6638 (*Friendly* was saved and refused at load) |
| 21.10 | 🖥 | *File ▸ Save*; Play | The briefing; the march; Reach achieved → phase two, the QRF appears; twenty seconds held; the end. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| ⭐ **CE-6634** a nullable field drew as *null* | *Start active* / *Scored* (`bool?`) on every rule's Settings were the word "null" — a hold objective could not start inactive | ✅ fixed: StructEdit gives a nullable primitive its kind; `bool?` is a *(default) · Yes · No* combo |
| ⭐ **CE-6638** a step the load refuses could be saved | *End the exercise* winner **Friendly** (the editor's own word for the side) was applied and saved; the answer-key load then refused the whole scenario | ✅ fixed: the action's own check runs while editing — the reason shows under the step and Apply is off |
| ⭐ **CE-6635** a rule could not be picked | *objective … is achieved* — the WHO picker listed units only; *Reach* / *Objective* searched to "no match" (a rule's name is its title, not `EntityInfo.Name`) | ✅ fixed: the reference scope names a rule by its title — *Objective: Reach the crossroads* |
| 🔴 **CE-6636** recovery refused silently | the editor restarted with a half-built *Bring in* in the autosave; *Recover* closed the dialog and loaded nothing (the log: the load is refused for 2 behaviour problems) | filed, open — lean: a recovery load admits a broken rule disabled, and the Start screen says why |
| 🟡 **CE-6637** the macro is a typed path | *Bring in*'s *Macro* is a text box, its params (`side`) unreachable | ✅ half fixed: the *Macro* field is a pick over the macro library; ⏳ the macro's args form still open |
| P3 | a rule opens on a *Unit* tab of soldier fields · *Parent* lists men first · *+ Add step* opens its picker far top-left · the step picker lists internal BTree actions · a field retyped after End + Backspace kept a digit | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-21-triggers-and-objectives`

The rows mirror `sr-triggers-march`'s, plus the reinforcement: the Briefing fires at 5 s · Hold stays inactive until Reach is achieved · Reach achieved ·
Phase 2 fires after it · the reinforcements fire after it and **Red QRF** is in the world (Hostile) · Hold active, then achieved · End fires.

**Result: PASS 8/8** — Briefing 5 s · Reach 72 s · Phase 2, the reinforcements and Hold active 72.25 s · Hold achieved 92 s · End 92.08 s. ⚠ The first two
runs were red and each was a finding: the load refused the scenario (winner *Friendly* — CE-6638), then Hold never filled (*1/4 men* — the column halts strung
down the road; take 21.2b). ⚠ Left out: *the Red QRF appears* — a row may only name a unit present at load; the trigger's FireCount stands for it.
