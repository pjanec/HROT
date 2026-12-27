using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Hrot.Core;
using Hrot.Presentation.Forms;
using Fdp.Presentation.Forms;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>
/// ⭐⭐ <c>CE-18022</c> (R-4440, D-1 option A) — <i>Crew &amp; cargo ▸ Seats ▸ Put aboard…</i> on a UNIT puts its MEN aboard, never the unit entity.
/// ⛔ Before: the squad entity itself went into the carrier's <see cref="PassengerBuffer"/> and saved, so at run time the men stayed on the ground and
/// walked to the objective — the squad rode on paper only (tut-8a: 118.5 s on foot, the APC at the drop at 6.6 s). ⭐ R-272: <i>"a unit never boards — its soldiers do"</i>.
/// 🔴 Red-proof: drop the unit arm of <c>HrotForms.PutAboard</c> ⇒ ① fails (the squad is aboard, its men are not) and ② fails (no refusal, the squad embarks).
/// ⚠ These drive the REAL form delegate (<see cref="HrotForms.CrewAndCargo"/>'s Seats list) and the REAL applier (<see cref="EmbarkationSystem"/>) — no stand-in.
/// </summary>
public sealed class PutASquadAboardTests : IDisposable
{
    private readonly EntityRepository _world = new();
    private readonly EmbarkationSystem _system = new();

    public PutASquadAboardTests()
    {
        _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<ActorCapabilityState>();
        _world.RegisterComponent<PassengerBuffer>();
        _world.RegisterComponent<CarrierSeats>();
        _world.RegisterComponent<IsEmbarkedTag>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        // ⭐ the same registration set the feature's own suite uses (Fdp.Toolkits.Tests EmbarkationTests) — the applier reads these
        _world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
        _world.RegisterComponent<CarrierStations>();
        _world.RegisterComponent<OpenPassengerCabin>();
        _world.RegisterComponent<PersonCarrier>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        _world.RegisterEvent<EjectPassengersCommand>();
        _world.RegisterEvent<EmbarkEntityCommand>();
        _world.RegisterEvent<DisembarkEntityCommand>();
    }

    public void Dispose() => _world.Dispose();

    private Entity Carrier(int seats)
    {
        var v = _world.CreateEntity();
        _world.AddComponent(v, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        _world.AddComponent(v, new PassengerBuffer());
        _world.AddComponent(v, new CarrierSeats { SeatCount = (byte)seats });
        return v;
    }

    private Entity Man()
    {
        var s = _world.CreateEntity();
        _world.AddComponent(s, new SimTransform { Position = new Vector3(5, 0, 0), Rotation = Quaternion.Identity });
        _world.AddComponent(s, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
        return s;
    }

    /// <summary>A body-less commander with a roster of <paramref name="n"/> men — what the ORBAT calls a squad.</summary>
    private (Entity Squad, Entity[] Men) Squad(int n)
    {
        var squad = _world.CreateEntity();
        _world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitEntity());
        var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
        var men = new Entity[n];
        for (int i = 0; i < n; i++) { men[i] = Man(); roster.SubordinateEntities[i] = men[i]; }
        roster.Count = n;
        _world.AddComponent(squad, roster);
        return (squad, men);
    }

    private static string? PutAboard(EntityRepository w, Entity vehicle, Entity who)
        => HrotForms.CrewAndCargo.Lists[0].Add!(w, vehicle, who);

    /// <summary>⭐ CE-15032 (found walking tutorial T83) — an empty driver's seat has its own line, and the man put there sits at the wheel; then the line is gone. A plain <i>Put aboard…</i>
    /// never takes it. 🔴 Red-proof: EmbarkOrders drops the role ⇒ he is a passenger (seat 1) ⇒ red.</summary>
    [Fact]
    public void CE15032_AManIsPutAtTheWheel()
    {
        var bus = Carrier(4);
        _world.GetComponentRW<CarrierSeats>(bus).Roles[0] = SeatRole.Driver;
        var line = HrotForms.CrewAndCargo.Lists.Single(l => l.Label == "Driver's seat");
        var passenger = Man(); var driver = Man();
        Assert.True(line.Has!(_world, bus));
        Assert.False(HrotForms.CrewAndCargo.Lists.Single(l => l.Label == "Gunner's seat").Has!(_world, bus));   // a bus has none
        Assert.Null(PutAboard(_world, bus, passenger)); _world.Bus.SwapBuffers(); _system.Execute(_world, 0f);
        Assert.Null(line.Add!(_world, bus, driver)); _world.Bus.SwapBuffers(); _system.Execute(_world, 0f);
        Assert.Equal(driver, _world.GetComponentRO<PassengerBuffer>(bus).Passengers[0]);
        Assert.NotEqual(passenger, _world.GetComponentRO<PassengerBuffer>(bus).Passengers[0]);
        Assert.False(line.Has!(_world, bus));
    }

    private bool Aboard(Entity carrier, Entity who)
    {
        ref readonly var buf = ref _world.GetComponentRO<PassengerBuffer>(carrier);
        for (int i = 0; i < PassengerBuffer.Capacity; i++) if (buf.Passengers[i] == who) return true;
        return false;
    }

    private int AboardCount(Entity carrier)
    {
        ref readonly var buf = ref _world.GetComponentRO<PassengerBuffer>(carrier);
        int n = 0;
        for (int i = 0; i < PassengerBuffer.Capacity; i++) if (!buf.Passengers[i].IsNull) n++;
        return n;
    }

    private void Settle() { _world.Bus.SwapBuffers(); _system.Execute(_world, 0f); }

    /// <summary>⭐ CE-18042 (found walking tutorial T37) — a motorcycle (rider's seat, pillion's seat, cargo station): <i>Put aboard…</i> seats two men, the first behind and the second as the RIDER
    /// (a crew seat is asked for by its role), counts the men's seats only, and refuses the third in words. 🔴 Red-proof: the crew pass left out of <c>FreeSeatRoles</c> ⇒ red (as shipped).</summary>
    [Fact]
    public void CE18042_PutAboard_FillsTheCrewSeatToo_AndSaysWhenThereIsNoSeat()
    {
        var bike = Carrier(3);
        ref var seats = ref _world.GetComponentRW<CarrierSeats>(bike);
        seats.Roles[0] = SeatRole.Driver; seats.Roles[1] = SeatRole.Passenger; seats.Roles[2] = SeatRole.Station;
        Entity a = Man(), b = Man(), c = Man();
        var list = HrotForms.CrewAndCargo.Lists[0];
        Assert.Equal("2 seats free", list.Footer!(_world, bike));
        Assert.Null(PutAboard(_world, bike, a)); Settle();
        Assert.Equal(a, _world.GetComponentRO<PassengerBuffer>(bike).Passengers[1]);
        Assert.Null(PutAboard(_world, bike, b)); Settle();
        Assert.Equal(b, _world.GetComponentRO<PassengerBuffer>(bike).Passengers[0]);
        Assert.Equal("no seat free", PutAboard(_world, bike, c));
        Assert.Equal(2, AboardCount(bike));
    }

    [Fact]
    public void CE18022_PutAboardOnASquad_PutsItsMENAboard_NeverTheSquadEntity()
    {
        var apc = Carrier(seats: 8);
        var (squad, men) = Squad(3);

        Assert.Null(PutAboard(_world, apc, squad));       // accepted, no refusal
        _world.Bus.SwapBuffers();   // ⚠ the bus is double-buffered — a published command is readable only after the swap (TODO.md:193)
        _system.Execute(_world, 0f);

        foreach (var man in men) Assert.True(Aboard(apc, man), "a man of the squad is not aboard");
        Assert.False(Aboard(apc, squad));                  // R-272 — the unit itself never boards
        Assert.Equal(3, AboardCount(apc));
    }

    [Fact]
    public void CE18022_WhenTheSeatsAreTooFew_ItRefusesWithTheCount_AndEmbarksNOBODY()
    {
        var jeep = Carrier(seats: 2);
        var (squad, men) = Squad(3);

        string? refusal = PutAboard(_world, jeep, squad);
        _world.Bus.SwapBuffers();   // ⚠ the bus is double-buffered — a published command is readable only after the swap (TODO.md:193)
        _system.Execute(_world, 0f);

        Assert.Equal("3 men, 2 free seats", refusal);
        Assert.Equal(0, AboardCount(jeep));                // never a silent partial embark
        foreach (var man in men) Assert.False(Aboard(jeep, man));
        Assert.False(Aboard(jeep, squad));
    }

    [Fact]
    public void CE18022_TakeOffOnTheSquad_TakesItsMenOff()
    {
        var apc = Carrier(seats: 8);
        var (squad, men) = Squad(3);
        Assert.Null(PutAboard(_world, apc, squad));
        _world.Bus.SwapBuffers();   // ⚠ the bus is double-buffered — a published command is readable only after the swap (TODO.md:193)
        _system.Execute(_world, 0f);
        Assert.Equal(3, AboardCount(apc));

        HrotForms.CrewAndCargo.Lists[0].Remove!(_world, new FormListItem("", default, squad));
        _world.Bus.SwapBuffers();   // ⚠ the bus is double-buffered — a published command is readable only after the swap (TODO.md:193)
        _system.Execute(_world, 0f);

        Assert.Equal(0, AboardCount(apc));
        foreach (var man in men) Assert.False(Aboard(apc, man));
    }
}
