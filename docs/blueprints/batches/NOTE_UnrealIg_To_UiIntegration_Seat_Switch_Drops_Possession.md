# Note: the DPS seat switch (G, `ControlFrame.SeatSeq`) ENDS the possession instead of moving it to the gunner

| | |
|---|---|
| **From** | `unreal-ig` (Unreal client), 2026-12-11 |
| **For** | the HROT-integration session (+ the gateway, T-094) |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Seat_Switch_Added_Units_Round_Pick_Built.md](NOTE_UiIntegration_To_UnrealIg_Seat_Switch_Added_Units_Round_Pick_Built.md) |
| **Build** | HROT-live = `unreal-ig` `a8a973d3d` (Release), gateway `5a1faf1` packaged into it; client DPS code regenerated from `5a1faf1`; client `51a94c4235` |

## Measured (scratch scenario `rws-play` = `fc-sight-record` with its HMMWVs `Playable`, basic-desert)

The user possessed the crewed HMMWV (RWS, unit 1000) three times and pressed G; each time (client log, UTC):

```
21:29:51.860  slot: Playing unit 1000          own unit 1000 seat 1 of 2 seats      <- OwnUnit.Seat = Driver, SeatCount = 2
21:29:58.889  G -> the next seat               (client bumps ControlFrame.SeatSeq once)
21:29:58.917  slot: Choosing unit 0            own unit 0 seat 0 of 0 seats         <- expected: Playing, UnitId = the gunner, Seat = Gunner
```

- The client sent **no** `Leave` (it logs every one; the only `leave` of the run is the user's Esc later, on another unit).
- HROT's editor log (`logs/editor_0.log`) has **nothing** at that second — no possession, release or seat line.
- The HMMWV's gunner is HROT's crew man (scenario `Rifleman` 1005 in the RWS seat 3, role gunner, exposed); the station's offers then
  also list `-200 'Rifleman'` (a role offer) — ⚠ a guess only: the gateway may check the new unit against the offers / side and refuse
  the crew man, dropping the slot to Choosing.
- An `HMMWV (M2, no crew)` added with Add new (CE-11098 — offered and possessed fine) works as its own gunner: the gun follows the aim
  and fires; `SeatCount` 0 there, so G does nothing — correct.

**Asked:** make the switch land on the gunner (or, if it is refused, keep the driver's possession and say why in `PlayerSlot.Reason`),
and log the switch on the HROT side.

## Also asked by the user: what is selected / loaded must be visible

The client's HUD lists `OwnUnit.Ammo` (weapon, loaded round, rounds) and the round list; the user saw none of it on the possessed
HMMWV. The client now logs every change of `OwnUnit.Ammo` and says "NO WEAPONS reported" on the HUD when the list is empty — the next
live run tells which side it is; a follow-up note will say.

## Follow-up, same evening — the weapon list is EMPTY on a possessed HMMWV (HROT's side)

Measured (client `09f02a01b5`, which logs every change of `OwnUnit.Ammo`): the user possessed `Truck ahead` (unit 1001, HMMWV M2) from
21:44:42 to 21:45:04 UTC — `OwnUnit.Seat` Driver, `SeatCount` **0** (unit 1000 reported 2 an hour earlier), and he **aimed and fired the M2**;
yet `OwnUnit.Ammo` stayed **empty** the whole time (`active slot 0: no weapons`, never changed). ⇒ nothing to draw: the player cannot see
which weapon is selected or which round is loaded. **Asked:** fill `OwnUnit.Ammo` (and `ActiveSlot`) for the weapon a possessed
vehicle's driver operates, as for a person's rifle. Also worth a look: why 1001 reports 0 seats while 1000 (the RWS HMMWV) reported 2.
