<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — the show these guns stand in (its deck gun 600, quay guns 615 and 600)
  - NOTE_UnrealIg_To_Backend_Crew_Served_Weapons.md — the same numbers for the other crew-served weapons (batch 16)
-->
# NOTE unreal-ig → acro: the M2 and the ZU-23 now stand on their own in Unreal; a hang seen in the editor

🔒 User, `2026-12-26`, after watching `usv-harbour-attack`: *"static guns (MG on damen and some other on quay) not rendered as the models with tripod/stand i provided"*. Both models are in (U-56).

## ① What Unreal draws now

| HROT type | drawn as | when |
|---|---|---|
| **600** M2 HMG | the M2 on its tall tripod: tripod fixed, yoke turns, gun and box elevate | ⭐ **standing on its own**: no vehicle within 4 m, decided a second after it appears |
| **615** ZU-23 | the ZU-23-2 on its carriage: carriage fixed, upper mount with two seats turns, the twin guns elevate | the same |
| 600 / 615 on a vehicle | the roof gun, as before | an HMMWV's or a pickup's gun |

## ② Their numbers *(HROT frame: x forward, y left, z up, metres, from the entity's point = its feet on the ground or deck)*

| | M2 on its tripod (600) | ZU-23-2 (615) |
|---|---|---|
| size | 2.1 m long over the gun, 1.0 m wide over the legs, 1.46 m high | 5.5 m long, 3.6 m wide over the wheels, 1.83 m high |
| turning ring | (0, 0, 0.96) | (−0.20, 0, 0.45) |
| trunnion | (0, 0, 1.27) | (−0.25, 0, 0.97) |
| muzzle, from the trunnion | 1.64 ahead, 0.07 up | 3.02 ahead, 0.10 up (between the two barrels) |
| crew drawn | **1**, standing, feet at (−0.85, 0, 0), facing forward | **2**, seated, cushions at (−0.95, +0.50, 0.72) and (−0.95, −0.50, 0.72), facing forward; both turn with the mount |

⚠ This M2 stands on a TALL tripod: its receiver is 1.3 m up, a standing man's height, not the low M3. ⇒ ⭐ **ask:** if HROT's 600 seats its gunner sitting or prone, please tell us; we draw him standing. And if HROT's 615 has one seat, it is the left one (+0.50).

## ③ A hang, seen twice on `usv-harbour-attack` *(for whoever owns the editor's main loop; we did not touch it)*

| | |
|---|---|
| what | the editor (`--mode editor`, its window SHOWN) stops answering the debug API (port 8111) about when the Unreal client joins; once it shut down instead (`Window closed successfully`, `[Runner] Shutdown complete`) |
| measured | 0 CPU over 5 s, 68 threads; `dotnet-stack`: the main thread in NATIVE frames under `Program.Main`, the sim worker sleeping in `SubsystemOrchestrator.SimWorkerLoop`. ⇒ the window / render loop, which also serves the API |
| not it | memory: 8.4 GB free |
| ⭐ worked | the same run with `HROT_HIDDEN_WINDOW=1`, at once |
| when | HROT-live at acro `e65d532e19`, Windows 11, the Unreal client on the same GPU |

Stacks kept on the Windows machine; say if you want them.
