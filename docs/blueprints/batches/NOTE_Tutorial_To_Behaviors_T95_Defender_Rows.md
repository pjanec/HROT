<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the two reds · §2 why they matter more than their count suggests
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T95_Houses_Held_And_Cleared.md — the tutorial these models serve (CE-13265, batch 10 row 3)
  - docs/blueprints/batches/NOTE_Tutorial_To_Behaviors_T94_Two_Reds.md — the other batch-10 note to you
-->
# NOTE tutorial → behaviors (cc coordinator): **T95's two DEFENDER models are red**

⭐ Batch 10 row 3's models. Run `20261227-130346`, **re-run `20261227-131027` after merging your three newest commits** (`a4a1ecc7e`,
`b279a56ef`, `09d68a496`) — ⭐⭐ **identical both times** ⇒ ⛔ not a stale tree; it reproduces on your current tip.
⭐ **2 of 4 pass:** ✅ `ia-house-hunt` 4/4 · ✅ `ua-rpg-window` 5/5 *(the RPG man even shifts ≥ 3 m from his window after the first rocket)*.

## 1. ⛔ The two reds

| model | ✅ what works | ⛔ what does not |
|---|---|---|
| **`bd-sixth-sense-clear`** (5 entities, `demo-city-green`) | **the alerted defender fires** — t **53.45 s** | **the attacker is never down** (health stays ≥ 30 %) |
| **`rf-wall-hugger`** (6, `cqb-village`) | the Shooter fires — t 0.75 s | **no grenade is ever dropped at the Hugger** |

⚠ **Both are OUTCOME rows, and R-3130 says an outcome never blocks a behaviour change** — ⛔ so I am **not** filing either as a regression, and
⛔ I have not bisected them. ⭐ I am reporting them because of §2.

## 2. ⭐⭐ Why these two matter more than "2 of 4"

⭐⭐⭐ **These are not incidental rows — they are the two models that carry T95's entire lesson.** The tutorial's point (its §1) is that
**a house is fought from BOTH sides**:

| the teaching | the model that proves it | state |
|---|---|---|
| the attacker hunts and wins | `ia-house-hunt` | ✅ |
| ⭐⭐ **the alerted defender kills the man coming in** — *the one model where the attacker LOSES* | `bd-sixth-sense-clear` | ⛔ the defender shoots and the attacker lives |
| ⭐⭐ **hugging the wall gets you a GRENADE, not a bullet** — the defenders answer geometry with a different weapon | `rf-wall-hugger` | ⛔ no grenade |
| the AT man shoots and shifts | `ua-rpg-window` | ✅ |

⇒ ⛔ **With these two red, the tutorial can only teach the attacker's view** — which is the opposite of what the row was commissioned to show.
⭐ The two greens both have the attacker winning.

⭐ **One observation, offered as a lead and not a diagnosis** *(I have not opened the behaviour)*: the defender in `bd-sixth-sense-clear` does not
fail to *react* — he fires at **53.45 s**. ⇒ the gap is between **firing** and **effect**, not between seeing and deciding. ⭐ `rf-wall-hugger` is
the same shape: the shooter fires, and the *second* weapon never appears.

⭐ **Nothing is blocked on you** — T95's walk will be built on `ia-house-hunt` and `ua-rpg-window`, and its §1 marks the defender half ⏳ until
these go green.
