using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Runner;
using Hrot.Editor;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐⭐ CE-4982 — on the EDITOR a part (<see cref="PartMetadata"/>: a weapon mount, an EQS sensor) dies with its parent. 📐 Found live: a platoon
/// deleted "with its men" left its 93 parts for the session, because the cleanup was registered by the NED replication module only and the
/// offline editor composes none. Asserted on the CONSTRUCTED editor (the silent-default rule), so a host that loses the registration goes red.
/// 🔴 Red-proof: drop <c>kernel.RegisterGlobalSystem(PartCleanupSystem)</c> in <c>EntityCreation.RegisterOn</c> ⇒ the part stays alive ⇒ red.
/// </summary>
public sealed class TheEditorCleansUpPartsTests
{
    [Fact(Timeout = 60_000)]
    public void CE4982_APartDies_WithItsParent_OnTheEditor()
    {
        var editor = new EditorSubsystem();
        editor.Initialize(new SubsystemConfig { Headless = true });
        try
        {
            var w = editor.NodeForTest!.World;
            var parent = w.CreateEntity();
            var part = w.CreateEntity();
            w.AddComponent(part, new PartMetadata { ParentEntity = parent, InstanceId = 1 });
            editor.Update(0.016f);
            Assert.True(w.IsAlive(part), "a part of a live parent stays");

            w.DestroyEntity(parent);
            for (int frame = 0; frame < 3 && w.IsAlive(part); frame++) editor.Update(0.016f);

            Assert.False(w.IsAlive(part), "the part must die with its parent");
        }
        finally
        {
            editor.Shutdown();
        }
    }

    /// <summary>
    /// ⭐⭐ CE-6690 — a shut-down editor takes its world's undo recorder with it. 📐 Measured: the entry, reached through a disposed snapshot a thread's pool slot still held, kept every
    /// editor of a test run (229 MB each) until the kernel's OOM killer took the test host. 🔴 Red-proof (compiles): drop <c>EditSteps.Uninstall</c> from <c>EditorSubsystem.Shutdown</c> ⇒ red.
    /// </summary>
    [Fact(Timeout = 120_000)]
    public void CE6690_Shutdown_TakesTheWorldsUndoRecorderAway()
    {
        var editor = new EditorSubsystem();
        editor.Initialize(new SubsystemConfig { Headless = true });
        for (int i = 0; i < 10; i++) editor.Update(0.016f);
        var world = editor.NodeForTest!.World;
        Assert.NotNull(Fdp.Toolkit.Replication.Edits.EditSteps.Of(world));   // the editor installed it
        editor.Shutdown();
        Assert.Null(Fdp.Toolkit.Replication.Edits.EditSteps.Of(world));
    }
}
