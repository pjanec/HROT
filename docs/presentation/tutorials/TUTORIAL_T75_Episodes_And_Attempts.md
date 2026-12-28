<!--STATUS
state: LIVE
updated: 2026-12-27 (first walk — ui; PLAN_Tutorials R65, CE-13245)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 8, R65) and its outline; this file is T75's takes
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — OWNS episodes (§18, §42, §43), the late trainee (§45) and the review (§46)
  - TUTORIAL_T58_Running_A_Course.md — OWNS setting up a course on a lane; T75 adds starting and stopping it inside a run
-->
# Tutorial T75 — Episodes and attempts

Walked through the editor UI only (`POST /ui/input`). ⭐ What it teaches: a course run inside a running exercise is an *episode*; every course a trainee takes
on a training site is its own attempt; a review changes nothing; a trainee who joins late still gets his own verdict.

✅ **Models at the start:** `tr-episode-course` · `tr-episode-site-two-courses` · `tr-scenario-two-trainees-late` · `tr-episode-seek` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 75.1 | 🖥 | *New Scenario…* ▸ **basic-desert** ▸ `tutorials/tut-75-episodes-and-attempts` | A training ground. | ✅ |
| 75.2 | 🖥 | *Map Graphics…* ▸ **Deploy Role**, **Area** name `Lane1`, **Spawn Area** name `Start`; *Shape ▸ Spawn at* **This point, one man**, *Training site* **Lane1** | The site, and where the trainee stands. | ✅ |
| 75.3 | 🖥 | *Rules* ▸ **MemberEvaluation** (Title, Library, Members `trainees`, At `self`) ▸ Apply | What judges him. | ✅ |
| 75.4 | 🖥 | *+ Add ▸* **End the exercise when …** ▸ after 90 s; *Settings ▸ Parent* **Clear** ▸ Apply | The exercise closes by itself. | ✅ (the new rule takes the selected rule as its parent) |
| 75.5 | 🖥 | *Scenario ▸ Training course* ▸ tick · Area **navigation** · Role `Trainee` · Person **TraineeBody** ▸ Ctrl+S | A course. | ✅ |
| 75.6 | 🖥 | *Save Scenario As* `tut-75b-the-late-trainee`; delete the site (*Training site — none*, *Spawn at* **Anywhere in the area**); end after 25 s | The same exercise without a site, open to late comers. | ✅ |
| 75.7 | 🖥 | open `tut-75…` with **Open and go live** ▸ *Cluster Control ▸ Episodes* ▸ *Episode Package* (type to filter) ▸ **Inject Episode** | A scenario package started inside the running exercise. | ✅ (**CE-6669**: no filter) |
| 75.8 | 🖥 | **Unload** | Stopped: its entities are gone. | ✅ |
| 75.9 | 🎬 | (key) DEV-001 checks in ▸ course `tr-episode-site-course` on Lane1 as episode c1 ▸ stopped ▸ again as c2 ▸ stopped | Two courses, two attempts, one man. | ✅ (key) |
| 75.10 | 🎬 | (key) the run is reviewed from the start | Watching changes nothing. | ✅ (key) |
| 75.11 | 🎬 | (key) DEV-001 checks in, finishes; DEV-002 checks in at 8 s | The late trainee has his own verdict. | ✅ (key) |

⚠ The library courses are started by the key's `episode` rows; in the product they are training-plan steps of kind *Course (episode)* (T39).

## 2. What the walk found

| id | P | what | state |
|---|---|---|---|
| **CE-6669** | P2 | the episode and scenario combos of Cluster Control list ~900 names with no filter | ✅ FIXED, rail red-proved |
| **CE-6670** | P2 | Cluster Control's *Sim Time* stayed 0 in the threaded editor | ✅ FIXED, rail red-proved |
| P3 (in CE-6592) | — | state buttons labelled by state names · an active episode shown as a shortened id | open |

⚠ **Read before copying the late-trainee scene:** with one-man point spawns only, a second trainee at the same point is accepted at check-in but gets no man
(the point is held). The course's start is a header key and a station's own point is set in the training room's `stations.json`, not in the editor; an author
who wants several trainees uses a spawn **area** (*Anywhere in the area*), as 75.6 does.

## 3. The answer key

| key | what | result |
|---|---|---|
| `scenarios/tutorials/tut-75-episodes-and-attempts` | the model checks of `tr-episode-site-two-courses`, `tr-episode-course` and the stop reason, with the run reviewed at 20 s | ✅ 20 of 20 pass (review same, return exact) |
| `scenarios/tutorials/tut-75b-the-late-trainee` | the model `tr-scenario-two-trainees-late`; the second man stands in the area (within 5 m), not on a second point | ✅ 7 of 7 pass |

Live, so no golden.
