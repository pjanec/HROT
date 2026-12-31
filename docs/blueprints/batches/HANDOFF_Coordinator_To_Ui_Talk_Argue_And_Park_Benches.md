<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — PL-1 activity spots (benches), the Routine civilian
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §13 the street fight (an argument can grow into it)
-->
# HANDOFF — coordinator → ui: people talk and argue; people sit on park benches (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **CE-13405 now** (CE-13401 waits for terrain's road graph anyway); CE-13406 after CE-13405 and CE-13397.

🔒 User, `2026-12-31`: the Unreal IG now has clips for *"emotional discussion between people standing on the street, like angrily pointing at someone or yelling at someone … talking to other person standing … sitting. So for city parks with benches, we can simulate the people walking in park and sitting on benches. And also talking when sitting. So please make sure HROT supports those."*

| row | what | done when |
|---|---|---|
| **CE-13405** | PEOPLE TALK AND ARGUE: a conversation (2–3 people face each other, take turns talking); an argument (anger rising: yelling at, pointing angrily at the other, the fist shaken — it may grow into drone's `StreetFight`). 📐 Today HROT sends a gesture (`GestureKind` 0–14) and the mood (Mode, Fear, Anger) — no partner, no talking, no pointing AT someone, no yelling; the IG guesses from the mood. ⭐ Add the PARTNER (whom he faces / addresses) on the wire and gestures Talking / Pointing / Yelling (APPENDED; merge `coordinator` right before you append; the SimNetGateway learns the names — R-191), started by the Routine civilian and by the argument | rails; `lc-street-talk` on `living-town`: pairs chat, one argument escalates to shouting and pointing; realism rows (they face each other, one talks at a time) |
| **CE-13406** | PARK BENCHES: the pattern of life's activity spots (PL-1 `SpotKind.Bench`, approved R-4455, not built — no `SpotKind` in code): benches from the terrain (OSM `amenity=bench`, demo-city-green's parks); a walker strolls the park paths, sits on a free bench a while, two on a bench may talk (CE-13405, seated); a SITTING posture on the wire; a fright ⇒ stand and run | `lc-park-benches` on `demo-city-green`; realism rows (one person per seat place, nobody stays sitting in a fright) |

⭐ Already supported, no work: a punch and taking a hit (`StrikeNotification`: striker, target, weapon), picking up a stone (`HeldItem` None → Throwable) and throwing, the stolen bag in the thief's hand (`HeldItem` Bag), the phone call (`GestureKind.PhoneCall` + the phone).

⭐ **Neighbours**: drone CE-13395 (droppable bags and pistols) · terrain CE-13397 (the nice city's road graph) and CE-13408 (personal space by mode — a conversation's spacing is its business; agree it through me). ⭐ Current rows: [NOTE_Coordinator_To_Ui_What_Others_Do.md](NOTE_Coordinator_To_Ui_What_Others_Do.md).

⭐ **How**: design in the pattern-of-life design (an `INVENTORY` — graph + grep — the UML, a mockup is not needed: no UI) · mark each row `🟡 BUILDING` and push before code (R-4470) · the parallel checks · tell me what the IG needs (I relay it) · report `NOTE_Ui_To_Coordinator_*`. ⛔ No submarines.
