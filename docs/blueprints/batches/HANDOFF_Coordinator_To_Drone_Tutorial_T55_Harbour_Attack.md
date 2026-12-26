<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — the demo this tutorial teaches (its §3a: the hatch release, CE-19028 — yours)
  - docs/designs/naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — the ship's defence side
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R45
-->
# HANDOFF coordinator → drone: tutorial T55 The harbour attack (CE-13225, reserve R45)

Dispatched at `fea8b197aa` (coordinator). Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"we can ask drone lane which is free for the harbor attack,
including missile amd ram boat attack and the drone release and giving them their target zone"*.

⚠ **Two exceptions, both the user's, both only for this tutorial:** ① a tutorial walked by a lane other than ui / tutorial (R-4439); ② the FPV RELEASE from the
carrier and the FPVs' TARGET ZONE are in scope (R-4445 otherwise keeps FPV work out). ⛔ Still out: authoring or tuning how an FPV attacks (CE-13084 /
CE-13087 / CE-13091 stay paused). ⛔ If a tool or a safety filter refuses a step, **record which step and stop that part** — never route round it; report it.

⭐ Start: merge `origin/coordinator` (you are behind it), push an empty `chore: started` commit.

| | |
|---|---|
| **teaches (edited in the UI only)** | the harbour attack as the editor builds it: the support ship at the quay with her gangway down, unmanned guns on the quay and on her deck, their gunners inland, the alarm; three crewless boats each given their own plan that waits for the others' — the **drone carrier** stops and **releases its four FPVs** and they are **given their target zone**; the **missile boat** fires its two missiles; the **ram boat** runs to the ship's side and is set off; the alarm, the gunners running (one up the gangway), a gun opening fire |
| **model scenarios** | `usv-harbour-attack` (the show — its F1–F10) · `usv-hatch-release` (your CE-19028, 22/22) · `usv-orders` · `usv-plans-wait` · `gw-gunner-runs-aboard` · `gw-gangway-boards` — check them green at the start (PLAN §1) |
| **answer key** | `tut-55-harbour-attack` — the show's rows as the walked stage reproduces them |
| **done** | PLAN_Tutorials §1 ①–⑥: walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh tut-55-harbour-attack`. Realism rows (R-3130). ⭐ R-4443: `--smoke` once before you report |
| **not yours** | the Unreal side of the demo (CE-19033…19035 — burst, damaged ship, the filmed show) stays with unreal-ig |
