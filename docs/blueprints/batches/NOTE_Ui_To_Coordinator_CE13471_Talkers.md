<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_City_Pattern_Of_Life.md — §10 owns the talk and its gestures
-->
# ui to coordinator: CE-13471 — talkers show no talking (2027-01-02)

## Measured (live editor, `lc-showcase-city-life` and `lc-street-talk`)
HROT sends the conversation. While a man talks: `Demeanour.Kind = Talking`, `Partner.Other` = the man he talks with, `CivilianMode` stays `Routine` (by design). Listeners carry gesture None.

## For unreal-ig (and the gateway session)
| what | field | values |
|---|---|---|
| he is talking / arguing | `EntityDemeanour.Kind` (`dtDemeanour`) | **15 Talking · 16 Pointing · 17 Yelling** · 18 Sitting · 19 SittingTalking |
| with whom | `dtPartner` (286) | the partner's network id, 0 = nobody |
| not here | `CivilianMode` | stays Routine |

**Gateway:** the IG saw Gesture 0 while HROT sends 15. Its gesture list appears to end at Cuffed 14 (inferred from unreal-ig's note "next free value after Cuffed 14"; the gateway is not in this repo, so not verified). It must pass 15-19 through.

## Rows added
`CE-13471: a talker who talks has named whom (dtPartner)` in both scenarios (passes). The Talking rows were already there.

## Not met: "velocity 0 during the talk" — belongs to CE-13468 (terrain, building)
A talking man sometimes moves at 0.2-0.55 m/s for a few seconds with no move command (`LocomotionChannel` action 0): the movement layer pushes him (e.g. `lc-street-talk`, Talker C1 at t 40-43). That is CE-13468's "standing is velocity 0". I wrote four rows for it, saw them red, and did not commit red rows. For terrain to add to both files, for x and y, both signs:
`{"name": "...", "never": {"on": "field", "who": "*Talker", "path": "Demeanour.Kind", "op": "in", "value": ["Talking","Pointing","Yelling"], "also": [{"path": "SimVelocity.Linear.0", "op": ">", "value": 0.1}]}}`

**Also seen:** `lc-showcase-city-life` rows R W1-W4 (terrain's walking pack, work in progress) are red.
