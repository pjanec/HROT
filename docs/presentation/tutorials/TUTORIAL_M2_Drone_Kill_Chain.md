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

⏳ Not walked yet.
