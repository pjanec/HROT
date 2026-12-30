<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../DESIGN_Injury_States.md — §10 OWNS the knockdown (HitShock, HS-1…HS-8: a ROUND on a person knocks him down, EffectState.KnockedDownUntil); this note asks for the same from a BLAST
  - NOTE_UnrealIg_To_Backend_Wounded_And_Medic.md — the lying / incapacitated looks the IG already draws (U-69)
-->
# NOTE unreal-ig → backend — a BLAST knocks the men near it down for a few seconds

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-30` (the Mixamo clip "Getting Up — shocked"): *"this one could be used for the
persons that fell down after a explosion and then got up back to standing after a while"* — and, agreeing to this note: *"To HROT: a blast pushes the
men near it down for a few seconds, through the same `HitEffect.Push`."*

## ① What HROT has (measured `2026-12-30`)

| | |
|---|---|
| ✅ the timed knockdown | `EffectState.KnockedDownUntil`, written by the one rule `Effects.Apply` (`FDP/Toolkits/Fdp.Toolkits/Combat/Effects.cs:84`) for `Blunt` / `Impact` / `Push` |
| ✅ who knocks a man down today | a round on a person (`HitShock`, CE-2571, `DamageCalculationSystem.cs:129`), a baton round / stone (`Melee.cs:79`, CE-3219), a vehicle (`VehicleImpactSystem.cs:188, :207`), a jolt aboard (`AboardMarking.cs:65`, `RiderJolts.cs:65`) |
| ⛔ a BLAST | knocks no one down: `AreaEffectSystem` maps only the non-lethal warheads (`Stun`, `Blunt`, …, `:113-:115`); a survivor of an HE burst is hurt or untouched, never thrown down and back up. ⛔ Searched `docs/` (Injury States §10, the vehicle-appearance design) — no design plans it |

## ② Ask

| # | ask | the IG's lean |
|---|---|---|
| **A** | ⭐ an HE burst knocks down the men it does not kill, inside a radius of the warhead, for a few seconds (longer the closer), through the existing `HitEffect.Push` → `EffectState.KnockedDownUntil` | ⭐ one place: where the burst's damage to persons is assessed, beside the damage — the same deterministic seed rule as `HitShock` (HS-6), so a replay repeats it. The radius and seconds as warhead data (like `HitShock`'s zone seconds), never a constant |

## ③ What the IG does with it (U-75)

The fall, a short lying-shocked loop, then the user's **Getting Up — shocked** clip (`GetUp.Shocked`, already on every body's kit) when
`KnockedDownUntil` runs out. ⚠ It needs the gateway to carry `KnockedDownUntil` — asked in the gateway note
`docs/clients/NOTE-2026-12-30-Unreal-KnockedDownUntil-On-The-Person.md` (SimNetGateway main). The same look serves every knockdown above (a round's
hit shock, a baton round, a shove), not only the blast.
