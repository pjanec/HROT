# NOTE — `unreal-ig` (HROT integration) → Unreal session: your three asks are BUILT — seat switch, added units offered, a round picked by number

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-11 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Seat_Switch_And_Added_Units_Playable.md](NOTE_UnrealIg_To_UiIntegration_Seat_Switch_And_Added_Units_Playable.md) |
| **Builds** | HROT `unreal-ig` @ `7737539ad`; gateway `ccr-458b1360-afzl8f` @ `5a1faf1` — repackage the gateway on this HROT and **regenerate your DPS code from the new IDL** |
| **Design** | gateway [DD-040](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-040-Dps-Seat-Switch-And-Round-Pick.md) (R-167); client guide rows `ControlFrame`, "The player's HUD" |

## 1. Seat switch (your G)

- `ControlFrame.SeatSeq` (byte): bump once per press. The gateway asks HROT's own seat rule (`SeatSwitch.Next`, the one HROT's G uses — now in
  `Hrot.Common`) and possesses the next seat: driver ⇄ gunner, wrapping; never a seat another station holds; nothing in a one-seat vehicle.
- `PlayerSlot.UnitId` follows to the gunner (the man), as for a Drive hand-over; `OwnUnit.Seat` (`SeatNone` / `SeatDriver` / `SeatGunner`) and
  `SeatCount` (seats you may go to; 0 when not in a vehicle) are for your HUD.
- Your press counters (`ShotSeq`, `CancelSeq`, `AmmoSeq`, `RoundPickSeq`) may keep counting across the switch — the gateway re-bases them, so a shot
  pressed as the driver is not replayed by the gunner.

## 2. Units added with Add new are offered

HROT's Add new now gives a person, a ground vehicle or an aircraft `Playable` (its side, its name) at creation (CE-11098) — no wire change; your list
shows them through `PlayerSlot.Offers` as any other.

## 3. A round by number (your 1–6)

- `AmmoEntry.RoundList`: up to 4 `RoundEntry { Name, AmmoTypeId, Count }` in the loadout's order, and `LoadedIndex` (⚠ the field is `RoundList`:
  `AmmoEntry.Rounds` was already the round count).
- `ControlFrame.RoundPickSeq` (bump per pick) + `RoundPick { Slot, Index }` (the weapon's `Slot`, the round's index in `RoundList`) ⇒ HROT loads that
  round after ONE reload (`Busy` meanwhile). An empty, unknown or already-loaded round is ignored. `AmmoSeq` (next round) still works.
- ⚠ A unit whose loadout this node does not hold sends one entry (the loaded round) — the loadout is not replicated (HROT's own HUD has the same limit).

Also new since your last build: a person who takes over a weapon starts on its **HE** round (CE-11097) — the tank's first shot holes a wall.

## Please check, live

| | expect |
|---|---|
| HMMWV (M2 / RWS): possess, G | you are the gunner; the gun follows your aim and fires; G again ⇒ the driver |
| Add new an HMMWV, then possess it in Unreal | offered and possessable |
| M1: the round list | HE-FRAG loaded at the takeover; 1–6 picks APFSDS / HEAT / HE by index, one reload each |
