using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ <c>CE-13320</c> — recomputes <see cref="CordonClosureSource.Version"/> once a frame, BEFORE <see cref="BridgeClosureSystem"/> reads it.
/// <para>⚠ Why a system of its own: <see cref="IRoadClosureSource.Version"/> is a PROPERTY the writer compares allocation-free each frame, so the
/// source cannot walk the world inside it. The walk happens here, in the pack's own order, and the writer sees a number.</para>
/// </summary>
[TickMode(TickPolicy.WhenTimeAdvances)]   // ⭐ CE-3293 / R-3036 — the same policy as BridgeClosureSystem, which reads what this refreshes
public sealed class CordonRefreshSystem : IEcsModuleSystem
{
    private readonly CordonClosureSource _source;

    public CordonRefreshSystem(CordonClosureSource source) => _source = source;

    /// <inheritdoc/>
    public void Execute(ISimulationView view, float deltaTime)
    {
        if (view is EntityRepository repo) _source.Refresh(repo);
    }
}
