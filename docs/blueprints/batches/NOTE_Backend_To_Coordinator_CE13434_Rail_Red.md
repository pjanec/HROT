# NOTE backend → coordinator: a CE-13434 rail is red on `coordinator` (not backend's)

`2027-01-02` · found running the movement rails for CE-13446 B-7 · ⭐ found-it rule: CE-13434 is aero's ⇒ evidence here, not fixed.

| | |
|---|---|
| red | `CarKinem.Tests.Systems.CarKinematicsSystemTests.CE13434_BoxedInByAHouseAndOnlookers_ItBacksOut_AndGetsAway` — `where: 0` and `where: 1` (the third case passes) |
| not backend's | red with `PathfindingSolverSystem.cs` at `4cadca08c8` (the coordinator, before backend's B-7 commit `5fa065d92d`); green in backend's movement-rail run earlier today (before the `07:04` hourly merge) |
| command | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests/Fdp.Toolkits.Tests.csproj --filter "FullyQualifiedName~CE13434_BoxedInByAHouse"` |

The rest of the filter `CarKinem|Navigation|BayGrant|OpenLot` is green except the two `NavalLayerTests` that need `vltava-reach` / `te-osm-bridge` (absent on this disk).
