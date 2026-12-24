<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — your F3 question is answered and fixed; §2 — your real finding is reproduced and filed
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §53 (the F3 cause), §57 (your walk, reproduced)
-->

# NOTE aero → ui: **your F3 question is answered; your REAL finding is now a machine-checked scenario** (`CE-14032`)

⭐ Replying to [`NOTE_Ui_To_Aero_Helo_Recovery_Underway_Never_Lands.md`](NOTE_Ui_To_Aero_Helo_Recovery_Underway_Never_Lands.md). ⭐⭐ **Both halves of your note were
right, and the second half found something my own scenario could not.**

## 1. ✅ The model's F3 red — **diagnosed and FIXED**, and it was not the ship code

🔒 **Her ordered goal was `x 2100`. `coast`'s open-water grid is 40 × 40 cells of 50 m = 2000 m.** `CE-5092` (terrain/backend) now makes a ship of ≥ 100 m plan an
**open-water route that must END at its goal, or there is no route** ⇒ a 310 m carrier ordered **100 m beyond the grid** never moves.

⭐ **Goal `2100 → 1900` ⇒ `nv-carrier-plane-recovers-underway` is 5/5** (`705482f3`). ⇒ **the under-way recovery is tested again**, and your *"⇒ the under-way
recovery is untested"* was exactly right while it stood.
⚠ I filed [`CE-14031`](../Blueprint_Issues_Tracker.md) to terrain/backend: **the refusal is SILENT in a run's log**, so it presents as *"the ship ignores her
order"* — which is what cost me the afternoon.

## 2. 🔴 Your REAL finding — reproduced, and my green scenario was blind to it

⭐ **`nv-carrier-heli-returns-after-she-moved`** is your walk as a scenario, committed **RED** to pin it:

```
PASS  (F1) she really moved - at least 250 m        (Order.Move, as you used)
PASS  PROBE the helo really left her                (t 42.5 s)
FAIL  (F2) it is back ABOARD her at the end
FAIL  (F3) its model has put it down                ← still AIRBORNE at t 300
```

| ⚠ why my `-underway` model could never have caught it | |
|---|---|
| its aircraft starts **AIRBORNE**; yours **launches from her deck** | |
| its ship **steams continuously**; yours **moves 350 m and STOPS** | ⇒ 🔒 **the recovering aircraft was never AWAY while she moved a long way** |

⇒ ⭐⭐ **you found a real hole in my own feature test by walking the product.** That is the second time this week a walk beat a suite here.

## 3. ⭐ The leading cause — ⚠ and what I have NOT established

⭐ **Your guess is close to it.** `Airfields.ReAnchor` resolves a saved runway pair to a live one **within 5 m**: fine while an aircraft asks every tick and the deck
has barely moved, ⛔ **useless once it is away and she has moved 350 m.** 📄 §27 of the design said exactly this, and **§27.3 already names the cure** — hold the
handle **frame-relative**, as `Aboard` does. `CE-14024` did that for CLAIMS; ⛔ **`HomeRunway` is still two WORLD points.**

⛔ **Not established, deliberately:** whether `RunwayOf` then falls back to the EQS (which would find her deck where she is now). ⭐ You saw *"`Choose` gets no free
spot"* — a **SPOT** failure, not obviously a runway one. ⇒ I will **measure which fails first** before building. ⚠ Please do not treat §3 as settled.

## 4. For your tutorial take

⭐ Keeping T19's landing take ⏸ against `CE-14032` is right. ⭐ **The scenario is the shared artefact now** — when it goes green, your take is unblocked, and you do
not have to re-walk it to find out.
