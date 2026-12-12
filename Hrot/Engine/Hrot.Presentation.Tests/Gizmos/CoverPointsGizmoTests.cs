using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Hrot.ScenarioEditor.Gizmos;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ <c>CE-3134</c> (Stage 7a, §3l C7) — <see cref="CoverPointsGizmo"/> draws the terrain's cover database on its own <c>Cover</c>
/// layer: one dot and one facing tick per point, cover and window firing positions in their own colours, at the point's Z;
/// nothing without a terrain database. 📄 docs/DESIGN_Building_Interiors.md §3l.
/// </summary>
public sealed class CoverPointsGizmoTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private readonly DebugPrimitiveBuffer _draw = new();

    public void Dispose() => _w.Dispose();

    private DebugPrimitive[] Cover() => _draw.GetFrame().ToArray().Where(p => p.DebugLayer == DebugTraceLayers.Cover).ToArray();

    /// <summary>A box building whose south wall is one panel with a window.</summary>
    private static TerrainWorld House()
    {
        var fp = new[] { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 8), new Vector2(0, 8) };
        TerrainWallPanel Wall(float z) => new()
        {
            A = new Vector2(0, 0), B = new Vector2(10, 0), Thickness = 0.3f, BaseZ = z, TopZ = z + 3f, Building = 0, Storey = 0,
            Openings = new[] { new TerrainOpening { Kind = TerrainOpeningKind.Window, At = 4f, Width = 1.2f, SillZ = z + 0.9f, HeadZ = z + 2.1f } },
        };
        return new TerrainWorld
        {
            BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50),
            Panels = new[] { Wall(0f) },
            Buildings = new[] { new TerrainBuilding { Label = "box", Footprint = fp, StoreyZ = new[] { 0f, 3f } } },
        };
    }

    [Fact]
    public void CE3134_TheCoverDatabase_IsDrawnOnItsOwnLayer_ByKind()
    {
        var cover = TerrainCoverProvider.Build(House());
        Assert.Contains(cover.Points, p => p.Kind == CoverKind.WindowFiring);
        _w.SetSingletonManaged<ICoverProvider>(cover);

        new CoverPointsGizmo().Draw(_w, _draw);

        var drawn = Cover();
        var dots = drawn.Where(p => p.Shape == DebugPrimitiveShape.Sphere).ToArray();
        Assert.Equal(cover.Points.Count, dots.Length);
        Assert.Equal(cover.Points.Count, drawn.Count(p => p.Shape == DebugPrimitiveShape.Line));
        Assert.Equal(cover.Points.Count(p => p.Kind == CoverKind.WindowFiring),
            dots.Count(d => d.Color.Equals(CoverPointsGizmo.WindowColor)));
        Assert.Equal(cover.Points.Count(p => p.Kind == CoverKind.Cover), dots.Count(d => d.Color.Equals(CoverPointsGizmo.CoverColor)));
    }

    /// <summary>
    /// ⭐ <c>CE-3143</c> — the points beside a STANDING vehicle are drawn too (lighter green), from the same producer the cover query
    /// uses; a driving vehicle has none. A 4.5 × 1.8 car: 2 per long side + 1 per end = 6 (rounded up). 🔴 Red-proof: drop the
    /// <c>VehicleCover.StandingPoints</c> loop and the parked car draws nothing.
    /// </summary>
    [Fact]
    public void CE3143_TheCoverLayer_ShowsTheLivePointsBesideAStandingVehicle()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
        _w.RegisterComponent<global::CarKinem.Core.VehicleState>();
        _w.RegisterComponent<StaticObstacle>();
        _w.SetSingletonManaged<ICoverProvider>(TerrainCoverProvider.Build(new TerrainWorld()));
        var car = _w.CreateEntity();
        _w.AddComponent(car, new SimTransform { Position = new Vector3(30, 30, 0), Rotation = Quaternion.Identity });
        _w.AddComponent(car, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.4f, Height = 1.5f, CollisionLayer = 1 });
        _w.AddComponent(car, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.PersonalCar, Length = 4.5f, Width = 1.8f });
        _w.AddComponent(car, new global::CarKinem.Core.VehicleState { Speed = 0f });

        new CoverPointsGizmo().Draw(_w, _draw);
        var dots = Cover().Where(p => p.Shape == DebugPrimitiveShape.Sphere).ToArray();
        Assert.Equal(6, dots.Length);
        Assert.All(dots, d => Assert.Equal(CoverPointsGizmo.VehicleColor, d.Color));

        _w.SetComponent(car, new global::CarKinem.Core.VehicleState { Speed = 5f });
        _draw.Clear();
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Empty(Cover());
    }

    /// <summary>
    /// ⭐ <c>CE-2173</c> (Dead Reckoning R6) — on a node that does not own the vehicle's motion (no <c>VehicleState</c>, the zero
    /// <c>SimVelocity</c> every entity is given, the live velocity only in <c>NetworkVelocity</c>), a DRIVING vehicle is not standing;
    /// a stopped one is. 🔴 Red-proof: reading <c>SimVelocity</c> (the old fallback) calls the driving car standing ⇒ 6 points ⇒ red.
    /// </summary>
    [Fact]
    public void CE2173_AVehicleAnotherNodeDrives_IsNotStanding()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<SimVelocity>();
        _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
        _w.RegisterComponent<global::CarKinem.Core.VehicleState>();
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkTransform>();
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkVelocity>();
        _w.RegisterComponent<StaticObstacle>();
        _w.SetSingletonManaged<ICoverProvider>(TerrainCoverProvider.Build(new TerrainWorld()));
        var car = _w.CreateEntity();
        var at = new Vector3(30, 30, 0);
        _w.AddComponent(car, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        _w.AddComponent(car, new SimVelocity());
        _w.AddComponent(car, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.4f, Height = 1.5f, CollisionLayer = 1 });
        _w.AddComponent(car, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.PersonalCar, Length = 4.5f, Width = 1.8f });
        _w.AddComponent(car, new Fdp.Toolkit.Replication.Components.NetworkTransform { LastPosition = at, LastRotation = Quaternion.Identity });
        _w.AddComponent(car, new Fdp.Toolkit.Replication.Components.NetworkVelocity { Value = new Vector3(5f, 0f, 0f) });
        _w.SetAuthority<SimTransform>(car, false);

        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Empty(Cover());                                                                       // driving: no points beside it

        _w.SetComponent(car, new Fdp.Toolkit.Replication.Components.NetworkVelocity { Value = Vector3.Zero });
        _draw.Clear();
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Equal(6, Cover().Count(p => p.Shape == DebugPrimitiveShape.Sphere));                // stopped: standing again
    }

    [Fact]
    public void CE3134_NoTerrainCoverDatabase_DrawsNothing()
    {
        new CoverPointsGizmo().Draw(_w, _draw);                                                         // no singleton
        _w.SetSingletonManaged<ICoverProvider>(new ManualCoverProvider(new[] { new CoverPoint() }));   // not the terrain's
        new CoverPointsGizmo().Draw(_w, _draw);
        _w.SetSingletonManaged<ICoverProvider>(TerrainCoverProvider.Build(new TerrainWorld()));         // a terrain with no walls
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Empty(Cover());
    }

    // ── CE-6522: the cover layer's cost (3-D a retained mesh, 2-D only what is in view) ─────────────────────────────

    private sealed class View : IGizmoViewFilter
    {
        public bool ThreeD; public float Scale = 0.05f; public Vector2 Min = new(-1000, -1000), Max = new(1000, 1000);
        public bool Active => true; public float MetresPerPixel => Scale; public bool Is3D => ThreeD;
        public bool InView(Fdp.ModuleHost.Abstractions.ISimulationView view, Entity entity) => true;
        public bool Overlaps(Vector2 min, Vector2 max) => ThreeD || (max.X >= Min.X && min.X <= Max.X && max.Y >= Min.Y && min.Y <= Max.Y);
    }

    /// <summary>⭐ CE-6522 — in 3-D the gizmo emits NONE of the database (CoverLayer3D's mesh draws it); in 2-D it emits it as before.
    /// 📐 Emitted in 3-D: ≈ 46 000 spheres a frame on city-battle, the 3-D frame ×5–45. 🔴 Red-proof: drop the <c>in3D</c> test ⇒ the 3-D frame has dots.</summary>
    [Fact]
    public void CE6522_In3D_TheDatabaseIsTheMeshLayers_In2DTheGizmoDrawsIt()
    {
        var cover = TerrainCoverProvider.Build(House());
        _w.SetSingletonManaged<ICoverProvider>(cover);
        var view = new View { ThreeD = true };
        GizmoViews.Register(_draw, view);
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Empty(Cover());
        view.ThreeD = false;
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Equal(cover.Points.Count, Cover().Count(p => p.Shape == DebugPrimitiveShape.Sphere));
    }

    /// <summary>⭐ CE-6522 — in 2-D only the points in view are emitted, and the facing tick only while it is ≥ ~6 px (<see cref="CoverPointsGizmo.TickUpToMetresPerPixel"/>).
    /// 🔴 Red-proof: drop the <c>Overlaps</c> test ⇒ the points off screen are emitted.</summary>
    [Fact]
    public void CE6522_In2D_OnlyThePointsInView_AndNoTickWhenZoomedOut()
    {
        var cover = TerrainCoverProvider.Build(House());
        _w.SetSingletonManaged<ICoverProvider>(cover);
        float midX = 5f;
        var view = new View { Min = new Vector2(-100, -100), Max = new Vector2(midX, 100) };   // the west half of the house
        GizmoViews.Register(_draw, view);
        new CoverPointsGizmo().Draw(_w, _draw);
        int inView = cover.Points.Count(p => p.PositionX - CoverPointsGizmo.FacingTick <= midX);
        Assert.InRange(inView, 1, cover.Points.Count - 1);   // the test splits the set
        Assert.Equal(inView, Cover().Count(p => p.Shape == DebugPrimitiveShape.Sphere));
        Assert.Equal(inView, Cover().Count(p => p.Shape == DebugPrimitiveShape.Line));

        view.Scale = CoverPointsGizmo.TickUpToMetresPerPixel * 2f;   // zoomed out
        _draw.Clear();
        new CoverPointsGizmo().Draw(_w, _draw);
        Assert.Equal(inView, Cover().Count(p => p.Shape == DebugPrimitiveShape.Sphere));
        Assert.Equal(0, Cover().Count(p => p.Shape == DebugPrimitiveShape.Line));
    }

    /// <summary>⭐ CE-6522 — a steady 2-D frame of the database allocates nothing (CLAUDE.md HOT PATH; the old <c>foreach</c> over the <c>IReadOnlyList</c> boxed an enumerator).</summary>
    [Fact]
    public void CE6522_ASteady2DFrame_AllocatesNothing()
    {
        _w.SetSingletonManaged<ICoverProvider>(TerrainCoverProvider.Build(House()));
        GizmoViews.Register(_draw, new View());
        var gizmo = new CoverPointsGizmo();
        for (int i = 0; i < 3; i++) { _draw.Clear(); gizmo.Draw(_w, _draw); }
        _draw.Clear();
        long before = GC.GetAllocatedBytesForCurrentThread();
        gizmo.Draw(_w, _draw);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>
    /// ⭐ CE-6522 — the 3-D mesh is the gizmo's picture: per database point an octahedron centred where the gizmo put its sphere, at its radius, in its colour, and
    /// the tick from the same point to the same end. 🔴 Red-proof: the marker at half the radius, or the window colour dropped, in <c>BuildStreams</c>.
    /// </summary>
    [Fact]
    public void CE6522_TheCoverMesh_IsTheGizmosDotsAndTicks()
    {
        var cover = TerrainCoverProvider.Build(House());
        _w.SetSingletonManaged<ICoverProvider>(cover);
        new CoverPointsGizmo().Draw(_w, _draw);   // no view: everything
        var dots = Cover().Where(p => p.Shape == DebugPrimitiveShape.Sphere).ToArray();
        var ticks = Cover().Where(p => p.Shape == DebugPrimitiveShape.Line).ToArray();
        var s = Hrot.UI.Common.Map3D.CoverLayer3D.BuildStreams(cover.Points);
        int per = Hrot.UI.Common.Map3D.CoverLayer3D.FillVerticesPerPoint;
        Assert.Equal(dots.Length * per, s.Fill.Length);
        Assert.Equal(ticks.Length * 3, s.Ticks.Length);
        for (int i = 0; i < dots.Length; i++)
        {
            var centre = Fdp.Toolkit.Vis3D.HrotToRaylib.Position(dots[i].SphereCenter);
            for (int k = 0; k < per; k++)
            {
                float d = Vector3.Distance(centre, s.Fill[i * per + k]);
                Assert.True(MathF.Abs(d - dots[i].SphereRadius) < 1e-3f, $"point {i}: a corner {d} m from the centre, radius {dots[i].SphereRadius}");
                var c = s.FillColours[i * per + k];
                Assert.Equal((dots[i].Color.R, dots[i].Color.G, dots[i].Color.B, dots[i].Color.A), (c.R, c.G, c.B, c.A));
            }
            Assert.True(Vector3.Distance(Fdp.Toolkit.Vis3D.HrotToRaylib.Position(ticks[i].LineStart), s.Ticks[i * 3]) < 1e-3f);
            Assert.True(Vector3.Distance(Fdp.Toolkit.Vis3D.HrotToRaylib.Position(ticks[i].LineEnd), s.Ticks[i * 3 + 1]) < 1e-3f);
        }
        Assert.Contains(s.FillColours, c => c.B == CoverPointsGizmo.WindowColor.B && c.R == CoverPointsGizmo.WindowColor.R);
    }

    /// <summary>
    /// ⭐ CE-6522 — zoomed out (a dot under ~2 px) the 2-D map keeps at most ONE point per pixel-sized cell, a window firing position first; zoomed in it keeps them all;
    /// the thinned set is cached (a steady frame allocates nothing) and rebuilt for a NEW database. 🔴 Red-proof: drop the <c>keep</c> selection ⇒ every point is emitted zoomed out.
    /// </summary>
    [Fact]
    public void CE6522_ZoomedOut_OnePointPerPixelCell_AWindowFirst()
    {
        var cover = TerrainCoverProvider.Build(House());
        _w.SetSingletonManaged<ICoverProvider>(cover);
        var view = new View { Scale = 4f };   // 4 m a pixel: the whole 10 × 8 m house is a few pixels
        GizmoViews.Register(_draw, view);
        var gizmo = new CoverPointsGizmo();
        gizmo.Draw(_w, _draw);
        var dots = Cover().Where(p => p.Shape == DebugPrimitiveShape.Sphere).ToArray();
        int cells = cover.Points.Select(p => ((int)MathF.Floor(p.PositionX / 4f), (int)MathF.Floor(p.PositionY / 4f))).Distinct().Count();
        Assert.Equal(cells, dots.Length);
        Assert.True(dots.Length < cover.Points.Count, $"{dots.Length} of {cover.Points.Count}: thinned");
        var windowCells = cover.Points.Where(p => p.Kind == CoverKind.WindowFiring).Select(p => ((int)MathF.Floor(p.PositionX / 4f), (int)MathF.Floor(p.PositionY / 4f))).Distinct().Count();
        Assert.Equal(windowCells, dots.Count(d => d.Color.Equals(CoverPointsGizmo.WindowColor)));

        _draw.Clear();
        long before = GC.GetAllocatedBytesForCurrentThread();
        gizmo.Draw(_w, _draw);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);   // the band is cached

        var again = TerrainCoverProvider.Build(House());   // a new database (a bake): rebuilt, not the old object's cache
        Assert.NotSame(gizmo.ThinnedOf(cover, 4f), gizmo.ThinnedOf(again, 4f));

        view.Scale = 0.05f;   // zoomed in: every point
        _draw.Clear();
        gizmo.Draw(_w, _draw);
        Assert.Equal(cover.Points.Count, Cover().Count(p => p.Shape == DebugPrimitiveShape.Sphere));
    }
}
