using System.ComponentModel;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-13094</c> part 2 (📄 docs/designs/naval/DESIGN_Water_And_Boats.md NV-8, §9b) — the TKB descriptor <c>Gen.Hull</c>: how a boat moves on the water
    /// (<c>NavalMotionModel</c>). Its length and beam are the body's (<see cref="BodyGeometryDto"/>), its reference point the water line. A type with this
    /// descriptor is a surface body: the Muscle moves it (the ownership group), its behaviour's <c>MoveTo</c> drives it. ⚠ Design values per type, not sourced.
    /// </summary>
    [TkbDescriptor("Gen.Hull")]
    public record HullParamsDto
    {
        [EditUnit("m/s")] [Description("Top speed through the water.")]
        public float MaxSpeedMps { get; init; } = 10f;

        [EditUnit("deg/s")] [Description("Rudder turn rate at speed (a boat turns slower as it slows; it does not turn on the spot).")]
        public float TurnRateDeg { get; init; } = 12f;

        [EditUnit("m/s²")] [Description("How fast it gathers way and how hard it brakes (reverse thrust).")]
        public float AccelMps2 { get; init; } = 1f;

        [EditUnit("m")] [Description("The draught: water shallower than this under the hull grounds it (aground, it stops).")]
        public float DraughtM { get; init; } = 1f;
    }
}
