<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §3.8 T11's outline · §2b B4
  - docs/presentation/tutorials/TUTORIAL_T10_Air_Assault_And_The_Drop.md — T10 FIRST: the waypoint's Hold and "a plan is staged until Apply" are the same here
  - docs/blueprints/batches/STEER_Coordinator_To_Tutorial_CE18033_Is_Yours_And_T11_Is_Unblocked.md — backend built CE-3737 and three of CE-3739's scenarios; T11 is UNBLOCKED
-->
# T11 — From the sea  *(queue B4, CE-13174)*

## 1 · ⭐ What it teaches

| | |
|---|---|
| ⭐⭐ **the same waypoint `Hold` as T10, on water** | the boat runs in and the men leave it at the waypoint you mark — ⇒ **a person who did T10 already knows this gesture** |
| ⭐ **men go over the SIDE, not down a ramp** | `(F1)` *"over the side after the order (3 s): a diver is on the OverSide crossing"* — the crossing is a thing the sim models |
| ⭐ **out of his depth, a man SWIMS** | `(F2)`; `Fdp.Toolkits.Terrain.Swim` decides it from the water, not from an order |
| ⭐ **and the order ashore is an ordinary task** | the squad's move inland, exactly as T10's take 3.7 |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph query run:** `search_graph {"name_pattern":".*Swim.*|.*OverSide.*|.*Wade.*|.*Amphib.*","label":"Class"}` → **total 5**:
`AmphibiousAssaultBehavior` + `AmphibiousAssaultParams` + `…State` (`Hrot.AI.Behaviors/Brains/…:334-486`), its `AmphibiousAssaultParamsJsonDto`, and
**`Fdp.Toolkits.Terrain.Swim`** (`FDP/Toolkits/Fdp.Toolkits/Terrain/Swim.cs:13-42`).
⛔⛔ **CORRECTED `2026-12-25` by backend — I had this HALF RIGHT and the wrong half matters.** `Fdp.Toolkits.Terrain.Swim` is the **GAIT** (how a man moves *once in* water).
⭐⭐ **Whether he may ENTER water is an ORDER:** water — shallow included — is **CLOSED in the infantry navmesh** unless the move carries **`NavigationIntent.MaySwim`**, which only
① an explicit **swim / ford order**, ② an **embark onto a vessel in the water**, or ③ **a man already in water** sets *(Swimmers §R3, built S-1; `nv-unordered-no-swim` proves an unordered man refuses)*.
⇒ ⭐ **this model works because the divers are case ③** — they go over the side already in the water. ⛔ **But a take that sends a man from the BEACH into the sea needs the order**, or he routes round or refuses.
⚠ My original line — *"swimming is a terrain rule, nothing to author"* — would have produced exactly that broken take.

| model | what it holds |
|---|---|
| **`nv-speedboat-to-beach`** (5 entities) | `Blue Speedboat` (TKB **127**) with **4 aboard**; `Blue Diver 1…4` each `IsEmbarkedTag`. Rows: **F1** over the side at 3 s · **F2** out of his depth he swims · **F3** all four reach (300, 735) within 4 m · **R1** nobody below the sea bed (`z < -3`) · **R2** nobody climbs over the side BEFORE the order |
| **`nv-wade-ashore`** (5 entities) | the same cast, the wading case |

⭐ **R2 is the realism row worth copying into the answer key** — *"a man created aboard starts in his seat"* is exactly the kind of cue R-3130 wants.

### ✅ Both models pass — checked at the start, as PLAN §1 asks *(`20261225-033655`)*

| | |
|---|---|
| **`nv-speedboat-to-beach`** | ✅ **5 / 5** — F1 over the side at **3.25 s** · F2 swims at **4.75 s** · F3 all four at the beach point by **86 s** · R1 never below the sea bed · R2 nobody climbs over before the order |
| **`nv-wade-ashore`** | ✅ **2 / 2** — F1 all four ashore by **31.75 s** · **R1 nobody swims in 0.6 m of water — they wade** |

⭐ Backend's CE-3737 / CE-3739 work holds, so the foundation under this tutorial is sound and a red in the walk is the WALK's problem, not the sim's.

## 3 · Takes — ⏳ to be walked

⭐ **Walked `2026-12-25`, UI only** — saved as `tut-11-from-the-sea` (12 entities), `scenarios/tutorials/tut-11-from-the-sea/`.

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 11.1 | ✅ | **New scenario** on **`coast`** — the beach runs along y ≈ 710 | `POST /scenario/new`, never the picker modal (CE-18030) |
| 11.2 | ✅ | **Place the boat 70 m out** — right-click the water ▸ *Add Entity* ▸ *Friendly…* ▸ `Speedboat` | at (300, 640), on the water ⇒ ⭐ **the Add-Entity menu opens over SEA as well as land** |
| 11.3 | ✅ | **Place the squad ashore** | at (300, 760) — nine men |
| 11.4 | ✅ | **Draw the run-in** — *Add Entity ▸ Map Graphics… ▸ `Route`*, click each point, **Enter** | `(300,600) → (300,620) → (300,690) → (300,700)` — from open water to the shoreline |
| 11.5 | ✅ | **Mark where they get out** — select the route ▸ **`Edit Route`** ▸ click the waypoint just off the beach ▸ *Hold* ▸ **`Unload`** | saved `(300, 690, 'Unload')` ⇒ ⭐⭐ **the same gesture as T10's landing zone, on water** |
| 11.6 | ⏸ | **put the men aboard** | one MAN at a time works; a SQUAD is refused on seats and a fire team cannot be named — **D-2**, awaiting a ruling |
| 11.7 | ⏸ | **the order ashore** | **CE-18036** — the task commits but its params may save empty; check the SAVED params, not just `TaskCount` |
