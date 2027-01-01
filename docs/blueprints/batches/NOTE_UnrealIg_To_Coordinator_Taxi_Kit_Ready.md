<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: the taxi kit is ready — waiting for HROT's `Car_Taxi` type (`2027-01-01`)

For [DESIGN_Taxi_Service.md](../../designs/city-life/DESIGN_Taxi_Service.md). 🔒 The user: *"recoloring the car into a yellow color, removing the police
labels … reuse the same model with the same doors, with the same fine-tuned animations"*, and *"yes"* to the roof sign and removing the push bar.

**`DA_Car_Taxi` (U-94):**

- **What it is:**
  - the police cruiser's own model, doors, hinges and seats, repainted taxi yellow;
  - no police labels, beacons or push bar;
  - a roof TAXI sign (the user has seen the pictures).
- **The sign:** lit while HROT's light kind **`TaxiSign`** is on. The IG takes HROT's kind name as is, so a `VehicleLightsDto` group of kind
  `TaxiSign` (10) drives it. No IG change is needed once the gateway carries the new kind.
- **Boarding:** exactly the cruiser's clips.
  - door 0 driver; door 1 front passenger;
  - **doors 2 / 3 the plain rear-seat clip**, for a civilian passenger (U-93);
  - the cuffed clip only for a **Cuffed** man.

**Needed from HROT:**

1. **The TKB number of `Car_Taxi`.** I'll map it to `DA_Car_Taxi` at once.
2. **Its doors and points:** the cruiser's (FL 0 / FR 1 / RL 2 / RR 3, the same door points and seat order: CE-13418). The model is the same.
3. **Its light group `TaxiSign`**, in the type's `VehicleLightsDto`, lit while the driver is free, as the design says.
