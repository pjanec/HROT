using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fdp.Toolkit.Orchestration;
using Hrot.Editor.AiShared.Scenarios;
using Hrot.Editor.UiFrameRail;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Editor.Tests.Windows;

/// <summary>
/// ⭐ CE-4330 ui ⑤ (docs/DESIGN_Recording_Storage.md §8 ⑤; mockup <c>docs/UX/recording-storage-visual.svg</c>) — the REAL recording picker drawn on a
/// real frame with the mockup's five rows (archiving · importing · cached here · NAS only · incomplete): every row draws its chips and its hint
/// without throwing. The frame is written to <c>HROT_RAIL_SHOTS</c> (default: the temp folder's <c>hrot-frames</c>) for the side-by-side with the mockup.
/// </summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class TheRecordingPickerShowsWhereEachRunIsTests
{
    [SkippableFact]
    public void ThePickerDrawsEachRowsChipsAndHint_OnARealFrame()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        Guid G(int n) => Guid.Parse($"{n:x8}-0000-0000-0000-000000000000");
        ExerciseInventoryItem Row(int n, string scenario, int minutes, ArchiveNasState nas, int files = 0, int total = 0)
            => new((Fdp.Core.ExerciseId)G(n), new DateTime(2026, 11, 8, 18, 40 - n, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(minutes), scenario,
                   NasState: nas, NasFiles: files, NasFilesTotal: total);
        var inventory = new[]
        {
            Row(1, "Night attack", 18, ArchiveNasState.None),
            Row(2, "Recon", 22, ArchiveNasState.Complete),
            Row(3, "Bridgehead", 7, ArchiveNasState.Complete),
            Row(4, "Ambush", 12, ArchiveNasState.Complete),
            Row(5, "Crossfire", 31, ArchiveNasState.Incomplete, 3, 4),
        };
        var jobs = new[]
        {
            new StorageJob(G(0x70), StorageJobKind.Archive, (Fdp.Core.ExerciseId)G(1), StorageJobState.Running, FilesDone: 2, FilesTotal: 4),
            new StorageJob(G(0x71), StorageJobKind.Import, (Fdp.Core.ExerciseId)G(2), StorageJobState.Running),
        };
        var local = new List<string> { G(3) + ":1024" };
        var registry = new PickerRegistry();
        var launcher = new RecordingPickerLauncher(registry.OpenPicker, () => inventory, _ => { }, storageJobs: () => jobs, localRecordings: () => local);
        Assert.All(launcher.BuildEntries(), e => Assert.NotEmpty(e.Chips!));
        launcher.Open();

        using var frame = UiFrameHarness.Begin(1000, 520);
        frame.StepN(8, () => registry.DrawFrame());
        var dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");
        Directory.CreateDirectory(dir);
        frame.Screenshot(Path.Combine(dir, "ce4330-recording-picker-chips.png"));
    }

    /// <summary>
    /// ⭐ CE-3561 ui half (docs/DESIGN_Recording_Storage.md §10) — the recording picker MARKS a run nothing can show (no node holds it, no NAS copy): its row is dimmed (<see cref="PickerEntry.IsEnabled"/> false), carries the red
    /// <i>unavailable</i> chip and the master's own words as its tooltip, and — as the picker never returns a disabled entry — no open is sent while the other rows stay offered. The REAL picker is drawn on a real frame
    /// (<c>ce3561-recording-picker-unavailable.png</c> in <c>HROT_RAIL_SHOTS</c>). 🔴 Red-proof: the launcher ignoring <c>unplayable</c> ⇒ the row is enabled ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE3561_AnUnplayableRow_IsDimmedWithTheIconAndTheReason_AndAConfirmSendsNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        Guid G(int n) => Guid.Parse($"{n:x8}-0000-0000-0000-000000000000");
        ExerciseInventoryItem Row(int n, string scenario, ArchiveNasState nas)
            => new((Fdp.Core.ExerciseId)G(n), new DateTime(2026, 12, 9, 10, 40 - n, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(10 + n), scenario, NasState: nas);
        var inventory = new[] { Row(1, "Gone", ArchiveNasState.None), Row(2, "Archived", ArchiveNasState.Complete), Row(3, "Held here", ArchiveNasState.None) };
        var local = new List<string> { G(3) + ":1024" };
        // the rule as a station has it: the master refused exercise 1 (its words); a run held here or on the NAS is never judged
        Func<ExerciseInventoryItem, bool, string?> unplayable = (x, here) =>
            RecordingPlayability.KnownPlayable(x.NasState, here ? true : null) ? null : (Guid)x.ExerciseId == G(1) ? RecordingPlayability.NoRecordingReason(G(1)) : null;
        var opened = new List<Guid>();
        var registry = new PickerRegistry();
        var launcher = new RecordingPickerLauncher(registry.OpenPicker, () => inventory, id => opened.Add(id), localRecordings: () => local, unplayable: unplayable);

        var entries = launcher.BuildEntries();
        var gone = entries.Single(e => ((ExerciseInventoryItem)e.Tag!).ExerciseId == (Fdp.Core.ExerciseId)G(1));
        Assert.False(gone.IsEnabled);
        Assert.Equal(RecordingPlayability.NoRecordingReason(G(1)), gone.Description);                       // the tooltip: the master's words
        Assert.Contains(gone.Chips!, c => c.IconKey == RecordingPickerLauncher.UnavailableChipKey && c.Label == "unavailable");
        Assert.True(NodeEditor.Core.Widgets.Icons.TryGet(RecordingPickerLauncher.UnavailableChipKey, out var icon) && icon.Color == NodeEditor.Core.Widgets.IconPalette.Error);   // the icon, in its meaning colour
        Assert.All(entries.Where(e => e != gone), e => Assert.True(e.IsEnabled));

        // a dimmed entry is never returned from a confirm (PickerState.ConfirmableSelection, NodeEditor.UI's own rail): so no open is sent
        Assert.Empty(opened);

        launcher.Open();
        using var frame = UiFrameHarness.Begin(1000, 360);
        frame.StepN(8, () => registry.DrawFrame());
        var dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");
        Directory.CreateDirectory(dir);
        frame.Screenshot(Path.Combine(dir, "ce3561-recording-picker-unavailable.png"));
    }
}
