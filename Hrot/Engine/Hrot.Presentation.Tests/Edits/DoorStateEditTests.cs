using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Terrain;
using Hrot.Common.Actions;
using Hrot.Common.Constants;
using Hrot.Common.Editing;
using Hrot.Map.Common;
using Hrot.Presentation.Forms;
using Hrot.Presentation.Edits;
using Fdp.Toolkit.Replay;
using Xunit;

namespace Hrot.ScenarioEditor.Tests.Edits;

/// <summary>
/// ⭐ <c>CE-6641</c> (📄 docs/DESIGN_Building_Interiors.md §3j "5f"; mockup docs/UX/door-state-visual.svg) — the scenario AUTHOR sets a door's state: ONE edit
/// (<see cref="DoorEdits.Set"/> → <c>Edits.Submit</c> of the <c>Door.State</c> attribute) written by the door's owner at once in a PAUSED world (no tick), one undo step,
/// and written by a save into <c>TerrainObjects</c>; the door's map menu offers only the rows that change it and runs on every host; the Details Door tab reads it.
/// </summary>
public sealed class DoorStateEditTests
{
    private const string Key = "bt-range/CQB House/back";

    private sealed class Rig : System.IDisposable
    {
        public readonly EntityRepository World = new();
        public readonly EditHistory History = new();
        public readonly Entity Door;

        public Rig()
        {
            HrotSharedComponentRegistry.RegisterAll(World);
            if (!World.IsComponentTypeRegistered<DoorState>()) World.RegisterComponent<DoorState>();
            Door = World.CreateEntity();
            World.AddComponent(Door, new DoorState { State = TerrainDoorState.Closed });
            World.SetManagedComponent(Door, new TerrainObjectKey { Key = Key });
            World.AddComponent(Door, new SimTransform { Position = new Vector3(60f, 105f, 0f) });
            World.AddComponent(Door, new NetworkIdentity { Value = 1207 });
            // the OWNER's claim — what OwnershipApplier / OwnershipRecomputeSystem set from the descriptor map once dt 120 ↔ DoorState is paired (D5,
            // EntityDoorStateEgressTranslator.TargetComponentIds); measured: without that pairing no node ever claims DoorState and the write is only Requested
            World.SetAuthority<DoorState>(Door, true);
            World.Tick();
            EditSteps.Install(World, new WorldUndoRecorder(History, new WorldSnapshotRing(), () => true, () => 0));
        }

        public TerrainDoorState State => World.GetComponentRO<DoorState>(Door).State;
        public void Dispose() => World.Dispose();
    }

    /// <summary>
    /// The write lands in a PAUSED world (no tick between the edit and the read — the actor's <c>DoorCommandSystem</c> would never run), is Applied on this node,
    /// is ONE undo step named after the action, and undo / redo restore it. 🔴 Red-proof (compiles): the binary handler's assignment dropped
    /// (<c>FormAttributeInstaller</c>, CE-6641) ⇒ the door stays Closed ⇒ red.
    /// </summary>
    [Fact]
    public void CE6641_ADoorsState_IsWrittenInAPausedWorld_AsOneUndoStep()
    {
        using var rig = new Rig();
        var ticket = DoorEdits.Set(rig.World, rig.Door, TerrainDoorState.Locked);

        Assert.NotNull(ticket);
        Assert.True(EditOutcomeLog.Of(rig.World).TryGet(ticket!.Value.RequestId, out var outcome));
        Assert.True(EditStatus.Applied == outcome.Status, outcome.Status + ": " + outcome.Reason + " route " + ticket.Value.Route);
        Assert.Equal(TerrainDoorState.Locked, rig.State);
        Assert.Equal(1, rig.History.Count);
        Assert.Equal("Lock the door", rig.History.UndoLabel);

        Assert.True(rig.History.Undo());
        Assert.Equal(TerrainDoorState.Closed, rig.State);
        Assert.Equal(Key, rig.World.GetComponent<TerrainObjectKey>(rig.Door).Key);   // CE-3439: the undo keeps the door a door
        Assert.True(rig.History.Redo());
        Assert.Equal(TerrainDoorState.Locked, rig.State);

        Assert.Null(DoorEdits.Set(rig.World, rig.World.CreateEntity(), TerrainDoorState.Open));   // not a door: nothing sent
    }

    /// <summary>A save writes the authored state into <c>TerrainObjects</c>, and the load's reader gives it back (5e's half, from the editor's write).</summary>
    [Fact]
    public void CE6641_TheSavedSection_CarriesTheAuthoredState_AndReadsBack()
    {
        using var rig = new Rig();
        DoorEdits.Set(rig.World, rig.Door, TerrainDoorState.Locked);
        var section = TerrainObjectsSection.Write(rig.World)!;
        Assert.Equal("Locked", section[Key]!["door"]!.GetValue<string>());
        var dom = new System.Text.Json.Nodes.JsonObject { ["TerrainObjects"] = System.Text.Json.Nodes.JsonNode.Parse(section.ToJsonString()) };
        Assert.Equal(TerrainDoorState.Locked, TerrainObjectsSection.ReadDoors(dom)[Key]);
    }

    /// <summary>
    /// The door's menu (Edit): only the rows that CHANGE it — a locked door offers Open · Unlock · Break, a closed one Open · Lock · Break, an open one Close · Lock ·
    /// Break, a destroyed one Open · Close · Lock; never in Live (an actor opens a door there). The shared host actions run each row (every host).
    /// 🔴 Red-proof (compiles): <c>ContextFor</c> without the door test ⇒ the door is a Unit target ⇒ no door row ⇒ red.
    /// </summary>
    [Fact]
    public void CE6641_TheDoorsMenu_OffersTheRowsThatChangeIt_AndEveryHostRunsThem()
    {
        using var rig = new Rig();
        string Menu(TerrainDoorState s, EditingMode mode)
        {
            rig.World.GetComponentRW<DoorState>(rig.Door).State = s;
            var ctx = MapMenuActions.ContextFor(rig.World, rig.Door);
            Assert.Equal(ActionTarget.Door, ctx.Target);
            return MenuComposer.Json(ctx with { Mode = mode });
        }
        static string Row(int id) => "\"id\":" + id + ",";
        var locked = Menu(TerrainDoorState.Locked, EditingMode.Edit);
        Assert.Contains(Row(GlobalActionIds.DoorOpen), locked); Assert.Contains(Row(GlobalActionIds.DoorUnlock), locked); Assert.Contains(Row(GlobalActionIds.DoorBreak), locked);
        Assert.DoesNotContain(Row(GlobalActionIds.DoorLock), locked); Assert.DoesNotContain(Row(GlobalActionIds.DoorClose), locked);
        var closed = Menu(TerrainDoorState.Closed, EditingMode.Edit);
        Assert.Contains(Row(GlobalActionIds.DoorLock), closed); Assert.DoesNotContain(Row(GlobalActionIds.DoorClose), closed); Assert.DoesNotContain(Row(GlobalActionIds.DoorUnlock), closed);
        var open = Menu(TerrainDoorState.Open, EditingMode.Edit);
        Assert.Contains(Row(GlobalActionIds.DoorClose), open); Assert.DoesNotContain(Row(GlobalActionIds.DoorOpen), open);
        var broken = Menu(TerrainDoorState.Destroyed, EditingMode.Edit);
        Assert.Contains(Row(GlobalActionIds.DoorClose), broken); Assert.DoesNotContain(Row(GlobalActionIds.DoorBreak), broken);
        Assert.DoesNotContain(Row(GlobalActionIds.DoorOpen), Menu(TerrainDoorState.Closed, EditingMode.Live));
        Assert.Contains("\"icon\":\"door/lock\"", closed);

        var host = Hrot.ScenarioEditor.Map.SharedHostActions.Create();
        rig.World.GetComponentRW<DoorState>(rig.Door).State = TerrainDoorState.Closed;
        Assert.True(host.Actions.TryGetHandler(GlobalActionIds.DoorLock, out var lockIt));
        lockIt(rig.World, rig.Door);
        Assert.Equal(TerrainDoorState.Locked, rig.State);
        Assert.True(host.Actions.TryGetHandler(GlobalActionIds.DoorUnlock, out var unlock));
        unlock(rig.World, rig.Door);
        Assert.Equal(TerrainDoorState.Closed, rig.State);
        Assert.Equal("Unlock the door", rig.History.UndoLabel);
    }

    /// <summary>The Details Door tab is offered for a door (and nothing else) and its State row reads the door's state through the ONE attribute reader; the row
    /// names the vocabulary's attribute. 🔴 Red-proof (compiles): the reader row dropped (<c>AttributeReaders</c>) ⇒ the row reads nothing ⇒ red.</summary>
    [Fact]
    public void CE6641_TheDoorTab_IsOfferedForADoor_AndReadsItsState()
    {
        using var rig = new Rig();
        HrotForms.EnsureRegistered();
        rig.World.GetComponentRW<DoorState>(rig.Door).State = TerrainDoorState.Locked;
        Assert.True(DoorEdits.Decl.OffersFor(rig.World, rig.Door));
        var unit = rig.World.CreateEntity();
        rig.World.AddComponent(unit, new EntityInfo { Name = new FixedString64("Rifleman") });
        Assert.False(DoorEdits.Decl.OffersFor(rig.World, unit));
        Assert.Equal("CQB House · back", DoorEdits.KeyText(rig.World, rig.Door).ToString());
        var state = DoorEdits.Decl.Fields[1];
        Assert.NotNull(state.Definition);
        Assert.True(state.TryReadNumber(rig.World, rig.Door, out double v));
        Assert.Equal(2.0, v);
    }
}
