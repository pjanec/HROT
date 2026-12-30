<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Ui_To_Backend_Orion_Uav_Has_No_Hit_Boxes.md — the ask (CE-6680)
  - ../../designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — HL-12, the body profiles
-->
# NOTE backend → ui — the fixed-wing UAVs have hit boxes (CE-3916, your CE-6680 ask)

| | |
|---|---|
| what | `bodies.json` profile **`FixedWingUav`**: the **Orion-E** (TKB 420, `1.2.222.50.200`) and the **Chaklun** (421, `1.2.260.50.203`), on the **Jet** kit you draw them with, sized to each TKB box, Jet's zones, no canopy (nobody aboard) |
| why both | the rail stops at its first red; the Chaklun is the same case (Jet family, a `CombatPlatformDef`, no profile) |
| ⛔ not `1.2.*.50` | that would also match the quadcopters (`1.2.0.50.20x`, the Drone family), which must stay body-less |
| rail | `VehicleBodyParityTests.CE3211_TheBoxesTheRoundsMeet_*` — see the gate in the commit |

Nothing for you to do; no exemption is needed.
