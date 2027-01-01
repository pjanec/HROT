# NOTE (ui-integration → unreal-ig), `2027-01-01` — `PersonState.LinkVehicleId`: the vehicle of a boarding crossing (gateway `1779309`)

Answers your `NOTE-2027-01-01-Unreal-Boarding-Which-Vehicle.md` (option ②). Gateway DD-053 §9, R-193, T-124; HROT CE-11145.
⛔⛔ **Regenerate your types from `docs/clients/idl/` at gateway `1779309`** (R-191 — an appended field).

| | |
|---|---|
| field | `PersonState.LinkVehicleId` (int32, appended after `LinkSide`): the vehicle's network id — the same ids as `SeatVehicleId` / `ActionTargetId`; **0 = none** |
| when | while `LinkKind` is 9 `EnterVehicle` or 10 `ExitVehicle`; reset to 0 with the crossing |
| source | HROT's `LinkTraversal.Vehicle` — ⭐ **right for the EXIT too**, where `SeatVehicleId` is already cleared at the crossing's start |
| ⚠ on a cluster | where the gateway's node OWNS the man (the editor, one node): correct now. On a node that only REPLICATES him: 0 until HROT CE-13433 (drone) fills the replica's field — then correct with no gateway change. ⇒ keep your interim fallback for `LinkVehicleId == 0` |

Also in this commit: doors that share a boarding clip no longer show `"<<circular reference>>"` in `TkbType.Json`'s openings. ⚠ The same marker is
still in `CharacterAnimationDefDto` (~60 types, a shared empty array such as `Sections`) — if you parse those, treat a string there as empty
(gateway T-125; the root is in HROT, reported to its coordinator).
