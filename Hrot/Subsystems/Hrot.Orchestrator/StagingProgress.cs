using System.Runtime.CompilerServices;
using Fdp.Core;

namespace Hrot.Orchestrator;

/// <summary>
/// ⭐⭐ <c>CE-3876</c> (aero's <c>NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness.md</c> ①) — how far the master's STAGING of a scenario has got, one per master
/// (keyed on its event bus, which <see cref="AssetPrefetchProcessManager"/> and <see cref="ClusterMaster"/> share). The staging runs while the load transition is PARKED
/// (L8) — before any node loads — and can hold a first-use terrain IMPORT (~170–220 s on <c>airfield</c>), which reports its stages through
/// <see cref="LoadProgress.ReportDetail"/>. 📐 Before: nothing received those reports there (no ambient progress), the cluster's load text stayed empty, and the
/// verify director's 30 s stall clock voided every run on a terrain that had to import. Now <see cref="ClusterMaster"/>'s readiness text carries the detail, so the
/// one progress report every watcher reads moves while the import works. ⛔ A hung import still reports nothing and is still caught.
/// </summary>
public static class StagingProgress
{
    private static readonly ConditionalWeakTable<object, LoadProgress> ByBus = new();

    /// <summary>The staging progress of the master on <paramref name="bus"/>.</summary>
    public static LoadProgress Of(object bus) => ByBus.GetValue(bus, static _ => new LoadProgress());
}
