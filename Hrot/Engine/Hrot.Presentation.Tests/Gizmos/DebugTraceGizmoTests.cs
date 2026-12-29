using System;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Systems;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Terrain;
using Hrot.ScenarioEditor.Gizmos;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ <c>CE-3117</c> (R-226) — the debug-trace gizmos draw what their RECORDED components hold, on their own layer bits, and age it by
/// sim time. 📄 docs/DESIGN_Terrain_Combat_Tuning.md §5a.
/// </summary>
public sealed class DebugTraceGizmoTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private readonly DebugPrimitiveBuffer _draw = new();

    public DebugTraceGizmoTests()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();   // ⭐ CE-4582 — the per-unit lines are rows of his card, keyed by it
        Now(10.0);
    }

    private void Net(Entity e, int id) => _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });

    /// <summary>⭐ CE-4582 — the card rows of entity <paramref name="net"/> in the frame: (row, text).</summary>
    private (byte Row, string Text)[] CardRows(int net) => _draw.GetFrame().ToArray()
        .Where(p => p.Space == CoordinateSpace.EntityCard && p.AnchorIndex == net && p.Shape == DebugPrimitiveShape.Text)
        .Select(p => (p.ZIndex, p.TextContent.ToString())).ToArray();

    /// <summary>⭐ CE-4582 — free text (not a card row) in the frame.</summary>
    private int FreeTexts() => _draw.GetFrame().ToArray().Count(p => p.Shape == DebugPrimitiveShape.Text && p.Space != CoordinateSpace.EntityCard);

    public void Dispose() => _w.Dispose();

    private void Now(double t) => _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = t });

    private DebugPrimitive[] Frame(byte layer) => _draw.GetFrame().ToArray().Where(p => p.DebugLayer == layer).ToArray();

    private void Burst(double at)
    {
        var t = default(DetonationTraces);
        ref var d = ref t.SlotsRW()[0];
        d.Time = (SimInstant)at; d.Burst = new Vector3(0, 0, 0.1f); d.FragmentRadius = 15f; d.BlastInjuryRadius = 6f;
        d.RayCount = 2;
        d.Rays[0] = new DetonationRay { To = new Vector3(0, 8, 1.5f), Transmission = 1f };
        d.Rays[1] = new DetonationRay { To = new Vector3(2, 8, 0.3f), StopAt = new Vector3(1, 4, 0.2f), HasStop = 1, Transmission = 0f };
        d.TargetCount = 1;
        d.Targets[0] = new DetonationTarget { At = new Vector3(0, 8, 0), Exposure = 0.5f, Damage = 30f };
        t.Count = 1;
        _w.SetSingletonUnmanaged(in t);
    }

    /// <summary>⭐ CE-3153 — one terrain-stopped shot (the orange case) stamped at <paramref name="at"/>.</summary>
    private void Shot(double at)
    {
        var t = default(ShotTraces);
        ref var s = ref t.SlotsRW()[0];
        s.Seq = 1; s.Time = (SimInstant)at;
        s.Muzzle = new Vector3(0, 0, 1.5f);
        s.End    = new Vector3(10, 0, 1.5f);
        s.Outcome = ShotOutcome.StoppedByTerrain;
        s.HasEnd = 1; s.CrossingCount = 0;
        t.Count = 1;
        _w.SetSingletonUnmanaged(in t);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-3153</c> — <b>fire traces expire, and a trace from a PREVIOUS run must not reappear at t = 0.</b>
    /// <para>🔒 User, <c>2026-10-09</c>: <i>"traces can not be persistent, they need to disappear after short time
    /// after being drawn for the first time"</i> — then, after the first attempt: <i>"when i reload the duel
    /// scenario, the orange fire lines are drawn immediately from beginning … time-based fading into
    /// non-existence is not working."</i></para>
    /// <para>🔴 <b>The third case is the one that caught a real reasoning error.</b> Nothing clears the
    /// <c>ShotTraces</c> singleton on a scenario load, and sim time restarts near 0, so last run's traces carry
    /// <c>Time</c> ≈ 100 against <c>now</c> ≈ 0 ⇒ a NEGATIVE age. The first implementation treated negative as
    /// "fresh" (reasoning about a backwards replay seek) and drew the whole previous duel at full alpha. ⛔ Hiding
    /// it is correct on both timelines: after a reload the shot belongs to a run that no longer exists, and on a
    /// backwards seek it has genuinely not been fired yet.</para>
    /// </summary>
    [Fact]
    public void CE3153_AFireTrace_IsDrawnBriefly_ExpiresWithAge_AndNeverReappearsAfterAReload()
    {
        Shot(at: 10.0);
        Now(10.0);
        new FireTraceGizmo().Draw(_w, _draw);
        Assert.NotEmpty(Frame(FireTraceGizmo.FireTraceLayer));

        // Past the cutoff: gone.
        _draw.Clear();
        Now(10.0 + FireTraceGizmo.Shown + 0.5);
        new FireTraceGizmo().Draw(_w, _draw);
        Assert.Empty(Frame(FireTraceGizmo.FireTraceLayer));

        // 🔴 THE RELOAD CASE: the clock restarts while the stale trace keeps its old stamp ⇒ negative age.
        _draw.Clear();
        Now(0.0);
        new FireTraceGizmo().Draw(_w, _draw);
        Assert.Empty(Frame(FireTraceGizmo.FireTraceLayer));
    }

    [Fact]
    public void CE3117_ABurst_DrawsItsRaysAndRings_ForOneSecondOfSimTime()
    {
        Burst(at: 9.6);
        new DetonationGizmo().Draw(_w, _draw);
        var blast = Frame(DebugTraceLayers.Blast);
        Assert.Equal(3, blast.Count(p => p.Shape == DebugPrimitiveShape.Sphere));   // fragment ring, blast ring, the burst
        // the clear ray (1 line) + the blocked ray to its stop (1 line) + the ✕ at the stop (2 lines)
        Assert.Equal(4, blast.Count(p => p.Shape == DebugPrimitiveShape.Line));
        Assert.Contains(blast, p => p.Shape == DebugPrimitiveShape.Line && p.LineEnd == new Vector3(1, 4, 0.2f));
        Assert.Single(blast, p => p.Shape == DebugPrimitiveShape.Text);

        _draw.Clear();
        Now(10.7);                                   // 1.1 s later: gone
        new DetonationGizmo().Draw(_w, _draw);
        Assert.Empty(Frame(DebugTraceLayers.Blast));
    }

    [Fact]
    public void CE3117_AShotSound_ExpandsFromItsSource_AndAHeardEstimateShowsItsUncertainty()
    {
        _w.RegisterComponent<AcousticEmitter>();
        _w.RegisterComponent<HeardTraces>();
        var shooter = _w.CreateEntity();
        _w.AddComponent(shooter, new SimTransform { Position = new Vector3(50, 0, 0) });
        _w.AddComponent(shooter, new AcousticEmitter
        {
            FiringAudibleRange = 200f, ShotTimeLeft = SoundEmissionSystem.SoundLingerSeconds / 2f, ShotX = 50, ShotY = 0,
        });
        var listener = _w.CreateEntity();
        _w.AddComponent(listener, new SimTransform { Position = new Vector3(0, 0, 0) });
        var heard = default(HeardTraces);
        heard.Add(new HeardTrace { Time = (SimInstant)9.8, At = new Vector3(48, 3, 0), Radius = 5f, SourceClass = 4 });
        _w.AddComponent(listener, heard);

        new HearingGizmo().Draw(_w, _draw);
        var layer = Frame(DebugTraceLayers.Hearing);
        var ring = Assert.Single(layer, p => p.Shape == DebugPrimitiveShape.Sphere && p.SphereCenter == new Vector3(50, 0, 0));
        Assert.Equal(100f, ring.SphereRadius, 3);    // half the linger gone = half the audible range
        Assert.Single(layer, p => p.Shape == DebugPrimitiveShape.Sphere && p.SphereCenter == new Vector3(48, 3, 0) && p.SphereRadius == 5f);
        Assert.Single(layer, p => p.Shape == DebugPrimitiveShape.Line && p.LineEnd == new Vector3(48, 3, 0));
    }

    [Fact]
    public void CE3117_ThePlannedPath_DrawsTheLookaheadPointTheControllerSteersAt()
    {
        _w.RegisterComponent<NavState>();
        _w.RegisterComponent<PathTrace>();
        _w.RegisterComponent<VehicleParams>();
        _w.RegisterComponent<VehicleState>();
        var mover = _w.CreateEntity();
        var trace = new PathTrace { TrajectoryId = 1, TotalLength = 100f, Count = 2 };
        trace.PointsRW()[0] = new PathTracePoint { Position = new Vector3(0, 0, 0), S = 0f };
        trace.PointsRW()[1] = new PathTracePoint { Position = new Vector3(100, 0, 0), S = 100f };
        _w.AddComponent(mover, trace);
        _w.AddComponent(mover, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 1, ProgressS = 20f });
        var p = new VehicleParams { WheelBase = 0.5f, LookaheadTimeMin = 0.5f };
        _w.AddComponent(mover, p);
        _w.AddComponent(mover, new VehicleState { Speed = 10f });

        new PlannedPathGizmo().Draw(_w, mover, _draw);

        float ahead = CarKinematicsSystem.PathLookahead(in p, 10f);   // 5 m
        var spheres = Frame(DebugTraceLayers.Paths).Where(x => x.Shape == DebugPrimitiveShape.Sphere).ToArray();
        Assert.Contains(spheres, x => x.SphereCenter == new Vector3(20, 0, 0));            // the progress point
        Assert.Contains(spheres, x => x.SphereCenter == new Vector3(20 + ahead, 0, 0));    // the look-ahead point
    }

    [Fact]
    public void CE3117_ADoorLeaf_LiesAlongTheWallClosed_AndSwingsNinetyDegreesOpen()
    {
        // the leaf footprint BuildDoorLeaves makes for a 1 m door from (0,0) along +X: { p0−n, p1−n, p1+n, p0+n }
        var fp = new[] { new Vector2(0, -0.02f), new Vector2(1, -0.02f), new Vector2(1, 0.02f), new Vector2(0, 0.02f) };
        var (hinge, closedTip) = DoorLeafGizmo.Leaf(fp);
        Assert.Equal(new Vector2(0, 0), hinge);
        Assert.Equal(new Vector2(1, 0), closedTip);
        Assert.Equal(new Vector2(0, 1), DoorLeafGizmo.OpenTip(hinge, closedTip));
    }
    // ⭐ CE-1069 — THE 2-D DOOR PICTURE stays (🔒 user, 2026-10-14: "Door needs the opened closed indication in 2d (the one already
    //   existing)"): with the door ENTITY's symbol gone (CE-1068), every door still draws its leaf line on the Doors layer, coloured by
    //   its live state — shut along the wall, open swung on its hinge, locked purple, destroyed a red cross — and the 2-D map accepts it.
    [Fact]
    public void CE1069_EveryDoorStillDrawsItsStateLine_On2D()
    {
        var terrain = Hrot.Presentation.Tests.Map3D.Map3DTests.BtRange();
        _w.SetSingletonManaged(terrain);
        _w.RegisterComponent<DoorState>();
        _w.RegisterManagedComponent<TerrainObjectKey>();
        var states = new[] { TerrainDoorState.Closed, TerrainDoorState.Open, TerrainDoorState.Locked, TerrainDoorState.Destroyed };
        Assert.True(terrain.Doors.Count >= states.Length, "bt-range has four doors");
        for (int i = 0; i < states.Length; i++)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new DoorState { State = states[i] });
            _w.AddComponent(e, new TerrainObjectKey { Key = terrain.Doors[i].Key });
        }
        new DoorLeafGizmo().Draw(_w, _draw);
        var lines = Frame(DebugTraceLayers.Doors);
        foreach (var l in lines) Assert.NotEqual(PipelineTarget.None, l.TargetView & PipelineTarget.Map2D);   // the 2-D map draws it
        for (int i = 0; i < states.Length; i++)
            Assert.Contains(lines, l => l.Color.Equals(DoorLeafGizmo.ColorOf(states[i])));
        var (hinge, closedTip) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[1].Footprint);
        var openTip = DoorLeafGizmo.OpenTip(hinge, closedTip);
        Assert.Contains(lines, l => l.Color.Equals(DoorLeafGizmo.ColorOf(TerrainDoorState.Open))
                                     && Vector2.Distance(new Vector2(l.LineEnd.X, l.LineEnd.Y), openTip) < 1e-3f);   // swung on its hinge
    }

    /// <summary>⭐ CE-13291 D-10 — the 2-D door by kind: shut, a Single is one line, a Double two (jamb → middle) and a Garage one; open, a Double's two swing
    /// from their jambs and a Garage's line stands 1 m inside.</summary>
    [Fact]
    public void CE13291_TheDoorLines_AreDrawnByKind()
    {
        var terrain = Hrot.Presentation.Tests.Map3D.Map3DTests.DoorKindHouse();
        _w.SetSingletonManaged(terrain);
        _w.RegisterComponent<DoorState>();
        _w.RegisterManagedComponent<TerrainObjectKey>();
        var entities = new Entity[terrain.Doors.Count];
        for (int i = 0; i < entities.Length; i++)
        {
            entities[i] = _w.CreateEntity();
            _w.AddComponent(entities[i], new DoorState { State = TerrainDoorState.Closed });
            _w.AddComponent(entities[i], new TerrainObjectKey { Key = terrain.Doors[i].Key });
        }
        new DoorLeafGizmo().Draw(_w, _draw);
        Assert.Equal(4, Frame(DebugTraceLayers.Doors).Length);   // 1 + 2 + 1

        _draw.Clear();
        foreach (var e in entities) _w.SetComponent(e, new DoorState { State = TerrainDoorState.Open });
        new DoorLeafGizmo().Draw(_w, _draw);
        var lines = Frame(DebugTraceLayers.Doors);
        Assert.Equal(4, lines.Length);

        int d = Hrot.Presentation.Tests.Map3D.Map3DTests.DoorOfKind(terrain, TerrainDoorKind.Double);
        var (hinge, closedTip) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[d].Footprint);
        var half = DoorLeafGizmo.OpenTip(hinge, (hinge + closedTip) / 2f) - hinge;
        AssertLine(lines, hinge, hinge + half);
        AssertLine(lines, closedTip, closedTip + half);

        int g = Hrot.Presentation.Tests.Map3D.Map3DTests.DoorOfKind(terrain, TerrainDoorKind.Garage);
        var (h, t) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[g].Footprint);
        var inward = Vector2.Normalize(DoorLeafGizmo.OpenTip(h, t) - h) * DoorLeafGizmo.GarageOpenInset;
        AssertLine(lines, h + inward, t + inward);

        static void AssertLine(DebugPrimitive[] lines, Vector2 from, Vector2 to)
            => Assert.Contains(lines, l => Vector2.Distance(new Vector2(l.LineStart.X, l.LineStart.Y), from) < 1e-3f
                                           && Vector2.Distance(new Vector2(l.LineEnd.X, l.LineEnd.Y), to) < 1e-3f);
    }

    /// <summary>⭐ CE-4388 (DESIGN_Map_View_Filter D-3 / D-6, R-1049) — the door lines follow the map's view: none coarser than
    /// <see cref="DoorLeafGizmo.MaxMetresPerPixel"/>; closer in, only the doors in view; a map with no view written draws them all (as before).
    /// 📐 Measured on Windows: 6 911 door lines every frame at every zoom — 64–93 % of the map's buffer. 🔴 Red-proof (compiles): the zoom return
    /// removed ⇒ the far-zoom frame has every door.</summary>
    [Fact]
    public void CE4388_TheDoorLines_FollowTheMapsZoomAndView()
    {
        var terrain = Hrot.Presentation.Tests.Map3D.Map3DTests.BtRange();
        _w.SetSingletonManaged(terrain);
        _w.RegisterComponent<DoorState>();
        _w.RegisterManagedComponent<TerrainObjectKey>();
        int doors = terrain.Doors.Count;
        Assert.True(doors >= 2, "bt-range has doors");
        var view = Hrot.ScenarioEditor.Map.MapInteractionPack.ViewOf(_draw);
        var gizmo = new DoorLeafGizmo();

        gizmo.Draw(_w, _draw);                                          // no view written yet ⇒ every door
        Assert.Equal(doors, Frame(DebugTraceLayers.Doors).Length);

        _draw.Clear();
        view.Write2D(new Vector2(-5000f), new Vector2(5000f), 2f);     // the whole terrain at 2 m/px ⇒ none
        gizmo.Draw(_w, _draw);
        Assert.Empty(Frame(DebugTraceLayers.Doors));

        _draw.Clear();
        var (hinge, _) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[0].Footprint);
        view.Write2D(hinge - new Vector2(1f), hinge + new Vector2(1f), 0.05f);   // close in on door 0 (the margin is 40 m)
        gizmo.Draw(_w, _draw);
        int near = 0;
        for (int i = 0; i < doors; i++)
        {
            var (h, _) = DoorLeafGizmo.Leaf(terrain.DoorLeaves[i].Footprint);
            if (MathF.Abs(h.X - hinge.X) <= 41f && MathF.Abs(h.Y - hinge.Y) <= 41f) near++;
        }
        Assert.Equal(near, Frame(DebugTraceLayers.Doors).Length);
        view.Clear();
    }

    // ⭐ CE-3121 — the utility gizmo writes one line per logged decision, AT the unit (the dormant overlay wrote one at the origin).
    [Fact]
    public void CE3121_TheUtilityGizmo_WritesOneLinePerLoggedDecision()
    {
        _w.RegisterComponent<Fdp.Toolkit.Utility.UtilityDecisionLog>();
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new SimTransform { Position = new Vector3(30, 40, 0) });
        Net(unit, 77);
        var log = default(Fdp.Toolkit.Utility.UtilityDecisionLog);
        var slots = log.SlotsRW();
        slots[0].DecisionId = 7; slots[0].Winner = 3; slots[0].Margin = 0.25f;
        slots[1].DecisionId = 9; slots[1].Winner = 1; slots[1].Margin = 0.5f;
        _w.AddComponent(unit, log);

        new UtilityDecisionGizmo().Draw(_w, unit, _draw);
        Assert.Equal(2, _draw.GetFrame().ToArray().Count(p => p.Shape == DebugPrimitiveShape.Text));
        // ⭐ CE-4582 (§6am D-7) — rows of HIS card, one per decision, never free text at the unit; invariant numbers (R-4221)
        Assert.Equal(new[] { (EntityCardRows.UtilityFirst, "D7: 3 Δ0.25"), ((byte)(EntityCardRows.UtilityFirst + 1), "D9: 1 Δ0.50") }, CardRows(77));
        Assert.Equal(0, FreeTexts());
        // ⭐ CE-1203 (§5e FL-3) — the Utility row: drawn on its own layer, nothing with it hidden
        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new UtilityDecisionGizmo().Draw(_w, unit, d), DebugTraceLayers.Utility);
    }

    // ⭐ CE-3136 (T3) — the ACTIONS gizmo: one line per busy channel, the hold reasons amber, a stale row (older than 1 s of sim
    // time) not drawn. 📄 docs/DESIGN_Ai_Action_Status_Gizmo.md.
    [Fact]
    public void CE3136_TheActionsGizmo_SaysWhyAUnitIsNotFiring()
    {
        _w.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>();
        _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0, DeltaTime = 0.016f, TimeScale = 1f });
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new SimTransform { Position = new Vector3(5, 5, 0) });
        Net(unit, 55);
        var status = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatus();
        status.Weapon = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatusRow
            { ActionId = 1, Reason = Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldNotSeen, At = (SimInstant)9.9 };
        status.Locomotion = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatusRow
            { ActionId = 3, Reason = Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Moving, At = (SimInstant)8.0 };   // stale: 2 s old
        _w.AddComponent(unit, status);

        new ActionStatusGizmo().Draw(_w, unit, _draw);
        var texts = _draw.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Text).ToArray();
        Assert.Single(texts);
        // ⭐ CE-4582 (§6am D-7) — the weapon channel's line is row 71 of HIS card (L 70 · W 71 · I 72), never free text
        Assert.Equal(new[] { ((byte)(EntityCardRows.ActionsFirst + 1), "W hold: not seen") }, CardRows(55));
        Assert.Equal(0, FreeTexts());

        var aiming = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatusRow
            { Reason = Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, Progress = 0.4f, Needed = 0.8f, At = (SimInstant)10.0 };
        Assert.Equal("W aiming 0.4/0.8s", ActionStatusGizmo.Text('W', in aiming, 10.0));
        Assert.Equal("W hold: not seen", ActionStatusGizmo.Text('W', in status.Weapon, 10.0));
        Assert.Null(ActionStatusGizmo.Text('L', in status.Locomotion, 10.0));
        // ⭐ CE-1203 (§5e FL-3) — the Actions row
        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new ActionStatusGizmo().Draw(_w, unit, d), DebugTraceLayers.Actions);
    }

    /// <summary>
    /// ⭐ <c>CE-4582</c> (docs/DESIGN_Map_3D_Mode.md §6am D-6, acceptance 2 and 3) — NO ORPHAN CARD: a row on any layer but Labels is drawn only
    /// while Labels is on (the card API's one rule, so every gizmo gets it), and a row's own layer off removes the row, not the card.
    /// 🔴 Red-proof: <c>inert: false</c> in <c>EntityCards.Card</c> ⇒ the Actions row survives with Labels off.
    /// </summary>
    [Fact]
    public void CE4582_LabelsOff_NoOrphanCard_AndARowsOwnLayerOff_RemovesTheRowNotTheCard()
    {
        LayerMask256 Mask(params byte[] off) { var m = new LayerMask256(); for (int i = 0; i < 256; i++) if (Array.IndexOf(off, (byte)i) < 0) m.SetBit(i); return m; }
        DebugPrimitive[] Emit(LayerMask256 mask)
        {
            var b = new DebugPrimitiveBuffer(1024);
            b.SetActiveLayers(mask);
            b.Card(9, DebugTraceLayers.Labels).Row(20).Text("Alpha 1 #9", new Rgba32(255, 255, 255, 255));
            b.Card(9, DebugTraceLayers.Actions).Row(EntityCardRows.ActionsFirst).Text("L moving 12m", new Rgba32(60, 140, 220, 255));
            b.Card(9, DebugTraceLayers.MindState).Row(11).Bar(0.5f, new Rgba32(200, 120, 0, 255), new Rgba32(40, 40, 40, 255));
            return b.GetFrame().ToArray().Where(p => p.Space == CoordinateSpace.EntityCard).ToArray();
        }

        Assert.Equal(new byte[] { 20, EntityCardRows.ActionsFirst, 11, 11 }, Emit(Mask()).Select(p => p.ZIndex).ToArray());   // everything on
        Assert.Empty(Emit(Mask(DebugTraceLayers.Labels)));                                                  // Labels off ⇒ no card at all
        Assert.Equal(new byte[] { 20, 11, 11 }, Emit(Mask(DebugTraceLayers.Actions)).Select(p => p.ZIndex).ToArray());   // a row's layer off ⇒ that row gone
        Assert.True(new DebugPrimitiveBuffer(16).Card(9, DebugTraceLayers.Actions).IsInert == false, "no mask known ⇒ drawn (a host with no layer panel)");
    }

    /// <summary>
    /// ⭐ <c>CE-8605</c> (docs/UX/DESIGN_Unit_Symbols.md O-1, R-8602) — the cards SPLIT: a UNIT's card lives on Unit cards, a man's on Men's cards
    /// (Labels). With Men's cards off a squad's card and its SQUAD-phase row still draw and the man's card is gone; with Unit cards off the other way
    /// round; the no-orphan rule follows each card's OWN layer. 🔴 Red-proof (compiles): <c>CardLayerOf</c> answering Labels for a unit ⇒ the squad's
    /// card vanishes with Men's cards off ⇒ red.
    /// </summary>
    [Fact]
    public void CE8605_UnitCardsAndMensCards_AreSeparateSwitches_EachCardKeepsItsOwnRows()
    {
        LayerMask256 Mask(params byte[] off) { var m = new LayerMask256(); for (int i = 0; i < 256; i++) if (Array.IndexOf(off, (byte)i) < 0) m.SetBit(i); return m; }
        (byte Row, int Net)[] Emit(LayerMask256 mask)
        {
            var b = new DebugPrimitiveBuffer(1024);
            b.SetActiveLayers(mask);
            b.Card(7, DebugTraceLayers.Labels, unitCard: true).Row(20).Text("1 Sqn #7", new Rgba32(255, 255, 255, 255));          // the squad's name
            b.Card(7, DebugTraceLayers.SquadCommand, unitCard: true).Row(EntityCardRows.SquadPhase).Text("SQUAD 9 ph2", new Rgba32(80, 200, 190, 255));
            b.Card(9, DebugTraceLayers.Labels, unitCard: false).Row(20).Text("Pvt Novak #9", new Rgba32(255, 255, 255, 255));      // a man's name
            b.Card(9, DebugTraceLayers.MindState, unitCard: false).Row(11).Bar(0.5f, new Rgba32(200, 120, 0, 255), new Rgba32(40, 40, 40, 255));
            return b.GetFrame().ToArray().Where(p => p.Space == CoordinateSpace.EntityCard).Select(p => (p.ZIndex, p.AnchorIndex)).ToArray();
        }

        Assert.Equal(new byte[] { 20, EntityCardRows.SquadPhase, 20, 11, 11 }, Emit(Mask()).Select(x => x.Row).ToArray());           // everything on
        var noMen = Emit(Mask(DebugTraceLayers.Labels));                                                                            // Men's cards off
        Assert.All(noMen, x => Assert.Equal(7, x.Net));
        Assert.Equal(new byte[] { 20, EntityCardRows.SquadPhase }, noMen.Select(x => x.Row).ToArray());
        var noUnits = Emit(Mask(DebugTraceLayers.UnitCards));                                                                       // Unit cards off
        Assert.All(noUnits, x => Assert.Equal(9, x.Net));
        Assert.Equal(new byte[] { 20, 11, 11 }, noUnits.Select(x => x.Row).ToArray());
        Assert.True(DebugTraceLayers.UnitCards < Hrot.Common.Diagnostics.Gizmos.LayerControlDto.FirstUntoggledLayer, "a toggled layer lies below the always-on range");
    }

    // ⭐ CE-3136 — the Actions family is a pinnable, scoped family like the others (layer panel + "Pin gizmos" menu).
    [Fact]
    public void CE3136_TheActionsFamily_IsListed_PinnableAndSelectedByDefault()
    {
        Assert.Contains(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Channels, GizmoFamilies.All);
        Assert.Equal("Actions", GizmoFamilies.Label(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Channels));
        Assert.Equal(GizmoScope.PinnedOnly, GizmoFamilies.DefaultScope(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Channels));   // ⭐ CE-1329
        Assert.Equal(Hrot.Common.Constants.GlobalActionIds.PinGizmosActions, Hrot.Common.Diagnostics.Gizmos.GizmoPins.ActionIdOf(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Channels));
    }

    /// <summary>
    /// ⭐ <c>CE-3143</c> — a PART follows its unit: under "selected or pinned" a unit's sensor child draws when the UNIT is selected or
    /// pinned (the user never selects the part), and EQS now defaults to that scope. 🔴 Red-proof: read the selection from the entity
    /// itself in <c>GizmoFamilyVisibilityPolicy.IsEntityVisible</c> and the first assertion fails.
    /// </summary>
    [Fact]
    public void CE3143_APartFollowsItsUnit_WhenTheUnitIsPinned_AndEqsDefaultsToPinnedOnly()
    {
        var eqs = Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.Eqs;
        Assert.Equal(GizmoScope.PinnedOnly, GizmoFamilies.DefaultScope(eqs));   // ⭐ CE-1329 — a brain family: pinned units only
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
        _w.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.DebugState>();
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new Hrot.Map.Common.Components.SelectionState { IsSelected = false });
        var sensor = _w.CreateEntity();
        _w.AddComponent(sensor, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = unit, InstanceId = 1 });
        var policy = new Hrot.ScenarioEditor.Map.GizmoFamilyVisibilityPolicy(new Fdp.Toolkit.Diagnostics.Gizmos.Settings.GizmoSettingsRegistry(), eqs);

        Assert.False(policy.IsEntityVisible(_w, sensor));
        _w.SetComponent(unit, new Hrot.Map.Common.Components.SelectionState { IsSelected = true });
        Assert.False(policy.IsEntityVisible(_w, sensor), "⭐ CE-1329 — selection draws no brain family");
        _w.AddComponent(unit, new Fdp.Toolkit.Behavior.Diagnostics.DebugState { Ai = eqs });   // the unit's pin (the store's copy)
        Assert.True(policy.IsEntityVisible(_w, sensor), "the pinned unit's sensor child must draw");
        Assert.Equal(unit, Hrot.ScenarioEditor.Map.GizmoFamilyVisibilityPolicy.UnitOf(_w, sensor));
    }

    // ⭐ CE-3121 — the squad gizmo draws a line from the commander to every LIVING member, at the members' real positions (the
    // dormant overlay drew them origin to origin).
    [Fact]
    public void CE3121_TheSquadGizmo_LinksTheCommanderToItsLivingMembers()
    {
        _w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        _w.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();
        var a = _w.CreateEntity(); _w.AddComponent(a, new SimTransform { Position = new Vector3(10, 0, 0) }); Net(a, 101);
        var b = _w.CreateEntity(); _w.AddComponent(b, new SimTransform { Position = new Vector3(0, 10, 0) }); Net(b, 102);
        var gone = _w.CreateEntity(); _w.AddComponent(gone, new SimTransform { Position = new Vector3(5, 5, 0) });
        var cmd = _w.CreateEntity();
        _w.AddComponent(cmd, new SimTransform { Position = new Vector3(0, 0, 0) });
        Net(cmd, 100);
        var roster = default(Fdp.Core.CommandHierarchy.UnitRoster);
        Fdp.Core.CommandHierarchy.UnitRoster.Add(ref roster, a);
        Fdp.Core.CommandHierarchy.UnitRoster.Add(ref roster, b);
        Fdp.Core.CommandHierarchy.UnitRoster.Add(ref roster, gone);
        _w.AddComponent(cmd, roster);
        _w.AddComponent(cmd, default(Fdp.Toolkit.Squad.SquadCognitiveState));
        _w.DestroyEntity(gone);

        new SquadGizmo().Draw(_w, cmd, _draw);
        var ends = _draw.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Line).Select(p => p.LineEnd).ToArray();
        Assert.Equal(new[] { new Vector3(10, 0, 0), new Vector3(0, 10, 0) }, ends);
        // ⭐ CE-4582 (§6am D-7, acceptance 3) — the leader's SQUAD line on the LEADER's card, each member's E/R on the MEMBER's own card
        Assert.Equal(new[] { (EntityCardRows.SquadPhase, "SQUAD 3 ph0") }, CardRows(100));
        Assert.Equal(new[] { (EntityCardRows.MemberRole, "E0R0") }, CardRows(101));
        Assert.Equal(new[] { (EntityCardRows.MemberRole, "E0R0") }, CardRows(102));
        Assert.Equal(0, FreeTexts());
        // ⭐ CE-1203 (§5e FL-3) — the Squad & command row
        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new SquadGizmo().Draw(_w, cmd, d), DebugTraceLayers.SquadCommand);
    }

    /// <summary>⭐ <c>CE-1317</c> (Brain View §12c BV-50) — the commander's merged contacts are their OWN family: <see cref="SquadContactsGizmo"/>
    /// draws a sphere and a line from the commander to each, the squad gizmo no longer draws them, and the picture projectors moved to
    /// <c>CommandPicture</c> — so the Brain tab can pin each alone. ✅ Red-proof: the contact loop back in <c>SquadGizmo</c> ⇒ red.</summary>
    [Fact]
    public void CE1317_TheCommandersContactsAndPicture_AreFamiliesOfTheirOwn()
    {
        _w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        _w.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();
        var cmd = _w.CreateEntity();
        _w.AddComponent(cmd, new SimTransform { Position = new Vector3(0, 0, 0) });
        _w.AddComponent(cmd, default(Fdp.Core.CommandHierarchy.UnitRoster));
        var st = default(Fdp.Toolkit.Squad.SquadCognitiveState);
        st.Contacts.Count = 2;
        st.Contacts.Contacts[0] = new Fdp.Toolkit.Squad.SquadContact { PositionX = 40, PositionY = 0 };
        st.Contacts.Contacts[1] = new Fdp.Toolkit.Squad.SquadContact { PositionX = 0, PositionY = 30 };
        _w.AddComponent(cmd, st);

        new SquadGizmo().Draw(_w, cmd, _draw);
        Assert.DoesNotContain(_draw.GetFrame().ToArray(), p => p.Shape == DebugPrimitiveShape.Sphere);
        _draw.Clear();
        new SquadContactsGizmo().Draw(_w, cmd, _draw);
        var frame = _draw.GetFrame().ToArray();
        Assert.Equal(2, frame.Count(p => p.Shape == DebugPrimitiveShape.Sphere));
        Assert.Equal(new[] { new Vector3(40, 0, 0), new Vector3(0, 30, 0) },
            frame.Where(p => p.Shape == DebugPrimitiveShape.Line).Select(p => p.LineEnd).ToArray());   // a line from the commander to each

        static Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags FamilyOf(System.Type t)
            => ((Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute)System.Attribute.GetCustomAttribute(t,
                typeof(Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute))!).Family;
        Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.SquadContacts, FamilyOf(typeof(SquadContactsGizmo)));
        Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.CommandPicture, FamilyOf(typeof(CommandPictureGizmo)));
        Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.SquadAssignment, FamilyOf(typeof(SquadGizmo)));
    }

    /// <summary>⭐ CE-1203 (§5e FL-1) — the CONTACTS row, split from Perception: the contact line to a remembered unit and a heard contact's
    /// dashed circle are on the Contacts layer (25), not Perception (1, now the vision cones only), and nothing draws with it hidden.</summary>
    [Fact]
    public void CE1203_TheContactLines_AreOnTheContactsLayer()
    {
        _w.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new SimTransform { Position = new Vector3(0, 0, 0) });
        var mem = default(Fdp.Toolkit.Perception.Components.TargetMemory);
        Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, entityId: 42, posX: 30f, posY: 40f, scoreBoost: 1f, tick: 0u);
        _w.AddComponent(unit, mem);

        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new Hrot.Common.Diagnostics.Gizmos.LineOfSightGizmo().Draw(_w, unit, d), DebugTraceLayers.Contacts);
        Assert.NotEqual(DebugTraceLayers.Contacts, (byte)1);
    }

    /// <summary>⭐ CE-1203 (§5e FL-1) — the unit → mission-task lines join the PATHS row (5, the family they already belonged to), off the
    /// Entities bit they rode on before.</summary>
    [Fact]
    public void CE1203_TheMissionLines_AreOnThePathsLayer()
    {
        _w.RegisterManagedComponent<Fdp.Toolkit.Behavior.Components.ActiveMissionPlan>();
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new SimTransform { Position = new Vector3(0, 0, 0) });
        var plan = new Fdp.Toolkit.Behavior.Components.ActiveMissionPlan();
        plan.Plan.Tasks.Add(new Fdp.Toolkit.Behavior.Components.DomainMissionTask { BehaviorParams = "{\"target\":[100,100,0]}" });
        _w.SetManagedComponent(unit, plan);
        var gizmo = new MissionPresentationGizmo(Fdp.Modules.Geographic.Transforms.UtmTransform.AtOrigin(0, 0, 0));

        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => gizmo.Draw(_w, unit, d), DebugTraceLayers.Paths);
    }

    /// <summary>⭐ CE-4385 (handoff L-3; R-2084 hot path) — a unit's route with a LEGACY <c>"target"</c> task draws with NO garbage once warm: the target is parsed
    /// once per plan, not per frame. 📐 Measured on Windows, 2026-11-10: 540 KB a frame on an idle 5.5 km scenario. 🔴 Red-proof (compiles): <c>legacy[i]</c> back
    /// to <c>LegacyTarget(tasks[i].BehaviorParams)</c> ⇒ the second draw allocates (the JSON parse).</summary>
    [Fact]
    public void CE4385_ALegacyTargetRoute_DrawsWithNoGarbage_OnceWarm()
    {
        _w.RegisterManagedComponent<Fdp.Toolkit.Behavior.Components.ActiveMissionPlan>();
        var unit = _w.CreateEntity();
        _w.AddComponent(unit, new SimTransform { Position = new Vector3(0, 0, 0) });
        var plan = new Fdp.Toolkit.Behavior.Components.ActiveMissionPlan();
        plan.Plan.Tasks.Add(new Fdp.Toolkit.Behavior.Components.DomainMissionTask { BehaviorParams = "{\"target\":[100,100,0]}" });
        plan.Plan.Tasks.Add(new Fdp.Toolkit.Behavior.Components.DomainMissionTask { BehaviorParams = "{\"target\":[200,50,0]}" });
        _w.SetManagedComponent(unit, plan);
        var gizmo = new MissionPresentationGizmo(Fdp.Modules.Geographic.Transforms.UtmTransform.AtOrigin(0, 0, 0));
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        for (int k = 0; k < 3; k++) { buffer.Clear(); gizmo.Draw(_w, unit, buffer); }   // warm: the plan's caches, the buffer, the JIT
        Assert.True(buffer.GetFrame().Length > 0, "the route is drawn");
        buffer.Clear();
        long before = GC.GetAllocatedBytesForCurrentThread();
        gizmo.Draw(_w, unit, buffer);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    // ── ⭐ SR-192 / SR-178 — a macro instance's member lines and marker (docs/DESIGN_Scenario_Macros.md §14.2, §14.4) ─────

    private Entity MacroInstanceAt(int netId, Vector3 at, Fdp.Toolkit.Scenario.MacroExpansionState state = Fdp.Toolkit.Scenario.MacroExpansionState.Done, string reason = "")
    {
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        _w.RegisterComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>();
        _w.RegisterComponent<Fdp.Toolkit.Scenario.MacroOrigin>();
        var inst = _w.CreateEntity();
        _w.AddComponent(inst, new SimTransform { Position = at });
        _w.AddComponent(inst, new Fdp.Toolkit.Replication.Components.NetworkIdentity(netId));
        _w.AddComponent(inst, new Fdp.Toolkit.Scenario.MacroExpansionStatus { State = state, Reason = reason });
        return inst;
    }

    private Entity MemberOf(int instanceNetId, Vector3 at)
    {
        var m = _w.CreateEntity();
        _w.AddComponent(m, new SimTransform { Position = at });
        _w.AddComponent(m, new Fdp.Toolkit.Scenario.MacroOrigin { Instance = new Fdp.Toolkit.Replication.EntityRef(instanceNetId), Local = System.Guid.NewGuid() });
        return m;
    }

    [Fact]
    public void SR192_ASelectedInstanceWithThreeMembers_DrawsThreeLines_InTheMarkerColour_NeverTheSideColour()
    {
        var inst = MacroInstanceAt(77, new Vector3(5, 5, 0));
        var ends = new[] { new Vector3(10, 0, 0), new Vector3(0, 10, 0), new Vector3(-10, 0, 0) };
        foreach (var e in ends) MemberOf(77, e);
        MemberOf(88, new Vector3(99, 99, 0));   // another instance's member: no line

        new MacroMembersGizmo().Draw(_w, inst, _draw);

        var lines = _draw.GetFrame().ToArray().Where(p => p.Shape == DebugPrimitiveShape.Line).ToArray();
        Assert.Equal(3, lines.Length);
        Assert.Equal(ends.OrderBy(v => v.X).ThenBy(v => v.Y), lines.Select(p => p.LineEnd).OrderBy(v => v.X).ThenBy(v => v.Y));
        Assert.All(lines, p => Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MacroMarker.LineColour, p.Color));
        Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => new MacroMembersGizmo().Draw(_w, inst, d), DebugTraceLayers.SquadCommand);
    }

    [Fact]
    public void SR192_TheFamilyDrawsForTheSelectedInstanceOnly()
    {
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var inst = MacroInstanceAt(77, Vector3.Zero);
        _w.AddComponent(inst, new Hrot.Map.Common.Components.SelectionState { IsSelected = false });
        var policy = new Hrot.ScenarioEditor.Map.GizmoFamilyVisibilityPolicy(new Fdp.Toolkit.Diagnostics.Gizmos.Settings.GizmoSettingsRegistry(),
            Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.MacroMembers);

        Assert.Equal(GizmoScope.SelectedOrPinned, GizmoFamilies.DefaultScope(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.MacroMembers));   // not a brain family
        Assert.False(policy.IsEntityVisible(_w, inst), "an unselected instance draws no lines");
        _w.SetComponent(inst, new Hrot.Map.Common.Components.SelectionState { IsSelected = true });
        Assert.True(policy.IsEntityVisible(_w, inst), "selecting the instance is the switch");
        Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.AiOverlayFlags.MacroMembers,
            ((Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute)System.Attribute.GetCustomAttribute(typeof(MacroMembersGizmo),
                typeof(Fdp.Toolkit.Diagnostics.Gizmos.GizmoProjectorAttribute))!).Family);
    }

    [Fact]
    public void SR192_AFailedInstance_DrawsNoLines_AndItsReasonOverTheMarker()
    {
        var inst = MacroInstanceAt(77, new Vector3(5, 5, 0), Fdp.Toolkit.Scenario.MacroExpansionState.Failed, "no such macro 'test/nope'");
        MemberOf(77, new Vector3(10, 0, 0));   // even a stale member is not linked

        new MacroMembersGizmo().Draw(_w, inst, _draw);

        var frame = _draw.GetFrame().ToArray();
        Assert.DoesNotContain(frame, p => p.Shape == DebugPrimitiveShape.Line);
        var text = Assert.Single(frame, p => p.Shape == DebugPrimitiveShape.Text);
        Assert.Contains("no such macro 'test/nope'", _draw.InternMap.TryResolve(text.StringHash));
    }

    [Fact]
    public void SR178_TheInstanceMarker_IsItsOwnProfile_InTheMarkerColour_OtherEntitiesKeepTheirSide()
    {
        _w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        _w.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroInstance>();
        var inst = _w.CreateEntity();
        _w.SetManagedComponent(inst, new Fdp.Toolkit.Scenario.MacroInstance { Macro = "test/fire-team" });
        var unit = _w.CreateEntity();

        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MacroMarker.Colour, EntityPresentationGizmo.ColourOf(_w, inst));
        Assert.Equal(Hrot.Common.Diagnostics.Gizmos.AffiliationColors.For(_w, unit), EntityPresentationGizmo.ColourOf(_w, unit));
        Assert.NotEqual(Hrot.Common.Diagnostics.Gizmos.MacroMarker.Colour, Hrot.Common.Diagnostics.Gizmos.AffiliationColors.For(_w, unit));

        // the class table's ScenarioMacro row points at the marker's own profile (not the cultural-feature footprint), and it is solid lines only
        Assert.Equal(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.ScenarioMacro,
            Hrot.Presentation.Map.EntityClassShapeLibrary.ProfileOfClass["ScenarioMacro"]);
        Assert.True(new GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary().TryGetProfile("scenario_macro", out var profile));
        Assert.True(profile.Elements.Count >= 2);   // the frame and the M
    }
}
