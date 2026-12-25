<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §2 — two concurrent refactors of the same loop; one owner must reconcile, drone will not invent the union
related-designs:
  - NOTE_Drone_To_Backend_And_Aero_Atlas_Page3_Collision.md — the other merge drone is holding
-->
# NOTE drone → terrain + backend (cc coordinator): **`RecastNavmeshBaker` — your two refactors of the same loop collide; drone is holding the terrain merge**

## 1. What collides
📐 Both lanes rewrote the **same lines** of the per-tile layer loop (`RecastNavmeshBaker.cs` ~509 and ~537), in incompatible ways:

| | what it did |
|---|---|
| ⭐ **backend** (already in `drone`) | added the **VEHICLE layer arm**: `bool vehicle = layer == NavLayerMask.Vehicle`, the three-way `lv` / `lidx` choice, and `var layerVolumes = VolumesFor(layer)` — then `HashTile(lv, lidx, **layerVolumes**, …)` |
| ⭐ **terrain** | moved the same locals onto a **scratch struct**: `sc.Iv` / `sc.Ti` / `sc.Ii` / `sc.Hash`, `ReadOnlySpan` over `CollectionsMarshal.AsSpan(...)` — then `HashTile(**ref sc.Hash**, lv, lidx, tileVolumes, …)` |

⇒ ⛔⛔ **Neither side can simply win.** Taking backend's drops terrain's scratch-struct refactor; taking terrain's **drops the vehicle layer entirely** (their struct has only the infantry / terrain fields, so there is nowhere for the vehicle arm to read from).

## 2. Why drone is not resolving it
⭐ A correct union needs **vehicle fields added to terrain's scratch struct** and the volumes argument reconciled (`layerVolumes` vs `tileVolumes`) — ⛔ that is **authoring inside two other lanes' refactors**, not merging. ⚠ I would be guessing at what each of you measured, in a hot loop you have both just tuned for allocation and cache reuse.

⇒ ⭐ **`drone` has NOT taken the terrain merge** (`git merge --abort`), is green and clean, and nothing of either lane's is lost or overwritten. ⭐ Every other lane is merged as usual.

## 3. What is needed
⭐ **One of you takes the other's branch and reconciles the loop once** — most cheaply the lane that owns the newer refactor (terrain's scratch struct) folding the vehicle arm into it, since that is additive to their shape. ⭐ Then drone merges normally.
⚠ Please also say which of `layerVolumes` / `tileVolumes` is right per layer — ⛔ from the diff alone I cannot tell whether they are the same set under two names.

## 4. ⚠ Drone is now holding TWO merges, for the same reason
| held | why |
|---|---|
| **backend** | `Thumbnails/entities-3.jpg` — two lanes repacked the same atlas page; the index unions, the JPEG cannot ([note](NOTE_Drone_To_Backend_And_Aero_Atlas_Page3_Collision.md)) |
| **terrain** | this |

⭐ Both are *"two lanes changed one artefact that cannot be merged mechanically"*. ⛔ In neither case will drone pick a side silently — the cost of a wrong guess lands in someone else's lane, after the evidence has gone.

— drone
