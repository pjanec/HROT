<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: §0 the answer keys and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12-25) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · R6 (this row)
  - docs/presentation/tutorials/TUTORIAL_T11_From_The_Sea.md — T11 first: the same boat family and the same water
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe and the picker-search trap every walk now needs
-->
# T16 — Fighting aboard  *(reserve row R6, CE-13180)*

## 0 · The answer keys and the final takes — walked `2027-01-02`, through the UI only

On `coast`, golden recorded: `tut-16-fighting-aboard` ⭐ **PASS 9 / 9** · `tut-16b-river-ambush` ⭐ **PASS 6 / 6**

### A. Two guns, and a man on the deck — `tut-16-fighting-aboard`

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 16.1 | 🖥 | **coast** ▸ Friendly **Swift boat (PCF)**, dragged east at (900, 350); Hostile **Speedboat** ahead to port (1300, 480) and one astern (500, 300) | A gunboat, with her crew and two guns. An enemy ahead. Another behind. |
| 16.2 | 🖥 | *Unit ▸ Name*: *Blue Tub Gun*, *Blue Aft Gun* and the boats | Two guns. Two names. |
| 16.3 | 🖥 | zoom in; *Add Entity* over open water ▸ **Rifleman** ▸ a **click** on her foredeck | Click on the deck, and he stands on the deck. |
| 16.4 | 🖥 | the boat ▸ **Move to location**, 300 m east, *Speed* 4 ▸ **Apply** | She just drives. |
| 16.5 | 🖥 | the man ▸ **Wait** 0.2 min ▸ **Move to location** ▸ *On* the boat ▸ *Location* −4.6, 0.8, 1.0, *Speed* 1.4 ▸ **Apply** | On the boat: now it is a place on her deck, wherever she is. |
| 16.6 | 🎬 | Preview: both guns open up within a second | Nobody told them whom. Each takes what its gun can reach. |
| 16.7 | 🎬 | the man walks aft along the side deck | And he walks past the pilot house, while she fights. |

### B. Up the river — `tut-16b-river-ambush`

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 16.8 | 🖥 | **coast** ▸ Friendly **Swift boat (PCF)** off the river mouth (480, 580); Hostile **Insurgent** ×2 on the west bank (445, 725), (447, 755), dragged east ▸ each **Hold** ▸ **Apply** | Two men on the bank, where the river is narrow. |
| 16.9 | 🖥 | the boat ▸ **Move to location** ▸ the lagoon (725, 770), *Arrival radius* 10 ▸ **Apply** | One order: up the river. |
| 16.10 | 🎬 | Preview: her guns answer, she keeps going | She does not stop to fight. She drives through. |

**Weak spots — shown, not hidden:** a **drag** on a deck puts the man where the drag ENDS up in the water past the bow: on a deck, click. An ordinary speedboat sinks after about six rounds, so the double fight is short. Giving each gun an order of its own was not tried: the crew chose.

**Editor gaps found:** none to fix. ⭐ *Combat posture* (a behaviour, not an order) lists 23 fields: it is the technical author's form ([Mission Plan Editor](../../UX/DESIGN_Mission_Plan_Editor.md) Q1); the lesson uses **Hold**.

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

## 3 · Takes — ⭐ **walked `2026-12-25`, UI only** *(the platform; the two-target engagement next)*

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 16.1 | ✅ | **New scenario** on **`coast`** | the default 2-D view already covers the water here — ⛔ unlike `airfield` |
| 16.2 | ✅ | **Place the gunboat** — *Add Entity ▸ Friendly… ▸* **`Swift boat (PCF)`** | at (300, 600) ⭐⭐ **it arrives FULLY CREWED from the TKB**: three riflemen and **two `M2 HMG`** (TKB 600) ⇒ *the tutorial's whole claim — a vessel that fights — is made by the catalogue, not by the author* |
| 16.3 | ✅ | **Place a target** — *Hostile… ▸* `Speedboat` | at (300, 450), ahead of the bow |
| 16.4 | ⏳ | give each gun its own target, and watch the arcs | the models' realism rows are the key's shape (§2) |
| 16.5 | ⏳ | a man walks the deck under way | `gb-deck-walk` |

⭐ **Saved as `tut-16-fighting-aboard`** (7 entities) — `scenarios/tutorials/tut-16-fighting-aboard/`.

### ⚠ A third name trap — and the guard that caught it

📐 Searching `Swift` offered **`Swift boat (PCF)`**, and the harness **refused to place** because `chosenName` did not equal what the take asked for.
⇒ ⭐⭐ **that guard has now caught three different mistakes** (a Scenario Macro for *Recon*, the wrong Black Hawk variant, this) — ⛔ a walk that trusts the
picker's top hit will silently build the wrong scenario. ⭐ The names are not guessable: `Swift boat (PCF)` · `C-130H Hercules` (found by `130`, not `Herc`) · `UH-60A Black Hawk (doors off)`.

## 4 · Notes

⭐ **Do T11 first** — same water, same boat family, and its `Hold` lesson carries over.
⭐ **Every walk now starts the same way** (`DESIGN_Simulated_User_Input.md`): pose the camera **3-D → `lookAt` → 2-D** and **assert `rect2D` covers the build area**;
verify each picker's `chosenName` before placing, because the search term is not predictable from the name (`130` finds `C-130H Hercules`; `Herc` finds nothing).
