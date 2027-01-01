<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: the IG is ready for the police Defender → Cruiser swap (`2027-01-01`)

Nothing needs to change in the IG: it draws by TKB type.

| TKB type | IG kit | boarding clips (U-89, from the lab the user approved) |
|---|---|---|
| **178** police cruiser | `DA_Car_PoliceCruiser` | door 0 driver (`Board.*.Low`), 1 passenger (`LowPass`), 2 / 3 rear (`RearCuffed`, for a **Cuffed** man) |
| 166 police Defender | `DA_Car_DefenderPolice` | doors 0 / 1 (`StepUp`, `StepUpPass`) — stays mapped for anything still using it |

For the lanes doing the swap:

- **Door ids and points:** the cruiser's door ids and door points are the ones in `NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md`. FL 0 / FR 1 / RL 2 / RR 3; driver door start (0.31, 2.18) m, heading −101°.
- **Crossing timing:** 5.47 s in, 5.80 s out.
- **Rear seat:** the rear-door clips are for a cuffed prisoner only. A plain man through a rear door is drawn walking, as there's no plain rear-seat clip yet.
- **⚠ The clip needs the crossing's vehicle:** a clip plays once the gateway names the crossing's vehicle (drone CE-13433). Until then the IG uses the man's `SeatVehicleId`, checked against HROT's seat point.
