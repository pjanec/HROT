using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Forms;
using ImGuiNET;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐ U-23 / D3 (docs/UX/DESIGN_Details_Forms.md §3) — the <b>Unit</b> form in a real frame: name, side, strength read from the world, the expert row under
/// <i>Details for experts</i>; ⭐ §2.4 — ONE editable rule: a recording (the run state <c>Replay</c>) is read-only. The bundle registers the declared forms.
/// 🔴 Red-proof (compiles): the Unit form's Side reading the wrong index map ⇒ <c>Side = Red</c> ⇒ red. Renders: <c>HROT_RAIL_SHOTS</c> ⇒ <c>unit-form.png</c>.
/// </summary>
[Collection(Hrot.Editor.AiShared.Tests.PanelSnapshotTestCollection.Name)]
public sealed class TheUnitFormDrawsTests
{
    /// <summary>⭐ R-2 — what a form SHOWS for the field (the explicit delegate, else the vocabulary's reader); a missing value fails the rail.</summary>
    private static double Num(FormField f, EntityRepository w, Entity e) { Assert.True(f.TryReadNumber(w, e, out var v)); return v; }

    private static int ListIdx(string label) { for (int i = 0; i < HrotForms.Unit.Lists.Count; i++) if (HrotForms.Unit.Lists[i].Label == label) return i; return -1; }
    private static int FieldIdx(string label) { for (int i = 0; i < HrotForms.Unit.Fields.Count; i++) if (HrotForms.Unit.Fields[i].Label == label) return i; return -1; }

    [SkippableFact]
    public void U23_TheUnitForm_ReadsTheWorld_AndARecordingIsReadOnly()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        var e = world.CreateEntity();
        world.AddComponent(e, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(e, new Health { Current = 80, Max = 100 });
        world.AddComponent(e, new NetworkIdentity(42));

        HrotForms.EnsureRegistered();
        Assert.Contains(FormCatalogue.All, f => f.Id == HrotForms.Unit.Id);   // the bundle's one registration
        Assert.True(HrotForms.Unit.OffersFor(world, e));
        Assert.True(FormDetailsView.Editable(VariableRunState.Planning, world));
        Assert.False(FormDetailsView.Editable(VariableRunState.Replay, world));   // §2.4: a recording is read-only, one rule

        var view = new FormDetailsView(HrotForms.Unit, () => world);
        view.View.ExpertOpen = true;
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(4, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 300));
            ImGui.Begin("Details##unit-form");
            view.View.Draw(HrotForms.Unit, world, new[] { e }, editable: true);
            ImGui.End();
        });
        Assert.Equal(new[] { "Name = Alpha 1-1", "Side = Blue", "Strength = 80 / 100", "Entity id = 42" }, view.View.Rows);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form.png"));
    }

    /// <summary>
    /// ⭐⭐ CE-4961 (LC-34, Add Entity D6c; mockup docs/UX/floor-3d-visual.svg) (rail d) — the Unit form's <b>Level</b> row, in a real frame: a man standing INSIDE a building (the terrain stacks ground · 3 m · 6 m under him) reads
    /// <i>Level = Ground  0.0 m</i>; the same form for a man on open ground has NO Level row. 🔴 Red-proof (compiles): <c>LevelFacts.Has</c> always true ⇒ the open-ground form shows the row ⇒ red; the field dropped from <c>HrotForms.Unit</c> ⇒ no row inside either.
    /// </summary>
    [SkippableFact]
    public void CE4961_TheUnitForm_ShowsTheLevelRow_OnlyForAManInsideABuilding()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Fdp.Core.SimTransform>(); world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,3],[10,0,3],[10,10,3],[0,10,3],[0,0,3]]] } },
              { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,6],[10,0,6],[10,10,6],[0,10,6],[0,0,6]]] } } ] }
            """, "range"));
        Entity Man(string name, float x, float y)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = ForceId.Friend });
            world.AddComponent(e, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(x, y, 0), Rotation = System.Numerics.Quaternion.Identity });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            return e;
        }
        var inside = Man("Rifleman 3", 5, 5); var outside = Man("Rifleman 4", 50, 50);
        HrotForms.EnsureRegistered();
        var view = new FormView();
        using var frame = UiFrameHarness.Begin(700, 420);
        void Draw(Entity e) => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 300));
            ImGui.Begin("Details##unit-level");
            view.Draw(HrotForms.Unit, world, new[] { e }, editable: true);
            ImGui.End();
        });
        Draw(inside);
        Assert.Contains("Level = Ground  0.0 m", view.Rows);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-level.png"));
        Draw(outside);
        Assert.DoesNotContain(view.Rows, r => r.StartsWith("Level"));
    }

    /// <summary>⭐ CE-6602 / CE-6592 ⑨ (ui; found walking tutorial T12) — a WEATHER REGION gets a <b>Weather</b> tab (the ONE weather rows, reading the region) and no
    /// Shape tab; and, being a map graphic, none of the Unit tab's actor rows (Playable, Aboard, Knows about, Commander, Carried by, Carries) — a man keeps them.
    /// 🔴 Red-proofs (compile): <c>Weather.Offers</c> → <c>HasSpawn</c> ⇒ red; <c>IsActor</c> → <c>true</c> ⇒ red.</summary>
    [Fact]
    public void CE6602_AWeatherRegion_HasAWeatherTab_AndNoActorRows()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Hrot.Common.SpawnArea>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        world.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>(); world.RegisterComponent<Hrot.Common.Playable>();
        var region = world.CreateEntity();
        world.AddComponent(region, new EntityInfo { Name = new FixedString64("Weather Region 1") });
        world.AddComponent(region, new Fdp.Toolkit.Perception.MapGraphic());
        world.AddComponent(region, new Fdp.Toolkit.Weather.WeatherConditions { VisibilityM = 20000, FogVisibilityM = 150 });
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Rifleman") });
        HrotForms.EnsureRegistered();

        Assert.True(HrotForms.Weather.OffersFor(world, region));
        Assert.False(HrotForms.Shape.OffersFor(world, region));
        Assert.False(HrotForms.Weather.OffersFor(world, man));
        Assert.Equal(150.0, Num(Assert.Single(HrotForms.Weather.Fields, f => f.Label == "Fog visibility"), world, region));
        Assert.All(HrotForms.Weather.Fields, f => Assert.False(f.Attribute != null && f.Definition == null));

        string[] actorLists = { "Aboard", "Knows about", "Commander", "Carried by", "Carries" };
        foreach (var label in actorLists)
        {
            var list = Assert.Single(HrotForms.Unit.Lists, l => l.Label == label);
            Assert.False(list.Has is null || list.Has(world, region), label + " offered on a map graphic");
            Assert.True(list.Has is null || list.Has(world, man), label + " not offered on a man");
        }
        var playable = Assert.Single(HrotForms.Unit.Fields, f => f.Label == "Playable");
        Assert.False(playable.Has!(world, region));
        Assert.True(playable.Has!(world, man));
    }

    /// <summary>⭐ CE-6624 (moving rooms §7.13 TE-4…TE-6; found walking T17) — a TRAIN CAR's Unit tab shows the Track rows and the <i>Coupled behind</i> list (with the
    /// car in front and the gap once coupled), and none of a soldier's lists; a man keeps his. 🔴 Red-proof (compiles): <c>IsActor</c> without the car test ⇒ "Commander" offered ⇒ red.</summary>
    [Fact]
    public void CE6624_ATrainCar_ShowsItsTrack_AndCoupledBehind_AndNoSoldierRows()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Fdp.Toolkit.Terrain.Track>(); world.RegisterComponent<Fdp.Toolkit.Terrain.TrackCoupling>();
        world.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>(); world.RegisterComponent<Hrot.Common.Playable>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var front = world.CreateEntity();
        world.AddComponent(front, new Fdp.Toolkit.Replication.Components.NetworkIdentity(42));
        world.AddComponent(front, new EntityInfo { Name = new FixedString64("Train Car 1") });
        world.AddComponent(front, new Fdp.Toolkit.Terrain.Track { Kind = Fdp.Toolkit.Terrain.TrackKind.Path, Speed = 8f, Dwell = 12f, DoorSeconds = 2f });
        var car = world.CreateEntity();
        world.AddComponent(car, new EntityInfo { Name = new FixedString64("Train Car 2") });
        world.AddComponent(car, new Fdp.Toolkit.Terrain.Track { Kind = Fdp.Toolkit.Terrain.TrackKind.Path, Speed = 8f, Dwell = 12f, DoorSeconds = 2f });
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Rifleman") });
        HrotForms.EnsureRegistered();

        foreach (var label in new[] { "Aboard", "Knows about", "Commander", "Carried by", "Carries", "Second man" })
        {
            var list = Assert.Single(HrotForms.Unit.Lists, l => l.Label == label);
            Assert.False(list.Has is null || list.Has(world, car), label + " offered on a train car");
            Assert.True(list.Has is null || list.Has(world, man), label + " not offered on a man");
        }
        var kind = Assert.Single(HrotForms.Unit.Fields, f => f.Label == "Kind" && f.Section == "Track");
        Assert.True(kind.Has!(world, car)); Assert.False(kind.Has!(world, man));
        Assert.Equal("Train — runs its route, 12 s at each station", kind.ReadText!(world, car).ToString());
        var coupled = Assert.Single(HrotForms.Unit.Lists, l => l.Label == "Coupled behind");
        Assert.True(coupled.Has!(world, car)); Assert.False(coupled.Has!(world, man));
        var rows = new System.Collections.Generic.List<Fdp.Presentation.Forms.FormListItem>();
        coupled.Fill(world, car, rows);
        Assert.Empty(rows);                                                     // leads: its own route
        world.AddComponent(car, new Fdp.Toolkit.Terrain.TrackCoupling { Leader = new Fdp.Toolkit.Replication.EntityRef(42), Behind = 8.6f });   // ⭐ CE-6625 — an EntityLink
        coupled.Fill(world, car, rows);
        var row = Assert.Single(rows);
        Assert.Equal("8.6 m behind", row.Role); Assert.Equal("Train Car 1", row.Who.ToString()); Assert.Equal(car, row.Item);
        Assert.Equal("a car cannot couple behind itself", coupled.Add!(world, car, car));
        Assert.Equal("it couples only behind another train car", Hrot.Presentation.Forms.TrackCars.CoupleBehind(world, front, man));
        Assert.Equal("that would close a loop of cars", Hrot.Presentation.Forms.TrackCars.CoupleBehind(world, front, car));
    }

    /// <summary>⭐ CE-6662 (ui; found walking tutorial T46) — a spawn area's <i>Spawn at</i> row makes it a one-man spawn POINT through the edit path (a drawn area defaults to anywhere
    /// inside). 🔴 Red-proof: the installer's handler removed ⇒ the mode stays Area ⇒ red.</summary>
    [Fact]
    public void CE6662_ASpawnArea_IsMadeAOneManPoint()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<Hrot.Common.SpawnArea>(); world.RegisterComponent<NetworkIdentity>();
        var spawn = world.CreateEntity();
        world.AddComponent(spawn, new NetworkIdentity(23));
        world.AddComponent(spawn, new Hrot.Common.SpawnArea { Side = ForceId.Friend });
        world.SetAuthority<Hrot.Common.SpawnArea>(spawn, true);
        HrotForms.EnsureRegistered();
        var row = Assert.Single(HrotForms.Shape.Fields, f => f.Label == "Spawn at");
        Assert.NotNull(row.Definition);
        Assert.Equal(0, row.TryReadNumber(world, spawn, out var mode) ? (int)mode : -1);

        Fdp.Toolkit.Replication.Edits.Edits.Submit(world, Fdp.Toolkit.Replication.Edits.EditOp.Write(spawn,
            new Fdp.Toolkit.Replication.Patching.EntityAttributeChange { AttributeId = Fdp.Toolkit.Replication.Patching.AttributeIds.SpawnAreaMode, Value = row.ChoiceValue!(1) }, "Set the spawn mode"));
        Assert.Equal(Hrot.Common.SpawnAreaMode.Point, world.GetComponentRO<Hrot.Common.SpawnArea>(spawn).Mode);
    }

    /// <summary>⭐ CE-6657 (ui; found walking tutorial T40) — a spawn area's <i>Training site</i> row offers the named places (areas and points, never a man), writes
    /// <c>SpawnArea.Site</c> through the edit path, names the chosen one and clears on <i>none</i>. 🔴 Red-proof (compiles): <c>SetSite</c> not submitting ⇒ the site stays 0 ⇒ red.</summary>
    [Fact]
    public void CE6657_ASpawnArea_IsGivenATrainingSite()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Hrot.Common.SpawnArea>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>(); world.RegisterComponent<Fdp.Toolkit.Scenario.RefKey>();
        var laneGuid = System.Guid.NewGuid();
        var lane = world.CreateEntity();
        world.AddComponent(lane, new Fdp.Toolkit.Scenario.EntityGuid(laneGuid));
        world.AddComponent(lane, new EntityInfo { Name = new FixedString64("Lane1") });
        world.AddComponent(lane, new NetworkIdentity(21));
        world.AddComponent(lane, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)8803 });
        var man = world.CreateEntity();
        world.AddComponent(man, new NetworkIdentity(22));
        world.AddComponent(man, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)2017 });
        var spawn = world.CreateEntity();
        world.AddComponent(spawn, new NetworkIdentity(23));
        world.AddComponent(spawn, new Hrot.Common.SpawnArea { Side = ForceId.Friend });
        world.SetAuthority<Hrot.Common.SpawnArea>(spawn, true);
        HrotForms.EnsureRegistered();
        var row = Assert.Single(HrotForms.Shape.Fields, f => f.Label == "Training site");
        Assert.NotNull(row.Definition);

        Span<Entity> into = stackalloc Entity[8];
        int n = row.EntityChoices!(world, spawn, into);
        Assert.Equal(1, n); Assert.Equal(lane, into[0]);

        Assert.Null(row.EntityChoiceApply!(world, spawn, lane));
        Assert.Equal(21, world.GetComponentRO<Hrot.Common.SpawnArea>(spawn).Site.Ref.NetworkId);
        Assert.Contains(laneGuid.ToString(), world.GetComponentRO<Hrot.Common.SpawnArea>(spawn).Site.Spec.ToString());   // saved by GUID, not by network id
        Assert.Equal("Lane1", row.ReadText!(world, spawn).ToString());
        Assert.Equal("Lane1", world.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(lane).Value.ToString());   // an episode names the place by key

        Assert.Null(row.EntityChoiceApply!(world, spawn, Entity.Null));
        Assert.Equal(0, world.GetComponentRO<Hrot.Common.SpawnArea>(spawn).Site.Ref.NetworkId);
    }

    /// <summary>⭐ U-23 / D5 — the <b>Shape</b> form is offered for a spawn area (a weather region's weather is the Weather tab since CE-6602), and a spawn area's rows read the world.
    /// 🔴 Red-proof (compiles): <c>FormDecl.OffersFor</c> ignoring <c>Offers</c> ⇒ not offered (no Requires) ⇒ red.</summary>
    [Fact]
    public void U23_TheShapeForm_IsOfferedForASpawnArea_AndReadsIt()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Hrot.Common.SpawnArea>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        var spawn = world.CreateEntity();
        world.AddComponent(spawn, new Hrot.Common.SpawnArea { Side = ForceId.Hostile, FacingDeg = 90 });
        var unit = world.CreateEntity();
        world.AddComponent(unit, new EntityInfo { Name = new FixedString64("Alpha") });
        HrotForms.EnsureRegistered();
        Assert.True(HrotForms.Shape.OffersFor(world, spawn));
        Assert.False(HrotForms.Shape.OffersFor(world, unit));
        Assert.Equal(1.0, Num(HrotForms.Shape.Fields[0], world, spawn));   // Red
        Assert.Equal(90.0, Num(HrotForms.Shape.Fields[1], world, spawn));
        Assert.Equal("90 °", FormView.Format(HrotForms.Shape.Fields[1], 90, default));
        Assert.All(HrotForms.Shape.Fields, f => Assert.False(f.Attribute != null && f.Definition == null));   // every field names a vocabulary attribute
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §3) — the Unit form's start-state rows in a real frame: <i>Weapon</i> (posture) and <i>In hand</i> read the
    /// saved <c>WeaponPosture</c> (B-5 S2), <i>Aboard</i> lists the vehicle and the seat's role. 🔴 Red-proof (compiles): <c>FillAboard</c> returning nothing ⇒ red.</summary>
    [SkippableFact]
    public void U24_S5_TheUnitForm_ShowsTheWeaponStateAndWhereHeRides()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
        world.RegisterComponent<NetworkIdentity>();
        var enemy = world.CreateEntity();
        world.AddComponent(enemy, new EntityInfo { Name = new FixedString64("Enemy 1") });
        world.AddComponent(enemy, new NetworkIdentity(9));
        var bmp = world.CreateEntity();
        world.AddComponent(bmp, new EntityInfo { Name = new FixedString64("BMP 1") });
        var seats = new Fdp.Toolkit.Behavior.Components.CarrierSeats { SeatCount = 4 };
        seats.Roles[0] = Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
        world.AddComponent(bmp, seats);
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Target = enemy, HeldItem = Fdp.Toolkit.Combat.Components.HeldItemKind.Binoculars });
        world.AddComponent(man, new NetworkIdentity(7));
        world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = bmp, Seat = 0 });

        HrotForms.EnsureRegistered();
        var view = new FormView { Pick = new OnePick(new Fdp.Toolkit.Replication.EntityRef(7), "form.unit.pick" + FieldIdx("Aimed at")) };   // he picks HIMSELF to aim at
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 320));
            ImGui.Begin("Details##unit-s5");
            view.Draw(HrotForms.Unit, world, new[] { man }, editable: true);
            ImGui.End();
        });
        Assert.Contains("Weapon = Aimed", view.Rows);
        Assert.Contains("In hand = Binoculars", view.Rows);
        Assert.Contains("Aimed at = Enemy 1", view.Rows);   // ⭐ the aim is an inline field on the Weapon row now (U-24 part 4), not a list
        Assert.Equal(new[] { "Driver", "BMP 1" }, view.ListRows);
        Assert.Equal(FormMark.Refused, view.MarkOf(FieldIdx("Aimed at")));   // the pick came back through the one context and was refused with the reason
        Assert.NotNull(HrotForms.Unit.Fields.First(f => f.Label == "Weapon").Definition);   // the row writes a vocabulary attribute (Weapon.Posture)
        Assert.NotNull(HrotForms.Unit.Fields.First(f => f.Label == "In hand").Definition);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-s5.png"));
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §3) — the Unit form's <b>Knows about</b> list in a real frame (R-4157): ONLY the seeds this station sent, each with its outcome (pending · applied · refused), never his <c>TargetMemory</c>; <i>Add…</i> picks through the one context and seeds the target
    /// through <c>KnowledgeOrders.SeedTarget</c> (a <c>SeedTargetCommand</c> on the bus); he cannot be asked to know of himself; with no <c>TargetMemory</c> (a station that does not run his brain) the footer says where it is known.
    /// 🔴 Red-proof (compiles): <c>FillSeeds</c> reading <c>TargetMemory</c> again ⇒ the enemy listed before any seed ⇒ red.</summary>
    [SkippableFact]
    public void U24_S5_KnowsAbout_ListsTheRememberedTargets_AndAddSeedsThroughTheOneOrder()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Perception.Components.TargetMemory>();
        world.RegisterEvent<Fdp.Toolkit.Perception.Events.SeedTargetCommand>();
        var enemy = world.CreateEntity();
        world.AddComponent(enemy, new EntityInfo { Name = new FixedString64("Enemy 1") });
        world.AddComponent(enemy, new NetworkIdentity(9));
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new NetworkIdentity(7));
        var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
        Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)enemy.PackedValue, 10f, 20f, 1f, 1);
        world.AddComponent(man, mem);
        var bare = world.CreateEntity();   // a unit whose brain is elsewhere: no TargetMemory here
        world.AddComponent(bare, new EntityInfo { Name = new FixedString64("Bravo 2") });

        HrotForms.EnsureRegistered();
        int list = ListIdx("Knows about");
        Assert.True(list >= 0);
        Assert.Null(HrotForms.Unit.Lists[list].Remove);   // nothing in the engine forgets a target on request
        var pick = new OnePick(new Fdp.Toolkit.Replication.EntityRef(7), "form.unit.list" + list);   // he is picked as HIS OWN known unit
        var view = new FormView { Pick = pick };
        using var frame = UiFrameHarness.Begin(700, 420);
        void Draw(Entity who) => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-knows");
            view.Draw(HrotForms.Unit, world, new[] { who }, editable: true);
            ImGui.End();
        });
        Draw(man);
        Assert.Empty(view.ListRows);   // ⭐ R-4157: his TargetMemory holds the enemy, but the form shows only the SEEDS this station sent — what he knows now is the Brain tab's, where the brain runs
        Assert.Equal("what he knows now: the Brain tab, where his brain runs", HrotForms.Unit.Lists[list].Footer!(world, man));
        Assert.Equal("he cannot know of himself", HrotForms.Unit.Lists[list].Add!(world, man, man));
        Assert.Null(HrotForms.Unit.Lists[list].Add!(world, man, enemy));   // what the picked enemy sends
        world.Bus.SwapBuffers();
        var sent = world.Bus.Read<Fdp.Toolkit.Perception.Events.SeedTargetCommand>();
        Assert.Equal(1, sent.Length);
        Assert.Equal(man, sent[0].Perceiver); Assert.Equal(enemy, sent[0].Target);
        // CE-6675 — the seed must outlast a fight, not be forgotten in 5 s: how long it stays above the forget floor
        Assert.True((sent[0].ScoreBoost - Fdp.Toolkit.Perception.PerceptionConstants.ForgetThreatScore)
                    / Fdp.Toolkit.Perception.PerceptionConstants.ThreatScoreDecayPerSecond >= 600f);
        Draw(man);
        Assert.Equal(new[] { "Pending", "Enemy 1" }, view.ListRows.Skip(view.ListRows.Count - 2).ToArray());   // sent, unanswered
        var seeds = Hrot.Common.Orders.KnowledgeOrders.SeedsOf(world);
        Assert.Equal(1, seeds.Count);
        Fdp.Toolkit.Replication.Edits.EditOutcomes.Report(world, seeds[0].RequestId, 7, Fdp.Toolkit.Replication.Edits.EditStatus.Applied, null, 3);
        view = new FormView(); Draw(man);
        Assert.Equal(new[] { "Applied", "Enemy 1" }, view.ListRows.Skip(view.ListRows.Count - 2).ToArray());
        Assert.Null(HrotForms.Unit.Lists[list].Add!(world, man, bare));   // a second seed, refused by the owner
        Fdp.Toolkit.Replication.Edits.EditOutcomes.Report(world, seeds[1].RequestId, 7, Fdp.Toolkit.Replication.Edits.EditStatus.Refused, "not his brain", 3);
        view = new FormView(); Draw(man);
        Assert.Equal(new[] { "Applied", "Enemy 1", "Refused", "Bravo 2" }, view.ListRows.Skip(view.ListRows.Count - 4).ToArray());
        Assert.Equal("not his brain", HrotForms.Unit.Lists[list].Footer!(world, man));   // the refusal's reason takes the footer
        view = new FormView();
        Draw(bare);
        Assert.Empty(view.ListRows);                       // nobody seeded anything for him: no rows
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) { view = new FormView(); Draw(man); frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-knows.png")); }
    }

    /// <summary>⭐ U-23 part 5 (DESIGN_Details_Forms §4.0a) — the Summary tab retired into the Unit form: <i>Strength</i> reads <c>80 / 100</c> (the write stays <c>Health.Current</c>), the expert rows <i>Position · Kind · DIS type · Shown as</i> read the world through the ONE
    /// <c>EntityFacts</c>; a STATIC unit's frame allocates nothing; Summary is no longer offered where the form is, and still is for an entity with no <c>EntityInfo</c>.
    /// 🔴 Red-proof (compiles): <c>FormView.Refresh</c> dropping the max from <c>Shown</c> ⇒ "80" ⇒ red. Renders: <c>unit-form.png</c>.</summary>
    [SkippableFact]
    public void U23_P5_TheUnitForm_AbsorbsTheSummary_StrengthOverMax_ExpertFacts_0B_AndTheTabIsNotOffered()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<Hrot.Map.Common.Components.ResolvedStyle>();
        var e = world.CreateEntity();
        world.AddComponent(e, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(e, new Health { Current = 80, Max = 100 });
        world.AddComponent(e, new NetworkIdentity(42));
        world.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(12.34f, 5f, 0f), Rotation = System.Numerics.Quaternion.Identity });
        var style = Hrot.Map.Common.Components.ResolvedStyle.CreateDefault(); style.Affiliation = ForceId.Hostile;   // drawn as Red though he is Blue
        world.AddComponent(e, style);
        var dis = new DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = 1 };
        world.SetDisType(e, dis);

        HrotForms.EnsureRegistered();
        var view = new FormView { ExpertOpen = true };
        using var frame = UiFrameHarness.Begin(700, 420);
        Action draw = () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-p5");
            view.Draw(HrotForms.Unit, world, new[] { e }, editable: true);
            ImGui.End();
        };
        var sel = new[] { e };
        draw = () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-p5");
            view.Draw(HrotForms.Unit, world, sel, editable: true);
            ImGui.End();
        };
        for (int i = 0; i < 5; i++) frame.Step(draw);
        Assert.Contains("Strength = 80 / 100", view.Rows);
        Assert.Contains("Position = 12.3, 5.0, 0.0 m", view.Rows);
        Assert.Contains("DIS type = " + Hrot.Presentation.Forms.EntityFacts.DisText(dis), view.Rows);
        Assert.Contains("Shown as = Hostile", view.Rows);
        Assert.Contains(view.Rows, r => r.StartsWith("Kind = "));
        Assert.Equal("Health.Current", HrotForms.Unit.Fields.First(f => f.Label == "Strength").Attribute);   // reads over a max, writes the current value
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form.png"));

        Assert.Equal(0L, Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 3; i++) frame.Step(draw);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }));   // a static unit: nothing is rebuilt, nothing allocated
        world.SetComponent(e, new SimTransform { Position = new System.Numerics.Vector3(12.36f, 5f, 0f), Rotation = System.Numerics.Quaternion.Identity });   // moved 2 cm: the text stays
        frame.Step(draw);
        Assert.Contains("Position = 12.3, 5.0, 0.0 m", view.Rows);
        world.SetComponent(e, new SimTransform { Position = new System.Numerics.Vector3(20f, 5f, 0f), Rotation = System.Numerics.Quaternion.Identity });   // moved 8 m: it follows
        frame.Step(draw);
        Assert.Contains("Position = 20.0, 5.0, 0.0 m", view.Rows);

        // the Summary tab is not offered where the Unit form is — and still is for an entity the form is not offered for
        var summary = Hrot.Editor.AiShared.Shell.EntitySummaryViewDescriptor.For(() => world);
        Assert.False(summary.AppliesTo(DetailsContext.Empty("Scenario") with { Entities = new[] { e } }));
        var bare = world.CreateEntity();
        Assert.True(summary.AppliesTo(DetailsContext.Empty("Scenario") with { Entities = new[] { bare } }));
    }

    /// <summary>
    /// ⭐ CE-6501 (docs/designs/engineering/DESIGN_Bridge_Laying.md §13) — a bridge engineer's Unit form: the <b>Bridge</b> row says what it does with its span
    /// (<c>BridgeLayerLook</c>: carried with the count, laying, no span), and the <b>Refused</b> row appears only while its replicated refusal is set, in
    /// <c>BridgeLaying.Say</c>'s words; a man has neither row. 🔒 Red-proof (compiles): <c>BridgeFacts.IsRefused</c> answering true always ⇒ the clean engineer shows a Refused row ⇒ red.
    /// </summary>
    [Fact]
    public void CE6501_ABridgeEngineer_ShowsItsSpan_AndItsRefusalOnlyWhileRefused()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Terrain.BridgeCarried>(); world.RegisterComponent<Health>();
        var engineer = world.CreateEntity();
        world.AddComponent(engineer, new Fdp.Toolkit.Terrain.BridgeCarried { Count = 1, BridgeType = 8825 });
        var man = world.CreateEntity();
        world.AddComponent(man, new Health { Current = 100, Max = 100 });
        FormField Row(string label) => HrotForms.Unit.Fields.First(f => f.Label == label);

        Assert.True(Row("Bridge").Has!(world, engineer));
        Assert.Equal("Carried — 1 span", Row("Bridge").ReadText!(world, engineer).ToString());
        Assert.False(Row("Refused").Has!(world, engineer));
        Assert.False(Row("Bridge").Has!(world, man));

        world.SetComponent(engineer, new Fdp.Toolkit.Terrain.BridgeCarried { Count = 1, BridgeType = 8825, Refusal = Fdp.Toolkit.Terrain.BridgeRefusal.NoWater, GapM = 0f });
        Assert.True(Row("Refused").Has!(world, engineer));
        Assert.Equal("there is no water between the two banks", Row("Refused").ReadText!(world, engineer).ToString());

        world.SetComponent(engineer, new Fdp.Toolkit.Terrain.BridgeCarried { Count = 0, BridgeType = 8825 });
        Assert.Equal("No span on board (laid)", Row("Bridge").ReadText!(world, engineer).ToString());
        Assert.False(Row("Refused").Has!(world, engineer));
    }

    /// <summary>⭐ CE-4973 (LC-47) — a squad's Unit tab has no soldier rows (Weapon, In hand, Aboard / Board…, Carried by, Carries, Second man…); a man keeps them.
    /// 🔴 Red-proof (compiles): <c>IsMan</c> answering true ⇒ the squad has the Weapon row ⇒ red.</summary>
    [Fact]
    public void CE4973_ASquadsUnitTab_HasNoSoldierRows_AManKeepsThem()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); world.RegisterComponent<Health>();
        var squad = world.CreateEntity();
        world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        var man = world.CreateEntity();
        world.AddComponent(man, new Health { Current = 100, Max = 100 });
        FormField Row(string label) => HrotForms.Unit.Fields.First(f => f.Label == label);
        foreach (var label in new[] { "Weapon", "In hand" })
        {
            Assert.False(Row(label).Has!(world, squad), label);
            Assert.True(Row(label).Has!(world, man), label);
        }
        foreach (var label in new[] { "Aboard", "Carried by", "Carries", "Second man" })
        {
            var list = HrotForms.Unit.Lists[ListIdx(label)];
            Assert.False(list.Has!(world, squad), label);
            Assert.True(list.Has!(world, man), label);
        }
    }

    /// <summary>
    /// ⭐ CE-11061 (docs/DESIGN_Injury_States.md §9, mockup UX/revive-visual.svg) — the Strength row's trailing REVIVE in a real frame: offered for a dead man and
    /// a hurt one, not for a man at full health; a click submits ONE <c>Revive</c> op for him (and never a Health write — R-11021: the number sets only the
    /// number); the steady frame allocates nothing. 🔴 Red-proof (compiles): <c>ReviveOffered</c> answering false ⇒ red. Renders <c>unit-form-revive.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE11061_TheStrengthRow_OffersReviveWhileHeIsHurt_AndAClickSubmitsOneRevive()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        var dead = world.CreateEntity();
        world.AddComponent(dead, new EntityInfo { Name = new FixedString64("Pvt. Novak"), ForceId = ForceId.Friend });
        world.AddComponent(dead, new Health { Current = 0, Max = 100 });
        var whole = world.CreateEntity();
        world.AddComponent(whole, new EntityInfo { Name = new FixedString64("Pvt. Lee"), ForceId = ForceId.Friend });
        world.AddComponent(whole, new Health { Current = 100, Max = 100 });

        HrotForms.EnsureRegistered();
        int strength = FieldIdx("Strength");
        var ops = new List<Fdp.Toolkit.Replication.Edits.EditOp>();
        var view = new FormView { Submit = (w, op) => { ops.Add(op); return new Fdp.Toolkit.Replication.Edits.EditTicket(Guid.NewGuid(), Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Requested); } };
        var sel = new[] { dead };
        using var frame = UiFrameHarness.Begin(700, 420);
        Action draw = () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-revive");
            view.Draw(HrotForms.Unit, world, sel, editable: true);
            ImGui.End();
        };
        for (int i = 0; i < 5; i++) frame.Step(draw);
        Assert.Contains("Strength = 0 / 100", view.Rows);
        Assert.True(view.ActionOfferedForTest(strength, world, sel));
        Assert.False(view.ActionOfferedForTest(strength, world, new[] { whole }));
        Assert.True(Hrot.Presentation.Forms.HrotForms.ReviveOffered(world, dead));
        world.SetComponent(dead, new Health { Current = 60, Max = 100 });
        Assert.True(Hrot.Presentation.Forms.HrotForms.ReviveOffered(world, dead));   // wounded: offered too (RV-2)
        world.SetComponent(dead, new Health { Current = 0, Max = 100 });
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-revive.png"));

        Assert.Equal(0L, Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 3; i++) frame.Step(draw);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }));   // the button costs nothing per frame

        view.RunActionForTest(strength, world, sel);
        var op = Assert.Single(ops);
        Assert.Equal((Fdp.Toolkit.Replication.Edits.EditKind.Revive, dead), (op.Kind, op.Target));
        frame.Step(draw);
        Assert.Equal(FormMark.Pending, view.MarkOf(strength));   // the row waits for the owner's answer
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §3) — the Unit form's <b>Carried by</b> list in a real frame: a man a SOLDIER drags reads <c>["Dragged", "&lt;carrier&gt;"]</c> and <i>Aboard</i> (vehicles) shows nothing for him; a pick of something that is no
    /// soldier is refused with the reason; the 4-argument <c>EmbarkOrders.Embark</c> publishes the command with the carry mode. ⏳ Changing the mode of a man already aboard is not offered: <c>Embarkation.TryEmbark</c> answers
    /// <i>AlreadyAboard</i> without touching the mode (set at boarding only), so a "Carried as" field would need a backend op — recorded, not built. 🔴 Red-proof (compiles): <c>FillAboard</c> not skipping a person carrier ⇒ a second row ⇒ red.</summary>
    [SkippableFact]
    public void U24_S5_CarriedBy_ReadsTheCarrierAndMode_AndAboardLeavesHimAlone()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        var thing = world.CreateEntity();   // not a soldier
        world.AddComponent(thing, new EntityInfo { Name = new FixedString64("Crate") });
        world.AddComponent(thing, new NetworkIdentity(9));
        var soldier = world.CreateEntity();
        world.AddComponent(soldier, new EntityInfo { Name = new FixedString64("Bravo 2") });
        world.AddComponent(soldier, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new NetworkIdentity(7));
        var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
        buf.Passengers[0] = man;
        buf.SetMode(0, Fdp.Toolkit.Behavior.Components.CarryMode.Dragged);
        world.AddComponent(soldier, buf);
        world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = soldier, Seat = 0 });

        HrotForms.EnsureRegistered();
        int list = ListIdx("Carried by");
        Assert.True(list >= 0);
        var view = new FormView { Pick = new OnePick(new Fdp.Toolkit.Replication.EntityRef(9), "form.unit.list" + list) };   // he is told to be carried by a crate
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-carried");
            view.Draw(HrotForms.Unit, world, new[] { man }, editable: true);
            ImGui.End();
        });
        Assert.Equal(new[] { "Dragged", "Bravo 2" }, view.ListRows);   // the Aboard list (vehicles) draws nothing for him
        Assert.Equal("only a soldier carries a man", view.ListProblem(list));
        Assert.Equal("he cannot carry himself", HrotForms.Unit.Lists[list].Add!(world, man, man));
        Assert.Equal("already aboard — put him down first", HrotForms.Unit.Lists[list].Add!(world, man, soldier));

        var other = world.CreateEntity();
        Assert.True(Hrot.Common.Orders.EmbarkOrders.Embark(world, other, soldier, Fdp.Toolkit.Behavior.Components.CarryMode.Dragged));
        world.Bus.SwapBuffers();
        var sent = world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        Assert.Equal(1, sent.Length);
        Assert.Equal(Fdp.Toolkit.Behavior.Components.CarryMode.Dragged, sent[0].Mode);   // the order carries how he rides
        Assert.Equal(other, sent[0].Passenger); Assert.Equal(soldier, sent[0].Vehicle);
    }

    /// <summary>⭐ CE-6667 — boarding a crew-served weapon asks for the GUNNER's seat (else the man sits as loader and cannot operate the sight); a vehicle
    /// still asks for a passenger seat. 🔴 Red-proof: <c>Embark</c> not setting the role ⇒ red.</summary>
    [Fact]
    public void CE6667_BoardingACrewedWeapon_AsksForTheGunnersSeat_AVehicleDoesNot()
    {
        using var world = new EntityRepository();
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(world);
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
        Entity Of(long type) { var e = world.CreateEntity(); world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type }); return e; }
        var man = Of(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
        Assert.True(Hrot.Common.Orders.EmbarkOrders.Embark(world, man, Of(Hrot.Map.Common.TkbEntityTypes.WeaponSystem_LockLauncher)));
        Assert.True(Hrot.Common.Orders.EmbarkOrders.Embark(world, man, Of(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_Observer)));
        world.Bus.SwapBuffers();
        var sent = world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, sent[0].Role);
        Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, sent[1].Role);
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §3) — the Unit form's <b>Carries</b> list in a real frame: a man with a rifle in his hands reads <c>["Hands", "Rifle"]</c>, a stowed one <i>Back</i>; <i>Add…</i> of something that is no weapon is refused with the reason
    /// (the pick on <c>form.unit.list4</c>); a weapon with a free station is sent through the ONE embark (<c>EmbarkEntityCommand</c> on the bus). ⏳ Which station (Hands vs Back) is the owner's first-free choice, not the form's.
    /// 🔴 Red-proof (compiles): <c>FillCarries</c> naming every station <i>Hands</i> ⇒ the stowed rifle reads "Hands" ⇒ red.</summary>
    [SkippableFact]
    public void U24_S5_Carries_ListsTheWeaponsInHisStations_AndAddSendsThroughTheOneEmbark()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        byte carried = (byte)Fdp.Toolkit.Tkb.Domain.MountKinds.Carried;
        Entity Weapon(string name, int net)
        {
            var wpn = world.CreateEntity();
            world.AddComponent(wpn, new EntityInfo { Name = new FixedString64(name) });
            world.AddComponent(wpn, new NetworkIdentity(net));
            world.AddComponent(wpn, new Fdp.Toolkit.Combat.WeaponSystemParams()); world.AddComponent(wpn, new Fdp.Toolkit.Combat.Mountable { MountKinds = carried });
            return wpn;
        }
        var crate = world.CreateEntity();
        world.AddComponent(crate, new EntityInfo { Name = new FixedString64("Crate") });
        world.AddComponent(crate, new NetworkIdentity(9));
        var rifle = Weapon("Rifle", 20); var launcher = Weapon("Launcher", 21);
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new NetworkIdentity(7));
        var stations = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 0b11, StowedMask = 0b10 };   // seat 0 = hands, seat 1 = back
        stations.Seats[0] = new Fdp.Toolkit.Behavior.Components.StationSeat { Accepts = carried };
        stations.Seats[1] = new Fdp.Toolkit.Behavior.Components.StationSeat { Accepts = carried };
        world.AddComponent(man, stations);
        var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
        buf.Passengers[0] = rifle;
        world.AddComponent(man, buf);
        world.AddComponent(rifle, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = man, Seat = 0 });

        HrotForms.EnsureRegistered();
        int list = ListIdx("Carries");
        Assert.True(list >= 0);
        var view = new FormView { Pick = new OnePick(new Fdp.Toolkit.Replication.EntityRef(9), "form.unit.list" + list) };   // he is handed a crate
        using var frame = UiFrameHarness.Begin(700, 420);
        void Draw() => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-carries");
            view.Draw(HrotForms.Unit, world, new[] { man }, editable: true);
            ImGui.End();
        });
        Draw();
        Assert.Equal(new[] { "Hands", "Rifle" }, view.ListRows);
        Assert.Equal("that is not a weapon", view.ListProblem(list));
        ref var b2 = ref world.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man);   // the rifle moves to his back
        b2.Passengers[0] = Entity.Null; b2.Passengers[1] = rifle;
        world.SetComponent(rifle, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = man, Seat = 1 });
        view = new FormView(); Draw();
        Assert.Equal(new[] { "Back", "Rifle" }, view.ListRows);

        Assert.Null(HrotForms.Unit.Lists[list].Add!(world, man, launcher));   // seat 0 (his hands) is free again: the owner puts it there
        world.Bus.SwapBuffers();
        var sent = world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        Assert.Equal(1, sent.Length);
        Assert.Equal(launcher, sent[0].Passenger); Assert.Equal(man, sent[0].Vehicle);

        // ⭐ CE-6673 — Stowed in: the rifle in his back station is asked into his hands (CarryStationSystem applies it). 🔴 Red-proof (compiles): Stow not calling Ask ⇒ the seat stays ⇒ red
        var stow = HrotForms.Unit.Fields.First(f => f.Label == "Stowed in");
        Assert.True(stow.Has!(world, rifle));
        Assert.False(stow.Has!(world, man));
        Assert.Equal(1, (int)stow.ReadNumber!(world, rifle));
        world.RegisterEvent<Fdp.Toolkit.Behavior.RestationEvent>();
        Assert.Null(stow.Apply!(world, rifle, 0, default));
        world.Bus.SwapBuffers();
        new Fdp.Toolkit.Behavior.CarryStationSystem().Execute(world, 0f);
        world.Bus.SwapBuffers();
        Assert.Equal(0, world.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(rifle).Seat);
        Assert.Equal(0, (int)stow.ReadNumber!(world, rifle));
        Assert.Equal("he has no such station", stow.Apply!(world, rifle, 2, default));   // no concealed station on this man
    }

    /// <summary>⭐ U-24 / S6 (DESIGN_Initial_State §4.2) — the Unit form's <b>Character</b> section in a real frame: Skill and Bravery / Obedience / Nerve / Resolve read the EFFECTIVE values; an authored value that differs from the type's
    /// carries the blue reset arrow (<c>FormMark.DiffersFromType</c>, tooltip <i>type 0.5 — reset</i>), one that does not carries none; the reset writes a NEGATIVE value to the attribute (81) through the one <c>Submit</c> seam.
    /// Skill is a SLIDER row (not the tier word — the optional part of the S6 row). 🔴 Red-proof (compiles): <c>FormView.RefreshType</c> never setting <c>Differs</c> ⇒ no mark ⇒ red. Renders: <c>unit-form-s5.png</c>.</summary>
    [SkippableFact]
    public void U24_S6_TheCharacterSection_ReadsTheEffectiveValues_MarksAnAuthoredOverTheType_AndResetWritesNegative()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
        var e = world.CreateEntity();
        world.AddComponent(e, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(e, new Health { Current = 80, Max = 100 });
        world.AddComponent(e, new NetworkIdentity(42));
        world.AddComponent(e, new Fdp.Toolkit.Behavior.Components.CombatProficiency { Authored = 0.8f, TypeDefault = 0.5f, Set = (byte)(Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet | Fdp.Toolkit.Behavior.Components.CombatProficiency.TypeDefaultSet) });
        world.AddComponent(e, new Fdp.Toolkit.Behavior.Components.CombatTemperament { RiskAcceptance = 0.8f, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet, TypeRiskAcceptance = 0.5f, TypeSet = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet });

        HrotForms.EnsureRegistered();
        int Idx(string label) { for (int i = 0; i < HrotForms.Unit.Fields.Count; i++) if (HrotForms.Unit.Fields[i].Label == label) return i; return -1; }
        int skill = Idx("Skill"), bravery = Idx("Bravery"), obedience = Idx("Obedience");
        Assert.True(skill >= 0 && bravery >= 0 && obedience >= 0 && Idx("Nerve") >= 0 && Idx("Resolve") >= 0);
        Assert.Equal("Character", HrotForms.Unit.Fields[skill].Section);

        var sent = new System.Collections.Generic.List<Fdp.Toolkit.Replication.Edits.EditOp>();
        var view = new FormView { Submit = (w, op) => { sent.Add(op); return new Fdp.Toolkit.Replication.Edits.EditTicket(Guid.NewGuid(), Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Direct); } };
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(4, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 360));
            ImGui.Begin("Details##unit-s6");
            view.Draw(HrotForms.Unit, world, new[] { e }, editable: true);
            ImGui.End();
        });
        Assert.Contains("Skill = 0.8", view.Rows); Assert.Contains("Bravery = 0.8", view.Rows);
        Assert.Contains("Obedience = 0.8", view.Rows);   // not authored: the default, no mark
        Assert.Contains("Nerve = 0.5", view.Rows); Assert.Contains("Resolve = 0.5", view.Rows);
        Assert.Equal(FormMark.DiffersFromType, view.MarkOf(skill));
        Assert.Equal(FormMark.DiffersFromType, view.MarkOf(bravery));
        Assert.Equal(FormMark.None, view.MarkOf(obedience));
        Assert.Equal("type 0.5 — reset", view.TypeTipOf(bravery));
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-s5.png"));

        view.CommitForTest(HrotForms.Unit, bravery, world, new[] { e }, HrotForms.Unit.Fields[bravery].ResetValue);   // what a click on the arrow commits
        var op = Assert.Single(sent);
        var change = Assert.Single(op.Changes!);
        Assert.Equal(Fdp.Toolkit.Replication.Patching.AttributeIds.TemperamentRiskAcceptance, change.AttributeId);
        Assert.Equal(-1.0, change.Value.DoubleValue);
        Assert.Null(HrotForms.Unit.Fields[bravery].RangeProblem(0.5));   // a typed value is range-checked; the reset is not a typed value
    }

    /// <summary>⭐ CE-6687 — a freshly placed man (a brain, no temperament or proficiency component yet) already shows the Character rows at their defaults, without a type mark.
    /// 🔴 Red-proof (compiles): <c>HasCharacter</c> asking only for the component ⇒ no rows ⇒ red.</summary>
    [Fact]
    public void CE6687_AManWithNoCharacterComponents_ShowsTheCharacterRowsAtTheirDefaults()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
        var e = world.CreateEntity();
        world.AddComponent(e, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(e, default(Fdp.Toolkit.Behavior.Components.BehaviorState));
        HrotForms.EnsureRegistered();
        foreach (var (label, expected) in new[] { ("Skill", 0.6f), ("Bravery", 0.5f), ("Obedience", 0.8f), ("Nerve", 0.5f), ("Resolve", 0.5f) })
        {
            var f = HrotForms.Unit.Fields.Single(x => x.Label == label);
            Assert.True(f.Has!(world, e), label);
            Assert.Equal(expected, (float)f.ReadNumber!(world, e), 3);
            Assert.Null(f.TypeValue!(world, e));
        }
        world.RemoveComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(e);
        Assert.False(HrotForms.Unit.Fields.Single(x => x.Label == "Nerve").Has!(world, e));   // a thing with no brain has no character
    }

    /// <summary>⭐ U-23 part 5 — the Unit form's <b>Playable</b> toggle is the ONE make-playable op (it replaced the Playable tab where the form is offered):
    /// on adds the component with the unit's side and name, off removes it. 🔴 Red-proof (compiles): the field's <c>Apply</c> removed ⇒ read-only ⇒ nothing written ⇒ red.</summary>
    [Fact]
    public void U23_P5_TheUnitFormsPlayableToggle_AddsAndRemovesTheComponent()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Hrot.Common.Playable>();
        var e = world.CreateEntity();
        world.AddComponent(e, new EntityInfo { Name = new FixedString64("Alpha 1"), ForceId = ForceId.Friend });
        HrotForms.EnsureRegistered();
        int toggle = -1;
        for (int i = 0; i < HrotForms.Unit.Fields.Count; i++) if (HrotForms.Unit.Fields[i].Label == "Playable") toggle = i;
        Assert.True(toggle >= 0);
        Assert.False(HrotForms.Unit.Fields[toggle].ReadOnly);
        var view = new FormView();
        view.CommitForTest(HrotForms.Unit, toggle, world, new[] { e }, 1);
        Assert.True(world.HasComponent<Hrot.Common.Playable>(e));
        Assert.Equal("Alpha 1", world.GetComponentRO<Hrot.Common.Playable>(e).SlotName.ToString());
        view.CommitForTest(HrotForms.Unit, toggle, world, new[] { e }, 0);
        Assert.False(world.HasComponent<Hrot.Common.Playable>(e));
    }

    /// <summary>⭐ CE-4958 (U-7, LC-30) — a rifleman has a passenger buffer too (he carries a wounded comrade) but no seat an author can fill: the form that said
    /// "8 seats free" on him is not offered for a person carrier. 🔴 Red-proof (compiles): drop the <c>!IsPersonCarrier</c> from <c>Offers</c> ⇒ red.</summary>
    [Fact]
    public void CE4958_TheCrewAndCargoForm_IsNotOfferedForAManWhoCarries()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Rifleman") });
        world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
        world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
        var truck = world.CreateEntity();
        world.AddComponent(truck, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());

        HrotForms.EnsureRegistered();
        Assert.False(HrotForms.CrewAndCargo.OffersFor(world, man));
        Assert.True(HrotForms.CrewAndCargo.OffersFor(world, truck));
    }

    /// <summary>⭐ U-23 / D4 — the <b>Crew &amp; cargo</b> form in a real frame: offered for a carrier, not for a man; one row per OCCUPIED seat (role, who), the free
    /// seats as a count; <i>Put aboard…</i> picks through the one pick context and a vehicle picking itself is refused with the reason.
    /// 🔴 Red-proof (compiles): <c>FillSeats</c> skipping the seat-role lookup (always Passenger) ⇒ "Driver" missing ⇒ red.</summary>
    [SkippableFact]
    public void U23_D4_TheCrewAndCargoForm_ListsTheSeats_AndPutAboardPicksThroughTheOnePickContext()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
        var bmp = world.CreateEntity();
        world.AddComponent(bmp, new EntityInfo { Name = new FixedString64("BMP 1") });
        world.AddComponent(bmp, new NetworkIdentity(50));
        var seats = new Fdp.Toolkit.Behavior.Components.CarrierSeats { SeatCount = 4 };
        seats.Roles[0] = Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
        world.AddComponent(bmp, seats);
        var driver = world.CreateEntity();
        world.AddComponent(driver, new EntityInfo { Name = new FixedString64("Alpha 1-1") });
        var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
        buf.Passengers[0] = driver;
        world.AddComponent(bmp, buf);

        HrotForms.EnsureRegistered();
        Assert.True(HrotForms.CrewAndCargo.OffersFor(world, bmp));
        Assert.False(HrotForms.CrewAndCargo.OffersFor(world, driver));

        var pick = new OnePick(new Fdp.Toolkit.Replication.EntityRef(50));   // the person picks the vehicle itself
        var view = new FormView { Pick = pick };
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 300));
            ImGui.Begin("Details##crew-form");
            view.Draw(HrotForms.CrewAndCargo, world, new[] { bmp }, editable: true);
            ImGui.End();
        });
        Assert.Equal(new[] { "Driver", "Alpha 1-1" }, view.ListRows);
        Assert.Equal("a vehicle cannot board itself", view.ListProblem(0));   // the pick came back through the one context and was refused with the reason
        // ⭐ CE-4958 (U-7) — the refusal was said for THAT selection: another vehicle's form does not wear it. 🔴 Red-proof: drop the Array.Clear(_listProblem) in FormView.Draw ⇒ red.
        var other = world.CreateEntity();
        world.AddComponent(other, new EntityInfo { Name = new FixedString64("BMP 2") });
        world.AddComponent(other, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
        frame.StepN(2, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 300));
            ImGui.Begin("Details##crew-form");
            view.Draw(HrotForms.CrewAndCargo, world, new[] { other }, editable: true);
            ImGui.End();
        });
        Assert.Null(view.ListProblem(0));
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "crew-form.png"));
    }

    /// <summary>A pick context that hands back one entity at once (the person picked it).</summary>
    private sealed class OnePick : Fdp.Presentation.Editing.IMapPickContext
    {
        private Fdp.Toolkit.Replication.EntityRef _next;
        private readonly string? _path;
        public OnePick(Fdp.Toolkit.Replication.EntityRef next, string? path = null) { _next = next; _path = path; }
        public bool IsPickPendingFor(string jsonPath) => false;
        public void RequestEntityPick(string jsonPath, string[]? filterPresets) { }
        public void RequestLocationPick(string jsonPath) { }
        public bool TryConsumeEntityPick(string jsonPath, out Fdp.Toolkit.Replication.EntityRef picked) { picked = default; if (_path != null && jsonPath != _path) return false; picked = _next; bool had = !_next.IsNone; _next = default; return had; }
        public bool TryConsumeLocationPick(string jsonPath, out Fdp.Toolkit.Replication.PointLink location) { location = default; return false; }
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §4.2) — the Unit form's <b>Carried as</b> choice: offered only for a man a PERSON carries; picking another way re-issues the ONE embark (<c>EmbarkOrders.Embark</c>, 4-argument) with the new mode — the
    /// command on the bus carries <c>Dragged</c>; a stretcher with nobody at the other end is refused with the reason and sends nothing; naming a second man (the <i>Second man</i> list's add) sends <c>Stretcher</c> + that man.
    /// 🔴 Red-proof (compiles): <c>CarriedAs</c> always sending <c>CarryMode.Carried</c> ⇒ the command says Carried ⇒ red.</summary>
    [Fact]
    public void U24_S5_CarriedAs_ReissuesTheEmbarkWithTheNewMode_AndAStretcherNeedsASecondMan()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        var soldier = world.CreateEntity();
        world.AddComponent(soldier, new EntityInfo { Name = new FixedString64("Bravo 2") });
        world.AddComponent(soldier, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
        var helper = world.CreateEntity();
        world.AddComponent(helper, new EntityInfo { Name = new FixedString64("Bravo 3") });
        world.AddComponent(helper, new Fdp.Toolkit.Behavior.Components.PersonCarrier());
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1") });
        var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
        buf.Passengers[0] = man;
        buf.SetMode(0, Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
        world.AddComponent(soldier, buf);
        world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = soldier, Seat = 0 });

        HrotForms.EnsureRegistered();
        int Idx(string label) { for (int i = 0; i < HrotForms.Unit.Fields.Count; i++) if (HrotForms.Unit.Fields[i].Label == label) return i; return -1; }
        int field = Idx("Carried as");
        Assert.True(field >= 0);
        var f = HrotForms.Unit.Fields[field];
        Assert.True(f.Has!(world, man));
        Assert.False(f.Has!(world, soldier));                       // only a man a person carries
        Assert.Equal(0.0, Num(f, world, man));               // Carried
        Assert.Equal("Dragged", f.Choices![1]);

        var view = new FormView();
        view.CommitForTest(HrotForms.Unit, field, world, new[] { man }, 1);   // Dragged
        world.Bus.SwapBuffers();
        var sent = world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        Assert.Equal(1, sent.Length);
        Assert.Equal(Fdp.Toolkit.Behavior.Components.CarryMode.Dragged, sent[0].Mode);
        Assert.Equal(man, sent[0].Passenger); Assert.Equal(soldier, sent[0].Vehicle);

        view.CommitForTest(HrotForms.Unit, field, world, new[] { man }, 2);   // Stretcher with nobody at the other end
        Assert.Equal(FormMark.Refused, view.MarkOf(field));
        world.Bus.SwapBuffers();
        Assert.Equal(0, world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>().Length);

        int second = -1;
        for (int i = 0; i < HrotForms.Unit.Lists.Count; i++) if (HrotForms.Unit.Lists[i].Label == "Second man") second = i;
        Assert.True(second >= 0);
        world.Bus.SwapBuffers();
        var fit = HrotForms.Unit.Lists[second].Add!(world, man, helper);   // a fit second man beside the carrier
        world.Bus.SwapBuffers();
        var sent2 = world.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        if (fit == null)
        {
            Assert.Equal(1, sent2.Length);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher, sent2[0].Mode);
            Assert.Equal(helper, sent2[0].Assistant);
        }
        else Assert.Equal("he cannot hold the other end (he must be fit, and not busy)", fit);   // no position/health in this bare world: the engine's fitness rule decides — the refusal is the reason, nothing sent
        Assert.Equal("only a soldier holds the other end", HrotForms.Unit.Lists[second].Add!(world, man, world.CreateEntity()));
    }

    /// <summary>⭐ U-24 / S5 (DESIGN_Initial_State §4.2) — the Unit form's <b>Damage</b> expert rows: one number row per PART of his body (a person's ten; the label is the part's name, the row key <i>Damage N</i>), reading <c>PartDamage.Levels[part]</c>
    /// (0 when none yet — the owner adds the component on the first write), and a commit writes attribute 85 with the PART ID as the sub-index (<c>FormField.SubIndex</c> → <c>SubIndex1</c>). A person has no Mobility zone: no <i>Mobility kill</i> row.
    /// 🔴 Red-proof (compiles): <c>FormField.ChangeFor</c> not copying <c>SubIndex</c> ⇒ every part writes sub-index 0 ⇒ red.</summary>
    [Fact]
    public void U24_S5_Damage_RowsReadThePartLevels_AndACommitWritesAttribute85WithThePartAsSubIndex()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>();
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new Health { Current = 80, Max = 100 });
        HrotForms.EnsureRegistered();

        int torso = FieldIdx("Damage 4");
        Assert.True(torso >= 0);
        var f = HrotForms.Unit.Fields[torso];
        Assert.True(f.Expert);
        Assert.Equal("Torso", f.LabelFor!(world, man));
        Assert.Equal("Head", HrotForms.Unit.Fields[FieldIdx("Damage 5")].LabelFor!(world, man));
        Assert.True(f.Has!(world, man));                              // a unit that can be damaged shows the rows before the first wound
        Assert.False(HrotForms.Unit.Fields[FieldIdx("Damage 10")].Has!(world, man));   // a person has ten parts
        Assert.Equal(0.0, Num(f, world, man));
        Assert.False(HrotForms.Unit.Fields[FieldIdx("Mobility kill")].Has!(world, man));   // no Mobility zone on a person

        var pd = new Fdp.Toolkit.Physics.BodyParts.PartDamage { Plan = Fdp.Toolkit.Physics.BodyParts.BodyPlan.Person };
        pd.Set(4, 90); pd.Set(5, 200);
        world.AddComponent(man, pd);
        Assert.Equal(90.0, Num(f, world, man));
        Assert.Equal(200.0, Num(HrotForms.Unit.Fields[FieldIdx("Damage 5")], world, man));

        var sent = new System.Collections.Generic.List<Fdp.Toolkit.Replication.Edits.EditOp>();
        var view = new FormView { Submit = (w, op) => { sent.Add(op); return new Fdp.Toolkit.Replication.Edits.EditTicket(Guid.NewGuid(), Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Direct); } };
        view.CommitForTest(HrotForms.Unit, torso, world, new[] { man }, 120);
        var op = Assert.Single(sent);
        var change = Assert.Single(op.Changes!);
        Assert.Equal(Fdp.Toolkit.Replication.Patching.AttributeIds.DamagePart, change.AttributeId);
        Assert.Equal((short)4, change.SubIndex1);                     // the part id
        Assert.Equal(120.0, change.Value.DoubleValue);
        Assert.Equal(0.0, HrotForms.Unit.Fields[torso].Min); Assert.Equal(255.0, HrotForms.Unit.Fields[torso].Max);
    }

    /// <summary>⭐ U-24 / S5 — the mobility kill is a TOGGLE on attribute 86 written as the Int32 1 / 0 the handler reads; offered only on a body with a Mobility zone (a vehicle). 🔴 Red-proof (compiles): <c>ChangeFor</c> writing a Bool for an Int32 switch ⇒ red.</summary>
    [Fact]
    public void U24_S5_MobilityKill_IsAToggleWrittenAsOneOrZero()
    {
        var f = HrotForms.Unit.Fields[FieldIdx("Mobility kill")];
        Assert.Equal(FieldKind.Toggle, f.Kind);
        var on = f.ChangeFor(1, null)!.Value;
        Assert.Equal(Fdp.Toolkit.Replication.Patching.AttributeValueKind.CsInt32, on.Value.Kind);
        Assert.Equal(1, on.Value.IntValue);
        var off = f.ChangeFor(0, null)!.Value;
        Assert.Equal(Fdp.Toolkit.Replication.Patching.AttributeIds.DamageMobilityKill, off.AttributeId);
        Assert.Equal(0, off.Value.IntValue);
    }

    /// <summary>⭐ U-24 / S5 (details-forms-visual.svg, DESIGN_Details_Forms §4.0a) — the combined rows are ONE row each, MEASURED: <i>Weapon</i> [Aimed ▾] <i>at</i> [pick] and <i>Playable</i> ☑ <i>slot</i> [..] — the second control shares the first's
    /// Y, sits to its right, and both start on the form's one control column; the generic <c>FormField.Inline</c> does it (the view knows no label). An inline field whose predecessor is not drawn falls back to its own row.
    /// 🔴 Red-proof (compiles): <c>IsInlineChild</c> returning false ⇒ the aim and the slot get rows of their own (different Y) ⇒ red.</summary>
    [SkippableFact]
    public void U24_S5_TheCombinedRows_ShareOneLine_Measured()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>(); world.RegisterComponent<Hrot.Common.Playable>();
        var enemy = world.CreateEntity();
        world.AddComponent(enemy, new EntityInfo { Name = new FixedString64("Enemy 1") });
        world.AddComponent(enemy, new NetworkIdentity(9));
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1"), ForceId = ForceId.Friend });
        world.AddComponent(man, new NetworkIdentity(7));
        world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Target = enemy });
        world.AddComponent(man, new Hrot.Common.Playable { SlotName = new FixedString32("Alpha lead") });
        HrotForms.EnsureRegistered();
        var view = new FormView { CaptureLayout = true, ExpertOpen = true, Pick = new OnePick(default) };
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(4, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(560, 380));
            ImGui.Begin("Details##unit-inline");
            view.Draw(HrotForms.Unit, world, new[] { man }, editable: true);
            ImGui.End();
        });
        (System.Numerics.Vector2 Min, System.Numerics.Vector2 Max) R(string label) { foreach (var r in view.ItemRects) if (r.Field == FieldIdx(label)) return (r.Min, r.Max); throw new Xunit.Sdk.XunitException("not drawn: " + label); }
        var weapon = R("Weapon"); var aimed = R("Aimed at");
        Assert.Equal(weapon.Min.Y, aimed.Min.Y, 1);                  // ONE line
        Assert.True(aimed.Min.X > weapon.Max.X);                     // after the posture, past the "at" caption
        var playable = R("Playable"); var slot = R("Slot");
        Assert.Equal(playable.Min.Y, slot.Min.Y, 1);
        Assert.True(slot.Min.X > playable.Max.X);
        var inHand = R("In hand");
        Assert.True(inHand.Min.Y > weapon.Min.Y);                    // the next field is on the next row
        Assert.Equal(weapon.Min.X, inHand.Min.X, 1);                 // both rows start on the form's one control column
        Assert.Contains("Slot = Alpha lead", view.Rows);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-inline.png"));
    }

    /// <summary>⭐ CE-4346 — the ONE Scenario tab on a real frame: the form in its sections (Scenario time · Terrain · Global weather) and, under the weather rows, the
    /// wind levels and cloud layers each in its own table (one row per level / layer, the World Environment's lists). Renders <c>ce4346-scenario-tab.png</c> under
    /// <c>HROT_RAIL_SHOTS</c> (default the temp folder's <c>hrot-frames</c>). 🔴 Mutation: the Scenario form's <c>After</c> dropped ⇒ no layer rows ⇒ red.</summary>
    [SkippableFact]
    public unsafe void CE4346_TheScenarioTab_DrawsItsSections_AndTheWeatherLayers()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        var env = world.CreateEntity();
        world.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = new DateTime(2026, 6, 1, 6, 0, 0, DateTimeKind.Utc).Ticks, DisplayUtcOffsetMinutes = 120 });
        var wx = new Fdp.Toolkit.Weather.WeatherConditions { GroundTemperatureC = 21, VisibilityM = 8000, SeaLevelPressureHpa = 1013 };
        wx.AddWind(10f, 270f, 4f, 7f); wx.AddWind(1500f, 290f, 12f, 0f);
        wx.AddCloud(1500f, 600f, 4, Fdp.Toolkit.Weather.CloudKind.Cumulus);
        world.AddComponent(env, wx);
        HrotForms.EnsureRegistered();
        Assert.Equal(env, HrotForms.Scenario.WorldTarget!(world));
        var view = new FormView();
        using var frame = UiFrameHarness.Begin(640, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        frame.StepN(4, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(600, 600));
            ImGui.Begin("Details##scenario-tab");
            view.Draw(HrotForms.Scenario, world, new[] { env }, editable: true);
            ImGui.End();
        });
        Assert.Equal(2, Hrot.UI.Common.Weather.WeatherLayersEditor.DrawnWindRows);
        Assert.Equal(1, Hrot.UI.Common.Weather.WeatherLayersEditor.DrawnCloudRows);
        Assert.Equal(new[] { "Scenario time", "Terrain", "Drones", "Gameplay", "Traffic", "Traffic", "Global weather", "Sea" }, HrotForms.Scenario.Fields.Where(f => f.Section != null).Select(f => f.Section!).ToArray());   // ⭐ CE-18040 — Traffic: the tick, or the line saying why there is none; never both
        var dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-frames");
        System.IO.Directory.CreateDirectory(dir);
        frame.Screenshot(System.IO.Path.Combine(dir, "ce4346-scenario-tab.png"));
    }

    /// <summary>
    /// ⭐ CE-18107 (mockup <c>designs/weather/weather-preset-and-sea.svg</c>, R-4138) — the Scenario form on a terrain WITH water: the <b>Preset</b> combo is the first row of <i>Global weather</i> (it reads the
    /// matching preset), the <b>Sea</b> section's three rows follow the weather rows, every control starts at one x and the rows keep one pitch; on a landlocked terrain no sea row is drawn.
    /// 🔴 Red-proof (compiles): the sea rows' <c>Has</c> answering true ⇒ the landlocked frame draws them ⇒ red. Renders: <c>ce18107-weather-preset-sea.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE18107_ThePresetAndTheSea_AreDrawnAsTheMockup()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        HrotForms.EnsureRegistered();
        var withWater = WorldWithWeather(water: true, out var env);
        var view = new FormView { CaptureLayout = true };
        using var frame = UiFrameHarness.Begin();
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Draw(EntityRepository w, Entity e, FormView v) => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(600, 760));
            ImGui.Begin("Details##preset-sea");
            v.Draw(HrotForms.Scenario, w, new[] { e }, editable: true);
            ImGui.End();
        });
        Draw(withWater, env, view);
        int At(string label) { for (int i = 0; i < HrotForms.Scenario.Fields.Count; i++) if (HrotForms.Scenario.Fields[i].Label == label) return i; return -1; }
        (System.Numerics.Vector2 Min, System.Numerics.Vector2 Max) Rect(string label) { var r = view.ItemRects.First(x => x.Field == At(label)); return (r.Min, r.Max); }
        Assert.Contains("Preset = Fresh breeze", view.Rows);
        Assert.Contains("Wave height = 1.25", view.Rows.Select(r => r.Replace(" m", "")));
        var labels = new[] { "Preset", "Temperature", "Pressure", "Edge fade", "Wave height", "Wave period", "Waves from" };
        float x = Rect("Preset").Min.X;
        foreach (var l in labels) Assert.Equal(x, Rect(l).Min.X);
        float pitch = Rect("Pressure").Min.Y - Rect("Temperature").Min.Y;
        Assert.Equal(pitch, Rect("Temperature").Min.Y - Rect("Preset").Min.Y, 0.5f);   // the preset is the row above Temperature
        Assert.Equal(pitch, Rect("Wave period").Min.Y - Rect("Wave height").Min.Y, 0.5f);
        Assert.Equal(pitch, Rect("Waves from").Min.Y - Rect("Wave period").Min.Y, 0.5f);
        Assert.True(Rect("Wave height").Min.Y > Rect("Edge fade").Max.Y + pitch * 0.5f, "the Sea heading separates it from the weather rows");
        Assert.Equal(1, Hrot.UI.Common.Weather.WeatherLayersEditor.DrawnWindRows - 1);   // context: the preset's two wind levels are drawn, unchanged
        var dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-frames");
        System.IO.Directory.CreateDirectory(dir);
        frame.Screenshot(System.IO.Path.Combine(dir, "ce18107-weather-preset-sea.png"));

        var dry = WorldWithWeather(water: false, out var dryEnv);
        var dryView = new FormView { CaptureLayout = true };
        Draw(dry, dryEnv, dryView);
        Assert.DoesNotContain(dryView.Rows, r => r.StartsWith("Wave", StringComparison.Ordinal));
        Assert.Contains(dryView.Rows, r => r.StartsWith("Preset", StringComparison.Ordinal));
        withWater.Dispose(); dry.Dispose();
    }

    private static EntityRepository WorldWithWeather(bool water, out Entity env)
    {
        var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        env = world.CreateEntity();
        world.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = new DateTime(2026, 6, 1, 6, 0, 0, DateTimeKind.Utc).Ticks, DisplayUtcOffsetMinutes = 120 });
        world.AddComponent(env, Hrot.UI.Common.Weather.WeatherPresets.Build(Hrot.UI.Common.Weather.WeatherPresets.All[2]));   // Fresh breeze, the mockup's
        var lake = """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,40],[-40,40],[-40,-40]]]}}""";
        world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
            "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-60,-60,60,60],\"groundZ\":0},\"features\":[" + (water ? lake : "") + "]}", "preset-sea"));
        return world;
    }

    /// <summary>⭐ U-23 / D5 — the <b>Scenario</b> form is the WORLD form: its target is the World Environment (the clock + the global weather); the start reads as a
    /// date, the global weather through the SAME rows as a region's. 🔴 Red-proof (compiles): <c>WorldTarget</c> returning <c>Entity.Null</c> ⇒ red.</summary>
    [Fact]
    public void U23_TheScenarioForm_TargetsTheWorldEnvironment()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        var env = world.CreateEntity();
        world.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = new DateTime(2026, 6, 1, 6, 0, 0, DateTimeKind.Utc).Ticks, DisplayUtcOffsetMinutes = 120 });
        world.AddComponent(env, new Fdp.Toolkit.Weather.WeatherConditions { GroundTemperatureC = 21, VisibilityM = 8000 });
        HrotForms.EnsureRegistered();
        Assert.Equal(env, HrotForms.Scenario.WorldTarget!(world));
        var f = HrotForms.Scenario.Fields;
        Assert.Equal("2026-06-01 06:00 UTC", f[0].ReadText!(world, env).ToString());
        Assert.Equal(120.0, Num(f[1], world, env));
        Assert.Contains(f, x => x.Label == "Temperature" && Num(x, world, env) == 21);
        Assert.Contains(HrotForms.Weather.Fields, x => x.Label == "Temperature");   // the ONE weather row set, on both forms (CE-6602: the region's Weather tab)
    }

    /// <summary>⭐ New scenario N4 (docs/UX/DESIGN_New_Scenario_And_Recipe.md §4, R-4124) — the Scenario form shows the terrain READ-ONLY: the name the scenario
    /// resolved by (<c>TerrainDefinition.ResolvedName</c>), no attribute to write; absent when no terrain is loaded. 🔴 Red-proof (compiles): <c>TerrainNameOf</c>
    /// reading the asset's own <c>Name</c> first ⇒ "asset-self-name" ⇒ red.</summary>
    [Fact]
    public void N4_TheScenarioForm_ShowsTheTerrain_ReadOnly()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>(); world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        var env = world.CreateEntity();
        world.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = 1 });
        HrotForms.EnsureRegistered();
        var row = Assert.Single(HrotForms.Scenario.Fields, x => x.Label == "Terrain");
        Assert.Null(row.Attribute);                                  // read-only: nothing to write
        Assert.False(row.Has!(world, env));                          // no terrain loaded: no row

        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainDefinition>();
        world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { Name = "asset-self-name", ResolvedName = "highway-rest" });
        Assert.True(row.Has!(world, env));
        Assert.Equal("highway-rest", row.ReadText!(world, env).ToString());
    }

    /// <summary>⭐ L-13 / CE-4313 (LC-5) — the Unit form's <b>Commander</b> row: his commander's name, <i>no commander</i> when none; <i>Commander…</i> takes
    /// only a unit that commands (a <c>UnitRoster</c>, the ORBAT's drop rule) and never himself. 🔴 Red-proof (compiles): <c>AssignCommander</c> skipping the
    /// roster test ⇒ the "a man is not a commander" row ⇒ red.</summary>
    [Fact]
    public void L13_TheCommanderRow_ShowsHisCommander_AndTakesOnlyAUnitThatCommands()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        var platoon = world.CreateEntity();
        world.AddComponent(platoon, new EntityInfo { Name = new FixedString64("1st Platoon") });
        world.AddComponent(platoon, new Fdp.Core.CommandHierarchy.UnitRoster());
        var man = world.CreateEntity();
        world.AddComponent(man, new EntityInfo { Name = new FixedString64("Alpha 1-1") });
        var other = world.CreateEntity();
        world.AddComponent(other, new EntityInfo { Name = new FixedString64("Bravo 2") });

        HrotForms.EnsureRegistered();
        int list = ListIdx("Commander");
        Assert.True(list >= 0);
        var decl = HrotForms.Unit.Lists[list];
        var rows = new System.Collections.Generic.List<FormListItem>();
        decl.Fill(world, man, rows);
        Assert.Empty(rows);
        Assert.Equal("no commander", decl.Footer!(world, man));

        world.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = platoon });
        decl.Fill(world, man, rows);
        Assert.Equal(("Commander", "1st Platoon"), (Assert.Single(rows).Role, rows[0].Who.ToString()));
        Assert.Null(decl.Footer!(world, man));

        Assert.Equal("he cannot command himself", decl.Add!(world, man, man));
        Assert.Equal("only a unit commands (a platoon, a squad, an HQ)", decl.Add!(world, man, other));   // a man is not a commander
    }

    /// <summary>⭐ CE-4950 (LC-22) — an EMPTY squad takes its FIRST man. The squad is placed the production way (the Add Entity path injects the TKB composite translator: it stamps
    /// <c>UnitEntity</c> and gives NO <c>UnitRoster</c>), then <i>Commander…</i> must accept it — the roster is made by the assignment itself. A rifleman (no UnitEntity) is still refused.
    /// 🔴 Red-proof (compiles): <c>UnitFacts.TakesMembers</c> testing the roster only ⇒ "only a unit commands" ⇒ red.</summary>
    [Fact]
    public void CE4950_AnEmptySquadPlacedFromAddEntity_TakesItsFirstMan_ByTheCommanderRow()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, out var squadTemplate));
        Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, out var manTemplate));
        var squad = world.CreateEntity();
        world.AddComponent(squad, new EntityInfo { Name = new FixedString64("Alpha squad") });
        new Hrot.Map.Definitions.Tkb.CompositeUnitTkbTranslator().Inject(world, squad, squadTemplate!);   // what placing it does: UnitEntity, no roster
        var rifleman = world.CreateEntity();
        world.AddComponent(rifleman, new EntityInfo { Name = new FixedString64("Rifleman 1") });
        new Hrot.Map.Definitions.Tkb.CompositeUnitTkbTranslator().Inject(world, rifleman, manTemplate!);
        Assert.False(world.HasComponent<Fdp.Core.CommandHierarchy.UnitRoster>(squad));            // the measured shape of LC-22
        Assert.True(world.HasComponent<Fdp.Core.CommandHierarchy.UnitEntity>(squad));

        HrotForms.EnsureRegistered();
        Assert.True(UnitFacts.TakesMembers(world, squad));
        Assert.False(UnitFacts.TakesMembers(world, rifleman));
        var decl = HrotForms.Unit.Lists[ListIdx("Commander")];
        Assert.Null(decl.Add!(world, rifleman, squad));   // accepted: the first man of an empty squad
        Assert.Equal("only a unit commands (a platoon, a squad, an HQ)", decl.Add!(world, squad, rifleman));
    }

    /// <summary>
    /// ⭐⭐ CE-4964 (V-3, LC-37) — a man is never put under a unit of ANOTHER side, and BOTH surfaces say it with the one rule's words: the Unit form's <i>Commander…</i> row and the ORBAT's drop
    /// (<c>CommandHierarchyAdapter.ReparentRefusal</c>, which the form asks) — <i>"Rifleman 2 is Hostile — Infantry Squad 2 is Friendly"</i>. Same side and a Neutral still go through.
    /// 🔴 Red-proof (compiles): <c>ReparentRefusal</c> without the <c>SideRefusal</c> line ⇒ both asserts get null / the add succeeds ⇒ red.
    /// </summary>
    [Fact]
    public void CE4964_AManIsNeverPutUnderAUnitOfAnotherSide_TheFormAndTheOrbatDropSayTheSame()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        Entity Make(string name, Fdp.Core.ForceId side, bool unit)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
            if (unit) world.AddComponent(e, new Fdp.Core.CommandHierarchy.UnitEntity());
            return e;
        }
        var squad = Make("Infantry Squad 2", Fdp.Core.ForceId.Friend, unit: true);
        var enemy = Make("Rifleman 2", Fdp.Core.ForceId.Hostile, unit: false);
        var own = Make("Rifleman 1", Fdp.Core.ForceId.Friend, unit: false);
        var civilian = Make("Civilian", Fdp.Core.ForceId.Neutral, unit: false);

        HrotForms.EnsureRegistered();
        var decl = HrotForms.Unit.Lists[ListIdx("Commander")];
        const string Words = "Rifleman 2 is Hostile — Infantry Squad 2 is Friendly";
        Assert.Equal(Words, decl.Add!(world, enemy, squad));                                                                              // the form's Commander…
        Assert.Equal(Words, ((Fdp.Toolkit.Vis2D.Abstractions.IHierarchyAdapter)new Hrot.UI.Common.Adapters.CommandHierarchyAdapter()).ReparentRefusal(world, enemy, squad));   // the ORBAT's drop
        Assert.Null(decl.Add!(world, own, squad));                                                                                         // same side
        Assert.Null(decl.Add!(world, civilian, squad));                                                                                    // a Neutral mixes
    }

    /// <summary>
    /// ⭐ CE-8615 (DESIGN_Stochastic_Unit_UI UI-9, mockup ⑤'s Details rows) — while an aggregate unit SPLITS, its Unit tab shows the change: stochastic → physical
    /// (the instructor's pin), the stage strip with Planning and Materialising done (blue) and Handover not, and the men created so far; settled, nothing.
    /// 🔴 Red-proof (compiles): <c>MenCreated</c> counting every child (not this unit's) ⇒ 4 ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE8615_ASplittingUnitsUnitTab_ShowsTheStagesAndTheMenCreated()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitSlotTable>(); world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateChild>();
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0 });
        var unit = world.CreateEntity();
        world.AddComponent(unit, new EntityInfo { Name = new FixedString64("2 Plt"), ForceId = ForceId.Friend });
        world.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitEntity()); world.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitRoster());
        world.AddComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit
        {
            Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1, Splitting = Fdp.Toolkit.Aggregate.SplitStage.Materialising,
            Pin = Fdp.Toolkit.Aggregate.ResolutionPin.PinPhysical, SplittingSince = new SimInstant(96.0),
        });
        var t = new Fdp.Toolkit.Aggregate.UnitSlotTable { Count = 5 };
        for (int i = 0; i < 5; i++) t.Slots[i] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.Rifleman, Health = (Half)Fdp.Toolkit.Aggregate.UnitSplits.SlotFullHealth };
        world.AddComponent(unit, t);
        for (int i = 0; i < 3; i++) { var c = world.CreateEntity(); world.AddComponent(c, new Fdp.Toolkit.Aggregate.AggregateChild { Unit = unit, Slot = (byte)(i + 1), Held = (byte)(i < 2 ? 1 : 0) }); }
        var stranger = world.CreateEntity(); world.AddComponent(stranger, new Fdp.Toolkit.Aggregate.AggregateChild { Unit = stranger, Slot = 1, Held = 1 });   // another unit's child
        Assert.Equal(3, SplitProgress.MenCreated(world, unit));
        Assert.Equal(Fdp.Toolkit.Aggregate.AggregateResolution.Physical, SplitProgress.TargetOf(world.GetComponentRO<Fdp.Toolkit.Aggregate.AggregateUnit>(unit)));

        HrotForms.EnsureRegistered();
        var view = new FormDetailsView(HrotForms.Unit, () => world);
        using var frame = UiFrameHarness.Begin(700, 520);
        void Draw() => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(600, 480));
            ImGui.Begin("Details##split");
            view.View.Draw(HrotForms.Unit, world, new[] { unit }, editable: false);
            ImGui.End();
        });
        int Blue()
        {
            var shot = Raylib_cs.Raylib.LoadImageFromScreen();
            try
            {
                var b = NodeEditor.Core.Widgets.IconPalette.Blue; int n = 0;
                for (int y = 0; y < shot.Height; y++)
                    for (int x = 0; x < shot.Width; x++)
                    {
                        var c = Raylib_cs.Raylib.GetImageColor(shot, x, y);
                        if (Math.Abs(c.R - b.X * 255f) < 25 && Math.Abs(c.G - b.Y * 255f) < 25 && Math.Abs(c.B - b.Z * 255f) < 25) n++;
                    }
                return n;
            }
            finally { Raylib_cs.Raylib.UnloadImage(shot); }
        }
        view.View.CaptureLayout = true;
        Draw();
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-split.png"));
        var rows = view.View.Rows.ToList();
        Assert.Contains("Changing = Stochastic  \uf061  Physical  ·  pinned by the instructor", rows);
        Assert.Contains("Stage = Materialising  (2 of 3)", rows);
        Assert.Contains("Progress = 3 of 5 men created  ·  deadline 6 s", rows);
        int splitting = Blue();
        world.SetComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1 });
        Draw();
        int settled = Blue();
        Assert.True(splitting - settled > 1500, $"the Stage gauge two thirds blue while splitting ({splitting} blue px, settled {settled})");
    }

    /// <summary>
    /// ⭐ CE-8614 (DESIGN_Stochastic_Unit_UI UI-1, mockup ①; the attribute rows are agg-backend's CE-8015) — a unit carrying AggregateUnit gets the RESOLUTION
    /// section on its Unit tab, between Identity and State: the resolution as three glyph toggles (the dice violet when stochastic) + the word, the echelon
    /// (read-only), the formation, frontage × depth and heading (read-only), the prepared level; a toggle click writes the AUTHORED resolution through the
    /// one attribute path. A unit without AggregateUnit has no such rows. 🔴 Red-proof (compiles): <c>IsAggregate</c> answering false ⇒ no Resolution rows ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE8614_AnAggregateUnitsUnitTab_HasTheResolutionSection()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>();
        var unit = world.CreateEntity();
        world.AddComponent(unit, new EntityInfo { Name = new FixedString64("2 Plt"), ForceId = ForceId.Friend });
        world.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitEntity()); world.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitRoster());
        world.AddComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit
        {
            Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1, Formation = Fdp.Toolkit.Aggregate.UnitFormation.Line,
            Width = 200f, Depth = 80f, Heading = new Bearing(45f), Prepared = Fdp.Toolkit.Aggregate.PreparedLevel.Hasty,
        });
        HrotForms.EnsureRegistered();
        var view = new FormDetailsView(HrotForms.Unit, () => world);
        using var frame = UiFrameHarness.Begin(700, 420);
        view.View.CaptureLayout = true;
        frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(560, 380));
            ImGui.Begin("Details##resolution");
            view.View.Draw(HrotForms.Unit, world, new[] { unit }, editable: true);
            ImGui.End();
        });
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-resolution.png"));
        var rows = view.View.Rows.ToList();
        foreach (var want in new[] { "Resolution = Stochastic", "Echelon = Platoon", "Formation = Line", "Prepared = Hasty" })
            Assert.Contains(want, rows);
        // ⭐ CE-8022 ① — frontage / depth / heading are NUMBER rows now (editable through the attribute path); ⛔ R-8008 — no Fusion anywhere in the form
        Assert.Contains(rows, r => r.StartsWith("Frontage = 200", StringComparison.Ordinal));
        Assert.Contains(rows, r => r.StartsWith("Depth = 80", StringComparison.Ordinal));
        Assert.Contains(rows, r => r.StartsWith("Heading = 45", StringComparison.Ordinal));
        Assert.DoesNotContain(rows, r => r.Contains("usion", StringComparison.OrdinalIgnoreCase));
        int res = rows.FindIndex(r => r.StartsWith("Resolution", StringComparison.Ordinal)), strength = rows.FindIndex(r => r.StartsWith("Strength", StringComparison.Ordinal));
        Assert.True(strength < 0 || res < strength, "the Resolution section comes before State");
        var shot = Raylib_cs.Raylib.LoadImageFromScreen();
        try
        {
            var violet = NodeEditor.Core.Widgets.IconPalette.Violet;
            int n = 0;
            for (int y = 0; y < shot.Height; y++)
                for (int x = 0; x < shot.Width; x++)
                {
                    var c = Raylib_cs.Raylib.GetImageColor(shot, x, y);
                    if (Math.Abs(c.R - violet.X * 255f) < 30 && Math.Abs(c.G - violet.Y * 255f) < 30 && Math.Abs(c.B - violet.Z * 255f) < 30) n++;
                }
            Assert.True(n > 15, $"the stochastic toggle's dice is drawn in violet ({n} px)");
        }
        finally { Raylib_cs.Raylib.UnloadImage(shot); }

        var other = world.CreateEntity();
        world.AddComponent(other, new EntityInfo { Name = new FixedString64("1 Sqn"), ForceId = ForceId.Friend });
        world.AddComponent(other, new Fdp.Core.CommandHierarchy.UnitEntity()); world.AddComponent(other, new Fdp.Core.CommandHierarchy.UnitRoster());
        Assert.False(UnitFacts.IsAggregate(world, other));   // no AggregateUnit: no Resolution rows
    }

    /// <summary>
    /// ⭐ CE-8612 (DESIGN_Stochastic_Unit_UI UI-7, mockup ②) — a STOCHASTIC unit gets the SLOTS tab (a physical one does not): the suppressed share, the morale
    /// (the standing men, "1 slot broken") and the prepared level as gauges, then one table row per slot with its health / ammo / stress bars and its flag —
    /// measured in a real frame: the leader's full health bar is green, the down man's row carries the red skull flag. 🔴 Red-proof (compiles): <c>FlagOf</c>
    /// never answering Down ⇒ no red flag in the down row ⇒ red. Render: <c>slots-tab.png</c> under <c>HROT_RAIL_SHOTS</c>.
    /// </summary>
    [SkippableFact]
    public void CE8612_AStochasticUnit_HasTheSlotsTab_GaugesThenOneRowPerSlot()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>(); world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitSlotTable>(); world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitHoldings>();
        var unit = world.CreateEntity();
        world.AddComponent(unit, new EntityInfo { Name = new FixedString64("2 Plt"), ForceId = ForceId.Friend });
        world.AddComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1, SuppressedShare = 0.35f, Prepared = Fdp.Toolkit.Aggregate.PreparedLevel.Hasty });
        var t = new Fdp.Toolkit.Aggregate.UnitSlotTable { Count = 5 };
        float full = Fdp.Toolkit.Aggregate.UnitSplits.SlotFullHealth, brk = Fdp.Toolkit.Aggregate.StochasticCombat.BreakLevel;
        t.Slots[0] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.Leader, Health = (Half)full, Stress = (Half)0f, Ammo = 100 };
        t.Slots[1] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.MachineGunner, Health = (Half)(full * 0.8f), Stress = (Half)(brk * 0.6f), Ammo = 100 };
        t.Slots[2] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.AntiTank, Health = (Half)full, Stress = (Half)0f, Ammo = 3 };
        t.Slots[3] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.Rifleman, Health = (Half)0f, Stress = (Half)0f, Ammo = 0 };
        t.Slots[4] = new() { Role = Fdp.Toolkit.Aggregate.SlotRole.Rifleman, Health = (Half)(full * 0.4f), Stress = (Half)(brk * 1.2f), Ammo = 50 };
        world.AddComponent(unit, t);
        HrotForms.EnsureRegistered();
        Assert.True(SlotsForm.Decl.OffersFor(world, unit));
        Assert.Equal("35 % of the men under fire", SlotsForm.SuppressedGauge(world, unit).Text.ToString());
        Assert.Equal("1 slot broken", SlotsForm.MoraleGauge(world, unit).Text.ToString());
        Assert.Equal("Hasty", SlotsForm.PreparedGauge(world, unit).Text.ToString());
        Assert.Equal(new[] { SlotsForm.SlotFlag.None, SlotsForm.SlotFlag.Suppressed, SlotsForm.SlotFlag.None, SlotsForm.SlotFlag.Down, SlotsForm.SlotFlag.Broken },
            Enumerable.Range(0, 5).Select(i => SlotsForm.FlagOf(world.GetComponentRO<Fdp.Toolkit.Aggregate.UnitSlotTable>(unit), i)).ToArray());

        var view = new FormDetailsView(SlotsForm.Decl, () => world);
        using var frame = UiFrameHarness.Begin(700, 420);
        frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(640, 360));
            ImGui.Begin("Details##slots");
            view.View.Draw(SlotsForm.Decl, world, new[] { unit }, editable: false);
            ImGui.End();
        });
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "slots-tab.png"));
        var shot = Raylib_cs.Raylib.LoadImageFromScreen();
        try
        {
            int red = 0, green = 0;
            for (int y = 0; y < shot.Height; y++)
                for (int x = 0; x < shot.Width; x++)
                {
                    var c = Raylib_cs.Raylib.GetImageColor(shot, x, y);
                    if (Math.Abs(c.R - 230) < 30 && Math.Abs(c.G - 85) < 30 && Math.Abs(c.B - 85) < 30) red++;
                    if (Math.Abs(c.R - 91) < 30 && Math.Abs(c.G - 208) < 30 && Math.Abs(c.B - 106) < 30) green++;
                }
            Assert.True(green > 300, $"the full-health bars are green ({green} px)");
            Assert.True(red > 40, $"the down and broken rows carry their red flags ({red} px)");
        }
        finally { Raylib_cs.Raylib.UnloadImage(shot); }

        world.SetComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Physical, Echelon = 1 });
        Assert.False(SlotsForm.Decl.OffersFor(world, unit));   // a physical unit: no Slots tab
    }

    /// <summary>
    /// ⭐ CE-8601 (exp/agg-ui, docs/designs/aggregate-units/DESIGN_Stochastic_Unit_UI.md §4 UI-3) — a UNIT's Unit tab shows its STRENGTH in men and its AMMUNITION,
    /// read through the SITREP's own seams (UnitStrength, the staff's RoundsOf / AmmoOf) — so the form and the report agree; a man keeps his Health row and gets
    /// no unit rows; a steady frame allocates nothing. 🔴 Red-proof (compiles): <c>UnitFacts.IsUnit</c> answering false ⇒ no Strength / Ammunition rows ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE8601_AUnitsUnitTab_ShowsItsMenAndAmmunition_AsTheSitrepReadsThem()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<Health>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        world.RegisterComponent<InjuryThresholds>(); world.RegisterComponent<WeaponAmmo>();
        var squad = world.CreateEntity();
        world.AddComponent(squad, new EntityInfo { Name = new FixedString64("1 Sqn"), ForceId = ForceId.Friend });
        world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitEntity());
        world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        Entity man = default;
        for (int i = 0; i < 4; i++)
        {
            var m = world.CreateEntity();
            world.AddComponent(m, new EntityInfo { Name = new FixedString64("man"), ForceId = ForceId.Friend });
            world.AddComponent(m, new Health { Current = i == 3 ? 0f : 100f, Max = 100f });          // one man down
            world.AddComponent(m, new WeaponAmmo { Count = 1, Ammo0 = 60, Max0 = 120 });              // half their rounds left
            Fdp.Core.CommandHierarchy.UnitRoster.Add(ref world.GetComponentRW<Fdp.Core.CommandHierarchy.UnitRoster>(squad), m);
            man = m;
        }
        HrotForms.EnsureRegistered();
        // the texts are the SITREP's: 3 of 4 men (75 % — Amber, CB-37), the three fighting men's rounds 180 / 360 = 50 % — Green (≥ 50 %, CE-4610)
        Assert.Equal("3 / 4 men  ·  Amber", UnitFacts.StrengthText(world, squad).ToString());
        Assert.Equal("50 %  ·  Green", UnitFacts.AmmoText(world, squad).ToString());
        Assert.Equal(Fdp.Toolkit.Squad.Command.StatusColour.Amber, Fdp.Toolkit.Squad.Command.StaffComposerSystem.StrengthOf(world, squad));
        Assert.False(UnitFacts.IsUnit(world, man));

        var view = new FormDetailsView(HrotForms.Unit, () => world);
        using var frame = UiFrameHarness.Begin(700, 420);
        void Draw(Entity e) => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10));
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(460, 300));
            ImGui.Begin("Details##unit-strength");
            view.View.Draw(HrotForms.Unit, world, new[] { e }, editable: true);
            ImGui.End();
        });
        view.View.CaptureLayout = true;
        Draw(squad);
        Assert.Contains("Strength = 3 / 4 men  ·  Amber", view.View.Rows);
        Assert.Contains("Ammunition = 50 %  ·  Green", view.View.Rows);
        // ⭐ CE-8606 (UI-10, mockup ①) — MEASURED, not eyeballed: the Strength row is a BAR in the SITREP colour (amber, 75 % full), the Ammunition bar green
        int strength = -1, ammo = -1;
        for (int k = 0; k < HrotForms.Unit.Fields.Count; k++)
        {
            if (HrotForms.Unit.Fields[k].Kind != FieldKind.Gauge) continue;
            if (HrotForms.Unit.Fields[k].Label == "Strength") strength = k; else if (HrotForms.Unit.Fields[k].Label == "Ammunition") ammo = k;
        }
        Assert.True(strength >= 0 && ammo >= 0, "the Strength and Ammunition rows are gauges");
        var shot = Raylib_cs.Raylib.LoadImageFromScreen();
        try
        {
            static bool Near(Raylib_cs.Color c, int r, int g, int b) => Math.Abs(c.R - r) < 30 && Math.Abs(c.G - g) < 30 && Math.Abs(c.B - b) < 30;
            Raylib_cs.Color At(int field, float along, float down = 0.85f)
            {
                var (_, min, max) = view.View.ItemRects.First(r => r.Field == field);
                return Raylib_cs.Raylib.GetImageColor(shot, (int)(min.X + (max.X - min.X) * along), (int)(min.Y + (max.Y - min.Y) * down));
            }
            var a = At(strength, 0.05f); Assert.True(Near(a, 242, 192, 51), $"strength bar at 5 %: {a.R},{a.G},{a.B} (amber)");
            var e2 = At(strength, 0.66f); Assert.False(Near(e2, 242, 192, 51), $"strength bar past 75 %: {e2.R},{e2.G},{e2.B} is not filled");
            var g = At(ammo, 0.05f); Assert.True(Near(g, 91, 208, 106), $"ammunition bar: {g.R},{g.G},{g.B} (green)");
        }
        finally { Raylib_cs.Raylib.UnloadImage(shot); }
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "unit-form-strength.png"));
        Draw(man);
        Assert.DoesNotContain(view.View.Rows, r => r.StartsWith("Ammunition", StringComparison.Ordinal));
        Assert.Contains("Strength = 0 / 100", view.View.Rows);   // a man: his Health, as before

        // a steady read allocates nothing (the texts are cached until the numbers change)
        UnitFacts.StrengthText(world, squad); UnitFacts.AmmoText(world, squad);
        Assert.Equal(0L, Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 10; k++) { UnitFacts.StrengthText(world, squad); UnitFacts.AmmoText(world, squad); }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }));
    }

    /// <summary>⭐ CE-8606 (UI-10, mockup ①) — the Vehicles gauge of a unit that HOLDS vehicles (a stochastic unit's <c>UnitHoldings</c>): one icon per vehicle,
    /// the operational ones counted, the row's text "3 / 4 operational"; none for a unit without vehicles. 🔴 Red-proof (compiles): <c>VehicleCount</c> summing
    /// Count for both ⇒ "4 / 4" ⇒ red.</summary>
    [Fact]
    public void CE8606_AUnitWithVehicles_ShowsThemAsIcons_TheLostOnesCounted()
    {
        ComponentTypeRegistry.Clear();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitHoldings>();
        var plt = world.CreateEntity();
        var h = new Fdp.Toolkit.Aggregate.UnitHoldings { Count = 2 };
        h.Items[0] = new Fdp.Toolkit.Aggregate.UnitHolding { Kind = Fdp.Toolkit.Aggregate.HoldingKind.Vehicle, Count = 4, Operational = 3 };
        h.Items[1] = new Fdp.Toolkit.Aggregate.UnitHolding { Kind = Fdp.Toolkit.Aggregate.HoldingKind.Weapon, Count = 2, Operational = 2 };
        world.AddComponent(plt, h);
        var none = world.CreateEntity();
        world.AddComponent(none, new Fdp.Toolkit.Aggregate.UnitHoldings());
        Assert.True(UnitFacts.HasVehicles(world, plt));
        Assert.False(UnitFacts.HasVehicles(world, none));
        Assert.Equal("3 / 4 operational", UnitFacts.VehiclesText(world, plt).ToString());
        var g = UnitFacts.VehiclesGauge(world, plt);
        Assert.Equal(4, g.Icons); Assert.Equal(3, g.IconsOk);
    }
    // ── ⭐ CE-4951 (Lifecycle Review LC-23; Details Forms §7; mockup docs/UX/unit-role-visual.svg) — a man's ROLE in his squad ──────────────────────────────────────────────

    private static EntityRepository RoleWorld()
    {
        ComponentTypeRegistry.Clear();
        var world = new EntityRepository();
        world.RegisterComponent<EntityInfo>(); world.RegisterComponent<NetworkIdentity>(); world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(); world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>(); world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdRemoveSubordinate>();
        return world;
    }

    private static int _roleNet = 500;
    private static Entity Named(EntityRepository w, string name, long tkb = 0)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = ForceId.Friend });
        w.AddComponent(e, new NetworkIdentity(++_roleNet));
        if (tkb != 0) w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)tkb });
        return e;
    }

    /// <summary>⭐ CE-6639 — the Lights row: a tank (light groups) reads Normal before the light rule has judged it, writes <c>Lights.Discipline</c> (the component is
    /// added with it), then reads Blackout; a rifleman has no such row. 🔴 Red-proof (compiles): the handler's <c>AddComponent</c> removed ⇒ nothing is written ⇒ red.</summary>
    [Fact]
    public void CE6639_TheLightsRow_IsOnAVehicleWithLights_AndWritesTheDiscipline()
    {
        using var world = RoleWorld();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var tank = Named(world, "Tank 1", Hrot.Map.Common.TkbEntityTypes.Tank_M1Abrams);
        var man = Named(world, "Rifleman 1", Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
        HrotForms.EnsureRegistered();
        var lights = HrotForms.Unit.Fields[FieldIdx("Lights")];
        Assert.False(lights.Has!(world, man));
        Assert.True(lights.Has!(world, tank));
        Assert.Equal("Normal", lights.Choices![(int)Num(lights, world, tank)]);

        var ticket = Fdp.Toolkit.Replication.Edits.Edits.Submit(world, Fdp.Toolkit.Replication.Edits.EditOp.Write(tank,
            new[] { new Fdp.Toolkit.Replication.Patching.EntityAttributeChange { AttributeId = Fdp.Toolkit.Replication.Patching.AttributeIds.LightsDiscipline, Value = lights.ChoiceValue!(2) } }, "Set the lights"));

        Assert.NotEqual(Fdp.Toolkit.Replication.Patching.EntityWriteRoute.Refused, ticket.Route);
        Assert.Equal(Fdp.Toolkit.Behavior.Components.LightDiscipline.Blackout, world.GetComponentRO<Fdp.Toolkit.Behavior.Components.VehicleLights>(tank).Discipline);
        Assert.Equal("Blackout", lights.Choices![(int)Num(lights, world, tank)]);
    }

    /// <summary>⭐ <c>CE-6703</c> — the Beacon row: an emergency vehicle has it (a tank and a man do not) and it publishes the ONE crew request.
    /// 🔴 Red-proof: the row removed ⇒ no field "Beacon".</summary>
    [Fact]
    public void CE6703_TheBeaconRow_IsOnAnEmergencyVehicle_AndSendsTheSwitch()
    {
        using var world = RoleWorld();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>();
        world.Bus.Register<Fdp.Toolkit.Behavior.LightsRequestEvent>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var police = Named(world, "Police 1", Hrot.Map.Common.TkbEntityTypes.Car_DefenderPolice);
        var tank = Named(world, "Tank 2", Hrot.Map.Common.TkbEntityTypes.Tank_M1Abrams);
        HrotForms.EnsureRegistered();
        var beacon = HrotForms.Unit.Fields[FieldIdx("Beacon")];
        Assert.False(beacon.Has!(world, tank));
        Assert.True(beacon.Has!(world, police));

        Assert.Null(beacon.Apply!(world, police, 1, null));
        world.Bus.SwapBuffers();
        var sent = Assert.Single(world.Bus.Read<Fdp.Toolkit.Behavior.LightsRequestEvent>().ToArray());
        Assert.Equal((police, Fdp.Toolkit.Behavior.BeaconSwitch.On), (sent.Vehicle, sent.Beacon));
    }

    /// <summary>⭐ <c>CE-6706</c> — a plane's start dive, inversion and speed: 60 deg down, inverted, 400 m/s is exactly what <c>ac-gcas-inverted</c> writes by hand;
    /// a tank has no such rows. 🔴 Red-proof: the roll left out of the rotation ⇒ not inverted.</summary>
    [Fact]
    public void CE6706_APlanesStart_DiveInvertedAndSpeed_AreAuthored()
    {
        using var world = RoleWorld();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var jet = Named(world, "Viper", Hrot.Map.Common.TkbEntityTypes.Jet_F16);
        world.AddComponent(jet, new SimTransform { Rotation = System.Numerics.Quaternion.Identity });
        world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        world.AddComponent(jet, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
        var tank = Named(world, "Tank 3", Hrot.Map.Common.TkbEntityTypes.Tank_M1Abrams);
        world.AddComponent(tank, new SimTransform { Rotation = System.Numerics.Quaternion.Identity });
        HrotForms.EnsureRegistered();
        var speed = HrotForms.Unit.Fields[FieldIdx("Start speed")];
        var dive = HrotForms.Unit.Fields[FieldIdx("Dive angle")];
        var inverted = HrotForms.Unit.Fields[FieldIdx("Inverted")];
        Assert.False(speed.Has!(world, tank));
        Assert.True(speed.Has!(world, jet));

        Assert.Null(dive.Apply!(world, jet, 60, null));
        Assert.Null(inverted.Apply!(world, jet, 1, null));
        Assert.Null(speed.Apply!(world, jet, 400, null));

        var v = world.GetComponentRO<SimVelocity>(jet).Linear;
        Assert.InRange(v.X, 199.9f, 200.1f);
        Assert.InRange(v.Z, -346.5f, -346.3f);
        var up = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitZ, world.GetComponentRO<SimTransform>(jet).Rotation);
        Assert.InRange(up.Z, -0.51f, -0.49f);
        Assert.Equal((60.0, 1.0), (Num(dive, world, jet), Num(inverted, world, jet)));
    }

    /// <summary>⭐ CE-4951 — the Role row: absent for a man with no commander, there once he has one; reads <i>Rifleman (no special role)</i> for Undefined; a change goes through the ONE op — it re-sends the SAME commander with the new role (the
    /// published assignment carries it, never a hard-coded Undefined); a man with no commander refuses. 🔴 Red-proof (compiles): <c>Edits.WriteCommander</c> publishing <c>Designation = Undefined</c> again ⇒ the event's role is 0 ⇒ red.</summary>
    [Fact]
    public void CE4951_TheRoleRow_ShowsOnlyWithACommander_AndResendsTheSameCommanderWithTheNewRole()
    {
        using var world = RoleWorld();
        var squad = Named(world, "Alpha 1"); world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        var man = Named(world, "Rifleman 3");
        HrotForms.EnsureRegistered();
        var role = HrotForms.Unit.Fields[FieldIdx("Role")];
        Assert.Equal(("Commander", FieldKind.Choice), (role.AfterList, role.Kind));       // right under the Commander list
        Assert.False(role.Has!(world, man));                                              // no commander: nothing to have a role in
        Assert.NotNull(role.Apply!(world, man, 8, null));                                 // and nothing to set

        world.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad });
        Assert.True(role.Has!(world, man));
        Assert.Equal(0.0, Num(role, world, man));
        Assert.Equal("Rifleman (no special role)", role.Choices![(int)Num(role, world, man)]);
        Assert.Equal("Machine gunner", role.Choices![(int)Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner]);

        Assert.Null(role.Apply!(world, man, (double)(ushort)Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner, null));
        world.Bus.SwapBuffers();
        var sent = Assert.Single(world.Bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
        Assert.Equal((man, squad, Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner), (sent.Subordinate, sent.Commander, sent.Designation));
    }

    /// <summary>⭐ CE-18051 (tutorial T34) — what an aircraft has left to fly on is on its form, by its own name: <i>Battery (%)</i> on a drone, <i>Fuel (%)</i> on a plane, neither on a man; one state, one attribute.
    /// 🔴 Red-proof (compiles): the Battery row's unmanned test dropped ⇒ the plane shows both ⇒ red.</summary>
    [Fact]
    public void CE18051_ADroneShowsItsBattery_APlaneItsFuel_AManNeither()
    {
        using var world = RoleWorld();
        world.RegisterComponent<Fdp.Toolkit.Motion.DroneBattery>();
        HrotForms.EnsureRegistered();
        var battery = HrotForms.Unit.Fields[FieldIdx("Battery (%)")]; var fuel = HrotForms.Unit.Fields[FieldIdx("Fuel (%)")];
        Entity Air(byte category)
        {
            var e = Named(world, "Aircraft"); world.AddComponent(e, new Fdp.Toolkit.Motion.DroneBattery { Remaining01 = 0.03f });
            world.SetDisType(e, new DISEntityType { Kind = DisCodes.Kind.Platform, Domain = DisCodes.Domain.Air, Category = category }); return e;
        }
        Entity drone = Air(DisCodes.AirCategory.Unmanned), plane = Air(2), man = Named(world, "Rifleman 3");
        Assert.Equal((true, false), (battery.Has!(world, drone), fuel.Has!(world, drone)));
        Assert.Equal((false, true), (battery.Has!(world, plane), fuel.Has!(world, plane)));
        Assert.Equal((false, false), (battery.Has!(world, man), fuel.Has!(world, man)));
        Assert.Equal(("Energy.Left", "Energy.Left"), (battery.Attribute, fuel.Attribute));
    }

    /// <summary>⭐ CE-18048 — the Fire team row under the Role: absent for a man with no commander and for a squad in a platoon; reads his team's word; a change re-sends the same commander and ROLE with the new team.
    /// 🔴 Red-proof (compiles): <c>MemberRoles.SetTeam</c> passing no role ⇒ his role is lost ⇒ red.</summary>
    [Fact]
    public void CE18048_TheFireTeamRow_ShowsForAManInAUnit_AndKeepsHisRole()
    {
        using var world = RoleWorld();
        var squad = Named(world, "Alpha 1"); world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        var man = Named(world, "Rifleman 3");
        HrotForms.EnsureRegistered();
        int at = FieldIdx("Fire team");
        Assert.Equal(FieldIdx("Role") + 1, at);
        var team = HrotForms.Unit.Fields[at];
        Assert.Equal(("Commander", FieldKind.Choice), (team.AfterList, team.Kind));
        Assert.False(team.Has!(world, man));
        world.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad, Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.Medic, FireTeam = Fdp.Core.CommandHierarchy.FireTeam.B });
        Assert.True(team.Has!(world, man));
        Assert.Equal("B", team.Choices![(int)Num(team, world, man)]);
        Assert.Null(team.Apply!(world, man, 1, null));
        world.Bus.SwapBuffers();
        var sent = Assert.Single(world.Bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
        Assert.Equal((man, squad, Fdp.Core.CommandHierarchy.TacticalDesignation.Medic, Fdp.Core.CommandHierarchy.FireTeam.A), (sent.Subordinate, sent.Commander, sent.Designation, sent.FireTeam));
    }

    /// <summary>⭐ CE-4951 — the menu is the mockup's: three groups (Leads · Fights as · a rule, then Medic and Wingman), every entry a glyph in its own colour (the <c>role/…</c> keys), every word the squad plays read; Support (nothing reads it) is not offered,
    /// but a saved Support still READS as its word. 🔴 Red-proof (compiles): the Menu's Marksman entry dropped ⇒ red.</summary>
    [Fact]
    public void CE4951_TheRoleMenu_IsGroupedAndGlyphed_AsTheMockup()
    {
        var words = MemberRoles.Menu.Select(m => MemberRoles.Words[m.Choice]).ToArray();
        Assert.Equal(new[] { "Squad leader", "Team leader", "Commander", "Rifleman (no special role)", "Automatic rifleman", "Machine gunner", "Grenadier", "Marksman", "Anti-tank", "Medic", "Wingman" }, words);
        Assert.Equal(new string?[] { "Leads", null, null, "Fights as", null, null, null, null, null, "", null }, MemberRoles.Menu.Select(m => m.Group).ToArray());
        Assert.Equal(MemberRoles.Menu.Count, MemberRoles.Menu.Select(m => (m.Icon.Glyph, m.Icon.Color)).Distinct().Count() + 1);   // every entry its own glyph + colour, but the two leaders / MG & automatic rifle share one glyph — only one pair repeats
        Assert.DoesNotContain(MemberRoles.Menu, m => m.Choice == (int)Fdp.Core.CommandHierarchy.TacticalDesignation.Support);
        Assert.Equal("Support", MemberRoles.Words[(int)Fdp.Core.CommandHierarchy.TacticalDesignation.Support]);
        Assert.Equal(12, MemberRoles.Words.Length);   // one word per TacticalDesignation value
    }

    /// <summary>⭐ CE-4951 — the role a man ARRIVES with, read from his kit by ONE function (the Unit form's Commander… and the ORBAT drop both call it): a PKM man ⇒ Machine gunner, the M249 man ⇒ Automatic rifleman, a scoped rifle ⇒ Marksman, a man
    /// carrying a Javelin ⇒ Anti-tank, else a rifleman; the first man into a unit with none ⇒ Squad leader, a second plain man ⇒ Rifleman; a man already under THIS commander keeps his role; a squad dropped into a platoon ⇒ none.
    /// 🔴 Red-proof (compiles): <c>OfType</c> returning Undefined for the machine-gun case ⇒ red.</summary>
    [Fact]
    public void CE4951_TheRoleOnAttach_IsReadFromHisKit()
    {
        using var world = RoleWorld();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, out var squadTemplate));
        var squad = Named(world, "Alpha 1");
        new Hrot.Map.Definitions.Tkb.CompositeUnitTkbTranslator().Inject(world, squad, squadTemplate!);   // a squad placed from Add Entity: UnitEntity, no roster
        var platoon = Named(world, "1st Platoon"); world.AddComponent(platoon, new Fdp.Core.CommandHierarchy.UnitRoster());
        var D = Fdp.Core.CommandHierarchy.TacticalDesignation.Undefined;
        Fdp.Core.CommandHierarchy.TacticalDesignation Role(long tkb, Entity into) => MemberRoles.DefaultFor(world, Named(world, "man", tkb), into);

        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_MachineGunnerPkm, squad));
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.AutomaticRifleman, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_AutomaticRifleman, squad));
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Marksman, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_Marksman, squad));
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Marksman, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_Sniper, squad));
        // a plain rifleman: the FIRST man of a unit with none leads it …
        var first = Named(world, "Rifleman 1", Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.SquadLeader, MemberRoles.DefaultFor(world, first, squad));
        // … once the unit has a man, the next plain one is a rifleman
        var roster = new Fdp.Core.CommandHierarchy.UnitRoster { Count = 1 }; roster.SubordinateEntities[0] = first;
        world.AddComponent(squad, roster);
        Assert.Equal(D, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, squad));
        // his kit beats "first man": an MG man into an empty platoon is still the machine gunner
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner, Role(Hrot.Map.Common.TkbEntityTypes.Infantry_MachineGunnerPkm, platoon));
        // a man carrying a Javelin (a weapon entity in his station) is the anti-tank man
        var at = Named(world, "AT man", Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
        var javelin = Named(world, "Javelin", Hrot.Map.Common.TkbEntityTypes.WeaponSystem_Javelin);
        var st = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 0b1 }; world.AddComponent(at, st);
        var buf = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 }; buf.Passengers[0] = javelin; world.AddComponent(at, buf);
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.AntiTank, MemberRoles.DefaultFor(world, at, squad));
        // re-dropping a man onto the commander he already has changes nothing — his chosen role stays
        var medic = Named(world, "Medic 1", Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
        world.AddComponent(medic, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad, Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.Medic });
        Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Medic, MemberRoles.DefaultFor(world, medic, squad));
        // a squad dropped into a platoon has no personal role
        Assert.Equal(D, MemberRoles.DefaultFor(world, squad, platoon));
    }

    /// <summary>⭐ CE-4951 — <i>Commander…</i> sends the role his kit gives him (the same function as the ORBAT's drop): an MG man attached from the Unit form arrives as Machine gunner. 🔴 Red-proof (compiles): <c>AssignCommander</c> passing no role ⇒ Undefined ⇒ red.</summary>
    [Fact]
    public void CE4951_TheCommanderRow_AttachesWithHisKitsRole()
    {
        using var world = RoleWorld();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var squad = Named(world, "Alpha 1"); world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        var gunner = Named(world, "Gunner", Hrot.Map.Common.TkbEntityTypes.Infantry_MachineGunnerPkm);
        HrotForms.EnsureRegistered();
        Assert.Null(HrotForms.AssignCommander(world, gunner, squad));
        world.Bus.SwapBuffers();
        var sent = Assert.Single(world.Bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
        Assert.Equal((gunner, squad, Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner), (sent.Subordinate, sent.Commander, sent.Designation));
    }

    /// <summary>
    /// ⭐ CE-4951 (mockup unit-role-visual.svg; R-4143 fidelity) — the Role row on a REAL frame, MEASURED: its combo starts at the form's ONE control column (the Name field's left edge) with the one frame height, sits BELOW the Commander list,
    /// its preview carries the Machine-gunner glyph in orange (R-4139), and the ⓘ after it is drawn in the info colour. With the combo OPEN the menu draws the grouped entries — the anti-tank shield (violet) and the medic heart (red) are on
    /// screen. Renders <c>unit-form-role.png</c> / <c>unit-form-role-open.png</c> under <c>HROT_RAIL_SHOTS</c>. 🔴 Red-proofs (compile): <c>AfterList</c> dropped (the row falls into the fields, above the lists) ⇒ not below Commander ⇒ red; the preview glyph not drawn ⇒ no
    /// orange ⇒ red; the info glyph not drawn ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE4951_TheRoleRow_OnARealFrame_AlignsWithTheFormsControls_DrawsItsGlyphsInColour_AndOpensGrouped()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var world = RoleWorld();
        var squad = Named(world, "Alpha 1 (Squad)"); world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
        var man = Named(world, "Rifleman 3");
        world.AddComponent(man, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad, Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner });
        HrotForms.EnsureRegistered();
        var view = new FormView { CaptureLayout = true };
        using var frame = UiFrameHarness.Begin(640, 760);   // tall: the open menu (≈ 290 px) fits UNDER the combo, as the mockup draws it
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Draw() => frame.StepN(3, () =>
        {
            ImGui.SetNextWindowPos(new System.Numerics.Vector2(10, 10)); ImGui.SetNextWindowSize(new System.Numerics.Vector2(480, 520));
            ImGui.Begin("Details##unit-role");
            view.Draw(HrotForms.Unit, world, new[] { man }, editable: true);
            ImGui.End();
        });
        Draw();
        Assert.Contains("Role = Machine gunner", view.Rows);
        (System.Numerics.Vector2 Min, System.Numerics.Vector2 Max) R(string label) { foreach (var r in view.ItemRects) if (r.Field == FieldIdx(label)) return (r.Min, r.Max); throw new Xunit.Sdk.XunitException("not drawn: " + label); }
        var name = R("Name"); var role = R("Role");
        Assert.Equal(name.Min.X, role.Min.X, 1);                                    // one control column, as every other row
        Assert.Equal(name.Max.Y - name.Min.Y, role.Max.Y - role.Min.Y, 1);          // one frame height
        Assert.True(role.Min.Y > name.Min.Y + 40, "the Role row is under the Commander list, not up with the fields");
        Assert.Single(view.InfoRects);
        var info = view.InfoRects[0];
        Assert.True(info.Min.X >= role.Max.X - 1 && Math.Abs(info.Min.Y - role.Min.Y) < 8, "the ⓘ follows the combo on its row");

        var shot = Raylib_cs.Raylib.LoadImageFromScreen();
        try
        {
            int Count(System.Numerics.Vector2 min, System.Numerics.Vector2 max, System.Numerics.Vector4 c)
            {
                int n = 0;
                for (int y = (int)min.Y; y < (int)max.Y; y++)
                    for (int x = (int)min.X; x < (int)max.X; x++)
                    {
                        var p = Raylib_cs.Raylib.GetImageColor(shot, x, y);
                        if (Math.Abs(p.R - c.X * 255f) < 40 && Math.Abs(p.G - c.Y * 255f) < 40 && Math.Abs(p.B - c.Z * 255f) < 40) n++;
                    }
                return n;
            }
            Assert.True(Count(role.Min, new System.Numerics.Vector2(role.Min.X + 30, role.Max.Y), NodeEditor.Core.Widgets.IconPalette.Orange) >= 6, "the preview's machine-gunner glyph is drawn in orange");
            Assert.True(Count(info.Min, info.Max, NodeEditor.Core.Widgets.IconPalette.Info) >= 6, "the ⓘ is drawn in the info colour");
        }
        finally { Raylib_cs.Raylib.UnloadImage(shot); }
        Shoot(frame, "unit-form-role.png");

        // OPEN the combo (a click on it): the grouped menu draws under it — the anti-tank shield (violet) and the medic heart (red) are on screen
        var at = new System.Numerics.Vector2(role.Min.X + 60, (role.Min.Y + role.Max.Y) * 0.5f);
        Fdp.Presentation.Raylib.WindowInput.Current.Click(at);   // the product's own input injection (CE-1994): move, press, release over the combo
        Draw(); Draw();
        Shoot(frame, "unit-form-role-open.png");
        var open = Raylib_cs.Raylib.LoadImageFromScreen();
        try
        {
            int below(System.Numerics.Vector4 c)
            {
                int n = 0;
                for (int y = (int)role.Max.Y + 4; y < open.Height; y++)
                    for (int x = (int)role.Min.X; x < (int)role.Min.X + 40; x++)
                    {
                        var p = Raylib_cs.Raylib.GetImageColor(open, x, y);
                        if (Math.Abs(p.R - c.X * 255f) < 40 && Math.Abs(p.G - c.Y * 255f) < 40 && Math.Abs(p.B - c.Z * 255f) < 40) n++;
                    }
                return n;
            }
            Assert.True(below(NodeEditor.Core.Widgets.IconPalette.Violet) >= 6, "the open menu draws the anti-tank shield (violet)");
            Assert.True(below(NodeEditor.Core.Widgets.IconPalette.Red) >= 6, "the open menu draws the medic heart (red)");
        }
        finally { Raylib_cs.Raylib.UnloadImage(open); }
    }

    private static void Shoot(UiFrameSession frame, string name)
    {
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, name));
    }
}
