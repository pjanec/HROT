namespace Fdp.Toolkit.Malfunctions
{
    // ⭐ its own file: the DDS code generator emits one IDL per C# file, and enum members share one IDL scope ("None" twice collides)
    /// <summary>A request's operation (§3).</summary>
    public enum MalfunctionOp : byte { None = 0, Start = 1, End = 2 }
}
