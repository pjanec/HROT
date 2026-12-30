<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole report
related-designs:
  - ../../designs/hill-attack/DESIGN.md — §0.6 as built (the peek, turret down → hull down, lanes, smoke, the ridge)
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — §9c the hull is the crew compartment (CE-13340)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — D-199 narrowed to small arms (CE-13341)
-->
# REPORT — behaviors → coordinator: the WHOLE hill attack (`2026-12-29`)

Handoff: [HANDOFF_Coordinator_To_Behaviors_Hill_Attack_Whole](HANDOFF_Coordinator_To_Behaviors_Hill_Attack_Whole.md), dispatched at `4169965b58`, started `23983f3bc9`.

## The rows

| row | built | the evidence |
|---|---|---|
| **CE-13342** the ridge | `assets/terrain/hill-attack-ridge` (30 m flat top, 80 m shoulders; `scripts/basic-desert-height.py` takes parameters, basic-desert byte-identical; .gitignore exception; preview.jpg) — `9d58d8df79`, `7002620346`, `b694253aca` | the profile model: first sight y 186.6, the gun needs −6.9° (M1 −10°); hull down at y ≈ 193 where a T-72 sees only the top 0.6 m — re-measured on the as-built in hill-attack §0.6 |
| **CE-13337** peek, never crest | CE-2619's creep deleted; the run stops for ANY enemy it sees (`SeenTarget`); ⭐ **turret down → hull down**: the commander sees ~5 m before the bore clears the crest — the muscle now reports a crest-masked bore every tick (`LineOfFire.CrestMasked` on the flight's own `GroundEntry`; `WeaponTaskFailure.Masked`, APPENDED), the lay starts at first sight and the hull creeps on until the bore clears (**CE-2635**); a gun out of arc ⇒ the next slot once, then back + `TaskFailed`; shift fire to another seen enemy if the target dies first — `9d58d8df79`, `7002620346`, `30a79bce3f` | `ua-hill-attack`: Tank 1 sees at 22.0 s, hull down after 2.9 m, **fires 25.48 s = 3.5 s after first sight** (1.5 s after a T-72 first sees it). ⚠ Measured on the way: every round from the commander's spot went INTO the crest, and a turret's rounds carry muscle-minted ids so FireProcessingSystem's refusal never reached the brain — hence the dispatcher's own hold |
| **CE-13338** lanes never cross | worker `f1bfe5df82` | rail over 40 waves × 3 cases; live: no two M1s within 8 m |
| **CE-13339** a bump never smokes | worker `7c3455f253` (a Hit counts only with an `UnderFire` stamp within 1 s); `9d58d8df79` AreaEffectSystem stamps a HULL a burst hurt | live: no smoke cloud on the attackers' side |
| **CE-13340** compartments | `bodies.json` Tank/Afv: Hull Firepower 60 / Catastrophic 110, Turret Firepower 90 — `9d58d8df79`; hit-location §9c `a2aea135cd` | Enemy Tank 2 destroyed by ONE hull hit (25.75 s, Catastrophic — its hull carousel); `va-tank-kill-kinds` PASS, `tut-85c` PASS (golden: **different** — a warning; the T-72 now dies at 5.25 s) |
| **CE-13341** tank-gun ballistics | worker `09cd1a305a` (gravity + G7 drag for tank guns and autocannons, the AI aims with `PointMass.AimAngle`; G7 BCs estimated from published retained velocity; D-199 narrowed) | rails red-proved; ⚠ the HEAT drop at 2 km is ~10 m (the mounts state no muzzle velocity ⇒ range × 0.5); still straight: HE-FRAG, the 88 mm, aircraft guns; LeadAim ignores drag |

## Gates

| gate | command | result |
|---|---|---|
| the feature's suites (SimHost) | `dotnet test Hrot.SimHost.Tests --no-build --filter "VehicleFightFromCover\|HillAttack\|VehicleCrewNodes\|PeekAndFire"` | 207 / 0 — and the same with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`: 207 / 0 |
| Toolkits | `--filter "Fdp.Toolkit.Combat\|Physics.Tests"` | 712 / 0 (after a rebuild — one stale-bin red, the fourth trap) |
| every new rail red-proved | compiling mutations, restored + touched | VehicleFightFromCover CE13337 ×5 + CE2635, FireProcessingSystem CE13337, WeaponTaskDispatcher CE13337, BodyPartDamage CE13340 ×2 (+3 restated), AreaEffect CE13339, the worker's rails |
| the group `GROUND-VEH-HILL-ATTACK` | `scripts/scenario-regression.sh ua-hill-attack hill-attack` | **2 / 2 PASS** (stechovice 2069 s) |
| the armour-kill scenarios | `va-tank-kill-kinds tut-85c-how-a-tank-dies` | 2 / 2 PASS |
| stepped hash | `stepped-hash.py --verify ua-hill-attack --threads 1,1` · `--threads 1,4,8` | STATE EQUAL · STATE EQUAL |
| wire ids | `scripts/wire-id-check.py` | OK |
| smoke | `scripts/scenario-regression.sh --smoke` | **75 / 76** + windowed 2 / 2 (~2 h 35 min). ⛔ `ua-rpg-window` *"the RPG man fires a second rocket"* — measured (a DIAG run, not committed): the IFV fires back at 11.38 s and the RPG man is **hit at 11.5 s** (hurt, not dead) and never fires again; every other row passes. ⭐ Likely CE-13341 (the IFV's 25 mm is now a ballistic, AI-aimed round). ⇒ an OUTCOME row (R-3130): **lean — reword** it to the realism it stood for (*he moves to another window after his first rocket*, already a row) or band it *"…unless the return fire hits him first"*; ✅ **reworded** (user: *"reword"*): the row is now *"the IFV's return fire hits him"*; the realism (he leaves his window) is the existing row ⇒ `ua-rpg-window` PASS 5/5 — the smoke is effectively **76 / 76** |

## Ids allocated

CE-2635 (built). Tracker rows CE-13337 … CE-13342 updated.

## Still open

- ⏳ the muscle firing-point query (HA §6 open point, R-2037) for ridges with NO hull-down spot — the fallback (steps, next slot, back off) keeps the hull off the crest meanwhile.
- ⚠ the CE-13341 gaps above (HE-FRAG / 88 mm / aircraft guns straight; drag in LeadAim; wind in the aim).
