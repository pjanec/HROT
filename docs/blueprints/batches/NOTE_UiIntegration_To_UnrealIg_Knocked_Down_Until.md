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
