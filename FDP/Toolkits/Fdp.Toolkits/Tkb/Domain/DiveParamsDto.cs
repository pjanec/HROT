using System.ComponentModel;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10) — the TKB descriptor <c>Gen.Dive</c>: how a boat DIVES, beside its <see cref="HullParamsDto"/>. A type with it is
    /// <see cref="LocomotionClass.Subsurface"/>. ⚠ Its reference point is the HULL'S AXIS (unreal-ig's frame for submarines), not the water line. Depths are of the axis below where it lies surfaced.
    /// </summary>
    [TkbDescriptor("Gen.Dive")]
    public record DiveParamsDto
    {
        [EditUnit("m")] [Description("Surfaced: how far the hull's axis lies under the water line.")]
        public float AxisBelowWaterM { get; init; } = 2f;

        [EditUnit("m")] [Description("Periscope depth: only the mast's top is out of the water.")]
        public float PeriscopeDepthM { get; init; } = 10f;

        [EditUnit("m")] [Description("The depth it hides at (less where the bed is nearer).")]
        public float DeepM { get; init; } = 25f;

        [EditUnit("m")] [Description("It never dives deeper than this.")]
        public float MaxDepthM { get; init; } = 250f;

        [EditUnit("m")] [Description("The water it keeps between its keel and the bed.")]
        public float KeelClearanceM { get; init; } = 5f;

        [EditUnit("deg")] [Description("How far the bow tilts in an ordinary dive or rise.")]
        public float DiveAngleDeg { get; init; } = 10f;

        [EditUnit("deg")] [Description("How far the bow tilts in a quick dive.")]
        public float QuickAngleDeg { get; init; } = 25f;

        [EditUnit("m/s")] [Description("Sinking or rising on its tanks alone, without way on.")]
        public float BallastMps { get; init; } = 0.3f;

        [EditUnit("m")] [Description("The top of its raised mast above the hull's axis: its eyes while dived.")]
        public float MastM { get; init; } = 14f;
    }
}
