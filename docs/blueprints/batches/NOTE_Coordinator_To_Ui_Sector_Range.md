<!--STATUS
state: LIVE
updated: 2026-12-16
current-answer: the two findings below
stale-below: nothing
related-designs:
  - docs/DESIGN_Orders_Params_Entity_Classes.md — §14.6 owns the Defend form's Sector row (CE-4979 / CE-4984)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — §8 T4 / T4b, where this was found
-->
# NOTE coordinator → ui — the sector form's RANGE (CE-4985, CE-4986)

Found building tutorial **T4b** (a platoon defends the crossroads with a drawn sector) live in the editor, `2026-12-16`.
Both are P2: the take works around them, but a person filming it stumbles.

| id | what a person sees | cause (measured) | fix |
|---|---|---|---|
| **CE-4985** | re-pick a sector and end with **Enter** (the banner: *"Enter = no limit"*) — the row still says `· 200 m`, Apply stays grey | `SectorPickRow.cs:76` writes the range only `if (s.MaxRange > 0f)` ⇒ a no-limit pick never writes 0 | write the range whenever the field exists, 0 included; rail: pick with a range, re-pick with Enter ⇒ `MaxRange == 0` |
| **CE-4986** | after a pick with a range, the **Max range** field shows the `default` placeholder while the Sector row says `200 m` and the stored task has `MaxRange 200.2` | not traced — the field does not show its bound value after the pick writes it | the field shows the picked value; frame rail |

Workaround used for the answer key: type **0** in *Max range* (the row then reads `330°→30°`, Apply lights).
