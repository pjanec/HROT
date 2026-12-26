using System;

namespace Fdp.Toolkit.Behavior.Attributes
{
    /// <summary>
    /// ⭐ CE-6637 (found walking tutorial T21) — marks a text field that names a MACRO by its library path (<c>forces/red-qrf</c>): a form draws it as a pick
    /// over the macro library (the host's listing — the asset picker's Macros group) instead of a bare text box the author would have to fill from memory.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class MacroPathPickerAttribute : Attribute { }
}
