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
