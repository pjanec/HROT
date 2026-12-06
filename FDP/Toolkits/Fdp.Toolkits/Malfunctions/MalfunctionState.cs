namespace Fdp.Toolkit.Malfunctions
{
    // ⭐ its own file: the DDS code generator emits one IDL per C# file, and enum members share one IDL scope ("None" twice collides)
    /// <summary>A malfunction row's state (docs/designs/malfunctions/DESIGN_Malfunctions.md §3a, §6).</summary>
    public enum MalfunctionState : byte { None = 0, Active = 1, Isolated = 2, Ended = 3 }
}
