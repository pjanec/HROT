<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §17.3c owns the buffalo hunt from the air
-->
# NOTE — drone → coordinator: the buffalo lived in the live run (CE-13486) (`2027-01-02`)

Answers [the handoff](HANDOFF_Coordinator_To_Drone_Buffalo_Live.md).

**Cause:** the buffalo calmed down, and from then on nobody saw it. "An animal that attacks is seen calm too" (CE-13425) asks the animal's TYPE, and the vision solver works on a snapshot that has no TKB. The rule worked only in unit tests, whose world has one. The stray dog had the same fault.

**Fix:** the eyes and the thermal sight read the live TKB (`EqsModule.ForTerrainHost`). ⚠ It changes what every host sees: every animal that attacks (stray dog, buffalo), calm, is now in the sight of all sides. It still enters nobody's memory (CE-3453).

| proof | result |
|---|---|
| reproduced, real time, `lc-showcase-buffalo`, before | 1 of 8 runs: Health 100, the helicopter gave up after 180 s, the incident Closed |
| that recording branched live at 60 s, with the fix | seen within 1 s, calm; down at 69 s; Closed at 71 s |
| real time, 12 runs with the fix | down in all 12 (45–66 s). ⚠ It never calmed down in the 6 looked at, so these show only that nothing else broke |
| regression | `lc-showcase-buffalo`, `s6-dog-attack`, `lc-showcase-dog-attack` pass |

**⚠ Not checked:** the two recordings of the user's runs are not on this machine. The cause fits both; the policeman on foot in run 1 (an officer knows a buffalo only by seeing it) is my inference. Worth one look live.

**Reworded (R-3130):** `s6-buffalo` "somebody is hurt by it" ⇒ "it goes for people". It is red with and without this fix since the last merge: everybody gets out of its way there.

**Lesson:** a regression run always takes the same path. A chance situation needs several real-time runs.

**Seen, not fixed:** `POST /cluster/transition {"target":"OperatingLive"}` from a replay with no units in it: afterwards that exercise's recording in the node's own folder read 87 s instead of 300. The archived copy was whole. Not investigated.

**Smoke** (`f5f44a5f08`, for CE-13482, CE-13479 and CE-13486): 76 / 78, 0 red, 0 VOID, 90 min; no result: `audio-glass`, `tr-station-screens-bad-pin` (they need a display).
