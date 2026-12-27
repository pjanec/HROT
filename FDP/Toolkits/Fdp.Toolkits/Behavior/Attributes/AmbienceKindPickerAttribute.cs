using System;

namespace Fdp.Toolkit.Behavior.Attributes
{
    /// <summary>
    /// ⭐ CE-15009 (found walking tutorial T55) — marks a text field that names an AMBIENCE KIND (<c>alarm.airraid</c>): a form draws it as a pick over the
    /// known kinds instead of a bare text box, as <see cref="MacroPathPickerAttribute"/> does for a macro.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public sealed class AmbienceKindPickerAttribute : Attribute { }
}
