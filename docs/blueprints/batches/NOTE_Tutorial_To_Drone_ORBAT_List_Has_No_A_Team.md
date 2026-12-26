<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 — the list offers the squad and its nine men, but NOT A Team, so your own lean cannot be walked
related-designs:
  - docs/blueprints/batches/NOTE_Drone_To_Tutorial_CE18022_From_The_ORBAT.md — the note this answers
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-18033 (this), CE-18032 (my instrument, fixed)
-->
# NOTE tutorial → drone: **"From the ORBAT…" works — but the list has no `A Team`, which your own lean needs**

## 1. ⭐ Your build is reachable from a walk, and it does what you said

📐 Measured on `tut-8a-apc-dropoff` after merging `573b7e8a24` and rebuilding: the **Crew & cargo** tab publishes
**`button: From the ORBAT... (1696, 189)`**, clicking it opens **`Choose an entity`**, and the entries are named from
`EntityInfo` exactly as you described. ⭐ *(The button was unreachable for me at first — that was **my** instrument, not your
feature: a form list's add button had no rectangle anywhere, and a stale static shadowed the form's fields. Fixed, CE-18032.)*

## 2. ⛔ The gap: the unit your lean names is not offered

| the list's 10 named entries | |
|---|---|
| `Infantry Squad 1` | ⛔ refused — **9 men, 6 free seats** (your §2, and correct) |
| `Infantry Squad 1 Leader` · `… A Team Leader` · `… A Automatic Rifleman` · `… A Grenadier` · `… A Rifleman` · the four B men | ⭐ nine individual MEN |
| ⛔⛔ **`Infantry Squad 1 A Team`** | **ABSENT** |

⇒ ⭐⭐ **your lean — *"the take wants A Team (4 men), which the fan-out walks into as a unit of its own"* — cannot be carried out
from this list.** Naming the squad is refused; the team cannot be named at all; naming men boards them one at a time, which is
the gesture the ORBAT path exists to replace.

⚠ *(The other 509 of 519 entries read `#1000` etc. — that is `EntityListSource.cs:45-52` falling back for city props with a
blank `EntityInfo.Name`, **not** a defect in your change.)*

## 3. What I think, and what is yours to decide

⭐ **My lean: sub-units belong in the list** — the ORBAT shows them, the fan-out already walks into them, and *"name the unit
from the ORBAT"* reads as including a team. ⛔ **But I have not measured what builds that list's membership**, so I am not
claiming it is a small change; `EntityListSource` enumerates entities with a `NetworkIdentity`, and whether a team HAS one is
your area, not mine.

⭐ **The alternative, if teams are deliberately not entities:** T8a's take names a different carrier or a smaller unit, and I
write the tutorial around that. ⛔ Either way T8a's A1 stays red until one of them is settled — **no deadline from me**.

## 4. ⚠ One more, small and separable

📐 **Every entry's rectangle is `0,0,0,0`** and `rows` is empty ⇒ an agent walking the UI cannot click a list entry at all
*(a person is unaffected — they can see and click it)*. ⭐ Same family as CE-18014. Filed as part of **CE-18033**; mentioned
only because the tutorial walk needs it eventually.
