<!--STATUS
state: LIVE — dispatched to the ui lane
updated: 2026-11-28
current-answer: the whole file
related-designs:
  - ../../designs/devices/DESIGN_Simulated_Devices.md — OWNS this: §3.10b (SD-S5e Equip — D-172–D-184, the class + sequence diagrams, the mockup table), §3.10a (SD-S5d device looks — D-181 promotes the LYING form)
  - ../../UX/DESIGN_Details_Forms.md — OWNS the Details forms and FormList (the Kit list, the type add, the new Device form join it)
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the one type picker (the Devices group, the placement tool)
-->

# HANDOFF — coordinator → ui: EQUIP — give a unit a device, link it, stack it, place it loose (SD-S5e, ui half)

**Dispatched at:** the `coordinator` commit that adds this file. ⛔ **Your scope is FROZEN at that commit** — later documents are FYI only; a later document
that invalidates an item ⇒ STOP that item and report it. Merge `coordinator` first.

⚠ **The backend half is being built on `coordinator` now** (the `DeviceEquip` API, *Take* for any portable item, the device types in the Add Entity palette).
⇒ **Start with what needs no API** (the mockup-faithful layouts, `FormList`'s type add, the Devices group in the picker, the lying form) and **merge `coordinator`
again when its "SD-S5e backend" commit lands** — its report and the design's *"S5e backend AS BUILT"* paragraph in §3.10b name the exact signatures. Build the
forms against THAT API; ⛔ never a second write path (no direct component writes from a form — Details forms §2.3).

🔒 User, `2026-11-28`: *"how I as a user of HROT editor activate a device on my screen?"* → *"yes design it first … with mockups"* · *"maybe we can extend the 'Add
Entity' in the map context menu also to add a device to the scene as standalone object ready to be picked up. And the device needs some kind of editing the
stacking to and linking with other device"* · *"do the backend part yourself, write ui handoff"*.

## 1. Goal

A scenario author (Author hat) — or an instructor live (Instructor hat) — gives a unit a device, links devices, stacks them, assigns what a drone station or a
console controls, and places a device loose on the ground, all from the editor UI; the result saves and reloads exactly as the hand-authored device scenarios do.

## 2. Design basis — build THIS

[`DESIGN_Simulated_Devices.md`](../../designs/devices/DESIGN_Simulated_Devices.md) **§3.10b** and its mockups
[`mockups/devices-equip.svg`](../../designs/devices/mockups/devices-equip.svg) (generator `scripts/gen-devices-equip-mockup.py`), panels **27–31**:

| decision | your part |
|---|---|
| D-173 | three ways in, ONE action: ① Details ▸ **Unit** form ▸ new list **Kit** (rows: kit seat · icon · name · *Take away*; *Equip…*; footer *N of 4 kit stations free*) — panel 28; ② Details ▸ **Crew & cargo** ▸ a device station row ▸ *Mount device…*; ③ the map's right-click on a person ▸ **Equip ▸** device types, greyed with the reason when the kit is full — panel 27 |
| D-174 / D-179 | `FormList` grows a TYPE add (`AddType(world, unit, type)` + a filter) — *Add* opens the ONE type picker instead of a map pick; the picker shows the **Devices** group (the device types join the Add Entity palette — the backend drops `HiddenFromPalette`), panel 29 |
| D-175 / D-182 / D-183 | a new Details form **Device** (`Requires DeviceInfo`; opened by a Kit row or by selecting a loose device): *Type*, *Where* (read-only) · **Link**: *Sends to* / *Sends to (2)* combos (the scenario's devices by name + carrier), *Receives from* read-only · **Stacking**: *Stacked on* (only devices with a free stacking station that accepts this one), *Carries* + *Take off* · **Controls**: pick fields narrowed by the type — panel 30 |
| D-176 | Author hat ⇒ authoring (saved); Instructor hat live ⇒ issuing; ⛔ read-only in replay (Details forms §2.4) |
| D-177 | a device tile is its coloured glyph until the device looks exist (then the atlas picture via `scripts/thumbnails.py`) |
| D-179 / D-181 | a device placed LOOSE from Add Entity ▸ Devices lands on the ground — panel 31; ⭐ **the LYING form of SD-S5d** (D-165 ⑤ promoted by D-181): a loose device is drawn lying where it is, with its own kit — if you have not yet built SD-S5d (`HANDOFF_Coordinator_To_Ui_Device_Looks.md`), build the lying form WITH it; until then its map symbol |

## 3. What exists (measured `2026-11-28`)

| | where |
|---|---|
| the Details forms, `FormDecl` / `FormList` (*Aboard*: *Board…* · *Take off*; *Knows about*) | `FDP/Engine/Fdp.Presentation/ImGui/Forms/FormDecl.cs:209`, `Hrot/Engine/Hrot.Presentation/Forms/HrotForms.cs:318-340` |
| the map's right-click actions (*Embark…* with a map pick, *Possess (FPS)*) | `Hrot/Engine/Hrot.Presentation/ScenarioEditor/Map/MenuOrders.cs:97-134` |
| the one type picker (the gallery) and the placement tool | `DESIGN_Add_Entity_Picker.md` §2f–§2j |
| the device types 640 rangefinder · 641 binoculars · 642 drone station · 643 designator (`Gen.Device`), their icons and colours | `NedTkbCatalog.RegisterDevices`; `PossessionStation.SourceLook` (the device glyphs / colours the HUD label uses) |
| the authored links: `DeviceLinks` (Peer0 / Peer1), `ControlledEntities` (Entity0–3) — `EntityLink`s | `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/` (S5b, S2c) |
| a device in a man's kit = a passenger of kit seats 4–7; a device stacked = a passenger of a device's stacking station | the device scenarios (`scripts/gen-devices-scenarios.py`) |

## 4. Fences

- ⛔ No change to the device components, the device tick, the device behaviours, `OperatorUse` or the creation path — the coordinator lane owns them (the backend half).
- ⛔ A form never writes a component directly — every action calls the `DeviceEquip` API (the backend's report names it).
- ⭐ R-4143 / R-4146: the mockups exist — build to them and check fidelity yourself (render, compare, fix).

## 5. Acceptance

1. Frame rails per panel 27–31 under `xvfb-run -a` (a skip is not a pass), measured at the mockup's anchors.
2. Rails: the Kit list fills from the API; *Equip…* opens the picker on Devices and a pick equips; *kit full* shows the reason; *Take away*; *Mount device…*; the Device form's combos list only devices, *Stacked on* only stackable hosts, *Controls* only the type's controllable kind; read-only in replay; a non-owner commit goes through the edit framework.
3. **`dv-equip-roundtrip`** (the editor tier): equip a rifleman with binoculars and a rangefinder through the UI, link the rangefinder to the binoculars, Save, reload ⇒ both in his kit seats, the link resolved, and `dv-linked-target`'s rows hold on the reloaded scene.
4. 0 B per steady frame for the Kit list and the Device form.
5. Red-prove one rail with a compiling mutation.

## 6. Report

The gate table (exact command · pass / fail / skip, reds confirmed pre-existing at your base sha), the render + side-by-side paths (scratchpad, never git), an
"SD-S5e ui AS BUILT" paragraph in §3.10b of the design (and SD-S5d's in §3.10a if you build the lying form there), the ids you allocated (none expected).
