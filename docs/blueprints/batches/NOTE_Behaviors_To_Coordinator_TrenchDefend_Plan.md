<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §2 the plan
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — §5 / §5a own TrenchDefend (as built: §5a); §4b owns TrenchClear's corner drill and junction
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Behaviors_TrenchDefend.md — the handoff this answers (CE-13358, R-4464)
-->
# NOTE — behaviors → coordinator: where TrenchDefend stands and what comes next (`2026-12-30`)

Branch `behaviors` at `9e1241d09` (lanes merged 23:05). Handoff: [TrenchDefend](HANDOFF_Coordinator_To_Behaviors_TrenchDefend.md) (CE-13358).

## 1. Done today

| | commit | proof |
|---|---|---|
| the trench sixth sense — an attacker heard along the trench (round a corner, 30 m) or beside you (6 m, behind your back): defenders turn to him; trench-only | `2b7c54daa` | rails; building sixth-sense scenarios unchanged |
| TrenchClear — the junction drill: the branch grenaded first, the file's last man left as its rear guard | `b3f35f3ba` | rail red-proved; scenario `front-trench-junction` waits for the corner grenade |
| "an entered man stays inside" — the checks grammar's per-man `sinceEach` clause | `791be1ae1` | rails |
| TrenchDefend design §5a + scenario `front-trench-defend` | `fade1114b` | — |
| **TrenchDefend's trench layer**: an enemy on our boards ⇒ the nearest man falls back a bay or more (one per 10 s), the far section comes along the boards (≤ 2), the rest hold and face him; never over the top | `b89fa1ad3` | rails red-proved; 701/701 squad suites with the parallel checks; house / platoon / trench / foxhole defences PASS |
| SMOKE | — | **76 / 76** + windowed 2 / 2 (20:50, after the junction) |

## 2. The plan, in order

| # | step | lean / why |
|---|---|---|
| 1 | **fix `front-trench-defend` itself** — five attackers were authored on one spot, and the defenders start on open ground 15–25 m off the trench | ⭐ start the defenders IN their bays and the attackers spaced 1.5 m along the first leg, so the rows judge the trench fight, not the walk in |
| 2 | re-run it; D3 ("the next section reaches the first bend") is the new layer's row | ⭐ a red ⇒ a probe of where the reinforcers stop, then fix |
| 3 | **D2 — a defender grenades the corner an attacker will come round** | the gate is measured: `HiddenTargetThrow` throws only at a live, NAMED contact, and a man heard round a corner is stored anonymous on purpose (placed at the corner). CE-13042 (the earth counts in the friend check) has landed, so nothing else blocks. ⭐ **Lean: a trench-only rule in the weapon brain** — a man in a trench position with a grenade, and an attacker heard round the corner of his own leg, throws AT THAT CORNER (the same friend check). Gated on the trench position ⇒ buildings unchanged by construction. It edits `Fdp.Toolkits/Combat` (shared weapon brain, R-261) — ⚠ say so if another lane owns that now |
| 4 | the parked TrenchClear corner grenade (CE-13049) — the attacking thrower, fighting in his bay, never walks to his throwing point | same family as 3: the grenade never flies. ⭐ after 3, look at why his own fight outranks the squad's order |
| 5 | SMOKE once, then the report with the gate contract and §5 as built | R-4443 |

## 3. Two older reds — ⚠ not mine, for whoever owns them

| scenario | row | measured |
|---|---|---|
| `ia-area-defend` | (1) "Blue South / East not within 30 m before the guard fires" (outcome) | identical on the tree WITHOUT today's change (32.25 / 133.5 s) |
| `rf-wall-hugger` | (3) "a grenade is dropped at the Hugger" (realism) | identical without the change. ⛔ unverified lead: CE-13042 (backend, `2026-12-29`) changed the grenade friend check (`GrenadeRules.Hurts` now counts terrain) — worth one look by backend |
