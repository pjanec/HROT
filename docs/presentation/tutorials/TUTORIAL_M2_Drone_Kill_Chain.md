<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 (the editor questions, measured) — §2 the takes is not written yet
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §3.6 is M2's outline; §1 says what "done" means
  - docs/DESIGN_FPV_Drone.md — §5f the fibre-optic share
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-13172 (this walk), CE-18024 (the gap it found)
-->
# M2 — The drone kill chain *(CE-13172, queue B2)*

**Stage:** `front-line`. **Models, all GREEN at the start of this walk** (`2026-12-24`, each by name):
`front-seen-then-struck` 5/5 · `front-recon-orbit` 10/10 · `front-team-post` 4/4 · `front-radio-vs-jammer` 3/3 · `front-fibre-vs-jammer` 3/3.
⇒ ⭐ the kill chain itself is proven — the HQ tasks the team at **41 s**, the strike reaches the mortar at **72 s**; a radio drone is jammed
and comes down short, a fibre drone flies through the 300 m ring and bursts at **15.75 s**. **This walk builds it in the editor.**

## 1 · The three editor questions, measured BEFORE clicking

| # | question | the answer, and where it was read |
|---|---|---|
| ① | **where is the post's drone stock set?** | 🔴 **NOWHERE IN THE EDITOR.** A stock is a property of the **TKB TYPE** (`DroneStockDto`, applied by `DroneStockTkbTranslator`, `TkbTranslatorSet.cs:100`) — `Truck_DroneLauncher` carries 6 FPVs and `Heli_UH60_DroneCarrier` 4, asserted in `NedTkbBuilderCombatTests.cs:1192-1199`. ⛔ **No form field, no list, nothing in `Hrot.Presentation/Forms` mentions `DroneStock`**, and the model `front-team-post` stores none on its post — the component is written only by behaviours at run time (`DroneStrikeGroups`, `SwarmDefendAreaBehavior`). ⇒ **CE-18024**, and the walk works round it |
| ② | **where is the fibre share set?** | ✅ **A WORLD setting, with a slider.** `FormField { Label = "Fibre-optic drones (%)", Section = "Drones", Attribute = "World.FibreOpticShare", Slider, 0..1 }` (`HrotForms.cs:1005`). ⚠ **An absent component reads 100 %** — every drone is fibre-guided and no jammer can touch one; `0` makes every drone radio-guided. 📐 That single header value is the ONLY difference between the two models: `front-radio-vs-jammer` sets `World.FibreOpticShare.Share = 0`, `front-fibre-vs-jammer` sets nothing. ⛔ It is **not** a drone property — both models' drones are the same type, **TKB 403** |
| ③ | **how is a jammer given to a man?** | ✅ **As a DEVICE.** *Hand jammer* is **TKB 652** (`family Device`, folder `Devices`), equipped through the unit form's device list — *Equip…* → the Devices group → `DeviceEquip.Equip` (`HrotForms.cs:377-384`). ⚠ The list is shown only when the man's type has free kit seats (`HasDeviceStations` → `DeviceEquip.FreeKitSeats > 0`), so a type with none offers no way in. ⛔ **Not** the same thing as the model's jammer, which is a VEHICLE: **TKB 113, "HMMWV (drone jammer)"**, with a 400 m bubble |

⭐ **What this already tells the tutorial:** the fibre/radio distinction a person must learn is **one world slider**, not a drone setting —
and it defaults to the unjammable end, which is the surprising half.

## 2 · The takes

| # | | what a person does | why | measured |
|---|---|---|---|---|
| 2.1 | 🖥 | **File ▸ New Scenario** ▸ terrain **front-line** ▸ name it `tut-m2-kill-chain` | the stage | ✅ |
| 2.2 | 🖥 | right-click open ground ▸ *Add Entity ▸ Friendly…* ▸ **Drone team post** ▸ *Place on map* ▸ click | the post the drones fly from | ✅ 1088, TKB 8828 — ⭐ **it arrives WITH its stock: `DroneStock {403 ×6, 407 ×2}`** (6 FPV + 2 recon), from the TYPE (CE-18024: there is no editor field for it) |
| 2.3 | 🖥 | the same, **Recon drone** | the eyes | ✅ 1089, TKB 407 |
| 2.4 | 🖥 | *Add Entity ▸ **Hostile**… ▸ **60 mm mortar*** ▸ place in the watched area | what the chain kills | ✅ 1086 |
| 2.5 | 🖥 | *Add Entity ▸ Hostile… ▸ **Rifleman*** ▸ place near it | the man who will carry the jammer | ✅ 1087 |

| 2.6 | 🖥 | select the **recon drone** ▸ *Orders ▸ Add task ▸ **Drone recon*** ▸ expand it ▸ *Pick on the map* ▸ click the mortar's area | the eyes get an area to watch | ✅ `DroneRecon {Location: [3100, 2600]}` — ⭐ leave *RadiusM* and *HeightAgl* at **0**: the behaviour documents `0 = 150 m` and `0 = 80 m` (`DroneReconBehavior.cs:286-289`) |
| 2.7 | 🖥 | select the **post** ▸ *Add task ▸ **Strike*** ▸ expand ▸ *Pick on the map* ▸ the same area | the post strikes what the eyes found | ✅ `Order.Strike {Location: [3100, 2600], Method: FireForEffect}`. ⚠ the post offers only *Strike · Drone launch swarm · Wait* — **`SupportCommand` is an HQ's behaviour, not the post's** |
| 2.8 | 🖥 | click **empty ground** to deselect ▸ the **Scenario** tab ▸ drag ***Fibre-optic drones (%)*** to 0 | every drone radio-guided, so the jammer matters | ✅ `World.FibreOpticShare.Share = 0`. ⭐ **This one slider is the whole fibre/radio lesson** — and its default is 100 %, i.e. no drone is jammable |

## 3 · ⭐⭐ What the run taught — **and it is the tutorial's best lesson**

📐 **Measured**: with the fibre share at **0**, the post's OWN recon drone flies out, reaches **(2722, 2350)**, and there its behaviour
goes dead (`BehaviorState.ActiveBehaviorHash` 1925791808 → **0**) and it drops from 27 m to the ground and stays.
⭐⭐ **Why: the Red jammer sits at (3050, 2560) with a 400 m bubble, and the drone stopped 389 m from it.** ⇒ **it flew into the bubble,
lost its link and came down** — exactly what `front-radio-vs-jammer` asserts, seen from the losing side.

⛔ **I nearly filed this as a defect.** The row I first wrote (*"the recon reaches the area it was given"*) FAILED, and the honest reading
is not *"the drone is broken"* but *"the area you gave it is inside an enemy jammer, and you set every drone radio-guided"*.
⇒ ⭐ **the key now asserts the REAL behaviour** (R-3130: realism, not the ending I expected), and the tutorial teaches the pair:
**0 % ⇒ your own eyes die to the jammer · 100 % (the default) ⇒ they fly on.**

✅ **`scripts/scenario-regression.sh tut-m2-kill-chain` — 5 of 5** (`20261224-163607`).

### ⚠ Six traps this walk hit, all worth a person's time

| | |
|---|---|
| 🔴 **The picker's search is FUZZY — it will cheerfully choose something else.** Typing `Recon` chose a **Scenario Macro**, and *Place on map* spawned **a whole training course** (8 entities: Course, Procedure order, Hits per enemy…). ⭐ Undone with **Edit ▸ Undo**, which removed all 8 cleanly. ⇒ **read what is CHOSEN before placing** — the name is right there in the dialog | |
| 🔴 **A failed picker leaves a mode ARMED, and then no right-click opens any map menu at all.** Nothing on screen says so; it just stops responding. ⭐ **Escape** clears it | |
| ⚠ **Clicking off the terrain does nothing, silently.** On `front-line` a right-click at (400, 400) gives no menu — the ground is around the map's centre (~2850, 2430). ⭐ If the map menu will not open, suspect the SPOT before the editor | |
| 🔴 **UNDO DID NOT STICK.** A 31-man platoon placed by mistake, then *Edit ▸ Undo* — the map showed 7 entities again, ⛔ but it came back as *"Infantry Platoon 2"* and was **SAVED** (38 entities). ⇒ **do not trust undo to keep a scenario clean**; check the saved file, and rebuild if it is wrong | |
| ⚠ **A task row TOGGLES.** Clicking its body when it is already open CLOSES it, and then *Pick on the map* is not there. ⭐ Look before clicking | |
| ⚠ **A check may only name a unit the SCENARIO HAS.** The strike drones are created at run time from the post's stock, and naming one gives *"no unit named … in tut-m2-kill-chain · the checks name what this scenario does not have"* — the run stops at 0 steps. ⭐ Judge a launched drone by its EFFECT instead | |
| ⚠ **The Scenario form appears only with NOTHING selected** — and neither *Escape* nor the selection API clears the selection. ⭐ What does: **a click on empty ground**, the way a person deselects | |
