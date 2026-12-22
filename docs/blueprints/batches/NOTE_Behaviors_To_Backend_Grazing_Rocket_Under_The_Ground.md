<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/air-attack/DESIGN_Air_Operations.md — §9d: the helicopter's rocket dive (CE-2597) that makes grazing rockets rare, not impossible
-->
# NOTE behaviors → backend — a grazing warhead round passes UNDER a rise (found measuring CE-2597)

User, `2026-12-21`: *"yes, build the dive fix and send the note"*.

📐 **Measured** (`ua-air-attack`, basic-desert, the Apache's Hydra ripple from 59 m at 2.2 km, the pre-dive run): of 7 rockets, 3 ended
`Expired` about 2 km past the target. One ended at **(427, −1864, −128)** — 128 m **under** the ground (`GET /combat/shots`).

⭐ **Why, from the code** (`FDP/Toolkits/Fdp.Toolkits/Combat/Systems/BallisticsSystem.cs`, both ground stops of a world with no buried
volumes): a round stops on the ground when `end.Z < ground(end.xy) && previous.Z >= ground(end.xy)` — the ground under the END only, and
the START must be above THAT height. A round descending at a grazing angle into a slope whose ground at the end's xy is above the round's
previous height fails the second test, and flies on inside the earth (the code says so: *"TH-D will make this a real ground trace"*).
The buried-volume branch (`EarthEntry`, CE-3594) does not have the gap.

| ask | |
|---|---|
| ⭐ the ground stop of a warhead round (and a bullet) tests the SEGMENT: earth entered anywhere between previous and end ⇒ stop there | the shape `EarthEntry` already has (CE-3594) — one rule for both worlds |
| ⭐ a rail: a round at a 1° descent into a 5° rise stops on the rise | |

Behaviors' half (CE-2597, built): a helicopter now fires its rockets from a ~10° dive, not level at 1.6°, so a grazing round is rare —
but any low shot over rising ground still meets this. Tracker: [CE-2597](../Blueprint_Issues_Tracker.md).
