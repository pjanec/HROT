using Hrot.Training.Contracts;

namespace Hrot.Gameplay;

/// <summary>
/// ⭐ CE-4732 (training stations §19 TST-8, §19.1) — what the deploy server needs to accept a TRAINEE's request: the training service (it confirms the check-in
/// is open AT that station; resolved per request, so a host that builds its service after the server — the editor — passes it lazily) and the map from a
/// request's <c>StationNodeId</c> to the service's station id. ⭐ The map is ① an explicit BINDING (<see cref="Bind"/> — the editor tier's scripted stations,
/// whose station ids the training grammar names: H-2), else ② the host's file rule (<see cref="EquipmentCatalog.StationIdOf"/>: the node's station, or a cabin
/// position's seat). A server with no gate (or no service yet) refuses every trainee request <c>NoCheckIn</c>; a game request never needs one.
/// </summary>
public sealed class TrainingGate
{
    private readonly Func<ITrainingService?> _service;
    private readonly Func<int, string?>? _stationIdOf;
    private readonly Dictionary<int, string> _bound = new();

    public TrainingGate(ITrainingService service, Func<int, string?>? stationIdOf = null) : this(() => service, stationIdOf)
    {
        ArgumentNullException.ThrowIfNull(service);
    }

    public TrainingGate(Func<ITrainingService?> service, Func<int, string?>? stationIdOf = null)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _stationIdOf = stationIdOf;
    }

    /// <summary>⭐ CE-4735 (TST-14) — the host's STRICT params check (<c>BehaviorParamsValidation.Validate</c> over its behaviour registry): (behaviour name, JSON) ⇒
    /// the problems (empty = fine). Null ⇒ a device that carries params is refused (they cannot be checked here).</summary>
    public Func<string, string, IReadOnlyList<string>>? ValidateParams { get; init; }

    /// <summary>⭐ CE-4733 (training stations §19 TST-15, data-and-rules §28) — closes the evaluation instance(s) of a trainee's man with a reason (the host passes
    /// <c>TraineeEvaluation.CloseFor</c>, which lives in the behaviours assembly this one does not reference). Called by the deploy server on a station's LOSS,
    /// serially, while the man still lives. Null = the host evaluates no trainee (nothing is closed).</summary>
    public Func<Fdp.Core.EntityRepository, Fdp.Core.Entity, string, bool>? CloseEvaluation { get; init; }

    /// <summary>The service now, or null (not built yet / not hosted).</summary>
    public ITrainingService? Service => _service();

    /// <summary>Binds a station node id to a station id (the training grammar's station n → its <c>stations.json</c> id). Main thread.</summary>
    public void Bind(int stationNodeId, string stationId) => _bound[stationNodeId] = stationId;

    /// <summary>Forgets a binding.</summary>
    public void Unbind(int stationNodeId) => _bound.Remove(stationNodeId);

    /// <summary>The station id of a request's <c>StationNodeId</c>: its binding, else the host's rule; null = not a training station.</summary>
    public string? StationIdOf(int stationNodeId) => _bound.TryGetValue(stationNodeId, out var id) ? id : _stationIdOf?.Invoke(stationNodeId);
}
