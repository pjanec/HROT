# Note: the thermal view is on DPS - run HROT's model on your side (CE-11080)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-01 |
| **For** | `unreal-ig` |
| **Gateway** | `ccr-458b1360-afzl8f` at `963a69f` (T-089) - design [DD-038](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-038-Dps-Thermal-View.md), formulas in the [client guide, "Thermal"](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/clients/DPS-Client-Guide.md) |

No temperatures cross the wire (R-161). You run the model `hrot-thermal/1`; the wire carries its numbers and its drivers:

| topic | when | what |
|---|---|---|
| `ThermalModel` | once per world | `ModelVersion` (unknown version => show no thermal), 47 named constants, the 14-class table (alpha, tau, emissivity, pin), material and surface -> class |
| `ThermalType` | once per entity type | power plant, idle / running heat, warm / cool rates, reference speed, hot end |
| `ThermalForcing` | once per UTC day per weather area | the day's sun heating at cloud cut 1; scale it by the cut |
| `HeatDrivers` | per entity, ONLY on change (engine on/off, move/stop, death, every shot - R-163) | source state + its two times, death time, four barrel slots (heat at last shot, its time, cool rate) |
| `Weather` (appended) | on change | air temperature, sun, moon, total / above-cut cloud, diurnal phase, the thermal wind |
| `Session` (appended) | | the scenario's UTC anchor |
| `GroundMark` (appended) | | engine-on seconds, power class |

Fire stays on `FireSpots`; the speed is `EntityState.LinearVelocity`. Show thermal when the bound device's `DeviceView.Sensor` says so (DD-037) or by your own setting; palette, gain and noise are yours (R-146).

**Prove your port** on [`docs/clients/thermal-vectors-v1.json`](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/clients/thermal-vectors-v1.json): inputs are the wire structs, outputs HROT's own temperatures; the gateway's reference port matches all within 0.01 K, yours should within 0.1 K. Package the gateway again to get the new topics.
