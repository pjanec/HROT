using System;

namespace Fdp.Presentation.Editing;

/// <summary>
/// ⭐ CE-4955 (LC-27) — what a HOST knows about a field that its type does not say, asked by the struct-table drawer per leaf row (owner type + field name):
/// the unit a number shows, a one-line help (hover), a different row label, whether the row applies at all, and whether a 0 reads as <i>default</i>.
/// A drawer with no notes draws exactly as before. ⛔ No ImGui here and no allocation in a steady frame: implementations cache per (type, field).
/// </summary>
public interface IFieldNotes
{
    /// <summary>The unit after a number (<c>m</c>, <c>m/s</c>, <c>s</c>, <c>°</c>), or null for none / the drawer's own rule.</summary>
    string? Unit(Type owner, string field);
    /// <summary>One line of help for the row's tooltip, or null.</summary>
    string? Help(Type owner, string field);
    /// <summary>The row's label, or null for the drawer's own.</summary>
    string? Label(Type owner, string field);
    /// <summary>True ⇒ the row is not drawn (the field does not apply here).</summary>
    bool Hidden(Type owner, string field);
    /// <summary>True ⇒ a zero in this numeric field reads <i>default</i> (the field's documentation says 0 means "the play's default").</summary>
    bool ZeroReadsDefault(Type owner, string field);
}
