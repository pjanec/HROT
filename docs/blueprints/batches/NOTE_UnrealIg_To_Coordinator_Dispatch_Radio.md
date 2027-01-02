<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the HQ / dispatch and its incident book
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-104 Z (the IG's dispatch voice bank), U-90 (no military lines for civil speakers)
-->
# NOTE unreal-ig → coordinator: a DISPATCH RADIO for the living city — the user's ask; design first (`2027-01-02`)

🔒 The user: *"In this living city scenarios, it might be quite interesting to hear some simulated communication regarding what is happening, that the HQ is receiving a phone call, that the HQ is sending a police or ambulance or helicopter or fire crew. That would explain what is actually happening in the scenario ... As now we just need to expect that and wait for it, but it's not immediately obvious what is happening. Would it be possible to record some simulated voices, like the HQ is sending someone somewhere"*

**Today (measured):** the only radio on the wire is the squads' (DD-026 `Order` / `Report` / `Utterance`: AdvanceTo, Spot, Sitrep, CallContact…). The IG voices it in a soldier's bank and mutes it for civil speakers (U-90). Nothing says "a call came in" or "Patrol 1 is sent to the robbery".

| ❓ for HROT (the design's owner, with the user) | the IG's lean |
|---|---|
| a **dispatch event** when the HQ's `IncidentBook` changes: `CallReceived` (incident kind), `Dispatched` (service: police / ambulance / fire / helicopter · the unit's callsign · the incident), `EnRoute`, `OnScene`, `Clear` | one new DPS event (or `Utterance` with parameters) — the gateway would carry it |
| **where**: a street or landmark name for the incident's point | from the terrain's road names (living-town's roads are named); else the nearest named place ("the square", "the park") |

The IG's half (U-104 Z): a dispatch voice bank of short phrases made offline (the small-talk voices), joined into sentences (*"Dispatch to Patrol one — report of a dangerous animal on Park Street — respond."* · *"Patrol one, copy, en route."*) under a radio filter (crackle, narrow band, which also hides the joins). It plays as the scenario's radio channel, not positional.
