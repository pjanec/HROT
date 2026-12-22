namespace Fdp.Toolkit.Diagnostics.Gizmos
{
    /// <summary>⭐ CE-6551 — flags of a line primitive.</summary>
    [System.Flags]
    public enum LineFlags : byte
    {
        None = 0,
        /// <summary>Drawn on top of the scene (no depth test) by the 3-D map: a marker that must show through walls.</summary>
        OnTop = 1,
    }

    public enum LineStyle : byte
    {
        Solid = 0,
        Dashed = 1,
        Dotted = 2,
    }
}

