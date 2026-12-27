using System;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-18077</c> (tutorial T60; docs/DESIGN_Orders_Params_Entity_Classes.md §"Pick point on map") — this params DTO keeps ONE point as separate numbers (x, y and maybe z)
    /// (its saved form, read by scenarios and scripts): the form shows <i>Pick point on map</i> after them and writes the pick into them. A new DTO uses a
    /// <c>PointLink</c> field instead, which brings its own pick. Names are the DTO's field names.
    /// </summary>
    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class PointFieldsAttribute : Attribute
    {
        /// <summary>The field of the point's east (m).</summary>
        public string X { get; init; } = "X";
        /// <summary>The field of the point's north (m).</summary>
        public string Y { get; init; } = "Y";
        /// <summary>The field of the point's height (m); the row is drawn after it (after <see cref="Y"/> on a DTO without a height).</summary>
        public string Z { get; init; } = "Z";
    }
}
