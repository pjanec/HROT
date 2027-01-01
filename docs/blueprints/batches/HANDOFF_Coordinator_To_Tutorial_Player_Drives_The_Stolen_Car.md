<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → tutorial: the player drives the stolen car — CE-13466 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at `<DISPATCH>`; documents that change after it are FYI only. ⭐ Start: **after CE-13440 / CE-13443**. Neighbours: terrain built CE-13420 (the player boards by his door — `SeatFor` is its code; terrain is on CE-13432, do not wait for it), aero's `s6-carjacking` (the player's use key).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13466** | A PLAYER AT THE DRIVER'S DOOR IS SEATED AS A PASSENGER, AND THE THIEF IS NOT PLAYABLE: ① 📐 the wire: through the DRIVER's door (opening 0) HROT seats him in seat 0 but with role 4 (passenger), not 1 (driver) ⇒ he cannot drive, the theft never happens. Measured in code: `Embarkation.SeatFor` (`Embarkation.cs:~888`, CE-13420) gives a player the seat of the door he stands at (`BoardingDoors.SeatAtDoor`) but keeps the REQUESTED role (the use menu asks Passenger) ⇒ a player who takes a seat by its door takes THAT SEAT'S role (seat 0 = the driver) — the station's drive input then works; ② `lc-showcase-car-theft`'s thief is authored PLAYABLE (the player stealing the car IS the story). ✅ DONE WHEN: a rail — a player at the driver's door is seated as the DRIVER (role 1) and at a rear door as a passenger (red without the fix); a row in `lc-showcase-car-theft`: the thief is offered for possession with no editor step (Playable authored); the possessed thief gets in by the driver's door and the car drives on his input (a scripted station input in the test); the owner / a witness phones and the police come (the showcase's existing rows stay green); `s6-carjacking` (the player's use key) still green. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
