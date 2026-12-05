using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4751 (the SILENT-DEFAULT rule, CLAUDE.md) — a cabin position's shared display needs its source (<c>stations.json</c> <c>display.source</c>): <c>MapInteractionPack.AttachMapLayers</c> is where EVERY host's possession station is
/// constructed, so it gives each one the shared reader. ① the CONSTRUCTED station carries it; ② the reader resolves the cabin of the man's vehicle (<c>CabinOf</c>) from <c>stations.json</c> and keeps the answer per vehicle; a man in no
/// vehicle, a cabin with no display or no file ⇒ null. 🔴 Red-proof (compiles): the pack not setting <c>CabinDisplaySource</c> ⇒ ① red.
/// </summary>
public sealed class CabinDisplayIsWiredOnEveryHostTests
{
    [Fact]
    public void TheConstructedStation_CarriesTheCabinDisplaySource_OnEveryHost()
    {
        var world = new EntityRepository();
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(canvas, new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(64), new FdpEventBus(), () => world);
        Assert.NotNull(layers.Possession);
        Assert.NotNull(layers.Possession!.CabinDisplaySource);
    }

    [Fact]
    public void TheReader_ResolvesTheCabinsDisplay_FromStationsJson_PerVehicle()
    {
        string dir = Path.Combine(Path.GetTempPath(), "hrot-cabin-display-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "stations.json"), """
                { "schemaVersion": 1, "stations": [
                  { "id": "cabin-1", "name": "c", "kind": "cabin", "node": "cabin-1", "active": true, "modes": ["selfTraining"], "spawns": {}, "trackerHub": null, "trackerCalibration": null, "rack": null,
                    "checkIn": { "screen": true, "external": [], "maxTrainees": 1 }, "version": 1,
                    "vehicle": { "type": 122, "spawn": {} }, "positions": [ { "seat": 1, "vehicleSeat": "Driver", "hardware": { "type": "virtual" } } ],
                    "display": { "source": { "vehicleSeat": "Commander", "eye": "hatch" }, "channels": [ { "yawDeg": 0, "fovDeg": 60 } ] } },
                  { "id": "cabin-2", "name": "c", "kind": "cabin", "node": "cabin-2", "active": true, "modes": ["selfTraining"], "spawns": {}, "trackerHub": null, "trackerCalibration": null, "rack": null,
                    "checkIn": { "screen": true, "external": [], "maxTrainees": 1 }, "version": 1,
                    "vehicle": { "type": 122, "spawn": {} }, "positions": [ { "seat": 1, "vehicleSeat": "Driver", "hardware": { "type": "virtual" } } ] } ] }
                """);
            var w = new EntityRepository();
            w.RegisterComponent<Hrot.Common.CabinPosition>(); w.RegisterComponent<Hrot.Common.CabinOf>(); w.RegisterComponent<IsEmbarkedTag>();
            var own = StationId.Of((NodeId)3, 1);
            (Entity Man, Entity Vehicle) Seat(string cabin)
            {
                var vehicle = w.CreateEntity(); w.AddComponent(vehicle, new Hrot.Common.CabinOf { Cabin = new FixedString32(cabin) });
                var man = w.CreateEntity(); w.AddComponent(man, new Hrot.Common.CabinPosition { Station = own }); w.AddComponent(man, new IsEmbarkedTag { VehicleEntity = vehicle });
                return (man, vehicle);
            }
            var reader = new CabinDisplayReader(() => dir);
            Assert.Null(reader.Read(w, own));                                       // nobody sits in a vehicle yet
            var (man1, v1) = Seat("cabin-1");
            Assert.Equal(("Commander", "hatch"), reader.Read(w, own));
            Assert.Equal(("Commander", "hatch"), reader.Read(w, own));              // kept for the same vehicle
            w.DestroyEntity(man1); w.DestroyEntity(v1);
            Seat("cabin-2");
            Assert.Null(reader.Read(w, own));                                       // a cabin with no display
            Assert.Null(new CabinDisplayReader(() => Path.Combine(dir, "nothing")).Read(w, own));   // no file
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
