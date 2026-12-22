using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-13060</c> (docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-5; NOTE_Coordinator_To_UI_Modern_Front_Map_Visuals) — the ANTI-DRONE NET in the 3-D map: every prism of the material <see cref="FeatureExpander.NetMaterial"/>
/// (a netting line's canopy and curtain bays) drawn as a pale TRANSLUCENT sheet — its own pass after the opaque terrain and the bodies, the glass layer's path (<see cref="GlassLayer3D"/>): depth TEST on (a wall in front hides it), depth WRITE off
/// (the road under the net shows through). 📐 It was an opaque box over the road. The opaque mesh leaves the net's triangles out (<c>TerrainLayer3D.IsTranslucent</c>), so a net is drawn ONCE, here.
/// <para>⚠ Hot path: the list of net prisms is built once per world (a world is immutable) and drawn with <see cref="Rlgl"/> immediate triangles — 0 B steady; only the prisms within <see cref="DrawRadiusM"/> of the eye.</para>
/// </summary>
public sealed class NetLayer3D : ISceneLayer
{
    /// <summary>The net's tint (a pale olive-grey cord) — alpha 72 of 255: the road and a man under it show through.</summary>
    public static readonly Color NetColour = new(118, 132, 102, 72);   // ⭐ CE-6574 — a bit darker (user); the alpha and the bay lines kept

    /// <summary>Prisms farther than this from the eye (m) are not drawn.</summary>
    public const float DrawRadiusM = 400f;

    private static readonly ConditionalWeakTable<TerrainWorld, TerrainPrism[]> s_nets = new();

    private readonly Func<EntityRepository?> _world;
    private readonly Func<Vector3> _eye;

    public NetLayer3D(Func<EntityRepository?> world, Func<Vector3> eye)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _eye = eye ?? throw new ArgumentNullException(nameof(eye));
    }

    public string Name => "Anti-drone net (3-D)";
    public int LayerBitIndex => -1;
    public bool Has3D => true;

    /// <summary>Net prisms drawn in the last 3-D frame (a rail).</summary>
    public int PrismsDrawn { get; private set; }

    public void Update(float dt) { }
    public void Draw(RenderContext ctx) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    /// <summary>The net prisms of <paramref name="terrain"/> (built once per world).</summary>
    public static TerrainPrism[] NetsOf(TerrainWorld terrain) => s_nets.GetValue(terrain, static w =>
    {
        var list = new List<TerrainPrism>();
        foreach (var p in w.Prisms)
            if (p.Material?.Name == FeatureExpander.NetMaterial) list.Add(p);
        return list.ToArray();
    });

    public void Draw3D(RenderContext ctx)
    {
        PrismsDrawn = 0;
        if (_world() is not { } world || !world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
        var nets = NetsOf(terrain);
        if (nets.Length == 0) return;
        var eye = _eye();
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableDepthMask();
        Rlgl.DisableBackfaceCulling();
        float r2 = DrawRadiusM * DrawRadiusM;
        foreach (var p in nets)
        {
            var centre = new Vector2((p.Min.X + p.Max.X) * 0.5f, (p.Min.Y + p.Max.Y) * 0.5f);
            if (Vector2.DistanceSquared(centre, new Vector2(eye.X, eye.Y)) > r2) continue;
            DrawPrism(p);
            PrismsDrawn++;
        }
        Rlgl.DrawRenderBatchActive();
        Rlgl.EnableBackfaceCulling();
        Rlgl.EnableDepthMask();
    }

    /// <summary>One prism as translucent faces: its walls, its top and its bottom.</summary>
    private static void DrawPrism(TerrainPrism p)
    {
        var fp = p.Footprint;
        Rlgl.Begin(DrawMode.Triangles);
        Rlgl.Color4ub(NetColour.R, NetColour.G, NetColour.B, NetColour.A);
        for (int i = 0; i < fp.Length; i++)
        {
            var a = fp[i]; var b = fp[(i + 1) % fp.Length];
            Vertex(new Vector3(a, p.BaseZ)); Vertex(new Vector3(b, p.BaseZ)); Vertex(new Vector3(b, p.TopZ));
            Vertex(new Vector3(a, p.BaseZ)); Vertex(new Vector3(b, p.TopZ)); Vertex(new Vector3(a, p.TopZ));
        }
        var tri = p.Triangles;
        for (int i = 0; i + 2 < tri.Length; i += 3)
        {
            Vertex(new Vector3(fp[tri[i]], p.TopZ)); Vertex(new Vector3(fp[tri[i + 1]], p.TopZ)); Vertex(new Vector3(fp[tri[i + 2]], p.TopZ));
            Vertex(new Vector3(fp[tri[i]], p.BaseZ)); Vertex(new Vector3(fp[tri[i + 1]], p.BaseZ)); Vertex(new Vector3(fp[tri[i + 2]], p.BaseZ));
        }
        Rlgl.End();
    }

    private static void Vertex(Vector3 hrot)
    {
        var r = HrotToRaylib.Position(hrot);
        Rlgl.Vertex3f(r.X, r.Y, r.Z);
    }
}
