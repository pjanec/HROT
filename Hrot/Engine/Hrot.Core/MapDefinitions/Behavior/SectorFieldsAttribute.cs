using System;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-4979</c> (walk 6 S-1; docs/DESIGN_Orders_Params_Entity_Classes.md §"Pick sector on map") — this params DTO HONOURS a sector drawn from its
    /// <see cref="Apex"/>: the form shows <i>Pick sector on map</i> and writes the picked bearings into <see cref="Left"/> / <see cref="Right"/> (and the
    /// third click's distance into <see cref="MaxRange"/>). ⛔ Put it only on a DTO whose behaviour READS those fields — a DTO that accepts them
    /// "unused at this echelon" (the Defend order's neutral DTO, R-8300) must not offer a pick that changes nothing. Names are the DTO's field names.
    /// </summary>
    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class SectorFieldsAttribute : Attribute
    {
        /// <summary>The point field the bearings are measured from.</summary>
        public string Apex { get; init; } = "Position";

        /// <summary>The bearing field of the sector's left edge (clockwise from it to <see cref="Right"/>).</summary>
        public string Left { get; init; } = "Left";

        /// <summary>The bearing field of the sector's right edge.</summary>
        public string Right { get; init; } = "Right";

        /// <summary>The range field the third click writes; null ⇒ two clicks, no range.</summary>
        public string? MaxRange { get; init; } = "MaxRange";
    }
}
