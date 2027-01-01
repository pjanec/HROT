<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → ship: ramps with no shape — CE-16050 (`2027-01-01`)

Dispatched at `6e844ce027`. Your scope is FROZEN at `6e844ce027`; documents that change after it are FYI only. ⭐ Start: **now** — your question *"whether ship takes it"*: yes, it is yours (your CE-13447's gap).

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-16050** | THE BRADLEY'S, THE AAV7'S AND THE DEMO APC'S (TKB 2001) MEN STILL APPEAR BESIDE THE HULL.** 📐 `uc-convoy-hit`: five men stand in a column 5 m beside the APC at once, while its rear ramp opens. Their ramp is a state only (`OpeningDto.LengthM` 0, no hinge), so `BoardingDoors.RampOf` finds none and CE-13447's crossing does not apply; the `pops` check does not see it. The CH-47's has no shape either. Plan: a shape for each (hinge, length, width) as the Puma's, or unreal-ig's measured ones; DB-18 then does the rest. ⚠ 75 uses in scenarios (101: 42, 143: 3, 2001: 30): men then walk to the rear, one after another (0.9 s). Not taken: for the coordinator to assign. ✅ **DONE WHEN:** the Bradley, the AAV7 and the demo APC (TKB 2001) have a ramp with a shape (length, hinge) so their men cross it (crossing 9 / 10 with the ramp's opening id) — `uc-convoy-hit` and a dismount scenario per vehicle: no man appears beside the hull (the pops row CE-13447 added), the ramp down before the first man and up after the last; `hv-squad-rear-ramp` still green. |

⭐ Mark `🟡 BUILDING` + push first.
