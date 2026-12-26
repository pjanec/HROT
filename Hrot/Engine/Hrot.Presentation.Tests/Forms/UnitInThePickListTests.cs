using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Hrot.Core;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>
/// ⭐⭐ <c>CE-18022</c> (user, `2026-12-24`: *"let the unit be named from the orbat"*) — the entity LIST behind *Put aboard… ▸ List…*
/// (<see cref="Hrot.Presentation.Orders.EntityListSource"/>, the ORBAT's own names) offers the UNIT, so a person can name a squad
/// where a map click can only reach a man.
/// </summary>
public sealed class UnitInThePickListTests : IDisposable
{
    private readonly EntityRepository _world = new();
    public void Dispose() => _world.Dispose();

    private Entity Make(string name, int netId, bool unit)
    {
        var e = _world.CreateEntity();
        _world.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        _world.AddComponent(e, new NetworkIdentity(netId));
        _world.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        if (unit) _world.AddComponent(e, new Fdp.Core.CommandHierarchy.UnitEntity());
        return e;
    }

    [Fact]
    public void CE18022_TheListBehindPutAboard_OffersTheUNIT_NotOnlyItsMen()
    {
        _world.RegisterComponent<EntityInfo>();
        _world.RegisterComponent<NetworkIdentity>();
        _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        Make("Infantry Squad 1", 100, unit: true);
        Make("Infantry Squad 1 Leader", 101, unit: false);

        // presets null = the list is NOT narrowed, exactly as the Seats list asks for it (FormView: RequestEntityListPick(id, null))
        var entries = Hrot.Presentation.Orders.EntityListSource.Entries(_world, null);
        var names = new List<string>();
        foreach (var en in entries) names.Add(en.Name ?? "");

        Assert.Contains(names, n => n.Contains("Infantry Squad 1 Leader", StringComparison.Ordinal));
        Assert.Contains(names, n => n.Contains("Infantry Squad 1", StringComparison.Ordinal) && !n.Contains("Leader", StringComparison.Ordinal));
    }

    /// <summary>
    /// ⭐⭐ CE-18022 — the WHOLE chain the ruling asks for, with no UI: the squad is found in the ORBAT-named list, its network id is resolved the way the pick
    /// resolves one, and the seats' own <i>Put aboard…</i> delegate is handed THAT entity ⇒ its men board. 🔴 Red-proof: hand the delegate the LEADER instead
    /// (what a map click can reach) and only that one man boards — the defect this row was opened for.
    /// </summary>
    [Fact]
    public void CE18022_NamingTheUNITFromTheList_PutsItsMenAboard_WhereAMapClickCouldOnlyReachAMan()
    {
        _world.RegisterComponent<EntityInfo>();
        _world.RegisterComponent<NetworkIdentity>();
        _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();

        var apc = _world.CreateEntity();
        _world.AddComponent(apc, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        _world.AddComponent(apc, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
        _world.AddComponent(apc, new Fdp.Toolkit.Behavior.Components.CarrierSeats { SeatCount = 8 });
        _world.AddComponent(apc, new NetworkIdentity(50));

        var squad = Make("Infantry Squad 1", 100, unit: true);
        var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
        var men = new Entity[3];
        for (int i = 0; i < 3; i++)
        {
            men[i] = Make("Man " + i, 101 + i, unit: false);
            _world.AddComponent(men[i], new Fdp.Toolkit.Behavior.Components.ActorCapabilityState { Capabilities = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove });
            roster.SubordinateEntities[i] = men[i];
        }
        roster.Count = 3;
        _world.AddComponent(squad, roster);

        // ① the ORBAT-named list offers the squad; take its network id, as the pick hands one back
        int squadNetId = 0;
        foreach (var en in Hrot.Presentation.Orders.EntityListSource.Entries(_world, null))
            if ((en.Name ?? "").Contains("Infantry Squad 1", StringComparison.Ordinal) && !(en.Name ?? "").Contains("Man", StringComparison.Ordinal))
                squadNetId = int.Parse((en.Id ?? "0").TrimStart('#'), System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(100, squadNetId);

        // ② the chosen entity reaches the seats' own delegate
        Assert.Null(Hrot.Presentation.Forms.HrotForms.CrewAndCargo.Lists[0].Add!(_world, apc, squad));
        _world.Bus.SwapBuffers();
        new Fdp.Toolkit.Behavior.Systems.EmbarkationSystem().Execute(_world, 0f);

        // ③ its MEN are aboard — the squad itself never boards (R-272)
        ref readonly var buf = ref _world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(apc);
        int aboard = 0; bool squadAboard = false;
        for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
        {
            if (buf.Passengers[i] == squad) squadAboard = true;
            if (!buf.Passengers[i].IsNull) aboard++;
        }
        Assert.Equal(3, aboard);
        Assert.False(squadAboard);
    }

    /// <summary>
    /// ⭐ CE-18047 (user `2026-12-26`, D-2 option A) — a squad's FIRE TEAMS are rows of the list behind <i>From the ORBAT…</i>, right under the squad: <i>Infantry Squad 1 (A Team)</i> stands for the men whose
    /// record says A (never a name), only where a field asks for parts; choosing it hands the seats exactly those men, and only they board; too few seats is refused with the count.
    /// 🔴 Red-proofs (compile): <c>AddFireTeams</c> dropping its team test ⇒ every man in every team ⇒ red; the broker taking <c>chosen[0]</c> alone ⇒ no group ⇒ red.
    /// </summary>
    [Fact]
    public void CE18047_AFireTeam_IsARowOfTheList_AndOnlyItsMenBoard()
    {
        _world.RegisterComponent<EntityInfo>(); _world.RegisterComponent<NetworkIdentity>(); _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(); _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(); _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>(); _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>(); _world.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
        Entity Carrier(int id, byte seats)
        {
            var v = _world.CreateEntity();
            _world.AddComponent(v, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity }); _world.AddComponent(v, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            _world.AddComponent(v, new Fdp.Toolkit.Behavior.Components.CarrierSeats { SeatCount = seats }); _world.AddComponent(v, new NetworkIdentity(id));
            return v;
        }
        var squad = Make("Infantry Squad 1", 100, unit: true);
        var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
        var men = new Entity[5];
        var teams = new[] { Fdp.Core.CommandHierarchy.FireTeam.None, Fdp.Core.CommandHierarchy.FireTeam.A, Fdp.Core.CommandHierarchy.FireTeam.B, Fdp.Core.CommandHierarchy.FireTeam.A, Fdp.Core.CommandHierarchy.FireTeam.A };
        for (int i = 0; i < 5; i++)
        {
            men[i] = Make("Infantry Squad 1 Man " + i, 101 + i, unit: false);   // the names say nothing about the teams
            _world.AddComponent(men[i], new Fdp.Toolkit.Behavior.Components.ActorCapabilityState { Capabilities = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove });
            _world.AddComponent(men[i], new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad, FireTeam = teams[i] });
            roster.SubordinateEntities[i] = men[i];
        }
        roster.Count = 5; _world.AddComponent(squad, roster);

        string[] parts = { Fdp.Presentation.Editing.IMapPickContext.PartsPreset };
        var rows = Hrot.Presentation.Orders.EntityListSource.Entries(_world, parts);
        Assert.Equal(new[] { "Infantry Squad 1", "Infantry Squad 1 (A Team)", "Infantry Squad 1 (B Team)" }, System.Linq.Enumerable.Take(System.Linq.Enumerable.Select(rows, r => r.Name), 3));
        Assert.Equal("3 men", rows[1].Description);
        Assert.Equal(new[] { 102, 104, 105 }, (int[])rows[1].Tag!);
        Assert.Equal(6, Hrot.Presentation.Orders.EntityListSource.Entries(_world, null).Count);   // a field that takes ONE entity is never offered a team
        Assert.Equal("Choose an entity", Hrot.Presentation.Orders.EntityListSource.Request(_world, parts).Title);

        // the chosen row, through the one broker and a form's own scope, to the seats' own delegate
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null) { EntityList = (_, chosen) => { chosen((int[])rows[1].Tag!); return true; } };
        var pick = new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.seats");
        ((Fdp.Presentation.Editing.IMapPickContext)pick).RequestEntityListPick("$.x", parts);
        Assert.False(pick.TryConsumeEntityPick("$.x", out _));                                     // not ONE entity
        Assert.True(((Fdp.Presentation.Editing.IMapPickContext)pick).TryConsumeEntityGroupPick("$.x", out var ids));
        Assert.False(((Fdp.Presentation.Editing.IMapPickContext)pick).TryConsumeEntityGroupPick("$.x", out _));   // once
        var team = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(ids, id => men[id - 101]));
        var seats = Hrot.Presentation.Forms.HrotForms.CrewAndCargo.Lists[0];
        Entity jeep = Carrier(50, 2), apc = Carrier(51, 6);
        Assert.Equal("3 men, 2 free seats", seats.AddMany!(_world, jeep, team));
        Assert.Null(seats.AddMany!(_world, apc, team));
        _world.Bus.SwapBuffers(); new Fdp.Toolkit.Behavior.Systems.EmbarkationSystem().Execute(_world, 0f);
        for (int i = 0; i < 5; i++) Assert.Equal(teams[i] == Fdp.Core.CommandHierarchy.FireTeam.A, _world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(men[i]));
    }

    /// <summary>⭐ CE-6592 (M1 / T5) — an ATTACK target list offers no earthwork, no drawn area and nobody on the ordered unit's own side; an enemy and a civilian stay.
    /// 🔴 Red-proof: drop the <c>targets</c> preset from the list and every one of them is offered.</summary>
    [Fact]
    public void CE6592_AnAttackTargetList_OffersNoEarthwork_NoDrawnArea_AndNobodyOnTheOrderedSide()
    {
        _world.RegisterComponent<EntityInfo>();
        _world.RegisterComponent<NetworkIdentity>();
        _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainFeature>();
        _world.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>();
        Entity Put(string name, int net, Fdp.Core.ForceId side)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
            _world.AddComponent(e, new NetworkIdentity(net));
            return e;
        }
        Put("Tank", 1, Fdp.Core.ForceId.Friend);
        Put("Tank gunner", 2, Fdp.Core.ForceId.Friend);
        Put("Enemy", 3, Fdp.Core.ForceId.Hostile);
        Put("Civilian", 4, Fdp.Core.ForceId.Neutral);
        _world.AddComponent(Put("Foxhole", 5, Fdp.Core.ForceId.Neutral), new Fdp.Toolkit.Terrain.TerrainFeature());
        _world.AddComponent(Put("Area", 6, Fdp.Core.ForceId.Neutral), new Fdp.Toolkit.Perception.MapGraphic());

        var names = Hrot.Presentation.Orders.EntityListSource
            .Entries(_world, new[] { "targets" }, new HashSet<int> { 1 }).Select(e => e.Name).ToArray();

        Assert.Equal(new[] { "Civilian", "Enemy" }, names);
    }
}
