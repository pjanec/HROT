<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — the programme (CE-13000); §3 the probes, §6 the decisions (R-4403), §8 this dispatch
  - docs/designs/modern-front/PROBES_Trench_Slope.md — Q4: the duel, the attack and the FPV measurements behind every row here
  - docs/DESIGN_Peek_And_Fire.md — OWNS the peek-and-fire step H-2 reuses (rise from cover, fire, drop)
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — DA-8: the FightingPosition backend builds (B-3), read by H-2 / H-3
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — OWNS ShelterFromAir (CE-2165 V8), which H-3 changes for a man in a hole
  - HANDOFF_Coordinator_To_Backend_Modern_Front_MF1.md — the backend half of MF-1 (slopes, vehicle grades, the FightingPosition)
-->
# HANDOFF coordinator → behaviors — the modern front, MF-1: soldiers who fight from the ground (3 items)

**Dispatched at `276ee9bc13` + the commit that adds this file** (coordinator). ⭐ **RE-DISPATCHED `2026-12-17` + the commit that adds R-4405** (rule 1a: measured unstarted — `origin/behaviors` at `c480e413b7` does not contain the first dispatch `86b36f50c0`); the change: the R-4405 box below and H-2 / H-3 re-worded to it. Scope is frozen at the re-dispatch; later documents are FYI only.
A later document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-16`: *"Maybe we are completely missing any kind of trench tactics, like that staying in a trench basically saves the life"* ·
*"first create a feature scenario for every feature"* (R-4402) · *"Decisions approved."* (R-4403; D-4: the trench is a FightingPosition).

⭐ **The feature scenarios already exist and are red** (`scenarios/demos/modern-front/`, written from the probes, measured `2026-12-16`). An item
is DONE when its rows pass: `scripts/scenario-regression.sh <name>`.


⛔⛔ **R-4405 / R-2037 — the brain never reads the terrain** (user, `2026-12-17`: *"Brain doesn't have access to the holes. It has the terrain loaded, but only for showing the 3D map. It should not query it."*). In cluster mode your brain runs on CGF, the earthworks and the terrain on SimHost. ⇒ "am I in a hole, where does its lip face" is a component the muscle writes on the man (backend B-3) and replication brings you; "where is the nearest hole" is an EQS query (the solver runs on SimHost — the `ShelterFromAir` sensor is the precedent, `ShelterFromAirNodes.cs:181`); never `IWorldQuery` / `ICoverProvider` / `TerrainWorld` from a brain. ⭐ Prove it in the cluster tier too (`DESIGN_Scenario_Regression.md` §11), not only the single-process editor run.

| # | item | done when |
|---|---|---|
| **H-1** | **CE-13008 — riflemen never open fire, and never return it.** Two pairs 60 m apart, nobody ordered: 0 rounds in 150 s; everyone perceives (2 contacts) and enters `FightFromCover (Reaction, Contact)`, but `WeaponPosture` stays `AtEase`; ROE reads `FireUnset … (set by Unmarked)`. Under a Red's `Order.Attack` from 150 m, neither Blue fires back (Blue Open's `FightFromCover` ended Failure at 5.8 s, then idle). ⭐ Lean: a man under aimed fire RETURNS it whatever the ROE (self-defence), and an unset ROE engages a declared Hostile in sight; if you rule the unset ROE must stay silent, `front-open-fire` gets an explicit ROE and keeps its rows — say so in the report | `front-open-fire` 4/4 · `front-foxhole-vs-rifle` rows (1), (2), (4) |
| **H-2** | **CE-13010 — in a foxhole he stands at the floor.** ⭐ A man in a fighting position is LOW: he ducks below the lip and rises to fire (the peek-and-fire step, `DESIGN_Peek_And_Fire.md`), never upright in his enemy's sight for 3 s. Reads the occupant state backend's B-3 writes on him (replicated) — never the terrain or the cover provider (R-4405); do not build a second "in a hole" record. Until B-3 lands, H-2 waits (do H-1, H-3 first) | `front-foxhole-vs-rifle` row (3) |
| **H-3** | **CE-13009 — a drone drives him out of his foxhole.** `ShelterFromAir` looks for OVERHEAD cover, else EVADES in legs (`ShelterFromAirNodes.cs:60-66`, `:117`, `:130`): at 5 s he flees, climbs out at 10 s, runs 64 m, dies at 20 s like the man in the open. ⭐ A man in a hole gets DOWN in it, not out (the war's own drill, `RESEARCH_Modern_Battlefield.md` §soldiers vs drones); a man in the open goes to ground, or to the nearest hole an EQS query finds (backend B-3 makes fighting positions an EQS source) — never a terrain read (R-4405). ⚠ `ShelterFromAir` is shared with vehicles (the exposure cycle) — change the man's branch, keep the vehicle's | `front-foxhole-vs-fpv` row (1) · `ua-drone-shelter` stays green |

⭐ Order: **H-1 first** (a man who never fires back makes every fight scenario meaningless), then H-3 (staying down needs only his own replicated state; the nearest-hole part needs B-3's EQS source), then H-2 (needs B-3).
⚠ Parallel rules (CLAUDE.md): run each behaviour's rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, and
`python3 scripts/stepped-hash.py --threads 1,4,8` on `front-foxhole-vs-rifle`.
⚠ **Regression to name in the report**: H-1 changes who fires in every fight — run the tutorials (`scenarios/tutorials/`, all five green today),
the urban fight suite (`scenarios/demos/urban-fight/`) and `scenarios/demos/infantry-and-squads/`; judge reds by R-3130 (realism, not old endings).
⚠ Report per the gate contract (rule 8): one row per gate, each red named against its base sha; the ids you allocate (your block).
⏭ Later MF batches for you: MF-2a (the kill chain), MF-3 (the trench drill vs drones), MF-5 (CE-4993's vehicle roles), MF-6.
