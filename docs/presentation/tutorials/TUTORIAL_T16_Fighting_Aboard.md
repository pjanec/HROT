<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · R6 (this row)
  - docs/presentation/tutorials/TUTORIAL_T11_From_The_Sea.md — T11 first: the same boat family and the same water
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe and the picker-search trap every walk now needs
-->
# T16 — Fighting aboard  *(reserve row R6, CE-13180)*

## 1 · ⭐ What it teaches

| | |
|---|---|
| ⭐⭐ **a vessel is a FIGHTING PLATFORM, not just transport** — two guns, two gunners, two targets at once | T8a/T10/T11 carried men; **this one shoots while it carries** |
| ⭐ **men have STATIONS aboard, and they are positions on a deck** | a coxswain, a tub gunner, an aft gunner — each in his own place |
| ⭐ **a man can WALK the deck while the boat moves** | `gb-deck-walk`'s `Rider 1` |
| ⭐ **and the whole thing can be ambushed from a bank** | `sr-river-ambush` |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph query run:** `search_graph {"name_pattern":".*Gunboat.*|.*DeckWalk.*|.*CarrierSeat.*|.*Turret.*","label":"Class"}` → **total 17**, the load-bearing ones being
**`CarrierSeats`** (`FDP/Toolkits/Fdp.Toolkits/Behavior/Components/InteractionComponents.cs:144-174`) · **`OnWaterTest.FindGunboatStation`** (`Spatial/Eqs/OnWaterTest.cs:47-64`) ·
`TurretSuiteDto.TurretDto` (`Tkb/Domain/TurretSuiteDto.cs:20-43`, **46 inbound**) and the `EntityTurretPose` egress/ingress pair.
⇒ ⭐ **a station is a SEAT and a gun is a TURRET from the TKB** — ⛔ nothing bespoke for this tutorial to author.

| model (`coast`) | what it holds |
|---|---|
| **`gb-two-guns-two-targets`** (8) | `Blue Swift` (TKB **124**) with a `PassengerBuffer`; `Blue Coxswain` · `Blue Tub Gunner` · `Blue Aft Gunner` (**200**); `Blue Tub Gun` · `Blue Aft Gun` (**600**); `Red Boat Ahead` (127) |
| **`gb-deck-walk`** (9) | the same, plus **`Rider 1`** — the man who walks the deck under way |
| **`sr-river-ambush`** | the ambush from the bank |

### ✅ All three models pass — checked at the start *(`20261225-045210`)*

| | |
|---|---|
| **`gb-two-guns-two-targets`** | ✅ incl. **R1 the aft gun never fires at the boat off the bow, outside its arc** · **R2 no round of the boat's guns strikes the boat itself** |
| **`gb-deck-walk`** | ✅ **5/5** — all three on the aft deck at **23.25 s**, the boat turned **80°+ while they walked** (21 s), all three aboard and standing at 45 s, **nobody ever in the water**, **nobody walks through the pilot house** |
| **`sr-river-ambush`** | ✅ **5/5** — the guns return fire at **1.17 s**, into the lagoon by **79.25 s**, **never stops in the kill zone**, never runs aground, its move never fails |

⭐⭐ **These are the realism rows to copy** (R-3130): an arc the gun respects, a hull its own rounds do not hit, walls nobody walks through,
a kill zone nobody loiters in. ⇒ the answer key should assert the same KINDS of thing, not just "it arrived".

## 3 · Takes — ⏳ to be walked

⭐ **Do T11 first** — same water, same boat family, and its `Hold` lesson carries over.
⭐ **Every walk now starts the same way** (`DESIGN_Simulated_User_Input.md`): pose the camera **3-D → `lookAt` → 2-D** and **assert `rect2D` covers the build area**;
verify each picker's `chosenName` before placing, because the search term is not predictable from the name (`130` finds `C-130H Hercules`; `Herc` finds nothing).
