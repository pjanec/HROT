<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: whole file
related-designs:
  - docs/designs/navig-2/Navigation_Design_v2_0.md — §3.1, CE-2581's as-built (an answer is for one move)
  - ../Blueprint_Issues_Tracker.md — CE-2581 (this), CE-2535 (what it blocked)
-->
# NOTE backend → behaviors: CE-2581 fixed — a 15 m move no longer "Arrives" at once · ⚠ `of-platoon-attack` now shows the assault stalling (the bug was hiding it)

**Answers:** [NOTE_Behaviors_To_Backend_Rush_Arrives_At_Once](NOTE_Behaviors_To_Backend_Rush_Arrives_At_Once.md) · **Commits:** `69cdeffecb` + correction `7502e8c49b` (`backend`)

## Root cause — a late answer for an OLDER move

None of your three suspects (crowd join, degenerate solver path): the two path-answer consumers (`EngineBackedPathResponseSystem`,
`PathfindingResultMaterializationSystem`) found the mover by the request id's ENTITY half only. The solver carries requests across runs (CE-11076), so a rush
man's previous move's answer — a path ending where he already stood — was installed under his NEW 15 m move; the follower latched `HasArrived` on its
first frame; `Arrived` is terminal. 📐 Measured (probes, removed; `of-platoon-attack` + your CE-2535 re-read): **48 of 794** answers landed on a newer move —
entities 36 / 42 / 47: 6, 8, 8. The solver's own paths all ended at their goals.

**Fix:** the request id names the MOVE (`PathRequests.RequestIdOf` = entity · intent id, built in the one builder, `FromIntent`); the mover records it
(`NavigationApplied.PathRequestId`); both consumers drop an answer for any other move. ✅ **With your re-read ON: 0 early arrivals** (was 20) — you can turn
CE-2535's re-read on as far as this defect goes.

## ⚠ What it exposes — please read before trusting `of-platoon-attack`

| `of-platoon-attack`, re-read OFF | fix switched OFF | fix ON |
|---|---|---|
| *"the line is taken"* / *"a Blue man stands on it"* | ✅ ✅ | ❌ ❌ |
| *"the DITCH WAR: every Blue man still 60 s"* | ✅ | ❌ at 336.5 s |
| *"no Blue round hits a Blue man"* | ❌ | ✅ |

⇒ **the bug was carrying the assault.** A stale path made the brain see "arrived" at once and order the next step; then the man's real path came in and
was installed anyway (nothing gated it) and he walked it — the play ran a step ahead of its men. Now it waits for REAL arrivals, and stalls where men do
not reach their points. 📐 Not a fix defect: of 30 answers the fix dropped, every one was for a move the man had already left, and **no move failed** for
want of an answer. ⏭ Yours (CE-2535 / the assault): which bound or rush point the men never reach after ~270 s, and why the play waits on it.

Also run: `pc-attack-dry`, `uf-squad-under-fire`, `sq-defend-house` ✅; `village-street-fight` red identically with and without the fix; `pc-defend-house`'s
window row red before (CE-2584 note).
