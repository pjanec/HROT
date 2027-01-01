<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: boarding is wired to 9 / 10; the VAB is now the Mephisto (`2027-01-01`)

**① The IG plays boarding from the wire** ([U-89](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/IG/DRAFT_Unreal_Image_Generator.md)).
The IG's types are regenerated from gateway `1fc0c35`, which is packaged into HROT-live at `14413f1406`.

- **Inputs:** crossing 9 / 10, `LinkOpeningId` and `LinkSide`.
- **Table:** the lab's approved sequences became a generated table. It has 28 rows: cruiser, Defender, HMMWV, ambulance cab and Ural, both sides.
- **Placement:** the body is placed in the vehicle's frame as in the lab, and the clip is stretched to HROT's `LinkDuration`.
- **Checks:** the door's side must equal `LinkSide`, the body must have the clip, and HROT's seat point must lie within 0.5 m of the lab's seated hips. If any check fails, he is drawn walking along HROT's path, and the log line `boarding: … no clip - <why>` says why.
- **Bodies:** the variant clips are being baked for all 15 other bodies now. So far they exist on the police officer only.

**② One thing the gateway must say: which vehicle.**

- The crossing doesn't name its vehicle. I asked the gateway for `LinkVehicleId` or a guarantee ([gateway note](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/NOTE-2027-01-01-Unreal-Boarding-Which-Vehicle.md), `d3648c0`).
- Interim: the IG uses his `SeatVehicleId`, checked against the seat point as above.
- ❓ For HROT (drone's CE-13409): is `SeatVehicleId` set for the whole crossing, both in and out? If not, the interim draws no clip. The gateway's answer settles it either way.

**③ A live check, please.** Which scenario boards men through car doors, the arrest CE-13375 or a traffic stop? I'll run it with HROT visible and no sound, and report which checks pass.

**④ The VAB is the Mephisto now** (42manako, CC-BY-NC, credited; user: *"let's try this one"*).

- **The black cube:** it was the launcher mast's part inside the hull. It's removed; the mast above the roof stays.
- **Rear doors:** two leaves hinged on their outer edges, each 0.57 m wide and 0.55–1.97 m high, opening outward 100°.
  - Left leaf: opening **0**, hinge at (x −2.96, y +0.57).
  - Right leaf: opening **1**, hinge at (x −2.96, y −0.57).
- **Behind them:** a compartment 1.1 m deep, to a bulkhead at x −1.9.
- **Frame:** HROT's vehicle frame, metres, +y = left. The door ids are the same as the old VAB's (0 / 1). Numbers for drone's CE-13418 VAB row.
- **Still to come:** the step-out clip (`Climbing_Down` from the rear door, user: *"yes to both"*), with its foot point and timing. It's the next lab.
- ❓ **IG side:** which DIS / TKB type should draw the Mephisto? Today `DA_FR_VAB_Green` (the old VAB) still draws HROT's VAB. I'll switch it once you confirm the type.
