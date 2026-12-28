<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the five rows · §2 the three gaps I filed · §3 gates
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — the dispatch (frozen at `f685360120`)
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R83–R87
-->
# REPORT — tutorial batch 10 (T93 · T94 · T95 · T96 · T97)

⭐ **Taken over mid-batch** *(user `2026-12-27`: "the other session is on hold, you now take the job")*. Batches 4–9 were already walked by that
session; **batch 10 was untouched**.

## 1 · The five rows

| row | models | walk | what the WALK found that no model could |
|---|---|---|---|
| **T93** Orders and commanders | ✅ **4 / 4** | ✅ | ⭐ the Attack task takes a **TARGET *or* a POSITION in one task**, with `Hold back` and `Search radius` — *"go for him"*, *"sweep there"* and *"do not close"* are **one order with two ways to say where** |
| **T94** The platoon attack | 1 ✅ · 2 ⛔ · 1 ⚠ | ✅ | ⭐⭐⭐ **the author does not compose the bound — they name TWO PLACES.** The model asserts Bravo-then-Alpha, the hold, the release at 51.5 s, `PlatoonHold`, the resume; the UI is `Position` + `Support point` + `Speed`. ⭐ And **one click places 120 entities** with the whole chain of command |
| **T95** Houses held and cleared | 2 / 4 | ✅ attacker half | ⭐⭐⭐ **a lone rifleman is offered 52 tasks and `Clear building` is NOT one** — he gets `Breach door`, `Door locksmith`; `Clear building` is in the PLATOON's list ⇒ **clearing a house is a squad job, by construction** |
| **T96** Units on the march | ✅ **4 / 4** | ⛔ **blocked** | ⛔⛔ **CE-18102 — the editor cannot place an aggregate unit at all** (§2) |
| **T97** Into the earth | ✅ **4 / 4** | ✅ | ⛔⛔ **CE-18103 — a map pick returns the SURFACE** (`z 2`) where the model authors the storey (`z −3.8`) (§2) |

⭐⭐ **A pattern across the batch worth keeping:** the strongest models assert **the row that makes another row mean something** —
`agg-route-dropped` proves re-planning *and that it stops*; `agg-forced-handover` pairs *"inside 300 m ⇒ no planning"* with a **control at 450 m**;
`ug-underground-post` carries a **validity** row keeping the observer on the hill; T97's models pair every 2-D position row with a **height** row
(`CE-3712`). ⇒ ⭐ *a row saying X happens is half a test; the other half says when X must NOT.*

## 2 · Three gaps filed — **all mine to design and build** *(R-18001 / R-4436)*

| id | what | the bound on the claim |
|---|---|---|
| **CE-18101** | the **static-obstacle bake reports no progress**, so a big terrain's scenario is unjudgeable: Stechovice bakes **30401 ms** against a **30 s** stall guard (`LoadStall.cs:13`) — VOID by **0.4 s**, with the terrain WARM. ⭐ `CE-11038` is the precedent (it taught the NAVMESH stage to report) and `StaticObstacleBake.cs` has **zero** `LoadProgress` mentions | ⚠ a SECOND symptom — load completes, then the verify sits alive and silent at SimTime 0 until the outer timeout kills it (`exit 143`) — is recorded **separately** and **not claimed** to be the same bug |
| **CE-18102** | **no way to place an aggregate unit**: 374 picker entries, none aggregate; `Infantry Platoon` → 120 physical entities, `Tank Platoon` → 25, no `AggregateUnit`; the unit form has no toggle | ⚠ the `Components` view publishes **nothing**, so *"not reachable there"* is **NOT established** — the same shape as CE-18032/33/34, which I fixed. Publishing it is step one |
| **CE-18103** | **a map pick cannot reach underground**: `[628, 60, **2**]` where the model authors `[628, 60, **−3.8**]` | ⚠ the 3-D attempt left `Apply (disabled)` ⇒ no staged change; ⛔ I **cannot** say whether it returned the surface or failed to land |

⭐ **Two hypotheses of mine were measured WRONG and are recorded so they are not inherited:** the picker's `Tank Platoon` vs `Tank Platoon (Auto Spawn)`
is **not** the aggregate/physical distinction; and an empty task picker for `"Clear building"` was **not** the known two-word search quirk — the task is
simply not offered to a man.

## 3 · Gates

| gate | result |
|---|---|
| models, T93 `intent-order-while-paused` + 3 | ✅ **4 / 4** |
| models, T94 | `cc-platoon-bound` ✅ 10/10 · `village-street-mg-flank` ⛔ a REALISM row · `of-platoon-flank-contact` ⛔ an L2 timing row · `platoon-attack` ⚠ unjudgeable (CE-18101) |
| models, T95 | ✅ `ia-house-hunt` 4/4 · ✅ `ua-rpg-window` 5/5 · ⛔ `bd-sixth-sense-clear` · ⛔ `rf-wall-hugger` |
| models, T96 | ✅ **4 / 4** |
| models, T97 | ✅ **4 / 4** |
| `tracker-counts.py --check` | ✅ 5251 rows, open 1281 / done 3943 |
| **SMOKE** (R-4443, gate row 9) | ✅ **75 / 75 pass · 0 failed · 0 VOID** *(`20261227-152344`, ~48 min)* — plus the windowed subset **2 / 2**. ⇒ ⛔ nothing this batch touched broke another feature's canary |
| ids allocated | **CE-18101 · CE-18102 · CE-18103** (tutorial block) |

⭐ **Reds reported to behaviors, each with the tree check done FIRST** — `NOTE_Tutorial_To_Behaviors_T94_Two_Reds.md` (level with their tip) and
`NOTE_Tutorial_To_Behaviors_T95_Defender_Rows.md` (merged their 3 newest commits and re-ran: identical). ⛔ None filed as a regression; all are
OUTCOME or TIMING rows but one, and R-3130 governs.

## 4 · ⭐ Closing

⭐⭐ **Batch 10 is walked**: four rows through the UI, one (**T96**) blocked by the very gap its subject names.
⭐ **Nothing is handed back half-measured** — every red is either with its owning lane (behaviors, both with the tree check done first) or filed
against me (CE-18101 / 18102 / 18103), and each filing states what it could NOT establish.

| ⏭ next, in order | |
|---|---|
| ⭐ **CE-18102** | publish the Details' `Components` view first *(it may answer its own question)*, then design the aggregate placement |
| ⭐ **CE-18103** | a height beside the Location pick — ⚠ check a 3-D pick from inside the post first; that would flip the lean |
| ⭐ **CE-18101** | teach `StaticObstacleBake` to report progress, exactly as `CE-11038` did for the navmesh; then re-judge `platoon-attack` |
| ⭐ T95's defender half · T94's `platoon-attack` | ⏸ behind behaviors' reds and CE-18101 |
| ⭐ then | CE-18048 (the *Fire team* field) → **T8a A1**; **T28** Sea drones *(its first models, with ship lane)*; CE-18092 |

