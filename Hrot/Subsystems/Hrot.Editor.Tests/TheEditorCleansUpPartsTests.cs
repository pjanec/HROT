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
}
