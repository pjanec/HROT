using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Fdp.Core;
using Fdp.Presentation.Editing;
using StructEdit.Core.Attributes;

namespace Hrot.Presentation.Behavior;

/// <summary>
/// ⭐ CE-4955 (LC-27, docs/UX/DESIGN_Scenario_Lifecycle_Review.md §2.9) — what the ONE params form tells an author about a field that the DTO's type does not:
/// the <b>unit</b> a number is in (<c>m</c>, <c>m/s</c>, <c>s</c>, <c>°</c>), a <b>one-line help</b> taken from the DTO's own XML-doc summary (the companion <c>.xml</c> next to the assembly — no second table to rot),
/// whether a <b>0 reads <i>default</i></b> (the doc says "0 = the play's default"), the <b>"A or B"</b> label of a <c>[RequiredAnyOf]</c> pair, and whether the field <b>applies to this unit</b> at all
/// (<i>Lights</i> is a vehicle's: a man is not offered it). Everything is cached per (type, field): a steady frame allocates nothing (R-2084).
/// </summary>
public sealed class ParamFieldNotes : IFieldNotes
{
    /// <summary>The unit being edited (what decides applicability); <see cref="HasUnit"/> false ⇒ nothing is hidden.</summary>
    public DISEntityType Dis;
    public bool HasUnit;

    /// <summary>Fields only some kinds of unit have: the field name → who it applies to. <i>Lights</i> (CE-4670) is a vehicle's light discipline — DIS kind 3 is a lifeform.</summary>
    private static bool Applies(string field, DISEntityType dis) => field switch
    {
        "Lights" => dis.Kind != Fdp.Core.DisCodes.Kind.LifeForm,
        _ => true,
    };

    private sealed record Note(string? Unit, string? Help, string? Label, bool ZeroDefault, bool GunsOnly);
    private static readonly ConcurrentDictionary<(Type, string), Note> Cache = new();
    private static readonly ConcurrentDictionary<Assembly, XDocument?> Docs = new();

    public string? Unit(Type owner, string field) => Of(owner, field).Unit;
    public string? Help(Type owner, string field) => Of(owner, field).Help;
    public string? Label(Type owner, string field) => Of(owner, field).Label;
    public bool ZeroReadsDefault(Type owner, string field) => Of(owner, field).ZeroDefault;
    public bool Hidden(Type owner, string field) => HasUnit && (!Applies(field, Dis) || (IsAircraft(Dis) && Of(owner, field).GunsOnly));

    /// <summary>⭐ CE-18044 — a platform (DIS kind 1) of the air domain, drones included: what the artillery's <c>[GunsOnly]</c> fields of an order are not offered to.</summary>
    private static bool IsAircraft(DISEntityType dis) => dis.Kind == Fdp.Core.DisCodes.Kind.Platform && dis.Domain == Fdp.Core.DisCodes.Domain.Air;

    private static Note Of(Type owner, string field)
        => Cache.TryGetValue((owner, field), out var n) ? n : Cache.GetOrAdd((owner, field), Build(owner, field));

    private static Note Build(Type owner, string field)
    {
        var m = (MemberInfo?)owner.GetField(field, BindingFlags.Public | BindingFlags.Instance) ?? owner.GetProperty(field, BindingFlags.Public | BindingFlags.Instance);
        var type = m is FieldInfo f ? f.FieldType : (m as PropertyInfo)?.PropertyType;
        bool numeric = type == typeof(float) || type == typeof(double) || type == typeof(int);
        string? summary = m == null ? null : SummaryOf(m);
        string? help = summary == null ? null : FirstSentence(summary);
        string? label = null;
        if (m != null && m.GetCustomAttribute<Hrot.Map.Definitions.Behavior.Orders.RequiredAnyOfAttribute>() is { } g)
            foreach (var other in owner.GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (other.Name != field && other.GetCustomAttribute<Hrot.Map.Definitions.Behavior.Orders.RequiredAnyOfAttribute>()?.Group == g.Group)
                { label = DisplayNames.Humanize(field) + " (or " + DisplayNames.Humanize(other.Name).ToLowerInvariant() + ")"; break; }
        // ⭐ CE-18093 (tutorial T85) — a unit picked by link is named for what it is: "Target", not the saved key's "Target network id"
        if (label == null && type == typeof(Fdp.Toolkit.Replication.EntityLink) && field.Length > IdSuffix.Length && field.EndsWith(IdSuffix, StringComparison.Ordinal))
            label = DisplayNames.Humanize(field.Substring(0, field.Length - IdSuffix.Length));
        return new Note(numeric ? UnitOfName(field, summary) : null, help, label, numeric && summary != null && ZeroWords.IsMatch(summary),
                        m?.GetCustomAttribute<Hrot.Map.Definitions.Behavior.Orders.GunsOnlyAttribute>() != null);
    }

    private const string IdSuffix = "NetworkId";
    private static readonly Regex ZeroWords = new(@"\b0\s*(=|keeps|means)|\bzero\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>The unit of a number by what it measures: a unit written in the doc (<c>(m/s)</c>, <c>(m)</c>, <c>(s)</c>) wins, else the name's last word.</summary>
    public static string? UnitOfName(string field, string? summary)
    {
        if (summary != null)
        {
            var u = DocUnit.Match(summary);
            if (u.Success) return u.Groups[1].Value;
        }
        if (field.EndsWith("Speed", StringComparison.Ordinal)) return "m/s";
        foreach (var w in new[] { "Radius", "Range", "Distance", "Width", "Offset" }) if (field.EndsWith(w, StringComparison.Ordinal)) return "m";
        foreach (var w in new[] { "Seconds", "Timeout", "Delay", "Duration", "Interval" }) if (field.EndsWith(w, StringComparison.Ordinal)) return "s";
        foreach (var w in new[] { "Heading", "Bearing", "Angle", "Arc", "Azimuth" }) if (field.EndsWith(w, StringComparison.Ordinal)) return "°";
        return null;
    }

    private static readonly Regex DocUnit = new(@"\((m/s|m|s|°|km/h|min)[,;)]", RegexOptions.Compiled);

    /// <summary>The doc summary's first sentence as plain text (tags and the ⭐ / CE-id decoration removed), at most ~140 characters.</summary>
    public static string? FirstSentence(string summary)
    {
        string t = Regex.Replace(summary, "\u2B50|\u26D4|\u26A0\uFE0F?|\U0001F4CC|\U0001F4D0|\U0001F512", "");   // ⭐ escapes, as an alternation: a char class split the emoji into lone surrogates (and the font rail reads literals)
        // ⭐ CE-6676 (tutorial T102) — a parenthetical that cites a design (§, DESIGN_…) and a plan item ("S0 item 5") are for developers, not the author
        t = Regex.Replace(t, @"\s*\([^()]*(§|DESIGN_)[^()]*\)", "");
        t = Regex.Replace(t, @"\bS\d\s+item\s+\d+\b\s*[—-]?", "");
        t = Regex.Replace(t, @"\b(CE|R|AQ|DA|SR)-?\d+[a-z]?\b\s*(\([^)]*\))?\s*[—-]?", "");
        t = Regex.Replace(t, @"\s+", " ").Trim(' ', '—', '-', ':');
        int cut = t.IndexOf(". ", StringComparison.Ordinal);
        if (cut > 0) t = t.Substring(0, cut + 1);
        if (t.Length > 140) t = t.Substring(0, 137).TrimEnd() + "…";
        return t.Length == 0 ? null : t;
    }

    private static string? SummaryOf(MemberInfo m)
    {
        if (m.GetCustomAttribute<EditDocAttribute>() is { } d) return d.Summary;
        var asm = m.DeclaringType!.Assembly;
        var doc = Docs.GetOrAdd(asm, a =>
        {
            try
            {
                string path = DocPathOf(a);
                return System.IO.File.Exists(path) ? XDocument.Load(path) : null;
            }
            catch { return null; }
        });
        if (doc == null) return null;
        string id = (m is FieldInfo ? "F:" : "P:") + m.DeclaringType!.FullName!.Replace('+', '.') + "." + m.Name;
        foreach (var e in doc.Descendants("member"))
            if ((string?)e.Attribute("name") == id)
                return e.Element("summary") is { } s ? string.Concat(s.Nodes().Select(Text)) : null;
        return null;
    }

    /// <summary>⭐ CE-4970 (found live) — where an assembly's XML doc is: beside its file; the editor HOT-SWAPS <c>Hrot.AI.Behaviors</c> (the order DTOs)
    /// from a stream, which leaves no <c>Location</c> — its XML is rebuilt beside the DLL it swapped in, in the app's folder, found there by the assembly's name.</summary>
    internal static string DocPathOf(Assembly a)
        => !string.IsNullOrEmpty(a.Location) ? System.IO.Path.ChangeExtension(a.Location, ".xml")
         : System.IO.Path.Combine(AppContext.BaseDirectory, (a.GetName().Name ?? "") + ".xml");

    private static string Text(System.Xml.Linq.XNode n) => n switch
    {
        XText t => t.Value,
        XElement { Name.LocalName: "see" or "paramref" } e => (string?)e.Attribute("cref") is { } c ? c.Substring(c.LastIndexOf('.') + 1) : (string?)e.Attribute("name") ?? e.Value,
        XElement e => e.Value,
        _ => "",
    };
}
