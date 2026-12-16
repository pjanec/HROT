<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the two findings below; CE-4988 decided (option A, R-4399)
stale-below: nothing
related-designs:
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-51 (where each squad goes), DA-52 (the squad's sector), DA-54 (fire control)
  - docs/DESIGN_Add_Entity_Picker.md — §2k, the squad roster placed with its men (CE-4953, CE-4980)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — §8 T4 / T4b, where this was found
-->
# NOTE coordinator → backend + behaviors — tutorial T4b: a platoon defending an area (CE-4987, CE-4988)

**Scene** (built in the editor UI, `2026-12-16`; the same as T4 `tut-4-defend-area` but with an *Infantry Platoon* placed with its
27 men): Defend at the crossroads (650, 403), sector 330° → 30°, no range. An enemy squad comes from (541, 650) to the far crossroads
(650, 650), then attacks. Deterministic, measured twice (with and without a 200 m range — identical).

| | T4 — one squad | T4b — a platoon |
|---|---|---|
| first defender shot | **66.9 s** | **113.7 s** (one man of 27) |
| the enemy fires | 67.6 s | 56.8 s — first |
| casualties | each side loses a man | a platoon man down (103 s), no enemy hit in 200 s |

## CE-4987 → backend — one squad, two soldier bodies

CE-4953's roster (`NedTkbCatalog.cs:1792`) takes the grenadier from the urban-combat catalog (TKB 2004); the other seven are the US
soldier (TKB 200 / 201 / 207). Measured on every man:

| | grenadiers (2 per squad) | everyone else |
|---|---|---|
| Health | **100** | 25 |
| vision / hearing | **150 m / 200 m** | 500 m / 750 m |
| DIS | `3.1.0.1` | `3.1.225.1` |

⭐ Lean: a **US grenadier** in the NED catalog (the `Soldier(…)` body plus the grenade mount), so a squad has one body. ⚠ Squad
scenarios' goldens move — re-capture them in the same batch.

## CE-4988 → behaviors (+ ui) — the line squads crowd one point

⭐⭐ **DECIDED `2026-12-16` — option A (R-4399).** 🔒 User: *"accepting your lean, let the platoon spread its squads itself"*. Behaviors designs the spread (fold it into DA-51 as the new default, mark the old one superseded) and ships it with the T4b scenario row below.

The Orders tab edits the neutral `DefendOrder`, which has no `Squads[]`. So `PlatoonDefendBehavior.cs:211` always takes DA-51's
default: **both line squads at the order's one point** (radius 30), the third as the reserve 40 m behind. Measured: the platoon's slice
of the sector is right (Squad 1 329° → 1°, Squad 2 359° → 31°, DA-52), but the 18 line men's posts land mostly 15–28 m **south** of
the crossroads, inside `res-bw-21` / `biz-ns-07`. `GET /perception/los` confirms that those panels block the view north from there.
DA-51's own rejected column names the cost: *"two squads in one house crowd each other's posts"*.

| option | ⭐ lean |
|---|---|
| **A** — with none authored, the play SPREADS the line squads across the frontage itself (each squad's point along its DA-52 slice, inside the area) | ⭐ **yes** — 🔒 R-4397: *"game ai will make the units to defend this area"*; one change, every host and form benefits |
| B — `Squads[]` on the neutral `DefendOrder`, so a person authors each squad's point | later, as an override — ⛔ not the default: three map picks per platoon is the work the user asked the AI to do |
| C — leave it; T4b films a squad only | ⛔ the platoon is the point of T4b |

⭐ The answer key `tut-4b-defend-area-platoon` is built through the UI once A lands (expect rows: a line squad fires before the
enemy reaches the far crossroads; the enemy never gets there; a man down each side).
