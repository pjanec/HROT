using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Terrain;
using Hrot.Presentation.Forms;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>
/// ⭐⭐ <c>CE-18061</c> (found walking tutorial T10b; 📄 DESIGN_Airborne_Insertion §11.15) — <i>Crew &amp; cargo ▸ Cargo hold ▸ Load a vehicle…</i>: rigs it and stands it in the hold, ramp first, as one undo step. Nothing in the editor could
/// make a vehicle the C-130 drops. ⚠ These drive the REAL form list and the REAL C-130 layout (<c>c130-hold</c>).
/// </summary>
public sealed class CargoHoldTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private readonly Entity _plane;

    public CargoHoldTests()
    {
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(_w);
        if (!_w.IsComponentTypeRegistered<VehicleParams>()) _w.RegisterComponent<VehicleParams>();
        _w.SetSingletonManaged(TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":7},\"features\":[]}"));
        _plane = _w.CreateEntity();
        _w.AddComponent(_plane, new SimTransform { Position = new Vector3(100, 50, 400), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });   // flying north
        _w.AddComponent(_plane, new Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
        _w.AddComponent(_plane, new FramedBuilding { Template = new FixedString32("c130-hold") });
    }

    public void Dispose() => _w.Dispose();

    private Entity Vehicle(float length = 4.6f, float width = 2.2f, VehicleClass cls = VehicleClass.Truck)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new SimTransform { Position = new Vector3(0, 0, 7), Rotation = Quaternion.Identity });
        _w.AddComponent(e, new VehicleParams { Class = cls, Length = length, Width = width });
        _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 2000 + (int)e.Index });
        _w.SetAuthority<SimTransform>(e, true);   // the owner's claim: the edit applies here, at once
        return e;
    }

    private static FormList Hold => HrotForms.CrewAndCargo.Lists!.Single(l => l.Label == "Cargo hold");
    private List<FormListItem> Rows() { var r = new List<FormListItem>(); Hold.Fill!(_w, _plane, r); return r; }
    private Vector3 InPlane(Entity v)
    {
        var at = _w.GetComponentRO<SimTransform>(_plane);
        return Vector3.Transform((Vector3)_w.GetComponentRO<SimTransform>(v).Position - (Vector3)at.Position, Quaternion.Inverse(at.Rotation));
    }

    /// <summary>Two HMMWVs stand one ahead of the other on the hold's floor, both rigged, facing as the aircraft does; a third has no room and nothing about it changes. 🔴 Red-proof: the next place not moved past the loads ⇒ the two stand
    /// in each other ⇒ red.</summary>
    [Fact]
    public void TwoVehicles_StandOneAheadOfTheOther_Rigged_AndAThirdHasNoRoom()
    {
        Assert.True(Hold.Has!(_w, _plane));
        Entity a = Vehicle(), b = Vehicle(), c = Vehicle();
        Assert.Null(Hold.Add!(_w, _plane, a));
        Assert.Null(Hold.Add!(_w, _plane, b));
        Assert.True(CargoRig.Holds(_w, a) && CargoRig.Holds(_w, b));
        Vector3 pa = InPlane(a), pb = InPlane(b);
        Assert.InRange(pa.X, -5.6f + 2.3f, -2.5f);                         // the first at the ramp …
        Assert.InRange(pb.X - pa.X, 4.6f, 5.2f);                             // … the next clear ahead of it
        Assert.InRange(pb.X + 2.3f, -1f, 4.05f);                             // and behind the stair to the flight deck
        Assert.Equal(-1.65f, pa.Z, 1); Assert.Equal(0f, pa.Y, 2);
        var ahead = Vector3.Transform(Vector3.UnitX, _w.GetComponentRO<SimTransform>(a).Rotation);
        Assert.Equal(1f, ahead.Y, 2);                                        // north, as the aircraft
        Assert.Equal(new[] { a, b }, Rows().Select(r => r.Item));
        string? no = Hold.Add!(_w, _plane, c);
        Assert.NotNull(no); Assert.Contains("of the floor free", no);
        Assert.False(_w.HasComponent<CargoRig>(c)); Assert.Equal(7f, ((Vector3)_w.GetComponentRO<SimTransform>(c).Position).Z, 2);
    }

    /// <summary>Loading is one undo step, and <i>Unload</i> puts it on the ground beside the aircraft without its rig. 🔴 Red-proof: the two edits under two labels ⇒ two steps ⇒ red.</summary>
    [Fact]
    public void LoadingIsOneStep_UnloadPutsItOnTheGround_WithoutItsRig()
    {
        var history = new Hrot.Presentation.Edits.EditHistory();
        var recorder = new Hrot.Presentation.Edits.WorldUndoRecorder(history, new Fdp.Toolkit.Replay.WorldSnapshotRing(maxDepth: 8), recording: () => true);
        Fdp.Toolkit.Replication.Edits.EditSteps.Install(_w, recorder);
        var a = Vehicle();
        Assert.Null(Hold.Add!(_w, _plane, a));
        Assert.Equal(1, recorder.Recorded);
        Hold.Remove!(_w, Rows().Single());
        Assert.Equal(2, recorder.Recorded);
        Assert.False(_w.HasComponent<CargoRig>(a));
        Assert.Empty(Rows());
        Assert.Equal(7f, ((Vector3)_w.GetComponentRO<SimTransform>(a).Position).Z, 1);
    }

    /// <summary>What cannot be loaded is refused in words, and a ground vehicle has no hold.</summary>
    [Fact]
    public void WhatCannotBeLoaded_IsRefusedInWords()
    {
        var truck = Vehicle(width: 4f); var man = Vehicle(cls: VehicleClass.Pedestrian); var a = Vehicle();
        Assert.Contains("wide", Hold.Add!(_w, _plane, truck));
        Assert.Contains("ground vehicle", Hold.Add!(_w, _plane, man));
        Assert.Contains("itself", Hold.Add!(_w, _plane, _plane));
        Assert.Null(Hold.Add!(_w, _plane, a)); Assert.Contains("already", Hold.Add!(_w, _plane, a));
        Assert.False(Hold.Has!(_w, a));
    }

    /// <summary>The rig brings its row: how long it takes to free, read and written through the vocabulary.</summary>
    [Fact]
    public void ARiggedVehicle_HasItsTimeToFreeIt()
    {
        var row = HrotForms.Unit.Fields.Single(f => f.Label == "Time to free it");
        var a = Vehicle();
        Assert.False(row.TryReadNumber(_w, a, out _));                       // not rigged: no row
        Assert.Null(Hold.Add!(_w, _plane, a));
        Assert.True(row.TryReadNumber(_w, a, out double s)); Assert.Equal(CargoRig.DefaultDeRigSeconds, s);
    }
}
