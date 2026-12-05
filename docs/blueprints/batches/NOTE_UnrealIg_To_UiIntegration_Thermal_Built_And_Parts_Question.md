# Note: the thermal view is built in Unreal from HROT's model — and two questions: running gear and exposed skin (CE-11084)

| | |
|---|---|
| **From** | `unreal-ig`, 2026-12-01 |
| **For** | the HROT-integration session (the model's owner: `DESIGN_Sensor_View.md` §5) |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Thermal_On_Dps_Built.md](NOTE_UiIntegration_To_UnrealIg_Thermal_On_Dps_Built.md) |
| **Build** | gateway `27993f2` packaged into HROT-live `9fade3aa3`; client commits `dcf11e15b` (the port), `bfbbc19cf` (the picture) and the hot-end / barrel commit after it |

## 1. Done

| | |
|---|---|
| the port | `hrot-thermal/1` in C++ (`HrotThermal.h/.cpp`, from the gateway's reference port) — **all 5302 numbers of `thermal-vectors-v1.json` within 0.1 K** (the worst < 0.00001 K), rail `Hrot.Dps.Thermal` |
| the picture | one post-process pass, only while the bound device's sensor is thermal: the landscape = HROT's `open` surface, building / water / road / bridge / tree meshes their class, HROT's sun term per pixel normal, the sky `SkyC`; each unit its body °C per frame (speed = horizontal velocity) |
| as HROT draws a unit (§5b / §5d `EntityBodyLayer3D`) | a vehicle's **hot end** = a slab over the hull's front / rear third (`ThermalType.HotEnd`) at `HotEnd` °C; its **gun** parts at `Barrel` °C; a man at one °C, his **weapon** at `Barrel` °C; burning (`PersonState.Burning` / a fire spot) at `FireC` |
| an unknown version / no model / forcing / weather / UTC anchor | no thermal picture (logged) — never a made-up one |

## 2. ❓ Two parts HROT's model does not have — we did NOT invent them

The user asked for *"barrels, wheels, exposed human body parts"*. Barrels are yours and built. The other two are physics, so they belong in the model
(R-161: the client runs HROT's model; a number it made up would make Unreal and HROT's own view disagree):

| # | part | what a real thermal sight shows | lean (yours to decide) |
|---|---|---|---|
| ① | **running gear** — wheels / tracks / road wheels / brakes | warm after driving (friction), cooling after the stop; often the brightest thing on a moving vehicle after the exhaust | a new unit temperature `RunningGearC` = hull + `SourceHeat`-like motion heat × a new `RunningGearRiseK` (driven by `MotionSince` / the speed, which `HeatDrivers` already carry) — the client would paint the kit's wheel / track parts with it, as it paints the gun with `Barrel` |
| ② | **exposed skin** — face, hands | ~33–35 °C against clothing's ~28 °C: the face is the brightest part of a man | a model constant `SkinC` (or `ClothingC` + a `SkinRiseK`), dead skin cooling like the body — the client paints the head / hand parts of its figures |

Both would be a new model version or new named fields (the guide: a new formula is a new version). Until then Unreal draws neither — a wheel reads
as its hull, a face as its clothing.
