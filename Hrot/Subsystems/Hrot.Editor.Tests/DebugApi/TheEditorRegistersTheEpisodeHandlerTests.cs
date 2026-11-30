using System;
using System.IO;
using System.Linq;
using Fdp.Toolkit.Orchestration.Handlers;
using Hrot.CGF.Orchestration.Handlers;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-4764 (DESIGN_Training_Data_And_Rules §40 EP-10) — the editor and the CGF node register the SAME episode handler, built by ONE factory. Asserted on the CONSTRUCTED editor (a real headless one: its slave
/// holds exactly one <see cref="CgfEpisodeLoadHandler"/> and not the default <see cref="ReferenceEpisodeLoadHandler"/>) and, for the CGF node — which cannot stand up without most of an application — on the
/// sources: both bootstrappers call <c>EpisodeHandlers.For</c> and neither builds the handler by hand.
/// 🔴 Red-proof (compiles): the editor passing an empty handler list again ⇒ the first assertion fails.
/// </summary>
[Collection(TrainingEditorCollection.Name)]
public sealed class TheEditorRegistersTheEpisodeHandlerTests
{
    [Fact(Timeout = 180_000)]
    public void EditorAndCgf_RegisterTheSameEpisodeHandler()
    {
        using (var e = new TrainingHttpEditor(on: false))
        {
            var handlers = e.Editor.NodeForTest!.ClusterSlave.RegisteredHandlers;
            var episode = Assert.Single(handlers.OfType<CgfEpisodeLoadHandler>());                    // the editor HAS one (it spawned nothing before) …
            Assert.Empty(handlers.OfType<ReferenceEpisodeLoadHandler>());                              // … and not the default beside it
            Assert.True(episode.CanHandle(Fdp.Toolkit.Orchestration.NodeOpType.StartEpisode));
            Assert.True(episode.CanHandle(Fdp.Toolkit.Orchestration.NodeOpType.StopEpisode));
            Assert.Same(episode, handlers.First(h => h.CanHandle(Fdp.Toolkit.Orchestration.NodeOpType.StartEpisode)));   // nobody ahead of it claims the op
        }

        string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree() ?? throw new InvalidOperationException("no source tree");
        string cgf = File.ReadAllText(Path.Combine(root, "Hrot/Subsystems/Hrot.CGF/CgfNodeBootstrapper.cs"));
        string editor = File.ReadAllText(Path.Combine(root, "Hrot/Subsystems/Hrot.Editor/EditorNodeBootstrapper.cs"));
        foreach (var (name, text) in new[] { ("CgfNodeBootstrapper", cgf), ("EditorNodeBootstrapper", editor) })
        {
            Assert.Contains("EpisodeHandlers.For(", text);                                             // one factory …
            Assert.DoesNotContain("new Hrot.CGF.Orchestration.Handlers.CgfEpisodeLoadHandler(", text); // … nobody builds the handler by hand
            Assert.DoesNotContain("new CgfEpisodeLoadHandler(", text);
        }
        Assert.DoesNotContain("Array.Empty<IClusterStateHandler>()", editor);
    }
}
