using System;
using System.IO;
using Fdp.Core;
using Hrot.Common;
using Hrot.Training.Contracts;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-4751 (devices §3v-C SV-5) — where a cabin position's SHARED display is taken from, read ONCE per vehicle from the installer's <c>stations.json</c> under the NAS (<c>display.source</c> of the cabin the vehicle is:
/// <c>CabinOf.Cabin</c>). ⭐ <c>MapInteractionPack.AttachMapLayers</c> gives EVERY host's possession station one of these (<see cref="PossessionStation.CabinDisplaySource"/>), so no host can lack it; a host with no
/// cabin man, no <c>stations.json</c> or a cabin with no <c>display</c> simply answers null. 0 B on a steady frame (the answer is kept while the vehicle stays the same).
/// </summary>
public sealed class CabinDisplayReader
{
    private readonly Func<string?> _trainingRoot;
    private EquipmentCatalog? _catalog; private bool _read;
    private Entity _vehicle; private (string VehicleSeat, string Eye)? _source;

    /// <param name="trainingRoot">The folder holding <c>stations.json</c> (the NAS's <c>training</c>); default <c>ContentLayout.NasRoot</c>/training.</param>
    public CabinDisplayReader(Func<string?>? trainingRoot = null)
        => _trainingRoot = trainingRoot ?? (() => System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.NasRoot, "training"));

    /// <summary>The (vehicle seat, eye) of the cabin <paramref name="own"/>'s man sits in; null when none.</summary>
    public (string VehicleSeat, string Eye)? Read(EntityRepository w, StationId own)
    {
        var vehicle = CabinViews.VehicleOf(w, own);
        if (vehicle.IsNull) { _vehicle = Entity.Null; _source = null; return null; }
        if (vehicle == _vehicle) return _source;
        _vehicle = vehicle; _source = null;
        if (CabinViews.CabinIdOf(w, own) is { } cabin && Catalog()?.Station(cabin)?.Display is { Source: { } src }) _source = (src.VehicleSeat, src.Eye);
        return _source;
    }

    private EquipmentCatalog? Catalog()
    {
        if (_read) return _catalog;
        _read = true;
        try
        {
            if (_trainingRoot() is not { Length: > 0 } root) return null;
            string path = System.IO.Path.Combine(root, EquipmentCatalog.StationsPath);
            if (!File.Exists(path)) return null;
            string replicas = System.IO.Path.Combine(root, EquipmentCatalog.ReplicasPath);
            _catalog = EquipmentCatalog.FromBytes(File.ReadAllBytes(path), File.Exists(replicas) ? File.ReadAllBytes(replicas) : null, out _);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { _catalog = null; }
        return _catalog;
    }
}
