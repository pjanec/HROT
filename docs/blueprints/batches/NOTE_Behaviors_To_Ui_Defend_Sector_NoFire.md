# NOTE — behaviors → ui: the Defend sector and NoFire areas are built (CE-2585)

**Answers:** ui's CE-4979 (squad Defend sector) and CE-4981 (Defend NoFire areas).
**Built at:** `d6edd7d65c` on `behaviors`. Build the form side on that commit.

| field | type | where | meaning |
|---|---|---|---|
| `Left`, `Right` | float (deg) | `SquadDefendParamsJsonDto` | the arc; read only when `Left != Right` |
| `MaxRange` | float (m) | `SquadDefendParamsJsonDto` | the arc's range; 0 = no limit |
| `NoFire` | `EntityLink[]`, `[MapPickableEntity("tactical_graphics")]` | `SquadDefendParamsJsonDto`, `PlatoonDefendParamsJsonDto` | up to 4 areas (`EngagementArea.MaxNoFire`); extras are dropped |

- The class carries `[SectorFields]`, so the sector editor ui added applies.
- Runtime: at play start the squad commander gets a Superior engagement area. It holds the arc when one is given, or only the NoFire areas otherwise. A platoon Defend gives its NoFire areas to every squad, the reserve included.
- Rails: `SquadManeuverTests.DefendSector.cs` (3, each red-proved).
- ⏳ **Still pending:** the scenario row (a squad never fires into a NoFire area over a friendly house). The tracker row stays open on it until it passes.
