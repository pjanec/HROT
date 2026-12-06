namespace Fdp.Toolkit.Malfunctions
{
    // ⭐ its own file: the DDS code generator emits one IDL per C# file, and enum members share one IDL scope ("None" twice collides)
    /// <summary>How a row ended (§6). <see cref="Isolated"/> is also an EXPECTED outcome a row may name (a state, never an end).</summary>
    public enum MalfunctionExit : byte { None = 0, Passed = 1, Healed = 2, Cleared = 3, Repaired = 4, Isolated = 5 }
}
