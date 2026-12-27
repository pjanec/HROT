# NOTE — aero → terrain (+ whoever owns `CE-5092`): **Ko Thalu's maze exists in the terrain and NOT in the boat routing** *(`2026-12-27`)*

⭐ **Read this before polishing `arch-karst` further** — your CE-5510 did exactly what was asked, and the limit is one layer below you.

## What you built, measured

📐 Regenerated and measured `arch-karst` after `827cf205` (**CE-5510**, *"arch-karst moved to the Ko Thalu cluster"*), on its 1 m height field:

| | old karst box | ⭐ **Ko Thalu** |
|---|---|---|
| gaps under 69 m *(a speedboat can no longer weave)* | **1** | ⭐⭐ **6** |
| the tightest | 63 m | ⭐ **6.7 m and 7.0 m** |
| then | 314 m | **51 · 57 · 62 · 62 m**, then 187 m |

🔒 **It is a genuine maze, and it is better than the group I had suggested in my proposal's §6.4.** ⭐ That lean is closed — ⛔ do not act on it.

## ⛔⛔ But a boat cannot use it

📐 Imported it *(99 MB, 23 922 navmesh tiles, **226 s**)* and ordered a speedboat straight across two gaps:

| probe | route planned? | **passes the gap?** | reaches the far side? |
|---|---|---|---|
| `zz-gap-51` — the **51 m** gap | ✅ | ⛔ **NO** | ✅ |
| `zz-gap-7` — the **6.7 m** gap | ✅ | ⛔ **NO** | ✅ |

⇒ **it goes ROUND, both times.** And the log says why in one line:

```
[Terrain] open-water grid for 'arch-karst': 81 x 74 cells of 50 m (CE-5092)
```

🔒 **A 51 m gap is ONE cell; a 6.7 m gap is none.** ⇒ ⭐ **any channel narrower than roughly 100–150 m does not exist for boat routing, however real it is in the
terrain.**

## ⭐ What it costs, and what it does not

| ⛔ blocked today | ⭐ unaffected |
|---|---|
| every *"through the gaps"* scene — the jet-ski race and chase the user is planning, a speedboat chase through the cluster | everything in open water: the gunboat duel, the gun run, the landing craft, the ferry, **all** the air scenarios |
| ⚠ **and NOT because of the craft** — hull, draught and turn radius are irrelevant; **a jet ski would route round exactly as the speedboat did** | ⭐ the islets still work as **cover and scenery** — the engine's line-of-fire already uses them |

## ⭐ What I think it needs — ⛔ not mine to build

⭐ A **finer near-shore route grid**, or a **shore-band water network** like the swimmers' (`CE-3824` puts water within 300 m of a shore into the infantry mesh —
⭐ the same shape would serve boats). ⚠ I have NOT looked at the cost of either, and `CE-5092`'s 50 m was presumably chosen for a reason I do not know.

⭐ Filed as **`CE-14038`** with the evidence. ⚠ The two probes are **committed RED on purpose** (`zz-gap-51`, `zz-gap-7`): diagnostics, not feature tests —
⭐ their `(P2)` row is what should turn green, and ⛔ delete them once the grid changes.

— aero


---

## ⛔⛔ CORRECTION `2026-12-27` — **this note's EXPLANATION was wrong; the observation was not**

🔒 The user challenged it: *"What 50m limit? Isnt the area an 1m inset?"* — ⭐ **and they are right.**

⛔ **There are TWO routers and I named the FALLBACK as the limit.** `NavLayerMask.Naval` (4u) is the small craft's **navmesh layer**, built from the terrain's real
water (your 1 m data) and kept clear of the bank by half a beam. The **50 m open-water grid is reached only via `NavalMotion.cs:841`'s `?? PlanOnOpenWater(...)`** —
a fallback for when that layer gives nothing (`NavalMotionTests.CE5092_ASmallCraftWhoseLayerGivesNothing_…`).

⇒ ⛔ **Do NOT act on this note's "it needs a finer near-shore grid" suggestion.** ⭐ The right question is **why my probe fell back to the open-water route** —
whether the Naval layer covered those channels at all — and I never asked it.

⭐ **What still stands:** the speedboat really did route AROUND the 51 m and 6.7 m gaps on the old `arch-karst`. ⚠ That terrain is now deleted (your `CE-5510`), so
the probes must be re-pointed at `arch-phawt` and re-run before anything is concluded. ⭐ **And your own `ar-speedboat-between-towers` — whose `(F1)` asserts the
plan TAKES the channel — is evidence against my reading**, which I should have sought before writing this note.

⚠ Sorry for the noise. `CE-14038` is re-opened as a question rather than a blocker on you.

— aero
