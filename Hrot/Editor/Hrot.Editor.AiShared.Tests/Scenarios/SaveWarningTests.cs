using System;
using System.IO;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Scenario;
using Hrot.Editor.AiShared.Scenarios;
using Hrot.ScenarioEditor.Services;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Scenarios;

/// <summary>⭐ <c>CE-6668</c> (R-1071) — a Save with a half-built rule still goes out, and the status bar says so once.</summary>
public sealed class SaveWarningTests
{
    /// <summary>🔴 Red-proof: the section not subscribing <c>Saved</c> ⇒ no text ⇒ red.</summary>
    [Fact]
    public void CE6668_ASaveWithAHalfBuiltRule_Writes_AndWarns_UntilASaveWithout()
    {
        var bus = new FdpEventBus();
        var world = new EntityRepository();
        world.RegisterManagedComponent<UnitIntent>();
        var view = new ClusterView(bus);
        var session = new EditorScenarioSession(new ScenarioFileService(new ScenarioSerializerBuilder("Hrot.Scenario").Build()), bus, () => view, world,
                                                () => Path.Combine(Path.GetTempPath(), "hrot-scnroot-should-not-be-written"));
        var section = new SaveWarningStatusBarSection(session, world, new BehaviorRegistry());
        session.LoadScenario("half-built");
        var rule = world.CreateEntity();
        world.SetManagedComponent(rule, new UnitIntent { Behavior = new IntentSlot { Name = "NoSuchBehaviour" } });
        Assert.Null(section.TextNow());

        bus.SwapBuffers();
        session.SaveCurrent();
        bus.SwapBuffers();
        Assert.Contains(bus.ReadManaged<ExecuteStorageOpIntent>().ToArray(), i => i.ScenarioName == "half-built");
        Assert.Equal("1 rule is incomplete — it will not run", section.TextNow());

        world.SetManagedComponent(rule, new UnitIntent());
        session.SaveCurrent();
        Assert.Null(section.TextNow());
        Assert.Equal("3 rules are incomplete — they will not run", SaveWarningStatusBarSection.TextFor(3));
    }
}
