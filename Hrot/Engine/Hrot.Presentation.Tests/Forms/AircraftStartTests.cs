using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Tkb;
using Hrot.Presentation.Forms;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>
/// ⭐ CE-18066 / CE-18067 (found walking tutorial T52; docs/UX/DESIGN_Initial_State.md §3) — the Unit form's rows for how an aircraft starts: <i>Height above ground</i> and a fighter's
/// <i>Pilot</i>. Real form rows, real catalogue types.
/// </summary>
public sealed class AircraftStartTests : IDisposable
{
    private readonly EntityRepository _w = new();

    public AircraftStartTests()
    {
        Hrot.Map.Common.HrotSharedComponentRegistry.RegisterAll(_w);
        if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
        _w.SetSingletonManaged(TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":7},\"features\":[]}"));
        var tkb = Map3D.Map3DTests.BuiltIn(); Hrot.Core.Tkb.AnimalTkbCatalog.RegisterAll(tkb);   // the animals too, as HrotEnvironment registers them
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
    }

    public void Dispose() => _w.Dispose();

    private Entity Unit(long type, LocomotionClass cls)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new SimTransform { Position = new Vector3(100, 50, 307), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1f) });
        _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
        _w.AddComponent(e, new Locomotion { Class = cls });
        _w.AddComponent(e, new NetworkIdentity { Value = 3000 + (int)e.Index });
        _w.SetAuthority<SimTransform>(e, true);
        return e;
    }

    private static FormField Row(string label) => HrotForms.Unit.Fields.Single(f => f.Label == label);

    /// <summary>A jet placed 300 m up is set to 2000 m over the ground (7 m here), not over sea level; where it stands and its heading stay. 🔴 Red-proof: the ground not added ⇒ 1993 m.</summary>
    [Fact]
    public void CE18066_TheHeightRow_SetsMetresOverTheGround_AndNothingElse()
    {
        var row = Row("Height above ground");
        var jet = Unit(401, LocomotionClass.FixedWing); var car = Unit(102, LocomotionClass.Wheeled);
        Assert.True(row.Has!(_w, jet)); Assert.False(row.Has!(_w, car));
        Assert.True(row.TryReadNumber(_w, jet, out double h)); Assert.Equal(300.0, h, 1);
        var before = _w.GetComponentRO<SimTransform>(jet);
        Assert.Null(row.Apply!(_w, jet, 2000.0, null));
        var after = _w.GetComponentRO<SimTransform>(jet);
        Assert.Equal((100.0, 50.0, 2007.0), (Math.Round(after.Position.X, 1), Math.Round(after.Position.Y, 1), Math.Round(after.Position.Z, 1)));
        Assert.Equal(before.Rotation, after.Rotation);
        Assert.True(row.TryReadNumber(_w, jet, out h)); Assert.Equal(2000.0, h, 1);
    }

    /// <summary>⭐ CE-18082 (tutorial T70) — a bird starts in the air too: a duck, a flock and a crow have the height row; a hen, a dog and a man have none. 🔴 Red-proof: birds left out of
    /// <c>Flies</c> ⇒ no row, and a placed duck can only sit on the ground.</summary>
    [Fact]
    public void CE18082_ABirdHasTheHeightRow_AGroundAnimalHasNot()
    {
        var row = Row("Height above ground");
        foreach (long bird in new long[] { TkbEntityTypes.Animal_Duck, TkbEntityTypes.Animal_DuckFlock, TkbEntityTypes.Animal_Bird, TkbEntityTypes.Animal_BirdFlock })
            Assert.True(row.Has!(_w, Unit(bird, LocomotionClass.Pedestrian)), $"bird {bird}");
        foreach (long ground in new long[] { TkbEntityTypes.Animal_Hen, TkbEntityTypes.Animal_Dog, 2002 })
            Assert.False(row.Has!(_w, Unit(ground, LocomotionClass.Pedestrian)), $"ground {ground}");
        var duck = Unit(TkbEntityTypes.Animal_Duck, LocomotionClass.Pedestrian);
        Assert.Null(row.Apply!(_w, duck, 8.0, null));
        Assert.Equal(15.0, _w.GetComponentRO<SimTransform>(duck).Position.Z, 1);   // 8 m over the 7 m ground
    }

    /// <summary>The first weapon's rounds are set as a number up to what it holds; an unarmed thing has no such row. 🔴 Red-proof: the row's attribute without its mount ⇒ nothing changes.</summary>
    [Fact]
    public void CE18068_TheRoundsRow_SetsTheFirstWeaponsRounds()
    {
        var row = Row("Rounds");
        var f16 = Unit(401, LocomotionClass.FixedWing); var herc = Unit(402, LocomotionClass.FixedWing);
        _w.AddComponent(f16, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 500, MaxAmmo = 500 });
        _w.SetAuthority<Fdp.Toolkit.Combat.Components.WeaponState>(f16, true);   // the owner applies the edit
        Assert.True(row.Has!(_w, f16)); Assert.False(row.Has!(_w, herc));
        Assert.Equal(500.0, row.MaxOf!(_w, f16));
        Assert.True(row.TryReadNumber(_w, f16, out double n)); Assert.Equal(500.0, n);
        Fdp.Toolkit.Replication.Edits.Edits.Submit(_w, Fdp.Toolkit.Replication.Edits.EditOp.Write(f16, new[] { row.ChangeFor(0, null)!.Value }, "rounds"));
        Assert.Equal(0, _w.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponState>(f16).Ammo);
        Assert.True(row.TryReadNumber(_w, f16, out n)); Assert.Equal(0.0, n);
    }

    /// <summary>Only a fighter has a pilot row; it reads Rookie before the first fight and writes the skill the air-combat brain reads. 🔴 Red-proof: the state not added first ⇒ nothing is written.</summary>
    [Fact]
    public void CE18067_ThePilotRow_IsAFightersOnly_AndWritesHisSkill()
    {
        var row = Row("Pilot");
        var f16 = Unit(401, LocomotionClass.FixedWing); var herc = Unit(402, LocomotionClass.FixedWing); var car = Unit(102, LocomotionClass.Wheeled);
        Assert.True(row.Has!(_w, f16)); Assert.False(row.Has!(_w, herc)); Assert.False(row.Has!(_w, car));
        Assert.True(row.TryReadNumber(_w, f16, out double s)); Assert.Equal("Rookie", row.Choices![(int)s]);
        foreach (var skill in new[] { PilotSkill.Ace, PilotSkill.Veteran, PilotSkill.Rookie })
        {
            Assert.Null(row.Apply!(_w, f16, (double)skill, null));
            Assert.Equal(skill, _w.GetComponentRO<AirCombatState>(f16).Skill);
            Assert.True(row.TryReadNumber(_w, f16, out s)); Assert.Equal(skill.ToString(), row.Choices![(int)s]);
        }
    }

    /// <summary>⭐ CE-18095 (tutorial T88) — the <i>Key</i> row writes the name references use (a macro's <c>@CounterAttackFrom</c>): set, changed, refused when another one has it, taken away when empty.
    /// 🔴 Red-proof: the refusal ignored ⇒ two units carry one key. Read every frame: no allocation.</summary>
    [Fact]
    public void CE18095_TheKeyRow_WritesTheReferenceKey_AndRefusesATakenOne()
    {
        if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.RefKey>()) _w.RegisterComponent<Fdp.Toolkit.Scenario.RefKey>();
        var row = Row("Key"); var a = Unit(102, LocomotionClass.Wheeled); var b = Unit(102, LocomotionClass.Wheeled);
        Assert.True(row.Has!(_w, a)); Assert.Equal("", row.ReadText!(_w, a).ToString());
        Assert.Null(row.Apply!(_w, a, 0, "@CounterAttackFrom"));
        Assert.Equal("CounterAttackFrom", _w.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(a).Value.ToString());
        Assert.Equal("CounterAttackFrom", row.ReadText(_w, a).ToString());
        Assert.Contains("already used", row.Apply(_w, b, 0, "CounterAttackFrom"));
        Assert.False(_w.HasComponent<Fdp.Toolkit.Scenario.RefKey>(b));
        long n = GC.GetAllocatedBytesForCurrentThread(); row.ReadText(_w, a); Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - n);
        Assert.Null(row.Apply(_w, a, 0, "")); Assert.False(_w.HasComponent<Fdp.Toolkit.Scenario.RefKey>(a));
    }
}
