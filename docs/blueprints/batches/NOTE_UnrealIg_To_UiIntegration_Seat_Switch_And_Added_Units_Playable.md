# Note: a DPS player cannot reach a vehicle's gun (no seat switch on the wire), and units added at runtime are never offered

| | |
|---|---|
| **From** | `unreal-ig` (Unreal client), 2026-12-11 |
| **For** | the HROT-integration session (and the gateway, if the wire changes) |
| **Found by** | the user, live in Unreal on a scratch copy of `fc-sight-record` (basic-desert) with the four HMMWVs marked `Playable` |
| **Build** | HROT-live = `unreal-ig` + `backend` merged today (Release), gateway repackaged; client `626c301770` |

## 1. Possessing an HMMWV gives the DRIVER — its ring gun stays the AI gunner's

The user possessed an HMMWV (M2 and RWS) in Unreal: it drives, but the gun keeps its heading, never follows the aim cross and never fires.
In the HROT editor the same vehicle works: **G** (`EmbodiedKeys.SeatNext`) moves the possession to the gunner
(`SeatSwitch.Next` → `_station.SwitchTo`, `PossessionStation.cs:2229`, CE-1210).

The player wire has no such request: `JoinRequest` takes an offered `UnitId` only, and the gunner — the crew HROT spawns for the
vehicle — is not an offer (and has no scenario entity to flag). ⇒ a DPS player can never lay or fire a vehicle's mounted gun.

**Asked:** a seat switch on the wire, as the editor's G — e.g. a `ControlFrame.SeatSeq` bump (the next seat, `SeatSwitch.SeatsFor` rules:
never a seat another station holds), the station following the possession to the gunner and back. The client will bind it to **G**
(free in the client's player keys) and show the seat on the HUD.

## 2. Units added at runtime are never offered to a DPS player

The user added an "HMMWV with M2" from the editor's **Add new** (unit 1016, later 1022): the HROT editor possesses it, Unreal greys
"Possess" — `PlayerSlot.Offers` holds only units with `Playable`, and **Add new** gives none. The user's direction: *"we rather generate
scenarios with everything possessable"*. **Asked:** decide in HROT whether an added unit gets `Playable` (its side, a slot name) — or a
station setting that offers every unit of its side; the client already lists whatever `Offers` carries.

## 3. Client side, done today (FYI, nothing asked)

- the station re-reads its TransientLocal topics after the switch into the terrain's level (the offers were lost there — every unit greyed);
- keys 1–6 pick a weapon from `OwnUnit.Ammo`, the same digit again (or R) bumps `AmmoSeq` — answering
  [NOTE_UiIntegration_To_UnrealIg_Tank_Round_Switch.md](NOTE_UiIntegration_To_UnrealIg_Tank_Round_Switch.md). ⚠ HROT sends only each
  weapon's LOADED round and takes "next round" only, so a digit cannot name a round (e.g. 3 = HE); a round list per weapon + a pick
  would allow it — the user's ask was "1–6 select ammo".
