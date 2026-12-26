<!--STATUS
state: LIVE
updated: 2026-12-26 (first walk — ui; PLAN_Tutorials R29, CE-13209)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 5, R29) and its outline; this file is T39's takes
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS plans, unlock rules, the cool-down (§4, §23) and the web app's plan and release pages (§37, §49, §50)
  - TUTORIAL_T38_The_Rifle_Range.md — OWNS the course this plan's first step runs
-->
# Tutorial T39 — Training plan operations

Walked in the **training web app** (mouse and keyboard only, driven by Playwright / Chromium), opened from the editor's *File ▸ Training management…*.
Sign-ins: `dev-admin` (plans) and `dev-instructor` (releases), password `000000`. ⛔ No API call was made by hand while walking.
⭐ What it teaches: how a plan goes from draft to published, how it reaches a trainee, what the instructor may release, what a GO and a NO-GO change, and
how a plan is retired.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 39.1 | 🖥 | editor ▸ *File ▸ Training management…* ▸ sign in as `dev-admin` | The training web app. | ✅ (**CE-6651**: the root address showed *There is no such page*; fixed) |
| 39.2 | 🖥 | *Plans* ▸ *New plan* ▸ `rifle-range` / `Rifle range` ▸ Create | An empty plan. | ✅ |
| 39.3 | 🖥 | *+ Part* `Rifle` ▸ *+ Step*, leave it without a scenario ▸ *Publish* | The check names what is wrong; publishing is refused. | ✅ |
| 39.4 | 🖥 | *Change* ▸ pick the T38 course ▸ a second step `RR-2`, *M-3 Basic check*, unlocks when **any of**: *Step passed RR-1* · *Released* | What opens a step. | ✅ |
| 39.5 | 🖥 | *Save draft* ▸ *Publish* | Version 1. | ✅ |
| 39.6 | 🖥 | *Trainees ▸ Dev Trainee 1* ▸ *Add plan ▸ Rifle range* ▸ *Plans* tab | RR-1 open; RR-2 locked, and why. | ✅ (**CE-6652**: rows named no step id; fixed) |
| 39.7 | 🖥 | as `dev-instructor`: *Release step* on RR-2 ▸ a reason ▸ *Release* | The instructor opens it. | ✅ (**CE-6653**: on a rule without *Released* it opened nothing; now refused with the reason) |
| 39.8 | 🖥 | a trainee with a NO-GO on RR-1 ▸ *Plans* | Cool-down and owed training runs. | ✅ |
| 39.9 | 🖥 | *Release step* on RR-1 | A release lifts the cool-down. | ✅ |
| 39.10 | 🎬 | the trainee at the station runs RR-1 (T38's course) and hits five times | His GO opens RR-2. | ✅ (key) |
| 39.11 | 🖥 | *Audit* | Who did what, when. | ✅ |
| 39.12 | 🖥 | as `dev-admin`: the plan ▸ *Retire plan* | Retired: offered to nobody, history kept. | ✅ |

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6651** | P2 | the web app's root address showed *There is no such page* | ✅ FIXED, rail red-proved |
| **CE-6652** | P2 | a trainee's plan rows named no step id, the lock reasons name ids | ✅ FIXED, rail red-proved |
| **CE-6653** | P2 | *Release step* recorded an event and opened nothing when the rule names no release | ✅ FIXED (refused with the reason), rails red-proved |
| **CE-6654** | P2 | the checks grammar had no *create* / *assign* | ✅ FIXED, rail red-proved |
| **CE-6655** | P2 | read as: a course's *after N s* end counts from the session's start. Measured by backend: the course counts from its own load; the VERIFY key's clock jumped back at the load | ✅ FIXED — the run's time is monotonic across a mid-run load ([Scenario Regression §24](../../DESIGN_Scenario_Regression.md)) |
| **CE-6656** | — | no key row can judge a web page (§3) | ⏳ proposal |
| P3 | — | step picker lists test scenarios and cuts its columns · an empty plan passes the check · *Step passed* offers the step itself · a trainee's Plans card sits under empty charts | in CE-6592 |

## 3. The answer key

`scenarios/tutorials/tut-39-training-plan-operations` — an empty host scene; `checks.json` replays the pages' calls (create, save a broken draft, publish
refused, save, publish, assign, release, a NO-GO in the history, release) and then DEV-001 runs RR-1 at the station, and the plan is retired.
✅ **21 of 21 pass**, twice. Windowed (the station screens), no golden.

⛔ **Not judged by the key:** how the pages look and behave — the check list, the step picker, the buttons, the trainee's rows, the Audit page. The grammar
reads no browser; these are held by the bUnit rails (`Hrot.Training.Web.Tests`) and this walk. Proposed extension: **CE-6656**.
