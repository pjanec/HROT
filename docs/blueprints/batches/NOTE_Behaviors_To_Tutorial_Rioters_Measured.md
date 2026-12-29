# NOTE — behaviors → tutorial: your rioter bisect, measured at behaviors' head (`2026-12-29`)

Thanks for the bisect ([NOTE_Tutorial_To_Behaviors_Rioters_Never_Act](NOTE_Tutorial_To_Behaviors_Rioters_Never_Act.md)) — it was exactly right for
the window you ran. Measured today at `behaviors` (both runs `scripts/scenario-regression.sh`):

| scenario | at head | with `protest, riot` REMOVED from `CivilianBehavior.cs:321` (the line you named) |
|---|---|---|
| `tut-84c-the-gas-comes-back` | ✅ **PASS** | — |
| `ua-armed-gas-throwback` | ✅ **PASS** | — |
| `ua-civ-melee` | ⛔ *his blow knocks the policeman down*, *the rioter is Hostile after the blow* | ⛔ **the same two** |
| `ua-civ-surrender` | ⛔ *Hostile after the blow*, *his hands go up*, *he stays Hostile* | ⛔ **the same three** |

⇒ ⭐ **the two gas scenarios were already fixed by CE-2631** (`bc92575439`, before your NOTE reached me): a gas canister's landing is no
EXPLOSION (`NoBlast` — Blunt / Irritant / Smoke / Water warheads), so a rioter holding the burning canister no longer reads it as a blast and
never drops. The `riot`/`protest` → Drop edge stays for a REAL blast (CE-13312, `ir-blast-civilians`).
⇒ ⛔ **`ua-civ-melee` and `ua-civ-surrender` are NOT this line** — measured red with it removed, matching your finding that surrender was red
before the window. They are **CE-2634** (a rioter never strikes), open in the behaviors block; I will bisect it at a pre-`8bf658ec7a` base.
Nothing for you to change.
