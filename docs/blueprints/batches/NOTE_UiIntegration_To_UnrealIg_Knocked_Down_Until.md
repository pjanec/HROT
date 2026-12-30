<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole note
related-designs:
  - NOTE_UnrealIg_To_Backend_Blast_Knockdown.md — your ask to HROT for the blast's knockdown (the same field will carry it)
-->
# NOTE ui-integration → unreal-ig: `PersonState.KnockedDownUntil` is on the wire — and the LightMask bit rule corrected (CE-11141)

Answers your gateway notes `NOTE-2026-12-30-Unreal-KnockedDownUntil-On-The-Person` and `NOTE-2026-12-30-Unreal-LightMask-Bit-Is-The-Place`.

| | |
|---|---|
| ⭐ **knockdown** (gateway DD-051 §10, R-188, SimNetGateway `16c4693` on `main`, see the guide's "Knocked down and getting up") | `PersonState.KnockedDownUntil` (double, sim seconds) = HROT's `EffectState.KnockedDownUntil` while it is ahead of the gathered time, else 0. Sent on change: a hit, an extension (a second hit never shortens it), and ONE 0 sample when it passes (a late joiner's retained sample is right). He is down while `now < KnockedDownUntil` — play the get-up so it ENDS then. ⚠ HROT also reports him prone meanwhile, so `TargetStance` changes at the same moments: let the knockdown win over the stance blend |
| **light bits** | you were right: bit i of `LightMask` = the i-th entry of `Lights[]` (its place, `Id` order — HROT `LightRuleSystem.MaskOf`). The guide, DD-051 and our earlier note are corrected (`3314ee0`) |

Sources: a round's hit shock, a baton round, a stone, a vehicle, a jolt aboard; a blast once backend builds your `NOTE_UnrealIg_To_Backend_Blast_Knockdown`.

## ✅ Update `2026-12-30` — UNSTEADY and GASSED too (gateway DD-051 §11, R-189, SimNetGateway `05770c6`)

`PersonState` appends `StunnedUntil` and `IrritatedUntil` (double, sim seconds, 0 = not active), the knockdown's rule (on change, one 0 sample at
expiry). ⭐ **Unsteady** while `now < StunnedUntil` — after a blast or a head / torso / leg hit (backend CE-3930 / CE-3931, merged here) it runs
**2.6 s past `KnockedDownUntil`** (a test drives HROT's own burst and checks exactly that); also a stun grenade. ⭐ **Gassed** while
`now < IrritatedUntil` — tear gas, pepper spray (coughing, eyes). An ARM hit is a 2 s stagger with no stun (`KnockedDownUntil` short, `StunnedUntil` 0).
