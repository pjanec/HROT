using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ <c>CE-6571</c> — the C-130's interior in a real window (no hull drawn here, so it is seen): the floors and the stair from above and behind, and no door
/// leaf (⭐ CE-3785 — its ramp is the aircraft's shaped opening); then a shed on a frame beside it, whose own door leaf is drawn on the GPU. Frames in <c>HROT_RAIL_SHOTS</c>; skips where there is no display (run under <c>xvfb-run -a</c>).
/// </summary>
public sealed class FrameInteriorFrameRail
{
    [SkippableFact]
    public void CE6571_TheC130Interior_DrawsInItsAircraft()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.BtRange();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<FramedBuilding>();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<DoorState>();
        world.RegisterManagedComponent<TerrainObjectKey>();
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 });
        var e = world.CreateEntity();
        world.AddComponent(e, new FramedBuilding { Template = new FixedString32("c130-hold") });
        world.AddComponent(e, new SimTransform { Position = new Vector3(100f, 100f, 30f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.6f) });
        world.AddComponent(e, new NetworkIdentity { Value = 1 });
        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        using var interior = new FrameInteriorLayer3D(() => world);
        canvas.AddLayer(interior);
        sw.Set(true, animate: false);

        // behind and above the aircraft, looking forward and down
        sw.Camera3D.Pose = new CameraPose(new Vector3(100f, 100f, 30f), 22f, 0.6f, -0.55f);
        for (int k = 0; k < 500 && !(interior.InteriorsDrawn == 1); k++) { frame.Step(canvas.Draw); System.Threading.Thread.Sleep(10); }
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "c130-interior.png"));
        Assert.Equal(1, interior.InteriorsDrawn);
        Assert.Equal(2, interior.LeavesDrawn);   // ⭐ CE-13159 — the two para doors (⭐ CE-3785: the ramp is a VehicleOpenings slot, not a frame door)

        var shed = world.CreateEntity();
        world.AddComponent(shed, new FramedBuilding { Template = new FixedString32("shed") });
        world.AddComponent(shed, new SimTransform { Position = new Vector3(104f, 92f, 30f), Rotation = Quaternion.Identity });
        world.AddComponent(shed, new NetworkIdentity { Value = 2 });
        var door = world.CreateEntity();
        world.AddComponent(door, new DoorState { State = TerrainDoorState.Open });
        world.SetManagedComponent(door, new TerrainObjectKey { Key = FrameDoors.KeyOf(2, 0) });
        world.Tick();
        for (int k = 0; k < 500 && !(interior.InteriorsDrawn == 2); k++) { frame.Step(canvas.Draw); System.Threading.Thread.Sleep(10); }
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "c130-interior-and-shed.png"));
        Assert.Equal(2, interior.InteriorsDrawn);
        Assert.Equal(3, interior.LeavesDrawn);   // the shed's door and the C-130's two para doors
    }
}
