using System;
using System.Collections.Generic;
using System.Numerics;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ②, DESIGN_Sparse_Terrain_Build §16 "The soup") — the OUTER ground as a tile source: each rectangle built on demand by
/// <see cref="TerrainWorldMesh.BuildOuterRegion"/> (the outer posts at their own cell; inset interiors and water cut) and swizzled into Recast space exactly as
/// <see cref="TerrainTileTriangles"/> does. A sibling of the fine source, never a second ground rule: the posts are the outer store's.
/// </summary>
public sealed class OuterTileTriangles : ITileTriangles
{
    private readonly TerrainWorld _world;
    public OuterTileTriangles(TerrainWorld world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
    {
        var (gmin, gmax) = TerrainWorldMesh.OuterExtent(_world, out float zLo, out float zHi, out bool any);
        min = new RcVec3f(gmin.X, zLo, gmin.Y);
        max = new RcVec3f(gmax.X, zHi, gmax.Y);
        return any;
    }

    public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        TerrainWorldMesh.BuildOuterRegion(_world, new Vector2(x0, z0), new Vector2(x1, z1), v, t);
        int baseV = verts.Count / 3;
        foreach (var p in v) { verts.Add(p.X); verts.Add(p.Z); verts.Add(p.Y); }   // east, up, north
        for (int k = 0; k + 2 < t.Count; k += 3)
        {
            indices.Add(baseV + t[k]);
            indices.Add(baseV + t[k + 2]);   // re-wind: the swizzle mirrored the triangle
            indices.Add(baseV + t[k + 1]);
        }
    }
}
