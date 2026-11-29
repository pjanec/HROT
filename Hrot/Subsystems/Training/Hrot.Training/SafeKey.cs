namespace Hrot.Training;

/// <summary>ST-8: a key / login / id becomes part of a file path, so it must never carry a separator, a "..", or a character a file name cannot hold. One rule for the store and the spool.</summary>
internal static class SafeKey
{
    public static bool IsSafe(string? s)
    {
        if (string.IsNullOrEmpty(s) || s.Length > 128 || s[0] == '.' || s.Contains("..", StringComparison.Ordinal)) return false;
        foreach (char c in s)
        {
            if (c < 32 || c == '/' || c == '\\' || c == ':' || c == '*' || c == '?' || c == '"' || c == '<' || c == '>' || c == '|') return false;
        }
        return s.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && s[^1] != ' ';
    }
}
