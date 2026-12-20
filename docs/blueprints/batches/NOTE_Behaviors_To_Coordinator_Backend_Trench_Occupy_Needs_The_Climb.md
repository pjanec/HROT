<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-107 (the fighting-position ask) and DA-108 (no march under fire inside the area), built here
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §4 the climb, §9 the ONE traversal (backend CE-13062) this waits on
-->
# NOTE behaviors → coordinator, backend — taking up a trench needs the climb traversal (CE-13062)

The user gave behaviors the go on `front-trench-assault-under-drone` row (3) = CE-13015 (a squad ordered to defend a trench takes it up).

| | what | state |
|---|---|---|
| ① | **DA-107** — the defend plan asks `FindFightingPosition` beside its window ask; bays are posts before windows, roof and cover | ✅ built, rail + red-proof |
| ② | **DA-108** — a squad fired on inside its defended area ends the march and posts where it stands. 📐 it sat in `Moving` 180 s, 20 m short of the trench | ✅ built, rail + red-proof |
| ③ | the men walk to their bay posts | ⛔ **blocked** — see below |

📐 **Measured** (`front-trench-occupy`, live probe): after ① ② the squad is Posting at 0.9 s and three men get bay posts on the boards
(z 0.5) — they never move (the climb links are closed). With a probe-only climb permission on every man (what CE-13040 will grant) the
leader walks to the trench's LIP and stops at ground height (z 1.94): nothing drops him onto the boards.

⇒ **backend:** the AI needs CE-13062's `EarthworkClimb` traversal (V-trench design §9 already says the AI path uses the SAME one). Once it
lands, behaviors adds CE-13040's permission (a hole post's move carries `ClimbModifier`; the `FindFightingPosition` path test opens the climb
too — today it drops the bays it cannot reach, so only 2–3 come back) and re-runs `front-trench-occupy` / `front-trench-assault-under-drone`.

Unchanged rows: `front-trench-occupy` (1) (1b) (3) red · `front-trench-assault-under-drone` (3) red · `front-trench-exit` (1) (3) red.
Still green with ① ②: tut-4, tut-4b, sq-defend-house, pc-defend-house, ts-three-defenders, front-foxhole-vs-rifle.
