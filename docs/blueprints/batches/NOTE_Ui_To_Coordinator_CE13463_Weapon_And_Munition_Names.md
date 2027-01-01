<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-97: the IG picks a gun's and a round's model by name
-->
# ui to coordinator: CE-13463 — weapon names fixed; what reaches the IG for a munition (2027-01-01)

## ① Every mount names its weapon (built)
98 shipped mounts were unnamed. Rail `NedTkbBuilderCombatTests.CE13463_EveryShippedWeaponMount_NamesItsWeapon`, red-proved. New names unreal-ig may meet:
`M4_Carbine` (the urban rifle) · `9mm_pistol` (it now also sounds as a pistol) · `M67_HandGrenade` · `Stun_Grenade` · `TearGas_Grenade` · `Throwing_Hatchet` · `RPG-7` · `Javelin_ATGM` · `NLAW` · `81mm_M252` · `M7-6_flamethrower` · `Bow` · `Crossbow` · `Baton_Launcher` · `Fire_Hose` · **`Hands`**.
**For unreal-ig:** `Hands` is every person's last mount (empty hands, or a picked-up stone): draw no gun for it.

## ② What crosses for a munition (read from code; no capture run — the DPS topics are the gateway's and it is not in this repo)
| from HROT | carries |
|---|---|
| `WeaponFire` | `AmmoGuid` = the munition's TKB type id; `RoundEntityId` |
| `MunitionDetonation` | `MunitionType` = the same id |
| the replicated round (only types with a look: grenades, stun, tear gas, smoke, shells, rockets, missiles, bombs, tracers — not ball bullets) | `EntityMaster.TkbType` = the id |
| a NAME | **nothing**: no HROT topic carries TKB records |

So the id reaches the wire; the name can only come from the gateway's `DPS_TkbType` (`{tkbType, name, descriptors}`), which the IG reads into `TypeNames[typeId]` (`HrotDpsWorld.cpp:1349`).
**Not measured:** whether the gateway publishes `DPS_TkbType` for munition types. **To check:** the IG's log line `munition type <id> (...)` says `no TkbType name` when it does not.
**Gateway session needs:** a `DPS_TkbType` record, with `name`, for every munition type of HROT's catalogue (`HrotEnvironment.CreateTkb()`, ids 6001 and up), e.g. 6001 M67, 6037 stun grenade, 6041 smoke grenade, 6068 vehicle smoke grenade, 6074 GBU-12 (names as the catalogue has them, which match the IG's keys `SMOKE`, `STUN`, `GBU-12`, `MK-82`).
HROT has **no JDAM / GBU-38 munition type**, so a JDAM cannot arrive.

## Gates
| gate | result |
|---|---|
| `Hrot.Core.Tests` | 567 / 567 |
| `Hrot.SimHost.Tests` weapon / hands / grenade / throw / sound | 193 passed, 2 skipped |
| `Fdp.Toolkits.Tests` hands / weapon / throw / grenade | 325 / 325 |
| `Hrot.Presentation.Tests` sound / audio / weapon | 141 passed, 10 skipped |
