using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replay;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.ScenarioEditor.Gizmos;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ U-3 (docs/designs/training/DESIGN_Marksmanship_Training.md §5d, CE-4807) — the <see cref="AimedShotGizmo"/>, read as what it publishes: the primitives of its layer (the gizmo builder's own output — what the 3-D renderer projects), on a
/// REAL 2023 face of the built-in catalogue, from <see cref="AimedShot"/> records filled by hand. A hole at (<c>FaceX</c>, <c>FaceY</c>) mm of the face frame, its NUMBER (U3-2) as seven-segment digits on the face plane, the trace blue → yellow → orange,
/// the bore line from <c>Start</c>; only records with <c>FiredAt ≤ now</c>; 0 B in the steady state (U3-4). And <see cref="AimGate"/> (the ONE rule of T-38): true only for a trainee's man while the run is live.
/// 🔴 Red-proof (compiles): the hole's x taken from <c>FaceY</c> in <see cref="AimedShotGizmo"/>'s <c>At</c> call ⇒ the hole-position row goes red.
/// </summary>
public sealed class AimedShotGizmoRail
{
    private const int Face = 2023;

    private static (EntityRepository W, Entity Face, Entity Man) World()
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TkbIdentity>(); w.RegisterComponent<AimedShot>(); w.RegisterComponent<Hrot.Common.TraineeOf>();
        w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());
        var face = w.CreateEntity();   // at the origin, normal +X (identity yaw): the shooter's right is +Y
        w.AddComponent(face, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        w.AddComponent(face, new TkbIdentity { TkbType = (TkbTypeId)Face });
        return (w, face, w.CreateEntity());
    }

    private static Entity Shot(EntityRepository w, Entity man, Entity face, double firedAt, short xMm, short yMm, int points = AimedShot.TraceCapacity, byte shotIndex = 7)
    {
        var s = new AimedShot { Man = man, Target = face, FiredAt = (SimInstant)firedAt, Start = new Vector3(10f, 0f, 1.2f), FaceX = xMm, FaceY = yMm, Outcome = AimedShotOutcome.Hit, Zone = 0, Score = 10, ShotIndex = shotIndex };
        for (int i = 0; i < points; i++) s.AddPoint((xMm + (i - 7) * 4) * 0.001f, (yMm + (i - 7) * 2) * 0.001f, false);   // a drift through the shot (point 7)
        var e = w.CreateEntity();
        w.AddComponent(e, s);
        return e;
    }

    private static void At(EntityRepository w, double t) => w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 1f / 60f });

    private static List<DebugPrimitive> Run(EntityRepository w, DebugPrimitiveBuffer b)
    {
        b.Clear();
        new AimedShotGizmo().Draw(w, b);
        var list = new List<DebugPrimitive>();
        foreach (var p in b.GetFrame()) list.Add(p);
        return list;
    }

    private static int Count(List<DebugPrimitive> f, DebugPrimitiveShape shape, Rgba32? colour = null)
    {
        int n = 0;
        foreach (var p in f) if (p.Shape == shape && (colour is null || p.Color.Equals(colour.Value))) n++;
        return n;
    }

    [Fact]
    public void AHole_IsDrawnAtItsFacePoint_NumberedByItsOrder_WithItsTraceAndBoreLine()
    {
        var (w, face, man) = World();
        Shot(w, man, face, 1.0, 100, 50);
        At(w, 1.5);
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        var f = Run(w, b);

        Assert.All(f, p => Assert.Equal(AimedShotGizmo.Layer, p.DebugLayer));                      // everything is on the TrainingAim layer
        Assert.True(TargetScoring.PlaneOf(w, face, out var centre, out var normal, out var right, out _));
        var expected = centre + normal * AimedShotGizmo.Lift + right * 0.100f + new Vector3(0f, 0f, 0.050f);   // FaceX 100 mm to the shooter's right, FaceY 50 mm up
        var hole = Assert.Single(f, p => p.Shape == DebugPrimitiveShape.Sphere);
        Assert.InRange(Vector3.Distance(hole.SphereCenter, expected), 0f, 0.001f);                 // the hole is at the face point (±1 mm)
        // the trace: 14 segments, blue before the shot (points 1-6), yellow at it (the two that touch point 7), orange after (9-14)
        Assert.Equal(6, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.Before));
        Assert.Equal(2, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.AtShot));
        Assert.Equal(6, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.After));
        // the number "1": two segments (b, c) of the digit, beside the hole (to the shooter's right of it)
        int white = 0; float minX = float.MaxValue;
        foreach (var p in f)
            if (p.Shape == DebugPrimitiveShape.Line && p.Color.Equals(new Rgba32(255, 255, 255, 255))) { white++; minX = Math.Min(minX, Vector3.Dot(p.LineStart - hole.SphereCenter, right)); }
        Assert.Equal(AimedShotGizmo.SegmentCount(1), white); Assert.Equal(2, white);
        Assert.True(minX >= AimedShotGizmo.DigitOffset - 0.001f, "the digit starts to the right of the hole");
        // the bore line: from the shot's Start (the eye) to the hole
        var bore = Assert.Single(f, p => p.Shape == DebugPrimitiveShape.Line && p.LineStart == new Vector3(10f, 0f, 1.2f));
        Assert.InRange(Vector3.Distance(bore.LineEnd, hole.SphereCenter), 0f, 0.0001f);
    }

    [Fact]
    public void TheShotPointIsTheRecordsShotIndex_NotAnInference()
    {
        var (w, face, man) = World();
        Shot(w, man, face, 1.0, 100, 50, points: AimedShot.TraceCapacity, shotIndex: 3);   // a full ring of points but the start line is point 3 (the record says so)
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        At(w, 1.5);
        var f = Run(w, b);
        Assert.Equal(2, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.Before));   // segments to points 1, 2
        Assert.Equal(2, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.AtShot));   // the two touching point 3
        Assert.Equal(10, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.After));   // 5..14
    }

    [Fact]
    public void OnlyShotsFired_AreDrawn_AndASecondOnTheSameTargetByTheSameManIsNumberedTwo()
    {
        var (w, face, man) = World();
        Shot(w, man, face, 1.0, 100, 50);
        Shot(w, man, face, 2.0, -30, 0);
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        At(w, 0.5);  Assert.Equal(0, Count(Run(w, b), DebugPrimitiveShape.Sphere));                // before the first shot: nothing (a seek back hides it again)
        At(w, 1.5);  Assert.Equal(1, Count(Run(w, b), DebugPrimitiveShape.Sphere));
        At(w, 2.5);
        var f = Run(w, b);
        Assert.Equal(2, Count(f, DebugPrimitiveShape.Sphere));
        // 2 holes: the "1" (2 segments) + the "2" (5 segments) = 7 white segments
        Assert.Equal(AimedShotGizmo.SegmentCount(1) + AimedShotGizmo.SegmentCount(2), Count(f, DebugPrimitiveShape.Line, new Rgba32(255, 255, 255, 255)));
        Assert.Equal(7, AimedShotGizmo.SegmentCount(1) + AimedShotGizmo.SegmentCount(2));
        // another man's record on the same face starts his own count at 1
        var other = w.CreateEntity();
        Shot(w, other, face, 3.0, 0, 0);
        At(w, 3.5);
        f = Run(w, b);
        Assert.Equal(3, Count(f, DebugPrimitiveShape.Sphere));
        Assert.Equal(AimedShotGizmo.SegmentCount(1) * 2 + AimedShotGizmo.SegmentCount(2), Count(f, DebugPrimitiveShape.Line, new Rgba32(255, 255, 255, 255)));
    }

    [Fact]
    public void TheGizmo_AllocatesNothing_InTheSteadyState()
    {
        var (w, face, man) = World();
        Shot(w, man, face, 1.0, 100, 50); Shot(w, man, face, 2.0, -30, 0); Shot(w, man, face, 3.0, 5, 5);
        At(w, 4.0);
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        var g = new AimedShotGizmo();
        for (int i = 0; i < 20; i++) { b.Clear(); g.Draw(w, b); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) { b.Clear(); g.Draw(w, b); }
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);   // ⭐ HOT PATH (U3-4) — 0 B
    }

    [Fact]
    public void AWorldWithNoRecords_OrAFaceThatIsGone_DrawsNothing()
    {
        var (w, face, man) = World();
        var b = new DebugPrimitiveBuffer(capacity: 1 << 10);
        Assert.Empty(Run(w, b));
        var s = Shot(w, man, face, 0.1, 0, 0);
        w.DestroyEntity(face);
        At(w, 1.0);
        Assert.Empty(Run(w, b));
        Assert.True(s != Entity.Null);
    }

    // ═══ ⭐ CE-4817 (E9-9) — a record whose Target is a MAN: the trace on his plane at PlaneOrigin, the strike at FigurePlane.PartPoint ═══

    private static Entity StandingMan(EntityRepository w)
    {
        if (!w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
        var m = w.CreateEntity();
        w.AddComponent(m, new SimTransform { Position = new Vector3(10f, 2f, 0f), Rotation = Quaternion.Identity });
        w.AddComponent(m, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
        return m;
    }

    private static Entity ManShot(EntityRepository w, Entity shooter, Entity man, bool hit, byte part = Fdp.Toolkit.Physics.BodyParts.PersonPart.Head)
    {
        Assert.True(FigurePlane.TorsoCentre(w, man, out var torso));
        var s = new AimedShot { Man = shooter, Target = man, FiredAt = (SimInstant)1.0, Start = new Vector3(0f, 0f, 1.2f), PlaneOrigin = torso, Outcome = hit ? AimedShotOutcome.Hit : AimedShotOutcome.Miss, ShotIndex = 3, HitPart = hit ? part : AimedShot.NoPart };
        for (int i = 0; i < 8; i++) s.AddPoint((i - 3) * 0.01f, 0.2f + i * 0.005f, false);
        var e = w.CreateEntity(); w.AddComponent(e, s);
        return e;
    }

    [Fact]
    public void ARecordOnAMan_DrawsTheStrikeAtThePartPoint_WithTheBoreLine_AndTheTrace_AndSurvivesHisRemoval()
    {
        var (w, _, shooter) = World();
        var man = StandingMan(w);
        ManShot(w, shooter, man, hit: true);
        At(w, 1.5);
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        var f = Run(w, b);
        Assert.True(FigurePlane.PartPoint(w, man, Fdp.Toolkit.Physics.BodyParts.PersonPart.Head, Vector3.Zero, out var head));
        var mark = Assert.Single(f, p => p.Shape == DebugPrimitiveShape.Sphere);
        Assert.InRange(Vector3.Distance(mark.SphereCenter, head), 0f, 0.01f);                       // the strike is on his head (≤ 1 cm)
        var bore = Assert.Single(f, p => p.Shape == DebugPrimitiveShape.Line && p.LineStart == new Vector3(0f, 0f, 1.2f));
        Assert.InRange(Vector3.Distance(bore.LineEnd, head), 0f, 0.01f);
        Assert.Equal(7, Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.Before) + Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.AtShot) + Count(f, DebugPrimitiveShape.Line, AimedShotGizmo.After));
        Assert.True(Count(f, DebugPrimitiveShape.Line, new Rgba32(255, 255, 255, 255)) >= 2);       // the number

        w.DestroyEntity(man);                                                                        // gone in the review: trace + bore line only, no throw
        var g = Run(w, b);
        Assert.Equal(1, Count(g, DebugPrimitiveShape.Line, new Rgba32(210, 210, 210, 150)));
        Assert.Equal(7, Count(g, DebugPrimitiveShape.Line, AimedShotGizmo.Before) + Count(g, DebugPrimitiveShape.Line, AimedShotGizmo.AtShot) + Count(g, DebugPrimitiveShape.Line, AimedShotGizmo.After));
    }

    [Fact]
    public void AMissOnAMan_AndARecordWithNoPlaneOrigin()
    {
        var (w, _, shooter) = World();
        var man = StandingMan(w);
        ManShot(w, shooter, man, hit: false);
        var noOrigin = ManShot(w, shooter, man, hit: true);
        ref var rec = ref w.GetComponentRW<AimedShot>(noOrigin); rec.PlaneOrigin = default;
        At(w, 1.5);
        var f = Run(w, new DebugPrimitiveBuffer(capacity: 1 << 12));
        Assert.Single(f, p => p.Shape == DebugPrimitiveShape.Sphere);                                // the miss draws (at its start-line point); the origin-less record is skipped
    }

    [Fact]
    public void TheManBranch_AllocatesNothing_InTheSteadyState()
    {
        var (w, face, shooter) = World();
        var man = StandingMan(w);
        ManShot(w, shooter, man, hit: true); Shot(w, shooter, face, 1.0, 10, 10);
        At(w, 2.0);
        var b = new DebugPrimitiveBuffer(capacity: 1 << 12);
        var g = new AimedShotGizmo();
        for (int i = 0; i < 20; i++) { b.Clear(); g.Draw(w, b); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) { b.Clear(); g.Draw(w, b); }
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void TheGate_HidesTheLayerFromATraineeOnlyWhileTheRunIsLive()
    {
        var (w, _, man) = World();
        Assert.False(AimGate.HiddenForTrainee(w, man));                                            // a man with no TraineeOf (an instructor's, the editor's): shown
        w.AddComponent(man, new Hrot.Common.TraineeOf());
        Assert.True(AimGate.HiddenForTrainee(w, man));                                             // his station drives a trainee, the run is live: hidden
        ReplayState.Enter(w);
        Assert.False(AimGate.HiddenForTrainee(w, man));                                            // a review / replay is shown: the trainee may see
        ReplayState.Leave(w);
        Assert.True(AimGate.HiddenForTrainee(w, man));                                             // back to live: hidden again
        Assert.False(AimGate.HiddenForTrainee(w, Entity.Null));                                    // no man driven: shown
        var other = w.CreateEntity();
        Assert.False(AimGate.HiddenForTrainee(w, other));
    }
}
