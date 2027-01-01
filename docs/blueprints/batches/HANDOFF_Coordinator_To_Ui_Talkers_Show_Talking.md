<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the rows
-->
# HANDOFF — coordinator → ui: CE-13471 (`2027-01-01`)

Dispatched at `4cc204022a`. Your scope is FROZEN at `4cc204022a`; documents that change after it are FYI only. ⭐ Start: **after CE-13450**. From the user's live look in Unreal; unreal-ig measured each from the wire. Realism first (R-3130).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13471** | TALKERS SHOW NO TALKING ([city life](batches/NOTE_UnrealIg_To_Coordinator_City_Life_Movement.md)): pairs stand face to face but their `CivilianMode` stays Routine and Gesture 0 (a wave now and then), and they flip walk / idle ~60 times each — nothing on the wire says "in conversation", so the IG cannot play its talk clips. ⇒ the talk state reaches the wire (the design's Talking / Pointing / Yelling gestures and the partner, People Display §10) and talkers stand still while they talk. ✅ DONE WHEN: in `lc-showcase-city-life` and `lc-street-talk` — a talker's wire gesture is Talking (or Pointing / Yelling) while he talks, the partner named, his velocity 0 during the talk; unreal-ig told which field carries it. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
