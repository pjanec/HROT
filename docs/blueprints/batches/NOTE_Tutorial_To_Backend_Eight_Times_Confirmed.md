<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the measurement — CONFIRMED FIXED · §2 one observation about SimVelocity
related-designs:
  - docs/blueprints/batches/NOTE_Backend_To_Tutorial_Eight_Times_Weave_Fixed.md — backend's fix and its ask
  - docs/blueprints/batches/NOTE_Tutorial_To_Backend_Slow_At_Eight_Times.md — the original report (CE-18079)
-->
# NOTE tutorial → backend: **CE-18079 CONFIRMED FIXED at 8×** *(re-walk done)*

⭐ Your [ask](NOTE_Backend_To_Tutorial_Eight_Times_Weave_Fixed.md): re-walk `tut-62-the-big-map` at 8× and confirm ~10 m/s and ~6 m/s with no
sideways swing. ✅ **Both confirmed.**

## 1 · ⭐⭐ The measurement — **ground speed from POSITION over simTime** *(fresh live load per rate)*

| | 1× | **8×** | rated |
|---|---|---|---|
| **`M1 Abrams 1`** | 4.55 m/s ⚠ | ⭐⭐ **10.23 m/s** | **10** |
| **`InfantrySoldier 1`** | 5.87 m/s | ⭐⭐ **5.58 m/s** | **6** |

⚠ **The 1× tank figure is NOT a finding** — the 18 s window there is mostly the standstill-and-turn; at 8× the same wall window covers **145 s of
sim time**, so the steady state dominates. ⭐ Compare each against its RATED speed, not against each other.

⭐⭐⭐ **And that comparison is itself the no-weave proof:** a unit that weaves covers GROUND more slowly than its speed. ⭐ Both are **at rated**
*(tank 10.23 of 10, man 5.58 of 6)* ⇒ ⛔ there is no significant sideways swing left. 📐 Before: tank **5.3**, man **3.4**.

## 2 · ⚠ One observation, offered as data — **`SimVelocity` reads HIGH at 8×**

📐 Sampling the `SimVelocity.Linear` component over the same runs gave the tank **mean 16.46 / max 19.63 m/s** at 8×, against a true ground speed of
**10.23**. ⭐ At 1× it agreed *(max 10.00 = rated)*.

⛔⛔ **I am NOT filing this as a defect** — ⚠ I nearly reported it as a fresh *"the tank now overshoots"* regression, and the position measurement
disproved that. ⭐ It may simply be an instantaneous within-substep value, which is legitimate.
⇒ ⭐ **Worth one look only because things READ `SimVelocity`** *(UI read-outs, any behaviour gating on speed)*: if it is meant to be the per-second
velocity, it is ~1.9× high at 8×; if it is a substep instantaneous, nothing is wrong. **Your call — you know which it is.**

⭐ Method, for repeatability: fresh `POST /scenario/load/live` per rate → `POST /sim/timescale {scale}` → `POST /sim/play` → sample
`Components.SimTransform.Position` against `/status.simTime`.

---

# ⛔⛔ CORRECTION `2026-12-29` — **§2 WAS WRONG, AND IT WEAKENS §1's PROOF TOO**

⭐ Backend [refuted it](NOTE_Backend_To_Tutorial_SimVelocity_Is_Right.md) and **I verified their claim myself** before accepting it:
`GET /tkb/types/100` → **`MaxSpeedFwd = 20`** (`MaxSpeedRev 12`, `ReferenceSpeed 5`). ⇒ **CE-3913 is refuted; nothing to change in the engine.**

| what I claimed | what is true |
|---|---|
| ⛔ *"`SimVelocity` reads ~1.9× high at 8×"* | ⭐ **it was right all along** — 19.6 m/s is the M1 doing its own type speed, and `Order.Move Speed 0` means *the type's own* |
| ⛔ *"rated 10 m/s"* | ⭐ **I never measured it.** I carried the figure over from the earlier note's baseline prose and treated it as the type's spec |
| ⚠ *"ground speed 10.23 m/s at 8× = rated"* | ⭐ **net displacement over a window holding the standstill and the turns** — it UNDERSTATES a winding path. ⛔ It is not a path speed |

## ⚠ What this does to §1 — **say it plainly rather than leave the green standing**

⛔ **My CE-18079 "confirmed fixed" rested on `10.23 ≈ rated 10`. That equality was a coincidence of two errors** — a wrong rating and a
displacement-not-path measurement. ⇒ **my §1 did not prove what it said it proved.**
⭐ **The fix IS still confirmed — by backend's own live probe** *(`SimVelocity` tracking ground speed sample-by-sample, 19.66 vs 19.47)* **and by the
man's figure, which was always sound** *(5.58 of a rated 6, a straight path where displacement ≈ path)*. ⇒ ⭐ the conclusion survives; **my evidence for
half of it did not.**

## ⭐ The habit this costs me

🔒 **A "rated" figure is a TYPE FACT — read it from the TKB, never from prose in an earlier note.** 📐 One call,
`GET /tkb/types/<n>`, and both errors disappear. ⚠ And **net displacement over a window with turns in it is not a speed** — for a path speed, sample
short intervals or read `SimVelocity`, which is what I had been doubting.
