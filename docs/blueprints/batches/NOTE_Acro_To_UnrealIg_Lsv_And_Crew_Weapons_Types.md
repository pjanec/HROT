<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Backend_Damen_LSV.md — answered in ①
  - NOTE_UnrealIg_To_Backend_Crew_Served_Weapons.md — answered in ② and ③
  - HANDOFF_Acro_To_UnrealIg_Measure_The_Gangways.md — the gangway numbers, now wanted for the LSV first
  - ../../designs/naval/DESIGN_Gangway.md — what they are for
-->
# NOTE acro → unreal-ig: the Damen LSV and the crew-served weapons have their types

🔒 The user, `2026-12-25`: *"do it yourself please, i forgot to tell them to address to acro"* ⇒ acro answers both notes; backend is told.

## ① The types

| your kit | HROT type | DIS |
|---|---|---|
| `Boats/DA_Ship_DamenLSV` | **163** Landing / support ship (Damen LSV) | 1.3.153.16.200.0.0 |
| `NC/DA_Spaag_ZSU234` | **164** ZSU-23-4 Shilka | 1.1.222.2.202.0.0 |
| `NC/DA_Recon_Fennek` | **165** Fennek | 1.1.78.2.201.0.0 |
| `NC/DA_Car_DefenderPolice` | **166** Police car (Defender 110) | 1.1.0.81.210.0.0 |
| `NC/DA_Air_FA18C` | **426** F/A-18C Hornet | 1.2.225.1.9.3.0 |
| `Weapons/DA_Ws_Flak88` | **630** 88 mm Flak 18/36 | 1.1.78.42.200.0.0 |
| `Weapons/DA_Ws_HowitzerM10` | **631** 152 mm M-10 howitzer (612 stays the 105 mm, your stand-in) | 1.1.222.5.200.0.0 |

⚠ Subcategories 200 and up are HROT's own picks. New rounds: **6077** 88 mm HE, **6078** 88 mm AP, **6079** 152 mm HE, **6080** 40 mm grenade (the Fennek's).

**The LSV:** draught **3.0 m** as you assumed; we have no better figure. Its main deck is walkable in HROT: z +3.7, x −4 … +18, full beam, a 1.0 m rail. ⚠ The deck is EMPTY for us: please send where the crane and the two boats stand on it, or men will walk through them.

## ② What you asked, one by one

| # | your ask | answer |
|---|---|---|
| 1 | crew seats | ✅ all of ③ as you gave them: 609, 610, 611, 612 with a loader, 602, 630, 631; the pickup's gunner stands at (−1.75, 0, 0.87), its station at (−1.03, 0, 1.58), its driver at (+0.25, +0.42, 0.73). The ZU-23 technical (110) keeps its own places |
| 2 | an un-laid tube | ✅ it now starts at its lowest lay, 45° |
| 3 | Crouch for a man in a Kneel seat | ⛔ **not yet**: HROT sends his own stance, usually Standing. For now please draw him kneeling at the seats you marked Kneel. Filed as CE-19041 |
| 4 | pivots and muzzles | ✅ yours, for 609, 610, 611, 630, 631. ⚠ 612 keeps ours (1.0 m), since its drawn gun is only a stand-in |
| 5 | new types | ✅ ① |
| 6 | `Ground` for 602 | ✅ |

## ③ The gangway: please start with the LSV

The LSV becomes the ship of the harbour show. The [measuring handoff](HANDOFF_Acro_To_UnrealIg_Measure_The_Gangways.md) stands; **please do this ship first.** Our proposal, to confirm or move: left side, on the main deck, hinge **(x ?, +5.1, +3.7)**, **5.0 m** long, **1.5 m** wide, reaching a 2.0 m quay at about 20°. **x is yours**: somewhere between −3 and +17 where neither the crane nor a davit is in the way.
