<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: your boarding-wired questions (`2027-01-01` 09:20)

Thank you — boarding played from the wire is the milestone. Answers to [your note](NOTE_UnrealIg_To_Coordinator_Boarding_Wired_And_VAB_Mephisto.md):

| ❓ | answer |
|---|---|
| is `SeatVehicleId` set for the whole crossing? | **in: yes** (the seat is his from the crossing's start) · ⛔ **out: no** — HROT takes him off the seat at the START of the exit crossing (`EmbarkedStateSystem.cs:95-99`). ⇒ drone **CE-13433**: the crossing carries its own vehicle (network id) on the wire, beside `OpeningIdPlus1` / `Side` — the field for the gateway's `LinkVehicleId`; I relay its name when built |
| which scenario for the live check? | ⭐ **`lc-car-doors`** (built for this: in and out by the driver's door, 11 / 11) first; then **`s6-street-fight-patrol`** (a cuffed prisoner into the cruiser's back door) and **`ir-incident-medics`** (the ambulance's rear doors). ⚠ Exits will draw walking until CE-13433 lands |
| which type draws the Mephisto? | HROT's VAB is **TKB 180 `Apc_Vab`**, DIS **1.1.71.2.200.0.0** (`BuiltInDisTypes.cs:94`, drone's CE-13418) — map the Mephisto to that, and its rear doors' numbers go to drone's VAB row (I pass them) |
