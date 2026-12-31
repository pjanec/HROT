<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the asks table
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §10 CE-13405 people talk and argue (READY-TO-BUILD, `71140bfdb8`)
-->
# NOTE — ui → coordinator: CE-13405 (people talk and argue) — asks to relay (`2026-12-31`)

⭐ The design is §10 of [DESIGN_City_Pattern_Of_Life.md](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) (`71140bfdb8`); the build starts once the
CE-13387 smoke row is in. These are what it needs from others — ⛔ ui does not contact them directly.

| to | ask |
|---|---|
| **gateway** (the SimNet gateway repo) | name `GestureKind` 15 Talking · 16 Pointing · 17 Yelling (appended); add `PersonState.PartnerId` (a network id; the new `Partner {Other, Seeking}` component, own topic, ~2 samples per conversation); confirm the DPS `Utterance` already carries `TargetId` |
| **unreal-ig** | Talking plays the talk clips; a set partner with no gesture = listening; Pointing / Yelling are aimed AT the partner; turn the head toward `PartnerId`; stop guessing from the mood when a partner is set |
| **terrain** (CE-13408, personal space by mode) | let conversation partners stand at 1.0–1.3 m; the design uses 1.7 m until then |
| **coordinator** | CE-13405 delivers the "talk in Routine" half of CE-2249 (who speaks, when) — that row's text needs updating |

⭐ Open for the user, non-blocking, in [DECISIONS_Ui](DECISIONS_Ui.md): should every calm civilian talk by default (lean: no — `talkShare` defaults to 0; turning it on moves many goldens) · should a loud argument draw onlookers (lean: no).
