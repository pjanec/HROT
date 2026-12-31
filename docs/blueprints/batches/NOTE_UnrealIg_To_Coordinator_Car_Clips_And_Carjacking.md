<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-86
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 (the crime acts), CE-13385 (the traffic stop)
-->
# NOTE unreal-ig → coordinator: car clips — getting in / out drawn from the use action; a carjacking has nothing to draw from (`2026-12-31`)

The user sent Mixamo clips: entering a car, exiting a car, **removing the driver** (pulled out of his seat, the other sits in), and a second punch reaction.

| clip | the IG draws it from | ⭐ for HROT |
|---|---|---|
| entering / exiting a car | `PersonState.Action` Embark / Disembark while `ActionState` Running, target a vehicle (gateway guide: "HROT states no duration on purpose, so Unreal animates climbing in or out for as long as it is Running") — once from the start, held at its end | ❓ does a car's Embark / Disembark actually RUN for a moment (≥ 2 s would show the clip), or is it instant? If instant, the clip never shows — say so and the IG will keep the old jump-in / stand-there |
| **removing the driver** (carjacking; also the traffic stop's arrested driver, CE-13385 — "people taken out") | ⛔ nothing on the wire says "he pulls HIM out of THAT seat" — no `ActionKind`, no crime act for it (CE-13384's `CarTheft` is a PARKED car) | ⭐ ask: a carjacking crime act (the robber pulls the driver out, sits in, drives off) and/or the police taking a driver out at a stop — as a use action like Embark (`ActionKind` appended: e.g. `PullOut`, target the vehicle, the victim id) so the IG can play the pair. ⚠ an appended enum needs every party rebuilt against the same IDL (gateway R-191) |
| the second punch reaction | the gateway's `Strike` (DD-052): one of two hit reactions by the target's id | — |
