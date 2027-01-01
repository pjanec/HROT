using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json.Nodes;
using Fdp.Toolkit.Orchestration;

namespace Hrot.Editor.AiShared.Browser;

/// <summary>
/// ⭐ CE-13428 (<c>docs/DESIGN_Scenario_Macros.md</c> §1.1) — the incidents the instructor may insert into a running exercise: the macros under
/// <c>macros/inject/</c>, listed by the SAME enumeration the macro picker uses (<see cref="MacroPickerEntries.Paths"/>), each with a short label and the
/// macro's own "What" line. Shared by the Game master's Incidents row and <c>GET /incidents</c>, so both list the same set.
/// </summary>
public static class IncidentCatalog
{
    /// <summary>One incident: its macro path (<c>inject/…</c>, what <c>InsertMacro</c>'s <c>Macro</c> takes), a label, and what it does (may be empty).</summary>
    public sealed record Incident(string Macro, string Label, string What);

    /// <summary>The incidents on the macros root (none when the root is missing).</summary>
    public static IReadOnlyList<Incident> Injects() => Of(MacroPickerEntries.Paths(), MacroPickerEntries.Root());

    /// <summary>The incidents among <paramref name="macroPaths"/> (relative paths under <paramref name="macrosRoot"/>).</summary>
    public static IReadOnlyList<Incident> Of(IReadOnlyList<string> macroPaths, string? macrosRoot)
    {
        var list = new List<Incident>();
        foreach (var path in macroPaths)
        {
            if (!path.StartsWith(Hrot.UI.Common.Rules.GmOneShot.IncidentFolder, StringComparison.Ordinal)) continue;
            list.Add(new Incident(path, LabelOf(path), macrosRoot is null ? "" : WhatOf(Path.Combine(macrosRoot, path, ContentLayout.MacroFileName))));
        }
        return list;
    }

    /// <summary><c>inject/incident-car-bomb</c> ⇒ "Car bomb"; <c>inject/street-fight</c> ⇒ "Street fight".</summary>
    public static string LabelOf(string macroPath)
    {
        string name = macroPath[(macroPath.LastIndexOf('/') + 1)..];
        if (name.StartsWith("incident-", StringComparison.Ordinal)) name = name["incident-".Length..];
        name = name.Replace('-', ' ');
        return name.Length == 0 ? macroPath : char.ToUpper(name[0], CultureInfo.InvariantCulture) + name[1..];
    }

    /// <summary>The macro file's description (⭐ CE-15055 — in its <c>header</c>; it was read beside it, so it was always ""), from its "What:" to the first " Judge:", without the design reference it opens with
    /// ("Living City E3 (docs/…; CE-13378) - "); "" when unreadable.</summary>
    private static string WhatOf(string file)
    {
        try
        {
            if (!File.Exists(file)) return "";
            var d = ((JsonNode.Parse(File.ReadAllText(file)) as JsonObject)?["header"] as JsonObject)?["description"]?.GetValue<string>() ?? "";
            int judge = d.IndexOf(" Judge:", StringComparison.Ordinal);
            if (judge > 0) d = d[..judge];
            if (d.StartsWith("What:", StringComparison.Ordinal)) d = d[5..].TrimStart();
            int dash = d.IndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0 && d.IndexOf("docs/", 0, dash, StringComparison.Ordinal) >= 0) d = d[(dash + 3)..];
            return d;
        }
        catch (Exception) { return ""; }
    }
}
