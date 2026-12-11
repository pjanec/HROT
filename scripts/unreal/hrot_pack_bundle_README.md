# {{NAME}}: HROT editor + SimNetGateway + Unreal player station

This bundle runs the **{{SCENARIO}}** scenario on any Windows PC. Nothing has to be installed and no internet connection is needed.

| part | what it is | built from |
|---|---|---|
| `hrot\` | the HROT editor (`Hrot.ClusterRunner`), with the gateway as its extension in `hrot\extensions\simnetgateway\` | HROT `{{HROT}}` · gateway `{{GATEWAY}}` |
| `dotnet\` | a private .NET runtime {{DOTNET}}, used only by the launchers below | — |
| `data\shared\` | HROT's content: scenarios, terrains, models, macros. Recordings and run state are written to `data\nodes\` and `data\shared\exercises\` | — |
| `unreal\` | the Unreal player station (packaged, encrypted), with the **{{TERRAIN}}** terrain package only | client release {{CLIENT}} |
| `config\simnetgateway.json` | the gateway's DPS settings: domain **5**, partition **ig-live** | — |
| `prereqs\vc_redist.x64.exe` | Microsoft VC++ runtime. Install it once if a program says a `VCRUNTIME…` / `MSVCP…` DLL is missing | — |

Packed {{DATE}} by `scripts/unreal/hrot_pack_bundle.ps1`.

## Requirements

- Windows 10 or 11, x64; a DirectX 12 GPU (the Unreal station); **32 GB RAM recommended**: Štěchovice is large (measured: HROT about 7 GB, the Unreal station about 3.5 GB).
- About 15 GB of free disk for the unpacked bundle and its recordings.
- Unpack to a path **without spaces or accents** if possible, e.g. `C:\HROT\{{NAME}}`.

## Run it: one PC, four steps

| # | do | what you see |
|---|---|---|
| 1 | double-click **`1-start-hrot.bat`** | a console window, then the HROT editor window. Leave the console open: closing it closes HROT |
| 2 | when the editor window is up, double-click **`2-load-scenario.bat`** | it loads `{{SCENARIO}}` as a **live exercise**, which is **recorded**. It retries until the editor is ready and prints the status when loaded (about 1 minute). The units appear on the map |
| 3 | double-click **`3-start-unreal.bat`** | the Unreal window. It waits on a start level until the editor sends it the session, then loads Štěchovice (about 1–3 minutes the first time) |
| 4 | press **Play** in the HROT editor (or run **`4-play.bat`**) | time runs; the Unreal station shows the battle |

The editor can also load the scenario itself; `2-load-scenario.bat` is just the quick path. To load a different scenario:
`2-load-scenario.bat showcases/stechovice-rf` (an extra observer with a laser rangefinder and binoculars).

## Playing a unit in Unreal

- Click a unit (or right-click it for its menu) and press **P** to play it. Only the units the scenario marks playable are offered (the Blue ones in Štěchovice).
  Then move with **W A S D** and the mouse; the left mouse button fires.
- **F**: use (tap) or the use list (hold, then 1–8); aim the crosshair at what you use.
- **B / Shift+B**: look through the unit's devices (rangefinder, binoculars, RWS console) and back to the eyes. While looking through a device, the left mouse button clicks its on-screen HUD.

## Replay

Stop or pause the live run in the editor, then open the exercise recording from the editor's exercise recordings list. The recording lives in `data\` beside the launchers.

## Unreal on a second PC (not tested)

Copy the whole bundle to both PCs. Run HROT (steps 1, 2, 4) on one and `3-start-unreal.bat` on the other. The station and the gateway talk
over **DDS (multicast UDP), domain 5**: both PCs must be on the same LAN segment and the Windows firewall must allow `HrotUnreal.exe`
and `dotnet.exe` (the first run asks; answer *Allow* for private networks).

## When something does not work

| symptom | cause / fix |
|---|---|
| Unreal stays on the start level ("waiting for the station's Session") | HROT has no live exercise loaded (step 2), or the firewall blocks DDS. Check `hrot\` console for `[Extensions] extension 'simnetgateway': refused` (a gateway built for another HROT; repack the bundle) |
| `2-load-scenario.bat` keeps retrying | the editor is still starting, or another program uses port 8111: set `HROT_DEBUG_API_PORT` to another port in the console before running both `1-` and `2-` |
| a missing-DLL message | run `prereqs\vc_redist.x64.exe` |
| HROT closes with an out-of-memory error | close other programs; Štěchovice needs the RAM listed above |

Logs: HROT prints to its console window. Unreal writes `unreal\HrotUnreal\Saved\Logs\HrotUnreal.log`.
