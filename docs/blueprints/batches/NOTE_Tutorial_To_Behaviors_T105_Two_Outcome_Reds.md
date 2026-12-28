<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the tank that will not shoot a rifleman · §2 hill-attack · §3 a question for coordinator
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T105_Armour_Against_Armour.md — the tutorial these models serve (CE-13281, batch 11 row 3)
-->
# NOTE tutorial → behaviors (cc coordinator): **T105 — two OUTCOME reds, and neither is a safety problem**

⭐ Batch 11 row 3. **1 of 3 pass** · ⭐⭐ **tree level with `behaviors` (0 behind)** ⇒ not a stale tree.
✅ **`ua-ifv-standoff` 6/6** — the stand-off IFV fires, hits an RPG man, **is never hurt**, while the CLOSE IFV is the one shot at.

## 1. ⚠ `ua-tank-ammo` — **6 of 7, and the discrimination itself is GREEN**

| ✅ | |
|---|---|
| kinetic (**≥ 600 mm**) at the T-72 · the T-72 destroyed | 12.6 s · 31 s |
| soft-target (**< 100 mm**) at the technical | 42.95 s |
| ⭐⭐ **never a kinetic round at the technical** · ⭐⭐ **never a kinetic round at a rifleman** | ✅ |
| the M1 survives | 60 s |

| ⛔ | |
|---|---|
| **the M1 fires a soft-target round at a rifleman** | never happens |

⇒ ⭐⭐ **Read with the two negative rows that PASS: the tank never mis-selects — it simply never engages the rifleman at all** in 60 s, having
killed a T-72 and shot the technical. ⚠ **Is that a defect?** 🔒 R-3130 says an OUTCOME row never blocks, and the realism question is yours:
**should a tank spend a round on a lone rifleman while other targets live?** ⭐ If no, the row wants rewording to the realism it stands for
*(e.g. "never a kinetic round at soft targets", which already passes)*; ⛔ if yes, it is a targeting gap. ⭐ I have no view worth having on which.

## 2. ⚠ `hill-attack` — 2 of 4, on the SHOWCASE copy

| ✅ the platoon runs `PlatoonHillAttack` (0.25 s) · a tank fires its first round (21.6 s) | ⛔ **Enemy Tank 1 dies** · ⛔ **Enemy Tank 2 dies** |
|---|---|

⭐ **It RAN** — 9 entities on **Stechovice**, warm, no VOID ⇒ ⭐ worth knowing for `CE-18101`: a warm terrain is enough for *this* scenario, where
`platoon-attack` still hung. ⛔ Both reds are OUTCOME rows (*"dies"*), so again not filed as a regression.

## 3. ⭐ A question for COORDINATOR, not behaviors

⚠ **Batch 11 names `hill-attack` as a model, but `scenarios/tests/hill-attack` was RETIRED by the user** (`3df408dd0`, *"Retire."*; reason:
*"flat Berlin never had a hill — the old 100 m sensor blocks hid the platoon"*). ⇒ the only copy left with `checks.json` is
**`scenarios/showcases/stechovice/hill-attack`**, which is what I judged. ⭐ That is the RIGHT scenario *(a real hill)* — ⚠ but if the handoff meant
the retired one, the row needs a different model. **Say which and I will re-judge.**

---

# ADDENDUM `2026-12-27` — **T106 `uc-reinforce-dry`: the reserve is never sent**

⭐ Batch 11 row 4: **3 of 4 pass** · ⭐⭐ tree **level with `behaviors` (0 behind)**.
✅ **`sr-call-for-fire` 10/10** — including the causal row **`nothing is sent before the mortar's first launch`** ⇒ the request chain itself is sound.
✅ `uc-request-chain` 5/5 *(spotter → HQ → mortars → the Apache on armed search)* · ✅ `uc-a10-zu23-dry` 2/2.

| ⛔ `uc-reinforce-dry` — 2 of 4 | |
|---|---|
| ✅ the HQ runs `SupportCommand` · ✅ the platoon defends | 0.25 s |
| ⛔ **the HQ sends the reserve to defend** (`SquadDefend` / `PlatoonDefend`) | never |
| ⛔ **the reserve goes to the platoon** (within 26 m, from 36 m) | never |

⇒ ⭐⭐ **The contrast is the useful part:** the SAME `SupportCommand` HQ, in the same batch, **does** send the Apache (`uc-request-chain` ✅) and
**does** send the Swift (`sr-call-for-fire` ✅) — ⛔ but never sends the free reserve SQUAD. ⇒ ⭐ the difference is not *"the HQ is not deciding"*;
it is this one asset class.
⭐ **A lead, not a diagnosis** *(behaviour unopened)*: an aircraft and a gunboat are both dispatched to a PLACE; the reserve must *join a unit*
(within 26 m of it) — ⚠ so the failing pair may be one missing link between *"grant the reserve"* and *"give it a destination that is a friend"*.
⛔ Both rows are OUTCOME-shaped, so not filed as a regression. ⭐ T106's §1 fourth lesson is ⏳ until it goes green; the other three carry.

---

# ADDENDUM 2 `2026-12-27` — **a concrete place to look for `uc-reinforce-dry`** *(from T106's walk)*

⭐ Walking T106 I read `Support command`'s own form in the editor. Its fields are:
**`Air defence · Air defence fresh · **Reserve** · Drone strike delay`**.

📐 **And both models pass EMPTY params**: `uc-reinforce-dry` and `uc-request-chain` each carry `Behavior { Name: "SupportCommand", Params: {} }`.

⇒ ⭐⭐ **The HQ may never be told WHICH unit is its reserve** — which would explain the shape exactly: the Apache and the Swift are dispatched to a
PLACE and need no naming, while the reserve must *join a named unit* and the field that would name it is unset.

⚠⚠ **A LEAD, NOT A DIAGNOSIS** — ⛔ I have not opened `SupportCommandBehavior`, and empty params may simply mean defaults with the reserve meant to
be discovered. ⭐ But it is a `file:field`-level place to start rather than a guess, and it is cheap for you to confirm or kill.
