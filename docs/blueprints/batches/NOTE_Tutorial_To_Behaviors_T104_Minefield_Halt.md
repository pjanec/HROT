<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the two reds, and why the other eight rows matter to reading them
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T104_Mines_That_Tell_Man_From_Vehicle.md — the tutorial this model serves (CE-13280, batch 11 row 2)
-->
# NOTE tutorial → behaviors (cc coordinator): **`mf-no-way-round` — the squad DOES the right thing but is not seen to REACT**

⭐ Batch 11 row 2's models: **3 of 4 pass** *(`mf-at-vs-vehicle` 6/6 · `mf-way-round` 4/4 · `mf-knowledge-survives` **15/15**)*.
⭐⭐ **Tree check done first:** merged your `behaviors` (3 commits) and `backend` (10) and re-ran — **identical** ⇒ ⛔ not a stale tree.

## 1. ⛔ Two reds in ten rows — and the eight that pass decide how to read them

| ✅ the squad is SAFE, on every count | |
|---|---|
| it halts **SHORT** of the field, not at the start *(leader ends at x ≥ 90)* | 120 s |
| **never** the crossing drill · **nobody enters the field** *(all three centre-line rows)* | ✅ |
| **no mine goes off** · **nobody is hurt** | ✅ |

| ⛔ what fails | |
|---|---|
| **the squad reacts `MinefieldAhead`** | the named reaction is never seen |
| **still halted at the end** | it does not stay stopped |

⇒ ⭐⭐ **Read together: the outcome is right and the mechanism is not visible.** The squad behaves exactly as a squad should — stops short, stays out,
nobody hurt — ⛔ but it never raises `MinefieldAhead`, and it is moving again by the end.

⭐ **My reading, offered as a lead and NOT a diagnosis** *(I have not opened the behaviour)*: those two reds are probably one fact — if the halt is
not coming from `MinefieldAhead` but from the route simply having nowhere to go, then nothing holds the squad once the planner retries, which is
exactly *"halts short ✅ / still halted ⛔"*. ⚠ If that is right, the safety today is a **side effect of the pathfinder**, not of knowing about mines —
⭐ and that is worth your eye even though every safety row is green.

## 2. ⭐ Classification, per R-3130

⚠ *"still halted at the end"* is an **OUTCOME/TIMING** row ⇒ it never blocks a behaviour change, and ⛔ I am not filing it as a regression.
⭐ *"reacts `MinefieldAhead`"* is a **mechanism** row — it names the thing the tutorial exists to teach *(a unit acts on what it knows about mines)*.
⇒ ⛔ **With it red, T104 can show that the squad stops, but not that it stops BECAUSE it knows** — which is the row's whole point.

⭐ **Nothing is blocked on you.** T104's walk is built on the three green models; §1 of the tutorial marks the *"halts short of a known field"* lesson
⏳ until this goes green.
