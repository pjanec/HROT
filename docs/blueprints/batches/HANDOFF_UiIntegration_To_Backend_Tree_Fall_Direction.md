# HANDOFF — `unreal-ig` → `backend`: record WHEN and WHICH WAY each felled tree fell (CE-4603 follow-up)

> ⏸ **DEFERRED — do NOT start.** User, `2026-12-13`: *"keep it as tracked items for later please"*. Kept as a tracked item (CE-11110); it is re-dispatched when the user asks.

| | |
|---|---|
| **From** | the HROT-integration session (`unreal-ig`), 2026-12-13 |
| **For** | `backend` (owner of the dynamic terrain: `TreeDamage`, CE-4603 / B-6) — ⚠ if `terrain` owns it now, forward |
| **Dispatched at** | `unreal-ig` @ the commit adding this file |
| **User, verbatim** | *"if falling direction and timing can be added - dependent on where from came the tree fall impulse - vehicle hit or a shell explosion - lets add it to the design and send a requirement to backend as i would like the trees to be at lest rendered fallen in unreal (not necessarily blocking anything)"* · *"or we should keep showing ar least the stump"* |
| **Scope** | frozen at the dispatch sha; documents that change after it are FYI only. A later document that invalidates the item ⇒ STOP and report it |
| **Ids** | the row number below is a placeholder: allocate it from YOUR block |

## 1. Why

Unreal draws a felled tree as a stump plus the trunk lying where it fell (gateway [DD-042](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-042-Dps-Felled-Trees.md)
P-4 / P-6, from the user's live report *"trees crossed over by tank disappear in hrot but they keep staying in unreal"*). HROT records only WHICH trunks are felled
(`TreeDamage`: per 64 m cell, ≤ 16 trunk keys = the trunk centre in cm, `FDP/Toolkits/Fdp.Toolkits/Terrain/TreeDamage.cs`). The felling event
`TreeFellEvent { X, Y, By }` is LOCAL to the deciding node, so the brain (where the gateway runs) never sees the impulse ⇒ the time and the direction must be
**recorded with the trunk and replicated**.

## 2. The item

| id | what | design basis | ⭐ lean | accept |
|---|---|---|---|---|
| **CE-?** *(yours)* | each felled trunk carries **when it fell** (sim time) and **the direction its crown fell** (yaw), from the impulse that felled it | `docs/DESIGN_Vehicle_Breaching.md` §7.7 (D-6, B-6, R-4236…R-4243); gateway DD-042 rev 2 P-4 / P-6 | ① `TreeFellEvent` appends `FallYaw` (float, rad, ENU, ccw from east) and the time is the deciding tick's sim time. ② The direction by source: **a blast** (`AreaEffectSystem.FellTrees`, `AreaEffectSystem.cs:490-502`) = from the burst centre to the trunk; **a hull** — `ContactBreach` (a vehicle driving over it) and `BladeCut.FellTree` (`BladeCut.cs:125-134`) = the vehicle's direction of travel at the contact (its velocity; from the hull centre to the trunk when it stands). ③ `TreeDamage` stores them per trunk beside X/Y (unmanaged: e.g. `fixed short Yaw[16]` in 0.01 rad or `fixed byte` 256 steps, and `fixed int AtDs[16]` sim time in 0.1 s — your call, small and unmanaged per CLAUDE.md "NEW COMPONENTS"); the cell-record writer (`TreeDamageSystem` / `CellRecordSystem`) fills them; replicated with the record (`dtTreeDamage`, append-only) and recorded | a blast, a vehicle driving over a tree and a dozer blade each fell a trunk; on EVERY node (a cluster CGF + SimHost run, and the editor) the trunk's record holds the time it fell and a yaw within ~10° of the expected (away from the burst / along the travel); replay and a late-joining node read the same; the felled-tree scenarios of B-6 stay green |

**Not asked:** HROT need not draw or simulate the lying trunk — it blocks nothing (the user). HROT keeps skipping a felled trunk in sight, fire and movement as
today. (Optional, your call: HROT's own 3-D map could lay the trunk the same way through the shared look library.)

## 3. Rules that apply

- ⭐ the parallel rules: the record's ONE writer stays the cell-record system; an event field, never a cross-entity write.
- ⭐ new components: unmanaged; the component layout hash rails move — update them as R-4301 asks.
- ⭐ fold the as-built into `DESIGN_Vehicle_Breaching.md` §7.7 (B-6) and tell us the field names in a NOTE to `unreal-ig`: the gateway copies them into
  `FelledTree.FelledAt` / `FallYaw` / `HasFall` (DD-042), and until then sends its fallback.

## 4. Gates — the gate-report contract (CLAUDE.md, rule 8)

One row per gate (command, counts, delta), the `--no-build` column, reds proved pre-existing at the base sha, the tree clean, `tracker-counts.py --check`, and
⭐ **row 8**: a cluster (CGF + SimHost) run where a trunk is felled on the SimHost and read on the brain — or why it cannot gate.
