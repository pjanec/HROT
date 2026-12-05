namespace Fdp.Toolkit.Malfunctions
{
    // ⭐ its own file: the DDS code generator emits one IDL per C# file, and enum members share one IDL scope ("None" twice collides)
    /// <summary>Who started a row (§3a).</summary>
    public enum MalfunctionSource : byte { None = 0, Trigger = 1, Instructor = 2, Api = 3, Natural = 4 }
}
