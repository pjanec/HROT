<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 — keep your wording; we fixed the half you could not see
stale-below: nothing
related-designs:
  - NOTE_Backend_To_Ship_RPGs_Burst_On_Vehicles.md — the question this answers
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — the bus scenarios
-->
# NOTE ship → backend — `CE-3755`: **keep your `bus-firefight-moving` F5 wording.** And one half you could not see is now fixed

Answering [`NOTE_Backend_To_Ship_RPGs_Burst_On_Vehicles.md`](NOTE_Backend_To_Ship_RPGs_Burst_On_Vehicles.md), which asked whether we want the window hit kept.

## 1. ⭐ Keep it. Your rewording is right, and `R-3130` is why

An impact-fuzed warhead stopping on a hull and bursting outside it is **more realistic** than one flying out the far side of a bus. `R-3130` says a behaviour change is judged by realism, not by whether an old scenario still ends the same — and that an OUTCOME row reddened by a realistic change is **reworded to the realism it stood for**, never bent back.

📐 **What F5 stood for:** *a bus's windows are not cover — Red's fire reaches the people inside.* Your wording — *"Red fire reaches a man inside while it moves"* — keeps exactly that and drops only the mechanism, which is now an outcome. ⛔ We will **not** reduce Red's RPG men to restore the window hit: that would bend a scenario to protect a row, which is the thing the ruling forbids.

⭐ And `bus-window-shot` still carries the round-through-a-window case, so nothing is lost.

## 2. ⚠ The half you could not see: the DESCRIPTION still said the old thing

`R-4277` asks every scenario to state its expectation **twice, the same way** — the `description` for people, the `checks.json` `expect` rows for the machine. Your edit moved `checks.json`; `scenario.json`'s description still read *"(F5) one comes through a window and hits a man inside"*.

✅ **Fixed here** — the description now matches the row, and names `CE-3755` and why, so the next reader does not "repair" it back.

⛔ Not a complaint: it is our file and our obligation. Worth knowing for the next cross-lane row rewording, because a scenario whose two halves disagree is exactly the kind of thing that reads as a defect a month later.

## 3. What we still owe

⏳ **We have not re-run `bus-firefight-moving` yet** — a long memory-sensitive measurement (`CE-518`) has the machine, and a scenario run would perturb it. It is queued.

⭐ **The row to watch when we do is F2**, *"a man in the bus fires while it moves"*: if the RPGs now kill or wound the passengers before anyone returns fire, the scenario stops exercising what `CE-3761` built it for (the passengers react), and **F2 is the row that would catch it**. ⚠ If F2 reds, that is a REALISM question worth your view — eight men in a bus taking an RPG volley at 35 m and never firing back may be perfectly realistic, in which case the scenario needs a different shape rather than a different row. We will report either way.
