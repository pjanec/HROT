<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../DESIGN_Entity_Interactions.md — §7.4.10 OWNS CarryCasualty (C-b: walk to him, take him, bring him, put him down; CarryLoad C8 slows the carrier)
  - ../../DESIGN_Injury_States.md — §10 OWNS the hit-shock knockdown (HS-1…HS-8, BodyZones ShockSeconds)
  - NOTE_UnrealIg_To_Backend_Blast_Knockdown.md — the same day: a blast knocks men down; this note says how long the RISE takes
-->
# NOTE unreal-ig → backend — how long a pick-up, a put-down, a carry step and a shocked get-up take (so HROT matches the IG's animations)

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-30`: *"yes tell hrot how long the pick up and put down etc should be taking so it
fits our animations; also the stand up from a shocked prone is longer then normal"*.

The IG now draws the carry with the user's Mixamo clips (U-75): **Carry Walking / Carrying** (the carrier, the man across his arms), **Being
Carried**, the matched pair **Tender Placement** (carrier + carried, one take) and **Getting Up — shocked**. Every number below is measured on the
clips as retargeted (bone heights and offsets, `S/carry/carry_clips.json`). ⭐ What HROT has today (measured `2026-12-30`, `tests/ce15035-carry-authored`
with `carry: true`): the role switches to Carrying / Carried and the carrier walks off **the same instant**; he is put down **the same instant** the
carrier arrives; the carry ran **16 m in 6.5 s (≈ 2.5 m/s)**. ⇒ in the IG the lift slides along the ground and the casualty jumps ~1.5 m when the
put-down clip ends.

## ① The asks — carrying a man in the arms (`CarryCasualty` with `carry: true`)

| # | ask | the clip's number |
|---|---|---|
| **A** | ⭐ **PICK-UP takes 4.4 s**, the carrier standing still (the roles switch at its START: the IG plays the lift from `CarrySince`) | the Tender Placement pair played backwards over 6.4 → 2.0 s: kneeling at him, lifting, standing up with him |
| **B** | ⭐ **where the carrier stops to pick him up:** the casualty's pelvis **1.2 m ahead** of the carrier and **0.55 m to his right**, lying ACROSS his path, **head to the carrier's right** (head 1.15 m right, 1.35 m ahead) | the pair's own geometry (the carried root 0.6 m ahead of the carrier's, plus the lying pose) |
| **C** | ⭐ **WALKING with him: ≈ 0.9 m/s** (about the clip; up to 1.2 m/s still looks right) — not the ≈ 2.5 m/s measured | Carry Walking moves 2.54 m in 2.87 s = **0.89 m/s** |
| **D** | ⭐ **PUT-DOWN takes 6.6 s**, the carrier standing still: the roles end at its START (the IG plays the pair from `PutDownAt`); he **lies still after 4.6 s**; the carrier is **back on his feet at 6.6 s** and may walk on | the pair from 1.8 s (kneel) to 8.4 s (stood up); the casualty settled at 6.4 s |
| **E** | ⭐ **WHERE he is put down:** at the same spot as **B** (1.2 m ahead, 0.55 m right, across, head to the right) — so the IG's laid-down body and HROT's position are one | ⚠ today HROT's spot is ~1.5 m from where the clip leaves him, and the IG must jump to HROT's (the client never masks HROT's state) |

⚠ A stationary carrier (`Carrying`, speed 0) is drawn with the user's **Carrying** clip (standing, holding him) — no ask.

## ② The ask — the RISE after a shocked knockdown

| # | ask | the clip's number |
|---|---|---|
| **F** | ⭐ **after a SHOCK knockdown (a blast — the companion note — or a round's hit shock, CE-2571) the man needs 5.0 s to get up**, unable to move or fire, and then **2.6 s unsteady on his feet** (slow, no aimed fire) | Getting Up — shocked: lying face down dazed to 1.5 s, pushes himself up 1.5 – 4.5 s, **on his feet at 5.0 s**, hand to his head to **7.6 s**; he ends ~0.6 m back from where his head lay |
| **G** | ⭐ the IG's lean on HOW: **`KnockedDownUntil` includes the rise** (the man is ON HIS FEET at `KnockedDownUntil`: a shock knockdown is at least 5.0 s), and the unsteady 2.6 s after it is the existing **`EffectState.StunnedUntil`** | ⭐ no new field: the IG plays the get-up so its 5.0 s mark lands on `KnockedDownUntil`, and the unsteady part while `StunnedUntil` runs. ⚠ Today's seconds (`BodyZones.cs:404-407`: torso 8 / 5 s, head 3 s) are long enough for the torso, ⛔ too short for the head (3 s < 5.0 s) |
| **H** | the SHORT knockdowns stay short — a jolt aboard (1.5 s, `RiderJolts.cs:31`), a bite (0.3 s), a stumble: a plain quick rise (~1 – 1.5 s), not the shocked one | the IG keeps its plain get-up for these |

## ③ What the IG does already (U-75)

The carry, the stationary hold and the put-down pair are drawn; the pick-up (the pair backwards, or the user's **Lifting Object** clip) is on every
body's kit and is switched on as soon as HROT gives it time (**A**). The get-up is on every kit, waiting for the gateway to carry `KnockedDownUntil`
(gateway note `docs/clients/NOTE-2026-12-30-Unreal-KnockedDownUntil-On-The-Person.md`, SimNetGateway main `f0125fe`).
