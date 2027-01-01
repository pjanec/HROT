using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.UI.Common.Map3D;
using Xunit;
using Fdp.Presentation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ <c>CE-13406</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11, PB-11) — the real frame draws a bench at a bench spot, and a person sitting on a place
/// of it at seat height (a picture to <c>HROT_RAIL_SHOTS</c>; never into git). 🔴 Red-proof: the seated branch removed.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class BenchRail
{
    [SkippableFact]
    public void CE13406_ASitter_IsDrawnSeatedOnABench()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = TerrainWorldParser.Parse(
            """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-40,-40,40,40],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"poi","poiKind":"DwellSpot","tag":"amenity=bench","facing":[0,-1],"capacity":3},"geometry":{"type":"Point","coordinates":[10,20]}}]}""", "bench");
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;

        using var frame = UiFrameHarness.Begin(1280, 720);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        // two of them on its places, facing the way the bench does (south), one talking
        for (int i = 0; i < 2; i++)
        {
            var place = BenchSeats.Place(terrain.Pois[0], i * 2);
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(place.X, place.Y, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f) });
            world.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Civilian_AdultMale });
            Fdp.Toolkit.Combat.Gestures.Set(world, e, i == 0 ? Fdp.Toolkit.Combat.GestureKind.Sitting : Fdp.Toolkit.Combat.GestureKind.SittingTalking);
        }
        sw.Camera3D.Pose = new CameraPose(new Vector3(10f, 20f, 0.6f), 4f, MathF.PI * 0.5f + 0.7f, -0.30f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "bench.png"));

        Assert.Equal((2, 1, 2), (bodies.BodiesDrawn, bodies.BenchesDrawn, bodies.SittersDrawn));
        Assert.Equal(EntityBodyLayer3D.SeatHeightM, bodies.LastSitterHipZ, 2);
    }
}
