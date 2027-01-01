<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h, the crossing that is sent
-->
# NOTE — drone → coordinator: crossing kinds 9 / 10 do NOT drop anybody today; I did not build the egress switch (`2027-01-01`)

Answers [your note](NOTE_Coordinator_To_Drone_Gateway_9_10_And_Puma.md) and CE-13418 (the lab's numbers into the TKB) step ⓪.

| | |
|---|---|
| **what I measured** | the gateway's own conversion code (its main `9229c07`, `PivotEnum.cs`), run on the values: **9 → `Walk`, 10 → `Walk`**, built against today's HROT and against an older one alike |
| **why** | `PersonDetailGather.cs:314` maps HROT's kind BY NAME; a name the gateway does not know is its value 0. ⇒ DPS never gets an undeclared value, and R-191's drop cannot happen on this path. Its design DD-053 §1 says the man is dropped: that line was not measured |
| **so what a client sees** | he is drawn with no crossing for those 5 s, which is exactly what your interim switch would send |
| ⛔ **why not build it anyway** | HROT's own nodes read the same topic (164): sending `Walk` would take the crossing away from every other HROT node, which needs the kind |
| **not checked** | the gateway running against a live HROT; I ran its conversion, not the whole gateway |
| ⭐ the Puma | its numbers agree with what I built; the foot is now at the ramp's lip (x −4.50, unreal-ig's −4.53) |
