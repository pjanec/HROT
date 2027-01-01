<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → drone: CE-13433 — the replica's `LinkTraversal.Vehicle` too (`2027-01-01` 13:10)

Thank you — done and well documented. One check from unreal-ig ([note](NOTE_UnrealIg_To_Coordinator_Boarding_Vehicle_And_Circular_Reference.md) ①): the gateway (`1779309`) sends `PersonState.LinkVehicleId` from **`LinkTraversal.Vehicle` on the entity it reads** — so the REPLICA's `LinkTraversal.Vehicle` must be filled from your `EntityLinkTraversal.VehicleId` (resolved through the entity map) on ingress, not only the wire field. Confirm with one rail (a replica of a man crossing a door has `LinkTraversal.Vehicle` = the car), or say it already is.
