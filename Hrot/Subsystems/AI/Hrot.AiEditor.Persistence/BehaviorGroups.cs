namespace Hrot.AiEditor.Persistence;

/// <summary>
/// ⭐ <c>CE-3164</c> (R-268) — the ONE rule for a JSON asset's picker group: the folder path below its kind's root
/// (<c>assets/behaviors/BTrees/</c>, <c>…/HSMs/</c>, <c>…/Blueprints/</c>), <c>/</c>-separated. ⭐ CE-3340 ④: the segment names come from <c>ContentTreeNames</c>, LINKED from Fdp.Toolkits — this assembly cannot REFERENCE <c>ContentLayout</c> (netstandard2.0, no project references) but it shares the constants by link, as it already does for <c>OccurrenceSlotKey</c>; the earlier literals are gone. A file at the root has no group
/// (the picker shows it under "Other"). Relative by construction, so no machine path reaches generated code.
/// Used by all three asset generators; a hot reload (staging registry merged into the live one) carries none and the live registry keeps the one it had.
/// 📄 DESIGN_Behavior_Self_Registration.md §10c.
/// </summary>
public static class BehaviorGroups
{
    private static readonly string[] s_kindRoots =
    {
        Fdp.Toolkit.Orchestration.ContentTreeNames.BehaviorKindRootPrefix(Fdp.Toolkit.Orchestration.ContentTreeNames.BTrees),
        Fdp.Toolkit.Orchestration.ContentTreeNames.BehaviorKindRootPrefix(Fdp.Toolkit.Orchestration.ContentTreeNames.Hsms),
        Fdp.Toolkit.Orchestration.ContentTreeNames.BehaviorKindRootPrefix(Fdp.Toolkit.Orchestration.ContentTreeNames.Blueprints),
    };

    /// <summary>The group of the asset at <paramref name="path"/>, or <c>null</c> (root-level, or not under a kind root).</summary>
    public static string? FromAssetPath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        string p = path!.Replace('\\', '/');
        int best = -1, rootLen = 0;
        foreach (var root in s_kindRoots)
        {
            int i = p.LastIndexOf(root, System.StringComparison.OrdinalIgnoreCase);
            if (i > best) { best = i; rootLen = root.Length; }
        }
        if (best < 0) return null;
        string rest = p.Substring(best + rootLen);
        int slash = rest.LastIndexOf('/');
        return slash <= 0 ? null : rest.Substring(0, slash);
    }

    /// <summary>A C# string literal for a generated <c>Group = …</c> line (the group is folder names: no quotes, no escapes).</summary>
    public static string Literal(string group) => "\"" + group.Replace("\\", "/").Replace("\"", "") + "\"";

    /// <summary>⭐ <c>CE-6558</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D3) — the C# for a generated <c>Classes = …</c> line: an
    /// asset's entity classes as <c>new[] { "Infantry", "Armor" }</c>, or <c>null</c> when it names none (then the line is not written).
    /// Class names are identifiers (letters, digits); anything else is dropped.</summary>
    public static string? ClassesLiteral(System.Collections.Generic.IEnumerable<string>? classes)
    {
        if (classes is null) return null;
        var sb = new System.Text.StringBuilder();
        foreach (var c in classes)
        {
            if (string.IsNullOrWhiteSpace(c)) continue;
            var clean = new System.Text.StringBuilder();
            foreach (char ch in c.Trim()) if (char.IsLetterOrDigit(ch) || ch == '_') clean.Append(ch);
            if (clean.Length == 0) continue;
            sb.Append(sb.Length == 0 ? "" : ", ").Append('"').Append(clean).Append('"');
        }
        return sb.Length == 0 ? null : "new[] { " + sb + " }";
    }
}
