using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// ⭐ CE-4730 (data-and-rules §23 SV-7, stations §8 / §9) — the PRODUCTION <see cref="IStationCatalog"/>: the service's station and replica defs from the
/// installer's <c>stations.json</c> / <c>equipment/replicas.json</c> (<see cref="EquipmentCatalog"/>, the ONE mapping row → def). ⛔ No file IO here
/// (<c>Store_OnlyTheStoreTouchesFiles</c>): the host reads the bytes and builds the catalogue (<see cref="EquipmentCatalog.FromBytes"/>).
/// </summary>
public sealed class FileStationCatalog : IStationCatalog
{
    private readonly EquipmentCatalog _files;
    private readonly Func<string, int?>? _nodeIdOf;

    public FileStationCatalog(EquipmentCatalog files, Func<string, int?>? nodeIdOf = null)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _nodeIdOf = nodeIdOf;
    }

    public EquipmentCatalog Files => _files;

    public StationDef? Station(string id) => _files.ToStationDef(id, _nodeIdOf);

    public ReplicaDef? Replica(string id) => _files.ToReplicaDef(id);
}
