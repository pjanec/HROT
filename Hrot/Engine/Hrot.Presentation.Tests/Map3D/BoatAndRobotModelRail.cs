using System.Collections.Generic;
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

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-3781</c> (the new built-in types had no 3-D family and no picture) — the real 3-D frame draws each of the boats, the robots, the drone team post and the two drone carriers ALONE, three-quarter from the front, into
/// <c>HROT_RAIL_SHOTS</c> as <c>&lt;TKB name&gt;.png</c> (the stem <c>scripts/thumbnails.py --add-image F --name T</c> packs into the picker's atlas, R-4117 — ⛔ the PNGs themselves never go into git).
/// ⛔ The frame test SKIPS without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~BoatAndRobotModelRail</c>.
/// 🔴 Red-proof: a family mapping removed (⇒ the unknown box) fails <see cref="Map3DTests"/>' family rail and the frame's family assert here.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class BoatAndRobotModelRail
{
    /// <summary>The types the picker had no picture for (the CE-4967 rail's list), by TKB id.</summary>
    internal static readonly long[] Types =
    {
        TkbEntityTypes.Boat_Swift, TkbEntityTypes.Boat_Cb90, TkbEntityTypes.Boat_LandingCraft, TkbEntityTypes.Boat_Speed,
        TkbEntityTypes.Ugv_Gun, TkbEntityTypes.Ugv_Kamikaze, TkbEntityTypes.Facility_DroneTeamPost, 128, 414,
    };

    [SkippableFact]
    public void EachNewType_IsDrawnByTheRealFrame_AsItsOwnKit_NotTheUnknownBox()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = BulldozerModelRail.OpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);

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

        foreach (long type in Types)
        {
            var t = tkb.GetByType(type);
            var look = EntityBodyLayer3D.Resolve(t);
            Assert.NotEqual(VisualFamily.Unknown, look.Family);
            // a boat's origin is its WATER LINE: stand it with its keel on the ground (the test ground has no water)
            float lift = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HullParamsDto>()?.DraughtM ?? 0f;
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(spot.X, spot.Y, ground + lift), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });

            float reach = MathF.Max(look.Size.X, look.Size.Y) * (look.Family == VisualFamily.Helicopter ? 0.6f : 1f);   // a rotor's span is not the body
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + look.Size.Z * 0.35f), reach * 0.95f + 1.5f, MathF.PI * 0.5f + 0.7f, -0.30f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            string stem = System.Text.RegularExpressions.Regex.Replace(t.Name.Trim(), "[^A-Za-z0-9._-]", "_");
            frame.Screenshot(Path.Combine(shots, stem + ".png"));
            Assert.Equal(1, bodies.BodiesDrawn);
            world.DestroyEntity(e);
        }
    }
}
