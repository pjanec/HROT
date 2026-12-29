using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Presentation.WindowManager;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Scenario;
using ImGuiNET;

namespace Hrot.Editor.AiShared.Scenarios;

/// <summary>
/// ⭐ <c>CE-6668</c> (R-1071) — a Save NEVER refuses a half-built rule, it says once "N rules are incomplete — they will not run": counted when the save
/// goes out (<see cref="EditorScenarioSession.Saved"/>, on the thread that owns the world), shown on the status bar until the next save says otherwise or
/// another scenario is open, and written to the Message Log. ⭐ ONE section on every host with a world (the editor, CGF); the Orchestrator has none.
/// </summary>
public sealed class SaveWarningStatusBarSection
{
    /// <summary>The status-bar section id (a duplicate registration replaces, never doubles).</summary>
    public const string SectionId = "save_warning";

    /// <summary>Beside the run note (60), left of the message-log icon (90).</summary>
    public const int SortOrder = 61;

    private static readonly Vector4 Amber = new(1f, 0.75f, 0.2f, 1f);

    private readonly EntityRepository _world;
    private readonly BehaviorRegistry _behaviors;
    private readonly Func<string?> _loadedName;
    private volatile Warning? _warning;

    private sealed record Warning(string Text, string? Scenario);

    public SaveWarningStatusBarSection(EditorScenarioSession session, EntityRepository world, BehaviorRegistry behaviors)
    {
        ArgumentNullException.ThrowIfNull(session);
        _world      = world ?? throw new ArgumentNullException(nameof(world));
        _behaviors  = behaviors ?? throw new ArgumentNullException(nameof(behaviors));
        _loadedName = () => session.LoadedScenarioName;
        session.Saved += AfterSave;
    }

    /// <summary>Registers it on <paramref name="bar"/> for <paramref name="perspective"/>.</summary>
    public static SaveWarningStatusBarSection Register(StatusBarManager bar, EditorScenarioSession session, EntityRepository world,
                                                       BehaviorRegistry behaviors, string perspective)
    {
        var section = new SaveWarningStatusBarSection(session, world, behaviors);
        bar.RegisterSection(SectionId, SortOrder, section.Render, perspective);
        return section;
    }

    /// <summary>The line for <paramref name="incomplete"/> rules (<see langword="null"/> when none).</summary>
    public static string? TextFor(int incomplete) => incomplete switch
    {
        <= 0 => null,
        1    => "1 rule is incomplete — it will not run",
        _    => $"{incomplete.ToString(System.Globalization.CultureInfo.InvariantCulture)} rules are incomplete — they will not run",
    };

    /// <summary>The warning to show now, or <see langword="null"/>.</summary>
    public string? TextNow() => _warning is { } w && string.Equals(w.Scenario, _loadedName(), StringComparison.Ordinal) ? w.Text : null;

    private void AfterSave()
    {
        string? text = TextFor(ScenarioProblems.IncompleteRules(_world, _behaviors));
        _warning = text is null ? null : new Warning(text, _loadedName());
        if (text is not null) FdpLog<SaveWarningStatusBarSection>.Warn("[Save] '{0}' saved: {1}. See Problems.", _loadedName() ?? "", text);
    }

    /// <summary>Called each frame by the <see cref="StatusBarManager"/>.</summary>
    public void Render()
    {
        if (TextNow() is { } text) ImGui.TextColored(Amber, text);
    }
}
