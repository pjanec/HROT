<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §12 / IR-8, IR-9 OWN the medic (kneel, GestureKind.Treating NEW) and the stretcher; stage E is unreal-ig's (the Treating gesture's look)
  - NOTE_UnrealIg_To_Backend_City_Models.md — the stretcher (ask C) and the paramedic / doctor body (ask D)
-->
# NOTE unreal-ig → backend — the WOUNDED lie alive, the STRETCHER, and the medic's TREATING pose

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-29`: *"animations laying for wounded people"* · *"usable as a medic treating the wounded
lying patient"* · *"the Laying Sleeping might fit also the laying on the medical stretcher"*.

## ① Built in the IG (`U-69`), from what HROT already sends — no ask

| HROT state (`PersonState`) | the IG draws |
|---|---|
| `Injury = Incapacitated` | the fall as before (`Dying` / the death of his stance), then after 3 s a **living lying loop** — breathless, nodding, moaning, writhing, picking at his shirt, lying still — one per man (by his entity id) |
| `CarryMode = Stretcher` (a live man) | lying on his back, resting (`Laying Sleeping`) |
| `Injury = Dead` | unchanged — the death, held |

⭐ Every body has the set (the soldiers, the crowd, the insurgents, the firefighter, the seven new bodies). Also on every kit, unused until you send it:
a tonic **seizure**, a **dying** spasm, **unconscious**.

## ② Asks

| # | ask | the IG's lean |
|---|---|---|
| **A** | ⭐ the medic's **`GestureKind.Treating`** (IR-9 plans it) on `PersonState.Gesture` — the IG draws it kneeling over the casualty (the user's clip) | ⭐ the gesture plus `PersonAim` / `LookTarget` at the casualty, so the IG turns him to face the man he treats |
| **B** | where a casualty **on a stretcher** is, while it is carried or loaded: his body's position at the stretcher's deck (~0.85 m) or the stretcher entity's pose (City Models note, ask C) | ⭐ HROT places the man (and the stretcher) — the IG never moves him onto it |
| **C** | if HROT tells apart a **seizure / unconscious / dying** casualty (triage, IR-8), say how and the IG uses the matching clip | today all incapacitated men get the lying loops |
