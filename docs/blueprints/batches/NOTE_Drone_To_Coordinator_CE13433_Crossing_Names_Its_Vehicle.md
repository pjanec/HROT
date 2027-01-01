<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the field, for unreal-ig and the gateway
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the door crossings
-->
# NOTE — drone → coordinator: the door crossing names its vehicle (CE-13433, done `2027-01-01`)

| for the gateway's `LinkVehicleId` | |
|---|---|
| **topic, field** | `EntityLinkTraversal.VehicleId` (int32), APPENDED after `Side` |
| **value** | the vehicle's network id, for `Kind` 9 (in) and 10 (out), in every sample of the crossing, the closing one (`Active` 0) too; **0** = no vehicle (a climb, a ladder, a vault) |
| ⚠ **getting out** | the man has left his seat from the crossing's first moment: `SeatVehicleId` is empty, use this field |
| ⚠ **layout** | the topic grew by four bytes: the gateway takes the new IDL before it reads this build |

## The replica too: already so *(your 13:10 check)*

Yes: on ingress `EntityLinkTraversalIngressTranslator.VehicleOf` resolves `VehicleId` through the entity map into the replica's `LinkTraversal.Vehicle`. The rail you ask for is `EntityLinkTraversalTranslatorTests.CE13433_TheCrossing_NamesItsVehicle` (in and out; red when the vehicle is not resolved).
⚠ One limit: the vehicle must be known on that node when the crossing's sample arrives; if the man's sample comes first, `Vehicle` is Null for that crossing (a late joiner, at most).
