using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-6571</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3e) — the interior meshes of vehicles with a deck: ONE per template
/// (<see cref="FramePieces"/>), shared by every vehicle of it; a vehicle with frame damage gets its OWN, rebuilt when its damage table changes (the
/// shared one, then its own previous one, drawn meanwhile). Built OFF the frame thread (<see cref="BackgroundMeshBuild{TStreams}"/>, the terrain
/// chunks' rule), uploaded on it, in the vehicle's own frame — a moving vehicle costs a matrix, never a rebuild.
/// <para>⚠ Hot path: no allocation in the steady state (a request is made only when a new mesh or damage table appears).</para>
/// </summary>
public sealed class FrameInteriorMeshes : IDisposable
{
    /// <summary>A built mesh's vertex streams, in Raylib coordinates in the VEHICLE's frame.</summary>
    public sealed record Streams(Vector3[] Positions, Vector3[] Normals, Color[] Colors);

    /// <summary>One mesh: the build behind it and, once uploaded, the GPU mesh (none for a template with nothing to draw).</summary>
    public sealed class Entry
    {
        internal readonly BackgroundMeshBuild<Streams> Build = new();
        internal Action<Streams> OnUpload = null!;
        /// <summary>A build has landed (an empty one too).</summary>
        public bool Ready { get; internal set; }
        /// <summary>The GPU mesh, when <see cref="Triangles"/> &gt; 0.</summary>
        public Mesh Mesh { get; internal set; }
        public int Triangles { get; internal set; }
    }

    private readonly Dictionary<FramePieces, Entry> _shared = new();
    private readonly Dictionary<Entity, Entry> _own = new();
    private readonly List<Entity> _gone = new();

    /// <summary>The GPU upload and unload (rails replace them: no window there).</summary>
    internal Func<Streams, Mesh> UploadMesh = static s => TerrainLayer3D.UploadStreams(s.Positions, s.Normals, s.Colors);
    internal Action<Mesh> UnloadMesh = static m => Raylib.UnloadMesh(m);

    /// <summary>Meshes uploaded since the cache was made, and vehicles holding their own (damaged) mesh (rails).</summary>
    public int Uploads { get; private set; }
    public int OwnMeshes => _own.Count;
    public int SharedMeshes => _shared.Count;

    /// <summary>Builds in flight or waiting for their upload (rails wait for 0).</summary>
    public bool Settled
    {
        get
        {
            foreach (var e in _shared.Values) if (e.Build.State is MeshBuildState.Building) return false;
            foreach (var e in _own.Values) if (e.Build.State is MeshBuildState.Building) return false;
            return true;
        }
    }

    /// <summary>
    /// The mesh to draw for <paramref name="vehicle"/> of template <paramref name="pieces"/> whose frame damage is <paramref name="damage"/> (null = none): the
    /// template's shared one, or its own under damage; while its own is not built, the shared one. Null while nothing is built yet.
    /// </summary>
    public Entry? MeshFor(FramePieces pieces, Entity vehicle, BuildingDamageTable? damage)
    {
        if (!_shared.TryGetValue(pieces, out var shared)) _shared[pieces] = shared = NewEntry();
        if (!shared.Build.HasRequested(pieces)) Start(shared, pieces, pieces, null);
        shared.Build.Pump(shared.OnUpload);

        if (damage == null)
        {
            if (_own.Count > 0 && _own.Remove(vehicle, out var dropped)) Release(dropped);
            return shared.Ready ? shared : null;
        }

        if (!_own.TryGetValue(vehicle, out var own)) _own[vehicle] = own = NewEntry();
        if (!own.Build.HasRequested(damage)) Start(own, damage, pieces, damage);
        own.Build.Pump(own.OnUpload);
        return own.Ready ? own : shared.Ready ? shared : null;
    }

    /// <summary>Releases the own meshes of vehicles not in <paramref name="drawn"/> (gone).</summary>
    public void EndFrame(HashSet<Entity> drawn)
    {
        if (_own.Count == 0) return;
        _gone.Clear();
        foreach (var e in _own.Keys) if (!drawn.Contains(e)) _gone.Add(e);
        foreach (var e in _gone) if (_own.Remove(e, out var entry)) Release(entry);
    }

    /// <summary>The streams of <paramref name="pieces"/>' interior under <paramref name="damage"/> — pure (the worker's body; rails).</summary>
    public static Streams BuildStreams(FramePieces pieces, BuildingDamageTable? damage)
    {
        var v = new List<Vector3>(); var t = new List<int>(); var tags = new List<TerrainTriangleTag>();
        TerrainWorldMesh.BuildInterior(pieces.Local, damage, v, t, tags);
        var kinds = new TerrainSurfaceKind[t.Count / 3];
        var materials = new string?[kinds.Length];
        for (int k = 0; k < kinds.Length; k++)
        {
            kinds[k] = tags[k].Kind == TerrainTriangleKind.Wall ? TerrainSurfaceKind.Wall : TerrainSurfaceKind.Roof;   // a deck reads as a floor, never as ground
            materials[k] = tags[k].Material;
        }
        TerrainLayer3D.BuildVertexData(v.ToArray(), t.ToArray(), kinds, materials, out var positions, out var normals, out var colors);
        return new Streams(positions, normals, colors);
    }

    // ⛔ its own method: a lambda's closure is allocated on entry of the method that captures — never in MeshFor's steady path
    private static void Start(Entry entry, object identity, FramePieces pieces, BuildingDamageTable? damage)
        => entry.Build.Request(identity, () => BuildStreams(pieces, damage));

    private Entry NewEntry()
    {
        var entry = new Entry();
        entry.OnUpload = s =>
        {
            if (entry.Triangles > 0) UnloadMesh(entry.Mesh);
            entry.Triangles = s.Positions.Length / 3;
            entry.Mesh = entry.Triangles > 0 ? UploadMesh(s) : default;
            entry.Ready = true;
            Uploads++;
        };
        return entry;
    }

    private void Release(Entry entry)
    {
        if (entry.Triangles > 0) UnloadMesh(entry.Mesh);
        entry.Triangles = 0;
        entry.Ready = false;
    }

    /// <summary>Unloads everything (a new world, or the layer's end).</summary>
    public void Clear()
    {
        foreach (var e in _shared.Values) Release(e);
        foreach (var e in _own.Values) Release(e);
        _shared.Clear(); _own.Clear();
    }

    public void Dispose() => Clear();
}
