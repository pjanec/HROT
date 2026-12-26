using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Xunit;

namespace Fdp.Toolkits.Tests.Replication.Edits;

/// <summary>⭐ CE-6592 — a rename carries to the members still named after the unit and to the playable slot (<see cref="RenameFollow"/>, inside <see cref="Edits.Submit"/>).</summary>
public sealed class RenameFollowTests
{
    private static EntityRepository World()
    {
        ComponentTypeRegistry.Clear();   // a test double reuses the Playable component id (PredicateCompilerLevelTests.LvlTag)
        var repo = new EntityRepository();
        repo.RegisterComponent<EntityInfo>();
        repo.RegisterComponent<UnitRoster>();
        repo.RegisterComponent<Hrot.Common.Playable>();
        repo.RegisterComponent<NetworkIdentity>();
        return repo;
    }

    private static Entity Unit(EntityRepository repo, int netId, string name, string? slot = null)
    {
        var e = repo.CreateEntity();
        repo.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        repo.AddComponent(e, new NetworkIdentity { Value = netId });
        repo.SetAuthority<EntityInfo>(e, true);
        if (slot != null)
        {
            repo.AddComponent(e, new Hrot.Common.Playable { SlotName = new FixedString32(slot) });
            repo.SetAuthority<Hrot.Common.Playable>(e, true);
        }
        return e;
    }

    private static string Name(EntityRepository repo, Entity e) => repo.GetComponentRO<EntityInfo>(e).Name.ToString();
    private static string Slot(EntityRepository repo, Entity e) => repo.GetComponentRO<Hrot.Common.Playable>(e).SlotName.ToString();

    private static void Rename(EntityRepository repo, Entity e, string name) => Fdp.Toolkit.Replication.Edits.Edits.Submit(repo, EditOp.Write(e,
        new[] { new EntityAttributeChange { AttributeId = AttributeIds.Name, Value = AttributeValue.FromString(name) } }, "rename"));

    /// <summary>✅ Red-proof: RenameFollow.Apply not called from Edits.Route ⇒ the members keep the old name.</summary>
    [Fact]
    public void RenamingAUnit_RenamesTheMembersStillNamedAfterIt_AndKeepsTheOthers()
    {
        using var repo = World();
        var platoon = Unit(repo, 1, "Platoon 1");
        var squad = Unit(repo, 2, "Platoon 1 Squad 1");
        var man = Unit(repo, 3, "Platoon 1 Squad 1 Leader", slot: "Platoon 1 Squad 1 Leader");
        var typed = Unit(repo, 4, "Bob");
        var other = Unit(repo, 5, "Platoon 10 Leader");   // not named after "Platoon 1": no space after the prefix
        var roster = new UnitRoster();
        UnitRoster.Add(ref roster, squad);
        UnitRoster.Add(ref roster, typed);
        UnitRoster.Add(ref roster, other);
        repo.AddComponent(platoon, roster);
        var men = new UnitRoster();
        UnitRoster.Add(ref men, man);
        repo.AddComponent(squad, men);

        Rename(repo, platoon, "Red");

        Assert.Equal("Red", Name(repo, platoon));
        Assert.Equal("Red Squad 1", Name(repo, squad));
        Assert.Equal("Red Squad 1 Leader", Name(repo, man));
        Assert.Equal("Red Squad 1 Leader", Slot(repo, man));
        Assert.Equal("Bob", Name(repo, typed));
        Assert.Equal("Platoon 10 Leader", Name(repo, other));
    }

    /// <summary>✅ Red-proof: the slot follow removed ⇒ the slot keeps the old name.</summary>
    [Fact]
    public void RenamingAMan_RenamesHisSlot_UnlessTheSlotWasTypedByHand()
    {
        using var repo = World();
        var born = Unit(repo, 1, "Rifleman 1", slot: "Rifleman 1");
        var named = Unit(repo, 2, "Rifleman 2", slot: "Point man");

        Rename(repo, born, "Jan");
        Rename(repo, named, "Eva");

        Assert.Equal("Jan", Slot(repo, born));
        Assert.Equal("Point man", Slot(repo, named));
    }
}
