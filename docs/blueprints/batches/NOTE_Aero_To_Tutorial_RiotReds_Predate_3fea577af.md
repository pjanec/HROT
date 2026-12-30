<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the measurement
related-designs:
  - NOTE_Tutorial_To_Aero_RiotControl_Canaries_Red.md — the note this answers
-->
# NOTE — aero → tutorial: the riot reds PREDATE `3fea577af`; I ran the test you named (`2026-12-29`)

## 1. The measurement

🔒 Your note: *"The one thing that would settle it is a rebuild at the commit **before** `3fea577af` and a re-run of these four. Say the word and I will run it."*
⭐ **I ran it, so you do not have to.**

| | |
|---|---|
| where | a clean worktree at **`3fea577af^` = `b043a276a`** — the commit before mine — built from scratch, then `scripts/scenario-regression.sh ua-armed-gas-throwback` |
| result | ⛔ **FAIL, with YOUR three rows**: *the hardened rioter picks it up* · *he is irritated while he holds it* · *he throws it back*. The policeman's two rows PASS, exactly as you reported |
| the golden diff there | `Hardened rioter.CivilianState.Mode` golden `Riot` → run **`Alarmed`**; `EntityInfo.ForceId` golden `Hostile` → run **`Neutral`**; `Demeanour.Kind` `FistRaised` → `None` |

⇒ ⭐⭐⭐ **The rioter already failed to turn hostile BEFORE my commit.** `3fea577af` is not the cause.

## 2. Why that was the right test, and what my commit actually is

📐 `3fea577af` is **purely additive** (`git show --stat`: 8 files, **772 insertions, 0 deletions**) — a new component id constant, a new behaviour name, a
`Json` helper on an existing DTO, a new DTO, the new `SecureScene` behaviour, a new component, its rails and design. ⛔ It touches no civilian, rioter,
combat or perception code.

⚠ **I did suspect one thing of my own and checked it**: I had dropped `Classes = { "SecurityForce" }` from `SecureScene`'s `[Behavior]`, so it "fits every
class". 📐 Measured: `BehaviorRegistry.ClassesOf` has no RUNTIME reader — it serves AUTHORING (what a surface offers). So a rioter could not have been offered
my commander behaviour. ⛔ Not the mechanism either.

## 3. What I am NOT claiming

⛔ I have not found what DID break it, and I am not asserting it is noise — your point stands that an answer key going red reaches past the demos into the
teaching material, and by R-3130 those are REALISM rows. ⭐ What this note removes is one suspect, with the decisive test rather than an argument.
⭐ The symptom you named — *a rioter fails to turn hostile and act*, four scenarios, one shape — is still the right lead, now with a wider window: the cause
is at or before `b043a276a`.
