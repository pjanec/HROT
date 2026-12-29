using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.ScenarioEditor.Gizmos;
using Hrot.ScenarioEditor.Systems;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐ <c>CE-6695</c> (docs/DESIGN_Add_Entity_Picker.md §2l LP-4) — moving or deleting a station's BUILDING carries its post, in one undo step; the post alone does not take the building.
/// </summary>
public sealed class StationFollowsItsBuildingTests
{
    private sealed class Steps : IEditStepRecorder
    {
        public int Depth; public readonly List<string> Outer = new();
        public void Begin(EntityRepository repo, string label) { if (Depth++ == 0) Outer.Add(label); }
        public void End(EntityRepository repo) => Depth--;
        public void Cancel(EntityRepository repo) => Depth--;
    }

    private static (EntityRepository World, Entity House, Entity Post, Entity Other, Steps Steps) World()
    {
        var tkb = new TkbDatabase();
        NedTkbCatalog.RegisterAll(tkb);
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TerrainFeature>(); w.RegisterComponent<RefKey>(); w.RegisterComponent<TkbIdentity>();
        w.SetSingletonManaged<ITkbDatabase>(tkb);
        Entity At(float x, float y)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            return e;
        }
        var house = At(10f, 10f);
        w.AddComponent(house, new TerrainFeature { Kind = TerrainFeature.House, Template = new FixedString32("hospital"), Target = new FixedString64("hospital-1") });
        var post = At(40f, 9f);
        w.AddComponent(post, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Station_Hospital });
        w.AddComponent(post, new RefKey("hospital-1"));
        var other = At(80f, 80f);
        w.AddComponent(other, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Station_Hospital });
        w.AddComponent(other, new RefKey("hospital-2"));
        var steps = new Steps();
        EditSteps.Install(w, steps);
        return (w, house, post, other, steps);
    }

    private static Fdp.Toolkit.Vis2D.Abstractions.ISelectionState NoSelection(EntityRepository w)
    {
        if (!w.IsComponentTypeRegistered<Hrot.Map.Common.Components.SelectionState>()) w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        return new Hrot.ScenarioEditor.Selection.EcsSelectionState(w);
    }

    /// <summary>🔴 Red-proof: the posts not added to the group ⇒ no group at all (a single unit) ⇒ red.</summary>
    [Fact]
    public void CE6695_DraggingTheBuilding_CarriesItsPost_InOneStep()
    {
        var (w, house, post, other, steps) = World();
        var group = GroupTransform.ForGrab(w, NoSelection(w), null, house, withMembers: true);
        Assert.NotNull(group);
        Assert.True(group!.Move(new Vector2(5f, -3f)));
        Assert.Equal(new Vector3(15f, 7f, 0f), (Vector3)w.GetComponentRO<SimTransform>(house).Position);
        Assert.Equal(new Vector3(45f, 6f, 0f), (Vector3)w.GetComponentRO<SimTransform>(post).Position);
        Assert.Equal(new Vector3(80f, 80f, 0f), (Vector3)w.GetComponentRO<SimTransform>(other).Position);
        Assert.Equal(new[] { "Move" }, steps.Outer.ToArray());
        Assert.Null(GroupTransform.ForGrab(w, NoSelection(w), null, post, withMembers: true));   // the post alone moves alone
    }

    /// <summary>⭐ CE-6696 — turning the building swings the post round its pivot and turns it by the same, one step. 🔴 Red-proof: <c>SwingPosts</c> not called ⇒ the post stays ⇒ red.</summary>
    [Fact]
    public void CE6696_TurningTheBuilding_SwingsItsPostRoundThePivot_InOneStep()
    {
        var (w, house, post, other, steps) = World();
        Assert.True(TerrainFeatureOps.SetHeading(w, house, 90f));
        var p = (Vector3)w.GetComponentRO<SimTransform>(post).Position;
        Assert.True(Vector3.Distance(new Vector3(11f, 40f, 0f), p) < 1e-3f, $"(40,9) turned 90 deg about (10,10) is (11,40), not {p}");
        Assert.True(Math.Abs(Fdp.Core.SimMath.ExtractYaw(w.GetComponentRO<SimTransform>(post).Rotation) - MathF.PI / 2f) < 1e-3f, "it turned with it");
        Assert.Equal(new Vector3(80f, 80f, 0f), (Vector3)w.GetComponentRO<SimTransform>(other).Position);
        Assert.Single(steps.Outer);
    }

    /// <summary>🔴 Red-proof: <c>DeleteUnits</c> not asking for the posts ⇒ the post stays ⇒ red.</summary>
    [Fact]
    public void CE6695_DeletingTheBuilding_DeletesItsPost_InOneStep_AndTheOtherWayRoundDoesNot()
    {
        var (w, house, post, other, steps) = World();
        SelectionInteractionSystem.DeleteUnits(w, new[] { house }, withMembers: false);
        Assert.False(w.IsAlive(house));
        Assert.False(w.IsAlive(post));
        Assert.True(w.IsAlive(other));
        Assert.Equal(new[] { "Delete" }, steps.Outer.ToArray());

        var (w2, house2, post2, _, _) = World();
        SelectionInteractionSystem.DeleteUnits(w2, new[] { post2 }, withMembers: false);
        Assert.True(w2.IsAlive(house2));
    }
}
