using System.Globalization;

namespace Hrot.Editor.Director;

/// <summary>
/// ⭐ U-1c (docs/DESIGN_Scenario_Regression.md §20, mockup-free) — the <c>on: "face"</c> cue's ONE path form: <c>loaded(&lt;TKB type id&gt;)</c>, whether the map has uploaded that target type's
/// face picture (<c>TargetFacePictures.Loaded</c> — the texture the body layer draws on the stand). The ONE source of the answer is <c>TargetFacePictures</c>; this class only parses the path.
/// </summary>
internal static class FaceCue
{
    /// <summary>The path forms the cue accepts, for the load-time error message and the doc.</summary>
    public const string Form = "loaded(<TKB type id>)";

    /// <summary><c>loaded(2024)</c> ⇒ 2024.</summary>
    public static bool TryParse(string path, out int type)
    {
        type = 0;
        const string head = "loaded(";
        return path.StartsWith(head, System.StringComparison.Ordinal) && path.EndsWith(')')
            && int.TryParse(path.AsSpan(head.Length, path.Length - head.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out type);
    }
}
