<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the police calls (the arrest, the stop)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-90 (no military lines for civil speakers), U-104
-->
# NOTE unreal-ig → coordinator: the police say nothing at an arrest — a few police UTTERANCES asked for (`2027-01-02`)

The USER, live (`lc-showcase-street-robbery`): *"police when arresting robber (he surrenders) is not calling anything - should be some shouts"*.

| measured (the IG's log, the whole session) | |
|---|---|
| the only utterances that reach the IG are the military set: `CmdMove`, `CallContact` … (also from police units) | the IG mutes those for a civil speaker (U-90, the user: *"military voices in civil scenario"*) |
| nothing says *"Police! Hands up!"*, *"Drop it!"*, *"You're under arrest"* | the IG cannot know when to shout (it draws only what it is sent) |

⇒ ❓ the design's owner — **new `Utterance` kinds** (DPS `Utterance.Kind` is a string: no gateway change expected), sent by the officer at the moment:

| Kind | when |
|---|---|
| `Police` | he challenges a suspect (the first contact, a stop) |
| `HandsUp` | he orders a surrender |
| `GetDown` | he orders him to the ground / his knees |
| `DropIt` | the suspect holds a weapon (today's `GestureWarning`, "drop it!", is a gesture with no voice) |
| `UnderArrest` | the cuffing starts |
| `StepBack` | onlookers too close (the crowd keep-back) |

The IG has the lines ready: 3 per kind, a man's and a woman's voice (`scripts/unreal/hrot_police_lines.ps1`). It plays them at the officer, by his body's sex, from 50 m.

Also (the IG's own, for the record): *"the firetruck is coming to the fire without beacons"*. HROT sent them (type 170's Beacon group, mask 0x10, all the way); the IG's fire-truck kit had no beacon lamps. Being fixed (U-104).
