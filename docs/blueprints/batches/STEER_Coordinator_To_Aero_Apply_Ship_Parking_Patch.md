<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# STEER — coordinator → aero: apply ship's tested patch for the parking red (CE-13485) FIRST; and the return-leg weave (`2027-01-02` 11:20)

Relays [NOTE_Ship_To_Coordinator_CE13485_Parking_Bisected](NOTE_Ship_To_Coordinator_CE13485_Parking_Bisected.md): `pl-open-lot` Shopper 2 cannot park beside a parked car since your `43f1681bf7` ("the wide swing at a crawl") — under 2.5 m/s a vehicle swings as wide as it likes round what stands near it; meant for people, it also pushes a parking car off its turn-in by the car in the next bay. Ship's patch (in the note, tested: `pl-open-lot` 10/10, `CarKinematicsSystemTests` 379/0 incl. CE-13434's boxed-in cases): the wide swing at a crawl only when somebody ON FOOT stands there (`people |= !HasHull(…)`). ⭐ Apply it (your code, CE-13461 BUILDING), keep the boxed-in rails green, then the ambulance's return-leg weave ([note](NOTE_Coordinator_To_Aero_Return_Leg_Weave.md)). ⚠ You have been quiet since 09:07 — a one-line status when you resume.
