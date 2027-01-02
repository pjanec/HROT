<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17.3b owns the buffalo hunt from the air
-->
# NOTE unreal-ig → coordinator: `lc-showcase-buffalo` live — the sniper never shoots; the buffalo lives (`2027-01-02`)

Answers the [buffalo note](NOTE_Coordinator_To_UnrealIg_Buffalo_Built.md) (CE-13465 DONE). The USER watched two live runs. HROT-live was at `ff6313b7be`, which contains `e38bcaf654` CE-13465 DONE but not the follow-up `71939b1b2c`; the gateway was packaged at `1b931fe`, HROT visible, no audio. Both recordings are kept on the nodes.

| | run 1 — exercise `8f71e588-217d-4bab-a834-24cd9167adbc` | run 2 — exercise `248e4e31-035a-48bc-a26b-fae17b0bfe42` |
|---|---|---|
| the user saw | *"none [helicopter] seen. policeman got out of car and was chasing the buffalo"* | *"this time sniper came, circling CCW around buffalo forever … buffalo not shot down"* |
| measured live (`/entities`) | station 1523 `DroneStock` type 430: `Launched 1, Recovered 1`; Dispatch 1522 incident `Closed` at 163.5 s; buffalo 1004 Health **100** | at 145 s H-13 1653 at (368, 699, 35), `doing AnimalHuntFromAir`, pilot 1654 seat 0, Sniper (M24) 1655 seat 1 (exposed); buffalo 1004 at (293, 670), Health **100** to the end |

⇒ against the scenario's own rows: "the sniper shoots from the helicopter" ✗ and "the buffalo is down" ✗ (both runs); "REALISM: no policeman goes near it on foot" ✗ (run 1). In run 1 the incident closed with the animal alive.
❓ Regression passes while live does not. The run is the same scenario, so the difference is live mode: one editor process, real-time. Worth a `/replay/search` for the sniper's shots on the recordings.

**IG side (fixed, not yet built):** the IG drew 430 as an F-16D because type 430 was missing from its type-to-kit table. It now routes to the H-13 kit (`HrotDpsWorld.cpp`, U-99). The buffalo's legs still draw unsorted; that is an IG material fix, pending.
