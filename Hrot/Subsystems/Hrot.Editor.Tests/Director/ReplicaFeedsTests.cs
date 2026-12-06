using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Editor.Director;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ FS-G6 (DESIGN_Scenario_Regression §14 FR-1 / FR-2) — the fake replica: the <c>replica</c> do-row feeds the device a replica serves through a Replica-source
/// <see cref="DeviceInputEncoder"/>; the device's <see cref="DeviceInputBinding"/> reads Replica and a dropped feed goes <i>no signal</i>. The rig is the device-tick rig of
/// <c>DeviceInputBindingTests</c> (its merge clock is injected here; in a run it is wall time — <see cref="ReplicaFeeds"/>' remark).
/// </summary>
public sealed class ReplicaFeedsTests
{
    private static readonly StationId Five = (StationId)5;

    private static readonly DeviceDefDto Type = new()
    {
        Behavior = "x",
        Elements = { new DeviceElementDto { Name = "Trigger", Kind = DeviceElementKind.Button }, new DeviceElementDto { Name = "Throttle", Kind = DeviceElementKind.Axis } },
    };

    private sealed class Rig : IDisposable
    {
        public readonly EntityRepository W = new();
        public readonly DeviceTickSystem Tick;
        public readonly Entity D;
        public readonly ReplicaFeeds Feeds;
        public double Now;
        /// <summary>⭐ CE-4730 — what the station side has heard (the rig's clock, the real window).</summary>
        public readonly Hrot.Training.ReplicaSightings Heard;

        public Rig()
        {
            Hrot.SimHost.SimHostComponentRegistry.RegisterAll(W);
            Hrot.SimHost.CognitiveComponentRegistry.RegisterAll(W);
            Fdp.Toolkit.Blueprints.Partitioning.BlueprintTierTable.RegisterAll(W);
            if (!W.Bus.IsRegistered<DeviceInputEvent>()) W.Bus.Register<DeviceInputEvent>();
            var registry = new BehaviorRegistry();
            Tick = new DeviceTickSystem(registry, new BehaviorIngressSystem(registry));
            Tick.Merge.Clock = () => Now;
            var man = W.CreateEntity();
            W.AddComponent(man, new PersonCarrier());
            W.AddComponent(man, new PassengerBuffer());
            W.AddComponent(man, new PossessedBy { StationNodeId = Five, Mode = PossessionMode.Fps, Epoch = 1 });
            D = W.CreateEntity();
            W.AddComponent(D, new BehaviorState());
            W.AddComponent(D, new DeviceInfo { DeviceType = 77 });
            W.AddComponent(D, new ReplicaOf { ReplicaId = new FixedString32("R-0417") });
            W.SetAuthority<BehaviorState>(D, true);
            W.GetComponentRW<PassengerBuffer>(man).Passengers[3] = D;
            W.AddComponent(D, new IsEmbarkedTag { VehicleEntity = man, Seat = 3 });
            Tick.Execute(W, 0f);   // the walk writes the Operated row
            Heard = new Hrot.Training.ReplicaSightings(() => Now, DeviceInputMerge.SignalSeconds);
            Feeds = new ReplicaFeeds(() => W, (_, _) => Type, sightings: () => Heard);
        }

        public string? Row(ReplicaAction a) { var why = Feeds.Apply(a, Now); if (Feeds.EncoderOf(a.Id) is { } e) e.Clock = () => Now; return why; }
        public void Frame() { Feeds.Frame(Now); W.Bus.SwapBuffers(); Tick.Execute(W, 0f); }
        public DeviceInputBinding Binding => W.GetComponentRO<DeviceInputBinding>(D);
        public void Dispose() => W.Dispose();
    }

    /// <summary>The row's press and axis reach the device through a REPLICA source: <c>DeviceInputBinding.Source</c> reads Replica with a signal, the press counted, the axis held for <c>for</c> s.
    /// 🔴 Red-proof (compiles): the feed's encoder built with <c>DeviceInputSource.Virtual</c> ⇒ the binding reads Virtual and no signal ⇒ red.</summary>
    [Fact]
    public void ReplicaRow_DrivesTheDeviceAsReplica()
    {
        using var r = new Rig();
        Assert.Null(r.Row(new ReplicaAction { Id = "R-0417", Press = new[] { "Trigger" }, Axes = new[] { ("Throttle", 0.6f) }, For = 3 }));
        r.Frame();
        Assert.Equal(DeviceInputSource.Replica, r.Binding.Source);
        Assert.Equal(1, r.Binding.Heard); Assert.False(r.Binding.NoSignal);
        Assert.Equal("R-0417", r.Binding.ReplicaId.ToString());
        var input = r.W.GetComponentRO<DeviceInput>(r.D);
        Assert.Equal(1, (int)input.Control.Presses[0]);                         // the press, by the element's NAME through the device type
        Assert.Equal(0.6f, input.Control.Axes[0], 3);               // the axis, by NAME
        r.Now = 3.5; r.Frame();                                     // the `for` is over: the axis goes back to 0, still heard
        Assert.Equal(0f, r.W.GetComponentRO<DeviceInput>(r.D).Control.Axes[0], 3);
        Assert.False(r.Binding.NoSignal);

        Assert.Contains("no element 'Nope'", r.Row(new ReplicaAction { Id = "R-0417", Press = new[] { "Nope" } }));
        Assert.Contains("is an axis", r.Row(new ReplicaAction { Id = "R-0417", Press = new[] { "Throttle" } }));
        Assert.Contains("no device serves replica 'R-9'", r.Row(new ReplicaAction { Id = "R-9", Press = new[] { "Trigger" } }));
    }

    /// <summary>
    /// ⭐⭐ CE-4730 (stations §23 RS-2, E-28) — what the station HEARS: a <c>heartbeat</c> row feeds BEFORE any device serves the replica (R-0500 has none), and every frame marks it heard on the feed's
    /// clock; a press on a device-less replica is still refused; a feed that drops goes unheard after <see cref="DeviceInputMerge.SignalSeconds"/>; a replica with a device is heard on its flush too.
    /// 🔴 Red-proof: the <c>Heard</c> mark dropped from <c>Frame</c> ⇒ the device-less replica is never seen ⇒ red.
    /// </summary>
    [Fact]
    public void ReplicaRow_Heartbeat_FeedsBeforeADeviceExists_AndTheStationHearsIt()
    {
        using var r = new Rig();
        Assert.False(r.Heard.Seen("R-0500", r.Now));
        Assert.Null(r.Row(new ReplicaAction { Id = "R-0500", Heartbeat = true }));
        Assert.False(r.Heard.Seen("R-0500", r.Now));                              // the row alone is not a frame: the flush hears it
        r.Frame();
        Assert.True(r.Heard.Seen("R-0500", r.Now));
        Assert.Contains("no device serves replica 'R-0500'", r.Row(new ReplicaAction { Id = "R-0500", Press = new[] { "Trigger" } }));   // an input still needs a device

        Assert.False(r.Heard.Seen("R-0417", r.Now));
        r.Row(new ReplicaAction { Id = "R-0417", Axes = new[] { ("Throttle", 0.5f) } });
        r.Frame();
        Assert.True(r.Heard.Seen("R-0417", r.Now));                               // a replica WITH a device is heard on its flush

        Assert.Null(r.Row(new ReplicaAction { Id = "R-0500", Drop = true }));
        double dropped = r.Now;
        r.Now = dropped + DeviceInputMerge.SignalSeconds - 0.5; r.Frame();
        Assert.True(r.Heard.Seen("R-0500", r.Now));                               // inside the window
        r.Now = dropped + DeviceInputMerge.SignalSeconds + 0.2; r.Frame();
        Assert.False(r.Heard.Seen("R-0500", r.Now));                              // silent past it
        Assert.Null(r.Row(new ReplicaAction { Id = "R-0500", Heartbeat = true, Drop = false }));
        r.Frame();
        Assert.True(r.Heard.Seen("R-0500", r.Now));                               // and heard again once it resumes
    }

    /// <summary><c>drop: true</c> stops flushing (no zero frame): the replica is not heard for <see cref="DeviceInputMerge.SignalSeconds"/> ⇒ NoSignal; <c>drop: false</c> + an input brings it back.
    /// 🔴 Red-proof (compiles): a drop that keeps flushing ⇒ the quiet feed's heal keeps the signal ⇒ red.</summary>
    [Fact]
    public void ReplicaRow_Drop_GoesNoSignal()
    {
        using var r = new Rig();
        r.Row(new ReplicaAction { Id = "R-0417", Axes = new[] { ("Throttle", 0.5f) } });
        r.Frame();
        Assert.False(r.Binding.NoSignal);
        for (int i = 1; i <= 6; i++) { r.Now = i * 0.7; r.Frame(); Assert.False(r.Binding.NoSignal); }   // quiet but live: the heal keeps it heard

        long sent = r.Feeds.EncoderOf("R-0417")!.Sent;
        Assert.Null(r.Row(new ReplicaAction { Id = "R-0417", Drop = true }));
        double dropped = r.Now;
        r.Now = dropped + DeviceInputMerge.SignalSeconds - 0.5; r.Frame();
        Assert.False(r.Binding.NoSignal);                           // not yet: the window is two heals
        r.Now = dropped + DeviceInputMerge.SignalSeconds + 0.2; r.Frame();
        Assert.True(r.Binding.NoSignal);                            // silence ⇒ NoSignal …
        Assert.Equal(sent, r.Feeds.EncoderOf("R-0417")!.Sent);      // … and nothing was sent meanwhile (no zero frame)

        Assert.Null(r.Row(new ReplicaAction { Id = "R-0417", Drop = false, Axes = new[] { ("Throttle", -0.5f) } }));
        r.Now += 0.1; r.Frame();
        Assert.False(r.Binding.NoSignal); Assert.Equal(DeviceInputSource.Replica, r.Binding.Source);
    }
}
