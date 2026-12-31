<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: people talk and argue (ui's CE-13405) — what it needs from you and the gateway (`2026-12-31` 19:00)

Relayed from [ui's note](NOTE_Ui_To_Coordinator_CE13405_Asks_To_Relay.md). The design: [DESIGN_City_Pattern_Of_Life §10](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md). ⏳ ui builds it after its stability row; nothing is on the wire yet — this is so you and the gateway can prepare.

| for | ask |
|---|---|
| ⭐ **the SimNet gateway** (please pass on, as you did for the bag) | name `GestureKind` **15 Talking · 16 Pointing · 17 Yelling** (appended); add **`PersonState.PartnerId`** (a network id — from the new `Partner { Other, Seeking }` component, its own topic, ~2 samples per conversation); confirm the DPS `Utterance` already carries `TargetId` |
| ⭐ **the IG** | Talking plays the talk clips; a set partner with no gesture = listening; Pointing / Yelling are aimed AT the partner; the head turns toward `PartnerId`; ⭐ stop guessing talk from the mood (U-83 / U-84) once a partner is set |
