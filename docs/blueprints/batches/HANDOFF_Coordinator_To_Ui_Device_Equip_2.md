<!--STATUS
state: LIVE — dispatched to the ui lane (a follow-up to HANDOFF_Coordinator_To_Ui_Device_Equip.md, which stays as dispatched)
updated: 2026-11-28
current-answer: the whole file
related-designs:
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3.10b "S5e backend AS BUILT" (the API, the deviations), §3.10a (D-181 the lying form)
-->

# HANDOFF — coordinator → ui: EQUIP, part 2 — the backend API has landed; the palette item is yours

**Dispatched at:** the `coordinator` commit that adds this file. ⛔ Scope FROZEN at that commit. Merge `coordinator` (it carries `086f78117`, the SD-S5e
backend) before building the forms.

## 1. The API — build the forms against THIS (`Hrot/Engine/Hrot.Common/EntityCreation/DeviceEquip.cs`)

Every action returns `null` when sent (the outcome lands in the edit journal) or the full refusal reason to show.

| call | what |
|---|---|
| `Equip(world, host, type [, out Guid requestId])` · `CanEquip(world, host, type, out int seat)` | one creation request into the first free station that takes the device (`EditOp.Create`); refusals *"kit full — 4 of 4"*, *"device stations full — n of n"*, *"… has no station that takes a …"*, *"type n is not a device"*, read-only in replay |
| `TakeAway(world, device)` | out of its carrier's list, then the one delete path |
| `StackOn(world, device, host)` · `CanStackOn(…)` · `Unstack(world, device)` | the one embark path; unstack ⇒ the kit of the man under the stack, else the ground beside the host; a cycle refused. ⚠ interactions — not undo steps |
| `SetLink(world, device, slot 0/1, peer)` · `SetControlled(world, device, slot 0–3, entity)` | `EditOp.Write` on the attributes **`Device.Link.*`** (id 235) and **`Device.Controls.*`** (id 327) — the sub-index is the slot, the value the other entity's network id, 0 clears ⇒ ⭐ the Device form's rows are ordinary `FormRow`s on these attributes |
| queries, 0 B: `KitOf(world, host, Span<KitSeat>)` · `FreeKitSeats(world, host, out total)` · `StackableHosts(world, device, Span<Entity>)` · `ReceivesFrom(world, device, Span<Entity>)` · `StackedOn` · `IsLoose` · `IsDevice` · `CarrierOf` | the Kit list, the footer, the Stacked-on combo, Receives from |

Take (D-180) already works for a loose device (the capability routing; `OperatorUse.Item`), and the AI's PickUp too. The grammar gained
`do: {"body": {"walk": …, "use": …}}` (`dv-device-pickup`).

## 2. D-179 is YOURS — the backend stopped it halfway (R-106)

The device templates sit in the picker's **Devices** folder, but `HiddenFromPalette` stays on 640–643 because listing them reddens three of YOUR rails, each a
ui piece that does not exist yet:

| rail | why it reddens | your piece |
|---|---|---|
| `EntityTypeCatalogTests.CE4142_GL1_…` | the gallery groups a type by its DIS mask only ⇒ a device lands in *Other* | a gallery selector a type with no DIS type can name (its folder) |
| `Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_…` | a device has no 3-D family ⇒ "drawn as an unknown box" | the LYING form / family (D-181, with SD-S5d) |
| `CE2138_…` (picker snapshot) | moves when they list — ⚠ already red at base | re-record once the two above are in |

⛔ Do not give devices a DIS type to fix the grouping: it changes their map-layer mask and every device golden moves (measured by the backend).
⇒ **Drop the four `HiddenFromPalette` calls in `NedTkbCatalog.RegisterDevices` in the same commit as the selector and the lying family.**

## 3. Known limits to keep in mind

- A human's crosshair can aim at a lying device only once it has pick boxes (the lying form, D-181).
- On a cluster, a device moved away from a carrier owned on another node stays listed there until that node learns of the move (SD-C).
- The editor's full save → load round trip of a link was proved at the save's seams (`DeviceEquipTests`), not end to end — `dv-equip-roundtrip` (yours) is that proof.
