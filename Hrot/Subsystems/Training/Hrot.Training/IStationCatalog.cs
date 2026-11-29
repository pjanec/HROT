using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// §23 SV-7 — what a station and a replica are. Backend's CE-4730 implements it from <c>stations.json</c> / <c>replicas.json</c>;
/// a null answer means unknown.
/// </summary>
public interface IStationCatalog
{
    StationDef? Station(string id);
    ReplicaDef? Replica(string id);
}

public sealed class InMemoryStationCatalog : IStationCatalog
{
    private readonly Dictionary<string, StationDef> _stations = new();
    private readonly Dictionary<string, ReplicaDef> _replicas = new();

    public InMemoryStationCatalog Add(StationDef s) { _stations[s.Id] = s; return this; }
    public InMemoryStationCatalog Add(ReplicaDef r) { _replicas[r.Id] = r; return this; }

    public StationDef? Station(string id) => _stations.TryGetValue(id, out var s) ? s : null;
    public ReplicaDef? Replica(string id) => _replicas.TryGetValue(id, out var r) ? r : null;
}
